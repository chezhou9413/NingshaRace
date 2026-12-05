using Brutal.ImGuiApi;
using UnityEngine;
using Verse;
using float2 = Brutal.Numerics.float2;

namespace NingshaRaceLib.Rogue;

//把屏幕逻辑坐标的沙粒提交给当前帧的前景绘制列表，粒子本身没有输入区域。
internal readonly struct RoadSandCanvas
{
    private readonly ImDrawListPtr list;
    private readonly float2 origin;
    private readonly float scale;

    //同一帧的所有粒子共用主视口与界面缩放。
    internal RoadSandCanvas(ImGuiViewportPtr viewport)
    {
        list = ImGui.GetForegroundDrawList(viewport);
        origin = viewport.Pos;
        scale = Prefs.UIScale;
    }

    //将一粒沙画成顺着运动方向拉伸的棱片。
    internal void Grain(Vector2 pos, float radius, float stretch, float angleRadians, Color tint)
    {
        if (tint.a <= 0f || radius <= 0f) return;
        float dx = Mathf.Cos(angleRadians) * radius, dy = Mathf.Sin(angleRadians) * radius;
        Vector2 along = new(dx * stretch, dy * stretch);
        Vector2 across = new(-dy, dx);
        list.AddQuadFilled(Point(pos - along), Point(pos - across), Point(pos + along), Point(pos + across), Pigment(tint));
    }

    //将细沙轨迹压成一笔顺风的细线。
    internal void Streak(Vector2 start, Vector2 end, float width, Color tint)
    {
        if (tint.a <= 0f || width <= 0f) return;
        list.AddLine(Point(start), Point(end), Pigment(tint), width * scale);
    }

    //与原版界面共享设备像素坐标。
    private float2 Point(Vector2 p) => new(origin.X + p.x * scale, origin.Y + p.y * scale);

    //量化颜色与淡出透明度，交给原生混合。
    private static ImColor8 Pigment(Color tint)
    {
        Color32 rgba = tint;
        return new ImColor8(rgba.r, rgba.g, rgba.b, rgba.a);
    }
}
