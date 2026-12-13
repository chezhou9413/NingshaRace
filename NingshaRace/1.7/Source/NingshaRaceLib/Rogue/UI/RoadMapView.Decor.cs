using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//连接曲线和节点栏只读取本局缓存，交互时再展开具体列表。
public static partial class RoadMapView
{
    //三次贝塞尔，首尾水平切线与路线前进方向一致。
    private static Vector2 Curve(Vector2 a, Vector2 b, float t)
    {
        float q = 1f - t;
        float mid = (a.x + b.x) * .5f;
        return q * q * q * a + 3f * q * q * t * new Vector2(mid, a.y)
            + 3f * q * t * t * new Vector2(mid, b.y) + t * t * t * b;
    }

    //每条边固定少量采样，未连通路径用间隔线段绘制。
    private static void DrawCurve(Vector2 a, Vector2 b, float reveal, bool active, bool linked, Color accent)
    {
        var color = RoadUiStyle.WithAlpha(active ? accent : linked ? OchreGold : WeatheredInk, active ? .92f : linked ? .76f : .42f);
        const int segments = 12;
        Vector2 previous = a;
        for (int i = 1; i <= segments; i++)
        {
            var next = Curve(a, b, reveal * i / segments);
            if (active || linked || i % 2 != 0) Widgets.DrawLine(previous, next, color, Mathf.Clamp(zoom * (active ? 2.5f : 1.6f), 1f, 3.6f));
            previous = next;
        }
    }

    //工具栏独立于可拖动画布，滚轮与按键不会穿透到下方节点。
    private static void DrawTools(RoadGame game, Rect bar)
    {
        float h = bar.height - 4f, y = bar.y + 2f;
        float middleW = Mathf.Max(82f, RoadUiStyle.CalcWidth("185%") + 24f);
        Rect plus = new(bar.xMax - h, y, h, h);
        Rect reset = new(plus.x - 5f - middleW, y, middleW, h);
        Rect minus = new(reset.x - h - 5f, y, h, h);
        int percent = Mathf.RoundToInt(zoom * 100f);
        if (RoadUiStyle.DrawButton(minus, "−", zoom > MinZoom, tooltip: RoadText.Get("Ningsha_NodeMap_ZoomOut")))
            ZoomAt(Vector2.zero, zoom / 1.2f);
        if (RoadUiStyle.DrawButton(reset, percent + "%", tooltip: string.Format(RoadText.Get("Ningsha_NodeMap_Reset"), percent)))
            ResetCamera();
        if (RoadUiStyle.DrawButton(plus, "+", zoom < MaxZoom, tooltip: RoadText.Get("Ningsha_NodeMap_ZoomIn")))
            ZoomAt(Vector2.zero, zoom * 1.2f);

        float x = bar.x;
        int count = game?.RelicCount ?? 0;
        int slots = Mathf.Clamp((int)((minus.x - x - 12f) / (h + 5f)), 0, 6);
        int visible = count > slots ? Mathf.Max(0, slots - 1) : count;
        for (int i = 0; i < Mathf.Min(slots, count); i++)
        {
            Rect cell = new(x, y, h, h);
            bool more = i >= visible;
            var def = more ? null : game.RelicAt(i);
            string tip = more ? RoadText.Get("Ningsha_NodeMap_AllRelics") : def.label + "\n" + def.description;
            if (RoadUiStyle.DrawIconButton(cell, def?.uiIcon, more ? "+" + (count - visible) : null,
                accent: OchreGold, tooltip: tip, font: GameFont.Tiny))
                RoadPresentation.OpenInspector(game, RoadInspectTab.Relics);
            x += h + 5f;
        }
        string hint = RoadText.Get("Ningsha_NodeMap_PanHint");
        float available = minus.x - x - 20f;
        if (available >= RoadUiStyle.CalcWidth(hint, GameFont.Tiny))
            RoadUiStyle.DrawLabel(new Rect(x + 6f, y, available, h), hint, WeatheredInk, GameFont.Tiny);
    }
}
