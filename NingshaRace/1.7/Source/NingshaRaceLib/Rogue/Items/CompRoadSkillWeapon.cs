using ChezhouLib.Comp;
using Verse;

namespace NingshaRaceLib.Rogue;

//凝砂带技艺的武器卸装时，只收回仍然依赖此武器的能力。
public sealed class CompRoadSkillWeapon : CompAbilityGiver_Direct
{
    //保留书本所授的能力实例及其剩余冷却。
    public override void Notify_Unequipped(Pawn pawn)
    {
        if (pawn.abilities == null) return;
        foreach (var skill in Props.abilityDef)
            if (!Hediff_RoadStudy.FromBook(pawn, skill)) pawn.abilities.RemoveAbility(skill);
    }
}
