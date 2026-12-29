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
/// </summary>
public static partial class CityWorks
{
    public const string BlocksPath = "res://data/economy/district_blocks.json";
    public sealed record Plot(string Id, string Name, float X, float Z, string[] Tags, string[] Next, string[] Guards, string Wall, string Roof);
    public sealed record Fit(string Name, int Cost, int Days, Dictionary<string, float> Effect, string Says);
    public sealed record Neighbour(string Id, string Name, string Trade, string Job, int Seed, string Look, string District, float X, float Z, string Seen,
        string Need, string WishKind, string WishOf, string WishSays, int Gift, Fit Fit, Dictionary<string, string> Lines);
    public sealed record CityBlock(string Id, string Name, string District, float X, float Z, float Yaw, float Length, float Width, float RootHp,
        List<Plot> Plots, List<Neighbour> People, Dictionary<int, string> Changes, Dictionary<string, string> Says)
    {
        public Plot PlotOf(string id) => Plots.FirstOrDefault(p => p.Id == id);
        public Neighbour Person(string id) => People.FirstOrDefault(p => p.Id == id);
    }
    public enum PlotState { Dead, Cleared, Promised, Standing }

    public static readonly List<CityBlock> Blocks = new();
    /// <summary>A plot, a person or a whole block changed: (block, what, id). what: clear, found, promise, home, swap, fit, met, grown, full.</summary>
    public static event Action<string, string, string> BlockChanged;
    static bool _blocksLoaded;

