using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

public sealed partial class RoadGame
{
    private RoadLayer CurrentLayer => region.layers[layer - 1];

    //先生成完整新图，再替换本层位置；以前踏过的节点仍用于全局回执。
    private void StartLayer(int depth)
    {
        var random = new Random(seed ^ GenText.StableStringHash(region.defName + "/layout/" + depth));
        var nextStops = RoadLayout.Build(region.layers[depth - 1], depth, random);
        layer = depth;
        stops = nextStops;
        stopIndex = null;
        currentId = null; selectedId = null; encounterOverride = null; pendingLayer = 0;
        nodeCache = null;
        Grant(RoadItems.Echo, CurrentLayer.enterEcho);
    }

    //入口和所有连线使用位置身份，同一模板在本层可以进入多次。
    private bool CanReach(RoadStop stop) => !visited.Contains(stop.id) &&
        (currentId == null ? stop == stops[0] : CurrentStop.next.Contains(stop.id));

    //确认节点后锁定该位置的骰点、货架或事件选项。
    public void EnterNode(string id)
    {
        if (phase != RoadPhase.Route) return;
        var stop = FindStop(id);
        if (stop == null || !CanReach(stop)) return;
        selectedId = id;
        encounterOverride = null;
        encounterTier = 0;
        var node = stop.node;
        if (node.IsBattle) StartEncounter();
        else if (node.kind == "spring") Go(RoadPhase.Spring);
        else if (node.IsChoice) { RollOptions(); Go(RoadPhase.Location); }
        else CompleteNode();
    }

    //不投骰的首领直接使用成功变体，不显示投骰面板。
    private void StartEncounter()
    {
        if (ActiveNode.rollDice)
        {
            dice = RollFor("d100").Next(100);
            Go(RoadPhase.Dice);
        }
        else { dice = -1; OpenBattle(); }
    }

    //骰点已保存在局面中，读档不会改变关卡变体。
    public void ContinueDice()
    {
        if (phase == RoadPhase.Dice) OpenBattle();
    }

    //CL 负责挂载地图、管理战斗目标和触发出口。
    private void OpenBattle()
    {
        Go(RoadPhase.Battle);
        try
        {
            encounterTier = Tier;
            RoadEncounter.Enter(this, ActiveNode, dice, encounterTier);
            ApplyBattleOption();
            foreach (var relic in obtainedRelics)
            {
                if (relic.GetModExtension<RoadCollectible>()?.cleanseOnEntry != true) continue;
                var affliction = Diver.health.hediffSet.hediffs.FirstOrDefault(h => h.def.isBad && h.def.everCurableByItem &&
                    !h.IsPermanent() && h is not Hediff_MissingPart);
                if (affliction != null) Diver.health.RemoveHediff(affliction);
            }
        }
        catch (Exception error)
        {
            RoadEncounter.Release(this);
            //已选择事件的结果不再发放；保留原选项与库存。
            Go(encounterOverride == null ? RoadPhase.Route : RoadPhase.Location);
            encounterOverride = null;
            pendingOption = -1;
            Log.Error("[往昔之路] 进入关卡失败：" + error);
            Reject("关卡未能开启：" + error.Message);
        }
    }

    //出口汇报成功后回收队伍，按节点配置进入领奖或直接推进。
    public void CompleteEncounter()
    {
        if (phase != RoadPhase.Battle) return;
        RoadEncounter.Release(this);
        if (recruitPrize != null) { ShowPrizeRecruit(RoadPhase.Battle); return; }
        CompleteNode();
    }

    //每个位置只发一次必得物资，事件战斗的奖励与地点奖励可分别配置。
    private void CompleteNode()
    {
        if (visited.Contains(selectedId)) return;
        var node = SelectedNode;
        int tier = encounterTier > 0 ? encounterTier : Tier;
        IEnumerable<RoadPrizePoolDef> pools = node.rewardPools;
        if (encounterOverride is { } encounter && encounter != node)
        {
            pools = pools.Concat(encounter.rewardPools);
            GrantList(encounter.guaranteedRewards);
        }
        GrantList(node.guaranteedRewards);
        BuildOffers(pools, tier);
        encounterTier = 0;
        encounterOverride = null;
        currentId = selectedId;
        visited.Add(currentId);
        nodeCache = null;
        optionStock.Clear();
        if (offers.Count > 0) Go(RoadPhase.Reward);
        else AfterNode();
    }

    //各池各抽一次；重复列出池可以增加席位，优先展示不同物品。
    private void BuildOffers(IEnumerable<RoadPrizePoolDef> pools, int tier)
    {
        offers.Clear();
        var random = RollFor("prize");
        var quality = RollFor("prize.quality");
        foreach (var pool in pools)
        {
            var prize = RollPrize(pool, random, quality, tier, offers);
            if (prize != null) offers.Add(prize);
        }
    }


    //发放已展示的一项或放弃，全程沿用抽取时记录的数量与品质。
    public void ChooseReward(string id)
    {
        if (phase != RoadPhase.Reward) return;
        if (id != null)
        {
            if (!int.TryParse(id, out int index) || index < 0 || index >= offers.Count) return;
            var selected = offers[index];
            if (selected.recruit != null)
            {
                recruitPrize = selected;
                offers.Clear();
                ShowPrizeRecruit(RoadPhase.Reward);
                return;
            }
            GivePrize(selected.item);
        }
        offers.Clear();
        AfterNode();
    }

    //超出魂上限的份数按本历史区的汇率折成灰。
    private void GivePrize(ThingDefCountClass prize)
    {
        if (prize.thingDef != RoadItems.Soul) { Grant(prize.thingDef, prize.count, prize.quality); return; }
        int accepted = Math.Min(Math.Max(0, MaxSoul - Soul), prize.count);
        Grant(RoadItems.Soul, accepted);
        Grant(RoadItems.Ash, (prize.count - accepted) * region.overflowAshPerSoul);
    }

    //有出边继续探索，没有出边则进入层间流程。
    private void AfterNode()
    {
        if (CurrentStop.next.Count == 0) { FinishLayer(); return; }
        Go(RoadPhase.Route);
        if (CurrentStop.node.recruitAfter && roster.Count < TeamLimit && CountResource(RoadItems.Scroll) > 0) OpenRecruit();
    }

    //泉水的回复比例来自节点，撤离共用正式结算入口。
    public void VisitSpring(bool leave)
    {
        if (phase != RoadPhase.Spring) return;
        if (leave)
        {
            currentId = selectedId;
            visited.Add(currentId);
            BeginExtraction(true, "泉水安全撤离");
        }
        else
        {
            foreach (Pawn pawn in roster.Where(p => !p.Dead)) HealWounds(pawn, SpringHealing);
            CompleteNode();
        }
    }
}
