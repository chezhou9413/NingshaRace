using System;
using System.Collections.Generic;
using NingshaRaceLib.UI.Foundation;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//双十面骰、沙泉休整、战利品带出与结算总结面板。
public static partial class RoadPanels
{
    //展示本次已记录的骰值与骰面规则，继续按钮独立于演出的播放进度。
    private static void DrawDice(IRoadSession g, Rect r)
    {
        LayoutStage(r, null, NingshaPalette.Muted, true, out Rect body, out Rect footer);
        RoadDiceTheatre.Draw(body, g.Dice, g.DiceRules, PhaseElapsed, ref scrollPos);
        float width = Mathf.Min(254f, footer.width);
        if (DrawButton(new Rect(footer.center.x - width * 0.5f, footer.y, width, footer.height), RoadText.Get("Ningsha_Road_PanelsStages_01")))
            g.ContinueDice();
    }

    //绘制沙泉面板，提供按配置比例休整与全额安全撤离。
    private static void DrawSpring(IRoadSession g, Rect r)
    {
        LayoutStage(r, null, NingshaPalette.Muted, false, out Rect body, out _);
        string rest = SpringRestText(g.SpringHealing);
        string leave = RoadText.Get("Ningsha_Road_PanelsStages_02");
        bool wide = body.width >= 420f;
        float measureW = wide ? (body.width - 30f) * 0.5f : body.width - 18f;
        float descH = Mathf.Max(
            RoadUiStyle.CalcHeight(rest, measureW - 20f, GameFont.Small),
            RoadUiStyle.CalcHeight(leave, measureW - 20f, GameFont.Small));
        float titleH = Mathf.Max(28f, RoadUiStyle.LineHeight(GameFont.Medium) + 2f);
        float actionH = Mathf.Max(34f, RoadUiStyle.LineHeight() + 12f);
        float h = Mathf.Max(wide ? 170f : 128f, titleH + descH + actionH + 44f);
        float waterH = Mathf.Clamp(body.height * 0.32f, 74f, 176f);
        float contentH = waterH + (wide ? h : h * 2f + 10f);
        float viewW = body.width - (contentH > body.height ? 18f : 0f);
        float w = wide ? (viewW - 12f) * 0.5f : viewW;
        float y = Mathf.Max(0f, (body.height - contentH) * 0.4f);
        string stay = RoadText.Get("Ningsha_Road_PanelsStages_03");
        string exit = RoadText.Get("Ningsha_Road_PanelsStages_04");
        bool restClicked, leaveClicked;
        Widgets.BeginScrollView(body, ref scrollPos, new Rect(0f, 0f, viewW, Mathf.Max(body.height, contentH)));
        try
        {
            RoadRituals.Spring(new Rect(0f, y, viewW, waterH), PhaseElapsed);
            y += waterH;
            restClicked = DrawSpringOption(new Rect(0f, y, w, h), stay, rest, stay, NingshaPalette.Jade, titleH, actionH);
            Rect exitRect = wide ? new Rect(w + 12f, y, w, h) : new Rect(0f, y + h + 10f, w, h);
            leaveClicked = DrawSpringOption(exitRect, exit, leave, RoadText.Get("Ningsha_Road_PanelsStages_05"),
                NingshaPalette.Brass, titleH, actionH);
        }
        finally { Widgets.EndScrollView(); }
        if (restClicked)
        {
            ClearInput();
            g.VisitSpring(false);
        }
        else if (leaveClicked)
            RoadPresentation.OpenDecision(g, exit, RoadText.Get("Ningsha_Road_PanelsStages_06"),
                RoadText.Get("Ningsha_Road_PanelsStages_07"), () => { ClearInput(); g.VisitSpring(true); }, false);
    }

    //按当前沙泉配置的回复比例生成休整说明。
    private static string SpringRestText(float healing)
    {
        int percent = Mathf.RoundToInt(Mathf.Clamp01(healing) * 100f);
        if (percent <= 0) return RoadText.Get("Ningsha_Road_PanelsStages_08");
        if (percent >= 100) return RoadText.Get("Ningsha_Road_PanelsStages_09");
        return string.Format(RoadText.Get("Ningsha_Road_PanelsStages_10"), percent);
    }

