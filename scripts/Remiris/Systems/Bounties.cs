using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// [DRAFT - Claude] quests thread 12/04: the work board's bounties. Repeatable fight contracts per region (hunt a Hulk of
/// each left hand, clear a Binder nest, break a Beast pack, thin the Pack Hunters, run off wolves, break a cult watch),
/// read from data/world/bounties.json (tools/gen_bounties.py), paid on the 12/04 money scale.
///
/// A bounty id is "&lt;template&gt;.&lt;region&gt;". Its fight is a repeatable encounter, enc_bt_&lt;template&gt;_&lt;region&gt;,
/// put into <see cref="Encounters"/> when the bounty is taken, so the combat stage runs it like any other fight and
/// Encounters.Report ends it. Lifecycle: posted at dawn (or seeded) → taken at a board → the fight won or spared → paid
/// at any board. The first pay sets work.first_paid (the "work board" quest's last step). All state is world values:
///   ws.bounty.board.&lt;region&gt; = posted template ids; ws.bounty.&lt;id&gt;.posted = day; .state = taken | done;
///   .site = map place; .seeded = day it was seeded; ws.bounty.&lt;id&gt;.count = times paid; ws.bounty.cd.&lt;id&gt; = day posted.
/// Pay: the template's pay for the act, less <c>repeatDecay</c> per earlier pay in that region (down to <c>repeatFloor</c>),
/// plus <c>seededBonus</c> while a seeded bounty is fresh (and a seed resets the decay: the trouble is new).
/// The AI director seeds bounties from what is happening (<see cref="Seed"/>, <see cref="Seeder"/>); a raid watch on a
/// settlement seeds a cult watch bounty by itself.
/// </summary>
public static class Bounties
{
    public const string DataPath = "res://data/world/bounties.json";
    public const string EncPrefix = "enc_bt_";
    public const string FirstPaidFlag = "work.first_paid", FirstTakenFlag = "work.first_taken";

    public sealed record FoeRow(string Kind, int[] Count, bool Boss, string Note);
    public sealed record Template(string Id, string Title, string Text, string Size, Dictionary<string, int> Regions, int Until, string Site,
        Dictionary<string, string> KindByRegion, List<List<FoeRow>> Waves, int[] Pay, int CooldownDays, bool SeedOnly)
    {
        /// <summary>12/04 Verge bounties: "verge" = posted by the people past the wall, paid partly in what they have.</summary>
        public string By { get; init; } = "";
        public Dictionary<string, int> Goods { get; init; } = new();
        public bool Verge => By == "verge";
    }
    public sealed record Posting(string Id, Template T, string Region, string State, int Posted, bool Seeded, string Site, string Title, string Text, int Pay);

    public static readonly Dictionary<string, Template> Templates = new();
    public static int BoardSize = 3, MaxTaken = 3, ExpireDays = 5, SeededDays = 3;
    public static float RepeatDecay = 0.15f, RepeatFloor = 0.55f, SeededBonus = 0.25f, StageNear = 60f, StageFar = 120f;
    static bool _loaded, _installed;

    /// <summary>(level root, encounter id, the site's world position, player) to whatever the stage returns. The combat thread
    /// wires its encounter stage here; unset, <see cref="BountyStage"/> spawns the waves with the plain foe defs.</summary>
    public static Func<Node, string, Vector3, Node3D, object> Stage;
    /// <summary>The AI director's say at dawn: (day) to the bounties it wants posted (region, template, why).</summary>
    public static Func<int, IEnumerable<(string region, string template, string why)>> Seeder;
    /// <summary>Is the player at a board? Default: the Guard post by the Ring, or a lit waystone.</summary>
    public static Func<bool> AtBoard = DefaultAtBoard;
    public static float BoardReach = 12f, GuardPostReach = 30f;
    public static event Action<string, int> Paid;   // (bounty id, marks)
    public static string LastSeedWhy { get; private set; } = "";

