using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//只绘制当前实例的首领，血条及蓄力预警与暂停时钟同步。
internal static class RoadBossHud
{
    //限制中央横幅的宽度并用原版文字高度确定行高。
    internal static void Draw(RoadGame game, Pawn pawn)
    {
        if (Event.current.type != EventType.Repaint || Find.CurrentMap != pawn.Map) return;
        float w = Mathf.Min(520f, Verse.UI.screenWidth * .48f);
        float h = RoadUiStyle.LineHeight(GameFont.Small) + 12f;
        var rect = new Rect((Verse.UI.screenWidth - w) * .5f, Verse.UI.screenHeight * .19f, w, h);
        float hp = pawn.health.summaryHealth.SummaryHealthPercent;
        Widgets.DrawBoxSolid(rect, new Color(.11f, .06f, .05f, .94f));
        var fill = rect.ContractedBy(2f);
        fill.width *= hp;
        Widgets.DrawBoxSolid(fill, new Color(.61f, .16f, .11f));
        RoadUiStyle.DrawLabel(rect, game.ActiveNode.label + "  " + hp.ToStringPercent(), Color.white, anchor: TextAnchor.MiddleCenter);
        if (game.FieldAge < 180)
        {
            float banner = RoadUiStyle.LineHeight(GameFont.Medium) + 22f;
            var title = new Rect(rect.x, Verse.UI.screenHeight * .39f, w, banner);
            Widgets.DrawBoxSolid(title, new Color(.1f,.06f,.03f,.72f));
            RoadUiStyle.DrawLabel(title, game.ActiveNode.label, Color.white, GameFont.Medium, TextAnchor.MiddleCenter);
        }
    }
}
