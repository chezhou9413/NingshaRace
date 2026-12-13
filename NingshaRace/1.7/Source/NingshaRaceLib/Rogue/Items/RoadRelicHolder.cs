using System.Collections.Generic;
using Verse;

namespace NingshaRaceLib.Rogue;

//独立持有局内遗物，带出时由结算仓移动原物。
public sealed class RoadRelicHolder : IThingHolder, IExposable
{
    public IThingHolder ParentHolder { get; }
    public ThingOwner<Thing> Items;

    //以当前局面作为唯一上级。
    public RoadRelicHolder(RoadGame owner)
    {
        ParentHolder = owner;
        Items = new ThingOwner<Thing>(this);
    }

    //提供给原版物品树。
    public ThingOwner GetDirectlyHeldThings() => Items;
    //枚举实物上的组件容器。
    public void GetChildHolders(List<IThingHolder> children) => ThingOwnerUtility.AppendThingHoldersFromThings(children, Items);
    //每件物品只深存一次。
    public void ExposeData() => Scribe_Deep.Look(ref Items, "items", this);
}
