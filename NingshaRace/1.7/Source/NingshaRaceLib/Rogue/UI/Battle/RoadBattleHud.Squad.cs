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
                    string tabTip = (RoadText.Get("Ningsha_HUD_BattleHudSquad_01") + " ") + aliveCount + "/" + teamCount
                        + (hasAlert ? RoadText.Get("Ningsha_HUD_BattleHudSquad_02") : string.Empty);
                    if (DrawFoldedEdgeTab(localRect, enterT, "UI/Rogue/Battle", RoadText.Get("Ningsha_HUD_BattleHudSquad_03"),
                        aliveCount + "/" + teamCount, hasAlert ? NingshaPalette.Warning : NingshaPalette.Jade,
                        hasAlert, tabTip, true))
                    {
                        DepartIsland(IslandSquad);
                        squadFolded = false;
                        TriggerIslandEnter(IslandSquad, 0f);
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

                float headerH = SideHeaderHeight;
                if (DrawSquadHeader(new Rect(inner.x, inner.y, inner.width, headerH), game, teamCount, layout.Compact))
                {
                    DepartIsland(IslandSquad);
                    squadFolded = true;
                    TriggerIslandEnter(IslandSquad, 0f);
                    return;
                }

                float listTop = inner.y + headerH + 5f;
                DrawAmberSeparator(inner.x, listTop - 3f, inner.width);
                Rect listRect = new Rect(inner.x, listTop, inner.width, Mathf.Max(24f, inner.yMax - listTop));

                if (teamCount == 0)
                {
                    RoadUiStyle.DrawLabel(listRect, RoadText.Get("Ningsha_HUD_BattleHudSquad_04"), NingshaPalette.Muted,
                        GameFont.Tiny, TextAnchor.MiddleCenter);
                    return;
                }

                float rowH = SquadRowHeight(layout.Compact);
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
            bool clickedFold = RoadUiStyle.DrawButton(foldBtn, RoadText.Get("Ningsha_HUD_BattleHudControls_18"),
                tooltip: RoadText.Get("Ningsha_HUD_BattleHudSquad_05"), font: GameFont.Tiny);

            float teamBtnW = compact ? 58f : 70f;
            Rect teamBtn = new Rect(foldBtn.x - 4f - teamBtnW, rect.y, teamBtnW, rect.height);
            string teamLabel = (compact ? (RoadText.Get("Ningsha_HUD_BattleHudSquad_06") + " ") : (RoadText.Get("Ningsha_HUD_BattleHudSquad_07") + " ")) + teamCount + "/" + game.TeamLimit;
            if (RoadUiStyle.DrawButton(teamBtn, teamLabel,
                tooltip: RoadText.Get("Ningsha_HUD_BattleHudSquad_08"), font: GameFont.Tiny))
            {
                RoadPresentation.OpenInspector(game, RoadInspectTab.Team);
            }

            Rect titleRect = new Rect(rect.x, rect.y, Mathf.Max(20f, teamBtn.x - rect.x - 4f), rect.height);
            RoadUiStyle.DrawLabel(titleRect, compact ? RoadText.Get("Ningsha_HUD_BattleHudSquad_09") : RoadText.Get("Ningsha_HUD_BattleHudSquad_10"), NingshaPalette.Sand,
                GameFont.Tiny, TextAnchor.MiddleLeft, false);
            return clickedFold;
        }

        //昵称与血量各占一行，字体变化时同步调整滚动高度。
        private static float SquadRowHeight(bool compact) =>
            Mathf.Max(compact ? 44f : 50f, RoadUiStyle.LineHeight(GameFont.Tiny) * 2f + 12f);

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

            float infoBtnW = compact ? 30f : 40f;
            float infoBtnH = row.height - 6f;
            Rect infoBtn = new Rect(row.xMax - infoBtnW - 4f, row.y + (row.height - infoBtnH) * 0.5f, infoBtnW, infoBtnH);
            if (RoadUiStyle.DrawButton(infoBtn, compact ? RoadText.Get("Ningsha_HUD_BattleHudSquad_11") : RoadText.Get("Ningsha_HUD_BattleHudSquad_12"),
                tooltip: RoadText.Get("Ningsha_HUD_BattleHudSquad_13"), font: GameFont.Tiny))
            {
                RoadPresentation.OpenPawnInfo(pawn);
            }

            Rect middle = new Rect(portraitRect.xMax + 5f, row.y + 3f,
                Mathf.Max(36f, infoBtn.x - portraitRect.xMax - 9f), row.height - 6f);
            float textH = RoadUiStyle.LineHeight(GameFont.Tiny);
            float statusW = Mathf.Min(compact ? 30f : 38f, middle.width * 0.49f);
            Rect nameRect = new Rect(middle.x, middle.y, Mathf.Max(18f, middle.width - statusW - 2f), textH);
            Rect statusRect = new Rect(middle.xMax - statusW, middle.y, statusW, textH);
            string nameText = (isLeader ? "★ " : string.Empty) + pawn.LabelShortCap;
            Color nameColor = (isLeader || selected) ? NingshaPalette.Sand : NingshaPalette.Ink;
            RoadUiStyle.DrawLabel(nameRect, nameText, nameColor, GameFont.Tiny, TextAnchor.MiddleLeft, false);
            RoadUiStyle.DrawLabel(statusRect, statusText, statusColor, GameFont.Tiny, TextAnchor.MiddleRight, false);

            float barY = middle.y + textH + 2f;
            float barH = middle.yMax - barY;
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

            //信息按钮独立占位，头像、名字和血量均可定位队员。
            Rect selectRect = new(row.x, row.y, infoBtn.x - row.x, row.height);
            bool clicked = RoadControlSkin.Interact(selectRect, pawn.thingIDNumber, pawn.Spawned,
                out float hover, out bool pressed);
            if (hover > 0f)
                Widgets.DrawBoxSolid(selectRect.ContractedBy(1f), RoadUiStyle.WithAlpha(NingshaPalette.Jade, 0.12f * hover));
            RoadControlSkin.DrawFocus(selectRect, NingshaPalette.Jade, hover, pressed);
            if (Mouse.IsOver(selectRect))
                TooltipHandler.TipRegion(selectRect, BuildPawnTooltip(pawn, statusText, injuryText, hp, bleedRate, pain, selected));
            if (clicked) RoadPresentation.FocusBattlePawn(game, pawn);
        }

        //原版征召面板展开且高度紧张时，四个队员仍可直接点选，完整档案由右侧按钮进入。
        private static void DrawSquadStrip(Rect area, IRoadSession game)
        {
            Rect inner = area.ContractedBy(4f);
            const float teamWidth = 34f, gap = 2f;
            Rect team = new(inner.xMax - teamWidth, inner.y, teamWidth, inner.height);
            if (RoadUiStyle.DrawButton(team, RoadText.Get("Ningsha_HUD_BattleHudSquad_14"), tooltip: RoadText.Get("Ningsha_HUD_BattleHudSquad_15"), font: GameFont.Tiny))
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
                bool clicked = RoadControlSkin.Interact(tile, pawn.thingIDNumber, pawn.Spawned,
                    out float hover, out bool pressed);
                RoadControlSkin.DrawFocus(tile, NingshaPalette.Jade, hover, pressed);
                if (clicked) RoadPresentation.FocusBattlePawn(game, pawn);
            }
        }
    }
}
