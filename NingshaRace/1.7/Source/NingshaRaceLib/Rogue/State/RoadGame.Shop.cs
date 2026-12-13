using System;
using System.Collections.Generic;
using System.Linq;
using ChezhouLib.CustomMission.Levels;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace NingshaRaceLib.Rogue;

//商人独处于冻结的商店地图，只有交易入口可以与其交互。
public sealed partial class RoadGame
{
    internal RoadMerchant ClosingTrade;

    //延迟至原版窗口绘制结束后再释放样品与交易引用。
    private void FinalizeTrade()
    {
        var shop = ClosingTrade;
        ClosingTrade = null;
        if (TradeSession.trader == shop)
        {
            TradeSession.Close();
            TradeSession.deal = null;
            TradeSession.playerNegotiator = null;
        }
        foreach (var thing in shop.Goods)
            if (!thing.Destroyed) thing.Destroy(DestroyMode.Vanish);
    }

    private Pawn merchant;
    internal Pawn Merchant => merchant;
    internal TraderKindDef ShopTrader => SelectedNode.traderKind ?? Rules.defaultTrader;

    //锁定进货价和回收价都使用同一套倍率，固定价跳过全部修正。
    private int AshPrice(RoadNodeOption option, int tier)
    {
        int price = option.costs.Find(c => c.thingDef == RoadItems.Ash)?.count ?? 0;
        if (SelectedNode.kind != "shop" || price <= 0 || option.fixedPrice) return price;
        return Math.Max(1, (int)Math.Min(int.MaxValue, Math.Ceiling(price * (decimal)strategy.priceFactor *
            (decimal)Band(tier).priceFactor * (decimal)ShopFactor)));
    }

    //半件货币不能成交，按件向下取整。
    private int ResalePrice(int price) => (int)Math.Floor(price * (decimal)SelectedNode.resaleFactor);
    internal bool IsShopping => phase == RoadPhase.Location && SelectedStop?.node?.kind == "shop";
    private RoadShopStep ShopStep => region.shopSteps.Where(s => s.threshold <= looseness).MaxBy(s => s.threshold);
    private float ShopFactor => ShopStep?.priceFactor ?? 1f;

    //沿用关卡地面生成器，商人不进入世界人物池，不生成家族关系。
    private bool EnterShop()
    {
        try
        {
            var parent = (ClLevelMapParent)WorldObjectMaker.MakeWorldObject(DefDatabase<WorldObjectDef>.GetNamed("CL_LevelParent"));
            parent.sourceMap = homeMap;
            parent.mapGenerator = RoadActorDefs.NingshaRoad_Battlefield;
            parent.SetFaction(Faction.OfPlayer);
            LevelMap = MapGenerator.GenerateMap(new IntVec3(32, 1, 32), parent, parent.mapGenerator, isPocketMap: true);
            Find.World.pocketMaps.Add(parent);
            merchant = PawnGenerator.GeneratePawn(new PawnGenerationRequest(SelectedNode.merchantKind ?? Rules.defaultMerchant,
                forceGenerateNewPawn: true, canGeneratePawnRelations: false, forceNoIdeo: true, forceNoGear: true));
            merchant.Name = new NameSingle(ShopTrader.label);
            var center = levelMap.Center;
            levelMap.terrainGrid.SetTerrain(center, TerrainDefOf.MetalTile);
            GenSpawn.Spawn(merchant, center, levelMap);
            return true;
        }
        catch (Exception ex)
        {
            LeaveShop();
            Log.Error("[往昔之路] 无法开启行商节点：" + ex);
            Reject(ex.Message);
            return false;
        }
    }

    //商人只在这处节点内存在。
    private void LeaveShop()
    {
        if (merchant != null) RoadActors.DisposePawn(merchant);
        merchant = null;
        RoadEncounter.Release(this);
    }

    //显示松动值对应对话和交易说明。
    private IReadOnlyList<RoadCard> MerchantCards()
    {
        string line = ShopStep?.dialogue ?? SelectedNode.description;
        int ash = Ash;
        if (SelectedNode.resaleFactor > 0 && !optionStock.Any(x => x.remaining > 0 && x.ashPrice <= ash))
            line += string.Format(RoadText.Get("Ningsha_Shop_Shop_02"), SelectedNode.resaleFactor.ToStringPercent());
        int melee = Diver.skills?.GetSkill(SkillDefOf.Melee)?.Level ?? 0;
        foreach (var stock in optionStock)
        {
            var option = SelectedNode.options[stock.index];
            if (stock.remaining > 0 && melee < option.suggestMelee)
                line += string.Format(RoadText.Get("Ningsha_Shop_Shop_03"), option.suggestMelee, option.label);
        }
        return new[] { new RoadCard("trade", merchant.LabelShort, line + RoadText.Get("Ningsha_Shop_Shop_04") + ash, SelectedNode.iconPath) };
    }

