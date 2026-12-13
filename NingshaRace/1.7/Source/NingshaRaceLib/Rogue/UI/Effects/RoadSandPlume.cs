using UnityEngine;

namespace NingshaRaceLib.Rogue;

//细沙随风卷起，粗砂依惯性飞散回落，尘雾在颗粒背后填出沙流的厚度。
internal static class RoadSandPlume
{
    internal const float ClickDuration = 0.56f, DepartureDuration = 0.74f, ImpactDuration = 0.42f;
    private static readonly Color Shadow = new(0.55f, 0.31f, 0.12f);
    private static readonly Color Ochre = new(0.86f, 0.56f, 0.23f);
    private static readonly Color Sunlit = new(1f, 0.80f, 0.43f);
    private static readonly Color Glint = new(1f, 0.93f, 0.73f);

    //共用固定的粒径和方向样本，单次触发只改变取样起点。
    private readonly record struct Grain(Vector2 Direction, float Spread, float Delay, float Size, float Bias, Color Tint);
    private static readonly Grain[] Samples = BuildSamples();

    //在第一次绘制时生成样本，不消耗局内随机序列。
    private static Grain[] BuildSamples()
    {
        var samples = new Grain[512];
        var random = new System.Random(73013);
        for (int i = 0; i < samples.Length; i++)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float tone = (float)random.NextDouble();
            Color tint = tone < 0.34f ? Color.Lerp(Shadow, Ochre, tone / 0.34f)
                : tone < 0.92f ? Color.Lerp(Ochre, Sunlit, (tone - 0.34f) / 0.58f)
                : Color.Lerp(Sunlit, Glint, (tone - 0.92f) / 0.08f);
            samples[i] = new Grain(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)),
                (float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble(),
                (float)random.NextDouble() * 2f - 1f, tint);
        }
        return samples;
    }

    //指尖先压出扁圆沙冠，细沙随后被侧风卷走。靠近右边缘时往画面内吹。
    internal static void DrawClick(ref RoadSandCanvas canvas, Vector2 p, float age, int seed)
    {
        float wind = p.x > Verse.UI.screenWidth - 88f ? -1f : 1f;
        Spray(ref canvas, p, age / ClickDuration, 48f, wind, seed, false);
    }

    //骰子触地时沿台面掀起较扁的沙浪，和骰底阴影一起画在数字下方。
    internal static void DrawImpact(Vector2 p, float radius, float age, float strength)
    {
        if (age < 0f || age >= ImpactDuration) return;
        RoadSandCanvas local = default;
        Spray(ref local, p, age / ImpactDuration, radius * strength, 0.14f, Mathf.RoundToInt(p.x + p.y), true);
        local.Flush();
    }

    //起沙、抛射和落地共用时间轴，低帧率下也能在固定时长内消散。
    private static void Spray(ref RoadSandCanvas canvas, Vector2 origin, float t, float radius, float wind, int seed, bool impact)
    {
        const int clouds = 12;
        int grains = impact ? 108 : 156;
        float flatten = impact ? 0.32f : 0.54f;
        for (int i = 0; i < clouds + grains; i++)
        {
            ref readonly Grain g = ref Samples[(seed + i) & 511];
            bool dust = i < clouds, heavy = !dust && g.Size > 0.86f;
            float delay = g.Delay * (dust ? 0.07f : 0.16f);
            float life = (1f - delay) * ((heavy ? 0.60f : 0.84f) + 0.16f * g.Spread);
            float u = (t - delay) / life;
            if (u <= 0f || u >= 1f) continue;
            float rise = 4f * u * (1f - u);
            float reach = 1f - (1f - u) * (1f - u) * (1f - u);
            float spread = (0.17f + 0.82f * g.Spread) * (0.10f + 0.90f * reach);
            float drift = wind * u * (0.55f + 0.82f * u) * (heavy ? 0.18f : 1f + 0.32f * g.Bias);
            float x = g.Direction.x * spread + drift;
            float y = g.Direction.y * spread * flatten;
            if (heavy) y += u * u * 0.52f - rise * (0.18f + 0.13f * g.Bias);
            else y -= rise * (0.22f + 0.15f * g.Bias) + u * 0.18f;
            Vector2 p = origin + new Vector2(x, y) * radius;
            float opacity = Envelope(u);
            if (dust)
            {
                float width = radius * (0.18f + 0.42f * reach) * (1f + 0.28f * g.Bias);
                canvas.Puff(p, width, width * (impact ? 0.31f : 0.49f), -0.16f * wind,
                    g.Tint, opacity * (impact ? 0.19f : 0.24f));
                continue;
            }
            float size = (0.52f + 1.13f * g.Size * g.Size) * (1f - 0.42f * u);
            Vector2 travel = new(g.Direction.x * (1f - u) + drift, g.Direction.y * flatten + (heavy ? 1.3f * u - 0.6f : -0.31f));
            canvas.Grain(p, travel * (size * 1.7f), size, g.Tint, opacity * (heavy ? 0.98f : 0.86f));
        }
    }

    //沿上下边缘错峰卷起沙浪。小面板只用一条窄沙带，正文区域不铺色幕。
    internal static void DrawDeparture(ref RoadSandCanvas canvas, Rect area, float age, int seed)
    {
        int bands = area.height >= 132f ? 2 : 1;
        int banks = Mathf.Clamp(Mathf.CeilToInt(area.width / 208f), 1, 6);
        float t = age / DepartureDuration;
        float lift = Mathf.Clamp(area.height * 0.072f, 8f, 48f);
        float span = Mathf.Min(320f, area.width / banks);
        for (int band = 0; band < bands; band++)
        for (int k = 0; k < banks; k++)
        {
            int offset = seed + 83 * k + 219 * band;
            float phase = (k + 0.4f + 0.18f * Samples[offset & 511].Bias) / banks;
            float start = phase * 0.21f + band * 0.055f;
            if (t <= start) continue;
            float baseY = band == 0 ? area.yMin : area.yMax;
            float sign = band == 0 ? 1f : -1f;
            float baseX = area.x + phase * area.width;
            int count = Mathf.Clamp(Mathf.CeilToInt(span * 0.24f), 24, 54);
            for (int i = 0; i < count + 5; i++)
            {
                ref readonly Grain g = ref Samples[(offset + i) & 511];
                bool dust = i < 5;
                float u = (t - start - g.Delay * 0.11f) / (0.47f + 0.14f * g.Size);
                if (u <= 0f || u >= 1f) continue;
                float reach = u * (2f - u);
                float x = baseX + span * (g.Bias * 0.48f + reach * (0.18f + 0.24f * g.Spread));
                float wave = 0.65f + 0.35f * Mathf.Sin(g.Bias * 3.4f + k * 2.7f - u * 4.2f);
                float height = lift * ((0.32f + g.Spread) * wave * 4f * u * (1f - u) + 0.14f * g.Direction.y);
                Vector2 p = new(x, baseY + sign * height);
                float alpha = Envelope(u);
                if (dust)
                {
                    canvas.Puff(p, span * (0.13f + 0.16f * reach), lift * (0.24f + 0.48f * g.Size),
                        -0.08f * sign, g.Tint, 0.19f * alpha);
                    continue;
                }
                float size = (0.58f + g.Size * g.Size * 0.94f) * (1f - u * 0.38f);
                Vector2 travel = new(1.18f + g.Spread * 1.35f, sign * (0.68f - u * 1.42f + g.Direction.y * 0.35f));
                canvas.Grain(p, travel * size, size, g.Tint, alpha * 0.84f);
            }
        }
    }

    //远景沿地平线缓行，近景贴着沙丘起伏。沙簇在屏幕外循环，避免跳帧闪烁。
    internal static void DrawLandscape(float w, float h, float now, Vector2 parallax)
    {
        RoadSandCanvas local = default;
        float scale = Mathf.Clamp(h / 850f, 0.76f, 1.38f);
        for (int k = 0; k < 5; k++)
        {
            bool near = k >= 2;
            float span = Mathf.Min(w * 0.26f, (near ? 262f : 216f) * scale);
            float speed = (near ? 74f : 38f) + 9f * k;
            float spanY = h * (near ? 0.052f : 0.031f);
            float width = w + 3f * span;
            float baseX = Mathf.Repeat(now * speed + k * 0.4142f * width, width) - span * 1.5f;
            float baseY = h * (near ? 0.67f + (k - 2) * 0.09f : 0.38f + k * 0.085f);
            Vector2 center = new Vector2(baseX, baseY) - parallax * (near ? 9f : 3.5f);
            if (center.x < -1.55f * span || center.x > w + 1.55f * span) continue;
            float time = now * (near ? 1.32f : 0.78f) + k * 2.4f;
            for (int i = 0; i < 68; i++)
            {
                ref readonly Grain g = ref Samples[k * 89 + i];
                float phase = time * (0.76f + 0.46f * g.Spread) + g.Bias * 4.3f;
                float flow = Mathf.Sin(phase + g.Direction.y);
                float dx = span * (g.Bias + 0.09f * flow);
                float dy = spanY * (0.48f * flow + g.Direction.y * g.Spread + 0.24f * Mathf.Sin(time + g.Size * 12f));
                Vector2 p = center + new Vector2(dx, dy);
                float alpha = (1f - 0.56f * Mathf.Abs(g.Bias)) * (near ? 1f : 0.72f);
                if (i < 7)
                    local.Puff(p, span * (0.26f + 0.18f * g.Spread), spanY * (0.48f + g.Size),
                        -0.10f, g.Tint, alpha * 0.15f);
                else
                {
                    float size = scale * (0.54f + 0.85f * g.Size * g.Size) * (near ? 1f : 0.81f);
                    local.Grain(p, new Vector2(1.52f + 0.52f * flow, -0.32f + g.Direction.y * 0.25f) * size,
                        size, g.Tint, alpha * (0.43f + 0.19f * flow));
                }
            }
        }
        local.Flush();
    }

    //快速起势，峰值后平缓消散。
    private static float Envelope(float t)
    {
        float tail = 1f - t * t;
        return Mathf.Min(1f, t * 12f) * tail * tail;
    }
}
