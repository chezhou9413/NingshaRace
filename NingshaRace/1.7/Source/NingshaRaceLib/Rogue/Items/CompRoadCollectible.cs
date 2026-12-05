using Verse;

namespace NingshaRaceLib.Rogue;

//局内拾取物和现实遗物都按物品自身的稀疏时钟识别携带者。
public sealed class CompRoadCollectible : ThingComp
{
    //掉在地上的遗物没有携带效果，放进背包后按稀疏时钟生效。
    public override void CompTickRare()
    {
        var pawn = ThingOwnerUtility.GetAnyParent<Pawn>(parent);
        if (pawn == null || pawn.Dead) return;
        Current.Game.GetComponent<RoadGame>().NotifyCarried(pawn, parent.def);
        var effect = parent.def.GetModExtension<RoadCollectible>().carrierEffect;
        if (effect != null && !pawn.health.hediffSet.HasHediff(effect)) pawn.health.AddHediff(effect);
    }
}
