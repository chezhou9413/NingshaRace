using System.Linq;
using Verse;

namespace NingshaRaceLib.Rogue;

//同一种携带效果只保留一份，离开最后一件对应遗物时解除。
public sealed class Hediff_RoadRelic : Hediff_RoadEffect
{
    //死亡时记录实际携带且已就绪的复苏遗物，原版死亡流程结束后再复活。
    public override void Notify_PawnKilled()
    {
        base.Notify_PawnKilled();
        //只让战场内的死亡交给本局处理，其他地图上的遗物照常生效。
        if ((pawn.MapHeld ?? pawn.prevMap)?.generatorDef == RoadActorDefs.NingshaRoad_Battlefield) return;
        foreach (var item in RoadActors.Items(pawn))
        {
            var data = item.def.GetModExtension<RoadCollectible>();
            if (data?.revive != true || data.carrierEffect != def || item.TryGetComp<CompRoadCollectible>() is not { Ready: true } comp) continue;
            Current.Game.GetComponent<RoadGame>().QueueHeart(pawn, comp);
            return;
        }
    }

    public override bool ShouldRemove => base.ShouldRemove || pawn.IsHashIntervalTick(60) &&
        RoadGame.Active?.RelicEffect(pawn, def) != true && !RoadActors.Items(pawn).Any(t => t.def.GetModExtension<RoadCollectible>()?.carrierEffect == def);
}
