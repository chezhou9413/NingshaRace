using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Foundation;

namespace NingshaRaceLib.Rogue
{
    //在战斗阶段以沉浸式边缘面板绘制指挥栏、队员栏与战备栏，避免遮挡中央战场与原版操作区。
    internal static partial class RoadBattleHud
    {
        private const int WindowIdTop = 173640291;
        private const int WindowIdSquad = 173640292;
        private const int WindowIdDock = 173640293;

        private const int IslandTop = 0;
        private const int IslandSquad = 1;
        private const int IslandDock = 2;
        private const int IslandCount = 3;

        //记录单个边缘面板的可见历史与入场动效参数。
        private struct IslandTrack
        {
            public bool Visible;
            public Rect LastRect;
            public float EnterStartTime;
            public float EnterDelay;
        }

        //描述当前分辨率档位与三座边缘面板的目标屏幕区域。
        private struct HudLayout
        {
            public bool Compact;
            public bool Ultrawide;
            public float ScreenW;
            public float ScreenH;
            public Rect TopRect;
            public Rect SquadRect;
            public Rect DockRect;
        }

        private static string battleTitle;
        private static bool collapsed;
        private static bool squadFolded;
        private static bool dockFolded;
        private static bool previewFolded;
        private static bool sessionEntered;
        private static Vector2 teamScroll;
        private static Vector2 dockScroll;
        private static readonly IslandTrack[] islands = new IslandTrack[IslandCount];
        private static Rect lastResourceScreenRect;
        private static bool resourceVisible;
        private static Rect lastPreviewScreenRect;
        private static bool previewVisible;
        private static float topMorphStartTime;
        private static float topMorphFromH;
        private static float topCurrentH;

        //重置战斗 HUD 的折叠、滚动与入场状态。
        public static void Reset()
        {
            collapsed = false;
            squadFolded = false;
            dockFolded = false;
            previewFolded = false;
            sessionEntered = false;
            teamScroll = Vector2.zero;
            dockScroll = Vector2.zero;
            lastResourceScreenRect = lastPreviewScreenRect = Rect.zero;
            resourceVisible = previewVisible = false;
            skills = relics = null;
            battleTitle = null;
            topMorphStartTime = 0f;
            topMorphFromH = 0f;
            topCurrentH = 0f;
            for (int i = 0; i < IslandCount; i++)
            {
                islands[i] = default;
            }
        }

        //退出战斗界面时对历史全部可见面板收光并清空记录。
        internal static void Exit()
        {
            if (!sessionEntered) return;
            for (int i = 0; i < IslandCount; i++)
            {
                DepartIsland(i);
                islands[i] = default;
            }
            lastResourceScreenRect = lastPreviewScreenRect = Rect.zero;
            resourceVisible = previewVisible = false;
            skills = relics = null;
            battleTitle = null;
            sessionEntered = false;
            topMorphStartTime = 0f;
            topMorphFromH = 0f;
            topCurrentH = 0f;
        }

