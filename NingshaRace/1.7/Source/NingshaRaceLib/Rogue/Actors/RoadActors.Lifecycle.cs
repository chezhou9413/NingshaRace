using System;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace NingshaRaceLib.Rogue;

//管理现实原人和局内角色的存放、死亡与回收。
public static partial class RoadActors
{
    //把原人置于所在祭坛的停滞容器，结束时在祭坛中心恢复。
    public static void MarkOriginal(Pawn original, bool diving, Building_RoadAltar altar = null)
    {
        var def = RoadActorDefs.NingshaRoad_OriginalDiving;
        var existing = original.health.hediffSet.GetFirstHediffOfDef(def);
        if (!diving)
        {
            if (original.ParentHolder is Building_RoadAltar { Spawned: true } holder) holder.ReleaseOriginal();
            if (existing != null) original.health.RemoveHediff(existing);
            return;
        }
        if (original.ParentHolder is Building_RoadAltar) return;
        altar ??= original.Position.GetThingList(original.Map).OfType<Building_RoadAltar>().FirstOrDefault();
        if (altar == null) throw new InvalidOperationException(RoadText.Get("Ningsha_Road_ActorsLifecycle_01"));
        altar.HoldOriginal(original);
        try
        {
            if (existing == null) original.health.AddHediff(def);
        }
        catch
        {
            altar.ReleaseOriginal();
            throw;
        }
    }

    //区分一般可恢复倒地和需要消耗可塑之魂的临死状态。
    public static bool IsFatallyDown(Pawn pawn, int fatalBleedTicks)
    {
        if (pawn.Dead) return true;
        if (!pawn.Downed) return false;
        if (pawn.health.ShouldBeDead()) return true;
        if (pawn.MapHeld == null) return false;
        //仅在确有致命风险时查询医生，避免普通倒地期间逐刻搜索路径。
        if (HealthUtility.TicksUntilDeathDueToBloodLoss(pawn) <= fatalBleedTicks)
            return !WorkGiver_PatientGoToBedTreatment.AnyAvailableDoctorFor(pawn);
        foreach (var h in pawn.health.hediffSet.hediffs)
            if (h.CurStage?.lifeThreatening == true && !h.FullyImmune())
                return !WorkGiver_PatientGoToBedTreatment.AnyAvailableDoctorFor(pawn);
        return false;
    }

    //优先使用尸体或倒地者当前所在格，尸体消失时读取死亡记录。
    public static IntVec3 RevivalCell(Pawn pawn, Map map)
    {
        if (map == null) return IntVec3.Invalid;
        if (pawn.Corpse is { Destroyed: false, SpawnedOrAnyParentSpawned: true } corpse)
            return corpse.MapHeld == map ? corpse.PositionHeld : IntVec3.Invalid;
        if (!pawn.Dead && pawn.MapHeld == map) return pawn.PositionHeld;
        return pawn.health.hediffSet.GetFirstHediff<Hediff_RoadSoul>()?.DeathCellOn(map) ?? IntVec3.Invalid;
    }

    //场景尸体沿用原版保存方式，失去尸体的死者由本局容器深存。
    public static void KeepForExtraction(Pawn pawn, ThingOwner<Pawn> reserve)
    {
        if (!pawn.Dead) return;
        var corpse = pawn.Corpse;
        if (corpse is { Destroyed: false, SpawnedOrAnyParentSpawned: true }) return;
        reserve.removeContentsIfDestroyed = false;
        if (!reserve.Contains(pawn) && !reserve.TryAddOrTransfer(pawn, false))
            throw new InvalidOperationException("无法保管死亡潜入者及其结算物资。");
        if (Find.WorldPawns.Contains(pawn)) Find.WorldPawns.RemovePawn(pawn);
        if (corpse is { Destroyed: false }) corpse.Destroy(DestroyMode.Vanish);
    }

