using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//管理风蚀铜砂星图的自适应布局、视野交互与节点状态。
public static partial class RoadMapView
{
    private const float BaseNodeSize = 58f, Gap = 12f, MinZoom = 0.55f, MaxZoom = 1.85f, NarrowWidth = 640f, BurstDuration = 0.42f, SlideDuration = 0.18f;
    private static readonly Color NightSky = new(0.098f, 0.169f, 0.196f), Basalt = new(0.149f, 0.114f, 0.098f), OchreGold = new(0.804f, 0.635f, 0.404f);
    private static readonly Color BoneWhite = new(0.945f, 0.875f, 0.749f), Turquoise = new(0.439f, 0.725f, 0.651f), ErosionViolet = new(0.690f, 0.506f, 0.671f), WeatheredInk = new(0.675f, 0.604f, 0.514f);
    private static readonly Dictionary<string, RoadNodeView> NodeById = new();
    private static bool initialized, needsFocus = true, dragging, moved;
    private static Pawn trackedDiver;
    private static IRoadSession trackedGame;
    private static int trackedLayer, minRow, maxRow, rowSpan, laneSpan;
    private static float zoom = 1f, midRow, midLane, stepX = 160f, stepY = 120f, spanX, spanY, revealStartTime, frontierRevealTime = -10f, burstTime = -10f, detailSlideTime = -10f;
    private static Vector2 pan, detailScroll, dragStart, dragLast;
    private static Rect detailBounds;
    private static string trackedFirstId, trackedCurrentId, frontierFromId, selectedId, pressedId, burstNodeId;
    private static Color burstTint = OchreGold;

    //绘制透明地图画布与紧凑石刻详情，窄屏自动切为上下布局。
    public static void Draw(IRoadSession g, Rect r)
    {
        if (g == null || r.width <= 1f || r.height <= 1f) return;
        IReadOnlyList<RoadNodeView> nodes = g.Nodes;
        float now = Time.realtimeSinceStartup;
        SyncSession(g, nodes, now);
        RoadNodeView selected = BuildGraph(nodes, now, out RoadNodeView focus);
        bool narrow = r.width < NarrowWidth && !(r.width >= 520f && r.height < 310f);
        float side = narrow ? Mathf.Min(Mathf.Clamp(r.height * 0.36f, 126f, 240f), r.height * 0.48f)
            : Mathf.Clamp(r.width * 0.26f, Mathf.Min(232f, r.width * 0.285f), 372f);
        Rect canvasRect = narrow ? new Rect(r.x, r.y, r.width, r.height - side - Gap) : new Rect(r.x, r.y, r.width - side - Gap, r.height);
        Rect detailRect = narrow ? new Rect(r.x, canvasRect.yMax + Gap, r.width, side) : new Rect(canvasRect.xMax + Gap, r.y, side, r.height);
        using (new RoadGuiScope())
        {
            if (Event.current.type == EventType.Repaint) detailBounds = RoadSand.ScreenRect(detailRect);
            DrawCanvas(canvasRect, nodes, selected, focus, now);
            DrawDetail(g, detailRect, selectedId != null && NodeById.TryGetValue(selectedId, out RoadNodeView cur) ? cur : selected, narrow, now);
        }
    }

    //检测会话、层数或首节点变化，重置视野与阶段展开计时。
    private static void SyncSession(IRoadSession g, IReadOnlyList<RoadNodeView> nodes, float now)
    {
        string firstId = nodes != null && nodes.Count > 0 ? nodes[0]?.Id : null;
        if (initialized && ReferenceEquals(trackedGame, g) && ReferenceEquals(trackedDiver, g.Diver) && trackedLayer == g.Layer && string.Equals(trackedFirstId, firstId, StringComparison.Ordinal)) return;
        initialized = needsFocus = true; trackedGame = g; trackedDiver = g.Diver; trackedLayer = g.Layer; trackedFirstId = firstId;
        trackedCurrentId = frontierFromId = selectedId = pressedId = burstNodeId = null;
        pan = detailScroll = Vector2.zero; zoom = 1f; dragging = moved = false;
        revealStartTime = detailSlideTime = now; frontierRevealTime = burstTime = -10f;
    }

