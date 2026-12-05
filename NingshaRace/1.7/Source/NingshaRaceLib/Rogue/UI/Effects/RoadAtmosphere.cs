using System;
using NingshaRaceLib.UI.Foundation;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//全屏砂岩铜图背景、视差风沙、切页尘浪与近场印记动效。
internal static class RoadAtmosphere
{
    private const string SandHorizonPath = "UI/Rogue/Atlas/SandHorizon", WindwardPath = "UI/Rogue/Atlas/Windward", HaloPath = "UI/Rogue/Atlas/Halo";
    private const float BgMargin = 6f, FgMargin = 12f, BgShiftX = 3.5f, BgShiftY = 2.5f, FgShiftX = 9f, FgShiftY = 6.5f;
    private static readonly Color NightSky = new Color(0.098f, 0.169f, 0.196f), DarkRock = new Color(0.149f, 0.114f, 0.098f);
    private static readonly Color OchreGold = new Color(0.804f, 0.635f, 0.404f), BoneWhite = new Color(0.945f, 0.875f, 0.749f);
    private static readonly Color Turquoise = new Color(0.439f, 0.725f, 0.651f), ErosionViolet = new Color(0.690f, 0.506f, 0.671f);

    private readonly record struct ClusterSeed(float BasePhase, float BandY, float Speed, float WaveAmp, float Size, float Alpha);
    private readonly record struct MoteOffset(float Phase, float OffsetY, float AlphaMul, float SizeMul, float Stretch, bool Accent);
    private readonly record struct ShardSeed(float Angle, float Reach, float Length, bool Glint);

    //前两组为远景风沙簇，后两组为近景风沙簇，共24粒疏密飘拂。
    private static readonly ClusterSeed[] Clusters = {
        new(0.06f, 0.31f, 0.025f, 0.018f, 8.5f, 0.20f), new(0.54f, 0.47f, 0.029f, 0.017f, 9.5f, 0.22f),
        new(0.28f, 0.61f, 0.038f, 0.023f, 11f,  0.28f), new(0.76f, 0.79f, 0.044f, 0.021f, 12f,  0.26f)
    };
    private static readonly MoteOffset[] Offsets = {
        new(0.000f, -0.025f, 0.88f, 1.15f, 3.2f, false), new(0.035f,  0.018f, 1.12f, 0.78f, 2.4f, true),
        new(0.068f, -0.038f, 0.94f, 1.00f, 3.0f, false), new(0.102f,  0.034f, 1.16f, 0.72f, 2.2f, false),
        new(0.135f, -0.008f, 0.82f, 1.28f, 3.5f, true),  new(0.168f,  0.028f, 1.04f, 0.86f, 2.7f, false)
    };
    private static readonly ShardSeed[] Shards = {
        new(0.32f, 1.12f, 0.32f, true),  new(1.38f, 0.94f, 0.26f, false), new(2.28f, 1.18f, 0.34f, true),
        new(3.46f, 0.98f, 0.28f, false), new(4.42f, 1.15f, 0.31f, true),  new(5.58f, 0.90f, 0.25f, false)
    };

    private static Vector2 parallax;
    private static float lastFrameTime;
    private static Color currentMood = OchreGold;
    private static bool moodReady;

