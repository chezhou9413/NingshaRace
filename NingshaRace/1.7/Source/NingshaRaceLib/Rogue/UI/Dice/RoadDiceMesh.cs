using UnityEngine;

namespace NingshaRaceLib.Rogue;

//导入双十面骰的网格和材质，按各自轨道提交可见骰面。
internal static partial class RoadDiceMesh
{
    private const string ModIdentifier = "chezhou.race.ningsharace";
    private const string MeshAssetPath = "UI/Rogue/D10Mesh";
    private const string MaterialAssetPath = "UI/Rogue/D10Metal";

    private const int FaceCount = 10;
    private const int VertsPerFace = 4;
    private const int TotalVerts = FaceCount * VertsPerFace;

    private const float BackfaceEpsilon = 0.002f;
    private const float CameraDistance = 8.2f;
    private const float TensRestX = 0.32f;
    private const float UnitsRestX = 0.68f;
    private const float RestY = 0.62f;


    //共享模型资产与预计算几何缓存
    private static bool assetsAttempted;
    private static RimUnity.Material cachedMaterial;
    private static readonly Vector3[] cachedLocalVerts = new Vector3[TotalVerts];
    private static readonly RimUnity.Vector2[] cachedUvs = new RimUnity.Vector2[TotalVerts];
    private static readonly Vector3[] cachedFaceNormals = new Vector3[FaceCount];
    private static readonly Vector3[] cachedFaceCenters = new Vector3[FaceCount];
    private static readonly Quaternion[] cachedTensFinalRots = new Quaternion[FaceCount];
    private static readonly Quaternion[] cachedUnitsFinalRots = new Quaternion[FaceCount];

    //单帧绘制复用缓冲区，保证 Repaint 阶段零堆分配
    private static readonly int[] visibleFaceIndices = new int[FaceCount];
    private static readonly float[] visibleFaceDepths = new float[FaceCount];
    private static readonly Vector3[] visibleWorldNormals = new Vector3[FaceCount];

    //离开本局时释放对共享材质的引用，下次由 RimUnity 取得当前资源。
    internal static void Reset()
    {
        cachedMaterial = null;
        assetsAttempted = false;
    }

    //首次调用时加载共享模型材质并缓存归一化顶点、面法线与最终朝向
    internal static void Prepare()
    {
        if (assetsAttempted) return;
        assetsAttempted = true;
        var mod = Verse.LoadedModManager.RunningModsListForReading.Find(pack =>
            string.Equals(pack.PackageIdPlayerFacing, ModIdentifier, System.StringComparison.OrdinalIgnoreCase));
        RimUnity.Mesh mesh = RimUnity.Assets.AssetLoader.Load<RimUnity.Mesh>(mod, MeshAssetPath);
        RimUnity.Material mat = RimUnity.Assets.AssetLoader.Load<RimUnity.Material>(mod, MaterialAssetPath);

        RimUnity.Vector3[] rawVerts = mesh.vertices;
        RimUnity.Vector2[] rawUvs = mesh.uv;
        if (rawVerts.Length != TotalVerts || rawUvs.Length != TotalVerts)
        {
            Verse.Log.Error("[NingshaRaceLib] 掷骰模型必须有十组四个顶点和对应的 UV。");
            return;
        }

        //去除网格潜在中心偏移并按包围球半径归一化，保证不同建模尺度一致
        Vector3 centroid = Vector3.zero;
        for (int i = 0; i < TotalVerts; i++)
        {
            RimUnity.Vector3 rv = rawVerts[i];
            Vector3 v = new Vector3(rv.x, rv.y, rv.z);
            cachedLocalVerts[i] = v;
            cachedUvs[i] = rawUvs[i];
            centroid += v;
        }
        centroid /= TotalVerts;

        float maxRadiusSq = 0f;
        for (int i = 0; i < TotalVerts; i++)
        {
            Vector3 centered = cachedLocalVerts[i] - centroid;
            cachedLocalVerts[i] = centered;
            float sq = centered.sqrMagnitude;
            if (sq > maxRadiusSq)
            {
                maxRadiusSq = sq;
            }
        }

        float invRadius = maxRadiusSq > 1e-6f ? 1f / Mathf.Sqrt(maxRadiusSq) : 1f;
        for (int i = 0; i < TotalVerts; i++)
        {
            cachedLocalVerts[i] *= invRadius;
        }

        //计算十面外法线、面心以及使对应号码正对观察者且上尖朝上的最终四元数
        for (int f = 0; f < FaceCount; f++)
        {
            int baseIdx = f * VertsPerFace;
            Vector3 vTop = cachedLocalVerts[baseIdx];
            Vector3 vRight = cachedLocalVerts[baseIdx + 1];
            Vector3 vBot = cachedLocalVerts[baseIdx + 2];
            Vector3 vLeft = cachedLocalVerts[baseIdx + 3];

            Vector3 center = (vTop + vRight + vBot + vLeft) * 0.25f;
            Vector3 normal = Vector3.Cross(vRight - vTop, vBot - vTop);
            normal.Normalize();
            if (Vector3.Dot(normal, center) < 0f)
            {
                normal = -normal;
            }

            Vector3 upRaw = vTop - vBot;
            Vector3 upProjected = upRaw - normal * Vector3.Dot(upRaw, normal);
            upProjected.Normalize();
            Quaternion faceOn = Quaternion.Inverse(Quaternion.LookRotation(normal, upProjected));
            cachedFaceNormals[f] = normal;
            cachedFaceCenters[f] = center;
            cachedTensFinalRots[f] = TensRestTilt * faceOn;
            cachedUnitsFinalRots[f] = UnitsRestTilt * faceOn;
        }

        cachedMaterial = mat;

    }

