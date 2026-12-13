using HarmonyLib;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//只在实际受击时处理攻击方加成、受击修正和誓约护盾。
[HarmonyPatch]
internal static class RoadDamageEffects
{
    //所有静态点火共用关卡预算，阻止超限创建，不影响其他地图。
    [HarmonyPrefix, HarmonyPatch(typeof(FireUtility), nameof(FireUtility.TryStartFireIn))]
    private static bool StartFire(Map map) => RoadGame.Active is not { Phase: RoadPhase.Battle } game ||
        game.LevelMap != map || game.BattleLevel?.CanIgnite != false;

    //禁用吐息产生的火焰蔓延，关卡中其余火焰仍遵守场地上限。
    [HarmonyPrefix, HarmonyPatch(typeof(Fire), "TrySpread")]
    private static bool Spread(Fire __instance)
    {
        var map = __instance.Map;
        if (map == null) return true;
        if (RoadGame.Active is { Phase: RoadPhase.Battle } game && game.LevelMap == map && game.BattleLevel?.CanIgnite == false)
            return false;
        return !map.GetComponent<RoadSandAreas>().Contained(__instance);
    }

    //先结算攻击者加成，再结算目标减免，护盾仅吸收剩余量。
    [HarmonyPrefix, HarmonyPatch(typeof(Pawn), nameof(Pawn.PreApplyDamage))]
    private static bool Shield(Pawn __instance, ref DamageInfo dinfo, ref bool absorbed)
    {
        if (dinfo.Amount <= 0) return true;
        var attacker = dinfo.Instigator as Pawn;
        bool heat = dinfo.Def == DamageDefOf.Flame || dinfo.Def == DamageDefOf.Burn;
        float amount = dinfo.Amount;
        if (attacker?.health != null)
        {
            foreach (var effect in attacker.health.hediffSet.hediffs)
            {
                if (effect is not Hediff_RoadEffect { Rules: { } rule }) continue;
                if (heat) amount *= rule.heatDealt;
                if (rule.unawareDamage != 1f && __instance.mindState?.enemyTarget != attacker &&
                    __instance.TargetCurrentlyAimingAt.Thing != attacker && __instance.CurJob?.targetA.Thing != attacker)
                    amount *= rule.unawareDamage;
            }
        }

        Hediff_RoadEffect shield = null;
        foreach (var effect in __instance.health.hediffSet.hediffs)
        {
            if (effect is not Hediff_RoadEffect road) continue;
            if (heat && road.Rules is { } rule && (!rule.diverOnlyHeatTaken || RoadGame.Active?.Diver == __instance))
                amount *= rule.heatTaken;
            if (road.shield > 0 && shield == null) shield = road;
        }
        //遍历结束后才能移除耗尽的护盾。
        if (shield != null)
        {
            float used = System.Math.Min(amount, shield.shield);
            amount -= used;
            shield.shield -= used;
            if (shield.shield <= 0)
            {
                __instance.health.RemoveHediff(shield);
                if (__instance.Spawned) FleckMaker.ThrowMicroSparks(__instance.DrawPos, __instance.Map);
            }
        }
        if (amount != dinfo.Amount) dinfo.SetAmount(amount);
        if (amount > 0) return true;
        absorbed = true;
        return false;
    }

    //仅读取施法者身上显式指定了本次技能的冷却倍率。
    [HarmonyPrefix, HarmonyPatch(typeof(Ability), nameof(Ability.StartCooldown), new[] { typeof(int) })]
    private static void AdjustCooldown(Ability __instance, ref int ticks)
    {
        if (ticks <= 0 || __instance.pawn?.health == null) return;
        float factor = 1f;
        foreach (var effect in __instance.pawn.health.hediffSet.hediffs)
            if (effect is Hediff_RoadEffect { Rules: { } rule } && rule.cooldownAbility == __instance.def)
                factor *= rule.cooldownFactor;
        if (factor != 1f) ticks = UnityEngine.Mathf.RoundToInt(ticks * factor);
    }
}
