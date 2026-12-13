using System;
using System.Collections.Generic;
using NingshaRaceLib.Core.Defs;
using NingshaRaceLib.SandGolem.Lifecycle;
using NingshaRaceLib.SandGolem.Utility;
using RimWorld;
using Verse;

namespace NingshaRaceLib.Rogue;

//从定义生成能被玩家征召的沙傀残影，正式入场由战斗地图处理。
public static partial class RoadActors
{
    //复用沙傀生成许可、身份清理与玩家控制，每项配装都是实际装备。
    public static Pawn CreateEcho(PawnKindDef kind)
    {
        var kit = kind.GetModExtension<RoadEchoLoadout>() ?? throw new InvalidOperationException(kind.defName + (" " + RoadText.Get("Ningsha_Road_ActorsEcho_01")));
        var request = new PawnGenerationRequest(kind, Faction.OfPlayer, forceGenerateNewPawn: true,
            canGeneratePawnRelations: false, allowFood: false, allowAddictions: false, forceNoIdeo: true,
            forceNoBackstory: true, forbidAnyTitle: true, dontGiveWeapon: true, forceNoGear: true);
        var echo = SandGolemGenerationGate.GenerateForSummon(request);
        try
        {
            echo.Name = new NameSingle(kind.label);
            echo.health.AddHediff(DefOfRefs.NingshaRace_SandGolemMarker);
            SandGolemIdentityCleaner.Clean(echo);
            SandGolemUtility.StripNeedsAndRelations(echo);
            SandGolemUtility.EnsurePlayerControlComponents(echo);
            echo.equipment ??= new Pawn_EquipmentTracker(echo);
            echo.apparel ??= new Pawn_ApparelTracker(echo);
            echo.equipment.DestroyAllEquipment();
            echo.equipment.AddEquipment((ThingWithComps)MakeEchoItem(kit.weapon));
            foreach (var garment in kit.apparel) echo.apparel.Wear((Apparel)MakeEchoItem(garment));
            foreach (var carried in kit.inventory)
                if (!echo.inventory.innerContainer.TryAdd(MakeEchoItem(carried), false))
                    throw new InvalidOperationException("残影无法携带 " + carried.label);
            if (kit.combatState != null) echo.health.AddHediff(kit.combatState);
            if (kit.melee >= 0 && echo.skills != null)
            {
                var melee = echo.skills.GetSkill(SkillDefOf.Melee);
                melee.Level = kit.melee;
                melee.passion = Passion.Minor;
            }
            foreach (var effect in kit.initialHealth) echo.health.GetOrAddHediff(effect);
            if (echo.story != null)
            {
                if (kit.body != null) echo.story.bodyType = kit.body;
                if (kit.hair != null) echo.story.hairDef = kit.hair;
                foreach (var trait in kit.traits) echo.story.traits.GainTrait(new Trait(trait));
            }
            if (kit.skills.Count != 0) echo.abilities ??= new Pawn_AbilityTracker(echo);
            foreach (var skill in kit.skills) echo.abilities.GainAbility(skill);
            return echo;
        }
        catch
        {
            DisposePawn(echo);
            throw;
        }
    }

    //使用物品定义支持的默认材料生成配装。
    private static Thing MakeEchoItem(ThingDef def) => ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
}

//残影的固定武器、配装与作战特性。
public sealed class RoadEchoLoadout : DefModExtension
{
    public ThingDef weapon;
    public List<ThingDef> apparel = new();
    public List<ThingDef> inventory = new();
    public HediffDef combatState;
    public int melee = -1;
    public BodyTypeDef body;
    public HairDef hair;
    public List<TraitDef> traits = new();
    public List<HediffDef> initialHealth = new();
    public List<AbilityDef> skills = new();
}