    //绘制全屏远近景横幅、地平线光晕、流动高光与两层视差风沙。
    public static void DrawScene(Rect bounds, RoadPhase phase)
    {
        if (Event.current?.type != EventType.Repaint || bounds.width <= 1f || bounds.height <= 1f) return;
        float now = Time.realtimeSinceStartup, w = bounds.width, h = bounds.height;
        UpdateState(bounds, phase, now);
        Texture2D halo = RoadVisuals.GetIcon(HaloPath);
        Color saved = GUI.color;
        Widgets.BeginGroup(bounds);
        try
        {
            Widgets.DrawBoxSolid(new Rect(0f, 0f, w, h), NightSky);
            float bgX = -parallax.x * BgShiftX, bgY = -parallax.y * BgShiftY, fgX = -parallax.x * FgShiftX, fgY = -parallax.y * FgShiftY;
            DrawCover(w, h, BgMargin, bgX, bgY, RoadVisuals.GetIcon(SandHorizonPath), Color.Lerp(Color.white, currentMood, 0.12f));
            if (halo != null)
            {
                float s = now * 0.06f - Mathf.Floor(now * 0.06f);
                DrawHalo(new Vector2(w * (0.52f + 0.04f * Mathf.Sin(now * 0.17f)), h * 0.45f), w * 0.92f, h * 0.44f, Color.Lerp(OchreGold, currentMood, 0.40f), 0.24f + 0.04f * Mathf.Sin(now * 0.45f), halo);
                DrawHalo(new Vector2(w * 0.68f, h * 0.34f), w * 0.38f, h * 0.32f, Color.Lerp(BoneWhite, currentMood, 0.35f), 0.14f + 0.03f * Mathf.Cos(now * 0.62f), halo);
                DrawHalo(new Vector2(w * Mathf.Lerp(0.12f, 0.88f, s), h * (0.40f - 0.05f * s)), w * 0.46f, h * 0.12f, Color.Lerp(OchreGold, BoneWhite, 0.45f), 0.11f * Mathf.Sin(s * Mathf.PI), halo);
                DrawSandLayer(w, h, now, bgX * 0.5f, bgY * 0.5f, 0, 2, false, halo);
            }
            DrawCover(w, h, FgMargin, fgX, fgY, RoadVisuals.GetIcon(WindwardPath), Color.Lerp(Color.white, currentMood, 0.08f));
            if (halo != null) DrawSandLayer(w, h, now, fgX * 0.65f, fgY * 0.65f, 2, 2, true, halo);
            Widgets.DrawBoxSolid(new Rect(0f, 0f, w, h * 0.065f), WithAlpha(NightSky, 0.24f));
            Widgets.DrawBoxSolid(new Rect(0f, h * 0.91f, w, h * 0.09f), WithAlpha(DarkRock, 0.30f));
        }
        finally { Widgets.EndGroup(); GUI.color = saved; }
    }

    //绘制阶段切换时的定向铜金尘浪与渐隐风蚀纹。
    public static void DrawTransition(Rect bounds, float progress, Color accent)
    {
        if (Event.current?.type != EventType.Repaint || progress < 0f || progress >= 1f || bounds.width <= 1f || bounds.height <= 1f) return;
        float inv = 1f - progress, ease = 1f - inv * inv * inv, w = bounds.width, h = bounds.height;
        float alpha = Mathf.Clamp01(0.68f + progress * 3.2f) * inv * (1f - progress * 0.35f);
        float sweepX = Mathf.Lerp(w * 0.06f, w * 1.06f, ease), bandW = Mathf.Clamp(w * 0.26f, 150f, 380f);
        Color waveGold = Color.Lerp(OchreGold, accent, 0.42f), crest = Color.Lerp(waveGold, BoneWhite, 0.38f);
        Texture2D halo = RoadVisuals.GetIcon(HaloPath);
        Color saved = GUI.color;
        Widgets.BeginGroup(bounds);
        try
        {
            if (halo != null)
            {
                DrawHalo(new Vector2(sweepX - bandW * 0.32f, h * 0.5f), bandW * 1.6f, h * 1.35f, Color.Lerp(DarkRock, waveGold, 0.25f), 0.22f * alpha, halo);
                for (int i = 0; i < 3; i++)
                {
                    float cx = sweepX - (i - 1) * 34f, cy = h * (0.24f + i * 0.26f);
                    DrawHalo(new Vector2(cx, cy), bandW * 0.95f, h * 0.62f, waveGold, 0.25f * alpha, halo);
                    DrawHalo(new Vector2(cx + 12f, cy), bandW * 0.34f, h * 0.52f, crest, 0.18f * alpha, halo);
                }
            }
            for (int i = 0; i < 5; i++)
            {
                float y = h * (0.17f + i * 0.17f), front = sweepX - (i - 2) * 30f, len = bandW * (0.72f + (i % 3) * 0.26f) * (0.55f + 0.45f * inv);
                Widgets.DrawLine(new Vector2(front - len, y + 7f), new Vector2(front, y - 7f), WithAlpha(crest, (0.36f - i * 0.02f) * alpha), i == 2 ? 1.6f : 1.1f);
                if (halo != null) DrawHalo(new Vector2(front - len * 0.22f, y - 3f), 34f, 9f, BoneWhite, 0.28f * alpha, halo);
            }
        }
        finally { Widgets.EndGroup(); GUI.color = saved; }
    }

