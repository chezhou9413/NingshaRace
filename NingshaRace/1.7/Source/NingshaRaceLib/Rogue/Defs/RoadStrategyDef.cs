using System.Collections.Generic;
using Verse;

namespace NingshaRaceLib.Rogue;

//开局策略集中定义初始物资、生命上限和整队效果。
public sealed class RoadStrategyDef : Def
{
    public string iconPath = "UI/Rogue/Strategy";
    public int soulCapacity = 3, startingSoul = 3, startingAsh, startingReason, startingEcho;
    public float priceFactor = 1f;
    public HediffDef teamEffect;
    public List<ThingDefCountClass> supplies = new();

    //避免无效的初始物资和价格倍率进入本局经济。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        if (soulCapacity < 1 || startingSoul < 0 || startingSoul > soulCapacity || startingAsh < 0 || startingReason < 0 || startingEcho < 0 ||
            !float.IsFinite(priceFactor) || priceFactor <= 0) yield return "开局资源、魂上限或价格倍率无效";
        foreach (var supply in supplies)
            if (supply.thingDef == null || supply.count < 1) yield return "开局物品或数量无效";
    }
}
