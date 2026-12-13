using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//十面双骰投掷剧场，以手工定帧的两枚模型呈现十位、个位和关卡检定结果。
internal static class RoadDiceTheatre
{
    private static readonly Color SkyDeep = new(0.098f, 0.169f, 0.196f);
    private static readonly Color RockDark = new(0.149f, 0.114f, 0.098f);
    private static readonly Color RockDeep = new(0.102f, 0.082f, 0.075f);
    private static readonly Color Gold = new(0.804f, 0.635f, 0.404f);
    private static readonly Color GoldDim = new(0.545f, 0.435f, 0.302f);
    private static readonly Color Bone = new(0.945f, 0.875f, 0.749f);
    private static readonly Color BoneDim = new(0.745f, 0.678f, 0.573f);
    private static readonly Color Jade = new(0.439f, 0.725f, 0.651f);
    private static readonly Color Erosion = new(0.690f, 0.506f, 0.671f);
    private static readonly Color Amber = new(0.761f, 0.545f, 0.357f);

    private static readonly string[] TierNames = { RoadText.Get("Ningsha_Editor_EditorPresentation_08"), RoadText.Get("Ningsha_Editor_EditorPresentation_06"), RoadText.Get("Ningsha_Editor_EditorPresentation_05"), RoadText.Get("Ningsha_Editor_EditorPresentation_07") };
    private static readonly Color[] TierColors = { Erosion, Amber, Gold, Jade };

    private const float LandA = RoadDiceMesh.FirstImpact;
    private const float LandB = RoadDiceMesh.SecondImpact;
    private const float RevealStart = RoadDiceMesh.Reveal;

    private static bool impactAPlayed;
    private static bool impactBPlayed;
    private static bool soundStarted;
    private static int lastSoundFrame = -1;

    //退出或重入检定阶段时重置落点音效状态。
    public static void Reset()
    {
        impactAPlayed = false;
        impactBPlayed = false;
        soundStarted = false;
        lastSoundFrame = -1;
    }

    //按传入计时与当前骰面规则绘制双十面骰投掷轨迹、落定读数与四档概率标尺。
    public static void Draw(Rect body, int value, RoadDiceRules rules, float elapsed, ref Vector2 scroll)
    {
        Color prevColor = GUI.color;
        GameFont prevFont = Text.Font;
        TextAnchor prevAnchor = Text.Anchor;
        bool prevWrap = Text.WordWrap;
        try
        {
            float t = Mathf.Max(0f, elapsed);
            bool narrow = body.width < 460f;
            float labelH = RoadUiStyle.LineHeight(GameFont.Small) + 2f;
            float pctH = RoadUiStyle.LineHeight(GameFont.Tiny) + 2f;
            float cellH = Mathf.Max(narrow ? 42f : 50f, labelH + pctH + 10f);
            float scaleH = 28f + (narrow ? cellH * 2f + 8f : cellH);
            float stageH = Mathf.Clamp(body.height - (scaleH + 102f), 168f, 410f);
            float contentH = stageH + 10f + 42f + 16f + scaleH + 18f;
            bool needScroll = contentH > body.height;
            float availW = needScroll ? Mathf.Max(1f, body.width - 18f) : body.width;
            if (needScroll)
            {
                scroll.y = Mathf.Clamp(scroll.y, 0f, Mathf.Max(0f, contentH - body.height));
                Widgets.BeginScrollView(body, ref scroll, new Rect(0f, 0f, availW, contentH));
            }
            else
                Widgets.BeginGroup(body);
            try
            {
                if (Event.current.type != EventType.Repaint) return;
                UpdateImpactAudio(t);
                float stageW = Mathf.Min(Mathf.Max(1f, availW - 12f), 940f);
                float leftX = (availW - stageW) * 0.5f;
                float topY = needScroll ? 8f : Mathf.Max(8f, (body.height - contentH) * 0.46f);
                float reveal = Mathf.Clamp01((t - RevealStart) / 0.22f);
                int tier = rules.Tier(value);
                Color activeTint = Color.Lerp(Gold, TierColors[tier], reveal);
                Rect stageRect = new(leftX, topY, stageW, stageH);
                DrawStageBackdrop(stageRect, reveal, activeTint);
                RoadDiceMesh.Draw(stageRect, value / 10, value % 10, t);
                float captionY = stageRect.yMax - 24f;
                RoadUiStyle.DrawLabel(new Rect(stageRect.x + stageW * 0.32f - 40f, captionY, 80f, 24f), RoadText.Get("Ningsha_Dice_DiceTheatre_01"), BoneDim, GameFont.Small, TextAnchor.MiddleCenter);
                RoadUiStyle.DrawLabel(new Rect(stageRect.x + stageW * 0.68f - 40f, captionY, 80f, 24f), RoadText.Get("Ningsha_Dice_DiceTheatre_02"), BoneDim, GameFont.Small, TextAnchor.MiddleCenter);
                Rect plaqueRect = new(leftX, stageRect.yMax + 10f, stageW, 42f);
                DrawResultPlaque(plaqueRect, value, tier, t >= RevealStart, reveal, activeTint);
                DrawTierScale(new Rect(leftX, plaqueRect.yMax + 16f, stageW, scaleH), value, tier, rules, t, reveal, activeTint, narrow, cellH, labelH, pctH);
            }
            finally
            {
                if (needScroll) Widgets.EndScrollView(); else Widgets.EndGroup();
            }
        }
        finally
        {
            GUI.color = prevColor;
            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
            Text.WordWrap = prevWrap;
        }
    }

