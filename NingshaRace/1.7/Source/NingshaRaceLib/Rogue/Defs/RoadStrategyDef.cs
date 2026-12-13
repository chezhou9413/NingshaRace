using System.Collections.Generic;
using Verse;

namespace NingshaRaceLib.Rogue;

//开局策略集中定义初始物资、生命上限和整队效果。
public sealed class RoadStrategyDef : Def
{
    public string iconPath = "UI/Rogue/Strategy";
    public int soulCapacity = 3, startingSoul = 3, startingAsh, startingReason, startingEcho;
    public float priceFactor = 1f, bookWeight = 1f;
    public int randomBooks, qualityBonus, unlockClears = -1;
    public bool locked, forceRelic, openingRecruit;
    public HediffDef teamEffect;
    public List<ThingDefCountClass> supplies = new();

    private LoadedLanguage previewLanguage;
    private string preview;

    //开局与局内共用同一份策略说明，基础上限不含殖民地永久加成。
    internal string Preview
    {
        get
        {
            if (preview == null || previewLanguage != LanguageDatabase.activeLanguage)
            {
                previewLanguage = LanguageDatabase.activeLanguage;
                preview = description + "\n" + string.Join("、", Terms());
            }
            return preview;
        }
    }

    //初始资源、倍率和品质直接来自本策略的实际配置。
    private IEnumerable<string> Terms()
    {
        yield return string.Format(RoadText.Get("Ningsha_Strategy_Soul"), startingSoul, soulCapacity);
        if (startingAsh > 0) yield return RoadItems.Ash.label + " ×" + startingAsh;
        if (startingReason > 0) yield return RoadItems.Reason.label + " ×" + startingReason;
        if (startingEcho > 0) yield return RoadItems.Echo.label + " ×" + startingEcho;
        foreach (var item in supplies) yield return item.Label;
        if (randomBooks > 0) yield return string.Format(RoadText.Get("Ningsha_Strategy_Books"), randomBooks);
        if (bookWeight != 1f) yield return string.Format(RoadText.Get("Ningsha_Strategy_Weight"), bookWeight);
        if (priceFactor != 1f) yield return string.Format(RoadText.Get("Ningsha_Strategy_Price"), priceFactor);
        if (qualityBonus > 0) yield return string.Format(RoadText.Get("Ningsha_Strategy_Quality"), qualityBonus);
        if (teamEffect?.stages is { Count: 1 } && teamEffect.stages[0].statFactors is { } factors)
            foreach (var factor in factors) yield return factor.stat.label + " ×" + factor.value;
    }

    //避免无效的初始物资和价格倍率进入本局经济。
    public override IEnumerable<string> ConfigErrors()
    {
        foreach (var error in base.ConfigErrors()) yield return error;
        if (soulCapacity < 1 || startingSoul < 0 || startingSoul > soulCapacity || startingAsh < 0 || startingReason < 0 || startingEcho < 0 ||
            !float.IsFinite(priceFactor) || priceFactor <= 0) yield return "开局资源、魂上限或价格倍率无效";
        if (randomBooks < 0 || !float.IsFinite(bookWeight) || bookWeight <= 0 || qualityBonus < 0 || qualityBonus > 6)
            yield return "随机书本数量、技能书权重倍率或品质加档数无效";
        foreach (var supply in supplies)
            if (supply.thingDef == null || supply.count < 1) yield return "开局物品或数量无效";
    }
}
