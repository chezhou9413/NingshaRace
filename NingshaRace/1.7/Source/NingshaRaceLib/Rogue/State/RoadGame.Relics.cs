using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//遗物和书籍均保留实物，遗物有专用持有者，普通物品不进入该容器。
public sealed partial class RoadGame
{
    private string rewardNote;
    private RoadNodeDef replacementNode;
    private RoadRelicHolder relics;
    //唯一性限制抽取与商店库存，同类常驻状态始终只挂一份。
    private bool AlreadyOwned(ThingDef def) => obtainedRelics.Contains(def) && def.GetModExtension<RoadCollectible>().unique;

    internal bool RelicEffect(Pawn pawn, HediffDef effect) => pawn == Diver &&
        obtainedRelics.Any(d => d.GetModExtension<RoadCollectible>()?.carrierEffect == effect);

    //召唤时读取实际召唤者，残影走独立的创建流程。
    public static void ApplySummonEffects(Pawn caster, Pawn summon)
    {
        var run = Active;
        IEnumerable<ThingDef> defs = run?.Diver == caster ? run.obtainedRelics : RoadActors.Items(caster).Select(t => t.def);
        foreach (var def in defs)
            if (def.GetModExtension<RoadCollectible>()?.summonEffect is { } effect)
                summon.health.GetOrAddHediff(effect);
        if (run?.LevelMap == summon.Map && summon.Spawned) run.ApplyField(summon);
    }

    //遗物优先于可塑之魂，复苏成功后才开始计算冷却。
    private readonly List<(Pawn pawn, CompRoadCollectible heart)> heartRevivals = new();

    //现实死亡由原版完整处理，复苏不能嵌套进死亡回调。
    internal void QueueHeart(Pawn pawn, CompRoadCollectible heart) => heartRevivals.Add((pawn, heart));

    //只在原尸体仍处于地图上时取回复苏目标。
    private void ProcessHearts()
    {
        for (int i = heartRevivals.Count - 1; i >= 0; i--)
        {
            var (pawn, heart) = heartRevivals[i];
            heartRevivals.RemoveAt(i);
            if (pawn.Corpse is not { Spawned: true } || !heart.Ready || heart.parent.Destroyed) continue;
            if (ResurrectionUtility.TryResurrect(pawn) && pawn.Spawned) heart.TriggerHeart(pawn);
        }
    }

    //按持有顺序优先使用已就绪的复苏遗物。
    private bool TryHeart(Pawn pawn)
    {
        var comp = relics.Items.FirstOrDefault(t => t.def.GetModExtension<RoadCollectible>().revive &&
            t.TryGetComp<CompRoadCollectible>() is { Ready: true })?.TryGetComp<CompRoadCollectible>();
        if (comp == null || !comp.Ready || !RoadActors.Revive(pawn, levelMap, RoadActors.RevivalCell(pawn, levelMap))) return false;
        comp.TriggerHeart(pawn);
        RoadVisuals.NotifyRevived(pawn, comp.parent.def);
        return true;
    }

    //已解锁策略和开发模式下的扩展策略共用同一检查。
    private IEnumerable<RoadStrategyDef> StrategyChoices()
    {
        foreach (var item in DefDatabase<RoadStrategyDef>.AllDefsListForReading)
        {
            bool listed = region.strategies.Count == 0 || region.strategies.Contains(item);
            if (!item.locked && listed || item.locked && (Prefs.DevMode || item.unlockClears >= 0 && clears >= item.unlockClears))
                yield return item;
        }
    }

    //普通奖励、祭礼、商店和关底使用同一份去重候选。
    private IEnumerable<ThingDef> AvailableRelics()
    {
        relicCatalog ??= DefDatabase<ThingDef>.AllDefsListForReading
            .Where(d => d.GetModExtension<RoadCollectible>()?.relic == true).OrderBy(d => d.defName, StringComparer.Ordinal).ToList();
        return relicCatalog.Where(d => !AlreadyOwned(d));
    }

    //抽完即止，永不以普通资源补位。
    private void RollRelics(int count)
    {
        offers.Clear();
        var rng = RollFor("relic");
        foreach (var def in AvailableRelics().OrderBy(_ => rng.Next()).Take(count))
            offers.Add(new RoadOffer { item = new ThingDefCountClass(def, 1) });
    }

    //灵视只揭示本层信息，不改变出边。
    private void RevealLayer()
    {
        int count = 0;
        foreach (var relic in obtainedRelics)
        {
            var data = relic.GetModExtension<RoadCollectible>();
            if (data.revealNodes) count = Math.Max(count, data.revealCount > 0 ? data.revealCount : Rules.revealCount);
        }
        if (count > 0)
        {
            var random = RollFor("vision");
            foreach (var stop in stops.Where(s => s.hidden && s != stops[0]).OrderBy(_ => random.Next()).Take(count))
                stop.hidden = false;
        }
        if (replacementNode != null && stops[0].next.Count != 0) ReplaceByEvent(stops[0]);
    }

    //铜镜不覆盖关底，跨层时将替换留给下一层入口。
    private void ApplyNextEvent()
    {
        if (replacementNode == null) return;
        var stop = CurrentStop.next.Select(FindStop).FirstOrDefault(s => s.next.Count > 0);
        if (stop != null) ReplaceByEvent(stop);
    }

    //保留位置身份，原有路线不需要重连。
    private void ReplaceByEvent(RoadStop stop)
    {
        stop.node = replacementNode;
        stop.hidden = false;
        replacementNode = null;
        nodeCache = null;
    }

    //首次获得效果只在本局授予，现实带入的遗物不重复结算。
    private void ApplyAcquisition(RoadCollectible item)
    {
        if (item.healOnAcquire > 0) HealWounds(Diver, item.healOnAcquire);
        if (item.gains.Count > 0) GrantList(item.gains);
        if (item.replacementNode != null) replacementNode = item.replacementNode;
        if (item.unlockPass) hiddenPass = true;
    }

    //同一件遗物不占背包空间，保留实物来源、耐久与带出价值。
    private void StoreRelic(Thing thing)
    {
        if (thing.def.GetModExtension<RoadCollectible>()?.relic != true) return;
        if (!relics.Items.TryAddOrTransfer(thing, false))
            throw new InvalidOperationException("无法保存遗物：" + thing.LabelCap);
    }
}
