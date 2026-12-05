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
        float width = Mathf.Min(160f, footer.width);
        if (DrawButton(new Rect(footer.center.x - width * 0.5f, footer.y, width, footer.height), "继续"))
            g.ContinueDice();
    }

    //绘制沙泉面板，提供按配置比例休整与全额安全撤离。
    private static void DrawSpring(IRoadSession g, Rect r)
    {
        LayoutStage(r, null, NingshaPalette.Muted, false, out Rect body, out _);
        string rest = SpringRestText(g.SpringHealing);
        const string leave = "带回队伍持有的全部可带出物品。";
        bool wide = body.width >= 420f;
        float measureW = wide ? (body.width - 30f) * 0.5f : body.width - 18f;
        float descH = Mathf.Max(
            RoadUiStyle.CalcHeight(rest, measureW - 20f, GameFont.Small),
            RoadUiStyle.CalcHeight(leave, measureW - 20f, GameFont.Small));
        float titleH = Mathf.Max(28f, RoadUiStyle.LineHeight(GameFont.Medium) + 2f);
        float h = Mathf.Max(wide ? 164f : 116f, titleH + 62f + descH);
        float waterH = Mathf.Clamp(body.height * 0.32f, 74f, 176f);
        float contentH = waterH + (wide ? h : h * 2f + 10f);
        float viewW = body.width - (contentH > body.height ? 18f : 0f);
        float w = wide ? (viewW - 12f) * 0.5f : viewW;
        float y = Mathf.Max(0f, (body.height - contentH) * 0.4f);
        Widgets.BeginScrollView(body, ref scrollPos, new Rect(0f, 0f, viewW, Mathf.Max(body.height, contentH)));
        RoadRituals.Spring(new Rect(0f, y, viewW, waterH), PhaseElapsed);
        y += waterH;
        DrawSpringOption(new Rect(0f, y, w, h), "休息继续", rest, "休息继续", NingshaPalette.Jade, () => { ClearInput(); g.VisitSpring(false); });
        DrawSpringOption(wide ? new Rect(w + 12f, y, w, h) : new Rect(0f, y + h + 10f, w, h), "全额安全撤离", leave, "安全撤离", NingshaPalette.Brass,
            () => RoadPresentation.OpenDecision(g, "全额安全撤离", "将全部可带出物资送回现实，并结束本次潜入。", "全额撤离", () => { ClearInput(); g.VisitSpring(true); }, false));
        Widgets.EndScrollView();
    }

    //按当前沙泉配置的回复比例生成休整说明。
    private static string SpringRestText(float healing)
    {
        int percent = Mathf.RoundToInt(Mathf.Clamp01(healing) * 100f);
        if (percent <= 0) return "稍作休整（不回复生命），然后继续前进。";
        if (percent >= 100) return "回复队伍各受伤部位全部最大生命，然后继续前进。";
        return $"回复队伍各受伤部位 {percent}% 的最大生命，然后继续前进。";
    }

    //绘制单个沙泉抉择卡片。
    private static void DrawSpringOption(Rect rect, string title, string desc, string btn, Color accent, Action onClick)
    {
        RoadUiStyle.DrawCard(rect, Mouse.IsOver(rect), accent);
        Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, 3f), accent);
        float w = rect.width - 20f;
        float titleH = Mathf.Max(28f, RoadUiStyle.LineHeight(GameFont.Medium) + 2f);
        DrawText(new Rect(rect.x + 10f, rect.y + 10f, w, titleH), title, accent, GameFont.Medium);
        DrawText(new Rect(rect.x + 10f, rect.y + 12f + titleH, w, Mathf.Max(22f, rect.height - titleH - 56f)), desc, NingshaPalette.Ink);
        if (DrawButton(new Rect(rect.x + 10f, rect.yMax - 40f, w, 30f), btn)) onClick();
    }

    //绘制战利品逐件带出面板，校验总点数且零点物品仍手动选择。
    private static void DrawExtraction(IRoadSession g, Rect r)
    {
        IReadOnlyList<RoadCard> choices = g.Choices;
        CollectExtraction(g, choices, null, out int totalItems, out long totalCost);
        bool over = totalCost > g.Budget;
        LayoutStage(r, $"已选 {totalItems} 件  点数 {totalCost}/{g.Budget}",
            over ? NingshaPalette.Danger : (totalItems > 0 ? NingshaPalette.Jade : NingshaPalette.Sand), true, out Rect body, out Rect footer);
        float listY = body.y;
        if (over)
        {
            Rect warn = new Rect(body.x, listY, body.width, 24f);
            Widgets.DrawBoxSolidWithOutline(warn, NingshaPalette.Recess, NingshaPalette.Danger, 1);
            DrawText(warn, $"超出预算 {totalCost - g.Budget} 点，请调低数量", NingshaPalette.Danger, GameFont.Small, TextAnchor.MiddleCenter);
            listY += 30f;
        }
        DrawScrollList(new Rect(body.x, listY, body.width, Mathf.Max(40f, body.yMax - listY)), choices?.Count ?? 0, "当前无可带出战利品。",
            (i, w) => choices[i] == null ? 0f : LayoutExtractRow(g, new Rect(0f, 0f, w, 0f), choices[i], false), (i, rect) => LayoutExtractRow(g, rect, choices[i], true));
        DrawFooterPair(footer, "清空选择", totalItems > 0, () => { g.ClearExtractionSelection(); extractInputs.Clear(); },
            "确认带出", !over, () => SubmitExtraction(g, choices));
    }

    //测算并绘制单栈战利品及数量输入控件。
    private static float LayoutExtractRow(IRoadSession g, Rect rect, RoadCard c, bool draw)
    {
        float x = rect.x + 8f, y = rect.y + 8f, w = Mathf.Max(120f, rect.width - 16f), titleW = Mathf.Max(40f, w - 110f);
        float titleH = Mathf.Max(26f, Text.CalcHeight(c.Title ?? string.Empty, titleW));
        int max = Math.Max(0, c.Count); bool can = c.Enabled && max > 0 && !string.IsNullOrEmpty(c.Id);
        int qty = can && g.ExtractionSelection.TryGetValue(c.Id, out int cur) ? Mathf.Clamp(cur, 0, max) : 0;
        if (draw)
        {
            RoadUiStyle.DrawCard(rect, qty > 0, can ? NingshaPalette.Brass : NingshaPalette.Muted);
            DrawText(new Rect(x, y, titleW, titleH), c.Title, can ? (qty > 0 ? NingshaPalette.Brass : NingshaPalette.Ink) : NingshaPalette.Muted);
            float cx = rect.xMax - 112f;
            if (!can) DrawText(new Rect(cx, y, 104f, 26f), "不可带出", NingshaPalette.Muted, GameFont.Small, TextAnchor.MiddleRight);
            else
            {
                if (DrawButton(new Rect(cx, y, 24f, 26f), "-", qty > 0)) SetQty(g, c.Id, qty - 1);
                string buf = extractInputs.TryGetValue(c.Id, out string saved) ? saved : qty.ToString();
                string next = Widgets.TextField(new Rect(cx + 28f, y, 48f, 26f), buf);
                if (next != buf) ParseQty(g, c.Id, next, max);
                if (DrawButton(new Rect(cx + 80f, y, 24f, 26f), "+", qty < max)) SetQty(g, c.Id, qty + 1);
            }
            DrawText(new Rect(x, y + titleH + 2f, w, 22f), $"库存 {max}   单价 {c.Cost}" + (qty > 0 ? $"   小计 {(long)qty * Math.Max(0, c.Cost)}" : string.Empty), qty > 0 ? NingshaPalette.Sand : NingshaPalette.Muted);
        }
        y += titleH + 24f;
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
            RoadPresentation.OpenDecision(g, "空手撤离", "尚未选择任何战利品。继续撤离将放弃本次可选物资。", "确认空手撤离", commit, false);
        else commit();
    }

    //绘制结算总结面板，滚动展示完整结果并关闭。
    private static void DrawSummary(IRoadSession g, Rect r)
    {
        LayoutStage(r, null, NingshaPalette.Muted, true, out Rect body, out Rect footer);
        string text = string.IsNullOrEmpty(g.Outcome) ? "本次潜入已结束。" : g.Outcome;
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
        float btnW = Mathf.Min(160f, footer.width);
        if (DrawButton(new Rect(footer.x + (footer.width - btnW) * 0.5f, footer.y, btnW, footer.height), "关闭结算")) { ClearInput(); g.CloseSummary(); }
    }
}
