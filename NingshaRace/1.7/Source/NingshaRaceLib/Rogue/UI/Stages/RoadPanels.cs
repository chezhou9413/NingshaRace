using System;
using System.Collections.Generic;
using NingshaRaceLib.UI.Foundation;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//古道各阶段共享面板入口、跨帧状态同步与选择类面板。
public static partial class RoadPanels
{
    private const float Pad = 10f, ScrollBarW = 18f;
    private static RoadPhase lastPhase = RoadPhase.Idle;
    private static IRoadSession currentSession;
    private static float phaseStart;
    private static float PhaseElapsed => Time.realtimeSinceStartup - phaseStart;
    private static Vector2 scrollPos;
    private static string selectedId;
    private static readonly Dictionary<string, string> extractInputs = new Dictionary<string, string>();
    private static readonly List<float> rowHeights = new List<float>();

    //按当前阶段绘制对应面板，公共窗口、底部资源、队伍与关卡图由外部绘制。
    public static void Draw(IRoadSession g, Rect r)
    {
        if (g == null || r.width <= 1f || r.height <= 1f) return;
        GameFont font = Text.Font; TextAnchor anchor = Text.Anchor;
        bool wrap = Text.WordWrap; Color color = GUI.color;
        try
        {
            Text.Font = GameFont.Small; Text.Anchor = TextAnchor.UpperLeft; Text.WordWrap = true;
            switch (g.Phase)
            {
                case RoadPhase.Depth: DrawDepth(g, r); break;
                case RoadPhase.Strategy:
                case RoadPhase.Reward:
                case RoadPhase.Recruit:
                case RoadPhase.Location:
                case RoadPhase.Passage:
                    DrawChoicePhase(g, r); break;
                case RoadPhase.Dice: DrawDice(g, r); break;
                case RoadPhase.Spring: DrawSpring(g, r); break;
                case RoadPhase.Extraction: DrawExtraction(g, r); break;
                case RoadPhase.Summary: DrawSummary(g, r); break;
            }
        }
        finally
        {
            Text.Font = font; Text.Anchor = anchor; Text.WordWrap = wrap; GUI.color = color;
        }
    }

    //由窗口协调器观察所有阶段，连续两场同类遭遇也各自从第一帧播放。
    internal static void SyncSession(IRoadSession game)
    {
        RoadPhase phase = game?.Phase ?? RoadPhase.Idle;
        if (ReferenceEquals(currentSession, game) && lastPhase == phase) return;
        if (!ReferenceEquals(currentSession, game)) RoadDiceMesh.Reset();
        currentSession = game;
        lastPhase = phase;
        if (phase == RoadPhase.Dice) RoadDiceMesh.Prepare();
        phaseStart = Time.realtimeSinceStartup;
        RoadDiceTheatre.Reset();
        ClearInput();
    }

    //清理当前阶段的滚动位置、选中项与带出输入缓存。
    private static void ClearInput()
    {
        scrollPos = Vector2.zero; selectedId = null;
        extractInputs.Clear();
    }

    //绘制历史区选择：单项沿用开场门扉，多项使用卡片展台选择。
    private static void DrawDepth(IRoadSession g, Rect r)
    {
        IReadOnlyList<RoadCard> choices = g.Choices;
        if (choices == null || choices.Count != 1)
        {
            DrawChoicePhase(g, r);
            return;
        }
        LayoutStage(r, null, NingshaPalette.Muted, true, out Rect body, out Rect footer);
        RoadCard first = choices[0];
        RoadStageDeck.DrawOpening(body, first, ref scrollPos, PhaseElapsed);
        DrawFooterPair(footer, RoadText.Get("Ningsha_Road_Panels_01"), true, () => { ClearInput(); g.CancelOpening(); },
            RoadText.Get("Ningsha_Road_Panels_02"), first?.Enabled == true, () =>
            {
                RoadPhase phase = g.Phase;
                g.ChooseDepth(first.Id);
                if (g.Phase != phase) ClearInput();
            });
    }

