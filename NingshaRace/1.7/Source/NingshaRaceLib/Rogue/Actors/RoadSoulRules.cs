using System.Text;
using HarmonyLib;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//原版背包负重直接按体型计算，灵魂态额外提供五千公斤。
[HarmonyPatch(typeof(MassUtility), nameof(MassUtility.Capacity))]
internal static class RoadSoulMassCapacity
{
    //延用体型基础值及原版负重面板，仅给潜入者加成。
    private static void Postfix(Pawn p, StringBuilder explanation, ref float __result)
    {
        if (p.health?.hediffSet.HasHediff(RoadActorDefs.NingshaRoad_DiverSoul) != true) return;
        __result += 5000f;
        explanation?.Append(RoadText.Get("Ningsha_Road_SoulRules_01"));
    }
}

//仅保护战斗队伍中的残影，覆盖倒地、失去操作能力和倒地后重新落地三条掉武器路径。
[HarmonyPatch(typeof(Pawn_EquipmentTracker), nameof(Pawn_EquipmentTracker.TryDropEquipment))]
internal static class RoadEchoWeapon
{
    //正常换装、死亡以及关外沙傀消散仍按原规则处理。
    private static bool Prefix(Pawn_EquipmentTracker __instance, ref ThingWithComps resultingEq)
    {
        var pawn = __instance.pawn;
        if (pawn.MapHeld is not { } map || map.generatorDef != RoadActorDefs.NingshaRoad_Battlefield ||
            pawn.Dead || pawn.health.isBeingKilled || (!pawn.Downed &&
            pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))) return true;
        //读档重新生成倒地队员时，程序尚未进入正常游玩阶段。
        var game = Current.Game.GetComponent<RoadGame>();
        if (game.LevelMap != map || pawn == game.Diver || !game.Roster.Contains(pawn)) return true;
        resultingEq = null;
        return false;
    }
}

//潜入者倒地时保留身上的物品等候复苏或结算。
[HarmonyPatch(typeof(Pawn), nameof(Pawn.DropAndForbidEverything))]
internal static class RoadSoulDownedGear
{
    //搬运的普通物品改放背包，搬运的其他角色仍按原版规则落地。
    private static bool Prefix(Pawn __instance)
    {
        if ((!__instance.Downed && !__instance.health.isBeingKilled) ||
            !__instance.health.hediffSet.HasHediff(RoadActorDefs.NingshaRoad_DiverSoul)) return true;
        if (__instance.carryTracker?.CarriedThing is { } carried)
        {
            if (carried is Pawn || carried is Corpse)
                __instance.carryTracker.TryDropCarriedThing(__instance.PositionHeld, ThingPlaceMode.Near, out _);
            else if (!carried.holdingOwner.TryTransferToContainer(carried, __instance.inventory.innerContainer, false))
                throw new System.InvalidOperationException("倒地时无法保管 " + carried.LabelCap);
        }
        return false;
    }
}
