using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//镜中行商的阶梯参数，阈值和价格只影响本店货架。
public sealed class RoadShopStep
{
    public int threshold;
    public float priceFactor = 1f;
    public string dialogue;
}

//在原版窗口中显示真实灰价、库存和固定价标记。
internal sealed class RoadTradeRow : Tradeable
{
    internal int price, resalePrice;
    internal RoadOptionStock stock;
    internal bool fixedPrice;
    public override bool IsCurrency => ThingDef == RoadItems.Ash;
    public override bool TraderWillTrade => true;
    public override string Label => base.Label + (fixedPrice ? RoadText.Get("Ningsha_Shop_Merchant_01") : "");

    //按件向下取整，购买不走原版白银估值。
    public override float GetPriceFor(TradeAction action) =>
        IsCurrency ? 1 : action == TradeAction.PlayerSells ? resalePrice : price;
}

//只有此交易身份进入灰价结算，普通殖民地交易保留原版实现。
internal sealed class RoadMerchant : ITrader
{
    internal readonly RoadGame Run;
    internal TradeDeal Deal;
    internal readonly List<RoadTradeRow> rows = new();
    public TraderKindDef TraderKind => Run.ShopTrader;
    public IEnumerable<Thing> Goods => rows.SelectMany(x => x.thingsTrader);
    public string TraderName => TraderKind.label;
    public Faction Faction => null;
    public int RandomPriceFactorSeed => Run.Seed;
    public bool CanTradeNow => Run.IsShopping;
    public float TradePriceImprovementOffsetForPlayer => 0f;
    public TradeCurrency TradeCurrency => TradeCurrency.Silver;

    //以本局现有货架为唯一库存来源。
    internal RoadMerchant(RoadGame run) { Run = run; run.PrepareTrade(rows); }
    //列表只包含随行物品。
    public IEnumerable<Thing> ColonyThingsWillingToBuy(Pawn pawn) => rows.SelectMany(x => x.thingsColony);
    //原版逐条移交无法处理本局的绑定奖励与灰价，要求通过整单提交。
    public void GiveSoldThingToPlayer(Thing thing, int count, Pawn pawn) => throw new InvalidOperationException(RoadText.Get("Ningsha_Shop_Merchant_02"));
    //避免物品被作为原版交易重复转移。
    public void GiveSoldThingToTrader(Thing thing, int count, Pawn pawn) => throw new InvalidOperationException(RoadText.Get("Ningsha_Shop_Merchant_02"));
}

//使用原版滑条、数量、确认和取消流程，关闭时清理展示用的样品。
internal sealed class Dialog_RoadTrade : Dialog_Trade
{
    private readonly RoadMerchant merchant;
    //原版构造器初始化本次 TradeSession。
    internal Dialog_RoadTrade(Pawn negotiator, RoadMerchant trader) : base(negotiator, trader) => merchant = trader;

    //关闭时不能影响已被其他模组接管的交易。
    public override void PostClose()
    {
        base.PostClose();
        //原版在关闭按钮之后仍会读取本帧交易者的派系。
        merchant.Run.ClosingTrade = merchant;
    }
}

//避免原版按仓库位置筛掉潜入者背包中的实物。
[HarmonyPatch]
internal static class RoadTradeHooks
{
    //只替换交易窗口内的属性读取，保留原版表头的姓名、百分比和本地化格式。
    [HarmonyTranspiler, HarmonyPatch(typeof(Dialog_Trade), nameof(Dialog_Trade.DoWindowContents))]
    private static IEnumerable<CodeInstruction> TradeHeader(IEnumerable<CodeInstruction> instructions)
    {
        var read = AccessTools.DeclaredMethod(typeof(StatExtension), nameof(StatExtension.GetStatValue),
            [typeof(Thing), typeof(StatDef), typeof(bool), typeof(int)]);
        var header = AccessTools.DeclaredMethod(typeof(RoadTradeHooks), nameof(ReadHeaderStat));
        return instructions.MethodReplacer(read, header);
    }

    //灰价不受社交议价影响，社交被禁用的潜入者也可以正常使用行商。
    private static float ReadHeaderStat(Thing thing, StatDef stat, bool applyPostProcess, int cacheStaleAfterTicks)
    {
        if (TradeSession.trader is RoadMerchant && thing == TradeSession.playerNegotiator &&
            stat == StatDefOf.TradePriceImprovement) return 0f;
        return thing.GetStatValue(stat, applyPostProcess, cacheStaleAfterTicks);
    }

    //只用本次镜中交易创建的临时行。
    [HarmonyPrefix, HarmonyPatch(typeof(TradeDeal), nameof(TradeDeal.Reset))]
    private static bool Rows(TradeDeal __instance)
    {
        if (TradeSession.trader is not RoadMerchant trader || trader.Deal != null && trader.Deal != __instance) return true;
        trader.Deal = __instance;
        __instance.AllTradeables.Clear();
        foreach (var row in trader.rows)
        {
            row.AdjustTo(0);
            __instance.AllTradeables.Add(row);
        }
        return false;
    }

    //原版货币选择仅认识白银和荣誉，行商会话中改取灰的实物行。
    [HarmonyPrefix, HarmonyPatch(typeof(TradeDeal), nameof(TradeDeal.CurrencyTradeable), MethodType.Getter)]
    private static bool Currency(TradeDeal __instance, ref Tradeable __result)
    {
        if (TradeSession.trader is not RoadMerchant trader || trader.Deal != __instance) return true;
        __result = __instance.AllTradeables.Find(x => x.IsCurrency);
        return false;
    }

    //交易价格提示不显示白银和殖民地议价系数。
    [HarmonyPrefix, HarmonyPatch(typeof(Tradeable), nameof(Tradeable.GetPriceTooltip))]
    private static bool Tooltip(Tradeable __instance, TradeAction action, ref string __result)
    {
        if (__instance is not RoadTradeRow row) return true;
        __result = row.GetPriceFor(action) + (" " + RoadText.Get("Ningsha_Shop_Merchant_03"));
        return false;
    }

    //在原版确认按钮上执行一次经过库存复核的交易。
    [HarmonyPrefix, HarmonyPatch(typeof(TradeDeal), nameof(TradeDeal.TryExecute))]
    private static bool Submit(TradeDeal __instance, ref bool actuallyTraded, ref bool __result)
    {
        if (TradeSession.trader is not RoadMerchant trader || TradeSession.deal != __instance) return true;
        __result = trader.Run.CommitTrade(trader.rows, out actuallyTraded);
        return false;
    }
}
