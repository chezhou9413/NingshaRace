using HarmonyLib;
using Verse;

using NingshaRaceLib.Race.Rendering.BodyAddons;

namespace NingshaRaceLib.Core.Bootstrap
{
    //模组启动入口类，负责在 RimWorld 加载时注册当前程序集内的 Harmony 补丁。
    [StaticConstructorOnStartup]
    public static class MainEntry
    {
        //注册本模组的补丁并初始化种族附加贴图。
        static MainEntry()
        {
            var harmony = new Harmony("chezhou.race.ningsharace");
            harmony.PatchAll(typeof(MainEntry).Assembly);
            BodyAddonLinkFallbackUtility.Initialize();
            BodyAddonTextureScaleUtility.Initialize();
        }
    }
}
