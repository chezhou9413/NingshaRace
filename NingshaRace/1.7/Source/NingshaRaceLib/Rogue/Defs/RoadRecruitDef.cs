using System.Collections.Generic;
using Verse;

namespace NingshaRaceLib.Rogue;

//一名候选残影及招募时需要支付的蛇之理性。
public sealed class RoadRecruitDef : Def
{
    public PawnKindDef pawnKind;
    public int cost;
    public string iconPath;
    public int minLayer = 1, minEcho;
    public float chance = 1f, weight = 1f;

    //检查候选出现条件、费用和角色模板。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        if (pawnKind == null || cost < 0 || minLayer < 1 || minEcho < 0 || !RoadRoll.Probability(chance) || !float.IsFinite(weight) || weight < 0)
            yield return "残影模板、费用或出现条件无效";
    }
}
