using System.Collections.Generic;
using Verse.AI;

namespace NingshaRaceLib.Rogue;

//殖民者到达祭坛旁后取回寄存物资。
public sealed class JobDriver_CollectRoadPayout : JobDriver
{
    //取回期间占用祭坛，避免多人同时收取同一件物品。
    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
    }

    //允许从祭坛的任意可达侧面取货。
    protected override IEnumerable<Toil> MakeNewToils()
    {
        var altar = (Building_RoadAltar)TargetThingA;
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        this.FailOn(() => !altar.HasPayout);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        yield return Toils_General.Do(() => altar.CollectPayout(pawn));
    }
}
