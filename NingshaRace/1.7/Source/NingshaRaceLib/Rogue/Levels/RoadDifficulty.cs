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
    internal static void Prepare(List<ClLevelNode> nodes, IntVec3 entry, int tier, RoadDifficultyBand band, int seed)
    {
        var sources = nodes.Where(obj => obj.Type is "Once" or "Repeat" or "Npc").ToList();
        foreach (var source in sources) SetBand(source, tier, band);
        var random = new Random(seed);
        int count = RoadRoll.Count(random, band.extraEnemies);
        if (count == 0) return;
        var anchors = nodes.Select(obj => obj.Position).ToHashSet();
        var cells = sources.Where(source => source.Get("faction") != "Player")
            .SelectMany(source => source.Cells.Select(offset => source.Position + offset)).Distinct()
            .Where(cell => cell.DistanceToSquared(entry) > (long)band.entryDistance * band.entryDistance && !anchors.Contains(cell)).ToList();
        if (cells.Count < count) throw new InvalidOperationException($"「{band.label}」需要在入口 {band.entryDistance} 格以外留出 {count} 个增援格，已有 {cells.Count} 个。");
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
                Id = "NingshaRoad_Reinforcement_" + i, Type = "Once", Name = enemy.pawnKind.label + "增援",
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
        string effect = source.Get(EnemyEffectKey);
        if (!effect.NullOrEmpty()) pawn.health.AddHediff(DefDatabase<HediffDef>.GetNamed(effect));
    }
}