    //沙泉整张卡只有一个热区，标题、说明与底栏共用按压反馈。
    private static bool DrawSpringOption(Rect rect, string title, string desc, string btn, Color accent, float titleH, float actionH)
    {
        bool clicked = RoadControlSkin.Interact(rect, title.GetHashCode(), true, out float hover, out bool pressed);
        if (clicked) RoadAudio.Play(RoadCue.Turn);
        if (Event.current.type != EventType.Repaint) return clicked;
        RoadUiStyle.DrawCard(rect, pressed || hover > 0.12f, accent);
        float w = rect.width - 20f;
        Rect action = new(rect.x + 10f, rect.yMax - actionH - 10f, w, actionH);
        DrawText(new Rect(rect.x + 10f, rect.y + 10f, w, titleH), title, accent, GameFont.Medium);
        float textY = rect.y + 16f + titleH;
        DrawText(new Rect(rect.x + 10f, textY, w, action.y - textY - 8f), desc, NingshaPalette.Ink);
        RoadUiStyle.DrawBadge(action, btn, RoadUiStyle.WithAlpha(accent, 0.13f + 0.16f * hover),
            RoadUiStyle.WithAlpha(accent, 0.56f + 0.36f * hover), NingshaPalette.Ink, GameFont.Small);
        RoadControlSkin.DrawFocus(rect, accent, hover, pressed);
        return clicked;
    }

    //绘制战利品逐件带出面板，校验总点数且零点物品仍手动选择。
    private static void DrawExtraction(IRoadSession g, Rect r)
    {
        IReadOnlyList<RoadCard> choices = g.Choices;
        CollectExtraction(g, choices, null, out int totalItems, out long totalCost);
        bool over = totalCost > g.Budget;
        LayoutStage(r, string.Format(RoadText.Get("Ningsha_Road_PanelsStages_11"), totalItems, totalCost, g.Budget),
            over ? NingshaPalette.Danger : (totalItems > 0 ? NingshaPalette.Jade : NingshaPalette.Sand), true, out Rect body, out Rect footer);
        float listY = body.y;
        if (over)
        {
            Rect warn = new Rect(body.x, listY, body.width, Mathf.Max(30f, RoadUiStyle.LineHeight() + 8f));
            Widgets.DrawBoxSolidWithOutline(warn, NingshaPalette.Recess, NingshaPalette.Danger, 1);
            DrawText(warn, string.Format(RoadText.Get("Ningsha_Road_PanelsStages_12"), totalCost - g.Budget), NingshaPalette.Danger, GameFont.Small, TextAnchor.MiddleCenter);
            listY = warn.yMax + 6f;
        }
        DrawScrollList(new Rect(body.x, listY, body.width, Mathf.Max(40f, body.yMax - listY)), choices?.Count ?? 0, RoadText.Get("Ningsha_Road_PanelsStages_13"),
            (i, w) => choices[i] == null ? 0f : LayoutExtractRow(g, new Rect(0f, 0f, w, 0f), choices[i], false), (i, rect) => LayoutExtractRow(g, rect, choices[i], true));
        DrawFooterPair(footer, RoadText.Get("Ningsha_Road_PanelsStages_14"), totalItems > 0, () => { g.ClearExtractionSelection(); extractInputs.Clear(); },
            RoadText.Get("Ningsha_Road_PanelsStages_15"), !over, () => SubmitExtraction(g, choices));
    }

    //测算并绘制单栈战利品及数量输入控件。
    private static float LayoutExtractRow(IRoadSession g, Rect rect, RoadCard c, bool draw)
    {
        float x = rect.x + 10f, y = rect.y + 10f, w = rect.width - 20f;
        float size = Mathf.Max(34f, RoadUiStyle.LineHeight() + 10f);
        float fieldW = Mathf.Max(58f, RoadUiStyle.CalcWidth("00000") + 14f), controlsW = 2f * size + fieldW + 10f;
        bool stacked = w < controlsW + 130f;
        float titleW = stacked ? w : w - controlsW - 12f;
        float titleH = Mathf.Max(stacked ? RoadUiStyle.LineHeight() : size, RoadUiStyle.CalcHeight(c.Title ?? string.Empty, titleW));
        float controlsY = stacked ? y + titleH + 6f : y;
        int max = Math.Max(0, c.Count);
        bool can = c.Enabled && max > 0 && !string.IsNullOrEmpty(c.Id);
        int qty = can && g.ExtractionSelection.TryGetValue(c.Id, out int cur) ? Mathf.Clamp(cur, 0, max) : 0;
        if (draw)
        {
            RoadUiStyle.DrawCard(rect, qty > 0, can ? NingshaPalette.Jade : NingshaPalette.Muted);
            DrawText(new Rect(x, y, titleW, titleH), c.Title, can ? (qty > 0 ? NingshaPalette.Jade : NingshaPalette.Ink)
                : NingshaPalette.Muted, GameFont.Small, TextAnchor.MiddleLeft);
            float cx = x + w - controlsW;
            if (!can)
                DrawText(new Rect(cx, controlsY, controlsW, size), RoadText.Get("Ningsha_Road_PanelsStages_16"),
                    NingshaPalette.Muted, GameFont.Small, TextAnchor.MiddleRight);
            else
            {
                if (RoadUiStyle.DrawButton(new Rect(cx, controlsY, size, size), "−", qty > 0)) SetQty(g, c.Id, qty - 1);
                string buf = extractInputs.TryGetValue(c.Id, out string saved) ? saved : qty.ToString();
                string next = Widgets.TextField(new Rect(cx + size + 5f, controlsY, fieldW, size), buf);
                if (next != buf) ParseQty(g, c.Id, next, max);
                if (RoadUiStyle.DrawButton(new Rect(x + w - size, controlsY, size, size), "+", qty < max)) SetQty(g, c.Id, qty + 1);
            }
        }
        y = Mathf.Max(y + titleH, controlsY + size);
        string cost = string.Format(RoadText.Get("Ningsha_Road_PanelsStages_17"), max, c.Cost);
        if (qty > 0) cost += "   " + string.Format(RoadText.Get("Ningsha_Road_PanelsStages_18"), (long)qty * Math.Max(0, c.Cost));
        AppendWrapped(x, ref y, w, cost, qty > 0 ? NingshaPalette.Sand : NingshaPalette.Muted, draw);
        AppendWrapped(x, ref y, w, c.Description, can ? NingshaPalette.Ink : NingshaPalette.Muted, draw);
        AppendWrapped(x, ref y, w, c.Reason, c.Enabled ? NingshaPalette.Sand : NingshaPalette.Danger, draw);
        return Mathf.Max(60f, y - rect.y + 8f);
    }

