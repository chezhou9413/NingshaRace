using UnityEngine;
using Verse;
using NingshaRaceLib.UI.Windows;

namespace NingshaRaceLib.Rogue
{
    //承载往昔之路全屏非战斗阶段的沉浸容器，负责底景氛围、顶底铜饰条与视图分发。
    internal sealed class RoadModalWindow : NingshaWindow
    {
        private static readonly Color Rock = new Color(0.149f, 0.114f, 0.098f, 1f);
        private static readonly Color Copper = new Color(0.804f, 0.635f, 0.404f, 1f);
        private static readonly Color Bone = new Color(0.945f, 0.875f, 0.749f, 1f);
        private static readonly Color Turquoise = new Color(0.439f, 0.725f, 0.651f, 1f);
        private static readonly Color Erosion = new Color(0.690f, 0.506f, 0.671f, 1f);
        private static readonly Color Danger = new Color(0.784f, 0.392f, 0.322f, 1f);

        //记录底栏一项的文字、宽度和点击目标。
        private struct FooterItem
        {
            public string Icon, Label, Tooltip, Value;
            public Color Accent; public float Width; public int Kind; public RoadInspectTab Tab;
        }

        private IRoadSession session;
        private RoadPhase paintedPhase;
        private Rect previousBody;
        private int lastScreenWidth, lastScreenHeight;
        private readonly FooterItem[] resItems = new FooterItem[5];
        private int resourceCount;
        private readonly FooterItem[] toolItems = new FooterItem[8];

        //配置为 GameUI 层全屏外壳，保留 ESC 菜单与上层对话框优先显示。
        public RoadModalWindow(IRoadSession session)
        {
            this.session = session;
            layer = WindowLayer.GameUI;
            closeOnCancel = closeOnAccept = closeOnClickedOutside = false;
            forceCatchAcceptAndCancelEventEvenIfUnfocused = true;
            absorbInputAroundWindow = preventCameraMotion = onlyOneOfTypeAllowed = true;
            forcePause = true;
            drawShadow = false;
        }

        //始终贴合当前缩放后的全屏尺寸。
        public override Vector2 InitialSize => new Vector2(Verse.UI.screenWidth, Verse.UI.screenHeight);
        //更新当前绑定的本局接口。
        public void Bind(IRoadSession game) { session = game; }
        //初始化窗口边界使其严格贴满屏幕。
        protected override void SetInitialSizeAndPosition() { SyncScreenRect(); }
        //分辨率或 UI 缩放变化时即时同步贴屏边界。
        public override void WindowOnGUI() { SyncScreenRect(); base.WindowOnGUI(); }
        //将主窗口收到的 Esc 转交给原版可存档系统菜单。
        public override void OnCancelKeyPressed()
        {
            if (Find.WindowStack.WindowOfType<Dialog_RoadNode>() is { } detail) detail.Close();
            else RoadPresentation.OpenGameMenu();
            Event.current?.Use();
        }
        //关闭时通知展示协调器清理窗口引用。
        public override void PostClose() { base.PostClose(); RoadPresentation.NotifyClosed(this); }

