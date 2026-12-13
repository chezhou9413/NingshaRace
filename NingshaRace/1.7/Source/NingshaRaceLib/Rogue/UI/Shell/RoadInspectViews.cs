using System.Collections.Generic;
using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Foundation;

namespace NingshaRaceLib.Rogue
{
    //实现详情弹窗中的队伍管理、通用卡片清单与全局策略总览绘制。
    internal static class RoadInspectViews
    {
        //绘制队伍列表、档案入口与队员顺序调整。
        public static void DrawTeamTab(IRoadSession session, Rect rect, ref Vector2 scroll)
        {
            string hint = RoadText.Get("Ningsha_Road_InspectViews_01");
            float hintH = RoadUiStyle.CalcHeight(hint, rect.width - 8f, GameFont.Tiny);
            RoadUiStyle.DrawLabel(new Rect(rect.x + 2f, rect.y, rect.width - 4f, hintH),
                hint, NingshaPalette.Muted, GameFont.Tiny, TextAnchor.UpperLeft, true);

            Rect listRect = new Rect(rect.x, rect.y + hintH + 6f, rect.width,
                Mathf.Max(40f, rect.height - hintH - 6f));
            IReadOnlyList<Pawn> team = session.Team;
            int count = team.Count;
            if (count == 0)
            {
                DrawEmptyCard(listRect, RoadText.Get("Ningsha_Road_InspectViews_02"));
                return;
            }

            float rowH = 74f;
            float gap = 8f;
            float totalH = count * (rowH + gap) - gap;
            bool needScroll = totalH > listRect.height;
            Rect viewRect = new Rect(0f, 0f, listRect.width - (needScroll ? 18f : 0f), Mathf.Max(totalH, listRect.height));

            int pendingFrom = -1;
            int pendingTo = -1;
            Widgets.BeginScrollView(listRect, ref scroll, viewRect, needScroll);
            for (int i = 0; i < count; i++)
            {
                Pawn pawn = team[i];
                if (pawn == null)
                {
                    continue;
                }
                Rect row = new Rect(0f, i * (rowH + gap), viewRect.width, rowH);
                DrawTeamMemberCard(row, session, pawn, i, count, ref pendingFrom, ref pendingTo);
            }
            Widgets.EndScrollView();

            if (pendingFrom >= 1 && pendingTo >= 1 && pendingFrom != pendingTo)
            {
                session.ReorderTeam(pendingFrom, pendingTo);
            }
        }

