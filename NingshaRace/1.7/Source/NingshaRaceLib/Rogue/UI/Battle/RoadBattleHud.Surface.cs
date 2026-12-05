using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Foundation;

namespace NingshaRaceLib.Rogue
{
    //绘制砂岩底板、地平线和可交互的折叠签。
    internal static partial class RoadBattleHud
    {
        //绘制带沙金边缘材质、锚边琥珀脊线与入场流光扫掠的面板底板。
        private static void DrawSandIslandSurface(Rect rect, float enterT, Color spineColor,
            bool anchorTop, bool anchorLeft, bool anchorRight)
        {
            RoadControlSkin.BattleEdge(rect, RoadVisuals.ReviveStrength);
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            //从路线图的沙海原画裁出一条地平线，嵌入三个面板的上沿。
            float artHeight = Mathf.Min(anchorTop ? rect.height - 4f : 36f, rect.height - 4f);
            Rect artRect = new(rect.x + 3f, rect.y + 2f, rect.width - 6f, artHeight);
            Color saved = GUI.color;
            GUI.color = new Color(1f, 0.90f, 0.72f, anchorTop ? 0.26f : 0.20f);
            GUI.DrawTextureWithTexCoords(artRect, RoadVisuals.GetIcon("UI/Rogue/Atlas/SandHorizon"),
                new Rect(anchorRight ? 0.53f : 0.12f, 0.34f, anchorTop ? 0.85f : 0.38f, 0.20f));
            GUI.color = saved;

            float pulse = 0.78f + 0.14f * Mathf.Sin(Time.realtimeSinceStartup * 2.2f);
            Color spine = RoadUiStyle.WithAlpha(Color.Lerp(NingshaPalette.Brass, spineColor, 0.55f), pulse);
            if (anchorTop)
            {
                Widgets.DrawBoxSolid(new Rect(rect.x + 2f, rect.y + 1f, Mathf.Max(0f, rect.width - 4f), 2f), spine);
            }
            if (anchorLeft)
            {
                Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.y + 2f, 2f, Mathf.Max(0f, rect.height - 4f)), spine);
            }
            if (anchorRight)
            {
                Widgets.DrawBoxSolid(new Rect(rect.xMax - 3f, rect.y + 2f, 2f, Mathf.Max(0f, rect.height - 4f)), spine);
            }