        //绘制全屏底景、顶部题名、主阶段内容、底部资源工具条、转场与轻提示。
        public override void DoWindowContents(Rect inRect)
        {
            if (session == null || session.Phase is RoadPhase.Idle or RoadPhase.Battle) { Close(false); return; }
            RoadPhase phase = session.Phase;
            Color accent = phase is RoadPhase.Route or RoadPhase.Passage && session is RoadGame run
                ? run.RouteAccent ?? PhaseAccent(phase) : PhaseAccent(phase);
            bool repaint = Event.current != null && Event.current.type == EventType.Repaint;
            bool compact = inRect.width < 760f || inRect.height < 460f;
            float sidePad = Mathf.Clamp(inRect.width * 0.024f, 8f, 28f), headerH = compact ? 38f : 48f;
            float chromeW = Mathf.Min(inRect.width - sidePad * 2f, 1440f), chromeX = (inRect.width - chromeW) * 0.5f;
            using (new RoadGuiScope())
            {
                if (repaint) RoadAtmosphere.DrawScene(inRect, phase);
                DrawHeader(inRect, chromeX, chromeW, headerH, phase, accent, compact, repaint);
                bool showFooter = phase is not (RoadPhase.Depth or RoadPhase.Strategy or RoadPhase.Summary), singleRow = false;
                int toolCount = 0; float toolSum = 0f;
                float footerH = showFooter ? BuildFooter(chromeW, phase, compact, out toolCount, out singleRow, out toolSum) : 0f;
                float vGap = compact ? 4f : 10f;
                float bodyW = phase == RoadPhase.Route ? inRect.width - sidePad * 2f : Mathf.Min(inRect.width - sidePad * 2f, 1240f);
                Rect bodyRect = new Rect((inRect.width - bodyW) * 0.5f, headerH + vGap, bodyW, Mathf.Max(80f, inRect.height - headerH - footerH - vGap * 2f));
                if (repaint)
                {
                    if (paintedPhase != phase && previousBody.width > 0f) RoadSand.Depart(previousBody);
                    paintedPhase = phase;
                    previousBody = RoadSand.ScreenRect(bodyRect);
                }
                if (phase == RoadPhase.Route) RoadMapView.Draw(session, bodyRect);
                else RoadPanels.Draw(session, bodyRect);
                if (showFooter) DrawFooter(new Rect(0f, inRect.height - footerH, inRect.width, footerH), chromeX, chromeW, compact, toolCount, singleRow, toolSum, repaint);
                float pulse = RoadVisuals.GetPhasePulse();
                if (repaint && pulse > 0.001f) RoadAtmosphere.DrawTransition(inRect, Mathf.Clamp01(1f - pulse), accent);
                RoadVisuals.DrawToast(new Rect(0f, headerH, inRect.width, Mathf.Max(40f, inRect.height - headerH - footerH)));
            }
        }

        //绘制顶部凝练题名、层数标签与系统菜单入口。
        private void DrawHeader(Rect inRect, float x, float w, float h, RoadPhase phase, Color accent, bool compact, bool repaint)
        {
            if (repaint)
            {
                Widgets.DrawBoxSolid(new Rect(0f, 0f, inRect.width, h), RoadUiStyle.WithAlpha(Rock, 0.80f));
                Widgets.DrawBoxSolid(new Rect(0f, h, inRect.width, 6f), RoadUiStyle.WithAlpha(Rock, 0.24f));
                Widgets.DrawBoxSolid(new Rect(0f, h - 1f, inRect.width, 1f), RoadUiStyle.WithAlpha(Copper, 0.52f));
                Widgets.DrawBoxSolid(new Rect(x, h - 3f, 18f, 2f), RoadUiStyle.WithAlpha(accent, 0.88f));
                Widgets.DrawBoxSolid(new Rect(x + w - 18f, h - 3f, 18f, 2f), RoadUiStyle.WithAlpha(Copper, 0.65f));
            }
            GameFont btnFont = compact ? GameFont.Tiny : GameFont.Small;
            float btnH = compact ? 25f : 30f, iconSize = compact ? 20f : 26f;
            string menuLabel = compact ? RoadText.Get("Ningsha_Road_ModalWindow_01") : RoadText.Get("Ningsha_Road_ModalWindow_02");
            float menuW = Mathf.Ceil(RoadUiStyle.CalcWidth(menuLabel, btnFont)) + (compact ? 20f : 28f);
            Rect menuRect = new Rect(x + w - menuW, (h - btnH) * 0.5f, menuW, btnH);
            if (RoadUiStyle.DrawButton(menuRect, menuLabel, accent: Copper, tooltip: RoadText.Get("Ningsha_Road_ModalWindow_03"), font: btnFont)) { RoadAudio.Play(RoadCue.Turn); Current.Game.GetComponent<RoadGame>().SystemOptions(); }
            Rect iconRect = new Rect(x, (h - iconSize) * 0.5f, iconSize, iconSize);
            if (repaint) RoadAtmosphere.Bloom(iconRect.center, compact ? 16f : 24f, accent, 0.34f);
            Texture2D icon = RoadVisuals.GetIcon(RoadVisuals.GetPhaseIconPath(phase));
            if (icon != null) RoadUiStyle.DrawIcon(iconRect, icon, Color.white);
            GameFont titleFont = compact ? GameFont.Small : GameFont.Medium;
            string title = RoadVisuals.GetPhaseTitle(session);
            float titleX = iconRect.xMax + (compact ? 7f : 10f);
            float fullTitleW = Mathf.Ceil(RoadUiStyle.CalcWidth(title, titleFont)) + 6f;
            float titleW = Mathf.Min(fullTitleW, Mathf.Max(60f, menuRect.x - titleX - 8f));
            Rect titleRect = new Rect(titleX, 0f, titleW, h);
            RoadUiStyle.DrawLabel(titleRect, title, Bone, font: titleFont, anchor: TextAnchor.MiddleLeft);
            if (fullTitleW > titleW + 1f) TooltipHandler.TipRegion(titleRect, title);
            string meta = string.IsNullOrEmpty(session.LayerName) ? session.Difficulty : (!compact && !string.IsNullOrEmpty(session.Difficulty) ? session.LayerName + " · " + session.Difficulty : session.LayerName);
            float metaX = titleX + titleW + 10f, metaW = menuRect.x - metaX - 10f;
            if (!string.IsNullOrEmpty(meta) && metaW >= 52f)
            {
                if (repaint) Widgets.DrawBoxSolid(new Rect(metaX - 5f, h * 0.28f, 1f, h * 0.44f), RoadUiStyle.WithAlpha(Copper, 0.40f));
                Rect metaRect = new Rect(metaX + 2f, 0f, metaW, h);
                RoadUiStyle.DrawLabel(metaRect, meta, RoadUiStyle.WithAlpha(Copper, 0.92f), font: btnFont, anchor: TextAnchor.MiddleLeft);
                if (!string.IsNullOrWhiteSpace(session.DifficultyHint)) TooltipHandler.TipRegion(metaRect, session.DifficultyHint);
            }
        }

