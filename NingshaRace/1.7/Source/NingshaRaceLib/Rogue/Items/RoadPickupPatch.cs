using HarmonyLib;
using Verse;

namespace NingshaRaceLib.Rogue;

//手动拾起技能书时直接通知学习，避免等到下一次稀疏更新。
[HarmonyPatch]
internal static class RoadPickupPatch
{
    //仅在潜入者手动拾取可塑之魂时限制持有量。
    [HarmonyPostfix, HarmonyPatch(typeof(ThingOwner), nameof(ThingOwner.CanAcceptAnyOf))]
    private static void Limit(ThingOwner __instance, Thing item, ref bool __result)
    {
        if (!__result || __instance.Owner is not Pawn_InventoryTracker bag || item.def != RoadItems.Soul ||
            RoadGame.Active is not { Phase: RoadPhase.Battle } run || run.Diver != bag.pawn ||
            item.holdingOwner?.Owner is Hediff_RoadSoul || item.holdingOwner?.Owner == bag.pawn.carryTracker) return;
        if (run.Soul >= run.MaxSoul) __result = false;
    }

    //真正放入背包后再登记，拒绝拾取不会触发任何效果。
    [HarmonyPostfix, HarmonyPatch(typeof(ThingOwner), "NotifyAdded")]
    private static void Added(ThingOwner __instance, Thing item)
    {
        if (__instance.Owner is not Pawn_InventoryTracker bag) return;
        var game = RoadGame.Active;
        if (game is { Phase: RoadPhase.Battle } && game.Diver == bag.pawn) game.PickedUp(item, item.stackCount);
        else if (bag.pawn.Spawned && bag.pawn.Map != game?.LevelMap && item.TryGetComp<CompRoadCollectible>() is { } comp)
            comp.Equip(bag.pawn);
    }

    //叠入已有物品不会调用普通加入通知。
    [HarmonyPostfix, HarmonyPatch(typeof(ThingOwner), "NotifyAddedAndMergedWith")]
    private static void Merged(ThingOwner __instance, Thing item, int mergedCount)
    {
        if (__instance.Owner is Pawn_InventoryTracker bag && RoadGame.Active is { Phase: RoadPhase.Battle } game &&
            game.Diver == bag.pawn) game.PickedUp(item, mergedCount);
    }
}
