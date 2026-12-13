using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Foundation;
using NingshaRaceLib.UI.Windows;

namespace NingshaRaceLib.Rogue
{
    //标识全局信息详情图鉴的五个页签。
    internal enum RoadInspectTab { Team, Inventory, Skills, Relics, Strategy }

    //全屏图鉴式详情窗，提供队伍、背包、技能、遗物与策略的铜印切页浏览。
    internal sealed class RoadInspectWindow : NingshaWindow
    {
        private static readonly Color Sky = new Color(0.098f, 0.169f, 0.196f, 1f);
        private static readonly Color Rock = new Color(0.149f, 0.114f, 0.098f, 1f);
        private static readonly Color Copper = new Color(0.804f, 0.635f, 0.404f, 1f);
        private static readonly Color Bone = new Color(0.945f, 0.875f, 0.749f, 1f);
        private static readonly Color Turquoise = new Color(0.439f, 0.725f, 0.651f, 1f);
        private static readonly Color Erosion = new Color(0.690f, 0.506f, 0.671f, 1f);
        private static readonly string[] TabLabels = { RoadText.Get("Ningsha_HUD_BattleHudSquad_07"), RoadText.Get("Ningsha_HUD_BattleHudControls_09"), RoadText.Get("Ningsha_HUD_BattleHudControls_10"), RoadText.Get("Ningsha_HUD_BattleHudControls_14"), RoadText.Get("Ningsha_HUD_BattleHudControls_16") };
        private static readonly string[] TabIcons = { "Things/Rogue/RecruitScroll", "UI/Rogue/Extraction", "Things/Rogue/SandTablet", "UI/Rogue/Relic", "UI/Rogue/Strategy" };
        private static readonly string[] TabTitles = { RoadText.Get("Ningsha_Road_InspectWindow_01"), RoadText.Get("Ningsha_Road_InspectWindow_02"), RoadText.Get("Ningsha_Road_InspectWindow_03"), RoadText.Get("Ningsha_Road_InspectWindow_04"), RoadText.Get("Ningsha_Road_InspectWindow_05") };

        private IRoadSession session;
        private RoadInspectTab activeTab;
        private Vector2 teamScroll, inventoryScroll, skillsScroll, relicsScroll, strategyScroll;
        private int lastScreenWidth, lastScreenHeight;
        private float openTime, tabSwitchTime;
        private Rect sealFromRect, sealCurrentRect;
        private Rect pageBounds;
        private bool hasSealRect;
        private readonly Rect[] tabRects = new Rect[5];
        private readonly string[] tabBadges = new string[5];

        //创建可 ESC 独立关闭且位于 Dialog 层的全屏详情图鉴。
        public RoadInspectWindow(IRoadSession session, RoadInspectTab initialTab)
        {
            this.session = session;
            activeTab = initialTab;
            layer = WindowLayer.Dialog;
            closeOnCancel = absorbInputAroundWindow = preventCameraMotion = forcePause = onlyOneOfTypeAllowed = true;
            closeOnAccept = closeOnClickedOutside = drawShadow = false;
        }

        //始终贴合当前缩放后的全屏尺寸。
        public override Vector2 InitialSize => new Vector2(Verse.UI.screenWidth, Verse.UI.screenHeight);
        //更新当前本局会话引用。
        public void Bind(IRoadSession game) { session = game; }
        //初始化窗口边界使其严格贴满屏幕。
        protected override void SetInitialSizeAndPosition() { SyncScreenRect(); }
        //屏幕缩放变化时重新同步贴屏尺寸。
        public override void WindowOnGUI() { SyncScreenRect(); base.WindowOnGUI(); }
        //关闭时通知展示协调器清理窗口引用。
        public override void PostClose() { base.PostClose(); RoadPresentation.NotifyClosed(this); }
        //打开图鉴时播放一次切页铜声并初始化显影时间。
        public override void PreOpen() { base.PreOpen(); openTime = tabSwitchTime = Time.realtimeSinceStartup; hasSealRect = false; RoadAudio.Play(RoadCue.Turn); }
        //按 ESC 仅退出当前详情图鉴。
        public override void OnCancelKeyPressed() { if (!closeOnCancel) return; RoadAudio.Play(RoadCue.Turn); Close(false); Event.current?.Use(); }
        //切换当前页签并触发铜印滑动与切页音效。
        public void SelectTab(RoadInspectTab tab)
        {
            if (tab == activeTab) return;
            RoadSand.Depart(pageBounds);
            if (hasSealRect) sealFromRect = sealCurrentRect;
            activeTab = tab;
            tabSwitchTime = Time.realtimeSinceStartup;
            RoadAudio.Play(RoadCue.Turn);
        }

