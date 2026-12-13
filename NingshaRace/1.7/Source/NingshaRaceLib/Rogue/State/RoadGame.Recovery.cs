using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//将合法阶段、关卡提交和存档恢复集中在当前游戏的局面上。
public sealed partial class RoadGame
{
    private Dictionary<string, int> acquiredTotals = new();
    private HashSet<string> blockedStops = new();
    private bool checkAfterLoad, pendingAutosave;
    private string settlingId;
    private int grantedCount;

    //同一阶段允许连续经过无奖励节点。已进入结算后不可返回战斗。
    private bool Allows(RoadPhase target)
    {
        if (target == RoadPhase.Extraction) return phase is not (RoadPhase.Idle or RoadPhase.Depth or RoadPhase.Strategy or RoadPhase.Summary or RoadPhase.Extraction);
        return phase switch
        {
            RoadPhase.Idle => target == RoadPhase.Depth,
            RoadPhase.Depth => target is RoadPhase.Strategy or RoadPhase.Idle,
            RoadPhase.Strategy => target is RoadPhase.Route or RoadPhase.Idle,
            RoadPhase.Route => target is RoadPhase.Route or RoadPhase.Dice or RoadPhase.Battle or RoadPhase.Spring or RoadPhase.Location or RoadPhase.Reward or RoadPhase.Recruit or RoadPhase.Passage,
            RoadPhase.Dice => target is RoadPhase.Battle or RoadPhase.Route or RoadPhase.Location,
            RoadPhase.Battle => target is RoadPhase.Route or RoadPhase.Location or RoadPhase.Reward or RoadPhase.Recruit or RoadPhase.Passage,
            RoadPhase.Location => target is RoadPhase.Dice or RoadPhase.Battle or RoadPhase.Reward or RoadPhase.Recruit or RoadPhase.Route or RoadPhase.Passage,
            RoadPhase.Spring => target is RoadPhase.Route or RoadPhase.Reward or RoadPhase.Passage,
            RoadPhase.Reward => target is RoadPhase.Route or RoadPhase.Recruit or RoadPhase.Passage,
            RoadPhase.Recruit => target is RoadPhase.Route or RoadPhase.Reward or RoadPhase.Passage or RoadPhase.Location,
            RoadPhase.Passage => target == RoadPhase.Route,
            RoadPhase.Extraction => target == RoadPhase.Summary,
            RoadPhase.Summary => target == RoadPhase.Idle,
            _ => false
        };
    }

    //现实地图会同步运行，战斗与读档都要确认原人仍由这座祭坛收容。
    private bool OriginalInAltar => homeMap is { Disposed: false } && altar is { Spawned: true } &&
        altar.Map == homeMap && original is { Dead: false } && original.ParentHolder == altar;

    //读档完成并重建地图索引后再检查，不在反序列化期间移动实体。
    public override void LoadedGame() => checkAfterLoad = true;

