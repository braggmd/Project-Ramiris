using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Remiris.City;

/// <summary>v9.0 M4 city life (OPTION): the systems thread's world data (data/world/*.json, DRAFT schema 1) read into
/// plain objects. Districts (people, jobs, schedules, night foes), the crowd rules (alarm levels, reactions, weather),
/// the calendar (weekdays, festivals) and the 45 street events with their deal rules. Loaded once and cached; Reload()
/// reads again (tests, data edits). Every problem goes into Errors in plain words; a bad file never stops the game.</summary>
public static class CityData
{
    public const string Root = "res://data/world";

    public sealed class Encounter
    {
        public string Id = "";
        public float Weight = 1f;
        public List<(string def, int count)> Units = new();
        public List<string> DayParts = new();
        public int ActMin, ActMax = 99;
    }

    public sealed class District
    {
        public string Id = "", Law = "";
        public List<string> Zones = new();
        public int DarkOrder, NamedMin, NamedMax, RegularsMin, RegularsMax, GuardsPerPost;
        public List<string> Jobs = new();
        /// <summary>Passer-by density by day part (dawn/day/dusk/night), 1 = a full street.</summary>
        public Dictionary<string, float> PassersBy = new();
        /// <summary>job -> day part -> place tag ("home" = out of sight).</summary>
        public Dictionary<string, Dictionary<string, string>> Schedules = new();
        public List<Encounter> Encounters = new();
        public string Band = "";
        public float Passers(string part) => PassersBy.TryGetValue(part, out var v) ? v : 0.5f;
        public string PlaceOf(string job, string part) =>
            Schedules.TryGetValue(job, out var s) && s.TryGetValue(part, out var tag) ? tag : "home";
    }

    public sealed class Crowd
    {
        public List<string> Levels = new() { "calm", "uneasy", "afraid", "panic" };
        public float CoolStepSeconds = 30f;
        /// <summary>trigger -> alarm level index it raises the street to.</summary>
        public Dictionary<string, int> TriggerLevel = new();
        /// <summary>kind (ordinary, guard, tough) -> level name -> reaction id.</summary>
        public Dictionary<string, Dictionary<string, string>> React = new();
        public Dictionary<string, string> Archetypes = new();
        /// <summary>weather -> passer-by density multiplier.</summary>
        public Dictionary<string, float> WeatherDensity = new();
        public float FestivalDensity = 2f;
        public float StreetFightRing = 6f, StreetFightReturn = 20f;
        public List<(string id, string part, string who, bool citywide)> Moments = new();
        public int LevelOf(string name) => Mathf.Max(0, Levels.IndexOf(name));
    }

    public sealed class Weekday
    {
        public string Id = "", What = "";
        public float HeatMult = 1f, GuardsMult = 1f;
        public bool DockCrowds;
        public Dictionary<string, float> PriceMult = new();
        public List<string> WorkOrders = new();
    }

    public sealed class Festival
    {
        public string Id = "";
        public List<int> Acts = new();
        /// <summary>District ids, or "all_cells", "shelters"...</summary>
        public List<string> Where = new();
        public int Days = 1;
        public string Every = "";
        public bool WhileDarkDistricts, Dimmed;
        public float PriceMult = 1f;
        public List<string> EventsLean = new();
        public bool In(string district) => Where.Contains("all_cells") || Where.Contains(district);
    }

    public sealed class Calendar
    {
        public List<Weekday> Week = new();
        public List<string> DayParts = new();
        public List<Festival> Festivals = new();
        public float FestivalCrowdMult = 2f, FestivalRecognitionMinus = 0.2f;
        public bool FestivalEventsFirst = true;
    }

    public sealed class StreetEvent
    {
        public string Id = "", Conversation = "", Place = "", DayPart = "", Tag = "", WeekdayLean = "", LeadsTo = "", Needs = "";
        public List<string> Weather = new();
        public int ActMin, ActMax = 99;
        public List<string> Ages = new();
        public bool Repeatable, Urgent;
        /// <summary>The conversation's id in data/dialogue (the file name without .json).</summary>
        public string Talk => System.IO.Path.GetFileNameWithoutExtension(Conversation);
    }

