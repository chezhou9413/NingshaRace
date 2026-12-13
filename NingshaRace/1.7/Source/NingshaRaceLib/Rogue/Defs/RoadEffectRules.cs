using System.Collections.Generic;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//附在状态定义上的触发规则。基础属性倍率仍由原版 stages 管理。
public sealed class RoadEffectRules : DefModExtension
{
    public float heatDealt = 1f, heatTaken = 1f, unawareDamage = 1f;
    public bool diverOnlyHeatTaken;
    public AbilityDef cooldownAbility;
    public float cooldownFactor = 1f;
    public HediffDef lowHealthEffect, meleeEffect;
    public float triggerBelow, clearAt;
    public int checkTicks, cooldownTicks, meleeTicks;
    public DamageDef pulseDef;
    public int pulseTicks;
    public float pulseDamage;

    //检查阈值、计时与相互依赖的状态引用。
    public override IEnumerable<string> ConfigErrors()
    {
        if (!Positive(heatDealt) || !Positive(heatTaken) || !Positive(unawareDamage) || !Positive(cooldownFactor))
            yield return "伤害与冷却倍率必须为有限正数";
        if (cooldownFactor != 1f && cooldownAbility == null) yield return "冷却修正缺少目标技能";
        if (lowHealthEffect != null && (checkTicks <= 0 || cooldownTicks < 0 ||
            !(triggerBelow > 0 && triggerBelow < clearAt && clearAt <= 1)))
            yield return "低生命状态需要有效间隔，触发比例应低于恢复比例且都在 0～1 之间";
        if (meleeEffect != null && (meleeTicks <= 0 || meleeEffect.hediffClass != typeof(Hediff_RoadEffect)))
            yield return "近战附加效果须为限时 Hediff_RoadEffect";
        if ((pulseDef != null || pulseTicks != 0 || pulseDamage != 0) &&
            (pulseDef == null || pulseTicks <= 0 || !Positive(pulseDamage)))
            yield return "周期伤害需要伤害类型、正数间隔和伤害值";
    }

    //排除非有限浮点值，防止传播到原版伤害与冷却计算。
    private static bool Positive(float value) => float.IsFinite(value) && value > 0;
}
