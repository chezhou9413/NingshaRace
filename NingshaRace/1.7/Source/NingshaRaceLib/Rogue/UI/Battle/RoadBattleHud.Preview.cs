using System.Collections.Generic;
using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Foundation;

namespace NingshaRaceLib.Rogue
{
    //记录战利品快照并显示可打开的图标预览。
    internal static partial class RoadBattleHud
    {
        private static IReadOnlyList<RoadCard> relics, skills;
        private static int invStacks, invTotal, skillCopies;
        private static float nextLoadoutUpdate;

        //只为战备栏定时取得一次背包快照，鼠标事件和图标逐项绘制直接使用同一批数值。
        private static void RefreshLoadout(IRoadSession game)
        {
            float now = Time.realtimeSinceStartup;
            if (skills != null && now < nextLoadoutUpdate) return;
            nextLoadoutUpdate = now + 0.30f;
            relics = game.Relics;
            skills = game.Skills;
            var inventory = game.InventorySummary;
            skillCopies = inventory.SkillCopies;
            invStacks = inventory.Stacks;
            invTotal = inventory.Items;
        }

        //预览图标、计数和滚动区共用同一尺寸。
        private static float PreviewTileSize(bool compact) =>
            Mathf.Max(compact ? 28f : 32f, RoadUiStyle.LineHeight(GameFont.Tiny) + 10f);

        //绘制战备栏内的已持有遗物与技能书图标快览区，支持独立折叠与边缘收光。
        private static float DrawDockPreviewSection(IRoadSession game, float y, float viewWidth,
            Rect bodyRect, Rect screenRect, bool compact, int previewCount)
        {
            DrawAmberSeparator(0f, y + 1f, viewWidth);
            y += 4f;

            float headH = SideHeaderHeight;
            string toggle = RoadText.Get("Ningsha_HUD_BattleHudPreview_05") + " " + previewCount + "  " +
                RoadText.Get(previewFolded ? "Ningsha_HUD_BattleHudPreview_01" : "Ningsha_HUD_BattleHudPreview_02");
            if (RoadUiStyle.DrawButton(new Rect(0f, y, viewWidth, headH), toggle,
                tooltip: RoadText.Get(previewFolded ? "Ningsha_HUD_BattleHudPreview_03" : "Ningsha_HUD_BattleHudPreview_04"),
                font: GameFont.Tiny))
            {
                if (!previewFolded) DepartPreviewTray();
                previewFolded = !previewFolded;
            }
            y += headH + 3f;

            if (previewFolded)
            {
                DepartPreviewTray();
                return y;
            }

            float tileSize = PreviewTileSize(compact);
            float tileGap = 4f;
            int cols = Mathf.Max(1, Mathf.FloorToInt((viewWidth + tileGap) / (tileSize + tileGap)));
            float gridTop = y;
            int index = 0;

            DrawPreviewCardGrid(relics, ref index, cols, gridTop, tileSize, tileGap,
                "UI/Rogue/Relic", NingshaPalette.Warning, RoadInspectTab.Relics, game);
            DrawPreviewCardGrid(skills, ref index, cols, gridTop, tileSize, tileGap,
                "UI/Rogue/Strategy", NingshaPalette.Jade, RoadInspectTab.Skills, game);

            int rows = Mathf.Max(1, (index + cols - 1) / cols);
            float gridH = rows * (tileSize + tileGap) - tileGap;
            RecordVisiblePreviewScreenRect(new Rect(0f, gridTop, viewWidth, gridH), bodyRect, screenRect);
            return gridTop + gridH;
        }

