using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//只回收遗物授予、且尚未通过书本学会的技艺。
public sealed class Hediff_RoadLoan : Hediff
{
    private List<AbilityDef> skills = new();
    public override bool ShouldRemove => base.ShouldRemove || skills.Count == 0;

    //已具备的技能由其原有来源管理。
    internal void Lend(AbilityDef skill)
    {
        pawn.abilities ??= new Pawn_AbilityTracker(pawn);
        pawn.abilities.GainAbility(skill);
        if (!skills.Contains(skill)) skills.Add(skill);
    }

    //最后一件提供该技能的遗物离身后才撤销。
    public override void TickInterval(int delta)
    {
        base.TickInterval(delta);
        if (!pawn.IsHashIntervalTick(60, delta)) return;
        for (int i = skills.Count - 1; i >= 0; i--)
        {
            var skill = skills[i];
            if (RoadActors.Items(pawn).Any(t => t.def.GetModExtension<RoadCollectible>()?.grantedSkill == skill)) continue;
            if (!Hediff_RoadStudy.FromBook(pawn, skill)) pawn.abilities.RemoveAbility(skill);
            skills.RemoveAt(i);
        }
    }

    //显式移除状态时同步释放借用的技能。
    public override void PostRemoved()
    {
        foreach (var skill in skills)
            if (!Hediff_RoadStudy.FromBook(pawn, skill)) pawn.abilities?.RemoveAbility(skill);
        base.PostRemoved();
    }

    //记录临时授权的来源范围。
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref skills, "loanSkills", LookMode.Def);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) skills.RemoveAll(skill => skill == null);
    }
}