    //重建节点索引与行列边界，同步同层推进焦点与默认选中项。
    private static RoadNodeView BuildGraph(IReadOnlyList<RoadNodeView> nodes, float now, out RoadNodeView focus)
    {
        NodeById.Clear(); focus = null;
        if (nodes == null || nodes.Count == 0) return null;
        int minR = int.MaxValue, maxR = int.MinValue, minL = int.MaxValue, maxL = int.MinValue;
        RoadNodeView current = null, reachable = null, first = null;
        for (int i = 0; i < nodes.Count; i++)
        {
            RoadNodeView n = nodes[i];
            if (n == null || string.IsNullOrEmpty(n.Id)) continue;
            NodeById[n.Id] = n; first ??= n;
            if (n.Row < minR) minR = n.Row; if (n.Row > maxR) maxR = n.Row;
            if (n.Lane < minL) minL = n.Lane; if (n.Lane > maxL) maxL = n.Lane;
            if (n.Current) current = n; else if (reachable == null && n.Reachable) reachable = n;
        }
        if (first == null) return null;
        minRow = minR; maxRow = maxR; rowSpan = maxR - minR; laneSpan = maxL - minL;
        midRow = (minR + maxR) * 0.5f; midLane = (minL + maxL) * 0.5f;
        focus = current ?? reachable ?? first;
        if (current != null && !string.Equals(trackedCurrentId, current.Id, StringComparison.Ordinal))
        {
            if (trackedCurrentId != null) { frontierFromId = current.Id; frontierRevealTime = now; TriggerBurst(current.Id, OchreGold, now); if (selectedId == current.Id && reachable != null) SelectNode(reachable.Id, now, false); needsFocus = true; }
            trackedCurrentId = current.Id;
        }
        if (!string.IsNullOrEmpty(selectedId) && NodeById.TryGetValue(selectedId, out RoadNodeView cur)) return cur;
        selectedId = focus.Id; detailScroll = Vector2.zero; detailSlideTime = now;
        return focus;
    }

    //按画布宽高和行列跨度自动分配间距，使少量初始节点亦舒展铺开。
    private static void ComputeLayout(Rect view, RoadNodeView focus)
    {
        float usableW = Mathf.Max(200f, view.width - 172f), usableH = Mathf.Max(148f, view.height - 152f);
        float minSX = view.width < 600f ? 136f : 148f, minSY = view.height < 340f ? 100f : 112f;
        stepX = rowSpan <= 0 ? Mathf.Clamp(usableW * 0.28f, minSX, 220f) : rowSpan == 1 ? Mathf.Clamp(usableW / 1.75f, 164f, 320f) : Mathf.Clamp(usableW / Mathf.Min(rowSpan + 0.2f, 5f), minSX, rowSpan == 2 ? 290f : 230f);
        stepY = laneSpan <= 0 ? Mathf.Clamp(usableH * 0.28f, minSY, 170f) : laneSpan == 1 ? Mathf.Clamp(usableH / 1.6f, minSY, 210f) : Mathf.Clamp(usableH / Mathf.Min(laneSpan + 0.15f, 3.9f), minSY, laneSpan == 2 ? 196f : 164f);
        spanX = rowSpan * 0.5f * stepX; spanY = laneSpan * 0.5f * stepY;
        if (!needsFocus || focus == null) return;
        float panX = rowSpan * stepX * zoom <= view.width - 140f ? 0f : (focus.Row < maxRow ? view.width * 0.32f : view.width * 0.5f) - view.width * 0.5f - (focus.Row - midRow) * stepX * zoom;
        float panY = laneSpan * stepY * zoom <= view.height - 120f ? 0f : -(focus.Lane - midLane) * stepY * zoom;
        pan = new Vector2(panX, panY); needsFocus = false;
    }

    //在分组局部坐标内驱动交互，并按连线、节点、铭牌三层绘制透明画布。
    private static void DrawCanvas(Rect rect, IReadOnlyList<RoadNodeView> nodes, RoadNodeView selected, RoadNodeView focus, float now)
    {
        Event evt = Event.current;
        bool repaint = evt != null && evt.type == EventType.Repaint;
        if (focus == null) { if (repaint) { DrawCanvasFrame(rect); DrawEmptyBadge(rect, "暂无路线节点"); } return; }
        Rect view = new(0f, 0f, rect.width, rect.height), resetRect = new(view.width - 42f, view.height - 42f, 32f, 32f);
        ComputeLayout(view, focus); ClampPan(view);
        Widgets.BeginGroup(rect);
        try
        {
            HandleInput(view, resetRect, nodes, now);
            RoadNodeView curSel = selectedId != null && NodeById.TryGetValue(selectedId, out RoadNodeView s) ? s : selected;
            if (repaint) { DrawCanvasFrame(view); DrawEdges(view, nodes, curSel, now); DrawNodes(view, nodes, curSel, now); DrawNameplates(view, nodes, curSel, now); }
            DrawResetButton(resetRect, repaint);
        }
        finally { Widgets.EndGroup(); }
    }