    //在指定中心绘制内外双层柔光光晕。
    public static void Bloom(Vector2 center, float radius, Color tint, float opacity)
    {
        if (Event.current?.type != EventType.Repaint || radius <= 0.5f || opacity <= 0.002f) return;
        Texture2D halo = RoadVisuals.GetIcon(HaloPath);
        if (halo == null) return;
        float a = Mathf.Clamp01(opacity);
        Color saved = GUI.color;
        try
        {
            DrawHalo(center, radius * 2f, radius * 2f, tint, a * 0.58f, halo);
            DrawHalo(center, radius * 0.96f, radius * 0.96f, Color.Lerp(tint, BoneWhite, 0.35f), a * 0.52f, halo);
        }
        finally { GUI.color = saved; }
    }

    //在焦点处绘制短促的近场压印、雕版铜环弧与尖金碎屑。
    public static void Burst(Vector2 center, float radius, float progress, Color tint)
    {
        if (Event.current?.type != EventType.Repaint || radius <= 1f || progress < 0f || progress >= 1f) return;
        float inv = 1f - progress, ease = 1f - inv * inv * inv, fade = inv * inv, stamp = Mathf.Clamp01(1f - progress * 2.7f);
        Color ring = Color.Lerp(tint, OchreGold, 0.35f), shard = Color.Lerp(tint, BoneWhite, 0.55f);
        Texture2D halo = RoadVisuals.GetIcon(HaloPath);
        Color saved = GUI.color;
        try
        {
            if (halo != null)
            {
                if (stamp > 0.01f) DrawHalo(center, radius * (0.65f + 0.45f * ease), radius * (0.65f + 0.45f * ease), shard, 0.48f * stamp, halo);
                DrawHalo(center, radius * (1.25f + 0.95f * ease), radius * (1.25f + 0.95f * ease), ring, 0.26f * fade, halo);
            }
            float ringR = radius * (0.28f + 0.76f * ease), lineW = Mathf.Lerp(2.1f, 0.9f, progress), shardW = Mathf.Lerp(1.8f, 0.8f, progress);
            Color arcColor = WithAlpha(ring, 0.84f * fade), shardColor = WithAlpha(shard, 0.88f * fade);
            for (int i = 0; i < 4; i++) DrawArc(center, ringR, 0.22f * ease + i * (Mathf.PI * 0.5f) + 0.30f, 0.96f, 3, arcColor, lineW);
            if (stamp > 0.02f) DrawArc(center, radius * (0.18f + 0.22f * ease), 0f, Mathf.PI * 2f, 4, WithAlpha(shard, 0.72f * stamp), 1.4f);
            for (int i = 0; i < Shards.Length; i++)
            {
                ShardSeed s = Shards[i];
                float cos = Mathf.Cos(s.Angle), sin = Mathf.Sin(s.Angle), tip = radius * (0.24f + s.Reach * ease);
                float tail = Mathf.Max(radius * 0.12f, tip - radius * s.Length * inv);
                Vector2 p1 = new Vector2(center.x + cos * tip, center.y + sin * tip);
                Widgets.DrawLine(new Vector2(center.x + cos * tail, center.y + sin * tail), p1, shardColor, shardW);
                if (s.Glint && halo != null && progress < 0.7f) DrawHalo(p1, 9f * inv + 3f, 9f * inv + 3f, BoneWhite, 0.45f * fade, halo);
            }
        }
        finally { GUI.color = saved; }
    }

    //重置视差偏移与阶段氛围色缓存。
    public static void Reset() { parallax = Vector2.zero; lastFrameTime = 0f; currentMood = OchreGold; moodReady = false; }

    //按实时时钟平滑推进指针视差与阶段氛围色。
    private static void UpdateState(Rect bounds, RoadPhase phase, float now)
    {
        bool fresh = lastFrameTime <= 0f || now - lastFrameTime > 0.5f;
        float dt = fresh ? 0f : Mathf.Clamp(now - lastFrameTime, 0f, 0.05f);
        lastFrameTime = now;
        if (fresh) { parallax = Vector2.zero; moodReady = false; }
        Vector2 mouse = Event.current.mousePosition;
        bool inside = bounds.Contains(mouse);
        float tx = inside ? Mathf.Clamp((mouse.x - bounds.center.x) / (bounds.width * 0.5f), -1f, 1f) : 0f;
        float ty = inside ? Mathf.Clamp((mouse.y - bounds.center.y) / (bounds.height * 0.5f), -1f, 1f) : 0f;
        if (dt > 0f)
        {
            float rate = 1f - (float)Math.Exp(-4.8f * dt);
            parallax = new Vector2(Mathf.Lerp(parallax.x, tx, rate), Mathf.Lerp(parallax.y, ty, rate));
        }
        Color targetMood = ResolvePhaseAccent(phase);
        currentMood = !moodReady ? targetMood : dt > 0f ? Color.Lerp(currentMood, targetMood, 1f - (float)Math.Exp(-3.5f * dt)) : currentMood;
        moodReady = true;
    }