    public static List<string> LoadBlocks()
    {
        var errs = new List<string>();
        _blocksLoaded = true; Blocks.Clear();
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
                        p.GetProperty("lines").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString()));
                }).ToList();
                var c = b.GetProperty("at"); var z = b.GetProperty("size");
                Blocks.Add(new CityBlock(S(b, "id"), S(b, "name"), S(b, "district"), c[0].GetSingle(), c[1].GetSingle(), F(b, "yaw"), z[0].GetSingle(), z[1].GetSingle(), F(b, "rootHp"),
                    plots, people, b.GetProperty("changes").EnumerateObject().ToDictionary(x => int.Parse(x.Name), x => x.Value.GetString()),
                    b.GetProperty("says").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString())));
            }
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
                    if (x[2] == "lost") Find(b.Id, p.Id);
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
    /// <summary>The plot given to a person, standing or promised ("" = none).</summary>
    public static string PlotFor(string b, string who) => BlockOf(b)?.Plots.FirstOrDefault(p => PlotWho(b, p.Id) == who)?.Id ?? "";
    /// <summary>The person sleeps there: their plot's house stands.</summary>
    public static bool Homed(string b, string who) => PlotFor(b, who) is { Length: > 0 } p && PlotUp(b, p);
    public static int HomesFilled(string b) => BlockOf(b)?.People.Count(p => Homed(b, p.Id)) ?? 0;
    public static int PlotsClear(string b) => BlockOf(b)?.Plots.Count(p => PlotClear(b, p.Id)) ?? 0;
    public static bool BlockFull(string b) => BlockOf(b) is { } x && HomesFilled(b) == x.Plots.Count;
    public static bool Fitted(string b, string who) => StoryFlags.Has(PersonKey(b, who) + ".fit");
    public static int FitDays(string b, string who) => WorldState.GetInt(PersonKey(b, who) + ".build");
    public static int BlocksGiven { get { EnsureBlocks(); return Blocks.Sum(b => b.People.Sum(p => WorldState.GetInt(PersonKey(b.Id, p.Id) + ".paid"))); } }

    /// <summary>Something has to be true before this person will come back (bread on the lane, two lit windows).</summary>
    public static bool NeedMet(string b, Neighbour p)
    {
        if (p.Need.Length == 0) return true;
        var x = p.Need.Split(':');
        return x[0] == "home" ? Homed(b, x[1]) : x[0] != "homes" || HomesFilled(b) >= int.Parse(x[1]);
    }

    // ---------------------------------------------------------------- the player's moves
    /// <summary>The plot's root is broken: its ground is clean.</summary>
    public static bool ClearPlot(string b, string plot)
    {
        if (BlockOf(b)?.PlotOf(plot) == null || PlotClear(b, plot)) return false;
        StoryFlags.Set(PlotKey(b, plot) + ".clear");
        Remiris.Playtest.PlaytestLog.Ev("works.block_clear", ("block", b), ("plot", plot));
        Tell(b, "clear", plot);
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
        if (!Found(b, who)) return $"{p.Name} hasn't come back yet. Last seen {p.Seen}.";
        string now = PlotWho(b, plot);
        if (now == who) return $"This plot is already {p.Name}'s.";
        if (now.Length > 0 && PlotFor(b, who).Length == 0) return $"{x.Person(now)?.Name} has this plot. Find {p.Name} an empty one first, then the two can swap.";
        return "";
    }

    /// <summary>Give a plot to someone. If both already have plots they swap. A house that already stands is moved into at
    /// once; otherwise the Restoration raises it at the next dawn.</summary>
    public static bool Settle(string b, string plot, string who, out string why)
    {
        why = WhyNotSettle(b, plot, who);
        if (why.Length > 0) return false;
        string from = PlotFor(b, who), other = PlotWho(b, plot);
        int before = HomesFilled(b);
        if (from.Length > 0) WorldState.Set(PlotKey(b, from) + ".who", other);
        WorldState.Set(PlotKey(b, plot) + ".who", who);
        Remiris.Playtest.PlaytestLog.Ev("works.block_settle", ("block", b), ("plot", plot), ("who", who));
        Tell(b, other.Length > 0 ? "swap" : PlotUp(b, plot) ? "home" : "promise", plot);
        if (from.Length > 0) Tell(b, "swap", from);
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
            foreach (var p in b.Plots)
                if (PlotNow(b.Id, p.Id) == PlotState.Promised) { StoryFlags.Set(PlotKey(b.Id, p.Id) + ".up"); Tell(b.Id, "home", p.Id); }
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
        }
    }

    /// <summary>After any move: wishes met for the first time, and the block full for the first time.</summary>
    static void AfterMove(string b, int before)
    {
        var x = BlockOf(b);
        foreach (var p in x.People)
            if (WishOf(b, p.Id) == Wish.Met && !StoryFlags.Has(PersonKey(b, p.Id) + ".met")) { StoryFlags.Set(PersonKey(b, p.Id) + ".met"); Tell(b, "met", p.Id); }
        int now = HomesFilled(b);
        for (int n = before + 1; n <= now; n++) if (x.Changes.ContainsKey(n) && !StoryFlags.Has($"works.block.{b}.grown.{n}")) { StoryFlags.Set($"works.block.{b}.grown.{n}"); Tell(b, "grown", n.ToString()); }
        if (!BlockFull(b) || StoryFlags.Has($"works.block.{b}.full")) return;
        StoryFlags.Set($"works.block.{b}.full");
        Tell(b, "full", b);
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
        if (!Found(b, who)) return NeedMet(b, p) ? $"wb_{who}_lost" : Fresh($"wb_{who}_no") ? $"wb_{who}_no" : "";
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
        string k = !Homed(b, who) ? "wait" : WishOf(b, who) switch { Wish.Met => "met", Wish.Unmet => "unmet", _ => "home" };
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
            if (b.People.Count != b.Plots.Count) errs.Add($"block {b.Id}: {b.People.Count} people for {b.Plots.Count} plots");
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
                foreach (var k in new[] { "wait", "home", "met", "unmet" }) if (!p.Lines.ContainsKey(k)) errs.Add($"{at}: no short line for {k}");
                foreach (var l in p.Lines.Values.Append(p.WishSays).Append(p.Fit.Says).Append(p.Seen)) StoryLint.Line(errs, at, l);
            }
            foreach (var k in new[] { "dead", "clear", "promise", "home", "swap", "found", "fit", "full", "guard" }) if (!b.Says.ContainsKey(k)) errs.Add($"block {b.Id}: no line for {k}");
            foreach (var l in b.Changes.Values.Concat(b.Says.Values)) StoryLint.Line(errs, "block " + b.Id, l);
        }
        return errs;
    }
}
