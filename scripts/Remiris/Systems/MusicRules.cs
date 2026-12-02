using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Remiris.Systems;

/// <summary>
/// Adaptive music and mix rules (systems thread 12/02, DRAFT; data/audio/music.json from Audio and music v1; Oriid 12/02:
/// warm retro orchestra + sparse ambience, adaptive, a clearly more energetic combat layer, MGS2 as the baseline).
/// Pure: the game's MusicDirector (Audio/MusicDirector.cs, Calm/Caution/Combat) can ask it for the energy step and mood.
///  * <see cref="Target"/>: what the moment asks for, steps 0 (silence) to 6 (big fight);
///  * <see cref="Smoother"/>: rises at once, jumps to combat when a fight starts, waits 2 bars then drops a step every
///    4 bars, an 8 s aftermath floor of step 2 after a fight; a story scene takes the music over;
///  * <see cref="SilenceClock"/>: the silence rule (calm plays about 150 s, then rests about 180 s; labyrinths silent
///    until a Trial or boss; 4 s of nothing after a death outside);
///  * <see cref="Theme"/>, <see cref="Stinger"/>, <see cref="Boss"/>, <see cref="Ending"/>: cue ids;
///  * <see cref="Mix"/>: bus offsets in dB from the active classes (tells first), floored at -14 dB; <see cref="Weather"/>
///    a low-pass per weather; co-op takes the higher step.
/// </summary>
public static class MusicRules
{
    public const string DataPath = "res://data/audio/music.json";

    public sealed record Step(int N, string Id, string[] Stems, string Mood, float Tempo);
    public sealed record BossCue(string Stinger, string Motif, int Step, string Layer);
    public sealed record Duck(string Class, string Bus, Dictionary<string, float> Ducks);

