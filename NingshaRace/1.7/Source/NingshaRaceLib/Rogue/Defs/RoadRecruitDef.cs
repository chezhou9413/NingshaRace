using System.Collections.Generic;
using Verse;

namespace NingshaRaceLib.Rogue;

//一名候选残影及招募时需要支付的蛇之理性。
public sealed class RoadRecruitDef : Def
{
    public PawnKindDef pawnKind;
    public int cost;
    public string iconPath, portraitPath, tier = "低费";
    public bool reviveOnClear;
    public float aiWeight = 1f;

    //招募前展示确定的装备与技艺，避免生成临时角色污染世界池。
    public string Preview()
    {
        var kit = pawnKind.GetModExtension<RoadEchoLoadout>();
        return description + "\n" + tier + " · " + string.Format(RoadText.Get("Ningsha_Recruit_Cost"), cost) + "\n" + kit?.weapon?.label +
            (kit?.skills.Count > 0 ? "\n" + string.Join("、", kit.skills.ConvertAll(x => x.label)) : "") +
            (reviveOnClear ? "\n" + RoadText.Get("Ningsha_Recruit_Revive") : "");
    }
    public int minLayer = 1, minEcho;
    public float chance = 1f, weight = 1f;

    //检查候选出现条件、费用和角色模板。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        if (pawnKind == null || cost < 0 || minLayer < 1 || minEcho < 0 || !RoadRoll.Probability(chance) || !float.IsFinite(weight) || weight < 0 || !float.IsFinite(aiWeight) || aiWeight < 0)
            yield return "残影模板、费用或出现条件无效";
    }
}
