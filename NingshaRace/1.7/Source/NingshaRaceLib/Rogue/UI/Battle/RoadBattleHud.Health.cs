using System.Collections.Generic;
using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Foundation;

namespace NingshaRaceLib.Rogue
{
    //汇总队员的伤势、失血、疼痛与复苏状态。
    internal static partial class RoadBattleHud
    {
        //统计小队存活数量与是否存在危急伤势提醒。
        private static void SummarizeSquadHealth(IReadOnlyList<Pawn> team, out int aliveCount, out bool hasAlert)
        {
            aliveCount = 0;
            hasAlert = false;
            for (int i = 0; i < team.Count; i++)
            {
                Pawn pawn = team[i];
                if (pawn == null)
                {
                    continue;
                }
                if (pawn.Dead)
                {
                    hasAlert = true;
                    continue;
                }
                aliveCount++;
                float hp = pawn.health?.summaryHealth?.SummaryHealthPercent ?? 1f;
                float bleed = pawn.health?.hediffSet != null ? pawn.health.hediffSet.BleedRateTotal : 0f;
                if (pawn.Downed || bleed >= 0.05f || hp < 0.45f)
                {
                    hasAlert = true;
                }
            }
        }

        //解析队员的战斗行动状态文本与强调色。
        private static void ResolvePawnStatus(Pawn pawn, out string statusText, out Color statusColor)
        {
            if (pawn.Dead)
            {
                statusText = RoadText.Get("Ningsha_HUD_BattleHudHealth_01");
                statusColor = NingshaPalette.Danger;
            }
            else if (pawn.Downed)
            {
                statusText = RoadText.Get("Ningsha_HUD_BattleHudHealth_02");
                statusColor = NingshaPalette.Warning;
            }
            else if (pawn.Drafted)
            {
                statusText = RoadText.Get("Ningsha_HUD_BattleHudHealth_03");
                statusColor = NingshaPalette.Jade;
            }
            else
            {
                statusText = RoadText.Get("Ningsha_HUD_BattleHudHealth_04");
                statusColor = NingshaPalette.Muted;
            }
        }

        //根据失血、疼痛与总健康度生成队员伤势简标。
        private static void ResolvePawnInjury(Pawn pawn, float hp, float bleedRate, float pain,
            out string injuryText, out Color injuryColor)
        {
            if (pawn.Dead)
            {
                injuryText = string.Empty;
                injuryColor = NingshaPalette.Danger;
                return;
            }
            if (bleedRate >= 0.4f)
            {
                injuryText = RoadText.Get("Ningsha_HUD_BattleHudHealth_05");
                injuryColor = NingshaPalette.Danger;
            }
            else if (bleedRate >= 0.05f)
            {
                injuryText = RoadText.Get("Ningsha_HUD_BattleHudHealth_06");
                injuryColor = NingshaPalette.Danger;
            }
            else if (pain >= 0.55f)
            {
                injuryText = RoadText.Get("Ningsha_HUD_BattleHudHealth_07");
                injuryColor = NingshaPalette.Warning;
            }
            else if (hp < 0.55f)
            {
                injuryText = RoadText.Get("Ningsha_HUD_BattleHudHealth_08");
                injuryColor = NingshaPalette.Warning;
            }
            else if (hp < 0.92f)
            {
                injuryText = RoadText.Get("Ningsha_HUD_BattleHudHealth_09");
                injuryColor = NingshaPalette.Sand;
            }
            else
            {
                injuryText = string.Empty;
                injuryColor = NingshaPalette.Jade;
            }
        }

        //按复苏脉冲、选中态与伤势危急程度决定队员卡片高亮色。
        private static Color? ResolvePawnCardAccent(Pawn pawn, bool selected, float revivePulse, float hp, float bleedRate)
        {
            if (revivePulse > 0.01f)
            {
                return Color.Lerp(NingshaPalette.Brass, NingshaPalette.Jade, revivePulse);
            }
            if (selected)
            {
                return NingshaPalette.Sand;
            }
            if (pawn.Dead || bleedRate >= 0.4f)
            {
                return NingshaPalette.Danger;
            }
            if (pawn.Downed || bleedRate >= 0.05f || hp < 0.55f)
            {
                return NingshaPalette.Warning;
            }
            return null;
        }

        //组装队员悬停提示，展示生命、伤势、失血、疼痛与聚焦操作说明。
        private static string BuildPawnTooltip(Pawn pawn, string statusText, string injuryText,
            float hp, float bleedRate, float pain, bool selected)
        {
            string tip = pawn.LabelShortCap + "（" + statusText + "）";
            if (!pawn.Dead)
            {
                tip += RoadText.Get("Ningsha_HUD_BattleHudHealth_10") + Mathf.RoundToInt(hp * 100f) + "%";
                if (!injuryText.NullOrEmpty())
                {
                    tip += " · " + injuryText;
                }
                if (bleedRate >= 0.05f)
                {
                    tip += RoadText.Get("Ningsha_HUD_BattleHudHealth_11") + Mathf.RoundToInt(bleedRate * 100f) + RoadText.Get("Ningsha_HUD_BattleHudHealth_12");
                }
                if (pain >= 0.1f)
                {
                    tip += RoadText.Get("Ningsha_HUD_BattleHudHealth_13") + Mathf.RoundToInt(pain * 100f) + "%";
                }
            }
            tip += pawn.Spawned
                ? (selected ? RoadText.Get("Ningsha_HUD_BattleHudHealth_14") : RoadText.Get("Ningsha_HUD_BattleHudHealth_15"))
                : RoadText.Get("Ningsha_HUD_BattleHudHealth_16");
            return tip;
        }
    }
}
