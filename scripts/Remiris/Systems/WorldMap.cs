using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>v9 world map and travel (OPTION, world map thread 12/04). The data is data/world/map.json (tools/gen_map.py),
/// built from overworld.json and the world block-out, in the world level's metres (the city at 0,0).
/// <list type="bullet">
/// <item>Fog of war: a grid of cells over the map; walking reveals the cells near you (world state map.fog, a bitset).</item>
/// <item>Regions: unknown, rumoured (a quest you've heard of points there, or a talk), seen (you've walked in), charted (a
/// cartographer's sheet: the whole region revealed). Places show once their cell is revealed.</item>
/// <item>The quest marker follows the tracked quest (QuestTracker): an exact pin when its place is known, a rumour circle over
/// the region when not, nothing when the quest names no place (the journal and the people tell you).</item>
/// <item>Fast travel from the map to lit waystones, and inside the city between district stations you have walked. Refused
/// when wanted, in a fight or raid, or inside a labyrinth; refused into a blizzard; storms and snow add an hour.
/// The trip costs an hour a km on the city clock (overworld.json's rule).</item>
/// </list>
/// Hooks the level and the weather fill: PlayerAt, TravelHandler, Blocked, WeatherAt. Numbers and names are DRAFT.</summary>
public static class WorldMap
{
    public const string Path = "res://data/world/map.json";
    public const string FogKey = "map.fog", SeenPrefix = "map.seen.", ChartedPrefix = "map.charted.", HeardPrefix = "map.heard.";

    public sealed record Region(string Id, string Name, float X, float Z, float Radius, string Climate, bool OffMap, string[] Labyrinths);
    public sealed record Place(string Id, string Name, string Kind, float X, float Z, string Region);
    public sealed record Point(string Id, string Name, string Kind, float X, float Z, string Region, string Flag);
    public sealed record Cartographer(string Id, string District, string Place, string[] Sells, int Marks);
    public sealed record Marker(float X, float Z, float Radius, string Label, bool Exact, string Target);

    public static readonly List<Region> Regions = new();
    public static readonly List<Place> Places = new();
    public static readonly List<Point> Districts = new(), Waystones = new();
    public static readonly List<Cartographer> Cartographers = new();
    public static readonly Dictionary<string, string> Where = new();
    public static float Half = 5200f, Marked = 4000f, Cell = 250f, RevealRadius = 300f, RumourRadius = 450f, DistrictReach = 110f;
    public static int HoursPerKm = 1, MinHours = 1;
    public static readonly HashSet<string> RefuseIn = new();
    public static readonly Dictionary<string, int> ExtraHours = new();
    static bool _loaded;

    /// <summary>Where the player stands, in map metres (x, z), or null off the world level.</summary>
    public static Func<(float x, float z)?> PlayerAt = () => null;
    /// <summary>Moves the player to a travel point (the world level sets it). Returns false if the level refused.</summary>
    public static Func<Point, int, bool> TravelHandler;
    /// <summary>Why travel is refused right now by the level ("" = free): a fight, a raid, a labyrinth.</summary>
    public static Func<string> Blocked = () => "";
    /// <summary>The weather kind at a map spot in some hours (the weather thread's Climate; glue sets it). Null = no weather rules.</summary>
    public static Func<float, float, float, string> WeatherAt;
    public static event Action Changed;