    public sealed class DealRules
    {
        public bool OneDeckPerPlace = true;
        public float GapMinMinutes = 8f, GapMaxMinutes = 12f;
        public List<string> NotDuring = new();
        public int CooldownDays = 3;
        public float LeanMult = 2f;
    }

    public static readonly Dictionary<string, District> Districts = new();
    public static Crowd CrowdRules { get; private set; } = new();
    public static Calendar Cal { get; private set; } = new();
    public static readonly List<StreetEvent> Events = new();
    public static DealRules Rules { get; private set; } = new();
    public static readonly List<string> Errors = new();
    public static bool Loaded { get; private set; }

    public static void Ensure() { if (!Loaded) Reload(); }

    /// <summary>Problems from the last load. Loads once if nothing has been read yet, and does not rebuild a live city.</summary>
    public static List<string> Validate()
    {
        Ensure();
        return new List<string>(Errors);
    }

    public static void Reload(string root = Root)
    {
        Districts.Clear(); Events.Clear(); Errors.Clear();
        CrowdRules = new(); Cal = new(); Rules = new();
        var dir = DirAccess.Open(root + "/districts");
        if (dir == null) Errors.Add($"no folder {root}/districts");
        else
            foreach (var f in dir.GetFiles().Select(x => x.EndsWith(".remap") ? x[..^6] : x).Where(x => x.EndsWith(".json")).OrderBy(x => x))
                With($"{root}/districts/{f}", r => { var d = ReadDistrict(r); if (d.Id + ".json" != f) Errors.Add($"districts/{f}: id says \"{d.Id}\""); Districts[d.Id] = d; });
        With(root + "/crowd.json", r => CrowdRules = ReadCrowd(r));
        With(root + "/calendar.json", r => Cal = ReadCalendar(r));
        With(root + "/street_events.json", ReadEvents);
        Loaded = true;
    }