        //绘制单个队员详情卡与操作按钮。
        private static void DrawTeamMemberCard(Rect row, IRoadSession session, Pawn pawn, int index, int total,
            ref int pendingFrom, ref int pendingTo)
        {
            float revivePulse = RoadVisuals.GetPawnRevivePulse(pawn);
            Color? accent = revivePulse > 0.01f
                ? Color.Lerp(NingshaPalette.Sand, NingshaPalette.Jade, revivePulse)
                : (index == 0 ? NingshaPalette.Sand : (Color?)null);
            RoadUiStyle.DrawCard(row, index == 0 || revivePulse > 0.01f, accent);

            Rect portraitRect = new Rect(row.x + 8f, row.y + 10f, 54f, 54f);
            RoadUiStyle.DrawPawnPortrait(portraitRect, pawn);

            float rightAreaW = row.width < 520f ? 156f : 186f;
            Rect rightArea = new Rect(row.xMax - rightAreaW - 8f, row.y + 8f, rightAreaW, row.height - 16f);
            Rect infoArea = new Rect(portraitRect.xMax + 10f, row.y + 7f,
                Mathf.Max(80f, rightArea.x - portraitRect.xMax - 18f), row.height - 14f);

            float slotW = index == 0 ? 64f : 44f;
            Rect slotRect = new Rect(infoArea.x, infoArea.y, slotW, 20f);
            RoadUiStyle.DrawBadge(slotRect, index == 0 ? RoadText.Get("Ningsha_Road_InspectViews_03") : RoadText.Get("Ningsha_Road_InspectViews_04") + (index + 1) + RoadText.Get("Ningsha_Road_InspectViews_05"),
                NingshaPalette.Stone, index == 0 ? NingshaPalette.Sand : NingshaPalette.Brass,
                index == 0 ? NingshaPalette.Sand : NingshaPalette.Ink, GameFont.Tiny,
                index == 0 ? RoadText.Get("Ningsha_Road_InspectViews_06") : null);

            string titleSuffix = pawn.story != null && !pawn.story.TitleShortCap.NullOrEmpty()
                ? " · " + pawn.story.TitleShortCap
                : string.Empty;
            Rect nameRect = new Rect(slotRect.xMax + 6f, infoArea.y,
                Mathf.Max(40f, infoArea.xMax - slotRect.xMax - 6f), 20f);
            RoadUiStyle.DrawLabel(nameRect, pawn.LabelShortCap + titleSuffix, NingshaPalette.Ink, GameFont.Small);

            float hp = pawn.Dead ? 0f : (pawn.health?.summaryHealth?.SummaryHealthPercent ?? 1f);
            Color hpColor = hp > 0.65f ? NingshaPalette.Jade : (hp > 0.3f ? NingshaPalette.Warning : NingshaPalette.Danger);
            string stateLabel = pawn.Dead ? RoadText.Get("Ningsha_HUD_BattleHudHealth_01") : (pawn.Downed ? RoadText.Get("Ningsha_HUD_BattleHudHealth_02") : (pawn.Drafted ? RoadText.Get("Ningsha_Road_InspectViews_07") : RoadText.Get("Ningsha_Road_InspectViews_08")));
            Rect barRect = new Rect(infoArea.x, infoArea.y + 24f, Mathf.Min(infoArea.width, 190f), 16f);
            RoadUiStyle.DrawBar(barRect, hp, hpColor, (RoadText.Get("Ningsha_Road_InspectViews_09") + " ") + stateLabel + " " + Mathf.RoundToInt(hp * 100f) + "%", GameFont.Tiny);

            string weapon = pawn.equipment?.Primary?.LabelCap ?? RoadText.Get("Ningsha_Road_InspectViews_10");
            string moodPart = pawn.needs?.mood != null
                ? (" " + RoadText.Get("Ningsha_Road_InspectViews_11") + " ") + Mathf.RoundToInt(pawn.needs.mood.CurLevelPercentage * 100f) + "%"
                : string.Empty;
            Rect detailRect = new Rect(infoArea.x, infoArea.y + 43f, infoArea.width, 18f);
            RoadUiStyle.DrawLabel(detailRect, RoadText.Get("Ningsha_Road_InspectViews_12") + weapon + moodPart, NingshaPalette.Muted, GameFont.Tiny);

            float topBtnH = 26f;
            float botBtnH = 24f;
            float gap = 5f;
            bool canLocate = session.Phase == RoadPhase.Battle && pawn.Spawned;
            if (canLocate)
            {
                float halfW = (rightArea.width - gap) * 0.5f;
                if (RoadUiStyle.DrawButton(new Rect(rightArea.x, rightArea.y, halfW, topBtnH),
                    RoadText.Get("Ningsha_Road_InspectViews_13"), tooltip: RoadText.Get("Ningsha_Road_InspectViews_14"), font: GameFont.Tiny))
                {
                    RoadPresentation.OpenPawnInfo(pawn);
                }
                if (RoadUiStyle.DrawButton(new Rect(rightArea.x + halfW + gap, rightArea.y, halfW, topBtnH),
                    RoadText.Get("Ningsha_Road_InspectViews_15"), accent: NingshaPalette.Jade, tooltip: RoadText.Get("Ningsha_Road_InspectViews_16"), font: GameFont.Tiny))
                {
                    RoadPresentation.FocusBattlePawn(session, pawn);
                }
            }
            else if (RoadUiStyle.DrawButton(new Rect(rightArea.x, rightArea.y, rightArea.width, topBtnH),
                RoadText.Get("Ningsha_Road_InspectViews_13"), tooltip: RoadText.Get("Ningsha_Road_InspectViews_14"), font: GameFont.Tiny))
            {
                RoadPresentation.OpenPawnInfo(pawn);
            }

            Rect orderRow = new Rect(rightArea.x, rightArea.y + topBtnH + 6f, rightArea.width, botBtnH);
            if (index == 0 || session.Phase != RoadPhase.Route)
            {
                RoadUiStyle.DrawBadge(orderRow, index == 0 ? RoadText.Get("Ningsha_Road_InspectViews_17") : RoadText.Get("Ningsha_Road_InspectViews_18"), NingshaPalette.Recess,
                    RoadUiStyle.WithAlpha(NingshaPalette.Brass, 0.55f), NingshaPalette.Muted, GameFont.Tiny);
            }
            else
            {
                float halfW = (orderRow.width - gap) * 0.5f;
                bool canUp = index > 1;
                bool canDown = index < total - 1;
                if (RoadUiStyle.DrawButton(new Rect(orderRow.x, orderRow.y, halfW, orderRow.height),
                    RoadText.Get("Ningsha_Road_InspectViews_19"), canUp, tooltip: canUp ? RoadText.Get("Ningsha_Road_InspectViews_20") : RoadText.Get("Ningsha_Road_InspectViews_21"), font: GameFont.Tiny))
                {
                    pendingFrom = index;
                    pendingTo = index - 1;
                }
                if (RoadUiStyle.DrawButton(new Rect(orderRow.x + halfW + gap, orderRow.y, halfW, orderRow.height),
                    RoadText.Get("Ningsha_Road_InspectViews_22"), canDown, tooltip: canDown ? RoadText.Get("Ningsha_Road_InspectViews_23") : RoadText.Get("Ningsha_Road_InspectViews_24"), font: GameFont.Tiny))
                {
                    pendingFrom = index;
                    pendingTo = index + 1;
                }
            }
        }

