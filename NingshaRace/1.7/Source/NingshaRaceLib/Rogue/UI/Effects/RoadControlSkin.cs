using NingshaRaceLib.UI.Foundation;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace NingshaRaceLib.Rogue
{
    //往昔之路统一控件皮肤，提供嵌铜砂岩按钮、资源刻度槽、战斗边缘与分层卡片。
    internal static class RoadControlSkin
    {
        private static readonly Color NightSky = new Color(0.098f, 0.169f, 0.196f);
        private static readonly Color DarkRock = new Color(0.149f, 0.114f, 0.098f);
        private static readonly Color Slate = new Color(0.134f, 0.129f, 0.125f);
        private static readonly Color OchreGold = new Color(0.804f, 0.635f, 0.404f);
        private static readonly Color BoneWhite = new Color(0.945f, 0.875f, 0.749f);
        private static readonly Color Turquoise = new Color(0.439f, 0.725f, 0.651f);
        private const float HoverExpire = 0.45f, HoverFadeLimit = 0.75f;
        private static readonly HoverSlot[] HoverSlots = new HoverSlot[16];
        private static int pressedSig;
        private static Vector2 pressedPos;
        private struct HoverSlot { public bool Active; public int Sig; public Vector2 Pos; public float Seen, Hovered; public float Value; }

        //绘制嵌铜砂岩按钮，支持焦点追光、轻压沉降、选中刻痕与紧凑纯图模式。
        public static bool Button(Rect rect, Texture2D icon, string label, bool enabled = true, bool active = false,
            Color? accent = null, string tooltip = null, GameFont font = GameFont.Small)
        {
            Event evt = Event.current;
            bool hasLabel = !label.NullOrEmpty();
            bool iconOnly = icon != null && (!hasLabel || rect.width <= rect.height + 12f);
            int sig = ComputeSig(rect, icon, label, tooltip);
            bool clicked = Interact(rect, sig, enabled, out float hoverT, out bool pressed);
            if (evt.type == EventType.Repaint)
            {
                bool hovered = enabled && Mouse.IsOver(rect);
                Rect box = rect;
                Color tone = accent ?? OchreGold;
                Color fill = !enabled ? WithA(Slate, 0.76f) : Color.Lerp(Slate, tone, active ? 0.36f + hoverT * 0.12f : 0.035f + hoverT * 0.17f);
                if (enabled && pressed) fill = Color.Lerp(fill, NingshaPalette.Recess, 0.28f);
                Color border = !enabled ? WithA(NingshaPalette.Muted, 0.28f) : (active ? Color.Lerp(tone, BoneWhite, 0.34f + hoverT * 0.12f) : Color.Lerp(WithA(tone, 0.53f), BoneWhite, hoverT * 0.68f));
                Color fg = !enabled ? WithA(NingshaPalette.Muted, 0.54f) : (active || hoverT > 0.25f || !accent.HasValue ? BoneWhite : Color.Lerp(BoneWhite, tone, 0.20f));
                Fill(box, fill);
                if (enabled) { Fill(Strip(box, box.y + 1f, Mathf.Clamp(box.height * 0.42f, 3f, 13f)), WithA(BoneWhite, (pressed ? 0.02f : 0.045f) + hoverT * 0.045f)); Fill(Strip(box, box.yMax - 2f, 1f), WithA(NingshaPalette.Recess, 0.55f)); }
                if (enabled && hoverT > 0.01f && box.width > 8f && box.height > 8f)
                {
                    //先在父坐标系换算局部焦点，再裁剪追光到按钮内部。
                    float lx = hovered ? Mathf.Clamp(evt.mousePosition.x - box.x, 8f, box.width - 8f) : box.width * 0.5f;
                    float rad = Mathf.Clamp(Mathf.Max(box.width * 0.42f, box.height * 1.1f), 18f, 80f), streak = Mathf.Clamp(box.width * 0.42f, 14f, 60f);
                    Widgets.BeginGroup(box);
                    try { RoadAtmosphere.Bloom(new Vector2(lx, box.height * 0.5f), rad, Color.Lerp(OchreGold, tone, 0.5f), hoverT * (pressed ? 0.10f : 0.20f)); Fill(new Rect(lx - streak * 0.5f, 1f, streak, 1f), WithA(BoneWhite, hoverT * 0.48f)); }
                    finally { Widgets.EndGroup(); }
                }
                DrawFrame(box, border, active ? 1.5f : 1f, WithA(enabled ? Color.Lerp(tone, BoneWhite, hoverT * 0.35f) : NingshaPalette.Muted, enabled ? 0.85f : 0.30f), Mathf.Min(4f, Mathf.Min(box.width, box.height) * 0.18f));
                if (active && enabled)
                {
                    float nw = Mathf.Clamp(box.width * 0.42f, 10f, 34f); Color notch = enabled ? Color.Lerp(tone, BoneWhite, 0.55f) : WithA(tone, 0.45f);
                    Fill(new Rect(box.center.x - nw * 0.5f, box.yMax - 3f, nw, 2f), notch);
                    if (box.width >= 52f && box.height >= 20f) Fill(new Rect(box.x + 2f, box.y + 5f, 2f, box.height - 10f), WithA(notch, 0.88f));
                }
                if (hoverT > 0.01f || pressed)
                    DrawFocus(box, tone, hoverT, pressed);
                float padX = box.width > 42f ? 6f : 3f, innerW = Mathf.Max(0f, box.width - padX * 2f), textH = Mathf.Max(box.height - 4f, RoadUiStyle.LineHeight(font)), textY = box.center.y - textH * 0.5f;
                if (iconOnly) { float s = Mathf.Max(10f, Mathf.Min(innerW, box.height - 6f)); RoadUiStyle.DrawIcon(new Rect(box.center.x - s * 0.5f, box.center.y - s * 0.5f, s, s), icon, fg); }
                else if (icon != null && hasLabel)
                {
                    float s = Mathf.Clamp(box.height - 8f, 12f, 18f), tw = RoadUiStyle.CalcWidth(label, font), sx = s + 5f + tw < innerW ? box.x + padX + (innerW - s - 5f - tw) * 0.5f : box.x + padX;
                    RoadUiStyle.DrawIcon(new Rect(sx, box.center.y - s * 0.5f, s, s), icon, fg);
                    Label(new Rect(sx + s + 5f, textY, Mathf.Max(0f, box.xMax - padX - sx - s - 5f), textH), label, fg, font, TextAnchor.MiddleLeft);
                }
                else if (hasLabel) Label(new Rect(box.x + padX, textY, innerW, textH), label, fg, font, TextAnchor.MiddleCenter);
            }
            string tip = !tooltip.NullOrEmpty() ? tooltip : (iconOnly && hasLabel ? label : null);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(rect, tip);
            if (!clicked) return false;
            SoundDefOf.Click.PlayOneShotOnCamera();
            return true;
        }

        //绘制铆钉凹槽资源刻度条，窄宽优先保值，脉冲时旧铜泛光并上浮变动量。
        public static void Resource(Rect rect, string label, string value, Color accent, bool compact = false,
            int delta = 0, float remaining = 0f, string tooltip = null, float? fill = null)
        {
            string val = value ?? string.Empty;
            float availH = Mathf.Max(12f, rect.height - (fill.HasValue ? 6f : 2f));
            GameFont valFont = compact || availH < RoadUiStyle.LineHeight(GameFont.Small) - 1f ? GameFont.Tiny : GameFont.Small;
            float leftX = rect.x + (compact ? 10f : 13f), innerW = Mathf.Max(0f, rect.xMax - leftX - (compact ? 5f : 7f));
            float labelAvail = innerW - Mathf.Min(innerW, RoadUiStyle.CalcWidth(val, valFont) + 2f) - 4f;
            bool showLabel = !label.NullOrEmpty() && labelAvail >= Mathf.Min(RoadUiStyle.CalcWidth(label, GameFont.Tiny), 24f);
            string tip = !showLabel && !label.NullOrEmpty()
                ? (tooltip.NullOrEmpty() ? label + "：" + val : (tooltip.Contains(label) ? tooltip : label + "：" + val + "\n" + tooltip)) : tooltip;
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(rect, tip);
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            float pulse = Mathf.Clamp01(remaining);
            Color pulseTone = delta > 0 ? Turquoise : (delta < 0 ? NingshaPalette.Warning : OchreGold);
            Fill(rect, Color.Lerp(Slate, pulseTone, pulse * 0.22f));
            Fill(Strip(rect, rect.y + 1f, 2f), WithA(NingshaPalette.Recess, 0.62f));
            DrawFrame(rect, Color.Lerp(WithA(accent, 0.66f), Color.Lerp(OchreGold, pulseTone, 0.70f), pulse), pulse > 0.25f ? 1.5f : 1f);
            if (pulse > 0.01f) { RoadAtmosphere.Bloom(rect.center, Mathf.Clamp(Mathf.Max(rect.width * 0.45f, rect.height * 1.1f), 18f, 68f), Color.Lerp(OchreGold, pulseTone, 0.65f), pulse * 0.24f); Fill(Strip(rect, rect.y + 1f, 1f, 2f), WithA(Color.Lerp(BoneWhite, pulseTone, 0.45f), pulse * 0.68f)); }
            Fill(new Rect(rect.x + 4f, rect.center.y - 2f, 4f, 4f), Color.Lerp(accent, BoneWhite, pulse * 0.45f));
            Fill(new Rect(rect.x + 5f, rect.center.y - 1f, 2f, 2f), WithA(BoneWhite, 0.62f));
            Rect track = Strip(rect, rect.yMax - (fill.HasValue ? 5f : 3f), fill.HasValue ? 3f : 1f, 5f);
            if (fill.HasValue)
            {
                Fill(track, WithA(NingshaPalette.Recess, 0.90f));
                float fw = track.width * Mathf.Clamp01(fill.Value);
                if (fw > 0.5f) { Fill(new Rect(track.x, track.y, fw, 3f), Color.Lerp(accent, pulseTone, pulse * 0.45f)); Fill(new Rect(track.x, track.y, fw, 1f), WithA(BoneWhite, 0.34f)); }
            }
            else if (track.width > 12f) Fill(new Rect(track.x + 4f, track.y, track.width - 8f, 1f), WithA(OchreGold, 0.22f));
            for (int i = 1; i <= 3 && track.width > 24f; i++)
                Fill(new Rect(track.x + track.width * (i * 0.25f), track.y - (fill.HasValue ? 0f : 1f), 1f, fill.HasValue ? 3f : 2f), WithA(fill.HasValue ? DarkRock : OchreGold, fill.HasValue ? 0.72f : 0.30f));
            float textH = Mathf.Max(availH, RoadUiStyle.LineHeight(valFont)), textY = rect.y + 1f + (availH - textH) * 0.5f;
            Color valColor = pulse > 0.01f ? Color.Lerp(BoneWhite, pulseTone, pulse * 0.72f) : BoneWhite;
            if (showLabel) Label(new Rect(leftX, textY, labelAvail, textH), label, NingshaPalette.Muted, GameFont.Tiny, TextAnchor.MiddleLeft);
            Label(new Rect(showLabel ? leftX + labelAvail + 4f : leftX, textY, Mathf.Max(0f, showLabel ? innerW - labelAvail - 4f : innerW), textH), val, valColor, valFont, TextAnchor.MiddleRight);
            if (pulse > 0.01f && delta != 0)
            {
                float p = 1f - pulse, ease = 1f - (1f - p) * (1f - p), h = RoadUiStyle.LineHeight(GameFont.Small);
                float fy = rect.y >= h + 6f ? rect.y - h - 2f - ease * 16f : rect.yMax + 2f + ease * 14f, a = Mathf.Clamp01(pulse * 1.35f) * (p < 0.08f ? p / 0.08f : 1f);
                string signed = delta > 0 ? "+" + delta : delta.ToString();
                Label(new Rect(rect.x + 1f, fy + 1f, rect.width, h), signed, WithA(DarkRock, a * 0.85f), GameFont.Small, TextAnchor.MiddleCenter);
                Label(new Rect(rect.x, fy, rect.width, h), signed, WithA(Color.Lerp(pulseTone, BoneWhite, 0.25f), a), GameFont.Small, TextAnchor.MiddleCenter);
            }
        }

        //绘制战斗栏分层背衬，仅在复活回涌期间贴边呈现青玉回光与少量尘粒。
        public static void BattleEdge(Rect rect, float reviveStrength = 0f)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            Fill(new Rect(rect.x + 2f, rect.yMax, rect.width, 2f), WithA(DarkRock, 0.50f));
            Fill(new Rect(rect.xMax, rect.y + 2f, 2f, rect.height), WithA(DarkRock, 0.42f));
            Fill(rect, WithA(Slate, 0.92f));
            Fill(Strip(rect, rect.y + 1f, Mathf.Clamp(rect.height * 0.36f, 4f, 28f)), WithA(NightSky, 0.28f));
            if (rect.width > 24f && rect.height > 18f) Fill(rect.ContractedBy(3f), WithA(DarkRock, 0.36f));
            DrawFrame(rect, WithA(OchreGold, 0.56f), 1f, WithA(OchreGold, 0.85f), Mathf.Clamp(rect.height * 0.24f, 3f, 6f));
            Fill(Strip(rect, rect.y + 1f, 1f, 2f), WithA(BoneWhite, 0.12f));
            float s = Mathf.Clamp01(reviveStrength);
            if (s <= 0.001f) return;
            float p = 1f - s, aura = s * Mathf.Sqrt(s), rad = Mathf.Clamp(Mathf.Min(rect.width, rect.height) * 0.52f, 14f, 38f);
            DrawFrame(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), WithA(Turquoise, 0.34f * aura), 2f);
            DrawFrame(rect, WithA(Color.Lerp(Turquoise, BoneWhite, 0.42f * s), 0.94f * s), 1.5f);
            RoadAtmosphere.Bloom(new Vector2(rect.x + 4f, rect.center.y), rad, Turquoise, 0.28f * aura);
            RoadAtmosphere.Bloom(new Vector2(rect.xMax - 4f, rect.center.y), rad, Turquoise, 0.28f * aura);
            RoadAtmosphere.Burst(new Vector2(rect.center.x, rect.y + 1f), Mathf.Clamp(rect.width * 0.32f, 18f, 46f), p, Turquoise);
            for (int i = 0; i < 6; i++)
            {
                float px = rect.x + rect.width * ((i + 0.5f) / 6f) + Mathf.Sin(p * 5.2f + i * 1.9f) * 3.5f, py = rect.y + ((i & 1) == 0 ? 1f : rect.height - 2f) - p * (9f + (i % 3) * 5f), ma = aura * (1f - p * 0.45f);
                Fill(new Rect(px - 2f, py - 2f, 4f, 4f), WithA(Turquoise, ma * 0.34f));
                Fill(new Rect(px - 1f, py - 1f, 2f, 2f), WithA(BoneWhite, ma * 0.90f));
            }
        }

        //绘制详情与战斗卡片的明暗分层材质与铜框。
        public static void Card(Rect rect, bool highlighted = false, Color? accent = null)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            Color tone = accent ?? OchreGold;
            float botH = Mathf.Min(10f, rect.height * 0.18f);
            Fill(rect, WithA(highlighted ? Color.Lerp(DarkRock, tone, 0.16f) : Slate, 0.94f));
            Fill(Strip(rect, rect.y + 1f, Mathf.Min(22f, rect.height * 0.32f)), WithA(highlighted ? tone : BoneWhite, highlighted ? 0.08f : 0.035f));
            Fill(Strip(rect, rect.yMax - botH, botH), WithA(NingshaPalette.Recess, 0.34f));
            DrawFrame(rect, highlighted ? WithA(Color.Lerp(tone, BoneWhite, 0.28f), 0.92f) : WithA(accent.HasValue ? Color.Lerp(OchreGold, tone, 0.55f) : OchreGold, 0.44f), highlighted ? 1.5f : 1f, WithA(tone, highlighted ? 0.90f : 0.46f), highlighted ? 4f : 3f);
            Fill(Strip(rect, rect.y + 1f, 1f, 2f), WithA(highlighted ? BoneWhite : OchreGold, highlighted ? 0.24f : 0.10f));
            if (highlighted && rect.height >= 18f) Fill(new Rect(rect.x + 2f, rect.y + 5f, 2f, rect.height - 10f), WithA(Color.Lerp(tone, BoneWhite, 0.35f), 0.88f));
        }

        //按语义与屏幕位置匹配或过期回收悬停槽，避免滚动和动画新建字典项。
        internal static float UpdateHover(int sig, Vector2 pos, Rect rect, bool hovered, float now)
        {
            float maxDx = Mathf.Clamp(rect.width * 0.48f, 10f, 32f), maxDy = Mathf.Clamp(rect.height * 0.48f, 8f, 32f), best = float.MaxValue;
            int match = -1, reuse = 0; bool reuseFree = false;
            for (int i = 0; i < HoverSlots.Length; i++)
            {
                bool expired = !HoverSlots[i].Active || now - HoverSlots[i].Seen > HoverExpire;
                if (!expired && HoverSlots[i].Sig == sig)
                {
                    float dx = Mathf.Abs(HoverSlots[i].Pos.x - pos.x), dy = Mathf.Abs(HoverSlots[i].Pos.y - pos.y);
                    if (dx <= maxDx && dy <= maxDy && dx * dx + dy * dy < best) { best = dx * dx + dy * dy; match = i; }
                }
                if (i == 0 || (expired && !reuseFree) || (expired == reuseFree && HoverSlots[i].Hovered < HoverSlots[reuse].Hovered)) { reuse = i; reuseFree = expired; }
            }
            if (match < 0)
            {
                if (!hovered) return 0f;
                match = reuse;
                HoverSlots[match] = new HoverSlot { Active = true, Sig = sig, Seen = now, Value = 0.12f };
            }
            float delta = Mathf.Clamp(now - HoverSlots[match].Seen, 0f, 0.075f);
            HoverSlots[match].Pos = pos; HoverSlots[match].Seen = now;
            if (hovered) HoverSlots[match].Hovered = now;
            float val = Mathf.MoveTowards(HoverSlots[match].Value, hovered ? 1f : 0f, delta * (hovered ? 8.5f : 6.5f));
            HoverSlots[match].Value = val;
            if (!hovered && (val <= 0.004f || now - HoverSlots[match].Hovered > HoverFadeLimit)) HoverSlots[match].Active = false;
            return val * val * (3f - 2f * val);
        }

        //生成非零控件语义签名并校验按下源。
        private static int ComputeSig(Rect r, Texture2D icon, string label, string tip)
        {
            unchecked
            {
                int h = !label.NullOrEmpty() ? label.GetHashCode() : (!tip.NullOrEmpty() ? tip.GetHashCode() : 17);
                h = (((((h * 31) ^ (icon != null ? icon.GetInstanceID() : 0)) * 31) ^ Mathf.RoundToInt(r.width * 0.25f)) * 31) ^ Mathf.RoundToInt(r.height * 0.25f);
                return h == 0 ? 1 : h;
            }
        }

        //只让左键在同一控件内完成点击，滚动区和弹窗的遮挡沿用原版判定。
        internal static bool Interact(Rect rect, int id, bool enabled, out float hover, out bool pressed)
        {
            hover = 0f;
            pressed = false;
            var ev = Event.current;
            if (!enabled || ev == null) return false;
            var type = ev.type;
            bool inside = Mouse.IsOver(rect);
            int sig = id == 0 ? 1 : id;
            if (type == EventType.Repaint)
            {
                Vector2 center = RoadSand.ScreenRect(rect).center;
                hover = UpdateHover(sig, center, rect, inside, Time.realtimeSinceStartup);
                pressed = inside && pressedSig == sig &&
                    (pressedPos - center).sqrMagnitude < 64f && Input.GetMouseButton(0);
                return false;
            }
            if (!inside || ev.button != 0 || type is not (EventType.MouseDown or EventType.MouseUp)) return false;
            bool activated = Widgets.ButtonInvisible(rect, false);
            if (type == EventType.MouseDown)
            {
                pressedSig = ev.type == EventType.Used ? sig : 0;
                pressedPos = RoadSand.ScreenRect(rect).center;
                return false;
            }
            bool same = pressedSig == sig && (pressedPos - RoadSand.ScreenRect(rect).center).sqrMagnitude < 64f;
            pressedSig = 0;
            if (!activated || !same) return false;
            RoadSand.Click(rect);
            return true;
        }

        //短促的内沿压暗与双向亮线都留在原有边框以内。
        internal static void DrawFocus(Rect rect, Color tone, float hover, bool pressed)
        {
            if (Event.current.type != EventType.Repaint || hover <= 0f && !pressed) return;
            if (pressed) Fill(rect.ContractedBy(1f), WithA(NingshaPalette.Recess, 0.24f));
            float length = (rect.width - 6f) * (pressed ? 0.95f : hover * 0.72f);
            float y = rect.yMax - 3f;
            Fill(new Rect(rect.center.x - length * .5f, y, length, 1.5f),
                WithA(Color.Lerp(tone, BoneWhite, pressed ? 0.82f : 0.38f), pressed ? 1f : hover * .86f));
        }

        private static Color WithA(Color c, float a) => RoadUiStyle.WithAlpha(c, a);
        private static void Fill(Rect r, Color c) => Widgets.DrawBoxSolid(r, c);
        private static Rect Strip(Rect r, float y, float h, float pad = 1f) => new Rect(r.x + pad, y, Mathf.Max(0f, r.width - pad * 2f), h);
        private static void Label(Rect r, string s, Color c, GameFont f, TextAnchor a) => RoadUiStyle.DrawLabel(r, s, c, f, a, false);

        //绘制四边铜框与可选四角雕版角标。
        private static void DrawFrame(Rect r, Color c, float t, Color corner = default(Color), float l = 0f)
        {
            Fill(new Rect(r.x, r.y, r.width, t), c); Fill(new Rect(r.x, r.yMax - t, r.width, t), c); Fill(new Rect(r.x, r.y, t, r.height), c); Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
            if (l < 2f || r.width < l * 2.5f || r.height < l * 2.5f) return;
            Fill(new Rect(r.x, r.y, l, 1f), corner); Fill(new Rect(r.x, r.y, 1f, l), corner); Fill(new Rect(r.xMax - l, r.y, l, 1f), corner); Fill(new Rect(r.xMax - 1f, r.y, 1f, l), corner);
            Fill(new Rect(r.x, r.yMax - 1f, l, 1f), corner); Fill(new Rect(r.x, r.yMax - l, 1f, l), corner); Fill(new Rect(r.xMax - l, r.yMax - 1f, l, 1f), corner); Fill(new Rect(r.xMax - 1f, r.yMax - l, 1f, l), corner);
        }
    }
}
