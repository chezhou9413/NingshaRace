using System;
using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Windows;
using NingshaRaceLib.UI.Foundation;

namespace NingshaRaceLib.Rogue
{
    //往昔之路全屏撤离确认窗，让玩家核对后果后只提交一次。
    internal sealed class RoadDecisionWindow : NingshaWindow
    {
        private static readonly Color DarkRock = new Color(0.149f, 0.114f, 0.098f, 1f);
        private static readonly Color Copper = new Color(0.804f, 0.635f, 0.404f, 1f);
        private static readonly Color Bone = new Color(0.945f, 0.875f, 0.749f, 1f);
        private static readonly Color Danger = new Color(0.784f, 0.392f, 0.322f, 1f);

        private readonly IRoadSession session;
        private readonly string title;
        private readonly string text;
        private readonly string acceptLabel;
        private readonly bool destructive;
        private readonly Action confirm;
        private bool decided;
        private Vector2 bodyScroll;

        //初始化全屏抉择确认窗并配置模态输入拦截。
        public RoadDecisionWindow(IRoadSession session, string title, string text, string acceptLabel, Action confirm, bool destructive)
        {
            this.session = session;
            this.title = title;
            this.text = text;
            this.acceptLabel = acceptLabel;
            this.confirm = confirm;
            this.destructive = destructive;
            layer = WindowLayer.Dialog;
            closeOnCancel = false;
            closeOnAccept = false;
            closeOnClickedOutside = false;
            forceCatchAcceptAndCancelEventEvenIfUnfocused = true;
            absorbInputAroundWindow = true;
            preventCameraMotion = true;
            onlyOneOfTypeAllowed = true;
            forcePause = true;
            draggable = false;
            resizeable = false;
            drawShadow = false;
        }

        //始终返回当前缩放后的全屏尺寸。
        public override Vector2 InitialSize => new Vector2(Verse.UI.screenWidth, Verse.UI.screenHeight);

        //设置初始窗口区域以严格贴合全屏。
        protected override void SetInitialSizeAndPosition()
        {
            SyncScreenRect();
        }

        //在分辨率或界面缩放变化时即时同步全屏区域。
        public override void WindowOnGUI()
        {
            SyncScreenRect();
            base.WindowOnGUI();
        }

        //按下取消键时退出确认窗且不执行确认回调。
        public override void OnCancelKeyPressed()
        {
            Finish(false);
            Event.current?.Use();
        }

        //沿用原版确认键，并让窗口栈消费这次按键。
        public override void OnAcceptKeyPressed()
        {
            Finish(true);
            Event.current?.Use();
        }

        //关闭后通知展示协调器执行后续退场衔接。
        public override void PostClose()
        {
            decided = true;
            base.PostClose();
            RoadPresentation.NotifyClosed(this);
        }

        //绘制全屏氛围底景、顶部返回栏与自适应居中确认卡片。
        public override void DoWindowContents(Rect inRect)
        {
            RoadPhase phase = session.Phase;
            Color accent = destructive ? Danger : Copper;
            bool repaint = Event.current != null && Event.current.type == EventType.Repaint;
            bool compact = inRect.width < 760f || inRect.height < 460f;
            float sidePad = Mathf.Clamp(inRect.width * 0.024f, 8f, 28f);
            float headerH = compact ? 38f : 48f;
            float chromeW = Mathf.Min(inRect.width - sidePad * 2f, 1440f);
            float chromeX = (inRect.width - chromeW) * 0.5f;

            using (new RoadGuiScope())
            {
                if (repaint)
                {
                    RoadAtmosphere.DrawScene(inRect, phase);
                    Widgets.DrawBoxSolid(inRect, RoadUiStyle.WithAlpha(DarkRock, 0.58f));
                }

                DrawHeader(inRect, chromeX, chromeW, headerH, accent, compact, repaint);

                float vPad = compact ? 10f : 22f;
                float availW = Mathf.Max(220f, inRect.width - sidePad * 2f);
                float availH = Mathf.Max(140f, inRect.height - headerH - vPad * 2f);
                Rect areaRect = new Rect((inRect.width - availW) * 0.5f, headerH + vPad, availW, availH);
                DrawCard(areaRect, accent, compact, repaint);
            }
        }

