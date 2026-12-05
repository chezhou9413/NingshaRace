using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//节点窗口独占地图输入，战斗中的选择、征召和寻路交给原版。
[HarmonyPatch]
internal static class RoadMapInput
{
    //地图指令来自物体命令、目标选择和原版右键输入。
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> Targets()
    {
        yield return AccessTools.Method(typeof(MapInterface), nameof(MapInterface.MapInterfaceOnGUI_BeforeMainTabs));
        yield return AccessTools.Method(typeof(MapInterface), nameof(MapInterface.HandleMapClicks));
        yield return AccessTools.Method(typeof(MapInterface), nameof(MapInterface.HandleLowPriorityInput));
    }

    //节点地图后的殖民地不能被框选，关内命令则继续进入原版入口。
    [HarmonyPrefix]
    private static bool AllowMapInput()
    {
        var run = RoadGame.Active;
        return run == null || run.Phase == RoadPhase.Battle && run.LevelMap != null && run.LevelMap == Find.CurrentMap;
    }
}
