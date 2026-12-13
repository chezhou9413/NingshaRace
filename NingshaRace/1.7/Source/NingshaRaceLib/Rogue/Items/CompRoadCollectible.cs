using Verse;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using NingshaRaceLib.Combat.SnakeBellySword.Utility;

namespace NingshaRaceLib.Rogue;

//遗物冷却按游戏刻计算，携带状态由物品的低频更新维护。
public sealed class CompRoadCollectible : ThingComp
{
    private int readyAt;
    internal bool Ready => Find.TickManager.TicksGame >= readyAt;

    //冷却保存在具体遗物上，同一玩家不能靠存读档重置。
    public override void PostExposeData() => Scribe_Values.Look(ref readyAt, "roadReadyAt");

    //复活时击退周围敌人。
    internal void TriggerHeart(Pawn pawn)
    {
        var data = parent.def.GetModExtension<RoadCollectible>();
        readyAt = Find.TickManager.TicksGame + data.reviveCooldownDays * GenDate.TicksPerDay;
        if (data.pushRadius <= 0 || data.pushDistance <= 0) return;
        foreach (var other in GenRadial.RadialDistinctThingsAround(pawn.Position, pawn.Map, data.pushRadius, false).OfType<Pawn>().ToArray())
            if (other.HostileTo(pawn)) SnakeBellySwordCombatUtility.ApplyKnockback(pawn.Position, other, data.pushDistance);
    }

    //关卡型遗物在现实放置时可以启动一次环境变化或空投。
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (!parent.Spawned || parent.Map.generatorDef == RoadActorDefs.NingshaRoad_Battlefield) yield break;
        var data = parent.def.GetModExtension<RoadCollectible>();
        if (data.weather == null && data.supplies.Count == 0) yield break;
        var command = new Command_Action
        {
            defaultLabel = parent.LabelCap, defaultDesc = parent.DescriptionDetailed, icon = parent.def.uiIcon,
            action = () =>
            {
                if (!Ready || !parent.Spawned) return;
                if (data.weather != null) parent.Map.weatherManager.TransitionTo(data.weather);
                RoadGame.DeliverSupplies(data, parent.Map, parent.Position);
                readyAt = Find.TickManager.TicksGame + data.EnvironmentDays * GenDate.TicksPerDay;
            }
        };
        if (!Ready) command.Disable((readyAt - Find.TickManager.TicksGame).ToStringTicksToPeriod());
        yield return command;
    }

    //展示书本或遗物对应的实际参数。
    public override string GetDescriptionPart()
    {
        var details = parent.def.GetModExtension<RoadCollectible>().Details;
        return details.Length == 0 ? base.GetDescriptionPart() : details;
    }

    //掉在地上的遗物没有携带效果，放进背包后按稀疏时钟生效。
    public override void CompTickRare()
    {
        var pawn = ThingOwnerUtility.GetAnyParent<Pawn>(parent);
        if (pawn == null || pawn.Dead) return;
        Current.Game.GetComponent<RoadGame>().NotifyCarried(pawn, parent.def);
        Equip(pawn);
    }

    //技能类遗物在现实只借给持有人，进场授权由战斗统一回收。
    internal void Equip(Pawn pawn)
    {
        var data = parent.def.GetModExtension<RoadCollectible>();
        if (data.grantedSkill != null && pawn.MapHeld?.generatorDef != RoadActorDefs.NingshaRoad_Battlefield &&
            pawn.abilities?.GetAbility(data.grantedSkill) == null)
            ((Hediff_RoadLoan)pawn.health.GetOrAddHediff(Hediff_RoadEffect.Def("Loan"))).Lend(data.grantedSkill);
        var effect = data.carrierEffect;
        if (effect != null && !pawn.health.hediffSet.HasHediff(effect)) pawn.health.AddHediff(effect);
    }
}