    //处理围绕鼠标滚轮缩放、拖拽平移、双击复位与点选，跨出画布不丢释放。
    private static void HandleInput(Rect view, Rect resetRect, IReadOnlyList<RoadNodeView> nodes, float now)
    {
        Event evt = Event.current;
        if (evt == null) return;
        EventType type = evt.type, raw = evt.rawType;
        Vector2 mouse = evt.mousePosition;
        if (type == EventType.ScrollWheel && view.Contains(mouse) && Mathf.Abs(evt.delta.y) > 0.001f)
        {
            float oldZoom = zoom;
            zoom = Mathf.Clamp(zoom * (1f - Mathf.Clamp(evt.delta.y, -3f, 3f) * 0.055f), MinZoom, MaxZoom);
            pan += (mouse - view.center - pan) * (1f - zoom / oldZoom); ClampPan(view); evt.Use();
        }
        else if (type == EventType.MouseDown && (evt.button == 0 || evt.button == 2) && view.Contains(mouse) && !resetRect.Contains(mouse))
        {
            string hit = evt.button == 0 ? HitTestNode(view, nodes, mouse) : null;
            if (evt.button == 0 && evt.clickCount >= 2 && hit == null) { RoadSand.ClickAtPointer(); ResetCamera(); evt.Use(); return; }
            dragging = true; moved = false; dragStart = dragLast = mouse; pressedId = hit; evt.Use();
        }
        else if (dragging && (type == EventType.MouseDrag || raw == EventType.MouseDrag))
        {
            if ((mouse - dragStart).sqrMagnitude > 25f) moved = true;
            if (moved) { pan += mouse - dragLast; ClampPan(view); }
            dragLast = mouse; if (type == EventType.MouseDrag) evt.Use();
        }
        else if (dragging && (type == EventType.MouseUp || raw == EventType.MouseUp))
        {
            if (type == EventType.MouseUp && !moved && pressedId != null && view.Contains(mouse) && HitTestNode(view, nodes, mouse) == pressedId)
            {
                RoadSand.ClickAtPointer();
                if (NodeById.TryGetValue(pressedId, out RoadNodeView picked)) TriggerBurst(picked.Id, NodeAccent(picked), now);
                SelectNode(pressedId, now, true);
                evt.Use();
            }
            else if (moved && type == EventType.MouseUp) evt.Use();
            dragging = moved = false; pressedId = null;
        }
    }

    //按局部坐标命中检测节点并返回稳定标识。
    private static string HitTestNode(Rect view, IReadOnlyList<RoadNodeView> nodes, Vector2 mouse)
    {
        float half = BaseNodeSize * 0.54f * zoom;
        for (int i = nodes.Count - 1; i >= 0; i--)
        {
            RoadNodeView n = nodes[i]; if (n == null || string.IsNullOrEmpty(n.Id)) continue;
            Vector2 p = NodePos(view, n); if (Mathf.Abs(mouse.x - p.x) <= half && Mathf.Abs(mouse.y - p.y) <= half) return n.Id;
        }
        return null;
    }

    //从旧节点详情的边缘起沙，再显示新节点的资料。
    private static void SelectNode(string id, float now, bool playAudio)
    {
        if (selectedId == id) return;
        RoadSand.Depart(detailBounds);
        selectedId = id;
        detailScroll = Vector2.zero;
        detailSlideTime = now;
        if (playAudio) RoadAudio.Play(RoadCue.Turn);
    }

    //响应复位按钮或空白画布上的双击。
    private static void ResetCamera() { zoom = 1f; needsFocus = true; dragging = moved = false; pressedId = null; RoadAudio.Play(RoadCue.Turn); }
    private static void TriggerBurst(string id, Color tint, float now) { burstNodeId = id; burstTint = tint; burstTime = now; }
    private static Vector2 NodePos(Rect v, RoadNodeView n) => new Vector2(v.width * 0.5f + pan.x + (n.Row - midRow) * stepX * zoom, v.height * 0.5f + pan.y + (n.Lane - midLane) * stepY * zoom);
    private static void ClampPan(Rect r) { float mx = spanX * zoom + r.width * 0.36f, my = spanY * zoom + r.height * 0.36f; pan = new Vector2(Mathf.Clamp(pan.x, -mx, mx), Mathf.Clamp(pan.y, -my, my)); }
}
