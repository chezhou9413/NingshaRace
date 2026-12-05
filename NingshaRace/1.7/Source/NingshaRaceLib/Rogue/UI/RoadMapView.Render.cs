using System;
using System.Collections.Generic;
using NingshaRaceLib.UI.Motion;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//绘制星图连线、节点印章、暗底铭牌与石刻详情面板。
public static partial class RoadMapView
{
    //分两层绘制路线：底层暗刻虚线，顶层已走、选中与流光可达边。
    private static void DrawEdges(Rect view, IReadOnlyList<RoadNodeView> nodes, RoadNodeView selected, float now)
    {
        float trimBase = BaseNodeSize * 0.56f * zoom;
        for (int pass = 0; pass < 2; pass++)
        for (int i = 0; i < nodes.Count; i++)
        {
            RoadNodeView from = nodes[i];
            if (from?.Next == null) continue;
            Vector2 p1 = NodePos(view, from);
            for (int j = 0; j < from.Next.Count; j++)
            {
                if (from.Next[j] is not string nextId || !NodeById.TryGetValue(nextId, out RoadNodeView to)) continue;
                bool active = from.Current && to.Reachable, visited = from.Visited && (to.Visited || to.Current), linked = selected != null && (from.Id == selected.Id || to.Id == selected.Id);
                if ((pass == 1) != (active || visited || linked)) continue;
                float reveal = EdgeRevealProgress(from, to, now);
                Vector2 p2 = NodePos(view, to), delta = p2 - p1; float dist = delta.magnitude;
                if (reveal <= 0.001f || dist <= 4f) continue;
                Vector2 dir = delta / dist; float trim = Mathf.Min(trimBase, dist * 0.36f);
                Vector2 a = p1 + dir * trim, b = p2 - dir * trim, end = Vector2.Lerp(a, b, reveal);
                Color accent = IsSpring(to) ? Turquoise : ErosionViolet;
                if (active) { Widgets.DrawLine(a, end, RoadUiStyle.WithAlpha(Basalt, 0.74f), Mathf.Clamp(4.8f * zoom, 3f, 6.2f)); Widgets.DrawLine(a, end, RoadUiStyle.WithAlpha(accent, 0.92f), Mathf.Clamp(2.5f * zoom, 1.8f, 3.6f)); if (reveal > 0.95f) DrawReachableFlow(a, b, accent, now, i * 0.27f + j * 0.41f); }
                else if (visited || linked) { Widgets.DrawLine(a, end, RoadUiStyle.WithAlpha(Basalt, 0.56f), Mathf.Clamp(3.6f * zoom, 2.4f, 4.8f)); Widgets.DrawLine(a, end, RoadUiStyle.WithAlpha(OchreGold, linked && !visited ? 0.84f : 0.74f), Mathf.Clamp(1.9f * zoom, 1.4f, 2.8f)); }
                else DrawDashedLine(a, end);
                if (reveal < 0.98f) RoadAtmosphere.Bloom(end, 11f * zoom, active ? accent : OchreGold, 0.55f * (1f - reveal * 0.35f));
            }
        }
    }

