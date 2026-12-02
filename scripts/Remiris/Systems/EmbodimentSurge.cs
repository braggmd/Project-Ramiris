using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// Embodiment surge (DRAFT, systems thread 12/02; data/progression/embodiment.json). Oriid 12/02 17:50 ET: embodiment is
/// a surging overflow of energy out of the user; it can be sustained, it grows with use, and it costs the player more.
/// Four depths per power (story thread names): Spill comes with the power; Run, Flood and Brim are deepened at a crystal
/// shrine once the power's use track is full. There is no item price: going deeper costs more energy (coordinator ruling
/// 12/02, a default Oriid can change). Each depth is stronger, costs more to open and drains faster; any hold drains
/// harder the longer it runs.
/// Pure rules, no node: the game thread's EmbodiedRemiris calls <see cref="OpenCost"/> on activate, <see cref="Tick"/>
/// every frame while held (spend what it returns; at 0 energy end the hold and apply <see cref="SpentSeconds"/>), and
/// <see cref="Earn"/> when the hold ends. World values: emb.&lt;power&gt;.use, emb.&lt;power&gt;.depth, emb.&lt;power&gt;.day.
/// </summary>
public static class EmbodimentSurge
{
    public const string DataPath = "res://data/progression/embodiment.json";
    public const string Prefix = "emb.";
    public static readonly string[] Powers = { "pyre", "hoarfrost", "volt", "aqua", "thrum", "draw", "dawnlight" };
    public static readonly Dictionary<string, string> PolarityOf = new()
    {
        ["pyre"] = "thermal",
        ["hoarfrost"] = "kinetic",
        ["volt"] = "electrostatic",
        ["aqua"] = "aqua",
        ["thrum"] = "resonant",
        ["draw"] = "gravitational",
        ["dawnlight"] = "luminous",
    };

    public sealed record Depth(int Number, string Name, int UseNeeded, float BoostMult, float OpenCost, float DrainPerSecond, float OverflowLook);

    public static readonly List<Depth> Depths = new();
    public static float DrainRamp = 0.08f, SpentSeconds = 3f;
    public static int PerSecond = 1, PerSecondInFight = 2, PerUltimate = 10, CapPerDay = 300;

    static bool _loaded;

