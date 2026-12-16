using System;
using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.Core;

/// <summary>
/// v9 combat round 5: the combat side of Combat difficulty and accessibility v1 (vault Claude/systems/
/// Combat_difficulty_and_accessibility_v1_OPTION.md). Assists are opt-in, off by default, and never win a fight.
/// Settings text: data/text/options_combat.json (menu wiring is the build thread's). Saved in section "combat_assists".
///   TimingWindow  0 Normal, 1 Wider (+0.05 s), 2 Widest (+0.10 s): parry and the dodge's safe time together
///   TellLead      0 Normal, 1 Longer (x1.15), 2 Longest (x1.30): every windup before a strike, never the strike
///   InputBuffer   0 Short 0.10 s, 1 Normal (built), 2 Long 0.25 s: attack and dodge only, a parry never queues
///   SlowOnPerilous  half speed for 0.3 s of real time when a perilous windup starts (both co-op players)
///   ColourSet     0 Default (amber / crimson), 1 Red-green (amber / magenta), 2 Blue-yellow (cream / crimson), 3 Single shade
///   TellSize      0 Normal, 1 Large x1.4, 2 Largest x1.8;  TellRumble: one pulse when a perilous strike starts
///   Hold or toggle per input (guard is GameOptions.HoldBlock; sprint, aim, crouch are AccessOptions); every toggle drops
///   on a knockdown, a grab or a cutscene.
/// </summary>
public static class CombatAssists
{
    public const string Section = "combat_assists";
    public static int TimingWindow, TellLead, InputBuffer = 1, ColourSet, TellSize, OffscreenTells = 2;   // fightfeel 12/16: All by default now that the marks draw (was Perilous only, with nothing drawn)
    public static bool SlowOnPerilous, TellRumble, RepeatString;
    /// <summary>Tell sounds volume, 0 to 1.5 (the enemy_tell and perilous warning tones only).</summary>
    public static float TellSounds = 1f;
    /// <summary>Talk in fights: 0 All (today's game), 1 Fewer (foe and companion barks spaced 2.5x), 2 Story only (Keeper lines).</summary>
    public static int FightChatter;
    /// <summary>Camera follow: 0 Off, 1 Gentle, 2 Strong. In a fight without lock-on, the view turns toward the nearest foe
    /// that has gone out of view (the look stick still adds on top).</summary>
    public static int CameraFollow;
    /// <summary>Power aim assist (12/04): 0 Off, 1 Gentle, 2 Strong. A cast aimed near a foe bends onto them (PolarityCaster).</summary>
    public static int PowerAim = 1;   // playtest 12/10 (Oriid): a very light pull onto foes by default
    /// <summary>Simple controls (12/04, the lighter input mode): holding attack runs the string, the last step weaves the
    /// other hand's power by itself, and the nearest foe is locked when a fight starts. Turns on Gentle power aim too.</summary>
    public static bool SimpleControls;
    public static bool RepeatOn => RepeatString || SimpleControls;
    public static int PowerAimNow => SimpleControls ? Math.Max(PowerAim, 2) : PowerAim;
    public static float PowerAimCone => PowerAimNow switch { 3 => Constants.PowerAimConeStrong, 2 => Constants.PowerAimConeGentle, 1 => Constants.PowerAimConeFaint, _ => 0f };
    public static int PowerAimBends;
    public static readonly string[] PowerAimLevels = { "Off", "Faint", "Gentle", "Strong" };
    public static readonly string[] TellSoundIds = { "enemy_tell", "perilous_horn" };
    public static float ChatterGapMult => FightChatter == 1 ? 2.5f : 1f;
    public static readonly string[] ColourSets = { "Default", "Red-green", "Blue-yellow", "Single shade" };
    /// <summary>Inputs with a hold-or-toggle choice; true = toggle. Guard reads GameOptions.HoldBlock.</summary>
    public static readonly Dictionary<string, bool> Toggles = new()
    {
        ["heavy_charge"] = false, ["embodiment"] = true, ["lock_on"] = true,
    };

    public static float ParryBonus => Math.Clamp(TimingWindow, 0, 2) * Constants.AssistTimingStep;
    public static float DodgeBonus => ParryBonus;
    public static float LeadMult => 1f + Math.Clamp(TellLead, 0, 2) * Constants.AssistLeadStep;
    public static float Buffer(float built) => InputBuffer switch { 0 => Constants.AssistBufferShort, 2 => Constants.AssistBufferLong, _ => built };
    public static float TellScale => TellSize switch { 1 => 1.4f, 2 => 1.8f, _ => 1f };
    public static bool GuardToggle => !GameOptions.HoldBlock;
    public static bool IsToggle(string input) => input switch
    {
        "guard" => GuardToggle,
        "wheel" => !GameOptions.HoldWheels,
        "sprint" => AccessOptions.ToggleSprint,
        "aim" => AccessOptions.ToggleAim,
        "crouch" => AccessOptions.ToggleCrouch,
        "embodiment" => GameSettings.EmbodiedMode == ActivationMode.Toggle,   // 12/04: the embodiment row sets the game's own mode
        _ => Toggles.TryGetValue(input, out var t) && t,
    };

