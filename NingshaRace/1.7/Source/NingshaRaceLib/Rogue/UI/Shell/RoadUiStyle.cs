using System;
using RimWorld;
using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Controls;
using NingshaRaceLib.UI.Foundation;

namespace NingshaRaceLib.Rogue
{
    //自动保存并恢复 RimWorld 的文字与着色状态，避免界面绘制互相污染。
    internal readonly struct RoadGuiScope : IDisposable
    {
        private readonly GameFont font;
        private readonly TextAnchor anchor;
        private readonly bool wordWrap;
        private readonly Color color;

        //记录当前 GUI 状态。
        public RoadGuiScope()
        {
            font = Text.Font;
            anchor = Text.Anchor;
            wordWrap = Text.WordWrap;
            color = GUI.color;
        }

        //还原进入前的字体、对齐、换行与颜色。
        public void Dispose()
        {
            Text.Font = font;
            Text.Anchor = anchor;
            Text.WordWrap = wordWrap;
            GUI.color = color;
        }
    }

    //提供复用凝砂古砂岩色板的按钮、卡片、进度条、头像与文本绘制。
    internal static class RoadUiStyle
    {
        //返回修改透明度后的颜色。
        public static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
        }

        //绘制带纯色边框的矩形底板。
        public static void DrawBox(Rect rect, Color fill, Color border, float borderThickness = 1f)
        {
            Widgets.DrawBoxSolid(rect, fill);
            if (borderThickness <= 0f || border.a <= 0.001f)
            {
                return;
            }

            float t = borderThickness;
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, t), border);
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax - t, rect.width, t), border);
            Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, t, rect.height), border);
            Widgets.DrawBoxSolid(new Rect(rect.xMax - t, rect.y, t, rect.height), border);
        }

        //绘制古砂岩内嵌卡片，支持高亮描边与顶部石刻高光。
        public static void DrawCard(Rect rect, bool highlight = false, Color? accent = null)
        {
            RoadControlSkin.Card(rect, highlight, accent);
        }

        //绘制古砂岩分隔线。
        public static void DrawDivider(Rect rect)
        {
            NingshaFrame.Divider(rect);
        }

        //在隔离状态下绘制文本，单行模式自动按宽度截断防溢出。
        public static void DrawLabel(Rect rect, string text, Color color, GameFont font = GameFont.Small,
            TextAnchor anchor = TextAnchor.MiddleLeft, bool wordWrap = false)
        {
            if (text.NullOrEmpty() || rect.width <= 1f || rect.height <= 1f)
            {
                return;
            }

            using (new RoadGuiScope())
            {
                Text.Font = font;
                Text.Anchor = anchor;
                Text.WordWrap = wordWrap;
                GUI.color = color;
                string content = wordWrap ? text : text.Truncate(rect.width);
                Widgets.Label(rect, content);
            }
        }

        //计算多行中文文本在指定宽度下的安全高度。
        public static float CalcHeight(string text, float width, GameFont font = GameFont.Small)
        {
            using (new RoadGuiScope())
            {
                Text.Font = font;
                Text.WordWrap = true;
                float safeWidth = Mathf.Max(20f, width);
                float line = Text.LineHeight;
                if (text.NullOrEmpty())
                {
                    return line;
                }
                return Mathf.Max(line, Text.CalcHeight(text, safeWidth) + 2f);
            }
        }

        //计算单行文本宽度。
        public static float CalcWidth(string text, GameFont font = GameFont.Small)
        {
            if (text.NullOrEmpty())
            {
                return 0f;
            }

            using (new RoadGuiScope())
            {
                Text.Font = font;
                Text.WordWrap = false;
                return Text.CalcSize(text).x;
            }
        }

        //获取指定字号的行高。
        public static float LineHeight(GameFont font = GameFont.Small)
        {
            using (new RoadGuiScope())
            {
                Text.Font = font;
                return Text.LineHeight;
            }
        }

        //绘制小型语义徽标。
        public static void DrawBadge(Rect rect, string text, Color fill, Color border, Color textColor,
            GameFont font = GameFont.Tiny, string tooltip = null)
        {
            DrawBox(rect, fill, border, 1f);
            DrawLabel(rect.ContractedBy(4f, 0f), text, textColor, font, TextAnchor.MiddleCenter, false);
            if (!tooltip.NullOrEmpty())
            {
                TooltipHandler.TipRegion(rect, tooltip);
            }
        }

        //绘制古砂岩进度条与可选居中数值文本。
        public static void DrawBar(Rect rect, float percent, Color fillColor, string label = null,
            GameFont font = GameFont.Tiny)
        {
            float clamped = Mathf.Clamp01(percent);
            DrawBox(rect, NingshaPalette.Recess, WithAlpha(NingshaPalette.Brass, 0.72f), 1f);
            Rect inner = rect.ContractedBy(2f);
            if (clamped > 0.001f && inner.width > 1f)
            {
                Widgets.DrawBoxSolid(new Rect(inner.x, inner.y, inner.width * clamped, inner.height), fillColor);
            }
            if (!label.NullOrEmpty())
            {
                DrawLabel(inner, label, NingshaPalette.Ink, font, TextAnchor.MiddleCenter, false);
            }
        }

        //绘制古砂岩交互按钮，支持禁用、选中态与强调色。
        public static bool DrawButton(Rect rect, string label, bool enabled = true, bool active = false,
            Color? accent = null, string tooltip = null, GameFont font = GameFont.Small)
        {
            return DrawIconButton(rect, null, label, enabled, active, accent, tooltip, font);
        }

        //绘制带可选左侧图标的古砂岩按钮。
        public static bool DrawIconButton(Rect rect, Texture2D icon, string label, bool enabled = true,
            bool active = false, Color? accent = null, string tooltip = null, GameFont font = GameFont.Small)
        {
            return RoadControlSkin.Button(rect, icon, label, enabled, active, accent, tooltip, font);
        }

        //安全绘制贴图图标，贴图缺失时绘制古砂岩几何占位避免错误粉块。
        public static void DrawIcon(Rect rect, Texture2D icon, Color tint)
        {
            if (icon != null)
            {
                using (new RoadGuiScope())
                {
                    GUI.color = tint;
                    GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit);
                }
                return;
            }

            DrawBox(rect.ContractedBy(2f), WithAlpha(NingshaPalette.Stone, 0.85f), WithAlpha(tint, 0.65f), 1f);
            Widgets.DrawBoxSolid(rect.ContractedBy(Mathf.Max(4f, rect.width * 0.3f)), WithAlpha(tint, 0.45f));
        }

        //绘制角色肖像框，优先使用原版缓存肖像。
        public static void DrawPawnPortrait(Rect rect, Pawn pawn)
        {
            DrawBox(rect, NingshaPalette.Recess, WithAlpha(NingshaPalette.Brass, 0.8f), 1f);
            if (pawn == null || pawn.Destroyed)
            {
                return;
            }

            Rect inner = rect.ContractedBy(2f);
            using (new RoadGuiScope())
            {
                GUI.color = pawn.Dead ? WithAlpha(NingshaPalette.Muted, 0.65f) : Color.white;
                RenderTexture portrait = PortraitsCache.Get(pawn, new Vector2(64f, 64f), Rot4.South);
                if (portrait != null)
                {
                    GUI.DrawTexture(inner, portrait, ScaleMode.ScaleToFit);
                }
                else
                {
                    Widgets.ThingIcon(inner, pawn);
                }
            }
        }
    }
}
