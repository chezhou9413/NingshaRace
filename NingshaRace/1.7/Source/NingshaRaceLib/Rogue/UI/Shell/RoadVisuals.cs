using System.Collections.Generic;
using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Foundation;

namespace NingshaRaceLib.Rogue
{
    //管理潜入图标缓存、阶段语义元信息以及余烬、复活与资源变动的轻量动效。
    internal static class RoadVisuals
    {
        private struct ResourcePulse
        {
            public int Delta;
            public float StartTime;
        }


        private const float ResourcePulseDuration = 1.45f;
        private const float PhasePulseDuration = 0.65f;
        private const float RevivePulseDuration = 2.5f;
        private const float ToastDuration = 2.6f;

        private static readonly Dictionary<string, Texture2D> IconCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, ResourcePulse> Pulses = new Dictionary<string, ResourcePulse>();
        private static readonly Dictionary<int, float> ReviveTimes = new Dictionary<int, float>();

        private static IRoadSession trackedSession;
        private static bool initialized;
        private static int lastSoul;
        private static int lastAsh;
        private static int lastReason;
        private static int lastEcho;
        private static int lastBudget;
        private static RoadPhase lastPhase;
        private static float phaseChangeTime = -10f;
        private static string toastText;
        private static Color toastAccent = NingshaPalette.Sand;
        private static float toastTime = -10f;

        //清空本局动画与资源基线状态。
        public static void Reset()
        {
            RoadAtmosphere.Reset();
            trackedSession = null;
            initialized = false;
            Pulses.Clear();
            ReviveTimes.Clear();
            phaseChangeTime = -10f;
            toastText = null;
            toastTime = -10f;
        }

        //按帧追踪资源数值与阶段切换。
        public static void Track(IRoadSession session)
        {
            if (session == null || session.Phase == RoadPhase.Idle)
            {
                Reset();
                return;
            }

            float now = UnityEngine.Time.realtimeSinceStartup;
            if (!initialized || !ReferenceEquals(trackedSession, session) ||
                (session.Phase == RoadPhase.Summary && lastPhase != session.Phase))
            {
                CaptureBaseline(session, now);
                return;
            }

            var inventory = session.InventorySummary;
            int soul = inventory.Soul, ash = inventory.Ash, reason = inventory.Reason, echo = inventory.Echo;
            RecordDelta("soul", soul - lastSoul, now);
            RecordDelta("ash", ash - lastAsh, now);
            RecordDelta("reason", reason - lastReason, now);
            RecordDelta("echo", echo - lastEcho, now);
            RecordDelta("budget", session.Budget - lastBudget, now);

            if (initialized && (lastSoul != soul || lastReason != reason || lastAsh != ash || lastEcho != echo))
            {
                bool crossed = (lastEcho >= 20) != (echo >= 20) || (lastEcho >= 50) != (echo >= 50);
                if (crossed) Notice((RoadText.Get("Ningsha_Road_Visuals_01") + " ") + session.Difficulty);
                RoadAudio.Play(crossed ? RoadCue.Impact : RoadCue.Claim);
            }
            lastSoul = soul;
            lastAsh = ash;
            lastReason = reason;
            lastEcho = echo;
            lastBudget = session.Budget;

            if (session.Phase != lastPhase)
            {
                lastPhase = session.Phase;
                phaseChangeTime = now;
                if (session.Phase is RoadPhase.Dice or RoadPhase.Spring or RoadPhase.Extraction or RoadPhase.Location or RoadPhase.Passage)
                    RoadAudio.Play(RoadCue.Turn);
            }


        }

        //记录当前局面基线，读档重建时不误报变动动画。
        private static void CaptureBaseline(IRoadSession session, float now)
        {
            trackedSession = session;
            initialized = true;
            Pulses.Clear();
            ReviveTimes.Clear();

            var inventory = session.InventorySummary;
            lastSoul = inventory.Soul;
            lastAsh = inventory.Ash;
            lastReason = inventory.Reason;
            lastEcho = inventory.Echo;
            lastBudget = session.Budget;
            lastPhase = session.Phase;
            phaseChangeTime = now;

        }

