using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//殖民地角色可以消耗一本带回的技能书学习对应技艺。
public sealed class CompUseEffect_RoadSkill : CompUseEffect
{
    private AbilityDef Ability => parent.def.GetModExtension<RoadCollectible>().ability;

    //已掌握的技艺不会再次消耗教材。
    public override AcceptanceReport CanBeUsedBy(Pawn pawn) =>
        pawn.abilities == null ? "无法学习技艺。" : Hediff_RoadStudy.Knows(pawn, Ability) ? "已经掌握这项技艺。" : AcceptanceReport.WasAccepted;

    //发放能力后只消耗所选堆叠中的一份。
    public override void DoEffect(Pawn pawn)
    {
        if (!CanBeUsedBy(pawn).Accepted) return;
        Hediff_RoadStudy.Learn(pawn, Ability);
        parent.SplitOff(1).Destroy();
    }
}
