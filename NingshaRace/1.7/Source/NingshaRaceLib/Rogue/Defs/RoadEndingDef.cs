using System.Collections.Generic;
using Verse;

namespace NingshaRaceLib.Rogue;

//结局负责结算叙事、通关记录、涟漪和固定奖励。
public sealed class RoadEndingDef : Def
{
    public RoadEndingKind kind;
    public int ripples;
    public List<ThingDefCountClass> rewards = new();

    //结局奖励在确认选择结局时发放一次。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (var reward in rewards)
            if (reward.thingDef == null || reward.count < 1) yield return "结局奖励缺少物品或数量无效";
    }
}

public enum RoadEndingKind { Standard, Tutorial, False, True }