    //汇总已选战利品件数与点数，并在需要时填充提交字典。
    private static void CollectExtraction(IRoadSession g, IReadOnlyList<RoadCard> choices, Dictionary<string, int> picked, out int items, out long cost)
    {
        items = 0; cost = 0;
        for (int i = 0; i < (choices?.Count ?? 0); i++)
        {
            RoadCard c = choices[i];
            if (c == null || string.IsNullOrEmpty(c.Id) || !c.Enabled || c.Count <= 0 || !g.ExtractionSelection.TryGetValue(c.Id, out int q) || q <= 0) continue;
            int clamped = Mathf.Clamp(q, 0, c.Count);
            if (clamped != q) SetQty(g, c.Id, clamped);
            if (picked != null) picked[c.Id] = clamped;
            items += clamped; cost += (long)clamped * Math.Max(0, c.Cost);
        }
    }

    //输入框与存档中同一堆实物的数量同步更新。
    private static void SetQty(IRoadSession g, string id, int q)
    {
        g.SetExtractionCount(id, q);
        extractInputs[id] = q.ToString();
    }

    //保留正在清空的输入框，并限制可选数量。
    private static void ParseQty(IRoadSession g, string id, string raw, int max)
    {
        string s = (raw ?? string.Empty).Trim();
        if (s.Length == 0) { extractInputs[id] = string.Empty; g.SetExtractionCount(id, 0); }
        else if (s[0] != '+' && long.TryParse(s, out long v) && v >= 0) SetQty(g, id, (int)Math.Min(v, max));
    }

    //校验预算并提交带出，未选物品时弹窗二次确认。
    private static void SubmitExtraction(IRoadSession g, IReadOnlyList<RoadCard> choices)
    {
        Dictionary<string, int> picked = new Dictionary<string, int>();
        CollectExtraction(g, choices, picked, out _, out long sum);
        if (sum > g.Budget) return;
        Action commit = () => { ClearInput(); g.ConfirmExtraction(picked); };
        if (picked.Count == 0 && (choices?.Count ?? 0) > 0)
            RoadPresentation.OpenDecision(g, RoadText.Get("Ningsha_Road_PanelsStages_19"), RoadText.Get("Ningsha_Road_PanelsStages_20"), RoadText.Get("Ningsha_Road_PanelsStages_21"), commit, false);
        else commit();
    }

    //绘制结算总结面板，滚动展示完整结果并关闭。
    private static void DrawSummary(IRoadSession g, Rect r)
    {
        LayoutStage(r, null, NingshaPalette.Muted, true, out Rect body, out Rect footer);
        string text = string.IsNullOrEmpty(g.Outcome) ? RoadText.Get("Ningsha_Road_PanelsStages_22") : g.Outcome;
        float width = Mathf.Min(body.width, 840f);
        Rect ledger = new Rect(body.center.x - width * 0.5f, body.y, width, body.height);
        float sealH = Mathf.Clamp(body.height * 0.27f, 72f, 136f);
        DrawScrollList(ledger, 1, string.Empty,
            (_, w) => sealH + RoadUiStyle.CalcHeight(text, w - 24f) + 24f,
            (_, row) =>
            {
                RoadRituals.Settlement(new Rect(row.x, row.y, row.width, sealH), PhaseElapsed);
                DrawText(new Rect(row.x + 12f, row.y + sealH + 6f, row.width - 24f, row.height - sealH - 12f), text, NingshaPalette.Ink);
            });
        float btnW = Mathf.Min(254f, footer.width);
        if (DrawButton(new Rect(footer.x + (footer.width - btnW) * 0.5f, footer.y, btnW, footer.height), RoadText.Get("Ningsha_Road_PanelsStages_23"))) { ClearInput(); g.CloseSummary(); }
    }
}
