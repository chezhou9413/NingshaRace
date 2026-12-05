using System.Runtime.CompilerServices;
using Verse;

namespace NingshaRaceLib.Combat.SnakeBellySword.Rendering
{
    //只在播放对应挥击的地图上隐藏原武器。
    public static class SnakeBellySwordRenderState
    {
        //武器离图后，旧地图的动画不能遮住新地图上的武器。
        private sealed class Swing
        {
            internal int mapId, until;
        }

        private static readonly ConditionalWeakTable<Thing, Swing> swings = new();

        //记下挥击开始的地图和结束的游戏刻。
        public static void HideWeapon(Thing weapon, int durationTicks)
        {
            if (weapon?.MapHeld is not { } map) return;
            Swing swing = swings.GetOrCreateValue(weapon);
            swing.mapId = map.uniqueID;
            swing.until = GenTicks.TicksGame + durationTicks;
        }

        //绘制时只读取武器所属地图的动画记录。
        public static bool IsHidden(Thing weapon)
        {
            return weapon != null && swings.TryGetValue(weapon, out Swing swing) && weapon.MapHeld is { } map
                && swing.mapId == map.uniqueID && GenTicks.TicksGame < swing.until;
        }
    }
}