        //绘制背包、技能书与遗物共用的自适应换行滚动卡片列表。
        public static void DrawCardListTab(IReadOnlyList<RoadCard> cards, Rect rect, ref Vector2 scroll,
            string headerSummary, string emptyText, string fallbackIcon, string countSuffix, bool showCost)
        {
            RoadUiStyle.DrawLabel(new Rect(rect.x + 2f, rect.y, rect.width - 4f, 22f),
                headerSummary, NingshaPalette.Sand, GameFont.Small);
            Rect listRect = new Rect(rect.x, rect.y + 26f, rect.width, Mathf.Max(40f, rect.height - 26f));

            if (cards == null || cards.Count == 0)
            {
                DrawEmptyCard(listRect, emptyText);
                return;
            }

            float gap = 8f;
            float innerWidth = listRect.width - 18f;
            float[] heights = new float[cards.Count];
            float totalH = 0f;
            for (int i = 0; i < cards.Count; i++)
            {
                heights[i] = MeasureCardHeight(cards[i], innerWidth);
                totalH += heights[i] + (i > 0 ? gap : 0f);
            }

            bool needScroll = totalH > listRect.height;
            float finalWidth = listRect.width - (needScroll ? 18f : 0f);
            if (!needScroll)
            {
                totalH = 0f;
                for (int i = 0; i < cards.Count; i++)
                {
                    heights[i] = MeasureCardHeight(cards[i], finalWidth);
                    totalH += heights[i] + (i > 0 ? gap : 0f);
                }
            }

            Rect viewRect = new Rect(0f, 0f, finalWidth, Mathf.Max(totalH, listRect.height));
            Widgets.BeginScrollView(listRect, ref scroll, viewRect, needScroll);
            float y = 0f;
            for (int i = 0; i < cards.Count; i++)
            {
                RoadCard card = cards[i];
                float h = heights[i];
                if (card != null)
                {
                    DrawItemCard(new Rect(0f, y, viewRect.width, h), card, fallbackIcon, countSuffix, showCost);
                }
                y += h + gap;
            }
            Widgets.EndScrollView();
        }

