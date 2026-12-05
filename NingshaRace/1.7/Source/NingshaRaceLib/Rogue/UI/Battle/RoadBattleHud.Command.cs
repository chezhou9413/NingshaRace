using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Foundation;

namespace NingshaRaceLib.Rogue
{
    //绘制关卡标题、游戏速度、资源和提示。
    internal static partial class RoadBattleHud
    {
        private static readonly string[] SpeedLabels = { "暂停", "常速", "快速", "超快" };
        private static readonly string[] SpeedTips = { "暂停或继续游戏", "游戏常速", "游戏快速", "游戏超快" };
        private static readonly Color[] SpeedColors = { NingshaPalette.Warning, NingshaPalette.Jade, NingshaPalette.Sand, NingshaPalette.Erosion };

        //绘制顶部指挥栏：节点信息、战斗时钟、总体收起开关、四项资源与复苏提示。
        private static void DrawTopIsland(IRoadSession game, Rect localRect, Rect screenRect, HudLayout layout, float enterT)
        {
            if (!sessionEntered || game.Phase != RoadPhase.Battle) return;
            using (new RoadGuiScope())
            {
                DrawSandIslandSurface(localRect, enterT, NingshaPalette.Sand, true, false, false);

                float padX = layout.Compact ? 7f : 10f;
                float padY = layout.Compact ? 5f : 7f;
                Rect inner = new Rect(localRect.x + padX, localRect.y + padY,
                    Mathf.Max(40f, localRect.width - padX * 2f),
                    Mathf.Max(20f, localRect.height - padY * 2f));

                float row1H = layout.Compact ? 22f : 24f;
                DrawTopCommandRow(new Rect(inner.x, inner.y, inner.width, row1H), game, layout.Compact);

                float row2Top = inner.y + row1H + (layout.Compact ? 4f : 6f);
                float row2H = layout.Compact ? 21f : 24f;
                if (!collapsed && row2Top + row2H <= localRect.yMax - padY + 1f)
                {
                    DrawAmberSeparator(inner.x, row2Top - (layout.Compact ? 2f : 3f), inner.width);
                    Rect resRect = new Rect(inner.x, row2Top, inner.width, row2H);
                    DrawResources(resRect, game, layout.Compact);
                    lastResourceScreenRect = new Rect(screenRect.x + resRect.x, screenRect.y + resRect.y,
                        resRect.width, resRect.height);
                    resourceVisible = true;
                }

                if (RoadVisuals.HasActiveToast && localRect.height >= row2Top + row2H)
                    RoadVisuals.DrawToast(new Rect(inner.x, row2Top - 8f, inner.width, row2H + 3f));
            }
        }

        //绘制节点标题、原版速度档位与收起按钮。
        private static void DrawTopCommandRow(Rect rect, IRoadSession game, bool compact)
        {
            float toggleW = compact ? 42f : 48f;
            Rect toggleRect = new Rect(rect.xMax - toggleW, rect.y, toggleW, rect.height);
            if (RoadUiStyle.DrawButton(toggleRect, collapsed ? "展开" : "收起",
                accent: collapsed ? NingshaPalette.Sand : (Color?)null,
                tooltip: collapsed ? "展开资源、小队和战备" : "收起资源、小队和战备，保留流速控制",
                font: GameFont.Tiny))
            {
                ToggleMasterCollapse();
            }

            float gap = compact ? 5f : 8f;
            float speedW = Mathf.Min(compact ? 166f : 196f, Mathf.Max(120f, rect.width * 0.46f));
            Rect speedRect = new Rect(toggleRect.x - gap - speedW, rect.y, speedW, rect.height);
            DrawSpeedBar(speedRect, compact);

            float iconSize = compact ? 18f : 20f;
            Rect iconPlate = new Rect(rect.x, rect.y + (rect.height - iconSize) * 0.5f, iconSize, iconSize);
            RoadUiStyle.DrawBox(iconPlate, NingshaPalette.Recess, RoadUiStyle.WithAlpha(NingshaPalette.Brass, 0.75f), 1f);
            RoadUiStyle.DrawIcon(iconPlate.ContractedBy(2f), RoadVisuals.GetIcon("UI/Rogue/Battle"), NingshaPalette.Sand);

            float titleX = iconPlate.xMax + 5f;
            Rect titleRect = new Rect(titleX, rect.y, Mathf.Max(36f, speedRect.x - titleX - 6f), rect.height);
            RoadUiStyle.DrawLabel(titleRect, battleTitle, NingshaPalette.Sand,
                compact ? GameFont.Tiny : GameFont.Small, TextAnchor.MiddleLeft, false);
            var manager = Find.TickManager;
            string speed = manager.Paused ? "暂停" : $"{manager.TickRateMultiplier:0.##}×";
            string diffHint = string.IsNullOrWhiteSpace(game.DifficultyHint) ? string.Empty : "\n" + game.DifficultyHint;
            TooltipHandler.TipRegion(new Rect(rect.x, rect.y, Mathf.Max(20f, speedRect.x - rect.x - 4f), rect.height),
                $"{battleTitle}\n{game.LayerName} · {game.Difficulty}{diffHint}\n当前游戏速度：{speed}");
        }

