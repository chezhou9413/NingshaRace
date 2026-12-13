using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//与策划分表中的分类一致。
public enum RoadRelicCategory { 生体意志, 灵械方程, 彷徨故知 }

//将局内拾取物关联到技能书或遗物的真实效果。
public sealed class RoadCollectible : DefModExtension
{
    public AbilityDef ability;
    public bool relic, revealNodes, unlockPass, includeDiver;
    public int revealCount;
    public RoadNodeDef replacementNode;
    public bool revive;
    public int reviveCooldownDays, pushDistance, environmentCooldownDays = -1;
    public float pushRadius;
    public RoadRelicCategory category;
    public bool unique = true;
    public string rarity = "普通";
    public HediffDef teamEffect, fieldEffect, summonEffect;
    public AbilityDef grantedSkill;
    public bool grantCarrier = true, grantEchoes = true;
    public string field;
    public WeatherDef weather;
    public List<ThingDefCountClass> gains = new();
    public List<ThingDefCountClass> supplies = new();
    public bool cleanseOnEntry;
    public int cleanseCount = 1;
    public HediffDef carrierEffect;
    public float healOnAcquire;

    private LoadedLanguage detailsLanguage;
    private string details;

    //卡片和物品说明共用同一份数值，首次展开或切换语言时才拼接。
    internal string Details
    {
        get
        {
            if (details == null || detailsLanguage != LanguageDatabase.activeLanguage)
            {
                detailsLanguage = LanguageDatabase.activeLanguage;
                details = string.Join("\n", DetailLines());
            }
            return details;
        }
    }

    //只显示定义上配置的效果，技能书与技能按钮取相同的数值。
    private IEnumerable<string> DetailLines()
    {
        if (ability?.comps?.OfType<CompProperties_RoadArt>().FirstOrDefault() is { } art)
        {
            if (art.art is RoadArtKind.Breath or RoadArtKind.Cleave && art.radius == 0)
                yield return string.Format(RoadText.Get("Ningsha_Art_Length"), art.Reach(ability));
            foreach (var line in art.ExtraStatSummary()) yield return line;
        }
        if (gains.Count > 0) yield return string.Format(RoadText.Get("Ningsha_Relic_Gains"), string.Join("、", gains.Select(g => g.Label)));
        if (healOnAcquire > 0) yield return string.Format(RoadText.Get("Ningsha_Relic_Heal"), healOnAcquire.ToStringPercent());
        if (cleanseOnEntry) yield return string.Format(RoadText.Get("Ningsha_Relic_Cleanse"), cleanseCount);
        if (revive) yield return string.Format(RoadText.Get("Ningsha_Relic_Revival"), reviveCooldownDays, pushRadius, pushDistance);
        if (weather != null || supplies.Count > 0) yield return string.Format(RoadText.Get("Ningsha_Relic_Cooldown"), EnvironmentDays);
        if (carrierEffect?.stages is { Count: 1 } && carrierEffect.stages[0].statFactors is { } factors)
            foreach (var factor in factors) yield return factor.stat.label + " ×" + factor.value;
        if (carrierEffect?.GetModExtension<RoadEffectRules>() is not { } rule) yield break;
        if (rule.lowHealthEffect != null)
            yield return string.Format(RoadText.Get("Ningsha_Relic_Trigger"), rule.triggerBelow.ToStringPercent(),
                rule.lowHealthEffect.label, rule.clearAt.ToStringPercent(), rule.cooldownTicks);
        if (rule.cooldownAbility != null)
            yield return string.Format(RoadText.Get("Ningsha_Relic_SkillCooldown"), rule.cooldownAbility.label, rule.cooldownFactor);
        if (rule.heatDealt != 1f || rule.heatTaken != 1f)
            yield return string.Format(RoadText.Get("Ningsha_Relic_Heat"), rule.heatDealt, rule.heatTaken);
    }

    //现实中的环境遗物用全局冷却，单件遗物可以覆写天数。
    internal int EnvironmentDays => environmentCooldownDays < 0
        ? RoadActorDefs.NingshaRoad_DefaultRules.environmentCooldownDays : environmentCooldownDays;

    //复苏必须能找到持有状态与对应的实物。
    public override IEnumerable<string> ConfigErrors()
    {
        if (!RoadRoll.Probability(healOnAcquire) || revealCount < 0 || cleanseOnEntry && cleanseCount <= 0)
            yield return "获得治疗比例、进场净化数量或揭露数量无效";
        if (revive && (!relic || carrierEffect?.hediffClass != typeof(Hediff_RoadRelic)))
            yield return "复苏遗物需指定 Hediff_RoadRelic 携带效果";
        if (reviveCooldownDays < 0 || reviveCooldownDays > int.MaxValue / GenDate.TicksPerDay ||
            environmentCooldownDays < -1 || environmentCooldownDays > int.MaxValue / GenDate.TicksPerDay ||
            !float.IsFinite(pushRadius) || pushRadius < 0 || pushRadius >= GenRadial.MaxRadialPatternRadius || pushDistance < 0)
            yield return "遗物冷却天数或击退范围无效";
        if (!field.NullOrEmpty() && field is not ("Sandstorm" or "Poison")) yield return "未知场地效果 " + field;
        if (replacementNode != null && replacementNode.kind is "boss" or "final") yield return "遗物不能用关底节点替换普通地点";
    }
}