    public static readonly List<Step> Steps = new();
    public static readonly Dictionary<string, BossCue> Bosses = new();
    public static readonly Dictionary<string, (string Cue, string Stinger)> Endings = new();
    public static readonly Dictionary<string, string> Stingers = new(), Districts = new(), Regions = new(), Labyrinths = new();
    public static readonly List<Duck> Priority = new();
    public static readonly Dictionary<string, float> BusDefault = new(), Lowpass = new();
    public static float BeatSeconds = 0.5f, AftermathSeconds = 8f, DuckFloor = -14f, CalmPlay = 150f, Rest = 180f, AfterDeath = 4f;
    public static int BeatsPerBar = 4, HoldBars = 2, DropEveryBars = 4, AfterFightFloor = 2;
    static bool _loaded;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true;
        Steps.Clear(); Bosses.Clear(); Endings.Clear(); Stingers.Clear(); Districts.Clear(); Regions.Clear(); Labyrinths.Clear(); Priority.Clear(); BusDefault.Clear(); Lowpass.Clear();
        if (!Godot.FileAccess.FileExists(DataPath)) { errs.Add("music: " + DataPath + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DataPath));
            var r = doc.RootElement;
            BeatSeconds = r.GetProperty("beatSeconds").GetSingle(); BeatsPerBar = r.GetProperty("beatsPerBar").GetInt32();
            foreach (var s in r.GetProperty("steps").EnumerateArray())
                Steps.Add(new Step(s.GetProperty("n").GetInt32(), s.GetProperty("id").GetString(), s.GetProperty("stems").EnumerateArray().Select(x => x.GetString()).ToArray(),
                    s.GetProperty("mood").GetString(), s.TryGetProperty("tempo", out var t) ? t.GetSingle() : 1f));
            var mv = r.GetProperty("moves");
            HoldBars = mv.GetProperty("holdBarsBeforeDrop").GetInt32(); DropEveryBars = mv.GetProperty("dropOneStepEveryBars").GetInt32();
            AftermathSeconds = mv.GetProperty("aftermathSeconds").GetSingle(); AfterFightFloor = mv.GetProperty("afterFightFloor").GetInt32();
            var si = r.GetProperty("silence");
            CalmPlay = si.GetProperty("calmPlaySeconds").GetSingle(); Rest = si.GetProperty("restSeconds").GetSingle(); AfterDeath = si.GetProperty("afterDeathSeconds").GetSingle();
            var th = r.GetProperty("themes");
            foreach (var kv in th.GetProperty("districts").EnumerateObject()) Districts[kv.Name] = kv.Value.GetString();
            foreach (var kv in th.GetProperty("regions").EnumerateObject()) Regions[kv.Name] = kv.Value.GetString();
            foreach (var kv in th.GetProperty("labyrinths").EnumerateObject()) Labyrinths[kv.Name] = kv.Value.GetString();
            foreach (var kv in r.GetProperty("stingers").EnumerateObject()) if (kv.Value.ValueKind == JsonValueKind.String) Stingers[kv.Name] = kv.Value.GetString();
            foreach (var kv in r.GetProperty("bosses").EnumerateObject())
                Bosses[kv.Name] = new BossCue(kv.Value.GetProperty("stinger").GetString(), kv.Value.GetProperty("motif").GetString(), kv.Value.GetProperty("step").GetInt32(), kv.Value.GetProperty("layer").GetString());
            foreach (var kv in r.GetProperty("endings").EnumerateObject()) Endings[kv.Name] = (kv.Value.GetProperty("cue").GetString(), kv.Value.GetProperty("stinger").GetString());
            foreach (var b in r.GetProperty("buses").EnumerateArray()) BusDefault[b.GetProperty("name").GetString()] = b.GetProperty("defaultDb").GetSingle();
            foreach (var p in r.GetProperty("mixPriority").EnumerateArray())
                Priority.Add(new Duck(p.GetProperty("class").GetString(), p.GetProperty("bus").GetString(), p.GetProperty("ducks").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetSingle())));
            DuckFloor = r.GetProperty("duckFloorDb").GetSingle();
            foreach (var kv in r.GetProperty("weather").EnumerateObject()) Lowpass[kv.Name] = kv.Value.GetProperty("lowpassHz").GetSingle();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("music: " + ex.Message); }
        if (Steps.Count != 7 || Steps.Select(s => s.N).Distinct().Count() != 7) errs.Add("music: want steps 0-6");
        foreach (var b in Priority.SelectMany(p => p.Ducks.Keys.Append(p.Bus))) if (!BusDefault.ContainsKey(b)) errs.Add("music: unknown bus " + b);
        foreach (var bus in new[] { "Music", "Ambience", "Effects", "Voice", "Interface" }) if (!BusDefault.ContainsKey(bus)) errs.Add("music: bus " + bus + " missing");
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[music] " + e); }
    public static float BarSeconds { get { Ensure(); return BeatSeconds * BeatsPerBar; } }

    /// <summary>What the game knows at one read.</summary>
    public struct Sense
    {
        public bool Fighting, HitsRecent, BigFight, OverloadClose, Seen, FoeHuntingNear, Suspicious, Sneaking, CultSigns, Night, InTown, Riding, Fast;
        public bool InLabyrinth, TrialOrBoss, SceneHeld, JustDiedOutside;
        public int Wanted;
    }

    /// <summary>The step this moment asks for (0 = silence by rule; the silence clock may still rest a calm 1-2).</summary>
    public static int Target(in Sense s)
    {
        if (s.SceneHeld || s.JustDiedOutside) return 0;
        if (s.BigFight || s.OverloadClose && s.Fighting) return 6;
        if (s.Fighting || s.HitsRecent) return 5;
        if (s.InLabyrinth && !s.TrialOrBoss) return 0;
        if (s.Seen || s.FoeHuntingNear || s.Wanted >= 3) return 4;
        if (s.Sneaking || s.Suspicious || s.CultSigns || s.Wanted > 0 || s.Night && !s.InTown) return 3;
        if (s.InTown || s.Riding || s.Fast) return 2;
        return 1;
    }

    public static string MoodOf(int step) { Ensure(); return Steps.FirstOrDefault(x => x.N == step)?.Mood ?? "calm"; }
    public static int Coop(int a, int b) => Math.Max(a, b);

    /// <summary>Moves the playing step toward the target on bar lines: up at once, down one step after a 2-bar hold and
    /// then every 4 bars; after a fight never below step 2 for the 8 s aftermath. A scene (target 0 with held) cuts at once.</summary>
    public sealed class Smoother
    {
        public int Playing { get; private set; } = 1;
        float _sinceAbove, _sinceFight = 999f, _sinceDrop;
        bool _firstDrop = true;
        public int Changes { get; private set; }

        public int Tick(float dt, int target, bool sceneHeld = false)
        {
            Ensure();
            float bar = BarSeconds;
            _sinceFight += dt;
            if (target >= 5) _sinceFight = 0f;
            if (sceneHeld) return Set(0);
            if (target > Playing) { _sinceAbove = 0f; _sinceDrop = 0f; _firstDrop = true; return Set(target); }
            if (target == Playing) { _sinceAbove = 0f; return Playing; }
            _sinceAbove += dt; _sinceDrop += dt;
            int floor = _sinceFight < AftermathSeconds ? Math.Max(target, AfterFightFloor) : target;
            if (Playing <= floor) return Playing;
            if (_sinceAbove >= HoldBars * bar && (_firstDrop || _sinceDrop >= DropEveryBars * bar)) { _firstDrop = false; _sinceDrop = 0f; return Set(Playing - 1); }
            return Playing;
        }

        int Set(int s) { if (s != Playing) { Playing = s; Changes++; } return Playing; }
    }

    /// <summary>The silence rule for calm steps (1-2): a place plays a while after you arrive, then rests and leaves you
    /// the ambience, then plays again. Anything above calm plays; arriving somewhere new restarts the clock.</summary>
    public sealed class SilenceClock
    {
        float _t;
        public void Arrived() => _t = 0f;
        public bool Plays(float dt, int step)
        {
            Ensure();
            if (step >= 3) { _t = 0f; return true; }
            if (step == 0) return false;
            _t += dt;
            return (_t % (CalmPlay + Rest)) < CalmPlay;
        }
    }

    // ------------------------------------------------------------------ cues

    /// <summary>The tune for a place: district, region or labyrinth id; Act 4 breaks the city's theme.</summary>
    public static string Theme(string place, int act = 1)
    {
        Ensure();
        if (Districts.TryGetValue(place ?? "", out var d)) return act == 4 ? "lucendra_broken" : d;
        if (Regions.TryGetValue(place ?? "", out var r)) return r;
        if (Labyrinths.TryGetValue(place ?? "", out var l)) return l;
        return "lucendra";
    }

    public static string Stinger(string ev) { Ensure(); return Stingers.GetValueOrDefault(ev ?? "", ""); }
    public static BossCue Boss(string bossId) { Ensure(); return Bosses.GetValueOrDefault(bossId ?? ""); }
    public static (string Cue, string Stinger) Ending(string endingId) { Ensure(); return Endings.GetValueOrDefault(endingId ?? "", ("", "")); }

    // ------------------------------------------------------------------ mix

    /// <summary>Bus offsets (dB, on top of the player's sliders) for the classes sounding now. The highest class ducks
    /// everything below it; ducks add up but never past the floor.</summary>
    public static Dictionary<string, float> Mix(IEnumerable<string> active)
    {
        Ensure();
        var on = new HashSet<string>(active ?? Array.Empty<string>());
        var off = BusDefault.Keys.ToDictionary(b => b, _ => 0f);
        foreach (var p in Priority.Where(p => on.Contains(p.Class)))
            foreach (var (bus, db) in p.Ducks) off[bus] = Math.Max(DuckFloor, off[bus] + db);
        return off;
    }

    public static float WeatherLowpass(string weather) { Ensure(); return Lowpass.GetValueOrDefault(weather ?? "clear", 20000f); }

    // ------------------------------------------------------------------ self-test

    public static List<string> Validate()
    {
        var errs = Load();
        if (Steps.Count == 0) return errs;
        foreach (var f in DirAccessList("res://data/bosses/")) if (!Bosses.ContainsKey(f)) errs.Add("music: boss " + f + " has no cue");
        foreach (var id in new[] { "ascension", "saiyas_ascension", "the_watch", "the_parting", "redemption", "iron_seal", "damnation" }) if (!Endings.ContainsKey(id)) errs.Add("music: ending " + id + " has no cue");
        // targets
        if (Target(new Sense()) != 1 || Target(new Sense { InTown = true }) != 2 || Target(new Sense { Wanted = 1, InTown = true }) != 3
            || Target(new Sense { Seen = true }) != 4 || Target(new Sense { Fighting = true }) != 5 || Target(new Sense { BigFight = true }) != 6
            || Target(new Sense { InLabyrinth = true }) != 0 || Target(new Sense { InLabyrinth = true, TrialOrBoss = true, BigFight = true }) != 6 || Target(new Sense { Fighting = true, SceneHeld = true }) != 0)
            errs.Add("music self-test: the target steps are off");
        if (MoodOf(2) != "calm" || MoodOf(4) != "caution" || MoodOf(6) != "combat") errs.Add("music self-test: step moods are off");
        // smoother: up at once, aftermath floor, then one step per 4 bars
        var sm = new Smoother(); float bar = BarSeconds;
        if (sm.Tick(0.1f, 5) != 5) errs.Add("music self-test: a fight did not jump to combat");
        float t = 0f; int lastStep = 5, drops = 0;
        var at = new List<(float, int)>();
        while (t < 60f) { int s = sm.Tick(0.05f, 1); t += 0.05f; if (s < lastStep) { drops++; at.Add((t, s)); } lastStep = s; }
        if (sm.Playing != 1 || drops != 4) errs.Add($"music self-test: combat fell to {sm.Playing} in {drops} drops, wanted 1 in 4");
        else
        {
            if (at[0].Item1 < HoldBars * bar - 0.06f) errs.Add("music self-test: dropped before the 2-bar hold");
            var floorDrop = at.First(x => x.Item2 < AfterFightFloor);
            if (floorDrop.Item1 < AftermathSeconds) errs.Add("music self-test: went below step 2 inside the aftermath");
            for (int i = 1; i < at.Count; i++) if (at[i].Item1 - at[i - 1].Item1 < DropEveryBars * bar - 0.06f) { errs.Add("music self-test: dropped faster than a step per 4 bars"); break; }
        }
        if (sm.Tick(0.05f, 6, sceneHeld: true) != 0) errs.Add("music self-test: a scene did not take the music");
        // silence clock
        var sc = new SilenceClock(); int on = 0, steps = 0;
        for (float x = 0; x < CalmPlay + Rest; x += 1f) { steps++; if (sc.Plays(1f, 1)) on++; }
        if (Math.Abs(on - CalmPlay) > 2) errs.Add($"music self-test: calm played {on} s of {CalmPlay + Rest}, wanted {CalmPlay}");
        if (!sc.Plays(1f, 4)) errs.Add("music self-test: a chase was silenced");
        // cues and mix
        if (Theme("dustveil", 4) != "lucendra_broken" || Theme("ice_range") != Regions["ice_range"] || Theme("pyre") != "motif_pyre") errs.Add("music self-test: themes are off");
        if (Stinger("ward_break").Length == 0 || Boss("keeper_bellwright")?.Step != 6 || Ending("damnation").Cue != "celestial_tone") errs.Add("music self-test: cue lookups are off");
        var mix = Mix(new[] { "tell", "line", "music" });
        if (mix["Music"] != DuckFloor || mix["Effects"] != -3 || mix["Voice"] != -3 || mix["Interface"] != 0) errs.Add("music self-test: the mix order is off: " + string.Join(", ", mix.Select(kv => kv.Key + " " + kv.Value)));
        if (WeatherLowpass("storm") >= WeatherLowpass("rain") || WeatherLowpass("clear") < 19000) errs.Add("music self-test: weather filters are off");
        if (Coop(2, 5) != 5) errs.Add("music self-test: co-op did not take the bigger fight");
        return errs;
    }

    static IEnumerable<string> DirAccessList(string dir)
    {
        using var d = DirAccess.Open(dir);
        if (d == null) yield break;
        foreach (var f in d.GetFiles()) if (f.EndsWith(".json")) yield return f[..^5];
    }
}
