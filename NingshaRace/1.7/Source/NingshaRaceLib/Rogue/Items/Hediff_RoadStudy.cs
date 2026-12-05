using System.Collections.Generic;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//记录通过书本实际习得的技艺，使同名武器的卸装不会撤走已学能力。
public sealed class Hediff_RoadStudy : Hediff
{
    private List<AbilityDef> studied = new();

    //分别识别长期习得的能力与仅由当前武器提供的能力。
    public static bool Knows(Pawn pawn, AbilityDef skill)
    {
        if (For(pawn)?.studied.Contains(skill) == true) return true;
        return pawn.abilities?.GetAbility(skill) != null &&
            pawn.equipment?.Primary?.TryGetComp<CompRoadSkillWeapon>()?.Props.abilityDef.Contains(skill) != true;
    }

    //取得这名角色自己的学习记录。
    private static Hediff_RoadStudy For(Pawn pawn) =>
        pawn.health.hediffSet.GetFirstHediffOfDef(RoadItems.NingshaRoad_Studied) as Hediff_RoadStudy;

    //只有真正读过的书本才能让能力在卸装后保留。
    public static bool FromBook(Pawn pawn, AbilityDef skill) => For(pawn)?.studied.Contains(skill) == true;

    //同一能力只交给原版能力管理器一次，沿用它已经开始的冷却。
    public static void Learn(Pawn pawn, AbilityDef skill)
    {
        var knowledge = For(pawn) ?? (Hediff_RoadStudy)pawn.health.AddHediff(RoadItems.NingshaRoad_Studied);
        if (!knowledge.studied.Contains(skill)) knowledge.studied.Add(skill);
        if (pawn.abilities.GetAbility(skill) == null) pawn.abilities.GainAbility(skill);
    }

    //复制体拥有独立记录，局内所学不会回写到现实原人。
    public override void CopyFrom(Hediff other)
    {
        base.CopyFrom(other);
        studied = new List<AbilityDef>(((Hediff_RoadStudy)other).studied);
    }

    //与对应角色一起保存已学能力。
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref studied, "studied", LookMode.Def);
    }
}
