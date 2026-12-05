using System;
using System.Collections.Generic;
using Verse;

namespace NingshaRaceLib.Rogue;

//声明物品进出历史的条件，以及每件物品所需的带出点数。
public sealed class RoadItemExtension : DefModExtension
{
    public bool canEnter;
    public bool canExport;
    public int exportValue = 1;

    //为允许带入的实物装配来源记录，拆堆和存读档沿用原版组件钩子。
    public override void ResolveReferences(Def parentDef)
    {
        if (!canEnter) return;
        var item = (ThingDef)parentDef;
        if (!typeof(ThingWithComps).IsAssignableFrom(item.thingClass))
            throw new InvalidOperationException(item.defName + " 启用可入虚需要 ThingWithComps。");
        item.comps ??= new List<CompProperties>();
        if (!item.comps.Exists(x => x.compClass == typeof(CompRoadOrigin)))
            item.comps.Add(new CompProperties(typeof(CompRoadOrigin)));
    }

    //报告会令结算点数出现负数的定义。
    public override IEnumerable<string> ConfigErrors()
    {
        if (exportValue < 0) yield return "带出价值点不能为负数";
    }
}
