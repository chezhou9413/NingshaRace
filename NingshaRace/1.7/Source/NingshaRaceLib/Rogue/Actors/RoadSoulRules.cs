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
        explanation?.Append("\n  灵魂态 +5000 kg");
    }
}

//原版倒地时先掉装备再发倒地通知，只有潜入者须保留身上的物品等候复苏或结算。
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
