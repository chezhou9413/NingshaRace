using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//潜入 HUD 接管常驻按钮，战斗期间仍可处理原版快捷键。
[HarmonyPatch]
internal static class RoadColonyControls
{
    //全屏界面和战斗 HUD 提供各自的导航。
    [HarmonyPrefix, HarmonyPatch(typeof(MainButtonsRoot), nameof(MainButtonsRoot.MainButtonsOnGUI))]
    private static bool ShowMainButtons() => RoadGame.Active == null;

    //战斗时保留原版快捷键，退出潜入后恢复常驻控件和来信栏。
    [HarmonyPrefix, HarmonyPatch(typeof(GlobalControls), nameof(GlobalControls.GlobalControlsOnGUI))]
    private static bool ShowGlobalControls()
    {
        var run = RoadGame.Active;
        if (run == null) return true;
        if (run.Phase != RoadPhase.Battle) return false;
        if (Event.current.type == EventType.KeyDown) return true;
        return false;
    }
}
