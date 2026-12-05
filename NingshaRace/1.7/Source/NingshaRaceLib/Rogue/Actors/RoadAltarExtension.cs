using System.Collections.Generic;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//祭坛定义可指定操纵时间与成功开局后的冷却。
public sealed class RoadAltarExtension : DefModExtension
{
    public int workTicks = GenDate.TicksPerHour;
    public int cooldownTicks = 7 * GenDate.TicksPerDay;

    //防止无效作业时长或负冷却。
    public override IEnumerable<string> ConfigErrors()
    {
        if (workTicks <= 0 || cooldownTicks < 0) yield return "作业时长须为正，冷却不能为负";
    }
}
