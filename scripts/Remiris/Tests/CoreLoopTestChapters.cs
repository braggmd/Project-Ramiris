using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Godot;
using Remiris.Characters;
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
        // Chapter 2 (12/13): the Flame house and the first writ job follow the writ; the job's way in passes time
        bool ch2Order = I("q_main_ch1_writ") < I("q_main_ch2_safehouse") && I("q_main_ch2_safehouse") < I("q_main_ch2_first_job") && I("q_main_ch2_first_job") < I("q_main_sc_1_09");
        bool ch2Talks = new[] { "ch2_safehouse", "ch2_job", "ch2_job_inside", "ch2_after_cascade", "a1_saiya_stall", "a1_choke2_moment", "a1_named_brin", "a1_named_pell", "a1_named_rook", "a1_named_tovik", "a1_named_none" }.All(t => Dialogue.Load(t, new List<string>()) != null && LoadErrs(t) == 0);
        var keepFlags = StoryFlags.All.ToList(); int clock0 = Remiris.World.CityClock.Minutes;
        bool night;
        try
        {
            Remiris.World.CityClock.SkipTo(12f);
            StoryFlags.Set("ch2.job.night");
            Dialogue.OnEnd["ch2_job"]();
            night = Remiris.World.CityClock.Part == Remiris.World.DayPart.Night;
        }
        finally { StoryFlags.Load(keepFlags); WorldState.Set("clock.minutes", clock0); }
        Check(ch2Order && ch2Talks && night, "chapters: Chapter 2 opens with the Flame's house and the first writ job; the writ stops at a House's door, and waiting for the night shift passes time to night",
            $"order={ch2Order} talks={ch2Talks} night={night} {string.Join("; ", _chErrs.Take(3))}", "chapters");
        var kl = KnowledgeLedger.Validate();
        Check(kl.Count == 0, "chapters: the knowledge ledger (12/13 lane C): what you learned comes back with Remember as knows.<id>, and what happened does not",
            $"entries={KnowledgeLedger.Entries.Count} {string.Join("; ", kl.Take(3))}", "chapters");
        var dp = Remiris.Systems.DistrictPrice.Validate();
        Check(dp.Count == 0, "chapters: no-fail rule (12/13): a district lost to Overtime can be won back once (Chapter 5 retake talk or a finished city work there)",
            string.Join("; ", dp), "chapters");
        // the Veiled Flame armor (12/13 lane C): Vale wears it on the rigged body, with its lit seams on their own surface
        var holder = new Node3D(); AddChild(holder);
        var plain = HumanRig.MakeNpc(holder, 1.76f, HumanRig.FlameLook(null, 0));
        var vale = HumanRig.MakeNpc(holder, 1.76f, HumanRig.CastLook("Dame Ysra Vale"));
        var hood = HumanRig.MakeNpc(holder, 1.76f, HumanRig.CastLook("Veiled knight"));
        bool armor = HumanRig.CastLook("Dame Ysra Vale")?.Flame == "vale" && vale.Skinned != null && vale.Skinned.GlowSurface >= 0
            && plain.Skinned == null && hood.Skinned != null && hood.Skinned.VertexCount > vale.Skinned.VertexCount
            && Campaign.TalkBodies.TryGetValue("ch1_writ", out var wb) && wb == "Dame Ysra Vale" && Campaign.TalkBodies.ContainsKey("ch2_after_cascade");
        string armorNote = $"vale={vale.Skinned?.VertexCount}/{vale.Skinned?.GlowSurface} hood={hood.Skinned?.VertexCount} plain={plain.Skinned != null}";
        holder.QueueFree();
        Check(armor, "chapters: Dame Ysra Vale wears the Veiled Flame armor on the rigged body (slim plates, lit seams, cloak) and stands in the writ and rooftop talks",
            armorNote, "chapters");
        Check(order && sets, "chapters: Chapter 1's new quests (No papers, What I saw, The writ) sit in the act1 route around Pyre and the Chandler's lamps; the writ ends Chapter 1 and the dream unlocks Remember",
            $"order={order} ({string.Join(",", q.Skip(Math.Max(0, I("q_main_sc_1_06"))).Take(7))}) talks={sets} {string.Join("; ", _chErrs.Take(3))}", "chapters");
    }
}