            Color corner = RoadUiStyle.WithAlpha(NingshaPalette.Sand, 0.62f);
            float arm = Mathf.Min(7f, Mathf.Min(rect.width, rect.height) * 0.25f);
            Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.y + 1f, arm, 1f), corner);
            Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.y + 1f, 1f, arm), corner);
            Widgets.DrawBoxSolid(new Rect(rect.xMax - 1f - arm, rect.y + 1f, arm, 1f), corner);
            Widgets.DrawBoxSolid(new Rect(rect.xMax - 2f, rect.y + 1f, 1f, arm), corner);
            Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.yMax - 2f, arm, 1f), corner);
            Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.yMax - 1f - arm, 1f, arm), corner);
            Widgets.DrawBoxSolid(new Rect(rect.xMax - 1f - arm, rect.yMax - 2f, arm, 1f), corner);
            Widgets.DrawBoxSolid(new Rect(rect.xMax - 2f, rect.yMax - 1f - arm, 1f, arm), corner);

            if (enterT < 0.995f)
            {
                float glow = 1f - enterT;
                RoadUiStyle.DrawBox(rect, Color.clear, RoadUiStyle.WithAlpha(NingshaPalette.Sand, glow * 0.68f), 1f);
                if (anchorTop)
                {
                    float bandH = Mathf.Max(8f, rect.height * 0.36f);
                    float bandY = Mathf.Lerp(rect.y, rect.yMax - bandH, enterT);
                    Widgets.DrawBoxSolid(new Rect(rect.x + 2f, bandY, Mathf.Max(0f, rect.width - 4f), bandH),
                        RoadUiStyle.WithAlpha(NingshaPalette.Sand, glow * 0.22f));
                }
                else
                {
                    float bandW = Mathf.Max(10f, rect.width * 0.30f);
                    float bandX = anchorRight
                        ? Mathf.Lerp(rect.xMax - bandW, rect.x, enterT)
                        : Mathf.Lerp(rect.x, rect.xMax - bandW, enterT);
                    Widgets.DrawBoxSolid(new Rect(bandX, rect.y + 2f, bandW, Mathf.Max(0f, rect.height - 4f)),
                        RoadUiStyle.WithAlpha(NingshaPalette.Sand, glow * 0.22f));
                }
            }
        }

        //绘制带中央亮沙节点的细铜分隔线。
        private static void DrawAmberSeparator(float x, float y, float width)
        {
            if (Event.current.type != EventType.Repaint || width <= 4f)
            {
                return;
            }
            Widgets.DrawBoxSolid(new Rect(x, y, width, 1f), RoadUiStyle.WithAlpha(NingshaPalette.Brass, 0.52f));
            float pipW = Mathf.Min(16f, width * 0.22f);
            Widgets.DrawBoxSolid(new Rect(x + (width - pipW) * 0.5f, y, pipW, 1f),
                RoadUiStyle.WithAlpha(NingshaPalette.Sand, 0.82f));
        }

        //绘制可展开的边缘折叠标签，并在原生点击成功时触发点击沙。
        private static bool DrawFoldedEdgeTab(Rect localRect, float enterT, string iconPath, string title,
            string badge, Color accent, bool alertPulse, string tooltip, bool isLeftEdge)
        {
            DrawSandIslandSurface(localRect, enterT, accent, false, isLeftEdge, !isLeftEdge);

            if (Mouse.IsOver(localRect) && Event.current.type == EventType.Repaint)
            {
                RoadUiStyle.DrawBox(localRect.ContractedBy(1f),
                    RoadUiStyle.WithAlpha(NingshaPalette.Sand, 0.12f),
                    RoadUiStyle.WithAlpha(NingshaPalette.Sand, 0.72f), 1f);
            }

            float iconSize = Mathf.Min(18f, localRect.width - 14f);
            float y = localRect.y + 8f;
            Rect iconRect = new Rect(localRect.x + (localRect.width - iconSize) * 0.5f, y, iconSize, iconSize);
            RoadUiStyle.DrawIcon(iconRect, RoadVisuals.GetIcon(iconPath), accent);
            y = iconRect.yMax + 4f;

            float textH = 18f;
            Rect titleRect = new Rect(localRect.x + 2f, y, localRect.width - 4f, textH);
            RoadUiStyle.DrawLabel(titleRect, title, NingshaPalette.Sand, GameFont.Tiny, TextAnchor.MiddleCenter, false);
            y += textH;

            if (localRect.yMax - y >= 16f && !badge.NullOrEmpty())
            {
                Rect badgeRect = new Rect(localRect.x + 2f, y, localRect.width - 4f, 16f);
                RoadUiStyle.DrawLabel(badgeRect, badge, accent, GameFont.Tiny, TextAnchor.MiddleCenter, false);
            }

            if (alertPulse && Event.current.type == EventType.Repaint)
            {
                float alpha = 0.52f + 0.45f * Mathf.Sin(Time.realtimeSinceStartup * 5.2f);
                float dotX = isLeftEdge ? localRect.xMax - 9f : localRect.x + 4f;
                Widgets.DrawBoxSolid(new Rect(dotX, localRect.y + 5f, 5f, 5f),
                    RoadUiStyle.WithAlpha(NingshaPalette.Danger, alpha));
            }

            TooltipHandler.TipRegion(localRect, tooltip);
            if (Widgets.ButtonInvisible(localRect, true))
            {
                RoadSand.Click(localRect);
                return true;
            }
            return false;
        }
    }
}
