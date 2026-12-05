using System.Collections.Generic;
using System.Linq;
using Verse;

namespace NingshaRaceLib.Rogue;

//搬运原物，并区分随身容器和穿戴在身上的装备。
public static partial class RoadActors
{
    //枚举随身物品和背包内部的实物；搬运的小人不作为战利品。
    public static IEnumerable<Thing> Items(Pawn pawn)
    {
        var owners = new ThingOwner[] { pawn.equipment?.GetDirectlyHeldThings(), pawn.apparel?.GetDirectlyHeldThings(),
            pawn.inventory?.innerContainer, pawn.carryTracker?.innerContainer,
            pawn.health.hediffSet.GetFirstHediff<Hediff_RoadSoul>()?.GetDirectlyHeldThings() };
        foreach (var owner in owners)
        {
            if (owner == null) continue;
            foreach (var item in owner)
                foreach (var nested in SelfAndContents(item)) yield return nested;
        }
    }

    //展开物品自身或组件持有的背包，不打开尸体、巢穴中的角色。
    private static IEnumerable<Thing> SelfAndContents(Thing item)
    {
        if (item is Pawn || item is Corpse) yield break;
        yield return item;
        foreach (var child in Contents(item))
            foreach (var nested in SelfAndContents(child)) yield return nested;
    }

    //读取本级容器内容，供入场和结算分别处理每一层资格。
    private static IEnumerable<Thing> Contents(Thing item)
    {
        if (item is IThingHolder holder && holder.GetDirectlyHeldThings() is { } contents)
            for (int i = 0; i < contents.Count; i++) yield return contents[i];
        if (item is not ThingWithComps withComps) yield break;
        var comps = withComps.AllComps;
        for (int i = 0; i < comps.Count; i++)
        {
            if (comps[i] is not IThingHolder comp || comp.GetDirectlyHeldThings() is not { } owned) continue;
            for (int j = 0; j < owned.Count; j++) yield return owned[j];
        }
    }

    //按佩戴、装备和背包的原位置转移，跨界的容器不能夹带未获准的物品。
    public static RoadTransferReceipt TransferIn(Pawn original, Pawn diver, int soulCapacity)
    {
        var receipt = new RoadTransferReceipt();
        try
        {
            var equipment = original.equipment?.GetDirectlyHeldThings();
            var apparel = original.apparel?.GetDirectlyHeldThings();
            var inventory = original.inventory.innerContainer;
            foreach (var owner in new[] { equipment, apparel, inventory })
            {
                if (owner == null) continue;
                var target = owner == equipment ? diver.equipment.GetDirectlyHeldThings() :
                    owner == apparel ? diver.apparel.GetDirectlyHeldThings() : diver.inventory.innerContainer;
                foreach (var item in owner.ToList())
                    TransferContents(item, false, target, inventory, diver.inventory.innerContainer, receipt);
            }
            foreach (var soul in Items(diver).Where(t => t.def == RoadItems.Soul && IsImported(t)).ToList())
            {
                int keep = System.Math.Min(System.Math.Max(0, soulCapacity), soul.stackCount);
                soulCapacity -= keep;
                if (keep == soul.stackCount) continue;
                if (keep == 0)
                {
                    receipt.Move(soul, inventory);
                    receipt.SetImported(soul, false);
                }
                else
                {
                    var surplus = receipt.SplitTo(soul, soul.stackCount - keep, inventory);
                    receipt.SetImported(surplus, false);
                }
            }
            return receipt;
        }
        catch
        {
            receipt.Rollback();
            throw;
        }
    }

    //容器和内容同向时保持嵌套，方向不同时将内容留在对应一侧的背包。
    private static void TransferContents(Thing item, bool parentEnters, ThingOwner target, ThingOwner home,
        ThingOwner away, RoadTransferReceipt receipt)
    {
        bool enters = item.def.GetModExtension<RoadItemExtension>()?.canEnter == true;
        if (enters != parentEnters) receipt.Move(item, enters ? target : home);
        if (enters) receipt.SetImported(item, true);
        if (item is Pawn || item is Corpse) return;
        foreach (var child in Contents(item).ToList())
            TransferContents(child, enters, away, home, away, receipt);
    }

    //检查 Def 明确声明的带出权限。
    public static bool Exportable(Thing item) => item.def.GetModExtension<RoadItemExtension>()?.canExport == true &&
        !Contents(item).Any(child => child is Pawn || child is Corpse);

    //读取每件物品的带出价值，整堆所需点数由结算按数量计算。
    public static int ExportCost(Thing item) => item.def.GetModExtension<RoadItemExtension>()?.exportValue ?? 1;

    //来源保存在物品本身，因此同源拆分、合并后依然可查。
    public static bool IsImported(Thing item) => item.TryGetComp<CompRoadOrigin>()?.imported == true;

    //物品进入现实后清除本局的来源。
    public static void ClearOrigin(Thing item)
    {
        if (item.TryGetComp<CompRoadOrigin>() is { } marker) marker.imported = false;
    }

    //将嵌套内容分开摆入背包，防止结算选中的容器夹带未选择的物品。
    public static void UnpackForExtraction(Pawn pawn)
    {
        var inventory = pawn.inventory.innerContainer;
        foreach (var item in Items(pawn).ToList())
        {
            foreach (var child in Contents(item).ToList())
            {
                if ((child is Pawn || child is Corpse) && pawn.MapHeld is { } map &&
                    child.holdingOwner.TryDrop(child, pawn.PositionHeld, map, ThingPlaceMode.Near, out _)) continue;
                if (!child.holdingOwner.TryTransferToContainer(child, inventory, false))
                    throw new System.InvalidOperationException("结算前无法清空 " + item.LabelCap);
            }
        }
    }
}
