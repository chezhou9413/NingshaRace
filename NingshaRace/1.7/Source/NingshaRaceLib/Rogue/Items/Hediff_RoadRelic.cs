using System.Linq;
using Verse;

namespace NingshaRaceLib.Rogue;

//同一种携带效果只保留一份，离开最后一件对应遗物时解除。
public sealed class Hediff_RoadRelic : Hediff
{
    public override bool ShouldRemove => base.ShouldRemove ||
        !RoadActors.Items(pawn).Any(t => t.def.GetModExtension<RoadCollectible>()?.carrierEffect == def);
}
