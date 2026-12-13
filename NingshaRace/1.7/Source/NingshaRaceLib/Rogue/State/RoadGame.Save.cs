using Verse;

namespace NingshaRaceLib.Rogue;

public sealed partial class RoadGame
{
    //实物只由当前容器或关卡地图深存，其他关联使用引用。
    public override void ExposeData()
    {
        Scribe_Collections.Look(ref previewPawns, "roadPreviewPawns", true, LookMode.Reference);
        Scribe_Values.Look(ref profileId, "roadProfileId");
        Scribe_Collections.Look(ref unlockedRegions, "roadUnlockedRegions", LookMode.Value);
        Scribe_Collections.Look(ref permanent, "roadPermanent", LookMode.Value);
        Scribe_References.Look(ref merchant, "roadMerchant");
        Scribe_Collections.Look(ref recruitOrigins, "roadRecruitOrigins", LookMode.Value, LookMode.Value);
        ExposeField();
        Scribe_Values.Look(ref phase, "roadPhase");
        Scribe_Defs.Look(ref region, "roadRegion");
        Scribe_Defs.Look(ref strategy, "roadStrategy");
        Scribe_Values.Look(ref currentId, "roadCurrentStop");
        Scribe_Values.Look(ref selectedId, "roadSelectedStop");
        Scribe_Collections.Look(ref stops, "roadStops", LookMode.Deep);
        Scribe_Defs.Look(ref encounterOverride, "roadOptionalEncounter");
        Scribe_Defs.Look(ref completedEnding, "roadEnding");
        Scribe_Values.Look(ref pendingLayer, "roadNextLayer");
        Scribe_Values.Look(ref encounterTier, "roadEncounterTier");
        Scribe_Deep.Look(ref recruitPrize, "roadRecruitPrize");
        Scribe_Values.Look(ref recruitReturn, "roadRecruitReturn");
        Scribe_Defs.Look(ref choiceEnding, "roadChoiceEnding");
        Scribe_Values.Look(ref pendingOption, "roadBattleOption", -1);
        Scribe_Values.Look(ref recruitDraw, "roadRecruitDraw");
        Scribe_Values.Look(ref hiddenPass, "roadHiddenPass");
        Scribe_Collections.Look(ref optionStock, "roadNodeOptions", LookMode.Deep);
        Scribe_References.Look(ref original, "roadOriginal");
        Scribe_References.Look(ref altar, "roadAltar");
        Scribe_References.Look(ref homeMap, "roadHomeMap");
        Scribe_References.Look(ref levelMap, "roadLevelMap");
        Scribe_Values.Look(ref homeCell, "roadHomeCell");
        Scribe_Values.Look(ref instanceId, "roadInstance");
        Scribe_Values.Look(ref outcome, "roadOutcome");
        Scribe_Values.Look(ref exitReason, "roadExitReason");
        Scribe_Values.Look(ref fullReturn, "roadFullReturn");
        Scribe_Values.Look(ref payoutCommitted, "roadPayoutCommitted");
        Scribe_Collections.Look(ref extractionSelection, "roadExtractionSelection", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref layer, "roadLayer", 1);
        Scribe_Values.Look(ref seed, "roadSeed");
        Scribe_Values.Look(ref dice, "roadDice", -1);
        Scribe_Values.Look(ref openings, "roadOpenings");
        Scribe_Values.Look(ref clears, "roadClears");
        Scribe_Values.Look(ref trueEndings, "roadTrueEndings");
        Scribe_Values.Look(ref falseEndings, "roadFalseEndings");
        Scribe_Values.Look(ref lessons, "roadLessons");
        Scribe_Values.Look(ref ripples, "roadRipples");
        Scribe_Values.Look(ref looseness, "roadLooseness");
        Scribe_Values.Look(ref lastDeathLayer, "roadLastDeathLayer");
        Scribe_Deep.Look(ref reserve, "roadReserve", this);
        Scribe_Deep.Look(ref relics, "roadRelicHolder", this);
        Scribe_Deep.Look(ref payout, "roadPayout", this);
        Scribe_Collections.Look(ref roster, "roadRoster", true, LookMode.Reference);
        Scribe_Collections.Look(ref visited, "roadVisited", LookMode.Value);
        Scribe_Collections.Look(ref offers, "roadOffers", LookMode.Deep);
        Scribe_Collections.Look(ref candidates, "roadCandidates", LookMode.Def);
        Scribe_Collections.Look(ref obtainedRelics, "roadRelics", LookMode.Def);
        Scribe_Collections.Look(ref acquiredTotals, "roadGains", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref blockedStops, "roadBlocked", LookMode.Value);
        Scribe_Values.Look(ref settlingId, "roadSettling");
        Scribe_Values.Look(ref rewardNote, "roadRewardNote");
        Scribe_Defs.Look(ref replacementNode, "roadReplacementNode");
        Scribe_Values.Look(ref grantedCount, "roadGranted");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            permanent ??= new();
            unlockedRegions ??= new();
            acquiredTotals ??= new();
            blockedStops ??= new();
            reserve ??= new ThingOwner<Pawn>(this);
            relics ??= new RoadRelicHolder(this);
            payout ??= new RoadPayout(this);
            extractionSelection ??= new();
            stops ??= new(); optionStock ??= new();
            stopIndex = null;
            roster ??= new(); visited ??= new(); offers ??= new();
            previewPawns ??= new();
            candidates ??= new(); obtainedRelics ??= new(); recruitOrigins ??= new();
        }
    }
}
