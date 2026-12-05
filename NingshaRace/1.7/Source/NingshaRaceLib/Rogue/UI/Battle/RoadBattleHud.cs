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
            public float EnterDuration;
            public float SlideX;
            public float SlideY;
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

        //退出战斗界面时对历史全部可见面板出沙并清空记录。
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
                battleTitle = $"第{game.Layer}层 · {game.BattleNodeTitle}";
                nextLoadoutUpdate = 0f;
                TriggerIslandEnter(IslandTop, 0f, 0.26f, 0f, -18f);
                if (!collapsed)
                {
                    TriggerIslandEnter(IslandSquad, 0.04f, 0.28f, -24f, 0f);
                    TriggerIslandEnter(IslandDock, 0.08f, 0.28f, 24f, 0f);
                }
            }

            using (new RoadGuiScope())
            {
                if (!collapsed) RefreshLoadout(game);
                HudLayout layout = ComputeLayout(game);

                float topEnter = GetEnterProgress(IslandTop);
                Rect topDrawRect = GetAnimatedIslandRect(IslandTop, layout.TopRect);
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
                Rect squadDrawRect = GetAnimatedIslandRect(IslandSquad, layout.SquadRect);
                RecordIsland(IslandSquad, squadDrawRect);
                Find.WindowStack.ImmediateWindow(WindowIdSquad, squadDrawRect, WindowLayer.GameUI,
                    () => DrawSquadIsland(game, squadDrawRect.AtZero(), layout, squadEnter), false, false, 0f);

                float dockEnter = GetEnterProgress(IslandDock);
                Rect dockDrawRect = GetAnimatedIslandRect(IslandDock, layout.DockRect);
                RecordIsland(IslandDock, dockDrawRect);
                Find.WindowStack.ImmediateWindow(WindowIdDock, dockDrawRect, WindowLayer.GameUI,
                    () => DrawDockIsland(game, dockDrawRect.AtZero(), dockDrawRect, layout, dockEnter), false, false, 0f);
            }
        }

        //切换战斗 HUD 总体收起与展开状态，并在区域消失时触发出沙。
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
                TriggerIslandEnter(IslandSquad, 0.03f, 0.26f, -22f, 0f);
                TriggerIslandEnter(IslandDock, 0.06f, 0.26f, 22f, 0f);
            }
        }

        //记录当前帧面板的实际屏幕位置以供消失与退出时出沙。
        private static void RecordIsland(int index, Rect screenRect)
        {
            islands[index].Visible = true;
            islands[index].LastRect = screenRect;
        }

        //为指定面板启动带延迟与位移的沙金入场动效。
        private static void TriggerIslandEnter(int index, float delay, float duration, float slideX, float slideY)
        {
            islands[index].EnterStartTime = Time.realtimeSinceStartup;
            islands[index].EnterDelay = delay;
            islands[index].EnterDuration = Mathf.Max(0.08f, duration);
            islands[index].SlideX = slideX;
            islands[index].SlideY = slideY;
        }

        //计算指定面板当前的缓动入场进度。
        private static float GetEnterProgress(int index)
        {
            IslandTrack track = islands[index];
            if (track.EnterDuration <= 0.001f)
            {
                return 1f;
            }
            float elapsed = Time.realtimeSinceStartup - track.EnterStartTime - track.EnterDelay;
            if (elapsed <= 0f)
            {
                return 0f;
            }
            return EaseOutCubic(Mathf.Clamp01(elapsed / track.EnterDuration));
        }

        //根据入场进度计算带位移滑入的实际窗口屏幕区域。
        private static Rect GetAnimatedIslandRect(int index, Rect targetRect)
        {
            float t = GetEnterProgress(index);
            if (t >= 0.999f)
            {
                return targetRect;
            }
            float inv = 1f - t;
            return new Rect(
                Mathf.Round(targetRect.x + islands[index].SlideX * inv),
                Mathf.Round(targetRect.y + islands[index].SlideY * inv),
                targetRect.width,
                targetRect.height);
        }

        //在指定面板消失时对其旧实际屏幕区域出沙并清除可见标记。
        private static void DepartIsland(int index)
        {
            if (islands[index].Visible && islands[index].LastRect.width > 1f && islands[index].LastRect.height > 1f)
            {
                RoadSand.Depart(islands[index].LastRect);
            }
            islands[index].Visible = false;
            islands[index].LastRect = Rect.zero;
        }

        //在顶部资源条收起消失时对其旧实际屏幕区域出沙。
        private static void DepartResourceBand()
        {
            if (resourceVisible && lastResourceScreenRect.width > 1f && lastResourceScreenRect.height > 1f)
            {
                RoadSand.Depart(lastResourceScreenRect);
            }
            resourceVisible = false;
            lastResourceScreenRect = Rect.zero;
        }

        //在右侧预览托盘折叠或清空消失时对其旧实际屏幕区域出沙。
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
