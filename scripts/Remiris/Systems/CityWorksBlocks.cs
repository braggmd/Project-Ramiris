using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// [DRAFT - Claude] 12/29. Rebuilding districts (Oriid's cards, 12/29: the heart of the people simulation, Dark Cloud
/// style; "the King's Restoration mends ordinary damage, but corrupted blocks stay dead until you clear them and bring
/// their people back"). Data: data/economy/district_blocks.json from tools/gen_district_blocks.py.
///
/// A plot goes dead -> cleared (its root is broken) -> promised (someone found is given it) -> standing (the next dawn the
/// Restoration raises the house, for nothing). The person's trade can then be fitted out for marks; that takes a few dawns
/// and starts a small effect read through <see cref="Mult"/> and <see cref="AddUp"/>, and the marks count as given to the
/// city. Homes can be swapped for nothing at any time. Each person has one wish about where they live; the first time it
/// is met they give the player something back.
///
/// State in the world state, all under works. so saves and <see cref="Reset"/> carry it: works.block.&lt;block&gt;.&lt;plot&gt;.who and
/// .build, flags .clear and .up; works.block.&lt;block&gt;.p.&lt;person&gt;.paid and .build, flags .found, .fit, .met and .gift.
/// Levels/DistrictBlock.cs builds what the state says; UI/BlockPage.cs is the page at a plot.
///
/// 12/30: a block may bend the rules one way (<see cref="CityBlock.Rule"/>): "creep" = at dawn the root takes back a clean plot
/// nobody was given, if a dead one is beside it; "keeper" = one root (<see cref="CityBlock.Heart"/>) feeds the rest, and while
/// it lives a cut root knits shut (fire still kills one); "crowd" = one person more than plots, and whoever has none lodges;
/// "night" = the roots sink under the paving by day (<see cref="Asleep"/>); "twin" = n1 and s1, n2 and s2 ... keep each other
/// alive, and both have to break within Constants.BlockTwinSeconds (<see cref="ClearPair"/>); "crew" = no house rises until every
/// plot is given, then all of them in one dawn.
/// Word (12/30): once the neighbour at the mouth has been spoken to and a plot is clean, every dawn brings somebody home by themselves
/// (<see cref="Here"/>): they wait by the lantern at the block's mouth. Going out to find a person is the quicker way, never the only one.
/// While any plot of a block is dead the King's Restoration stays off the street and off city property near its roots
/// (<see cref="Blighted"/>, read by ElementLedger at dawn). As a district's blocks fill, the district changes
/// (<see cref="DistrictStage"/>; Levels/DistrictDress.cs, StreetDangers, the crowd).
/// </summary>
public static partial class CityWorks
{
    public const string BlocksPath = "res://data/economy/district_blocks.json";
    public sealed record Plot(string Id, string Name, float X, float Z, string[] Tags, string[] Next, string[] Guards, string Wall, string Roof);
    public sealed record Fit(string Name, int Cost, int Days, Dictionary<string, float> Effect, string Says);
    public sealed record Neighbour(string Id, string Name, string Trade, string Job, int Seed, string Look, string District, float X, float Z, string Seen,
        string Need, string WishKind, string WishOf, string WishSays, int Gift, Fit Fit, Dictionary<string, string> Lines, string Host);
    public sealed record CityBlock(string Id, string Name, string District, float X, float Z, float Yaw, float Length, float Width, float RootHp,
        List<Plot> Plots, List<Neighbour> People, Dictionary<int, string> Changes, Dictionary<string, string> Says, string Rule = "", string Heart = "", string Look = "well", int Deed = 0)
    {
        public Plot PlotOf(string id) => Plots.FirstOrDefault(p => p.Id == id);
        public Neighbour Person(string id) => People.FirstOrDefault(p => p.Id == id);
    }
    /// <summary>A district that changes as its blocks fill: what is said at each stage, and the street packs that leave for good.</summary>
    public sealed record Quarter(string Id, string Name, Dictionary<int, string> Stages, Dictionary<int, string[]> Quiet, List<Vector2> Street = null);
    public static readonly List<Quarter> Quarters = new();
    /// <summary>A district reached a new stage for the first time: (district, stage 1 to 3).</summary>
    public static event Action<string, int> DistrictGrew;
    public enum PlotState { Dead, Cleared, Promised, Standing }

    public static readonly List<CityBlock> Blocks = new();
    /// <summary>A plot, a person or a whole block changed: (block, what, id). what: clear, found, promise, home, swap, fit, met, grown, full, creep, creep_now, heart, lodge, mended, crew, together, petition, deed, word.</summary>
    public static event Action<string, string, string> BlockChanged;
    static bool _blocksLoaded;