        //绘制全屏场景氛围、顶部返程条、侧栏或换行页签、铜印滑动与内容显现。
        public override void DoWindowContents(Rect inRect)
        {
            if (session == null) return;
            bool repaint = Event.current != null && Event.current.type == EventType.Repaint;
            bool compact = inRect.width < 760f || inRect.height < 460f;
            float sidePad = Mathf.Clamp(inRect.width * 0.024f, 8f, 28f), headerH = compact ? 38f : 48f;
            float frameW = Mathf.Min(inRect.width - sidePad * 2f, 1320f), frameX = (inRect.width - frameW) * 0.5f;
            float now = Time.realtimeSinceStartup;
            Color accent = TabAccent(activeTab);
            var inventory = session.InventorySummary;
            BuildBadges(inventory);
            using (new RoadGuiScope())
            {
                if (repaint) { RoadAtmosphere.DrawScene(inRect, session.Phase); Widgets.DrawBoxSolid(inRect, RoadUiStyle.WithAlpha(Rock, 0.52f)); }
                DrawHeader(inRect, frameX, frameW, headerH, accent, compact, repaint);
                float vPad = compact ? 6f : 14f;
                Rect stage = new Rect(frameX, headerH + vPad, frameW, Mathf.Max(80f, inRect.height - headerH - vPad * 2f));
                bool sidebar = frameW >= 760f;
                Rect navRect, bodyRect;
                if (sidebar)
                {
                    float navW = Mathf.Clamp(frameW * 0.20f, 184f, 224f);
                    navRect = new Rect(stage.x, stage.y, navW, stage.height);
                    bodyRect = new Rect(navRect.xMax + 16f, stage.y, stage.width - navW - 16f, stage.height);
                    LayoutVerticalTabs(navRect);
                }
                else
                {
                    float navH = LayoutHorizontalTabs(stage, compact);
                    navRect = new Rect(stage.x, stage.y, stage.width, navH);
                    bodyRect = new Rect(stage.x, navRect.yMax + 8f, stage.width, Mathf.Max(70f, stage.height - navH - 8f));
                }
                if (repaint) pageBounds = RoadSand.ScreenRect(bodyRect);
                DrawNavAndSeal(navRect, sidebar, compact, accent, now, repaint);
                float rt = Mathf.Clamp01((now - tabSwitchTime) / 0.22f), reveal = 1f - (1f - rt) * (1f - rt) * (1f - rt);
                if (repaint) { Widgets.DrawBoxSolid(bodyRect, RoadUiStyle.WithAlpha(Rock, 0.34f)); Widgets.DrawBoxSolid(new Rect(bodyRect.x, bodyRect.y, bodyRect.width, 1f), RoadUiStyle.WithAlpha(Copper, 0.26f)); }
                float settle = (1f - reveal) * 8f;
                DrawActiveBody(new Rect(bodyRect.x, bodyRect.y + settle, bodyRect.width, Mathf.Max(60f, bodyRect.height - settle)), inventory);
                if (repaint && reveal < 0.999f) { Widgets.DrawBoxSolid(bodyRect, RoadUiStyle.WithAlpha(Rock, (1f - reveal) * 0.56f)); float lw = bodyRect.width * reveal; Widgets.DrawBoxSolid(new Rect(bodyRect.center.x - lw * 0.5f, bodyRect.y, lw, 2f), RoadUiStyle.WithAlpha(accent, 0.85f)); }
                float ot = Mathf.Clamp01((now - openTime) / 0.26f);
                if (repaint && ot < 0.999f) RoadAtmosphere.DrawTransition(inRect, ot, accent);
                RoadVisuals.DrawToast(new Rect(0f, headerH, inRect.width, Mathf.Max(40f, inRect.height - headerH)));
            }
        }

