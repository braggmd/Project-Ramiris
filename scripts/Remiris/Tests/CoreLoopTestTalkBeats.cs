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
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "talk.");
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
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "talk.");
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
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "talk.");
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

        Check(errs.Count == 0 && first && second && shown && replies && ends && card && merged && hive && bands && ch1,
            "talk beats (Oriid 12/13): a card shows the whole beat (up to three paragraphs, a speaker's run as one paragraph), replies are the player's own words with a tone tag, the data's same-speaker chains are merged, tiers are 1 crowd (one hive per city), 2 mid, 3 main cast; the crowd's band moves prices, greetings and street mutters; Chapter 1 has paragraph replies and a cut-in in each talk",
            $"errs=[{string.Join("; ", errs.Take(2))}] first={first} ({b1.Count}, at {s.Current?.Id}) second={second} shown={shown} replies={replies} ({reply}) ends={ends} card={card} chains={chains} ({firstChain}) hive={hive} ({before}/{greeted}/{after}) bands={bands} (price {pNeutral}/{pHostile}/{pLoved}, greet {gHostile} | {guardHostile}, bark {bark1}|{bark2}) ch1={ch1} ({interrupts} cut-ins, {longReplies}/{nReplies} replies) {ch1Errs}", "talkbeats");
    }
}
