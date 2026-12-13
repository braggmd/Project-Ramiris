using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>Direction rethink 12/13 (Oriid's card): the player sees Before, Chapters 1 to 5 and After; acts stay internal.</summary>
    static readonly List<string> _chErrs = new();
    static int LoadErrs(string t) { var e = new List<string>(); Dialogue.Load(t, e); _chErrs.AddRange(e); return e.Count; }

    void ChapterTests()
    {
        var errs = StoryChapters.Validate();
        Check(errs.Count == 0, "chapters: every act maps to a chapter; Act 1 splits into Before, Chapter 1 (Awakening to the writ) and Chapter 2; old Acts 4 and 5 are Chapter 5",
            string.Join("; ", errs.Take(3)), "chapters");
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.Set(StoryChapters.FlagAwakened); StoryFlags.Clear(StoryChapters.FlagPyre); StoryFlags.Clear(StoryChapters.FlagWrit);
            string where = StoryChapters.Label(StoryChapters.OfAct(Campaign.ActOf("1.2")));
            Check(where == "Chapter 1: " + StoryChapters.Title("1") && !where.Contains("Campaign:"),
                "chapters: a campaign save made after the Awakening is labelled with its chapter, not the internal id", $"label={where}", "chapters");
        }
        finally { StoryFlags.Load(saved); }

        // Chapter 1's new arc (12/13): No papers and What I saw after the Awakening, the writ after the Chandler's lamps;
        // the writ talk ends Chapter 1 and the dream after it unlocks Remember.
        var act1 = QuestData.LoadRoute(Campaign.Act1Route, new List<string>());
        var q = (act1?.Quests ?? System.Array.Empty<string>()).ToList();
        int I(string id) => q.IndexOf(id);
        bool order = I("q_main_sc_1_06") >= 0 && I("q_main_sc_1_06") < I("q_main_ch1_papers") && I("q_main_ch1_papers") < I("q_main_ch1_saw")
            && I("q_main_ch1_saw") < I("q_lab_pyre") && I("q_main_sc_1_08") < I("q_main_ch1_writ") && I("q_main_ch1_writ") < I("q_main_sc_1_09");
        var writ = Dialogue.Load("ch1_writ", new List<string>());
        var dream = Dialogue.Load("ch1_dream", new List<string>());
        bool sets = writ != null && dream != null
            && writ.Nodes["vale"].Options.All(o => o.Set.Contains(StoryChapters.FlagWrit))
            && dream.Nodes.Values.SelectMany(n => n.Options).Any(o => o.Set.Contains(StoryChapters.FlagRemember))
            && new[] { "ch1_papers", "ch1_saw", "ch1_writ", "ch1_dream", "qd_sq_lumen_rite_work", "a4_overtime_again", "qd_sq_lumen_retake_work" }.All(t => Dialogue.Load(t, new List<string>()) is { } d && LoadErrs(t) == 0);
        var kl = KnowledgeLedger.Validate();
        Check(kl.Count == 0, "chapters: the knowledge ledger (12/13 lane C): what you learned comes back with Remember as knows.<id>, and what happened does not",
            $"entries={KnowledgeLedger.Entries.Count} {string.Join("; ", kl.Take(3))}", "chapters");
        var dp = Remiris.Systems.DistrictPrice.Validate();
        Check(dp.Count == 0, "chapters: no-fail rule (12/13): a district lost to Overtime can be won back once (Chapter 5 retake talk or a finished city work there)",
            string.Join("; ", dp), "chapters");
        Check(order && sets, "chapters: Chapter 1's new quests (No papers, What I saw, The writ) sit in the act1 route around Pyre and the Chandler's lamps; the writ ends Chapter 1 and the dream unlocks Remember",
            $"order={order} ({string.Join(",", q.Skip(Math.Max(0, I("q_main_sc_1_06"))).Take(7))}) talks={sets} {string.Join("; ", _chErrs.Take(3))}", "chapters");
    }
}
