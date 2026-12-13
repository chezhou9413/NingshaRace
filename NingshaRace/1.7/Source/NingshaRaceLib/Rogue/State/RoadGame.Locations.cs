using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace NingshaRaceLib.Rogue;

//显示中的事件与货架固定库存、灰价和随机奖励，购买、读档都不重抽。
public sealed class RoadOptionStock : IExposable
{
    public int index, remaining, ashPrice;
    public RoadOffer prize;

    //保存本局此位置的实际抽选结果。
    public void ExposeData()
    {
        Scribe_Values.Look(ref index, "index");
        Scribe_Values.Look(ref remaining, "remaining");
        Scribe_Values.Look(ref ashPrice, "ashPrice");
        Scribe_Deep.Look(ref prize, "prize");
    }
}

public sealed partial class RoadGame
{
    //先筛选门槛和独立出现率，必选条目单列，其余按权重无放回抽取。
    private void RollOptions()
    {
        var node = SelectedNode;
        var random = RollFor("options");
        var eligible = new List<int>();
        optionStock.Clear();
        int tier = Tier;
        int echo = Echo;
        for (int i = 0; i < node.options.Count; i++)
        {
            var option = node.options[i];
            if (node.kind == "shop" && strategy.forceRelic && option.relicStock)
            {
                Stock(i);
                continue;
            }
            if (layer < option.minLayer || echo < option.minEcho || looseness < option.minLooseness) continue;
            if (option.guaranteed) Stock(i);
            else if (option.weight > 0 && RoadRoll.Pass(random, option.chance)) eligible.Add(i);
        }
        int count = RoadRoll.Count(random, node.optionCount);
        if (node.kind == "shop" && node.guaranteedCountsTowardStock) count = Math.Max(0, count - optionStock.Count);
        for (int filled = 0; filled < count && eligible.Count > 0;)
        {
            int index = RoadRoll.Pick(random, eligible, n => node.options[n].weight);
            eligible.Remove(index);
            if (Stock(index)) filled++;
        }

        //先锁定价格和内容，抽空的货品让出名额。
        bool Stock(int index)
        {
            var option = node.options[index];
            if (option.highTier && optionStock.Count(s => node.options[s.index].highTier) >= node.maxHighTier) return false;
            if (option.rewards.Any(r => AlreadyOwned(r.thingDef))) return false;
            int price = AshPrice(option, tier);
            var item = new RoadOptionStock { index = index, remaining = option.stock, ashPrice = price };
            if (option.prizePool != null)
            {
                item.prize = RollPrize(option.prizePool, RollFor("optionPrize/" + index), RollFor("optionQuality/" + index), tier, null);
                if (node.ritual == null && item.prize == null && option.rewards.Count == 0 && option.battle == null && option.ending == null && !option.unlockPass && option.looseness == 0) return false;
            }
            if (node.kind == "shop" && (option.stockAlternatives.Count != 0 || option.stockQualities.Count != 0))
            {
                var goods = option.rewards[0];
                int pick = option.stockAlternatives.Count == 0 ? 0 : random.Next(option.stockAlternatives.Count + 1);
                var def = pick == 0 ? goods.thingDef : option.stockAlternatives[pick - 1];
                if (AlreadyOwned(def)) return false;
                var quality = option.stockQualities.Count == 0 ? goods.quality : option.stockQualities[random.Next(option.stockQualities.Count)];
                item.prize = new RoadOffer { item = new ThingDefCountClass(def, 1) { quality = quality } };
            }
            optionStock.Add(item);
            return true;
        }
    }

    //同一份锁定的价格和当前持有量分别用于按钮说明和实际扣款。
    private static int OptionCost(RoadOptionStock stock, ThingDefCountClass cost) => cost.thingDef == RoadItems.Ash ? stock.ashPrice : cost.count;

    //跨多个堆叠检查费用，返回具体缺口。
    private string OptionBlock(RoadOptionStock stock, RoadNodeOption option, bool display)
    {
        if (SelectedNode.ritual != null && !AvailableRelics().Any()) return RoadText.Get("Ningsha_Run_Locations_01");
        if (stock.remaining <= 0) return RoadText.Get("Ningsha_Run_Locations_02");
        if (option.rewards.Any(r => AlreadyOwned(r.thingDef)) || (stock.prize?.item is { } item && AlreadyOwned(item.thingDef)))
            return RoadText.Get("Ningsha_Run_Locations_03");
        if (option.rewards.Any(r => r.thingDef == RoadItems.Soul) && (display ? InventorySummary.Soul : Soul) >= MaxSoul)
            return RoadText.Get("Ningsha_Run_Locations_04");
        foreach (var cost in option.costs)
        {
            int missing = OptionCost(stock, cost) - (display ? InventorySummary.CountOf(cost.thingDef) : CountResource(cost.thingDef));
            if (missing > 0) return string.Format(RoadText.Get("Ningsha_Run_Locations_05"), cost.thingDef.label, missing);
        }
        return "";
    }