    //绘制历史区、策略、奖励、招募、遭遇点与通道共用的单选卡片展台。
    private static void DrawChoicePhase(IRoadSession g, Rect r)
    {
        RoadPhase phase = g.Phase;
        IReadOnlyList<RoadCard> choices = g.Choices;
        int count = choices?.Count ?? 0;
        RoadCard prior = FindEnabledCard(choices, selectedId);
        if (prior == null && count == 1 && g is RoadGame { IsShopping: true } && choices[0]?.Enabled == true)
            prior = choices[0];
        selectedId = prior?.Id;
        string hint = prior != null ? string.Format(RoadText.Get("Ningsha_Road_Choice_Selected"), prior.Title)
            : count > 0 ? string.Format(RoadText.Get("Ningsha_Road_Panels_03"), count) : null;
        LayoutStage(r, hint, prior != null ? NingshaPalette.Jade : NingshaPalette.Muted, true, out Rect body, out Rect footer);
        RoadStageDeck.Draw(g, body, choices, ref selectedId, ref scrollPos, PhaseElapsed);
        RoadCard selected = FindEnabledCard(choices, selectedId);

        ResolveChoiceActions(g, phase, out string altLabel, out Action onAlt, out string confirmLabel, out Action<string> onPick, out bool playClaim);
        Action onConfirm = () => CommitChoice(g, phase, selected, count, onPick, playClaim);
        if (onAlt != null)
            DrawFooterPair(footer, altLabel, true, () => { ClearInput(); onAlt(); }, confirmLabel, selected != null, onConfirm);
        else
        {
            float btnW = Mathf.Min(254f, footer.width);
            if (DrawButton(new Rect(footer.center.x - btnW * 0.5f, footer.y, btnW, footer.height), confirmLabel, selected != null))
                onConfirm();
        }
    }

    //查找当前仍存在且处于可用状态的选中卡片。
    private static RoadCard FindEnabledCard(IReadOnlyList<RoadCard> choices, string id)
    {
        if (choices == null || string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < choices.Count; i++)
        {
            RoadCard card = choices[i];
            if (card != null && card.Enabled && string.Equals(card.Id, id, StringComparison.Ordinal))
                return card;
        }
        return null;
    }

    //按阶段映射卡片面板的取消/离开动作、确认按钮文案与提交入口。
    private static void ResolveChoiceActions(IRoadSession g, RoadPhase phase, out string altLabel, out Action onAlt,
        out string confirmLabel, out Action<string> onPick, out bool playClaim)
    {
        switch (phase)
        {
            case RoadPhase.Depth:
                altLabel = RoadText.Get("Ningsha_Road_Panels_01"); onAlt = g.CancelOpening;
                confirmLabel = RoadText.Get("Ningsha_Road_Panels_02"); onPick = g.ChooseDepth; playClaim = false;
                return;
            case RoadPhase.Strategy:
                altLabel = RoadText.Get("Ningsha_Road_Panels_01"); onAlt = g.CancelOpening;
                confirmLabel = RoadText.Get("Ningsha_Road_Panels_04"); onPick = g.ChooseStrategy; playClaim = false;
                return;
            case RoadPhase.Recruit:
                altLabel = RoadText.Get("Ningsha_Road_Panels_05"); onAlt = () => g.ChooseRecruit(null);
                confirmLabel = RoadText.Get("Ningsha_Road_Panels_06"); onPick = g.ChooseRecruit; playClaim = true;
                return;
            case RoadPhase.Location:
                altLabel = RoadText.Get("Ningsha_Road_Panels_07"); onAlt = () => g.ChooseNodeOption(null);
                confirmLabel = g is RoadGame { IsShopping: true } ? RoadText.Get("Ningsha_Road_Panels_08") : RoadText.Get("Ningsha_Road_Panels_09"); onPick = g.ChooseNodeOption; playClaim = true;
                return;
            case RoadPhase.Passage:
                altLabel = null; onAlt = null;
                confirmLabel = RoadText.Get("Ningsha_Road_Panels_10"); onPick = g.ChooseNodeOption; playClaim = true;
                return;
            default:
                altLabel = RoadText.Get("Ningsha_Road_Panels_05"); onAlt = () => g.ChooseReward(null);
                confirmLabel = RoadText.Get("Ningsha_Road_Panels_11"); onPick = g.ChooseReward; playClaim = true;
                return;
        }
    }

    //提交所选卡片；商店等停留同阶段的交互保留滚动位置并清理失效选中态。
    private static void CommitChoice(IRoadSession g, RoadPhase phase, RoadCard selected, int prevChoices, Action<string> onPick, bool playClaim)
    {
        if (selected == null) return;
        string id = selected.Id;
        int prevCount = selected.Count;
        int prevAsh = g.Ash, prevSoul = g.Soul, prevReason = g.Reason, prevEcho = g.Echo;
        int prevItems = g.InventorySummary.Items;
        onPick(id);
        if (g.Phase != phase)
        {
            ClearInput();
            if (playClaim) RoadAudio.Play(RoadCue.Claim);
            return;
        }
        IReadOnlyList<RoadCard> next = g.Choices;
        RoadCard after = FindEnabledCard(next, id);
        if (after == null) selectedId = null;
        if (playClaim && (after == null || after.Count != prevCount || (next?.Count ?? 0) != prevChoices
            || g.Ash != prevAsh || g.Soul != prevSoul || g.Reason != prevReason || g.Echo != prevEcho
            || g.InventorySummary.Items != prevItems))
            RoadAudio.Play(RoadCue.Claim);
    }

