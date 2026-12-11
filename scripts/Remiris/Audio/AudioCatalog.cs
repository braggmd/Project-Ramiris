using System.Collections.Generic;

namespace Remiris.Audio;

public enum Wave { Sine, Square, Saw, Noise }

/// <summary>One placeholder sound: a generated tone with a pitch sweep and an attack / exponential-decay envelope.</summary>
public readonly record struct ToneSpec(Wave Wave, float FreqStart, float FreqEnd, float Duration, float VolumeDb,
    float Attack = 0.005f, float Decay = 6f, float NoiseMix = 0f, bool Positional = false, string Note = "", string Bus = "Effects");

/// <summary>
/// THE audio hook catalog. Every gameplay sound goes through an id here; swap a ToneSpec for a real AudioStream later
/// without touching call sites. ALL entries are PROTOTYPE generated tones (no audio direction in the docs yet).
/// </summary>
public static class AudioCatalog
{
    public const bool Prototype = true;

    public static readonly Dictionary<string, ToneSpec> Tones = new()
    {
        // melee
        ["swing"] = new(Wave.Noise, 0, 0, 0.14f, -22f, 0.02f, 12f, Note: "whoosh"),
        ["hit_slash"] = new(Wave.Saw, 900, 420, 0.10f, -14f, Decay: 14f, NoiseMix: 0.35f, Positional: true),
        ["hit_pierce"] = new(Wave.Square, 1500, 1100, 0.07f, -18f, Decay: 22f, NoiseMix: 0.15f, Positional: true),
        ["hit_jab"] = new(Wave.Sine, 760, 600, 0.06f, -16f, Decay: 24f, NoiseMix: 0.2f, Positional: true),
        ["child_hit"] = new(Wave.Saw, 520, 260, 0.16f, -14f, Decay: 10f, NoiseMix: 0.3f, Note: "v5.3 Festival run: the child takes a hit"),
        ["hit_blunt"] = new(Wave.Sine, 140, 60, 0.24f, -10f, Decay: 9f, NoiseMix: 0.45f, Positional: true),
        ["hit_unarmed"] = new(Wave.Sine, 220, 160, 0.08f, -16f, Decay: 20f, NoiseMix: 0.3f, Positional: true),
        ["hit_heavy"] = new(Wave.Sine, 70, 38, 0.32f, -8f, Decay: 6f, NoiseMix: 0.2f, Note: "layered under heavy hits"),
        ["break_creak"] = new(Wave.Sine, 90, 48, 0.45f, -8f, Decay: 4f, NoiseMix: 0.55f, Positional: true, Note: "PROTOTYPE span telegraph. A low strain, not a recorded creak."),
        ["player_hurt"] = new(Wave.Saw, 180, 120, 0.15f, -14f, Decay: 10f),
        // polarity casts (pitch/colour per axis)
        ["cast_kinetic"] = new(Wave.Sine, 300, 620, 0.16f, -14f, Decay: 10f, NoiseMix: 0.25f),
        ["cast_thermal"] = new(Wave.Saw, 180, 240, 0.26f, -18f, Decay: 7f, NoiseMix: 0.5f),
        ["cast_electrostatic"] = new(Wave.Square, 1800, 900, 0.13f, -20f, Decay: 14f, NoiseMix: 0.4f),
        ["cast_gravitational"] = new(Wave.Sine, 95, 48, 0.38f, -10f, Decay: 5f),
        ["cast_luminous"] = new(Wave.Sine, 1180, 1640, 0.26f, -20f, 0.03f, 6f),
        ["cast_resonant"] = new(Wave.Sine, 58, 74, 0.7f, -10f, Decay: 2.5f, NoiseMix: 0.05f, Note: "deep hum: Thrum is gravity heard as a hum (Oriid card 12/11); rises where Draw's falls"),
        ["thrum_wave"] = new(Wave.Sine, 66, 44, 0.9f, -8f, Decay: 2.2f, NoiseMix: 0.15f, Positional: true, Note: "the strong Thrum push: a low hum that drops as the wave goes out"),
        ["cast_aqua"] = new(Wave.Sine, 520, 260, 0.30f, -16f, Decay: 6f, NoiseMix: 0.6f),   // v6 Aqua spray (PROTOTYPE)
        ["cast_refused"] = new(Wave.Square, 160, 140, 0.11f, -20f, Decay: 12f),
        ["conduit_ring"] = new(Wave.Sine, 523, 523, 0.8f, -14f, Decay: 3.5f, Positional: true, Note: "bell"),
        // overload telegraph
        ["overload_warning"] = new(Wave.Sine, 660, 660, 0.16f, -14f, Decay: 10f),
        ["overload_critical"] = new(Wave.Square, 880, 820, 0.14f, -16f, Decay: 10f),
        ["overload_exploding"] = new(Wave.Noise, 0, 0, 0.6f, -6f, 0.0f, 4f),
        // UI / inventory
        ["ui_open"] = new(Wave.Sine, 520, 700, 0.07f, -22f, Decay: 20f, Bus: "Interface"),
        ["ui_close"] = new(Wave.Sine, 700, 520, 0.07f, -22f, Decay: 20f, Bus: "Interface"),
        ["equip"] = new(Wave.Square, 300, 300, 0.06f, -22f, Decay: 25f, NoiseMix: 0.3f),
        ["consume"] = new(Wave.Sine, 400, 800, 0.18f, -20f, Decay: 8f),
        ["polarity_select"] = new(Wave.Sine, 880, 880, 0.04f, -24f, Decay: 30f),
        ["toggle"] = new(Wave.Sine, 600, 600, 0.05f, -22f, Decay: 25f, Bus: "Interface"),
        // ---- v5.5 Festival run (all PROTOTYPE synthesized placeholders)
        ["spotted_sting"] = new(Wave.Saw, 220, 880, 0.45f, -10f, 0.01f, 4f, NoiseMix: 0.15f, Note: "a Thrall spotted the kid"),
        ["heartbeat"] = new(Wave.Sine, 62, 42, 0.2f, -8f, 0.005f, 14f, Note: "speeds up as the pursuer closes / at low hits"),
        ["thrall_growl"] = new(Wave.Saw, 95, 70, 0.7f, -12f, 0.05f, 3.5f, NoiseMix: 0.55f, Positional: true, Note: "Thrall starts a chase"),
        ["thrall_snarl"] = new(Wave.Saw, 160, 110, 0.3f, -12f, 0.01f, 7f, NoiseMix: 0.6f, Positional: true, Note: "lunge windup"),
        ["hulk_roar"] = new(Wave.Saw, 70, 40, 0.9f, -6f, 0.04f, 2.5f, NoiseMix: 0.5f, Positional: true, Note: "Hulk chase / windup"),
        ["thrall_step"] = new(Wave.Noise, 0, 0, 0.07f, -20f, 0.003f, 30f, Positional: true, Note: "wet hoof step"),
        // combat 12/04 (playtest r5: these played with no entry): synth stand-ins until the WAV loader
        ["hulk_scrape"] = new(Wave.Noise, 0, 0, 0.45f, -12f, 0.05f, 5f, Positional: true, Note: "a Hulk's glove scrapes stone before its charge"),
        ["hulk_fingers_crack"] = new(Wave.Noise, 0, 0, 0.14f, -14f, 0.0f, 18f, Positional: true, Note: "an empty-hand Hulk cracks its fingers"),
        ["hulk_claw_clack"] = new(Wave.Square, 1400, 900, 0.1f, -16f, Decay: 20f, NoiseMix: 0.6f, Positional: true, Note: "a claw-hand Hulk clacks its claw"),
        ["hulk_shield_scrape"] = new(Wave.Noise, 0, 0, 0.35f, -13f, 0.03f, 6f, Positional: true, Note: "a shield-hand Hulk drags its shield"),
        ["binder_whine"] = new(Wave.Saw, 880, 1240, 0.6f, -14f, 0.1f, 3f, Positional: true, Note: "a Binder's wings whine before its dive"),
        ["perilous_sweep"] = new(Wave.Square, 200, 160, 0.45f, -11f, 0.02f, 4f, NoiseMix: 0.2f, Positional: true, Note: "a perilous sweep winds up (Ysgar's crook)"),
        ["combo_land"] = new(Wave.Sine, 330, 990, 0.35f, -9f, 0.0f, 7f, NoiseMix: 0.3f, Positional: true, Note: "two players' powers met: a co-op combo lands"),
        ["cel_voice_real"] = new(Wave.Sine, 392, 392, 1.2f, -14f, 0.2f, 2f, Positional: true, Note: "the lure game: the voice you know"),
        ["cel_voice_false"] = new(Wave.Sine, 392, 370, 1.2f, -14f, 0.2f, 2f, Positional: true, Note: "the lure game: the false voice, a touch flat"),
        ["hulk_step"] = new(Wave.Sine, 55, 35, 0.16f, -10f, 0.003f, 16f, NoiseMix: 0.4f, Positional: true, Note: "heavy step"),
        ["thrall_sniff"] = new(Wave.Noise, 0, 0, 0.5f, -16f, 0.1f, 4f, Positional: true, Note: "checking a hide spot"),
        ["skill_warning"] = new(Wave.Sine, 1320, 1320, 0.09f, -12f, Decay: 18f, Note: "skill check opens (warning tick)"),
        ["skill_hit"] = new(Wave.Sine, 660, 1320, 0.22f, -12f, Decay: 9f, Note: "skill check hit"),
        ["skill_miss"] = new(Wave.Square, 220, 110, 0.35f, -10f, Decay: 6f, NoiseMix: 0.2f, Note: "skill check missed"),
        ["rock_throw"] = new(Wave.Noise, 0, 0, 0.12f, -22f, 0.02f, 14f, Note: "whoosh"),
        ["rock_impact"] = new(Wave.Noise, 0, 0, 0.18f, -6f, 0.0f, 16f, Positional: true, Note: "clack - a 10 m noise"),
        ["pickup"] = new(Wave.Sine, 500, 760, 0.08f, -20f, Decay: 20f),
        ["stealth_on"] = new(Wave.Noise, 0, 0, 0.2f, -28f, 0.06f, 9f, Note: "v5.5.1 stealth hold on (soft hush)"),
        ["block"] = new(Wave.Square, 900, 700, 0.09f, -12f, Decay: 18f, NoiseMix: 0.5f, Positional: true, Note: "blade block clang"),
        ["parry"] = new(Wave.Sine, 1400, 1900, 0.2f, -10f, Decay: 9f, NoiseMix: 0.25f, Positional: true, Note: "parry ring"),
        ["posture_break"] = new(Wave.Sine, 900, 300, 0.35f, -8f, Decay: 6f, NoiseMix: 0.35f, Positional: true, Note: "a posture bar breaks (synth stand-in until the WAV loader)"),
        ["perilous_horn"] = new(Wave.Square, 220, 180, 0.5f, -11f, 0.02f, 4f, NoiseMix: 0.1f, Positional: true, Note: "a perilous or unblockable attack starts (synth stand-in until the WAV loader)"),
        ["guard_up"] = new(Wave.Square, 520, 640, 0.06f, -20f, Decay: 22f, NoiseMix: 0.3f, Note: "v5.7 context tap in combat (parry window opens)"),
        ["dodge"] = new(Wave.Noise, 0, 0, 0.18f, -18f, 0.02f, 10f, Note: "v5.7 slide dodge"),
        ["blade_take"] = new(Wave.Sine, 700, 1050, 0.25f, -16f, Decay: 7f),
        ["sludge_burn"] = new(Wave.Noise, 0, 0, 0.6f, -16f, 0.05f, 3f, Note: "corrupting sludge hiss"),
        ["lamp_shatter"] = new(Wave.Noise, 0, 0, 0.35f, -8f, 0.0f, 9f, Positional: true, Note: "glass"),
        // ---- v5.6 threat stings (placeholder; distinct from the v5.5 spotted_sting): seen / chased / searched
        ["sting_seen"] = new(Wave.Saw, 330, 990, 0.35f, -11f, 0.01f, 5f, NoiseMix: 0.1f, Note: "threat: a Thrall SAW the kid"),
        ["sting_chase"] = new(Wave.Square, 140, 120, 0.6f, -12f, 0.02f, 3f, NoiseMix: 0.2f, Note: "threat: a chase starts", Bus: "Music"),
        ["sting_search"] = new(Wave.Sine, 520, 300, 0.7f, -14f, 0.05f, 3f, Note: "threat: a Thrall starts searching", Bus: "Music"),
        // ---- v5.6 attack crowd + festival (placeholder)
        ["scream_far"] = new(Wave.Saw, 760, 520, 0.9f, -22f, 0.08f, 2.5f, NoiseMix: 0.35f, Note: "distant scream", Bus: "Ambience"),
        ["scream_near"] = new(Wave.Saw, 980, 620, 0.7f, -9f, 0.03f, 3f, NoiseMix: 0.3f, Positional: true, Note: "close scream"),
        ["guard_clash"] = new(Wave.Square, 1800, 900, 0.12f, -16f, 0.0f, 18f, NoiseMix: 0.4f, Positional: true, Note: "guard blade on Thrall"),
        ["crowd_murmur"] = new(Wave.Noise, 0, 0, 1.4f, -28f, 0.3f, 1.2f, Note: "festival chatter bed", Bus: "Ambience"),
        ["festival_tune"] = new(Wave.Sine, 392, 523, 1.2f, -24f, 0.05f, 2f, Note: "festival music placeholder", Bus: "Music"),
        ["equinox_chime"] = new(Wave.Sine, 1320, 1318, 1.0f, -20f, 0.0f, 3f, Positional: true, Note: "chime-seller's chimes"),
        ["lamp_flicker"] = new(Wave.Noise, 0, 0, 0.25f, -18f, 0.0f, 12f, Note: "lamps flicker - the attack starts"),
        ["ui_move"] = new(Wave.Sine, 880, 880, 0.04f, -24f, 0.0f, 30f, Note: "menu move", Bus: "Interface"),
        ["ui_confirm"] = new(Wave.Sine, 660, 990, 0.09f, -20f, 0.0f, 18f, Note: "menu confirm", Bus: "Interface"),
        ["ui_back"] = new(Wave.Sine, 660, 440, 0.08f, -22f, 0.0f, 18f, Note: "menu back", Bus: "Interface"),
        ["save_done"] = new(Wave.Sine, 523, 784, 0.25f, -18f, 0.01f, 8f, Note: "game saved", Bus: "Interface"),
        ["spell_block"] = new(Wave.Sine, 520, 300, 0.2f, -12f, Decay: 10f, NoiseMix: 0.3f, Positional: true, Note: "Warden negates a quick cast"),
        // claude/festival-spare-polish: campaign and combat-feel hooks (PROTOTYPE tones)
        ["lockdown_horn"] = new(Wave.Saw, 110, 104, 1.6f, -14f, 0.15f, 1.2f, NoiseMix: 0.1f, Note: "Lockdown, Day 1: the horn"),
        ["nomad_whistle"] = new(Wave.Sine, 1700, 2100, 0.35f, -20f, 0.02f, 6f, Positional: true, Note: "Tovik's night whistle"),
        ["enemy_tell"] = new(Wave.Square, 330, 660, 0.12f, -18f, 0.0f, 16f, Positional: true, Note: "an enemy winds up to attack"),
        ["boss_phase"] = new(Wave.Saw, 90, 45, 0.7f, -10f, 0.02f, 4f, NoiseMix: 0.4f, Note: "a boss enters its next phase"),
        ["objective_done"] = new(Wave.Sine, 523, 1046, 0.35f, -16f, 0.01f, 6f, Note: "objective complete", Bus: "Interface"),
        ["story_card"] = new(Wave.Sine, 392, 392, 0.3f, -24f, 0.05f, 6f, Note: "a story card opens", Bus: "Interface"),
        ["upgrade"] = new(Wave.Sine, 660, 1320, 0.5f, -16f, 0.02f, 5f, Note: "an upgrade is chosen", Bus: "Interface"),
    };

    public static string CastId(Remiris.Shared.Polarity p) => "cast_" + p.ToString().ToLowerInvariant();
    public static string HitId(Remiris.Items.WeaponClass c) => c == Remiris.Items.WeaponClass.None ? "hit_unarmed" : "hit_" + c.ToString().ToLowerInvariant();
}