        //计算单张卡片在中文换行后的实际高度。
        private static float MeasureCardHeight(RoadCard card, float width)
        {
            if (card == null)
            {
                return 62f;
            }
            float textW = Mathf.Max(80f, width - 74f);
            float descH = RoadUiStyle.CalcHeight(card.Description, textW, GameFont.Small);
            float reasonH = !card.Enabled && !card.Reason.NullOrEmpty()
                ? RoadUiStyle.CalcHeight(RoadText.Get("Ningsha_Road_InspectViews_25") + card.Reason, textW, GameFont.Tiny) + 4f
                : 0f;
            return Mathf.Max(66f, 34f + descH + reasonH + 10f);
        }

        //绘制单张物品、技能书或遗物详情卡。
        private static void DrawItemCard(Rect cardRect, RoadCard card, string fallbackIcon, string countSuffix, bool showCost)
        {
            Color? accent = card.Enabled ? (Color?)null : NingshaPalette.Muted;
            RoadUiStyle.DrawCard(cardRect, false, accent);

            Rect iconFrame = new Rect(cardRect.x + 8f, cardRect.y + 9f, 48f, 48f);
            RoadUiStyle.DrawBox(iconFrame, NingshaPalette.Stone, RoadUiStyle.WithAlpha(NingshaPalette.Brass, 0.72f), 1f);
            RoadUiStyle.DrawIcon(iconFrame.ContractedBy(4f), RoadVisuals.GetIcon(card.Icon, fallbackIcon),
                card.Enabled ? NingshaPalette.Ink : NingshaPalette.Muted);

            float x = iconFrame.xMax + 10f;
            float rightX = cardRect.xMax - 8f;
            if (card.Count > 0)
            {
                string countText = card.Count + countSuffix;
                float badgeW = Mathf.Clamp(RoadUiStyle.CalcWidth(countText, GameFont.Tiny) + 14f, 44f, 88f);
                RoadUiStyle.DrawBadge(new Rect(rightX - badgeW, cardRect.y + 8f, badgeW, 20f),
                    countText, NingshaPalette.Stone, NingshaPalette.Sand, NingshaPalette.Sand, GameFont.Tiny);
                rightX -= badgeW + 6f;
            }
            if (showCost && card.Cost > 0)
            {
                string costText = (RoadText.Get("Ningsha_Road_InspectViews_26") + " ") + card.Cost;
                float costW = Mathf.Clamp(RoadUiStyle.CalcWidth(costText, GameFont.Tiny) + 14f, 46f, 84f);
                RoadUiStyle.DrawBadge(new Rect(rightX - costW, cardRect.y + 8f, costW, 20f),
                    costText, NingshaPalette.Stone, NingshaPalette.Brass, NingshaPalette.Ink, GameFont.Tiny);
                rightX -= costW + 6f;
            }

            Rect titleRect = new Rect(x, cardRect.y + 7f, Mathf.Max(40f, rightX - x), 22f);
            RoadUiStyle.DrawLabel(titleRect, card.Title, card.Enabled ? NingshaPalette.Sand : NingshaPalette.Muted, GameFont.Small);

            float textW = Mathf.Max(80f, cardRect.xMax - x - 8f);
            float descH = RoadUiStyle.CalcHeight(card.Description, textW, GameFont.Small);
            Rect descRect = new Rect(x, titleRect.yMax + 2f, textW, descH);
            RoadUiStyle.DrawLabel(descRect, card.Description, NingshaPalette.Ink, GameFont.Small, TextAnchor.UpperLeft, true);

            if (!card.Enabled && !card.Reason.NullOrEmpty())
            {
                Rect reasonRect = new Rect(x, descRect.yMax + 3f, textW, Mathf.Max(18f, cardRect.yMax - descRect.yMax - 6f));
                RoadUiStyle.DrawLabel(reasonRect, RoadText.Get("Ningsha_Road_InspectViews_27") + card.Reason, NingshaPalette.Warning,
                    GameFont.Tiny, TextAnchor.UpperLeft, true);
            }
        }

