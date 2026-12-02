using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// The soul save: what survives New Game+ (OPTION, systems thread 12/02; [Oriid Direct - 16:38 - 12/02/2026]: at each
/// rebirth the soul keeps everything, only the body changes; data/progression/ngplus.json "soul" and the story thread's
/// endings/new_game_plus.json "carries").
///
/// One file per profile, user://soul.json, beside the run saves and never inside one. <see cref="Capture"/> at an ending
/// writes it; <see cref="Rebirth"/> starts the next life from it. Run saves stay as they were (a finished run can be
/// reloaded). The soul is the flags under <see cref="KeepPrefixes"/>, Soul XP, carried powers, endings seen, the memory
/// of last life's major choices, half of each settled virtue habit, up to 1000 marks and one keepsake item.
/// </summary>
public static class SoulSave
{
    public static string FilePath = "user://soul.json";
    public const int Version = 1;
    public const int MarksCarryCap = 1000;
    public const float HabitCarry = 0.5f;

    /// <summary>Flag families the soul keeps: skills and their grades, upgrades (skill evolutions), affinity points, the
    /// New Game+ record itself, and the body slots (so "keep the old body" is the default).</summary>
    public static readonly string[] KeepPrefixes = { "skill.", "upgrade.", "ngplus.", WorldState.ValuePrefix + "aff.", WorldState.ValuePrefix + "player.body." };

    /// <summary>Each real ending keeps one power (ending_cycle.json, [Oriid via card - 16:35 - 12/02/2026]).</summary>
    public static readonly Dictionary<string, string> EndingPower = new()
    {
        ["ascension"] = "dawnlight",
        ["saiyas_ascension"] = "aqua",
        ["the_watch"] = "volt",
        ["the_parting"] = "hoarfrost",
        ["redemption"] = "draw",
        ["iron_seal"] = "thrum",
        ["damnation"] = "pyre",
    };

    /// <summary>The tier the player reached in a power this life. The game thread points this at its power tiers; the
    /// default reads ws.power.tier.&lt;power&gt; and falls back to 1.</summary>
    public static Func<string, int> PowerTier = p => Math.Max(1, WorldState.GetInt("power.tier." + p, 1));

    /// <summary>Soul XP lives in V6/SoulProgress (private setter). Readers and writers are hooks so the game thread can
    /// swap in a proper restore; the default writer uses reflection.</summary>
    public static Func<float> GetXp = () => Remiris.Skills.SoulProgress.Xp;
    public static Action<float> SetXp = xp =>
        typeof(Remiris.Skills.SoulProgress).GetProperty("Xp")?.SetValue(null, xp);

    public sealed class Soul
    {
        public int Version = SoulSave.Version, Run;
        public float Xp;
        public List<string> Flags = new();
        public Dictionary<string, int> Carried = new();
        public List<string> EndingsSeen = new();
        public Dictionary<string, string> Memory = new();
        public Dictionary<string, float> Habits = new();
        public int Marks;
        public string Keepsake = "";
    }

    public static bool Exists => FileAccess.FileExists(FilePath);

    public static Soul Read()
    {
        if (!Exists) return null;
        var v = FlagRegistry.ParseLenient(FileAccess.GetFileAsString(FilePath));
        if (v.VariantType != Variant.Type.Dictionary && FileAccess.FileExists(FilePath + ".bak"))
        {
            GD.PushWarning("[soul] soul.json unreadable; using the copy from the write before");
            v = FlagRegistry.ParseLenient(FileAccess.GetFileAsString(FilePath + ".bak"));
        }
        if (v.VariantType != Variant.Type.Dictionary) { GD.PushWarning("[soul] soul.json unreadable"); return null; }
        var d = v.AsGodotDictionary();
        var s = new Soul
        {
            Version = d.ContainsKey("version") ? d["version"].AsInt32() : 0,
            Run = d.ContainsKey("run") ? d["run"].AsInt32() : 0,
            Xp = d.ContainsKey("xp") ? (float)d["xp"].AsDouble() : 0f,
            Marks = d.ContainsKey("marks") ? d["marks"].AsInt32() : 0,
            Keepsake = d.ContainsKey("keepsake") ? d["keepsake"].AsString() : "",
        };
        if (d.ContainsKey("flags")) s.Flags = d["flags"].AsGodotArray().Select(x => x.AsString()).ToList();
        if (d.ContainsKey("endingsSeen")) s.EndingsSeen = d["endingsSeen"].AsGodotArray().Select(x => x.AsString()).ToList();
        if (d.ContainsKey("carried")) foreach (var kv in d["carried"].AsGodotDictionary()) s.Carried[kv.Key.AsString()] = kv.Value.AsInt32();
        if (d.ContainsKey("memory")) foreach (var kv in d["memory"].AsGodotDictionary()) s.Memory[kv.Key.AsString()] = kv.Value.AsString();
        if (d.ContainsKey("habits")) foreach (var kv in d["habits"].AsGodotDictionary()) s.Habits[kv.Key.AsString()] = (float)kv.Value.AsDouble();
        return s;
    }

