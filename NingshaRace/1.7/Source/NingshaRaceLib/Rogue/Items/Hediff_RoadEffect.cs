using System;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//计时、护盾余额、周期伤害及条件触发都附在实际承受者身上。
public class Hediff_RoadEffect : Hediff
{
    public int duration, cooldown;
    public float shield;
    internal RoadEffectRules Rules { get; private set; }
    private bool active;
    private int pulse;
    private Pawn source;
    private static readonly System.Collections.Generic.Dictionary<string, HediffDef> definitions = new();

    //按短名缓存本模组的效果定义。
    internal static HediffDef Def(string key)
    {
        if (!definitions.TryGetValue(key, out var def)) definitions[key] = def = HediffDef.Named("NingshaRoad_" + key);
        return def;
    }

    //按定义去重，刷新时不重置已触发的周期进度。
    internal static Hediff_RoadEffect Give(Pawn pawn, HediffDef def, int time = 0, Pawn instigator = null)
    {
        var effect = (Hediff_RoadEffect)pawn.health.GetOrAddHediff(def);
        if (time > 0) effect.duration = effect.ageTicks + time;
        if (instigator != null) effect.source = instigator;
        return effect;
    }

    //只在创建或读档时获取一次扩展，受击和计时使用同一个引用。
    public override void PostMake()
    {
        base.PostMake();
        Rules = def.GetModExtension<RoadEffectRules>();
    }

    public override bool ShouldRemove => base.ShouldRemove || duration > 0 && ageTicks >= duration;

    //没有触发规则的普通状态无需检查生命或计时器。
    public override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        var rule = Rules;
        if (rule == null) return;
        if (cooldown > 0) cooldown = Math.Max(0, cooldown - delta);
        if (rule.lowHealthEffect != null && pawn.IsHashIntervalTick(rule.checkTicks, delta))
        {
            float health = pawn.health.summaryHealth.SummaryHealthPercent;
            if (!active && cooldown == 0 && health < rule.triggerBelow)
            {
                pawn.health.GetOrAddHediff(rule.lowHealthEffect);
                active = true;
                cooldown = rule.cooldownTicks;
            }
            else if (active && health >= rule.clearAt) StopBonus();
        }
        if (rule.pulseDef == null || rule.pulseTicks <= 0 || pawn.Dead) return;
        pulse += delta;
        while (pulse >= rule.pulseTicks && !pawn.Dead)
        {
            pulse -= rule.pulseTicks;
            pawn.TakeDamage(new DamageInfo(rule.pulseDef, rule.pulseDamage, instigator: source));
        }
    }

    //失去来源时同步清除已激活的低生命增益。
    public override void PostRemoved()
    {
        if (active && Rules?.lowHealthEffect != null) StopBonus();
        base.PostRemoved();
    }

    //保留触发冷却，避免在阈值附近来回叠加。
    private void StopBonus()
    {
        active = false;
        var buff = pawn.health.hediffSet.GetFirstHediffOfDef(Rules.lowHealthEffect);
        if (buff != null) pawn.health.RemoveHediff(buff);
    }

    //只由武器近战命中附加状态，避免周期伤害再次触发。
    public override void Notify_PawnDamagedThing(Thing thing, DamageInfo damage, DamageWorker.DamageResult result)
    {
        if (Rules?.meleeEffect != null && thing is Pawn { Dead: false } victim &&
            damage.Weapon?.IsMeleeWeapon == true && result.totalDamageDealt > 0)
            Give(victim, Rules.meleeEffect, Rules.meleeTicks, pawn);
    }

    //剩余护盾和触发状态随存档恢复。
    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) Rules = def.GetModExtension<RoadEffectRules>();
        Scribe_Values.Look(ref duration, "duration");
        Scribe_Values.Look(ref shield, "shield");
        Scribe_Values.Look(ref pulse, "pulse");
        Scribe_Values.Look(ref active, "active");
        Scribe_Values.Look(ref cooldown, "cooldown");
        Scribe_References.Look(ref source, "source");
    }
}
