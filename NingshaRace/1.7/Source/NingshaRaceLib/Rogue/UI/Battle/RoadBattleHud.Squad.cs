using System.Collections.Generic;
using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Foundation;

namespace NingshaRaceLib.Rogue
{
    //绘制左侧中段队员面板，提供伤势诊断、选中聚焦反馈与队员档案入口。
    internal static partial class RoadBattleHud
    {
        //绘制左侧中段队员面板或可展开边缘标签。
        private static void DrawSquadIsland(IRoadSession game, Rect localRect, HudLayout layout, float enterT)
        {
            if (collapsed || !sessionEntered || game.Phase != RoadPhase.Battle)
            {
                return;
            }

            using (new RoadGuiScope())
            {
                IReadOnlyList<Pawn> team = game.Team;
                int teamCount = team.Count;

                if (squadFolded)
                {
                    SummarizeSquadHealth(team, out int aliveCount, out bool hasAlert);
                    string tabTip = "展开左侧队员状态栏\n存活 " + aliveCount + "/" + teamCount
                        + (hasAlert ? "\n注意：有队员处于危急或流血状态" : string.Empty);
                    if (DrawFoldedEdgeTab(localRect, enterT, "UI/Rogue/Battle", "小队",
                        aliveCount + "/" + teamCount, hasAlert ? NingshaPalette.Warning : NingshaPalette.Jade,
                        hasAlert, tabTip, true))
                    {
                        DepartIsland(IslandSquad);
                        squadFolded = false;
                        TriggerIslandEnter(IslandSquad, 0f, 0.24f, -22f, 0f);
                    }
                    return;
                }

                DrawSandIslandSurface(localRect, enterT, NingshaPalette.Jade, false, true, false);

                if (localRect.height < 73f)
                {
                    DrawSquadStrip(localRect, game);
                    return;
                }

                float padX = layout.Compact ? 6f : 9f;
                float padY = layout.Compact ? 6f : 8f;
                Rect inner = new Rect(localRect.x + padX, localRect.y + padY,
                    Mathf.Max(40f, localRect.width - padX * 2f),
                    Mathf.Max(40f, localRect.height - padY * 2f));

                float headerH = layout.Compact ? 20f : 22f;
                if (DrawSquadHeader(new Rect(inner.x, inner.y, inner.width, headerH), game, teamCount, layout.Compact))
                {
                    DepartIsland(IslandSquad);
                    squadFolded = true;
                    TriggerIslandEnter(IslandSquad, 0f, 0.22f, -14f, 0f);
                    return;
                }

                float listTop = inner.y + headerH + 5f;
                DrawAmberSeparator(inner.x, listTop - 3f, inner.width);
                Rect listRect = new Rect(inner.x, listTop, inner.width, Mathf.Max(24f, inner.yMax - listTop));

                if (teamCount == 0)
                {
                    RoadUiStyle.DrawLabel(listRect, "当前无出战队员", NingshaPalette.Muted,
                        GameFont.Tiny, TextAnchor.MiddleCenter);
                    return;
                }

                float rowH = layout.Compact ? 42f : 48f;
                float rowGap = 4f;
                float contentH = teamCount * (rowH + rowGap) - rowGap;
                bool needScroll = contentH > listRect.height + 0.5f;
                Rect viewRect = new Rect(0f, 0f, Mathf.Max(40f, listRect.width - (needScroll ? 16f : 0f)),
                    Mathf.Max(contentH, listRect.height));

                Widgets.BeginScrollView(listRect, ref teamScroll, viewRect, needScroll);
                for (int i = 0; i < teamCount; i++)
                {
                    Pawn pawn = team[i];
                    if (pawn == null)
                    {
                        continue;
                    }
                    Rect row = new Rect(0f, i * (rowH + rowGap), viewRect.width, rowH);
                    DrawBattlePawnRow(row, game, pawn, i == 0, layout.Compact);
                }
                Widgets.EndScrollView();
            }
        }

