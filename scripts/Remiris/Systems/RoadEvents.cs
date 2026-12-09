using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] quests thread 12/04: roadside world events out on the regions' roads (data/world/road_events.json,
/// tools/gen_road_events.py). Caravans under attack, beast tribe migrations, Cult patrols and weather events, each tied to
/// regions, acts, day parts and weather; about 3 in 5 carry a fight. <see cref="RoadWatch"/> deals at most one at a time
/// ahead of a travelling player: never in the city, never while the AI director holds the road (<see cref="Hold"/>), more
/// often under a harder director pressure row. A fight is a runtime encounter (enc_road_&lt;id&gt;) staged like a bounty's; a
/// peaceful event resolves when a player stays and helps, or the fire is doused (rain, or <see cref="Douse"/>).</summary>
public static class RoadEvents
{
    public const string DataPath = "res://data/world/road_events.json";
    /// <summary>The story thread's lines (12/04): per event line/done/lost/who/ask/thanks, and companion start/done lines by kind.</summary>
    public const string LinesPath = "res://data/text/road_event_lines.json";
    public static float AskReach = 25f;
    public const string EncPrefix = "enc_road_", Prefix = "road.";
    public static readonly string[] Kinds = { "caravan", "migration", "cult_patrol", "weather" };
    public static readonly string[] Parts = { "dawn", "day", "dusk", "night" };
    public static readonly string[] WeatherWords = { "clear", "rain", "fog", "storm" };
    static readonly string[] People = { "cultist", "cult_adept", "handler", "herald", "paviser", "raider", "retainer" };
    static readonly string[] Compass = { "north", "south", "east", "west" };
    /// <summary>True when player text uses a compass word (Oriid: none in player-facing text).</summary>
    public static bool HasCompassWord(string text) => (text ?? "").ToLowerInvariant().Split(' ', ',', '.', ':', ';', '!', '?')
        .Any(word => Compass.Any(c => word == c || word == c + "ern" || word == c + "ward"));

    public sealed record Foe(string Kind, int[] Count, bool Boss);
    public sealed class Def
    {
        public string Id = "", Kind = "", Title = "", Line = "", Done = "", Lost = "", Needs = "", Virtue = "", Item = "";
        public string Win = "", Protect = "", Help = "", Hint = "";
        public string Who = "", Ask = "", Thanks = "";
        public string[] Regions = Array.Empty<string>(), PartsAt = Array.Empty<string>(), Weather = Array.Empty<string>();
        public int ActFrom = 1, ActTo = 5;
        public int[] Marks = new int[5];
        public readonly List<List<Foe>> Waves = new();
        public bool Fight => Waves.Count > 0;
    }

    public static readonly Dictionary<string, Def> All = new();
    /// <summary>Companion lines by event kind: kind -> companion -> ("start" | "done") -> line.</summary>
    public static readonly Dictionary<string, Dictionary<string, Dictionary<string, string>>> Companion = new();
    /// <summary>The live event's "ask" has been called (the person called out as a player came near).</summary>
    public static bool Asked;
    public static float TickSeconds = 30f, ChancePerTick = 0.08f, GapMinutes = 7f, AheadMin = 55f, AheadMax = 80f, HelpSeconds = 6f, HelpReach = 12f, LapseM = 220f;
    public static int CooldownDays = 2;
    public static float ShareMin = 0.55f, ShareMax = 0.65f;

    /// <summary>The AI director holds the road quiet (glue: PacingDirector.Fight.HoldHostiles).</summary>
    public static Func<bool> Hold = () => false;
    /// <summary>The combat thread's stage; null = the plain <see cref="BountyStage"/>.</summary>
    public static Func<Node, string, Vector3, Node3D, object> Stage;
    public static event Action<string, string> Ended;   // (event id, "won" | "helped" | "lost" | "lapsed")
    /// <summary>12/04 art (verge-art 0001): the event's road scene (glue: ProxyProps.RoadScene(parent, id, at, yawDeg)); null = none.</summary>
    public static Func<Node, string, Vector3, float, Node> Scene;
    /// <summary>Sets the scene's look word as the event ends (glue: ProxyProps.SetAll(scene, word)).</summary>
    public static Action<Node, string> Look;
    public static Node LiveScene { get; private set; }
    /// <summary>The look word an event's scene takes as it ends, by outcome ("" = leave it).</summary>
    public static string LookFor(string id, string outcome) => (id, outcome) switch
    {
        ("storm_fire" or "dry_grassfire", "helped") => "doused",
        ("storm_fire" or "dry_grassfire", _) => "burnt",
        ("caravan_axle", "helped") => "fixed",
        ("cult_prisoners", "won") => "freed",
        ("cult_heralds", "won") => "ringing",
        _ => "",
    };

