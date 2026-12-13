using System;
using System.Collections.Generic;
using System.Linq;
using ChezhouLib.CustomMission.Levels;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//记录关卡开始的游戏刻，场地效果只在战斗期间结算。
public sealed partial class RoadGame
{
    private int fieldStart, nextStorm, nextPoison, stormEnds;
    private bool poison, storm, bossDown;
    private Pawn boss;
    private List<Hediff> temporary = new();
    private List<Ability> grantedSkills = new();
    internal ClLevelMapComponent BattleLevel => string.IsNullOrEmpty(instanceId) ? null : ClLevelService.Find(instanceId);
    internal Pawn Boss => boss;
    internal int FieldAge => Find.TickManager.TicksGame - fieldStart;

    //持有同种效果时只登记本场实际新加的状态。
    private void Attach(Pawn pawn, HediffDef def)
    {
        if (def == null || pawn.health.hediffSet.HasHediff(def)) return;
        temporary.Add(pawn.health.AddHediff(def));
    }

    //进场及增援复用同一套全场修正。
    internal void ApplyField(Pawn pawn)
    {
        foreach (var relic in obtainedRelics) Attach(pawn, relic.GetModExtension<RoadCollectible>().fieldEffect);
        if (poison && roster.Contains(pawn)) Attach(pawn, Rules.poisonResistance);
        if (stormEnds > Find.TickManager.TicksGame) Attach(pawn, Rules.stormEffect);
    }

    //在关卡随时间推进之前为本场生成的敌人绑定独立阶段和首领身份。
    internal void RegisterEnemy(ClLevelNode source, Pawn enemy)
    {
        if (CurrentLayer.enemyEffect != null && !enemy.health.hediffSet.HasHediff(CurrentLayer.enemyEffect))
            enemy.health.AddHediff(CurrentLayer.enemyEffect);
        bool keeper = source.Flag("road.keeper") || source.Flag("road.boss") && ActiveNode.kind is not ("boss" or "final");
        if (keeper && boss == null && !bossDown) { boss = enemy; bossDown = false; }
        var rules = enemy.kindDef.GetModExtension<RoadEnemyPattern>();
        if (rules != null || keeper || enemy.abilities?.abilities.Count > 0)
        {
            var phases = (Hediff_RoadPhases)enemy.health.GetOrAddHediff(Hediff_RoadEffect.Def("EnemyPhase"));
            phases.sourceId = source.Id;
        }
        ApplyField(enemy);
    }

    //首领死亡只打开一次专属出口，普通战斗仍走原有全歼判定。
    internal void EnemyKilled(Pawn enemy)
    {
        if (enemy != boss || bossDown || BattleLevel == null) return;
        bossDown = true;
        ClLevelMounts.SetTag(instanceId, "road.bossDead", 1);
    }

    //入场时只从当前档位抽一次，允许和遗物提供的另一种场地同时存在。
    private void BeginField()
    {
        fieldStart = Find.TickManager.TicksGame;
        if (Band(encounterTier).hostileField)
        {
            storm = RoadRoll.Pass(RollFor("field"), Band(encounterTier).stormChance);
            poison = !storm;
        }
        foreach (var relic in obtainedRelics)
        {
            var data = relic.GetModExtension<RoadCollectible>();
            storm |= data.field == "Sandstorm";
            poison |= data.field == "Poison";
            if (data.weather != null) levelMap.weatherManager.TransitionTo(data.weather);
            if (data.supplies.Count > 0) DeliverSupplies(data, levelMap, Diver.Position);
            foreach (var pawn in roster)
            {
                if (pawn != Diver || data.includeDiver) Attach(pawn, data.teamEffect);
                if (data.grantedSkill != null && (pawn == Diver ? data.grantCarrier : data.grantEchoes) &&
                    pawn.abilities?.GetAbility(data.grantedSkill) == null)
                {
                    pawn.abilities ??= new Pawn_AbilityTracker(pawn);
                    pawn.abilities.GainAbility(data.grantedSkill);
                    grantedSkills.Add(pawn.abilities.GetAbility(data.grantedSkill));
                }
            }
        }
        nextStorm = fieldStart + Rules.stormDelay;
        nextPoison = fieldStart + Rules.poisonDelay;
        foreach (var pawn in levelMap.mapPawns.AllPawnsSpawned) ApplyField(pawn);
    }

