using RimWorld;
using Verse;
using Verse.AI;

namespace NingshaRaceLib.Rogue;

//沿用沙傀决策树，自动技艺只使用已有战斗目标，征召命令优先。
public sealed class JobGiver_RoadEcho : ThinkNode_JobGiver
{
    //不扫描地图，不抢占玩家排队的工作。
    protected override Job TryGiveJob(Pawn pawn)
    {
        if (pawn.Drafted || pawn.abilities == null || RoadGame.Active is not { Phase: RoadPhase.Battle } run ||
            run.LevelMap != pawn.Map || run.RecruitFor(pawn) is not { aiWeight: > 0 } recruit ||
            pawn.mindState.enemyTarget is not Pawn { Spawned: true, Dead: false } enemy || !enemy.HostileTo(pawn)) return null;
        if (recruit.aiWeight < 1f && !Rand.Chance(recruit.aiWeight)) return null;
        var kit = recruit.pawnKind.GetModExtension<RoadEchoLoadout>();
        foreach (var skill in kit.skills)
        {
            var ability = pawn.abilities.GetAbility(skill);
            if (ability == null || !ability.CanCast) continue;
            LocalTargetInfo target = skill.targetRequired ? skill.hostile ? enemy : run.Diver : pawn;
            if (!target.IsValid || !ability.verb.CanHitTarget(target) || !ability.CanApplyOn(target)) continue;
            return ability.GetJob(target, LocalTargetInfo.Invalid);
        }
        return null;
    }
}
