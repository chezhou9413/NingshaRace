using System;
using NingshaRaceLib.UI.Foundation;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//全屏砂岩背景、风沙视差、切页高光与近场印记动效。
internal static class RoadAtmosphere
{
    private const string SandHorizonPath = "UI/Rogue/Atlas/SandHorizon", WindwardPath = "UI/Rogue/Atlas/Windward", HaloPath = "UI/Rogue/Atlas/Halo";
    private const float BgMargin = 6f, FgMargin = 12f, BgShiftX = 3.5f, BgShiftY = 2.5f, FgShiftX = 9f, FgShiftY = 6.5f;
    private static readonly Color NightSky = new Color(0.098f, 0.169f, 0.196f), DarkRock = new Color(0.149f, 0.114f, 0.098f);
    private static readonly Color OchreGold = new Color(0.804f, 0.635f, 0.404f), BoneWhite = new Color(0.945f, 0.875f, 0.749f);
    private static readonly Color Turquoise = new Color(0.439f, 0.725f, 0.651f), ErosionViolet = new Color(0.690f, 0.506f, 0.671f);

    private static Vector2 parallax;
    private static float lastFrameTime;
    private static Color currentMood = OchreGold;
    private static bool moodReady;

    //绘制全屏远近景横幅、地平线光晕、流动高光与双层视差。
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
                DrawHalo(new Vector2(w * (0.52f + 0.04f * Mathf.Sin(now * 0.17f)), h * 0.45f), w * 0.92f, h * 0.44f, Color.Lerp(OchreGold, currentMood, 0.40f), 0.15f + 0.02f * Mathf.Sin(now * 0.45f), halo);
                DrawHalo(new Vector2(w * 0.68f, h * 0.34f), w * 0.38f, h * 0.32f, Color.Lerp(BoneWhite, currentMood, 0.35f), 0.14f + 0.03f * Mathf.Cos(now * 0.62f), halo);
                DrawHalo(new Vector2(w * Mathf.Lerp(0.12f, 0.88f, s), h * (0.40f - 0.05f * s)), w * 0.46f, h * 0.12f, Color.Lerp(OchreGold, BoneWhite, 0.45f), 0.06f * Mathf.Sin(s * Mathf.PI), halo);
            }
            DrawCover(w, h, FgMargin, fgX, fgY, RoadVisuals.GetIcon(WindwardPath), Color.Lerp(Color.white, currentMood, 0.08f));
            //沙流位于插画与交互层之间，窗口标题、地图节点和卡片始终在沙流前方。
            if (RoadPresentation.DrawingFrontPage) RoadSandPlume.DrawLandscape(w, h, now, parallax);
            Widgets.DrawBoxSolid(new Rect(0f, 0f, w, h * 0.065f), WithAlpha(NightSky, 0.24f));
            Widgets.DrawBoxSolid(new Rect(0f, h * 0.91f, w, h * 0.09f), WithAlpha(DarkRock, 0.30f));
        }
        finally { Widgets.EndGroup(); GUI.color = saved; }
    }

    //沿页面顶边展开一条玉色高光，中央内容始终可读。
    public static void DrawTransition(Rect bounds, float progress, Color accent)
    {
        if (Event.current.type != EventType.Repaint || progress < 0f || progress >= 1f || bounds.width <= 1f) return;
        float inv = 1f - progress;
        float span = bounds.width * 0.48f * (1f - inv * inv);
        Color tone = Color.Lerp(Turquoise, accent, 0.28f);
        Rect line = new(bounds.center.x - span, bounds.y + 1f, span * 2f, 1.5f);
        Widgets.DrawBoxSolid(line, WithAlpha(tone, 0.66f * inv));
        Bloom(new Vector2(line.xMin, line.center.y), 14f, tone, 0.48f * inv);
        Bloom(new Vector2(line.xMax, line.center.y), 14f, tone, 0.48f * inv);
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

    //节点、选中印记和骰子落点共用一次收敛的柔光与细环。
    public static void Burst(Vector2 center, float radius, float progress, Color tint)
    {
        if (Event.current.type != EventType.Repaint || radius <= 1f || progress < 0f || progress >= 1f) return;
        float inv = 1f - progress, fade = inv * inv;
        float r = radius * (0.82f - 0.55f * fade);
        Bloom(center, r * 1.24f, tint, 0.38f * fade);
        Color line = WithAlpha(Color.Lerp(tint, BoneWhite, 0.35f), 0.68f * fade);
        for (int i = 0; i < 4; i++)
            DrawArc(center, r, i * Mathf.PI * 0.5f + 0.14f, 1.29f, 5, line, 1f + fade * 0.6f);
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

    //保持宽高比裁切纹理并铺满横幅。
    private static void DrawCover(float w, float h, float margin, float shiftX, float shiftY, Texture2D tex, Color tint)
    {
        if (tex == null) return;
        Rect dest = new Rect(-margin + shiftX, -margin + shiftY, w + margin * 2f, h + margin * 2f);
        float texAspect = tex.width > 0 && tex.height > 0 ? (float)tex.width / tex.height : 16f / 9f, destAspect = dest.width / dest.height;
        float uvW = destAspect < texAspect ? destAspect / texAspect : 1f, uvH = destAspect > texAspect ? texAspect / destAspect : 1f;
        GUI.color = tint;
        GUI.DrawTextureWithTexCoords(dest, tex, new Rect((1f - uvW) * 0.5f, (1f - uvH) * 0.5f, uvW, uvH));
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
