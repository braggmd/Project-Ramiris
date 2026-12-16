using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.Tests;

/// <summary>Dialogue overhaul (Oriid 12/13): a talk shows a whole beat at once (up to three paragraphs, no line-by-line
/// clicking), the player answers with their own words (tone tag in front when tagged), the data has no same-speaker
/// "next" chains left, and the talk tiers count Oriid's way (1 crowd hive per city, 2 mid, 3 main cast). Tag: talkbeats.</summary>
public partial class CoreLoopTest
{
    async Task TalkBeatTests()
    {
        const string json = @"{ ""id"": ""beat_test"", ""start"": ""a"", ""nodes"": [
            { ""id"": ""a"", ""who"": ""Narration"", ""line"": ""Rain on the stalls."", ""next"": ""b"" },
            { ""id"": ""b"", ""who"": ""Mathilde"", ""line"": ""You're late."", ""next"": ""c"" },
            { ""id"": ""c"", ""who"": ""Mathilde"", ""line"": ""The lamps won't trim themselves."", ""next"": ""d"" },
            { ""id"": ""d"", ""who"": ""Narration"", ""line"": ""She waits."", ""next"": ""e"" },
            { ""id"": ""e"", ""who"": ""Holm"", ""line"": ""Leave the kid be."", ""next"": ""f"" },
            { ""id"": ""f"", ""who"": ""Mathilde"", ""line"": ""Well?"", ""options"": [
                { ""text"": ""I'm here now. Give me the long pole and I'll do the whole lower street before dark."", ""tone"": ""kind"", ""goto"": ""g"" },
                { ""text"": ""Do it yourself."", ""goto"": ""g"" } ] },
            { ""id"": ""g"", ""who"": ""Mathilde"", ""line"": ""Hm."" } ] }";
        var errs = new List<string>();
        var d = Dialogue.Parse("beat_test", json, errs);
        var s = new Dialogue.Session(d);
        var b1 = s.TakeBeat();
        // Narration, then Mathilde's two lines as one paragraph, then Narration: three paragraphs; the card stops before Holm
        bool first = b1.Count == 3 && b1[1].Who == "Mathilde" && b1[1].Line == "You're late. The lamps won't trim themselves." && s.Current.Id == "d" && s.Options.Count == 0;
        s.Choose(0);
        var b2 = s.TakeBeat();
        bool second = b2.Count == 2 && b2[0].Who == "Holm" && s.Current.Id == "f" && s.Options.Count == 2;
        string text = StoryUi.BeatText(b2, s.Who);
        bool shown = text == "Holm: \"Leave the kid be.\"\n\n\"Well?\"";
        string reply = StoryUi.ReplyText(s.Options[0]), plain = StoryUi.ReplyText(s.Options[1]);
        bool replies = reply.StartsWith("KIND · I'm here now.") && plain == "Do it yourself.";
        s.Choose(1);
        var b3 = s.TakeBeat();
        s.Choose(0);
        bool ends = b3.Count == 1 && s.Done;

        // the card shows it whole: one Open, its body has every paragraph, and a long body never floats over a head
        var ui = new StoryUi { Name = "TalkBeatUi" };
        _main.AddChild(ui);
        await Frames(1);
        ui.Open("Mathilde", StoryUi.BeatText(b1, "Mathilde") + "\n\n" + new string('x', 300), new[] { "Continue" });
        await Frames(2);
        bool card = ui.CardBody.Contains("Rain on the stalls.") && ui.CardBody.Contains("\"You're late. The lamps") && ui.Mode == StoryUi.Look.LowerThird;
        ui.Close(); ui.QueueFree();

        // the data: no same-speaker chain left that the converter would merge (tools/merge_dialogue_chains.py --check)
        int chains = 0; string firstChain = "";
        foreach (var id in Dialogue.Ids())
        {
            var e = new List<string>();
            var t = Dialogue.Load(id, e);
            if (t == null || id is "a1_years" or "lab_draw_listener" || id.StartsWith("ob_yard_")) continue;
            var into = new Dictionary<string, int>();
            foreach (var n in t.Nodes.Values)
            {
                if (n.Next.Length > 0) into[n.Next] = into.GetValueOrDefault(n.Next) + 1;
                foreach (var o in n.Options) if (o.Goto.Length > 0) into[o.Goto] = into.GetValueOrDefault(o.Goto) + 1;
            }
            foreach (var n in t.Nodes.Values)
                if (n.Options.Count == 0 && n.Next.Length > 0 && t.Nodes.TryGetValue(n.Next, out var nx) && nx.Who == n.Who && nx.Id != t.Start
                    && into.GetValueOrDefault(nx.Id) == 1 && (n.Line.Length + nx.Line.Length) < 300)
                { chains++; if (firstChain == "") firstChain = id + ":" + nx.Id; }
        }
        bool merged = chains < 100;   // ~1,900 before the converter; what is left is kept on purpose (code or a route names the node)   // the converter keeps ids code or routes name; short plain ids left over would mean it never ran

        // tiers, Oriid's numbering, and the crowd as one hive per city
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "talk."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + Meters.CityKey);   // 12/16: the crowd is the City standing
        string city = TalkRing.City;
        TalkRing.City = "lucendra";
        int before = TalkRing.CrowdStanding();
        TalkRing.Greet("Tam", "labourer");
        int greeted = TalkRing.CrowdStanding();
        TalkRing.Antagonise("Pell the Sweeper", "labourer", Godot.Vector3.Zero, _ => false);
        int after = TalkRing.CrowdStanding();
        TalkRing.Greet("Saiya", "default");   // main cast: their own person, the crowd doesn't move
        bool hive = TalkRing.TierOf("Tam") == TalkRing.Crowd && TalkRing.TierOf("Saiya") == TalkRing.MainCast && TalkRing.TierOf("Dace") == TalkRing.Mid
                    && greeted == before + TalkRing.CrowdGreet && after == greeted + TalkRing.CrowdRude && TalkRing.CrowdStanding() == after
                    && TalkRing.CrowdStanding("verdant") == 0;
        // the crowd's standing shows (12/13 round 2): shop prices, how folk and guards greet you, what passers-by mutter
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "talk."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + Meters.CityKey);   // 12/16: the crowd is the City standing
        int pNeutral = Purse.BuyPrice(100) ?? 0;
        string gNeutral = TalkRing.Greet("Tam", "labourer");
        TalkRing.ResetCrowdBark();
        string barkNeutral = TalkRing.CrowdBark("Tam");
        WorldState.Set(TalkRing.CrowdKey + "lucendra", -40);
        int pHostile = Purse.BuyPrice(100) ?? 0;
        string gHostile = TalkRing.Greet("Tam", "labourer"), guardHostile = TalkRing.Greet("Gate guard", "guard");
        TalkRing.ResetCrowdBark();
        string bark1 = TalkRing.CrowdBark("Tam"), bark2 = TalkRing.CrowdBark("Tam");
        bool shopsHostile = TalkRing.CrowdBand() == "hostile" && pHostile > pNeutral;
        WorldState.Set(TalkRing.CrowdKey + "lucendra", 45);
        int pLoved = Purse.BuyPrice(100) ?? 0;
        string gLoved = TalkRing.Greet("Tam", "labourer");
        bool bands = barkNeutral == "" && shopsHostile && gHostile != gNeutral && guardHostile.StartsWith("Gate guard: ") && bark1.StartsWith("Tam: \"") && bark2 == ""
                     && TalkRing.CrowdBand() == "loved" && pLoved < pNeutral && gLoved != gHostile && TalkRing.CrowdLine("greet", "Saiya").Length > 0;
        TalkRing.City = city;
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "talk."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + Meters.CityKey);   // 12/16: the crowd is the City standing
        TalkRing.ResetCrowdBark();

        // Chapter 1 shows the new style: paragraph replies, a short form for the wheel, and a cut-in in each talk
        int interrupts = 0, nReplies = 0, longReplies = 0, replyChars = 0; string ch1Errs = "";
        foreach (var t in new[] { "ch1_papers", "ch1_saw", "ch1_writ" })
        {
            var e = new List<string>();
            var cd = Dialogue.Load(t, e);
            if (cd == null || e.Count > 0) { ch1Errs += t + ":" + string.Join(",", e.Take(1)) + " "; continue; }
            var os = cd.Nodes.Values.SelectMany(n => n.Options).ToList();
            if (os.Any(o => o.Interrupt && o.Short.Length > 0 && o.Goto.Length > 0)) interrupts++;
            nReplies += os.Count(o => !o.Interrupt); longReplies += os.Count(o => !o.Interrupt && o.Short.Length > 0); replyChars += os.Where(o => !o.Interrupt).Sum(o => o.Text.Length);
        }
        bool ch1 = ch1Errs == "" && interrupts == 3 && longReplies == nReplies && nReplies > 0 && replyChars / nReplies >= 80;   // a reply is a paragraph now

        // tier 2 regulars (12/13 round 3): named Ring folk say their line by the crowd's mood and by what the player remembers
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "talk."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + Meters.CityKey);   // 12/16: the crowd is the City standing StoryFlags.Clear("knows.wrong_lamps"); StoryFlags.Clear("knows.guard_coat");
        string Hello(string talk) { var e = new List<string>(); var t = Dialogue.Load(talk, e); return t == null || e.Count > 0 ? "ERR " + string.Join(",", e.Take(1)) : new Dialogue.Session(t).Line; }
        string hesPlain = Hello("ring_hesper"), marnPlain = Hello("ring_marn");
        WorldState.Set(TalkRing.CrowdKey + "lucendra", -40);
        string marnHostile = Hello("ring_marn"), anselHostile = Hello("ring_ansel");
        StoryFlags.Set("knows.wrong_lamps");
        string hesKnows = Hello("ring_hesper");
        int hesAsk = TalkRing.AskOf("ring_hesper").Count;
        StoryFlags.Clear("knows.wrong_lamps"); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "talk."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + Meters.CityKey);   // 12/16: the crowd is the City standing
        bool regulars = !hesPlain.StartsWith("ERR") && hesPlain != hesKnows && hesKnows.Contains("new lamps") && marnPlain != marnHostile && marnHostile.Contains("watching")
                        && anselHostile.Contains("dearer") && hesAsk == 2 && TalkRing.TierOf("Hesper") == TalkRing.Mid && TalkRing.TierOf("Widow Ansel") == TalkRing.Mid
                        && Remiris.Story.RingFolk.Talks.ContainsKey("Hesper") && Remiris.Story.RingFolk.Talks.ContainsKey("Widow Ansel");

        // companions talk in the same style: every reply in their talks has a tone and a short form
        int compOpts = 0, compStyled = 0;
        foreach (var id in Dialogue.Ids().Where(i => i.StartsWith("ct_") || i.StartsWith("rm_") || i.StartsWith("a5c_")))
        {
            var t = Dialogue.Load(id, new List<string>());
            if (t == null) continue;
            foreach (var o in t.Nodes.Values.SelectMany(n => n.Options)) { compOpts++; if (o.Tone.Length > 0 && o.Short.Length > 0) compStyled++; }
        }
        bool companions = compOpts > 100 && compStyled == compOpts;

        Check(errs.Count == 0 && first && second && shown && replies && ends && card && merged && hive && bands && ch1 && regulars && companions,
            "talk beats (Oriid 12/13): a card shows the whole beat (up to three paragraphs, a speaker's run as one paragraph), replies are the player's own words with a tone tag, the data's same-speaker chains are merged, tiers are 1 crowd (one hive per city), 2 mid, 3 main cast; the crowd's band moves prices, greetings and street mutters; Chapter 1 has paragraph replies and a cut-in in each talk; named tier 2 regulars react to the crowd and to what you remember; companion replies are styled",
            $"errs=[{string.Join("; ", errs.Take(2))}] first={first} ({b1.Count}, at {s.Current?.Id}) second={second} shown={shown} replies={replies} ({reply}) ends={ends} card={card} chains={chains} ({firstChain}) hive={hive} ({before}/{greeted}/{after}) bands={bands} (price {pNeutral}/{pHostile}/{pLoved}, greet {gHostile} | {guardHostile}, bark {bark1}|{bark2}) ch1={ch1} ({interrupts} cut-ins, {longReplies}/{nReplies} replies) {ch1Errs} regulars={regulars} (hesper {hesPlain.Length}/{hesKnows.Length} ask {hesAsk}, marn {marnHostile.Length}, ansel {anselHostile.Length}) companions={compStyled}/{compOpts}", "talkbeats");

        // main cast pass (12/13): Holm and Saiya remember how earlier talks went, see the Flame writ, and answer what you remember
        string[] castFlags = { "flame.writ.taken", "ch1.saw.vow", "ch1.saw.pushed", "comp.saiya.overpaid", "comp.saiya.pressed", "knows.closed_eye", "knows.saiya_monastery", "ob.yard.skipped", "fest.thanked_wade" };
        var castHad = castFlags.Where(StoryFlags.Has).ToList();
        foreach (var f in castFlags) StoryFlags.Clear(f);
        int Opts(string talk) { var t = Dialogue.Load(talk, new List<string>()); return t == null ? -1 : new Dialogue.Session(t).Options.Count; }
        string holmPlain = Hello("fh_board_intro"), saiyaPlain = Hello("fh_saiya_join"), yardPlain = Hello("ob_yard_after");
        int holmOpts = Opts("fh_board_intro"), saiyaOpts = Opts("fh_saiya_join");
        StoryFlags.Set("ch1.saw.pushed"); string holmPushed = Hello("fh_board_intro");
        StoryFlags.Set("flame.writ.taken"); string holmWrit = Hello("fh_board_intro"), yardWrit = Hello("ob_yard_after");
        StoryFlags.Set("comp.saiya.overpaid"); StoryFlags.Set("knows.closed_eye"); StoryFlags.Set("knows.saiya_monastery");
        string saiyaOver = Hello("fh_saiya_join");
        int holmKnows = Opts("fh_board_intro"), saiyaKnows = Opts("fh_saiya_join");
        foreach (var f in castFlags) StoryFlags.Clear(f);
        foreach (var f in castHad) StoryFlags.Set(f);
        var castErrs = new List<string>();
        foreach (var t in new[] { "fh_board_intro", "fh_board_first_paid", "ob_yard_after", "pro_stair", "fh_saiya_join", "fh_saiya_book" }) Dialogue.Load(t, castErrs);
        bool cast = castErrs.Count == 0 && holmPlain != holmPushed && holmPushed.Contains("angry") && holmWrit.Contains("writ") && yardWrit != yardPlain
                    && saiyaOver.Contains("full price") && saiyaOver != saiyaPlain && holmKnows == holmOpts + 1 && saiyaKnows == saiyaOpts + 2;
        Check(cast, "main cast (12/13): Holm's board talk follows how 'What I saw' went and the Flame writ, the yard line notices the writ, Saiya remembers the stall, and remembered facts open new replies with both",
            $"errs=[{string.Join("; ", castErrs.Take(2))}] holm {holmPlain.Length}/{holmPushed.Length}/{holmWrit.Length} opts {holmOpts}->{holmKnows} yard {yardPlain.Length}/{yardWrit.Length} saiya {saiyaPlain.Length}/{saiyaOver.Length} opts {saiyaOpts}->{saiyaKnows}", "talkbeats");

        // camp talks (12/13): every camp talk answers in a paragraph with a follow-up reply, and lines follow Heart, the party and Remember
        int campFiles = 0, campDeep = 0;
        foreach (var id in Dialogue.Ids().Where(i => i.StartsWith("ct_")))
        {
            var t = Dialogue.Load(id, new List<string>());
            if (t == null) continue;
            campFiles++;
            bool deep = id.StartsWith("ct_wade_") ? t.Nodes.Values.Sum(n => n.Options.Count) >= 2 && t.Nodes.Values.Sum(n => n.Alts.Count + 1) >= 3
                : t.Nodes.TryGetValue("a", out var a) && a.Line.Length >= 200 && a.Options.Count == 2 && a.Options.All(o => o.Tone.Length > 0 && o.Short.Length > 0);
            if (deep) campDeep++;
        }
        string lirPlain = Hello("ct_lirael_1"), kaePlainA = "", kaeRemember = "";
        string heartWas = WorldState.Get("heart.band"); WorldState.Set("heart.band", "evil"); string lirEvil = Hello("ct_lirael_1"); WorldState.Set("heart.band", heartWas);
        { var t = Dialogue.Load("ct_kaelin_1", new List<string>()); if (t != null) { bool had = StoryFlags.Has("remember.unlocked"); StoryFlags.Clear("remember.unlocked"); kaePlainA = Dialogue.LineNow(t.Nodes["a"]); StoryFlags.Set("remember.unlocked"); kaeRemember = Dialogue.LineNow(t.Nodes["a"]); if (!had) StoryFlags.Clear("remember.unlocked"); } }
        var partyErrs = new List<string>(); Dialogue.Parse("x_party", "{\"id\":\"x_party\",\"start\":\"a\",\"nodes\":[{\"id\":\"a\",\"who\":\"Saiya\",\"line\":\"Hm.\",\"alts\":[{\"need\":[\"party:nobody\"],\"line\":\"Hm!\"}]}]}", partyErrs);
        int evOpts = 0, evStyled = 0;
        foreach (var id in Dialogue.Ids().Where(i => i.StartsWith("ev_") || i.StartsWith("pq_") || i.StartsWith("companion_")))
        {
            var t = Dialogue.Load(id, new List<string>());
            if (t == null) continue;
            foreach (var o in t.Nodes.Values.SelectMany(n => n.Options)) { evOpts++; if (o.Short.Length > 0) evStyled++; }
        }
        // first-two-hours read-through (12/13, the same rules as tools/check_first_hours_dialogue.py): every node is reached
        // from the start (or entered by name from code), and no paragraph or reply runs past the card
        string[] firstPrefixes = { "pro_", "kf_", "a1_", "ch1_", "ch2_", "at1_", "fh_", "ob_yard", "ring_", "lab_pyre", "lab_hoar" };
        var codeEntered = new HashSet<string> { "pro_ring_friend:run", "pro_ring_friend:won", "a1_awaken:stone", "a1_awaken:vision" };
        var firstErrs = new List<string>(); int firstTalks = 0;
        foreach (var id in Dialogue.Ids().Where(i => firstPrefixes.Any(i.StartsWith)))
        {
            var t = Dialogue.Load(id, new List<string>());
            if (t == null) { firstErrs.Add(id + " does not load"); continue; }
            firstTalks++;
            var seen = new HashSet<string>(); var todo = new Stack<string>(); todo.Push(t.Start);
            foreach (var n in t.Nodes.Keys.Where(k => codeEntered.Contains(id + ":" + k))) todo.Push(n);
            while (todo.Count > 0)
            {
                var k = todo.Pop();
                if (!seen.Add(k) || !t.Nodes.TryGetValue(k, out var n)) continue;
                if (n.Next.Length > 0) todo.Push(n.Next);
                foreach (var o in n.Options) if (o.Goto.Length > 0) todo.Push(o.Goto);
            }
            foreach (var k in t.Nodes.Keys.Where(k => !seen.Contains(k))) firstErrs.Add($"{id}:{k} orphaned");
            foreach (var n in t.Nodes.Values)
            {
                if (n.Line.Length > 520 || n.Alts.Any(a => a.Line.Length > 520)) firstErrs.Add($"{id}:{n.Id} paragraph too long");
                foreach (var o in n.Options) if (o.Text.Length > 240) firstErrs.Add($"{id}:{n.Id} reply too long");
            }
        }
        Check(firstTalks > 150 && firstErrs.Count == 0, "first two hours read-through (12/13): every node of every first-hours talk is reached, and no paragraph (520) or reply (240) runs past the card",
            $"talks={firstTalks} errs=[{string.Join("; ", firstErrs.Take(4))}] ({firstErrs.Count})", "talkbeats");

        bool camp = campFiles == 20 && campDeep == 20 && lirEvil != lirPlain && kaeRemember != kaePlainA && partyErrs.Count == 1 && evOpts > 70 && evStyled == evOpts;
        Check(camp, "camp talks (12/13): all 20 camp talks answer in a paragraph with a follow-up reply (Wade by gesture), Lirael feels a hard Heart, Kaelin hears that you remember, a bad party: need is reported, and street events and companion quests reply in your own words",
            $"camp {campDeep}/{campFiles} lirael {lirPlain.Length}/{lirEvil.Length} kaelin {kaePlainA.Length}/{kaeRemember.Length} party errs {partyErrs.Count} replies {evStyled}/{evOpts}", "talkbeats");

        // Chapters 3-5 main cast and villains (12/13): oaths, meetings, Katrina's door and the Act 5 hall follow camp talks,
        // companion quests, Heart and Remember; the priests' stands and Cassius answer what you know; captains open with menace
        string LineWith(string tid, string node, string[] clear, Action set)
        {
            var t = Dialogue.Load(tid, new List<string>());
            if (t == null || !t.Nodes.TryGetValue(node, out var n)) return "";
            var had = clear.Where(StoryFlags.Has).ToList(); foreach (var f in clear) StoryFlags.Clear(f);
            string hb = WorldState.Get("heart.band"); WorldState.Set("heart.band", "neutral");
            set?.Invoke(); string line = Dialogue.LineNow(n);
            foreach (var f in clear) StoryFlags.Clear(f); foreach (var f in had) StoryFlags.Set(f); WorldState.Set("heart.band", hb);
            return line;
        }
        string[] oathFlags = { "ct.rhen.4", "pq.rhen.pole", "remember.unlocked", "pq.kaelin.faced", "flame.writ.taken", "knows.almoner_ledger", "record.met.ysolde_varn", "fest.thanked_wade", "pq.wade.stair" };
        string rhenPlain = LineWith("a3_oath_rhen", "ask", oathFlags, null), rhenEvil = LineWith("a3_oath_rhen", "ask", oathFlags, () => WorldState.Set("heart.band", "evil"));
        string hallPlain = LineWith("a5c_kaelin_hall", "l", oathFlags, null), hallRem = LineWith("a5c_kaelin_hall", "l", oathFlags, () => StoryFlags.Set("remember.unlocked"));
        string varnPlain = LineWith("a3_stand_varn", "stand", oathFlags, null), varnKnows = LineWith("a3_stand_varn", "stand", oathFlags, () => StoryFlags.Set("knows.almoner_ledger"));
        string katPlain = LineWith("a4_door_katrina", "warn", oathFlags, null), katStair = LineWith("a4_door_katrina", "warn", oathFlags, () => StoryFlags.Set("pq.wade.stair"));
        string[] lateTalks = { "a3_oath_saiya", "a3_oath_rhen", "a3_oath_kaelin", "a3_oath_lirael", "a4_door_katrina", "a4c_rooftop", "a5m_cassius_last", "a1_varn_hall" };
        int lateOpts = 0, lateToned = 0;
        foreach (var id in lateTalks) { var t = Dialogue.Load(id, new List<string>()); if (t == null) continue; foreach (var o in t.Nodes.Values.SelectMany(n => n.Options)) { lateOpts++; if (o.Tone.Length > 0 && o.Short.Length > 0) lateToned++; } }
        int stands = 0;
        foreach (var id in new[] { "a3_stand_saur", "a3_stand_ondrak", "a3_stand_varn", "a3_stand_ruhl", "a3_stand_kessel" })
        { var t = Dialogue.Load(id, new List<string>()); if (t != null && t.Nodes.TryGetValue("stand", out var n) && n.Line.Length >= 150 && n.Alts.Count >= 2) stands++; }
        string capText = Godot.FileAccess.GetFileAsString("res://data/text/endgame_fight_lines.json");
        var capFirst = new[] { "nine hundred of your kind", "little human", "never been tired" }.Where(capText.Contains).ToList();
        bool capOk = capFirst.Count == 3;
        bool late = rhenEvil != rhenPlain && hallRem != hallPlain && varnKnows != varnPlain && katStair != katPlain && lateOpts >= 17 && lateToned == lateOpts && stands == 5 && capOk;
        Check(late, "Chapters 3-5 main cast and villains (12/13): the oaths feel a hard Heart, Kaelin's hall line hears that you remember, Katrina remembers the stair, Varn knows you found the ledger, every reply in the oaths, Katrina's door and Cassius's talks is styled, all five priests stand with a paragraph and alts, and the captains open with their own threat",
            $"rhen {rhenPlain.Length}/{rhenEvil.Length} hall {hallPlain.Length}/{hallRem.Length} varn {varnPlain.Length}/{varnKnows.Length} katrina {katPlain.Length}/{katStair.Length} replies {lateToned}/{lateOpts} stands {stands}/5 captains {string.Join(" | ", capFirst.Select(l => l.Length > 30 ? l[..30] : l))}", "talkbeats");

        // side quests (round 8, 12/13): the city side quests' givers stand in their districts while their quest's act is on;
        // a region quest's talks play in step order at its place; givers speak in a paragraph with styled replies
        var spots = TalkSpots.Entries();
        var givers = spots.Where(e => e.Talk.StartsWith("sq_")).ToList();
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        string act0 = QuestLog.Act; var sqFlags = new[] { "scene.sq_spine_kit", "scene.rq_crowns_1", "scene.rq_crowns_2", "quest.q_region_crowns.step.s1" };
        var sqHad = sqFlags.Where(StoryFlags.Has).ToList(); foreach (var f in sqFlags) StoryFlags.Clear(f);
        string kitState = QuestLog.State("q_sq_spine_kit"), crownState = QuestLog.State("q_region_crowns");
        WorldState.Set(QuestLog.Key("q_sq_spine_kit"), ""); WorldState.Set(QuestLog.Key("q_region_crowns"), "");
        var kit = givers.FirstOrDefault(e => e.Talk == "sq_spine_kit");
        var c1 = spots.FirstOrDefault(e => e.Talk == "rq_crowns_1"); var c2 = spots.FirstOrDefault(e => e.Talk == "rq_crowns_2");
        bool kitAct3 = true, kitAct1 = false, c1First = false, c2First = true, c2Next = false, c1Next = true;
        if (kit != null && c1 != null && c2 != null)
        {
            TalkSpots.Hour = () => 12f;
            QuestLog.Act = "3"; kitAct3 = TalkSpots.Ready(kit);
            QuestLog.Act = "1"; kitAct1 = TalkSpots.Ready(kit);
            c1First = TalkSpots.Ready(c1); c2First = TalkSpots.Ready(c2);
            WorldState.Set(QuestLog.Key("q_region_crowns"), "active"); StoryFlags.Set("scene.rq_crowns_1"); StoryFlags.Set("quest.q_region_crowns.step.s1");
            c2Next = TalkSpots.Ready(c2); c1Next = TalkSpots.Ready(c1);
            TalkSpots.Hour = () => Remiris.World.CityClock.Hour;
        }
        foreach (var f in sqFlags) StoryFlags.Clear(f); foreach (var f in sqHad) StoryFlags.Set(f);
        WorldState.Set(QuestLog.Key("q_sq_spine_kit"), kitState); WorldState.Set(QuestLog.Key("q_region_crowns"), crownState); QuestLog.Act = act0;
        int giverDeep = 0, giverAlts = 0, sqOpts = 0, sqStyled = 0;
        foreach (var g in givers)
        {
            var t = Dialogue.Load(g.Talk, new List<string>());
            if (t == null || !t.Nodes.TryGetValue("open", out var o)) continue;
            if (o.Line.Length >= 180) giverDeep++;
            if (o.Alts.Count > 0) giverAlts++;
        }
        foreach (var id in Dialogue.Ids().Where(i => i.StartsWith("qd_sq_") || i.StartsWith("sq_")))
        { var t = Dialogue.Load(id, new List<string>()); if (t == null) continue; foreach (var o in t.Nodes.Values.SelectMany(n => n.Options)) { sqOpts++; if (o.Tone.Length > 0 && o.Short.Length > 0) sqStyled++; } }
        int regOpts = 0, regStyled = 0;
        foreach (var id in Dialogue.Ids().Where(i => i.StartsWith("rq_") || i.StartsWith("rc_") || i.StartsWith("kf_") || i.StartsWith("gate_") || i.StartsWith("fl_")))
        { var t = Dialogue.Load(id, new List<string>()); if (t == null) continue; foreach (var o in t.Nodes.Values.SelectMany(n => n.Options)) { regOpts++; if (o.Tone.Length > 0 && o.Short.Length > 0) regStyled++; } }
        int regionSpots = spots.Count(e => e.Step.Length > 0);
        int doorSpots = spots.Count(e => e.Talk.StartsWith("fl_") && e.Quest.StartsWith("q_faction_"));
        bool doorStep = new[] { ("fl_guard_door", "faction_guard"), ("fl_houses_door", "faction_houses"), ("fl_scholars_door", "faction_scholars"), ("fl_syndicate_door", "faction_syndicates") }
            .All(x => Dialogue.Load(x.Item1, new List<string>()) is { } t && t.Nodes.Values.SelectMany(n => n.Options).Any(o => o.Set.Contains($"quest.{x.Item2}.door")));
        bool side = doorSpots >= 11 && doorStep && regOpts > 200 && regStyled == regOpts && regionSpots > 70 && givers.Count == 21 && givers.All(e => e.Quest == "q_" + e.Talk) && !kitAct3 && kitAct1 && c1First && !c2First && c2Next && !c1Next
            && giverDeep == 21 && giverAlts == 21 && sqOpts > 100 && sqStyled == sqOpts;
        Check(side, "side quests (12/13): the 21 city side-quest givers stand in their districts only while their quest's chapter is on, a region quest's talks play in step order at its place, the faction doors stand with their faction and move its journal, every giver opens with a paragraph that reacts to the crowd, the writ or what you remember, and every side-quest, region, Festival finger, faction and gate reply has a tone",
            $"givers {givers.Count} act3={kitAct3} act1={kitAct1} crowns first {c1First}/{c2First} next {c2Next}/{c1Next} deep {giverDeep} alts {giverAlts} replies {sqStyled}/{sqOpts} region replies {regStyled}/{regOpts} region spots {regionSpots} faction doors {doorSpots} step={doorStep}", "talkbeats");

        // the remaining callers (round 9, 12/13): Azure, Rabbit Folk and gate openers and the faction middle beats stand at talk
        // spots; echoes are street lines; first embodiments answer the embody moment; the New Game+ wake plays its rebirth lines
        var spotTalks = spots.Select(e => e.Talk).ToHashSet();
        string[] mustSpot = { "qd_az_siren_open", "qd_az_sky_whale_open", "qd_az_reef_warden_open", "qd_az_behemoth_open", "qd_rf_sq_forgets_open",
            "qd_rf_sq_hungry_open", "qd_rf_sq_left_open", "qd_rf_sq_snares_open", "qd_rf_sq_stores_open", "gate_vaults_door", "gate_reefborn_door",
            "gate_windborne_door", "fl_guard_fence", "fl_houses_dark", "fl_scholars_fragment", "fl_sea_wreck", "fl_windborne_run", "fl_double_agent", "fl_tappers_door" };
        var unspotted = mustSpot.Where(t => !spotTalks.Contains(t)).ToList();
        var fence = spots.FirstOrDefault(e => e.Talk == "fl_guard_fence");
        bool fenceStep = fence != null && fence.Step == "test" && Dialogue.Load("fl_guard_fence", new List<string>()) is { } ft
            && ft.Nodes.Values.SelectMany(n => n.Options).All(o => o.Set.Contains("quest.faction_guard.test"));
        AmbientLines.Load();
        int echoRows = AmbientLines.Rows.Count(r => r.Talk.StartsWith("ec_") && r.Kind == "street");
        bool embodyRow = AmbientLines.Rows.Any(r => r.Talk == "emb_first_aqua" && r.On == "embody" && r.Key == "aqua")
            && AmbientLines.Rows.Any(r => r.Talk == "emb_comp_saiya" && r.On == "embody" && r.Who == "saiya");
        var ambRows = AmbientLines.Rows.Where(r => r.Talk.StartsWith("amb_")).ToList();
        bool ambOk = ambRows.Count >= 60 && ambRows.All(r => r.Kind == "street" && r.At.Length > 0)
            && ambRows.Any(r => r.Talk == "amb_lumen_ring_night_1" && r.Need.Contains("time:night"))
            && ambRows.Any(r => r.Talk == "amb_lumen_ring_rain_1" && r.On == "weather" && r.Key == "Rain");
        int run0 = WorldState.GetInt("ngplus.run"); string last0 = WorldState.Get("ngplus.last"); bool allSevenHad = StoryFlags.Has("scene.rb_unlock_all_seven");
        WorldState.Set("ngplus.run", 2); WorldState.Set("ngplus.last", "the_watch");
        var wake = Campaign.RebirthWake();
        WorldState.Set("ngplus.run", run0); WorldState.Set("ngplus.last", last0);
        bool wakeOk = Remiris.Systems.EndingTracker.SeenCount >= 7 ? wake.Count >= 2 : wake.SequenceEqual(new[] { "rb_run_2", "rb_unlock_the_watch", "rb_echo_the_watch" });
        bool wakeFiles = wake.All(t => Dialogue.Load(t, new List<string>()) != null);
        bool rest = unspotted.Count == 0 && fenceStep && echoRows >= 60 && embodyRow && wakeOk && wakeFiles && ambOk;
        Check(rest, "remaining callers (12/13): the Azure, Rabbit Folk and gate openers and the faction middle beats stand at talk spots (a middle beat ends its quest step), echoes play as street lines where the deed is remembered, first embodiments and a companion's first look answer the embody moment, and the New Game+ wake plays the run's line, the last ending's unlock and its echo; overheard amb_ chatter plays where it is set (time, weather, late game)",
            $"unspotted=[{string.Join(",", unspotted)}] fenceStep={fenceStep} echoes={echoRows} embody={embodyRow} wake=[{string.Join(",", wake)}] files={wakeFiles} amb={ambRows.Count}/{ambOk}", "talkbeats");
    }
}