    //在投掷面板内绘制十位与个位两枚实模十面骰
    internal static void Draw(Rect stage, int tens, int units, float elapsed)
    {
        Event current = Event.current;
        if (current == null || current.type != EventType.Repaint)
        {
            return;
        }

        if (stage.width <= 4f || stage.height <= 4f || cachedMaterial == null)
        {
            return;
        }

        float t = elapsed > 0f ? elapsed : 0f;
        int tensDigit = tens;
        int unitsDigit = units;

        //根据舞台尺寸自适应骰面直径，大屏落在 145~225 区间，窄屏等比收缩防遮挡
        float dieDiameter = Mathf.Clamp(Mathf.Min(stage.width * 0.275f, stage.height * 0.46f), 56f, 222f);
        float dieRadius = dieDiameter * 0.5f;
        float maxSafeLift = Mathf.Max(0f, stage.height * 0.42f - dieDiameter * 0.52f);
        float heightUnitPx = Mathf.Min(dieDiameter * 0.85f, maxSafeLift / 0.82f);

        DiePose tensPose = SampleTrack(TensTrack, t);
        DiePose unitsPose = SampleTrack(UnitsTrack, t);

        Vector2 tensRestPos = new Vector2(stage.x + stage.width * TensRestX, stage.y + stage.height * RestY);
        Vector2 unitsRestPos = new Vector2(stage.x + stage.width * UnitsRestX, stage.y + stage.height * RestY);

        //先绘制地表锚点微光、软影与落地尘环
        DrawTargetSeat(tensRestPos, dieDiameter, TensPalette, t, FirstImpact);
        DrawTargetSeat(unitsRestPos, dieDiameter, UnitsPalette, t, SecondImpact);

        DrawGroundShadow(stage, tensPose, dieDiameter, dieRadius, TensPalette, t, FirstImpact);
        DrawGroundShadow(stage, unitsPose, dieDiameter, dieRadius, UnitsPalette, t, SecondImpact);

        Vector2 tensImpactPos = new Vector2(stage.x + stage.width * 0.302f, stage.y + stage.height * 0.588f);
        Vector2 unitsImpactPos = new Vector2(stage.x + stage.width * 0.698f, stage.y + stage.height * 0.602f);

        DrawImpactDustAndSand(tensImpactPos, dieDiameter, TensPalette, t, FirstImpact, 1.0f, 0.15f);
        DrawImpactDustAndSand(tensRestPos, dieDiameter * 0.62f, TensPalette, t, SecondImpact, 0.58f, 1.10f);
        DrawImpactDustAndSand(unitsImpactPos, dieDiameter, UnitsPalette, t, SecondImpact, 1.0f, 2.35f);

        DrawRevealAura(tensRestPos, dieDiameter, TensPalette, t);
        DrawRevealAura(unitsRestPos, dieDiameter, UnitsPalette, t);

        //再提交两枚十面骰可见面片
        DrawDie(stage, tensPose, cachedTensFinalRots[tensDigit], tensDigit, dieDiameter, dieRadius, heightUnitPx, TensPalette, t, FirstImpact);
        DrawDie(stage, unitsPose, cachedUnitsFinalRots[unitsDigit], unitsDigit, dieDiameter, dieRadius, heightUnitPx, UnitsPalette, t, SecondImpact);
    }

