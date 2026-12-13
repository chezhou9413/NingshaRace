using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//全屏历史区、策略、奖励、招募、遭遇与通道的选卡展台及开局主视觉。
internal static partial class RoadStageDeck
{
    private static readonly Color SkyDeep = new(0.098f, 0.169f, 0.196f);
    private static readonly Color RockDark = new(0.149f, 0.114f, 0.098f);
    private static readonly Color RockRecess = new(0.106f, 0.086f, 0.078f);
    private static readonly Color Gold = new(0.804f, 0.635f, 0.404f);
    private static readonly Color GoldDim = new(0.553f, 0.443f, 0.306f);
    private static readonly Color Bone = new(0.945f, 0.875f, 0.749f);
    private static readonly Color BoneDim = new(0.745f, 0.678f, 0.573f);
    private static readonly Color Jade = new(0.439f, 0.725f, 0.651f);
    private static readonly Color Erosion = new(0.690f, 0.506f, 0.671f);
    private static readonly Color Rust = new(0.835f, 0.490f, 0.380f);

    private static string burstCardId;
    private static float burstStart = -10f;
    private static readonly List<float> rowSizes = new();

    //绘制各类选项卡片，仅更新选中项而不直接写入局内状态。
    public static void Draw(IRoadSession game, Rect body, IReadOnlyList<RoadCard> choices,
        ref string selectedId, ref Vector2 scroll, float elapsed)
    {
        Color prevColor = GUI.color;
        GameFont prevFont = Text.Font;
        TextAnchor prevAnchor = Text.Anchor;
        bool prevWrap = Text.WordWrap;
        try
        {
            if (choices == null || choices.Count == 0)
            {
                if (Event.current.type == EventType.Repaint)
                    RoadUiStyle.DrawLabel(body, RoadText.Get("Ningsha_Road_StageDeck_01"), BoneDim, GameFont.Small, TextAnchor.MiddleCenter, false);
                return;
            }
            if (body.width >= 720f && body.height >= 360f)
                DrawTriptych(game, body, choices, ref selectedId, ref scroll, elapsed);
            else
                DrawCompactList(game, body, choices, ref selectedId, ref scroll, elapsed);
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
            Text.WordWrap = prevWrap;
        }
    }

    //绘制开局历史区的铜门纹章与左置或下置碑文，不重复外层操作按钮。
    public static void DrawOpening(Rect body, RoadCard history, ref Vector2 scroll, float elapsed)
    {
        Color prevColor = GUI.color;
        GameFont prevFont = Text.Font;
        TextAnchor prevAnchor = Text.Anchor;
        bool prevWrap = Text.WordWrap;
        try
        {
            string title = history?.Title ?? string.Empty;
            string desc = history?.Description ?? string.Empty;
            string reason = history?.Reason ?? string.Empty;
            string iconPath = string.IsNullOrEmpty(history?.Icon) ? "UI/Rogue/Gate" : history.Icon;
            bool wide = body.width >= 760f && body.height >= 340f;
            float availW = body.width;
            float contentH = MeasureOpening(availW, body.height, wide, title, desc, reason, out float textW, out float emblemSize, out float textBlockH);
            bool needScroll = contentH > body.height;
            if (needScroll)
            {
                availW = Mathf.Max(220f, body.width - 18f);
                contentH = MeasureOpening(availW, body.height, wide, title, desc, reason, out textW, out emblemSize, out textBlockH);
                scroll.y = Mathf.Clamp(scroll.y, 0f, Mathf.Max(0f, contentH - body.height));
                Widgets.BeginScrollView(body, ref scroll, new Rect(0f, 0f, availW, contentH));
            }
            else
                Widgets.BeginGroup(body);
            try
            {
                if (Event.current.type != EventType.Repaint) return;
                float openT = EaseOut(Mathf.Clamp01((elapsed + 0.04f) / 0.52f));
                float textT = EaseOut(Mathf.Clamp01((elapsed - 0.06f) / 0.46f));
                float emblemAlpha = 0.34f + 0.66f * openT;
                float textAlpha = 0.30f + 0.70f * textT;

                float topY = needScroll ? 14f : Mathf.Max(14f, (body.height - contentH) * 0.48f);
                if (wide)
                {
                    float stageW = Mathf.Min(availW - 44f, 1080f);
                    float leftX = (availW - stageW) * 0.5f;
                    float stageH = Mathf.Max(emblemSize + 24f, textBlockH + 24f);
                    Vector2 crestCenter = new(leftX + textW + 24f + (stageW - textW - 24f) * 0.5f, topY + stageH * 0.46f + (1f - openT) * 14f);
                    DrawGateEmblem(crestCenter, emblemSize, iconPath, elapsed, emblemAlpha);
                    Rect plate = new(leftX, topY + Mathf.Max(12f, (stageH - textBlockH) * 0.56f) + (1f - textT) * 12f, textW, textBlockH);
                    DrawChronicleBlock(plate, title, desc, reason, textAlpha);
                }
                else
                {
                    Vector2 crestCenter = new(availW * 0.5f, topY + emblemSize * 0.5f + (1f - openT) * 10f);
                    DrawGateEmblem(crestCenter, emblemSize, iconPath, elapsed, emblemAlpha);
                    Rect plate = new((availW - textW) * 0.5f, topY + emblemSize + 20f + (1f - textT) * 10f, textW, textBlockH);
                    DrawChronicleBlock(plate, title, desc, reason, textAlpha);
                }
            }
            finally
            {
                if (needScroll) Widgets.EndScrollView(); else Widgets.EndGroup();
            }
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
            Text.WordWrap = prevWrap;
        }
    }

