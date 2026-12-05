using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace NingshaRaceLib.Rogue;

//走至祭坛中心并持续操纵一小时，作业中断后不提交开局。
public sealed class JobDriver_OperateRoadAltar : JobDriver
{
    //祭坛同一时刻只容纳一个操作者。
    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
    }

    //只有到达中心、等候完整时长并保持资格时才打开深度选择。
    protected override IEnumerable<Toil> MakeNewToils()
    {
        var altar = (Building_RoadAltar)TargetThingA;
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => altar.Unavailable(pawn) != null);
        yield return Toils_Goto.GotoThing(TargetIndex.A, altar.Position);
        yield return Toils_General.Wait(altar.WorkTicks, TargetIndex.A).WithProgressBarToilDelay(TargetIndex.A);
        yield return Toils_General.Do(() => Current.Game.GetComponent<RoadGame>().Begin(pawn, altar));
    }
}
