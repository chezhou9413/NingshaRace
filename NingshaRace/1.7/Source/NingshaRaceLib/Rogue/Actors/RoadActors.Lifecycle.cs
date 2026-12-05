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
            if (original.ParentHolder is Building_RoadAltar holder) holder.ReleaseOriginal();
            if (existing != null) original.health.RemoveHediff(existing);
            return;
        }
        if (original.ParentHolder is Building_RoadAltar) return;
        altar ??= original.Position.GetThingList(original.Map).OfType<Building_RoadAltar>().FirstOrDefault();
        if (altar == null) throw new InvalidOperationException("原小人未到深潜祭坛的中心。");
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
    public static bool IsFatallyDown(Pawn pawn)
    {
        if (pawn.Dead) return true;
        if (!pawn.Downed) return false;
        if (pawn.health.ShouldBeDead()) return true;
        if (pawn.MapHeld == null || WorkGiver_PatientGoToBedTreatment.AnyAvailableDoctorFor(pawn)) return false;
        if (HealthUtility.TicksUntilDeathDueToBloodLoss(pawn) <= GenDate.TicksPerHour) return true;
        return pawn.health.hediffSet.hediffs.Any(h => h.CurStage?.lifeThreatening == true && !h.FullyImmune());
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

    //清除致死伤病并在原地复苏，短时间内由保护状态免受后续伤害。
    public static bool Revive(Pawn pawn, Map map, IntVec3 cell)
    {
        if (pawn.Discarded || map == null || !cell.InBounds(map)) return false;
        bool wasDiver = pawn.health.hediffSet.HasHediff(RoadActorDefs.NingshaRoad_DiverSoul);
        var injuries = pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(h => !h.IsPermanent()).ToList();
        if (pawn.Dead)
        {
            if (!ResurrectionUtility.TryResurrect(pawn, new ResurrectionParams { dontSpawn = true, noLord = true }))
                return false;
        }
        else pawn.health.Notify_Resurrected();
        if (pawn.Dead) return false;
        if (!pawn.Spawned)
        {
            if (Find.WorldPawns.Contains(pawn)) Find.WorldPawns.RemovePawn(pawn);
            pawn.holdingOwner?.Remove(pawn);
            GenSpawn.Spawn(pawn, cell, map);
        }
        if (wasDiver)
        {
            if (!pawn.health.hediffSet.HasHediff(RoadActorDefs.NingshaRoad_DiverSoul))
                pawn.health.AddHediff(RoadActorDefs.NingshaRoad_DiverSoul);
            foreach (var injury in injuries)
            {
                if (pawn.health.hediffSet.hediffs.Contains(injury) || !pawn.health.hediffSet.HasBodyPart(injury.Part)) continue;
                var remaining = HediffMaker.MakeHediff(injury.def, pawn, injury.Part);
                remaining.Severity = injury.Severity * 0.5f;
                if (pawn.health.WouldBeDownedAfterAddingHediff(remaining) || pawn.health.WouldDieAfterAddingHediff(remaining)) continue;
                pawn.health.AddHediff(remaining);
                remaining.Tended(1f, 1f);
            }
        }
        pawn.health.hediffSet.GetFirstHediff<Hediff_RoadSoul>()?.RestoreGear();
        pawn.health.AddHediff(RoadActorDefs.NingshaRoad_ReviveProtection);
        if (pawn.drafter != null) pawn.drafter.Drafted = true;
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
