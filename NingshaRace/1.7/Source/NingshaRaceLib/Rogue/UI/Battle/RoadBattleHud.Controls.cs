using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Foundation;

namespace NingshaRaceLib.Rogue
{
    //绘制地图右侧的战备栏和紧急脱出入口。
    internal static partial class RoadBattleHud
    {
        //侧栏标题和按钮统一留出文字上下间距。
        private static float SideHeaderHeight => Mathf.Max(26f, RoadUiStyle.LineHeight(GameFont.Tiny) + 8f);

        //按实际字体计算战备操作按钮高度。
        private static float DockButtonHeight(bool compact) =>
            Mathf.Max(compact ? 28f : 32f, RoadUiStyle.LineHeight(GameFont.Tiny) + 10f);

        //估算战备栏完整展开所需的总高度。
        private static float EstimateDockTotalHeight(float innerWidth, bool compact)
        {
            float padY = compact ? 12f : 16f;
            float headerH = SideHeaderHeight;
            float btnH = DockButtonHeight(compact);
            float gap = compact ? 3f : 4f;
            float mainButtonsH = 4f * (btnH + gap);
            float exitH = btnH + 10f;

            int previewCount = skills.Count + relics.Count;
            float previewH = 0f;
            if (previewCount > 0)
            {
                previewH = SideHeaderHeight + 7f;
                if (!previewFolded)
                {
                    int rows = ComputePreviewRowCount(previewCount, innerWidth, compact);
                    float tileStep = PreviewTileSize(compact) + 4f;
                    previewH += Mathf.Min(3, rows) * tileStep - 4f;
                }
            }

            return padY + headerH + 6f + mainButtonsH + (previewH > 0f ? previewH + gap : 0f) + exitH;
        }

        //绘制右侧边缘琥珀战备栏，聚合背包、技能、遗物、策略、撤离与已有物品预览。
        private static void DrawDockIsland(IRoadSession game, Rect localRect, Rect screenRect, HudLayout layout, float enterT)
        {
            if (collapsed || !sessionEntered || game.Phase != RoadPhase.Battle)
            {
                return;
            }

            using (new RoadGuiScope())
            {
                int skillKinds = skills.Count, relicCount = relics.Count;
                int previewCount = skillKinds + relicCount;

                if (dockFolded)
                {
                    DepartPreviewTray();
                    string tabTip = (RoadText.Get("Ningsha_HUD_BattleHudControls_01") + " ") + invStacks + (" " + RoadText.Get("Ningsha_HUD_BattleHudControls_02") + " ") + skillKinds + (" " + RoadText.Get("Ningsha_HUD_BattleHudControls_03") + " ") + relicCount;
                    if (DrawFoldedEdgeTab(localRect, enterT, "UI/Rogue/Relic", RoadText.Get("Ningsha_HUD_BattleHudControls_04"),
                        (relicCount + skillKinds).ToString(), NingshaPalette.Warning, false, tabTip, false))
                    {
                        DepartIsland(IslandDock);
                        dockFolded = false;
                        TriggerIslandEnter(IslandDock, 0f);
                    }
                    return;
                }

                DrawSandIslandSurface(localRect, enterT, NingshaPalette.Warning, false, false, true);

                float padX = layout.Compact ? 6f : 9f;
                float padY = layout.Compact ? 6f : 8f;
                Rect inner = new Rect(localRect.x + padX, localRect.y + padY,
                    Mathf.Max(40f, localRect.width - padX * 2f),
                    Mathf.Max(40f, localRect.height - padY * 2f));

                float headerH = SideHeaderHeight;
                if (DrawDockHeader(new Rect(inner.x, inner.y, inner.width, headerH), layout.Compact))
                {
                    DepartPreviewTray();
                    DepartIsland(IslandDock);
                    dockFolded = true;
                    TriggerIslandEnter(IslandDock, 0f);
                    return;
                }

                float bodyTop = inner.y + headerH + 5f;
                DrawAmberSeparator(inner.x, bodyTop - 3f, inner.width);

                float btnH = DockButtonHeight(layout.Compact);
                float gap = layout.Compact ? 3f : 4f;
                bool pinExit = !layout.Compact && (inner.yMax - bodyTop) >= 186f;
                float footerH = pinExit ? btnH + 9f : 0f;
                Rect bodyRect = new Rect(inner.x, bodyTop, inner.width, Mathf.Max(24f, inner.yMax - bodyTop - footerH));

                float contentH = MeasureDockBodyHeight(previewCount, bodyRect.width, btnH, gap, layout.Compact, !pinExit);
                bool needScroll = contentH > bodyRect.height + 0.5f;
                float viewW = bodyRect.width - (needScroll ? 16f : 0f);
                if (needScroll)
                {
                    contentH = MeasureDockBodyHeight(previewCount, viewW, btnH, gap, layout.Compact, !pinExit);
                }
                Rect viewRect = new Rect(0f, 0f, Mathf.Max(40f, viewW), Mathf.Max(contentH, bodyRect.height));

                Widgets.BeginScrollView(bodyRect, ref dockScroll, viewRect, needScroll);
                float y = 0f;

                string invTip = invTotal > 0
                    ? RoadText.Get("Ningsha_HUD_BattleHudControls_05") + invStacks + (" " + RoadText.Get("Ningsha_HUD_BattleHudControls_06") + " ") + invTotal + (" " + RoadText.Get("Ningsha_HUD_BattleHudControls_07"))
                    : RoadText.Get("Ningsha_HUD_BattleHudControls_08");
                if (RoadUiStyle.DrawIconButton(new Rect(0f, y, viewRect.width, btnH), RoadVisuals.GetIcon("UI/Rogue/Extraction"), (RoadText.Get("Ningsha_HUD_BattleHudControls_09") + " ") + invStacks,
                    accent: NingshaPalette.Sand, tooltip: invTip, font: GameFont.Tiny))
                {
                    RoadPresentation.OpenInspector(game, RoadInspectTab.Inventory);
                }
                y += btnH + gap;

                if (RoadUiStyle.DrawIconButton(new Rect(0f, y, viewRect.width, btnH), RoadVisuals.GetIcon("Things/Rogue/SandTablet"), (RoadText.Get("Ningsha_HUD_BattleHudControls_10") + " ") + skillKinds + "/" + skillCopies,
                    accent: NingshaPalette.Jade,
                    tooltip: RoadText.Get("Ningsha_HUD_BattleHudControls_11") + skillKinds + (" " + RoadText.Get("Ningsha_HUD_BattleHudControls_12") + " ") + skillCopies + (" " + RoadText.Get("Ningsha_HUD_BattleHudControls_13")), font: GameFont.Tiny))
                {
                    RoadPresentation.OpenInspector(game, RoadInspectTab.Skills);
                }
                y += btnH + gap;

                if (RoadUiStyle.DrawIconButton(new Rect(0f, y, viewRect.width, btnH), RoadVisuals.GetIcon("UI/Rogue/Relic"), (RoadText.Get("Ningsha_HUD_BattleHudControls_14") + " ") + relicCount,
                    accent: NingshaPalette.Warning, tooltip: RoadText.Get("Ningsha_HUD_BattleHudControls_15"), font: GameFont.Tiny))
                {
                    RoadPresentation.OpenInspector(game, RoadInspectTab.Relics);
                }
                y += btnH + gap;

                if (RoadUiStyle.DrawIconButton(new Rect(0f, y, viewRect.width, btnH), RoadVisuals.GetIcon("UI/Rogue/Strategy"), RoadText.Get("Ningsha_HUD_BattleHudControls_16"),
                    accent: NingshaPalette.Erosion, tooltip: RoadText.Get("Ningsha_HUD_BattleHudControls_17"), font: GameFont.Tiny))
                {
                    RoadPresentation.OpenInspector(game, RoadInspectTab.Strategy);
                }
                y += btnH + gap;

                if (previewCount > 0)
                {
                    y = DrawDockPreviewSection(game, y, viewRect.width, bodyRect, screenRect, layout.Compact, previewCount);
                    y += gap;
                }
                else
                {
                    DepartPreviewTray();
                }

                if (!pinExit)
                {
                    DrawAmberSeparator(0f, y + 2f, viewRect.width);
                    y += 6f;
                    DrawEmergencyExitButton(new Rect(0f, y, viewRect.width, btnH), game, layout.Compact);
                }
                Widgets.EndScrollView();

                if (pinExit)
                {
                    float exitTop = bodyRect.yMax + 9f;
                    DrawAmberSeparator(inner.x, bodyRect.yMax + 4f, inner.width);
                    DrawEmergencyExitButton(new Rect(inner.x, exitTop, inner.width, btnH), game, false);
                }
            }
        }

