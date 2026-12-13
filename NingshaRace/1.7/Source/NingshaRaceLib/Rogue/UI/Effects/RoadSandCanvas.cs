using System;
using Brutal.ImGuiApi;
using UnityEngine;
using UnityStubs.Gui;
using Verse;
using float2 = Brutal.Numerics.float2;

namespace NingshaRaceLib.Rogue;

//窗内的风沙沿用原版裁剪，跨窗口的点击和退场效果提交到前景层。
internal struct RoadSandCanvas
{
    //只在主线程重绘时顺序填充，每个绘制阶段结束前提交余下的三角形。
    private static readonly GuiVertex[] Batch = new GuiVertex[1536];
    private static readonly Vector2[] Rim =
    {
        new(1f, 0f), new(0.74f, 0.66f), new(0.08f, 1f), new(-0.64f, 0.75f),
        new(-1f, 0f), new(-0.78f, -0.61f), new(-0.16f, -1f), new(0.65f, -0.8f)
    };
    private int count;
    private readonly ImDrawListPtr list;
    private readonly float2 origin;
    private readonly float scale;

    //同一帧的反馈共用主视口与界面缩放。
    internal RoadSandCanvas(ImGuiViewportPtr viewport)
    {
        count = 0;
        list = ImGui.GetForegroundDrawList(viewport);
        origin = viewport.Pos;
        scale = Prefs.UIScale;
    }

    //沙尘中心饱满，边缘透明。把不同宽高和斜率的尘团叠成不规则沙带。
    internal void Puff(Vector2 center, float rx, float ry, float slope, Color color, float opacity)
    {
        if (opacity < 0.004f) return;
        if (count + Rim.Length * 3 > Batch.Length) Flush();
        color.a = opacity;
        Color32 core = color, edge = core;
        edge.a = 0;
        Vector2 prev = center + new Vector2(rx, rx * slope);
        for (int i = 1; i <= Rim.Length; i++)
        {
            Vector2 dir = Rim[i % Rim.Length];
            float dx = dir.x * rx;
            Vector2 next = center + new Vector2(dx, dir.y * ry + dx * slope);
            Vertex(center, core);
            Vertex(prev, edge);
            Vertex(next, edge);
            prev = next;
        }
    }

    //沙粒的迎风端受光，背风端沿速度方向渐隐，近景颗粒有更明显的体积。
    internal void Grain(Vector2 p, Vector2 travel, float size, Color color, float opacity)
    {
        if (opacity < 0.008f) return;
        if (count + 6 > Batch.Length) Flush();
        color.a = opacity;
        Color32 lit = color, tail = lit;
        tail.a = 0;
        //接近抛物线顶点时缩短拖尾，仍保留砂砾本身的宽度。
        float length = travel.magnitude;
        Vector2 direction = length < 0.01f ? Vector2.right : travel / length;
        float radius = Mathf.Max(0.65f, size);
        Vector2 across = new Vector2(-direction.y, direction.x) * radius;
        Vector2 a = p - across, b = p + across;
        Vertex(a, lit);
        Vertex(p + direction * radius * 0.82f, lit);
        Vertex(b, lit);
        Vertex(b, lit);
        Vertex(p - direction * Mathf.Max(length, radius), tail);
        Vertex(a, lit);
    }

    //缓存逻辑坐标，缩放由对应的绘制层统一处理。
    private void Vertex(Vector2 p, Color32 color)
    {
        Batch[count].position = p;
        Batch[count].color = color;
        count++;
    }

    //与原版无贴图三角形共用白像素，前景只预留实际写入的顶点数。
    internal void Flush()
    {
        if (count == 0) return;
        if (list.IsNull())
        {
            GuiBackend.Current.DrawPrimitives(GL.TRIANGLES, Batch.AsSpan(0, count), null, false);
        }
        else
        {
            float2 uv = ImGui.GetFontTexUvWhitePixel();
            list.PrimReserve(count, count);
            for (int i = 0; i < count; i++)
            {
                Color32 c = Batch[i].color;
                list.PrimVtx(Point(Batch[i].position), uv, new ImColor8(c.r, c.g, c.b, c.a));
            }
        }
        count = 0;
    }

    //沙粒起势时在指尖短暂露出两段暖白弧光。
    internal void DrawPulse(Vector2 center, float age)
    {
        if (age >= 0.16f) return;
        float t = age / 0.16f, fade = (1f - t) * (1f - t);
        float radius = 4f + 13f * (1f - fade);
        var color = new ImColor8(255, 229, 173, (byte)(172f * fade));
        float start = 0.31f + t * 0.25f, step = (Mathf.PI - 2f * start) / 8f;
        Vector2 prev = new Vector2(Mathf.Cos(start), Mathf.Sin(start)) * radius;
        for (int i = 1; i <= 8; i++)
        {
            float a = start + step * i;
            Vector2 next = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            list.AddLine(Point(center + prev), Point(center + next), color, scale);
            list.AddLine(Point(center - prev), Point(center - next), color, scale);
            prev = next;
        }
    }

    //与原版界面共享设备像素坐标。
    private float2 Point(Vector2 p) => new(origin.X + p.x * scale, origin.Y + p.y * scale);
}
