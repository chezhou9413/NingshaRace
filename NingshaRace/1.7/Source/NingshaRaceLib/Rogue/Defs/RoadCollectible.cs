using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//将局内拾取物关联到技能书或遗物的真实效果。
public sealed class RoadCollectible : DefModExtension
{
    public AbilityDef ability;
    public bool relic;
    public bool cleanseOnEntry;
    public HediffDef carrierEffect;
    public float healOnAcquire;
}
