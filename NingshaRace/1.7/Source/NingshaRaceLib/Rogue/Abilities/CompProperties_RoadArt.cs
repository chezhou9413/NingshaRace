using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//同类技艺可共用施放逻辑，各自保存独立的范围、伤害和状态配置。
public enum RoadArtKind { None, Quicksand, Cleave, Breath, Cleanse, Oath, Shed, Pupil }

//待施放时只读取本技能的属性，不按物品名或技能名分派数值。
public sealed class CompProperties_RoadArt : CompProperties_AbilityEffect
{
    public RoadArtKind art;
    public float radius, angle, damage, buildingDamage, healFraction, shield, fireSize;
    public int durationTicks, particleLifetime = 90;
    public float particleSize = 1f;
    public bool affectFlying = true, affectAllies = true, allowFireSpread, removeBadEffects;
    public DamageDef damageDef;
    public HediffDef effect, vulnerableEffect, removeEffect;

    //由原版能力系统创建效果组件。
    public CompProperties_RoadArt() => compClass = typeof(CompAbilityEffect_RoadArt);

    //方向技没有单独指定实际长度时，与瞄准距离保持一致。
    internal float Reach(AbilityDef skill) => radius > 0 ? radius : skill.verbProperties.range;

    //在读表阶段指出参数组合错误，避免在战斗中才发现。
    public override IEnumerable<string> ConfigErrors(AbilityDef parentDef)
    {
        foreach (var error in base.ConfigErrors(parentDef)) yield return error;
        if (art == RoadArtKind.None) yield return "缺少技艺类型 art";
        if (new[] { radius, damage, buildingDamage, shield, fireSize }.Any(x => !float.IsFinite(x) || x < 0) || durationTicks < 0 ||
            !RoadRoll.Probability(healFraction)) yield return "范围、伤害、护盾、持续时间或治疗比例无效";
        if ((damage > 0 || buildingDamage > 0) && damageDef == null) yield return "伤害需要指定 damageDef";
        if (art is RoadArtKind.Quicksand or RoadArtKind.Cleanse && radius <= 0) yield return "需要指定正数 radius";
        if (art == RoadArtKind.Quicksand && radius != (int)radius) yield return "流沙半径必须是整数格";
        if (art is RoadArtKind.Breath or RoadArtKind.Cleave or RoadArtKind.Cleanse or RoadArtKind.Quicksand &&
            (Reach(parentDef) <= 0 || Reach(parentDef) >= GenRadial.MaxRadialPatternRadius))
            yield return "技艺作用范围超出原版可用半径";
        if (!float.IsFinite(particleSize) || particleSize < 0 || particleLifetime <= 0) yield return "粒子大小或预算占用时长无效";
        if (art == RoadArtKind.Breath && !(angle > 0 && angle <= 360)) yield return "吐息角度须大于 0 且不超过 360";
        if (art is RoadArtKind.Oath or RoadArtKind.Quicksand or RoadArtKind.Pupil && effect == null)
            yield return "技艺缺少 effect 状态";
        if (effect != null && (durationTicks <= 0 || effect.hediffClass != typeof(Hediff_RoadEffect)))
            yield return "技艺效果须使用 Hediff_RoadEffect 并指定正数 durationTicks";
        if (art == RoadArtKind.Oath && shield <= 0) yield return "护盾值须大于 0";
    }

    //技能界面和书本共用实际配置，仅显示本项使用的数值。
    public override IEnumerable<string> ExtraStatSummary()
    {
        if (radius > 0) yield return string.Format(RoadText.Get("Ningsha_Art_Radius"), radius);
        if (angle > 0) yield return string.Format(RoadText.Get("Ningsha_Art_Angle"), angle);
        if (damage > 0) yield return string.Format(RoadText.Get("Ningsha_Art_Damage"), damage, damageDef.label);
        if (buildingDamage > 0) yield return string.Format(RoadText.Get("Ningsha_Art_Building"), buildingDamage);
        if (durationTicks > 0) yield return string.Format(RoadText.Get("Ningsha_Art_Duration"), durationTicks);
        if (healFraction > 0) yield return string.Format(RoadText.Get("Ningsha_Art_Heal"), healFraction.ToStringPercent());
        if (shield > 0) yield return string.Format(RoadText.Get("Ningsha_Art_Shield"), shield);
        if (effect?.GetModExtension<RoadEffectRules>() is not { } rule) yield break;
        if (rule.pulseDef != null)
            yield return string.Format(RoadText.Get("Ningsha_Art_Pulse"), rule.pulseTicks, rule.pulseDamage, rule.pulseDef.label);
        if (rule.unawareDamage != 1f)
            yield return string.Format(RoadText.Get("Ningsha_Art_Unaware"), rule.unawareDamage);
    }
}
