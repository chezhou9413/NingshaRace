using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//在原版信息面板列出虚实相渐、可入虚和单件带出价值。
public sealed class RoadItemStatWorker : StatWorker
{
    //普通物品也显示两个资格，未获准带出的物品隐藏价格。
    public override bool ShouldShowFor(StatRequest req)
    {
        return req.Def is ThingDef { category: ThingCategory.Item } item &&
            (stat != RoadActorDefs.NingshaRoad_ExportValue || (Current.Game?.GetComponent<RoadGame>() is { Phase: not RoadPhase.Idle } &&
                item.GetModExtension<RoadItemExtension>()?.canExport == true));
    }

    //从同一份物品扩展读取定义，信息卡和运行逻辑使用相同取值。
    public override float GetValueUnfinalized(StatRequest req, bool applyPostProcess = true)
    {
        var entry = req.Def?.GetModExtension<RoadItemExtension>();
        if (stat == RoadActorDefs.NingshaRoad_ExportValue)
            return req.Thing != null && RoadActors.IsImported(req.Thing) ? 0 : entry?.exportValue ?? 1;
        return (stat == RoadActorDefs.NingshaRoad_CanEnter ? entry?.canEnter : entry?.canExport) == true ? 1 : 0;
    }

    //布尔属性使用设计中的真伪文字，价格使用整数。
    public override string ValueToString(float val, bool finalized, ToStringNumberSense numberSense = ToStringNumberSense.Absolute)
    {
        return stat == RoadActorDefs.NingshaRoad_ExportValue ? ((int)val).ToString() : val > 0f ? RoadText.Get("Ningsha_Road_ItemStatWorker_01") : RoadText.Get("Ningsha_Road_ItemStatWorker_02");
    }

    //说明直接取自属性定义，避免原版通用基础值面板列出错误的零。
    public override string GetExplanationUnfinalized(StatRequest req, ToStringNumberSense numberSense) => stat.description;
}
