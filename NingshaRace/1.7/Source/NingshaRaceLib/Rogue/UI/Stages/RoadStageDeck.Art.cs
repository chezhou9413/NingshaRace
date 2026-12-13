using System;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//绘制策略插画、碑文、印章与卡框装饰。
internal static partial class RoadStageDeck
{
    //绘制策略横图或非策略卡的铜框纹章图标，避免混用策略图集。
    private static void DrawShowcase(Rect rect, string atlasPath, string iconPath, string fallback,
        float hover, bool selected, bool enabled, float elapsed, float alpha)
    {
        RoadUiStyle.DrawBox(rect, RoadUiStyle.WithAlpha(RockRecess, 0.94f * alpha), RoadUiStyle.WithAlpha(selected ? Jade : GoldDim, (0.55f + hover * 0.35f) * alpha), 1f);
        Rect inner = new(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);
        if (atlasPath != null)
        {
            Texture2D art = RoadVisuals.GetIcon(atlasPath);
            if (art != null)
            {
                float lum = enabled ? (0.90f + hover * 0.10f + (selected ? 0.06f : 0f)) : 0.58f;
                GUI.color = new Color(lum, lum, lum, alpha);
                GUI.DrawTexture(inner, art, ScaleMode.ScaleToFit);
                GUI.color = Color.white;
            }
            if (selected) RoadAtmosphere.Bloom(inner.center, inner.height * 0.65f, Jade, 0.14f * alpha);
            return;
        }
        Texture2D veil = RoadVisuals.GetIcon("UI/Rogue/Atlas/Windward");
        if (veil != null)
        {
            GUI.color = RoadUiStyle.WithAlpha(selected ? Jade : SkyDeep, (0.24f + hover * 0.12f) * alpha);
            GUI.DrawTexture(inner, veil, ScaleMode.ScaleAndCrop);
            GUI.color = Color.white;
        }
        Vector2 c = inner.center;
        Color lineCol = RoadUiStyle.WithAlpha(selected ? Jade : GoldDim, (0.28f + hover * 0.20f) * alpha);
        Widgets.DrawBoxSolid(new Rect(inner.x + 8f, c.y, inner.width - 16f, 1f), lineCol);
        Widgets.DrawBoxSolid(new Rect(c.x, inner.y + 8f, 1f, inner.height - 16f), lineCol);
        float radius = Mathf.Min(inner.width, inner.height) * 0.44f;
        RoadAtmosphere.Bloom(c, radius * 1.45f, selected ? Jade : (hover > 0.05f ? Gold : Erosion), (0.12f + hover * 0.14f + (selected ? 0.16f : 0f)) * alpha);
        Texture2D icon = RoadVisuals.GetIcon(iconPath, fallback);
        if (icon != null)
        {
            float iconSize = Mathf.Min(inner.width, inner.height) * (0.64f + hover * 0.05f);
            float bob = selected ? Mathf.Sin(elapsed * 2.4f) * 1.5f : 0f;
            RoadUiStyle.DrawIcon(new Rect(c.x - iconSize * 0.5f, c.y - iconSize * 0.5f + bob, iconSize, iconSize),
                icon, RoadUiStyle.WithAlpha(enabled ? Color.white : BoneDim, (enabled ? 1f : 0.62f) * alpha));
        }
    }

    //绘制深色铜制门纹章，作为开局历史区主视觉。
    private static void DrawGateEmblem(Vector2 center, float size, string iconPath, float elapsed, float alpha)
    {
        float breath = 0.88f + 0.12f * Mathf.Sin(elapsed * 1.5f);
        Texture2D halo = RoadVisuals.GetIcon("UI/Rogue/Atlas/Halo");
        if (halo != null)
        {
            GUI.color = RoadUiStyle.WithAlpha(Gold, 0.28f * breath * alpha);
            GUI.DrawTexture(new Rect(center.x - size * 0.68f, center.y - size * 0.68f, size * 1.36f, size * 1.36f), halo, ScaleMode.ScaleToFit);
            GUI.color = Color.white;
        }
        RoadAtmosphere.Bloom(center, size * 0.66f, Gold, 0.22f * breath * alpha);
        RoadAtmosphere.Bloom(center, size * 0.34f, Jade, 0.12f * alpha);
        Rect outer = new(center.x - size * 0.42f, center.y - size * 0.46f, size * 0.84f, size * 0.92f);
        RoadUiStyle.DrawBox(outer, RoadUiStyle.WithAlpha(RockRecess, 0.92f * alpha), RoadUiStyle.WithAlpha(GoldDim, 0.82f * alpha), 2f);
        RoadUiStyle.DrawBox(new Rect(outer.x + 7f, outer.y + 7f, outer.width - 14f, outer.height - 14f), RoadUiStyle.WithAlpha(RockDark, 0.90f * alpha), RoadUiStyle.WithAlpha(Gold, 0.68f * alpha), 1f);
        DrawFrameCorners(outer, RoadUiStyle.WithAlpha(Gold, 0.92f * alpha), 14f);
        float d = size * 0.52f;
        Color wire = RoadUiStyle.WithAlpha(Gold, 0.46f * alpha);
        Vector2 top = new(center.x, center.y - d), bot = new(center.x, center.y + d), lft = new(center.x - d, center.y), rgt = new(center.x + d, center.y);
        Widgets.DrawLine(top, rgt, wire, 1.2f); Widgets.DrawLine(rgt, bot, wire, 1.2f); Widgets.DrawLine(bot, lft, wire, 1.2f); Widgets.DrawLine(lft, top, wire, 1.2f);
        Texture2D crest = RoadVisuals.GetIcon(iconPath, "UI/Rogue/Gate");
        if (crest != null)
        {
            float cs = size * 0.48f;
            RoadUiStyle.DrawIcon(new Rect(center.x - cs * 0.5f, center.y - cs * 0.5f, cs, cs), crest, RoadUiStyle.WithAlpha(Color.Lerp(Gold, Bone, 0.35f * breath), alpha));
        }
    }