        //装配并测量底部四资源与快捷入口，按可用宽度计算单行或自动折行高度。
        private float BuildFooter(float maxW, RoadPhase phase, bool compact, out int toolCount, out bool singleRow, out float toolSum)
        {
            GameFont font = compact ? GameFont.Tiny : GameFont.Small;
            float gap = compact ? 4f : 7f, rowH = compact ? 25f : 30f, padV = compact ? 5f : 8f, btnPad = compact ? 28f : 38f;
            resourceCount = phase == RoadPhase.Extraction ? 5 : 4;
            var inventory = session.InventorySummary;
            SetResource(0, "soul", compact ? RoadText.Get("Ningsha_HUD_BattleHudCommand_18") : RoadText.Get("Ningsha_HUD_BattleHudCommand_19"), inventory.Soul + "/" + session.MaxSoul, RoadText.Get("Ningsha_Road_ModalWindow_04"), Turquoise, font);
            SetResource(1, "ash", compact ? RoadText.Get("Ningsha_HUD_BattleHudCommand_21") : RoadText.Get("Ningsha_Shop_Merchant_03"), inventory.Ash.ToString(), RoadText.Get("Ningsha_Road_ModalWindow_05"), Copper, font);
            SetResource(2, "reason", compact ? RoadText.Get("Ningsha_Road_ModalWindow_06") : RoadText.Get("Ningsha_HUD_BattleHudCommand_24"), inventory.Reason.ToString(), RoadText.Get("Ningsha_Road_ModalWindow_07"), Bone, font);
            string echoTip = string.IsNullOrWhiteSpace(session.DifficultyHint)
                ? RoadText.Get("Ningsha_HUD_BattleHudCommand_26") + inventory.Echo
                : RoadText.Get("Ningsha_HUD_BattleHudCommand_26") + inventory.Echo + "\n" + session.DifficultyHint;
            SetResource(3, "echo", compact ? RoadText.Get("Ningsha_Road_ModalWindow_08") : RoadText.Get("Ningsha_HUD_BattleHudCommand_28"), inventory.Echo.ToString(), echoTip, Erosion, font);
            if (resourceCount == 5) SetResource(4, "budget", RoadText.Get("Ningsha_Road_ModalWindow_09"), session.Budget.ToString(), RoadText.Get("Ningsha_Road_ModalWindow_10"), Copper, font);
            int team = session.Team.Count, relics = session.RelicCount;
            int inv = inventory.Items, skills = inventory.SkillCopies;
            toolCount = 0;
            if (session.Diver != null)
                SetItem(toolItems, toolCount++, "UI/Rogue/Route", RoadText.Get("Ningsha_Road_ModalWindow_11"), RoadText.Get("Ningsha_Road_ModalWindow_12"), Copper, font, btnPad, 3, RoadInspectTab.Team);
            SetItem(toolItems, toolCount++, "Things/Rogue/RecruitScroll", compact ? RoadText.Get("Ningsha_HUD_BattleHudSquad_06") + team : (RoadText.Get("Ningsha_Road_ModalWindow_13") + " ") + team + "/" + session.TeamLimit, RoadText.Get("Ningsha_Road_ModalWindow_14"), Copper, font, btnPad, 0, RoadInspectTab.Team);
            SetItem(toolItems, toolCount++, "UI/Rogue/Extraction", compact ? RoadText.Get("Ningsha_Road_ModalWindow_15") + inv : (RoadText.Get("Ningsha_HUD_BattleHudControls_09") + " ") + inv, RoadText.Get("Ningsha_Road_ModalWindow_16"), Copper, font, btnPad, 0, RoadInspectTab.Inventory);
            SetItem(toolItems, toolCount++, "Things/Rogue/SandTablet", compact ? RoadText.Get("Ningsha_Road_ModalWindow_17") + skills : (RoadText.Get("Ningsha_HUD_BattleHudControls_10") + " ") + skills, RoadText.Get("Ningsha_Road_ModalWindow_18"), Copper, font, btnPad, 0, RoadInspectTab.Skills);
            SetItem(toolItems, toolCount++, "UI/Rogue/Relic", compact ? RoadText.Get("Ningsha_Road_ModalWindow_19") + relics : (RoadText.Get("Ningsha_HUD_BattleHudControls_14") + " ") + relics, RoadText.Get("Ningsha_Road_ModalWindow_20"), Erosion, font, btnPad, 0, RoadInspectTab.Relics);
            SetItem(toolItems, toolCount++, "UI/Rogue/Strategy", compact ? RoadText.Get("Ningsha_Road_ModalWindow_21") : RoadText.Get("Ningsha_HUD_BattleHudControls_16"), string.IsNullOrEmpty(session.Strategy) ? RoadText.Get("Ningsha_Road_ModalWindow_22") : RoadText.Get("Ningsha_Road_InspectViews_35") + session.Strategy, Copper, font, btnPad, 0, RoadInspectTab.Strategy);
            if (phase == RoadPhase.Route) SetItem(toolItems, toolCount++, "Things/Rogue/RecruitScroll", (RoadText.Get("Ningsha_Road_ModalWindow_23") + " ") + Mathf.Max(0, team - 1) + " / +" + Mathf.Max(0, session.TeamLimit - team), RoadText.Get("Ningsha_Road_ModalWindow_24"), Turquoise, font, btnPad, 1, RoadInspectTab.Team);
            if (RoadPresentation.CanEmergencyExit(phase)) SetItem(toolItems, toolCount++, "UI/Rogue/Gate", compact ? RoadText.Get("Ningsha_Road_ModalWindow_25") : RoadText.Get("Ningsha_HUD_BattleHudControls_20"), RoadText.Get("Ningsha_Road_ModalWindow_26"), Danger, font, btnPad, 2, RoadInspectTab.Team);
            float resSum = SumWidth(resItems, resourceCount, gap);
            toolSum = SumWidth(toolItems, toolCount, gap);
            singleRow = resSum + 16f + toolSum <= maxW;
            if (singleRow) return rowH + padV * 2f;
            int rows = CountRows(resItems, resourceCount, maxW, gap) + CountRows(toolItems, toolCount, maxW, gap);
            return padV * 2f + rows * rowH + (rows - 2) * gap + (compact ? 5f : 7f);
        }

