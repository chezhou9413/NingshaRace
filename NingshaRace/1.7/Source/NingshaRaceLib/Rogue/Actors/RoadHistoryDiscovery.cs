using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//将现实存档的历史发现和研究系统保持同步。
public sealed class RoadHistoryDiscovery : GameComponent
{
    private bool unlocked;
    public bool Unlocked => unlocked || RoadActorDefs.NingshaRoad_IntoHistory.IsFinished;

    //按原版游戏组件约定接收所属存档。
    public RoadHistoryDiscovery(Game game) { }

    //本次阅读直接完成研究，并通过原版完成通知更新建筑和研究页。
    internal void Discover(Pawn reader)
    {
        if (!RoadActorDefs.NingshaRoad_IntoHistory.IsFinished)
            Find.ResearchManager.FinishProject(RoadActorDefs.NingshaRoad_IntoHistory, researcher: reader);
        unlocked = true;
    }

    //发现属于殖民地并与本次深潜的临时数据分开保存。
    public override void ExposeData() => Scribe_Values.Look(ref unlocked, "roguelikeUnlocked");
}
