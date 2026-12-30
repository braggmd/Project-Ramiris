using System.Collections.Generic;

namespace Remiris.Systems;

/// <summary>One entry point for DevTools.ValidateData: every systems-thread check (flag registry and save v2, the
/// shelter, the Heart bands, city world data). Empty = all good.</summary>
public static class SystemsData
{
    public static List<string> Validate()
    {
        var errs = new List<string>();
        errs.AddRange(FlagRegistry.ValidateData());
        errs.AddRange(Shelter.Validate());
        errs.AddRange(HeartBands.Validate());
        errs.AddRange(Virtues.Validate());
        errs.AddRange(FruitTree.Validate());   // 12/09 plan job 8: the fruit tree
        errs.AddRange(Items.Validate());
        errs.AddRange(Purse.Validate());
        errs.AddRange(DifficultyRows.Validate());
        errs.AddRange(SoulSave.Validate());
        errs.AddRange(Remiris.Core.AccessOptions.Validate());
        errs.AddRange(Remiris.Core.HoldToggle.Validate());
        errs.AddRange(Remiris.Core.InputBindings.Validate());
        errs.AddRange(SaveSafety.Validate());
        errs.AddRange(EmbodimentSurge.Validate());
        errs.AddRange(QuestCampaign.Validate());
        errs.AddRange(Remiris.Story.Encounters.Validate());
        errs.AddRange(QuestRewards.Validate());
        errs.AddRange(QuestTracker.Validate());
        errs.AddRange(QuestFightLint.Validate());
        errs.AddRange(Foci.Validate());          // plan phase 2 (12/10): foci
        errs.AddRange(Casts.Validate());         // build your own casts (12/29)
        errs.AddRange(Collectibles.Validate()); errs.AddRange(GlintSinks.Validate());  // plan phase 2 (12/10): glints and relics
        errs.AddRange(Growth.Validate());
        errs.AddRange(WorldMap.Validate());
        errs.AddRange(NgPlus.Validate());
        errs.AddRange(EndingTracker.Validate());
        errs.AddRange(Wealth.Validate());
        errs.AddRange(Bounties.Validate());
        errs.AddRange(LabyrinthPlan.Validate());
        errs.AddRange(Loot.Validate());
        errs.AddRange(Merchants.Validate());
        errs.AddRange(SmithWork.Validate());
        errs.AddRange(Fauna.Validate());   // 12/04: the sky whale is never hunted; reef warden and behemoth never on a board
        errs.AddRange(RoadEvents.Validate());   // 12/04: roadside world events, about 3 in 5 a fight
        errs.AddRange(CompanionTalks.Validate());   // 12/04: every companion arc has its beats and a way to play them
        errs.AddRange(CityWorks.Validate());    // 12/04: the city works cost 100,000 in all
        errs.AddRange(Completion.Validate());   // 12/04: nothing the record counts is out of reach
        errs.AddRange(QuestRemix.Validate());   // 12/04: NG+ quest remixes
        errs.AddRange(TalkSpots.Validate());
        errs.AddRange(AmbientLines.Validate());   // 12/10 systems lane: every bark, banter, law and street line has a way to play    // 12/04 v10: every silent talk has a spot, every road meeting a talk
        errs.AddRange(TalkRing.Validate());     // 12/09 v10 rulings: the talk ring tiers, lines and inputs (RAM-14, RAM-42)
        errs.AddRange(Coaching.Validate());     // 12/09 v10 rulings: the coaching reader (RAM-41)
        errs.AddRange(WorldCodex.Validate());
        errs.AddRange(RaidCycle.Validate());
        errs.AddRange(EcologySpawner.Validate());
        errs.AddRange(Achievements.Validate());
        errs.AddRange(LawDriver.Validate());
        errs.AddRange(Deeds.Validate());        // 12/30: what the districts remember has lines for every deed
        errs.AddRange(NightRules.Validate());   // 12/30: the rules of the night have their words
        errs.AddRange(DistrictPosts.Validate());   // 12/30: everyone on a rebuilt block has a post and words for it
        errs.AddRange(CompanionRules.Validate());
        errs.AddRange(WorldTime.Validate());
        errs.AddRange(Property.Validate());
        errs.AddRange(RabbitFolk.Validate());
        errs.AddRange(MusicRules.Validate());
        errs.AddRange(Ascension.Validate());
        errs.AddRange(Remiris.Platform.PlatformHub.Validate());
        errs.AddRange(WorldContentCheck.Validate());
        errs.AddRange(Remiris.Text.TextSelfTest.Validate());
        errs.AddRange(Remiris.Diagnostics.DiagnosticsSelfTest.Validate());
        errs.AddRange(QaRunner.Validate());
        errs.AddRange(Remiris.City.CityData.Validate());
        return errs;
    }
}