    /// <summary>Reads the data file. Missing or broken data keeps the built-in defaults (same numbers as the file).</summary>
    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true;
        Defaults();
        if (!FileAccess.FileExists(DataPath)) { errs.Add("embodiment: " + DataPath + " not found, using defaults"); return errs; }
        var v = Json.ParseString(FileAccess.GetFileAsString(DataPath));
        if (v.VariantType != Variant.Type.Dictionary) { errs.Add("embodiment: data is not an object"); return errs; }
        var d = v.AsGodotDictionary();
        if (d.TryGetValue("sustain", out var s) && s.AsGodotDictionary() is { } sd)
        {
            if (sd.TryGetValue("drainRampPerSecond", out var r)) DrainRamp = (float)r.AsDouble();
            if (sd.TryGetValue("burnout", out var b) && b.AsGodotDictionary().TryGetValue("spentSeconds", out var ss)) SpentSeconds = (float)ss.AsDouble();
        }
        if (d.TryGetValue("growth", out var g) && g.AsGodotDictionary().TryGetValue("earn", out var e) && e.AsGodotDictionary() is { } ed)
        {
            int I(string k, int def) => ed.TryGetValue(k, out var x) ? x.AsInt32() : def;
            PerSecond = I("perSecondHeld", PerSecond); PerSecondInFight = I("perSecondHeldInFight", PerSecondInFight);
            PerUltimate = I("perUltimate", PerUltimate); CapPerDay = I("capPerDay", CapPerDay);
        }
        if (d.TryGetValue("levels", out var lv) && lv.VariantType == Variant.Type.Array)
        {
            var list = new List<Depth>();
            foreach (var x in lv.AsGodotArray())
            {
                var l = x.AsGodotDictionary();
                list.Add(new Depth(l["level"].AsInt32(), l["depth"].AsString(), l["useNeeded"].AsInt32(), (float)l["boostMult"].AsDouble(),
                    (float)l["openCost"].AsDouble(), (float)l["drainPerSecond"].AsDouble(), (float)l["overflowLook"].AsDouble()));
            }
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Number != i + 1) errs.Add($"embodiment: depth {i + 1} is numbered {list[i].Number}");
                if (i > 0 && (list[i].UseNeeded <= list[i - 1].UseNeeded || list[i].OpenCost <= list[i - 1].OpenCost || list[i].DrainPerSecond <= list[i - 1].DrainPerSecond))
                    errs.Add($"embodiment: depth {list[i].Name} must need more use and cost more than {list[i - 1].Name}");
            }
            if (list.Count > 0 && errs.Count == 0) { Depths.Clear(); Depths.AddRange(list); }
        }
        if (d.TryGetValue("byPower", out var bp)) foreach (var p in Powers) if (!bp.AsGodotDictionary().ContainsKey(p)) errs.Add($"embodiment: byPower has no {p}");
        return errs;
    }

    static void Defaults()
    {
        Depths.Clear();
        Depths.Add(new Depth(1, "spill", 0, 1.0f, 10f, 2.0f, 0.4f));
        Depths.Add(new Depth(2, "run", 150, 1.1f, 13f, 2.6f, 0.6f));
        Depths.Add(new Depth(3, "flood", 500, 1.2f, 16f, 3.2f, 0.8f));
        Depths.Add(new Depth(4, "brim", 1200, 1.3f, 19f, 3.8f, 1.0f));
        DrainRamp = 0.08f; SpentSeconds = 3f; PerSecond = 1; PerSecondInFight = 2; PerUltimate = 10; CapPerDay = 300;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[embodiment] " + e); }

    public static int Use(string power) => WorldState.GetInt(Prefix + power + ".use");
    static string DepthKey(string power) => Prefix + power + ".depth";
    static string DayKey(string power) => Prefix + power + ".day";

    /// <summary>The power's current depth (Spill until it is deepened).</summary>
    public static Depth DepthOf(string power)
    {
        Ensure();
        string name = WorldState.Get(DepthKey(power));
        return Depths.FirstOrDefault(x => x.Name == name) ?? Depths[0];
    }

    /// <summary>The next depth, or null at Brim.</summary>
    public static Depth NextDepth(string power) => Depths.FirstOrDefault(x => x.Number == DepthOf(power).Number + 1);

    /// <summary>The use track is full for the next depth: the deepen talk (emb_deepen_&lt;depth&gt;) can play at a crystal shrine.</summary>
    public static bool ReadyToDeepen(string power) => NextDepth(power) is { } n && Use(power) >= n.UseNeeded;

    /// <summary>At a crystal shrine, after the deepen talk: sets the next depth. False if the use track is not full.</summary>
    public static bool TryDeepen(string power)
    {
        if (!ReadyToDeepen(power)) return false;
        WorldState.Set(DepthKey(power), NextDepth(power).Name);
        return true;
    }

    public static float OpenCost(string power) => DepthOf(power).OpenCost;
    public static float BoostMult(string power) => DepthOf(power).BoostMult;
    public static float OverflowLook(string power) => DepthOf(power).OverflowLook;

    /// <summary>Energy to spend this frame for a surge held <paramref name="heldSeconds"/> so far. It rises the longer it runs.</summary>
    public static float Tick(string power, float heldSeconds, float dt) =>
        DepthOf(power).DrainPerSecond * (1f + DrainRamp * Mathf.Max(0f, heldSeconds)) * dt;

    /// <summary>Total energy a surge costs if held for <paramref name="seconds"/> (open cost included). For the HUD and tests.</summary>
    public static float CostToHold(string power, float seconds)
    {
        var l = DepthOf(power);
        return l.OpenCost + l.DrainPerSecond * (seconds + 0.5f * DrainRamp * seconds * seconds);
    }

    /// <summary>Adds use points when a hold ends: per whole second held (doubled in a fight) and per ultimate, capped
    /// per in-game day. Returns true when this filled the track for the next depth.</summary>
    public static bool Earn(string power, float secondsHeld, bool inFight, int ultimates, int day)
    {
        Ensure();
        bool readyBefore = ReadyToDeepen(power);
        int pts = (int)MathF.Floor(secondsHeld) * (inFight ? PerSecondInFight : PerSecond) + ultimates * PerUltimate;
        string stamp = WorldState.Get(DayKey(power));
        string today = day.ToString(CultureInfo.InvariantCulture) + ":";
        int usedToday = 0;
        if (stamp.StartsWith(today)) int.TryParse(stamp[today.Length..], out usedToday);
        pts = Math.Clamp(pts, 0, Math.Max(0, CapPerDay - usedToday));
        if (pts == 0) return false;
        WorldState.Add(Prefix + power + ".use", pts);
        WorldState.Set(DayKey(power), today + (usedToday + pts).ToString(CultureInfo.InvariantCulture));
        return !readyBefore && ReadyToDeepen(power);
    }

    /// <summary>Self-test: use fills the track, deepening waits for a full track, each depth is stronger, costs more and lasts
    /// less from full energy, the day cap holds and the drain ramps. Restores what it touched.</summary>
    public static List<string> Validate()
    {
        var errs = new List<string>(Load().FindAll(e => !e.Contains("not found")));
        const string p = "pyre";
        var savedFlags = StoryFlags.All.ToList();
        try
        {
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + Prefix + p + ".");
            if (DepthOf(p).Name != "spill") errs.Add("embodiment self-test: a new power should be at Spill");
            float hold1 = SecondsFromFull(p);
            if (hold1 < 18f || hold1 > 28f) errs.Add($"embodiment self-test: Spill from full lasts {hold1:0.0}s, expected about 23");
            if (Tick(p, 10f, 1f) <= Tick(p, 0f, 1f)) errs.Add("embodiment self-test: the drain does not rise the longer it is held");
            bool filled = false;
            for (int day = 1; day <= 2 && !filled; day++) filled = Earn(p, 100f, true, 0, day);
            if (!filled || !ReadyToDeepen(p)) errs.Add("embodiment self-test: use did not fill the track for Run");
            if (!TryDeepen(p) || DepthOf(p).Name != "run") errs.Add("embodiment self-test: a full track did not deepen to Run");
            if (TryDeepen(p)) errs.Add("embodiment self-test: deepened to Flood before its track was full");
            for (int day = 3; day <= 12; day++) Earn(p, 400f, true, 2, day);
            TryDeepen(p); TryDeepen(p);
            if (DepthOf(p).Name != "brim" || NextDepth(p) != null) errs.Add($"embodiment self-test: heavy use did not reach Brim ({DepthOf(p).Name})");
            float hold4 = SecondsFromFull(p);
            if (!(hold4 < hold1) || OpenCost(p) <= Depths[0].OpenCost || BoostMult(p) <= 1f) errs.Add("embodiment self-test: Brim should be stronger and cost more");
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + Prefix + p + ".use="); StoryFlags.ClearPrefix(WorldState.ValuePrefix + DayKey(p) + "=");
            Earn(p, 1000f, true, 0, 42);
            if (Use(p) != CapPerDay) errs.Add($"embodiment self-test: the day cap did not hold ({Use(p)})");
            Earn(p, 10f, false, 0, 42);
            if (Use(p) != CapPerDay) errs.Add("embodiment self-test: earned past the cap on the same day");
            Earn(p, 10f, false, 0, 43);
            if (Use(p) != CapPerDay + 10) errs.Add("embodiment self-test: a new day did not reset the cap");
        }
        finally { StoryFlags.Load(savedFlags); }
        return errs;
    }

    static float SecondsFromFull(string power, float energy = 100f)
    {
        float t = 0f, e = energy - OpenCost(power);
        while (e > 0f && t < 600f) { e -= Tick(power, t, 0.05f); t += 0.05f; }
        return t;
    }
}
