using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Godot;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Tuning;

/// <summary>
/// v6.2.4 live tuning (Oriid / Duke brief + Researcher world+menu sample). One JSON registry; live Get/Set.
/// Set(key, value, source) clamps/steps, fires Changed(key, old, new, source). World stations + F2 panel subscribe.
/// File watcher reloads without restart. Export: header + only changed lines with [source] tags.
/// </summary>
public static partial class LiveTuning
{
    public const string DefaultsPath = "res://tuning/tuning_defaults.json";
    public const string OverridePath = "user://tuning/override.json";
    public readonly record struct Entry(string Key, string Category, string Label, string Unit, float Default, float Min, float Max, float Step, string Note = "", string WorldWing = "");

    static readonly Dictionary<string, Entry> _meta = new();
    static readonly Dictionary<string, float> _baked = new();
    static readonly Dictionary<string, float> _values = new();
    static readonly Dictionary<string, string> _comments = new();
    static readonly Dictionary<string, string> _sources = new();
    static bool _ready;
    static ulong _lastWatchMs, _defaultsMtime, _overrideMtime;
    static Dictionary<string, float> _slotA, _slotB;
    static bool _abOnB;

    /// <summary>key, old, new, source ("menu"|"world:fighting"|"file"|"preset"|"reset").</summary>
    public static event Action<string, float, float, string> Changed;
    public static string LastExportPath { get; private set; } = "";
    public static string LastPreset { get; private set; } = "";
    public static string LastClipboard { get; private set; } = "";
    public static string LastWing { get; private set; } = "Hub";
    public static int Sets { get; private set; }
    public static int Exports { get; private set; }
    public static int Reloads { get; private set; }
    public static bool AbOnB => _abOnB;
    /// <summary>Easy gate for Test Grounds visibility (Oriid WS-2). Default true so the sample is playable there.</summary>
    public static bool StationsVisibleInTestGrounds = true;

    public static IEnumerable<Entry> All => Ensure().Values.OrderBy(e => e.Category).ThenBy(e => e.Key);
    public static IEnumerable<string> Categories => All.Select(e => e.Category).Distinct();
    public static bool Has(string key) => Ensure().ContainsKey(key);
    public static Entry Meta(string key) => Ensure()[key];
    public static float DefaultOf(string key) { Ensure(); return _baked.GetValueOrDefault(key, 0f); }
    public static float Get(string key) { Ensure(); return _values.TryGetValue(key, out var v) ? v : _baked.GetValueOrDefault(key, 0f); }
    public static float Get(string key, float fallback) { Ensure(); return _values.TryGetValue(key, out var v) ? v : fallback; }
    public static bool IsChanged(string key) => Ensure().ContainsKey(key) && !Mathf.IsEqualApprox(_values[key], _baked[key]);
    public static IEnumerable<string> ChangedKeys() => Ensure().Keys.Where(IsChanged);
    public static string SourceOf(string key) => _sources.GetValueOrDefault(key, "");
    public static void VisitWing(string wing) { if (!string.IsNullOrEmpty(wing)) LastWing = wing; }

    public static void Set(string key, float value, string source = "menu", string comment = null)
    {
        Ensure();
        if (!_meta.TryGetValue(key, out var e)) return;
        float v = Mathf.Clamp(Snap(value, e.Step), e.Min, e.Max);
        // T5 / Powers: heavy threshold must stay above light
        if (key == "sync.heavy_threshold")
        {
            float light = Get("sync.light_threshold");
            if (v <= light) v = Snap(Mathf.Min(e.Max, light + e.Step), e.Step);
        }
        if (key == "sync.light_threshold")
        {
            float heavy = Get("sync.heavy_threshold");
            if (v >= heavy) v = Snap(Mathf.Max(e.Min, heavy - e.Step), e.Step);
        }
        float old = _values.GetValueOrDefault(key, e.Default);
        if (Mathf.IsEqualApprox(old, v) && comment == null) return;
        _values[key] = v;
        _sources[key] = source ?? "menu";
        if (comment != null) _comments[key] = comment;
        Sets++;
        ApplySideEffects(key, v);
        Changed?.Invoke(key, old, v, _sources[key]);
    }

