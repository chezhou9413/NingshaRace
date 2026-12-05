using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace NingshaRaceLib.Rogue;

//限制原版主选项卡、地图跳转和世界视图，保留系统菜单及关内人物检查。
[HarmonyPatch]
internal static class RoadViewPatches
{
    //人物检查包含征召和战斗指令，菜单包含存档和读档。
    [HarmonyPrefix, HarmonyPatch(typeof(MainTabsRoot), nameof(MainTabsRoot.ToggleTab))]
    private static bool AllowTab(MainButtonDef newTab)
    {
        var run = RoadGame.Active;
        return run == null || newTab == null || newTab == MainButtonDefOf.Menu ||
            newTab == MainButtonDefOf.Inspect && run.Phase == RoadPhase.Battle;
    }

    //所有地图切换都经由 Game.CurrentMap，关卡回收时由局面指定返回地图。
    [HarmonyPrefix, HarmonyPatch(typeof(Game), nameof(Game.CurrentMap), MethodType.Setter)]
    private static bool AllowMap(Map value)
    {
        var run = RoadGame.Active;
        return run == null || value == (run.LevelMap ?? run.HomeMap);
    }

    //消息、警报和人物快捷键不能选中或定位到现实地图上的对象。
    [HarmonyPostfix, HarmonyPatch(typeof(CameraJumper), nameof(CameraJumper.GetAdjustedTarget))]
    private static void LimitJump(ref GlobalTargetInfo __result)
    {
        var run = RoadGame.Active;
        if (run != null && (run.LevelMap == null || __result.Map != run.LevelMap))
            __result = GlobalTargetInfo.Invalid;
    }

    //世界渲染模式是原版地图按钮和世界输入共同读取的入口。
    [HarmonyPostfix, HarmonyPatch(typeof(WorldRendererUtility), nameof(WorldRendererUtility.CurrentWorldRenderMode), MethodType.Getter)]
    private static void KeepMapView(ref WorldRenderMode __result)
    {
        if (__result == WorldRenderMode.Planet && RoadGame.Active != null)
            __result = Find.CurrentMap?.generatorDef.renderWorld == true ? WorldRenderMode.Background : WorldRenderMode.None;
    }

    //同一个可见性检查也控制顶栏人物的点选和框选。
    [HarmonyPrefix, HarmonyPatch(typeof(ColonistBar), "Visible", MethodType.Getter)]
    private static bool ShowColonists() => RoadGame.Active == null;

    //原版上下个人物快捷键只轮换关卡中实际出生的队员。
    [HarmonyPostfix, HarmonyPatch(typeof(ThingSelectionUtility), nameof(ThingSelectionUtility.SelectableByHotkey))]
    private static void LimitColonistCycle(Thing t, ref bool __result)
    {
        if (__result && RoadGame.Active is { } run)
            __result = run.Phase == RoadPhase.Battle && t.Map == run.LevelMap;
    }
}
