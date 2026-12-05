using System.Collections.Generic;
using System.Linq;
using Verse;

namespace NingshaRaceLib.Rogue;

//节点模板可用于手工连线或随机行，地图变体仍由 CL 工程维护。
public sealed class RoadNodeDef : Def
{
    public string kind = "battle";
    public string difficulty, rewardPreview, iconPath;
    public List<string> next = new();
    public List<RoadPrizePoolDef> rewardPools = new();
    public List<ThingDefCountClass> guaranteedRewards = new();
    public List<RoadNodeOption> options = new();
    public IntRange optionCount = new(3);
    public float springHealing = 0.5f;
    public bool recruitAfter, rollDice = true;
    public RoadDiceRules dice;
    public int row, lane;

    public bool IsBattle => kind is "battle" or "elite" or "boss" or "final";
    public bool IsChoice => kind is "event" or "ritual" or "shop";

    //引用错误和无法完成的节点在加载时带上模板名报告。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        if (!IsBattle && !IsChoice && kind is not ("spring" or "reward")) yield return $"{defName} 的节点类型无效：{kind}";
        if (IsBattle && GetModExtension<RoadLevelExtension>()?.template == null) yield return $"{defName} 缺少 CL 变体工程";
        if (dice != null && !dice.Valid) yield return "骰面四档的总和应为 100";
        if (!RoadRoll.Probability(springHealing) || optionCount.min < 0 || optionCount.max < optionCount.min) yield return "回复比例或选项抽取数量无效";
        if (rewardPools.Contains(null) || guaranteedRewards.Any(x => x.thingDef == null || x.count < 1)) yield return "奖励配置含无效引用或数量";
        if (IsChoice && options.Count == 0) yield return "交互节点必须定义选项";
        foreach (var option in options)
        {
            if (option == null) { yield return "存在空选项"; continue; }
            foreach (string error in option.Errors()) yield return defName + " / " + option.label + "：" + error;
        }
    }
}

//供事件、祭礼与商店共用的选择，可配置出现条件、费用、库存与结果。
public sealed class RoadNodeOption
{
    public string label, description, iconPath;
    public bool guaranteed, fixedPrice, unlockPass;
    public float chance = 1f, weight = 1f;
    public int minLayer = 1, minEcho, minLooseness, stock = 1, looseness;
    public List<ThingDefCountClass> costs = new(), rewards = new();
    public RoadPrizePoolDef prizePool;
    public RoadNodeDef battle;
    public RoadEndingDef ending;

    //费用种类必须唯一，避免同一份余额被重复计价。
    public IEnumerable<string> Errors()
    {
        if (label.NullOrEmpty() || !RoadRoll.Probability(chance) || !float.IsFinite(weight) || weight < 0 ||
            minLayer < 1 || minEcho < 0 || minLooseness < 0 || stock < 1) yield return "名称、出现条件、权重或库存无效";
        if (costs.Concat(rewards).Any(x => x.thingDef == null || x.count < 1) || costs.Select(x => x.thingDef).Distinct().Count() != costs.Count)
            yield return "费用或奖励物品无效，或费用包含相同物品";
        if (battle != null && (!battle.IsBattle || ending != null)) yield return "触发战斗需要战斗节点，且不能同时直接触发结局";
    }
}