    //孤立的原人应当返回祭坛旁。仅清理由本玩法标记的复制体。
    private void CheckLoadedRun()
    {
        checkAfterLoad = false;
        bool playing = phase is not (RoadPhase.Idle or RoadPhase.Depth or RoadPhase.Strategy or RoadPhase.Summary);
        foreach (var map in Find.Maps.ToArray())
        {
            foreach (var building in map.listerThings.ThingsOfDef(ThingDef.Named("NingshaRoad_DiveAltar")).OfType<Building_RoadAltar>())
                if (building.HeldOriginal is Pawn held && (!playing || held != original))
                {
                    Log.Warning("[往昔之路] 释放失联的祭坛持有者 " + held.ThingID);
                    RoadActors.MarkOriginal(held, false);
                }
            foreach (var pawn in map.mapPawns.AllPawnsSpawned.ToArray())
            {
                if (pawn.health.hediffSet.HasHediff(RoadActorDefs.NingshaRoad_OriginalDiving) && (!playing || pawn != original))
                    RoadActors.MarkOriginal(pawn, false);
                if (pawn.health.hediffSet.HasHediff(RoadActorDefs.NingshaRoad_DiverSoul) && (!playing || !roster.Contains(pawn)))
                {
                    Log.Warning("[往昔之路] 清理失联的潜入者 " + pawn.ThingID);
                    RoadActors.DisposePawn(pawn);
                }
            }
        }
        if (!playing)
        {
            if (phase is RoadPhase.Depth or RoadPhase.Strategy && (original == null || altar == null || phase == RoadPhase.Strategy && region == null)) CancelOpening();
            return;
        }
        if (original != null && altar != null && !original.Dead) altar.RestoreHold(original);
        if (phase == RoadPhase.Extraction)
        {
            roster.RemoveAll(p => p == null || p.Discarded);
            if (payoutCommitted || fullReturn) ConfirmExtraction(null);
            return;
        }
        candidates.RemoveAll(x => x == null);
        offers.RemoveAll(x => x == null || x.item?.thingDef == null && x.recruit == null);
        obtainedRelics.RemoveAll(x => x?.GetModExtension<RoadCollectible>()?.relic != true);
        if (phase == RoadPhase.Battle) pickupsPending = true;
        bool broken = phase == RoadPhase.Reward && !offers.Any(o => !o.received) ||
            phase == RoadPhase.Recruit && (previewPawns.Count != candidates.Count || candidates.Count == 0 || previewPawns.Any(p => p == null || p.Discarded)) ||
            !OriginalInAltar ||
            region == null || strategy == null || layer < 1 || layer > region.layers.Count || Diver == null ||
            roster.Any(x => x == null || x.Discarded) || stops.Count == 0 || stops.Any(x => x?.node == null || string.IsNullOrEmpty(x.id)) ||
            stops.Select(x => x.id).Distinct().Count() != stops.Count || !RoadLayout.Connected(stops) ||
            region.difficulty == null || region.difficulty.tiers.Count == 0 ||
            encounterTier > region.difficulty.tiers.Count ||
            phase == RoadPhase.Battle && (BattleLevel == null || levelMap?.Disposed == true) ||
            phase is RoadPhase.Reward or RoadPhase.Spring or RoadPhase.Battle && SelectedStop == null ||
            currentId != null && CurrentStop == null || selectedId != null && SelectedStop == null ||
            phase == RoadPhase.Location && SelectedStop?.node.kind == "shop" && merchant == null ||
            phase == RoadPhase.Battle && (levelMap == null || string.IsNullOrEmpty(instanceId)) ||
            phase is RoadPhase.Location or RoadPhase.Dice && (SelectedStop == null || optionStock.Any(x => x.index < 0 || x.index >= SelectedNode.options.Count)) ||
            phase == RoadPhase.Passage && (pendingLayer < 1 || pendingLayer > region.layers.Count);
        if (broken) RecoverRun(RoadText.Get("Ningsha_Run_Recovery_01"));
    }

    //已打包的物品继续投放，未结算的局面按紧急脱出处理。
    internal void RecoverRun(string reason)
    {
        Log.Warning($"[往昔之路] {reason}，阶段 {phase}，层 {layer}，位置 {selectedId}");
        if (phase is RoadPhase.Depth or RoadPhase.Strategy) CancelOpening();
        else if (phase == RoadPhase.Extraction)
        {
            if (payoutCommitted || fullReturn) ConfirmExtraction(null);
        }
        else if (phase is not (RoadPhase.Idle or RoadPhase.Summary)) BeginExtraction(false, reason);
    }

    //在节点状态稳定且原版允许保存时提交一次自动保存。
    private void SaveCompletedNode()
    {
        if (!pendingAutosave || phase is RoadPhase.Battle or RoadPhase.Dice or RoadPhase.Extraction || GameDataSaveLoader.SavingIsTemporarilyDisabled) return;
        pendingAutosave = false;
        if (Prefs.AutosaveIntervalDays > 0)
            LongEventHandler.QueueLongEvent(Current.Game.autosaver.DoAutosave, "Autosaving", false, null);
    }

    //只累计本次获得的数量，消耗和带出不反向扣减。
    private void RecordGain(ThingDef def, int count)
    {
        if (count > 0) acquiredTotals[def.defName] = acquiredTotals.GetValueOrDefault(def.defName) + count;
    }

    //显示已消耗的战利品，保留缺失定义的名称供排查。
    private string GainReport() => acquiredTotals.Count == 0 ? "" : RoadText.Get("Ningsha_Run_Recovery_02") +
        string.Join("\n", acquiredTotals.OrderBy(e => e.Key).Select(e =>
            (DefDatabase<ThingDef>.GetNamedSilentFail(e.Key)?.label ?? e.Key) + " ×" + e.Value));
}
