using System;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//余烬集使用原版读书作业计入进度，操作者中断后可以接着读。
public sealed class RoadBookOutcome : BookOutcomeDoer
{
    private float progress;
    private RoadBookOutcomeProperties Settings => (RoadBookOutcomeProperties)Props;

    //尚未读通时允许原版选择这本书的阅读收益。
    public override bool DoesProvidesOutcome(Pawn reader) => !Current.Game.GetComponent<RoadHistoryDiscovery>().Unlocked;

    //逐次累积实际阅读效率，读完后书仍可用于建筑。
    public override void OnReadingTick(Pawn reader, float factor)
    {
        var discovery = Current.Game.GetComponent<RoadHistoryDiscovery>();
        if (discovery.Unlocked || reader.Faction != Faction.OfPlayer) return;
        progress += factor;
        if (progress >= Settings.readTicks) discovery.Discover(reader);
    }

    //书籍检查面板显示已阅读比例和将解锁的研究。
    public override string GetBenefitsString(Pawn reader = null)
    {
        if (Current.Game.GetComponent<RoadHistoryDiscovery>().Unlocked) return RoadText.Get("Ningsha_Road_BookOutcome_01");
        return RoadText.Get("Ningsha_Road_BookOutcome_02") + (progress / Settings.readTicks).ToStringPercent();
    }

    //阅读过程中刷新收益文字。
    public override bool BenefitDetailsCanChange(Pawn reader = null) => true;

    //阅读进度随实物书籍保存。
    public override void PostExposeData() => Scribe_Values.Look(ref progress, "deepDiveReading");
}

//在书籍 Def 中声明阅读耗时及对应效果。
public sealed class RoadBookOutcomeProperties : BookOutcomeProperties
{
    public int readTicks = GenDate.TicksPerHour;
    public override Type DoerClass => typeof(RoadBookOutcome);
}