        //绘制战斗阶段三座独立边缘面板，每座使用固定窗口 ID 拦截面板点击。
        public static void Draw(IRoadSession game)
        {
            if (Event.current.type != EventType.Repaint) return;

            if (!sessionEntered)
            {
                sessionEntered = true;
                battleTitle = string.Format(RoadText.Get("Ningsha_HUD_BattleHud_01"), game.Layer, game.BattleNodeTitle);
                nextLoadoutUpdate = 0f;
                TriggerIslandEnter(IslandTop, 0f);
                if (!collapsed)
                {
                    TriggerIslandEnter(IslandSquad, 0.04f);
                    TriggerIslandEnter(IslandDock, 0.08f);
                }
            }

            using (new RoadGuiScope())
            {
                if (!collapsed) RefreshLoadout(game);
                HudLayout layout = ComputeLayout(game);

                float topEnter = GetEnterProgress(IslandTop);
                Rect topDrawRect = layout.TopRect;
                RecordIsland(IslandTop, topDrawRect);
                Find.WindowStack.ImmediateWindow(WindowIdTop, topDrawRect, WindowLayer.GameUI,
                    () => DrawTopIsland(game, topDrawRect.AtZero(), topDrawRect, layout, topEnter), false, false, 0f);

                if (collapsed)
                {
                    DepartIsland(IslandSquad);
                    DepartIsland(IslandDock);
                    DepartResourceBand();
                    DepartPreviewTray();
                    return;
                }

                float squadEnter = GetEnterProgress(IslandSquad);
                Rect squadDrawRect = layout.SquadRect;
                RecordIsland(IslandSquad, squadDrawRect);
                Find.WindowStack.ImmediateWindow(WindowIdSquad, squadDrawRect, WindowLayer.GameUI,
                    () => DrawSquadIsland(game, squadDrawRect.AtZero(), layout, squadEnter), false, false, 0f);

                float dockEnter = GetEnterProgress(IslandDock);
                Rect dockDrawRect = layout.DockRect;
                RecordIsland(IslandDock, dockDrawRect);
                Find.WindowStack.ImmediateWindow(WindowIdDock, dockDrawRect, WindowLayer.GameUI,
                    () => DrawDockIsland(game, dockDrawRect.AtZero(), dockDrawRect, layout, dockEnter), false, false, 0f);
            }
        }

        //切换战斗 HUD 总体收起与展开状态，并在区域消失时触发收光。
        private static void ToggleMasterCollapse()
        {
            topMorphFromH = topCurrentH > 1f ? topCurrentH : (collapsed ? 36f : 66f);
            topMorphStartTime = Time.realtimeSinceStartup;
            if (!collapsed)
            {
                collapsed = true;
                DepartResourceBand();
                DepartPreviewTray();
                DepartIsland(IslandSquad);
                DepartIsland(IslandDock);
            }
            else
            {
                collapsed = false;
                TriggerIslandEnter(IslandSquad, 0.03f);
                TriggerIslandEnter(IslandDock, 0.06f);
            }
        }

        //记录当前帧面板的实际屏幕位置以供消失与退出时收光。
        private static void RecordIsland(int index, Rect screenRect)
        {
            islands[index].Visible = true;
            islands[index].LastRect = screenRect;
        }

        //入场时只沿固定面板边缘展开亮线，点击位置全程不变。
        private static void TriggerIslandEnter(int index, float delay)
        {
            islands[index].EnterStartTime = Time.realtimeSinceStartup;
            islands[index].EnterDelay = delay;
        }

        //三个面板错开少量时间入场。
        private static float GetEnterProgress(int index)
        {
            IslandTrack track = islands[index];
            return EaseOutCubic((Time.realtimeSinceStartup - track.EnterStartTime - track.EnterDelay) / 0.24f);
        }

        //在指定面板消失时对其旧实际屏幕区域收光并清除可见标记。
        private static void DepartIsland(int index)
        {
            if (islands[index].Visible && islands[index].LastRect.width > 1f && islands[index].LastRect.height > 1f)
            {
                RoadSand.Depart(islands[index].LastRect);
            }
            islands[index].Visible = false;
            islands[index].LastRect = Rect.zero;
        }

        //在顶部资源条收起消失时对其旧实际屏幕区域收光。
        private static void DepartResourceBand()
        {
            if (resourceVisible && lastResourceScreenRect.width > 1f && lastResourceScreenRect.height > 1f)
            {
                RoadSand.Depart(lastResourceScreenRect);
            }
            resourceVisible = false;
            lastResourceScreenRect = Rect.zero;
        }

        //在右侧预览托盘折叠或清空消失时对其旧实际屏幕区域收光。
        private static void DepartPreviewTray()
        {
            if (previewVisible && lastPreviewScreenRect.width > 1f && lastPreviewScreenRect.height > 1f)
            {
                RoadSand.Depart(lastPreviewScreenRect);
            }
            previewVisible = false;
            lastPreviewScreenRect = Rect.zero;
        }

        //提供平滑减速的三次缓出曲线。
        private static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }
    }
}
