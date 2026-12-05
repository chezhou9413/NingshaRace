using RimWorld;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue
{
    //计算指挥栏、队员栏、战备栏及原版检查栏的实际占用。
    internal static partial class RoadBattleHud
    {
        //按逻辑分辨率计算窄档、普通 16:9 与超宽下的三岛布局。
        private static HudLayout ComputeLayout(IRoadSession game)
        {
            float screenW = Verse.UI.screenWidth;
            float screenH = Verse.UI.screenHeight;
            bool compact = screenW < 920f || screenH < 520f;
            bool ultrawide = screenW > 1980f && screenH >= 520f;

            HudLayout layout = new HudLayout
            {
                Compact = compact,
                Ultrawide = ultrawide,
                ScreenW = screenW,
                ScreenH = screenH
            };

            layout.TopRect = ComputeTopRect(compact, ultrawide, screenW);
            if (!collapsed)
            {
                layout.SquadRect = ComputeSquadRect(layout, game);
                layout.DockRect = ComputeDockRect(layout);
            }
            return layout;
        }

        //计算中上方节点与战斗时钟面板区域，并缩起时保留流速和定位。
        private static Rect ComputeTopRect(bool compact, bool ultrawide, float screenW)
        {
            float width = compact
                ? Mathf.Min(screenW - 16f, 464f)
                : (ultrawide ? 580f : Mathf.Clamp(screenW * 0.44f, 476f, 560f));
            width = Mathf.Max(260f, width);
            float x = Mathf.Round((screenW - width) * 0.5f);
            float y = compact ? 6f : 10f;

            float targetH = collapsed && !RoadVisuals.HasActiveToast ? (compact ? 32f : 38f) : (compact ? 58f : 68f);
            if (topCurrentH <= 1f)
            {
                topCurrentH = targetH;
                topMorphFromH = targetH;
            }
            else
            {
                float t = EaseOutCubic(Mathf.Clamp01((Time.realtimeSinceStartup - topMorphStartTime) / 0.22f));
                topCurrentH = Mathf.Lerp(topMorphFromH, targetH, t);
                if (Mathf.Abs(topCurrentH - targetH) < 0.5f)
                {
                    topCurrentH = targetH;
                }
            }

            return new Rect(x, y, width, Mathf.Round(topCurrentH));
        }

        //计算左侧中段队员面板或折叠标签的屏幕区域。
        private static Rect ComputeSquadRect(HudLayout layout, IRoadSession game)
        {
            float edgeX = layout.Compact ? 6f : (layout.Ultrawide ? 24f : 12f);
            float bandBottom = layout.Compact ? (layout.ScreenH - 110f) : (layout.ScreenH - 185f);

            //征召后原版检查栏与标签占据左下角。
            if (Find.MainTabsRoot.OpenTab == MainButtonDefOf.Inspect && MainButtonDefOf.Inspect.TabWindow is MainTabWindow_Inspect inspection)
                bandBottom = Mathf.Min(bandBottom, inspection.PaneTopY - InspectPaneUtility.TabHeight - 6f);

            if (squadFolded)
            {
                float tabW = layout.Compact ? 38f : 44f;
                float tabH = layout.Compact ? 80f : 102f;
                float foldTop = edgeX + tabW > layout.TopRect.x - 8f ? layout.TopRect.yMax + 6f : Mathf.Min(108f, bandBottom - tabH);
                float availH = Mathf.Max(32f, bandBottom - foldTop);
                float finalH = Mathf.Min(tabH, availH);
                float foldY = Mathf.Round(foldTop + Mathf.Max(0f, (availH - finalH) * 0.5f));
                return new Rect(edgeX, foldY, tabW, finalH);
            }

            float width = layout.Compact
                ? Mathf.Min(164f, layout.ScreenW * 0.27f)
                : (layout.Ultrawide ? 266f : Mathf.Clamp(layout.ScreenW * 0.185f, 224f, 256f));
            float bandTop = edgeX + width > layout.TopRect.x - 10f ? layout.TopRect.yMax + 6f : Mathf.Min(108f, bandBottom - 64f);
            float availBand = Mathf.Max(34f, bandBottom - bandTop);
            float maxH = Mathf.Min(availBand, layout.Compact ? 184f : 392f);

            int teamCount = game.Team.Count;
            float padY = layout.Compact ? 12f : 16f;
            float headerH = layout.Compact ? 24f : 28f;
            float rowH = layout.Compact ? 42f : 48f;
            float rowGap = 4f;
            int rows = Mathf.Max(1, teamCount);
            float neededH = padY + headerH + rows * rowH + Mathf.Max(0, rows - 1) * rowGap + 4f;
            float height = Mathf.Min(maxH, Mathf.Max(layout.Compact ? 80f : 96f, neededH));
            float y = Mathf.Round(bandTop + Mathf.Max(0f, (availBand - height) * 0.5f));
            return new Rect(edgeX, y, Mathf.Round(width), Mathf.Round(height));
        }

        //计算右侧边缘琥珀战备栏或折叠标签的屏幕区域。
        private static Rect ComputeDockRect(HudLayout layout)
        {
            float edgeMargin = layout.Compact ? 6f : (layout.Ultrawide ? 24f : 12f);
            float bandBottom = layout.Compact ? (layout.ScreenH - 112f) : (layout.ScreenH - 170f);

            if (Find.Selector.NumSelected > 0 && GizmoGridDrawer.HeightDrawnRecently > 0f && !layout.Compact)
                bandBottom = Mathf.Min(bandBottom, layout.ScreenH - GizmoGridDrawer.HeightDrawnRecently - 6f);

            if (dockFolded)
            {
                float tabW = layout.Compact ? 38f : 44f;
                float tabH = layout.Compact ? 80f : 102f;
                float tabX = layout.ScreenW - edgeMargin - tabW;
                float foldTop = tabX < layout.TopRect.xMax + 8f ? layout.TopRect.yMax + 6f : 108f;
                float availH = Mathf.Max(52f, bandBottom - foldTop);
                float finalH = Mathf.Min(tabH, availH);
                float foldY = Mathf.Round(foldTop + Mathf.Max(0f, (availH - finalH) * 0.5f));
                return new Rect(tabX, foldY, tabW, finalH);
            }

            float width = layout.Compact
                ? Mathf.Min(138f, layout.ScreenW * 0.22f)
                : (layout.Ultrawide ? 186f : Mathf.Clamp(layout.ScreenW * 0.135f, 158f, 178f));
            width = Mathf.Round(width);
            float x = layout.ScreenW - edgeMargin - width;
            float bandTop = x < layout.TopRect.xMax + 10f ? layout.TopRect.yMax + 6f : 108f;
            float availBand = Mathf.Max(82f, bandBottom - bandTop);
            float maxH = Mathf.Min(availBand, layout.Compact ? 200f : 388f);

            float padX = layout.Compact ? 6f : 9f;
            float neededH = EstimateDockTotalHeight(width - padX * 2f, layout.Compact);
            float height = Mathf.Min(maxH, Mathf.Max(layout.Compact ? 82f : 112f, neededH));
            float y = Mathf.Round(bandTop + Mathf.Max(0f, (availBand - height) * 0.5f));
            return new Rect(x, y, width, Mathf.Round(height));
        }
    }
}
