using System;
using System.IO;
using RimUnity.Editor;
using UnityEditor;
using UnityEngine;

//往昔之路十面骰网格与金属材质的制作与导出入口
public static class RoadDiceAuthoring
{
    private const string DefaultModRoot = "E:/RimModDev/NingshaRace/NingshaRace";
    private const string ModRootEnvVar = "NINGSHA_DICE_MOD_ROOT";
    private const string AtlasAssetPath = "Assets/UI/Rogue/Dice/D10Atlas.png";
    private const string ShaderAssetPath = "Assets/UI/Rogue/Dice/D10Metal.shader";
    private const string MeshAssetPath = "Assets/UI/Rogue/Dice/RoadD10.asset";
    private const string MaterialAssetPath = "Assets/UI/Rogue/Dice/RoadD10Metal.mat";
    private const string ShaderName = "NingshaRace/Rogue/D10Metal";
    private const string ShaderToolPrefKey = "RimUnity.ShaderTool";
    private const string GameRootPrefKey = "RimUnity.GameRoot";
    private const string ShaderToolPath = "E:/RimModDev/RimUnity/Tools/bin/ShaderTool/RimUnity.ShaderTool.exe";
    private const string GameRootPath = "E:/steam/steamapps/common/RimWorld";
    private const double PoleHeight = 1.24;
    private const double RingRadius = 1.0;

    //生成或更新十面骰资产并导出到目标模组目录
    [MenuItem("NingshaRace/Export Road D10")]
    public static void Export()
    {
        string envRoot = Environment.GetEnvironmentVariable(ModRootEnvVar);
        string modRoot = string.IsNullOrWhiteSpace(envRoot) ? DefaultModRoot : envRoot.Trim();

        Texture2D atlas = ConfigureAndLoadAtlas();
        Mesh mesh = BuildOrUpdateMeshAsset();
        Material material = BuildOrUpdateMaterialAsset(atlas);
        AssetDatabase.SaveAssets();

        bool hadShaderTool = EditorPrefs.HasKey(ShaderToolPrefKey);
        string prevShaderTool = hadShaderTool ? EditorPrefs.GetString(ShaderToolPrefKey) : null;
        bool hadGameRoot = EditorPrefs.HasKey(GameRootPrefKey);
        string prevGameRoot = hadGameRoot ? EditorPrefs.GetString(GameRootPrefKey) : null;
        try
        {
            EditorPrefs.SetString(ShaderToolPrefKey, ShaderToolPath);
            EditorPrefs.SetString(GameRootPrefKey, GameRootPath);
            PrefabExporter.Export(
                modRoot,
                new ExportRequest { asset = mesh, path = "UI/Rogue/D10Mesh" },
                new ExportRequest { asset = material, path = "UI/Rogue/D10Metal", ui = true });
        }
        finally
        {
            RestoreEditorPref(ShaderToolPrefKey, hadShaderTool, prevShaderTool);
            RestoreEditorPref(GameRootPrefKey, hadGameRoot, prevGameRoot);
        }
    }

    //配置十面骰图集导入参数并加载贴图资产
    private static Texture2D ConfigureAndLoadAtlas()
    {
        AssetDatabase.ImportAsset(AtlasAssetPath, ImportAssetOptions.ForceSynchronousImport);
        TextureImporter importer = AssetImporter.GetAtPath(AtlasAssetPath) as TextureImporter;
        if (importer == null)
        {
            throw new FileNotFoundException("找不到十面骰图集文件: " + AtlasAssetPath);
        }

        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.isReadable = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        if (importer.maxTextureSize < 2048)
        {
            importer.maxTextureSize = 2048;
        }

        importer.SaveAndReimport();
        Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasAssetPath);
        if (atlas == null)
        {
            throw new InvalidOperationException("无法加载图集贴图: " + AtlasAssetPath);
        }

