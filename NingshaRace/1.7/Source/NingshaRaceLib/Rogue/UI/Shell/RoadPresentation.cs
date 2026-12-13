using System;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace NingshaRaceLib.Rogue
{
    //协调潜入模态窗口、战斗 HUD 与详情弹窗的生命周期，对接本局管理器。
    public static class RoadPresentation
    {
        private static IRoadSession activeSession;
        private static RoadModalWindow modalWindow;
        private static RoadInspectWindow inspectWindow;
        private static RoadDecisionWindow decisionWindow;
        private static RoadPawnDossier pawnWindow;
        private static RoadPhase displayedPhase;

        //每帧同步窗口状态：Idle 清理本局窗口，Battle 释放地图，其余阶段维持并重建模态窗口。
        public static void Sync(IRoadSession game)
        {
            if (game == null || game.Phase == RoadPhase.Idle)
            {
                if (activeSession == null) return;
                if (ReferenceEquals(activeSession, game) && displayedPhase == RoadPhase.Battle) RoadBattleHud.Exit();
                RoadPanels.SyncSession(null);
                CloseAllWindows();
                activeSession = null;
                displayedPhase = RoadPhase.Idle;
                RoadVisuals.Reset();
                RoadBattleHud.Reset();
                return;
            }

            if (!ReferenceEquals(activeSession, game))
            {
                CloseAllWindows();
                RoadBattleHud.Reset();
                displayedPhase = RoadPhase.Idle;
                activeSession = game;
            }

            RoadPanels.SyncSession(game);
            RoadVisuals.Track(game);
            if (Find.WindowStack == null)
            {
                return;
            }

            if (displayedPhase != game.Phase)
            {
                if (displayedPhase == RoadPhase.Battle) RoadBattleHud.Exit();
                CloseWindow(ref decisionWindow);
                CloseWindow(ref pawnWindow);
                CloseWindow(ref inspectWindow);
            }
            displayedPhase = game.Phase;
            if (game.Phase == RoadPhase.Battle)
            {
                CloseWindow(ref modalWindow);
                return;
            }

            if (modalWindow == null || !Find.WindowStack.Windows.Contains(modalWindow))
            {
                modalWindow = new RoadModalWindow(game);
                Find.WindowStack.Add(modalWindow);
            }
            else
            {
                modalWindow.Bind(game);
            }
        }

        //资料、档案和确认窗口覆盖整个屏幕，只给最上层页面计算风沙。
        internal static bool DrawingFrontPage => ReferenceEquals(Find.WindowStack.currentlyDrawnWindow,
            (Window)decisionWindow ?? (Window)pawnWindow ?? (Window)inspectWindow ?? modalWindow);

        //地图只在战斗中显示 HUD，退场沙流可以越过阶段边界。
        public static void Draw(IRoadSession game)
        {
            RoadSand.Draw();
            if (game?.Phase != RoadPhase.Battle) return;
            if (inspectWindow != null || decisionWindow != null || pawnWindow != null) RoadBattleHud.Exit();
            else RoadBattleHud.Draw(game);
        }

        //判断当前阶段是否允许发起紧急脱出。
        internal static bool CanEmergencyExit(RoadPhase phase)
        {
            return phase is RoadPhase.Route or RoadPhase.Battle;
        }

        //打开或切换到指定的全局详情页签。
        internal static void OpenInspector(IRoadSession game, RoadInspectTab tab)
        {
            if (game == null || Find.WindowStack == null)
            {
                return;
            }

            if (inspectWindow != null && Find.WindowStack.Windows.Contains(inspectWindow))
            {
                inspectWindow.Bind(game);
                inspectWindow.SelectTab(tab);
                return;
            }

            inspectWindow = new RoadInspectWindow(game, tab);
            Find.WindowStack.Add(inspectWindow);
        }

        //打开紧急脱出的二次确认弹窗。
        internal static void OpenConfirmExit(IRoadSession game)
        {
            if (game == null || Find.WindowStack == null || !CanEmergencyExit(game.Phase))
            {
                return;
            }

            string text = string.Format(RoadText.Get("Ningsha_Road_Presentation_01"), game.Budget);
            OpenDecision(game, RoadText.Get("Ningsha_Run_Extraction_01"), text, RoadText.Get("Ningsha_Road_Presentation_02"), game.RequestExtraction, true);
        }

        //同一次确认只对应打开窗口时的存档和阶段。
        internal static void OpenDecision(IRoadSession game, string title, string text, string acceptLabel, Action confirm, bool destructive)
        {
            if (!ReferenceEquals(activeSession, game) || game == null || decisionWindow != null) return;
            RoadPhase phase = game.Phase;
            decisionWindow = new RoadDecisionWindow(game, title, text, acceptLabel, () =>
            {
                if (ReferenceEquals(activeSession, game) && game.Phase == phase) confirm();
            }, destructive);
            Find.WindowStack.Add(decisionWindow);
        }

        //从潜入队伍打开全屏队员档案。
        internal static void OpenPawnInfo(Pawn pawn)
        {
            if (pawn == null || activeSession == null || pawnWindow != null) return;
            pawnWindow = new RoadPawnDossier(activeSession, pawn);
            Find.WindowStack.Add(pawnWindow);
        }

        //定位时收起详情，让玩家直接接管关卡地图中的队员。
        internal static void FocusBattlePawn(IRoadSession game, Pawn pawn)
        {
            if (game.Phase != RoadPhase.Battle || !pawn.Spawned || pawn.Map != Find.CurrentMap) return;
            CloseWindow(ref inspectWindow);
            CameraJumper.TryJumpAndSelect(new GlobalTargetInfo(pawn));
        }

        //通过原版主菜单标签打开 ESC 游戏设置与存档菜单。
        internal static void OpenGameMenu()
        {
            Find.MainTabsRoot?.SetCurrentTab(MainButtonDefOf.Menu);
        }

        //实际离开窗口栈时记录旧边界，按钮、Esc 和阶段推进共用一次退场。
        internal static void NotifyClosed(Window window)
        {
            if (activeSession != null && ReferenceEquals(activeSession, Current.Game?.GetComponent<RoadGame>()))
                RoadSand.Depart(window.windowRect);
            if (ReferenceEquals(window, modalWindow))
            {
                modalWindow = null;
            }
            else if (ReferenceEquals(window, inspectWindow))
            {
                inspectWindow = null;
            }
            else if (ReferenceEquals(window, decisionWindow)) decisionWindow = null;
            else if (ReferenceEquals(window, pawnWindow)) pawnWindow = null;
        }

        //关闭当前存档的全部潜入窗口。
        private static void CloseAllWindows()
        {
            CloseWindow(ref decisionWindow);
            CloseWindow(ref pawnWindow);
            CloseWindow(ref inspectWindow);
            CloseWindow(ref modalWindow);
        }

        //移除仍在当前窗口栈中的实例。
        private static void CloseWindow<T>(ref T window) where T : Window
        {
            if (window == null)
            {
                return;
            }

            T target = window;
            window = null;
            if (Find.WindowStack != null && Find.WindowStack.Windows.Contains(target))
            {
                Find.WindowStack.TryRemove(target, false);
            }
        }
    }
}
