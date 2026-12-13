using System;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

public sealed partial class RoadGame
{
    //嵌套背包和拆分后的堆叠使用同一个资源计数。
    private int CountResource(ThingDef def)
    {
        if (Diver == null) return 0;
        int count = 0;
        foreach (var item in RoadActors.Items(Diver))
            if (item.def == def) count += item.stackCount;
        return count;
    }

    //一次支出跨堆扣除，余额不足时不移动任何物品。
    private bool Spend(ThingDef def, int count)
    {
        if (count == 0) return true;
        if (Diver == null) return false;
        var stacks = RoadActors.Items(Diver).Where(t => t.def == def).ToList();
        if (stacks.Sum(t => t.stackCount) < count) return false;
        inventorySummary.Invalidate();
        foreach (var item in stacks)
        {
            if (count == 0) break;
            int take = Math.Min(count, item.stackCount);
            item.SplitOff(take).Destroy();
            count -= take;
        }
        return true;
    }

    //依定义生成实物；策略武器在主手空闲时直接装备。
    private void Grant(ThingDef def, int count, QualityCategory quality = QualityCategory.Normal, bool equip = false)
    {
        if (count <= 0) return;
        inventorySummary.Invalidate();
        if (def == RoadItems.Soul) count = Math.Min(count, Math.Max(0, MaxSoul - Soul));
        var bag = Diver.Dead && Diver.health.hediffSet.GetFirstHediff<Hediff_RoadSoul>() is { } soul
            ? soul.GetDirectlyHeldThings() : Diver.inventory.innerContainer;
        while (count > 0)
        {
            var thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
            thing.stackCount = Math.Min(def.stackLimit, count);
            int received = thing.stackCount;
            count -= received;
            thing.TryGetComp<CompQuality>()?.SetQuality(quality, ArtGenerationContext.Colony);
            if (equip && def.IsWeapon && thing is ThingWithComps weapon && Diver.equipment is { Primary: null })
                Diver.equipment.AddEquipment(weapon);
            else if (!AddGrant(bag, thing))
            {
                thing.Destroy();
                throw new InvalidOperationException("无法将" + def.LabelCap + "放入潜入者的背包。");
            }
            RecordGain(def, received);
            if (!thing.Destroyed) StoreRelic(thing);
            RegisterCollectible(def, true);
        }
    }

    private bool granting, pickupsPending;

    //程序发奖直接登记，背包回调只处理手动拾取。
    private bool AddGrant(ThingOwner bag, Thing thing)
    {
        granting = true;
        try { return bag.TryAdd(thing); }
        finally { granting = false; }
    }

    //叠堆回调中不能移走目标物品，技能书可先学习。
    internal void PickedUp(Thing item, int count)
    {
        if (granting || Diver.Dead) return;
        inventorySummary.Invalidate();
        pickupsPending = true;
        if (!RoadActors.IsImported(item)) RecordGain(item.def, count);
        if (item.def.GetModExtension<RoadCollectible>()?.ability != null) RegisterCollectible(item.def, true);
    }

    //在本刻结束后将遗物移入独立容器，手动拾取的超额可塑之魂留在脚下。
    private void FlushPickups()
    {
        if (!pickupsPending || Diver == null || Diver.Dead) return;
        pickupsPending = false;
        foreach (var item in Diver.inventory.innerContainer.Where(t => t.def.GetModExtension<RoadCollectible>()?.relic == true).ToList())
        {
            StoreRelic(item);
            RegisterCollectible(item.def, true);
        }
        int excess = Soul - MaxSoul;
        if (excess <= 0 || !Diver.Spawned) return;
        foreach (var stack in Diver.inventory.innerContainer.Where(t => t.def == RoadItems.Soul).Reverse().ToList())
        {
            int count = Math.Min(stack.stackCount, excess);
            if (!Diver.inventory.innerContainer.TryDrop(stack, Diver.Position, Diver.Map, ThingPlaceMode.Near, count, out Thing _))
            {
                Log.Warning("[往昔之路] 可塑之魂超限，角色附近没有可放置的位置。");
                break;
            }
            excess -= count;
            if (excess == 0) break;
        }
        Reject(RoadText.Get("Ningsha_Relic_PickupFull"));
    }

    //CL 只向本局当前挂载的战斗报告真实战利品。
    public void NotifyLoot(ThingDef def, int count)
    {
        if (phase == RoadPhase.Battle && Diver != null) Grant(def, count);
    }

    //在地图中手动拾取或交换的技能书、遗物也走同一个获得入口。
    internal void NotifyCarried(Pawn carrier, ThingDef def)
    {
        if (phase != RoadPhase.Battle || carrier != Diver) return;
        inventorySummary.Invalidate();
        RegisterCollectible(def, true);
    }

    //书籍可重复持有，同一技艺和遗物效果每局解锁一次。
    private void RegisterCollectible(ThingDef def, bool acquired)
    {
        var item = def.GetModExtension<RoadCollectible>();
        if (item == null) return;
        if (item.ability != null && !Hediff_RoadStudy.FromBook(Diver, item.ability))
            Hediff_RoadStudy.Learn(Diver, item.ability);
        if (!item.relic || obtainedRelics.Contains(def)) return;
        obtainedRelics.Add(def);
        if (item.carrierEffect != null && !Diver.health.hediffSet.HasHediff(item.carrierEffect))
            Diver.health.AddHediff(item.carrierEffect);
        if (acquired) ApplyAcquisition(item);
    }

    //按每处受伤部位的最大生命恢复，不改变缺失部位。
    internal static void HealWounds(Pawn pawn, float fraction)
    {
        foreach (var group in pawn.health.hediffSet.hediffs.OfType<Hediff_Injury>().Where(h => h.Part != null)
                     .ToList().GroupBy(h => h.Part))
        {
            float available = group.Key.def.GetMaxHealth(pawn) * fraction;
            foreach (var injury in group)
            {
                float amount = Math.Min(injury.Severity, available);
                if (amount <= 0) break;
                injury.Heal(amount);
                available -= amount;
            }
        }
    }
}