    static void Write(Soul s)
    {
        var carried = new Godot.Collections.Dictionary(); foreach (var kv in s.Carried) carried[kv.Key] = kv.Value;
        var memory = new Godot.Collections.Dictionary(); foreach (var kv in s.Memory) memory[kv.Key] = kv.Value;
        var habits = new Godot.Collections.Dictionary(); foreach (var kv in s.Habits) habits[kv.Key] = kv.Value;
        var d = new Godot.Collections.Dictionary
        {
            ["version"] = s.Version,
            ["run"] = s.Run,
            ["xp"] = s.Xp,
            ["marks"] = s.Marks,
            ["keepsake"] = s.Keepsake,
            ["flags"] = new Godot.Collections.Array(s.Flags.Select(f => (Variant)f)),
            ["endingsSeen"] = new Godot.Collections.Array(s.EndingsSeen.Select(f => (Variant)f)),
            ["carried"] = carried,
            ["memory"] = memory,
            ["habits"] = habits,
        };
        int slash = FilePath.LastIndexOf('/');
        if (slash > "user://".Length) DirAccess.MakeDirRecursiveAbsolute(FilePath[..slash]);
        // .tmp then move, keeping a .bak: the soul is every life's work, so it is never half-written (settings and saves audit)
        if (!Remiris.Core.SaveSystem.WriteSafely(FilePath, Json.Stringify(d, "  "))) GD.PushWarning($"[soul] cannot write {FilePath}");
    }

    /// <summary>The player picks one item from the pack to carry into the next life (any kind).</summary>
    public static void SetKeepsake(string itemId) => WorldState.Set("ngplus.keepsake", itemId ?? "");

    /// <summary>Call when an ending plays (any ending, the Unmaking and Damnation included). Merges this life into the soul
    /// file: endings seen, the ending's power at the highest tier reached, kept flags, XP, memory, habits, marks, keepsake.
    /// A finished run's own save is not touched.</summary>
    public static Soul Capture(string endingId)
    {
        var s = Read() ?? new Soul();
        s.Version = Version;
        s.Run = Math.Max(s.Run, DifficultyRows.Run);
        if (!string.IsNullOrEmpty(endingId) && !s.EndingsSeen.Contains(endingId)) s.EndingsSeen.Add(endingId);
        StoryFlags.Set("ngplus.seen." + endingId);
        if (endingId != null && EndingPower.TryGetValue(endingId, out var power))
            s.Carried[power] = Math.Max(s.Carried.TryGetValue(power, out var t) ? t : 0, PowerTier(power));
        foreach (var kv in s.Carried.ToList())
            if (Carries(kv.Key)) s.Carried[kv.Key] = Math.Max(kv.Value, PowerTier(kv.Key));   // a carried power grew this life
        s.Flags = StoryFlags.All.Where(f => KeepPrefixes.Any(f.StartsWith)).Where(f => !f.StartsWith(WorldState.ValuePrefix + DifficultyRows.RunKey + "=")).ToList();
        s.Xp = Math.Max(s.Xp, GetXp());
        s.Memory.Clear();
        foreach (var c in HeartBands.Choices) { var road = HeartBands.Picked(c.Id); if (road != null) s.Memory[c.Id] = road; }
        s.Habits.Clear();
        foreach (var p in Virtues.Powers) s.Habits[p] = Virtues.Settled(p) * HabitCarry;
        s.Marks = Math.Min(Purse.Marks, MarksCarryCap);
        s.Keepsake = WorldState.Get("ngplus.keepsake");
        Write(s);
        return s;
    }