    //事件使用同一组实际费用与奖励，商店另外显示剩余购买次数。
    private IReadOnlyList<RoadCard> LocationCards()
    {
        var node = SelectedNode;
        if (node.kind == "shop") return MerchantCards();
        return optionStock.Select(stock =>
        {
            var option = node.options[stock.index];
            var lines = new List<string>();
            if (!option.description.NullOrEmpty()) lines.Add(option.description);
            if (option.costs.Count > 0)
                lines.Add((option.fixedPrice && node.kind == "shop" ? RoadText.Get("Ningsha_Run_Locations_06") : RoadText.Get("Ningsha_Run_Locations_07")) +
                    string.Join("、", option.costs.Select(c => $"{c.thingDef.label} ×{OptionCost(stock, c)}")));
            if (option.rewards.Count > 0) lines.Add(RoadText.Get("Ningsha_Run_Locations_08") + string.Join("、", option.rewards.Select(c => c.Label)));
            if (stock.prize != null) lines.Add(RoadText.Get("Ningsha_Run_Locations_08") + stock.prize.Label);
            if (stock.prize?.recruit != null) lines.Add(stock.prize.RecruitTerms);
            if (node.kind == "shop") lines.Add((RoadText.Get("Ningsha_Run_Locations_09") + " ") + stock.remaining);
            string blocked = OptionBlock(stock, option, true);
            return new RoadCard(stock.index.ToString(), option.label, string.Join("\n", lines),
                option.iconPath ?? node.iconPath, Enabled: blocked.Length == 0, Reason: blocked);
        }).ToList();
    }

    //处理层间选择和已展示的场景选项；同一次购买完成后扣除库存。
    public void ChooseNodeOption(string id)
    {
        if (phase == RoadPhase.Passage)
        {
            if (id == "advance") AdvanceLayer();
            else if (id == "finish") FinishEnding(CurrentLayer.ending);
            return;
        }
        if (phase != RoadPhase.Location) return;
        if (SelectedNode.kind == "shop")
        {
            if (id == "trade") OpenTrade();
            else if (id == null) { LeaveShop(); CompleteNode(); }
            return;
        }
        if (id == null) { CompleteNode(); return; }
        if (!int.TryParse(id, out int index)) return;
        var stock = optionStock.Find(s => s.index == index);
        if (stock == null) return;
        var option = SelectedNode.options[index];
        string reason = OptionBlock(stock, option, false);
        if (reason.Length > 0) { Reject(reason); return; }
        if (SelectedNode.ritual is { } rite)
        {
            RollRelics(rite.choices);
            if (offers.Count == 0) { CompleteNode(); return; }
            ApplyOption(stock, option);
            optionStock.Clear();
            Go(RoadPhase.Reward);
            return;
        }
        if (option.battle != null)
        {
            pendingOption = index;
            encounterOverride = option.battle;
            StartEncounter();
            return;
        }
        ApplyOption(stock, option);
        if (recruitPrize != null)
        {
            choiceEnding = option.ending;
            ShowPrizeRecruit(RoadPhase.Location);
        }
        else FinishOption(option.ending);
    }

    //事件推进一次，商店在确认残影或购买后仍保留现有货架。
    private void FinishOption(RoadEndingDef ending)
    {
        if (ending != null)
        {
            visited.Add(selectedId);
            FinishEnding(ending);
        }
        else if (SelectedNode.kind != "shop") CompleteNode();
        else if (phase != RoadPhase.Location) Go(RoadPhase.Location);
    }

    //事件战斗只在能进入地图后结算选项，错误返回时不会收款。
    private void ApplyBattleOption()
    {
        if (pendingOption < 0) return;
        var stock = optionStock.Find(s => s.index == pendingOption);
        ApplyOption(stock, SelectedNode.options[pendingOption]);
        pendingOption = -1;
    }

    //主线程在同一选择内完成收支，库存与通路凭证一同存档。
    private void ApplyOption(RoadOptionStock stock, RoadNodeOption option)
    {
        foreach (var cost in option.costs)
            if (!Spend(cost.thingDef, OptionCost(stock, cost))) throw new InvalidOperationException(RoadText.Get("Ningsha_Run_Locations_10") + cost.thingDef.label);
        stock.remaining--;
        GrantList(option.rewards);
        if (stock.prize?.item != null) GivePrize(stock.prize.item);
        else if (stock.prize?.recruit != null) recruitPrize = stock.prize;
        looseness = Math.Clamp(looseness + option.looseness, 0, region.maxLooseness);
        if (option.unlockPass) hiddenPass = true;
    }
}
