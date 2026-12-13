using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue
{
    //往昔之路全屏成员档案窗，在模式视觉壳内保留原版信息卡分签、搜索与内层卡能力。
    internal sealed partial class RoadPawnDossier : Dialog_InfoCard
    {
        private static readonly Color DarkRock = new Color(0.149f, 0.114f, 0.098f, 1f);
        private static readonly Color Slate = new Color(0.134f, 0.129f, 0.125f, 1f);
        private static readonly Color Copper = new Color(0.804f, 0.635f, 0.404f, 1f);
        private static readonly Color Bone = new Color(0.945f, 0.875f, 0.749f, 1f);
        private static readonly Color Turquoise = new Color(0.439f, 0.725f, 0.651f, 1f);
        private static readonly Color Erosion = new Color(0.690f, 0.506f, 0.671f, 1f);
        private static readonly Color Danger = new Color(0.784f, 0.392f, 0.322f, 1f);

        private readonly IRoadSession session;
        private readonly Pawn targetPawn;
        private readonly List<InfoCardTab> visibleTabs = new List<InfoCardTab>(5);
        private readonly List<Rect> tabRects = new List<Rect>(5);
        private readonly StringBuilder metaBuilder = new StringBuilder(64);
        private InfoCardTab activeTab = InfoCardTab.Stats;
        private readonly System.Action updateFilter = StatsReportUtility.Notify_QuickSearchChanged;
        private Vector2 cardScroll;

        //初始化全屏成员档案窗并关闭原版背景、标题栏与关闭按钮。
        public RoadPawnDossier(IRoadSession session, Pawn pawn) : base(pawn)
        {
            this.session = session;
            targetPawn = pawn;
            layer = WindowLayer.Dialog;
            doWindowBackground = false;
            doCloseButton = false;
            doCloseX = false;
            drawShadow = false;
            draggable = false;
            resizeable = false;
            closeOnClickedOutside = false;
            closeOnCancel = true;
            closeOnAccept = false;
            forceCatchAcceptAndCancelEventEvenIfUnfocused = true;
            absorbInputAroundWindow = true;
            preventCameraMotion = true;
            forcePause = true;
            onlyOneOfTypeAllowed = true;
            soundAppear = null;
            soundClose = null;
        }

        //始终返回当前缩放后的全屏尺寸。
        public override Vector2 InitialSize => new Vector2(Verse.UI.screenWidth, Verse.UI.screenHeight);

        //全屏模式下由档案壳自行控制安全边距。
        protected override float Margin => 0f;

        //搜索框在古道底板之后绘制，使用同一个原版筛选器。
        public override QuickSearchWidget CommonSearchWidget => null;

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

        //非属性搜索页签时吞掉回车键，防止透传到底层界面。
        public override void OnAcceptKeyPressed()
        {
            if (activeTab != InfoCardTab.Stats)
            {
                Event.current?.Use();
            }
        }

        //关闭后通知展示协调器执行全屏退场衔接。
        public override void PostClose()
        {
            base.PostClose();
            RoadPresentation.NotifyClosed(this);
        }

        //绘制模式全屏氛围底景、成员摘要、交互分签与原版信息卡主体。
        public override void DoWindowContents(Rect inRect)
        {
            RoadPhase phase = session.Phase;
            bool repaint = Event.current != null && Event.current.type == EventType.Repaint;
            bool compact = inRect.width < 820f || inRect.height < 520f;
            float sidePad = Mathf.Clamp(inRect.width * 0.024f, 8f, 28f);
            float headerH = compact ? 38f : 48f;
            float chromeW = Mathf.Min(inRect.width - sidePad * 2f, 1360f);
            float chromeX = (inRect.width - chromeW) * 0.5f;

            RebuildVisibleTabs();

            using (new RoadGuiScope())
            {
                if (repaint)
                {
                    RoadAtmosphere.DrawScene(inRect, phase);
                    Widgets.DrawBoxSolid(inRect, RoadUiStyle.WithAlpha(DarkRock, 0.44f));
                }

                DrawHeader(inRect, chromeX, chromeW, headerH, compact, repaint);

                float gap = compact ? 5f : 10f;
                float bottomPad = compact ? 8f : 16f;
                float y = headerH + gap;

                float bannerH = inRect.height < 360f ? 38f : (compact ? 46f : 66f);
                Rect bannerRect = new Rect(chromeX, y, chromeW, bannerH);
                y = bannerRect.yMax + gap;

                float tabRowH = compact ? 30f : 34f;
                float tabBarH = BuildTabLayout(chromeX, y, chromeW, tabRowH, compact);
                y += tabBarH + (compact ? 4f : 6f);

                float cardPanelH = Mathf.Max(100f, inRect.height - y - bottomPad);
                Rect cardPanelRect = new Rect(chromeX, y, chromeW, cardPanelH);
                float cardPad = compact ? 8f : 14f;
                Rect cardContentRect = new Rect(
                    cardPanelRect.x + cardPad,
                    cardPanelRect.y + cardPad,
                    Mathf.Max(60f, cardPanelRect.width - cardPad * 2f),
                    Mathf.Max(60f, cardPanelRect.height - cardPad * 2f));

                DrawBanner(bannerRect, compact, repaint);
                DrawTabs(cardContentRect);
                DrawCardFrame(cardPanelRect, repaint);
                if (activeTab == InfoCardTab.Stats)
                {
                    Rect search = new(cardContentRect.x, cardContentRect.yMax - QuickSearchSize.y,
                        Mathf.Min(QuickSearchSize.x, cardContentRect.width), QuickSearchSize.y);
                    cardContentRect.yMax = search.y - 6f;
                    base.CommonSearchWidget.OnGUI(search, updateFilter, RoadSand.ClickAtPointer);
                }
                DrawCardBody(cardContentRect);
            }
        }

        //游戏更改界面缩放后重新贴合新尺寸。
        private void SyncScreenRect() => windowRect = new Rect(0f, 0f, Verse.UI.screenWidth, Verse.UI.screenHeight);

        //沿用原版按种族、派系和资料片开放分签的条件。
        private void RebuildVisibleTabs()
        {
            visibleTabs.Clear();
            visibleTabs.Add(InfoCardTab.Stats);
            if (targetPawn.RaceProps.Humanlike) visibleTabs.Add(InfoCardTab.Character);
            visibleTabs.Add(InfoCardTab.Health);
            visibleTabs.Add(InfoCardTab.Records);
            if (ModsConfig.RoyaltyActive && targetPawn.RaceProps.Humanlike && targetPawn.Faction == Faction.OfPlayer &&
                !targetPawn.IsQuestLodger() && targetPawn.royalty != null && PermitsCardUtility.selectedFaction != null)
                visibleTabs.Add(InfoCardTab.Permits);
            if (visibleTabs.Contains(activeTab)) return;
            activeTab = InfoCardTab.Stats;
            SetTab(activeTab);
            cardScroll = Vector2.zero;
        }

        //计算分签按钮流式排布，窄屏时自动换行以防挤压。
        private float BuildTabLayout(float startX, float startY, float maxWidth, float rowHeight, bool compact)
        {
            tabRects.Clear();
            float gap = compact ? 5f : 8f;
            float baseW = compact ? 72f : 108f;
            float cursorX = startX;
            float cursorY = startY;
            int rows = 1;

            for (int i = 0; i < visibleTabs.Count; i++)
            {
                float width = Mathf.Min(maxWidth, Mathf.Max(baseW, RoadUiStyle.CalcWidth(TabLabel(visibleTabs[i]), GameFont.Small) + (compact ? 22f : 34f)));
                if (i > 0 && cursorX + width > startX + maxWidth + 0.5f)
                {
                    cursorX = startX;
                    cursorY += rowHeight + gap;
                    rows++;
                }
                tabRects.Add(new Rect(cursorX, cursorY, width, rowHeight));
                cursorX += width + gap;
            }
            return rows * rowHeight + (rows - 1) * gap;
        }

        //绘制交互分签并在更换分签时触发局部内容退场微光。
        private void DrawTabs(Rect localContentRect)
        {
            for (int i = 0; i < visibleTabs.Count; i++)
            {
                InfoCardTab tab = visibleTabs[i];
                bool selected = tab == activeTab;
                GUI.color = Color.white;
                if (RoadControlSkin.Button(tabRects[i], null, TabLabel(tab), true, selected) && !selected)
                {
                    SwitchTab(tab, localContentRect);
                }
            }
        }

        //切换当前分签并同步原版信息卡状态，仅在更换时播放收光效果。
        private void SwitchTab(InfoCardTab nextTab, Rect localContentRect)
        {
            if (activeTab == nextTab)
            {
                return;
            }
            if (localContentRect.width > 1f && localContentRect.height > 1f)
            {
                RoadSand.Depart(RoadSand.ScreenRect(localContentRect));
            }
            base.CommonSearchWidget?.Unfocus();
            activeTab = nextTab;
            SetTab(nextTab);
            cardScroll = Vector2.zero;
        }

        //保留原生属性、健康、记录与特许交互，窄屏可滚动到完整人物卡。
        private void DrawCardBody(Rect content)
        {
            Vector2 minimum = activeTab switch
            {
                InfoCardTab.Character => CharacterCardUtility.PawnCardSize(targetPawn),
                InfoCardTab.Health => new Vector2(600f, 360f),
                InfoCardTab.Permits => new Vector2(560f, 360f),
                InfoCardTab.Records => new Vector2(460f, 280f),
                _ => new Vector2(520f, 280f)
            };
            Event input = Event.current;
            bool released = input.type == EventType.MouseUp && input.button == 0 && content.Contains(input.mousePosition);
            using (new RoadGuiScope())
            {
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.WordWrap = true;
                if (content.width < minimum.x || content.height < minimum.y)
                {
                    Rect view = new(0f, 0f, Mathf.Max(content.width - 16f, minimum.x), Mathf.Max(content.height - 16f, minimum.y));
                    Widgets.BeginScrollView(content, ref cardScroll, view);
                    try { FillCard(view); }
                    finally { Widgets.EndScrollView(); }
                }
                else FillCard(content);
            }
            if (released && input.type == EventType.Used) RoadSand.ClickAtPointer();
        }

        //沿用原版各分签的本地化名称。
        private static string TabLabel(InfoCardTab tab) => (tab switch
        {
            InfoCardTab.Character => "TabCharacter", InfoCardTab.Health => "TabHealth",
            InfoCardTab.Records => "TabRecords", InfoCardTab.Permits => "TabPermits", _ => "TabStats"
        }).Translate();
    }
}