    public static void SetComment(string key, string comment) { Ensure(); if (_meta.ContainsKey(key)) _comments[key] = comment ?? ""; }
    public static string Comment(string key) => _comments.GetValueOrDefault(key, "");

    public static void Reset(string key, string source = "reset")
    {
        Ensure();
        if (!_baked.ContainsKey(key)) return;
        float old = _values[key];
        _values[key] = _baked[key];
        _comments.Remove(key);
        _sources[key] = source;
        ApplySideEffects(key, _baked[key]);
        Changed?.Invoke(key, old, _baked[key], source);
    }

    public static void ResetCategory(string category, string source = "reset")
    {
        Ensure();
        foreach (var e in _meta.Values.Where(e => e.Category == category)) Reset(e.Key, source);
    }

    public static void ResetToDefaults(string source = "reset")
    {
        Ensure();
        foreach (var k in _baked.Keys.ToList()) Reset(k, source);
    }

    static float Snap(float v, float step) => step <= 0f ? v : Mathf.Round(v / step) * step;

    static void ApplySideEffects(string key, float v)
    {
        if (key == "time.scale") { DebugSettings.TimeScale = v; Engine.TimeScale = v; }
    }

    static Dictionary<string, Entry> Ensure()
    {
        if (_ready) return _meta;
        RegisterBuiltins();
        foreach (var e in _meta.Values) { _baked[e.Key] = e.Default; _values[e.Key] = e.Default; }
        ApplyJsonFile(DefaultsPath, bake: true, source: "file");
        ApplyJsonFile(OverridePath, bake: false, source: "file");
        StampMtimes();
        _ready = true;
        return _meta;
    }

    public static void TickWatch()
    {
        Ensure();
        ulong now = Time.GetTicksMsec();
        if (now - _lastWatchMs < 400) return;
        _lastWatchMs = now;
        ulong dm = FileMtime(DefaultsPath), om = FileMtime(OverridePath);
        if (dm == _defaultsMtime && om == _overrideMtime) return;
        _defaultsMtime = dm; _overrideMtime = om;
        foreach (var e in _meta.Values) _baked[e.Key] = e.Default;
        ApplyJsonFile(DefaultsPath, bake: true, source: "file");
        // reset values to baked then overlay override (session edits lost on file reload — brief intent for GW edits)
        foreach (var e in _meta.Values)
        {
            float old = _values[e.Key];
            _values[e.Key] = _baked[e.Key];
            if (!Mathf.IsEqualApprox(old, _baked[e.Key])) Changed?.Invoke(e.Key, old, _baked[e.Key], "file");
        }
        ApplyJsonFile(OverridePath, bake: false, source: "file");
        Reloads++;
    }

    static void StampMtimes() { _defaultsMtime = FileMtime(DefaultsPath); _overrideMtime = FileMtime(OverridePath); }
    static ulong FileMtime(string path)
    {
        try { string abs = ProjectSettings.GlobalizePath(path); return System.IO.File.Exists(abs) ? (ulong)new System.IO.FileInfo(abs).LastWriteTimeUtc.Ticks : 0UL; }
        catch { return 0; }
    }

    static void Add(string key, string cat, string label, string unit, float def, float min, float max, float step, string note = "", string wing = "")
    {
        def = Mathf.Clamp(def, min, max);
        _meta[key] = new Entry(key, cat, label, unit, def, min, max, step, note, wing);
    }