    /// <summary>The live event ("" = none), where it is, how long a player has helped.</summary>
    public static string Live { get; private set; } = "";
    public static Vector3 LiveAt { get; private set; }
    public static int LiveAct { get; private set; } = 1;
    public static float Helped;
    /// <summary>Real seconds since the last event ended (starts open).</summary>
    public static float SinceLast;   // from boot the first gap runs too
    static bool _loaded, _installed;

    static void Ensure() { if (!_loaded) Load(); }

    public static List<string> Load(string path = DataPath)
    {
        var errs = new List<string>();
        _loaded = true; All.Clear();
        if (!Godot.FileAccess.FileExists(path)) { errs.Add("road events: " + path + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
            var r = doc.RootElement;
            var ru = r.GetProperty("rules");
            TickSeconds = ru.GetProperty("tickSeconds").GetSingle(); ChancePerTick = ru.GetProperty("chancePerTick").GetSingle();
            GapMinutes = ru.GetProperty("gapMinutes").GetSingle(); CooldownDays = ru.GetProperty("cooldownDays").GetInt32();
            var ah = ru.GetProperty("aheadM"); AheadMin = ah[0].GetSingle(); AheadMax = ah[1].GetSingle();
            HelpSeconds = ru.GetProperty("helpSeconds").GetSingle(); HelpReach = ru.GetProperty("helpReach").GetSingle(); LapseM = ru.GetProperty("lapseM").GetSingle();
            var fs = ru.GetProperty("fightShare"); ShareMin = fs[0].GetSingle(); ShareMax = fs[1].GetSingle();
            static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            static string[] A(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.EnumerateArray().Select(x => x.GetString() ?? "").ToArray() : Array.Empty<string>();
            foreach (var e in r.GetProperty("events").EnumerateArray())
            {
                var d = new Def
                {
                    Id = S(e, "id"), Kind = S(e, "kind"), Title = S(e, "title"), Line = S(e, "line"), Done = S(e, "done"), Lost = S(e, "lost"),
                    Needs = S(e, "needs"), Virtue = S(e, "virtue"), Item = S(e, "item"),
                    Regions = A(e, "regions"), PartsAt = A(e, "parts"), Weather = A(e, "weather"),
                };
                var acts = e.GetProperty("acts"); d.ActFrom = acts[0].GetInt32(); d.ActTo = acts[1].GetInt32();
                d.Marks = e.GetProperty("marks").EnumerateArray().Select(x => x.GetInt32()).ToArray();
                if (e.TryGetProperty("fight", out var f))
                {
                    d.Win = S(f, "win"); d.Protect = S(f, "protect");
                    foreach (var w in f.GetProperty("waves").EnumerateArray())
                        d.Waves.Add(w.EnumerateArray().Select(x => new Foe(S(x, "kind"), x.GetProperty("count").EnumerateArray().Select(c => c.GetInt32()).ToArray(),
                            x.TryGetProperty("boss", out var b) && b.ValueKind == JsonValueKind.True)).ToList());
                }
                if (e.TryGetProperty("help", out var h)) { d.Help = S(h, "how"); d.Hint = S(h, "hint"); }
                All[d.Id] = d;
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException) { errs.Add("road events: " + ex.Message); }
        errs.AddRange(LoadLines());
        return errs;
    }

    /// <summary>The story thread's wording over the generator's DRAFT lines (missing file = keep the DRAFT lines).</summary>
    public static List<string> LoadLines(string path = LinesPath)
    {
        var errs = new List<string>();
        Companion.Clear();
        if (!Godot.FileAccess.FileExists(path)) return errs;
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
            var r = doc.RootElement;
            static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            if (r.TryGetProperty("events", out var evs))
                foreach (var e in evs.EnumerateObject())
                {
                    if (!All.TryGetValue(e.Name, out var d)) { errs.Add($"road events: lines for unknown event {e.Name}"); continue; }
                    string L(string k, string was) => S(e.Value, k) is { Length: > 0 } v ? v : was;
                    d.Line = L("line", d.Line); d.Done = L("done", d.Done); d.Lost = L("lost", d.Lost);
                    d.Who = L("who", d.Who); d.Ask = L("ask", d.Ask); d.Thanks = L("thanks", d.Thanks);
                }
            if (r.TryGetProperty("companions", out var cs))
                foreach (var k in cs.EnumerateObject())
                {
                    var byCo = Companion[k.Name] = new();
                    foreach (var co in k.Value.EnumerateObject())
                        byCo[co.Name] = co.Value.EnumerateObject().Where(x => x.Value.ValueKind == JsonValueKind.String).ToDictionary(x => x.Name, x => x.Value.GetString() ?? "");
                }
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException) { errs.Add("road events: lines: " + ex.Message); }
        return errs;
    }

    /// <summary>A companion's line for an event kind ("start" or "done"; "" = none).</summary>
    public static string CompanionLine(string kind, string companion, string when)
    {
        Ensure();
        return Companion.TryGetValue(kind ?? "", out var byCo) && byCo.TryGetValue(companion ?? "", out var l) && l.TryGetValue(when, out var line) ? line : "";
    }

    /// <summary>The person's call as a player comes near (once per event). True when it played.</summary>
    public static bool CallOut(Remiris.Player.PlayerController p)
    {
        var e = Get(Live);
        if (e == null || Asked || e.Ask.Length == 0) return false;
        Asked = true;
        p?.Post(e.Who.Length > 0 ? $"{e.Who}: {e.Ask}" : e.Ask);
        return true;
    }

    public static Def Get(string id) { Ensure(); return All.TryGetValue(id ?? "", out var d) ? d : null; }
    static string K(string id, string what) => WorldState.ValuePrefix + Prefix + id + "." + what;
    public static int LastDay(string id) => WorldState.GetInt(Prefix + id + ".day", -999);
    public static int Count(string id) => WorldState.GetInt(Prefix + id + ".count");

    /// <summary>Is a "needs" condition met: "burned" = a raided settlement in this region lies burned; else a quest check.</summary>
    public static bool NeedsMet(string needs, string region)
    {
        if (string.IsNullOrEmpty(needs)) return true;
        if (needs == "burned") return RaidCycle.Burned().Any(s => RaidCycle.Settlements.FirstOrDefault(x => x.Id == s)?.Region == region);
        return QuestCheck.Holds(needs);
    }

    /// <summary>What can happen here and now (cooldowns kept).</summary>
    public static List<Def> Eligible(string region, int act, string part, string weather, int day)
    {
        Ensure();
        return All.Values.Where(d => d.Regions.Contains(region) && act >= d.ActFrom && act <= d.ActTo && d.PartsAt.Contains(part)
                                     && (d.Weather.Length == 0 || d.Weather.Contains(weather)) && day - LastDay(d.Id) >= CooldownDays
                                     && (!d.Fight || d.Waves.Any(w => w.Any(f => f.Count[act - 1] > 0))) && NeedsMet(d.Needs, region)).ToList();
    }

    /// <summary>One pick: an event that needs its weather or a burned settlement is likelier when that holds; a repeat less so.</summary>
    public static Def Pick(string region, int act, string part, string weather, int day, Random rng)
    {
        var list = Eligible(region, act, part, weather, day);
        if (list.Count == 0) return null;
        float W(Def d) => (d.Weather.Length > 0 && d.Weather.Length < 4 ? 2f : 1f) * (d.Needs.Length > 0 ? 2f : 1f) / (1f + 0.5f * Math.Min(4, Count(d.Id)));
        float total = list.Sum(W), roll = (float)rng.NextDouble() * total;
        foreach (var d in list) { roll -= W(d); if (roll <= 0f) return d; }
        return list[^1];
    }

    /// <summary>Should the road speak on this tick: no event live, the gap passed, the director not holding, the roll.</summary>
    public static bool Roll(Random rng)
    {
        if (Live.Length > 0 || SinceLast < GapMinutes * 60f || (Hold?.Invoke() ?? false)) return false;
        float pressure = DifficultyRows.Current?.DirectorPressure ?? 1f;
        return rng.NextDouble() < ChancePerTick * pressure;
    }

    /// <summary>The event's fight as an encounter, with this act's counts.</summary>
    public static Encounters.Def EncounterDef(string id, int act)
    {
        var e = Get(id);
        if (e == null || !e.Fight) return null;
        int a = Math.Clamp(act, 1, 5) - 1;
        var d = new Encounters.Def { Id = EncPrefix + id, Title = e.Title, Act = (a + 1).ToString(), Win = e.Win, Protect = e.Protect, Repeat = true, Goal = e.Title };
        foreach (var w in e.Waves)
        {
            var foes = w.Where(f => f.Count[a] > 0).Select(f => new Encounters.Foe(f.Kind, f.Count[a], f.Boss, "", "")).ToList();
            if (foes.Count > 0) d.Waves.Add(new Encounters.Wave(foes, "", ""));
        }
        return d;
    }

    public static string EventOf(string encounter) => encounter != null && encounter.StartsWith(EncPrefix) ? encounter[EncPrefix.Length..] : null;

    /// <summary>Start an event at a spot. Fights are staged at once; a peaceful event waits for a player's help.</summary>
    public static object Start(string id, Node root, Vector3 at, Remiris.Player.PlayerController player, int act, int day)
    {
        Install();
        var e = Get(id);
        if (e == null || Live.Length > 0) return null;
        Live = id; LiveAt = at; LiveAct = Math.Clamp(act, 1, 5); Helped = 0f; Asked = false;
        WorldState.Set(Prefix + id + ".day", day);
        WorldState.Add(Prefix + "started");
        LiveScene = root != null && Scene != null ? Scene(root, id, at, player != null ? Mathf.RadToDeg(player.GlobalRotation.Y) + 90f : 0f) : null;
        player?.Post(e.Line + (!e.Fight && e.Hint.Length > 0 ? "\n" + e.Hint : ""));
        if (!e.Fight) return null;
        var enc = EncounterDef(id, act);
        StoryFlags.ClearPrefix("encounter." + enc.Id + ".");
        Encounters.Put(enc);
        return Stage != null ? Stage(root, enc.Id, at, player) : BountyStage.Run(root, enc.Id, at, player);
    }

    /// <summary>A peaceful event's help, a second at a time (RoadWatch calls it while a player is near). True when done.</summary>
    public static bool HelpTick(float seconds, bool raining)
    {
        var e = Get(Live);
        if (e == null || e.Fight) return false;
        Helped += e.Help == "douse" && raining ? seconds * 3f : seconds;   // rain does most of a fire's work
        if (Helped < HelpSeconds) return false;
        Finish("helped");
        return true;
    }

    /// <summary>A fire was put out at a spot (the magic thread's Aqua/Hoarfrost on flame): resolves a live fire event there.</summary>
    public static bool Douse(Vector3 at)
    {
        var e = Get(Live);
        if (e == null || e.Help != "douse" || at.DistanceTo(LiveAt) > HelpReach * 2f) return false;
        Finish("helped");
        return true;
    }

    /// <summary>End the live event: pay on a win or a help, a line either way.</summary>
    public static void Finish(string outcome, Remiris.Player.PlayerController p = null)
    {
        var e = Get(Live);
        string id = Live;
        Live = ""; SinceLast = 0f; Helped = 0f;
        if (LiveScene != null && GodotObject.IsInstanceValid(LiveScene) && LookFor(id, outcome) is { Length: > 0 } word) Look?.Invoke(LiveScene, word);
        LiveScene = null;
        if (e == null) return;
        p ??= Player();
        if (outcome is "won" or "helped")
        {
            int act = LiveAct;
            int marks = e.Marks.Length >= act ? e.Marks[act - 1] : 0;
            if (marks > 0) Purse.Earn(marks, "road." + id);
            if (e.Virtue.Length > 0) Virtues.Act(e.Virtue, 1f, "road " + id);
            if (e.Item.Length > 0) Items.Give(e.Item, 1);
            WorldState.Add(Prefix + id + ".count");
            RunStats.Bump("road_events");
            p?.Post(e.Done + (e.Thanks.Length > 0 ? "\n" + (e.Who.Length > 0 ? $"{e.Who}: {e.Thanks}" : e.Thanks) : ""));   // one post: a second would replace the first
        }
        else if (outcome == "lost" && e.Lost.Length > 0) p?.Post(e.Lost);
        Ended?.Invoke(id, outcome);
    }

    /// <summary>The first live player in the tree (lines go to them).</summary>
    public static Remiris.Player.PlayerController Player() =>
        (Engine.GetMainLoop() as SceneTree)?.GetNodesInGroup("player").OfType<Remiris.Player.PlayerController>().FirstOrDefault(GodotObject.IsInstanceValid);

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Encounters.Ended += (enc, outcome) =>
        {
            string id = EventOf(enc);
            if (id == null || id != Live) return;
            Finish(outcome is "won" or "spared" ? "won" : "lost");
        };
    }

    /// <summary>Tests: forget the live event.</summary>
    public static void Reset() { Live = ""; Helped = 0f; SinceLast = 0f; }

    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        int fights = All.Values.Count(d => d.Fight);
        float share = All.Count == 0 ? 0f : fights / (float)All.Count;
        if (share < ShareMin || share > ShareMax) errs.Add($"road events: {fights} of {All.Count} carry a fight ({share:P0}); the rule is about 3 in 5");
        foreach (var k in Kinds) if (!All.Values.Any(d => d.Kind == k)) errs.Add("road events: no " + k + " event");
        foreach (var reg in WorldMap.Regions.Select(r => r.Id).Where(r => r is not ("lucendra" or "old_castle")))
            if (!All.Values.Any(d => d.Fight && d.Regions.Contains(reg))) errs.Add($"road events: {reg} has no road fight");
        foreach (var d in All.Values)
        {
            if (!Kinds.Contains(d.Kind)) errs.Add($"road events: {d.Id} has unknown kind {d.Kind}");
            if (d.Fight == (d.Help.Length > 0)) errs.Add($"road events: {d.Id} needs a fight or a help, not both");
            if (d.Help.Length > 0 && d.Help is not ("help" or "wait" or "douse")) errs.Add($"road events: {d.Id} has unknown help {d.Help}");
            foreach (var r in d.Regions) if (WorldMap.RegionById(r) == null) errs.Add($"road events: {d.Id} region {r} is not on the map");
            foreach (var p in d.PartsAt) if (!Parts.Contains(p)) errs.Add($"road events: {d.Id} day part {p}");
            foreach (var w in d.Weather) if (!WeatherWords.Contains(w)) errs.Add($"road events: {d.Id} weather {w}");
            if (d.Marks.Length != 5) errs.Add($"road events: {d.Id} needs five pays");
            if (d.Virtue.Length > 0 && Virtues.Index(d.Virtue) < 0) errs.Add($"road events: {d.Id} virtue power {d.Virtue}");
            if (d.Item.Length > 0 && !Items.Known(d.Item)) errs.Add($"road events: {d.Id} gives unknown {d.Item}");
            foreach (var t in new[] { d.Title, d.Line, d.Done, d.Lost, d.Hint, d.Ask, d.Thanks })
                foreach (var word in t.ToLowerInvariant().Split(' ', ',', '.', ':', ';', '!', '?'))
                    if (Compass.Any(c => word == c || word == c + "ern" || word == c + "ward")) errs.Add($"road events: {d.Id} says \"{word}\" (no compass words)");
            for (int a = d.ActFrom; d.Fight && a <= d.ActTo; a++)
                if (!d.Waves.Any(w => w.Any(f => f.Count[a - 1] > 0))) errs.Add($"road events: {d.Id} has no foes in act {a}");
            foreach (var w in d.Waves)
            {
                foreach (var f in w)
                {
                    if (!Encounters.KnownKind(f.Kind)) errs.Add($"road events: {d.Id} unknown foe {f.Kind}");
                    if (f.Count.Length != 5) errs.Add($"road events: {d.Id} {f.Kind} needs five counts");
                    if (Fauna.NeverPosted.Contains(f.Kind.StartsWith("wl_") ? f.Kind[3..] : f.Kind)) errs.Add($"road events: {d.Id} fights {f.Kind}, which is never a road fight");
                }
                if (w.Any(f => f.Kind.StartsWith("beast_") || f.Kind.StartsWith("wl_")) && w.Any(f => People.Contains(f.Kind)))
                    errs.Add($"road events: {d.Id} has beasts fighting beside people (no beast ever works with humans)");
            }
            if (d.Waves.Any(w => w.Any(f => f.Kind == "thrall_warden")) && d.Win == "protect") errs.Add($"road events: {d.Id}: a Warden never flees, so its fight is won by putting it down");
        }
        return errs;
    }
}

