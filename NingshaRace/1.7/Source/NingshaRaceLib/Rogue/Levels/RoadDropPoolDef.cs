using System.Collections.Generic;
using Verse;

namespace NingshaRaceLib.Rogue;

//生成器所用的掉落池，行内按入场时锁定的难度独立判定。
public sealed class RoadDropPoolDef : Def
{
    public List<RoadDropEntry> entries = new();

    //让配置错误在读取 Def 时就定位到具体掉落池。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (var entry in entries)
            if (entry.items.Count == 0 || entry.items.Contains(null) || entry.tier < 0
                || !RoadRoll.Probability(entry.chance) || entry.amount.min < 1 || entry.amount.max < entry.amount.min || entry.overflowAshPerSoul < 0)
                yield return defName + " 包含无效的掉落项、难度、概率或数量。";
    }
}

//同一行的备选物品等概率选一项；一次性标记属于当前战斗实例。
public sealed class RoadDropEntry
{
    public List<ThingDef> items = new();
    public float chance = 1f;
    public IntRange amount = new(1, 1);
    public int tier;
    public string onceTag;
    public int overflowAshPerSoul;
}
