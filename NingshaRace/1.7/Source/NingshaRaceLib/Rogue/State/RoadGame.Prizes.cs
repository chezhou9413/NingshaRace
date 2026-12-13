using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//抽中后保存确切实物或残影，确认时不再抽取。
public sealed class RoadOffer : IExposable
{
    public ThingDefCountClass item;
    public RoadRecruitDef recruit;
    public int declineAsh;
    public bool received;
    public string Label => item == null ? recruit.LabelCap.ToString() : item.thingDef.HasComp(typeof(CompQuality))
        ? item.Label + "（" + item.quality.GetLabel() + "）" : item.Label;
    public string RecruitTerms => string.Format(RoadText.Get("Ningsha_Run_Prizes_01"), recruit.cost, declineAsh);

    //背包物品、品质、候选与拒绝补偿均属于同一份选择。
    public void ExposeData()
    {
        Scribe_Deep.Look(ref item, "item");
        Scribe_Defs.Look(ref recruit, "recruit");
        Scribe_Values.Look(ref received, "received");
        Scribe_Values.Look(ref declineAsh, "declineAsh");
    }
}

public sealed partial class RoadGame
{
    private static List<ThingDef> relicCatalog;
    private RoadOffer recruitPrize;
    private RoadPhase recruitReturn;
    private RoadEndingDef choiceEnding;

    //先按条目权重抽类型，再在可用物品中等概率选择，残影沿用自身权重。
    private RoadOffer RollPrize(RoadPrizePoolDef pool, Random random, Random quality, int tier, List<RoadOffer> shown)
    {
        var rolls = new List<(RoadPrize entry, List<ThingDef> items, List<RoadRecruitDef> recruits)>();
        int echo = Echo;
        foreach (var entry in pool.entries)
        {
            if (entry.weight <= 0 || layer < entry.minLayer || layer > entry.maxLayer || tier < entry.minTier || tier > entry.maxTier ||
                !RoadRoll.Pass(random, entry.chance)) continue;
            IEnumerable<ThingDef> items = entry.items;
            if (entry.item != null) items = new[] { entry.item };
            else if (entry.randomRelic) items = relicCatalog ??= DefDatabase<ThingDef>.AllDefsListForReading
                .Where(d => d.GetModExtension<RoadCollectible>()?.relic == true).OrderBy(d => d.defName, StringComparer.Ordinal).ToList();
            var validItems = items.Where(d => !AlreadyOwned(d) && (!entry.unique || !acquiredTotals.ContainsKey(d.defName))).ToList();
            var recruits = entry.recruits.Where(d => d.minLayer <= layer && d.minEcho <= echo && d.weight > 0 &&
                (region.recruits.Count == 0 || region.recruits.Contains(d)) && RoadRoll.Pass(random, d.chance)).ToList();
            if (validItems.Count + recruits.Count > 0) rolls.Add((entry, validItems, recruits));
        }
        if (rolls.Count == 0) return null;
        if (shown?.Count > 0)
        {
            var fresh = rolls.Select(r => (r.entry, items: r.items.Where(d => !shown.Any(s => s.item?.thingDef == d)).ToList(),
                recruits: r.recruits.Where(d => !shown.Any(s => s.recruit == d)).ToList())).Where(r => r.items.Count + r.recruits.Count > 0).ToList();
            if (fresh.Count > 0) rolls = fresh;
        }
        var pick = RoadRoll.Pick(random, rolls, r => r.entry.weight *
            (pool.useBookWeight && r.items.Any(t => t.GetModExtension<RoadCollectible>()?.ability != null)
                ? strategy.bookWeight : 1f));
        if (pick.recruits.Count > 0)
            return new RoadOffer { recruit = RoadRoll.Pick(random, pick.recruits, d => d.weight), declineAsh = pick.entry.declineAsh };
        var def = pick.items[pick.items.Count == 1 ? 0 : random.Next(pick.items.Count)];
        var item = new ThingDefCountClass(def, RoadRoll.Count(random, new IntRange(pick.entry.min, pick.entry.max)));
        if (def.HasComp(typeof(CompQuality)))
        {
            var range = pick.entry.qualityRange;
            int grade = RoadRoll.Count(quality, new IntRange((int)range.min, (int)range.max));
            item.quality = (QualityCategory)Math.Min((int)QualityCategory.Legendary, grade + Band(tier).qualityBonus + strategy.qualityBonus);
        }
        if (def.stackLimit > 1 && Band(tier).amountFactor != 1f)
            item.count = Math.Max(1, (int)Math.Round(item.count * Band(tier).amountFactor));
        return new RoadOffer { item = item };
    }

    //候选奖励直接进入一次招募确认，后续回到发奖的地点。
    private void ShowPrizeRecruit(RoadPhase origin)
    {
        recruitReturn = origin;
        candidates.Clear();
        candidates.Add(recruitPrize.recruit);
        Go(RoadPhase.Recruit);
    }
}