    //仅在首次真实跨越两处落点时各触发一次落桌音效，同帧绝不重复。
    private static void UpdateImpactAudio(float t)
    {
        if (!soundStarted)
        {
            impactAPlayed = t >= LandA;
            impactBPlayed = t >= LandB;
            soundStarted = true;
            return;
        }
        int frame = Time.frameCount;
        if (!impactAPlayed && t >= LandA && frame != lastSoundFrame)
        {
            impactAPlayed = true;
            lastSoundFrame = frame;
            RoadAudio.Play(RoadCue.Impact);
        }
        else if (!impactBPlayed && t >= LandB && frame != lastSoundFrame)
        {
            impactBPlayed = true;
            lastSoundFrame = frame;
            RoadAudio.Play(RoadCue.Impact);
        }
    }

    //投掷台的地面辉光与刻线共享落地位置。
    private static void DrawStageBackdrop(Rect rect, float reveal, Color activeTint)
    {
        Vector2 c = new(rect.center.x, rect.yMax - rect.height * 0.34f);
        Texture2D halo = RoadVisuals.GetIcon("UI/Rogue/Atlas/Halo");
        if (halo != null)
        {
            float hs = Mathf.Min(rect.width * 0.62f, rect.height * 1.15f);
            GUI.color = RoadUiStyle.WithAlpha(Color.Lerp(SkyDeep, activeTint, 0.35f + reveal * 0.4f), 0.24f + reveal * 0.14f);
            GUI.DrawTexture(new Rect(c.x - hs * 0.5f, c.y - hs * 0.5f, hs, hs), halo, ScaleMode.ScaleToFit);
            GUI.color = Color.white;
        }
        RoadAtmosphere.Bloom(c, rect.height * 0.56f, Color.Lerp(Gold, activeTint, reveal), 0.16f + reveal * 0.16f);
        float railY = rect.yMax - 12f;
        Widgets.DrawBoxSolid(new Rect(rect.x + 24f, railY, rect.width - 48f, 1f), RoadUiStyle.WithAlpha(GoldDim, 0.55f));
        Widgets.DrawBoxSolid(new Rect(rect.center.x - 1f, railY, 2f, 16f), RoadUiStyle.WithAlpha(activeTint, 0.55f + reveal * 0.35f));
    }

    //待第二枚骰子停稳后显示最终读数与判定。
    private static void DrawResultPlaque(Rect rect, int value, int tier, bool settled, float reveal, Color activeTint)
    {
        float pw = Mathf.Min(rect.width - 16f, 236f);
        Rect box = new(rect.center.x - pw * 0.5f, rect.y + 2f, pw, 38f);
        Widgets.DrawBoxSolid(new Rect(rect.x + 16f, box.center.y, Mathf.Max(0f, box.x - rect.x - 24f), 1f), RoadUiStyle.WithAlpha(GoldDim, 0.45f));
        Widgets.DrawBoxSolid(new Rect(box.xMax + 8f, box.center.y, Mathf.Max(0f, rect.xMax - box.xMax - 24f), 1f), RoadUiStyle.WithAlpha(GoldDim, 0.45f));
        RoadUiStyle.DrawBox(box, RoadUiStyle.WithAlpha(RockDark, 0.95f), RoadUiStyle.WithAlpha(settled ? activeTint : GoldDim, 0.85f), settled ? 1.5f : 1f);
        if (!settled)
        {
            RoadUiStyle.DrawLabel(box, "· ·", BoneDim, GameFont.Medium, TextAnchor.MiddleCenter, false);
            return;
        }
        RoadAtmosphere.Bloom(box.center, 46f, activeTint, 0.18f * reveal);
        string label = value.ToString("00") + "  ·  " + TierNames[tier];
        RoadUiStyle.DrawLabel(box, label, Color.Lerp(BoneDim, Bone, reveal), GameFont.Medium, TextAnchor.MiddleCenter, false);
    }

