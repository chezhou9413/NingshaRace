using System;
using System.Collections.Generic;
using UnityEngine;

namespace NingshaRaceLib.Zhenni.VFX;

//程序化构建震尼系列专用 3D 立体特效网格，替代单一平面卡片以提供真实轮廓、菲涅尔与层次感。
internal static class ZhenniVfxMeshes
{
    private static Mesh shockwaveRing;
    private static Mesh plumeDome;
    private static Mesh blastSpikes;
    private static Mesh machCone;
    private static Mesh crossSlash;
    private static Mesh phaseRift;
    private static Mesh groundDisc;

    internal static Mesh ShockwaveRing => shockwaveRing ??= BuildShockwaveRing();
    internal static Mesh PlumeDome => plumeDome ??= BuildPlumeDome();
    internal static Mesh BlastSpikes => blastSpikes ??= BuildBlastSpikes();
    internal static Mesh MachCone => machCone ??= BuildMachCone();
    internal static Mesh CrossSlash => crossSlash ??= BuildCrossSlash();
    internal static Mesh PhaseRift => phaseRift ??= BuildPhaseRift();
    internal static Mesh GroundDisc => groundDisc ??= BuildGroundDisc();

    //56 段倒角立体冲击波环：中嵴微微隆起形成 3D 波浪裙边，UV.x 径向、UV.y 环周无缝。
    private static Mesh BuildShockwaveRing()
    {
        const int segs = 56;
        float[] radii = { 0.42f, 0.70f, 1.00f };
        float[] heights = { 0.01f, 0.11f, 0.00f };
        float[] uVals = { 0.00f, 0.56f, 1.00f };

        int rings = radii.Length;
        int stride = segs + 1;
        var verts = new Vector3[rings * stride];
        var norms = new Vector3[rings * stride];
        var uvs = new Vector2[rings * stride];
        var cols = new Color[rings * stride];
        var tris = new int[(rings - 1) * segs * 6];

        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s <= segs; s++)
            {
                float frac = s / (float)segs;
                float ang = frac * Mathf.PI * 2f;
                float c = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                int idx = r * stride + s;
                verts[idx] = new Vector3(c * radii[r], heights[r], sn * radii[r]);
                Vector3 n = r == 0 ? new Vector3(-c * 0.45f, 0.89f, -sn * 0.45f)
                    : r == 1 ? Vector3.up
                    : new Vector3(c * 0.52f, 0.85f, sn * 0.52f);
                norms[idx] = n.normalized;
                uvs[idx] = new Vector2(uVals[r], frac);
                cols[idx] = Color.white;
            }
        }

        int t = 0;
        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < segs; s++)
            {
                int a = r * stride + s;
                int b = a + stride;
                tris[t++] = a; tris[t++] = b; tris[t++] = b + 1;
                tris[t++] = a; tris[t++] = b + 1; tris[t++] = a + 1;
            }
        }

        return FinalizeMesh("震尼立体冲击环", verts, norms, uvs, cols, tris, new Bounds(Vector3.zero, new Vector3(2.4f, 0.5f, 2.4f)));
    }

    //立体七瓣浮雕爆焰穹顶：半球轮廓带有机花瓣起伏，俯视角可借法线产生真实体积菲涅尔光边。
    private static Mesh BuildPlumeDome()
    {
        const int segs = 36;
        const int stacks = 10;
        int stride = segs + 1;
        var verts = new Vector3[(stacks + 1) * stride];
        var norms = new Vector3[(stacks + 1) * stride];
        var uvs = new Vector2[(stacks + 1) * stride];
        var cols = new Color[(stacks + 1) * stride];
        var tris = new int[stacks * segs * 6];

        for (int j = 0; j <= stacks; j++)
        {
            float v = j / (float)stacks;
            float phi = v * Mathf.PI * 0.5f; // 0=赤道底座, pi/2=穹顶顶点
            float cosPhi = Mathf.Cos(phi);
            float sinPhi = Mathf.Sin(phi);
            for (int s = 0; s <= segs; s++)
            {
                float u = s / (float)segs;
                float theta = u * Mathf.PI * 2f;
                float flute = 1.0f + (0.11f * Mathf.Sin(theta * 7f + phi * 2.1f) + 0.05f * Mathf.Cos(theta * 11f - phi * 1.4f)) * cosPhi;
                float rad = cosPhi * flute;
                int idx = j * stride + s;
                Vector3 pos = new Vector3(Mathf.Cos(theta) * rad, sinPhi * 0.78f * (0.94f + 0.06f * flute), Mathf.Sin(theta) * rad);
                verts[idx] = pos;
                norms[idx] = new Vector3(Mathf.Cos(theta) * cosPhi, Mathf.Max(0.08f, sinPhi), Mathf.Sin(theta) * cosPhi).normalized;
                uvs[idx] = new Vector2(u, v);
                cols[idx] = Color.white;
            }
        }

        int t = 0;
        for (int j = 0; j < stacks; j++)
        {
            for (int s = 0; s < segs; s++)
            {
                int a = j * stride + s;
                int b = a + stride;
                tris[t++] = a; tris[t++] = a + 1; tris[t++] = b + 1;
                tris[t++] = a; tris[t++] = b + 1; tris[t++] = b;
            }
        }

        return FinalizeMesh("震尼立体爆焰穹顶", verts, norms, uvs, cols, tris, new Bounds(Vector3.zero, new Vector3(2.6f, 1.4f, 2.6f)));
    }

    //14 枚立体弯曲放射剑芒冠：双层错落菱形脊截面，提供爆炸与重击的尖锐爆发轮廓。
    private static Mesh BuildBlastSpikes()
    {
        const int count = 14;
        const int steps = 4;
        var verts = new List<Vector3>(count * (steps + 1) * 3);
        var norms = new List<Vector3>(count * (steps + 1) * 3);
        var uvs = new List<Vector2>(count * (steps + 1) * 3);
        var cols = new List<Color>(count * (steps + 1) * 3);
        var tris = new List<int>(count * steps * 12);

        for (int b = 0; b < count; b++)
        {
            bool primary = (b & 1) == 0;
            float seed = ((b * 37 + 13) % count) / (float)count;
            float baseAngle = (b + (seed - 0.5f) * 0.32f) / count * Mathf.PI * 2f;
            float length = primary ? Mathf.Lerp(0.88f, 1.12f, seed) : Mathf.Lerp(0.56f, 0.78f, seed);
            float maxHalfWidth = primary ? 0.135f : 0.095f;
            float curl = (primary ? 0.16f : -0.14f) * (0.7f + 0.5f * seed);
            float elevation = primary ? 0.24f : 0.14f;
            Color bladeColor = new Color(seed, primary ? 1f : 0.78f, 1f, 1f);

            int start = verts.Count;
            for (int st = 0; st <= steps; st++)
            {
                float along = st / (float)steps;
                float ang = baseAngle + curl * along * along;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                Vector3 side = new Vector3(-dir.z, 0f, dir.x);
                float r = Mathf.Lerp(0.10f, length, along);
                float y = Mathf.Sin(along * Mathf.PI * 0.72f) * elevation;
                float hw = maxHalfWidth * Mathf.Sin(Mathf.Clamp01(along * 0.92f + 0.06f) * Mathf.PI) * (1f - along * 0.45f);
                float ridge = hw * 0.65f;

                Vector3 center = dir * r + Vector3.up * y;
                verts.Add(center - side * hw);
                verts.Add(center + Vector3.up * ridge);
                verts.Add(center + side * hw);

                norms.Add((-side * 0.45f + Vector3.up * 0.89f).normalized);
                norms.Add(Vector3.up);
                norms.Add((side * 0.45f + Vector3.up * 0.89f).normalized);

                uvs.Add(new Vector2(0f, along));
                uvs.Add(new Vector2(0.5f, along));
                uvs.Add(new Vector2(1f, along));

                cols.Add(bladeColor);
                cols.Add(bladeColor);
                cols.Add(bladeColor);
            }

            for (int st = 0; st < steps; st++)
            {
                int row0 = start + st * 3;
                int row1 = row0 + 3;
                tris.Add(row0); tris.Add(row1); tris.Add(row1 + 1);
                tris.Add(row0); tris.Add(row1 + 1); tris.Add(row0 + 1);
                tris.Add(row0 + 1); tris.Add(row1 + 1); tris.Add(row1 + 2);
                tris.Add(row0 + 1); tris.Add(row1 + 2); tris.Add(row0 + 2);
            }
        }

        return FinalizeMesh("震尼立体放射尖刺冠", verts.ToArray(), norms.ToArray(), uvs.ToArray(), cols.ToArray(), tris.ToArray(),
            new Bounds(Vector3.zero, new Vector3(2.8f, 0.8f, 2.8f)));
    }

    //沿 +Z 朝向的 3D 镂空音爆锥壳：略微压扁 Y 轴以贴合俯视角，外壁带 8 瓣超音速风压折皱。
    private static Mesh BuildMachCone()
    {
        const int segs = 32;
        const int rings = 5;
        int stride = segs + 1;
        var verts = new Vector3[rings * stride];
        var norms = new Vector3[rings * stride];
        var uvs = new Vector2[rings * stride];
        var cols = new Color[rings * stride];
        var tris = new int[(rings - 1) * segs * 6];

        for (int r = 0; r < rings; r++)
        {
            float along = r / (float)(rings - 1); // 0=锥尖(+Z), 1=锥裙(-Z)
            float z = Mathf.Lerp(0.50f, -0.58f, along);
            float baseRadius = Mathf.Lerp(0.08f, 0.64f, Mathf.Pow(along, 0.78f));
            for (int s = 0; s <= segs; s++)
            {
                float u = s / (float)segs;
                float ang = u * Mathf.PI * 2f;
                float ripple = 1.0f + 0.07f * Mathf.Sin(ang * 8f) * along;
                float rx = baseRadius * ripple;
                float ry = baseRadius * 0.42f * ripple;
                float c = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                int idx = r * stride + s;
                verts[idx] = new Vector3(c * rx, sn * ry, z);
                norms[idx] = new Vector3(c, sn * 1.4f, 0.35f).normalized;
                uvs[idx] = new Vector2(u, along);
                cols[idx] = Color.white;
            }
        }

        int t = 0;
        for (int r = 0; r < rings - 1; r++)
        {
            for (int s = 0; s < segs; s++)
            {
                int a = r * stride + s;
                int b = a + stride;
                tris[t++] = a; tris[t++] = b; tris[t++] = b + 1;
                tris[t++] = a; tris[t++] = b + 1; tris[t++] = a + 1;
            }
        }

        return FinalizeMesh("震尼立体音爆锥壳", verts, norms, uvs, cols, tris, new Bounds(Vector3.zero, new Vector3(1.8f, 1.0f, 1.8f)));
    }

    //立体十字斩击闪光：底面星芒盘（color.g=0）+ 两道修长 3D 菱形锐刃（color.g=1）形成清晰劈斩轮廓。
    private static Mesh BuildCrossSlash()
    {
        var verts = new List<Vector3>(36);
        var norms = new List<Vector3>(36);
        var uvs = new List<Vector2>(36);
        var cols = new List<Color>(36);
        var tris = new List<int>(64);

        //底面星芒盘（color.g = 0 -> 极坐标星芒 + 瞬时反差圈）。
        AddQuad(verts, norms, uvs, cols, tris, 0.72f, 0.72f, 0.0f, new Color(0.85f, 0f, 1f, 1f));
        //主斩击斜向长锋刃（color.g = 1 -> 墨黑外框 + 紫电刃身 + 炽白中脊）。
        AddSlashBlade(verts, norms, uvs, cols, tris, Vector3.right, Vector3.forward, 1.38f, 0.19f, 0.06f, new Color(1f, 1f, 1f, 1f));
        //垂直交叉尖刃。
        AddSlashBlade(verts, norms, uvs, cols, tris, Vector3.forward, Vector3.right, 0.88f, 0.12f, 0.05f, new Color(0.95f, 1f, 1f, 1f));

        return FinalizeMesh("震尼立体十字斩光", verts.ToArray(), norms.ToArray(), uvs.ToArray(), cols.ToArray(), tris.ToArray(),
            new Bounds(Vector3.zero, new Vector3(3.0f, 0.4f, 2.2f)));
    }

    //立体空间裂隙梭形网格：中脊隆起，供瞬移裂口与死亡空间撕裂使用。
    private static Mesh BuildPhaseRift()
    {
        const int segs = 12;
        var verts = new Vector3[(segs + 1) * 3];
        var norms = new Vector3[(segs + 1) * 3];
        var uvs = new Vector2[(segs + 1) * 3];
        var cols = new Color[(segs + 1) * 3];
        var tris = new int[segs * 12];

        for (int i = 0; i <= segs; i++)
        {
            float v = i / (float)segs;
            float z = (v - 0.5f) * 2.0f;
            float env = Mathf.Sin(v * Mathf.PI);
            float hw = 0.46f * (0.25f + 0.75f * env);
            int row = i * 3;
            verts[row] = new Vector3(-hw, 0f, z);
            verts[row + 1] = new Vector3(0f, 0.08f * env, z);
            verts[row + 2] = new Vector3(hw, 0f, z);
            norms[row] = new Vector3(-0.35f, 0.93f, 0f);
            norms[row + 1] = Vector3.up;
            norms[row + 2] = new Vector3(0.35f, 0.93f, 0f);
            uvs[row] = new Vector2(0f, v);
            uvs[row + 1] = new Vector2(0.5f, v);
            uvs[row + 2] = new Vector2(1f, v);
            cols[row] = cols[row + 1] = cols[row + 2] = Color.white;
        }

        int t = 0;
        for (int i = 0; i < segs; i++)
        {
            int a = i * 3, b = a + 3;
            tris[t++] = a; tris[t++] = b; tris[t++] = b + 1;
            tris[t++] = a; tris[t++] = b + 1; tris[t++] = a + 1;
            tris[t++] = a + 1; tris[t++] = b + 1; tris[t++] = b + 2;
            tris[t++] = a + 1; tris[t++] = b + 2; tris[t++] = a + 2;
        }

        return FinalizeMesh("震尼空间裂隙梭", verts, norms, uvs, cols, tris, new Bounds(Vector3.zero, new Vector3(1.4f, 0.3f, 2.4f)));
    }

    //细分地面圆盘：供地裂纹、震尼几何铭文环与蓄力魔阵使用。
    private static Mesh BuildGroundDisc()
    {
        const int grid = 4;
        int stride = grid + 1;
        var verts = new Vector3[stride * stride];
        var norms = new Vector3[stride * stride];
        var uvs = new Vector2[stride * stride];
        var cols = new Color[stride * stride];
        var tris = new int[grid * grid * 6];

        for (int z = 0; z <= grid; z++)
        {
            for (int x = 0; x <= grid; x++)
            {
                float u = x / (float)grid, v = z / (float)grid;
                int idx = z * stride + x;
                verts[idx] = new Vector3((u - 0.5f) * 2f, 0f, (v - 0.5f) * 2f);
                norms[idx] = Vector3.up;
                uvs[idx] = new Vector2(u, v);
                cols[idx] = Color.white;
            }
        }

        int t = 0;
        for (int z = 0; z < grid; z++)
        {
            for (int x = 0; x < grid; x++)
            {
                int a = z * stride + x, b = a + stride;
                tris[t++] = a; tris[t++] = b; tris[t++] = b + 1;
                tris[t++] = a; tris[t++] = b + 1; tris[t++] = a + 1;
            }
        }

        return FinalizeMesh("震尼地效铭文盘", verts, norms, uvs, cols, tris, new Bounds(Vector3.zero, new Vector3(2.4f, 0.2f, 2.4f)));
    }

    private static void AddQuad(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<Color> cols, List<int> tris,
        float hx, float hz, float y, Color color)
    {
        int n = verts.Count;
        verts.Add(new Vector3(-hx, y, -hz)); verts.Add(new Vector3(-hx, y, hz));
        verts.Add(new Vector3(hx, y, hz)); verts.Add(new Vector3(hx, y, -hz));
        for (int i = 0; i < 4; i++) { norms.Add(Vector3.up); cols.Add(color); }
        uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(0f, 1f));
        uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(1f, 0f));
        tris.Add(n); tris.Add(n + 1); tris.Add(n + 2);
        tris.Add(n); tris.Add(n + 2); tris.Add(n + 3);
    }

    private static void AddSlashBlade(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<Color> cols, List<int> tris,
        Vector3 axis, Vector3 side, float halfLen, float halfWidth, float ridgeY, Color color)
    {
        const int segs = 4;
        int start = verts.Count;
        for (int i = 0; i <= segs; i++)
        {
            float along = i / (float)segs;
            float env = Mathf.Sin(along * Mathf.PI);
            Vector3 center = axis * ((along - 0.5f) * 2f * halfLen);
            float hw = halfWidth * (0.12f + 0.88f * env);
            verts.Add(center - side * hw);
            verts.Add(center + Vector3.up * (ridgeY * env));
            verts.Add(center + side * hw);
            norms.Add(Vector3.up); norms.Add(Vector3.up); norms.Add(Vector3.up);
            uvs.Add(new Vector2(0f, along));
            uvs.Add(new Vector2(0.5f, along));
            uvs.Add(new Vector2(1f, along));
            cols.Add(color); cols.Add(color); cols.Add(color);
        }
        for (int i = 0; i < segs; i++)
        {
            int a = start + i * 3, b = a + 3;
            tris.Add(a); tris.Add(b); tris.Add(b + 1);
            tris.Add(a); tris.Add(b + 1); tris.Add(a + 1);
            tris.Add(a + 1); tris.Add(b + 1); tris.Add(b + 2);
            tris.Add(a + 1); tris.Add(b + 2); tris.Add(a + 2);
        }
    }

    private static Mesh FinalizeMesh(string name, Vector3[] verts, Vector3[] norms, Vector2[] uvs, Color[] cols, int[] tris, Bounds bounds)
    {
        var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
        mesh.vertices = verts;
        mesh.normals = norms;
        mesh.uv = uvs;
        mesh.colors = cols;
        mesh.triangles = tris;
        mesh.bounds = bounds;
        return mesh;
    }
}
