using NingshaRaceLib.Zhenni.Bladebearer;
using NingshaRaceLib.Zhenni.VFX;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Zhenni.Bowbearer;

//挽弓者螺旋丝带、中心穿刺流光与蓄力铭文环材质管理，地图与预览各自持有实例。
[StaticConstructorOnStartup]
internal static class BowbearerWeaponMaterials
{
    private static readonly Color EmpoweredHighlight = new(0.45f, 0.88f, 1.0f, 1f);
    private static readonly Color NormalHighlight = new(0.86f, 0.56f, 1.0f, 1f);
    private static Material ghost, previewGhost;

    //双股/三股幽焰螺旋丝带（Mode 0）。
    internal static Material Trail(BowbearerSettings settings, float time, MaterialPropertyBlock block, bool immediate)
        => Apply(settings.trailColor, settings.Empowered ? EmpoweredHighlight : NormalHighlight,
            settings.trailIntensity, time * settings.trailSpeed, settings.distortion, settings.trailGlow,
            0f, 0f, settings.Empowered ? 3.7f : 0f, block, immediate);

    //箭轴中心高速穿刺流光束（Mode 1）。
    internal static Material CoreBeam(BowbearerSettings settings, float time, MaterialPropertyBlock block, bool immediate)
        => Apply(settings.trailColor, settings.Empowered ? EmpoweredHighlight : NormalHighlight,
            settings.trailIntensity * (settings.Empowered ? 1.45f : 1.15f), time * settings.trailSpeed,
            settings.distortion * 0.7f, settings.trailGlow * 1.25f, 1f, 0f, settings.Empowered ? 5.1f : 1.3f, block, immediate);

    //拉弓蓄力铭文与聚能星芒（Mode 2）。
    internal static Material ChargeHalo(Color primary, Color secondary, float intensity, float time, float progress, float seed,
        MaterialPropertyBlock block, bool immediate)
        => Apply(primary, secondary, intensity, time, 0.75f, 1.35f, 2f, progress, seed, block, immediate);

    //完整写入本次提交的参数与线性多通道噪声贴图，避免不同箭矢之间串状态。
    private static Material Apply(Color color, Color secondary, float intensity, float time, float distortion, float glow,
        float mode, float progress, float seed, MaterialPropertyBlock block, bool immediate)
    {
        if (ghost == null)
        {
            ghost = BladebearerResources.Create("NingshaRace/Zhenni/Bowbearer/Ghost");
            ghost.renderQueue = BladebearerResources.PhaseColor.renderQueue;
            previewGhost = new Material(ghost);
        }
        Material material = immediate ? previewGhost : ghost;
        if (!ChezhouLib.ALLmap.abDatabase.Texture2dDataBase.TryGetValue(
            BladebearerResources.PackageId + "=>MeleeFlameDisplacement", out Texture2D noise))
            throw new System.InvalidOperationException("挽弓者缺少 MeleeFlameDisplacement 置换图。");

        ZhenniVfxResources.BindNoiseTextures(block, immediate ? material : null, includeSlash: true, includePolar: true);
        block.SetTexture("_DisplacementTex", noise);
        block.SetColor("_Color", color);
        block.SetColor("_SecondaryColor", secondary);
        block.SetFloat("_Intensity", intensity);
        block.SetFloat("_RimUnitySrgb_DisplacementTex", 0f);
        block.SetFloat("_EffectTime", time);
        block.SetFloat("_Distortion", distortion);
        block.SetFloat("_Glow", glow);
        block.SetFloat("_Mode", mode);
        block.SetFloat("_Progress", progress);
        block.SetFloat("_Seed", seed);

        if (immediate)
        {
            material.SetTexture("_DisplacementTex", noise);
            material.SetColor("_Color", color);
            material.SetColor("_SecondaryColor", secondary);
            material.SetFloat("_Intensity", intensity);
            material.SetFloat("_RimUnitySrgb_DisplacementTex", 0f);
            material.SetFloat("_EffectTime", time);
            material.SetFloat("_Distortion", distortion);
            material.SetFloat("_Glow", glow);
            material.SetFloat("_Mode", mode);
            material.SetFloat("_Progress", progress);
            material.SetFloat("_Seed", seed);
        }
        return material;
    }

    //透明紫焰统一提交到 RimUnity Layer 28 线性 HDR 泛光层。
    internal static void Draw(Mesh mesh, Matrix4x4 matrix, Material material, bool immediate, MaterialPropertyBlock block)
        => BladebearerRimUnityBloom.Draw(mesh, matrix, material, true, immediate, block);
}