    //绘制节点印章、当前铜金罗盘方向标、悬停聚焦与选中铜印脉冲。
    private static void DrawNodes(Rect view, IReadOnlyList<RoadNodeView> nodes, RoadNodeView selected, float now)
    {
        Vector2 mouse = Event.current.mousePosition; bool inView = view.Contains(mouse) && !(dragging && moved);
        Texture2D haloTex = RoadVisuals.GetIcon("UI/Rogue/Atlas/Halo");
        for (int i = 0; i < nodes.Count; i++)
        {
            RoadNodeView n = nodes[i]; if (n == null || string.IsNullOrEmpty(n.Id)) continue;
            float reveal = NodeRevealProgress(n, now); if (reveal <= 0.01f) continue;
            Vector2 pos = NodePos(view, n); float size = BaseNodeSize * zoom * (0.88f + 0.12f * reveal);
            Rect box = new(pos.x - size * 0.5f, pos.y - size * 0.5f, size, size);
            if (!view.ExpandedBy(size + 42f).Overlaps(box)) continue;
            bool isSel = selected != null && n.Id == selected.Id, isHover = inView && box.Contains(mouse);
            float hoverT = NingshaUiMotion.Hover("road.map.node." + n.Id, isHover), pulse = 0.5f + 0.5f * Mathf.Sin(now * 3.1f + n.Row * 0.7f + n.Lane * 1.1f);
            Color accent = NodeAccent(n);
            if (n.Current) { RoadAtmosphere.Bloom(pos, size * 1.06f, OchreGold, (0.30f + 0.08f * pulse) * reveal); if (haloTex != null) RoadUiStyle.DrawIcon(new Rect(pos.x - size * 0.82f, pos.y - size * 0.82f, size * 1.64f, size * 1.64f), haloTex, RoadUiStyle.WithAlpha(OchreGold, 0.24f * reveal)); DrawCompassTicks(pos, size * 0.5f, reveal); }
            else if (n.Reachable) RoadAtmosphere.Bloom(pos, size * (0.86f + 0.18f * hoverT), accent, (0.24f + 0.12f * pulse + 0.18f * hoverT) * reveal);
            else if (isSel || hoverT > 0.02f) RoadAtmosphere.Bloom(pos, size * 0.78f, OchreGold, Mathf.Max(isSel ? 0.22f : 0f, 0.18f * hoverT) * reveal);
            Widgets.DrawBoxSolid(new Rect(box.x, box.y + 2.5f * zoom, box.width, box.height), RoadUiStyle.WithAlpha(Basalt, 0.52f * reveal));
            Color fill = n.Current ? Color.Lerp(Basalt, OchreGold, 0.14f) : n.Reachable ? Color.Lerp(Basalt, accent, 0.12f) : n.Visited ? Color.Lerp(Basalt, OchreGold, 0.07f) : Color.Lerp(Basalt, NightSky, 0.26f);
            Color rim = n.Reachable ? Color.Lerp(accent, BoneWhite, 0.2f * pulse + 0.32f * hoverT) : n.Current ? Color.Lerp(OchreGold, BoneWhite, 0.18f * hoverT) : n.Visited ? Color.Lerp(OchreGold, BoneWhite, 0.25f * hoverT) : Color.Lerp(WeatheredInk, OchreGold, 0.45f * hoverT);
            RoadUiStyle.DrawBox(box, RoadUiStyle.WithAlpha(fill, (n.Current ? 0.94f : n.Reachable ? 0.92f : n.Visited ? 0.86f : 0.78f) * reveal), RoadUiStyle.WithAlpha(rim, (n.Current || n.Reachable ? 1f : n.Visited ? 0.62f + 0.28f * hoverT : 0.44f + 0.34f * hoverT) * reveal), n.Current || n.Reachable ? 2.4f : n.Visited ? 1.5f : 1.1f);
            Widgets.DrawBoxSolid(new Rect(box.x + 2f, box.y + 1.5f, box.width - 4f, 1f), RoadUiStyle.WithAlpha(BoneWhite, (n.Current || n.Reachable ? 0.26f : 0.10f) * reveal));
            if (n.Current || n.Reachable || n.Visited) RoadUiStyle.DrawBox(box.ContractedBy(3.5f * zoom), Color.clear, RoadUiStyle.WithAlpha(rim, 0.24f * reveal), 1f);
            if (n.Visited && !n.Current) Widgets.DrawBoxSolid(new Rect(box.xMax - 7f * zoom, box.y + 3.5f * zoom, 3.5f * zoom, 3.5f * zoom), RoadUiStyle.WithAlpha(OchreGold, 0.82f * reveal));
            Color iconTint = n.Current || n.Reachable || isSel ? RoadUiStyle.WithAlpha(Color.white, reveal) : n.Visited ? RoadUiStyle.WithAlpha(Color.Lerp(BoneWhite, OchreGold, 0.28f), 0.82f * reveal) : RoadUiStyle.WithAlpha(WeatheredInk, (0.56f + 0.28f * hoverT) * reveal);
            DrawNodeIcon(box.ContractedBy(Mathf.Lerp(9f, 7f, hoverT) * zoom), n, iconTint);
            if (n.Current) DrawCompassCrown(pos, box.y, now, reveal);
            if (isSel) DrawCornerReticle(box.ExpandedBy(4.5f * zoom), RoadUiStyle.WithAlpha(n.Reachable ? accent : OchreGold, 0.94f * reveal), 8f * zoom, 1.8f);
            else if (hoverT > 0.02f) DrawCornerReticle(box.ExpandedBy(Mathf.Lerp(9f, 4f, hoverT) * zoom), RoadUiStyle.WithAlpha(BoneWhite, 0.86f * hoverT * reveal), 7f * zoom, 1.5f);
            if (burstNodeId == n.Id) { float bp = (now - burstTime) / BurstDuration; if (bp >= 0f && bp < 1f) RoadAtmosphere.Burst(pos, size * 1.42f, bp, burstTint); }
            if (isHover) TooltipHandler.TipRegion(box, BuildNodeTooltip(n));
        }
    }

