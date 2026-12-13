using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//奖励池中的一项，数量和品质随抽取结果一起保存。
public sealed class RoadPrize
{
    public ThingDef item;
    public List<ThingDef> items = new();
    public List<RoadRecruitDef> recruits = new();
    public bool randomRelic, unique;
    public int declineAsh;
    public int weight = 1, min = 1, max = 1;
    public float chance = 1f;
    public int minLayer = 1, maxLayer = int.MaxValue, minTier = 1, maxTier = int.MaxValue;
    public QualityRange qualityRange = new(QualityCategory.Normal, QualityCategory.Normal);
}

//每个被引用的池抽取一项，交给当前地点或节点展示。
public sealed class RoadPrizePoolDef : Def
{
    public bool useBookWeight;
    public List<RoadPrize> entries = new();

    //检查奖励池及条目的抽取范围。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (entries.Count == 0) yield return "奖励池为空";
        foreach (RoadPrize entry in entries)
        {
            if (entry == null) { yield return "有空奖励条目"; continue; }
            int sources = (entry.item != null ? 1 : 0) + (entry.items.Count > 0 ? 1 : 0) +
                (entry.randomRelic ? 1 : 0) + (entry.recruits.Count > 0 ? 1 : 0);
            if (sources != 1 || entry.items.Contains(null) || entry.recruits.Contains(null) ||
                entry.items.Distinct().Count() != entry.items.Count || entry.recruits.Distinct().Count() != entry.recruits.Count)
                yield return "每条奖励需选择一种来源，清单不能含重复或无效引用";
            if (entry.weight < 0 || entry.min < 1 || entry.max < entry.min || entry.declineAsh < 0 ||
                !RoadRoll.Probability(entry.chance) || entry.minLayer < 1 || entry.maxLayer < entry.minLayer ||
                entry.minTier < 1 || entry.maxTier < entry.minTier)
                yield return "奖励权重、出现条件、数量或拒绝补偿无效";
            if ((int)entry.qualityRange.min > (int)entry.qualityRange.max || (int)entry.qualityRange.max > (int)QualityCategory.Legendary)
                yield return $"{defName} 中 {entry.item?.defName} 的品质范围无效：{entry.qualityRange}";
        }
    }
}
