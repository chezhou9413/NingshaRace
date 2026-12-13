using System;
using NingshaRaceLib.UI.Foundation;
using ChezhouLib.CustomMission.Levels;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue
{
    //路线节点元数据编辑器面板
    public static class RoadEditorPresentation
    {
        public const float Height = 360f;
        private const float FieldGap = 6f;

        private static readonly (string Key, string Label, string Fallback, bool Multi)[] Fields =
        {
            ("road.title", RoadText.Get("Ningsha_Editor_EditorPresentation_01"), "", false),
            ("road.description", RoadText.Get("Ningsha_Editor_EditorPresentation_02"), "", true),
            ("road.difficulty", RoadText.Get("Ningsha_Editor_EditorPresentation_03"), "", false),
            ("road.reward", RoadText.Get("Ningsha_Editor_EditorPresentation_04"), "", false),
            ("road.success", RoadText.Get("Ningsha_Editor_EditorPresentation_05"), "base", false),
            ("road.failure", RoadText.Get("Ningsha_Editor_EditorPresentation_06"), "", false),
            ("road.greatSuccess", RoadText.Get("Ningsha_Editor_EditorPresentation_07"), "", false),
            ("road.greatFailure", RoadText.Get("Ningsha_Editor_EditorPresentation_08"), "", false)
        };

        private static Vector2 scrollPosition;

        //绘制路线节点说明与骰面元数据编辑区
        public static void DrawMetadata(ClLevelNode draft, Rect rect, Action changed)
        {
            if (draft == null || rect.width <= 18f || rect.height <= 18f)
            {
                return;
            }

            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            bool prevWordWrap = Text.WordWrap;
            Color prevColor = GUI.color;
            try
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.WordWrap = true;
                GUI.color = Color.white;
                Widgets.DrawBoxSolidWithOutline(rect, NingshaPalette.Stone, NingshaPalette.Brass);
                Rect innerRect = rect.ContractedBy(8f);
                float viewWidth = Mathf.Max(1f, innerRect.width - 20f);
                float contentHeight = LayoutContent(draft, viewWidth, changed, false);
                Widgets.BeginScrollView(innerRect, ref scrollPosition, new Rect(0f, 0f, viewWidth, contentHeight));
                LayoutContent(draft, viewWidth, changed, true);
                Widgets.EndScrollView();
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                Text.WordWrap = prevWordWrap;
                GUI.color = prevColor;
            }
        }

        //按统一顺序测量或绘制说明与骰面两组字段
        private static float LayoutContent(ClLevelNode draft, float width, Action changed, bool draw)
        {
            float y = 0f;
            LayoutLabel(RoadText.Get("Ningsha_Editor_EditorPresentation_09"), width, ref y, 4f, NingshaPalette.Sand, draw);
            foreach (var field in Fields)
            {
                if (field.Key == "road.success")
                {
                    y += FieldGap;
                    if (draw)
                    {
                        Widgets.DrawBoxSolid(new Rect(0f, y, width, 1f), NingshaPalette.Brass);
                    }
                    y += FieldGap + 1f;
                    LayoutLabel(RoadText.Get("Ningsha_Editor_EditorPresentation_10"), width, ref y, 4f, NingshaPalette.Sand, draw);
                    LayoutLabel(RoadText.Get("Ningsha_Editor_EditorPresentation_11"), width, ref y, FieldGap, NingshaPalette.Muted, draw);
                }
                string current = draft.Get(field.Key, field.Fallback) ?? string.Empty;
                LayoutLabel(field.Label, width, ref y, 2f, NingshaPalette.Ink, draw);
                float inputHeight = MeasureInputHeight(field.Multi, current, width);
                if (draw)
                {
                    GUI.color = Color.white;
                    Rect inputRect = new Rect(0f, y, width, inputHeight);
                    string updated = (field.Multi ? Widgets.TextArea(inputRect, current) : Widgets.TextField(inputRect, current)) ?? string.Empty;
                    if (!string.Equals(updated, current, StringComparison.Ordinal))
                    {
                        draft.Set(field.Key, updated);
                        changed?.Invoke();
                    }
                }
                y += inputHeight + FieldGap;
            }
            return y;
        }

        //测量并在绘制阶段输出换行标签
        private static void LayoutLabel(string text, float width, ref float y, float gap, Color color, bool draw)
        {
            float height = Mathf.Max(Text.LineHeight, Mathf.Ceil(Text.CalcHeight(text, width)) + 2f);
            if (draw)
            {
                GUI.color = color;
                Widgets.Label(new Rect(0f, y, width, height), text);
            }
            y += height + gap;
        }

        //计算单行或多行输入框高度
        private static float MeasureInputHeight(bool multi, string value, float width)
        {
            if (!multi)
            {
                return Mathf.Max(28f, Mathf.Ceil(Text.LineHeight + 8f));
            }
            string measure = value.Length > 0 && value[value.Length - 1] == '\n' ? value + " " : value;
            float content = Mathf.Ceil(Text.CalcHeight(measure, Mathf.Max(20f, width - 12f))) + 14f;
            return Mathf.Max(Mathf.Ceil(Text.LineHeight * 4f + 12f), content);
        }

    }
}