        //绘制右侧战备栏顶栏与局部收拢开关。
        private static bool DrawDockHeader(Rect rect, bool compact)
        {
            float iconSize = compact ? 15f : 17f;
            RoadUiStyle.DrawIcon(new Rect(rect.x, rect.y + (rect.height - iconSize) * 0.5f, iconSize, iconSize),
                RoadVisuals.GetIcon("UI/Rogue/Relic"), NingshaPalette.Warning);

            float foldW = compact ? 26f : 30f;
            Rect foldBtn = new Rect(rect.xMax - foldW, rect.y, foldW, rect.height);
            bool clickedFold = RoadUiStyle.DrawButton(foldBtn, RoadText.Get("Ningsha_HUD_BattleHudControls_18"),
                tooltip: RoadText.Get("Ningsha_HUD_BattleHudControls_19"), font: GameFont.Tiny);

            Rect titleRect = new Rect(rect.x + iconSize + 4f, rect.y,
                Mathf.Max(20f, foldBtn.x - rect.x - iconSize - 8f), rect.height);
            RoadUiStyle.DrawLabel(titleRect, RoadText.Get("Ningsha_HUD_BattleHudControls_04"), NingshaPalette.Sand,
                GameFont.Tiny, TextAnchor.MiddleLeft, false);
            return clickedFold;
        }

        //绘制紧急撤离按钮，打开全屏脱出确认。
        private static void DrawEmergencyExitButton(Rect rect, IRoadSession game, bool compact)
        {
            if (RoadUiStyle.DrawButton(rect, compact ? RoadText.Get("Ningsha_HUD_BattleHudControls_20") : RoadText.Get("Ningsha_Run_Extraction_01"),
                accent: NingshaPalette.Danger, tooltip: RoadText.Get("Ningsha_HUD_BattleHudControls_21"), font: GameFont.Tiny))
            {
                RoadPresentation.OpenConfirmExit(game);
            }
        }
    }
}