    //关卡遗物生成的实物由投放舱持有。
    internal static void DeliverSupplies(RoadCollectible data, Map map, IntVec3 cell)
    {
        var things = new List<Thing>();
        foreach (var item in data.supplies)
        {
            for (int left = item.count; left > 0; left -= item.thingDef.stackLimit)
            {
                var thing = ThingMaker.MakeThing(item.thingDef, item.thingDef.MadeFromStuff ? GenStuff.DefaultStuffFor(item.thingDef) : null);
                thing.stackCount = Math.Min(left, thing.def.stackLimit);
                things.Add(thing);
            }
        }
        if (things.Count > 0) DropPodUtility.DropThingsNear(cell, map, things, forbid: false);
    }

    //只有周期到期时遍历此战场，生成的临时效果随本局追踪。
    private void TickField()
    {
        if (!storm && !poison) return;
        var rules = Rules;
        int now = Find.TickManager.TicksGame;
        if (stormEnds > 0 && now >= stormEnds)
        {
            stormEnds = 0;
            if (now < nextStorm)
            {
                for (int i = temporary.Count - 1; i >= 0; i--)
                {
                    var effect = temporary[i];
                    if (effect?.def != rules.stormEffect) continue;
                    temporary.RemoveAt(i);
                    if (effect.pawn.health.hediffSet.hediffs.Contains(effect)) effect.pawn.health.RemoveHediff(effect);
                }
            }
        }
        if (storm && now >= nextStorm)
        {
            nextStorm = now + rules.stormInterval;
            stormEnds = now + rules.stormDuration;
            foreach (var p in levelMap.mapPawns.AllPawnsSpawned) Attach(p, rules.stormEffect);
        }
        if (poison && rules.poisonDamage > 0 && now >= nextPoison)
        {
            nextPoison = now + rules.poisonInterval;
            foreach (var p in levelMap.mapPawns.AllPawnsSpawned.ToArray())
                if (!p.Dead && p.Spawned) p.TakeDamage(new DamageInfo(rules.poisonDamageDef, rules.poisonDamage));
        }
        if (stormEnds > now && rules.dustSize > 0 && now % rules.dustInterval == 0 && BattleLevel?.TryParticle(rules.dustLifetime) == true)
            FleckMaker.ThrowDustPuff(new IntVec3(Rand.Range(0, levelMap.Size.x), 0, Rand.Range(0, levelMap.Size.z)), levelMap, rules.dustSize);
    }

    //只移除本局添加的实例，不影响装备、其他模组或永久习得的能力。
    private void EndField()
    {
        foreach (var effect in temporary)
            if (effect?.pawn?.health?.hediffSet.hediffs.Contains(effect) == true) effect.pawn.health.RemoveHediff(effect);
        foreach (var ability in grantedSkills)
            if (ability?.pawn?.abilities != null && !Hediff_RoadStudy.FromBook(ability.pawn, ability.def))
                ability.pawn.abilities.RemoveAbility(ability.def);
        temporary.Clear();
        grantedSkills.Clear();
        storm = poison = bossDown = false;
        stormEnds = fieldStart = nextStorm = nextPoison = 0;
        boss = null;
    }

    //时钟、已应用状态和已授予技能在加载后不重放。
    private void ExposeField()
    {
        Scribe_Values.Look(ref poison, "roadPoison");
        Scribe_Values.Look(ref storm, "roadStorm");
        Scribe_Values.Look(ref fieldStart, "roadFieldStart");
        Scribe_Values.Look(ref stormEnds, "roadStormEnds");
        Scribe_Values.Look(ref nextPoison, "roadNextPoison");
        Scribe_Values.Look(ref nextStorm, "roadNextStorm");
        Scribe_Values.Look(ref bossDown, "roadBossDown");
        Scribe_References.Look(ref boss, "roadBoss");
        Scribe_Collections.Look(ref temporary, "roadEffects", LookMode.Reference);
        Scribe_Collections.Look(ref grantedSkills, "roadFieldSkills", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            temporary ??= new();
            grantedSkills ??= new();
        }
    }
}