        return atlas;
    }

    //创建或原位刷新五角偏方体网格资产以保留原有 GUID
    private static Mesh BuildOrUpdateMeshAsset()
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshAssetPath);
        bool created = false;
        if (mesh == null)
        {
            mesh = new Mesh();
            created = true;
        }

        PopulateD10Mesh(mesh);
        if (created)
        {
            AssetDatabase.CreateAsset(mesh, MeshAssetPath);
        }

        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    //创建或原位更新十面骰共享材质并绑定图集
    private static Material BuildOrUpdateMaterialAsset(Texture2D atlas)
    {
        AssetDatabase.ImportAsset(ShaderAssetPath, ImportAssetOptions.ForceSynchronousImport);
        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderAssetPath);

        if (shader == null)
        {
            throw new InvalidOperationException("找不到着色器: " + ShaderName);
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialAssetPath);
        bool created = false;
        if (material == null)
        {
            material = new Material(shader);
            created = true;
        }
        else
        {
            material.shader = shader;
        }

        material.name = "RoadD10Metal";
        material.SetTexture("_MainTex", atlas);
        material.SetTextureScale("_MainTex", Vector2.one);
        material.SetTextureOffset("_MainTex", Vector2.zero);
        if (created)
        {
            AssetDatabase.CreateAsset(material, MaterialAssetPath);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    //构建共面无误差的十面五角偏方体网格
    private static void PopulateD10Mesh(Mesh mesh)
    {
        double cos36 = Math.Cos(36.0 * Math.PI / 180.0);
        double ringHeight = PoleHeight * (1.0 - cos36) / (1.0 + cos36);

        Vector3 topPole = new Vector3(0f, (float)PoleHeight, 0f);
        Vector3 bottomPole = new Vector3(0f, (float)(-PoleHeight), 0f);
        Vector3[] ring = new Vector3[10];
        for (int k = 0; k < 10; k++)
        {
            double angle = k * (36.0 * Math.PI / 180.0);
            double y = (k % 2 == 0) ? ringHeight : -ringHeight;
            ring[k] = new Vector3(
                (float)(RingRadius * Math.Cos(angle)),
                (float)y,
                (float)(RingRadius * Math.Sin(angle)));
        }

        Vector3[] vertices = new Vector3[40];
        Vector3[] normals = new Vector3[40];
        Vector2[] uvs = new Vector2[40];
        Color[] colors = new Color[40];
        int[] triangles = new int[60];

        //上五面对应数字 0..4，极点在上尖、低环点在下尖
        for (int m = 0; m < 5; m++)
        {
            int highA = m * 2;
            int lowMid = m * 2 + 1;
            int highB = (m * 2 + 2) % 10;
            WriteFace(m, topPole, ring[lowMid], ring[highA], ring[highB], vertices, normals, uvs, colors, triangles);
        }

        //下五面对应数字 5..9，与上五面互补且对面之和为 9
        for (int j = 0; j < 5; j++)
        {
            int slot = (6 - j) % 5;
            int lowA = slot * 2 + 1;
            int highMid = (slot * 2 + 2) % 10;
            int lowB = (slot * 2 + 3) % 10;
            WriteFace(5 + j, bottomPole, ring[highMid], ring[lowA], ring[lowB], vertices, normals, uvs, colors, triangles);
        }

        mesh.Clear();
        mesh.name = "RoadD10";
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
    }

    //写入单个风筝面的 4 个独立顶点、外法线、图集 UV 与外向三角形
    private static void WriteFace(
        int faceIndex,
        Vector3 topTip,
        Vector3 bottomTip,
        Vector3 sideA,
        Vector3 sideB,
        Vector3[] vertices,
        Vector3[] normals,
        Vector2[] uvs,
        Color[] colors,
        int[] triangles)
    {
        Vector3 center = (topTip + bottomTip + sideA + sideB) * 0.25f;
        Vector3 normal = Vector3.Cross(sideA - topTip, bottomTip - topTip).normalized;
        if (Vector3.Dot(normal, center) < 0f)
        {
            normal = -normal;
        }

        //由外法线与沿面竖直切向叉乘确定面外观察时的右侧顶点，确保数字正向且网格朝外
        Vector3 upTangent = (topTip - bottomTip).normalized;
        Vector3 rightTangent = Vector3.Cross(upTangent, normal).normalized;
        Vector3 rightVert;
        Vector3 leftVert;
        if (Vector3.Dot(sideA - center, rightTangent) >= Vector3.Dot(sideB - center, rightTangent))
        {
            rightVert = sideA;
            leftVert = sideB;
        }
        else
        {
            rightVert = sideB;
            leftVert = sideA;
        }

        float coplanarError = Mathf.Abs(Vector3.Dot(rightVert - topTip, normal))
            + Mathf.Abs(Vector3.Dot(leftVert - topTip, normal))
            + Mathf.Abs(Vector3.Dot(bottomTip - topTip, normal));
        if (coplanarError > 1e-4f)
        {
            throw new InvalidOperationException("十面骰面 " + faceIndex + " 存在共面误差: " + coplanarError);
        }

        if (Vector3.Dot(Vector3.Cross(bottomTip - topTip, rightVert - topTip), normal) <= 0f)
        {
            throw new InvalidOperationException("十面骰面 " + faceIndex + " 绕序未朝外");
        }

        int vertexOffset = faceIndex * 4;
        vertices[vertexOffset + 0] = topTip;
        vertices[vertexOffset + 1] = rightVert;
        vertices[vertexOffset + 2] = bottomTip;
        vertices[vertexOffset + 3] = leftVert;
        for (int i = 0; i < 4; i++)
        {
            normals[vertexOffset + i] = normal;
            colors[vertexOffset + i] = Color.white;
        }

        int col = faceIndex % 5;
        bool isTopRow = faceIndex < 5;
        float uvUBase = col * 0.2f;
        float uvVBase = isTopRow ? 0.5f : 0.0f;
        uvs[vertexOffset + 0] = new Vector2(uvUBase + 0.50f * 0.2f, uvVBase + 0.96f * 0.5f);
        uvs[vertexOffset + 1] = new Vector2(uvUBase + 0.96f * 0.2f, uvVBase + 0.50f * 0.5f);
        uvs[vertexOffset + 2] = new Vector2(uvUBase + 0.50f * 0.2f, uvVBase + 0.04f * 0.5f);
        uvs[vertexOffset + 3] = new Vector2(uvUBase + 0.04f * 0.2f, uvVBase + 0.50f * 0.5f);

        int triOffset = faceIndex * 6;
        triangles[triOffset + 0] = vertexOffset + 0;
        triangles[triOffset + 1] = vertexOffset + 2;
        triangles[triOffset + 2] = vertexOffset + 1;
        triangles[triOffset + 3] = vertexOffset + 0;
        triangles[triOffset + 4] = vertexOffset + 3;
        triangles[triOffset + 5] = vertexOffset + 2;
    }

    //恢复调用前的 EditorPrefs 键值状态
    private static void RestoreEditorPref(string key, bool hadPrevious, string previousValue)
    {
        if (hadPrevious)
        {
            EditorPrefs.SetString(key, previousValue);
        }
        else
        {
            EditorPrefs.DeleteKey(key);
        }
    }
}
