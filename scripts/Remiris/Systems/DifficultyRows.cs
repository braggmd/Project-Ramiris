using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// The data rows behind difficulty (OPTION, systems thread 12/02; data/difficulty/difficulty.json from the Difficulty and
/// accessibility doc, plus data/progression/ngplus.json scaling). StealthTuning.Difficulties stays the one table for
/// the modes; this adds the numbers the doc gives each mode (damage taken, attack tokens, ward re-form time, boss stagger,
/// blade wear, retry hints, guest xp), the New Game+ foe scaling and the co-op health multiplier.
/// Ward rules, puzzles, prices, placement, endings and rewards never change with difficulty (doc rule).
/// </summary>
public static class DifficultyRows
{
    public const string DataPath = "res://data/difficulty/difficulty.json";
    public const string NgPlusPath = "res://data/progression/ngplus.json";
    public const string RunKey = "ngplus.run";

    public sealed class Row
    {
        public string Id;
        public float ParryWindow = 0.2f, DamageTakenAdult = 1f, PostureDealt = 1f, DirectorPressure = 1f, WardReformSeconds = 7f, BossStaggerSeconds = 4f, BladeWardWear = 1f, GuestXp = 0.4f, BreakTime = 2.2f;
        public int AttackTokens = 2, RetryHintAfterDeaths = 2;
    }

    public static readonly Dictionary<string, Row> Rows = new();
    public static readonly List<(int Run, float Health, float Damage)> NgPlus = new();
    public static float CoopHealthMult = 1.6f;
    static bool _loaded;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; Rows.Clear(); NgPlus.Clear();
        if (FileAccess.FileExists(DataPath) && Json.ParseString(FileAccess.GetFileAsString(DataPath)) is var v && v.VariantType == Variant.Type.Dictionary)
        {
            var d = v.AsGodotDictionary();
            if (d.ContainsKey("rows"))
                foreach (var kv in d["rows"].AsGodotDictionary())
                {
                    var o = kv.Value.AsGodotDictionary();
                    float F(string k, float def) => o.ContainsKey(k) ? (float)o[k].AsDouble() : def;
                    var r = new Row { Id = kv.Key.AsString() };
                    r.ParryWindow = F("parryWindow", r.ParryWindow); r.DamageTakenAdult = F("damageTakenAdult", r.DamageTakenAdult);
                    r.WardReformSeconds = F("wardReformSeconds", r.WardReformSeconds); r.BossStaggerSeconds = F("bossStaggerSeconds", r.BossStaggerSeconds);
                    r.BladeWardWear = F("bladeWardWear", r.BladeWardWear); r.PostureDealt = F("postureDealt", r.PostureDealt); r.DirectorPressure = F("directorPressure", r.DirectorPressure); r.BreakTime = F("breakTime", r.BreakTime); r.GuestXp = F("guestXp", r.GuestXp);
                    r.AttackTokens = (int)F("attackTokens", r.AttackTokens); r.RetryHintAfterDeaths = (int)F("retryHintAfterDeaths", r.RetryHintAfterDeaths);
                    Rows[r.Id] = r;
                }
            if (d.ContainsKey("coopHealthMult")) CoopHealthMult = (float)d["coopHealthMult"].AsDouble();
        }
        else errs.Add($"{DataPath}: missing or not JSON");
        foreach (var def in Remiris.AI.StealthTuning.Difficulties)
        {
            if (!Rows.TryGetValue(def.Label, out var r)) { errs.Add($"{DataPath}: no row for mode {def.Label}"); continue; }
            if (Math.Abs(r.ParryWindow - def.ParryWindow) > 0.001f) errs.Add($"{DataPath}: {def.Label} parryWindow {r.ParryWindow} differs from the built (canon) {def.ParryWindow}");
        }
        if (FileAccess.FileExists(NgPlusPath) && Json.ParseString(FileAccess.GetFileAsString(NgPlusPath)) is var n && n.VariantType == Variant.Type.Dictionary)
        {
            var sc = n.AsGodotDictionary()["scaling"].AsGodotDictionary();
            foreach (var row in sc["runs"].AsGodotArray())
            {
                var o = row.AsGodotDictionary();
                NgPlus.Add((o["run"].AsInt32(), (float)o["enemyHealthPct"].AsDouble(), (float)o["enemyDamagePct"].AsDouble()));
            }
            for (int i = 1; i < NgPlus.Count; i++)
                if (NgPlus[i].Health < NgPlus[i - 1].Health || NgPlus[i].Damage < NgPlus[i - 1].Damage) errs.Add($"{NgPlusPath}: run {NgPlus[i].Run} is easier than the run before");
        }
        else errs.Add($"{NgPlusPath}: missing (New Game+ scaling off)");
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[difficulty] " + e); }

