using System.Collections.Generic;
using Verse;

namespace NingshaRaceLib.Rogue;

//往昔关卡共享的运行参数。历史区可引用独立规则，地图入口可单独覆盖预算。
public sealed class RoadRulesDef : Def
{
    public int maxPawns, maxLoot, maxFire, maxParticles;
    public PawnKindDef defaultMerchant;
    public RimWorld.TraderKindDef defaultTrader;
    public int stormDelay, stormInterval, stormDuration, dustInterval, dustLifetime;
    public float dustSize;
    public HediffDef stormEffect, poisonResistance;
    public DamageDef poisonDamageDef;
    public int poisonDelay, poisonInterval;
    public float poisonDamage;
    public int revealCount, openingRipples, fatalBleedTicks;
    public int environmentCooldownDays;

    //默认规则也要校验，避免无效计时或无限制的关卡。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var message in base.ConfigErrors()) yield return message;
        if (defaultMerchant == null || defaultTrader == null) yield return "商人的角色类型和交易类型不能为空";
        if (maxPawns <= 0 || maxLoot <= 0 || maxFire <= 0 || maxParticles <= 0)
            yield return "关卡角色、物品、火焰和粒子预算都必须为正整数";
        if (stormDelay < 0 || stormInterval <= 0 || stormDuration <= 0 || stormEffect == null ||
            dustInterval <= 0 || dustLifetime <= 0 || !float.IsFinite(dustSize) || dustSize < 0)
            yield return "沙暴的状态、计时或粒子参数无效";
        if (poisonDelay < 0 || poisonInterval <= 0 || poisonDamageDef == null || !float.IsFinite(poisonDamage) || poisonDamage < 0)
            yield return "毒瘴的计时或伤害参数无效";
        if (fatalBleedTicks < 0 || fatalBleedTicks >= int.MaxValue) yield return "濒死判定的剩余流血时间无效";
        if (revealCount < 0 || openingRipples < 0 || environmentCooldownDays < 0 ||
            environmentCooldownDays > int.MaxValue / RimWorld.GenDate.TicksPerDay)
            yield return "揭露数量、开局涟漪或环境遗物冷却无效";
    }
}