    //宽屏网格卡片布局，支持任意多项自动换行滚动并保持居中阅读宽度。
    private static void DrawTriptych(IRoadSession game, Rect body, IReadOnlyList<RoadCard> choices,
        ref string selectedId, ref Vector2 scroll, float elapsed)
    {
        int cols = choices.Count == 4 ? 2 : Mathf.Min(choices.Count, 3);
        const float gap = 22f;
        float availW = body.width;
        float minRowH = choices.Count <= 3
            ? Mathf.Clamp(body.height * 0.74f, 336f, 468f)
            : Mathf.Clamp(body.height * 0.44f, 250f, 320f);
        float totalH = MeasureDeck(choices, game.Phase == RoadPhase.Recruit, availW, cols, gap, minRowH, out float cardW, out int rows);
        bool needScroll = totalH > body.height;
        if (needScroll)
        {
            availW = Mathf.Max(260f, body.width - 18f);
            totalH = MeasureDeck(choices, game.Phase == RoadPhase.Recruit, availW, cols, gap, minRowH, out cardW, out rows);
            scroll.y = Mathf.Clamp(scroll.y, 0f, Mathf.Max(0f, totalH - body.height));
        }
        bool inView = Mouse.IsOver(body);
        if (needScroll) Widgets.BeginScrollView(body, ref scroll, new Rect(0f, 0f, availW, totalH));
        else Widgets.BeginGroup(body);
        try
        {
            float y = needScroll ? 18f : Mathf.Max(16f, (body.height - totalH) * 0.48f + 16f);
            for (int r = 0; r < rows; r++)
            {
                if (needScroll && y > scroll.y + body.height) break;
                if (needScroll && y + rowSizes[r] + 10f < scroll.y)
                {
                    y += rowSizes[r] + gap;
                    continue;
                }
                int start = r * cols;
                int rowCols = Mathf.Min(cols, choices.Count - start);
                float rowW = rowCols * cardW + (rowCols - 1) * gap;
                float x = (availW - rowW) * 0.5f;
                for (int c = 0; c < rowCols; c++)
                {
                    int idx = start + c;
                    Rect hit = new(x + c * (cardW + gap), y, cardW, rowSizes[r]);
                    DrawChoiceCard(game, hit, choices[idx], idx, false, inView, ref selectedId, elapsed);
                }
                y += rowSizes[r] + gap;
            }
        }
        finally
        {
            if (needScroll) Widgets.EndScrollView(); else Widgets.EndGroup();
        }
    }

    //窄屏或低矮视区下的可滚动紧凑图文列表。
    private static void DrawCompactList(IRoadSession game, Rect body, IReadOnlyList<RoadCard> choices,
        ref string selectedId, ref Vector2 scroll, float elapsed)
    {
        const float gap = 10f;
        float availW = Mathf.Max(220f, body.width - 18f);
        float rowW = Mathf.Min(availW - 12f, 740f);
        rowSizes.Clear();
        float totalH = 14f;
        for (int i = 0; i < choices.Count; i++)
        {
            float height = MeasureCard(choices[i], rowW, true, game.Phase == RoadPhase.Recruit);
            rowSizes.Add(height);
            totalH += height + gap;
        }
        scroll.y = Mathf.Clamp(scroll.y, 0f, Mathf.Max(0f, totalH - body.height));
        bool inView = Mouse.IsOver(body);
        Widgets.BeginScrollView(body, ref scroll, new Rect(0f, 0f, availW, Mathf.Max(body.height, totalH)));
        try
        {
            float x = (availW - rowW) * 0.5f;
            float y = 8f;
            for (int i = 0; i < choices.Count; i++)
            {
                if (y > scroll.y + body.height) break;
                if (y + rowSizes[i] + 10f >= scroll.y)
                    DrawChoiceCard(game, new Rect(x, y, rowW, rowSizes[i]), choices[i], i, true, inView, ref selectedId, elapsed);
                y += rowSizes[i] + gap;
            }
        }
        finally { Widgets.EndScrollView(); }
    }