    /// <summary>The row for the current mode (StealthTuning.Mode), or a Harsh default.</summary>
    public static Row Current
    {
        get
        {
            Ensure();
            var name = Remiris.AI.StealthTuning.Diff.Label;
            return Rows.TryGetValue(name, out var r) ? r : Rows.Values.FirstOrDefault() ?? new Row { Id = "Harsh" };
        }
    }

    /// <summary>0 on a first life, 1 on the first New Game+, and so on (written by SoulSave at a rebirth).</summary>
    public static int Run => WorldState.GetInt(RunKey);

    static (float Health, float Damage) Step(int run)
    {
        Ensure();
        if (run <= 0 || NgPlus.Count == 0) return (0, 0);
        var row = NgPlus.LastOrDefault(r => r.Run <= run);
        return (row.Health, row.Damage);
    }

    /// <summary>Foe health multiplier for this run and player count (co-op x1.6 while two are in).</summary>
    public static float FoeHealthMult(int players = 1) => (1f + Step(Run).Health / 100f) * (players >= 2 ? CoopHealthMult : 1f);

    /// <summary>Foe damage multiplier (New Game+ steps x the mode's damage taken, adults only).</summary>
    public static float FoeDamageMult(bool adult = true) => (1f + Step(Run).Damage / 100f) * (adult ? Current.DamageTakenAdult : 1f);

    /// <summary>Posture your hits deal (the mode's postureDealt). Tell timing is not a mode's: see CombatAssists.TellLead.</summary>
    public static float PostureDealtMult => Current.PostureDealt;
    /// <summary>How hard the AI director pushes (raids, ambushes, fresh waves): 1 on Harsh, less on Easier.</summary>
    public static float DirectorPressure => Current.DirectorPressure;

    public static List<string> Validate()
    {
        var errs = Load();
        foreach (var r in Rows.Values)
            if (r.PostureDealt <= 0f || r.DirectorPressure <= 0f || r.DamageTakenAdult <= 0f) errs.Add($"{DataPath}: {r.Id} has a zero or negative multiplier");
        if (Rows.TryGetValue("Harsh", out var h) && Rows.TryGetValue("Easier", out var e)
            && (e.DamageTakenAdult > h.DamageTakenAdult || e.PostureDealt < h.PostureDealt || e.DirectorPressure > h.DirectorPressure || e.BreakTime < h.BreakTime))
            errs.Add($"{DataPath}: Easier should never be harder than Harsh on any row");
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.Clear();
            if (Math.Abs(FoeHealthMult() - 1f) > 0.001f) errs.Add("difficulty self-test: a first life should have no foe scaling");
            if (Math.Abs(FoeHealthMult(2) - CoopHealthMult) > 0.001f) errs.Add($"difficulty self-test: co-op health should be x{CoopHealthMult}");
            WorldState.Set(RunKey, 99);
            if (NgPlus.Count > 0 && Math.Abs(FoeHealthMult() - (1f + NgPlus[^1].Health / 100f)) > 0.001f) errs.Add("difficulty self-test: runs past the table should hold the last row");
        }
        finally { StoryFlags.Load(saved); }
        return errs;
    }
}