        //直接操作原版速度，系统强制暂停时沿用原版按钮的禁用规则。
        private static void DrawSpeedBar(Rect rect, bool compact)
        {
            var manager = Find.TickManager;
            bool locked = manager.ForcePaused;
            TimeSpeed selected = locked ? TimeSpeed.Paused : manager.CurTimeSpeed;
            float gap = compact ? 3f : 4f;
            float btnW = (rect.width - gap * 3f) * 0.25f;

            for (int i = 0; i < SpeedLabels.Length; i++)
            {
                Rect btnRect = new Rect(rect.x + i * (btnW + gap), rect.y, btnW, rect.height);
                TimeSpeed speed = (TimeSpeed)i;
                bool active = selected == speed;
                if (RoadUiStyle.DrawButton(btnRect, SpeedLabels[i], !locked, active, SpeedColors[i], SpeedTips[i], GameFont.Tiny))
                {
                    if (speed == TimeSpeed.Paused) manager.TogglePaused();
                    else manager.CurTimeSpeed = speed;
                }
                if (active && Event.current.type == EventType.Repaint)
                {
                    Widgets.DrawBoxSolid(new Rect(btnRect.x + 3f, btnRect.yMax - 2f, Mathf.Max(4f, btnRect.width - 6f), 2f),
                        SpeedColors[i]);
                }
            }
        }

        //绘制战斗中四项核心资源条，并在窄档切换简洁标签。
        private static void DrawResources(Rect rect, IRoadSession game, bool compact)
        {
            float gap = compact ? 3f : 4f;
            float chipW = (rect.width - gap * 3f) * 0.25f;
            bool shortLabel = compact || chipW < 96f;
            var inventory = game.InventorySummary;
            int soul = inventory.Soul, max = game.MaxSoul, ash = inventory.Ash, reason = inventory.Reason, echo = inventory.Echo;
            float soulPct = max > 0 ? Mathf.Clamp01((float)soul / max) : 0f;

            RoadVisuals.DrawResourceChip(new Rect(rect.x, rect.y, chipW, rect.height), "soul",
                shortLabel ? "魂" : "可塑之魂", soul + "/" + max, NingshaPalette.Jade,
                "可塑之魂：" + soul + "/" + max, soulPct);
            RoadVisuals.DrawResourceChip(new Rect(rect.x + (chipW + gap), rect.y, chipW, rect.height), "ash",
                shortLabel ? "灰" : "未熄之灰", ash.ToString(), NingshaPalette.Warning,
                "未熄之灰：" + ash);
            RoadVisuals.DrawResourceChip(new Rect(rect.x + (chipW + gap) * 2f, rect.y, chipW, rect.height), "reason",
                shortLabel ? "理" : "蛇之理性", reason.ToString(), NingshaPalette.Sand,
                "蛇之理性：" + reason);
            string echoTip = string.IsNullOrWhiteSpace(game.DifficultyHint)
                ? "历史颤音：" + echo
                : "历史颤音：" + echo + "\n" + game.DifficultyHint;
            RoadVisuals.DrawResourceChip(new Rect(rect.x + (chipW + gap) * 3f, rect.y, chipW, rect.height), "echo",
                shortLabel ? "音" : "历史颤音", echo.ToString(), NingshaPalette.Erosion,
                echoTip);
        }
    }
}
