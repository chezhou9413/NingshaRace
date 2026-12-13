using System.Collections.Generic;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//永久提升的消耗、前置建筑、研究与状态由内容表指定。
public sealed class RoadPermanentDef : Def
{
    public ThingDef building;
    public ResearchProjectDef research;
    public int buildingRadius;
    public List<ThingDefCountClass> costs = new();
    public int soulCapacity, extraGolems;
    public HediffDef diverEffect, ownerEffect;
    public ThingDef race;

    //个人提升用独立状态标识，跨存档只能继承全局提升。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (building == null && costs.Count == 0 || buildingRadius < 0 || soulCapacity < 0 || extraGolems < 0)
            yield return "永久提升缺少消耗、建筑或数量不正确";
        if (extraGolems > 0 && ownerEffect == null || ownerEffect != null && (soulCapacity > 0 || diverEffect != null))
            yield return "个人提升需独立的持有者状态，不能同时配置全局提升";
        foreach (var item in costs)
            if (item.thingDef == null || item.count <= 0) yield return "永久提升的消耗项无效";
    }
}