    //绘制单张选择卡并处理点击命中，保持命中区与排版一致。
    private static void DrawChoiceCard(IRoadSession game, Rect hit, RoadCard card, int index, bool compact,
        bool inView, ref string selectedId, float elapsed)
    {
        if (card == null) return;
        bool selected = card.Enabled && string.Equals(selectedId, card.Id, StringComparison.Ordinal);
        Rect r = hit;
        bool click = RoadControlSkin.Interact(hit, card.Id?.GetHashCode() ?? index, card.Enabled && inView,
            out float hover, out bool pressed);
        if (click && !selected)
        {
            selectedId = card.Id;
            burstCardId = card.Id;
            burstStart = Time.realtimeSinceStartup;
            RoadAudio.Play(RoadCue.Turn);
            selected = true;
        }
        if (Event.current.type != EventType.Repaint) return;
        //标题和热区固定，只让投影和插画响应按压。
        float stagger = Mathf.Min(index, 5) * 0.028f;
        float enter = EaseOut(Mathf.Clamp01((elapsed + 0.04f - stagger) / 0.24f));
        float lift = pressed ? -4f : 3f * hover;
        float alpha = (0.48f + 0.52f * enter) * (card.Enabled ? 1f : 0.76f);
        Color border = !card.Enabled ? RoadUiStyle.WithAlpha(GoldDim, 0.35f * alpha)
            : selected ? RoadUiStyle.WithAlpha(Jade, 0.95f * alpha)
            : RoadUiStyle.WithAlpha(Color.Lerp(GoldDim, Gold, hover), (0.65f + hover * 0.35f) * alpha);
        Widgets.DrawBoxSolid(new Rect(r.x + 3f, r.y + 6f + lift * 0.5f, r.width, r.height), new Color(0f, 0f, 0f, 0.34f * alpha));
        RoadUiStyle.DrawBox(r, RoadUiStyle.WithAlpha(Color.Lerp(RockDark, SkyDeep, selected ? 0.24f : hover * 0.14f), 0.96f * alpha), border, selected ? 2f : 1f);
        Widgets.DrawBoxSolid(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, 2f), RoadUiStyle.WithAlpha(selected ? Jade : Bone, (0.09f + hover * 0.16f + (selected ? 0.22f : 0f)) * alpha));
        DrawFrameCorners(r, selected ? RoadUiStyle.WithAlpha(Gold, alpha) : border, compact ? 7f : 11f);
        float pad = compact ? 10f : 14f;
        string atlasPath = ResolveStrategyAtlas(card.Id);
        bool isStrategy = atlasPath != null;
        float innerW = r.width - pad * 2f;
        Rect artRect = compact
            ? new Rect(r.x + pad, r.y + pad, isStrategy ? Mathf.Clamp(r.width * 0.28f, 92f, 134f) : 66f, isStrategy ? Mathf.Round(Mathf.Clamp(r.width * 0.28f, 92f, 134f) * 0.58f) : 66f)
            : new Rect(r.x + pad, r.y + pad, innerW, isStrategy ? Mathf.Clamp(innerW * 0.56f, 112f, 168f) : Mathf.Clamp(innerW * 0.44f, 98f, 132f));
        Rect displayArt = artRect.ContractedBy((1f - enter) * 5f + (pressed ? 4f : (1f - hover) * 2f));
        if (game is RoadGame { IsShopping: true } shop && shop.Merchant != null)
            RoadUiStyle.DrawPawnPortrait(displayArt, shop.Merchant);
        else if (game.Phase == RoadPhase.Recruit && game is RoadGame run && run.ShowPortrait(card.Id) && run.PreviewPawn(card.Id) is { } pawn)
            RoadUiStyle.DrawPawnPortrait(displayArt, pawn);
        else DrawShowcase(displayArt, atlasPath, card.Icon, PhaseFallbackIcon(game), hover, selected, card.Enabled, elapsed, alpha);
        float tx = compact ? artRect.xMax + 12f : r.x + pad;
        float tw = compact ? Mathf.Max(80f, r.xMax - pad - tx - 26f) : innerW;
        float ty = compact ? r.y + pad : artRect.yMax + 11f;
        GameFont titleFont = compact ? GameFont.Small : GameFont.Medium;
        float titleH = Mathf.Max(RoadUiStyle.LineHeight(titleFont), RoadUiStyle.CalcHeight(card.Title, tw, titleFont));
        RoadUiStyle.DrawLabel(new Rect(tx, ty, tw, titleH), card.Title, RoadUiStyle.WithAlpha(card.Enabled ? Bone : BoneDim, alpha), titleFont, TextAnchor.UpperLeft, true);
        ty += titleH + 5f;
        if (game.Phase == RoadPhase.Recruit || card.Cost > 0 || card.Count > 1)
        {
            float px = tx;
            if (game.Phase == RoadPhase.Recruit || card.Cost > 0)
                px += DrawPill(px, ty, card.Cost > 0 ? (RoadText.Get("Ningsha_Road_StageDeck_02") + " ") + card.Cost : RoadText.Get("Ningsha_Road_StageDeck_03"), Gold, alpha) + 6f;
            if (card.Count > 1) DrawPill(px, ty, "×" + card.Count, Jade, alpha);
            ty += PillHeight + 4f;
        }
        Widgets.DrawBoxSolid(new Rect(tx, ty + 2f, tw, 1f), RoadUiStyle.WithAlpha(selected ? Jade : GoldDim, 0.42f * alpha));
        ty += 8f;
        if (!string.IsNullOrEmpty(card.Description))
        {
            float dh = RoadUiStyle.CalcHeight(card.Description, tw, GameFont.Small);
            RoadUiStyle.DrawLabel(new Rect(tx, ty, tw, dh), card.Description, RoadUiStyle.WithAlpha(card.Enabled ? BoneDim : new Color(0.62f, 0.56f, 0.48f), alpha), GameFont.Small, TextAnchor.UpperLeft, true);
            ty += dh + 6f;
        }
        if (!string.IsNullOrEmpty(card.Reason))
        {
            float rh = RoadUiStyle.CalcHeight(card.Reason, tw - 12f, GameFont.Tiny) + 8f;
            Rect rr = new(tx, Mathf.Max(ty, r.yMax - pad - rh), tw, rh);
            RoadUiStyle.DrawBox(rr, RoadUiStyle.WithAlpha(RockRecess, 0.85f * alpha), RoadUiStyle.WithAlpha(card.Enabled ? GoldDim : Rust, 0.55f * alpha), 1f);
            RoadUiStyle.DrawLabel(new Rect(rr.x + 6f, rr.y + 4f, rr.width - 12f, rh - 8f), card.Reason, RoadUiStyle.WithAlpha(card.Enabled ? Gold : Rust, alpha), GameFont.Tiny, TextAnchor.UpperLeft, true);
        }
        if (card.Enabled)
        {
            RoadControlSkin.DrawFocus(r, selected ? Jade : Gold, hover, pressed);
            Vector2 seal = compact ? new Vector2(r.xMax - 18f, r.y + 20f) : new Vector2(r.xMax - 22f, r.y + 22f);
            if (selected) DrawJadeSeal(seal, card.Id, alpha);
            else RoadUiStyle.DrawBox(new Rect(seal.x - 9f, seal.y - 9f, 18f, 18f),
                RoadUiStyle.WithAlpha(RockRecess, 0.8f * alpha), border, 1.5f);
        }
    }

    //按当前屏宽计算每行的实际卡片高度。
    private static float MeasureDeck(IReadOnlyList<RoadCard> choices, bool recruit, float availW, int cols, float gap, float minRowH, out float cardW, out int rows)
    {
        float maxDeckW = Mathf.Min(availW - 32f, cols == 1 ? 430f : cols == 2 ? 780f : 1140f);
        cardW = Mathf.Max(200f, (maxDeckW - gap * (cols - 1)) / cols);
        rows = (choices.Count + cols - 1) / cols;
        rowSizes.Clear();
        float total = 34f;
        for (int r = 0; r < rows; r++)
        {
            float h = minRowH;
            for (int c = 0; c < cols && r * cols + c < choices.Count; c++)
                h = Mathf.Max(h, MeasureCard(choices[r * cols + c], cardW, false, recruit));
            rowSizes.Add(h);
            total += h + (r + 1 < rows ? gap : 0f);
        }
        return total;
    }

    //按标题、说明和不可选原因预留文字空间。
    private static float MeasureCard(RoadCard card, float cardW, bool compact, bool recruit)
    {
        if (card == null) return 0f;
        float pad = compact ? 10f : 14f;
        bool isStrategy = ResolveStrategyAtlas(card.Id) != null;
        float innerW = cardW - pad * 2f;
        float artH = compact ? (isStrategy ? Mathf.Round(Mathf.Clamp(cardW * 0.28f, 92f, 134f) * 0.58f) : 66f)
            : (isStrategy ? Mathf.Clamp(innerW * 0.56f, 112f, 168f) : Mathf.Clamp(innerW * 0.44f, 98f, 132f));
        float tw = compact ? Mathf.Max(80f, cardW - pad * 2f - (isStrategy ? Mathf.Clamp(cardW * 0.28f, 92f, 134f) : 66f) - 38f) : innerW;
        GameFont titleFont = compact ? GameFont.Small : GameFont.Medium;
        float textH = Mathf.Max(RoadUiStyle.LineHeight(titleFont), RoadUiStyle.CalcHeight(card.Title, tw, titleFont)) + 13f;
        if (recruit || card.Cost > 0 || card.Count > 1) textH += PillHeight + 4f;
        if (!string.IsNullOrEmpty(card.Description)) textH += RoadUiStyle.CalcHeight(card.Description, tw, GameFont.Small) + 6f;
        if (!string.IsNullOrEmpty(card.Reason)) textH += RoadUiStyle.CalcHeight(card.Reason, tw - 12f, GameFont.Tiny) + 16f;
        return compact ? Mathf.Max(artH, textH) + pad * 2f + 4f : artH + 11f + textH + pad * 2f + 6f;
    }

    //在横排或纵排布局中为纹章与碑文分配空间。
    private static float MeasureOpening(float availW, float bodyH, bool wide, string title, string desc, string reason,
        out float textW, out float emblemSize, out float textBlockH)
    {
        float stageW = Mathf.Min(availW - 44f, 1080f);
        textW = wide ? Mathf.Clamp(stageW * 0.52f, 330f, 520f) : Mathf.Min(availW - 28f, 620f);
        emblemSize = wide ? Mathf.Clamp(Mathf.Min(stageW - textW - 36f, bodyH * 0.72f), 170f, 290f) : Mathf.Clamp(Mathf.Min(availW * 0.42f, 172f), 108f, 172f);
        float innerW = Mathf.Max(120f, textW - 28f);
        textBlockH = 38f + Mathf.Max(RoadUiStyle.LineHeight(GameFont.Medium), RoadUiStyle.CalcHeight(title, innerW, GameFont.Medium))
            + RoadUiStyle.CalcHeight(desc, innerW, GameFont.Small)
            + (string.IsNullOrEmpty(reason) ? 0f : RoadUiStyle.CalcHeight(reason, innerW, GameFont.Tiny) + 12f);
        return wide ? Mathf.Max(emblemSize + 36f, textBlockH + 36f) : emblemSize + 44f + textBlockH;
    }

    //把策略标识映射到对应的插画。
    private static string ResolveStrategyAtlas(string id) => id switch
    {
        "NingshaRoad_Ascetic" => "UI/Rogue/Atlas/Ascetic",
        "NingshaRoad_Scavenger" => "UI/Rogue/Atlas/Scavenger",
        "NingshaRoad_Faris" => "UI/Rogue/Atlas/Faris",
        _ => null
    };

    //为未指定图标的选项选择当前阶段的纹章。
    private static string PhaseFallbackIcon(IRoadSession game) => game?.Phase switch
    {
        RoadPhase.Depth => "UI/Rogue/Gate",
        RoadPhase.Strategy => "UI/Rogue/Strategy",
        RoadPhase.Recruit => "Things/Rogue/RecruitScroll",
        RoadPhase.Location => "UI/Rogue/Route",
        RoadPhase.Passage => "UI/Rogue/Gate",
        _ => "UI/Rogue/Relic"
    };

    //让卡牌入场时逐渐减速。
    private static float EaseOut(float t) { float inv = 1f - t; return 1f - inv * inv * inv; }
}
