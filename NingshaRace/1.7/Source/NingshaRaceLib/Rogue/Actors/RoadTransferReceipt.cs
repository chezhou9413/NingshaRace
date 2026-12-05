using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//记录本次开局中变动的物品和服装设置，直到开局成功。
public sealed class RoadTransferReceipt
{
    private readonly List<Action> undo = new();

    //将一个完整的堆或装备移动至目标容器，同时保留还原所需的信息。
    internal void Move(Thing item, ThingOwner destination)
    {
        var previous = item.holdingOwner;
        var worn = previous.Owner as Pawn_ApparelTracker;
        var apparel = item as Apparel;
        bool locked = worn?.IsLocked(apparel) == true;
        bool forced = worn?.pawn.outfits?.forcedHandler.IsForced(apparel) == true;
        if (!previous.TryTransferToContainer(item, destination, canMergeWithExistingStacks: false))
            throw new InvalidOperationException("无法转移 " + item.LabelCap);
        undo.Add(() =>
        {
            if (!item.holdingOwner.TryTransferToContainer(item, previous, canMergeWithExistingStacks: false))
                throw new InvalidOperationException("无法归还 " + item.LabelCap);
            if (locked) worn.Lock(apparel);
            if (forced) worn.pawn.outfits.forcedHandler.SetForced(apparel, true);
        });
        if (destination.Owner is Pawn_ApparelTracker target)
        {
            if (locked) target.Lock(apparel);
            if (forced) target.pawn.outfits?.forcedHandler.SetForced(apparel, true);
        }
    }

    //拆出的超额可塑之魂暂存现实背包，回滚时重新并入同一个原堆。
    internal Thing SplitTo(Thing source, int count, ThingOwner destination)
    {
        var piece = source.SplitOff(count);
        undo.Add(() =>
        {
            piece.holdingOwner?.Remove(piece);
            if (!source.TryAbsorbStack(piece, respectStackLimit: false))
                throw new InvalidOperationException("无法还原 " + source.LabelCap + " 的原有堆叠。");
        });
        if (!destination.TryAdd(piece, canMergeWithExistingStacks: false))
            throw new InvalidOperationException("现实背包无法容纳多余的 " + source.LabelCap);
        return piece;
    }

    //实际进入历史的份额才有本局免费带出资格。
    internal void SetImported(Thing item, bool imported)
    {
        var marker = item.TryGetComp<CompRoadOrigin>();
        bool wasImported = marker.imported;
        marker.imported = imported;
        undo.Add(() => marker.imported = wasImported);
    }

    //从最后一次移动开始恢复容器、穿着标记和来源。
    public void Rollback()
    {
        for (int i = undo.Count - 1; i >= 0; i--)
        {
            undo[i]();
            undo.RemoveAt(i);
        }
    }
}