    static void RegisterBuiltins()
    {
        Add("combat.parry_window", "Combat", "Parry window (Harsh)", "s", Remiris.AI.StealthTuning.HarshParryWindow, 0.05f, 0.40f, 0.01f, "Harsh base", "Fighting");
        Add("combat.dodge_speed", "Combat", "Dodge speed", "m/s", Constants.DodgeSpeed, 1.0f, 20.0f, 0.1f);
        Add("combat.dodge_iframes", "Combat", "Dodge i-frames", "s", Constants.DodgeIFrames, 0.00f, 0.50f, 0.01f);
        Add("combat.dualwield_unskilled_factor", "Combat", "Unskilled dual-wield factor", "x", 1.0f, 0.30f, 1.00f, 0.05f);

        Add("lockon.range", "Lock-on", "Lock-on range", "m", Constants.LockRange, 5f, 60f, 1f);
        Add("lockon.pull", "Lock-on", "Lock-on pull (magnet)", "x", Constants.LockMagnetStrength, 0.0f, 1.0f, 0.05f);
        Add("lockon.aim_assist", "Lock-on", "Lock aim assist", "x", Constants.LockAimAssist, 0.0f, 1.0f, 0.05f);

        Add("stamina.max", "Stamina", "Max stamina", "", Constants.StaminaMax, 50f, 200f, 5f);
        Add("stamina.regen", "Stamina", "Regen per second", "/s", Constants.StaminaRegen, 5f, 60f, 1f, "", "Hub");
        Add("stamina.regen_delay", "Stamina", "Regen delay after use", "s", Constants.StaminaRegenDelay, 0.0f, 3.0f, 0.1f);

        Add("move.walk_speed", "Movement", "Walk speed", "m/s", Constants.WalkSpeed, 1.0f, 8.0f, 0.1f);
        Add("move.run_speed", "Movement", "Run speed", "m/s", Constants.RunSpeed, 2.5f, 14.0f, 0.1f);
        Add("move.sprint_speed", "Movement", "Sprint speed", "m/s", Constants.SprintSpeed, 4.0f, 16.0f, 0.1f);
        Add("move.crouch_speed_factor", "Movement", "Crouch speed factor", "x walk", Constants.CrouchSpeedFactor, 0.2f, 1.0f, 0.05f);
        Add("move.jump_speed", "Movement", "Jump speed", "m/s", Constants.JumpSpeed, 4.0f, 16.0f, 0.1f);
        Add("move.air_control", "Movement", "Air accel", "m/s^2", Constants.AirAccel, 0.0f, 40.0f, 0.5f);
        Add("move.kid_climb_limit", "Movement", "Kid climb limit", "m", Remiris.AI.StealthTuning.ChildLedgeReach, 0.9f, 1.5f, 0.05f, "canon 1.2 m");

        Add("wallrun.stick_time", "Wall-run", "Wall stick time", "s", Constants.WallStickTime, 0.3f, 3.0f, 0.05f, "", "Parkour");
        Add("wallrun.speed", "Wall-run", "Run-up / stick climb speed", "m/s", Constants.WallStickRunUpSpeed, 2.0f, 12.0f, 0.1f);
        Add("wallrun.slide_speed", "Wall-run", "Slide-down speed", "m/s", Constants.WallStickSlideSpeed, 0.5f, 6.0f, 0.1f);
        Add("wallrun.min_entry_speed", "Wall-run", "Min entry speed", "m/s", Constants.WallStickMinSpeed, 2.0f, 10.0f, 0.1f);
        Add("wallrun.max_height", "Wall-run", "Max run-up height", "m", Constants.WallRunUpMaxHeight, 2.0f, 10.0f, 0.5f);

        Add("env.mud_slow", "Environment", "Mud slow", "%", (1f - Constants.MudSlowMult) * 100f, 0f, 25f, 0.5f, "canon 5-10%", "Annex");
        Add("env.mud_dry_rate", "Environment", "Mud dry rate per 10 C", "/s", Constants.MudDryRatePer10C, 0.005f, 0.2f, 0.005f);
        Add("env.wet_duration", "Environment", "Wet duration", "s", Constants.WetDuration, 5f, 120f, 1f);

        Add("sync.light_dual_hold", "Syncs", "Light sync max dual-hold", "s", Constants.LightSyncMaxDualHold, 0.2f, 3.0f, 0.05f, "Oriid canon 1.0 s — LIVE light/heavy gate");
        Add("sync.light_threshold", "Syncs", "Light sync threshold", "", 0.35f, 0.0f, 1.0f, 0.05f, "0-1 stub; combat uses dual-hold seconds today");
        Add("sync.heavy_threshold", "Syncs", "Heavy sync threshold", "", 0.65f, 0.0f, 1.0f, 0.05f, "must stay above light; Powers world station", "Powers");
        Add("sync.both_hands_window", "Syncs", "Both-hands release window", "s", Remiris.Field.PolarityCaster.DualWindow, 0.02f, 0.40f, 0.01f);
        Add("sync.placeholder_heavy_scale", "Syncs", "Placeholder heavy scale", "x", Constants.PlaceholderHeavyScale, 1.0f, 3.0f, 0.1f);

        Add("ai.rock_noise_radius", "AI / Stealth", "Rock noise radius", "m", Remiris.AI.StealthTuning.RockNoiseRadius, 2f, 20f, 1f);
        Add("time.scale", "Time", "Time scale", "x", 1.0f, 0.1f, 2.0f, 0.05f);
        RegisterPowerBuiltins();
    }

