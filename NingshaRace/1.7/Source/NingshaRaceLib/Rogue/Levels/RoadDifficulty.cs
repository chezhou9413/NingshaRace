using System;
using System.Collections.Generic;
using System.Linq;
using ChezhouLib.CustomMission.Levels;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//锁定战斗难度，把增援编入原地图的生成区和击杀目标，随 CL 实例保存。
internal static class RoadDifficulty
{
    internal const string TierKey = "road.combatTier";
    private const string EnemyEffectKey = "road.enemyEffect";

    //只调整本次实际挂载的节点副本，策划仍使用 CL 自带的生成区域和出口。
    internal static void Prepare(List<ClLevelNode> nodes, IntVec3 entry, int tier, RoadDifficultyBand band, int seed, string kind, int teamSize, List<PawnKindDef> enemyPool, RoadRulesDef rules)
    {
        var sources = nodes.Where(obj => obj.Type is "Once" or "Repeat" or "Npc").ToList();
        var poolRandom = new Random(seed);
        foreach (var source in sources)
        {
            if (source.Flag("road.enemyPool"))
            {
                if (enemyPool.Count == 0) throw new InvalidOperationException("生成器使用的区域敌人池为空：" + source.Name);
                source.Set("pawnKind", enemyPool[poolRandom.Next(enemyPool.Count)].defName);
            }
            string pool = source.Get(RoadDrops.PoolKey, "None");
            if (pool != "None" && DefDatabase<RoadDropPoolDef>.GetNamedSilentFail(pool) == null)
                throw new InvalidOperationException("关卡引用的掉落池不存在：" + pool);
            SetBand(source, tier, band);
        }
        var entryNode = nodes.First(n => n.Type == "Entry");
        SetDefault("cl.maxPawns", rules.maxPawns);
        SetDefault("cl.maxLoot", rules.maxLoot);
        SetDefault("cl.maxFire", rules.maxFire);
        SetDefault("cl.maxParticles", rules.maxParticles);
        entryNode.Set("cl.reserved", teamSize.ToString());
        void SetDefault(string key, int value)
        {
            if (entryNode.Number(key) <= 0) entryNode.Set(key, value.ToString());
        }
        int slots = entryNode.Number("cl.maxPawns") - teamSize -
            sources.Sum(s => s.Type == "Repeat" ? 0 : s.Number("count", 1));
        if (slots < 0) throw new InvalidOperationException(RoadText.Get("Ningsha_Road_Difficulty_01"));
        //首领关只替换清场出口，保留作者自定的剧情开门条件。
        if (kind is "boss" or "final")
        {
            var keeper = sources.FirstOrDefault(s => s.Flag("road.boss")) ??
                sources.FirstOrDefault(s => s.Get(RoadDrops.PoolKey) == "NingshaRoad_BossDrops");
            if (keeper != null)
            {
                keeper.Set("road.keeper", "true");
                foreach (var gate in nodes.Where(n => n.Type == "Exit" && n.Get("exit.condition") == "ExitAllDead"))
                {
                    gate.Watched.Clear();
                    gate.Set("exit.condition", "ExitTag");
                    gate.Set("tag.scope", "Local");
                    gate.Set("tag.key", "road.bossDead");
                    gate.Set("tag.compare", "GreaterOrEqual");
                    gate.Set("tag.count", "1");
                }
            }
            return;
        }
        if (kind is not ("battle" or "elite")) return;
        var random = new Random(seed);
        int count = Math.Min(slots, RoadRoll.Count(random, band.extraEnemies));
        if (count == 0) return;
        var anchors = nodes.Select(obj => obj.Position).ToHashSet();
        var cells = sources.Where(source => source.Get("faction") != "Player")
            .SelectMany(source => source.Cells.Select(offset => source.Position + offset)).Distinct()
            .Where(cell => cell.DistanceToSquared(entry) > (long)band.entryDistance * band.entryDistance && !anchors.Contains(cell)).ToList();
        if (cells.Count < count) throw new InvalidOperationException(string.Format(RoadText.Get("Ningsha_Road_Difficulty_02"), band.label, band.entryDistance, count, cells.Count));
        for (int i = cells.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (cells[i], cells[j]) = (cells[j], cells[i]);
        }
        var exits = nodes.Where(obj => obj.Type == "Exit" && obj.Get("exit.condition") is "ExitAllDead" or "ExitAll").ToList();
        for (int i = 0; i < count; i++)
        {
            var enemy = RoadRoll.Pick(random, band.enemies, e => e.weight);
            var source = new ClLevelNode
            {
                Id = "NingshaRoad_Reinforcement_" + i, Type = "Once", Name = enemy.pawnKind.label + RoadText.Get("Ningsha_Road_Difficulty_03"),
                Position = cells[i]
            };
            //每个锚点都有同一生成区的备用格；CL 逐个排除不可站立或已经占用的位置。
            for (int j = 0; j < cells.Count; j++) source.Cells.Add(cells[(i + j) % cells.Count] - source.Position);
            source.Set("pawnKind", enemy.pawnKind.defName);
            source.Set("faction", "AncientsHostile");
            SetBand(source, tier, band);
            source.Set(RoadDrops.PoolKey, enemy.dropPool.defName);
            nodes.Add(source);
            foreach (var exit in exits) exit.Watched.Add(source.Id);
        }
    }

    //难度记录在实例的生成器上，后续批次沿用同一档位。
    private static void SetBand(ClLevelNode source, int tier, RoadDifficultyBand band)
    {
        source.Set(TierKey, tier.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (band.enemyEffect != null) source.Set(EnemyEffectKey, band.enemyEffect.defName);
    }

    //包括后续批次在内，仅对本战场实际生成的敌方施加该档的单一加成。
    internal static void ApplyToEnemy(ClLevelMapComponent level, ClLevelNode source, Pawn pawn)
    {
        if (level.OwnerId != "NingshaRoad" || Current.Game?.GetComponent<RoadGame>()?.LevelMap != level.map
            || pawn.Faction == Faction.OfPlayer || (!pawn.HostileTo(Faction.OfPlayer) && source.Get(RoadDrops.PoolKey, "None") == "None")) return;
        Current.Game.GetComponent<RoadGame>().RegisterEnemy(source, pawn);
        string effect = source.Get(EnemyEffectKey);
        if (!effect.NullOrEmpty()) pawn.health.AddHediff(DefDatabase<HediffDef>.GetNamed(effect));
    }
}
