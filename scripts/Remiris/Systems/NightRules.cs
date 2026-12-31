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

/// <summary>[DRAFT - Claude] 12/30. The rules of the city's night, as pure rules (the bodies are Levels/NightWatch.cs, the
/// witnesses' run Story/LawWitness.cs). Data and every line: data/law/night_watch.json. They are fixed and written down in the
/// journal, so a player who knows them can break them:
///   Curfew: from ten to five the watch stops whoever it sees. First stop of a night: a warning. After that a fine. Getting
///   away from a guard who has called spends the warning (Ran). A
///   district that likes the player waves them on. Nobody is attacked for being out late.
///   Habits: what a guard SAW the player do to get away is learnt at dawn and answered for
///   <see cref="Constants.NightHabitDays"/> nights in that district (two lanterns, no more chasing noises, a third guard, eyes
///   on the roofs, chained bells). What nobody saw is never learnt.
///   Cover: in the dark a few steps off, a witness can't swear to a face (LawDriver.Recognition, crimes.json).
/// State: ws.night.seen.&lt;district&gt;.&lt;habit&gt; (the day it was seen), ws.night.knows.&lt;district&gt;.&lt;habit&gt; (the last day it is
/// answered), ws.night.stops ("night|count"), ws.night.bell.&lt;district&gt;.&lt;i&gt; (the night a rope was cut), flags night.told.*.</summary>
public static class NightRules
{
    public const string DataPath = "res://data/law/night_watch.json";
    public static readonly string[] Habits = { "lamp", "noise", "slip", "roof", "bell" };
    public static float From = 22f, To = 5f;
    public static readonly List<string> Districts = new(), Book = new();
    static readonly Dictionary<string, (string Learnt, string Book)> _habits = new();
    static readonly Dictionary<string, string[]> _says = new();
    static readonly Dictionary<string, int> _next = new();
    static bool _loaded, _installed;

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[night] " + e); }
    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; Districts.Clear(); Book.Clear(); _habits.Clear(); _says.Clear();
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath));
            var r = doc.RootElement;
            From = r.GetProperty("curfew").GetProperty("from").GetSingle(); To = r.GetProperty("curfew").GetProperty("to").GetSingle();
            Districts.AddRange(r.GetProperty("districts").EnumerateArray().Select(x => x.GetString()));
            Book.AddRange(r.GetProperty("book").EnumerateArray().Select(x => x.GetString()));
            foreach (var h in r.GetProperty("habits").EnumerateObject()) _habits[h.Name] = (h.Value.GetProperty("learnt").GetString(), h.Value.GetProperty("book").GetString());
            foreach (var s in r.GetProperty("says").EnumerateObject())
                _says[s.Name] = s.Value.ValueKind == JsonValueKind.Array ? s.Value.EnumerateArray().Select(x => x.GetString()).ToArray() : new[] { s.Value.GetString() };
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("night: " + ex.Message); }
        return errs;
    }

    /// <summary>The next line for a moment, in turn.</summary>
    public static string Say(string key, int marks = 0)
    {
        Ensure();
        if (!_says.TryGetValue(key, out var l) || l.Length == 0) return "";
        int i = _next.GetValueOrDefault(key); _next[key] = i + 1;
        return l[i % l.Length].Replace("{marks}", marks.ToString());
    }

    // ------------------------------------------------------------------ the curfew
    public static bool Curfew { get { Ensure(); float h = CityClock.Hour; return h >= From || h < To; } }
    /// <summary>The night a moment belongs to: after midnight it is still last evening's.</summary>
    public static int Night => CityClock.Hour < 12f ? CityClock.Day - 1 : CityClock.Day;
    public static bool Walked(string district) { Ensure(); return Districts.Contains(district); }

    public static int StopsTonight
    {
        get { var p = WorldState.Get("night.stops").Split('|'); return p.Length == 2 && p[0] == Night.ToString() && int.TryParse(p[1], out int n) ? n : 0; }
        private set => WorldState.Set("night.stops", $"{Night}|{value}");
    }

    public enum Stop { Waved, Warned, Fined }
    /// <summary>A guard has reached somebody out after the bell. Returns what follows and what it costs.</summary>
    public static (Stop What, int Marks) Stopped(string district)
    {
        if (Deeds.Band(district) is "warm" or "trusted") return (Stop.Waved, 0);
        int n = StopsTonight; StopsTonight = n + 1;
        if (n == 0) return (Stop.Warned, 0);
        WorldState.Set(Purse.FinesKey, Purse.FinesOwed + Constants.NightFine);
        Purse.PayFines(all: false);
        LawDriver.Report("curfew", district, CityClock.Day);
        return (Stop.Fined, Constants.NightFine);
    }

    /// <summary>Called to stand, and gone: that was tonight's warning. Whoever they stop next pays.</summary>
    public static void Ran() { if (StopsTonight == 0) StopsTonight = 1; }

    // ------------------------------------------------------------------ what the watch learns
    static string SeenKey(string d, string h) => $"night.seen.{d}.{h}";
    static string KnowsKey(string d, string h) => $"night.knows.{d}.{h}";
    /// <summary>A guard saw the player do this. It is told round the guardhouse at dawn.</summary>
    public static void Saw(string district, string habit)
    {
        if (Habits.Contains(habit) && Walked(district)) WorldState.Set(SeenKey(district, habit), CityClock.Day);
    }
    public static bool Knows(string district, string habit) => WorldState.GetInt(KnowsKey(district, habit), -99) >= Night;
    /// <summary>What a watch that has learnt a habit does now ("they ...").</summary>
    public static string Learnt(string habit) { Ensure(); return _habits.TryGetValue(habit, out var h) ? h.Book : ""; }
    public static IEnumerable<string> Known(string district) => Habits.Where(h => Knows(district, h));

    public static void Dawn(int day)
    {
        Ensure();
        foreach (var d in Districts)
            foreach (var h in Habits)
            {
                if (WorldState.Get(SeenKey(d, h)) == "") continue;
                StoryFlags.ClearPrefix(WorldState.ValuePrefix + SeenKey(d, h) + "=");
                if (WorldState.GetInt(KnowsKey(d, h), -99) < day) StoryFlags.Clear($"night.told.{d}.{h}");
                WorldState.Set(KnowsKey(d, h), day + Constants.NightHabitDays - 1);
            }
    }

    /// <summary>What the player hears on first meeting a district's changed watch: one line a habit, once ("" = nothing new).</summary>
    public static string News(string district)
    {
        Ensure();
        foreach (var h in Known(district))
        {
            string flag = $"night.told.{district}.{h}";
            if (StoryFlags.Has(flag) || !_habits.TryGetValue(h, out var t)) continue;
            StoryFlags.Set(flag);
            return t.Learnt.Replace("{place}", Campaign.PlaceName(district));
        }
        return "";
    }

    // ------------------------------------------------------------------ bells
    static string BellKey(string d, int i) => $"night.bell.{d}.{i}";
    public static bool BellCut(string d, int i) => WorldState.GetInt(BellKey(d, i), -99) >= Night;
    /// <summary>Cut a bell's rope: it can't be rung until morning. False = it hangs on a chain, or is cut already.</summary>
    public static bool CutBell(string d, int i)
    {
        if (BellCut(d, i) || Knows(d, "bell")) return false;
        WorldState.Set(BellKey(d, i), Night);
        return true;
    }

    // ------------------------------------------------------------------ who can swear to a face
    /// <summary>What hides the player from a witness this far off (LawDriver.Recog keys).</summary>
    public static List<string> Cover(Vector3 at, float dist, bool lit)
    {
        var c = new List<string>();
        bool night = CityClock.Part == DayPart.Night;
        if (night) c.Add("night");
        if (night && !lit) c.Add("dark");
        if (night && dist > Constants.NightFaceReach) c.Add("over8m");
        if (dist > 20f) c.Add("over20m");
        if (Weather.Active && Weather.StateAt(at) is { Kind: not (WeatherKind.Clear or WeatherKind.Heat) }) c.Add("rainOrFog");
        return c;
    }

    // ------------------------------------------------------------------ night crime (the city's works)
    /// <summary>Is this street pack out tonight? The King's Works and fitted trades that make the nights safer
    /// (CityWorks "night_crime") keep some at home: which ones is fixed for the night.</summary>
    public static bool PackOut(string id, int night)
    {
        float m = CityWorks.Mult("night_crime");
        if (m >= 0.999f) return true;
        uint h = 2166136261u;
        foreach (char ch in id) h = (h ^ ch) * 16777619u;
        h = (h ^ (uint)night) * 16777619u; h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
        return h % 1000 < m * 1000f;
    }

    // ------------------------------------------------------------------ the journal
    public static IEnumerable<string> Lines()
    {
        Ensure();
        if (!StoryFlags.Has("night.met")) yield break;
        foreach (var l in Book) yield return l;
        foreach (var d in Districts)
            if (Known(d).Where(_habits.ContainsKey).Select(h => _habits[h].Book).ToList() is { Count: > 0 } k)
                yield return $"{Campaign.PlaceName(d)}, for now: {string.Join("; ", k)}.";
    }

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Ensure();
        WorldTime.DawnPassed += (day, _, _) => Dawn(day);
    }

    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        foreach (var h in Habits) if (!_habits.ContainsKey(h)) errs.Add($"night: no words for the habit {h}");
        foreach (var k in new[] { "bell", "seen", "warned", "fined", "waved", "lost", "lamp_out", "lamp_lit", "noise", "nothing", "bell_rung", "runner", "hushed", "cornered", "unknown", "cut", "chained" })
            if (!_says.ContainsKey(k)) errs.Add($"night: no line for {k}");
        if (Districts.Any(StreetsWithoutWatch.Contains)) errs.Add("night: Dustveil answers for itself, no watch walks there");
        foreach (var l in Book.Concat(_habits.Values.SelectMany(h => new[] { h.Learnt, h.Book })).Concat(_says.Values.SelectMany(s => s))) StoryLint.Line(errs, "night", l);
        return errs;
    }
    static readonly string[] StreetsWithoutWatch = { "dustveil" };
}
