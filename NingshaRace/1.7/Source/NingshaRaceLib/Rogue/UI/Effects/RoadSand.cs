using System;
using Brutal.ImGuiApi;
using UnityEngine;
using UnityStubs.Gui;
using Verse;

namespace NingshaRaceLib.Rogue;

//点击扬沙和退场沙流跨窗口绘制，切换页面时保持运动连续。
internal static class RoadSand
{
    //起点和范围使用屏幕比例，调整窗口大小时跟随对应位置。
    private struct Emission
    {
        internal Rect Bounds;
        internal float Started;
        internal int Seed;
    }

    private static readonly Emission[] clicks = new Emission[5], departures = new Emission[5];
    private static int clickCount, departureCount, sequence;
    private static readonly System.WeakReference<Game> owner = new(null);

    //把滚动区、分组或窗口内的矩形变换为整个游戏界面的逻辑坐标。
    internal static Rect ScreenRect(Rect local)
    {
        var backend = GuiBackend.Current;
        var min = backend.GuiToDevicePoint(local.min) / Prefs.UIScale;
        var max = backend.GuiToDevicePoint(local.max) / Prefs.UIScale;
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    //鼠标激活取真实落点，键盘激活取控件中心。
    internal static void Click(Rect local)
    {
        Event input = Event.current;
        Vector2 p = local.center;
        if (input != null && (input.rawType is EventType.MouseUp or EventType.MouseDown) && local.Contains(input.mousePosition))
            p = input.mousePosition;
        RecordClick(ScreenRect(new Rect(p, Vector2.zero)).position);
    }

    //从画布直接命中或原版菜单回调取得当前指针位置。
    internal static void ClickAtPointer() => RecordClick(Verse.UI.MousePositionOnUIInverted);

    //分别保留点击和退场的容量，连续操作不会挤掉窗口留下的沙流。
    private static void RecordClick(Vector2 screenPoint)
    {
        BindCurrentGame();
        Add(clicks, ref clickCount, new Rect(screenPoint, Vector2.zero));
    }

    //从旧面板的上下边缘卷起黄沙，叠放的全屏面板同时关闭时只留一层。
    internal static void Depart(Rect screenArea)
    {
        float w = Verse.UI.screenWidth, h = Verse.UI.screenHeight;
        float x = Mathf.Max(0f, screenArea.xMin), y = Mathf.Max(0f, screenArea.yMin);
        float right = Mathf.Min(w, screenArea.xMax), bottom = Mathf.Min(h, screenArea.yMax);
        if (right <= x || bottom <= y) return;
        BindCurrentGame();
        Rect area = Rect.MinMaxRect(x, y, right, bottom);
        Rect unit = Normalize(area);
        for (int i = departureCount - 1; i >= 0; --i)
        {
            if (Time.realtimeSinceStartup - departures[i].Started > 0.06f) break;
            if (departures[i].Bounds == unit) return;
        }
        Add(departures, ref departureCount, area);
    }

    //只在有反馈时向前景提交几何，不建立窗口或接收地图事件。
    internal static void Draw()
    {
        if (Event.current.type != EventType.Repaint || clickCount + departureCount == 0) return;
        BindCurrentGame();
        if (clickCount + departureCount == 0) return;
        RoadSandCanvas canvas = new(ImGui.GetMainViewport());
        float now = Time.realtimeSinceStartup;
        DrawActive(ref canvas, departures, ref departureCount, true, now);
        DrawActive(ref canvas, clicks, ref clickCount, false, now);
        canvas.Flush();
    }

    //在绘制过程中紧凑保留仍可见的发射记录。
    private static void DrawActive(ref RoadSandCanvas canvas, Emission[] buffer, ref int count, bool departure, float now)
    {
        int visible = 0;
        for (int i = 0; i < count; ++i)
        {
            Emission e = buffer[i];
            float age = now - e.Started;
            if (age >= (departure ? RoadSandPlume.DepartureDuration : RoadSandPlume.ClickDuration)) continue;
            buffer[visible++] = e;
            float w = Verse.UI.screenWidth, h = Verse.UI.screenHeight;
            Rect r = new(e.Bounds.x * w, e.Bounds.y * h, e.Bounds.width * w, e.Bounds.height * h);
            if (departure) RoadSandPlume.DrawDeparture(ref canvas, r, age, e.Seed);
            else
            {
                canvas.DrawPulse(r.center, age);
                RoadSandPlume.DrawClick(ref canvas, r.center, age, e.Seed);
            }
        }
        count = visible;
    }

    //映射到比例坐标，点触的宽高保持为零。
    private static Rect Normalize(Rect r) => new(r.x / Verse.UI.screenWidth, r.y / Verse.UI.screenHeight,
        r.width / Verse.UI.screenWidth, r.height / Verse.UI.screenHeight);

    //操作密集时优先显示最近的反馈。
    private static void Add(Emission[] buffer, ref int count, Rect area)
    {
        if (count == buffer.Length)
        {
            count--;
            Array.Copy(buffer, 1, buffer, 0, count);
        }
        sequence = (sequence + 73) & 511;
        buffer[count++] = new Emission { Bounds = Normalize(area), Started = Time.realtimeSinceStartup, Seed = sequence };
    }

    //同一存档退回殖民地时保留触点，切换存档则清空。
    private static void BindCurrentGame()
    {
        if (owner.TryGetTarget(out Game previous) && ReferenceEquals(previous, Current.Game)) return;
        owner.SetTarget(Current.Game);
        clickCount = departureCount = 0;
    }
}