        //绘制全局策略、探索进度与资源总览页签。
        public static void DrawStrategyTab(IRoadSession session, Rect rect, ref Vector2 scroll)
        {
            var inventory = session.InventorySummary;
            int visited = 0;
            int totalNodes = session.Nodes != null ? session.Nodes.Count : 0;
            if (session.Nodes != null)
            {
                for (int i = 0; i < session.Nodes.Count; i++)
                {
                    if (session.Nodes[i] != null && session.Nodes[i].Visited)
                    {
                        visited++;
                    }
                }
            }

            string strategyText = session.Strategy.NullOrEmpty() ? RoadText.Get("Ningsha_Road_InspectViews_28") : session.Strategy;
            string layerText = session.LayerName.NullOrEmpty() ? RoadText.Get("Ningsha_Road_InspectViews_04") + session.Layer + RoadText.Get("Ningsha_Road_InspectViews_29") : RoadText.Get("Ningsha_Road_InspectViews_04") + session.Layer + (RoadText.Get("Ningsha_Road_InspectViews_30") + " ") + session.LayerName;
            string diffText = session.Difficulty.NullOrEmpty() ? RoadText.Get("Ningsha_Road_InspectViews_31") : session.Difficulty;
            string diverText = session.Diver != null ? session.Diver.LabelShortCap : RoadText.Get("Ningsha_Road_InspectViews_32");
            string relicNames = JoinCardTitles(session.Relics, RoadText.Get("Ningsha_Road_InspectViews_33"));
            string skillNames = JoinCardTitles(session.Skills, RoadText.Get("Ningsha_Road_InspectViews_34"));

            string diffHint = session.DifficultyHint;
            float contentW = rect.width - 18f;
            float strategyH = session.StrategyDescription.NullOrEmpty() ? 0f :
                RoadUiStyle.CalcHeight(session.StrategyDescription, contentW - 24f, GameFont.Small) + 6f;
            float diffHintH = string.IsNullOrWhiteSpace(diffHint) ? 0f :
                RoadUiStyle.CalcHeight(diffHint, contentW - 24f, GameFont.Tiny) + 4f;
            float resCardH = 114f + (diffHintH > 0f ? diffHintH + 8f : 0f);
            float relicH = RoadUiStyle.CalcHeight(relicNames, contentW - 24f, GameFont.Small);
            float skillH = RoadUiStyle.CalcHeight(skillNames, contentW - 24f, GameFont.Small);
            float totalH = 108f + strategyH + 10f + resCardH + 10f + (54f + relicH + skillH) + 20f;
            bool needScroll = totalH > rect.height;
            Rect viewRect = new Rect(0f, 0f, rect.width - (needScroll ? 18f : 0f), Mathf.Max(totalH, rect.height));

            Widgets.BeginScrollView(rect, ref scroll, viewRect, needScroll);
            float y = 0f;

            Rect overviewCard = new Rect(0f, y, viewRect.width, 108f + strategyH);
            RoadUiStyle.DrawCard(overviewCard, true, NingshaPalette.Jade);
            RoadUiStyle.DrawIcon(new Rect(overviewCard.x + 12f, overviewCard.y + 14f, 44f, 44f),
                RoadVisuals.GetIcon("UI/Rogue/Strategy"), NingshaPalette.Sand);
            float ox = overviewCard.x + 68f;
            float ow = overviewCard.width - 80f;
            RoadUiStyle.DrawLabel(new Rect(ox, overviewCard.y + 10f, ow, 24f),
                RoadText.Get("Ningsha_Road_InspectViews_35") + strategyText, NingshaPalette.Sand, GameFont.Medium);
            Rect diffRow = new Rect(ox, overviewCard.y + 38f, ow, 20f);
            RoadUiStyle.DrawLabel(diffRow,
                RoadText.Get("Ningsha_Road_InspectViews_36") + layerText + ("   " + RoadText.Get("Ningsha_Road_InspectViews_37")) + diffText, NingshaPalette.Ink, GameFont.Small);
            if (!string.IsNullOrWhiteSpace(diffHint)) TooltipHandler.TipRegion(diffRow, diffHint);
            string progressLine = RoadText.Get("Ningsha_Road_InspectViews_38") + diverText + ("   " + RoadText.Get("Ningsha_Road_InspectViews_39")) + session.Team.Count
                + "/" + session.TeamLimit;
            if (totalNodes > 0)
            {
                progressLine += ("   " + RoadText.Get("Ningsha_Road_InspectViews_40")) + visited + "/" + totalNodes;
            }
            if (session.Dice >= 0)
            {
                progressLine += ("   " + RoadText.Get("Ningsha_Road_InspectViews_41")) + session.Dice;
            }
            RoadUiStyle.DrawLabel(new Rect(ox, overviewCard.y + 62f, ow, 20f), progressLine, NingshaPalette.Muted, GameFont.Small);
            if (!session.Outcome.NullOrEmpty())
            {
                RoadUiStyle.DrawLabel(new Rect(ox, overviewCard.y + 84f, ow, 18f),
                    RoadText.Get("Ningsha_Road_InspectViews_42") + session.Outcome, NingshaPalette.Jade, GameFont.Tiny);
            }
            if (strategyH > 0f)
            {
                RoadUiStyle.DrawLabel(new Rect(overviewCard.x + 12f, overviewCard.y + 102f,
                    overviewCard.width - 24f, strategyH), session.StrategyDescription,
                    NingshaPalette.Ink, GameFont.Small, TextAnchor.UpperLeft, true);
            }
            y = overviewCard.yMax + 10f;

            Rect resCard = new Rect(0f, y, viewRect.width, resCardH);
            RoadUiStyle.DrawCard(resCard);
            RoadUiStyle.DrawLabel(new Rect(resCard.x + 12f, resCard.y + 8f, resCard.width - 24f, 22f),
                RoadText.Get("Ningsha_Road_InspectViews_43"), NingshaPalette.Sand, GameFont.Small);
            float gridW = (resCard.width - 34f) * 0.5f;
            float gx1 = resCard.x + 12f;
            float gx2 = gx1 + gridW + 10f;
            RoadUiStyle.DrawLabel(new Rect(gx1, resCard.y + 34f, gridW, 20f),
                RoadText.Get("Ningsha_Road_InspectViews_44") + inventory.Soul + " / " + session.MaxSoul, NingshaPalette.Jade, GameFont.Small);
            RoadUiStyle.DrawLabel(new Rect(gx2, resCard.y + 34f, gridW, 20f),
                RoadText.Get("Ningsha_HUD_BattleHudCommand_22") + inventory.Ash, NingshaPalette.Warning, GameFont.Small);
            RoadUiStyle.DrawLabel(new Rect(gx1, resCard.y + 58f, gridW, 20f),
                RoadText.Get("Ningsha_HUD_BattleHudCommand_25") + inventory.Reason, NingshaPalette.Sand, GameFont.Small);
            Rect echoRow = new Rect(gx2, resCard.y + 58f, gridW, 20f);
            RoadUiStyle.DrawLabel(echoRow,
                RoadText.Get("Ningsha_HUD_BattleHudCommand_26") + inventory.Echo, NingshaPalette.Erosion, GameFont.Small);
            if (!string.IsNullOrWhiteSpace(diffHint)) TooltipHandler.TipRegion(echoRow, diffHint);
            RoadUiStyle.DrawLabel(new Rect(gx1, resCard.y + 82f, gridW, 20f),
                RoadText.Get("Ningsha_Road_InspectViews_45") + session.Budget, NingshaPalette.Ink, GameFont.Small);
            RoadUiStyle.DrawLabel(new Rect(gx2, resCard.y + 82f, gridW, 20f),
                RoadText.Get("Ningsha_Road_InspectViews_46") + inventory.Stacks + (" " + RoadText.Get("Ningsha_Road_InspectViews_47")) + inventory.Items + (" " + RoadText.Get("Ningsha_HUD_BattleHudControls_07")), NingshaPalette.Muted, GameFont.Small);
            if (diffHintH > 0f)
            {
                RoadUiStyle.DrawLabel(new Rect(resCard.x + 12f, resCard.y + 108f, resCard.width - 24f, diffHintH),
                    diffHint, NingshaPalette.Muted, GameFont.Tiny, TextAnchor.UpperLeft, true);
            }
            y = resCard.yMax + 10f;

            Rect buildCard = new Rect(0f, y, viewRect.width, 54f + relicH + skillH);
            RoadUiStyle.DrawCard(buildCard);
            float bx = buildCard.x + 12f;
            float bw = buildCard.width - 24f;
            RoadUiStyle.DrawLabel(new Rect(bx, buildCard.y + 8f, bw, 20f),
                RoadText.Get("Ningsha_Road_InspectViews_48") + session.RelicCount + (" " + RoadText.Get("Ningsha_HUD_BattleHudControls_07")), NingshaPalette.Sand, GameFont.Small);
            RoadUiStyle.DrawLabel(new Rect(bx, buildCard.y + 28f, bw, relicH),
                relicNames, NingshaPalette.Ink, GameFont.Small, TextAnchor.UpperLeft, true);
            float skillTop = buildCard.y + 34f + relicH;
            RoadUiStyle.DrawLabel(new Rect(bx, skillTop, bw, 20f),
                RoadText.Get("Ningsha_Road_InspectViews_49") + inventory.SkillKinds + (" " + RoadText.Get("Ningsha_Road_InspectViews_50") + " ") + inventory.SkillCopies + (" " + RoadText.Get("Ningsha_Road_InspectViews_51")), NingshaPalette.Sand, GameFont.Small);
            RoadUiStyle.DrawLabel(new Rect(bx, skillTop + 20f, bw, skillH),
                skillNames, NingshaPalette.Ink, GameFont.Small, TextAnchor.UpperLeft, true);

            Widgets.EndScrollView();
        }

        //汇总卡片名称为顿号分隔的一段可读文案。
        private static string JoinCardTitles(IReadOnlyList<RoadCard> cards, string emptyFallback)
        {
            if (cards == null || cards.Count == 0)
            {
                return emptyFallback;
            }
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < cards.Count; i++)
            {
                RoadCard card = cards[i];
                if (card == null)
                {
                    continue;
                }
                if (sb.Length > 0)
                {
                    sb.Append("、");
                }
                sb.Append(card.Title);
                if (card.Count > 1)
                {
                    sb.Append(" ×");
                    sb.Append(card.Count);
                }
            }
            return sb.Length > 0 ? sb.ToString() : emptyFallback;
        }

        //绘制统一的空列表占位提示卡片。
        private static void DrawEmptyCard(Rect rect, string message)
        {
            Rect box = new Rect(rect.x, rect.y, rect.width, Mathf.Min(92f, rect.height));
            RoadUiStyle.DrawCard(box);
            RoadUiStyle.DrawLabel(box.ContractedBy(12f), message, NingshaPalette.Muted,
                GameFont.Small, TextAnchor.MiddleCenter, true);
        }
    }
}
