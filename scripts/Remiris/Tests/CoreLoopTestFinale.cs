using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>Design audit 12/16, job 9 (connect the finale). Tag: finale.</summary>
public partial class CoreLoopTest
{
    async Task FinaleTests()
    {
        ReleaseAll();
        // every story boss has a boss file the driver can play
        var keys = new[] { "cassius", "merrick", "varn", "kessel", "ondrak", "saur", "ruhl" };
        var errs = new List<string>();
        var files = keys.Select(k => (k, f: Campaign.FinaleBossFile(k), d: BossData.Load(Campaign.FinaleBossFile(k), errs))).ToList();
        bool data = errs.Count == 0 && files.All(x => x.d != null && !x.d.NoFight && x.d.Moves.Count > 0)
            && files.First(x => x.k == "cassius").f == "archon_cassius" && files.First(x => x.k == "merrick").f == "army_wade" && files.First(x => x.k == "varn").f == "hunt_almoner";
        Check(data, "finale every story boss (Cassius, Wade, the five priests) has its own boss file with moves for the boss driver",
            $"errs={string.Join(";", errs.Take(3))} files={string.Join(",", files.Select(x => x.k + ":" + x.f + ":" + (x.d?.Moves.Count ?? -1)))}", "finale");

        // one ending rule: the places answer exactly when the rule opens one of their endings
        var fgWas = Virtues.GrammarPct;
        StoryFlags.Clear(); EndingPlaces.Reset();
        var perrs = new List<string>(); if (!EndingPlaces.Loaded) EndingPlaces.Load(perrs);
        bool Agree() => EndingPlaces.All.All(p => EndingPlaces.Answers(p) == (p.Answers.All(QuestCheck.Holds) && EndingRule.EndingsOf(p.Ending).Any(Virtues.EndingOpen)));
        Virtues.GrammarPct = () => 70;
        bool clean70 = Agree() && EndingPlaces.Answers(EndingPlaces.Of("seal_stone")) && !EndingPlaces.Answers(EndingPlaces.Of("tether_line")) && EndingRule.Word(0, false, 70, false) == "good";
        Virtues.GrammarPct = () => 30;
        bool clean30 = Agree() && !EndingPlaces.Answers(EndingPlaces.Of("seal_stone")) && EndingRule.Word(0, false, 30, false) == "bad";
        StoryFlags.Set(EndingRule.FlagEvilRun);
        bool evil = Agree() && EndingPlaces.Answers(EndingPlaces.Of("tether_line")) && !EndingPlaces.Answers(EndingPlaces.Of("seal_stone")) && EndingRule.Word(0, true, 100, EndingRule.EvilRun) == "bad";
        StoryFlags.Clear(); StoryFlags.Set(EndingRule.FlagBestReady);
        bool best = Agree() && EndingPlaces.Answers(EndingPlaces.Of("stair_of_seven")) && !EndingPlaces.Answers(EndingPlaces.Of("seal_stone"));
        Virtues.GrammarPct = fgWas;
        StoryFlags.Clear();
        Check(clean70 && clean30 && evil && best && Campaign.EndingsAtPlaces,
            "finale one ending rule: the moon places are on by default and answer exactly when the rule opens one of their endings (clean run with Field Grammar 60 at the seal stone, under 60 nowhere, evil runs at the evil places, Best at the stair)",
            $"clean70={clean70} clean30={clean30} evil={evil} best={best} places={Campaign.EndingsAtPlaces} errs={perrs.Count}", "finale");

        // a played Chapter 4 to the end: Wade and Cassius on their files, the places, the Celestial's fight, the ending files
        var root = GetTree().CurrentScene;
        StoryFlags.Clear(); QuestLog.Reset(); StoryFeeds.Reset(); EndingPlaces.Reset();
        var c = Campaign.Begin(root, P, "4");
        bool sawCelestial = false, sawPlaces = false;
        for (int i = 0; i < 60000 && !c.Finished; i++)
        {
            if (c.Ui != null && c.Ui.CardOpen) c.Ui.Choice = 0;
            else if (i % 20 == 19) c.DebugComplete();
            sawCelestial |= c.Celestial != null;
            sawPlaces |= (c.Objective.Contains("Five places") || c.Objective.Contains("Nothing in this room"));
            await Frames(1);
        }
        bool bosses = c.FinaleBossesLoaded.GetValueOrDefault("merrick") == "army_wade" && c.FinaleBossesLoaded.GetValueOrDefault("cassius") == "archon_cassius"
            && StoryFlags.Has("campaign.merrick.down") && StoryFlags.Has(Campaign.FlagPriestDead + "cassius");
        bool early = WorldState.Get(EndingRun.CauseKey) is "city" or "seal";   // the Unmaking can fire before the places (canon)
        bool moon = early || sawPlaces && sawCelestial && StoryFlags.All.Any(f => f.StartsWith("celestial.fight."));
        bool ended = c.Finished && c.Ending.Length > 0 && StoryFlags.Has("ending.chosen") && EndingRun.Cycle.Length > 0;
        Check(bosses && moon && ended,
            "finale a played Chapter 4 to the end: Wade and Cassius fight on their own boss files, then the five places with the Celestial's tier 1 around them, the committed ending's route, and the ending files",
            $"bosses={string.Join(",", c.FinaleBossesLoaded.Select(kv => kv.Key + ":" + kv.Value))} merrick={StoryFlags.Has("campaign.merrick.down")} cassius={StoryFlags.Has(Campaign.FlagPriestDead + "cassius")} early={early} places={sawPlaces} celestial={sawCelestial} fight={string.Join(",", StoryFlags.All.Where(f => f.StartsWith("celestial.fight.")))} finished={c.Finished} ending={c.Ending} cycle={EndingRun.Cycle} files={c.EndingFiles.Count}", "finale");
        c.Shutdown();
        Remiris.Systems.QuestCampaign.Stop();
        await Frames(3);
        StoryFlags.Clear(); QuestLog.Reset();
        P.Inventory.LoadDebugKit();
        AgeStage.Set(Age.Adult);
    }
}