        //绘制顶部图鉴标题与醒目返回按钮。
        private void DrawHeader(Rect inRect, float x, float w, float h, Color accent, bool compact, bool repaint)
        {
            if (repaint) { Widgets.DrawBoxSolid(new Rect(0f, 0f, inRect.width, h), RoadUiStyle.WithAlpha(Rock, 0.82f)); Widgets.DrawBoxSolid(new Rect(0f, h - 1f, inRect.width, 1f), RoadUiStyle.WithAlpha(Copper, 0.50f)); Widgets.DrawBoxSolid(new Rect(x, h - 3f, 20f, 2f), RoadUiStyle.WithAlpha(accent, 0.90f)); }
            GameFont btnFont = compact ? GameFont.Tiny : GameFont.Small;
            float btnH = compact ? 26f : 30f, iconSize = compact ? 20f : 26f;
            string backLabel = compact ? RoadText.Get("Ningsha_Road_DecisionWindow_03") : RoadText.Get("Ningsha_Road_InspectWindow_06");
            float backW = Mathf.Ceil(RoadUiStyle.CalcWidth(backLabel, btnFont)) + (compact ? 22f : 30f);
            Rect backRect = new Rect(x + w - backW, (h - btnH) * 0.5f, backW, btnH);
            if (RoadUiStyle.DrawButton(backRect, backLabel, accent: Turquoise, tooltip: RoadText.Get("Ningsha_Road_InspectWindow_07"), font: btnFont)) { RoadAudio.Play(RoadCue.Turn); Close(false); }
            Rect iconRect = new Rect(x, (h - iconSize) * 0.5f, iconSize, iconSize);
            if (repaint) RoadAtmosphere.Bloom(iconRect.center, compact ? 16f : 24f, accent, 0.34f);
            int idx = Mathf.Clamp((int)activeTab, 0, 4);
            Texture2D icon = RoadVisuals.GetIcon(TabIcons[idx]);
            if (icon != null) RoadUiStyle.DrawIcon(iconRect, icon, Color.white);
            RoadUiStyle.DrawLabel(new Rect(iconRect.xMax + 9f, 0f, Mathf.Max(80f, backRect.x - iconRect.xMax - 18f), h), GetTitle(activeTab), Bone, font: compact ? GameFont.Small : GameFont.Medium, anchor: TextAnchor.MiddleLeft);
        }

        //排布宽屏左侧图鉴竖向页签。
        private void LayoutVerticalTabs(Rect nav) { float y = nav.y + 8f; for (int i = 0; i < 5; i++) { tabRects[i] = new Rect(nav.x + 8f, y, nav.width - 16f, 42f); y += 48f; } }

        //排布窄屏顶部自动换行横向页签并返回占用高度。
        private float LayoutHorizontalTabs(Rect stage, bool compact)
        {
            GameFont font = compact ? GameFont.Tiny : GameFont.Small;
            float rowH = compact ? 26f : 30f, gap = compact ? 4f : 6f, cx = stage.x, cy = stage.y;
            for (int i = 0; i < 5; i++)
            {
                string text = string.IsNullOrEmpty(tabBadges[i]) ? TabLabels[i] : TabLabels[i] + " " + tabBadges[i];
                float tw = Mathf.Min(Mathf.Ceil(RoadUiStyle.CalcWidth(text, font)) + (compact ? 32f : 38f), stage.width);
                if (cx > stage.x && cx + tw > stage.xMax) { cx = stage.x; cy += rowH + gap; }
                tabRects[i] = new Rect(cx, cy, tw, rowH);
                cx += tw + gap;
            }
            return (cy - stage.y) + rowH;
        }

