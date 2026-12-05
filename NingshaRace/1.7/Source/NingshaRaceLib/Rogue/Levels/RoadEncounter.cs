using System;
using System.Collections.Generic;
using System.Linq;
using ChezhouLib.CustomMission.Levels;
using ChezhouLib.CustomMission.MapTemplates;
using ChezhouLib.CustomMission.MapTemplates.Variants;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace NingshaRaceLib.Rogue;

//在独立口袋地图中挂载节点配置的关卡，队伍、骰面与结算由本局持有。
public static class RoadEncounter
{
    //编辑器中的条件控件和战斗界面均可查询本次入场档位。
    public const string TierTag = "NingshaRoad_DropTier";

    //先校验变体与入口，再把存放的实际队员转移到关卡。
    public static void Enter(RoadGame game, RoadNodeDef node, int roll, int tier)
    {
        if (game.LevelMap != null) throw new InvalidOperationException("前一处历史区域尚未回收。");
        string variant = RoadLevelData.Variant(node, roll < 0 ? 2 : game.DiceRules.Tier(roll));
        var template = node.GetModExtension<RoadLevelExtension>().template;
        var compiled = ClMapTemplateLoader.Load(template, variant);
        var objects = ClLevelMounts.ReadNodes(compiled);
        var entry = objects.FirstOrDefault(obj => obj.Type == "Entry") ?? throw new InvalidOperationException($"地图「{compiled.Name}」缺少队伍入口。");
        if (!objects.Any(obj => obj.Type == "Exit")) throw new InvalidOperationException($"地图「{compiled.Name}」缺少结算出口。");
        if (game.Roster.Count == 0 || game.Roster.Any(pawn => !pawn.Dead && pawn.holdingOwner != game.Reserve))
            throw new InvalidOperationException("队伍尚未集结，无法进入战斗。");

        var parent = (ClLevelMapParent)WorldObjectMaker.MakeWorldObject(DefDatabase<WorldObjectDef>.GetNamed("CL_LevelParent"));
        parent.sourceMap = game.HomeMap;
        parent.mapGenerator = DefDatabase<MapGeneratorDef>.GetNamed("NingshaRoad_Battlefield");
        parent.SetFaction(Faction.OfPlayer);
        var origin = new IntVec3(16, 0, 16);
        try
        {
            var map = MapGenerator.GenerateMap(new IntVec3(compiled.Width + 32, 1, compiled.Height + 32), parent, parent.mapGenerator, isPocketMap: true);
            game.LevelMap = map;
            Find.World.pocketMaps.Add(parent);

            game.InstanceId = ClLevelMounts.Spawn(template, map, new ClLevelMountOptions
            {
                OwnerId = "NingshaRoad", VariantId = variant, Origin = origin, ProtectStructures = true, IncludePlayerPawns = false,
                ConfigureNodes = nodes => RoadDifficulty.Prepare(nodes, entry.Position, tier, game.Band(tier), game.EncounterSeed)
            });
            ClLevelMounts.SetTag(game.InstanceId, TierTag, tier);
            IntVec3 center = origin + entry.Position;
            var living = game.Roster.Where(pawn => !pawn.Dead).ToList();
            List<IntVec3> spots = EntryCells(map, center, living.Count);
            for (int i = 0; i < living.Count; i++)
            {
                Pawn pawn = living[i];
                if (!game.Reserve.Remove(pawn)) throw new InvalidOperationException($"未能从队伍中取出{pawn.LabelShort}。");
                GenSpawn.Spawn(pawn, spots[i], map);
                if (pawn.drafter != null) pawn.drafter.Drafted = true;
                if (pawn.inventory != null) pawn.inventory.UnloadEverything = false;
                ClLevelMounts.AddParticipant(game.InstanceId, pawn);
            }
            CameraJumper.TryJump(center, map);
        }
        catch
        {
            if (game.LevelMap == null && parent.HasMap) game.LevelMap = parent.Map;
            Release(game);
            throw;
        }
    }

    //在转移队伍前确认入口周围有足够可达且互不占用的站位。
    private static List<IntVec3> EntryCells(Map map, IntVec3 center, int count)
    {
        if (!center.Standable(map)) throw new InvalidOperationException("战斗入口无法通行。");
        var cells = GenRadial.RadialCellsAround(center, 12f, true).Where(cell => cell.InBounds(map) && cell.Standable(map)
            && cell.GetFirstPawn(map) == null && map.reachability.CanReach(center, cell, PathEndMode.OnCell, TraverseParms.For(TraverseMode.NoPassClosedDoors)))
            .Take(count).ToList();
        if (cells.Count != count) throw new InvalidOperationException($"战斗入口仅有 {cells.Count} 个可达站位，队伍需要 {count} 个。");
        return cells;
    }

    //只有仍在交战的实例才需要判定队员死亡和复苏。
    internal static bool IsRunning(RoadGame game) =>
        game.InstanceId != null && ClLevelService.Find(game.InstanceId) is { Phase: "Running" };

    //运行中用实例索引查询，关卡关闭后才读取 CL 随存档保存的命名结果。
    public static void Check(RoadGame game)
    {
        string id = game.InstanceId;
        if (string.IsNullOrEmpty(id)) return;
        var instance = ClLevelService.Find(id);
        if (instance != null)
        {
            if (instance.Phase == "Faulted") game.FailEncounter("关卡执行失败，详情见 CL 记录。");
            return;
        }
        var result = ClLevelService.Result(id);
        if (result?.Reason == "Completed") game.CompleteEncounter();
        else game.FailEncounter(result == null ? "当前战斗的实例记录已丢失。" : $"战斗中止（{result.Reason}）。");
    }

    //先将所有存活的实际队员放回本局持有者，然后才移除地图。
    public static void Release(RoadGame game)
    {
        Map map = game.LevelMap;
        if (map == null) return;
        foreach (var pawn in game.Roster)
        {
            if (pawn.Dead || pawn.holdingOwner == game.Reserve) continue;
            if (pawn.Spawned)
            {
                pawn.jobs?.StopAll();
                pawn.GetLord()?.Notify_PawnLost(pawn, PawnLostCondition.ExitedMap);
                pawn.DeSpawnOrDeselect();
            }
            if (Find.WorldPawns.Contains(pawn)) Find.WorldPawns.RemovePawn(pawn);
            if (!game.Reserve.TryAddOrTransfer(pawn)) throw new InvalidOperationException($"未能收回{pawn.LabelShort}，战斗地图已保留。");
        }
        game.LevelMap = null;
        try
        {
            if (Find.CurrentMap == map && game.HomeMap != null) Current.Game.CurrentMap = game.HomeMap;
            PocketMapUtility.DestroyPocketMap(map);
        }
        catch
        {
            if (Find.Maps.Contains(map)) game.LevelMap = map;
            throw;
        }
        game.InstanceId = null;
    }
}