    //绘制无重底压迫感的碑文标题与历史正文。
    private static void DrawChronicleBlock(Rect rect, string title, string desc, string reason, float alpha)
    {
        Widgets.DrawBoxSolid(rect, RoadUiStyle.WithAlpha(RockDark, 0.56f * alpha));
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 3f, rect.height), RoadUiStyle.WithAlpha(Gold, 0.88f * alpha));
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + 8f, 3f, 22f), RoadUiStyle.WithAlpha(Jade, 0.92f * alpha));
        float x = rect.x + 18f, w = rect.width - 28f, y = rect.y + 14f;
        float th = Mathf.Max(RoadUiStyle.LineHeight(GameFont.Medium), RoadUiStyle.CalcHeight(title, w, GameFont.Medium));
        RoadUiStyle.DrawLabel(new Rect(x, y, w, th), title, RoadUiStyle.WithAlpha(Bone, alpha), GameFont.Medium, TextAnchor.UpperLeft, true);
        y += th + 8f;
        Widgets.DrawBoxSolid(new Rect(x, y, Mathf.Min(w, 180f), 1f), RoadUiStyle.WithAlpha(Gold, 0.65f * alpha));
        y += 10f;
        float dh = RoadUiStyle.CalcHeight(desc, w, GameFont.Small);
        RoadUiStyle.DrawLabel(new Rect(x, y, w, dh), desc, RoadUiStyle.WithAlpha(BoneDim, alpha), GameFont.Small, TextAnchor.UpperLeft, true);
        if (!string.IsNullOrEmpty(reason))
        {
            float ry = y + dh + 10f;
            RoadUiStyle.DrawLabel(new Rect(x, ry, w, RoadUiStyle.CalcHeight(reason, w, GameFont.Tiny)), reason, RoadUiStyle.WithAlpha(Gold, 0.9f * alpha), GameFont.Tiny, TextAnchor.UpperLeft, true);
        }
    }

    //先落短笔再挑起长笔，勾选完成后保留清晰的静态标记。
    private static void DrawJadeSeal(Vector2 center, string cardId, float alpha)
    {
        float age = string.Equals(burstCardId, cardId, StringComparison.Ordinal)
            ? Time.realtimeSinceStartup - burstStart : 1f;
        float t = Mathf.Clamp01(age / 0.14f);
        if (age < 0.28f) RoadAtmosphere.Burst(center, 32f, age / 0.28f, Jade);
        RoadUiStyle.DrawBox(new Rect(center.x - 11f, center.y - 11f, 22f, 22f),
            RoadUiStyle.WithAlpha(Color.Lerp(SkyDeep, Jade, 0.35f), alpha), RoadUiStyle.WithAlpha(Jade, alpha), 1.5f);
        Vector2 start = center + new Vector2(-6f, 0f);
        Vector2 bend = center + new Vector2(-2f, 4f);
        Vector2 end = center + new Vector2(6f, -5f);
        Color ink = RoadUiStyle.WithAlpha(Color.white, alpha);
        if (t > 0f) Widgets.DrawLine(start, Vector2.Lerp(start, bend, Mathf.Clamp01(t / 0.34f)), ink, 2.4f);
        if (t > 0.34f) Widgets.DrawLine(bend, Vector2.Lerp(bend, end, EaseOut((t - 0.34f) / 0.66f)), ink, 2.4f);
    }

    //根据当前细字行高计算标记高度，防止 Tiny 字体回退时裁切中文。
    private static float PillHeight => Mathf.Max(20f, RoadUiStyle.LineHeight(GameFont.Tiny) + 4f);

    //绘制卡片的花费或份数标记。
    private static float DrawPill(float x, float y, string text, Color tint, float alpha)
    {
        float h = PillHeight;
        float w = RoadUiStyle.CalcWidth(text, GameFont.Tiny) + 14f;
        RoadUiStyle.DrawBox(new Rect(x, y, w, h), RoadUiStyle.WithAlpha(RockRecess, 0.90f * alpha), RoadUiStyle.WithAlpha(tint, 0.65f * alpha), 1f);
        RoadUiStyle.DrawLabel(new Rect(x, y, w, h), text, RoadUiStyle.WithAlpha(tint, alpha), GameFont.Tiny, TextAnchor.MiddleCenter, false);
        return w;
    }

    //用小段铜边勾出卡框四角。
    private static void DrawFrameCorners(Rect r, Color c, float len)
    {
        Widgets.DrawBoxSolid(new Rect(r.x, r.y, len, 2f), c); Widgets.DrawBoxSolid(new Rect(r.x, r.y, 2f, len), c);
        Widgets.DrawBoxSolid(new Rect(r.xMax - len, r.y, len, 2f), c); Widgets.DrawBoxSolid(new Rect(r.xMax - 2f, r.y, 2f, len), c);
        Widgets.DrawBoxSolid(new Rect(r.x, r.yMax - 2f, len, 2f), c); Widgets.DrawBoxSolid(new Rect(r.x, r.yMax - len, 2f, len), c);
        Widgets.DrawBoxSolid(new Rect(r.xMax - len, r.yMax - 2f, len, 2f), c); Widgets.DrawBoxSolid(new Rect(r.xMax - 2f, r.yMax - len, 2f, len), c);
    }
}