    //保持宽高比按 cover 裁切 UV 绘制横幅。
    private static void DrawCover(float w, float h, float margin, float shiftX, float shiftY, Texture2D tex, Color tint)
    {
        if (tex == null) return;
        Rect dest = new Rect(-margin + shiftX, -margin + shiftY, w + margin * 2f, h + margin * 2f);
        float texAspect = tex.width > 0 && tex.height > 0 ? (float)tex.width / tex.height : 16f / 9f, destAspect = dest.width / dest.height;
        float uvW = destAspect < texAspect ? destAspect / texAspect : 1f, uvH = destAspect > texAspect ? texAspect / destAspect : 1f;
        GUI.color = tint;
        GUI.DrawTextureWithTexCoords(dest, tex, new Rect((1f - uvW) * 0.5f, (1f - uvH) * 0.5f, uvW, uvH));
    }

    //按远近簇分层绘制疏密成簇的风沙微粒。
    private static void DrawSandLayer(float w, float h, float now, float shiftX, float shiftY, int start, int count, bool near, Texture2D halo)
    {
        float scale = Mathf.Clamp(h / 900f, 0.7f, 1.35f);
        Color warm = Color.Lerp(BoneWhite, OchreGold, near ? 0.35f : 0.55f), accent = Color.Lerp(OchreGold, currentMood, 0.50f);
        for (int c = start; c < start + count; c++)
        {
            ClusterSeed cl = Clusters[c];
            for (int j = 0; j < Offsets.Length; j++)
            {
                MoteOffset o = Offsets[j];
                float phase = c * 1.7f + j * 0.95f, u = cl.BasePhase + o.Phase + now * cl.Speed + 0.014f * Mathf.Sin(now * 0.4f + phase);
                u -= Mathf.Floor(u);
                float edge = Mathf.Sin(u * Mathf.PI);
                if (edge <= 0.02f) continue;
                float x = u * (w + 64f) - 32f + shiftX, y = (cl.BandY + o.OffsetY + Mathf.Sin(u * Mathf.PI * 2f + phase) * cl.WaveAmp) * h + shiftY;
                float sz = cl.Size * o.SizeMul * scale, shimmer = 0.78f + 0.22f * Mathf.Sin(now * 1.3f + phase);
                DrawHalo(new Vector2(x, y), sz * o.Stretch, sz, o.Accent ? accent : warm, cl.Alpha * o.AlphaMul * edge * shimmer, halo);
            }
        }
    }

    //用少量短折线绘制铜蚀圆弧或菱形压印。
    private static void DrawArc(Vector2 center, float radius, float startAngle, float span, int segments, Color color, float width)
    {
        float step = span / segments;
        Vector2 prev = new Vector2(center.x + Mathf.Cos(startAngle) * radius, center.y + Mathf.Sin(startAngle) * radius);
        for (int i = 1; i <= segments; i++)
        {
            Vector2 next = new Vector2(center.x + Mathf.Cos(startAngle + step * i) * radius, center.y + Mathf.Sin(startAngle + step * i) * radius);
            Widgets.DrawLine(prev, next, color, width);
            prev = next;
        }
    }

    //将阶段映射到砂岩铜图色板的氛围倾向色。
    private static Color ResolvePhaseAccent(RoadPhase phase) => phase switch
    {
        RoadPhase.Spring => Turquoise, RoadPhase.Route or RoadPhase.Depth or RoadPhase.Passage => Color.Lerp(ErosionViolet, OchreGold, 0.28f),
        RoadPhase.Battle => Color.Lerp(NingshaPalette.Warning, OchreGold, 0.35f), RoadPhase.Extraction => Color.Lerp(Turquoise, OchreGold, 0.35f),
        RoadPhase.Dice or RoadPhase.Reward or RoadPhase.Recruit or RoadPhase.Location => Color.Lerp(OchreGold, BoneWhite, 0.25f), _ => OchreGold
    };

    //绘制预制光晕精灵并应用颜色透明度。
    private static void DrawHalo(Vector2 center, float width, float height, Color tint, float alpha, Texture2D halo)
    {
        GUI.color = WithAlpha(tint, alpha);
        GUI.DrawTexture(new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height), halo);
    }

    //保留色相并指定绘制透明度。
    private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
}