    static void With(string path, System.Action<JsonElement> read)
    {
        if (!FileAccess.FileExists(path)) { Errors.Add($"missing {path}"); return; }
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        try
        {
            using var doc = JsonDocument.Parse(f.GetAsText(), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            read(doc.RootElement);
        }
        catch (System.Exception e) { Errors.Add($"{path}: {e.Message}"); }
    }

    // ---- small readers
    static bool Has(JsonElement e, string k, out JsonElement v) { v = default; return e.ValueKind == JsonValueKind.Object && e.TryGetProperty(k, out v); }
    static string S(JsonElement e, string k, string or = "") => Has(e, k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : or;
    static float F(JsonElement e, string k, float or) => Has(e, k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : or;
    static int I(JsonElement e, string k, int or) => Has(e, k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : or;
    static bool B(JsonElement e, string k) => Has(e, k, out var v) && v.ValueKind == JsonValueKind.True;
    static List<string> Strs(JsonElement e, string k)
    {
        if (!Has(e, k, out var v)) return new();
        if (v.ValueKind == JsonValueKind.String) return new() { v.GetString() };
        return v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()).ToList() : new();
    }
    static List<int> Ints(JsonElement e, string k) =>
        Has(e, k, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Number).Select(x => x.GetInt32()).ToList() : new();
    static (int a, int b) Range(JsonElement e, string k, int a, int b) { var l = Ints(e, k); return l.Count >= 2 ? (l[0], l[1]) : l.Count == 1 ? (l[0], l[0]) : (a, b); }

    static District ReadDistrict(JsonElement r)
    {
        var d = new District { Id = S(r, "id"), Law = S(r, "law"), Zones = Strs(r, "zones"), DarkOrder = I(r, "act4DarkOrder", 0) };
        if (Has(r, "people", out var p))
        {
            (d.NamedMin, d.NamedMax) = Range(p, "named", 0, 0);
            (d.RegularsMin, d.RegularsMax) = Range(p, "regulars", 0, 0);
            d.Jobs = Strs(p, "jobs");
            if (Has(p, "passersBy", out var pb) && pb.ValueKind == JsonValueKind.Object)
                foreach (var kv in pb.EnumerateObject()) if (kv.Value.ValueKind == JsonValueKind.Number) d.PassersBy[kv.Name] = kv.Value.GetSingle();
        }
        if (Has(r, "schedules", out var sc) && sc.ValueKind == JsonValueKind.Object)
            foreach (var job in sc.EnumerateObject())
            {
                var parts = new Dictionary<string, string>();
                if (job.Value.ValueKind == JsonValueKind.Object)
                    foreach (var kv in job.Value.EnumerateObject()) if (kv.Value.ValueKind == JsonValueKind.String) parts[kv.Name] = kv.Value.GetString();
                d.Schedules[job.Name] = parts;
            }
        foreach (var j in d.Jobs) if (!d.Schedules.ContainsKey(j)) Errors.Add($"districts/{d.Id}: job \"{j}\" has no schedule");
        if (Has(r, "foes", out var foes))
        {
            d.Band = S(foes, "band");
            if (Has(foes, "encounters", out var encs) && encs.ValueKind == JsonValueKind.Array)
                foreach (var en in encs.EnumerateArray())
                {
                    var x = new Encounter { Id = S(en, "id"), Weight = F(en, "weight", 1f), DayParts = Strs(en, "dayParts") };
                    (x.ActMin, x.ActMax) = Range(en, "acts", 0, 99);
                    if (Has(en, "units", out var us) && us.ValueKind == JsonValueKind.Array)
                        foreach (var u in us.EnumerateArray()) x.Units.Add((S(u, "def"), I(u, "count", 1)));
                    d.Encounters.Add(x);
                }
        }
        if (Has(r, "guards", out var g)) d.GuardsPerPost = I(g, "perPost", 0);
        return d;
    }

    static Crowd ReadCrowd(JsonElement r)
    {
        var c = new Crowd();
        if (Has(r, "alarm", out var a))
        {
            var lv = Strs(a, "levels"); if (lv.Count > 0) c.Levels = lv;
            c.CoolStepSeconds = F(a, "coolStepSeconds", 30f);
            if (Has(a, "triggers", out var t) && t.ValueKind == JsonValueKind.Object)
                foreach (var level in t.EnumerateObject())
                    foreach (var trig in Strs(t, level.Name)) c.TriggerLevel[trig] = c.LevelOf(level.Name);
            if (Has(a, "react", out var re) && re.ValueKind == JsonValueKind.Object)
                foreach (var kind in re.EnumerateObject())
                {
                    var m = new Dictionary<string, string>();
                    foreach (var kv in kind.Value.EnumerateObject()) if (kv.Value.ValueKind == JsonValueKind.String) m[kv.Name] = kv.Value.GetString();
                    c.React[kind.Name] = m;
                }
            if (Has(a, "archetypes", out var ar) && ar.ValueKind == JsonValueKind.Object)
                foreach (var kv in ar.EnumerateObject()) if (kv.Value.ValueKind == JsonValueKind.String) c.Archetypes[kv.Name] = kv.Value.GetString();
        }
        if (Has(r, "weather", out var w) && w.ValueKind == JsonValueKind.Object)
            foreach (var kv in w.EnumerateObject()) c.WeatherDensity[kv.Name] = F(kv.Value, "density", 1f);
        if (Has(r, "festival", out var fe)) c.FestivalDensity = F(fe, "density", 2f);
        if (Has(r, "streetFight", out var sf)) { c.StreetFightRing = F(sf, "ringRadius", 6f); c.StreetFightReturn = F(sf, "returnAfterSeconds", 20f); }
        if (Has(r, "cityMoments", out var cm) && cm.ValueKind == JsonValueKind.Array)
            foreach (var m in cm.EnumerateArray()) c.Moments.Add((S(m, "id"), S(m, "dayPart"), S(m, "who"), B(m, "citywide")));
        return c;
    }

    static Calendar ReadCalendar(JsonElement r)
    {
        var c = new Calendar { DayParts = Strs(r, "dayParts") };
        if (Has(r, "week", out var wk) && wk.ValueKind == JsonValueKind.Array)
            foreach (var d in wk.EnumerateArray())
            {
                var w = new Weekday { Id = S(d, "id"), What = S(d, "what") };
                if (Has(d, "effects", out var e))
                {
                    w.HeatMult = F(e, "heatMult", 1f); w.GuardsMult = F(e, "guardsMult", 1f); w.DockCrowds = B(e, "dockCrowds");
                    w.WorkOrders = Strs(e, "workOrders");
                    if (Has(e, "priceMult", out var pm) && pm.ValueKind == JsonValueKind.Object)
                        foreach (var kv in pm.EnumerateObject()) if (kv.Value.ValueKind == JsonValueKind.Number) w.PriceMult[kv.Name] = kv.Value.GetSingle();
                }
                c.Week.Add(w);
            }
        if (c.Week.Count != 7) Errors.Add($"calendar: the week has {c.Week.Count} days, expected 7");
        if (Has(r, "festivals", out var fs) && fs.ValueKind == JsonValueKind.Array)
            foreach (var f in fs.EnumerateArray())
            {
                var x = new Festival { Id = S(f, "id"), Acts = Ints(f, "acts"), Where = Strs(f, "where"), Days = I(f, "days", 1), Every = S(f, "every"), WhileDarkDistricts = B(f, "whileDarkDistricts") };
                if (Has(f, "effects", out var e))
                {
                    x.Dimmed = B(e, "dimmed"); x.EventsLean = Strs(e, "eventsLean");
                    x.PriceMult = e.ValueKind == JsonValueKind.Object && e.TryGetProperty("priceMult", out var pm) && pm.ValueKind == JsonValueKind.Number ? pm.GetSingle() : 1f;
                }
                c.Festivals.Add(x);
            }
        if (Has(r, "festivalCommon", out var fc))
        {
            c.FestivalCrowdMult = F(fc, "crowdMult", 2f); c.FestivalRecognitionMinus = F(fc, "recognitionMinus", 0.2f);
            c.FestivalEventsFirst = !Has(fc, "festivalEventsFirst", out var ff) || ff.ValueKind != JsonValueKind.False;
        }
        return c;
    }

    static void ReadEvents(JsonElement r)
    {
        if (Has(r, "deal", out var d))
        {
            var gap = Ints(d, "gapRealMinutes");
            Rules = new DealRules
            {
                OneDeckPerPlace = !Has(d, "oneDeckPerPlace", out var od) || od.ValueKind != JsonValueKind.False,
                GapMinMinutes = gap.Count > 0 ? gap[0] : 8,
                GapMaxMinutes = gap.Count > 1 ? gap[1] : (gap.Count > 0 ? gap[0] : 12),
                NotDuring = Strs(d, "notDuring"),
                CooldownDays = I(d, "cooldownDays", 3),
                LeanMult = F(d, "leanMult", 2f),
            };
        }
        var seen = new HashSet<string>();
        if (Has(r, "events", out var evs) && evs.ValueKind == JsonValueKind.Array)
            foreach (var e in evs.EnumerateArray())
            {
                var x = new StreetEvent
                {
                    Id = S(e, "id"),
                    Conversation = S(e, "conversation"),
                    Place = S(e, "place"),
                    DayPart = S(e, "dayPart"),
                    Tag = S(e, "tag"),
                    WeekdayLean = S(e, "weekdayLean"),
                    LeadsTo = S(e, "leadsTo"),
                    Weather = Strs(e, "weather"),
                    Needs = S(e, "needs"),
                    Ages = Strs(e, "ages"),
                    Repeatable = B(e, "repeatable"),
                    Urgent = B(e, "urgent"),
                };
                (x.ActMin, x.ActMax) = Range(e, "acts", 0, 99);
                if (!seen.Add(x.Id)) Errors.Add($"street_events: \"{x.Id}\" twice");
                Events.Add(x);
            }
    }
}
