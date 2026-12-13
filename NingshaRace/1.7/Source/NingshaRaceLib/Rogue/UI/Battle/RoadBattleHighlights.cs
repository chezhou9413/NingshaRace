using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//只在往昔之路战场绘制敌方技能的蓄力范围。
public sealed class RoadBattleHighlights : CustomMapComponent
{
    //组件随战场地图创建。
    public RoadBattleHighlights(Map map) : base(map) { }

    //仅绘制当前战斗地图中正在蓄力的敌方技能范围。
    public override void MapComponentDraw()
    {
        if (RoadGame.Active is not { Phase: RoadPhase.Battle } run || run.LevelMap != map) return;
        foreach (var pawn in map.mapPawns.AllPawnsSpawned)
        {
            if (pawn.stances?.curStance is not Stance_Warmup warmup || warmup.verb == null ||
                !warmup.focusTarg.IsValid || !pawn.HostileTo(Faction.OfPlayer)) continue;
            if (warmup.verb is not Verb_CastAbility && pawn != run.Boss) continue;
            warmup.verb.DrawHighlight(warmup.focusTarg);
        }
    }
}
