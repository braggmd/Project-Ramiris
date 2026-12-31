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
        ChapterGapTests1216();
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
        // Chapter 3 (12/13): the winter writ opens it, the labyrinth arc runs through the Preview Chamber, Vale on the Spine wall ends it;
        // Oriid 12/16: the Flame's errand, Test and oath end Chapter 2 (act1 route)
        var act2 = QuestData.LoadRoute(Campaign.Act2Route, new List<string>());
        var q2 = (act2?.Quests ?? System.Array.Empty<string>()).ToList();
        int J(string id) => q2.IndexOf(id);
        bool ch3Order = J("q_main_sc_2_02") < J("q_main_ch3_orders") && J("q_main_ch3_orders") < J("q_lab_volt") && J("q_lab_thrum") < J("q_main_sc_2_12")
            && J("q_lab_volt") < J("q_main_sc_2_06") && J("q_main_sc_2_07") < J("q_lab_aqua") && J("q_lab_aqua") < J("q_main_sc_2_08") && J("q_main_sc_2_10") < J("q_lab_thrum");   // 12/13 pacing: labyrinths interleaved
        {   // 12/31: the Thrum labyrinth's file said act 3, so the Chapter 4 title came up inside Chapter 3 and went back after it
            var back = new List<string>();
            foreach (var rn in new[] { Campaign.Act1Route, Campaign.Act2Route, Campaign.Act3Route, Campaign.Act4Route, Campaign.Act5Route })
            {
                int top = -1;
                foreach (var qid in QuestData.LoadRoute(rn, new List<string>())?.Quests ?? System.Array.Empty<string>())
                {
                    if (qid.StartsWith("q_hunt_") || !QuestLog.All.TryGetValue(qid, out var qq) || qq.Acts.Length == 0) continue;   // (the board's hunts are heard of from Chapter 1 on)
                    int n = System.Array.IndexOf(QuestData.ActNames, qq.Acts[0]);
                    if (n < top) back.Add($"{rn}: {qid} goes back to act {qq.Acts[0]}");
                    top = Mathf.Max(top, n);
                }
            }
            Check(back.Count == 0, "chapters: no quest on a chapter's route sends the story back to an earlier chapter (the title came up twice)", string.Join("; ", back.Take(4)), "chapters");
        }
        var act3 = QuestData.LoadRoute(Campaign.Act3Route, new List<string>());
        var q3 = (act3?.Quests ?? System.Array.Empty<string>()).ToList();
        int K(string id) => q3.IndexOf(id);
        // Oriid 12/16 (Flame card, option A): the errand, Test and oath end Chapter 2 (act1 route, after the Second Cascade), none in act3
        var act1r = (QuestData.LoadRoute(Campaign.Act1Route, new List<string>())?.Quests ?? System.Array.Empty<string>()).ToList();
        int I1(string id) => act1r.IndexOf(id);
        bool ch4Order = I1("q_main_sc_1_12") >= 0 && I1("q_main_sc_1_12") < I1("q_main_ch4_flame_errand") && I1("q_main_ch4_flame_errand") < I1("q_main_ch4_flame_test")
            && I1("q_main_ch4_flame_test") < I1("q_main_ch4_oath") && I1("q_main_ch4_oath") == act1r.Count - 1
            && K("q_main_ch4_flame_errand") < 0 && K("q_main_ch4_flame_test") < 0 && K("q_main_ch4_oath") < 0 && K("q_main_sc_3_13") >= 0;
        string[] ch3Ids = { "ch3_orders", "ch3_after_spine", "a2_winter_brin", "a2_winter_pell", "a2_winter_rook", "a2_winter_tovik", "a2_open_map_warden", "a2_trophy_fence", "a2_rhen_meet", "a2_rhen_test", "a2_handler", "a2_listening_well", "a2_mender_sickbed", "a2_who_you_house", "a2_katrina_rumor", "a2_choke3_moment",
            "ch4_flame_errand", "vf_tithe_book", "fl_flame_surrendered", "ch4_flame_verdict", "vf_oath" };
        var ch3Scripts = ch3Ids.Select(t => (t, d: Dialogue.Load(t, new List<string>()))).ToList();
        bool ch3Talks = ch3Scripts.All(x => x.d != null && LoadErrs(x.t) == 0);
        bool toned = ch3Scripts.Where(x => x.d != null).SelectMany(x => x.d.Nodes.Values).SelectMany(n => n.Options).All(o => o.Tone != "");
        bool knows = new[] { "a2_open_map_warden", "a2_trophy_fence", "a2_handler", "ch3_orders", "ch4_flame_errand" }
            .All(t => Dialogue.Load(t, new List<string>())?.Nodes.Values.SelectMany(n => n.Options).Any(o => o.Need.Any(x => x.StartsWith("knows."))) == true);
        var verdict = Dialogue.Load("ch4_flame_verdict", new List<string>());
        bool passes = verdict != null && verdict.Nodes["book"].Options.All(o => o.Set.Contains("veiled_flame.test_passed"));
        Check(ch3Order && ch4Order && ch3Talks && toned && knows && passes, "chapters: Chapter 3 runs in arc order as paragraph cards with tone-tagged replies and Remember (knows.*) options; the Flame's errand, Test and oath end Chapter 2 (Oriid 12/16)",
            $"ch3={ch3Order} flameEndsCh2={ch4Order} talks={ch3Talks} toned={toned} knows={knows} passes={passes} {string.Join("; ", _chErrs.Take(3))}", "chapters");
        // Chapters 4 and 5 (12/13): every main talk with replies is a paragraph card with tone-tagged replies; Remember options where they fit;
        // the Flame musters in the open at Chapter 5's start
        string[] lateIds = { "a3_warren_key", "a3_scout_groves", "a3_kaelin_meet", "a3_kaelin_test", "a3_scout_veil", "a3_lirael_meet", "a3_lirael_test", "a3_saiya_clock", "a3_first_king_scrap",
            "a3_oath_saiya", "a3_oath_rhen", "a3_oath_kaelin", "a3_oath_lirael", "a3_wade_thread", "a3_stand_kessel", "a3_stand_varn", "a3_stand_ondrak", "a3_stand_ruhl", "a3_stand_saur",
            "a3_bell_push_pre", "a3_vow", "ch5_flame_muster", "a4_counter_starts", "a4_district_warden", "a4_district_price", "a4_infected_district", "a4_edge_prisoner", "a4_edge_envoy",
            "a4_door_katrina", "a4_wade_door", "a4_overtime_again", "qd_sq_lumen_retake_work", "a5_accounts", "a5_tomb_rite" };
        var late = lateIds.Select(t => (t, d: Dialogue.Load(t, new List<string>()))).ToList();
        bool lateClean = late.All(x => x.d != null && LoadErrs(x.t) == 0);
        bool lateToned = late.Where(x => x.d != null).SelectMany(x => x.d.Nodes.Values).SelectMany(n => n.Options).All(o => o.Tone != "" && o.Short != "");
        bool lateKnows = new[] { "a3_saiya_clock", "a4_district_price", "a4_overtime_again" }
            .All(t => Dialogue.Load(t, new List<string>())?.Nodes.Values.SelectMany(n => n.Options).Any(o => o.Need.Any(x => x.StartsWith("knows."))) == true);
        var muster = Dialogue.Load("ch5_flame_muster", new List<string>());
        bool mustered = muster != null && muster.Nodes["vale"].Options.Any(o => o.Need.Contains("veiled_flame.sworn") && o.Set.Contains("flame.armor.worn"))
            && muster.Nodes["vale"].Options.Any(o => o.Need.Contains("!veiled_flame.sworn"))
            && Godot.FileAccess.GetFileAsString("res://data/quests/q_main_sc_4_01.json") is { } q401 && q401.IndexOf("\"ch5_flame_muster\"") >= 0 && q401.IndexOf("\"ch5_flame_muster\"") < q401.IndexOf("\"a4_counter_starts\"");
        Check(lateClean && lateToned && lateKnows && mustered, "chapters: Chapters 4 and 5 run as paragraph cards with tone-tagged replies and Remember options; the Veiled Flame muster in the open as Chapter 5 starts",
            $"clean={lateClean} toned={lateToned} knows={lateKnows} muster={mustered} {string.Join("; ", _chErrs.Take(3))}", "chapters");
        // the Flame's finale (12/13): Vale holds the city at the final gate, the Flame has an ending slide, and the sworn player's own suit
        var holds = Dialogue.Load("ch5_flame_holds", new List<string>());
        bool finale = holds != null && LoadErrs("ch5_flame_holds") == 0 && new[] { "es_flame_sworn", "es_flame_walked", "es_flame_candidate" }.All(t => Dialogue.Load(t, new List<string>()) != null && LoadErrs(t) == 0)
            && Godot.FileAccess.GetFileAsString("res://data/quests/q_main_sc_5_04.json").Contains("\"ch5_flame_holds\"") && Campaign.TalkBodies.ContainsKey("ch5_flame_holds");
        var fl0 = StoryFlags.All.ToList();
        string suitBefore, suitAfter;
        try { StoryFlags.Clear("flame.armor.worn"); suitBefore = HumanRig.PlayerFlameNow; StoryFlags.Set("flame.armor.worn"); suitAfter = HumanRig.PlayerFlameNow; }
        finally { StoryFlags.Load(fl0); }
        var suitHolder = new Node3D(); AddChild(suitHolder);
        var suits = HumanRig.PlayerSuits.Select(x => HumanRig.MakePlayerBody(suitHolder, null, true, x)).ToList();
        bool suitsBuilt = suits.All(r => r.Skinned != null && r.Skinned.GlowSurface >= 0) && suits.Select(r => r.Skinned.VertexCount).Distinct().Count() == suits.Count;
        int v0 = suits[0].Skinned.VertexCount; suits[0].Skinned.Rebuild(HumanRig.PlayerLook(null, "mantle")); bool rebuilt = suits[0].Skinned.Mesh != null;
        suitHolder.QueueFree();
        Check(finale && suitBefore == null && suitAfter == HumanRig.DefaultSuit && suitsBuilt && rebuilt, "chapters: the Flame holds the city at the final gate and has an ending slide; after the oath and muster the player wears their own Flame suit (the mantle by default, Oriid 12/13)",
            $"finale={finale} before={suitBefore} after={suitAfter} suits={suitsBuilt} rebuilt={rebuilt} {string.Join("; ", _chErrs.Take(3))}", "chapters");
        // the Veiled Flame armor (12/13 lane C): Vale wears it on the rigged body, with its lit seams on their own surface
        var holder = new Node3D(); AddChild(holder);
        var plain = HumanRig.MakeNpc(holder, 1.76f, HumanRig.FlameLook(null, 0));
        var vale = HumanRig.MakeNpc(holder, 1.76f, HumanRig.CastLook("Dame Ysra Vale"));
        var hood = HumanRig.MakeNpc(holder, 1.76f, HumanRig.CastLook("Veiled knight"));
        bool armor = HumanRig.CastLook("Dame Ysra Vale")?.Flame == "vale" && vale.Skinned != null && vale.Skinned.GlowSurface >= 0
            && plain.Skinned == null && hood.Skinned != null && hood.Skinned.VertexCount > vale.Skinned.VertexCount
            && Campaign.TalkBodies.TryGetValue("ch1_writ", out var wb) && wb == "Dame Ysra Vale" && Campaign.TalkBodies.ContainsKey("ch2_after_cascade")
            && Campaign.TalkFirstLook.GetValueOrDefault("ch1_writ") == "Veiled knight" && Campaign.NodeCues.ContainsKey("ch1_writ:cloak");
        string armorNote = $"vale={vale.Skinned?.VertexCount}/{vale.Skinned?.GlowSurface} hood={hood.Skinned?.VertexCount} plain={plain.Skinned != null}";
        holder.QueueFree();
        Check(armor, "chapters: Dame Ysra Vale wears the Veiled Flame armor on the rigged body (slim plates, lit seams, cloak) and stands in the writ and rooftop talks",
            armorNote, "chapters");
        Check(order && sets, "chapters: Chapter 1's new quests (No papers, What I saw, The writ) sit in the act1 route around Pyre and the Chandler's lamps; the writ ends Chapter 1 and the dream unlocks Remember",
            $"order={order} ({string.Join(",", q.Skip(Math.Max(0, I("q_main_sc_1_06"))).Take(7))}) talks={sets} {string.Join("; ", _chErrs.Take(3))}", "chapters");
        SlicePassTests();
    }

    /// <summary>Ch1-2 vertical-slice pass (12/13): signposting in chapter terms.</summary>
    void SlicePassTests()
    {
        // every quest on the five routes has the player's own journal entry, so the HUD never shows a quest file's designer note
        QuestText.Load();
        var missing = new List<string>(); var devTitles = new List<string>();
        foreach (var r in new[] { Campaign.Act1Route, Campaign.Act2Route, Campaign.Act3Route, Campaign.Act4Route, Campaign.Act5Route })
            foreach (var id in QuestData.LoadRoute(r, new List<string>())?.Quests ?? System.Array.Empty<string>())
            {
                if (QuestText.For(id) == null) missing.Add(id);
                if (QuestLog.All.TryGetValue(id, out var qd) && System.Text.RegularExpressions.Regex.IsMatch(qd.Title, @"\(Q\d")) devTitles.Add(id);
            }
        // the journal page names chapters as the player knows them and keeps the Cult's leaders off the page in Chapters 1 and 2
        var saved = StoryFlags.All.ToList(); string act = QuestLog.Act;
        string page1, page3;
        try
        {
            StoryFlags.Set(StoryChapters.FlagAwakened); StoryFlags.Clear(StoryChapters.FlagWrit); StoryFlags.Clear(StoryChapters.FlagPastWrit);
            StoryFlags.ClearPrefix(Campaign.FlagPriestDead); StoryFlags.ClearPrefix(Campaign.FlagPriestSpared);
            QuestLog.Act = "1";
            page1 = StoryJournal.Build("", true);
            QuestLog.Act = "2";
            page3 = StoryJournal.Build("", true);
        }
        finally { QuestLog.Act = act; StoryFlags.Load(saved); }
        bool pages = page1.Contains("Chapter 1: " + StoryChapters.Title("1")) && !page1.Contains("Chapter 2:") && !page1.Contains("Q01") && !page1.Contains("Cassius")
            && !page1.Contains("Lockdown, Day 1") && page3.Contains("Chapter 3: " + StoryChapters.Title("3")) && page3.Contains("Cassius");
        // the chandler's ledger names the cellar the writ scene opens in; the warehouse's night shift fights unless the seal was used
        var lamps = Dialogue.Load("a1_chandler_lamps", new List<string>());
        bool trail = lamps != null && LoadErrs("a1_chandler_lamps") == 0 && lamps.Nodes.TryGetValue("ledger", out var ledger) && ledger.Line.Contains("cellar under the Ring guardhouse")
            && new[] { "wrong", "pays" }.All(n => lamps.Nodes[n].Next == "ledger") && lamps.Nodes["lamp"].Options.All(o => o.Tone.Length > 0);
        var inside = Dialogue.Load("ch2_job_inside", new List<string>());
        bool shift = inside != null && LoadErrs("ch2_job_inside") == 0 && inside.Nodes["by_night"].Next == "found_shift" && inside.Nodes["by_force"].Next == "found_shift"
            && inside.Nodes["by_seal"].Next != "found_shift" && Campaign.HasSetPiece("ch2_job_inside");
        // Chapter 3 pass (12/13): the digs fight before the Mender, his stage direction out of his mouth, plain goals for two cryptic quests
        var mender = Dialogue.Load("a2_mender_sickbed", new List<string>());
        bool ch3 = Campaign.HasSetPiece("a2_mender_sickbed") && mender != null && LoadErrs("a2_mender_sickbed") == 0 && mender.Nodes[mender.Start].Who == "Narration"
            && QuestText.Goal("q_main_sc_2_13").Contains("crane line") && QuestText.Goal("q_main_sc_2_12").Contains("Preview Chamber");
        Check(ch3, "chapters: Chapter 3 pass: a fight under the Warrenrow digs before the Mender, the lab described by the narration, and plain goals for the Preview Chamber and the crane line",
            $"piece={Campaign.HasSetPiece("a2_mender_sickbed")} start={mender?.Start} goal13=\"{QuestText.Goal("q_main_sc_2_13")}\"", "chapters");
        // Chapters 4-5 pass (12/13): no route quest is an empty beat (a talk, or an encounter the campaign can play), and goals name a place
        var empty = new List<string>();
        foreach (var r in new[] { Campaign.Act1Route, Campaign.Act2Route, Campaign.Act3Route, Campaign.Act4Route, Campaign.Act5Route })
            foreach (var id in QuestData.LoadRoute(r, new List<string>())?.Quests ?? System.Array.Empty<string>())
                if (QuestLog.All.TryGetValue(id, out var qd) && qd.Talk.Length == 0 && !id.StartsWith("q_lab_")
                    && !Encounters.Ids().Select(Encounters.Get).Any(e => e != null && e.Quest == id && e.Win != "spar")) empty.Add(id);
        bool goals45 = QuestText.Goal("q_main_sc_3_13").Contains("bell") && QuestText.Goal("q_main_sc_5_02").Contains("Cassius") && QuestText.Goal("q_main_sc_3_11").Contains("Crown Terraces");
        Check(empty.Count == 0 && goals45, "chapters: Chapters 4-5 pass: every route quest has a talk or a fight to play (the vaults, the Lattice and the leader hunts play their encounters), and the late goals name where to go",
            $"empty=[{string.Join(",", empty)}] goals={goals45}", "chapters");
        Check(missing.Count == 0 && devTitles.Count == 0 && pages && trail && shift,
            "chapters: Ch1-2 slice pass: every route quest has a journal entry, no quest title carries a dev id, the journal names Chapters 1 to 5 and keeps Cassius off the page until Chapter 3, the chandler's ledger points to the guardhouse cellar, and the warehouse night shift fights",
            $"missing=[{string.Join(",", missing.Take(6))}] dev=[{string.Join(",", devTitles)}] pages={pages} trail={trail} shift={shift} {string.Join("; ", _chErrs.Take(3))}", "chapters");
    }
}