    //独立置顶绘制带暗底托板的节点铭牌，杜绝连线穿过无底文字。
    private static void DrawNameplates(Rect view, IReadOnlyList<RoadNodeView> nodes, RoadNodeView selected, float now)
    {
        Vector2 mouse = Event.current.mousePosition; bool inView = view.Contains(mouse) && !(dragging && moved);
        float plaqueH = RoadUiStyle.LineHeight(GameFont.Tiny) + 5f, maxW = Mathf.Max(84f, stepX * zoom - 14f);
        for (int i = 0; i < nodes.Count; i++)
        {
            RoadNodeView n = nodes[i]; if (n == null || string.IsNullOrEmpty(n.Id)) continue;
            float reveal = NodeRevealProgress(n, now); if (reveal <= 0.05f) continue;
            Vector2 pos = NodePos(view, n); float half = BaseNodeSize * 0.5f * zoom * (0.88f + 0.12f * reveal);
            bool isSel = selected != null && n.Id == selected.Id, isHover = inView && Mathf.Abs(mouse.x - pos.x) <= half && Mathf.Abs(mouse.y - pos.y) <= half;
            if (zoom < 0.62f && !isSel && !isHover && !n.Current && !n.Reachable) continue;
            string title = TextOrDash(n.Title); float w = Mathf.Clamp(RoadUiStyle.CalcWidth(title, GameFont.Tiny) + 16f, 48f, maxW);
            Rect plaque = new(pos.x - w * 0.5f, pos.y + half + 4f * zoom, w, plaqueH);
            if (!view.ExpandedBy(24f).Overlaps(plaque)) continue;
            Color accent = NodeAccent(n), textC = isSel || isHover || n.Current || n.Reachable ? BoneWhite : n.Visited ? Color.Lerp(BoneWhite, WeatheredInk, 0.3f) : WeatheredInk;
            RoadUiStyle.DrawBox(plaque, RoadUiStyle.WithAlpha(Basalt, (isSel || isHover || n.Current || n.Reachable ? 0.88f : 0.76f) * reveal), RoadUiStyle.WithAlpha(accent, (isSel || isHover ? 0.86f : n.Current || n.Reachable ? 0.62f : 0.34f) * reveal), 1f);
            Widgets.DrawBoxSolid(new Rect(pos.x - 8f, plaque.y, 16f, 1.5f), RoadUiStyle.WithAlpha(accent, (isSel ? 0.95f : 0.65f) * reveal));
            RoadUiStyle.DrawLabel(plaque.ContractedBy(4f, 0f), title, RoadUiStyle.WithAlpha(textC, reveal), font: GameFont.Tiny, anchor: TextAnchor.MiddleCenter, wordWrap: false);
        }
    }

