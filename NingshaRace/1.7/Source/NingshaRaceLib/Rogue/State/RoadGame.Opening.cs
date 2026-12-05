using System;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

public sealed partial class RoadGame
{
    //祭坛作业结束后先选择历史区，原人与冷却仍可完整撤回。
    public void Begin(Pawn pawn, Building_RoadAltar source)
    {
        if (phase != RoadPhase.Idle || !source.Ready || !pawn.Spawned || pawn.Map != source.Map) return;
        if (DefDatabase<RoadRegionDef>.AllDefsListForReading.Count == 0) { Reject("没有可用的历史区。"); return; }
        homeMap = source.Map;
        homeCell = source.Position;
        original = pawn;
        altar = source;
        Find.MainTabsRoot.EscapeCurrentTab(false);
        Find.Selector.ClearSelection();
        Find.DesignatorManager.Deselect();
        Find.Targeter.StopTargeting();
        Find.WorldSelector.ClearSelection();
        CameraJumper.TryJump(homeCell, homeMap);
        Go(RoadPhase.Depth);
    }

    //只有玩家确认的历史区进入本局，从它配置的第一层开始。
    public void ChooseDepth(string id)
    {
        if (phase != RoadPhase.Depth || id == null) return;
        var choice = DefDatabase<RoadRegionDef>.GetNamedSilentFail(id);
        if (choice == null) return;
        string error = choice.ConfigErrors().FirstOrDefault() ?? choice.difficulty.ConfigErrors().FirstOrDefault();
        if (error != null) { Reject(choice.defName + "：" + error); return; }
        region = choice;
        Go(RoadPhase.Strategy);
    }

    //开局尚未提交时关闭选择界面，返回祭坛。
    public void CancelOpening()
    {
        if (phase is not (RoadPhase.Depth or RoadPhase.Strategy)) return;
        Go(RoadPhase.Idle);
        ClearRun();
    }

    //仅在原人安置、装备转移及开局物资发放成功之后记账。
    public void ChooseStrategy(string id)
    {
        if (phase != RoadPhase.Strategy || id == null) return;
        var choice = DefDatabase<RoadStrategyDef>.GetNamedSilentFail(id);
        if (choice == null || !altar.Ready || (region.strategies.Count > 0 && !region.strategies.Contains(choice))) return;
        RoadTransferReceipt transfer = null;
        Pawn diver = null;
        try
        {
            strategy = choice;
            seed = Rand.Int;
            diver = RoadActors.CreateDiver(original);
            if (!reserve.TryAdd(diver, false)) throw new InvalidOperationException("无法安置潜入者。");
            roster.Add(diver);
            transfer = RoadActors.TransferIn(original, diver, MaxSoul);
            ApplyStrategy(diver);
            foreach (var item in RoadActors.Items(diver).ToList()) RegisterCollectible(item.def, false);
            Grant(RoadItems.Soul, strategy.startingSoul);
            Grant(RoadItems.Ash, strategy.startingAsh);
            Grant(RoadItems.Reason, strategy.startingReason);
            Grant(RoadItems.Echo, strategy.startingEcho);
            foreach (var supply in strategy.supplies) Grant(supply.thingDef, supply.count, supply.quality, equip: true);
            StartLayer(1);
            RoadActors.MarkOriginal(original, true, altar);
            altar.CommitCooldown();
            openings++;
            ripples++;
            Go(RoadPhase.Route);
        }
        catch (Exception error)
        {
            transfer?.Rollback();
            RoadActors.MarkOriginal(original, false);
            if (diver != null) RoadActors.DisposePawn(diver);
            CancelOpening();
            Log.Error("[往昔之路] 开局已撤回：" + error);
            Reject("潜入未开始：" + error.Message);
        }
    }

    //整队策略同时作用于先遣者和后来招募的残影。
    private void ApplyStrategy(Pawn pawn)
    {
        if (strategy.teamEffect != null && !pawn.health.hediffSet.HasHediff(strategy.teamEffect))
            pawn.health.AddHediff(strategy.teamEffect);
    }

    //同一局同一节点和用途使用确定的随机序列。
    private System.Random RollFor(string purpose)
    {
        return new System.Random(seed ^ GenText.StableStringHash(region.defName + "/" + layer + "/" + selectedId + "/" + purpose));
    }

    //开放存档级记录给策划事件和深度选择页。
    public int Openings => openings;
    internal int EncounterSeed => RollFor("reinforcements").Next();
    public int Clears => clears;
    public int TrueEndings => trueEndings;
    public int FalseEndings => falseEndings;
    public int Lessons => lessons;
    public int Ripples => ripples;
    public int Looseness => looseness;
    public int LastDeathLayer => lastDeathLayer;
}