        //在 UI 缩放和分辨率变化时使用当前逻辑画幅。
        private void SyncScreenRect() => windowRect = new Rect(0f, 0f, Verse.UI.screenWidth, Verse.UI.screenHeight);

        //用旅途顶栏和下方确认卡区分所在界面与当前操作。
        private void DrawHeader(Rect inRect, float chromeX, float chromeW, float headerH, Color accent, bool compact, bool repaint)
        {
            if (repaint)
            {
                Widgets.DrawBoxSolid(new Rect(0f, 0f, inRect.width, headerH), RoadUiStyle.WithAlpha(DarkRock, 0.88f));
                Widgets.DrawBoxSolid(new Rect(0f, headerH - 1f, inRect.width, 1f), RoadUiStyle.WithAlpha(accent, 0.55f));
            }
            RoadUiStyle.DrawLabel(new Rect(chromeX, 0f, chromeW, headerH), RoadText.Get("Ningsha_Road_DecisionWindow_01"), Copper,
                compact ? GameFont.Small : GameFont.Medium, TextAnchor.MiddleLeft);
        }

        //计算并绘制居中确认卡片、可滚动正文、提示条与操作按钮。
        private void DrawCard(Rect areaRect, Color accent, bool compact, bool repaint)
        {
            float cardW = Mathf.Min(areaRect.width, compact ? 520f : 620f);
            float pad = compact ? 14f : 24f;
            float gap = compact ? 8f : 12f;
            float innerW = Mathf.Max(120f, cardW - pad * 2f);

            GameFont titleFont = compact ? GameFont.Small : GameFont.Medium;
            float titleH = RoadUiStyle.CalcHeight(title, innerW, titleFont);
            string hint = RoadText.Get("Ningsha_Road_DecisionWindow_02");
            float hintH = RoadUiStyle.CalcHeight(hint, innerW - 16f, GameFont.Small) + 8f;

            float btnH = Mathf.Max(40f, RoadUiStyle.LineHeight() + 16f);
            float btnGap = compact ? 10f : 14f;
            float backNeed = Mathf.Max(compact ? 88f : 108f, RoadUiStyle.CalcWidth(RoadText.Get("Ningsha_Road_DecisionWindow_03"), GameFont.Small) + 34f);
            float acceptNeed = Mathf.Max(compact ? 116f : 148f, RoadUiStyle.CalcWidth(acceptLabel, GameFont.Small) + 34f);
            bool stackButtons = backNeed + btnGap + acceptNeed > innerW;
            float btnAreaH = stackButtons ? btnH * 2f + btnGap : btnH;

            float fixedH = pad * 2f + titleH + gap + 1f + gap + gap + hintH + gap + btnAreaH;
            float textH = text.Length > 0 ? RoadUiStyle.CalcHeight(text, innerW, GameFont.Small) + 4f : 0f;
            float maxBodyH = Mathf.Max(0f, areaRect.height - fixedH);
            float bodyH = text.Length == 0 ? 0f : Mathf.Min(maxBodyH, Mathf.Max(textH, compact ? 28f : 44f));
            float cardH = Mathf.Min(areaRect.height, fixedH + bodyH);

            Rect cardRect = new Rect(
                areaRect.x + (areaRect.width - cardW) * 0.5f,
                areaRect.y + Mathf.Max(0f, (areaRect.height - cardH) * 0.5f),
                cardW,
                cardH);

            GUI.color = Color.white;
            RoadControlSkin.Card(cardRect, destructive, accent);
            if (repaint)
            {
                Widgets.DrawBoxSolid(new Rect(cardRect.x + 1f, cardRect.y + 1f, cardRect.width - 2f, 3f), RoadUiStyle.WithAlpha(accent, destructive ? 0.92f : 0.72f));
            }

            float x = cardRect.x + pad;
            Rect btnRect = new Rect(x, cardRect.yMax - pad - btnAreaH, innerW, btnAreaH);
            Rect hintRect = new Rect(x, btnRect.y - gap - hintH, innerW, hintH);
            float y = cardRect.y + pad;

            float maxTitleH = Mathf.Max(20f, hintRect.y - gap - y);
            float drawTitleH = Mathf.Min(titleH, maxTitleH);
            DrawWrappedText(new Rect(x, y, innerW, drawTitleH), title, Bone, titleFont);
            y += drawTitleH + gap;

            if (repaint && y + 1f < hintRect.y)
            {
                Widgets.DrawBoxSolid(new Rect(x, y, innerW, 1f), RoadUiStyle.WithAlpha(accent, 0.35f));
            }
            y += 1f + gap;

            float actualBodyH = hintRect.y - gap - y;
            if (text.Length > 0 && actualBodyH >= 18f)
            {
                DrawBodyText(new Rect(x, y, innerW, actualBodyH), textH > actualBodyH);
            }

            if (repaint && destructive)
            {
                RoadUiStyle.DrawBox(hintRect, RoadUiStyle.WithAlpha(Danger, 0.14f), RoadUiStyle.WithAlpha(Danger, 0.45f));
            }
            DrawWrappedText(new Rect(hintRect.x + 8f, hintRect.y + 4f, Mathf.Max(40f, hintRect.width - 16f), Mathf.Max(16f, hintRect.height - 8f)),
                hint, destructive ? Danger : RoadUiStyle.WithAlpha(Bone, 0.72f), GameFont.Small);

            DrawButtons(btnRect, backNeed, acceptNeed, btnH, btnGap, stackButtons);
        }