        //绘制队员面板顶栏：标题、队伍编排资料入口与局部收拢开关。
        private static bool DrawSquadHeader(Rect rect, IRoadSession game, int teamCount, bool compact)
        {
            float foldW = compact ? 24f : 28f;
            Rect foldBtn = new Rect(rect.xMax - foldW, rect.y, foldW, rect.height);
            bool clickedFold = RoadUiStyle.DrawButton(foldBtn, "收",
                tooltip: "收拢左侧队员状态栏", font: GameFont.Tiny);

            float teamBtnW = compact ? 58f : 70f;
            Rect teamBtn = new Rect(foldBtn.x - 4f - teamBtnW, rect.y, teamBtnW, rect.height);
            string teamLabel = (compact ? "队 " : "队伍 ") + teamCount + "/" + game.TeamLimit;
            if (RoadUiStyle.DrawButton(teamBtn, teamLabel,
                tooltip: "查看队伍与顺序调整", font: GameFont.Tiny))
            {
                RoadPresentation.OpenInspector(game, RoadInspectTab.Team);
            }

            Rect titleRect = new Rect(rect.x, rect.y, Mathf.Max(20f, teamBtn.x - rect.x - 4f), rect.height);
            RoadUiStyle.DrawLabel(titleRect, compact ? "队员" : "小队状态", NingshaPalette.Sand,
                GameFont.Tiny, TextAnchor.MiddleLeft, false);
            return clickedFold;
        }

        //绘制单个队员状态卡，包含选中反馈、伤势与流血警示、聚焦定位及角色信息按钮。
        private static void DrawBattlePawnRow(Rect row, IRoadSession game, Pawn pawn, bool isLeader, bool compact)
        {
            bool selected = Find.Selector != null && Find.Selector.IsSelected(pawn);
            float revivePulse = RoadVisuals.GetPawnRevivePulse(pawn);
            float hp = pawn.Dead ? 0f : (pawn.health?.summaryHealth?.SummaryHealthPercent ?? 1f);
            float bleedRate = (!pawn.Dead && pawn.health?.hediffSet != null) ? pawn.health.hediffSet.BleedRateTotal : 0f;
            float pain = (!pawn.Dead && pawn.health?.hediffSet != null) ? pawn.health.hediffSet.PainTotal : 0f;

            ResolvePawnStatus(pawn, out string statusText, out Color statusColor);
            ResolvePawnInjury(pawn, hp, bleedRate, pain, out string injuryText, out Color injuryColor);

            Color? cardAccent = ResolvePawnCardAccent(pawn, selected, revivePulse, hp, bleedRate);
            RoadUiStyle.DrawCard(row, selected || revivePulse > 0.01f, cardAccent);

            if (selected && Event.current.type == EventType.Repaint)
            {
                Widgets.DrawBoxSolid(row.ContractedBy(1f), RoadUiStyle.WithAlpha(NingshaPalette.Sand, 0.11f));
                Widgets.DrawBoxSolid(new Rect(row.x + 1f, row.y + 2f, 3f, Mathf.Max(0f, row.height - 4f)),
                    NingshaPalette.Sand);
            }

            float portraitSize = compact ? 32f : 38f;
            Rect portraitRect = new Rect(row.x + (selected ? 6f : 4f),
                row.y + (row.height - portraitSize) * 0.5f, portraitSize, portraitSize);
            RoadUiStyle.DrawBox(portraitRect, NingshaPalette.Recess,
                RoadUiStyle.WithAlpha(selected ? NingshaPalette.Sand : NingshaPalette.Brass, selected ? 0.9f : 0.65f), 1f);
            RoadUiStyle.DrawPawnPortrait(portraitRect.ContractedBy(1f), pawn);
            if (bleedRate >= 0.05f && Event.current.type == EventType.Repaint)
            {
                float bleedAlpha = 0.45f + 0.45f * Mathf.Sin(Time.realtimeSinceStartup * 5.4f);
                Widgets.DrawBoxSolid(new Rect(portraitRect.x + 1f, portraitRect.yMax - 3f, portraitRect.width - 2f, 2f),
                    RoadUiStyle.WithAlpha(NingshaPalette.Danger, bleedAlpha));
            }

            float infoBtnW = compact ? 26f : 36f;
            float infoBtnH = compact ? 24f : 28f;
            Rect infoBtn = new Rect(row.xMax - infoBtnW - 4f, row.y + (row.height - infoBtnH) * 0.5f, infoBtnW, infoBtnH);
            if (RoadUiStyle.DrawButton(infoBtn, compact ? "详" : "信息",
                tooltip: "打开队员档案", font: GameFont.Tiny))
            {
                RoadPresentation.OpenPawnInfo(pawn);
            }

            Rect middle = new Rect(portraitRect.xMax + 5f, row.y + 3f,
                Mathf.Max(36f, infoBtn.x - portraitRect.xMax - 9f), row.height - 6f);
            float statusW = compact ? 30f : 34f;
            Rect nameRect = new Rect(middle.x, middle.y, Mathf.Max(18f, middle.width - statusW - 2f), 17f);
            Rect statusRect = new Rect(middle.xMax - statusW, middle.y, statusW, 17f);
            string nameText = (isLeader ? "★ " : string.Empty) + pawn.LabelShortCap;
            Color nameColor = (isLeader || selected) ? NingshaPalette.Sand : NingshaPalette.Ink;
            RoadUiStyle.DrawLabel(nameRect, nameText, nameColor, GameFont.Tiny, TextAnchor.MiddleLeft, false);
            RoadUiStyle.DrawLabel(statusRect, statusText, statusColor, GameFont.Tiny, TextAnchor.MiddleRight, false);

            float barY = middle.y + (compact ? 18f : 21f);
            float barH = compact ? 14f : 16f;
            Color hpColor = hp > 0.65f ? NingshaPalette.Jade : (hp > 0.3f ? NingshaPalette.Warning : NingshaPalette.Danger);
            string hpText = Mathf.RoundToInt(hp * 100f) + "%";
            bool showInjuryBadge = !compact && !injuryText.NullOrEmpty() && middle.width >= 108f;

            if (showInjuryBadge)
            {
                float badgeW = 42f;
                Rect barRect = new Rect(middle.x, barY, middle.width - badgeW - 4f, barH);
                RoadUiStyle.DrawBar(barRect, hp, hpColor, hpText, GameFont.Tiny);

                Rect badgeRect = new Rect(barRect.xMax + 4f, barY, badgeW, barH);
                RoadUiStyle.DrawBox(badgeRect, RoadUiStyle.WithAlpha(injuryColor, 0.18f),
                    RoadUiStyle.WithAlpha(injuryColor, 0.78f), 1f);
                RoadUiStyle.DrawLabel(badgeRect, injuryText, injuryColor, GameFont.Tiny, TextAnchor.MiddleCenter, false);
            }
            else
            {
                string barLabel = !injuryText.NullOrEmpty() && middle.width >= 66f ? hpText + " " + injuryText : hpText;
                Rect barRect = new Rect(middle.x, barY, middle.width, barH);
                RoadUiStyle.DrawBar(barRect, hp, hpColor, barLabel, GameFont.Tiny);
            }

            Rect selectRect = new Rect(row.x, row.y, Mathf.Max(0f, infoBtn.x - row.x - 2f), row.height);
            if (Mouse.IsOver(selectRect) && Event.current.type == EventType.Repaint)
            {
                Widgets.DrawBoxSolid(selectRect.ContractedBy(1f), RoadUiStyle.WithAlpha(NingshaPalette.Sand, 0.08f));
            }

            TooltipHandler.TipRegion(selectRect,
                BuildPawnTooltip(pawn, statusText, injuryText, hp, bleedRate, pain, selected));
            if (pawn.Spawned && Widgets.ButtonInvisible(selectRect, false))
            {
                RoadSand.Click(selectRect);
                RoadPresentation.FocusBattlePawn(game, pawn);
            }
        }