    public static List<string> LoadBlocks()
    {
        var errs = new List<string>();
        _blocksLoaded = true; Blocks.Clear(); Quarters.Clear();
        if (!FileAccess.FileExists(BlocksPath)) { errs.Add("blocks: " + BlocksPath + " not found"); return errs; }
        static string S(JsonElement e, string k) => e.GetProperty(k).GetString() ?? "";
        static float F(JsonElement e, string k) => e.GetProperty(k).GetSingle();
        static string[] A(JsonElement e, string k) => e.GetProperty(k).EnumerateArray().Select(x => x.GetString()).ToArray();
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(BlocksPath));
            foreach (var b in doc.RootElement.GetProperty("blocks").EnumerateArray())
            {
                var plots = b.GetProperty("plots").EnumerateArray().Select(p => new Plot(S(p, "id"), S(p, "name"), F(p, "x"), F(p, "z"), A(p, "tags"), A(p, "next"), A(p, "guards"), S(p, "wall"), S(p, "roof"))).ToList();
                var people = b.GetProperty("people").EnumerateArray().Select(p =>
                {
                    var at = p.GetProperty("at"); var w = p.GetProperty("wish"); var f = p.GetProperty("fit");
                    return new Neighbour(S(p, "id"), S(p, "name"), S(p, "trade"), S(p, "job"), p.GetProperty("seed").GetInt32(), S(p, "look"), S(at, "district"), F(at, "x"), F(at, "z"), S(at, "says"),
                        S(p, "need"), S(w, "kind"), S(w, "of"), S(w, "says"), p.GetProperty("gift").GetInt32(),
                        new Fit(S(f, "name"), f.GetProperty("cost").GetInt32(), f.GetProperty("days").GetInt32(), f.GetProperty("effect").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetSingle()), S(f, "says")),
                        p.GetProperty("lines").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString()), p.TryGetProperty("host", out var host) ? host.GetString() : "");
                }).ToList();
                var c = b.GetProperty("at"); var z = b.GetProperty("size");
                Blocks.Add(new CityBlock(S(b, "id"), S(b, "name"), S(b, "district"), c[0].GetSingle(), c[1].GetSingle(), F(b, "yaw"), z[0].GetSingle(), z[1].GetSingle(), F(b, "rootHp"),
                    plots, people, b.GetProperty("changes").EnumerateObject().ToDictionary(x => int.Parse(x.Name), x => x.Value.GetString()),
                    b.GetProperty("says").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString()), S(b, "rule"), S(b, "heart"), S(b, "look"), b.TryGetProperty("deed", out var deed) ? deed.GetInt32() : 0));
            }
            foreach (var q in doc.RootElement.GetProperty("districts").EnumerateArray())
                Quarters.Add(new Quarter(S(q, "id"), S(q, "name"), q.GetProperty("stages").EnumerateObject().ToDictionary(x => int.Parse(x.Name), x => x.Value.GetString()),
                    q.GetProperty("quiet").EnumerateObject().ToDictionary(x => int.Parse(x.Name), x => x.Value.EnumerateArray().Select(v => v.GetString()).ToArray()),
                    q.TryGetProperty("street", out var way) ? way.EnumerateArray().Select(v => new Vector2(v[0].GetSingle(), v[1].GetSingle())).ToList() : null));
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { errs.Add("blocks: " + ex.Message); }
        return errs;
    }

    static void EnsureBlocks() { if (!_blocksLoaded) foreach (var e in LoadBlocks()) GD.PushWarning("[works] " + e); }
    public static CityBlock BlockOf(string id) { EnsureBlocks(); return Blocks.FirstOrDefault(b => b.Id == id); }

    static void InstallBlocks()
    {
        EnsureBlocks();
        Dialogue.Ended += id =>
        {   // a lost person's talk ends with them on their way home; a met wish's talk ends with a gift
            var x = id.Split('_');
            if (x.Length != 3 || x[0] != "wb") return;
            foreach (var b in Blocks)
                if (b.Person(x[1]) is { } p)
                {
                    if (x[2] is "lost" or "word") Find(b.Id, p.Id);
                    else if (x[2] == "met" && !StoryFlags.Has(PersonKey(b.Id, p.Id) + ".gift")) { StoryFlags.Set(PersonKey(b.Id, p.Id) + ".gift"); Purse.Earn(p.Gift, "block." + p.Id); }
                }
        };
    }

    // ---------------------------------------------------------------- state
    static string PlotKey(string b, string plot) => $"works.block.{b}.{plot}";
    static string PersonKey(string b, string who) => $"works.block.{b}.p.{who}";
    static void Tell(string b, string what, string id)
    {
        StoryFlags.Set($"works.block.{b}.first.{what}");   // the first of each kind of thing done here: what a quest's step waits on (q_tallow_lane)
        BlockChanged?.Invoke(b, what, id);
        QuestCampaign.Poke();
    }

    public static bool PlotClear(string b, string plot) => StoryFlags.Has(PlotKey(b, plot) + ".clear");
    /// <summary>The house stands (it stays standing when its person moves to another plot).</summary>
    public static bool PlotUp(string b, string plot) => StoryFlags.Has(PlotKey(b, plot) + ".up");
    /// <summary>Who the plot is given to ("" = nobody).</summary>
    public static string PlotWho(string b, string plot) => WorldState.Get(PlotKey(b, plot) + ".who");
    public static PlotState PlotNow(string b, string plot) => !PlotClear(b, plot) ? PlotState.Dead : PlotUp(b, plot) ? PlotState.Standing : PlotWho(b, plot).Length > 0 ? PlotState.Promised : PlotState.Cleared;

    public static bool Found(string b, string who) => StoryFlags.Has(PersonKey(b, who) + ".found");
    /// <summary>Word of the street reached them: they wait by the lantern at its mouth to be spoken to.</summary>
    public static bool Here(string b, string who) => StoryFlags.Has(PersonKey(b, who) + ".here") && !Found(b, who);
    public static List<Neighbour> AtLantern(string b) => BlockOf(b)?.People.Where(p => Here(b, p.Id)).ToList() ?? new();
    /// <summary>The plot given to a person, standing or promised ("" = none).</summary>
    public static string PlotFor(string b, string who) => BlockOf(b)?.Plots.FirstOrDefault(p => PlotWho(b, p.Id) == who)?.Id ?? "";
    /// <summary>The person sleeps there: their plot's house stands.</summary>
    public static bool Homed(string b, string who) => PlotFor(b, who) is { Length: > 0 } p && PlotUp(b, p);
    public static int HomesFilled(string b) => BlockOf(b)?.People.Count(p => Homed(b, p.Id)) ?? 0;
    public static int PlotsClear(string b) => BlockOf(b)?.Plots.Count(p => PlotClear(b, p.Id)) ?? 0;
    public static bool BlockFull(string b) => BlockOf(b) is { } x && HomesFilled(b) == x.Plots.Count;
    public static bool Fitted(string b, string who) => StoryFlags.Has(PersonKey(b, who) + ".fit");
    public static int FitDays(string b, string who) => WorldState.GetInt(PersonKey(b, who) + ".build");
    public static int BlocksGiven { get { EnsureBlocks(); return Blocks.Sum(b => b.People.Sum(p => WorldState.GetInt(PersonKey(b.Id, p.Id) + ".paid")) + b.Deed * b.Plots.Count(p => StoryFlags.Has(PlotKey(b.Id, p.Id) + ".deed"))); } }

    static bool Comes(CityBlock b, Neighbour p) => p.District.Length > 0 && !Found(b.Id, p.Id) && !Here(b.Id, p.Id) && NeedMet(b.Id, p) && Deeds.WhyNotReturn(b, p).Length == 0;
    /// <summary>Whether word of the street can still bring somebody by itself.</summary>
    public static bool WordBrings(string b) => BlockOf(b) is { } x && x.People.Any(p => Comes(x, p));
    /// <summary>12/31: what somebody is holding out for, said once nobody else is on the way, so a street never waits for a person without a reason
    /// (a bot rebuilt Hemp Walk before Tallow Lane and its last house stood empty for good). "" when nothing holds them.</summary>
    public static string WaitsOn(string b, Neighbour p)
    {
        if (Found(b, p.Id) || Here(b, p.Id) || NeedMet(b, p) || WordBrings(b)) return "";
        var x = p.Need.Split(':'); string N(string n) => n switch { "1" => "one", "2" => "two", "3" => "three", "4" => "four", _ => n };
        return x[0] switch
        {
            "lane" => $"Won't come until {N(x[2])} homes on {BlockOf(x[1]).Name} are lived in.", "found" => $"Won't come until {N(x[1])} of the others have said yes.",
            "home" => $"Won't come until {BlockOf(b).Person(x[1]).Name} has a home here.", _ => $"Won't come until {N(x[1])} homes here are lived in.",
        };
    }

    /// <summary>Something has to be true before this person will come back (bread on the lane, two lit windows).</summary>
    public static bool NeedMet(string b, Neighbour p)
    {
        if (p.Need.Length == 0) return true;
        var x = p.Need.Split(':');
        if (x[0] == "lane") return HomesFilled(x[1]) >= int.Parse(x[2]);   // another block has to show it can last
        if (x[0] == "found") return BlockOf(b).People.Count(q => Found(b, q.Id)) >= int.Parse(x[1]);   // enough of the others have said yes
        return x[0] == "home" ? Homed(b, x[1]) : x[0] != "homes" || HomesFilled(b) >= int.Parse(x[1]);
    }

    // ---------------------------------------------------------------- the player's moves
    /// <summary>The plot's root is fed by the block's heart root, which still lives: a blade can't finish it (fire can).</summary>
    public static bool Fed(string b, string plot) => BlockOf(b) is { Rule: "keeper" } x && plot != x.Heart && !PlotClear(b, plot) && !PlotClear(b, x.Heart);

    /// <summary>On a "lamp" block, a root with no lit home beside it: a blade can't finish it (fire can). The plots at the mouth stand in the high street's light.</summary>
    public static bool Dark(string b, string plot) => BlockOf(b) is { Rule: "lamp" } x && !PlotClear(b, plot) && x.PlotOf(plot) is { } p && !p.Tags.Contains("lit") && !p.Next.Any(n => PlotUp(b, n) && PlotWho(b, n).Length > 0);

    /// <summary>On a "vigil" block a cut root only dies once somebody has stood over it.</summary>
    public static bool Vigil(string b, string plot) => BlockOf(b) is { Rule: "vigil" } && !PlotClear(b, plot);

    /// <summary>On a "petition" block a promised house only rises for somebody who has what they asked for, as the plots are given now.</summary>
    public static bool Signs(string b, string who) => BlockOf(b) is not { Rule: "petition" } || WishIn(b, who, p => PlotWho(b, p)) == Wish.Met;

    /// <summary>What a lender wants for the plot's ground before it can be given ("deed" blocks; 0 = nothing).</summary>
    public static int DeedDue(string b, string plot) => BlockOf(b) is { Rule: "deed" } x && !StoryFlags.Has(PlotKey(b, plot) + ".deed") ? x.Deed : 0;
    public static bool BuyDeed(string b, string plot, out string why)
    {
        int cost = DeedDue(b, plot);
        why = cost == 0 ? "The deed is the Row's already." : !PlotClear(b, plot) ? "The ground is still corrupted. Break its root first." : Purse.CanPay(cost) ? "" : $"That takes {cost:N0} marks. You have {Purse.Marks:N0}.";
        if (why.Length > 0) return false;
        if (!Purse.Pay(cost, $"works.block.{b}.{plot}.deed")) { why = "Your purse is empty."; return false; }
        StoryFlags.Set(PlotKey(b, plot) + ".deed");
        Wealth.Note();
        Remiris.Playtest.PlaytestLog.Ev("works.block_deed", ("block", b), ("plot", plot), ("marks", cost));
        Tell(b, "deed", plot);
        return true;
    }

    /// <summary>What the city map shows of a district's blocks: homes filled, plots in all, roots still alive.</summary>
    public static (int Homes, int Plots, int Roots) DistrictCount(string district)
    {
        EnsureBlocks();
        int homes = 0, plots = 0, roots = 0;
        foreach (var b in Blocks) if (b.District == district) { homes += HomesFilled(b.Id); plots += b.Plots.Count; roots += b.Plots.Count - PlotsClear(b.Id); }
        return (homes, plots, roots);
    }

    /// <summary>By day the roots of a "night" block lie under the paving, where nothing reaches them.</summary>
    public static bool Asleep(string b) => BlockOf(b) is { Rule: "night" } && Remiris.World.CityClock.Hour is >= Constants.BlockRootsDown and < Constants.BlockRootsUp;

    /// <summary>On a "twin" block, the plot whose root keeps this one alive ("" = none, or it is dead already).</summary>
    public static string TwinOf(string b, string plot)
    {
        if (BlockOf(b) is not { Rule: "twin" } || plot.Length < 2) return "";
        string t = (plot[0] == 'n' ? "s" : "n") + plot[1..];
        return PlotClear(b, t) ? "" : t;
    }

    /// <summary>The plot's root is broken: its ground is clean. A fed root only dies <paramref name="burnt"/>; one that sleeps, or
    /// whose twin lives, doesn't die at all (<paramref name="force"/>: pictures and tests).</summary>
    public static bool ClearPlot(string b, string plot, bool burnt = false, bool force = false)
    {
        if (BlockOf(b)?.PlotOf(plot) == null || PlotClear(b, plot)) return false;
        if (!force && (!burnt && (Fed(b, plot) || Dark(b, plot)) || Asleep(b) || Vigil(b, plot) || TwinOf(b, plot).Length > 0)) return false;
        StoryFlags.Set(PlotKey(b, plot) + ".clear");
        Remiris.Playtest.PlaytestLog.Ev("works.block_clear", ("block", b), ("plot", plot));
        Tell(b, BlockOf(b).Heart == plot ? "heart" : "clear", plot);
        if (BlockOf(b).Heart == plot) StoryFlags.Set($"works.block.{b}.first.clear");
        return true;
    }

    /// <summary>On a "creep" block: clean ground nobody was given, with a living root beside it.</summary>
    public static bool Creeping(string b, string plot) => BlockOf(b) is { Rule: "creep" } x && PlotNow(b, plot) == PlotState.Cleared && x.PlotOf(plot).Next.Any(n => !PlotClear(b, n));

    /// <summary>The root takes the plot back while the player is on the street (at dawn it takes all of them).</summary>
    public static bool Retake(string b, string plot)
    {
        if (!Creeping(b, plot)) return false;
        StoryFlags.Clear(PlotKey(b, plot) + ".clear");
        Remiris.Playtest.PlaytestLog.Ev("works.block_creep", ("block", b), ("plot", plot));
        Tell(b, "creep_now", plot);
        return true;
    }

    /// <summary>Both roots of a pair broke close enough together.</summary>
    public static bool ClearPair(string b, string plot)
    {
        string twin = TwinOf(b, plot);
        if (twin.Length == 0 || !ClearPlot(b, plot, force: true)) return false;
        StoryFlags.Set(PlotKey(b, twin) + ".clear");   // one line for the two of them
        Remiris.Playtest.PlaytestLog.Ev("works.block_clear", ("block", b), ("plot", twin));
        return true;
    }

    public static bool Find(string b, string who)
    {
        if (BlockOf(b)?.Person(who) == null || Found(b, who)) return false;
        StoryFlags.Set(PersonKey(b, who) + ".found");
        Tell(b, "found", who);
        return true;
    }

    /// <summary>"" when the plot can go to this person now, or why it can't.</summary>
    public static string WhyNotSettle(string b, string plot, string who)
    {
        var x = BlockOf(b); var p = x?.Person(who);
        if (p == null || x.PlotOf(plot) == null) return "There is no such plot.";
        if (!PlotClear(b, plot)) return "The ground is still corrupted. Break its root first.";
        if (Here(b, who)) return $"{p.Name} is waiting to be asked, by the lantern at the mouth of the street.";
        if (!Found(b, who)) return $"{p.Name} hasn't come back yet. Last seen {p.Seen}.";
        if (Deeds.WhyNotReturn(x, p) is { Length: > 0 } fears) return fears;   // 12/30: a street that has turned its back on the player
        if (DeedDue(b, plot) is > 0 and var due) return $"A lender holds the deed to this ground. He wants {due:N0} marks for it.";
        string now = PlotWho(b, plot);
        if (now == who) return $"This plot is already {p.Name}'s.";
        if (now.Length > 0 && PlotFor(b, who).Length == 0 && x.Rule != "crowd") return $"{x.Person(now)?.Name} has this plot. Find {p.Name} an empty one first, then the two can swap.";
        return "";
    }

    /// <summary>Give a plot to someone. If both already have plots they swap. A house that already stands is moved into at
    /// once; otherwise the Restoration raises it at the next dawn.</summary>
    public static bool Settle(string b, string plot, string who, out string why)
    {
        why = WhyNotSettle(b, plot, who);
        if (why.Length > 0) return false;
        string from = PlotFor(b, who), other = PlotWho(b, plot);
        int before = HomesFilled(b); var x0 = BlockOf(b);
        if (from.Length > 0) WorldState.Set(PlotKey(b, from) + ".who", other);
        WorldState.Set(PlotKey(b, plot) + ".who", who);
        Remiris.Playtest.PlaytestLog.Ev("works.block_settle", ("block", b), ("plot", plot), ("who", who));
        Tell(b, other.Length > 0 ? "swap" : PlotUp(b, plot) ? "home" : "promise", plot);
        if (from.Length > 0) Tell(b, "swap", from);
        else if (other.Length > 0) Tell(b, "lodge", other);   // a crowded block: the one who gave up the plot lodges now
        if (x0.Rule == "crew" && before == 0 && x0.Plots.All(p => PlotWho(b, p.Id).Length > 0)) Tell(b, "crew", b);
        AfterMove(b, before);
        return true;
    }

    /// <summary>"" when the person's trade can be fitted out now, or why it can't.</summary>
    public static string WhyNotFit(string b, string who)
    {
        var p = BlockOf(b)?.Person(who);
        if (p == null) return "There is no such person.";
        if (!Homed(b, who)) return $"{p.Name} needs a roof first.";
        if (Fitted(b, who)) return $"{p.Name} has {p.Fit.Name} already.";
        if (FitDays(b, who) > 0) return $"The builders are at it. {FitDays(b, who)} {(FitDays(b, who) == 1 ? "day" : "days")} to go.";
        return Purse.CanPay(p.Fit.Cost) ? "" : $"That takes {p.Fit.Cost:N0} marks. You have {Purse.Marks:N0}.";
    }

    public static bool FitOut(string b, string who, out string why)
    {
        why = WhyNotFit(b, who);
        if (why.Length > 0) return false;
        var p = BlockOf(b).Person(who);
        if (!Purse.Pay(p.Fit.Cost, $"works.block.{b}.{who}")) { why = "Your purse is empty."; return false; }
        WorldState.Set(PersonKey(b, who) + ".paid", p.Fit.Cost);
        WorldState.Set(PersonKey(b, who) + ".build", Math.Max(1, p.Fit.Days));
        Wealth.Note();
        Remiris.Playtest.PlaytestLog.Ev("works.block_fit", ("block", b), ("who", who), ("marks", p.Fit.Cost));
        Tell(b, "fit", who);
        return true;
    }

    // ---------------------------------------------------------------- the dawn
    /// <summary>One dawn on every block: promised houses rise, fittings lose a day.</summary>
    static void BlocksDawn()
    {
        EnsureBlocks();
        foreach (var b in Blocks)
        {
            int before = HomesFilled(b.Id);
            if (b.Rule == "creep")
            {   // judged on last night's ground, so it moves one plot a night
                var taken = b.Plots.Where(p => Creeping(b.Id, p.Id)).ToList();
                foreach (var p in taken) StoryFlags.Clear(PlotKey(b.Id, p.Id) + ".clear");
                if (taken.Count > 0) Tell(b.Id, "creep", taken[0].Id);
            }
            if (PlotsClear(b.Id) == b.Plots.Count && !Mended(b.Id)) { StoryFlags.Set($"works.block.{b.Id}.mended"); Tell(b.Id, "mended", b.Id); }
            bool crewShort = b.Rule == "crew" && b.Plots.Any(p => PlotWho(b.Id, p.Id).Length == 0), crewHome = b.Rule == "crew" && !crewShort && before == 0;
            string unsigned = "";
            foreach (var p in b.Plots)
                if (PlotNow(b.Id, p.Id) == PlotState.Promised && !Signs(b.Id, PlotWho(b.Id, p.Id))) unsigned = p.Id;
                else if (!crewShort && PlotNow(b.Id, p.Id) == PlotState.Promised) { StoryFlags.Set(PlotKey(b.Id, p.Id) + ".up"); Tell(b.Id, "home", p.Id); }
            if (crewHome) Tell(b.Id, "together", b.Id);
            foreach (var p in b.People)
            {
                int d = FitDays(b.Id, p.Id);
                if (d <= 0) continue;
                WorldState.Set(PersonKey(b.Id, p.Id) + ".build", d - 1);
                if (d > 1) continue;
                StoryFlags.Set(PersonKey(b.Id, p.Id) + ".fit");
                Tell(b.Id, "fit", p.Id);
            }
            AfterMove(b.Id, before);
            Word(b);
            if (unsigned.Length > 0) Tell(b.Id, "petition", unsigned);   // last, so no happier news covers it
        }
    }

    /// <summary>What can be seen from the road travels: the more clean ground and lit homes, the more neighbours come in a night.</summary>
    static void Word(CityBlock b)
    {
        int clear = PlotsClear(b.Id);
        if (clear == 0 || !Found(b.Id, b.People[0].Id)) return;
        var come = b.People.Where(p => Comes(b, p)).Take(1 + (clear + HomesFilled(b.Id)) / Constants.BlockWordPer).ToList();
        foreach (var p in come) { StoryFlags.Set(PersonKey(b.Id, p.Id) + ".here"); Remiris.Playtest.PlaytestLog.Ev("works.block_word", ("block", b.Id), ("who", p.Id)); }
        if (come.Count > 0) Tell(b.Id, "word", come[0].Id);
    }

    /// <summary>After any move: wishes met for the first time, and the block full for the first time.</summary>
    static void AfterMove(string b, int before)
    {
        var x = BlockOf(b);
        foreach (var p in x.People)
            if (WishOf(b, p.Id) == Wish.Met && !StoryFlags.Has(PersonKey(b, p.Id) + ".met")) { StoryFlags.Set(PersonKey(b, p.Id) + ".met"); Tell(b, "met", p.Id); }
        int now = HomesFilled(b);
        for (int n = before + 1; n <= now; n++) if (x.Changes.ContainsKey(n) && !StoryFlags.Has($"works.block.{b}.grown.{n}")) { StoryFlags.Set($"works.block.{b}.grown.{n}"); Tell(b, "grown", n.ToString()); }
        if (BlockFull(b) && !StoryFlags.Has($"works.block.{b}.full")) { StoryFlags.Set($"works.block.{b}.full"); Tell(b, "full", b); }
        for (int n = 1; n <= DistrictStage(x.District); n++)
            if (!StoryFlags.Has($"works.district.{x.District}.{n}")) { StoryFlags.Set($"works.district.{x.District}.{n}"); WorldState.Set($"works.district.{x.District}.day{n}", Remiris.World.CityClock.Day); DistrictGrew?.Invoke(x.District, n); }
    }

    // ---------------------------------------------------------------- the Restoration, lodgers, the district
    /// <summary>The King's Restoration has reached this street: a dawn has passed with no root left on it.</summary>
    public static bool Mended(string b) => StoryFlags.Has($"works.block.{b}.mended");

    /// <summary>Is this ground (metres from the city's centre) too near a living root for the King's Restoration to mend? Oriid's canon, 12/29.</summary>
    public static bool Blighted(float x, float z)
    {
        EnsureBlocks();
        foreach (var b in Blocks)
        {
            float a = Mathf.DegToRad(b.Yaw), cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            foreach (var p in b.Plots)
            {
                float dx = b.X + p.X * cos + p.Z * sin - x, dz = b.Z - p.X * sin + p.Z * cos - z;
                if (dx * dx + dz * dz < Remiris.Shared.Constants.BlockBlightReach * Remiris.Shared.Constants.BlockBlightReach && !PlotClear(b.Id, p.Id)) return true;
            }
        }
        return false;
    }

    /// <summary>On a crowded block that is full: found, without a plot, and taken in by a neighbour.</summary>
    public static bool Lodges(string b, string who) => BlockOf(b) is { Rule: "crowd" } && BlockFull(b) && Found(b, who) && PlotFor(b, who).Length == 0;
    /// <summary>The plot of whoever takes a lodger in: their own choice of host, or the first door that opens.</summary>
    public static string LodgesAt(string b, string who)
    {
        if (!Lodges(b, who)) return "";
        var x = BlockOf(b); string host = PlotFor(b, x.Person(who).Host);
        return host.Length > 0 ? host : x.Plots[0].Id;
    }

    /// <summary>How far a district has come back: 0, 1 (two homes on its blocks), 2 (half of them), 3 (every one).</summary>
    public static int DistrictStage(string district)
    {
        EnsureBlocks();
        int all = 0, lived = 0;
        foreach (var b in Blocks) if (b.District == district) { all += b.Plots.Count; lived += HomesFilled(b.Id); }
        return all == 0 ? 0 : lived == all ? 3 : lived * 2 >= all ? 2 : lived >= 2 ? 1 : 0;
    }
    public static (int lived, int all) DistrictHomes(string district)
    {
        EnsureBlocks();
        var bs = Blocks.Where(b => b.District == district).ToList();
        return (bs.Sum(b => HomesFilled(b.Id)), bs.Sum(b => b.Plots.Count));
    }
    /// <summary>A street pack that has left its district for good, now that people live there again.</summary>
    public static bool PackGone(string district, string pack)
    {
        EnsureBlocks();
        var q = Quarters.FirstOrDefault(q => q.Id == district);
        if (q == null) return false;
        int now = DistrictStage(district);
        return q.Quiet.Any(kv => kv.Key <= now && kv.Value.Contains(pack));
    }

    // ---------------------------------------------------------------- wishes
    public enum Wish { Waiting, Met, Unmet }

    /// <summary>Is this person's wish met where they live now? Waiting while they (or the one it is about) have no home yet.</summary>
    public static Wish WishOf(string b, string who) =>
        !Homed(b, who) ? Wish.Waiting : WishIn(b, who, p => PlotUp(b, p) ? PlotWho(b, p) : "");

    /// <summary>The same rule over any layout (<paramref name="whoAt"/>: plot id to person id); tests search layouts with it.</summary>
    public static Wish WishIn(string b, string who, Func<string, string> whoAt)
    {
        var x = BlockOf(b); var p = x.Person(who);
        var mine = x.Plots.FirstOrDefault(q => whoAt(q.Id) == who);
        if (mine == null) return Wish.Waiting;
        if (p.WishKind == "tag") return mine.Tags.Contains(p.WishOf) ? Wish.Met : Wish.Unmet;
        if (!x.Plots.Any(q => whoAt(q.Id) == p.WishOf)) return Wish.Waiting;
        bool beside = mine.Next.Any(n => whoAt(n) == p.WishOf);
        return beside == (p.WishKind == "near") ? Wish.Met : Wish.Unmet;
    }

    // ---------------------------------------------------------------- talks
    /// <summary>The talk a person of the block has for the player now, or "" (they then say one of their short lines).</summary>
    public static string BlockTalkOf(string b, string who)
    {
        var p = BlockOf(b)?.Person(who);
        if (p == null) return "";
        if (Here(b, who)) return $"wb_{who}_word";
        if (!Found(b, who)) return NeedMet(b, p) ? $"wb_{who}_lost" : Fresh($"wb_{who}_no") ? $"wb_{who}_no" : "";
        if (Lodges(b, who)) return Fresh($"wb_{who}_full") ? $"wb_{who}_full" : "";
        if (!Homed(b, who)) return "";
        if (Fresh($"wb_{who}_home")) return $"wb_{who}_home";
        if (WishOf(b, who) == Wish.Met && Fresh($"wb_{who}_met")) return $"wb_{who}_met";
        return BlockFull(b) && Fresh($"wb_{who}_full") ? $"wb_{who}_full" : "";
    }

    /// <summary>The short line they say when they have no talk.</summary>
    public static string BlockLineOf(string b, string who)
    {
        var p = BlockOf(b)?.Person(who);
        if (p == null) return "";
        string k = Lodges(b, who) ? "lodge" : !Homed(b, who) ? "wait" : WishOf(b, who) switch { Wish.Met => "met", Wish.Unmet => "unmet", _ => "home" };
        return p.Lines.TryGetValue(k, out var l) ? l : "";
    }

    // ---------------------------------------------------------------- effects
    static IEnumerable<float> BlockEffects(string key)
    {
        EnsureBlocks();
        foreach (var b in Blocks) foreach (var p in b.People)
                if (p.Fit.Effect.TryGetValue(key, out var v) && Fitted(b.Id, p.Id) && Homed(b.Id, p.Id)) yield return v;
    }

    static List<string> ValidateBlocks(HashSet<string> keys)
    {
        var errs = LoadBlocks();
        if (Blocks.Count == 0) errs.Add("blocks: no blocks");
        var talks = new HashSet<string>(Dialogue.Ids());
        foreach (var b in Blocks)
        {
            if (!WorldMap.Districts.Any(d => d.Id == b.District)) errs.Add($"block {b.Id}: district {b.District} is not a city district");
            if (b.People.Count != b.Plots.Count + (b.Rule == "crowd" ? 1 : 0)) errs.Add($"block {b.Id}: {b.People.Count} people for {b.Plots.Count} plots");
            if (b.Rule is not ("" or "creep" or "keeper" or "crowd" or "night" or "twin" or "crew" or "lamp" or "petition" or "deed" or "vigil")) errs.Add($"block {b.Id}: no rule {b.Rule}");
            if (b.Rule == "lamp" && !b.Plots.Any(p => p.Tags.Contains("lit"))) errs.Add($"block {b.Id}: a lamp block needs a plot in the light to start from");
            if (b.Rule == "deed" != b.Deed > 0) errs.Add($"block {b.Id}: a deed block needs a price, and only a deed block has one");
            if (b.Rule == "keeper" && b.PlotOf(b.Heart) == null) errs.Add($"block {b.Id}: a keeper block needs a heart plot");
            if (b.Rule == "twin" && b.Plots.Any(p => b.PlotOf((p.Id[0] == 'n' ? "s" : "n") + p.Id[1..]) == null)) errs.Add($"block {b.Id}: every root needs a twin across the street");
            if (b.Rule == "crew" && b.People.Any(p => p.Need.StartsWith("home"))) errs.Add($"block {b.Id}: a crew can't wait for a home on its own block, none stands before the last plot is given");
            if (!talks.Contains($"wb_{b.People[0].Id}_full")) errs.Add($"block {b.Id}: no wb_{b.People[0].Id}_full");
            if (!b.Changes.ContainsKey(b.Plots.Count)) errs.Add($"block {b.Id}: no change for the last home");
            foreach (var p in b.Plots)
            {
                foreach (var n in p.Next) if (b.PlotOf(n) is not { } o || !o.Next.Contains(p.Id)) errs.Add($"block {b.Id}: {p.Id} and {n} should each name the other as a neighbour");
                foreach (var g in p.Guards) if (!Remiris.AI.EnemyDefs.Table.ContainsKey(g)) errs.Add($"block {b.Id}: no foe {g}");
            }
            foreach (var p in b.People)
            {
                string at = $"block {b.Id} {p.Id}";
                if (p.District.Length > 0 && !WorldMap.Districts.Any(d => d.Id == p.District)) errs.Add($"{at}: district {p.District} is not a city district");
                bool wish = p.WishKind == "tag" ? b.Plots.Any(q => q.Tags.Contains(p.WishOf)) : p.WishKind is "near" or "away" && b.Person(p.WishOf) != null;
                if (!wish) errs.Add($"{at}: a wish needs a plot tag, or near or away and a neighbour");
                if (p.Fit.Cost <= 0 || p.Fit.Days <= 0) errs.Add($"{at}: a fitting needs a cost and days");
                foreach (var k in p.Fit.Effect.Keys) if (!keys.Contains(k)) errs.Add($"{at}: unknown effect {k}");
                foreach (var t in p.Need.Length > 0 ? new[] { "no", "lost", "home", "met" } : new[] { "lost", "home", "met" }) if (!talks.Contains($"wb_{p.Id}_{t}")) errs.Add($"{at}: no wb_{p.Id}_{t}");
                if (p.District.Length > 0 && !talks.Contains($"wb_{p.Id}_word")) errs.Add($"{at}: no wb_{p.Id}_word");
                foreach (var k in new[] { "wait", "home", "met", "unmet" }) if (!p.Lines.ContainsKey(k)) errs.Add($"{at}: no short line for {k}");
                if (Blocks.Sum(o => o.People.Count(q => q.Id == p.Id)) > 1) errs.Add($"{at}: the id is used twice (talks are named after it)");
                if (p.Need.StartsWith("lane:") && BlockOf(p.Need.Split(':')[1]) == null) errs.Add($"{at}: needs a block that isn't there");
                if (b.Rule == "crowd" && (!p.Lines.ContainsKey("lodge") || p.Host == p.Id || b.Person(p.Host) == null)) errs.Add($"{at}: a crowded block needs a lodge line and a host");
                foreach (var l in p.Lines.Values.Append(p.WishSays).Append(p.Fit.Says).Append(p.Seen)) StoryLint.Line(errs, at, l);
            }
            foreach (var k in new[] { "dead", "clear", "promise", "home", "swap", "found", "fit", "full", "guard", "waiting", "mended", "word", "here", "page_word" }.Concat(b.Rule == "creep" ? new[] { "creep", "creep_now", "clear_creep" } : b.Rule == "keeper" ? new[] { "fed", "dead_fed", "heart" } : b.Rule == "crowd" ? new[] { "lodge" } : b.Rule == "night" ? new[] { "asleep", "dead_asleep" } : b.Rule == "twin" ? new[] { "twin", "knit", "dead_twin", "dead_open" } : b.Rule == "crew" ? new[] { "together", "crew" } : b.Rule == "lamp" ? new[] { "dark", "dead_dark" } : b.Rule == "petition" ? new[] { "petition", "page_petition" } : b.Rule == "deed" ? new[] { "deed", "page_deed" } : b.Rule == "vigil" ? new[] { "vigil", "dead_vigil", "dead_hold", "lost" } : Array.Empty<string>())) if (!b.Says.ContainsKey(k)) errs.Add($"block {b.Id}: no line for {k}");
            foreach (var l in b.Changes.Values.Concat(b.Says.Values)) StoryLint.Line(errs, "block " + b.Id, l);
            if (!Quarters.Any(q => q.Id == b.District)) errs.Add($"block {b.Id}: {b.District} has no stages");
        }
        foreach (var q in Quarters)
        {
            for (int n = 1; n <= 3; n++) if (!q.Stages.ContainsKey(n)) errs.Add($"district {q.Id}: no line for stage {n}");
            foreach (var l in q.Stages.Values) StoryLint.Line(errs, "district " + q.Id, l);
        }
        return errs;
    }
}
