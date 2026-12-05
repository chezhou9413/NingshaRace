using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue
{
    //往昔之路冷青泉面与老铜封印仪式特效
    internal static class RoadRituals
    {
        private const float Tau = 6.2831853f;
        private static readonly Color ColdCyan = new Color(0.50f, 0.77f, 0.79f, 1f), Turquoise = new Color(0.26f, 0.75f, 0.71f, 1f);
        private static readonly Color Bronze = new Color(0.58f, 0.43f, 0.28f, 1f), Ochre = new Color(0.79f, 0.60f, 0.32f, 1f);
        private static readonly Color Gilded = new Color(0.96f, 0.81f, 0.44f, 1f), GiltPale = new Color(0.99f, 0.91f, 0.68f, 1f);

        //绘制凝砂泉面：三层透视水纹、断续湿石环、泉眼微光与雨砂微尘
        internal static void Spring(Rect band, float elapsed)
        {
            if (Event.current.type != EventType.Repaint || band.width <= 1f || band.height <= 1f) return;
            float t = Mathf.Max(0f, elapsed), h = band.height, w = band.width, ry = h * 0.24f, rx = Mathf.Min(w * 0.30f, h * 1.08f);
            Vector2 eye = new Vector2(band.center.x, band.y + h * 0.59f);
            //微光恢复的松紧呼吸节律：缓歇后聚势上扬，再轻缓回落
            float breath = 0.42f + 0.44f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Frac(t * 0.23f) * Mathf.PI)), 2.4f) + 0.14f * (0.5f + 0.5f * Mathf.Sin(t * 1.85f));
            RoadAtmosphere.Bloom(eye, h * 0.46f, ColdCyan, 0.13f + 0.06f * breath);
            for (int s = -1; s <= 1; s += 2) RoadAtmosphere.Bloom(new Vector2(eye.x + s * rx * 0.46f, eye.y + ry * 0.05f), h * 0.34f, s < 0 ? ColdCyan : Turquoise, 0.09f);
            RoadAtmosphere.Bloom(eye, h * (0.22f + 0.08f * breath), Turquoise, 0.24f + 0.20f * breath);
            RoadAtmosphere.Bloom(eye, h * (0.09f + 0.04f * breath), Color.Lerp(Turquoise, GiltPale, 0.45f * breath), 0.22f + 0.20f * breath);
            //三层椭圆透视水纹，带风势传播方向与前沿微光弧
            for (int i = 0; i < 3; i++)
            {
                float p = Frac(t * 0.24f + i / 3f), s = 0.22f + 0.76f * EaseOut(p), fade = Env(0f, 0.16f, 0.58f, 1f, p);
                Vector2 drift = eye + new Vector2(rx * 0.07f, ry * 0.06f) * p;
                DrawArc(drift, rx * s, ry * s, 0f, Tau, 26, Color.Lerp(Turquoise, ColdCyan, p * 0.75f), Mathf.Lerp(1.55f, 1f, p), fade * (0.48f + 0.16f * breath), 0.62f);
                DrawArc(drift, rx * s * 1.02f, ry * s * 1.02f, 0.18f, 1.28f, 8, GiltPale, 1f, fade * (0.18f + 0.14f * breath), 0f, true);
            }
            //断续润湿石环与泉眼向上松石微光
            for (int i = 0; i < 6; i++)
            {
                float a0 = i * 1.05f + 0.12f * Mathf.Sin(i * 2.1f), span = 0.56f + 0.16f * Mathf.Cos(i * 1.7f), rad = 1.01f + 0.04f * Mathf.Sin(i * 2.9f);
                float near = 0.64f + 0.36f * Mathf.Sin(a0 + span * 0.5f), wet = 0.22f + 0.24f * breath * (0.65f + 0.35f * Mathf.Sin(t * 1.1f + i * 1.4f));
                DrawArc(eye, rx * rad, ry * rad, a0, a0 + span, 7, Bronze, 2.1f, 0.44f * near, 0f, true);
                DrawArc(eye, rx * (rad - 0.04f), ry * (rad - 0.04f), a0 + 0.06f, a0 + span - 0.06f, 6, Color.Lerp(ColdCyan, Turquoise, 0.6f), 1.1f, wet * near, 0f, true);
            }
            for (int i = 0; i < 5; i++)
            {
                float p = Frac(t * (0.27f + (i % 3) * 0.05f) + i * 0.21f), fade = Env(0f, 0.20f, 0.55f, 1f, p);
                float x0 = eye.x + ((i - 2f) * 0.11f + 0.04f * Mathf.Sin(i * 2.3f)) * rx, sway = Mathf.Sin(p * 4.2f + i * 1.7f) * h * 0.032f;
                Vector2 head = new Vector2(x0 + sway, eye.y - ry * 0.12f - p * h * (0.36f + 0.10f * breath));
                Widgets.DrawLine(new Vector2(x0 + sway * 0.45f, head.y + h * (0.08f + 0.05f * breath)), head, RoadUiStyle.WithAlpha(Turquoise, fade * (0.24f + 0.22f * breath)), 1.1f);
                RoadAtmosphere.Bloom(head, h * (0.042f + 0.024f * breath), Color.Lerp(Turquoise, GiltPale, 0.25f), fade * (0.24f + 0.22f * breath));
            }
            //少量斜落雨滴微漪与飘移砂尘
            for (int i = 0; i < 3; i++)
            {
                float p = Frac(t * (0.45f + i * 0.07f) + i * 0.34f);
                Vector2 hit = new Vector2(eye.x + (i - 1f) * rx * 0.44f + 0.08f * rx * Mathf.Sin(i * 2.1f + 0.7f), eye.y + (i == 1 ? 0.24f : -0.15f) * ry);
                if (p < 0.72f)
                {
                    float f = p / 0.72f;
                    Vector2 st = new Vector2(hit.x - h * 0.11f, Mathf.Max(band.y + h * 0.10f, hit.y - h * 0.42f));
                    Widgets.DrawLine(Vector2.Lerp(st, hit, Mathf.Max(0f, f - 0.18f)), Vector2.Lerp(st, hit, f), RoadUiStyle.WithAlpha(ColdCyan, Env(0f, 0.22f, 0.84f, 1f, f) * 0.42f), 1f);
                    continue;
                }
                float s = (p - 0.72f) / 0.28f, a = Smooth(0f, 0.14f, s) * (1f - s) * 0.44f;
                RoadAtmosphere.Bloom(hit, h * (0.028f + 0.028f * s), ColdCyan, a * 0.65f);
                DrawArc(hit, rx * (0.035f + 0.075f * s), ry * (0.045f + 0.095f * s), 0f, Tau, 10, Turquoise, 0.9f, a);
            }
            for (int i = 0; i < 4; i++)
            {
                float p = Frac(t * (0.09f + i * 0.02f) + i * 0.27f), a = Env(0f, 0.18f, 0.82f, 1f, p) * 0.34f;
                Vector2 pt = new Vector2(eye.x + (p - 0.5f) * Mathf.Min(w * 0.78f, rx * 2.5f), eye.y - h * 0.24f + i * h * 0.13f + Mathf.Sin(p * Tau + i * 1.9f) * h * 0.035f);
                Color mote = (i % 2 == 0) ? Ochre : GiltPale;
                RoadAtmosphere.Bloom(pt, 2.8f, mote, a * 0.8f);
                Widgets.DrawLine(pt - new Vector2(4.5f, 0.6f), pt, RoadUiStyle.WithAlpha(mote, a * 0.55f), 0.9f);
            }
            //宽屏两侧渐收的风蚀弧饰
            float wing = Mathf.Min(w * 0.47f - rx * 1.12f, h * 2.1f), wv = Smooth(12f, 48f, wing);
            DrawWings(eye, rx * 1.10f, ry * 0.08f, wing, -h * 0.06f, Bronze, 1.3f, 0.30f * wv);
            DrawWings(eye, rx * 1.18f, ry * 0.22f, wing * 0.72f, h * 0.05f, Turquoise, 1f, 0.18f * wv * (0.75f + 0.25f * breath));
        }

        //绘制老铜封印三段演出：碎角聚拢、短促金色落印、细砂平息后静稳
        internal static void Settlement(Rect band, float elapsed)
        {
            if (Event.current.type != EventType.Repaint || band.width <= 1f || band.height <= 1f) return;
            float t = Mathf.Max(0f, elapsed), r = Mathf.Min(band.height * 0.30f, band.width * 0.14f);
            Vector2 c = band.center;
            //三段手K时间曲线均单调收敛，停稳后静止无闪烁
            float seal = Smooth(0.18f, 0.68f, t), stamp = Env(0.65f, 0.73f, 0.73f, 1.15f, t);
            float ringP = Mathf.Clamp01((t - 0.68f) / 0.44f), sandP = Mathf.Clamp01((t - 0.70f) / 1.55f), wingP = EaseOut(Mathf.Clamp01((t - 0.68f) / 0.74f));
            Color sealCol = Color.Lerp(Bronze, Gilded, stamp * 0.82f), inlayCol = Color.Lerp(Turquoise, GiltPale, stamp * 0.72f);
            RoadAtmosphere.Bloom(c, r * 1.40f, ColdCyan, seal * 0.14f);
            RoadAtmosphere.Bloom(c, r * 0.92f, Ochre, Smooth(0.68f, 1.04f, t) * 0.10f);
            if (stamp > 0.004f) { RoadAtmosphere.Bloom(c, r * (1.20f + 0.45f * stamp), Gilded, 0.56f * stamp); RoadAtmosphere.Bloom(c, r * 0.46f, GiltPale, 0.48f * stamp); }
            if (ringP > 0f && ringP < 1f) DrawArc(c, r * (0.98f + 0.52f * EaseOut(ringP)), r * (0.86f + 0.46f * EaseOut(ringP)), 0f, Tau, 24, Gilded, Mathf.Lerp(2f, 0.8f, ringP), (1f - Smooth(0.24f, 1f, ringP)) * 0.62f);
            //老铜双环与内嵌松石菱印
            DrawArc(c, r, r, 0f, Tau, 26, sealCol, 2f, seal * 0.74f);
            for (int i = 0; i < 2; i++) DrawArc(c, r * 0.76f, r * 0.76f, i * Mathf.PI + 0.25f, (i + 1) * Mathf.PI - 0.25f, 12, Color.Lerp(Ochre, Gilded, stamp), 1.15f, seal * 0.54f, 0f, true);
            float ds = Mathf.Lerp(1.16f, 1f, seal);
            DrawArc(c, r * 0.44f * ds, r * 0.38f * ds, 0f, Tau, 4, inlayCol, 1.35f, seal * (0.64f + 0.26f * stamp));
            if (seal > 0.01f) Widgets.DrawLine(new Vector2(c.x - r * 0.21f * ds, c.y), new Vector2(c.x + r * 0.21f * ds, c.y), RoadUiStyle.WithAlpha(Color.Lerp(Ochre, GiltPale, stamp), seal * 0.58f), 1.1f);
            //六枚风蚀铜碎角由外向中心错落聚拢并卡合
            for (int i = 0; i < 6; i++)
            {
                float u = Mathf.Clamp01((t - (i % 3) * 0.045f) / 0.60f);
                if (u <= 0.004f) continue;
                float k = Smooth(0f, 1f, u), ang = i * 1.0471976f, sa = Smooth(0f, 0.25f, u);
                Vector2 dir = Dir(ang), pos = c + Vector2.Lerp(new Vector2(dir.x * r * 2.30f, dir.y * r * 1.30f), dir * (r * 1.08f), k);
                Vector2 rd = Dir(ang + (1f - k) * (i % 2 == 0 ? 0.38f : -0.38f)), td = new Vector2(-rd.y, rd.x), p0 = pos + rd * (r * 0.16f);
                Color sc = RoadUiStyle.WithAlpha(sealCol, sa * (0.76f + 0.20f * stamp));
                Widgets.DrawLine(pos - rd * (r * 0.09f) - td * (r * 0.19f), p0, sc, 1.75f);
                Widgets.DrawLine(p0, pos - rd * (r * 0.09f) + td * (r * 0.19f), sc, 1.75f);
                Widgets.DrawLine(pos - rd * (r * 0.02f), p0, RoadUiStyle.WithAlpha(Color.Lerp(Ochre, GiltPale, stamp), sa * 0.52f), 1f);
                if (u < 0.96f) Widgets.DrawLine(pos + rd * (r * 0.42f * (1f - k)), pos, RoadUiStyle.WithAlpha(Ochre, (1f - k) * 0.24f), 0.9f);
            }
            //落印激起的细砂逐渐平息
            if (sandP > 0f && sandP < 1f) for (int s = -1; s <= 1; s += 2) RoadAtmosphere.Bloom(new Vector2(c.x + s * r * 1.15f, c.y + r * 0.22f), r * 0.64f, Ochre, Env(0f, 0.10f, 0.28f, 0.85f, sandP) * 0.16f);
            for (int i = 0; sandP > 0f && sandP < 1f && i < 10; i++)
            {
                int rank = i / 2; float side = (i % 2 == 0) ? 1f : -1f, g = Mathf.Clamp01(sandP * (1.28f - rank * 0.065f));
                if (g >= 1f) continue;
                float slide = EaseOut(g), a = Env(0f, 0.08f, 0.42f, 1f, g), dx = r * (0.72f + rank * 0.14f) + Mathf.Min(band.width * 0.30f, r * (1f + rank * 0.48f)) * slide;
                Vector2 pt = new Vector2(c.x + side * dx, c.y + (rank - 2f) * r * 0.14f - Mathf.Sin(g * Mathf.PI) * r * (0.26f - rank * 0.03f) + slide * r * 0.20f);
                Color gc = (rank % 3 == 0) ? ColdCyan : Ochre;
                RoadAtmosphere.Bloom(pt, 2.2f + (rank % 2) * 1.1f, gc, a * 0.62f);
                Widgets.DrawLine(pt - new Vector2(side * (1f - g) * 5f, -1.4f * (1f - g)), pt, RoadUiStyle.WithAlpha(gc, a * 0.44f), 0.95f);
            }
            //两侧渐收铜翼线，落印后稳固静止
            float wingLen = Mathf.Min(band.width * 0.44f - r * 1.32f, r * 3.8f) * wingP;
            DrawWings(c, r * 1.32f, 0f, wingLen, -r * 0.06f, sealCol, 1.35f, 0.48f * wingP);
            DrawWings(c, r * 1.42f, r * 0.20f, wingLen * 0.58f, r * 0.08f, inlayCol, 0.95f, 0.24f * wingP);
        }

        //绘制椭圆或圆弧，支持传播方向明暗与两端渐隐
        private static void DrawArc(Vector2 c, float rx, float ry, float a0, float a1, int segs, Color col, float w, float alpha, float flow = 0f, bool soft = false)
        {
            if (alpha <= 0.004f || rx <= 0.5f || ry <= 0.5f) return;
            float step = (a1 - a0) / segs;
            Vector2 prev = new Vector2(c.x + Mathf.Cos(a0) * rx, c.y + Mathf.Sin(a0) * ry);
            for (int i = 1; i <= segs; i++)
            {
                float a = a0 + step * i, k = flow > 0f ? Mathf.Lerp(1f - flow, 1f, 0.5f + 0.5f * Mathf.Cos(a - step * 0.5f - 0.72f)) : 1f;
                Vector2 next = new Vector2(c.x + Mathf.Cos(a) * rx, c.y + Mathf.Sin(a) * ry);
                Widgets.DrawLine(prev, next, RoadUiStyle.WithAlpha(col, alpha * (soft ? k * Mathf.Sin((i - 0.5f) / segs * Mathf.PI) : k)), w);
                prev = next;
            }
        }

        //向左右对称绘制渐收弧形翼线
        private static void DrawWings(Vector2 c, float ox, float oy, float len, float arch, Color col, float w, float alpha)
        {
            if (len <= 8f || alpha <= 0.004f) return;
            float px = ox, py = oy;
            for (int i = 1; i <= 10; i++)
            {
                float u = i * 0.1f, m = (i - 0.5f) * 0.1f, nx = ox + len * u, ny = oy + Mathf.Sin(u * Mathf.PI) * arch;
                Color lc = RoadUiStyle.WithAlpha(col, alpha * (1f - m) * (1f - m) * Smooth(0f, 0.18f, m));
                Widgets.DrawLine(new Vector2(c.x - px, c.y + py), new Vector2(c.x - nx, c.y + ny), lc, w);
                Widgets.DrawLine(new Vector2(c.x + px, c.y + py), new Vector2(c.x + nx, c.y + ny), lc, w);
                px = nx; py = ny;
            }
        }

        //单位方向向量
        private static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        //小数循环相位
        private static float Frac(float x) => x - Mathf.Floor(x);
        //淡入淡出包络
        private static float Env(float a, float b, float c, float d, float x) => Smooth(a, b, x) * (1f - Smooth(c, d, x));
        //平滑阶跃插值
        private static float Smooth(float e0, float e1, float x) { float u = Mathf.Clamp01((x - e0) / (e1 - e0)); return u * u * (3f - 2f * u); }
        //三次缓出曲线
        private static float EaseOut(float x) { float u = 1f - Mathf.Clamp01(x); return 1f - u * u * u; }
    }
}