        //原版征召面板展开且高度紧张时，四个队员仍可直接点选，完整档案由右侧按钮进入。
        private static void DrawSquadStrip(Rect area, IRoadSession game)
        {
            Rect inner = area.ContractedBy(4f);
            const float teamWidth = 34f, gap = 2f;
            Rect team = new(inner.xMax - teamWidth, inner.y, teamWidth, inner.height);
            if (RoadUiStyle.DrawButton(team, "全队", tooltip: "打开队伍与角色档案", font: GameFont.Tiny))
                RoadPresentation.OpenInspector(game, RoadInspectTab.Team);
            int count = game.Team.Count;
            if (count == 0) return;
            float side = Mathf.Min(inner.height, (inner.width - teamWidth - count * gap) / count);
            for (int i = 0; i < count; i++)
            {
                Pawn pawn = game.Team[i];
                Rect tile = new(inner.x + i * (side + gap), inner.center.y - side * 0.5f, side, side);
                bool selected = Find.Selector.IsSelected(pawn);
                if (Event.current.type == EventType.Repaint)
                {
                    RoadUiStyle.DrawBox(tile, NingshaPalette.Recess, selected ? NingshaPalette.Sand : NingshaPalette.Brass);
                    RoadUiStyle.DrawPawnPortrait(tile.ContractedBy(1f), pawn);
                    float health = pawn.Dead ? 0f : pawn.health.summaryHealth.SummaryHealthPercent;
                    Widgets.DrawBoxSolid(new Rect(tile.x, tile.yMax - 2f, tile.width * health, 2f),
                        pawn.Downed || health < 0.45f ? NingshaPalette.Danger : NingshaPalette.Jade);
                }
                TooltipHandler.TipRegion(tile, pawn.LabelShortCap);
                if (pawn.Spawned && Widgets.ButtonInvisible(tile))
                {
                    RoadSand.Click(tile);
                    RoadPresentation.FocusBattlePawn(game, pawn);
                }
            }
        }
    }
}
