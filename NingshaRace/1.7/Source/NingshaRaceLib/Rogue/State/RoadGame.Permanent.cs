using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//全局提升跟随殖民地，个人提升保存在角色自己的健康状态中。
public sealed partial class RoadGame
{
    private HashSet<string> permanent = new();
    private IEnumerable<RoadPermanentDef> Upgrades => DefDatabase<RoadPermanentDef>.AllDefsListForReading.Where(d => permanent.Contains(d.defName));
    private int PermanentSoul => Upgrades.Sum(d => d.soulCapacity);

    //开局将永久增益赋给本次潜入者。
    private void ApplyPermanent(Pawn diver)
    {
        foreach (var upgrade in Upgrades)
            if (upgrade.diverEffect != null) diver.health.GetOrAddHediff(upgrade.diverEffect);
    }

    //只在召唤时读取个人状态，不为普通角色增加每刻扫描。
    internal static int GolemCapacity(Pawn caster)
    {
        int capacity = 1;
        foreach (var upgrade in DefDatabase<RoadPermanentDef>.AllDefsListForReading)
            if (upgrade.extraGolems > 0 && upgrade.ownerEffect != null && caster.health.hediffSet.HasHediff(upgrade.ownerEffect))
                capacity += upgrade.extraGolems;
        return capacity;
    }

    //祭坛只接受操作者背包和祭坛占地内的材料。
    private static List<Thing> Materials(Building_RoadAltar altar, Pawn pawn) =>
        pawn.inventory.innerContainer.Concat(altar.OccupiedRect().Cells.SelectMany(c => c.GetThingList(altar.Map))
            .Where(t => t.def.category == ThingCategory.Item && !t.IsForbidden(pawn))).ToList();

    //右键菜单和确认购买时共用同一套条件。
    private string UpgradeReason(Building_RoadAltar source, Pawn pawn, RoadPermanentDef def, List<Thing> materials)
    {
        if (phase != RoadPhase.Idle || !source.Spawned || !pawn.Spawned || pawn.Map != source.Map || !pawn.IsFreeColonist ||
            pawn.Downed || pawn.InMentalState) return RoadText.Get("Ningsha_Run_Permanent_01");
        if (def.race != null && def.race != pawn.def) return RoadText.Get("Ningsha_Run_Permanent_02");
        if (def.research != null && !def.research.IsFinished) return (RoadText.Get("Ningsha_Run_Permanent_03") + " ") + def.research.label;
        if (def.ownerEffect == null ? permanent.Contains(def.defName) : pawn.health.hediffSet.HasHediff(def.ownerEffect)) return RoadText.Get("Ningsha_Run_Permanent_04");
        if (def.building != null && !source.Map.listerBuildings.AllBuildingsColonistOfDef(def.building)
            .Any(b => b.Position.InHorDistOf(source.Position, def.buildingRadius))) return (RoadText.Get("Ningsha_Run_Permanent_05") + " ") + def.building.label;
        foreach (var cost in def.costs.GroupBy(x => x.thingDef))
            if (materials.Where(t => t.def == cost.Key).Sum(t => t.stackCount) < cost.Sum(x => x.count)) return (RoadText.Get("Ningsha_Run_Permanent_06") + " ") + cost.Key.label;
        return null;
    }

    //未配置成长项时不增加菜单或扫描背包。
    internal IEnumerable<FloatMenuOption> UpgradesAt(Building_RoadAltar source, Pawn pawn)
    {
        foreach (var def in DefDatabase<RoadPermanentDef>.AllDefsListForReading)
        {
            string reason = UpgradeReason(source, pawn, def, Materials(source, pawn));
            string label = def.LabelCap + " " + string.Join("、", def.costs.Select(c => c.Label));
            yield return new FloatMenuOption(reason == null ? label : label + "（" + reason + "）",
                reason == null ? () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(label + "\n" + def.description,
                    () => Purchase(source, pawn, def))) : null);
        }
    }

    //验证全部材料后逐堆消耗，不按背包堆数叠加效果。
    private void Purchase(Building_RoadAltar source, Pawn pawn, RoadPermanentDef def)
    {
        if (!source.Spawned || !pawn.Spawned) { Reject(RoadText.Get("Ningsha_Run_Permanent_07")); return; }
        var materials = Materials(source, pawn);
        string reason = UpgradeReason(source, pawn, def, materials);
        if (reason != null) { Reject(reason); return; }
        foreach (var cost in def.costs.GroupBy(x => x.thingDef))
        {
            int remaining = cost.Sum(x => x.count);
            foreach (var item in materials.Where(t => t.def == cost.Key))
            {
                int amount = Math.Min(remaining, item.stackCount);
                item.SplitOff(amount).Destroy();
                remaining -= amount;
                if (remaining == 0) break;
            }
        }
        if (def.ownerEffect != null) pawn.health.GetOrAddHediff(def.ownerEffect);
        else { permanent.Add(def.defName); WriteProgress(); }
    }
}
