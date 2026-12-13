using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace NingshaRaceLib.Rogue;

//一次性法术只搜索实际影响的格子，持续效果由状态或地图持有。
public sealed class CompAbilityEffect_RoadArt : CompAbilityEffect
{
    private CompProperties_RoadArt Art => (CompProperties_RoadArt)props;

    //盾只能给予友方，方向技禁止瞄准脚下。
    public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
    {
        if (!base.Valid(target, throwMessages)) return false;
        if (Art.art == RoadArtKind.Oath) return target.Pawn is { Dead: false } ally && ally.Faction == parent.pawn.Faction;
        return Art.art is not (RoadArtKind.Cleave or RoadArtKind.Breath) || target.Cell != parent.pawn.Position;
    }

    //释放后由原版统一持有冷却和使用次数。
    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        base.Apply(target, dest);
        var caster = parent.pawn;
        var map = caster.Map;
        var data = Art;
        switch (data.art)
        {
            case RoadArtKind.Quicksand:
                map.GetComponent<RoadSandAreas>().Add(target.Cell, parent.def, data);
                break;
            case RoadArtKind.Cleave:
            case RoadArtKind.Breath:
                Strike(caster, target.Cell, data);
                break;
            case RoadArtKind.Cleanse:
                foreach (var pawn in GenRadial.RadialDistinctThingsAround(caster.Position, map, data.radius, true).OfType<Pawn>().ToList())
                {
                    if (!data.affectFlying && pawn.Flying) continue;
                    if (data.vulnerableEffect != null && pawn.health.hediffSet.HasHediff(data.vulnerableEffect))
                    {
                        if (data.damage > 0) pawn.TakeDamage(new DamageInfo(data.damageDef, data.damage, instigator: caster));
                    }
                    else if (pawn.Faction == caster.Faction && (pawn == caster || data.affectAllies))
                    {
                        if (data.healFraction > 0) RoadGame.HealWounds(pawn, data.healFraction);
                        if (data.removeEffect != null && pawn.health.hediffSet.GetFirstHediffOfDef(data.removeEffect) is { } effect)
                            pawn.health.RemoveHediff(effect);
                    }
                }
                break;
            case RoadArtKind.Oath:
                Hediff_RoadEffect.Give(target.Pawn, data.effect, data.durationTicks).shield = data.shield;
                break;
            case RoadArtKind.Shed:
            case RoadArtKind.Pupil:
                if (data.removeBadEffects)
                    foreach (var h in caster.health.hediffSet.hediffs.Where(h => h.def.isBad && h.def.everCurableByItem &&
                                 h is not Hediff_MissingPart && !h.IsPermanent()).ToArray()) caster.health.RemoveHediff(h);
                if (data.healFraction > 0) RoadGame.HealWounds(caster, data.healFraction);
                if (data.effect != null) Hediff_RoadEffect.Give(caster, data.effect, data.durationTicks);
                break;
        }
    }

    //作用范围由射程和扇形角度决定。大体积实体只处理一次。
    private void Strike(Pawn caster, IntVec3 target, CompProperties_RoadArt data)
    {
        bool flame = data.art == RoadArtKind.Breath;
        float length = data.Reach(parent.def);
        float minDot = Mathf.Cos(data.angle * .5f * Mathf.Deg2Rad);
        var map = caster.Map;
        var origin = caster.Position;
        var dir = (target - origin).ToVector3().normalized;
        var seen = new HashSet<Thing>();
        var end = origin + new IntVec3(Mathf.RoundToInt(dir.x * length), 0, Mathf.RoundToInt(dir.z * length));
        var cells = flame ? GenRadial.RadialCellsAround(origin, length, false) :
            GenSight.PointsOnLineOfSight(origin, end).Append(end).Distinct();
        var owner = RoadGame.Active;
        foreach (var cell in cells)
        {
            if (!cell.InBounds(map) || cell == origin) continue;
            if (flame && (Vector3.Dot((cell - origin).ToVector3().normalized, dir) < minDot ||
                !GenSight.LineOfSight(origin, cell, map, true))) continue;
            bool visual = data.particleSize > 0 && (owner?.LevelMap != map || owner.BattleLevel?.TryParticle(data.particleLifetime) != false);
            if (visual)
            {
                if (flame) FleckMaker.ThrowFireGlow(cell.ToVector3Shifted(), map, data.particleSize);
                else FleckMaker.ThrowDustPuff(cell, map, data.particleSize);
            }
            foreach (var thing in cell.GetThingList(map).ToArray())
            {
                if (!seen.Add(thing)) continue;
                if (thing is Pawn pawn && pawn != caster && !pawn.Dead)
                {
                    if ((!data.affectFlying && pawn.Flying) || (!data.affectAllies && !pawn.HostileTo(caster))) continue;
                    if (data.damage > 0) pawn.TakeDamage(new DamageInfo(data.damageDef, data.damage, instigator: caster));
                    if (data.effect != null && !pawn.Dead) Hediff_RoadEffect.Give(pawn, data.effect, data.durationTicks, caster);
                }
                else if (data.buildingDamage > 0 && thing is Building && thing.def.useHitPoints &&
                    (data.affectAllies || thing.Faction != caster.Faction))
                    thing.TakeDamage(new DamageInfo(data.damageDef, data.buildingDamage, instigator: caster));
                else if (data.fireSize > 0 && thing.def.category == ThingCategory.Item && thing.GetStatValue(StatDefOf.Flammability) > 0 &&
                    (owner?.LevelMap != map || owner.BattleLevel?.CanIgnite != false))
                    map.GetComponent<RoadSandAreas>().Ignite(cell, caster, data.fireSize, data.allowFireSpread);
            }
        }
    }
}