    /// <summary>Starts the next life: the world's flags are cleared and the soul is laid back in. Call after the new run's
    /// fresh flag state is set up and before the Prologue. Returns the new run number (1 = first New Game+).</summary>
    public static int Rebirth()
    {
        var s = Read();
        if (s == null) { GD.PushWarning("[soul] no soul.json: nothing to be reborn from"); return 0; }
        s.Run += 1;
        StoryFlags.Clear();
        foreach (var f in s.Flags) StoryFlags.Set(f);
        WorldState.Set(DifficultyRows.RunKey, s.Run);
        foreach (var e in s.EndingsSeen) StoryFlags.Set("ngplus.seen." + e);
        foreach (var kv in s.Carried) { StoryFlags.Set("ngplus.carried." + kv.Key); WorldState.Set("power.tier." + kv.Key, kv.Value); }
        foreach (var kv in s.Memory) StoryFlags.Set($"ngplus.memory.{kv.Key}={kv.Value}");
        foreach (var kv in s.Habits) WorldState.Set($"virtue.{kv.Key}.settled", Mathf.RoundToInt(kv.Value * 10f));
        if (s.Marks > 0) WorldState.Set(Purse.MoneyKey, s.Marks);
        if (!string.IsNullOrEmpty(s.Keepsake)) Items.Give(s.Keepsake);
        SetXp?.Invoke(s.Xp);
        Write(s);
        Remiris.Playtest.PlaytestLog.Ev("ngplus.rebirth", ("run", s.Run), ("carried", s.Carried.Count), ("endings", s.EndingsSeen.Count));
        return s.Run;
    }

    public static bool Carries(string power) => StoryFlags.Has("ngplus.carried." + power);

    public static List<string> Validate()
    {
        var errs = new List<string>();
        var saved = StoryFlags.All.ToList();
        var path = FilePath;
        var tier = PowerTier;
        var getXp = GetXp; var setXp = SetXp;
        float xp = 0;
        try
        {
            FilePath = "user://selftest/soul_selftest.json";
            if (FileAccess.FileExists(FilePath)) DirAccess.RemoveAbsolute(FilePath);
            GetXp = () => 420f; SetXp = v => xp = v;
            PowerTier = p => p == "pyre" ? 4 : 1;
            StoryFlags.Clear();
            StoryFlags.Set("skill.blade.2");
            StoryFlags.Set("quest.any.step");
            WorldState.Set("player.body.height", "1.04");
            WorldState.Set(Purse.MoneyKey, 2500);
            var key = Items.Defs.Keys.FirstOrDefault();
            if (key != null) SetKeepsake(key);
            var first = HeartBands.Choices.FirstOrDefault(c => c.Options.ContainsKey("good"));
            if (first != null) HeartBands.Pick(first.Id, "good");
            Capture("damnation");
            int run = Rebirth();
            if (run != 1 || DifficultyRows.Run != 1) errs.Add($"soul self-test: the first rebirth should be run 1, got {run}");
            if (!StoryFlags.Has("skill.blade.2")) errs.Add("soul self-test: a skill did not survive the rebirth");
            if (StoryFlags.Has("quest.any.step")) errs.Add("soul self-test: quest progress survived the rebirth");
            if (WorldState.Get("player.body.height") != "1.04") errs.Add("soul self-test: the body was not kept by default");
            if (!Carries("pyre") || WorldState.GetInt("power.tier.pyre") != 4) errs.Add("soul self-test: Damnation should carry Pyre at the tier reached (4)");
            if (!StoryFlags.Has("ngplus.seen.damnation")) errs.Add("soul self-test: the ending seen was lost");
            if (Purse.Marks != MarksCarryCap) errs.Add($"soul self-test: marks should carry up to {MarksCarryCap}, got {Purse.Marks}");
            if (key != null && !Items.Has(key)) errs.Add("soul self-test: the keepsake did not come through");
            if (first != null && !StoryFlags.Has($"ngplus.memory.{first.Id}=good")) errs.Add("soul self-test: last life's major choice is not in memory");
            if (first != null && HeartBands.Picked(first.Id) != null) errs.Add("soul self-test: the Heart pick itself survived (it should reset)");
            if (Math.Abs(xp - 420f) > 0.01f) errs.Add("soul self-test: Soul XP was not restored");
            Capture("ascension");
            var s = Read();
            if (s == null || !s.Carried.ContainsKey("pyre") || !s.Carried.ContainsKey("dawnlight") || s.EndingsSeen.Count != 2) errs.Add("soul self-test: a second ending should add to the soul, not replace it");
            DirAccess.RemoveAbsolute(FilePath);
        }
        finally
        {
            FilePath = path; PowerTier = tier; GetXp = getXp; SetXp = setXp;
            StoryFlags.Load(saved); HeartBands.Refresh();
        }
        return errs;
    }
}
