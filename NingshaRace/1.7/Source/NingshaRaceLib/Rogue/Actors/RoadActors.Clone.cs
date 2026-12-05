using System.Linq;
using AlienRace;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//按原人的身体和经历创建独立的潜入者。
public static partial class RoadActors
{
    //只生成新的角色，不给他生成装备、亲属或殖民地关系。
    public static Pawn CreateDiver(Pawn original)
    {
        var request = new PawnGenerationRequest(original.kindDef, Faction.OfPlayer, forceGenerateNewPawn: true,
            canGeneratePawnRelations: false, allowFood: false, allowAddictions: false, forbidAnyTitle: true,
            fixedBiologicalAge: original.ageTracker.AgeBiologicalYearsFloat,
            fixedChronologicalAge: original.ageTracker.AgeChronologicalYearsFloat, fixedGender: original.gender,
            fixedIdeo: original.Ideo, forcedXenotype: original.genes?.Xenotype,
            developmentalStages: original.DevelopmentalStage, forceNoGear: true)
        { DontGivePreArrivalPathway = true, ForceNoIdeoGear = true };
        var diver = PawnGenerator.GeneratePawn(request);
        try
        {
            diver.Name = original.Name;
            diver.ageTracker.AgeBiologicalTicks = original.ageTracker.AgeBiologicalTicks;
            diver.ageTracker.AgeChronologicalTicks = original.ageTracker.AgeChronologicalTicks;
            diver.relations?.ClearAllRelations();
            diver.inventory?.DestroyAll();
            diver.apparel?.DestroyAll();
            diver.equipment?.DestroyAllEquipment();
            if (diver.genes != null)
                foreach (var generated in diver.genes.GenesListForReading.ToList()) diver.genes.RemoveGene(generated);
            CopyStory(original, diver);
            CopyGenes(original, diver);
            CopySkills(original, diver);
            CopyAppearance(original, diver);
            CopyHealth(original, diver);
            CopyAbilities(original, diver);
            diver.Notify_DuplicatedFrom(original);
            if (original.TryGetComp<AlienPartGenerator.AlienComp>() != null)
                AlienPartGenerator.AlienComp.CopyAlienData(original, diver);
            diver.health.AddHediff(RoadActorDefs.NingshaRoad_DiverSoul);
            diver.Drawer.renderer.SetAllGraphicsDirty();
            diver.Notify_DisabledWorkTypesChanged();
            return diver;
        }
        catch
        {
            DisposePawn(diver);
            throw;
        }
    }

    //复写背景和普通特性，基因产生的特性随后由对应的新基因生成。
    private static void CopyStory(Pawn original, Pawn diver)
    {
        diver.story.Childhood = original.story.Childhood;
        diver.story.Adulthood = original.story.Adulthood;
        diver.story.favoriteColor = original.story.favoriteColor;
        diver.story.traits.allTraits.Clear();
        foreach (var trait in original.story.traits.allTraits)
            if (trait.sourceGene == null) diver.story.traits.GainTrait(new Trait(trait.def, trait.Degree, trait.ScenForced));
    }

    //在基因赋予的热情修饰生效后复写技能，避免同一份基因热情计算两次。
    private static void CopySkills(Pawn original, Pawn diver)
    {
        diver.skills.skills.Clear();
        foreach (var skill in original.skills.skills)
            diver.skills.skills.Add(new SkillRecord(diver, skill.def)
            {
                levelInt = skill.levelInt, passion = skill.passion,
                xpSinceLastLevel = skill.xpSinceLastLevel, xpSinceMidnight = skill.xpSinceMidnight
            });
    }

    //保存原人的内源、异源基因和覆盖关系，并将每个基因绑定到新角色。
    private static void CopyGenes(Pawn original, Pawn diver)
    {
        if (original.genes == null || diver.genes == null) return;
        diver.genes.SetXenotypeDirect(original.genes.Xenotype);
        diver.genes.xenotypeName = original.genes.xenotypeName;
        diver.genes.iconDef = original.genes.iconDef;
        var copied = new System.Collections.Generic.Dictionary<Gene, Gene>();
        foreach (var gene in original.genes.Endogenes) copied.Add(gene, diver.genes.AddGene(gene.def, false));
        foreach (var gene in original.genes.Xenogenes) copied.Add(gene, diver.genes.AddGene(gene.def, true));
        foreach (var entry in copied)
            entry.Value.overriddenByGene = entry.Key.overriddenByGene == null ? null : copied[entry.Key.overriddenByGene];
    }

    //同步发型、肤色、体型、胡须及纹身，保留原版图像系统使用的数据。
    private static void CopyAppearance(Pawn original, Pawn diver)
    {
        diver.story.headType = original.story.headType;
        diver.story.bodyType = original.story.bodyType;
        diver.story.hairDef = original.story.hairDef;
        diver.story.HairColor = original.story.HairColor;
        diver.story.SkinColorBase = original.story.SkinColorBase;
        diver.story.skinColorOverride = original.story.skinColorOverride;
        diver.story.furDef = original.story.furDef;
        if (original.style == null || diver.style == null) return;
        diver.style.beardDef = original.style.beardDef;
        if (!ModsConfig.IdeologyActive) return;
        diver.style.BodyTattoo = original.style.BodyTattoo;
        diver.style.FaceTattoo = original.style.FaceTattoo;
    }

    //整体复制已存在的健康记录，避免逐个模拟受伤时额外生成缺失部位或合并伤口。
    private static void CopyHealth(Pawn original, Pawn diver)
    {
        var set = diver.health.hediffSet;
        set.hediffs.Clear();
        foreach (var existing in original.health.hediffSet.hediffs)
        {
            var copy = HediffMaker.MakeHediff(existing.def, diver, existing.Part);
            copy.CopyFrom(existing);
            copy.tickAdded = existing.tickAdded;
            copy.sourceHediffDef = existing.sourceHediffDef;
            copy.sourceToolLabel = existing.sourceToolLabel;
            if (existing.Visible) copy.SetVisible();
            if (copy.TryGetComp<HediffComp_TendDuration>() is { } care && existing.TryGetComp<HediffComp_TendDuration>() is { } oldCare)
            {
                care.tendTicksLeft = oldCare.tendTicksLeft;
                care.tendQuality = oldCare.tendQuality;
            }
            if (copy is Hediff_MissingPart missing && existing is Hediff_MissingPart old)
            {
                missing.IsFresh = old.IsFresh;
                missing.lastInjury = old.lastInjury;
            }
            set.hediffs.Add(copy);
        }
        set.DirtyCache();
        diver.abilities?.Notify_TemporaryAbilitiesChanged();
        diver.health.Notify_HediffChanged(null);
        diver.needs.AddOrRemoveNeedsAsAppropriate();
    }

    //同步已有能力和剩余冷却，不让新生成角色额外获得随机能力。
    private static void CopyAbilities(Pawn original, Pawn diver)
    {
        if (original.abilities == null || diver.abilities == null) return;
        foreach (var granted in diver.abilities.abilities.ToList())
            if (original.abilities.GetAbility(granted.def) == null) diver.abilities.RemoveAbility(granted.def);
        foreach (var ability in original.abilities.abilities)
        {
            if (diver.abilities.GetAbility(ability.def) == null) diver.abilities.GainAbility(ability.def);
            if (ability.CooldownTicksRemaining > 0)
                diver.abilities.GetAbility(ability.def).StartCooldown(ability.CooldownTicksRemaining);
        }
    }
}