        //绘制底部四项资源铭牌与快捷工具条。
        private void DrawFooter(Rect area, float x, float w, bool compact, int toolCount, bool singleRow, float toolSum, bool repaint)
        {
            if (repaint) { Widgets.DrawBoxSolid(area, RoadUiStyle.WithAlpha(Rock, 0.84f)); Widgets.DrawBoxSolid(new Rect(0f, area.y - 6f, area.width, 6f), RoadUiStyle.WithAlpha(Rock, 0.24f)); Widgets.DrawBoxSolid(new Rect(0f, area.y, area.width, 1f), RoadUiStyle.WithAlpha(Copper, 0.48f)); }
            GameFont font = compact ? GameFont.Tiny : GameFont.Small;
            float gap = compact ? 4f : 7f, rowH = compact ? 25f : 30f, padV = compact ? 5f : 8f;
            float cx = x, cy = area.y + padV;
            for (int i = 0; i < resourceCount; i++)
            {
                FooterItem it = resItems[i];
                if (!singleRow && cx > x && cx + it.Width > x + w) { cx = x; cy += rowH + gap; }
                Rect r = new Rect(cx, cy, Mathf.Min(it.Width, w), rowH);
                float? soulFill = i == 0 && session.MaxSoul > 0 ? (float)session.InventorySummary.Soul / session.MaxSoul : null;
                RoadVisuals.DrawResourceChip(r, it.Icon, it.Label, it.Value, it.Accent, it.Tooltip, soulFill);
                cx += r.width + gap;
            }
            if (singleRow) { cx = x + w - toolSum; if (repaint) Widgets.DrawBoxSolid(new Rect(cx - 9f, cy + 4f, 1f, rowH - 8f), RoadUiStyle.WithAlpha(Copper, 0.35f)); }
            else { float sep = compact ? 5f : 7f; if (repaint) Widgets.DrawBoxSolid(new Rect(x, cy + rowH + sep * 0.5f, w, 1f), RoadUiStyle.WithAlpha(Copper, 0.22f)); cx = x; cy += rowH + sep; }
            for (int i = 0; i < toolCount; i++)
            {
                FooterItem it = toolItems[i];
                if (!singleRow && cx > x && cx + it.Width > x + w) { cx = x; cy += rowH + gap; }
                Rect r = new Rect(cx, cy, Mathf.Min(it.Width, w), rowH);
                if (RoadUiStyle.DrawIconButton(r, RoadVisuals.GetIcon(it.Icon), it.Label, accent: it.Accent, tooltip: it.Tooltip, font: font))
                {
                    if (it.Kind == 0) RoadPresentation.OpenInspector(session, it.Tab);
                    else if (it.Kind == 1) session.OpenRecruit();
                    else if (it.Kind == 3) RoadPresentation.OpenPawnInfo(session.Diver);
                    else RoadPresentation.OpenConfirmExit(session);
                }
                cx += r.width + gap;
            }
        }