/// <summary>[DRAFT - Claude] quests thread 12/04: deals road events to a travelling player. Every tick: out in a region (not
/// the city), roll; on a hit, pick an event and start it ahead of the player. While a peaceful event is live, a player
/// standing near it helps; walking far off lets it lapse. SystemsBoot adds one.</summary>
public partial class RoadWatch : Node
{
    readonly Random _rng = new();
    double _t, _help;
    public static bool Enabled = true;

    public override void _Process(double delta)
    {
        RoadEvents.SinceLast += (float)delta;
        if (!Enabled) return;
        var p = RoadEvents.Player();
        if (p == null || !IsInstanceValid(p)) return;
        if (RoadEvents.Live.Length > 0)
        {
            var e = RoadEvents.Get(RoadEvents.Live);
            float dist = (p.GlobalPosition with { Y = 0 }).DistanceTo(RoadEvents.LiveAt with { Y = 0 });
            if (dist > RoadEvents.LapseM) { RoadEvents.Finish("lapsed", p); return; }
            if (dist <= RoadEvents.AskReach) RoadEvents.CallOut(p);
            if (e != null && !e.Fight && dist <= RoadEvents.HelpReach && (_help += delta) >= 1.0)
            {
                _help = 0;
                RoadEvents.HelpTick(1f, Weather.Now is WeatherKind.Rain or WeatherKind.Storm);
            }
            return;
        }
        _t += delta;
        if (_t < RoadEvents.TickSeconds) return;
        _t = 0;
        if (WorldMap.PlayerAt?.Invoke() is not { } at) return;
        string region = WorldMap.RegionAt(at.x, at.z)?.Id ?? "";
        if (region is "" or "old_castle") return;
        if (!RoadEvents.Roll(_rng)) return;
        // 12/04 v10: a story road meeting (world_content.json, now a talk) comes first when one fits; it shares the gap
        if (TalkSpots.RoadMeeting(region, RoadEvents.SinceLast, TalkSpots.SecondsFromSite(at.x, at.z)) is { Length: > 0 } meet)
        {
            RoadEvents.SinceLast = 0f;
            CompanionTalks.Hand(meet);
            return;
        }
        if (region == "lucendra") return;   // road events are for the wild; the city has its meeting (curfew) only
        int act = Bounties.Act;
        var ev = RoadEvents.Pick(region, act, WorldTime.PartWord(CityClock.Part), WorldTime.WeatherWord(Weather.Now), CityClock.Day, _rng);
        if (ev == null) return;
        var fwd = -p.GlobalTransform.Basis.Z with { Y = 0 };
        if (fwd.LengthSquared() < 0.01f) fwd = Vector3.Forward;
        var spot = p.GlobalPosition + fwd.Normalized() * Mathf.Lerp(RoadEvents.AheadMin, RoadEvents.AheadMax, _rng.NextSingle());
        RoadEvents.Start(ev.Id, p.GetParent(), spot, p, act, CityClock.Day);
    }
}
