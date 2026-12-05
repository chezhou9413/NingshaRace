using Verse;

namespace NingshaRaceLib.Rogue;

//记录这堆物品来自现实还是本局，防止合堆改变结算价格。
public sealed class CompRoadOrigin : ThingComp
{
    public bool imported;

    //跨读档保留物品堆的来源。
    public override void PostExposeData()
    {
        Scribe_Values.Look(ref imported, "ningshaRoadImported");
    }

    //只有相同来源的两堆物品可以合并。
    public override bool AllowStackWith(Thing other)
    {
        return other.TryGetComp<CompRoadOrigin>()?.imported == imported;
    }

    //拆出的小堆继承来源，包括原版搬运和商店拆分。
    public override void PostSplitOff(Thing piece)
    {
        piece.TryGetComp<CompRoadOrigin>().imported = imported;
    }
}