    static void ApplyJsonFile(string path, bool bake, string source)
    {
        if (!Godot.FileAccess.FileExists(path)) return;
        using var f = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        var parsed = Json.ParseString(f.GetAsText());
        if (parsed.VariantType != Variant.Type.Dictionary) return;
        var root = parsed.AsGodotDictionary();
        foreach (var k in root.Keys)
        {
            string key = k.AsString();
            // accept old env.mud_slow_pct alias
            if (key == "env.mud_slow_pct") key = "env.mud_slow";
            if (!_meta.ContainsKey(key)) continue;
            float v = (float)root[k].AsDouble();
            var e = _meta[key];
            v = Mathf.Clamp(Snap(v, e.Step), e.Min, e.Max);
            if (bake) { _meta[key] = e with { Default = v }; _baked[key] = v; _values[key] = v; }
            else
            {
                float old = _values[key];
                _values[key] = v; _sources[key] = source;
                if (_ready && !Mathf.IsEqualApprox(old, v)) Changed?.Invoke(key, old, v, source);
            }
        }
    }

    public static string ExportNotes(string sceneHint = "")
    {
        Ensure();
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("user://tuning"));
        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        var path = $"user://tuning/notes_{stamp}.txt";
        var text = BuildExportText(sceneHint);
        using (var f = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Write)) f.StoreString(text);
        LastExportPath = path; Exports++;
        return path;
    }

    public static string BuildExportText(string sceneHint = "")
    {
        Ensure();
        var sb = new StringBuilder();
        string scene = string.IsNullOrEmpty(sceneHint) ? "(unknown scene)" : sceneHint;
        string preset = string.IsNullOrEmpty(LastPreset) ? "(none)" : LastPreset;
        sb.AppendLine($"# Remiris {GameTitle.Build}  scene={scene}  preset={preset}  {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine("# Only changed values. Format: key: default -> current unit [source] (comment)");
        int n = 0;
        foreach (var key in ChangedKeys().OrderBy(k => k))
        {
            var e = _meta[key];
            string note = _comments.GetValueOrDefault(key, "");
            string unit = string.IsNullOrEmpty(e.Unit) ? "" : " " + e.Unit;
            string src = _sources.GetValueOrDefault(key, "menu");
            string bracket = string.IsNullOrWhiteSpace(note) ? "" : $" ({note.Trim()})";
            sb.AppendLine($"{key}: {Fmt(_baked[key])} -> {Fmt(_values[key])}{unit} [{src}]{bracket}");
            n++;
        }
        if (n == 0) sb.AppendLine("# (no changes)");
        return sb.ToString();
    }

    public static string CopyExportToClipboard(string sceneHint = "")
    {
        var text = BuildExportText(sceneHint);
        DisplayServer.ClipboardSet(text);
        LastClipboard = text;
        return text;
    }

    public static void SaveOverride()
    {
        Ensure();
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("user://tuning"));
        var d = new Godot.Collections.Dictionary();
        foreach (var key in ChangedKeys()) d[key] = _values[key];
        using var f = Godot.FileAccess.Open(OverridePath, Godot.FileAccess.ModeFlags.Write);
        f.StoreString(Json.Stringify(d));
        StampMtimes();
    }

    public static void SavePreset(string name)
    {
        Ensure();
        if (string.IsNullOrWhiteSpace(name)) return;
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("user://tuning/presets"));
        var path = $"user://tuning/presets/{Sanitize(name)}.json";
        var d = new Godot.Collections.Dictionary();
        foreach (var e in _meta.Values) d[e.Key] = _values[e.Key];
        using var f = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Write);
        f.StoreString(Json.Stringify(d));
        LastPreset = name;
    }

    public static bool LoadPreset(string name)
    {
        Ensure();
        var path = $"user://tuning/presets/{Sanitize(name)}.json";
        if (!Godot.FileAccess.FileExists(path)) return false;
        using var f = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        var parsed = Json.ParseString(f.GetAsText());
        if (parsed.VariantType != Variant.Type.Dictionary) return false;
        var root = parsed.AsGodotDictionary();
        foreach (var k in root.Keys) Set(k.AsString(), (float)root[k].AsDouble(), "preset");
        LastPreset = name;
        return true;
    }

    public static List<string> PresetNames()
    {
        var dir = DirAccess.Open("user://tuning/presets");
        var list = new List<string>();
        if (dir == null) return list;
        dir.ListDirBegin();
        for (var n = dir.GetNext(); n != ""; n = dir.GetNext())
            if (!dir.CurrentIsDir() && n.EndsWith(".json")) list.Add(n[..^5]);
        return list;
    }

    public static void CaptureAb(bool toB)
    {
        Ensure();
        var snap = _meta.Keys.ToDictionary(k => k, k => _values[k]);
        if (toB) _slotB = snap; else _slotA = snap;
    }

    public static void ToggleAb()
    {
        Ensure();
        if (_slotA == null) CaptureAb(false);
        if (_slotB == null) { CaptureAb(true); return; }
        _abOnB = !_abOnB;
        var src = _abOnB ? _slotB : _slotA;
        foreach (var (k, v) in src) Set(k, v, "preset");
        LastPreset = _abOnB ? "B" : "A";
    }

    static string Sanitize(string name) => string.Concat(name.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'));
    static string Fmt(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    public static float WalkSpeed => Get("move.walk_speed", Constants.WalkSpeed);
    public static float RunSpeed => Get("move.run_speed", Constants.RunSpeed);
    public static float SprintSpeed => Get("move.sprint_speed", Constants.SprintSpeed);
    public static float CrouchSpeedFactor => Get("move.crouch_speed_factor", Constants.CrouchSpeedFactor);
    public static float JumpSpeed => Get("move.jump_speed", Constants.JumpSpeed);
    public static float AirAccel => Get("move.air_control", Constants.AirAccel);
    public static float WallStickTime => Get("wallrun.stick_time", Constants.WallStickTime);
    public static float WallStickRunUpSpeed => Get("wallrun.speed", Constants.WallStickRunUpSpeed);
    public static float WallStickSlideSpeed => Get("wallrun.slide_speed", Constants.WallStickSlideSpeed);
    public static float WallStickMinSpeed => Get("wallrun.min_entry_speed", Constants.WallStickMinSpeed);
    public static float WallRunUpMaxHeight => Get("wallrun.max_height", Constants.WallRunUpMaxHeight);
    public static float MudSlowMult => 1f - Get("env.mud_slow", (1f - Constants.MudSlowMult) * 100f) / 100f;
    public static float LightSyncMaxDualHold => Get("sync.light_dual_hold", Constants.LightSyncMaxDualHold);
    public static float DualWindow => Get("sync.both_hands_window", Remiris.Field.PolarityCaster.DualWindow);
    public static float LockRange => Get("lockon.range", Constants.LockRange);
    public static float LockMagnet => Get("lockon.pull", Constants.LockMagnetStrength);
    public static float LockAimAssist => Get("lockon.aim_assist", Constants.LockAimAssist);
    public static float DodgeSpeed => Get("combat.dodge_speed", Constants.DodgeSpeed);
    public static float DodgeIFrames => Get("combat.dodge_iframes", Constants.DodgeIFrames);
    public static float StaminaMax => Get("stamina.max", Constants.StaminaMax);
    public static float StaminaRegen => Get("stamina.regen", Constants.StaminaRegen);
    public static float StaminaRegenDelay => Get("stamina.regen_delay", Constants.StaminaRegenDelay);
    public static float ParryWindowHarsh => Get("combat.parry_window", Remiris.AI.StealthTuning.HarshParryWindow);
    public static float RockNoiseRadius => Get("ai.rock_noise_radius", Remiris.AI.StealthTuning.RockNoiseRadius);
    public static float KidClimbLimit => Get("move.kid_climb_limit", Remiris.AI.StealthTuning.ChildLedgeReach);
    public static float WetDuration => Get("env.wet_duration", Constants.WetDuration);
    public static float PlaceholderHeavyScale => Get("sync.placeholder_heavy_scale", Constants.PlaceholderHeavyScale);
    /// <summary>v6.2.6 Powers tab categories (Framer dress rows grouped by power).</summary>
    public static readonly string[] PowerCategories =
    {
        "Shared", "Ranges", "Aqua", "Hoarfrost", "Pyre", "Volt", "Draw", "Dawnlight", "Thrum", "Syncs"
    };
    public static bool IsPowerCategory(string cat) => System.Array.IndexOf(PowerCategories, cat) >= 0;

    public static float PolarityChargeTime => Get("power.charge_time", Constants.PolarityChargeTime);
    public static float TapPotency => Get("power.tap_potency", Constants.TapPotency);
    public static float FullPotency => Get("power.full_potency", Constants.FullPotency);
    public static float EnergyMax => Get("power.energy_max", Constants.EnergyMax);
    public static float EnergyRegen => Get("power.energy_regen", Constants.EnergyRegen);
    public static float EmbodiedEnergyCost => Get("power.embodied_cost", Constants.EmbodiedEnergyCost);
    public static float OverloadDumpRadius => Get("power.overload_dump_radius", Constants.OverloadDumpRadius);
    public static float OverloadDumpDamage => Get("power.overload_dump_damage", Constants.OverloadDumpDamage);

    public static float KineticRange => Get("range.kinetic", Constants.KineticRange);
    public static float ThermalRange => Get("range.thermal", Constants.ThermalRange);
    public static float GraviticRange => Get("range.gravitic", Constants.GraviticRange);
    public static float RadiantRange => Get("range.radiant", Constants.RadiantRange);

    public static float AquaRange => Get("aqua.range", Constants.AquaRange);
    public static float AquaSprayRadius => Get("aqua.spray_radius", Constants.AquaSprayRadius);
    public static float AquaDamageMin => Get("aqua.damage_min", Constants.AquaDamageMin);
    public static float AquaDamageMax => Get("aqua.damage_max", Constants.AquaDamageMax);
    public static float AquaPushMin => Get("aqua.push_min", Constants.AquaPushMin);
    public static float AquaPushMax => Get("aqua.push_max", Constants.AquaPushMax);

    public static float FrostDpsChilled => Get("hoarfrost.frost_dps_chilled", Constants.FrostDpsChilled);
    public static float FrostDpsFrozen => Get("hoarfrost.frost_dps_frozen", Constants.FrostDpsFrozen);
    public static int ThermalStepsMin => Mathf.RoundToInt(Get("hoarfrost.thermal_steps_min", Constants.ThermalStepsMin));
    public static int ThermalStepsMax => Mathf.RoundToInt(Get("hoarfrost.thermal_steps_max", Constants.ThermalStepsMax));

    public static float BurnDuration => Get("pyre.burn_duration", Constants.BurnDuration);
    public static float BurnDamagePerSecond => Get("pyre.burn_dps", Constants.BurnDamagePerSecond);
    public static float BurnSpreadRadius => Get("pyre.burn_spread_radius", Constants.BurnSpreadRadius);
    public static float HeatAuraRadius => Get("pyre.heat_aura_radius", Constants.HeatAuraRadius);
    public static float ExplosionRadiusMin => Get("pyre.explosion_radius_min", Constants.ExplosionRadiusMin);
    public static float ExplosionRadiusMax => Get("pyre.explosion_radius_max", Constants.ExplosionRadiusMax);
    public static float ExplosionDamageMin => Get("pyre.explosion_damage_min", Constants.ExplosionDamageMin);
    public static float ExplosionDamageMax => Get("pyre.explosion_damage_max", Constants.ExplosionDamageMax);

    public static float ShockDamageMin => Get("volt.shock_damage_min", Constants.ShockDamageMin);
    public static float ShockDamageMax => Get("volt.shock_damage_max", Constants.ShockDamageMax);
    public static int ChargeMaxStacks => Mathf.RoundToInt(Get("volt.charge_max_stacks", Constants.ChargeMaxStacks));
    public static float ChargedDuration => Get("volt.charged_duration", Constants.ChargedDuration);
    public static float SparkDamagePerStack => Get("volt.spark_dps_stack", Constants.SparkDamagePerStack);
    public static float ArcRange => Get("volt.arc_range", Constants.ArcRange);

    public static float GravMuMin => Get("draw.grav_mu_min", Constants.GravMuMin);
    public static float GravMuMax => Get("draw.grav_mu_max", Constants.GravMuMax);
    public static float GravRadius => Get("draw.grav_radius", Constants.GravRadius);
    public static float GravCoreRadius => Get("draw.grav_core_radius", Constants.GravCoreRadius);
    public static float CollapseRadiusMin => Get("draw.collapse_radius_min", Constants.CollapseRadiusMin);
    public static float CollapseRadiusMax => Get("draw.collapse_radius_max", Constants.CollapseRadiusMax);
    public static float CollapsePhaseMin => Get("draw.collapse_phase_min", Constants.CollapsePhaseMin);
    public static float CollapsePhaseMax => Get("draw.collapse_phase_max", Constants.CollapsePhaseMax);

    public static float HealMin => Get("dawnlight.heal_min", Constants.HealMin);
    public static float HealMax => Get("dawnlight.heal_max", Constants.HealMax);
    public static float HealRadius => Get("dawnlight.heal_radius", Constants.HealRadius);
    public static float FlareRadius => Get("dawnlight.flare_radius", Constants.FlareRadius);
    public static float LightSpeedMult => Get("dawnlight.light_speed_mult", Constants.LightSpeedMult);
    public static float LightJumpMult => Get("dawnlight.light_jump_mult", Constants.LightJumpMult);

    public static float ShroudRadius => Get("thrum.shroud_radius", Constants.ShroudRadius);
    public static float KineticImpulseMin => Get("thrum.kinetic_impulse_min", Constants.KineticImpulseMin);
    public static float KineticImpulseMax => Get("thrum.kinetic_impulse_max", Constants.KineticImpulseMax);
    public static float BlastDamageMin => Get("thrum.blast_damage_min", Constants.BlastDamageMin);
    public static float BlastDamageMax => Get("thrum.blast_damage_max", Constants.BlastDamageMax);

    public static float BoltDamageMin => Get("sync.bolt_damage_min", Constants.BoltDamageMin);
    public static float BoltDamageMax => Get("sync.bolt_damage_max", Constants.BoltDamageMax);
    public static float BoltChainMin => Get("sync.bolt_chain_min", Constants.BoltChainMin);
    public static float BoltChainMax => Get("sync.bolt_chain_max", Constants.BoltChainMax);
    public static float TeleportMin => Get("sync.teleport_min", Constants.TeleportMin);
    public static float MistRadiusMin => Get("sync.mist_radius_min", Constants.MistRadiusMin);
    public static float MistRadiusMax => Get("sync.mist_radius_max", Constants.MistRadiusMax);

}