    //绘制单枚十面骰：执行局部轻透视投影、背面剔除、深度排序与着色提交
    private static void DrawDie(
        Rect stage,
        DiePose pose,
        Quaternion finalRot,
        int targetDigit,
        float dieDiameter,
        float dieRadius,
        float heightUnitPx,
        DiePalette palette,
        float elapsed,
        float primaryImpactTime)
    {
        float avgScale = (pose.Scale.x + pose.Scale.y + pose.Scale.z) / 3f;
        if (avgScale <= 0.015f)
        {
            return;
        }

        float groundX = stage.x + stage.width * pose.NormX;
        float groundY = stage.y + stage.height * pose.NormY;
        float squashDrop = (1f - pose.Scale.y) * dieRadius * 0.55f * Mathf.Clamp01(1f - pose.Height * 6f);
        float centerX = groundX;
        float centerY = Mathf.Max(stage.y + dieDiameter * 0.48f, groundY - pose.Height * heightUnitPx + squashDrop);

        Quaternion rot = Quaternion.Euler(pose.EulerOffset.x, pose.EulerOffset.y, pose.EulerOffset.z) * finalRot;
        float sx = pose.Scale.x;
        float sy = pose.Scale.y;
        float sz = pose.Scale.z;
        float invSx = sx > 1e-4f ? 1f / sx : 1f;
        float invSy = sy > 1e-4f ? 1f / sy : 1f;
        float invSz = sz > 1e-4f ? 1f / sz : 1f;

        //剔除背面并按变换后中心深度从远到近插入排序
        int visibleCount = 0;
        for (int f = 0; f < FaceCount; f++)
        {
            Vector3 nRot = rot * cachedFaceNormals[f];
            Vector3 nWorld = new Vector3(nRot.x * invSx, nRot.y * invSy, nRot.z * invSz);
            float nLenSq = nWorld.sqrMagnitude;
            if (nLenSq <= 1e-8f)
            {
                continue;
            }
            nWorld *= 1f / Mathf.Sqrt(nLenSq);

            if (nWorld.z <= BackfaceEpsilon)
            {
                continue;
            }

            Vector3 cRot = rot * cachedFaceCenters[f];
            Vector3 cWorld = new Vector3(cRot.x * sx, cRot.y * sy, cRot.z * sz);
            Vector3 toCamera = new Vector3(-cWorld.x, -cWorld.y, CameraDistance - cWorld.z);
            if (Vector3.Dot(nWorld, toCamera) <= BackfaceEpsilon)
            {
                continue;
            }

            int insertAt = visibleCount;
            while (insertAt > 0 && visibleFaceDepths[insertAt - 1] > cWorld.z)
            {
                visibleFaceIndices[insertAt] = visibleFaceIndices[insertAt - 1];
                visibleFaceDepths[insertAt] = visibleFaceDepths[insertAt - 1];
                visibleWorldNormals[insertAt] = visibleWorldNormals[insertAt - 1];
                insertAt--;
            }

            visibleFaceIndices[insertAt] = f;
            visibleFaceDepths[insertAt] = cWorld.z;
            visibleWorldNormals[insertAt] = nWorld;
            visibleCount++;
        }

        float impactFlash = EvaluatePulse(elapsed, primaryImpactTime, 0.025f, 0.18f);
        float revealSheen = EvaluatePulse(elapsed, Reveal, 0.06f, 0.36f);
        float projectHalf = dieRadius * 0.96f;

        for (int i = 0; i < visibleCount; i++)
        {
            int faceIndex = visibleFaceIndices[i];
            int baseIdx = faceIndex * VertsPerFace;
            bool isResultFace = faceIndex == targetDigit;

            RimUnity.Vector2 p0 = ProjectVertex(cachedLocalVerts[baseIdx], rot, sx, sy, sz, centerX, centerY, projectHalf);
            RimUnity.Vector2 p1 = ProjectVertex(cachedLocalVerts[baseIdx + 1], rot, sx, sy, sz, centerX, centerY, projectHalf);
            RimUnity.Vector2 p2 = ProjectVertex(cachedLocalVerts[baseIdx + 2], rot, sx, sy, sz, centerX, centerY, projectHalf);
            RimUnity.Vector2 p3 = ProjectVertex(cachedLocalVerts[baseIdx + 3], rot, sx, sy, sz, centerX, centerY, projectHalf);

            RimUnity.Color faceColor = ShadeFace(
                visibleWorldNormals[i],
                palette,
                pose.LightGain,
                impactFlash,
                isResultFace ? revealSheen : 0f,
                isResultFace && elapsed >= Reveal);

            RimUnity.UI.ImmediateMesh.DrawQuad(
                cachedMaterial,
                p0,
                p1,
                p2,
                p3,
                cachedUvs[baseIdx],
                cachedUvs[baseIdx + 1],
                cachedUvs[baseIdx + 2],
                cachedUvs[baseIdx + 3],
                faceColor);
        }
    }

    //将局部顶点经旋转缩放与轻透视投影到屏幕坐标，X 向右 Y 向上取负
    private static RimUnity.Vector2 ProjectVertex(
        Vector3 localPos,
        Quaternion rot,
        float sx,
        float sy,
        float sz,
        float centerX,
        float centerY,
        float halfExtent)
    {
        Vector3 r = rot * localPos;
        float wx = r.x * sx;
        float wy = r.y * sy;
        float wz = r.z * sz;
        float persp = CameraDistance / (CameraDistance - wz);
        return new RimUnity.Vector2(
            centerX + wx * persp * halfExtent,
            centerY - wy * persp * halfExtent);
    }
}