        //绘制侧栏饰纹、实时滑动铜印与五个可交互页签。
        private void DrawNavAndSeal(Rect nav, bool sidebar, bool compact, Color accent, float now, bool repaint)
        {
            if (repaint && sidebar)
            {
                Widgets.DrawBoxSolid(nav, RoadUiStyle.WithAlpha(Rock, 0.56f));
                Widgets.DrawBoxSolid(new Rect(nav.xMax - 1f, nav.y, 1f, nav.height), RoadUiStyle.WithAlpha(Copper, 0.36f));
                Texture2D halo = RoadVisuals.GetIcon("UI/Rogue/Atlas/Halo");
                float remH = nav.yMax - (tabRects[4].yMax + 20f);
                if (halo != null && remH >= 72f) { float sz = Mathf.Min(nav.width * 0.58f, remH - 28f); RoadUiStyle.DrawIcon(new Rect(nav.center.x - sz * 0.5f, nav.yMax - sz - 24f, sz, sz), halo, RoadUiStyle.WithAlpha(Copper, 0.16f)); }
                if (!string.IsNullOrEmpty(session.LayerName) && remH >= 28f) RoadUiStyle.DrawLabel(new Rect(nav.x + 8f, nav.yMax - 24f, nav.width - 16f, 20f), session.LayerName, RoadUiStyle.WithAlpha(Copper, 0.72f), font: GameFont.Tiny, anchor: TextAnchor.MiddleCenter);
            }
            int activeIdx = Mathf.Clamp((int)activeTab, 0, 4);
            Rect target = tabRects[activeIdx];
            if (!hasSealRect) { sealFromRect = sealCurrentRect = target; hasSealRect = true; }
            float st = Mathf.Clamp01((now - tabSwitchTime) / 0.24f), ease = 1f - (1f - st) * (1f - st) * (1f - st);
            sealCurrentRect = LerpRect(sealFromRect, target, ease);
            if (repaint)
            {
                RoadUiStyle.DrawBox(sealCurrentRect, RoadUiStyle.WithAlpha(Sky, 0.68f), RoadUiStyle.WithAlpha(accent, 0.68f));
                Widgets.DrawBoxSolid(sidebar ? new Rect(sealCurrentRect.x, sealCurrentRect.y + 4f, 3.5f, sealCurrentRect.height - 8f) : new Rect(sealCurrentRect.x + 6f, sealCurrentRect.yMax - 2.5f, sealCurrentRect.width - 12f, 2.5f), accent);
                RoadAtmosphere.Bloom(sidebar ? new Vector2(sealCurrentRect.x + 16f, sealCurrentRect.center.y) : sealCurrentRect.center, sidebar ? 28f : 22f, accent, 0.30f);
                if (st < 0.999f) RoadAtmosphere.Burst(target.center, sidebar ? 32f : 24f, st, accent);
            }
            GameFont font = compact ? GameFont.Tiny : GameFont.Small;
            float iconSz = sidebar ? 20f : (compact ? 14f : 16f);
            for (int i = 0; i < 5; i++)
            {
                Rect r = tabRects[i];
                bool active = i == activeIdx;
                bool clicked = RoadControlSkin.Interact(r, 31000 + i, true, out float hv, out bool pressed);
                if (repaint && !active && hv > 0.01f) RoadUiStyle.DrawBox(r, RoadUiStyle.WithAlpha(Copper, hv * 0.14f), RoadUiStyle.WithAlpha(Copper, hv * 0.34f));
                Texture2D tex = RoadVisuals.GetIcon(TabIcons[i]);
                if (tex != null) RoadUiStyle.DrawIcon(new Rect(r.x + (sidebar ? 12f : 7f), r.y + (r.height - iconSz) * 0.5f, iconSz, iconSz), tex, Color.white);
                string text = sidebar || string.IsNullOrEmpty(tabBadges[i]) ? TabLabels[i] : TabLabels[i] + " " + tabBadges[i];
                RoadUiStyle.DrawLabel(new Rect(r.x + (sidebar ? 38f : iconSz + 11f), r.y, r.width - (sidebar ? 46f : iconSz + 14f), r.height), text, active ? Bone : RoadUiStyle.WithAlpha(Bone, 0.72f + hv * 0.24f), font: font, anchor: TextAnchor.MiddleLeft);
                if (sidebar && !string.IsNullOrEmpty(tabBadges[i])) RoadUiStyle.DrawLabel(new Rect(r.x, r.y, r.width - 10f, r.height), tabBadges[i], active ? accent : RoadUiStyle.WithAlpha(Copper, 0.78f), font: GameFont.Tiny, anchor: TextAnchor.MiddleRight);
                RoadControlSkin.DrawFocus(r, active ? accent : Copper, hv, pressed);
                if (clicked && !active) SelectTab((RoadInspectTab)i);
            }
        }

