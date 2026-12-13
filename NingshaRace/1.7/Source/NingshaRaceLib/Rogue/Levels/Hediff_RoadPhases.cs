using System;
using System.Collections.Generic;
using System.Linq;
using ChezhouLib.CustomMission.Levels;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//由敌人种类声明的阈值和技能序列，不为未提供的首领编造招式。
public sealed class RoadEnemyPattern : DefModExtension
{
    public bool healthPhases;
    public int skillInterval = 60;
    public float fireSize = 1f;
    public List<RoadEnemyStage> stages = new();
    public List<AbilityDef> rotation = new();

    //阈值自小到大配置，受击时按从高到低触发。
    public override IEnumerable<string> ConfigErrors()
    {
        if (skillInterval < 1 || !float.IsFinite(fireSize) || fireSize <= 0) yield return "施法间隔和点火强度必须为正";
        float last = 0;
        foreach (var stage in stages)
        {
            if (!(stage.threshold > last && stage.threshold < 1)) yield return RoadText.Get("Ningsha_Road_HediffRoadPhases_01");
            if (stage.count < 0 || stage.count > 0 && (stage.summon == null || stage.radius < 1)) yield return RoadText.Get("Ningsha_Road_HediffRoadPhases_02");
            last = stage.threshold;
        }
    }
}

//一次性阶段可组合提示、强化、召唤和场地变化。
public sealed class RoadEnemyStage
{
    public float threshold;
    public string line;
    public HediffDef effect;
    public PawnKindDef summon;
    public int radius, count;
    public TerrainDef terrain;
    public bool ignite;
}

//保留已触发阶段、施法顺序和生成器身份，避免读档重复召唤。
public sealed class Hediff_RoadPhases : Hediff
{
    internal string sourceId;
    private int fired, nextSkill, turn;
    private RoadEnemyPattern Pattern => pawn.kindDef.GetModExtension<RoadEnemyPattern>();

    //仅在实际受击后检查阈值，跨越多个阈值时每段执行一次。
    public override void Notify_PawnPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        if (!pawn.Spawned || pawn.Dead || totalDamageDealt <= 0 || RoadGame.Active?.BattleLevel is not { } level) return;
        if (pawn.stances.curStance is Stance_Warmup warmup && (warmup.verb is Verb_CastAbility || pawn == RoadGame.Active.Boss))
            pawn.stances.CancelBusyStanceHard();
        var pattern = Pattern;
        if (pattern?.healthPhases != true) return;
        while (fired < pattern.stages.Count)
        {
            var stage = pattern.stages[pattern.stages.Count - 1 - fired];
            if (pawn.health.summaryHealth.SummaryHealthPercent > stage.threshold) break;
            fired++;
            if (!stage.line.NullOrEmpty()) Messages.Message(stage.line, pawn, MessageTypeDefOf.ThreatSmall, false);
            if (stage.effect != null) pawn.health.GetOrAddHediff(stage.effect);
            if (stage.count > 0 && level.Get(sourceId) is ClLevelSpawnerWorker source)
                source.Summon(pawn, stage.summon, stage.radius, stage.count, child =>
                {
                    Hediff_RoadEffect.Give(child, Hediff_RoadEffect.Def("Summoned"));
                    RoadGame.Active.ApplyField(child);
                });
            if (stage.terrain == null && !stage.ignite) continue;
            foreach (var cell in GenRadial.RadialCellsAround(pawn.Position, stage.radius, true))
            {
                if (!cell.InBounds(level.map)) continue;
                if (stage.terrain != null) level.map.terrainGrid.SetTerrain(cell, stage.terrain);
                if (stage.ignite && level.CanIgnite) FireUtility.TryStartFireIn(cell, level.map, pattern.fireSize, pawn);
            }
        }
    }

    //按冷却和可瞄准目标排队，施法时由原版姿态处理蓄力。
    public override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (ageTicks < nextSkill || !pawn.Spawned || pawn.Downed) return;
        var pattern = Pattern;
        if (pattern == null || pattern.rotation.Count == 0) { nextSkill = int.MaxValue; return; }
        nextSkill = ageTicks + pattern.skillInterval;
        if (pawn.stances.curStance is Stance_Warmup) return;
        var def = pattern.rotation[turn % pattern.rotation.Count];
        pawn.abilities ??= new Pawn_AbilityTracker(pawn);
        var ability = pawn.abilities.GetAbility(def);
        if (ability == null) { pawn.abilities.GainAbility(def); ability = pawn.abilities.GetAbility(def); }
        if (!ability.CanCast) return;
        Pawn target = def.targetRequired ? RoadGame.Active?.Roster.Where(x => x.Spawned && !x.Dead &&
            ability.verb.CanHitTarget(x)).OrderBy(x => x.Position.DistanceToSquared(pawn.Position)).FirstOrDefault() : pawn;
        if (target == null) return;
        ability.QueueCastingJob(target, LocalTargetInfo.Invalid);
        turn++;
    }

    //阶段序号与已开始的技能循环一起存储。
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref sourceId, "source");
        Scribe_Values.Look(ref fired, "fired");
        Scribe_Values.Look(ref nextSkill, "nextSkill");
        Scribe_Values.Look(ref turn, "turn");
    }
}
