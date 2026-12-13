using ChezhouLib.CustomMission.Levels;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//只处理当前战斗地图中、确实归属于关卡生成器的敌方个体。
internal static class RoadDrops
{
    internal const string PoolKey = "road.dropPool";

    //同一生物离开战斗地图、变成队员或没有对应实例后不再接受掉落处理。
    private static RoadGame Encounter(ClLevelMapComponent level, ClLevelNode source, Pawn pawn, Map deathMap)
    {
        var game = Current.Game?.GetComponent<RoadGame>();
        if (game == null || level.OwnerId != "NingshaRoad" || level.map != deathMap || game.LevelMap != deathMap
            || (!string.IsNullOrEmpty(game.InstanceId) && game.InstanceId != level.InstanceId)
            || pawn.Faction == Faction.OfPlayer || game.Roster.Contains(pawn)) return null;
        return source.Get(PoolKey, "None") != "None" || pawn.HostileTo(Faction.OfPlayer) ? game : null;
    }

    //原版倒地和死亡都会把装备落地，按生成器归属在落地前清理。
    internal static void RemoveGear(ClLevelMapComponent level, ClLevelNode source, Pawn pawn)
    {
        if (Encounter(level, source, pawn, pawn.MapHeld) == null) return;
        pawn.equipment?.DestroyAllEquipment();
        pawn.apparel?.DestroyAll();
        pawn.inventory?.innerContainer.ClearAndDestroyContents();
    }

    //确认死亡后销毁尸体并逐项结算，各种货币和道具按本局发放规则合并。
    internal static void Killed(ClLevelMapComponent level, ClLevelNode source, Pawn pawn, Map deathMap)
    {
        RoadGame game = Encounter(level, source, pawn, deathMap);
        if (game == null) return;
        if (pawn.Corpse is { Destroyed: false } corpse) corpse.Destroy(DestroyMode.Vanish);
        if (pawn.health.hediffSet.HasHediff(Hediff_RoadEffect.Def("Summoned"))) return;
        game.EnemyKilled(pawn);
        string id = source.Get(PoolKey, "None");
        if (id == "None") return;
        var pool = DefDatabase<RoadDropPoolDef>.GetNamed(id);
        int tier = source.Number(RoadDifficulty.TierKey, 1);
        foreach (var entry in pool.entries)
        {
            if (entry.tier != 0 && entry.tier != tier) continue;
            if (!string.IsNullOrEmpty(entry.onceTag) && ClLevelMounts.GetTag(level.InstanceId, entry.onceTag) > 0) continue;
            if (!Rand.Chance(entry.chance)) continue;
            var item = entry.items.RandomElement();
            int amount = entry.amount.RandomInRange;
            if (entry.overflowAshPerSoul > 0 && item == RoadItems.Soul)
            {
                int accepted = System.Math.Min(amount, System.Math.Max(0, game.MaxSoul - game.Soul));
                if (amount > accepted) game.NotifyLoot(RoadItems.Ash, (amount - accepted) * entry.overflowAshPerSoul);
                amount = accepted;
            }
            if (amount > 0) game.NotifyLoot(item, amount);
            if (!string.IsNullOrEmpty(entry.onceTag)) ClLevelMounts.SetTag(level.InstanceId, entry.onceTag, 1);
        }
    }
}