        //真实消耗可塑之魂并复活后才显示高光。
        internal static void NotifyRevived(Pawn pawn, ThingDef relic = null)
        {
            float now = UnityEngine.Time.realtimeSinceStartup;
            ReviveTimes[pawn.thingIDNumber] = now;
            RoadAudio.Play(RoadCue.Revive);
            PushToast(pawn.LabelShortCap + (relic != null ? (" " + string.Format(RoadText.Get("Ningsha_Road_Visuals_02"), relic.label)) : (" " + RoadText.Get("Ningsha_Road_Visuals_03"))), NingshaPalette.Jade, now);
        }

        //记录单次资源增减动效。
        internal static void Notice(string text) => PushToast(text, NingshaPalette.Jade, Time.realtimeSinceStartup);

        //同一资源的连续变动合并显示。
        private static void RecordDelta(string key, int delta, float now)
        {
            if (delta == 0)
            {
                return;
            }

            int combined = delta;
            if (Pulses.TryGetValue(key, out ResourcePulse prev) && now - prev.StartTime < 0.45f)
            {
                combined += prev.Delta;
            }
            Pulses[key] = new ResourcePulse { Delta = combined, StartTime = now };
        }

        //推送顶部轻量浮动提示。
        private static void PushToast(string text, Color accent, float now)
        {
            toastText = text;
            toastAccent = accent;
            toastTime = now;
        }

        //自定义图标留空或缺失时使用该阶段的通用图标。
        public static Texture2D GetIcon(string path, string fallbackPath = null)
        {
            Texture2D icon = LoadCached(path);
            return icon != null ? icon : LoadCached(fallbackPath);
        }

        //按路径从 RimWorld 资源库缓存单张贴图。
        private static Texture2D LoadCached(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }
            if (IconCache.TryGetValue(path, out Texture2D cached))
            {
                return cached;
            }
            Texture2D loaded = ContentFinder<Texture2D>.Get(path, false);
            IconCache[path] = loaded;
            return loaded;
        }

        //返回当前会话对应的窗口标题，遭遇与通道阶段优先展示场景标题。
        public static string GetPhaseTitle(IRoadSession session)
        {
            if (session == null) return RoadText.Get("Ningsha_Road_Visuals_04");
            if (session.Phase is RoadPhase.Location or RoadPhase.Passage && !session.LocationTitle.NullOrEmpty())
                return (RoadText.Get("Ningsha_Road_Visuals_05") + " ") + session.LocationTitle;
            return GetPhaseTitle(session.Phase);
        }

        //返回阶段对应的窗口标题。
        public static string GetPhaseTitle(RoadPhase phase)
        {
            switch (phase)
            {
                case RoadPhase.Depth: return RoadText.Get("Ningsha_Road_Visuals_06");
                case RoadPhase.Strategy: return RoadText.Get("Ningsha_Road_Visuals_07");
                case RoadPhase.Route: return RoadText.Get("Ningsha_Road_Visuals_08");
                case RoadPhase.Dice: return RoadText.Get("Ningsha_Road_Visuals_09");
                case RoadPhase.Battle: return RoadText.Get("Ningsha_Road_Visuals_10");
                case RoadPhase.Spring: return RoadText.Get("Ningsha_Road_Visuals_11");
                case RoadPhase.Reward: return RoadText.Get("Ningsha_Road_Visuals_12");
                case RoadPhase.Recruit: return RoadText.Get("Ningsha_Road_Visuals_13");
                case RoadPhase.Location: return RoadText.Get("Ningsha_Road_Visuals_14");
                case RoadPhase.Passage: return RoadText.Get("Ningsha_Road_Visuals_15");
                case RoadPhase.Extraction: return RoadText.Get("Ningsha_Road_Visuals_16");
                case RoadPhase.Summary: return RoadText.Get("Ningsha_Road_Visuals_17");
                default: return RoadText.Get("Ningsha_Road_Visuals_04");
            }
        }