    //按当前骰面规则绘制四档概率标尺与游标指针，零概率档不绘制色段。
    private static void DrawTierScale(Rect rect, int value, int tier, RoadDiceRules rules, float t, float reveal,
        Color activeTint, bool narrow, float cellH, float labelH, float pctH)
    {
        Rect track = new(rect.x + 12f, rect.y + 10f, rect.width - 24f, 6f);
        RoadUiStyle.DrawBox(track, RoadUiStyle.WithAlpha(RockDeep, 0.95f), RoadUiStyle.WithAlpha(GoldDim, 0.65f), 1f);
        for (int i = 0; i < TierColors.Length; i++)
        {
            if (rules.Chance(i) <= 0) continue;
            float start = track.x + track.width * (rules.Start(i) / 100f);
            float end = track.x + track.width * (rules.Start(i + 1) / 100f);
            float width = end - start;
            if (width > 0f)
                Widgets.DrawBoxSolid(new Rect(start, track.y + 1f, width, track.height - 2f), RoadUiStyle.WithAlpha(TierColors[i], 0.45f));
        }
        for (int i = 0; i <= 20; i++)
        {
            float tx = track.x + track.width * (i / 20f);
            Widgets.DrawBoxSolid(new Rect(tx, track.y - 2f, 1f, 10f), RoadUiStyle.WithAlpha(GoldDim, 0.45f));
        }
        int lastBound = -1;
        for (int i = 0; i <= 4; i++)
        {
            int bound = Mathf.Clamp(rules.Start(i), 0, 100);
            if (bound == lastBound) continue;
            lastBound = bound;
            float tx = track.x + track.width * (bound / 100f);
            Widgets.DrawBoxSolid(new Rect(tx, track.y - 4f, 1f, 14f), RoadUiStyle.WithAlpha(Gold, 0.85f));
        }
        float roam = 0.5f + 0.38f * Mathf.Sin(t * 7.2f) * Mathf.Cos(t * 2.7f);
        float startRoam = 0.5f + 0.38f * Mathf.Sin(RevealStart * 7.2f) * Mathf.Cos(RevealStart * 2.7f);
        float inv = 1f - reveal;
        float norm = t < RevealStart ? roam : Mathf.Lerp(startRoam, (value + 0.5f) / 100f, 1f - inv * inv * inv);
        float cx = track.x + track.width * Mathf.Clamp01(norm);
        if (t >= RevealStart) RoadAtmosphere.Bloom(new Vector2(cx, track.center.y), 22f, activeTint, 0.32f * reveal);
        Widgets.DrawBoxSolid(new Rect(cx - 2f, track.y - 6f, 4f, 18f), t >= RevealStart ? activeTint : Gold);
        Widgets.DrawBoxSolid(new Rect(cx - 5f, track.y - 4f, 10f, 3f), Bone);
        float topY = track.yMax + 12f;
        float gap = 8f;
        int cols = narrow ? 2 : 4;
        float cw = (track.width - gap * (cols - 1)) / cols;
        for (int i = 0; i < 4; i++)
        {
            int col = i % cols, row = i / cols;
            Rect cell = new(track.x + col * (cw + gap), topY + row * (cellH + gap), cw, cellH);
            int chance = rules.Chance(i);
            bool available = chance > 0;
            bool active = available && t >= RevealStart && i == tier;
            Color tint = active ? Color.Lerp(GoldDim, TierColors[i], reveal) : GoldDim;
            float fillAlpha = available ? 0.92f : 0.65f;
            float borderAlpha = active ? 0.95f : (available ? 0.45f : 0.22f);
            RoadUiStyle.DrawBox(cell, RoadUiStyle.WithAlpha(active ? Color.Lerp(RockDark, TierColors[i], 0.16f * reveal) : RockDark, fillAlpha),
                RoadUiStyle.WithAlpha(tint, borderAlpha), active ? 1.5f : 1f);
            if (active) Widgets.DrawBoxSolid(new Rect(cell.x + 1f, cell.y + 1f, cell.width - 2f, 2f), RoadUiStyle.WithAlpha(TierColors[i], 0.92f * reveal));
            Color titleColor = active ? Bone : (available ? BoneDim : RoadUiStyle.WithAlpha(BoneDim, 0.45f));
            Color pctColor = active ? RoadUiStyle.WithAlpha(TierColors[i], 0.95f) : RoadUiStyle.WithAlpha(GoldDim, available ? 0.72f : 0.38f);
            string rangeText = FormatTierRange(rules, i, chance);
            RoadUiStyle.DrawLabel(new Rect(cell.x + 6f, cell.y + 4f, cell.width - 12f, labelH), rangeText + "  " + TierNames[i], titleColor, GameFont.Small, TextAnchor.MiddleCenter, false);
            RoadUiStyle.DrawLabel(new Rect(cell.x + 6f, cell.yMax - pctH - 3f, cell.width - 12f, pctH), chance + "%", pctColor, GameFont.Tiny, TextAnchor.MiddleCenter, false);
        }
    }

    //按当前骰面规则生成区间文本，零概率档不虚构骰面范围。
    private static string FormatTierRange(RoadDiceRules rules, int tier, int chance)
    {
        if (chance <= 0) return "—";
        int start = rules.Start(tier);
        int end = rules.Start(tier + 1) - 1;
        return start == end ? start.ToString("00") : start.ToString("00") + "–" + end.ToString("00");
    }
}