        //汇总五项图鉴计数徽章。
        private void BuildBadges(RoadInventorySummary inventory)
        {
            tabBadges[0] = session.Team.Count + "/" + session.TeamLimit;
            tabBadges[1] = inventory.Items.ToString();
            tabBadges[2] = inventory.SkillCopies.ToString();
            tabBadges[3] = session.RelicCount.ToString();
            tabBadges[4] = "";
        }

        //按现有详情视图入口分发当前页签正文绘制。
        private void DrawActiveBody(Rect body, RoadInventorySummary inventory)
        {
            switch (activeTab)
            {
                case RoadInspectTab.Team: RoadInspectViews.DrawTeamTab(session, body, ref teamScroll); break;
                case RoadInspectTab.Inventory: RoadInspectViews.DrawCardListTab(session.Inventory, body, ref inventoryScroll, RoadText.Get("Ningsha_Road_InspectWindow_08") + inventory.Stacks + (" " + RoadText.Get("Ningsha_Road_InspectWindow_09") + " ") + inventory.Items + (" " + RoadText.Get("Ningsha_Road_InspectWindow_10") + " ") + session.Budget, RoadText.Get("Ningsha_Road_InspectWindow_11"), "UI/Rogue/Extraction", (" " + RoadText.Get("Ningsha_Road_InspectWindow_12")), true); break;
                case RoadInspectTab.Skills: RoadInspectViews.DrawCardListTab(session.Skills, body, ref skillsScroll, (RoadText.Get("Ningsha_Road_InspectWindow_13") + " ") + inventory.SkillKinds + (" " + RoadText.Get("Ningsha_Road_InspectWindow_09") + " ") + inventory.SkillCopies + (" " + RoadText.Get("Ningsha_HUD_BattleHudControls_13")), RoadText.Get("Ningsha_Road_InspectWindow_14"), "UI/Rogue/Strategy", (" " + RoadText.Get("Ningsha_HUD_BattleHudControls_13")), false); break;
                case RoadInspectTab.Relics: RoadInspectViews.DrawCardListTab(session.Relics, body, ref relicsScroll, (RoadText.Get("Ningsha_Road_InspectWindow_15") + " ") + session.RelicCount + (" " + RoadText.Get("Ningsha_Road_InspectWindow_12")), RoadText.Get("Ningsha_Road_InspectWindow_16"), "UI/Rogue/Relic", (" " + RoadText.Get("Ningsha_Road_InspectWindow_12")), false); break;
                case RoadInspectTab.Strategy: RoadInspectViews.DrawStrategyTab(session, body, ref strategyScroll); break;
            }
        }

        //返回页签标题、强调色，并维护铜印矩形插值与贴屏同步。
        private static string GetTitle(RoadInspectTab tab) => (int)tab >= 0 && (int)tab < TabTitles.Length ? TabTitles[(int)tab] : RoadText.Get("Ningsha_Road_InspectWindow_17");
        private static Color TabAccent(RoadInspectTab tab) => tab == RoadInspectTab.Relics ? Erosion : (tab == RoadInspectTab.Skills ? Turquoise : Copper);
        private static Rect LerpRect(Rect a, Rect b, float t) => new Rect(Mathf.Lerp(a.x, b.x, t), Mathf.Lerp(a.y, b.y, t), Mathf.Lerp(a.width, b.width, t), Mathf.Lerp(a.height, b.height, t));
        private void SyncScreenRect() { int w = Verse.UI.screenWidth, h = Verse.UI.screenHeight; if (w == lastScreenWidth && h == lastScreenHeight && Mathf.Approximately(windowRect.x, 0f) && Mathf.Approximately(windowRect.y, 0f) && Mathf.Approximately(windowRect.width, w) && Mathf.Approximately(windowRect.height, h)) return; lastScreenWidth = w; lastScreenHeight = h; windowRect = new Rect(0f, 0f, w, h); hasSealRect = false; }
    }
}