    //主标题由全屏外壳绘制，只为选中提示或带出预算预留一行。
    private static void LayoutStage(Rect area, string detail, Color tint, bool actions, out Rect body, out Rect footer)
    {
        Rect inner = area.ContractedBy(Pad);
        float top = inner.y;
        if (!string.IsNullOrEmpty(detail))
        {
            float height = Mathf.Max(26f, RoadUiStyle.LineHeight() + 4f);
            Rect line = new(inner.x, top, inner.width, height);
            RoadUiStyle.DrawLabel(line, detail, tint, GameFont.Small, TextAnchor.MiddleCenter);
            if (Mouse.IsOver(line) && RoadUiStyle.CalcWidth(detail) > line.width) TooltipHandler.TipRegion(line, detail);
            top += height + 4f;
        }
        float actionH = Mathf.Max(40f, RoadUiStyle.LineHeight() + 16f);
        footer = actions ? new Rect(inner.x, inner.yMax - actionH, inner.width, actionH) : Rect.zero;
        if (actions && Event.current.type == EventType.Repaint)
            RoadUiStyle.DrawDivider(new Rect(inner.x, footer.y - 8f, inner.width, 1f));
        body = new Rect(inner.x, top, inner.width, Mathf.Max(1f, (actions ? footer.y - 15f : inner.yMax) - top));
    }

    //次要操作靠左，主操作靠右，宽屏下将两者集中在内容下方。
    private static void DrawFooterPair(Rect f, string l, bool lOn, Action onL, string r, bool rOn, Action onR)
    {
        float group = Mathf.Min(f.width, 462f), left = (group - 12f) * 0.42f;
        float x = f.center.x - group * 0.5f;
        if (RoadUiStyle.DrawButton(new Rect(x, f.y, left, f.height), l, lOn)) onL();
        else if (DrawButton(new Rect(x + left + 12f, f.y, group - left - 12f, f.height), r, rOn)) onR();
    }

    //绘制凹槽滚动列表，按项动态测高后逐行渲染。
    private static void DrawScrollList(Rect box, int count, string empty, Func<int, float, float> measure, Action<int, Rect> draw)
    {
        RoadUiStyle.DrawCard(box);
        Rect outRect = new Rect(box.x + 6f, box.y + 6f, box.width - 12f, box.height - 12f);
        if (count == 0) { DrawText(outRect, empty, NingshaPalette.Muted, GameFont.Small, TextAnchor.MiddleCenter); return; }
        float viewW = Mathf.Max(80f, outRect.width - ScrollBarW), totalH = 0f, y = 0f;
        rowHeights.Clear();
        for (int i = 0; i < count; i++)
        {
            float h = measure(i, viewW);
            rowHeights.Add(h);
            if (h > 0f) totalH += h + 8f;
        }
        Widgets.BeginScrollView(outRect, ref scrollPos, new Rect(0f, 0f, viewW, Mathf.Max(0f, totalH - 8f)));
        try
        {
            for (int i = 0; i < count; i++)
            {
                if (rowHeights[i] <= 0f) continue;
                draw(i, new Rect(0f, y, viewW, rowHeights[i]));
                y += rowHeights[i] + 8f;
            }
        }
        finally { Widgets.EndScrollView(); }
    }

    //在卡片内追加自动换行文本并推进纵坐标。
    private static void AppendWrapped(float x, ref float y, float w, string text, Color color, bool draw)
    {
        if (string.IsNullOrEmpty(text)) return;
        float h = RoadUiStyle.CalcHeight(text, w, GameFont.Small) + 2f;
        if (draw) DrawText(new Rect(x, y + 4f, w, h), text, color);
        y += 4f + h;
    }

    //按指定样式绘制文本并恢复默认文本状态。
    private static void DrawText(Rect rect, string text, Color color, GameFont font = GameFont.Small, TextAnchor anchor = TextAnchor.UpperLeft)
    {
        RoadUiStyle.DrawLabel(rect, text ?? string.Empty, color, font, anchor, true);
    }

    //让阶段操作使用与地图和资料页相同的选中和按压反馈。
    private static bool DrawButton(Rect rect, string label, bool enabled = true) =>
        RoadUiStyle.DrawButton(rect, label, enabled, active: enabled, accent: NingshaPalette.Jade);

}
