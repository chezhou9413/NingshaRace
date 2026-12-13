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
    private static readonly Dictionary<string, float> LabelWidths = new();
    private static int dragButton;
    private static string hoverId;
    private static bool initialized, needsFocus = true, dragging, moved;
    private static Pawn trackedDiver;
    private static IRoadSession trackedGame;
    private static int trackedLayer, minRow, maxRow, rowSpan, laneSpan;
    private static float zoom = 1f, midRow, midLane, stepX = 160f, stepY = 120f, spanX, spanY, revealStartTime, frontierRevealTime = -10f, burstTime = -10f, detailSlideTime = -10f;
    private static Vector2 pan, detailScroll, dragStart, dragLast;
    private static IReadOnlyList<RoadNodeView> indexed;
    private static RoadNodeView cachedFocus;
    private static string trackedFirstId, trackedCurrentId, frontierFromId, selectedId, pressedId, burstNodeId;
    private static Color burstTint = OchreGold;

    //绘制可缩放的路线画布，节点详情由独立窗口显示。
    public static void Draw(IRoadSession g, Rect r)
    {
        if (g == null || r.width <= 1f || r.height <= 1f) return;
        IReadOnlyList<RoadNodeView> nodes = g.Nodes;
        float now = Time.realtimeSinceStartup;
        SyncSession(g, nodes, now);
        RoadNodeView selected = BuildGraph(nodes, now, out RoadNodeView focus);
        using (new RoadGuiScope())
        {
            float barHeight = Mathf.Max(40f, RoadUiStyle.LineHeight() + 16f);
            Rect canvas = new(r.x, r.y, r.width, r.height - barHeight - 6f);
            DrawCanvas(canvas, nodes, selected, focus, now);
            DrawTools(g as RoadGame, new Rect(r.x, canvas.yMax + 6f, r.width, barHeight));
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
        if (ReferenceEquals(indexed, nodes) && cachedFocus != null)
        {
            focus = cachedFocus;
            return selectedId != null && NodeById.TryGetValue(selectedId, out var chosen) ? chosen : focus;
        }
        indexed = nodes;
        cachedFocus = null;
        NodeById.Clear();
        LabelWidths.Clear();
        focus = null;
        if (nodes == null || nodes.Count == 0) return null;
        int minR = int.MaxValue, maxR = int.MinValue, minL = int.MaxValue, maxL = int.MinValue;
        RoadNodeView current = null, reachable = null, first = null;
        for (int i = 0; i < nodes.Count; i++)
        {
            RoadNodeView n = nodes[i];
            if (n == null || string.IsNullOrEmpty(n.Id)) continue;
            NodeById[n.Id] = n;
            LabelWidths[n.Id] = RoadUiStyle.CalcWidth(TextOrDash(n.Title), GameFont.Tiny) + 18f;
            first ??= n;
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
        cachedFocus = focus;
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
        //最小缩放下铭牌仍按实际字号显示，给相邻两条路线留出间隙。
        stepY = Mathf.Max(stepY, BaseNodeSize + 4f + (RoadUiStyle.LineHeight(GameFont.Tiny) + 11f) / MinZoom);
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
        if (focus == null) { if (repaint) { DrawCanvasFrame(rect); DrawEmptyBadge(rect, RoadText.Get("Ningsha_NodeMap_MapView_01")); } return; }
        Rect view = new(0f, 0f, rect.width, rect.height);
        ComputeLayout(view, focus); ClampPan(view);
        Widgets.BeginGroup(rect);
        try
        {
            hoverId = Mouse.IsOver(view) && !moved ? HitTestNode(view, nodes, evt.mousePosition, now) : null;
            HandleInput(view, now);
            RoadNodeView curSel = selectedId != null && NodeById.TryGetValue(selectedId, out RoadNodeView s) ? s : selected;
            if (repaint) { DrawCanvasFrame(view); DrawEdges(view, nodes, curSel, now); DrawNodes(view, nodes, curSel, now); DrawNameplates(view, nodes, curSel, now); }
        }
        finally { Widgets.EndGroup(); }
    }

    //处理围绕鼠标滚轮缩放、拖拽平移、双击复位与点选，跨出画布不丢释放。
    private static void HandleInput(Rect view, float now)
    {
        Event evt = Event.current;
        Vector2 mouse = evt.mousePosition;
        bool inside = Mouse.IsOver(view);
        if (evt.type == EventType.ScrollWheel && inside && Mathf.Abs(evt.delta.y) > 0.001f)
        {
            if (!dragging) ZoomAt(mouse - view.center, zoom * Mathf.Pow(1.06f, -Mathf.Clamp(evt.delta.y, -3f, 3f)));
            evt.Use();
        }
        else if (evt.type == EventType.MouseDown && inside && evt.button is 0 or 2)
        {
            if (evt.button == 0 && evt.clickCount >= 2 && hoverId == null)
            {
                RoadSand.ClickAtPointer();
                ResetCamera();
            }
            else
            {
                dragButton = evt.button;
                dragging = true;
                moved = false;
                dragStart = dragLast = mouse;
                pressedId = dragButton == 0 ? hoverId : null;
            }
            evt.Use();
        }
        else if (dragging && evt.type == EventType.MouseDrag && evt.button == dragButton)
        {
            if ((mouse - dragStart).sqrMagnitude > 25f) moved = true;
            if (moved)
            {
                pan += mouse - dragLast;
                dragLast = mouse;
                ClampPan(view);
            }
            evt.Use();
        }
        else if (dragging && evt.rawType == EventType.MouseUp && evt.button == dragButton)
        {
            bool click = evt.type == EventType.MouseUp && inside && !moved && dragButton == 0 &&
                pressedId != null && hoverId == pressedId && (mouse - dragStart).sqrMagnitude <= 25f;
            string id = pressedId;
            dragging = moved = false;
            pressedId = null;
            if (evt.type == EventType.MouseUp) evt.Use();
            if (!click || !NodeById.TryGetValue(id, out var picked)) return;
            if (!picked.Reachable)
            {
                RoadVisuals.Notice(UnreachableTooltip(picked));
                return;
            }
            RoadSand.ClickAtPointer();
            TriggerBurst(id, NodeAccent(picked), now);
            SelectNode(id, now, true);
            detailScroll = Vector2.zero;
            detailSlideTime = now;
            Find.WindowStack.Add(new Dialog_RoadNode(trackedGame, picked));
        }
        else if (dragging && evt.type == EventType.Repaint && !Input.GetMouseButton(dragButton))
        {
            //失焦或弹窗截获松开事件时结束拖动。
            dragging = moved = false;
            pressedId = null;
        }
    }

    //滚轮围绕鼠标缩放，工具栏围绕画布中心缩放。
    private static void ZoomAt(Vector2 pivot, float target)
    {
        float next = Mathf.Clamp(target, MinZoom, MaxZoom);
        pan += (pivot - pan) * (1f - next / zoom);
        zoom = next;
    }

    //图标、连接处和铭牌共同响应，尚未显现的节点不接受点击。
    private static string HitTestNode(Rect view, IReadOnlyList<RoadNodeView> nodes, Vector2 mouse, float now)
    {
        for (int i = nodes.Count - 1; i >= 0; i--)
        {
            var node = nodes[i];
            if (node == null || string.IsNullOrEmpty(node.Id) || NodeRevealProgress(node, now) < 0.12f) continue;
            Vector2 pos = NodePos(view, node);
            float half = BaseNodeSize * .5f * zoom;
            if (Mathf.Abs(mouse.x - pos.x) <= half + 2f && mouse.y >= pos.y - half - 2f &&
                mouse.y <= pos.y + half + 4f * zoom) return node.Id;
            if (Nameplate(node, pos).Contains(mouse)) return node.Id;
        }
        return null;
    }

    //布局和命中共用同一块铭牌，缩小时不侵入相邻节点。
    private static Rect Nameplate(RoadNodeView node, Vector2 pos)
    {
        float w = Mathf.Clamp(LabelWidths[node.Id], 48f, stepX * zoom - 10f);
        return new Rect(pos.x - w * .5f, pos.y + (BaseNodeSize * .5f + 4f) * zoom,
            w, RoadUiStyle.LineHeight(GameFont.Tiny) + 5f);
    }

    //切换当前节点并重置详情的滚动位置。
    private static void SelectNode(string id, float now, bool playAudio)
    {
        if (selectedId == id) return;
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
