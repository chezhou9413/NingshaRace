using System;
using System.Collections.Generic;
using NingshaRaceLib.Zhenni.Bladebearer;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Zhenni.VFX;

//按确定性相位实时生成高速飞散的菱形灵晶与流星火屑，供近战命中、箭矢爆裂与瞬移共用。
internal sealed class ZhenniShardBurst : IDisposable
{
    private readonly Mesh mesh = new() { name = "震尼高速碎晶粒子", hideFlags = HideFlags.HideAndDontSave };
    private readonly List<Vector3> vertices = new(256);
    private readonly List<Vector2> uvs = new(256);
    private readonly List<Color> colors = new(256);
    private readonly List<int> triangles = new(384);
    private readonly MaterialPropertyBlock block = new();
    private readonly BladebearerPart style = new() { particle = true, color = Color.white, additive = 0.15f };

    internal ZhenniShardBurst()
    {
        mesh.MarkDynamic();
    }

    //围绕爆心或沿打击方向扇形喷射菱形碎晶与拖尾火屑，支持地图与预览复用。
    internal void DrawBurst(
        Vector3 origin,
        float dirAngleDeg,
        float spreadDeg,
        int count,
        float radius,
        float age,
        float duration,
        int seed,
        Color primary,
        Color secondary,
        bool immediate)
    {
        if (age < 0f || age >= duration || count <= 0) return;
        vertices.Clear(); uvs.Clear(); colors.Clear(); triangles.Clear();

        float baseRad = dirAngleDeg * Mathf.Deg2Rad;
        float halfSpread = spreadDeg * 0.5f * Mathf.Deg2Rad;

        for (int i = 0; i < count; i++)
        {
            float r0 = Hash(seed, i, 1);
            float r1 = Hash(seed, i, 2);
            float r2 = Hash(seed, i, 3);
            float r3 = Hash(seed, i, 4);

            float life = duration * Mathf.Lerp(0.45f, 1.0f, r0);
            if (age >= life) continue;
            float t = age / life;

            float ang = spreadDeg >= 359f
                ? (i + r1) / count * Mathf.PI * 2f
                : baseRad + (r1 * 2f - 1f) * halfSpread;

            Vector3 dir = new(Mathf.Sin(ang), 0f, Mathf.Cos(ang));
            Vector3 side = new(dir.z, 0f, -dir.x);

            //初速迅猛、空气阻力二次衰减并带微微上升漂移。
            float speed = radius * Mathf.Lerp(1.05f, 2.35f, r2) / Mathf.Max(life, 0.15f);
            float dist = speed * age * (1f - 0.42f * t);
            float sway = (Mathf.Sin(age * (9f + r3 * 6f) + r0 * 6.28f) - Mathf.Sin(r0 * 6.28f)) * 0.055f * radius;
            Vector3 pos = origin + dir * (radius * 0.08f + dist) + side * sway + Vector3.up * (0.04f + 0.08f * t);

            bool isShard = (i % 3) != 0;
            float size = radius * Mathf.Lerp(0.055f, 0.135f, r3 * r3) * (1f - t * 0.58f);
            Vector3 along = dir * (size * (isShard ? Mathf.Lerp(2.2f, 4.2f, 1f - t * 0.6f) : 2.8f));
            Vector3 across = side * (size * (isShard ? 0.48f : 0.34f));

            Color col = Color.Lerp(secondary, primary, Mathf.Clamp01(t * 1.15f + r1 * 0.2f));
            float heat = Mathf.Lerp(2.3f, 0.55f, Mathf.Pow(t, 0.85f));
            col.r *= heat; col.g *= heat; col.b *= heat;
            col.a = Mathf.SmoothStep(0f, 1f, age / 0.022f) * Mathf.Pow(1f - t, 1.15f);

            int n = vertices.Count;
            vertices.Add(pos - across - along);
            vertices.Add(pos - across + along);
            vertices.Add(pos + across + along);
            vertices.Add(pos + across - along);

            float u0 = isShard ? 2f : 0f;
            float u1 = isShard ? 3f : 1f;
            uvs.Add(new Vector2(u0, 0f));
            uvs.Add(new Vector2(u0, 1f));
            uvs.Add(new Vector2(u1, 1f));
            uvs.Add(new Vector2(u1, 0f));

            colors.Add(col); colors.Add(col); colors.Add(col); colors.Add(col);
            triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2);
            triangles.Add(n); triangles.Add(n + 2); triangles.Add(n + 3);
        }

        if (vertices.Count == 0) return;
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();

        Material mat = BladebearerResources.Material(style, false, immediate);
        BladebearerShaderParameters.ApplyParticles(style, Color.white, block, immediate ? mat : null);
        BladebearerRimUnityBloom.Draw(mesh, Matrix4x4.identity, mat, bloom: true, immediate: immediate, block: block);
        block.Clear();
    }

    private static float Hash(int seed, int index, int channel)
    {
        uint v = unchecked((uint)(seed * 747796405 + index * 2891336453u + channel * 668265263));
        v = unchecked(((v >> ((int)(v >> 28) + 4)) ^ v) * 277803737u);
        v ^= v >> 22;
        return (v & 0x00ffffffu) / 16777215f;
    }

    public void Dispose()
    {
        UnityEngine.Object.Destroy(mesh);
    }
}
