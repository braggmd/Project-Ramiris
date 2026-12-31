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
/// [DRAFT - Claude] 12/30. Rebuilt districts at work. Everyone who has a home on a rebuilt block can take up one post on their
/// own street, once, for a few marks: a stall, a beat or a supply round (data/economy/district_posts.json from
/// tools/gen_district_posts.py). A post grows by itself, a little each dawn, through three sizes, and the posts of a district
/// feed each other: supply makes the rest grow faster and earn more, beats keep the takings safe and beaten packs away longer.
///
/// With two posts open the player can name a steward in that district and give one standing order: "grow" (open the next post,
/// then fit out the next trade, for as long as there is one), "city" (the takings go to the King's Works) or "purse". The steward
/// then does it every dawn. Nothing has to be collected or kept up: takings reach the purse by themselves once a week, and
/// nothing shrinks while the player is away.
///
/// State, all under works. so saves and CityWorks.Reset carry it: flag works.post.&lt;who&gt;.open, ws works.post.&lt;who&gt;.grown;
/// ws works.posts.&lt;district&gt;.chest, .steward, .order; works.posts.paid (day of the last week's end), .opened (posts and trades
/// stewards started since).
/// </summary>
public static class DistrictPosts
{
    public const string DataPath = "res://data/economy/district_posts.json";
    public sealed record Post(string Who, string Kind, string Name, string Open, string Grown);
    public static readonly Dictionary<string, Post> All = new();
    static readonly Dictionary<string, string> Says = new();
    public static readonly string[] Orders = { "grow", "city", "purse" };
    /// <summary>One line for the player, at most one a week.</summary>
    public static event Action<string> Notice;
    static bool _loaded, _installed;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; All.Clear(); Says.Clear();
        if (!FileAccess.FileExists(DataPath)) { errs.Add("posts: " + DataPath + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath));
            foreach (var x in doc.RootElement.GetProperty("says").EnumerateObject()) Says[x.Name] = x.Value.GetString();
            foreach (var p in doc.RootElement.GetProperty("posts").EnumerateArray())
            {
                string S(string k) => p.GetProperty(k).GetString() ?? "";
                if (!All.TryAdd(S("who"), new Post(S("who"), S("kind"), S("name"), S("open"), S("grown")))) errs.Add($"posts: {S("who")} is there twice");
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("posts: " + ex.Message); }
        return errs;
    }
    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[posts] " + e); }

    // ---------------------------------------------------------------- state
    static string Key(string who) => "works.post." + who;
    static string At(string district) => "works.posts." + district;
    const string PaidKey = "works.posts.paid", OpenedKey = "works.posts.opened";

    public static Post Of(string who) { Ensure(); return All.GetValueOrDefault(who ?? ""); }
    /// <summary>The post was opened. It rests while its person has no home (a crowded block swaps people in and out).</summary>
    public static bool Opened(string who) => StoryFlags.Has(Key(who) + ".open");
    static IEnumerable<(CityWorks.CityBlock b, CityWorks.Neighbour p, Post post)> Homed(string district)
    {
        Ensure(); CityWorks.BlockOf("");
        foreach (var b in CityWorks.Blocks)
        {
            if (b.District != district) continue;
            foreach (var p in b.People) if (All.TryGetValue(p.Id, out var post) && CityWorks.Homed(b.Id, p.Id)) yield return (b, p, post);
        }
    }
    static IEnumerable<(CityWorks.CityBlock b, CityWorks.Neighbour p, Post post)> Working(string district) => Homed(district).Where(x => Opened(x.p.Id));
    public static int Open(string district) => Working(district).Count();
    /// <summary>0 while closed, then 1 to 3.</summary>
    public static int Level(string who)
    {
        if (!Opened(who)) return 0;
        int g = WorldState.GetInt(Key(who) + ".grown");
        return g >= Constants.PostGrown3 ? 3 : g >= Constants.PostGrown2 ? 2 : 1;
    }
    static int Sum(string district, string kind) => Working(district).Where(x => x.post.Kind == kind).Sum(x => Level(x.p.Id));

    /// <summary>What the district's stalls take in a day, after what supply adds and what nobody on a beat loses.</summary>
    public static int Takings(string district)
    {
        float supply = 1f + Constants.PostSupplyGain * Math.Min(Constants.PostSupplyCap, Sum(district, "supply"));
        float safe = Math.Min(1f, Constants.PostUnguarded + Constants.PostBeatSafe * Sum(district, "beat"));
        return (int)MathF.Round(Sum(district, "stall") * Constants.PostTake * supply * safe);
    }
    public static int Chest(string district) => WorldState.GetInt(At(district) + ".chest");

    /// <summary>Days more a beaten street pack stays away, for the beats walked in its district.</summary>
    public static int BeatDays(string district) => Math.Min(Constants.PostBeatDaysCap, (Sum(district ?? "", "beat") + 1) / 2);
    /// <summary>What the supply rounds do to the district's shop prices.</summary>
    public static float PriceMult(string district) => 1f - Constants.PostSupplyPrice * Math.Min(Constants.PostSupplyCap, Sum(district ?? "", "supply"));
    public static string PriceNote(string district) => PriceMult(district) < 1f ? Say("price") : "";

    // ---------------------------------------------------------------- the player's moves
    /// <summary>What opening a post costs: less once some other district runs whole under its own steward, who lends a hand.</summary>
    public static int Cost(string district)
    {
        CityWorks.BlockOf("");
        bool help = CityWorks.Blocks.Select(b => b.District).Distinct().Any(d => d != district && Steward(d).Length > 0 && Homed(d).All(x => Level(x.p.Id) == 3));
        return help ? Constants.PostCostHelped : Constants.PostCost;
    }
    static (CityWorks.CityBlock b, CityWorks.Neighbour p) Find(string who)
    {
        CityWorks.BlockOf("");
        foreach (var b in CityWorks.Blocks) if (b.Person(who) is { } p) return (b, p);
        return default;
    }
    public static string WhyNotOpen(string who)
    {
        var (b, p) = Find(who);
        if (p == null || Of(who) == null) return "There is no such person.";
        if (!CityWorks.Homed(b.Id, who)) return $"{p.Name} needs a roof first.";
        if (Opened(who)) return $"{p.Name} is at it already.";
        int cost = Cost(b.District);
        return Purse.CanPay(cost) ? "" : $"That takes {cost:N0} marks. You have {Purse.Marks:N0}.";
    }
    public static bool OpenPost(string who, out string why)
    {
        why = WhyNotOpen(who);
        if (why.Length > 0) return false;
        string d = Find(who).b.District;
        if (!Purse.Pay(Cost(d), "post." + who)) { why = "Your purse is empty."; return false; }
        Start(who, d);
        return true;
    }
    static void Start(string who, string district)
    {
        StoryFlags.Set(Key(who) + ".open");
        if (WorldState.GetInt(PaidKey, -1) < 0) WorldState.Set(PaidKey, Remiris.World.CityClock.Day);
        Remiris.Playtest.PlaytestLog.Ev("works.post_open", ("who", who), ("district", district));
    }

    /// <summary>Who runs the district's work ("" = nobody, or whoever did has lost their home there).</summary>
    public static string Steward(string district)
    {
        string who = WorldState.Get(At(district) + ".steward");
        return who.Length > 0 && Opened(who) && Find(who) is { b: { } b } && b.District == district && CityWorks.Homed(b.Id, who) ? who : "";
    }
    /// <summary>The steward's standing order.</summary>
    public static string Order(string district) => WorldState.Get(At(district) + ".order") is var o && Orders.Contains(o) ? o : "grow";
    public static string WhyNotSteward(string who)
    {
        var (b, p) = Find(who);
        if (p == null) return "There is no such person.";
        if (!CityWorks.Homed(b.Id, who) || !Opened(who)) return $"{p.Name} needs a post of their own first.";
        if (Open(b.District) < Constants.PostStewardAt) return $"There isn't enough to run yet. {Constants.PostStewardAt} posts in the district, and somebody can.";
        return Steward(b.District) == who ? $"{p.Name} runs it already." : "";
    }
    public static bool NameSteward(string who, out string why)
    {
        why = WhyNotSteward(who);
        if (why.Length > 0) return false;
        WorldState.Set(At(Find(who).b.District) + ".steward", who);
        Remiris.Playtest.PlaytestLog.Ev("works.post_steward", ("who", who));
        return true;
    }
    public static bool SetOrder(string district, string order)
    {
        if (!Orders.Contains(order) || Steward(district).Length == 0) return false;
        WorldState.Set(At(district) + ".order", order);
        return true;
    }

    // ---------------------------------------------------------------- the dawn
    /// <summary>One dawn: posts grow, stalls' takings go in the chest, stewards spend it, and at the week's end the rest reaches the purse.</summary>
    public static void Dawn(int day)
    {
        Ensure(); CityWorks.BlockOf("");
        int paid = WorldState.GetInt(PaidKey, -1);
        if (paid < 0) return;   // nobody has a post yet
        bool week = day - paid >= Constants.PostWeek;
        int sent = 0;
        foreach (string d in CityWorks.Blocks.Select(b => b.District).Distinct())
        {
            var working = Working(d).ToList();
            if (working.Count > 0)
            {
                int took = Takings(d), rounds = working.Count(x => x.post.Kind == "supply");
                foreach (var (b, p, post) in working)
                {
                    int g = WorldState.GetInt(Key(p.Id) + ".grown");
                    if (g >= Constants.PostGrown3) continue;
                    int help = Math.Min(Constants.PostSupplyHelp, rounds - (post.Kind == "supply" ? 1 : 0));
                    WorldState.Set(Key(p.Id) + ".grown", Math.Min(Constants.PostGrown3, g + Constants.PostGrowth + help + (CityWorks.Fitted(b.Id, p.Id) ? 1 : 0) + (Remiris.Levels.SideStreets.HasFriend(p.Id) ? Constants.FriendGrowth : 0)));
                }
                if (took > 0) WorldState.Add(At(d) + ".chest", took);
            }
            int chest = Chest(d);
            if (chest <= 0) continue;
            string order = Steward(d).Length > 0 ? Order(d) : "purse";
            bool saving = order == "grow" && Grow(d);
            chest = Chest(d);
            if (!week || saving || chest <= 0) continue;
            WorldState.Set(At(d) + ".chest", 0);
            Purse.Earn(chest, "posts." + d);
            sent += order == "city" ? chest - ToCity(chest) : chest;
        }
        if (!week) return;
        WorldState.Set(PaidKey, day);
        int opened = WorldState.GetInt(OpenedKey);
        if (opened > 0) WorldState.Set(OpenedKey, 0);
        string more = opened == 1 ? "one more trade got going" : $"{opened} more trades got going";
        if (sent > 0 || opened > 0) Notice?.Invoke(Say(sent == 0 ? "week_only" : opened == 0 ? "week" : "week_grown").Replace("{marks}", sent.ToString("N0")).Replace("{opened}", more));
    }

    /// <summary>The steward opens the next post, or pays for the next fitting, for as long as the chest covers it. True while
    /// there is still something to save for.</summary>
    static bool Grow(string district)
    {
        while (true)
        {
            int chest = Chest(district), cost;
            var next = Homed(district).Where(x => !Opened(x.p.Id)).ToList();
            if (next.Count > 0)
            {   // one round and one beat before the rest: they make everything after them worth more
                if ((cost = Cost(district)) > chest) return true;
                string want = Sum(district, "supply") == 0 ? "supply" : Sum(district, "beat") == 0 ? "beat" : "stall";
                Start(next.OrderByDescending(x => x.post.Kind == want).First().p.Id, district);
            }
            else
            {
                var fit = Homed(district).Where(x => !CityWorks.Fitted(x.b.Id, x.p.Id) && CityWorks.FitDays(x.b.Id, x.p.Id) == 0).OrderBy(x => x.p.Fit.Cost).ToList();
                if (fit.Count == 0) return false;
                if ((cost = fit[0].p.Fit.Cost) > chest) return true;
                Purse.Earn(cost, "posts." + district);
                if (!CityWorks.FitOut(fit[0].b.Id, fit[0].p.Id, out _)) { Purse.Pay(cost, "posts." + district); return false; }
            }
            WorldState.Set(At(district) + ".chest", chest - cost);
            WorldState.Add(OpenedKey);
        }
    }

    /// <summary>The King's Works get the marks, cheapest open part first. Returns what they took; the rest stays in the purse.</summary>
    static int ToCity(int marks)
    {
        int left = marks;
        foreach (var w in CityWorks.Works.Where(w => CityWorks.Why(w.Id) == "").OrderBy(w => CityWorks.Owed(w.Id)).ToList())
            if (left > 0) left -= CityWorks.Fund(w.Id, left, out _);
        return marks - left;
    }

    // ---------------------------------------------------------------- words
    static string Say(string key) { Ensure(); return Says.GetValueOrDefault(key, ""); }
    static string DistrictName(string id) => WorldMap.Districts.FirstOrDefault(d => d.Id == id)?.Name ?? id;
    public static string StewardLine(string who) => Find(who) is { p: { } p, b: { } b } ? Say("steward").Replace("{who}", p.Name).Replace("{district}", DistrictName(b.District)) : "";
    public static string OrderText(string order) => order switch { "city" => "Give the takings to the King's Works", "purse" => "Send the takings to me", _ => "Put the takings into more work here" };
    public static string LevelText(int level) => level switch { 1 => "just started", 2 => "doing well", 3 => "thriving", _ => "" };
    /// <summary>What a person says about their post: on the days they don't talk about home.</summary>
    public static string LineOf(string who) => Level(who) is var n && n == 0 ? "" : n == 1 ? Of(who).Open : Of(who).Grown;

    /// <summary>One line on a district's work, for its page and the journal ("" when nobody has a post).</summary>
    public static string Summary(string district)
    {
        int open = Open(district);
        if (open == 0) return "";
        string run = Steward(district), text = $"{open} {(open == 1 ? "post" : "posts")} open, about {Takings(district) * Constants.PostWeek:N0} marks a week";
        return run.Length == 0 ? text : $"{text}. {Find(run).p.Name} runs it: {Order(district) switch { "city" => "takings go to the King's Works", "purse" => "takings go to you", _ => "takings go into more work" }}";
    }
    /// <summary>The journal.</summary>
    public static IEnumerable<string> Lines()
    {
        CityWorks.BlockOf("");
        return CityWorks.Blocks.Select(b => b.District).Distinct().Select(d => (d, s: Summary(d))).Where(x => x.s.Length > 0).Select(x => $"{DistrictName(x.d)}: {x.s}");
    }

    // ---------------------------------------------------------------- hooks and checks
    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Ensure();
        WorldTime.DawnPassed += (day, _, _) => Dawn(day);   // after CityWorks' own dawn: a house that rose today counts
    }

    public static List<string> Validate()
    {
        var errs = Load();
        CityWorks.BlockOf("");
        var people = CityWorks.Blocks.SelectMany(b => b.People.Select(p => (b, p))).ToList();
        foreach (var (b, p) in people) if (!All.ContainsKey(p.Id)) errs.Add($"posts: {p.Id} of {b.Id} has no post");
        foreach (var post in All.Values)
        {
            if (!people.Any(x => x.p.Id == post.Who)) errs.Add($"posts: nobody called {post.Who} lives on a block");
            if (post.Kind is not ("stall" or "beat" or "supply")) errs.Add($"posts: {post.Who} has no kind {post.Kind}");
            if (post.Name.Length == 0) errs.Add($"posts: {post.Who}'s post has no name");
            foreach (var l in new[] { post.Open, post.Grown }) { if (l.Length == 0) errs.Add($"posts: {post.Who} has nothing to say"); StoryLint.Line(errs, "posts " + post.Who, l); }
        }
        foreach (var d in people.GroupBy(x => x.b.District))
            foreach (var k in new[] { "stall", "beat", "supply" })
                if (!d.Any(x => All.GetValueOrDefault(x.p.Id)?.Kind == k)) errs.Add($"posts: nobody in {d.Key} has a {k}");
        foreach (var k in new[] { "week", "week_grown", "week_only", "steward", "price" }) { if (Say(k).Length == 0) errs.Add("posts: no line for " + k); StoryLint.Line(errs, "posts " + k, Say(k)); }
        return errs;
    }
}