        //绘制正文内容，超出可用高度时自动切换为滚动视图。
        private void DrawBodyText(Rect bodyRect, bool needScroll)
        {
            Color bodyColor = RoadUiStyle.WithAlpha(Bone, 0.92f);
            if (!needScroll)
            {
                DrawWrappedText(bodyRect, text, bodyColor, GameFont.Small);
                return;
            }
            float viewW = Mathf.Max(60f, bodyRect.width - 18f);
            float viewH = Mathf.Max(bodyRect.height, RoadUiStyle.CalcHeight(text, viewW, GameFont.Small) + 6f);
            Rect viewRect = new Rect(0f, 0f, viewW, viewH);
            GUI.color = Color.white;
            Widgets.BeginScrollView(bodyRect, ref bodyScroll, viewRect);
            try
            {
                DrawWrappedText(new Rect(0f, 0f, viewW, viewH), text, bodyColor, GameFont.Small);
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        //绘制返回与确认按钮，并为危险操作叠加警示高亮框。
        private void DrawButtons(Rect rowRect, float backNeed, float acceptNeed, float btnH, float btnGap, bool stackButtons)
        {
            Rect backRect;
            Rect confirmRect;
            if (stackButtons)
            {
                backRect = new Rect(rowRect.x, rowRect.y, rowRect.width, btnH);
                confirmRect = new Rect(rowRect.x, rowRect.y + btnH + btnGap, rowRect.width, btnH);
            }
            else
            {
                float backW = Mathf.Min(backNeed, rowRect.width * 0.42f);
                float acceptW = Mathf.Min(Mathf.Max(acceptNeed, backW), rowRect.width - btnGap - backW);
                confirmRect = new Rect(rowRect.xMax - acceptW, rowRect.y, acceptW, btnH);
                backRect = new Rect(confirmRect.x - btnGap - backW, rowRect.y, backW, btnH);
            }

            GUI.color = Color.white;
            if (RoadControlSkin.Button(backRect, null, RoadText.Get("Ningsha_Road_DecisionWindow_03"), !decided, false))
            {
                Finish(false);
            }

            GUI.color = Color.white;
            if (RoadControlSkin.Button(confirmRect, null, acceptLabel, !decided, true, destructive ? Danger : NingshaPalette.Jade))
            {
                Finish(true);
            }
        }

        //先关闭本次确认再交给局面处理，连点或键鼠同时释放只会执行一次。
        private void Finish(bool accepted)
        {
            if (decided) return;
            decided = true;
            Close(false);
            if (accepted) confirm();
        }

        //按古道界面统一字体和行高绘制可换行的正文。
        private static void DrawWrappedText(Rect rect, string content, Color color, GameFont font) =>
            RoadUiStyle.DrawLabel(rect, content, color, font, TextAnchor.UpperLeft, true);
    }
}
