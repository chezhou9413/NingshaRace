using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//在死亡通知中保管实物，使尸体被摧毁后仍可结算或复苏原装备。
public sealed class Hediff_RoadSoul : Hediff, IThingHolder
{
    private ThingOwner<Thing> held;
    private List<Thing> equipped = new();
    private List<Thing> worn = new();
    private List<Apparel> locked = new();
    private List<Apparel> forced = new();
    private int deathMapId = -1;
    private IntVec3 deathCell = IntVec3.Invalid;
    public IThingHolder ParentHolder => pawn;

    //死亡物品的持有人是这个随潜入者保存的状态。
    public Hediff_RoadSoul() => held = new ThingOwner<Thing>(this);

    //供结算和存档遍历实际保存的实物。
    public ThingOwner GetDirectlyHeldThings() => held;

    //向引擎公开死亡前携带的嵌套容器。
    public void GetChildHolders(List<IThingHolder> children) => ThingOwnerUtility.AppendThingHoldersFromThings(children, held);

    //尸体消失时仅向发生死亡的地图提供复苏位置。
    internal IntVec3 DeathCellOn(Map map) =>
        deathMapId == map.uniqueID && deathCell.InBounds(map) ? deathCell : IntVec3.Invalid;

    //原版在生成尸体、脱装和移除搬运组件之前调用此钩子。
    public override void Notify_PawnKilled()
    {
        var map = pawn.MapHeld ?? pawn.prevMap;
        deathMapId = map?.uniqueID ?? -1;
        deathCell = map == null ? IntVec3.Invalid : pawn.PositionHeld;
        foreach (var apparel in pawn.apparel.WornApparel)
        {
            if (pawn.apparel.IsLocked(apparel)) locked.Add(apparel);
            if (pawn.outfits?.forcedHandler.IsForced(apparel) == true) forced.Add(apparel);
        }
        equipped.AddRange(pawn.equipment.AllEquipmentListForReading);
        worn.AddRange(pawn.apparel.WornApparel);
        foreach (var owner in new ThingOwner[] { pawn.equipment.GetDirectlyHeldThings(), pawn.apparel.GetDirectlyHeldThings(),
            pawn.inventory.innerContainer, pawn.carryTracker?.innerContainer })
        {
            if (owner == null) continue;
            foreach (var item in owner.ToList())
            {
                if (item is Pawn || item is Corpse) continue;
                if (!owner.TryTransferToContainer(item, held, false))
                    throw new System.InvalidOperationException("无法保管潜入者的 " + item.LabelCap);
            }
        }
    }

    //复苏后把物品还到原槽位并恢复服装的锁定标记。
    internal void RestoreGear()
    {
        foreach (var item in held.ToList())
        {
            var owner = equipped.Contains(item) ? pawn.equipment.GetDirectlyHeldThings() :
                worn.Contains(item) ? pawn.apparel.GetDirectlyHeldThings() : pawn.inventory.innerContainer;
            if (!held.TryTransferToContainer(item, owner, false))
                throw new System.InvalidOperationException("无法恢复潜入者的 " + item.LabelCap);
            if (item is not Apparel garment) continue;
            if (locked.Contains(garment)) pawn.apparel.Lock(garment);
            if (forced.Contains(garment)) pawn.outfits?.forcedHandler.SetForced(garment, true);
        }
        equipped.Clear();
        worn.Clear();
        locked.Clear();
        forced.Clear();
        deathMapId = -1;
        deathCell = IntVec3.Invalid;
    }

    //物品深存一次，装备部位、服装标记使用引用。
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref held, "deepDiveDeathGear", this);
        Scribe_Collections.Look(ref equipped, "deepDiveWeapons", LookMode.Reference);
        Scribe_Collections.Look(ref worn, "deepDiveApparel", LookMode.Reference);
        Scribe_Collections.Look(ref locked, "deepDiveLocks", LookMode.Reference);
        Scribe_Collections.Look(ref forced, "deepDiveForced", LookMode.Reference);
        Scribe_Values.Look(ref deathMapId, "deepDiveDeathMap", -1);
        Scribe_Values.Look(ref deathCell, "deepDiveDeathCell", IntVec3.Invalid);
    }
}