    //不覆盖已经打开的其他交易会话。
    private void OpenTrade()
    {
        if (!IsShopping || Find.WindowStack.WindowOfType<Dialog_Trade>() != null) return;
        Find.WindowStack.Add(new Dialog_RoadTrade(Diver, new RoadMerchant(this)));
    }

    //展示样品永不放入背包。实际获得时使用统一奖励入口。
    internal void PrepareTrade(List<RoadTradeRow> rows)
    {
        var money = new RoadTradeRow { price = 1 };
        var cash = ThingMaker.MakeThing(RoadItems.Ash);
        cash.stackCount = 1;
        money.AddThing(cash, Transactor.Trader);
        rows.Add(money);
        foreach (var stock in optionStock)
        {
            var option = SelectedNode.options[stock.index];
            var goods = stock.prize?.item ?? option.rewards.FirstOrDefault();
            if (stock.remaining <= 0 || goods == null || AlreadyOwned(goods.thingDef)) continue;
            var def = goods.thingDef;
            int amount = def == RoadItems.Soul ? Math.Min(stock.remaining, MaxSoul - Soul) : stock.remaining;
            if (amount < 1) continue;
            var sample = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
            sample.stackCount = amount;
            sample.TryGetComp<CompQuality>()?.SetQuality(goods.quality, ArtGenerationContext.Colony);
            var row = new RoadTradeRow { price = stock.ashPrice, resalePrice = ResalePrice(stock.ashPrice), stock = stock, fixedPrice = option.fixedPrice };
            row.AddThing(sample, Transactor.Trader);
            rows.Add(row);
        }
        foreach (var item in Diver.inventory.innerContainer)
        {
            if (item.def == RoadItems.Ash) { money.AddThing(item, Transactor.Colony); continue; }
            var match = rows.Find(r => r.ThingDef == item.def);
            if (match == null)
            {
                var option = SelectedNode.options.Find(o => o.rewards.Any(r => r.thingDef == item.def) || o.stockAlternatives.Contains(item.def));
                if (option == null) continue;
                int price = AshPrice(option, Tier);
                int resale = ResalePrice(price);
                if (resale <= 0) continue;
                match = new RoadTradeRow { price = price, resalePrice = resale, fixedPrice = option.fixedPrice };
                rows.Add(match);
            }
            if (match.resalePrice <= 0) continue;
            match.AddThing(item, Transactor.Colony);
            cash.stackCount = (int)Math.Min(int.MaxValue, (long)cash.stackCount + (long)item.stackCount * match.resalePrice);
        }
    }

    //先核对整单收支和库存，再按确定的数量结算。
    internal bool CommitTrade(List<RoadTradeRow> rows, out bool traded)
    {
        traded = false;
        if (!IsShopping) return false;
        int net = 0;
        foreach (var row in rows)
        {
            int qty = row.CountToTransfer;
            if (row.IsCurrency || qty == 0) continue;
            if (qty > 0 && (row.stock == null || row.stock.remaining < qty || !optionStock.Contains(row.stock) ||
                AlreadyOwned(row.ThingDef) || row.ThingDef == RoadItems.Soul && qty > MaxSoul - Soul)) return false;
            if (qty < 0 && row.thingsColony.Where(x => x.holdingOwner == Diver.inventory.innerContainer).Sum(x => x.stackCount) < -qty) return false;
            net = checked(net + qty * (int)row.GetPriceFor(row.ActionToDo));
        }
        if (net > Ash) { Reject(RoadText.Get("Ningsha_Shop_Shop_05")); return false; }
        foreach (var row in rows.Where(x => !x.IsCurrency && x.CountToTransfer < 0))
        {
            int left = -row.CountToTransfer;
            foreach (var item in row.thingsColony)
            {
                int count = Math.Min(left, item.stackCount);
                item.SplitOff(count).Destroy();
                left -= count;
                if (left == 0) break;
            }
            traded = true;
        }
        if (net > 0) Spend(RoadItems.Ash, net);
        else if (net < 0) Grant(RoadItems.Ash, -net);
        foreach (var row in rows.Where(x => !x.IsCurrency && x.CountToTransfer > 0))
        {
            int qty = row.CountToTransfer;
            var goods = row.stock.prize?.item ?? SelectedNode.options[row.stock.index].rewards[0];
            Grant(goods.thingDef, qty, goods.quality);
            row.stock.remaining -= qty;
            traded = true;
        }
        inventorySummary.Invalidate();
        return true;
    }
}
