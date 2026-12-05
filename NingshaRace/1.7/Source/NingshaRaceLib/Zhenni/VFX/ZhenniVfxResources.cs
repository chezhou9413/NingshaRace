using System;
using ChezhouLib.ALLmap;
using ChezhouLib.Startup;
using NingshaRaceLib.Zhenni.Bladebearer;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Zhenni.VFX;

//统一缓存震尼系列多通道程序化噪声图与 3D 冲击特效材质，确保所有特效共享同一套 HDR 管线。
[StaticConstructorOnStartup]
internal static class ZhenniVfxResources
{
    internal const string PackageId = BladebearerResources.PackageId;

    internal static readonly Texture2D NoiseAtlas;
    internal static readonly Texture2D SlashPattern;
    internal static readonly Texture2D PolarVfx;

    private static readonly Material impactWorld;
    private static readonly Material impactPreview;

    //主线程预加载三张多通道线性贴图与 3D 冲击材质，并高于光照遮罩队列以保持夜间自发光。
    static ZhenniVfxResources()
    {
        InitiaUnityShaderLord.EnsureInitialized();
        NoiseAtlas = RequireTexture("ZhenniNoiseAtlas");
        SlashPattern = RequireTexture("ZhenniSlashPattern");
        PolarVfx = RequireTexture("ZhenniPolarVfx");

        impactWorld = BladebearerResources.Create("NingshaRace/Zhenni/VFX/ImpactBurst");
        impactWorld.renderQueue = BladebearerResources.PhaseColor.renderQueue;
        impactPreview = new Material(impactWorld) { hideFlags = HideFlags.HideAndDontSave };
    }

    private static Texture2D RequireTexture(string name)
    {
        if (!abDatabase.Texture2dDataBase.TryGetValue(PackageId + "=>" + name, out Texture2D tex) || tex == null)
            throw new InvalidOperationException("震尼商业级特效缺少纹理资源：" + name + "，请检查 1.7/Data/RimUnity/catalog.json。");
        return tex;
    }

    //统一写入线性噪声贴图及其非 sRGB 标记，供各震尼 Shader 共享调用。
    internal static void BindNoiseTextures(MaterialPropertyBlock block, Material immediate, bool includeSlash, bool includePolar)
    {
        block.SetTexture("_NoiseAtlasTex", NoiseAtlas);
#if RW_1_7
        block.SetFloat("_RimUnitySrgb_NoiseAtlasTex", 0f);
#endif
        if (includeSlash)
        {
            block.SetTexture("_SlashPatternTex", SlashPattern);
#if RW_1_7
            block.SetFloat("_RimUnitySrgb_SlashPatternTex", 0f);
#endif
        }
        if (includePolar)
        {
            block.SetTexture("_PolarVfxTex", PolarVfx);
#if RW_1_7
            block.SetFloat("_RimUnitySrgb_PolarVfxTex", 0f);
#endif
        }

        if (immediate == null) return;
        immediate.SetTexture("_NoiseAtlasTex", NoiseAtlas);
#if RW_1_7
        immediate.SetFloat("_RimUnitySrgb_NoiseAtlasTex", 0f);
#endif
        if (includeSlash)
        {
            immediate.SetTexture("_SlashPatternTex", SlashPattern);
#if RW_1_7
            immediate.SetFloat("_RimUnitySrgb_SlashPatternTex", 0f);
#endif
        }
        if (includePolar)
        {
            immediate.SetTexture("_PolarVfxTex", PolarVfx);
#if RW_1_7
            immediate.SetFloat("_RimUnitySrgb_PolarVfxTex", 0f);
#endif
        }
    }

    //配置 3D 冲击材质参数并直接提交到 RimUnity Layer 28 线性 HDR 辉光层。
    internal static void DrawImpact(
        Mesh mesh,
        Matrix4x4 matrix,
        int mode,
        Color primaryColor,
        Color secondaryColor,
        float effectTime,
        float progress,
        float intensity,
        float distortion,
        float seed,
        MaterialPropertyBlock block,
        bool immediate)
    {
        Material mat = immediate ? impactPreview : impactWorld;
        BindNoiseTextures(block, immediate ? mat : null, includeSlash: true, includePolar: true);
        block.SetColor("_Color", primaryColor);
        block.SetColor("_SecondaryColor", secondaryColor);
        block.SetFloat("_EffectTime", effectTime);
        block.SetFloat("_Progress", Mathf.Clamp01(progress));
        block.SetFloat("_Intensity", intensity);
        block.SetFloat("_Distortion", distortion);
        block.SetFloat("_Seed", seed);
        block.SetFloat("_Mode", mode);

        if (immediate)
        {
            mat.SetColor("_Color", primaryColor);
            mat.SetColor("_SecondaryColor", secondaryColor);
            mat.SetFloat("_EffectTime", effectTime);
            mat.SetFloat("_Progress", Mathf.Clamp01(progress));
            mat.SetFloat("_Intensity", intensity);
            mat.SetFloat("_Distortion", distortion);
            mat.SetFloat("_Seed", seed);
            mat.SetFloat("_Mode", mode);
        }

        BladebearerRimUnityBloom.Draw(mesh, matrix, mat, bloom: true, immediate: immediate, block: block);
        block.Clear();
    }
}