        //返回阶段对应的 UI/Rogue 图标路径。
        public static string GetPhaseIconPath(RoadPhase phase)
        {
            switch (phase)
            {
                case RoadPhase.Depth: return "UI/Rogue/Gate";
                case RoadPhase.Strategy: return "UI/Rogue/Strategy";
                case RoadPhase.Route: return "UI/Rogue/Route";
                case RoadPhase.Dice: return "UI/Rogue/Dice";
                case RoadPhase.Battle: return "UI/Rogue/Battle";
                case RoadPhase.Spring: return "UI/Rogue/Spring";
                case RoadPhase.Reward: return "UI/Rogue/Relic";
                case RoadPhase.Recruit: return "UI/Rogue/Gate";
                case RoadPhase.Location: return "UI/Rogue/Route";
                case RoadPhase.Passage: return "UI/Rogue/Gate";
                case RoadPhase.Extraction: return "UI/Rogue/Extraction";
                case RoadPhase.Summary: return "UI/Rogue/Final";
                default: return "UI/Rogue/Route";
            }
        }

        //返回阶段切换后的高光衰减系数。
        public static float GetPhasePulse()
        {
            float age = UnityEngine.Time.realtimeSinceStartup - phaseChangeTime;
            if (age < 0f || age >= PhasePulseDuration)
            {
                return 0f;
            }
            return 1f - age / PhasePulseDuration;
        }

        //返回队员刚复活或复苏时的光晕强度。
        public static float GetPawnRevivePulse(Pawn pawn)
        {
            if (pawn == null || !ReviveTimes.TryGetValue(pawn.thingIDNumber, out float start))
            {
                return 0f;
            }
            float age = UnityEngine.Time.realtimeSinceStartup - start;
            if (age < 0f || age >= RevivePulseDuration)
            {
                return 0f;
            }
            float fade = 1f - age / RevivePulseDuration;
            float wave = 0.65f + 0.35f * Mathf.Sin(age * 9f);
            return fade * wave;
        }

        //复活时按同一事件时间照亮战斗面板的边框。
        internal static float ReviveStrength => Mathf.Clamp01(1f - (UnityEngine.Time.realtimeSinceStartup - toastTime) / RevivePulseDuration);

        //绘制带变动闪光与上浮增减数字的资源芯片。
        public static void DrawResourceChip(Rect rect, string key, string label, string valueText, Color accent,
            string tooltip = null, float? barFill = null)
        {
            float now = UnityEngine.Time.realtimeSinceStartup;
            float pulse = 0f;
            int delta = 0;
            if (Pulses.TryGetValue(key, out ResourcePulse info))
            {
                float age = now - info.StartTime;
                if (age >= 0f && age < ResourcePulseDuration)
                {
                    pulse = 1f - age / ResourcePulseDuration;
                    delta = info.Delta;
                }
            }

            RoadControlSkin.Resource(rect, label, valueText, accent, rect.width < 108f, delta, pulse, tooltip, barFill);
        }

        //在指定宿主区域顶部绘制轻量淡入淡出提示条。
        internal static bool HasActiveToast => !toastText.NullOrEmpty() && UnityEngine.Time.realtimeSinceStartup - toastTime < ToastDuration;

        //在保留的提示行显示最近一次复苏。
        public static void DrawToast(Rect hostRect)
        {
            if (toastText.NullOrEmpty())
            {
                return;
            }

            float age = UnityEngine.Time.realtimeSinceStartup - toastTime;
            if (age < 0f || age >= ToastDuration)
            {
                return;
            }

            float alpha = age < 0.25f ? age / 0.25f : (age > ToastDuration - 0.6f ? (ToastDuration - age) / 0.6f : 1f);
            float width = Mathf.Min(hostRect.width - 24f, RoadUiStyle.CalcWidth(toastText, GameFont.Small) + 32f);
            Rect ribbon = new Rect(hostRect.x + (hostRect.width - width) * 0.5f, hostRect.y + 6f, width, 26f);
            RoadUiStyle.DrawBox(ribbon, RoadUiStyle.WithAlpha(NingshaPalette.Stone, 0.92f * alpha),
                RoadUiStyle.WithAlpha(toastAccent, 0.9f * alpha), 1.5f);
            RoadUiStyle.DrawLabel(ribbon.ContractedBy(8f, 0f), toastText,
                RoadUiStyle.WithAlpha(NingshaPalette.Ink, alpha), GameFont.Small, TextAnchor.MiddleCenter, false);
        }

    }
}
