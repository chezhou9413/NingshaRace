using System.Collections.Generic;
using Verse;

namespace NingshaRaceLib.Rogue;

//同一画面中的资源栏和物品徽章共用一份随身物品统计。
public sealed class RoadInventorySummary
{
    private readonly Dictionary<ThingDef, int> counts = new();
    private readonly List<ThingDef> books = new();
    private int refreshAt = -1;

    public int Stacks { get; private set; }
    public int Items { get; private set; }
    public int SkillKinds => books.Count;
    public int SkillCopies { get; private set; }
    public int Soul => CountOf(RoadItems.Soul);
    public int Ash => CountOf(RoadItems.Ash);
    public int Reason => CountOf(RoadItems.Reason);
    public int Echo => CountOf(RoadItems.Echo);
    internal IReadOnlyList<ThingDef> Books => books;

    //界面按物品定义读取数量，遗物已离身时显示为零。
    internal int CountOf(ThingDef def) => counts.GetValueOrDefault(def);

    //发放、支付和阶段切换可能发生在同一帧内。
    internal void Invalidate() => refreshAt = -1;

    //统计真实堆叠并保留技能书首次出现的顺序，打开背包详情时才读取物品说明。
    internal void Refresh(Pawn diver, bool inBattle)
    {
        int now = GenTicks.TicksGame;
        if (refreshAt >= 0 && (!inBattle || now < refreshAt)) return;
        counts.Clear();
        books.Clear();
        Stacks = Items = SkillCopies = 0;
        if (diver != null)
        {
            foreach (Thing item in RoadActors.Items(diver))
            {
                if (!counts.TryGetValue(item.def, out int previous) && item.def.GetModExtension<RoadCollectible>()?.ability != null)
                    books.Add(item.def);
                counts[item.def] = previous + item.stackCount;
                Stacks++;
                Items += item.stackCount;
            }
            foreach (ThingDef book in books) SkillCopies += counts[book];
        }
        //战斗中原版换装和丢弃也会改变背包，定期补查这些外部操作。
        refreshAt = now + 15;
    }
}
