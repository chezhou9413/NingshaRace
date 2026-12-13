using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

public sealed partial class RoadGame
{
    private Dictionary<string, int> extractionSelection = new();
    public IReadOnlyDictionary<string, int> ExtractionSelection => extractionSelection;

    //按实物身份记住未提交的勾选数量，读档时继续同一次清点。
    public void SetExtractionCount(string id, int count)
    {
        if (phase != RoadPhase.Extraction || payoutCommitted) return;
        if (count > 0) extractionSelection[id] = count;
        else extractionSelection.Remove(id);
    }

    //手动清空勾选不改变实物和带出预算。
    public void ClearExtractionSelection()
    {
        if (phase == RoadPhase.Extraction && !payoutCommitted) extractionSelection.Clear();
    }

    //紧急撤离经界面二次确认，只在玩家有控制权的局内阶段受理。
    public void RequestExtraction()
    {
        if (phase is RoadPhase.Route or RoadPhase.Battle)
            BeginExtraction(false, RoadText.Get("Ningsha_Run_Extraction_01"));
    }

    //所有出口统一决定全额或限额结算，死亡现场保留到玩家确定带出物。
    private void BeginExtraction(bool all, string reason)
    {
        //外部卸载战斗地图后，已被原版丢弃的队员没有可清点的实物。
        if (phase == RoadPhase.Battle && region != null && strategy != null) FlushPickups();
        if (merchant != null) LeaveShop();
        EndField();
        roster.RemoveAll(pawn => pawn == null || pawn.Discarded);
        foreach (var pawn in roster)
        {
            RoadActors.KeepForExtraction(pawn, reserve);
            RoadActors.UnpackForExtraction(pawn);
        }
        fullReturn = all;
        exitReason = reason;
        extractionSelection.Clear();
        payoutCommitted = false;
        Go(RoadPhase.Extraction);
        if (all) ConfirmExtraction(null);
    }

    //从实物持有者读取可带出物；局内队员间换装不改变来源或成本。
    private IEnumerable<Thing> ExportItems() => roster.SelectMany(RoadActors.Items).Concat(relics.Items).Where(RoadActors.Exportable);

    //来自现实的同一件实物按零点计费，只有勾选后才发还。
    private int UnitCost(Thing thing) =>
        RoadActors.IsImported(thing) ? 0 : RoadActors.ExportCost(thing);

    //先验证完整选择再打包；已打包的请求只继续落地，不会重复生成奖励。
    public void ConfirmExtraction(IReadOnlyDictionary<string, int> selectedItems)
    {
        if (phase != RoadPhase.Extraction) return;
        if (!payoutCommitted)
        {
            var eligible = ExportItems().ToDictionary(t => t.ThingID);
            extractionCards = null;
            var selection = new List<(Thing item, int count)>();
            if (fullReturn) selection.AddRange(eligible.Values.Select(t => (t, t.stackCount)));
            else
            {
                if (selectedItems == null) return;
                long price = 0;
                foreach (var pair in selectedItems)
                {
                    if (pair.Value == 0) continue;
                    if (!eligible.TryGetValue(pair.Key, out var thing) || pair.Value < 0 || pair.Value > thing.stackCount)
                    { Reject(RoadText.Get("Ningsha_Run_Extraction_02")); return; }
                    price += (long)UnitCost(thing) * pair.Value;
                    selection.Add((thing, pair.Value));
                }
                if (price > Budget) { Reject(RoadText.Get("Ningsha_Run_Extraction_03")); return; }
            }
            var receipt = selection.GroupBy(e => e.item.LabelNoCount).Select(g => g.Key + " ×" + g.Sum(e => e.count)).ToList();
            try { payout.Stage(selection); }
            catch (Exception error)
            {
                Log.Error("[往昔之路] 打包失败：" + error);
                Reject(error.Message);
                return;
            }
            outcome = exitReason + (RoadText.Get("Ningsha_Run_Extraction_04") + " ") + layer + (" " + RoadText.Get("Ningsha_Run_Extraction_05") + " ") + visited.Count + (" " + RoadText.Get("Ningsha_Run_Extraction_06")) +
                (completedEnding?.Story.NullOrEmpty() == false ? completedEnding.Story + "\n\n" : "") +
                (receipt.Count == 0 ? RoadText.Get("Ningsha_Run_Extraction_07") : RoadText.Get("Ningsha_Run_Extraction_08") + string.Join("\n", receipt));
            outcome += GainReport();
            payoutCommitted = true;
            extractionSelection.Clear();
        }
        bool canReturn = homeMap is { Disposed: false } && Find.Maps.Contains(homeMap) && homeCell.InBounds(homeMap);
        bool delivered = payout.Deliver(canReturn ? homeMap : null, homeCell, altar, out bool stored);
        string storageNote = RoadText.Get("Ningsha_Run_Extraction_09");
        if (stored && !outcome.Contains(storageNote)) outcome += "\n\n" + storageNote;
        string pendingNote = RoadText.Get("Ningsha_Run_Extraction_10");
        if (!delivered && !outcome.Contains(pendingNote)) outcome += "\n\n" + pendingNote;
        RoadEncounter.Release(this);
        foreach (var pawn in roster) RoadActors.DisposePawn(pawn);
        roster.Clear();
        if (original is { Discarded: false, Destroyed: false }) RoadActors.MarkOriginal(original, false);
        if (!fullReturn) lastDeathLayer = layer;
        else if (completedEnding != null)
        {
            if (completedEnding.unlockRegion != null) unlockedRegions.Add(completedEnding.unlockRegion.defName);
            ripples += completedEnding.ripples;
            if (completedEnding.kind == RoadEndingKind.Tutorial) lessons++;
            else
            {
                clears++; lastDeathLayer = 1;
                if (completedEnding.kind == RoadEndingKind.True) trueEndings++;
                if (completedEnding.kind == RoadEndingKind.False) falseEndings++;
            }
        }
        if (region?.music != null && Find.MusicManagerPlay.CurrentSong == region.music)
        {
            Find.MusicManagerPlay.Stop();
            Find.MusicManagerPlay.ScheduleNewSong();
        }
        Go(RoadPhase.Summary);
        WriteProgress();
        if (canReturn) CameraJumper.TryJump(homeCell, homeMap);
    }

    //回执在玩家关闭前可随存档重建。
    public void CloseSummary()
    {
        if (phase != RoadPhase.Summary) return;
        ClearRun();
        Go(RoadPhase.Idle);
    }
}
