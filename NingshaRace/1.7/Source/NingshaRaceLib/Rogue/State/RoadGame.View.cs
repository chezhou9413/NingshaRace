using System.Collections.Generic;
using System.Linq;
using Verse;

namespace NingshaRaceLib.Rogue;

public sealed partial class RoadGame
{
    private readonly RoadInventorySummary inventorySummary = new();

    //界面按帧共享背包统计，交易和复苏直接检查实物。
    public RoadInventorySummary InventorySummary
    {
        get
        {
            inventorySummary.Refresh(Diver);
            return inventorySummary;
        }
    }

    public int RelicCount => obtainedRelics.Count;

    //战斗 HUD 使用本次选择的关卡名称，优先读取编辑器发布的节点标题。
    public string BattleNodeTitle => ActiveNode is { } node ? RoadLevelData.Describe(node, "road.title", node.label) : "";

    //地图预览沿用 CL 发布的节点说明和显式连线。
    public IReadOnlyList<RoadNodeView> Nodes => nodeCache ??= stops.Select(s =>
    {
        var n = s.node;
        return new RoadNodeView(s.id, RoadLevelData.Describe(n, "road.title", n.label),
            RoadLevelData.Describe(n, "road.description", n.description), n.kind, RoadLevelData.Describe(n, "road.difficulty", n.difficulty),
            RoadLevelData.Describe(n, "road.reward", n.rewardPreview), n.iconPath, s.row, s.lane, s.next,
            phase == RoadPhase.Route && CanReach(s), visited.Contains(s.id), s.id == (currentId ?? stops[0].id));
    }).ToList();

    //常规背包保留每堆实物的身份和当前数量。
    public IReadOnlyList<RoadCard> Inventory => Diver == null ? System.Array.Empty<RoadCard>() :
        RoadActors.Items(Diver).Select(t => ItemCard(t, false)).ToList();

    //遗物栏按获得顺序显示其能力与带出说明。
    public IReadOnlyList<RoadCard> Relics => CardsWithCounts(obtainedRelics);

    //同种技能书只占一行，数量来自当前背包。
    public IReadOnlyList<RoadCard> Skills => CardsWithCounts(InventorySummary.Books);

    //根据本帧的库存生成已展开的技能或遗物卡片。
    private IReadOnlyList<RoadCard> CardsWithCounts(IReadOnlyList<ThingDef> defs)
    {
        if (defs.Count == 0) return System.Array.Empty<RoadCard>();
        var inventory = InventorySummary;
        var cards = new RoadCard[defs.Count];
        for (int i = 0; i < defs.Count; i++) cards[i] = DefCard(defs[i], inventory.CountOf(defs[i]));
        return cards;
    }

    //当前界面从同一个快照读取显示信息和可提交的操作身份。
    public IReadOnlyList<RoadCard> Choices
    {
        get
        {
            switch (phase)
            {
                case RoadPhase.Depth:
                    return DefDatabase<RoadRegionDef>.AllDefsListForReading.OrderBy(r => r.order).ThenBy(r => r.defName, System.StringComparer.Ordinal)
                        .Select(r => new RoadCard(r.defName, r.label, $"{r.description}\n共 {r.layers.Count} 层" +
                            (r.tutorial ? $" · 教学通关 {lessons} 次" : "") +
                            (lastDeathLayer > 0 ? $"\n上次失败层 {lastDeathLayer}" : ""), r.iconPath)).ToList();
                case RoadPhase.Strategy:
                    return (region.strategies.Count > 0 ? region.strategies : DefDatabase<RoadStrategyDef>.AllDefsListForReading).Select(x =>
                        new RoadCard(x.defName, x.label, x.description, x.iconPath)).ToList();
                case RoadPhase.Location: return LocationCards();
                case RoadPhase.Passage: return PassageCards();
                case RoadPhase.Reward:
                    return offers.Select(PrizeCard).ToList();
                case RoadPhase.Recruit:
                    int reason = InventorySummary.Reason;
                    return candidates.Select(c => new RoadCard(c.defName, c.label, c.description + (recruitPrize == null ? "" : "\n" + recruitPrize.RecruitTerms), c.iconPath, 1, c.cost,
                        roster.Count < TeamLimit && reason >= c.cost, roster.Count >= TeamLimit ? "队伍已满" :
                        reason < c.cost ? "还需 " + (c.cost - reason) + " 份蛇之理性" : "")).ToList();
                case RoadPhase.Extraction:
                    return payoutCommitted ? System.Array.Empty<RoadCard>() : ExportItems().Select(t => ItemCard(t, true)).ToList();
                default:
                    return System.Array.Empty<RoadCard>();
            }
        }
    }

    //卡面显示锁定的品质和在本局实际可获得的补偿。
    private RoadCard PrizeCard(RoadOffer offer, int index)
    {
        if (offer.recruit != null) return new RoadCard(index.ToString(), offer.Label,
            offer.recruit.description + "\n" + offer.RecruitTerms, offer.recruit.iconPath);
        var item = offer.item;
        string summary = item.thingDef.description;
        if (item.thingDef == RoadItems.Soul)
        {
            int overflow = System.Math.Max(0, item.count - (MaxSoul - InventorySummary.Soul));
            if (overflow > 0) summary += $"\n超出魂上限的 {overflow} 份折为 {overflow * region.overflowAshPerSoul} 份未熄之灰。";
        }
        return new RoadCard(index.ToString(), offer.Label, summary, Icon(item.thingDef), item.count);
    }

    //每个可选堆叠使用原版 ThingID，装备品质和耐久直接显示。
    private RoadCard ItemCard(Thing t, bool export) => new(t.ThingID, t.LabelNoCount, t.DescriptionDetailed,
        Icon(t.def), t.stackCount, export ? UnitCost(t) : 0);

    //技能和遗物沿用定义上的图标。
    private static RoadCard DefCard(ThingDef d, int count) => new(d.defName, d.label, d.description, Icon(d), count);

    //有专用信息卡图标时优先展示。
    private static string Icon(ThingDef d)
    {
        if (!d.uiIconPath.NullOrEmpty()) return d.uiIconPath;
        var graphic = d.graphicData;
        return graphic?.graphicClass == typeof(Graphic_Multi) ? graphic.texPath + "_south" : graphic?.texPath;
    }
}
