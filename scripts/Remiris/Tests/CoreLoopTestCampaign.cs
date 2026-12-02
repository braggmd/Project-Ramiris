using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Campaign Acts 1-5 with draft story (Oriid 12/02). Tag: campaign.</summary>
public partial class CoreLoopTest
{
    async Task CampaignTests()
    {
        ReleaseAll();
        var home = P.GlobalPosition;
        // the LOCKED ending matrix
        bool matrix = Campaign.EndingFor(6, 7, 100) == "best" && Campaign.EndingFor(2, 7, 100) == "best"
                      && Campaign.EndingFor(6, 6, 0) == "good" && Campaign.EndingFor(6, 0, 60) == "good" && Campaign.EndingFor(6, 5, 50) == "bad"
                      && Campaign.EndingFor(4, 6, 0) == "temp" && Campaign.EndingFor(3, 6, 0) == "temp" && Campaign.EndingFor(2, 6, 0) == "bad"
                      && Campaign.EndingFor(5, 0, 0) == "bad";
        bool drafts = StoryDraft.Keys.Count() > 40 && StoryDraft.Priests.Length == 6 && StoryDraft.Priests.Count(p => p.Canon) == 1
                      && StoryDraft.Priests[0].Name == "Cassius Thorne" && StoryDraft.Trials.Length == 7
                      && !StoryDraft.Keys.Select(k => StoryDraft.Get(k).Body).Any(b => b.Contains("combo", System.StringComparison.OrdinalIgnoreCase));
        Check(matrix && drafts, "campaign the ending matrix follows canon (Best, Good, Temp, Bad) and the draft text covers six priests, seven trials, and says sync",
            $"matrix={matrix} drafts={drafts} keys={StoryDraft.Keys.Count()}", "campaign");

        StoryFlags.ClearPrefix("campaign."); StoryFlags.ClearPrefix("household.");
        var c = Campaign.Begin(GetTree().CurrentScene, P, "lockdown");
        var seen = new System.Collections.Generic.List<string>();
        bool spareSeen = false;
        for (int i = 0; i < 4000 && IsInstanceValid(c) && !c.Finished; i++)
        {
            if (c.Chapter != "" && (seen.Count == 0 || seen[^1] != c.Chapter)) seen.Add(c.Chapter);
            if (c.Ui != null && c.Ui.CardOpen)
            {
                // spare the first optional priest to exercise the Act 4 rule
                if (c.Ui.CardBody.Contains("Another face") && !spareSeen) { spareSeen = true; c.Ui.Choice = 1; }
                else c.Ui.Choice = 0;
            }
            else c.DebugComplete();
            await Frames(2);
        }
        bool walked = c.Finished && Campaign.Order.All(ch => StoryFlags.Has(Campaign.FlagChapter + ch)) && seen.SequenceEqual(Campaign.Order.Where(seen.Contains));
        Check(walked, "campaign runs Lockdown Day 1, Acts 1-5 and the ending in order (each objective skipped)",
            $"finished={c.Finished} chapters={string.Join(",", seen)}", "campaign");
        bool flags = StoryFlags.Has(LockdownDay1.FlagNone) && StoryFlags.Has("campaign.awakened") && StoryFlags.Has(Campaign.FlagPriestDead + "veyl")
                     && StoryFlags.Has(Campaign.FlagPriestDead + "cassius") && StoryFlags.Has("campaign.merrick.down")
                     && StoryFlags.Has(Campaign.FlagEnding + c.Ending) && !P.ChildMode;
        Check(flags, "campaign sets the story flags along the way and grows the kid up in Act 1",
            $"ending={c.Ending} priests down={Campaign.PriestsDown()} trials={Campaign.TrialsDone()} grammar={Campaign.GrammarPct()}% child={P.ChildMode}", "campaign");
        var save = SaveSystem.Read(SaveSystem.Checkpoint);
        bool saved = save != null && save.Phase == "campaign" && save.Checkpoint == "end";
        Check(saved, "campaign autosaves at each chapter start so Continue resumes at that chapter",
            $"phase={save?.Phase} chapter={save?.Checkpoint}", "campaign");

        c.Shutdown();
        await Frames(3);
        StoryFlags.ClearPrefix("campaign."); StoryFlags.ClearPrefix("household."); StoryFlags.ClearPrefix("lockdown.");
        P.SetChildMode(false); P.CutsceneLock = false; P.DeathOverride = null;
        P.RespawnAt(home, 0f);
        await Frames(5);
    }
}
