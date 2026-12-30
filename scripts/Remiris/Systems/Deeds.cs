using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] 12/30. What each district of the city remembers of the player (people simulation, on top of the
/// news in Levels/RegionKitTalk, which only knows deeds everybody saw). Data: data/world/deeds.json from tools/gen_deeds.py.
///
/// A deed is Known (people know it was the player), Secret (they know it happened) or Wakes (its victim saw the player and
/// tells at the next dawn, when the Restoration gives them back). Known deeds move the district's opinion. Secret bad ones
/// put it on edge instead, and wait: when the player is caught at something bad in that district, every unsolved one of the
/// last <see cref="Constants.DeedPinDays"/> days is put down to them too.
///
/// Opinion = a part that fades one point each dawn + a part that stands as long as the houses do (<see cref="Built"/>).
/// What reads it: street lines and overheard pairs, tier 2 greetings, shop prices, witnesses (a trusted player's small
/// crimes go unreported), the watch (one more guard on edge), people coming home to a rebuilt block, City standing.
/// The three meters: City standing takes <see cref="CityLean"/>; companions who were there judge crimes and homes (Bonds)
/// whether or not the city ever learns; thefts, killings and homes are virtue acts (Heart).
///
/// State: ws.deeds.log ("day|kind|district|count|state;..."), ws.deeds.op.&lt;district&gt;, ws.deeds.edge.&lt;district&gt;, flags
/// deeds.homed.&lt;block&gt;.&lt;person&gt; and deeds.told.&lt;name&gt;.&lt;what&gt;.</summary>
public static class Deeds
{
    public const string DataPath = "res://data/world/deeds.json", LogKey = "deeds.log", OpKey = "deeds.op.", EdgeKey = "deeds.edge.";
    public enum Know { Secret, Known, Wakes }
    public sealed record Entry(int Day, string Kind, string District, int Count, Know State);
    public sealed class Kind
    {
        public string Id = "", HeartPower = "";
        public bool Bad, City, Crime, Killing;
        public int Opinion, Nerves;
        public float HeartWeight;
        public string[] Known = E0, Secret = E0, GuardKnown = E0, GuardSecret = E0, Old = E0;
        public (string A, string B)[] Pairs = Array.Empty<(string, string)>();
    }
    static readonly string[] E0 = Array.Empty<string>();
    public static readonly Dictionary<string, Kind> Kinds = new();
    public static readonly Dictionary<string, string> Crimes = new();
    static readonly Dictionary<string, (string[] any, string[] guard)> Bands = new();
    public static readonly Dictionary<string, Dictionary<string, string>> People = new();
    static readonly Dictionary<string, string> Says = new();
    static readonly Dictionary<string, int> _told = new();
    static bool _loaded, _installed;

    /// <summary>A short line for the player's own screen: a district changed its mind, a deed was worked out.</summary>
    public static event Action<string> Notice;

    // ------------------------------------------------------------------ data
    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[deeds] " + e); }
    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; Kinds.Clear(); Crimes.Clear(); Bands.Clear(); People.Clear(); Says.Clear();
        if (!FileAccess.FileExists(DataPath)) { errs.Add("deeds: " + DataPath + " not found"); return errs; }
        static string[] A(JsonElement e, string k) => e.TryGetProperty(k, out var v) ? v.EnumerateArray().Select(x => x.GetString() ?? "").ToArray() : E0;
        static bool B(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath));
            var r = doc.RootElement;
            foreach (var kv in r.GetProperty("kinds").EnumerateObject())
            {
                var e = kv.Value;
                var k = new Kind
                {
                    Id = kv.Name, Bad = B(e, "bad"), City = B(e, "city"), Crime = B(e, "crime"), Killing = B(e, "killing"),
                    Opinion = e.GetProperty("opinion").GetInt32(), Nerves = e.GetProperty("nerves").GetInt32(),
                    Known = A(e, "known"), Secret = A(e, "secret"), GuardKnown = A(e, "guardKnown"), GuardSecret = A(e, "guardSecret"), Old = A(e, "old"),
                    Pairs = e.GetProperty("pair").EnumerateArray().Select(p => (p[0].GetString() ?? "", p[1].GetString() ?? "")).ToArray(),
                };
                if (e.TryGetProperty("heart", out var h)) { k.HeartPower = h[0].GetString() ?? ""; k.HeartWeight = h[1].GetSingle(); }
                Kinds[kv.Name] = k;
            }
            foreach (var kv in r.GetProperty("crimes").EnumerateObject()) Crimes[kv.Name] = kv.Value.GetString() ?? "";
            foreach (var kv in r.GetProperty("bands").EnumerateObject()) Bands[kv.Name] = (A(kv.Value, "any"), A(kv.Value, "guard"));
            foreach (var kv in r.GetProperty("people").EnumerateObject()) People[kv.Name] = kv.Value.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString() ?? "");
            foreach (var kv in r.GetProperty("says").EnumerateObject()) Says[kv.Name] = kv.Value.GetString() ?? "";
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { errs.Add("deeds: " + ex.Message); }
        return errs;
    }

    static string Say(string key, string place = "", string who = "", string block = "")
    {
        Ensure();
        return Says.GetValueOrDefault(key, "").Replace("{place}", NameOf(place)).Replace("{who}", who).Replace("{block}", block);
    }
    static string NameOf(string district)
    {
        if (string.IsNullOrEmpty(district)) return "";
        if (WorldMap.Places.Count == 0) WorldMap.RegionById("");   // the map loads on first use
        string n = WorldMap.Districts.FirstOrDefault(d => d.Id == district)?.Name ?? district;
        return n.EndsWith("Ring") || n.EndsWith("Spine") ? "The " + n : n;
    }
    static bool IsDistrict(string id) { NameOf("_"); return WorldMap.Districts.Any(d => d.Id == id); }

    // ------------------------------------------------------------------ the log
    public static List<Entry> Log()
    {
        var list = new List<Entry>();
        foreach (var row in WorldState.Get(LogKey).Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = row.Split('|');
            if (p.Length == 5 && int.TryParse(p[0], out int d) && int.TryParse(p[3], out int n) && int.TryParse(p[4], out int s)) list.Add(new Entry(d, p[1], p[2], n, (Know)s));
        }
        return list;
    }
    static void Keep(List<Entry> list)
    {
        while (list.Count > Constants.DeedLogKept) list.RemoveAt(0);
        WorldState.Set(LogKey, string.Join(";", list.Select(e => $"{e.Day}|{e.Kind}|{e.District}|{e.Count}|{(int)e.State}")));
    }

    /// <summary>The player did something in a district. The same thing again on the same day is one deed that counts higher
    /// (its opinion moves twice at most a day). Anywhere that is no city district is ignored.</summary>
    public static void Note(string kind, string district, Know how)
    {
        Ensure();
        if (!Kinds.TryGetValue(kind, out var k) || !IsDistrict(district)) return;
        var list = Log();
        int day = CityClock.Day, at = list.FindIndex(e => e.Day == day && e.Kind == kind && e.District == district && e.State == how);
        int n = at < 0 ? 1 : list[at].Count + 1;
        if (at < 0) list.Add(new Entry(day, kind, district, 1, how)); else list[at] = list[at] with { Count = n };
        Keep(list);
        Remiris.Playtest.PlaytestLog.Ev("deed", ("kind", kind), ("district", district), ("how", how.ToString()), ("count", n));
        // Bonds and Heart: the party was there and the player's own heart was too, whatever the city knows
        if (n == 1)
        {
            if (k.Crime) CompanionRules.CrimeWitnessed(Math.Clamp(WorldState.GetInt("act", 1), 1, 5), k.Killing);
            if (k.HeartPower.Length > 0) Virtues.Act(k.HeartPower, k.HeartWeight, "deed " + kind);
        }
        if (how == Know.Known) { if (n <= 2) Move(district, k.Opinion); if (k.Bad) Pin(district); }
        else if (k.Bad && n <= 2) Unsettle(district, k.Nerves);
    }

    /// <summary>Caught at one: the unsolved bad ones of the last days here are put down to the player too.</summary>
    static void Pin(string district)
    {
        var list = Log();
        int day = CityClock.Day, points = 0; bool any = false;
        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            if (e.District != district || e.State != Know.Secret || day - e.Day > Constants.DeedPinDays || !Kinds.TryGetValue(e.Kind, out var k) || !k.Bad) continue;
            list[i] = e with { State = Know.Known };
            points += k.Opinion; any = true;
        }
        if (!any) return;
        Keep(list);
        WorldState.Set(EdgeKey + district, 0);   // the street has its answer
        Notice?.Invoke(Say("pinned", district));
        Move(district, points);
    }

    // ------------------------------------------------------------------ how a district feels
    static int Fading(string district)
    {
        if (!_opKeys.TryGetValue(district, out var key)) _opKeys[district] = key = OpKey + district;
        return WorldState.GetInt(key);
    }
    static readonly Dictionary<string, string> _opKeys = new();
    /// <summary>The part that stands: people housed, blocks filled, plots cleaned, the city's works finished there.</summary>
    public static int Built(string district)
    {
        // asked for every townsperson in every life step: worked out once per change of the story's state
        if (_builtAt != StoryFlags.Version) { _built.Clear(); _builtAt = StoryFlags.Version; }
        if (!_built.TryGetValue(district ?? "", out int v)) { v = BuiltNow(district); if (_builtAt == StoryFlags.Version) _built[district ?? ""] = v; }
        return v;
    }
    static readonly Dictionary<string, int> _built = new();
    static int _builtAt = -1;
    static int BuiltNow(string district)
    {
        CityWorks.BlockOf("");   // reads the blocks once
        int v = 0;
        foreach (var b in CityWorks.Blocks.Where(b => b.District == district))
        {
            v += CityWorks.HomesFilled(b.Id) * Constants.DeedHome + CityWorks.PlotsClear(b.Id) / 2;
            if (CityWorks.BlockFull(b.Id)) v += Constants.DeedBlockFull;
        }
        foreach (var w in CityWorks.Works.Where(w => w.District == district)) v += CityWorks.StageOf(w.Id) * Constants.DeedWork;
        return v;
    }
    public static int Opinion(string district) => string.IsNullOrEmpty(district) ? 0 : Math.Clamp(Fading(district) + Built(district), -Constants.DeedCap, Constants.DeedCap);
    public static int Nerves(string district) => WorldState.GetInt(EdgeKey + district);
    public static bool OnEdge(string district) => !string.IsNullOrEmpty(district) && Nerves(district) >= Constants.DeedOnEdge;
    /// <summary>"trusted", "warm", "neutral", "wary" or "shut".</summary>
    public static string Band(string district) => BandAt(Opinion(district));
    static string BandAt(int v) => v >= Constants.DeedTrusted ? "trusted" : v >= Constants.DeedWarm ? "warm" : v <= -Constants.DeedTrusted ? "shut" : v <= -Constants.DeedWarm ? "wary" : "neutral";

    static void Move(string district, int by)
    {
        if (by == 0) return;
        string was = Band(district);
        WorldState.Set(OpKey + district, Math.Clamp(Fading(district) + by, -Constants.DeedCap, Constants.DeedCap));
        if (Band(district) is var now && now != was) Notice?.Invoke(Say(now, district));
    }
    static void Unsettle(string district, int by)
    {
        bool was = OnEdge(district);
        WorldState.Set(EdgeKey + district, Math.Clamp(Nerves(district) + by, 0, Constants.DeedNervesCap));
        if (!was && OnEdge(district)) Notice?.Invoke(Say("edge", district));
    }

    /// <summary>The law has had its due (a fine, a night in the cells): half of what the district holds against the player goes.</summary>
    public static void Amends(string district)
    {
        if (IsDistrict(district) && Fading(district) is < 0 and var v) WorldState.Set(OpKey + district, v / 2);
    }

    /// <summary>What the districts add to City standing.</summary>
    public static int CityLean()
    {
        NameOf("_");
        return Math.Clamp(WorldMap.Districts.Sum(d => Opinion(d.Id)) / 2, -Constants.DeedCityLean, Constants.DeedCityLean);
    }

    // ------------------------------------------------------------------ the dawn
    /// <summary>One dawn: victims who saw the player tell, feelings and nerves fade a point, old deeds drop out, and
    /// someone may walk home to a rebuilt block.</summary>
    public static void Dawn(int day)
    {
        Ensure();
        var list = Log();
        var told = new List<Entry>();
        for (int i = 0; i < list.Count; i++) if (list[i].State == Know.Wakes) { list[i] = list[i] with { State = Know.Known }; told.Add(list[i]); }
        list.RemoveAll(e => day - e.Day > Constants.DeedMemoryDays);
        foreach (var d in WorldMap.Districts)
        {
            if (Fading(d.Id) is var v && v != 0) WorldState.Set(OpKey + d.Id, v - Math.Sign(v));
            if (Nerves(d.Id) is > 0 and var n) WorldState.Set(EdgeKey + d.Id, n - 1);
        }
        Keep(list);
        foreach (var e in told) if (Kinds.TryGetValue(e.Kind, out var k)) { Move(e.District, k.Opinion * Math.Min(2, e.Count)); if (k.Bad) Pin(e.District); }
        foreach (var b in CityWorks.Blocks) ComeHome(b, day);
    }

    /// <summary>Word gets round: once a few homes on a block are lived in and its district thinks well of the player, one of its
    /// lost people hears of it and walks back unasked, one every <see cref="Constants.DeedReturnDays"/> days.</summary>
    static void ComeHome(CityWorks.CityBlock b, int day)
    {
        if (CityWorks.HomesFilled(b.Id) < Constants.DeedReturnHomes || Opinion(b.District) < Constants.DeedReturnOpinion) return;
        string key = "deeds.returned." + b.Id;
        if (day - WorldState.GetInt(key, -99) < Constants.DeedReturnDays) return;
        var p = b.People.FirstOrDefault(p => p.District.Length > 0 && !CityWorks.Found(b.Id, p.Id) && CityWorks.NeedMet(b.Id, p));
        if (p == null || !CityWorks.Find(b.Id, p.Id)) return;
        WorldState.Set(key, day);
        Notice?.Invoke(Say("came_back", b.District, p.Name, b.Name));
    }

    /// <summary>"" or why a person who has no home yet won't take one here now. It passes: opinion fades back each dawn.</summary>
    public static string WhyNotReturn(CityWorks.CityBlock b, CityWorks.Neighbour p)
        => Band(b.District) == "shut" && !CityWorks.Homed(b.Id, p.Id) ? Say("refuse", b.District, p.Name) : "";

    // ------------------------------------------------------------------ prices and witnesses
    public static float PriceMult(string district) => Band(district ?? "") switch
    {
        "trusted" => Constants.DeedPriceTrusted, "warm" => Constants.DeedPriceWarm, "wary" => Constants.DeedPriceWary, "shut" => Constants.DeedPriceShut, _ => 1f,
    };
    /// <summary>Why the prices here are what they are, for the counter's page ("" when they are the usual).</summary>
    public static string PriceNote(string district) => PriceMult(district) is var m && m < 1f ? Say("price_low") : m > 1f ? Say("price_high") : "";

    /// <summary>A townsperson of a street that trusts the player lets a small crime go; returns what the player sees, or "".</summary>
    public static string LooksAway(string crime, string district, string who)
        => Band(district) == "trusted" && LawDriver.Crimes.TryGetValue(crime, out var c) && c.Heat <= Constants.DeedLookAwayHeat ? Say("look_away", district, who) : "";
    /// <summary>How far off people here notice a crime (on edge, they look harder) and how fast they fetch a guard.</summary>
    public static float WitnessReach(string district) => OnEdge(district) ? Constants.DeedEdgeWitness : 1f;
    public static float ReportHaste(string district) => Band(district) == "shut" ? Constants.DeedShutReport : 1f;

    // ------------------------------------------------------------------ what people say
    /// <summary>The deeds a person in this district has heard of, freshest first: their own street's at once, the city's
    /// talk a day later.</summary>
    static IEnumerable<(Entry E, Kind K, bool Old)> Heard(string district)
    {
        Ensure();
        int day = CityClock.Day;
        foreach (var e in Log().AsEnumerable().Reverse())
            if (Kinds.TryGetValue(e.Kind, out var k) && (e.District == district || k.City && day - e.Day >= 1))
                yield return (e, k, day - e.Day > Constants.DeedNewsDays);
    }

    static string Pick(string[] lines, int salt) => lines.Length == 0 ? "" : lines[(int)((uint)salt % (uint)lines.Length)];

    /// <summary>What someone in this street says as the player walks up: (what about, line), or ("", ""). News of a deed is
    /// told a few times and then rests; after that how the street feels, now and then.</summary>
    public static (string Kind, string Line) StreetLine(string district, bool guard, int salt)
    {
        foreach (var (e, k, old) in Heard(district))
        {
            bool known = e.State == Know.Known;
            if (old && (!known || salt % 3 != 0)) continue;
            string key = $"{e.Day}|{e.Kind}|{e.District}|{known}|{old}";
            int told = _told.GetValueOrDefault(key);
            if (told >= Constants.DeedTellings) continue;
            var lines = old ? k.Old : known ? guard && k.GuardKnown.Length > 0 ? k.GuardKnown : k.Known : guard && k.GuardSecret.Length > 0 ? k.GuardSecret : k.Secret;
            if (lines.Length == 0) continue;
            _told[key] = told + 1;
            return ((known ? "deed." : "rumour.") + e.Kind, Pick(lines, told + salt / 3));
        }
        if (salt % 2 != 0) return ("", "");
        string band = OnEdge(district) ? "edge" : Band(district);
        return Bands.TryGetValue(band, out var b) ? ("street." + band, Pick(guard && b.guard.Length > 0 ? b.guard : b.any, salt / 2 + CityClock.Day)) : ("", "");
    }

    /// <summary>Two people talking about something nobody has been caught for, while the player walks by. Each deed once.</summary>
    public static (string Kind, string A, string B)? Overheard(string district, int salt)
    {
        foreach (var (e, k, old) in Heard(district))
        {
            if (old || e.State == Know.Known || k.Pairs.Length == 0) continue;
            string key = $"oh|{e.Day}|{e.Kind}|{e.District}";
            if (_told.ContainsKey(key)) continue;
            _told[key] = 1;
            var (a, b) = k.Pairs[(int)((uint)salt % (uint)k.Pairs.Length)];
            return (e.Kind, a, b);
        }
        return null;
    }

    /// <summary>A person with a name (tier 2) has their own words for a deed, once each; "homes" is for a lane with people in it.</summary>
    public static string PersonLine(string name, string district)
    {
        Ensure();
        if (!People.TryGetValue(name ?? "", out var own)) return "";
        string Once(string what)
        {
            string flag = $"deeds.told.{name.Replace(' ', '_')}.{what.Replace(':', '_')}";
            if (!own.TryGetValue(what, out var line) || StoryFlags.Has(flag)) return "";
            StoryFlags.Set(flag);
            return line;
        }
        foreach (var (e, _, old) in Heard(district))
            if (!old && Once(e.Kind + (e.State == Know.Known ? ":known" : ":secret")) is { Length: > 0 } l) return l;
        bool filled = name switch   // two of them speak of Tallow Lane itself, one of them of Betka's oven
        {
            "Old Marn" => CityWorks.Homed("tallow_lane", "betka"),
            "Hesper" => CityWorks.HomesFilled("tallow_lane") >= 2,
            _ => CityWorks.Blocks.Any(b => CityWorks.HomesFilled(b.Id) >= 2),
        };
        return filled ? Once("homes") : "";
    }

    /// <summary>The journal: how each street feels when it feels anything, and what it hasn't worked out.</summary>
    public static IEnumerable<string> Lines()
    {
        NameOf("_");
        int day = CityClock.Day;
        foreach (var d in WorldMap.Districts)
        {
            string band = Band(d.Id);
            int open = Log().Where(e => e.District == d.Id && e.State != Know.Known && day - e.Day <= Constants.DeedPinDays && Kinds.TryGetValue(e.Kind, out var k) && k.Bad).Sum(e => e.Count);
            if (band == "neutral" && open == 0) continue;
            yield return $"{d.Name}: {band switch { "trusted" => "trusts you", "warm" => "warm to you", "wary" => "wary of you", "shut" => "has turned its back on you", _ => "no opinion of you" }}"
                         + (open == 0 ? "" : $". {(open == 1 ? "One thing" : $"{open} things")} there nobody can put a name to");
        }
    }

    // ------------------------------------------------------------------ hooks
    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Ensure();
        StoryFlags.Reloaded += _told.Clear;
        LawDriver.Reported += (crime, district) => { if (Crimes.TryGetValue(crime, out var kind)) Note(kind, district, Know.Known); };
        Remiris.AI.EnemyAI.Ambushed += (foe, killed) =>
        {
            if (killed && !Remiris.Levels.StreetDangers.IsGuard(foe)) Note("shadow_kill", Remiris.Levels.RegionKit.NewsDistrict?.Invoke() ?? "", Know.Secret);
        };
        CityWorks.BlockChanged += (block, what, id) =>
        {
            if (what != "home") return;
            string who = CityWorks.PlotWho(block, id), flag = $"deeds.homed.{block}.{who}";
            if (who.Length == 0 || StoryFlags.Has(flag)) return;
            StoryFlags.Set(flag);   // the first roof over somebody is a kindness, moving house later is not another
            Virtues.Act("aqua", 1f, "deed home");
            CompanionRules.ChoiceWitnessed("lantern", false);
        };
        WorldTime.DawnPassed += (day, _, _) => Dawn(day);
    }

    // ------------------------------------------------------------------ checks
    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        foreach (var k in Kinds.Values)
        {
            if (k.Known.Length == 0) errs.Add($"deeds: {k.Id} has no line for when it is known");
            if (k.Bad && (k.Secret.Length == 0 || k.Pairs.Length == 0 || k.Nerves <= 0 || k.Opinion >= 0)) errs.Add($"deeds: {k.Id} is bad: it needs rumours, an overheard pair, nerves and a cost");
            if (k.HeartPower.Length > 0 && Virtues.Index(k.HeartPower) < 0) errs.Add($"deeds: {k.Id} names no power {k.HeartPower}");
            foreach (var l in k.Known.Concat(k.Secret).Concat(k.GuardKnown).Concat(k.GuardSecret).Concat(k.Old).Concat(k.Pairs.SelectMany(p => new[] { p.A, p.B }))) StoryLint.Line(errs, "deed " + k.Id, l);
        }
        if (LawDriver.Crimes.Count == 0) LawDriver.Load();
        foreach (var (c, k) in Crimes) if (!LawDriver.Crimes.ContainsKey(c) || !Kinds.ContainsKey(k)) errs.Add($"deeds: crime {c} -> {k} is unknown");
        foreach (var b in Remiris.Levels.BreakIn.All) if (!Kinds.ContainsKey("breakin_" + b.Id)) errs.Add($"deeds: break-in {b.Id} has no kind breakin_{b.Id}");
        foreach (var b in new[] { "trusted", "warm", "wary", "shut", "edge" }) if (!Bands.TryGetValue(b, out var l) || l.any.Length == 0) errs.Add($"deeds: no street lines for {b}");
        foreach (var l in Bands.Values.SelectMany(b => b.any.Concat(b.guard)).Concat(Says.Values)) StoryLint.Line(errs, "deeds", l);
        foreach (var (who, own) in People) foreach (var (what, l) in own)
            {
                if (what != "homes" && !Kinds.ContainsKey(what.Split(':')[0])) errs.Add($"deeds: {who} speaks of unknown {what}");
                StoryLint.Line(errs, "deeds " + who, l);
            }
        foreach (var s in new[] { "trusted", "warm", "neutral", "wary", "shut", "edge", "pinned", "look_away", "refuse", "came_back", "price_low", "price_high" }) if (!Says.ContainsKey(s)) errs.Add($"deeds: says has no {s}");
        return errs;
    }
}