    //绘制紧凑石刻详情面板、小幅滑入动效与单次确认行动钮。
    private static void DrawDetail(IRoadSession g, Rect rect, RoadNodeView node, bool narrow, float now)
    {
        bool repaint = Event.current != null && Event.current.type == EventType.Repaint;
        Color accent = node != null ? NodeAccent(node) : OchreGold;
        if (repaint) { RoadUiStyle.DrawBox(rect, RoadUiStyle.WithAlpha(Basalt, 0.88f), RoadUiStyle.WithAlpha(OchreGold, 0.54f), 1f); RoadUiStyle.DrawBox(rect.ContractedBy(3f), Color.clear, RoadUiStyle.WithAlpha(OchreGold, 0.16f), 1f); Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, 2.5f), RoadUiStyle.WithAlpha(accent, 0.92f)); Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.y + 3.5f, rect.width - 2f, 1f), RoadUiStyle.WithAlpha(BoneWhite, 0.16f)); DrawCornerReticle(rect.ContractedBy(2f), RoadUiStyle.WithAlpha(OchreGold, 0.52f), 10f, 1.2f); }
        Rect inner = rect.ContractedBy(narrow ? 11f : 14f);
        if (node == null) { if (repaint) RoadUiStyle.DrawLabel(inner, "请选择地图上的节点", WeatheredInk, font: GameFont.Small, anchor: TextAnchor.MiddleCenter, wordWrap: true); return; }
        float btnH = narrow ? 34f : 36f, viewW = Mathf.Max(72f, inner.width - 16f), titleW = Mathf.Max(40f, viewW - 56f);
        Rect scrollOut = new(inner.x, inner.y, inner.width, Mathf.Max(28f, inner.height - btnH - 14f)), btnRect = new(inner.x, inner.yMax - btnH, inner.width, btnH);
        string title = TextOrDash(node.Title), diff = TextOrDash(node.Difficulty), reward = TextOrDash(node.Reward), desc = TextOrDash(node.Description);
        float titleH = Mathf.Max(RoadUiStyle.LineHeight(GameFont.Medium), RoadUiStyle.CalcHeight(title, titleW, GameFont.Medium)), subH = RoadUiStyle.LineHeight(GameFont.Tiny) + 2f, headerH = Mathf.Max(46f, titleH + subH + 2f);
        float keyW = Mathf.Max(42f, RoadUiStyle.CalcWidth("报酬", GameFont.Small) + 10f), valW = Mathf.Max(40f, viewW - keyW - 20f);
        float diffH = Mathf.Max(RoadUiStyle.LineHeight(GameFont.Small), RoadUiStyle.CalcHeight(diff, valW, GameFont.Small)), rewH = Mathf.Max(RoadUiStyle.LineHeight(GameFont.Small), RoadUiStyle.CalcHeight(reward, valW, GameFont.Small));
        float metaH = diffH + rewH + 20f, descH = Mathf.Max(RoadUiStyle.LineHeight(GameFont.Small), RoadUiStyle.CalcHeight(desc, viewW, GameFont.Small)) + 6f;
        float slideT = EaseOutCubic(Mathf.Clamp01((now - detailSlideTime) / SlideDuration)), sx = narrow ? 0f : (1f - slideT) * 12f, sy = narrow ? (1f - slideT) * 10f : 0f, fade = 0.42f + 0.58f * slideT;
        Widgets.BeginScrollView(scrollOut, ref detailScroll, new Rect(0f, 0f, viewW, headerH + metaH + descH + 34f));
        try
        {
            if (repaint)
            {
                Rect iconBox = new(sx, sy, 46f, 46f);
                if (node.Current || node.Reachable) RoadAtmosphere.Bloom(iconBox.center, 34f, accent, 0.24f * fade);
                RoadUiStyle.DrawBox(iconBox, RoadUiStyle.WithAlpha(Basalt, 0.94f * fade), RoadUiStyle.WithAlpha(accent, (node.Reachable || node.Current ? 0.92f : 0.52f) * fade), node.Reachable || node.Current ? 1.8f : 1f);
                DrawNodeIcon(iconBox.ContractedBy(7f), node, RoadUiStyle.WithAlpha(Color.white, fade));
                RoadUiStyle.DrawLabel(new Rect(sx + 56f, sy, titleW, titleH), title, RoadUiStyle.WithAlpha(BoneWhite, fade), font: GameFont.Medium, anchor: TextAnchor.UpperLeft, wordWrap: true);
                RoadUiStyle.DrawLabel(new Rect(sx + 56f, sy + titleH + 2f, titleW, subH), $"{StatusTag(node)} · {KindLabel(node.Kind)}", RoadUiStyle.WithAlpha(accent, fade), font: GameFont.Tiny, anchor: TextAnchor.MiddleLeft, wordWrap: false);
                float y = sy + headerH + 8f; RoadUiStyle.DrawDivider(new Rect(sx, y, viewW, 2f)); y += 10f;
                RoadUiStyle.DrawBox(new Rect(sx, y, viewW, metaH), RoadUiStyle.WithAlpha(Color.Lerp(Basalt, NightSky, 0.32f), 0.76f * fade), RoadUiStyle.WithAlpha(OchreGold, 0.34f * fade), 1f);
                Widgets.DrawBoxSolid(new Rect(sx, y, 2.5f, metaH), RoadUiStyle.WithAlpha(accent, 0.85f * fade));
                RoadUiStyle.DrawLabel(new Rect(sx + 10f, y + 7f, keyW, diffH), "难度", RoadUiStyle.WithAlpha(WeatheredInk, fade), font: GameFont.Small, anchor: TextAnchor.UpperLeft, wordWrap: false);
                RoadUiStyle.DrawLabel(new Rect(sx + 10f + keyW, y + 7f, valW, diffH), diff, RoadUiStyle.WithAlpha(BoneWhite, fade), font: GameFont.Small, anchor: TextAnchor.UpperLeft, wordWrap: true);
                RoadUiStyle.DrawLabel(new Rect(sx + 10f, y + 13f + diffH, keyW, rewH), "报酬", RoadUiStyle.WithAlpha(WeatheredInk, fade), font: GameFont.Small, anchor: TextAnchor.UpperLeft, wordWrap: false);
                RoadUiStyle.DrawLabel(new Rect(sx + 10f + keyW, y + 13f + diffH, valW, rewH), reward, RoadUiStyle.WithAlpha(Color.Lerp(BoneWhite, OchreGold, 0.28f), fade), font: GameFont.Small, anchor: TextAnchor.UpperLeft, wordWrap: true);
                RoadUiStyle.DrawLabel(new Rect(sx, y + metaH + 10f, viewW, descH), desc, RoadUiStyle.WithAlpha(Color.Lerp(BoneWhite, WeatheredInk, 0.16f), fade), font: GameFont.Small, anchor: TextAnchor.UpperLeft, wordWrap: true);
            }
        }
        finally { Widgets.EndScrollView(); }
        if (repaint) RoadUiStyle.DrawDivider(new Rect(inner.x, btnRect.y - 7f, inner.width, 2f));
        if (node.Reachable) { if (RoadUiStyle.DrawButton(btnRect, IsSpring(node) ? "步入泉畔" : "启程前往", enabled: true, active: true, accent: accent, tooltip: $"前往 {title}（{KindLabel(node.Kind)}）", font: GameFont.Small)) { TriggerBurst(node.Id, accent, now); g.EnterNode(node.Id); } return; }
        RoadUiStyle.DrawButton(btnRect, UnreachableReason(node), enabled: false, active: false, accent: WeatheredInk, tooltip: UnreachableTooltip(node), font: GameFont.Small);
    }

    //绘制角落重置视野图标钮，悬停展示当前实时缩放提示。
    private static void DrawResetButton(Rect rect, bool repaint)
    {
        bool canHit = !(dragging && moved), hover = canHit && Event.current != null && rect.Contains(Event.current.mousePosition);
        if (repaint) { float t = NingshaUiMotion.Hover("road.map.reset", hover); if (t > 0.02f) RoadAtmosphere.Bloom(rect.center, 22f, OchreGold, 0.24f * t); RoadUiStyle.DrawBox(rect, RoadUiStyle.WithAlpha(Basalt, 0.84f), RoadUiStyle.WithAlpha(Color.Lerp(OchreGold, BoneWhite, 0.4f * t), 0.52f + 0.42f * t), 1f); Texture2D icon = RoadVisuals.GetIcon("UI/Rogue/Route"); if (icon != null) RoadUiStyle.DrawIcon(rect.ContractedBy(6f), icon, Color.Lerp(OchreGold, BoneWhite, 0.5f * t)); if (hover) TooltipHandler.TipRegion(rect, $"重置视野 · 缩放 {Mathf.RoundToInt(zoom * 100f)}%（双击空白亦可复位）"); }
        if (canHit && Widgets.ButtonInvisible(rect))
        {
            RoadSand.Click(rect);
            ResetCamera();
        }
    }

    //绘制可达边指引流光、暗刻虚线与铜刻罗盘装饰元素。
    private static void DrawReachableFlow(Vector2 a, Vector2 b, Color accent, float now, float seed) { for (int k = 0; k < 2; k++) { float p = Mathf.Repeat(now * 0.52f + k * 0.5f + seed, 1f), fade = Mathf.Sin(p * Mathf.PI); Widgets.DrawLine(Vector2.Lerp(a, b, Mathf.Max(0f, p - 0.14f)), Vector2.Lerp(a, b, p), RoadUiStyle.WithAlpha(BoneWhite, 0.88f * fade), Mathf.Clamp(2.2f * zoom, 1.5f, 3.2f)); RoadAtmosphere.Bloom(Vector2.Lerp(a, b, p), 13f * zoom, accent, 0.58f * fade); } }
    private static void DrawDashedLine(Vector2 a, Vector2 b) { float len = (b - a).magnitude, step = Mathf.Max(10f, 15f * zoom), dash = step * 0.54f; for (float d = 0f; d < len; d += step) { Vector2 s = Vector2.Lerp(a, b, d / len), e = Vector2.Lerp(a, b, Mathf.Min(1f, (d + dash) / len)); Widgets.DrawLine(s, e, RoadUiStyle.WithAlpha(Basalt, 0.45f), Mathf.Clamp(2.8f * zoom, 2f, 3.6f)); Widgets.DrawLine(s, e, RoadUiStyle.WithAlpha(WeatheredInk, 0.52f), Mathf.Clamp(1.3f * zoom, 1f, 2f)); } }
    private static void DrawCompassTicks(Vector2 p, float rad, float a) { float l = 6f * zoom, o = rad + 3f * zoom; Color c = RoadUiStyle.WithAlpha(OchreGold, 0.86f * a); Widgets.DrawLine(new Vector2(p.x - o - l, p.y), new Vector2(p.x - o, p.y), c, 1.6f); Widgets.DrawLine(new Vector2(p.x + o, p.y), new Vector2(p.x + o + l, p.y), c, 1.6f); Widgets.DrawLine(new Vector2(p.x, p.y - o - l), new Vector2(p.x, p.y - o), c, 1.6f); Widgets.DrawLine(new Vector2(p.x, p.y + o), new Vector2(p.x, p.y + o + l), c, 1.6f); }
    private static void DrawCompassCrown(Vector2 pos, float boxY, float now, float a) { float h = Mathf.Clamp(10f * zoom, 7f, 14f), dh = h / 5f, topY = boxY - Mathf.Max(8f, 9f * zoom) - h + Mathf.Sin(now * 3.5f) * 2.2f * zoom; for (int s = 0; s < 5; s++) { float w = Mathf.Max(2f, h * 1.45f * (1f - s / 5f)); Widgets.DrawBoxSolid(new Rect(pos.x - w * 0.5f - 1f, topY + s * dh - 0.5f, w + 2f, dh + 1.5f), RoadUiStyle.WithAlpha(Basalt, 0.72f * a)); Widgets.DrawBoxSolid(new Rect(pos.x - w * 0.5f, topY + s * dh, w, dh + 0.6f), RoadUiStyle.WithAlpha(s == 0 ? BoneWhite : OchreGold, a)); } }
    private static void DrawCornerReticle(Rect r, Color c, float len, float t) { Widgets.DrawBoxSolid(new Rect(r.x, r.y, len, t), c); Widgets.DrawBoxSolid(new Rect(r.x, r.y, t, len), c); Widgets.DrawBoxSolid(new Rect(r.xMax - len, r.y, len, t), c); Widgets.DrawBoxSolid(new Rect(r.xMax - t, r.y, t, len), c); Widgets.DrawBoxSolid(new Rect(r.x, r.yMax - t, len, t), c); Widgets.DrawBoxSolid(new Rect(r.x, r.yMax - len, t, len), c); Widgets.DrawBoxSolid(new Rect(r.xMax - len, r.yMax - t, len, t), c); Widgets.DrawBoxSolid(new Rect(r.xMax - t, r.yMax - len, t, len), c); }
    private static void DrawCanvasFrame(Rect r) { DrawCornerReticle(r.ContractedBy(4f), RoadUiStyle.WithAlpha(OchreGold, 0.42f), 16f, 1.5f); Widgets.DrawBoxSolid(new Rect(r.center.x - 16f, r.y + 4f, 32f, 1f), RoadUiStyle.WithAlpha(OchreGold, 0.22f)); Widgets.DrawBoxSolid(new Rect(r.center.x - 16f, r.yMax - 5f, 32f, 1f), RoadUiStyle.WithAlpha(OchreGold, 0.22f)); }
    private static void DrawEmptyBadge(Rect r, string text) { Rect b = new(r.center.x - 96f, r.center.y - 20f, 192f, 40f); RoadUiStyle.DrawBox(b, RoadUiStyle.WithAlpha(Basalt, 0.84f), RoadUiStyle.WithAlpha(OchreGold, 0.45f), 1f); RoadUiStyle.DrawLabel(b, text, WeatheredInk, font: GameFont.Small, anchor: TextAnchor.MiddleCenter, wordWrap: true); }
    //节点自定义图标优先，其次使用节点类型的图标。
    private static void DrawNodeIcon(Rect rect, RoadNodeView node, Color tint)
    {
        var icon = RoadVisuals.GetIcon(node.Icon, FallbackIcon(node.Kind));
        if (icon != null) RoadUiStyle.DrawIcon(rect, icon, tint);
        else RoadUiStyle.DrawLabel(rect, KindLabel(node.Kind).Substring(0, 1), tint, font: GameFont.Small, anchor: TextAnchor.MiddleCenter, wordWrap: false);
    }

    //计算展开进度、节点配色、类型文案、不可达原因与真实数据提示。
    private static float EdgeRevealProgress(RoadNodeView from, RoadNodeView to, float now) { float baseT = EaseOutCubic(Mathf.Clamp01((now - revealStartTime - Mathf.Min((from.Row - minRow) * 0.09f, 0.72f)) / 0.26f)); return from.Id == frontierFromId && to.Reachable ? Mathf.Min(baseT, EaseOutCubic(Mathf.Clamp01((now - frontierRevealTime) / 0.34f))) : baseT; }
    private static float NodeRevealProgress(RoadNodeView n, float now) => EaseOutCubic(Mathf.Clamp01((now - revealStartTime - Mathf.Min((n.Row - minRow) * 0.09f, 0.72f)) / 0.22f));
    private static Color NodeAccent(RoadNodeView n) => n.Current ? OchreGold : n.Reachable ? (IsSpring(n) ? Turquoise : ErosionViolet) : n.Visited ? OchreGold : WeatheredInk;
    private static bool IsSpring(RoadNodeView n) => string.Equals(n.Kind, "spring", StringComparison.OrdinalIgnoreCase);
    private static string StatusTag(RoadNodeView n) => n.Current ? "当前位置" : n.Reachable ? "可前往" : n.Visited ? "已踏足" : "尚未连通";
    private static string KindLabel(string k) => k switch
    {
        "battle" => "常规作战", "elite" => "精英作战", "boss" => "首领作战", "final" => "关底作战",
        "spring" => "休整泉畔", "event" => "沙隙事件", "ritual" => "古道祭礼", "shop" => "行商交易",
        "reward" => "遗珍拾取", _ => TextOrDash(k)
    };
    private static string FallbackIcon(string k) => k switch
    {
        "battle" or "elite" => "UI/Rogue/Battle", "boss" or "final" => "UI/Rogue/Final",
        "spring" => "UI/Rogue/Spring", "event" => "UI/Rogue/Route", "ritual" => "UI/Rogue/Strategy",
        "shop" => "UI/Rogue/Extraction", "reward" => "UI/Rogue/Relic",
        _ => "UI/Rogue/Route"
    };
    private static string UnreachableReason(RoadNodeView n) => n.Current ? "当前所在节点" : n.Visited ? "已探索节点" : "当前不可到达";
    private static string UnreachableTooltip(RoadNodeView n) => n.Current ? "队伍正停驻于此，请选择相连的可达路线。" : n.Visited ? "该节点已完成探索，无法折返。" : "未与当前位置连通，需沿可达路径推进。";
    private static string BuildNodeTooltip(RoadNodeView n) => $"{TextOrDash(n.Title)} · {StatusTag(n)}\n类型：{KindLabel(n.Kind)}\n难度：{TextOrDash(n.Difficulty)}  报酬：{TextOrDash(n.Reward)}";
    private static float EaseOutCubic(float t) { float u = 1f - t; return 1f - u * u * u; }
    private static string TextOrDash(string s) => string.IsNullOrWhiteSpace(s) ? "—" : s;
}