    /// <summary>The tell colours of the current set (ordinary, perilous). Shape and sound carry the meaning first.</summary>
    /// <summary>12/04: the tell set in force. The COMBAT tab's own choice wins; left on Default, the ACCESS tab's colour
    /// filter picks one (red-weak and green-weak to Red-green, blue-weak to Blue-yellow), so one setting covers both.</summary>
    public static int EffectiveSet => ColourSet != 0 ? ColourSet : AccessOptions.ColourMode switch { 1 or 2 => 1, 3 => 2, _ => 0 };
    public static Color Ordinary => EffectiveSet switch
    {
        2 => new Color("f4e6c4"), 3 => Colors.White, _ => new Color("f5d76e"),
    };
    public static Color Perilous => EffectiveSet switch
    {
        1 => new Color("a3147e"), 3 => new Color("1a1a1a"), _ => new Color("b0182c"),
    };
    public static readonly Color Rim = Colors.White;

    /// <summary>Every toggled input lets go (a knockdown, a grab, a cutscene). Listeners clear their latched state.</summary>
    public static event Action DropToggles;
    public static int Drops { get; private set; }
    public static void Drop() { Drops++; DropToggles?.Invoke(); }

    public static int Slows { get; private set; }
    public static int Rumbles { get; private set; }
    /// <summary>A perilous windup started (EnemyMoves): the slow-time and rumble assists.</summary>
    public static void PerilousStarted(Node from)
    {
        if (TellRumble) { Rumbles++; foreach (var pad in Input.GetConnectedJoypads()) Input.StartJoyVibration(pad, 0.4f, 0.7f, 0.15f); }
        if (!SlowOnPerilous || from == null || !from.IsInsideTree() || Engine.TimeScale < 0.99) return;
        Slows++;
        // rides the hit-stop clock (real time, ignores the time scale), so the player's time-scale guard leaves it be
        Remiris.Feedback.WorldFreeze.Trigger(from.GetTree(), Constants.AssistPerilSlowSeconds, Constants.AssistPerilSlow);
    }

    public static void ResetDefaults()
    {
        TimingWindow = TellLead = ColourSet = TellSize = 0; InputBuffer = 1; OffscreenTells = 2;
        SlowOnPerilous = TellRumble = RepeatString = false;
        TellSounds = 1f; FightChatter = 0; CameraFollow = 0; PowerAim = 1; SimpleControls = false; Remiris.Field.FriendlyFire.On = true;
        Toggles["heavy_charge"] = false; Toggles["embodiment"] = true; Toggles["lock_on"] = true;
    }

    public static void Write(ConfigFile cfg)
    {
        void S(string k, Variant v) => cfg.SetValue(Section, k, v);
        S("timing_window", TimingWindow); S("tell_lead", TellLead); S("input_buffer", InputBuffer); S("colour_set", ColourSet);
        S("tell_size", TellSize); S("offscreen_tells", OffscreenTells); S("slow_on_perilous", SlowOnPerilous); S("tell_rumble", TellRumble);
        S("repeat_string", RepeatString); S("tell_sounds", TellSounds); S("fight_chatter", FightChatter); S("camera_follow", CameraFollow);
        S("power_aim2", PowerAim); S("simple_controls", SimpleControls); S("friendly_fire", Remiris.Field.FriendlyFire.On);
        foreach (var kv in Toggles) S("toggle_" + kv.Key, kv.Value);
    }

    public static void Read(ConfigFile cfg)
    {
        int I(string k, int def, int max) => cfg.HasSectionKey(Section, k) ? Math.Clamp(cfg.GetValue(Section, k).AsInt32(), 0, max) : def;
        bool B(string k, bool def) => cfg.HasSectionKey(Section, k) ? cfg.GetValue(Section, k).AsBool() : def;
        TimingWindow = I("timing_window", 0, 2); TellLead = I("tell_lead", 0, 2); InputBuffer = I("input_buffer", 1, 2);
        ColourSet = I("colour_set", 0, 3); TellSize = I("tell_size", 0, 2); OffscreenTells = I("offscreen_tells", 2, 2);
        SlowOnPerilous = B("slow_on_perilous", false); TellRumble = B("tell_rumble", false); RepeatString = B("repeat_string", false);
        TellSounds = cfg.HasSectionKey(Section, "tell_sounds") ? Math.Clamp((float)cfg.GetValue(Section, "tell_sounds").AsDouble(), 0f, 1.5f) : 1f;
        FightChatter = I("fight_chatter", 0, 2); CameraFollow = I("camera_follow", 0, 2);
        PowerAim = I("power_aim2", 1, 3); SimpleControls = B("simple_controls", false); Remiris.Field.FriendlyFire.On = B("friendly_fire", true);
        foreach (var k in new List<string>(Toggles.Keys)) Toggles[k] = B("toggle_" + k, Toggles[k]);
    }
}