    //恢复本局角色的战斗状态，保留植入物、永久病症、种族和局内强化。
    internal static void RestoreCondition(Pawn pawn)
    {
        var health = pawn.health;
        var set = health.hediffSet;
        if (pawn.needs?.food is { } food) food.CurLevelPercentage = 1f;
        if (pawn.needs?.rest is { } rest) rest.CurLevelPercentage = 1f;
        pawn.stances?.stunner.StopStun();
        foreach (var missing in set.GetMissingPartsCommonAncestors().ToArray())
            if (!set.PartOrAnyAncestorHasDirectlyAddedParts(missing.Part))
                health.RestorePart(missing.Part, checkStateChange: false);
        foreach (var h in set.hediffs.ToArray())
        {
            if (h is Hediff_Implant or Hediff_MissingPart || h.IsPermanent() || h.def.chronic || h.def.IsAddiction) continue;
            if (h.def != HediffDefOf.Anesthetic && h.def != HediffDefOf.BloodLoss &&
                h is not Hediff_Injury && !(h.def.isBad && h.def.everCurableByItem)) continue;
            if (set.hediffs.Contains(h)) health.RemoveHediff(h);
        }
        health.CheckForStateChange(null, null);
    }

    //死亡时才调用原版复活流程，活着的潜入者直接解除战斗伤病。
    public static bool Revive(Pawn pawn, Map map, IntVec3 cell)
    {
        if (pawn.Discarded || map == null || !cell.InBounds(map)) return false;
        if (pawn.Dead)
        {
            if (!ResurrectionUtility.TryResurrect(pawn, new ResurrectionParams { dontSpawn = true, noLord = true }))
                return false;
            if (pawn.Dead) return false;
            if (Find.WorldPawns.Contains(pawn)) Find.WorldPawns.RemovePawn(pawn);
            pawn.holdingOwner?.Remove(pawn);
            GenSpawn.Spawn(pawn, cell, map);
            if (!pawn.health.hediffSet.HasHediff(RoadActorDefs.NingshaRoad_DiverSoul))
                pawn.health.AddHediff(RoadActorDefs.NingshaRoad_DiverSoul);
            pawn.health.hediffSet.GetFirstHediff<Hediff_RoadSoul>()?.RestoreGear();
        }
        RestoreCondition(pawn);
        if (pawn.Dead || pawn.Downed) return false;
        pawn.health.AddHediff(RoadActorDefs.NingshaRoad_ReviveProtection);
        if (pawn.Spawned && pawn.drafter != null) pawn.drafter.Drafted = true;
        return true;
    }

    //清除领主、队伍与社交引用，销毁未带出的真实物品和角色本体。
    public static void DisposePawn(Pawn pawn)
    {
        if (pawn == null || pawn.Discarded) return;
        pawn.GetLord()?.RemovePawn(pawn);
        pawn.GetCaravan()?.RemovePawn(pawn);
        pawn.relations?.ClearAllRelations();
        if (pawn.Corpse is { } corpse && !corpse.Destroyed)
        {
            corpse.InnerPawn = null;
            corpse.Destroy(DestroyMode.Vanish);
        }
        pawn.holdingOwner?.Remove(pawn);
        pawn.health.hediffSet.GetFirstHediff<Hediff_RoadSoul>()?.GetDirectlyHeldThings().ClearAndDestroyContents();
        pawn.carryTracker?.innerContainer.ClearAndDestroyContents();
        pawn.inventory?.DestroyAll();
        pawn.equipment?.DestroyAllEquipment();
        pawn.apparel?.DestroyAll();
        if (!pawn.Destroyed) pawn.Destroy(DestroyMode.Vanish);
        pawn.SetFactionDirect(null);
        if (Find.WorldPawns.Contains(pawn)) Find.WorldPawns.RemoveAndDiscardPawnViaGC(pawn);
        else if (!pawn.Discarded) pawn.Discard(silentlyRemoveReferences: true);
    }
}
