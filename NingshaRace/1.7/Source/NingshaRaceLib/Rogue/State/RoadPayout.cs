using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace NingshaRaceLib.Rogue;

//暂存玩家已经确认的实物，落地中断后只需继续投放尚未发还的部分。
public sealed class RoadPayout : IThingHolder, IExposable
{
    private readonly RoadGame game;
    private ThingOwner<Thing> contents;
    private List<Thing> staged = new();

    //结算仓随当前游戏一起保存。
    public RoadPayout(RoadGame game)
    {
        this.game = game;
        contents = new ThingOwner<Thing>(this);
    }

    public IThingHolder ParentHolder => game;

    //返回结算期间唯一拥有实物的容器。
    public ThingOwner GetDirectlyHeldThings() => contents;

    //将仍持有内容的物品纳入持有者遍历。
    public void GetChildHolders(List<IThingHolder> children) =>
        ThingOwnerUtility.AppendThingHoldersFromThings(children, contents);

    //完整快照在任何搬运之前验证，某一次转移失败时逆序还原。
    public void Stage(List<(Thing item, int count)> selection)
    {
        var transferred = new List<(Thing item, ThingOwner origin)>();
        try
        {
            foreach (var (item, count) in selection)
            {
                var origin = item.holdingOwner;
                int moved = origin.TryTransferToContainer(item, contents, count, out var stack, false);
                if (moved > 0) transferred.Add((stack, origin));
                if (moved != count) throw new InvalidOperationException(RoadText.Get("Ningsha_Run_Payout_01") + item.LabelCap + "。");
            }
            //只登记本次成功收取的实物，上一局未领取的堆叠留在仓内。
            staged = transferred.Select(entry => entry.item).ToList();
        }
        catch
        {
            for (int i = transferred.Count - 1; i >= 0; i--)
            {
                var (item, origin) = transferred[i];
                if (!contents.TryTransferToContainer(item, origin))
                    throw new InvalidOperationException("无法将" + item.LabelCap + "退回原容器。");
            }
            throw;
        }
    }

    //按原始质量、材质和耐久落在祭坛附近；剩余堆叠随存档保留。
    public bool Deliver(Map map, IntVec3 cell, Building_RoadAltar altar, out bool stored)
    {
        stored = false;
        bool delivered = true;
        foreach (var item in staged)
        {
            if (item.holdingOwner != contents) continue;
            RoadActors.ClearOrigin(item);
            if (map != null && !item.def.destroyOnDrop && contents.TryDrop(item, cell, map, ThingPlaceMode.Near, out Thing _, nearPlaceValidator: pos =>
                    pos.Standable(map) && map.reachability.CanReach(cell, pos, Verse.AI.PathEndMode.OnCell, TraverseParms.For(TraverseMode.NoPassClosedDoors)))) continue;
            if (item.holdingOwner != contents) continue;
            if (map != null && altar is { Spawned: true } && altar.Map == map && altar.StorePayout(item))
            {
                stored = true;
                continue;
            }
            //两种放置方式都失败时，原堆叠仍在结算仓内，无需再次转移。
            delivered = false;
        }
        staged.Clear();
        return delivered;
    }

    //仓内实物独立深存，不与队伍背包重复保存。
    public void ExposeData()
    {
        Scribe_Deep.Look(ref contents, "contents", this);
        Scribe_Collections.Look(ref staged, "staged", LookMode.Reference);
    }
}
