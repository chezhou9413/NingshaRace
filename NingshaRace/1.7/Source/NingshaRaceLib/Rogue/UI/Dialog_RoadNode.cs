using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//只有连通节点可以打开确认窗，关闭不提交节点或掷骰。
internal sealed class Dialog_RoadNode : Window
{
    private readonly IRoadSession game;
    private readonly RoadNodeView node;
    public override Vector2 InitialSize => new(Mathf.Min(540, Verse.UI.screenWidth - 24), Mathf.Min(570, Verse.UI.screenHeight - 24));

    //独立窗口接收取消按键，保持现实暂停。
    internal Dialog_RoadNode(IRoadSession game, RoadNodeView node)
    {
        this.game = game;
        this.node = node;
        forcePause = true;
        absorbInputAroundWindow = true;
        closeOnCancel = closeOnClickedOutside = true;
    }

    //关窗时沿上边缘收光。
    public override void PostClose()
    {
        RoadSand.Depart(windowRect);
        base.PostClose();
    }

    //右键、返回按钮和原版取消键都只关闭详情。
    public override void DoWindowContents(Rect rect)
    {
        var e = Event.current;
        if (game.Phase != RoadPhase.Route || e.type == EventType.MouseDown && e.button == 1)
        {
            if (e.type == EventType.MouseDown) e.Use();
            Close();
            return;
        }
        var art = (game as RoadGame)?.Illustration(node.Id);
        if (!art.NullOrEmpty() && rect.height > 260)
        {
            float height = Mathf.Min(148, rect.height * .32f);
            GUI.DrawTexture(new Rect(0, 0, rect.width, height), RoadVisuals.GetIcon(art), ScaleMode.ScaleToFit);
            rect.yMin += height + 4;
        }
        RoadMapView.DrawDetail(game, rect, node, false, Time.realtimeSinceStartup);
    }
}
