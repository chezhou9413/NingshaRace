using NingshaRaceLib.Combat.MeleeAnimation;
using NingshaRaceLib.Zhenni.Bladebearer;
using NingshaRaceLib.Zhenni.VFX;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Zhenni.Bowbearer;

//拉弦蓄力特效：普通箭在箭簇汇聚幽焰微涡，强化箭叠加旋转震尼几何铭文阵与 HDR 异向星芒预警。
internal static class BowbearerChargeDraw
{
    private static readonly Color AstralCyan = new(0.45f, 0.88f, 1.0f, 1f);
    private static readonly Color VioletGlow = new(0.72f, 0.28f, 1.0f, 1f);

    //蓄力表现跟随弓口；倒地、取消预热或发射后不再显示。
    internal static void Draw(CompBowbearerShooting owner, Vector3 focus, PawnDrawParms parms)
    {
        float drawProgress = owner.Progress;
        if (drawProgress < 0f) return;

        var block = owner.FlashProperties;
        float time = owner.Pawn.GetComp<CompBladebearerAppearance>()?.AnimationTime ?? (Find.TickManager.TicksGame / 60f);
        bool empowered = owner.ChargingEmpowered;

        //1. 拉弓聚能涡流与震尼铭文环（普通箭柔和收束，强化箭展现完整双层蓝紫铭文聚能）。
        float haloScale = empowered
            ? Mathf.Lerp(1.18f, 0.56f, ZhenniVfxChoreography.EaseOutCubic(drawProgress))
            : Mathf.Lerp(0.58f, 0.28f, ZhenniVfxChoreography.EaseOutCubic(drawProgress));
        Color primary = (empowered ? new Color(0.52f, 0.34f, 1.0f, 1f) : VioletGlow) * parms.tint;
        Color secondary = (empowered ? AstralCyan : new Color(0.88f, 0.56f, 1.0f, 1f)) * parms.tint;
        float haloIntensity = empowered ? Mathf.Lerp(0.55f, 1.85f, drawProgress) : Mathf.Lerp(0.28f, 0.95f, drawProgress);
        Material haloMat = BowbearerWeaponMaterials.ChargeHalo(primary, secondary, haloIntensity, time,
            empowered ? drawProgress : drawProgress * 0.52f, owner.Pawn.thingIDNumber * 0.17f, block, parms.DrawNow);
        Matrix4x4 haloMatrix = Matrix4x4.TRS(focus + Vector3.up * 0.025f, Quaternion.identity, new Vector3(haloScale, 1f, haloScale));
        BowbearerWeaponMaterials.Draw(ZhenniVfxMeshes.GroundDisc, haloMatrix, haloMat, parms.DrawNow, block);
        block.Clear();

        if (!empowered) return;

        //2. 强化箭发射前的高辨识度 HDR 异向星芒预警。
        var settings = owner.Settings.empowered;
        float elapsed = settings.flashLead - owner.WarmupRemaining;
        if (elapsed <= 0f || elapsed >= settings.flashDuration) return;
        float progress = elapsed / settings.flashDuration;
        float flash = Mathf.SmoothStep(0f, 1f, progress / 0.1f)
            * (1f - Mathf.SmoothStep(0f, 1f, (progress - 0.36f) / 0.64f));
        float size = settings.flashSize * Mathf.Lerp(0.84f, 1.12f, flash);
        float brightness = 1.25f + settings.flashIntensity * 0.85f;
        Color color = new Color(brightness * 0.88f, brightness * 0.94f, brightness * 1.15f,
            flash * Mathf.Clamp01(settings.flashIntensity * 0.85f)) * parms.tint;
        Material material = MeleeAnimationResources.Flash(color, block, parms.DrawNow);
        focus.y += 0.045f;
        MeleeAnimationResources.DrawBloom(MeshPool.plane10, Matrix4x4.TRS(focus, Quaternion.identity, new Vector3(size, 1f, size)),
            material, parms.DrawNow, block);
        block.Clear();
    }
}
