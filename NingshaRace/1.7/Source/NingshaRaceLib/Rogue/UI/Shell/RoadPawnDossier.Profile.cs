using RimWorld;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue
{
    //绘制档案摘要、队员状态和内层卡片的砂岩边框。
    internal sealed partial class RoadPawnDossier
    {
        //绘制顶栏返回按钮、档案题名与快捷提示。
        private void DrawHeader(Rect inRect, float chromeX, float chromeW, float headerH, bool compact, bool repaint)
        {
            Rect barRect = new Rect(0f, 0f, inRect.width, headerH);
            if (repaint)
            {
                Widgets.DrawBoxSolid(barRect, RoadUiStyle.WithAlpha(DarkRock, 0.90f));
                Widgets.DrawBoxSolid(new Rect(0f, headerH - 1f, inRect.width, 1f), RoadUiStyle.WithAlpha(Copper, 0.55f));
            }

            float btnW = compact ? 76f : 94f;
            float btnH = compact ? 28f : 32f;
            Rect backRect = new Rect(chromeX, (headerH - btnH) * 0.5f, btnW, btnH);
            GUI.color = Color.white;
            if (RoadControlSkin.Button(backRect, null, RoadText.Get("Ningsha_Road_DecisionWindow_03"), true, false))
            {
                Close(false);
            }

            float rightHintW = chromeW >= 460f ? 96f : 0f;
            float titleX = backRect.xMax + 12f;
            float titleW = chromeX + chromeW - titleX - rightHintW;
            if (titleW > 60f)
            {
                string titleText = (RoadText.Get("Ningsha_Road_PawnDossierProfile_01") + " ") + TabLabel(activeTab);
                RoadUiStyle.DrawLabel(new Rect(titleX, 0f, titleW, headerH), titleText, Copper, compact ? GameFont.Small : GameFont.Medium, TextAnchor.MiddleLeft, false);
            }
            if (rightHintW > 0f)
            {
                RoadUiStyle.DrawLabel(new Rect(chromeX + chromeW - rightHintW, 0f, rightHintW, headerH),
                    RoadText.Get("Ningsha_Road_PawnDossierProfile_02"), RoadUiStyle.WithAlpha(Bone, 0.65f), GameFont.Small, TextAnchor.MiddleRight, false);
            }
        }

        //绘制成员头像、姓名、种族年龄派系与状态摘要条。
        private void DrawBanner(Rect bannerRect, bool compact, bool repaint)
        {
            GUI.color = Color.white;
            RoadControlSkin.Card(bannerRect, false, Copper);

            float pad = compact ? 5f : 10f;
            float iconSize = Mathf.Max(24f, bannerRect.height - pad * 2f);
            Rect iconBox = new Rect(bannerRect.x + pad, bannerRect.y + pad, iconSize, iconSize);
            if (repaint)
            {
                RoadUiStyle.DrawBox(iconBox, RoadUiStyle.WithAlpha(Slate, 0.92f), RoadUiStyle.WithAlpha(Copper, 0.55f));
            }
            GUI.color = Color.white;
            RoadUiStyle.DrawPawnPortrait(iconBox.ContractedBy(2f), targetPawn);

            float statusW = bannerRect.width >= 420f ? (compact ? 104f : 136f) : 0f;
            float textX = iconBox.xMax + (compact ? 8f : 12f);
            float textW = Mathf.Max(60f, bannerRect.xMax - pad - statusW - textX);
            string displayName = targetPawn.Name != null ? targetPawn.Name.ToStringFull : targetPawn.LabelCap.ToString();
            string pawnTitle = targetPawn.story != null && !targetPawn.story.TitleCap.NullOrEmpty() ? targetPawn.story.TitleCap : null;
            string headline = pawnTitle != null ? displayName + " · " + pawnTitle : displayName;
            string meta = RoadGame.Active?.RecruitLabel(targetPawn) ?? BuildPawnMeta(targetPawn);

            if (compact)
            {
                float innerH = bannerRect.height - pad * 2f;
                if (innerH < 32f)
                {
                    RoadUiStyle.DrawLabel(new Rect(textX, bannerRect.y + pad, textW, innerH), headline, Bone, GameFont.Small, TextAnchor.MiddleLeft, false);
                }
                else
                {
                    float topH = Mathf.Floor(innerH * 0.54f);
                    RoadUiStyle.DrawLabel(new Rect(textX, bannerRect.y + pad - 1f, textW, topH), headline, Bone, GameFont.Small, TextAnchor.MiddleLeft, false);
                    RoadUiStyle.DrawLabel(new Rect(textX, bannerRect.y + pad + topH - 1f, textW, innerH - topH + 2f),
                        meta, RoadUiStyle.WithAlpha(Bone, 0.74f), GameFont.Tiny, TextAnchor.MiddleLeft, false);
                }
            }
            else
            {
                float nameH = 26f;
                RoadUiStyle.DrawLabel(new Rect(textX, bannerRect.y + pad, textW, nameH), headline, Bone, GameFont.Medium, TextAnchor.MiddleLeft, false);
                RoadUiStyle.DrawLabel(new Rect(textX, bannerRect.y + pad + nameH, textW, bannerRect.height - pad * 2f - nameH),
                    meta, RoadUiStyle.WithAlpha(Bone, 0.78f), GameFont.Small, TextAnchor.MiddleLeft, false);
            }

            if (statusW > 0f)
            {
                DrawPawnStatus(new Rect(bannerRect.xMax - pad - statusW, bannerRect.y + pad, statusW, bannerRect.height - pad * 2f), compact, repaint);
            }
        }

        //绘制成员健康百分比与存活状态标签。
        private void DrawPawnStatus(Rect statusRect, bool compact, bool repaint)
        {
            float healthPct = targetPawn.health != null && targetPawn.health.summaryHealth != null
                ? Mathf.Clamp01(targetPawn.health.summaryHealth.SummaryHealthPercent)
                : 1f;
            string stateLabel;
            Color stateColor;
            if (targetPawn.Dead)
            {
                stateLabel = RoadText.Get("Ningsha_Road_PawnDossierProfile_03");
                stateColor = Erosion;
            }
            else if (targetPawn.Downed)
            {
                stateLabel = RoadText.Get("Ningsha_Road_PawnDossierProfile_04");
                stateColor = Danger;
            }
            else if (healthPct < 0.55f)
            {
                stateLabel = (RoadText.Get("Ningsha_HUD_BattleHudHealth_08") + " ") + Mathf.RoundToInt(healthPct * 100f) + "%";
                stateColor = Danger;
            }
            else if (healthPct < 0.9f)
            {
                stateLabel = (RoadText.Get("Ningsha_HUD_BattleHudHealth_09") + " ") + Mathf.RoundToInt(healthPct * 100f) + "%";
                stateColor = Copper;
            }
            else
            {
                stateLabel = (RoadText.Get("Ningsha_Road_PawnDossierProfile_05") + " ") + Mathf.RoundToInt(healthPct * 100f) + "%";
                stateColor = Turquoise;
            }

            if (repaint)
            {
                RoadUiStyle.DrawBox(statusRect, RoadUiStyle.WithAlpha(stateColor, 0.14f), RoadUiStyle.WithAlpha(stateColor, 0.55f));
            }
            RoadUiStyle.DrawLabel(statusRect.ContractedBy(4f), stateLabel, stateColor, compact ? GameFont.Tiny : GameFont.Small, TextAnchor.MiddleCenter, false);
        }

        //绘制原版内层信息卡的高对比暗色底板与边框。
        private void DrawCardFrame(Rect panelRect, bool repaint)
        {
            GUI.color = Color.white;
            RoadControlSkin.Card(panelRect, false, Copper);
            if (repaint)
            {
                Rect inner = panelRect.ContractedBy(1f);
                Widgets.DrawBoxSolid(inner, RoadUiStyle.WithAlpha(DarkRock, 0.90f));
                Widgets.DrawBoxSolid(new Rect(inner.x, inner.y, inner.width, 2f), RoadUiStyle.WithAlpha(Turquoise, 0.45f));
            }
        }

        //拼装成员的种族、性别、年龄与派系摘要文本。
        private string BuildPawnMeta(Pawn pawn)
        {
            metaBuilder.Clear();
            if (pawn.def != null && !pawn.def.label.NullOrEmpty())
            {
                AppendMeta(pawn.def.LabelCap.ToString());
            }
            if (pawn.gender == Gender.Male)
            {
                AppendMeta(RoadText.Get("Ningsha_Road_PawnDossierProfile_06"));
            }
            else if (pawn.gender == Gender.Female)
            {
                AppendMeta(RoadText.Get("Ningsha_Road_PawnDossierProfile_07"));
            }
            if (pawn.ageTracker != null)
            {
                AppendMeta(pawn.ageTracker.AgeBiologicalYears + RoadText.Get("Ningsha_Road_PawnDossierProfile_08"));
            }
            if (pawn.Faction != null && !pawn.Faction.Name.NullOrEmpty())
            {
                AppendMeta(pawn.Faction.Name);
            }
            return metaBuilder.ToString();
        }

        //向成员摘要缓存追加分段信息。
        private void AppendMeta(string segment)
        {
            if (string.IsNullOrEmpty(segment))
            {
                return;
            }
            if (metaBuilder.Length > 0)
            {
                metaBuilder.Append(" · ");
            }
            metaBuilder.Append(segment);
        }
    }
}