        //按网格依次绘制单个分类的预览图标与计数角标，点击打开对应页签。
        private static void DrawPreviewCardGrid(IReadOnlyList<RoadCard> cards, ref int index, int cols,
            float gridTop, float tileSize, float tileGap, string fallbackIcon, Color rimColor,
            RoadInspectTab targetTab, IRoadSession game)
        {
            if (cards == null)
            {
                return;
            }

            for (int i = 0; i < cards.Count; i++)
            {
                RoadCard card = cards[i];
                if (card == null)
                {
                    continue;
                }

                int col = index % cols;
                int row = index / cols;
                index++;

                Rect tile = new Rect(col * (tileSize + tileGap), gridTop + row * (tileSize + tileGap), tileSize, tileSize);
                bool clicked = RoadControlSkin.Interact(tile, card.Id?.GetHashCode() ?? index, true,
                    out float hover, out bool pressed);
                if (clicked) RoadPresentation.OpenInspector(game, targetTab);
                if (Event.current.type != EventType.Repaint) continue;
                Color border = Color.Lerp(RoadUiStyle.WithAlpha(Color.Lerp(NingshaPalette.Brass, rimColor, 0.45f), 0.78f),
                    NingshaPalette.Sand, hover);
                RoadUiStyle.DrawBox(tile, NingshaPalette.Recess, border, 1f);
                RoadUiStyle.DrawIcon(tile.ContractedBy(2f), RoadVisuals.GetIcon(card.Icon, fallbackIcon), NingshaPalette.Ink);

                if (card.Count > 1)
                {
                    string number = card.Count.ToString();
                    float h = RoadUiStyle.LineHeight(GameFont.Tiny);
                    float w = Mathf.Min(tile.width - 2f, RoadUiStyle.CalcWidth(number, GameFont.Tiny) + 4f);
                    Rect countRect = new(tile.xMax - w - 1f, tile.yMax - h - 1f, w, h);
                    Widgets.DrawBoxSolid(countRect, RoadUiStyle.WithAlpha(NingshaPalette.Recess, 0.88f));
                    RoadUiStyle.DrawLabel(countRect, number, NingshaPalette.Sand, GameFont.Tiny, TextAnchor.MiddleCenter);
                }
                RoadControlSkin.DrawFocus(tile, rimColor, hover, pressed);
                if (Mouse.IsOver(tile))
                {
                    string tip = card.Title + (card.Count > 1 ? " ×" + card.Count : string.Empty)
                        + (card.Description.NullOrEmpty() ? string.Empty : "\n" + card.Description);
                    TooltipHandler.TipRegion(tile, tip);
                }
            }
        }

        //将滚动视口中可见的预览网格换算为真实屏幕区域并记录。
        private static void RecordVisiblePreviewScreenRect(Rect localGridRect, Rect bodyRect, Rect screenRect)
        {
            float localLeft = bodyRect.x + localGridRect.x - dockScroll.x;
            float localTop = bodyRect.y + localGridRect.y - dockScroll.y;
            float visLeft = Mathf.Max(bodyRect.x, localLeft);
            float visTop = Mathf.Max(bodyRect.y, localTop);
            float visRight = Mathf.Min(bodyRect.xMax, localLeft + localGridRect.width);
            float visBottom = Mathf.Min(bodyRect.yMax, localTop + localGridRect.height);

            if (visRight - visLeft > 2f && visBottom - visTop > 2f)
            {
                lastPreviewScreenRect = new Rect(screenRect.x + visLeft, screenRect.y + visTop,
                    visRight - visLeft, visBottom - visTop);
                previewVisible = true;
            }
            else
            {
                previewVisible = false;
                lastPreviewScreenRect = Rect.zero;
            }
        }

        //计算战备栏主体滚动内容所需的精确像素高度。
        private static float MeasureDockBodyHeight(int previewCount, float width, float btnH, float gap,
            bool compact, bool includeExit)
        {
            float h = 4f * (btnH + gap);
            if (previewCount > 0)
            {
                h += SideHeaderHeight + 7f;
                if (!previewFolded)
                {
                    int rows = ComputePreviewRowCount(previewCount, width, compact);
                    float tileSize = PreviewTileSize(compact);
                    h += rows * (tileSize + 4f) - 4f;
                }
                h += gap;
            }
            if (includeExit)
            {
                h += 6f + btnH;
            }
            return h;
        }

        //计算预览图标在给定宽度下所需的行数。
        private static int ComputePreviewRowCount(int count, float width, bool compact)
        {
            if (count <= 0)
            {
                return 0;
            }
            float tileSize = PreviewTileSize(compact);
            float tileGap = 4f;
            int cols = Mathf.Max(1, Mathf.FloorToInt((width + tileGap) / (tileSize + tileGap)));
            return (count + cols - 1) / cols;
        }
    }
}