    static readonly JsonDocumentOptions Opts = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    static float F(JsonElement e) => (float)e.GetDouble();
    static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true;
        Regions.Clear(); Places.Clear(); Districts.Clear(); Waystones.Clear(); Cartographers.Clear(); Where.Clear(); RefuseIn.Clear(); ExtraHours.Clear();
        if (!Godot.FileAccess.FileExists(Path)) { errs.Add("world map: data/world/map.json is missing"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Path), Opts);
            var r = doc.RootElement;
            Half = F(r.GetProperty("bounds").GetProperty("half")); Marked = F(r.GetProperty("bounds").GetProperty("marked"));
            var fog = r.GetProperty("fog");
            Cell = F(fog.GetProperty("cell")); RevealRadius = F(fog.GetProperty("revealRadius")); RumourRadius = F(fog.GetProperty("rumourRadius"));
            foreach (var x in r.GetProperty("regions").EnumerateArray())
            {
                var at = x.GetProperty("at");
                Regions.Add(new Region(S(x, "id"), S(x, "name"), F(at[0]), F(at[1]), F(x.GetProperty("radius")), S(x, "climate"),
                    x.TryGetProperty("offMap", out var om) && om.GetBoolean(), x.GetProperty("labyrinths").EnumerateArray().Select(l => l.GetString()).ToArray()));
            }
            foreach (var x in r.GetProperty("places").EnumerateArray())
            { var at = x.GetProperty("at"); Places.Add(new Place(S(x, "id"), S(x, "name"), S(x, "kind"), F(at[0]), F(at[1]), S(x, "region"))); }
            foreach (var x in r.GetProperty("districts").EnumerateArray())
            { var at = x.GetProperty("at"); Districts.Add(new Point(S(x, "id"), S(x, "name"), "station", F(at[0]), F(at[1]), "lucendra", S(x, "station"))); }
            foreach (var x in r.GetProperty("waystones").EnumerateArray())
            { var at = x.GetProperty("at"); Waystones.Add(new Point(S(x, "id"), S(x, "name"), "waystone", F(at[0]), F(at[1]), S(x, "region"), S(x, "flag"))); }
            foreach (var kv in r.GetProperty("where").EnumerateObject()) Where[kv.Name] = kv.Value.GetString() ?? "";
            var t = r.GetProperty("travel");
            HoursPerKm = t.GetProperty("hoursPerKm").GetInt32(); MinHours = t.GetProperty("minHours").GetInt32();
            foreach (var x in t.GetProperty("refuseIn").EnumerateArray()) RefuseIn.Add(x.GetString() ?? "");
            foreach (var kv in t.GetProperty("extraHours").EnumerateObject()) ExtraHours[kv.Name] = kv.Value.GetInt32();
            foreach (var x in r.GetProperty("cartographers").EnumerateArray())
                Cartographers.Add(new Cartographer(S(x, "id"), S(x, "district"), S(x, "place"), x.GetProperty("sells").EnumerateArray().Select(s => s.GetString()).ToArray(), x.GetProperty("marks").GetInt32()));
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException or KeyNotFoundException or IndexOutOfRangeException)
        { errs.Add("world map: " + ex.Message); }
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) Godot.GD.PushWarning("[world map] " + e); }

    public static Region RegionById(string id) { Ensure(); return Regions.FirstOrDefault(r => r.Id == id); }
    /// <summary>The region a map spot is in (the one whose circle it sits deepest in), or null in the wilds between.</summary>
    public static Region RegionAt(float x, float z)
    {
        Ensure();
        return Regions.Where(r => Dist(x, z, r.X, r.Z) <= r.Radius).OrderBy(r => Dist(x, z, r.X, r.Z) / r.Radius).FirstOrDefault();
    }
    static float Dist(float ax, float az, float bx, float bz) => MathF.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

    // ---------------------------------------------------------------- fog of war
    public static int Side { get { Ensure(); return (int)MathF.Ceiling(2f * Half / Cell); } }
    static byte[] _fog;
    static byte[] FogBits()
    {
        int n = (Side * Side + 7) / 8;
        if (_fog != null && _fog.Length == n) return _fog;
        _fog = new byte[n];
        var s = WorldState.Get(FogKey);
        if (s.Length > 0) try { var b = Convert.FromBase64String(s); Array.Copy(b, _fog, Math.Min(b.Length, n)); } catch (FormatException) { }
        return _fog;
    }
    /// <summary>Forget the cached fog (after a load or a reset). The world state stays the truth.</summary>
    public static void Reload() { _fog = null; }
    static int CellIndex(float x, float z, out bool inside)
    {
        int cx = (int)MathF.Floor((x + Half) / Cell), cz = (int)MathF.Floor((z + Half) / Cell), n = Side;
        inside = cx >= 0 && cz >= 0 && cx < n && cz < n;
        return inside ? cz * n + cx : -1;
    }
    public static bool Revealed(float x, float z)
    {
        int i = CellIndex(x, z, out bool inside);
        return inside && (FogBits()[i >> 3] & (1 << (i & 7))) != 0;
    }
    public static bool RevealedCell(int cx, int cz) { int i = cz * Side + cx; return (FogBits()[i >> 3] & (1 << (i & 7))) != 0; }
    /// <summary>Reveal every cell whose centre is within r of the spot. Returns how many were new.</summary>
    public static int Reveal(float x, float z, float r)
    {
        Ensure();
        var bits = FogBits(); int n = Side, fresh = 0;
        int c0x = (int)MathF.Floor((x - r + Half) / Cell), c1x = (int)MathF.Floor((x + r + Half) / Cell);
        int c0z = (int)MathF.Floor((z - r + Half) / Cell), c1z = (int)MathF.Floor((z + r + Half) / Cell);
        for (int cz = Math.Max(0, c0z); cz <= Math.Min(n - 1, c1z); cz++)
            for (int cx = Math.Max(0, c0x); cx <= Math.Min(n - 1, c1x); cx++)
            {
                float mx = (cx + 0.5f) * Cell - Half, mz = (cz + 0.5f) * Cell - Half;
                if (Dist(mx, mz, x, z) > r + Cell * 0.5f) continue;
                int i = cz * n + cx;
                if ((bits[i >> 3] & (1 << (i & 7))) != 0) continue;
                bits[i >> 3] |= (byte)(1 << (i & 7)); fresh++;
            }
        if (fresh > 0) WorldState.Set(FogKey, Convert.ToBase64String(bits));
        return fresh;
    }
    public static float RevealedShare { get { var b = FogBits(); int on = 0; foreach (var x in b) on += System.Numerics.BitOperations.PopCount(x); return on / (float)(Side * Side); } }

    // ---------------------------------------------------------------- discovery
    public enum Known { Unknown, Rumoured, Seen, Charted }
    public static Known StateOf(string region)
    {
        if (StoryFlags.Has(ChartedPrefix + region)) return Known.Charted;
        if (StoryFlags.Has(SeenPrefix + region) || region == "lucendra") return Known.Seen;
        if (StoryFlags.Has(HeardPrefix + region) || QuestRegions().Contains(region)) return Known.Rumoured;
        return Known.Unknown;
    }
    /// <summary>Regions a heard or active quest points to (rumours you carry).</summary>
    public static HashSet<string> QuestRegions()
    {
        var set = new HashSet<string>();
        if (!QuestLog.Loaded) return set;
        foreach (var q in QuestLog.All.Values)
        {
            var st = QuestLog.State(q.Id);
            if (st is not ("heard" or "active")) continue;
            var t = Resolve(QuestTracker.Pin());   // 12/04: the current step's place first
            if (t is { } tt && tt.region.Length > 0) set.Add(tt.region);
        }
        return set;
    }
    /// <summary>Someone told you of a region (a talk, a sign): it shows as a rumour.</summary>
    public static void Hear(string region) { if (RegionById(region) != null && !StoryFlags.Has(HeardPrefix + region)) { StoryFlags.Set(HeardPrefix + region); Changed?.Invoke(); } }
    public static bool PlaceKnown(Place p) => Revealed(p.X, p.Z) || StateOf(p.Region) == Known.Charted;

    /// <summary>The world level calls this as the player moves: reveal fog, mark the region seen, light a district station.</summary>
    public static void Visit(float x, float z)
    {
        Ensure();
        bool changed = Reveal(x, z, RevealRadius) > 0;
        var reg = RegionAt(x, z);
        if (reg != null && !StoryFlags.Has(SeenPrefix + reg.Id)) { StoryFlags.Set(SeenPrefix + reg.Id); changed = true; }
        foreach (var d in Districts)
            if (Dist(x, z, d.X, d.Z) <= DistrictReach && !StoryFlags.Has(d.Flag)) { StoryFlags.Set(d.Flag); changed = true; }
        if (changed) Changed?.Invoke();
    }

    /// <summary>Buy a cartographer's sheet for one region: the region is charted and its fog lifts.</summary>
    public static bool Chart(string cartographer, string region, out string why)
    {
        Ensure();
        var c = Cartographers.FirstOrDefault(x => x.Id == cartographer);
        var r = RegionById(region);
        why = c == null || r == null || !c.Sells.Contains(region) ? "They don't have that sheet." : StoryFlags.Has(ChartedPrefix + region) ? "You already have that sheet." : !Purse.CanPay(c.Marks) ? $"The sheet is {c.Marks} marks." : "";
        if (why.Length > 0) return false;
        Purse.Pay(c.Marks, "map." + region);
        StoryFlags.Set(ChartedPrefix + region);
        Reveal(r.X, r.Z, r.Radius);
        Changed?.Invoke();
        return true;
    }

    // ---------------------------------------------------------------- quest marker
    /// <summary>A quest's "where" word to a spot: a place, a district, a waystone or a region (with its region id).</summary>
    public static (float x, float z, float radius, string name, string region, bool place)? Resolve(string where)
    {
        Ensure();
        if (string.IsNullOrEmpty(where)) return null;
        string id = Where.TryGetValue(where, out var alias) ? alias : where;
        if (Places.FirstOrDefault(p => p.Id == id) is { } pl) return (pl.X, pl.Z, 0f, pl.Name, pl.Region, true);
        if (Districts.FirstOrDefault(p => p.Id == id) is { } d) return (d.X, d.Z, 0f, d.Name, "lucendra", true);
        if (Waystones.FirstOrDefault(p => p.Id == id) is { } w) return (w.X, w.Z, 0f, w.Name, w.Region, true);
        if (RegionById(id) is { } r) return (r.X, r.Z, r.Radius, r.Name, r.Id, false);
        return null;
    }

    /// <summary>The tracked quest's mark on the map, or null. Exact when the place is known; a rumour circle when only its
    /// region is; the whole region circle when the quest names a region.</summary>
    public static Marker QuestMarker()
    {
        string id = QuestTracker.Tracked;
        if (id.Length == 0 || !QuestLog.All.TryGetValue(id, out var q)) return null;
        var t = Resolve(q.Where);
        if (t is not { } s) return null;
        string label = q.Title;
        if (!s.place) return new Marker(s.x, s.z, s.radius, label, false, s.region);
        bool known = Revealed(s.x, s.z) || StateOf(s.region) == Known.Charted || s.region == "lucendra";
        return known ? new Marker(s.x, s.z, 0f, label, true, s.region) : new Marker(s.x, s.z, RumourRadius, label, false, s.region);
    }

    // ---------------------------------------------------------------- fast travel
    public static bool Lit(Point p) => StoryFlags.Has(p.Flag);
    /// <summary>Every travel point the map lists: the waystones, then the city stations.</summary>
    public static IEnumerable<Point> Points() { Ensure(); return Waystones.Concat(Districts); }
    public static Point PointById(string id) => Points().FirstOrDefault(p => p.Id == id);
    static bool InCity(float x, float z) => RegionById("lucendra") is { } c && Dist(x, z, c.X, c.Z) <= c.Radius;

    public static string Weather(Point p, float hoursAhead = 0f) => WeatherAt?.Invoke(p.X, p.Z, hoursAhead) ?? "";

    public static int Hours(Point to)
    {
        Ensure();
        var me = PlayerAt?.Invoke();
        float km = me is { } m ? Dist(m.x, m.z, to.X, to.Z) / 1000f : 1f;
        int h = Math.Max(MinHours, (int)MathF.Ceiling(km * HoursPerKm));
        string w = Weather(to, h);
        return h + (w.Length > 0 ? ExtraHours.GetValueOrDefault(w, 0) : 0);
    }

    /// <summary>Why you can't travel to that point now ("" = you can).</summary>
    public static string Refusal(Point to)
    {
        Ensure();
        if (to == null) return "There's no such place to travel to.";
        if (!Lit(to)) return to.Kind == "waystone" ? "That stone isn't lit yet." : "You haven't walked that district yet.";
        if (WorldState.GetInt("wanted") >= 2) return "Not with the watch after you.";
        string b = Blocked?.Invoke() ?? "";
        if (b.Length > 0) return b;
        var me = PlayerAt?.Invoke();
        if (me == null) return "You can only travel from the open world.";
        if (to.Kind == "station" && !InCity(me.Value.x, me.Value.z)) return "City stations only run inside the walls.";
        if (Dist(me.Value.x, me.Value.z, to.X, to.Z) < 60f) return "You're already there.";
        string w = Weather(to, Hours(to));
        if (w.Length > 0 && RefuseIn.Contains(w)) return $"{to.Name} is lost in a {w.ToLowerInvariant()}. Wait it out.";
        return "";
    }

    /// <summary>Travel from the map. Advances the clock through the handler (the level moves the player).</summary>
    public static bool Travel(string pointId, out string why)
    {
        var to = PointById(pointId);
        why = Refusal(to);
        if (why.Length > 0) return false;
        int h = Hours(to);
        if (TravelHandler == null || !TravelHandler(to, h)) { why = "The road won't take you there now."; return false; }
        Remiris.Playtest.PlaytestLog.Ev("map.travel", ("to", to.Id), ("hours", h));
        Visit(to.X, to.Z);
        return true;
    }

    /// <summary>The lit point nearest the tracked quest's mark, for the map's "go near the quest" line.</summary>
    public static Point NearestToQuest()
    {
        var m = QuestMarker();
        if (m == null) return null;
        return Points().Where(p => Lit(p) && Refusal(p).Length == 0).OrderBy(p => Dist(p.X, p.Z, m.X, m.Z)).FirstOrDefault();
    }

    /// <summary>Dev and shots (--map-demo): a walk out to the Reach and the lake, three stones lit, a Reach quest tracked.</summary>
    public static void Demo()
    {
        Ensure();
        foreach (var (x, z) in new[] { (0f, 0f), (600f, -500f), (1200f, -1000f), (1800f, -1500f), (2100f, -1900f), (300f, -900f), (100f, -1400f), (-800f, -100f) }) Visit(x, z);
        foreach (var w in Waystones.Where(w => w.Region is "endless_reach" or "twin_mirrors" or "east_farms")) StoryFlags.Set(w.Flag);
        StoryFlags.Set(HeardPrefix + "ice_range");
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        var q = QuestLog.All.Values.FirstOrDefault(x => x.Kind != "main" && Resolve(x.Where) is { place: true, region: "azure_expanse" })
                ?? QuestLog.All.Values.FirstOrDefault(x => x.Kind != "main" && Resolve(x.Where) != null);
        if (q != null) { WorldState.Set(QuestLog.Key(q.Id), "active"); QuestTracker.Track(q.Id); }
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- validate
    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        var ids = Regions.Select(r => r.Id).Concat(Places.Select(p => p.Id)).Concat(Districts.Select(d => d.Id)).Concat(Waystones.Select(w => w.Id)).ToList();
        foreach (var d in ids.GroupBy(x => x).Where(g => g.Count() > 1)) errs.Add($"world map: id {d.Key} is used twice");
        foreach (var p in Places) if (RegionById(p.Region) == null) errs.Add($"world map: place {p.Id} names unknown region {p.Region}");
        foreach (var (id, x, z) in Places.Select(p => (p.Id, p.X, p.Z)).Concat(Waystones.Select(w => (w.Id, w.X, w.Z))))
            if (MathF.Abs(x) > Half || MathF.Abs(z) > Half) errs.Add($"world map: {id} is off the map");
        foreach (var w in Waystones) if (!w.Flag.StartsWith("travel.")) errs.Add($"world map: waystone {w.Id} flag {w.Flag} is not a travel. flag");
        foreach (var c in Cartographers) foreach (var s in c.Sells) if (RegionById(s) == null) errs.Add($"world map: {c.Id} sells unknown region {s}");
        foreach (var (k, v) in Where) if (Resolve(v) == null) errs.Add($"world map: where alias {k} -> {v} goes nowhere");
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        foreach (var q in QuestLog.All.Values) if (q.Where.Length > 0 && Resolve(q.Where) == null) errs.Add($"world map: quest {q.Id} where \"{q.Where}\" is not on the map");
        if (errs.Count > 0) return errs;

        // round trip on scratch state
        var snap = StoryFlags.All.ToList();
        var pa = PlayerAt; var th = TravelHandler; var bl = Blocked; var wa = WeatherAt;
        try
        {
            Reload(); WorldState.Set(FogKey, "");
            var ws = Waystones[0];
            if (Revealed(ws.X, ws.Z)) errs.Add("world map: a fresh map already shows the first waystone");
            (float x, float z) me = (ws.X + 400f, ws.Z);
            PlayerAt = () => me;
            Visit(me.x, me.z);
            if (!Revealed(me.x, me.z) || Revealed(-Half + 1f, -Half + 1f)) errs.Add("world map: walking did not reveal the cells around you (or revealed too far)");
            var reg = RegionAt(me.x, me.z);
            if (reg != null && StateOf(reg.Id) < Known.Seen) errs.Add($"world map: walking in {reg.Id} did not mark it seen");
            Reload();
            if (!Revealed(me.x, me.z)) errs.Add("world map: the fog did not survive a reload from the world state");

            if (Refusal(ws).Length == 0) errs.Add("world map: travel to an unlit stone was allowed");
            StoryFlags.Set(ws.Flag);
            int moved = 0; TravelHandler = (p, h) => { moved = h; me = (p.X, p.Z); return true; };
            Blocked = () => "";
            WeatherAt = (x, z, h) => "Blizzard";
            if (!Refusal(ws).Contains("blizzard")) errs.Add("world map: travel into a blizzard was allowed");
            WeatherAt = (x, z, h) => "Storm";
            int hours = Hours(ws);
            if (!Travel(ws.Id, out var why) || moved != hours || hours != Math.Max(MinHours, 1) + ExtraHours.GetValueOrDefault("Storm")) errs.Add($"world map: a storm trip to a lit stone failed or cost {moved} h ({why})");
            Blocked = () => "Not in a fight.";
            WeatherAt = null;
            me = (ws.X + 2000f, ws.Z);
            if (Travel(ws.Id, out _)) errs.Add("world map: travel worked in a fight");
            Blocked = () => "";
            var st = Districts[0];
            if (!Refusal(st).Contains("walked")) errs.Add("world map: an unwalked city station was offered");
            me = (st.X, st.Z); Visit(st.X, st.Z);
            if (!Lit(st)) errs.Add("world map: walking a district did not light its station");

            var q = QuestLog.All.Values.FirstOrDefault(x => x.Kind != "main" && Resolve(x.Where) is { place: true } r && r.region != "lucendra" && !Revealed(r.x, r.z));
            if (q != null)
            {
                WorldState.Set(QuestLog.Key(q.Id), "active");
                QuestTracker.Track(q.Id);
                var m = QuestMarker();
                if (m == null || m.Exact) errs.Add($"world map: {q.Id}'s unknown place should show as a rumour circle");
                if (!QuestRegions().Contains(m?.Target ?? "")) errs.Add($"world map: {q.Id}'s region is not rumoured");
                Reveal(m?.X ?? 0f, m?.Z ?? 0f, 10f);
                if (QuestMarker() is not { Exact: true }) errs.Add($"world map: {q.Id}'s pin did not sharpen once its place was seen");
            }
            var c = Cartographers[0];
            Purse.Earn(c.Marks, "map selftest");
            if (!Chart(c.Id, c.Sells[0], out var cw) || StateOf(c.Sells[0]) != Known.Charted || Chart(c.Id, c.Sells[0], out _)) errs.Add("world map: a cartographer's sheet did not chart its region once " + cw);
        }
        finally
        {
            StoryFlags.Load(snap); Reload();
            PlayerAt = pa; TravelHandler = th; Blocked = bl; WeatherAt = wa;
        }
        return errs;
    }
}