        //填充底栏条目并测量宽度。
        private static void SetItem(FooterItem[] buf, int idx, string icon, string label, string tip, Color accent, GameFont font, float pad, int kind, RoadInspectTab tab) => buf[idx] = new FooterItem { Icon = icon, Label = label, Tooltip = tip, Accent = accent, Width = Mathf.Ceil(RoadUiStyle.CalcWidth(label, font)) + pad, Kind = kind, Tab = tab };
        //计算条目单行总宽。
        private static float SumWidth(FooterItem[] buf, int count, float gap) { float s = count > 1 ? gap * (count - 1) : 0f; for (int i = 0; i < count; i++) s += buf[i].Width; return s; }
        //按可用宽度统计折行行数。
        private static int CountRows(FooterItem[] buf, int count, float maxW, float gap) { int rows = 1; float cx = 0f; for (int i = 0; i < count; i++) { float iw = buf[i].Width; if (cx > 0f && cx + iw > maxW) { rows++; cx = 0f; } cx += Mathf.Min(iw, maxW) + gap; } return rows; }
        //按实际文字测量资源铭牌，增减和光效由共享资源栏绘制。
        private void SetResource(int index, string key, string label, string value, string tooltip, Color accent, GameFont font)
        {
            resItems[index] = new FooterItem { Icon = key, Label = label, Value = value, Tooltip = tooltip, Accent = accent,
                Width = Mathf.Max(62f, RoadUiStyle.CalcWidth(label, font) + RoadUiStyle.CalcWidth(value, GameFont.Small) + 26f) };
        }
        //在分辨率或缩放变化后对齐全屏坐标。
        private void SyncScreenRect() { int w = Verse.UI.screenWidth, h = Verse.UI.screenHeight; if (w == lastScreenWidth && h == lastScreenHeight && Mathf.Approximately(windowRect.x, 0f) && Mathf.Approximately(windowRect.y, 0f) && Mathf.Approximately(windowRect.width, w) && Mathf.Approximately(windowRect.height, h)) return; lastScreenWidth = w; lastScreenHeight = h; windowRect = new Rect(0f, 0f, w, h); }
        //按阶段语义返回风蚀铜星图主题强调色。
        private static Color PhaseAccent(RoadPhase phase) => phase is RoadPhase.Route or RoadPhase.Passage ? Erosion
            : (phase is RoadPhase.Spring or RoadPhase.Recruit or RoadPhase.Extraction ? Turquoise : (phase == RoadPhase.Battle ? Danger : Copper));
    }
}
