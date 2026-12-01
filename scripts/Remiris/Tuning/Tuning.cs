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
/// File watcher reloads without restart. v6.2.7: Save → user://tuning_user.json; Export changes →
/// Documents/Remiris/tuning_exports (fallback user://tuning_exports) as changes-only JSON.
/// </summary>
public static partial class LiveTuning
{
    public const string DefaultsPath = "res://tuning/tuning_defaults.json";
    /// <summary>v6.2.7 user overrides (loads on start). Legacy user://tuning/override.json is migrated once.</summary>
    public const string OverridePath = "user://tuning_user.json";
    public const string LegacyOverridePath = "user://tuning/override.json";
    public readonly record struct Entry(string Key, string Category, string Label, string Unit, float Default, float Min, float Max, float Step, string Note = "", string WorldWing = "", bool Hidden = false);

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

    public static IEnumerable<Entry> All => Ensure().Values.Where(e => !e.Hidden).OrderBy(e => e.Category).ThenBy(e => e.Key);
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
        if (key.Contains("apex_preview")) return;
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
        RefreshApexPreviews();
        Changed?.Invoke(key, old, v, _sources[key]);
    }

    public static void SetComment(string key, string comment) { Ensure(); if (_meta.ContainsKey(key)) _comments[key] = comment ?? ""; }
    public static string Comment(string key) => _comments.GetValueOrDefault(key, "");

    public static void Reset(string key, string source = "reset", bool persistUser = true)
    {
        Ensure();
        if (!_baked.ContainsKey(key)) return;
        float old = _values[key];
        _values[key] = _baked[key];
        _comments.Remove(key);
        _sources[key] = source;
        ApplySideEffects(key, _baked[key]);
        Changed?.Invoke(key, old, _baked[key], source);
        // v6.2.7: a reset key is dropped from the saved user overrides
        if (persistUser) PersistUserOverrides();
    }

    public static void ResetCategory(string category, string source = "reset")
    {
        Ensure();
        foreach (var e in _meta.Values.Where(e => e.Category == category)) Reset(e.Key, source, persistUser: false);
        PersistUserOverrides();
    }

    public static void ResetToDefaults(string source = "reset")
    {
        Ensure();
        foreach (var k in _baked.Keys.ToList()) Reset(k, source, persistUser: false);
        PersistUserOverrides();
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
        MigrateLegacyOverrideIfNeeded();
        ApplyJsonFile(OverridePath, bake: false, source: "file");
        StampMtimes();
        _ready = true;
        RefreshApexPreviews();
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

    static void Add(string key, string cat, string label, string unit, float def, float min, float max, float step, string note = "", string wing = "", bool hidden = false)
    {
        def = Mathf.Clamp(def, min, max);
        _meta[key] = new Entry(key, cat, label, unit, def, min, max, step, note, wing, hidden);
    }

    static void RegisterBuiltins()
    {
        Add("combat.parry_window", "Combat", "Parry window (Harsh)", "s", Remiris.AI.StealthTuning.HarshParryWindow, 0.05f, 0.40f, 0.01f, "READ-ONLY owner ruling. Harsh 0.2, Easier 0.3.", "Fighting");
        Add("combat.windup_cancel_frac", "Combat", "Windup cancel fraction", "", Constants.WindupCancelFrac, 0.1f, 0.9f, 0.05f, "PROTOTYPE. Defence only. No stamina refund.");
        Add("combat.input_buffer", "Combat", "Input buffer", "s", Constants.CombatInputBuffer, 0f, 0.4f, 0.01f, "PROTOTYPE. Attack and dodge. Never parry.");
        Add("combat.hitstop_light", "Combat", "Hit-stop light", "s", Constants.HitStopLight, 0f, 0.3f, 0.01f, "PROTOTYPE. Local. Not time scale.");
        Add("combat.hitstop_heavy", "Combat", "Hit-stop heavy", "s", Constants.HitStopHeavy, 0f, 0.3f, 0.01f, "PROTOTYPE.");
        Add("combat.hitstop_parry", "Combat", "Hit-stop parry", "s", Constants.HitStopParry, 0f, 0.3f, 0.01f, "PROTOTYPE.");
        Add("combat.parry_spam_shrink", "Combat", "Parry shrink per whiff", "s", Constants.ParrySpamShrink, 0f, 0.1f, 0.005f, "PROTOTYPE.");
        Add("combat.parry_spam_floor_frac", "Combat", "Parry floor", "", Constants.ParrySpamFloor, 0.3f, 1f, 0.05f, "PROTOTYPE fraction of the base window.");
        Add("combat.parry_spam_reset", "Combat", "Parry spam reset", "s", Constants.ParrySpamReset, 0.2f, 3f, 0.1f, "PROTOTYPE.");
        Add("combat.block_stamina_per_damage", "Combat", "Block stamina per damage", "", Constants.BlockStaminaPerDamage, 0f, 2f, 0.05f, "PROTOTYPE. Existing stamina. No new bar.");
        Add("combat.guard_break_stun", "Combat", "Guard break", "s", Constants.GuardBreakStun, 0.1f, 3f, 0.05f, "PROTOTYPE.");
        Add("spirit.radius", "Powers", "Spirit radius", "m", Constants.SpiritRadius, 5f, 80f, 1f, "PROTOTYPE. [GUESS] Silent ranged gate. No attribute scaling.");
        Add("weight.overlimit_regen_mult", "Inventory", "Over-limit regen", "", Constants.WeightOverlimitRegenMult, 0f, 1f, 0.05f, "PROTOTYPE. [GUESS] Stamina regen scale at 50 kg.");
        Add("feel.budget_input_to_motion_ms.adult", "Combat", "Feel budget adult", "ms", Constants.FeelBudgetAdultMs, 16f, 200f, 1f, "PROTOTYPE.");
        Add("feel.budget_input_to_motion_ms.kid", "Combat", "Feel budget kid", "ms", Constants.FeelBudgetKidMs, 16f, 200f, 1f, "PROTOTYPE.");
        Add("combat.dodge_speed", "Combat", "Dodge speed", "m/s", Constants.DodgeSpeed, 1.0f, 20.0f, 0.1f);
        Add("combat.dodge_iframes", "Combat", "Dodge i-frames", "s", Constants.DodgeIFrames, 0.00f, 0.50f, 0.01f);
        Add("combat.dualwield_unskilled_factor", "Combat", "Unskilled dual-wield factor", "x", 1.0f, 0.30f, 1.00f, 0.05f);

        Add("lockon.range", "Lock-on", "Lock-on range", "m", Constants.LockRange, 5f, 60f, 1f);
        Add("lockon.pull", "Lock-on", "Lock-on pull (magnet)", "x", Constants.LockMagnetStrength, 0.0f, 1.0f, 0.05f);
        Add("lockon.aim_assist", "Lock-on", "Lock aim assist", "x", Constants.LockAimAssist, 0.0f, 1.0f, 0.05f);

        Add("stamina.max", "Stamina", "Max stamina", "", Constants.StaminaMax, 50f, 200f, 5f);
        Add("stamina.regen", "Stamina", "Regen per second", "/s", Constants.StaminaRegen, 5f, 60f, 1f, "", "Hub");
        Add("stamina.regen_delay", "Stamina", "Regen delay after use", "s", Constants.StaminaRegenDelay, 0.0f, 3.0f, 0.1f);

        Add("health.hurt_enter", "Health", "Hurt stoop starts", "frac", Constants.HealthHurtEnter, 0.1f, 0.8f, 0.01f, "PROTOTYPE. Posture weight begins. No health regen.");
        Add("health.hurt_exit", "Health", "Hurt stoop lets go", "frac", Constants.HealthHurtExit, 0.1f, 0.9f, 0.01f, "PROTOTYPE. Hysteresis above the enter line.");
        Add("health.down_enter", "Health", "Colour drain starts", "frac", Constants.HealthDownEnter, 0.02f, 0.5f, 0.01f, "PROTOTYPE. Grey edge. Not a flash.");
        Add("health.down_exit", "Health", "Colour drain lets go", "frac", Constants.HealthDownExit, 0.05f, 0.6f, 0.01f, "PROTOTYPE. Hysteresis.");
        Add("health.posture_blend", "Health", "Posture blend", "s", Constants.HealthPostureBlend, 0.05f, 2f, 0.05f, "PROTOTYPE. Stoop eases back.");
        Add("health.colour_restore", "Health", "Colour restore", "s", Constants.HealthColourRestore, 0.05f, 3f, 0.05f, "PROTOTYPE. Colour returns from the centre.");
        Add("health.breath_hurt", "Health", "Breath at 35%", "s", Constants.HealthBreathHurt, 0.4f, 6f, 0.1f, "PROTOTYPE. Period at the hurt gate.");
        Add("health.breath_mid", "Health", "Breath at 15%", "s", Constants.HealthBreathMid, 0.3f, 6f, 0.1f, "PROTOTYPE.");
        Add("health.breath_down", "Health", "Breath at 1 HP", "s", Constants.HealthBreathDown, 0.3f, 6f, 0.1f, "PROTOTYPE.");
        Add("health.breath_start", "Health", "Puff start size", "m", Constants.HealthBreathStart, 0.02f, 0.3f, 0.01f, "PROTOTYPE.");
        Add("health.breath_end", "Health", "Puff end size", "m", Constants.HealthBreathEnd, 0.05f, 0.8f, 0.01f, "PROTOTYPE. At 35% HP.");
        Add("health.breath_peak", "Health", "Puff peak opacity", "", Constants.HealthBreathPeak, 0.05f, 0.7f, 0.01f, "PROTOTYPE. At 35% HP. Stays under the 1 HP peak.");
        Add("health.breath_peak_down", "Health", "Puff peak at 1 HP", "", Constants.HealthBreathPeakDown, 0.05f, 0.7f, 0.01f, "PROTOTYPE. At 15% and at 1 HP. Cool tint may need this nearer 0.6.");
        Add("health.breath_forward", "Health", "Puff drift", "m/s", Constants.HealthBreathForward, 0f, 2f, 0.05f, "PROTOTYPE. At 35% HP.");
        Add("health.edge_sat_min", "Health", "Edge saturation at empty", "", Constants.HealthEdgeSatMin, 0f, 1f, 0.05f, "PROTOTYPE.");
        Add("health.edge_inner_full", "Health", "Grey edge inner at gate", "", Constants.HealthEdgeInnerFull, 0.2f, 0.9f, 0.01f, "PROTOTYPE.");
        Add("health.edge_inner_empty", "Health", "Grey edge inner at empty", "", Constants.HealthEdgeInnerEmpty, 0.1f, 0.8f, 0.01f, "PROTOTYPE.");
        Add("health.blood_grow", "Health", "Blood grow", "s", Constants.HealthBloodGrow, 0.05f, 3f, 0.05f, "PROTOTYPE. Stops when bandaged.");
        Add("health.tear_fade", "Health", "Closed wound fade", "s", Constants.HealthTearFade, 0.1f, 4f, 0.05f, "PROTOTYPE. One wound, the nearest.");
        Add("health.limp_side", "Health", "Limp side", "", Constants.HealthLimpSide, -1f, 1f, 1f, "PROTOTYPE. Look only. -1 left. Does not change speed.");
        Add("ramiri_heal.hp", "Health", "Ramiri heal", "HP", Constants.RamiriHealHp, 1f, 100f, 1f, "PROTOTYPE. One heal closes the nearest wound only.");

        Add("ai.cell_size", "AI", "Spatial cell", "m", Constants.AiCellSize, 2f, 32f, 1f, "PROTOTYPE.");
        Add("ai.attack_token_cap", "AI", "Adult attack tokens (Harsh)", "", Constants.AiAttackTokenCap, 1f, 4f, 1f, "PROTOTYPE. The kid is always 1 and is not this row.");
        Add("ai.attack_token_cap_easier", "AI", "Adult attack tokens (Easier)", "", Constants.AiAttackTokenCapEasier, 1f, 4f, 1f, "PROTOTYPE. The kid is always 1.");
        Add("ai.ring_radius", "AI", "Front arc radius", "m", Constants.AiRingRadius, 1f, 8f, 0.1f, "PROTOTYPE.");
        Add("ai.ring_arc", "AI", "Front arc", "deg", Constants.AiRingArc, 30f, 180f, 5f, "PROTOTYPE.");
        Add("ai.claim_seconds", "AI", "Claim life", "s", Constants.AiClaimSeconds, 1f, 30f, 0.5f, "PROTOTYPE.");
        Add("ai.switch_hold", "AI", "Target switch hold", "s", Constants.AiSwitchHold, 0f, 6f, 0.1f, "PROTOTYPE.");
        Add("ai.switch_margin", "AI", "Target switch margin", "", Constants.AiSwitchMargin, 0f, 1f, 0.05f, "PROTOTYPE.");
        Add("ai.struck_seconds", "AI", "Struck-by memory", "s", Constants.AiStruckSeconds, 1f, 60f, 1f, "PROTOTYPE. Not saved.");
        Add("ai.rally_radius", "AI", "Rally radius", "m", Constants.AiRallyRadius, 1f, 20f, 0.5f, "PROTOTYPE.");
        Add("ai.rally_seconds", "AI", "Rally join time", "s", Constants.AiRallySeconds, 0.2f, 8f, 0.1f, "PROTOTYPE.");
        Add("ai.rally_leave", "AI", "Rally leave distance", "m", Constants.AiRallyLeave, 4f, 40f, 1f, "PROTOTYPE.");
        Add("ai.rally_leave_time", "AI", "Rally leave time", "s", Constants.AiRallyLeaveTime, 0.5f, 20f, 0.5f, "PROTOTYPE.");
        Add("ai.lapse_stall", "AI", "Control lapse stall", "s", Constants.AiLapseStall, 0.1f, 3f, 0.05f, "PROTOTYPE. Not Frost freeze.");
        Add("ai.lapse_lost", "AI", "Control lost before lapse", "s", Constants.AiLapseLost, 0.5f, 10f, 0.1f, "PROTOTYPE.");
        Add("ai.witness_seconds", "AI", "Witnessed threat", "s", Constants.AiWitnessSeconds, 1f, 20f, 0.5f, "PROTOTYPE.");

        Add("move.walk_speed", "Movement", "Walk speed", "m/s", Constants.WalkSpeed, 1.0f, 8.0f, 0.1f);
        Add("move.run_speed", "Movement", "Run speed", "m/s", Constants.RunSpeed, 2.5f, 14.0f, 0.1f);
        Add("move.sprint_speed", "Movement", "Sprint speed", "m/s", Constants.SprintSpeed, 4.0f, 16.0f, 0.1f);
        Add("move.crouch_speed_factor", "Movement", "Crouch speed factor", "x walk", Constants.CrouchSpeedFactor, 0.2f, 1.0f, 0.05f);
        Add("move.jump_speed", "Movement", "Jump speed", "m/s", Constants.JumpSpeed, 4.0f, 16.0f, 0.1f);
        Add("jump.buffer_time", "Movement", "Jump buffer", "s", Constants.JumpBufferTime, 0f, 0.30f, 0.01f, "PROTOTYPE. A press this early still jumps on landing.");
        Add("jump.fall_gravity_mult", "Movement", "Fall gravity", "x", Constants.JumpFallGravityMult, 1f, 3f, 0.05f, "PROTOTYPE. On a long fall, once you are already dropping fast and still high. A normal jump keeps the old arc. Hold boost and coyote time stay.");
        Add("jump.fall_speed_cap", "Movement", "Fall speed cap", "m/s", Constants.JumpFallSpeedCap, 8f, 60f, 0.5f, "PROTOTYPE. Long falls stop speeding up here. A normal jump lands near 12 m/s.");
        Add("jump.kid_height", "Movement", "Kid jump height", "m", Constants.KidJumpHeight, 0.6f, 2.5f, 0.05f, "PROTOTYPE. Kid feet stay within this of the takeoff, including a held jump.");
        Add("jump.double_enabled", "Movement", "Double jump", "", Constants.JumpDoubleEnabled, 0f, 1f, 1f, "PROTOTYPE. 1 = one extra mid-air jump. Resets on landing.");
        Add("jump.double_kid_enabled", "Movement", "Kid double jump", "", Constants.JumpDoubleKidEnabled, 0f, 1f, 1f, "PROTOTYPE. 0 = the kid has no extra jump. The adult row is separate.");
        Add("jump.double_count", "Movement", "Double jump count", "", Constants.JumpDoubleCount, 0f, 3f, 1f, "PROTOTYPE. Extra jumps before the next landing.");
        Add("jump.double_velocity_mult", "Movement", "Double jump speed", "x", Constants.JumpDoubleVelocityMult, 0.2f, 1.5f, 0.05f, "PROTOTYPE. Times jump speed. The kid still cannot rise past the kid height.");
        Add("move.air_control", "Movement", "Air accel", "m/s^2", Constants.AirAccel, 0.0f, 40.0f, 0.5f);
        Add("move.ground_accel", "Movement", "Ground accel", "m/s^2", Constants.GroundAccel, 10f, 160f, 1f, "PROTOTYPE. Adult base. The kid still uses the speed multiplier.");
        Add("move.ground_decel", "Movement", "Ground stop", "m/s^2", Constants.GroundDecel, 10f, 200f, 1f, "PROTOTYPE.");
        Add("jump.hold_max", "Movement", "Jump hang", "s", Constants.JumpHoldMax, 0.05f, 1.2f, 0.01f, "PROTOTYPE. Hold boost ends here.");
        Add("move.turn_accel", "Movement", "Turn accel", "m/s^2", Constants.GroundTurnAccel, 20f, 240f, 1f, "PROTOTYPE. As-built GroundTurnAccel.");
        Add("jump.coyote_time", "Movement", "Coyote time", "s", Constants.CoyoteTime, 0f, 0.30f, 0.01f, "PROTOTYPE. As-built coyote.");
        Add("jump.hold_gravity_scale", "Movement", "Hold gravity", "x g", Constants.JumpHoldGravityScale, 0.30f, 1f, 0.05f, "PROTOTYPE. As-built hold gravity.");
        Add("move.ledge_magnet", "Movement", "Ledge magnet", "m", Constants.LedgeMagnet, 0f, 1.5f, 0.05f, "PROTOTYPE. Extra mantle reach. 0 is off.");
        Add("move.wall_forgive", "Movement", "Wall-run angle forgive", "", Constants.WallForgive, 0f, 0.4f, 0.05f, "PROTOTYPE. Added to the side-on dot limit. 0 is off.");
        Add("move.momentum_carry", "Movement", "Adult momentum carry", "", Constants.MomentumCarry, 0f, 1f, 0.05f, "PROTOTYPE. Fraction of entry speed kept. The kid is forced to 0.");
        Add("boundary.push_band", "Movement", "Boundary band", "m", Constants.BoundaryPushBand, 0.5f, 12f, 0.1f, "PROTOTYPE. Soft push, not a wall.");
        Add("boundary.push_max", "Movement", "Boundary push", "m/s^2", Constants.BoundaryPushMax, 10f, 160f, 1f, "PROTOTYPE.");
        Add("boundary.cover_height", "Movement", "Boundary cover", "m", Constants.BoundaryCoverHeight, 8f, 80f, 1f, "PROTOTYPE. Local height. Not a jump cap.");
        Add("move.kid_climb_limit", "Movement", "Kid climb limit", "m", Remiris.AI.StealthTuning.ChildLedgeReach, 0.9f, 1.5f, 0.05f, "canon 1.2 m");

        Add("wallrun.stick_time", "Wall-run", "Wall stick time", "s", Constants.WallStickTime, 0.3f, 3.0f, 0.05f, "", "Parkour");
        Add("wallrun.speed", "Wall-run", "Run-up / stick climb speed", "m/s", Constants.WallStickRunUpSpeed, 2.0f, 12.0f, 0.1f);
        Add("wallrun.slide_speed", "Wall-run", "Slide-down speed", "m/s", Constants.WallStickSlideSpeed, 0.5f, 6.0f, 0.1f);
        Add("wallrun.min_entry_speed", "Wall-run", "Min entry speed", "m/s", Constants.WallStickMinSpeed, 2.0f, 10.0f, 0.1f);
        Add("wallrun.max_height", "Wall-run", "Max run-up height", "m", Constants.WallRunUpMaxHeight, 2.0f, 10.0f, 0.5f);
        Add("wallrun.vertical_height_cap", "Wall-run", "Vertical climb cap", "m", Constants.WallRunVerticalCap, 0f, 36f, 0.5f, "PROTOTYPE. 0 is off.");
        Add("wallrun.surface_rule", "Wall-run", "Surface rule", "", Constants.WallRunSurfaceRule, 0f, 2f, 1f, "PROTOTYPE. 0 any wall, 1 rule C, 2 marked only.");
        Add("jump.apex_preview", "Movement", "Tap apex preview", "m", 2.29f, 0f, 80f, 0f, "Read-only. v^2 / 2g.");
        Add("dawnlight.apex_preview_tap", "Dawnlight", "Dawn tap apex preview", "m", 28.08f, 0f, 80f, 0f, "Read-only. (jump speed x light mult)^2 / 2g.");
        Add("dawnlight.apex_preview_held", "Dawnlight", "Dawn held apex preview", "m", 32.9f, 0f, 80f, 0f, "Read-only. Hold gravity for the hang, then full gravity.");
        Add("ai.despawn_delay", "AI", "Despawn delay", "s", Constants.AiDespawnDelay, 0f, 30f, 0.5f, "PROTOTYPE. No bystander despawn in this run.");
        Add("ai.live_brain", "AI", "Live brain", "", Constants.AiLiveBrain, 0f, 1f, 1f, "PROTOTYPE. 1 runs P0-P3 and leader orders on live enemies. 0 restores the legacy tick.");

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
        RegisterTier1();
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

    /// <summary>v6.2.7 primary export: changes-only JSON to Documents/Remiris/tuning_exports (or user://tuning_exports). Never overwrites.</summary>
    public static string ExportNotes(string sceneHint = "") => ExportChanges(sceneHint);

    /// <summary>Write changes-only JSON; return absolute path. Copies path to clipboard.</summary>
    public static string ExportChanges(string sceneHint = "")
    {
        Ensure();
        string folder = ResolveExportFolder();
        DirAccess.MakeDirRecursiveAbsolute(folder);
        string baseName = $"tuning_{GameTitle.Build}_{DateTime.Now.ToString("yyyy-MM-dd_HHmm", CultureInfo.InvariantCulture)}.json";
        string path = UniqueExportPath(folder, baseName);
        string json = BuildExportJson(sceneHint);
        System.IO.File.WriteAllText(path, json);
        LastExportPath = path; Exports++;
        DisplayServer.ClipboardSet(path);
        LastClipboard = path;
        return path;
    }

    public static string ResolveExportFolder()
    {
        try
        {
            string docs = OS.GetSystemDir(OS.SystemDir.Documents);
            if (!string.IsNullOrEmpty(docs))
            {
                string cand = System.IO.Path.Combine(docs, "Remiris", "tuning_exports");
                return cand;
            }
        }
        catch { /* fall through */ }
        return ProjectSettings.GlobalizePath("user://tuning_exports");
    }

    static string UniqueExportPath(string folder, string fileName)
    {
        string path = System.IO.Path.Combine(folder, fileName);
        if (!System.IO.File.Exists(path)) return path;
        string stem = System.IO.Path.GetFileNameWithoutExtension(fileName);
        string ext = System.IO.Path.GetExtension(fileName);
        for (int i = 2; i < 1000; i++)
        {
            string cand = System.IO.Path.Combine(folder, $"{stem}_{i}{ext}");
            if (!System.IO.File.Exists(cand)) return cand;
        }
        return System.IO.Path.Combine(folder, $"{stem}_{DateTime.Now.Ticks}{ext}");
    }

    /// <summary>Changes-only JSON: header (version, timestamp, title) + entries with key/default/value.</summary>
    public static string BuildExportJson(string sceneHint = "")
    {
        Ensure();
        var root = new Godot.Collections.Dictionary();
        var header = new Godot.Collections.Dictionary
        {
            ["version"] = GameTitle.Build,
            ["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            ["title"] = GameTitle.Name,
        };
        if (!string.IsNullOrEmpty(sceneHint)) header["scene"] = sceneHint;
        root["header"] = header;
        var changes = new Godot.Collections.Dictionary();
        foreach (var key in ChangedKeys().OrderBy(k => k))
        {
            var entry = new Godot.Collections.Dictionary
            {
                ["default"] = _baked[key],
                ["value"] = _values[key],
            };
            string note = _comments.GetValueOrDefault(key, "");
            string src = _sources.GetValueOrDefault(key, "");
            if (!string.IsNullOrEmpty(src)) entry["source"] = src;
            if (!string.IsNullOrWhiteSpace(note)) entry["comment"] = note.Trim();
            changes[key] = entry;
        }
        root["changes"] = changes;
        return Json.Stringify(root, "\t");
    }

    /// <summary>Human-readable notes (used by older tests / clipboard of deltas). Same change set as BuildExportJson.</summary>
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
        var path = ExportChanges(sceneHint);
        return path;
    }

    /// <summary>v6.2.7 Save: persist current overrides to user://tuning_user.json (loads on start).</summary>
    public static void SaveOverride() => PersistUserOverrides();

    public static void PersistUserOverrides()
    {
        Ensure();
        string absDir = System.IO.Path.GetDirectoryName(ProjectSettings.GlobalizePath(OverridePath));
        if (!string.IsNullOrEmpty(absDir)) DirAccess.MakeDirRecursiveAbsolute(absDir);
        var d = new Godot.Collections.Dictionary();
        foreach (var key in ChangedKeys()) d[key] = _values[key];
        using var f = Godot.FileAccess.Open(OverridePath, Godot.FileAccess.ModeFlags.Write);
        f.StoreString(Json.Stringify(d, "\t"));
        StampMtimes();
    }

    static void MigrateLegacyOverrideIfNeeded()
    {
        if (Godot.FileAccess.FileExists(OverridePath)) return;
        if (!Godot.FileAccess.FileExists(LegacyOverridePath)) return;
        try
        {
            using var src = Godot.FileAccess.Open(LegacyOverridePath, Godot.FileAccess.ModeFlags.Read);
            string text = src.GetAsText();
            string absDir = System.IO.Path.GetDirectoryName(ProjectSettings.GlobalizePath(OverridePath));
            if (!string.IsNullOrEmpty(absDir)) DirAccess.MakeDirRecursiveAbsolute(absDir);
            using var dst = Godot.FileAccess.Open(OverridePath, Godot.FileAccess.ModeFlags.Write);
            dst.StoreString(text);
        }
        catch { /* ignore migrate failures */ }
    }

    /// <summary>Editor-only bake helper: apply an Export changes JSON onto res://tuning/tuning_defaults.json. A running game does not write the project.</summary>
    public static string BakeExportToDefaults(string exportPath)
    {
        if (!Engine.IsEditorHint())
            return "bake skipped: editor only";
        Ensure();
        if (string.IsNullOrEmpty(exportPath) || !System.IO.File.Exists(exportPath))
            return $"bake failed: missing export '{exportPath}'";
        string raw = System.IO.File.ReadAllText(exportPath);
        var parsed = Json.ParseString(raw);
        if (parsed.VariantType != Variant.Type.Dictionary) return "bake failed: root is not an object";
        var root = parsed.AsGodotDictionary();
        if (!root.ContainsKey("changes") || root["changes"].VariantType != Variant.Type.Dictionary)
            return "bake failed: no changes object";
        var changes = root["changes"].AsGodotDictionary();

        string defaultsAbs = ProjectSettings.GlobalizePath(DefaultsPath);
        var defaults = new Godot.Collections.Dictionary();
        if (System.IO.File.Exists(defaultsAbs))
        {
            var dParsed = Json.ParseString(System.IO.File.ReadAllText(defaultsAbs));
            if (dParsed.VariantType == Variant.Type.Dictionary) defaults = dParsed.AsGodotDictionary();
        }
        int n = 0;
        foreach (var k in changes.Keys)
        {
            string key = k.AsString();
            if (!_meta.ContainsKey(key)) continue;
            var entry = changes[k];
            float v;
            if (entry.VariantType == Variant.Type.Dictionary)
            {
                var ed = entry.AsGodotDictionary();
                if (!ed.ContainsKey("value")) continue;
                v = (float)ed["value"].AsDouble();
            }
            else v = (float)entry.AsDouble();
            var e = _meta[key];
            v = Mathf.Clamp(Snap(v, e.Step), e.Min, e.Max);
            defaults[key] = v;
            _meta[key] = e with { Default = v };
            _baked[key] = v;
            _values[key] = v;
            n++;
        }
        System.IO.File.WriteAllText(defaultsAbs, Json.Stringify(defaults, "\t") + "\n");
        StampMtimes();
        return $"baked {n} keys into {DefaultsPath}";
    }

    /// <summary>Tests point this at a temp directory. Empty means the real Documents folder.</summary>
    public static string DocumentsRootOverride = "";
    public static string LastPathError { get; private set; } = "";
    public static string LastPresetError { get; private set; } = "";
    public const string TagGroupType = "f3-tag-group";
    public const string TuningPresetType = "tuning-preset";

    public static string ComposeGameFolder(string documentsDir)
    {
        if (!string.IsNullOrEmpty(DocumentsRootOverride)) return DocumentsRootOverride;
        if (string.IsNullOrWhiteSpace(documentsDir))
        {
            LastPathError = "The Documents folder was not available.";
            return ProjectSettings.GlobalizePath("user://Dawn of Romance");
        }
        LastPathError = "";
        return System.IO.Path.Combine(documentsDir, "My Games", GameTitle.Name);
    }

    public static string ResolveGameFolder()
    {
        if (!string.IsNullOrEmpty(DocumentsRootOverride)) return DocumentsRootOverride;
        string docs = "";
        try { docs = OS.GetSystemDir(OS.SystemDir.Documents) ?? ""; }
        catch (Exception ex) { LastPathError = ex.Message; docs = ""; }
        return ComposeGameFolder(docs);
    }

    public static string TagGroupFolder => System.IO.Path.Combine(ResolveGameFolder(), "F3 Tag Groups");
    public static string TuningPresetFolder => System.IO.Path.Combine(ResolveGameFolder(), "Tuning Presets");

    public static void EnsurePresetFolders()
    {
        DirAccess.MakeDirRecursiveAbsolute(TagGroupFolder);
        DirAccess.MakeDirRecursiveAbsolute(TuningPresetFolder);
        MigrateLegacyPresets();
    }

    static string LegacyPresetFolder => string.IsNullOrEmpty(LegacyPresetDirOverride)
        ? ProjectSettings.GlobalizePath("user://tuning/presets")
        : LegacyPresetDirOverride;
    public static string LegacyPresetDirOverride = "";

    static void MigrateLegacyPresets()
    {
        try
        {
            if (!System.IO.Directory.Exists(LegacyPresetFolder)) return;
            foreach (var file in System.IO.Directory.GetFiles(LegacyPresetFolder, "*.json"))
            {
                string rawName = System.IO.Path.GetFileNameWithoutExtension(file);
                if (!TryValidatePresetName(rawName, out var safe, out _)) continue;
                string dest = System.IO.Path.Combine(TuningPresetFolder, safe + ".json");
                if (System.IO.File.Exists(dest)) continue;
                var parsed = Json.ParseString(System.IO.File.ReadAllText(file));
                if (parsed.VariantType != Variant.Type.Dictionary) continue;
                var root = parsed.AsGodotDictionary();
                if (root.ContainsKey("type")) continue;
                var values = new Godot.Collections.Dictionary();
                foreach (var k in root.Keys)
                {
                    if (root[k].VariantType is Variant.Type.Float or Variant.Type.Int)
                        values[k.AsString()] = root[k];
                }
                if (values.Count == 0) continue;
                var wrapped = new Godot.Collections.Dictionary
                {
                    ["type"] = TuningPresetType,
                    ["name"] = rawName,
                    ["values"] = values,
                };
                System.IO.File.WriteAllText(dest, Json.Stringify(wrapped, "\t"));
            }
        }
        catch (Exception ex) { LastPresetError = ex.Message; }
    }

    public enum PresetSaveResult { Saved, EmptyName, InvalidName, Exists, IoError }

    public static bool TryValidatePresetName(string name, out string safe, out string error)
    {
        safe = "";
        error = "";
        if (string.IsNullOrWhiteSpace(name)) { error = "Enter a name."; return false; }
        string trimmed = name.Trim();
        if (trimmed is "." or ".." || trimmed.Contains('/') || trimmed.Contains('\\') || trimmed.Contains(".."))
        { error = "That name is not a safe file name."; return false; }
        foreach (char c in trimmed)
        {
            if (char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' or '\'') continue;
            error = "Use letters, numbers, spaces, hyphen, or underscore.";
            return false;
        }
        if (trimmed.Length > 80) { error = "That name is too long."; return false; }
        safe = trimmed;
        return true;
    }

    public static PresetSaveResult SaveTuningPresetNew(string name) => WritePresetFile(TuningPresetFolder, TuningPresetType, name, false);
    public static PresetSaveResult SaveTagGroupNew(string name, IReadOnlyCollection<string> tags) => WritePresetFile(TagGroupFolder, TagGroupType, name, true, tags);

    static PresetSaveResult WritePresetFile(string folder, string type, string name, bool tags, IReadOnlyCollection<string> tagList = null)
    {
        Ensure();
        if (!TryValidatePresetName(name, out var safe, out var error))
        {
            LastPresetError = error;
            return string.IsNullOrWhiteSpace(name) ? PresetSaveResult.EmptyName : PresetSaveResult.InvalidName;
        }
        try
        {
            DirAccess.MakeDirRecursiveAbsolute(folder);
            string path = System.IO.Path.Combine(folder, safe + ".json");
            if (System.IO.File.Exists(path)) { LastPresetError = "A preset with that name already exists."; return PresetSaveResult.Exists; }
            var root = new Godot.Collections.Dictionary { ["type"] = type, ["name"] = safe };
            if (tags)
            {
                var arr = new Godot.Collections.Array();
                foreach (var t in tagList ?? Array.Empty<string>()) arr.Add(t);
                root["tags"] = arr;
            }
            else
            {
                var values = new Godot.Collections.Dictionary();
                foreach (var e in _meta.Values) values[e.Key] = _values[e.Key];
                root["values"] = values;
            }
            System.IO.File.WriteAllText(path, Json.Stringify(root, "\t"));
            LastPreset = safe;
            LastPresetError = "";
            RememberLast(tags ? null : safe, tags ? safe : null);
            return PresetSaveResult.Saved;
        }
        catch (Exception ex) { LastPresetError = ex.Message; return PresetSaveResult.IoError; }
    }

    public static bool LoadPreset(string name) => LoadTuningPreset(name);

    public static bool LoadTuningPreset(string name)
    {
        Ensure();
        if (!TryReadPreset(TuningPresetFolder, name, TuningPresetType, out var root)) return false;
        if (!root.ContainsKey("values") || root["values"].VariantType != Variant.Type.Dictionary) { LastPresetError = "That file has no tuning values."; return false; }
        var values = root["values"].AsGodotDictionary();
        foreach (var k in values.Keys)
        {
            if (values[k].VariantType is not (Variant.Type.Float or Variant.Type.Int)) continue;
            Set(k.AsString(), (float)values[k].AsDouble(), "preset");
        }
        LastPreset = name.Trim();
        RememberLast(name.Trim(), null);
        return true;
    }

    public static bool LoadTagGroup(string name, out List<string> tags)
    {
        tags = new List<string>();
        Ensure();
        if (!TryReadPreset(TagGroupFolder, name, TagGroupType, out var root)) return false;
        if (!root.ContainsKey("tags") || root["tags"].VariantType != Variant.Type.Array) { LastPresetError = "That file has no tags."; return false; }
        foreach (var t in root["tags"].AsGodotArray())
        {
            string s = t.AsString();
            if (_meta.Values.Any(e => e.Category == s) && !tags.Contains(s)) tags.Add(s);
        }
        RememberLast(null, name.Trim());
        return true;
    }

    /// <summary>Accepts only a JSON object. Invalid text returns false and does not ask Godot to parse it (that prints an error).</summary>
    static bool TryParseJsonObject(string text, out Godot.Collections.Dictionary root)
    {
        root = null;
        if (string.IsNullOrWhiteSpace(text)) return false;
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(text);
            if (doc.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object) return false;
        }
        catch (System.Text.Json.JsonException) { return false; }
        var parsed = Json.ParseString(text);
        if (parsed.VariantType != Variant.Type.Dictionary) return false;
        root = parsed.AsGodotDictionary();
        return true;
    }

    static bool TryReadPreset(string folder, string name, string expectedType, out Godot.Collections.Dictionary root)
    {
        root = null;
        if (!TryValidatePresetName(name, out var safe, out var error)) { LastPresetError = error; return false; }
        string path = System.IO.Path.Combine(folder, safe + ".json");
        if (!System.IO.File.Exists(path)) { LastPresetError = "Preset not found."; return false; }
        try
        {
            // System.Text.Json rejects garbage without the engine error Godot's parser prints.
            if (!TryParseJsonObject(System.IO.File.ReadAllText(path), out root)) { LastPresetError = "That file is not a preset."; return false; }
            string type = root.ContainsKey("type") ? root["type"].AsString() : "";
            if (type != expectedType) { LastPresetError = "That file is a different preset type."; root = null; return false; }
            return true;
        }
        catch (Exception ex) { LastPresetError = ex.Message; return false; }
    }

    public static List<string> PresetNames() => ListTuningPresets();

    public static List<string> ListTuningPresets() => ListPresetNames(TuningPresetFolder, TuningPresetType);
    public static List<string> ListTagGroups() => ListPresetNames(TagGroupFolder, TagGroupType);

    static List<string> ListPresetNames(string folder, string expectedType)
    {
        var list = new List<string>();
        try
        {
            if (!System.IO.Directory.Exists(folder)) return list;
            foreach (var file in System.IO.Directory.GetFiles(folder, "*.json").OrderBy(f => f))
            {
                try
                {
                    if (!TryParseJsonObject(System.IO.File.ReadAllText(file), out var root)) continue;
                    if (!root.ContainsKey("type") || root["type"].AsString() != expectedType) continue;
                    string name = root.ContainsKey("name") ? root["name"].AsString() : System.IO.Path.GetFileNameWithoutExtension(file);
                    if (!string.IsNullOrWhiteSpace(name)) list.Add(name);
                }
                catch { /* skip malformed */ }
            }
        }
        catch (Exception ex) { LastPresetError = ex.Message; }
        return list;
    }

    public static void SavePreset(string name) => SaveTuningPresetNew(name);

    static string LastChoicePath => System.IO.Path.Combine(ResolveGameFolder(), "f3-last.json");
    static bool _restoredChoices;

    static void RememberLast(string tuning, string tags)
    {
        try
        {
            DirAccess.MakeDirRecursiveAbsolute(ResolveGameFolder());
            var root = new Godot.Collections.Dictionary();
            if (System.IO.File.Exists(LastChoicePath)
                && TryParseJsonObject(System.IO.File.ReadAllText(LastChoicePath), out var parsed))
                root = parsed;
            if (tuning != null) root["tuningPreset"] = tuning;
            if (tags != null) root["tagGroup"] = tags;
            System.IO.File.WriteAllText(LastChoicePath, Json.Stringify(root, "\t"));
        }
        catch (Exception ex) { LastPresetError = ex.Message; }
    }

    public static void RestoreSavedChoices(out string tuningPreset, out List<string> tags)
    {
        tuningPreset = "";
        tags = null;
        if (_restoredChoices) return;
        _restoredChoices = true;
        try
        {
            if (!System.IO.File.Exists(LastChoicePath)) return;
            if (!TryParseJsonObject(System.IO.File.ReadAllText(LastChoicePath), out var root)) return;
            if (root.ContainsKey("tuningPreset")) tuningPreset = root["tuningPreset"].AsString();
            if (root.ContainsKey("tagGroup"))
            {
                string name = root["tagGroup"].AsString();
                if (!string.IsNullOrWhiteSpace(name) && LoadTagGroup(name, out var loaded)) tags = loaded;
            }
            if (!string.IsNullOrWhiteSpace(tuningPreset)) LoadTuningPreset(tuningPreset);
        }
        catch (Exception ex) { LastPresetError = ex.Message; }
    }

    public static void ResetChoiceRestoreForTests() { _restoredChoices = false; }

    public static bool TryRegister(string key, string category, string label, string unit, float def, float min, float max, float step, out string error)
    {
        Ensure();
        error = "";
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(label))
        { error = "A tuning entry needs a key, a category, and a label."; return false; }
        if (_meta.ContainsKey(key)) { error = "That key is already registered."; return false; }
        if (min > max || step < 0f) { error = "The range or step is not usable."; return false; }
        Add(key, category, label, unit, def, min, max, step);
        var e = _meta[key];
        _baked[key] = e.Default;
        _values[key] = e.Default;
        return true;
    }

    public static bool UnregisterForTests(string key)
    {
        if (key == null || !key.StartsWith("test.")) return false;
        _meta.Remove(key); _baked.Remove(key); _values.Remove(key); _comments.Remove(key); _sources.Remove(key);
        return true;
    }

    public static string ValidateRegistry()
    {
        Ensure();
        var problems = new List<string>();
        foreach (var e in _meta.Values)
        {
            if (string.IsNullOrWhiteSpace(e.Key) || string.IsNullOrWhiteSpace(e.Category) || string.IsNullOrWhiteSpace(e.Label))
                problems.Add(e.Key + " missing text");
            if (e.Min > e.Max || e.Default < e.Min || e.Default > e.Max || e.Step < 0f)
                problems.Add(e.Key + " bad range");
        }
        return string.Join("; ", problems);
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
    public static float JumpBufferTime => Get("jump.buffer_time", Constants.JumpBufferTime);
    public static float JumpFallGravityMult => Get("jump.fall_gravity_mult", Constants.JumpFallGravityMult);
    public static float JumpFallSpeedCap => Get("jump.fall_speed_cap", Constants.JumpFallSpeedCap);
    public static float KidJumpHeight => Get("jump.kid_height", Constants.KidJumpHeight);
    public static bool JumpDoubleEnabled => Get("jump.double_enabled", Constants.JumpDoubleEnabled) >= 0.5f;
    public static bool JumpDoubleKidEnabled => Get("jump.double_kid_enabled", Constants.JumpDoubleKidEnabled) >= 0.5f;
    public static int JumpDoubleCount => Mathf.Max(0, Mathf.RoundToInt(Get("jump.double_count", Constants.JumpDoubleCount)));
    public static float JumpDoubleVelocityMult => Get("jump.double_velocity_mult", Constants.JumpDoubleVelocityMult);
    public static float AirAccel => Get("move.air_control", Constants.AirAccel);
    public static float WallStickTime => Get("wallrun.stick_time", Constants.WallStickTime);
    public static float WallStickRunUpSpeed => Get("wallrun.speed", Constants.WallStickRunUpSpeed);
    public static float WallStickSlideSpeed => Get("wallrun.slide_speed", Constants.WallStickSlideSpeed);
    public static float WallStickMinSpeed => Get("wallrun.min_entry_speed", Constants.WallStickMinSpeed);
    public static float WallRunUpMaxHeight => Get("wallrun.max_height", Constants.WallRunUpMaxHeight);
    public static float TurnAccel => Get("move.turn_accel", Constants.GroundTurnAccel);
    public static float CoyoteTime => Get("jump.coyote_time", Constants.CoyoteTime);
    public static float HoldGravityScale => Get("jump.hold_gravity_scale", Constants.JumpHoldGravityScale);
    public static float MomentumCarry => Get("move.momentum_carry", Constants.MomentumCarry);

    public static void RefreshApexPreviews()
    {
        Ensure();
        float v = JumpSpeed;
        float g = Mathf.Max(1f, Constants.Gravity);
        float tap = v * v / (2f * g);
        float dawnV = v * LightJumpMult;
        float dawnTap = dawnV * dawnV / (2f * g);
        float holdT = Get("jump.hold_max", Constants.JumpHoldMax);
        float gHold = g * Mathf.Clamp(HoldGravityScale, 0.05f, 1f);
        float vy = Mathf.Max(0f, dawnV - gHold * holdT);
        float held = dawnV * holdT - 0.5f * gHold * holdT * holdT + vy * vy / (2f * g);
        SetPreview("jump.apex_preview", tap);
        SetPreview("dawnlight.apex_preview_tap", dawnTap);
        SetPreview("dawnlight.apex_preview_held", held);
    }

    static void SetPreview(string key, float value)
    {
        if (!_values.ContainsKey(key)) return;
        _values[key] = value;
        _baked[key] = value;
    }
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
    public static float PyreDirectShare => Get("pyre.direct_share", Constants.PyreDirectShare);
    public static float PyreBurnShare => Get("pyre.burn_share", Constants.PyreBurnShare);
    public static int BurnMaxStacks => Mathf.RoundToInt(Get("pyre.burn_max_stacks", Constants.BurnMaxStacks));
    public static float CharredCooldown => Get("pyre.charred_cooldown", Constants.CharredCooldown);
    public static float ScorchRatio => Get("pyre.scorch_ratio", Constants.ScorchRatio);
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
    public static float LightstepDashMin => Get("lightstep.dash_min", Constants.TeleportMin);
    public static float LightstepDashMax => Get("lightstep.dash_max", Constants.RadiantRange);
    public static float MistRadiusMin => Get("sync.mist_radius_min", Constants.MistRadiusMin);
    public static float MistRadiusMax => Get("sync.mist_radius_max", Constants.MistRadiusMax);


    // v6.2.8 PowersTuning2 getters
    public static float StatusTickInterval => Get("power.status_tick_interval", Constants.StatusTickInterval);
    public static float EmbodiedWeaponBonus => Get("power.embodied_weapon_bonus", Constants.EmbodiedWeaponBonus);
    public static float EmbodiedSwingKnockback => Get("power.embodied_swing_knockback", Constants.EmbodiedSwingKnockback);
    public static float SprintBargeSpeed => Get("power.sprint_barge_speed", Constants.SprintBargeSpeed);
    public static float SprintBargeRadius => Get("power.sprint_barge_radius", Constants.SprintBargeRadius);
    public static float EmbodiedShockDamage => Get("power.embodied_shock_damage", Constants.EmbodiedShockDamage);
    public static float HeavyKnockbackTaken => Get("power.heavy_knockback_taken", Constants.HeavyKnockbackTaken);
    public static float PlayerPushForce => Get("power.player_push_force", Constants.PlayerPushForce);
    public static float HeavyPushMult => Get("power.heavy_push_mult", Constants.HeavyPushMult);
    public static float OilFlashSelfDamage => Get("power.oil_flash_self_damage", Constants.OilFlashSelfDamage);
    public static float EmbodiedSpeedMult => Get("power.embodied_speed_mult", Constants.EmbodiedSpeedMult);
    public static float EmbodiedJumpMult => Get("power.embodied_jump_mult", Constants.EmbodiedJumpMult);
    public static float EmbodiedDuration => Get("power.embodied_duration", Constants.EmbodiedDuration);
    public static float FloatGravityMult => Get("power.float_gravity_mult", Constants.FloatGravityMult);
    public static float FloatFallGravityMult => Get("power.float_fall_gravity_mult", Constants.FloatFallGravityMult);
    public static float FloatJumpMult => Get("power.float_jump_mult", Constants.FloatJumpMult);
    public static float OverloadDumpImpulse => Get("power.overload_dump_impulse", Constants.OverloadDumpImpulse);
    public static float WallClimbSpeed => Get("power.wall_climb_speed", Constants.WallClimbSpeed);
    public static float EmbodiedSwapOverlap => Get("power.embodied_swap_overlap", Constants.EmbodiedSwapOverlap);
    public static float EmbodiedReleaseLinger => Get("power.embodied_release_linger", Constants.EmbodiedReleaseLinger);

    public static float WetArcRangeMult => Get("aqua.wet_arc_range_mult", Constants.WetArcRangeMult);
    public static float SteamVeilRadius => Get("aqua.steam_veil_radius", Constants.SteamVeilRadius);
    public static float SteamVeilDuration => Get("aqua.steam_veil_duration", Constants.SteamVeilDuration);
    public static float SteamVeilScaldPerSec => Get("aqua.steam_veil_scald", Constants.SteamVeilScaldPerSec);
    public static float BlackIceRadius => Get("aqua.black_ice_radius", Constants.BlackIceRadius);
    public static float BlackIceDuration => Get("aqua.black_ice_duration", Constants.BlackIceDuration);
    public static float BlackIceSlowMult => Get("aqua.black_ice_slow_mult", Constants.BlackIceSlowMult);
    public static float BlackIceSlipImpulse => Get("aqua.black_ice_slip_impulse", Constants.BlackIceSlipImpulse);
    public static float BlackIceSlipEvery => Get("aqua.black_ice_slip_every", Constants.BlackIceSlipEvery);
    public static float ConductiveSurgeChainMult => Get("aqua.conductive_surge_chain_mult", Constants.ConductiveSurgeChainMult);
    public static float PrismMistRadius => Get("aqua.prism_mist_radius", Constants.PrismMistRadius);
    public static float PrismMistDuration => Get("aqua.prism_mist_duration", Constants.PrismMistDuration);
    public static float MaelstromRadius => Get("aqua.maelstrom_radius", Constants.MaelstromRadius);
    public static float MaelstromDuration => Get("aqua.maelstrom_duration", Constants.MaelstromDuration);
    public static float MaelstromPull => Get("aqua.maelstrom_pull", Constants.MaelstromPull);
    public static float BreakerWaveRadius => Get("aqua.breaker_wave_radius", Constants.BreakerWaveRadius);
    public static float BreakerWavePush => Get("aqua.breaker_wave_push", Constants.BreakerWavePush);
    public static float BreakerWaveDamage => Get("aqua.breaker_wave_damage", Constants.BreakerWaveDamage);

    public static float HeatedDuration => Get("hoarfrost.heated_duration", Constants.HeatedDuration);
    public static float SmolderDuration => Get("hoarfrost.smolder_duration", Constants.SmolderDuration);
    public static float ChilledDuration => Get("hoarfrost.chilled_duration", Constants.ChilledDuration);
    public static float FrozenDuration => Get("hoarfrost.frozen_duration", Constants.FrozenDuration);
    public static float SteamDuration => Get("hoarfrost.steam_duration", Constants.SteamDuration);
    public static float FrozenSlowMult => Get("hoarfrost.frozen_slow_mult", Constants.FrozenSlowMult);
    public static float FrozenLinearDamp => Get("hoarfrost.frozen_linear_damp", Constants.FrozenLinearDamp);

    public static float HeatAuraTick => Get("pyre.heat_aura_tick", Constants.HeatAuraTick);
    public static float HeatTrailInterval => Get("pyre.heat_trail_interval", Constants.HeatTrailInterval);
    public static float HeatTrailLife => Get("pyre.heat_trail_life", Constants.HeatTrailLife);
    public static float HeatAuraWarmRate => Get("pyre.heat_aura_warm_rate", Constants.HeatAuraWarmRate);
    public static float ExplosionPushMin => Get("pyre.explosion_push_min", Constants.ExplosionPushMin);
    public static float ExplosionPushMax => Get("pyre.explosion_push_max", Constants.ExplosionPushMax);

    public static int ArcMaxHops => Mathf.RoundToInt(Get("volt.arc_max_hops", Constants.ArcMaxHops));
    public static float StunDuration => Get("volt.stun_duration", Constants.StunDuration);

    public static float GravG => Get("draw.grav_g", Constants.GravG);
    public static float GravDuration => Get("draw.grav_duration", Constants.GravDuration);
    public static float HillOperatorTax => Get("draw.hill_operator_tax", Constants.HillOperatorTax);

    public static float FlareDuration => Get("dawnlight.flare_duration", Constants.FlareDuration);
    public static float DazzledDuration => Get("dawnlight.dazzled_duration", Constants.DazzledDuration);
    public static float RevealedDuration => Get("dawnlight.revealed_duration", Constants.RevealedDuration);
    public static float CarelessSightPenalty => Get("dawnlight.careless_sight_penalty", Constants.CarelessSightPenalty);

    public static float ShroudDuration => Get("thrum.shroud_duration", Constants.ShroudDuration);
    public static float ShroudedDuration => Get("thrum.shrouded_duration", Constants.ShroudedDuration);
    public static float BlastPushMin => Get("thrum.blast_push_min", Constants.BlastPushMin);
    public static float BlastPushMax => Get("thrum.blast_push_max", Constants.BlastPushMax);
    public static float BoundDuration => Get("thrum.bound_duration", Constants.BoundDuration);
    public static float DetunedDuration => Get("thrum.detuned_duration", Constants.DetunedDuration);
    public static float ConduitRingInterval => Get("thrum.conduit_ring_interval", Constants.ConduitRingInterval);
    public static float ConduitRingRadius => Get("thrum.conduit_ring_radius", Constants.ConduitRingRadius);
    public static float ConduitRingImpulse => Get("thrum.conduit_ring_impulse", Constants.ConduitRingImpulse);
    public static float ConduitPlayerKnockback => Get("thrum.conduit_player_knockback", Constants.ConduitPlayerKnockback);
    public static float ConduitRingDamage => Get("thrum.conduit_ring_damage", Constants.ConduitRingDamage);

    public static float MistDurationMin => Get("sync.mist_duration_min", Constants.MistDurationMin);
    public static float MistDurationMax => Get("sync.mist_duration_max", Constants.MistDurationMax);
    public static float MistVisibility => Get("sync.mist_visibility", Constants.MistVisibility);
    public static float MistSeeThrough => Get("sync.mist_see_through", Constants.MistSeeThrough);
    public static int BoltTargetsMin => Mathf.RoundToInt(Get("sync.bolt_targets_min", Constants.BoltTargetsMin));
    public static int BoltTargetsMax => Mathf.RoundToInt(Get("sync.bolt_targets_max", Constants.BoltTargetsMax));
    public static float LightningStrikeDamageMin => Get("sync.lightning_strike_damage_min", Constants.LightningStrikeDamageMin);
    public static float LightningStrikeDamageMax => Get("sync.lightning_strike_damage_max", Constants.LightningStrikeDamageMax);
    public static float LightningStrikeSplash => Get("sync.lightning_strike_splash", Constants.LightningStrikeSplash);
    public static float LightningStrikeSplashMult => Get("sync.lightning_strike_splash_mult", Constants.LightningStrikeSplashMult);
    public static float RepelImpulseMin => Get("sync.repel_impulse_min", Constants.RepelImpulseMin);
    public static float RepelImpulseMax => Get("sync.repel_impulse_max", Constants.RepelImpulseMax);

}
