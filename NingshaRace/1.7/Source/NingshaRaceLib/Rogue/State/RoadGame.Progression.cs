using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace NingshaRaceLib.Rogue;

public sealed partial class RoadGame
{
    //锁定本次可进入的下一层，显示选项或读档时不会重新判定隐藏入口。
    private void FinishLayer()
    {
        var random = RollFor("nextLayer");
        pendingLayer = 0;
        bool Available(int depth)
        {
            var target = region.layers[depth - 1];
            if (Echo < target.minEcho || (target.requiresPass && !hiddenPass)) return false;
            float chance = target.entryChance;
            if (target.requiresPass && chance > 0f) chance = Math.Min(1f, chance + Band(Tier).hiddenChanceBonus);
            return RoadRoll.Pass(random, chance);
        }

        if (CurrentLayer.exits.Count > 0)
        {
            var candidates = CurrentLayer.exits.Where(link => link.weight > 0 && Available(link.layer)).ToList();
            if (candidates.Count > 0) pendingLayer = RoadRoll.Pick(random, candidates, l => l.weight).layer;
        }
        else
        {
            for (int next = layer + 1; next <= region.layers.Count; next++)
                if (Available(next)) { pendingLayer = next; break; }
        }
        if (pendingLayer == 0) FinishEnding(CurrentLayer.ending ?? region.ending);
        else if (CurrentLayer.ending != null) Go(RoadPhase.Passage);
        else AdvanceLayer();
    }

    //跨层选项仅使用通关时已确定的目标。
    private IReadOnlyList<RoadCard> PassageCards() => new[]
    {
        new RoadCard("advance", RoadText.Get("Ningsha_Run_Progression_01"), region.layers[pendingLayer - 1].label, "UI/Rogue/Route"),
        new RoadCard("finish", CurrentLayer.ending.label, CurrentLayer.ending.Story, "UI/Rogue/Final")
    };

    //确认深入后才增加跨层涟漪和目标层配置的颤音。
    private void AdvanceLayer()
    {
        StartLayer(pendingLayer);
        ripples += region.ripplesPerLayer;
        Go(RoadPhase.Route);
    }

    //结局定义同时控制发放、叙事与结算后的全局记录。
    private void FinishEnding(RoadEndingDef ending)
    {
        completedEnding = ending;
        GrantList(ending.rewards);
        BeginExtraction(true, ending.LabelCap.ToString());
    }

    //直接发放的物资按 XML 中配置的数量与品质进入队伍背包。
    private void GrantList(List<ThingDefCountClass> rewards)
    {
        foreach (var reward in rewards)
            if (!AlreadyOwned(reward.thingDef)) Grant(reward.thingDef, reward.count, reward.quality);
    }
}