    // ---------------------------------------------------------------- data
    public static List<string> Load(string path = DataPath)
    {
        var errs = new List<string>();
        _loaded = true;
        Templates.Clear();
        if (!Godot.FileAccess.FileExists(path)) { errs.Add("bounties: " + path + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
            var r = doc.RootElement;
            var ru = r.GetProperty("rules");
            int I(string k, int f) => ru.TryGetProperty(k, out var v) ? v.GetInt32() : f;
            float F(string k, float f) => ru.TryGetProperty(k, out var v) ? v.GetSingle() : f;
            BoardSize = I("boardSize", 3); MaxTaken = I("maxTaken", 3); ExpireDays = I("expireDays", 5); SeededDays = I("seededDays", 3);
            RepeatDecay = F("repeatDecay", 0.15f); RepeatFloor = F("repeatFloor", 0.55f); SeededBonus = F("seededBonus", 0.25f);
            StageNear = F("stageNear", 60f); StageFar = F("stageFar", 120f);
            foreach (var t in r.GetProperty("templates").EnumerateArray())
            {
                string S(string k) => t.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
                var waves = t.GetProperty("waves").EnumerateArray().Select(w => w.EnumerateArray().Select(f => new FoeRow(
                    f.GetProperty("kind").GetString(), f.GetProperty("count").EnumerateArray().Select(c => c.GetInt32()).ToArray(),
                    f.TryGetProperty("boss", out var b) && b.GetBoolean(), f.TryGetProperty("note", out var n) ? n.GetString() : "")).ToList()).ToList();
                var tp = new Template(S("id"), S("title"), S("text"), S("size"),
                    t.GetProperty("regions").EnumerateObject().ToDictionary(o => o.Name, o => o.Value.GetInt32()),
                    t.TryGetProperty("until", out var u) ? u.GetInt32() : 5, S("site"),
                    t.TryGetProperty("kindByRegion", out var kb) ? kb.EnumerateObject().ToDictionary(o => o.Name, o => o.Value.GetString()) : new(),
                    waves, t.GetProperty("pay").EnumerateArray().Select(x => x.GetInt32()).ToArray(),
                    t.TryGetProperty("cooldownDays", out var cd) ? cd.GetInt32() : 3, t.TryGetProperty("seedOnly", out var so) && so.GetBoolean());
                tp = tp with
                {
                    By = S("by"),
                    Goods = t.TryGetProperty("goods", out var gd) ? gd.EnumerateObject().ToDictionary(o => o.Name, o => o.Value.GetInt32()) : new(),
                };
                Templates[tp.Id] = tp;
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { errs.Add("bounties: " + ex.Message); }
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[bounties] " + e); }
    public static int Act => int.TryParse(QuestLog.Act, out int n) ? Math.Clamp(n, 1, 5) : QuestLog.Act == "epilogue" ? 5 : 1;
    static int Today => Remiris.World.CityClock.Day;
    static int Hash(params object[] parts) { unchecked { int h = 17; foreach (var p in parts) foreach (char ch in p?.ToString() ?? "") h = h * 31 + ch; return h & 0x7fffffff; } }

    /// <summary>Wire the dawn, the raid watch, the fights' ends and the first notice. Safe to call twice.</summary>
    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Ensure();
        WorldTime.DawnPassed += (day, _, _) => Dawn(day);
        RaidCycle.StateChanged += (settlement, state) =>
        {
            if (state != "watched") return;
            var s = RaidCycle.Settlements.FirstOrDefault(x => x.Id == settlement);
            if (s != null) Seed(s.Region, "cult_watch", $"{s.Name.Replace(" (DRAFT)", "")} is being watched");
        };
        Encounters.Ended += OnEnded;
        Encounters.Extra = () => Taken().Select(p => Def(p.Id));
        StoryFlags.FlagSet += f => { if (f == FirstTakenFlag) FirstNotice(); };
    }

    // ---------------------------------------------------------------- ids and state
    public static string Id(string template, string region) => template + "." + region;
    static (string t, string r) Split(string id) { int i = id.IndexOf('.'); return i < 0 ? (id, "") : (id[..i], id[(i + 1)..]); }
    public static string EncounterOf(string id) => EncPrefix + id.Replace('.', '_');
    public static string BountyOf(string encounterId)
    {
        if (encounterId == null || !encounterId.StartsWith(EncPrefix)) return null;
        string rest = encounterId[EncPrefix.Length..];
        Ensure();
        foreach (var t in Templates.Keys.OrderByDescending(k => k.Length))
            if (rest.StartsWith(t + "_")) return Id(t, rest[(t.Length + 1)..]);
        return null;
    }
    static string K(string id, string what) => $"bounty.{id}.{what}";
    public static List<string> BoardIds(string region) { var v = WorldState.Get("bounty.board." + region); return v.Length == 0 ? new() : v.Split(',').ToList(); }
    static void SetBoard(string region, List<string> ids) => WorldState.Set("bounty.board." + region, string.Join(",", ids));
    public static string StateOf(string id) => WorldState.Get(K(id, "state"));
    public static int TimesPaid(string id) => WorldState.GetInt(K(id, "count"));

    /// <summary>Regions that have any bounty (the template lists, plus "city").</summary>
    public static IEnumerable<string> Regions() { Ensure(); return Templates.Values.SelectMany(t => t.Regions.Keys).Distinct(); }

    /// <summary>Templates this region offers in this act.</summary>
    public static IEnumerable<Template> Offered(string region, int act) { Ensure(); return Templates.Values.Where(t => !t.SeedOnly && t.Regions.TryGetValue(region, out var from) && act >= from && act <= t.Until && t.Pay[act - 1] > 0); }

    // ---------------------------------------------------------------- posting
    /// <summary>Dawn: stale untaken bounties come down, each region's board adds one (up to the board size), then the director seeds.</summary>
    public static void Dawn(int? day = null)
    {
        Ensure();
        int d = day ?? Today, act = Act;
        foreach (var region in Regions().ToList())
        {
            var board = BoardIds(region);
            foreach (var tid in board.ToList())
            {
                string id = Id(tid, region);
                if (StateOf(id) == "" && d - WorldState.GetInt(K(id, "posted"), d) >= ExpireDays) { board.Remove(tid); Clear(id); }
            }
            SetBoard(region, board);
            if (board.Count >= BoardSize) continue;
            var pick = Offered(region, act).Where(t => !board.Contains(t.Id) && d - WorldState.GetInt("bounty.cd." + Id(t.Id, region), -9999) >= t.CooldownDays)
                .OrderBy(t => Hash(d, region, t.Id)).FirstOrDefault();
            if (pick != null) Post(pick.Id, region, d, false);
        }
        if (Seeder != null)
            foreach (var (region, template, why) in Seeder(d) ?? Enumerable.Empty<(string, string, string)>()) Seed(region, template, why, d);
    }

    static void Post(string template, string region, int day, bool seeded)
    {
        string id = Id(template, region);
        var board = BoardIds(region);
        if (!board.Contains(template)) board.Add(template);
        SetBoard(region, board);
        WorldState.Set(K(id, "posted"), day);
        WorldState.Set("bounty.cd." + id, day);
        if (WorldState.Get(K(id, "site")).Length == 0) WorldState.Set(K(id, "site"), PickSite(Templates[template], region, day));
        if (seeded) { WorldState.Set(K(id, "seeded"), day); WorldState.Set(K(id, "count"), 0); }
    }

    static void Clear(string id)
    {
        foreach (var w in new[] { "posted", "state", "site", "seeded" }) StoryFlags.ClearPrefix(WorldState.ValuePrefix + K(id, w) + "=");
    }

    /// <summary>The director (or the world) wants this fought now: posted straight away, even past the board size (the oldest
    /// untaken, unseeded bounty makes room), paid more while it is fresh, and the region's repeat discount is forgiven.
    /// Returns false for an unknown template or one already taken.</summary>
    public static bool Seed(string region, string template, string why = "", int? day = null)
    {
        Ensure();
        if (!Templates.TryGetValue(template, out var t) || string.IsNullOrEmpty(region)) return false;
        if (!t.SeedOnly && !t.Regions.ContainsKey(region)) return false;
        string id = Id(template, region);
        if (StateOf(id) != "") return false;
        int d = day ?? Today;
        var board = BoardIds(region);
        if (!board.Contains(template) && board.Count >= BoardSize)
        {
            var drop = board.Where(x => StateOf(Id(x, region)) == "" && WorldState.Get(K(Id(x, region), "seeded")).Length == 0).OrderBy(x => WorldState.GetInt(K(Id(x, region), "posted"))).FirstOrDefault();
            if (drop != null) { board.Remove(drop); Clear(Id(drop, region)); SetBoard(region, board); }
        }
        Post(template, region, d, true);
        LastSeedWhy = why;
        if (why.Length > 0) WorldState.Set(K(id, "why"), why.Replace(',', ';'));
        return true;
    }

    // ---------------------------------------------------------------- sites
    static string PickSite(Template t, string region, int day)
    {
        if (t.Site.Length > 0) return t.Site;
        var spots = WorldMap.Places.Where(p => p.Region == region && p.Kind is "camp" or "site" or "landmark").ToList();
        if (spots.Count == 0) spots = WorldMap.Places.Where(p => p.Region == region).ToList();
        return spots.Count == 0 ? region : spots[Hash(day, t.Id, region) % spots.Count].Id;
    }

    /// <summary>Where the fight is on the map (world level metres), and the name for the notice.</summary>
    public static (float x, float z, string name) SiteOf(string id)
    {
        string s = WorldState.Get(K(id, "site"));
        var pl = WorldMap.Places.FirstOrDefault(p => p.Id == s);
        if (pl != null) return (pl.X, pl.Z, pl.Name);
        var di = WorldMap.Districts.FirstOrDefault(p => p.Id == s);
        if (di != null) return (di.X, di.Z, di.Name);
        var (_, region) = Split(id);
        var rg = WorldMap.RegionById(region);
        return rg != null ? (rg.X, rg.Z, rg.Name) : (0f, 0f, "the city");
    }

    // ---------------------------------------------------------------- what the board shows
    static string BeastName(string kind) => kind.StartsWith("beast_") ? char.ToUpperInvariant(kind[6]) + kind[7..].Replace('_', ' ') : kind;

    static Dictionary<string, string> FillFor(string id)
    {
        var (tid, region) = Split(id);
        var t = Templates[tid];
        var fill = new Dictionary<string, string> { ["site"] = SiteOf(id).name, ["region"] = WorldMap.RegionById(region)?.Name ?? "the city" };
        if (t.KindByRegion.TryGetValue(region, out var k)) fill["beast"] = BeastName(k);
        return fill;
    }

    public static int PayFor(string id, int? act = null, int? day = null)
    {
        Ensure();
        var (tid, _) = Split(id);
        if (!Templates.TryGetValue(tid, out var t)) return 0;
        int a = act ?? Act;
        float pay = t.Pay[Math.Clamp(a, 1, 5) - 1];
        pay *= Math.Max(RepeatFloor, 1f - RepeatDecay * TimesPaid(id));
        int seeded = WorldState.GetInt(K(id, "seeded"), -1);
        if (seeded >= 0 && (day ?? Today) - seeded <= SeededDays) pay *= 1f + SeededBonus;
        return (int)MathF.Round(pay / 5f) * 5;
    }

    public static Posting Show(string id)
    {
        Ensure();
        var (tid, region) = Split(id);
        if (!Templates.TryGetValue(tid, out var t)) return null;
        var fill = FillFor(id);
        string why = WorldState.Get(K(id, "why"));
        string text = WorldContent.Fill(t.Text, fill) + (why.Length > 0 && WorldState.Get(K(id, "seeded")).Length > 0 ? $" ({why}.)" : "") + GoodsLine(t);
        return new Posting(id, t, region, StateOf(id), WorldState.GetInt(K(id, "posted")), WorldState.Get(K(id, "seeded")).Length > 0,
            WorldState.Get(K(id, "site")), WorldContent.Fill(t.Title, fill), text, PayFor(id));
    }

    /// <summary>12/04 Verge: " Also pays: 3 Clan jerky, a Horn." ("" when the template pays only marks).</summary>
    public static string GoodsLine(Template t)
    {
        if (t.Goods.Count == 0) return "";
        var parts = t.Goods.Select(g => (Items.Get(g.Key)?.Name ?? g.Key) is var n && g.Value == 1 ? n : $"{g.Value} {n}");
        return (t.Verge ? " They pay what they can, and the rest in kind: " : " Also pays: ") + string.Join(", ", parts) + ".";
    }

    /// <summary>What a board in this region lists: its own postings. The Guard post (region "city") lists every region's.</summary>
    public static List<Posting> BoardFor(string region)
    {
        Ensure();
        var regions = region == "city" ? Regions().ToList() : new List<string> { region };
        return regions.SelectMany(r => BoardIds(r).Select(t => Show(Id(t, r)))).Where(p => p != null).OrderBy(p => p.State == "done" ? 0 : p.State == "taken" ? 1 : 2).ToList();
    }

    public static IEnumerable<Posting> Taken() => Regions().SelectMany(r => BoardIds(r).Select(t => Id(t, r))).Where(id => StateOf(id) is "taken").Select(Show).Where(p => p != null);
    public static int TakenCount => Regions().Sum(r => BoardIds(r).Count(t => StateOf(Id(t, r)) == "taken"));

    /// <summary>The board region at the player: the map region, with the city and the old castle reading as the city board.</summary>
    public static string RegionHere()
    {
        if (WorldMap.PlayerAt?.Invoke() is not { } p) return "city";
        var ws = WorldMap.Waystones.OrderBy(w => (w.X - p.x) * (w.X - p.x) + (w.Z - p.z) * (w.Z - p.z)).FirstOrDefault();
        bool atStone = ws != null && (ws.X - p.x) * (ws.X - p.x) + (ws.Z - p.z) * (ws.Z - p.z) <= BoardReach * BoardReach;
        var r = atStone ? ws.Region : WorldMap.RegionAt(p.x, p.z)?.Id ?? "";
        return r is "lucendra" or "old_castle" or "" ? "city" : r;
    }

    static bool DefaultAtBoard()
    {
        if (WorldMap.PlayerAt?.Invoke() is not { } p) return false;
        var post = WorldMap.Districts.FirstOrDefault(d => d.Id == "lumen_ring");
        if (post != null && (post.X - p.x) * (post.X - p.x) + (post.Z - p.z) * (post.Z - p.z) <= GuardPostReach * GuardPostReach) return true;
        return WorldMap.Waystones.Any(w => WorldMap.Lit(w) && (w.X - p.x) * (w.X - p.x) + (w.Z - p.z) * (w.Z - p.z) <= BoardReach * BoardReach);
    }

    // ---------------------------------------------------------------- taking, fighting, paying
    /// <summary>Take a posted bounty: its fight goes into the encounters (fresh flags: it can be fought again). "" or the reason.</summary>
    public static string Take(string id)
    {
        Ensure();
        var (tid, region) = Split(id);
        if (!Templates.ContainsKey(tid) || !BoardIds(region).Contains(tid)) return "That notice is gone.";
        if (StateOf(id) != "") return "Already taken.";
        if (TakenCount >= MaxTaken) return $"You carry {MaxTaken} contracts already.";
        WorldState.Set(K(id, "state"), "taken");
        string enc = EncounterOf(id);
        StoryFlags.ClearPrefix("encounter." + enc + ".");
        Encounters.Put(Def(id));
        return "";
    }

    /// <summary>The bounty's fight as an encounter, with this act's counts.</summary>
    public static Encounters.Def Def(string id, int? act = null)
    {
        Ensure();
        var (tid, region) = Split(id);
        var t = Templates[tid];
        int a = Math.Clamp(act ?? Act, 1, 5) - 1;
        var d = new Encounters.Def { Id = EncounterOf(id), Title = WorldContent.Fill(t.Title, FillFor(id)), Act = (a + 1).ToString(), Win = t.Waves.Any(w => w.Any(f => f.Boss)) ? "boss_down" : "all_down", Repeat = true, Goal = "Fight for the bounty" };
        string kind = t.KindByRegion.GetValueOrDefault(region, "");
        foreach (var w in t.Waves)
        {
            var foes = w.Where(f => f.Count[a] > 0).Select(f => new Encounters.Foe(f.Kind.Replace("{kind}", kind), f.Count[a], f.Boss, "", f.Note)).ToList();
            if (foes.Count > 0) d.Waves.Add(new Encounters.Wave(foes, "", ""));
        }
        return d;
    }

    static void OnEnded(string enc, string outcome)
    {
        var id = BountyOf(enc);
        if (id == null || StateOf(id) != "taken") return;
        if (outcome is "won" or "spared") WorldState.Set(K(id, "state"), "done");
    }

    /// <summary>At a board: pay a finished bounty. Returns the marks paid (0 = nothing to collect).</summary>
    public static int Collect(string id)
    {
        Ensure();
        if (StateOf(id) != "done") return 0;
        var (tid, region) = Split(id);
        int pay = PayFor(id);
        Purse.Earn(pay, "bounty." + tid);
        foreach (var (item, n) in Templates[tid].Goods) Items.Give(item, n);   // 12/04 Verge: the rest in what they have
        WorldState.Add(K(id, "count"));
        WorldState.Add("bounty.paid");
        var board = BoardIds(region); board.Remove(tid); SetBoard(region, board);
        Clear(id);
        StoryFlags.Set(FirstPaidFlag);
        Paid?.Invoke(id, pay);
        return pay;
    }

    /// <summary>Holm's first notice: "I'll take the rats" posts and takes the canal rats bounty.</summary>
    static void FirstNotice()
    {
        string id = Id("canal_rats", "city");
        if (!Templates.ContainsKey("canal_rats") || StateOf(id) != "") return;
        Post("canal_rats", "city", Today, false);
        Take(id);
    }

    // ---------------------------------------------------------------- staging
    public static int StageCalls { get; private set; }
    public static object Call(Node root, string encounterId, Vector3 at, Node3D player)
    {
        StageCalls++;
        WorldState.Add("encounter." + encounterId + ".staged");
        return Stage != null ? Stage(root, encounterId, at, player) : BountyStage.Run(root, encounterId, at, player);
    }

    // ---------------------------------------------------------------- validate
    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        foreach (var t in Templates.Values)
        {
            if (t.Pay.Length != 5) errs.Add($"bounties: {t.Id} needs five pays");
            foreach (var f in t.Waves.SelectMany(w => w))
            {
                var kinds = f.Kind.Contains("{kind}") ? t.KindByRegion.Values : new[] { f.Kind } as IEnumerable<string>;
                foreach (var k in kinds) if (!Encounters.KnownKind(k)) errs.Add($"bounties: {t.Id} uses unknown foe kind {k}");
            }
            if (t.KindByRegion.Count > 0) foreach (var r in t.Regions.Keys) if (!t.KindByRegion.ContainsKey(r)) errs.Add($"bounties: {t.Id} has no beast for {r}");
            foreach (var r in t.Regions.Keys) if (r != "city" && WorldMap.RegionById(r) == null) errs.Add($"bounties: {t.Id} region {r} is not on the map");
            foreach (var g in t.Goods.Keys) if (!Items.Known(g)) errs.Add($"bounties: {t.Id} pays unknown goods {g}");
            if (t.Verge && (t.Goods.Count == 0 || t.Regions.ContainsKey("city"))) errs.Add($"bounties: {t.Id} is a Verge bounty, so it pays goods and is never on the city board");
        }
        // a run: post, take, win, collect; the repeat pays less; a seed pays more
        var snap = StoryFlags.All.ToList();
        var act0 = QuestLog.Act;
        try
        {
            QuestLog.Act = "3";
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + "bounty.");
            StoryFlags.Clear(FirstPaidFlag);
            Dawn(100);
            if (!Regions().Any(r => BoardIds(r).Count > 0)) errs.Add("bounties: dawn posted nothing in act 3");
            string id = Id("hulk_empty", "verdant_veil");
            Post("hulk_empty", "verdant_veil", 100, false);
            int pay1 = PayFor(id, 3, 100);   // the first pay on the day it went up: the repeat and seed checks below compare by day
            if (Take(id) != "") errs.Add("bounties: could not take " + id);
            if (Encounters.Get(EncounterOf(id)) is not { } def || !def.Waves.SelectMany(w => w.Foes).Any(f => f.Kind == "thrall_hulk" && f.Boss)) errs.Add("bounties: the taken bounty has no Hulk fight");
            Encounters.Report(EncounterOf(id), "won");
            OnEnded(EncounterOf(id), "won");   // (validate runs without Install's hooks; a second call is a no-op)
            int due = PayFor(id);   // 12/13: read right before Collect; taking and winning can move the city clock out of the seed window
            int got = Collect(id);
            if (got != due || !StoryFlags.Has(FirstPaidFlag)) errs.Add($"bounties: collect paid {got}, expected {due}, or work.first_paid not set");
            Post("hulk_empty", "verdant_veil", 101, false);
            if (PayFor(id, 3, 101) >= pay1) errs.Add("bounties: a repeat in the same region did not pay less");
            Seed("verdant_veil", "hulk_empty", "test", 102);
            if (PayFor(id, 3, 102) <= pay1) errs.Add("bounties: a seeded bounty did not pay more");
            if (!Seed("endless_reach", "cult_watch", "watched", 102) || !BoardIds("endless_reach").Contains("cult_watch")) errs.Add("bounties: a seed-only template could not be seeded");
            if (BoardFor("city").Count < BoardFor("verdant_veil").Count) errs.Add("bounties: the Guard post board lists less than a region's");
        }
        catch (Exception ex) { errs.Add("bounties: " + ex.Message); }
        finally { QuestLog.Act = act0; StoryFlags.Load(snap); Encounters.Load(new List<string>()); }
        return errs;
    }
}
