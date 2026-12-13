using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    static readonly string[] AfterTalks = { "after_morning", "after_job_house", "after_job_cell", "after_job_dark", "after_candidate", "after_echo" };

    /// <summary>12/13 After chapter: the ending opens the after (or not), its quests and talks load, it plays to the echo,
    /// and the echo's New Game+ carries the knowledge ledger with Remember open. Tag: after.</summary>
    async Task AfterChapterTests()
    {
        // which endings open the after, and which keep the Flame in the open (Oriid 12/13: in the open after a good ending)
        bool table = EndingRun.Nine.Count(Campaign.OpensAfter) == 7 && !Campaign.OpensAfter("damnation") && !Campaign.OpensAfter("the_unmaking")
                     && Campaign.AfterInOpen("ascension") && Campaign.AfterInOpen("the_parting") && !Campaign.AfterInOpen("iron_seal") && !Campaign.AfterInOpen("redemption");
        var errs = new List<string>();
        var route = QuestData.LoadRoute(Campaign.AfterRoute, errs, null);
        var talkErrs = new List<string>();
        foreach (var t in AfterTalks) if (Dialogue.Load(t, talkErrs) == null) talkErrs.Add(t + " did not load");
        bool journal = route != null && route.Quests.All(q => QuestText.Goal(q).Length > 0 && !QuestText.Goal(q).Contains("TODO"));
        bool handBack = Campaign.ActHandBack.TryGetValue(Campaign.AfterRoute, out var next) && next == "done" && Campaign.ChapterId("after") == "after";
        Check(table && route != null && route.Quests.Length == 6 && route.Quests[0] == Campaign.AfterFirstQuest && route.Quests[^1] == "q_after_echo"
              && errs.Count == 0 && talkErrs.Count == 0 && journal && handBack,
            "the After chapter opens after every ending but Damnation and the Unmaking, keeps the Flame in the open after the five that leave the city whole, and its six quests and talks load with journal goals",
            $"table={table} quests={route?.Quests.Length} errs=[{string.Join("; ", errs.Concat(talkErrs).Take(4))}] journal={journal} handBack={handBack}", "after");

        // play it: a jump to the After chapter runs the route to the echo (the bot stays)
        var saved = StoryFlags.All.ToList();
        var root = GetTree().CurrentScene;
        Campaign c = null;
        bool finished = false, open = false, stayed = false, cellFight = false, darkFight = false; string order = "";
        Campaign.AfterRestarts = false;
        try
        {
            StoryFlags.Clear(); QuestLog.Reset(); StoryFeeds.Reset();
            c = Campaign.Begin(root, P, "after");
            for (int i = 0; i < 30000 && IsInstanceValid(c) && !c.Finished; i++)
            {
                if (c.Ui != null && c.Ui.CardOpen) c.Ui.Choice = 0;
                else if (i % 20 == 19) c.DebugComplete();
                cellFight |= c.FightObjective.Contains("cistern");
                darkFight |= c.FightObjective.Contains("Dustveil");
                await Frames(1);
            }
            finished = c.Finished;
            open = StoryFlags.Has(Campaign.FlagAfterOpen);
            stayed = StoryFlags.Has("after.stayed") && c.NextLife == null && StoryFlags.Has("quest.after_echo.done");
            order = string.Join(",", c.QuestOrder);

            // the echo's other road: going back gathers the soul with the knowledge ledger
            var known = KnowledgeLedger.Entries.First();
            StoryFlags.Set(known.Flag); StoryFlags.Set(Campaign.FlagGoBack);
            await c.AfterEcho(0);
        }
        finally
        {
            Campaign.AfterRestarts = true;
        }
        var soul = c?.NextLife;
        bool carries = soul != null && soul.Knows.Contains(KnowledgeLedger.Entries.First().Id);
        // and the next life starts knowing it, with Remember open
        bool applied = false;
        if (soul != null)
        {
            Rebirth.Apply(soul);
            applied = StoryFlags.Has(KnowledgeLedger.Entries.First().Flag) && StoryFlags.Has(StoryChapters.FlagRemember) && !StoryFlags.Has(Campaign.FlagGoBack);
        }
        if (c != null && IsInstanceValid(c)) c.Shutdown();
        await Frames(3);
        Remiris.Systems.QuestCampaign.Stop();
        QuestLog.Reset();
        StoryFlags.Load(saved);
        Check(finished && open && stayed && cellFight && darkFight,
            "the After chapter plays from the morning at the Flame's house through the three writ jobs (the cistern cell and the Dustveil lamps are fights) and your own candidate to the echo, and staying ends the campaign",
            $"finished={finished} open={open} stayed={stayed} cell={cellFight} dark={darkFight} order={order}", "after");
        // 12/13 continuity: NEW LIFE on the title begins again from the soul a finished run left; NEW GAME drops it
        {
            UI.TitleScreen.DryRun = true; SceneSwitcher.DryRun = true;
            var title = GD.Load<PackedScene>(SceneSwitcher.TitlePath).Instantiate<UI.TitleScreen>();
            AddChild(title); await Frames(4);
            bool soulOnDisk = Rebirth.Read() != null;
            bool shown = title.NewLife != null && title.NewLife.Visible == soulOnDisk;
            bool picked = true, dropped;
            if (soulOnDisk) { title.NewLife.EmitSignal(BaseButton.SignalName.Pressed); await Frames(2); picked = Campaign.PendingRebirth != null; }
            title.NewGame.EmitSignal(BaseButton.SignalName.Pressed); await Frames(2);
            dropped = Campaign.PendingRebirth == null;
            title.QueueFree(); await Frames(2);
            UI.TitleScreen.DryRun = false; SceneSwitcher.DryRun = false; Campaign.PendingRebirth = null;
            bool keepsOff = !Campaign.WritesSoul;   // the suite never writes a soul from its campaign runs
            Check(shown && picked && dropped && keepsOff,
                "the title shows NEW LIFE only when a finished run left a soul, picking it carries that soul into the next Festival night, and NEW GAME starts clean",
                $"soul={soulOnDisk} shown={shown} picked={picked} dropped={dropped} suiteWrites={Campaign.WritesSoul}", "after");
        }

        // 12/13 continuity: Orren lives in every talk that is played or waits to be wired (the After gives him the table)
        var orrenErrs = new List<string>();
        bool wounded = Dialogue.Load("kf_mask_wounded", orrenErrs) != null && !Dialogue.Ids().Contains("kf_mask_death");
        Check(wounded && orrenErrs.Count == 0, "Orren is carried out wounded at the Seal Break (kf_mask_wounded), so he lives to take the Flame's table in the After",
            $"wounded={wounded} errs=[{string.Join("; ", orrenErrs)}]", "after");
        Check(carries && applied,
            "going back at the echo gathers the soul with what the knowledge ledger holds, and the next life starts knowing it with the Remember reload already open",
            $"carries={carries} applied={applied} knows=[{string.Join(",", soul?.Knows ?? new List<string>())}]", "after");
    }

    /// <summary>12/13 Before pass: every reply in the Festival and the years carries a tone tag, and the Festival ends on
    /// the card that leaves the player a nobody with nothing left (with its own line for each origin). Tag: chapters.</summary>
    void BeforePassTests()
    {
        var route = QuestData.LoadRoute(Campaign.Act1Route, new List<string>(), null);
        var before = (route?.Quests ?? System.Array.Empty<string>()).TakeWhile(q => q != "q_main_sc_1_06").ToList();
        var untagged = new List<string>(); int talks = 0;
        foreach (var q in before)
            foreach (var t in QuestData.Load(q, new List<string>())?.Talk ?? System.Array.Empty<string>())
            {
                var errs = new List<string>();
                var s = Dialogue.Load(t, errs);
                if (s == null) continue;
                talks++;
                foreach (var n in s.Nodes.Values)
                    foreach (var o in n.Options)
                        if (string.IsNullOrEmpty(o.Tone)) untagged.Add(t + ":" + n.Id);
            }
        var stair = Dialogue.Load("pro_stair", new List<string>());
        bool nothingLeft = stair != null && stair.Nodes.TryGetValue("after", out var last) && last.Line.Contains("nothing else")
                           && last.Alts.Count == 2 && last.Alts.All(a => a.Line.Contains("nothing else"));
        Check(talks >= 30 && untagged.Count == 0 && nothingLeft,
            "the Before (the Festival and the years) tags every reply with a tone, and the Festival ends on the card that leaves you with nothing (one line per origin)",
            $"talks={talks} untagged=[{string.Join(",", untagged.Take(6))}] nothingLeft={nothingLeft}", "chapters");
    }
}
