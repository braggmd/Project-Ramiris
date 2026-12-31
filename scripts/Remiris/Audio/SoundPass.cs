using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using Remiris.Shared;

namespace Remiris.Audio;

/// <summary>Sound pass for the first two hours (12/10, Claude DRAFT; plan phase 2 "sound").
///  * Catalog entries for the audio pack's files that had no hook (weapon swings per family, the seven weave arts,
///    posture hits, deflects, crushes, guard breaks, perilous kinds, chains, element statuses on a foe, enemy barks), so
///    AudioHooks plays the file; the tone stays the fallback.
///  * Footsteps per surface (step_&lt;surface&gt;), the jump landing, the stone defeat and the return to flesh (new .ogg files
///    from tools/audio/gen_sound_pass.py).
///  * Small helpers the hook points call, so every rule (which id, how loud, how often) lives here.
/// Mix: levels sit under the hits (-14 dB) and over the beds; footsteps are the quietest one-shots. PROTOTYPE levels.</summary>
public static class SoundPass
{
    /// <summary>Every surface with its own footstep file.</summary>
    public static readonly string[] StepSurfaces = { "stone", "wood", "grass", "dirt", "snow", "ice", "water", "metal" };

    [ModuleInitializer]
    internal static void Register()
    {
        var t = AudioCatalog.Tones;
        void Add(string id, ToneSpec s) => t.TryAdd(id, s);
        // weapon swings: one whoosh per family (the generic "swing" stays for the unarmed and the old blade)
        Add("swing_slash", new(Wave.Noise, 0, 0, 0.2f, -20f, 0.02f, 12f, Positional: true, Note: "slash swing"));
        Add("swing_pierce", new(Wave.Noise, 0, 0, 0.16f, -21f, 0.01f, 16f, Positional: true, Note: "pierce thrust"));
        Add("swing_blunt", new(Wave.Noise, 0, 0, 0.26f, -19f, 0.03f, 9f, Positional: true, Note: "blunt heave"));
        Add("swing_jab", new(Wave.Noise, 0, 0, 0.12f, -22f, 0.01f, 20f, Positional: true, Note: "jab"));
        // the seven weave arts: the power on the blade lands with its own colour of sound
        foreach (var p in new[] { "pyre", "hoarfrost", "volt", "aqua", "thrum", "draw", "dawnlight" })
            Add("weave_" + p, new(Wave.Sine, 440, 660, 0.6f, -16f, 0.01f, 6f, NoiseMix: 0.3f, Positional: true, Note: "weave art lands: " + p));
        // posture, defence and the break
        Add("posture_hit", new(Wave.Square, 300, 240, 0.18f, -18f, Decay: 14f, NoiseMix: 0.4f, Positional: true, Note: "a big posture gain"));
        Add("deflect", new(Wave.Sine, 1800, 2400, 0.9f, -11f, Decay: 5f, NoiseMix: 0.2f, Positional: true, Note: "a perilous thrust deflected"));
        Add("finisher_crush", new(Wave.Sine, 80, 36, 0.8f, -9f, Decay: 5f, NoiseMix: 0.5f, Positional: true, Note: "the crushing blow on a broken foe"));
        Add("player_posture_break", new(Wave.Saw, 260, 90, 0.4f, -12f, Decay: 7f, NoiseMix: 0.4f, Note: "the player's guard is broken"));
        Add("perilous_horn_sweep", new(Wave.Square, 200, 150, 0.5f, -11f, 0.02f, 4f, NoiseMix: 0.1f, Positional: true, Note: "perilous sweep: jump it"));
        Add("perilous_horn_grab", new(Wave.Square, 240, 300, 0.5f, -11f, 0.02f, 4f, NoiseMix: 0.1f, Positional: true, Note: "perilous grab: dodge it"));
        Add("tell_chain", new(Wave.Square, 500, 700, 0.12f, -20f, 0.0f, 16f, Positional: true, Note: "a chained follow-up comes"));
        // element statuses landing on a foe
        foreach (var s in new[] { "wet", "burn", "chilled", "frozen", "charged", "stunned", "dazzled", "revealed", "rattled", "calcified", "sludged" })
            Add("st_" + s, new(Wave.Noise, 0, 0, 0.3f, -20f, 0.01f, 8f, Positional: true, Note: "status on: " + s));
        // enemy barks (AiSfx): the pack has alert, tell, hurt and death for five kinds
        foreach (var a in new[] { "thrall", "pack", "hulk", "warden", "guard" })
            foreach (var ev in new[] { "alert", "tell", "hurt", "death" })
                Add($"ai_sfx_{a}_{ev}", new(Wave.Saw, 160, 110, 0.4f, -15f, 0.01f, 6f, NoiseMix: 0.5f, Positional: true, Note: $"{a} {ev}"));
        Add("ui_denied", new(Wave.Square, 220, 180, 0.15f, -20f, Decay: 14f, Note: "can't do that", Bus: "Interface"));
        // footsteps, the landing, the stone
        foreach (var s in StepSurfaces)
            Add("step_" + s, new(Wave.Noise, 0, 0, 0.12f, -26f, 0.003f, 30f, Note: "footstep on " + s));
        // 12/31: behind the lanes' doors at night (tools/audio/gen_lane_night.py)
        foreach (var s in new[] { "supper", "lullaby", "snore", "quarrel", "baby", "loom", "dog" })
            Add("lane_" + s, new(Wave.Noise, 0, 0, 0.4f, -17f, 0.05f, 4f, Positional: true, Note: "through a lane door: " + s, Bus: "Ambience"));
        Add("lane_knock", new(Wave.Sine, 210, 140, 0.3f, -13f, 0.001f, 20f, NoiseMix: 0.4f, Positional: true, Note: "a knock on a door"));
        Add("lane_puff", new(Wave.Noise, 0, 0, 0.3f, -16f, 0.01f, 11f, Positional: true, Note: "a lane lamp goes out"));
        Add("step_land", new(Wave.Sine, 110, 45, 0.3f, -18f, 0.002f, 14f, NoiseMix: 0.4f, Note: "landing from a jump or a drop"));
        Add("stone_defeat", new(Wave.Noise, 0, 0, 1.8f, -8f, 0.05f, 2f, Note: "the body turns to stone (Oriid 12/06)"));
        Add("stone_crack", new(Wave.Noise, 0, 0, 0.35f, -9f, 0.0f, 9f, Note: "a struck crystal, a cut line, a lashing that goes (12/31)"));
        Add("hover_start", new(Wave.Sine, 60, 190, 0.7f, -14f, 0.05f, 2.5f, NoiseMix: 0.2f, Note: "the hover bike lifts off (12/31)"));
        Add("stone_recover", new(Wave.Noise, 0, 0, 1.4f, -12f, 0.0f, 3f, Note: "the stone shell cracks away: flesh again"));
    }

    /// <summary>The swing for a weapon family (no family: the generic swing).</summary>
    public static string SwingId(Remiris.Items.WeaponClass c) => c switch
    {
        Remiris.Items.WeaponClass.Slash => "swing_slash",
        Remiris.Items.WeaponClass.Pierce => "swing_pierce",
        Remiris.Items.WeaponClass.Blunt => "swing_blunt",
        Remiris.Items.WeaponClass.Jab => "swing_jab",
        _ => "swing",
    };

    /// <summary>The weave art's sound, by the power's name ("weave_pyre" for Thermal).</summary>
    public static string WeaveId(Polarity p) => "weave_" + Elements.Get(p).DisplayName.ToLowerInvariant();

    /// <summary>A perilous move's horn: the sweep and the grab have their own, a thrust the plain horn.</summary>
    public static string PerilId(Remiris.AI.Peril p) => p switch
    {
        Remiris.AI.Peril.Sweep => "perilous_horn_sweep",
        Remiris.AI.Peril.Grab => "perilous_horn_grab",
        _ => "perilous_horn",
    };

    /// <summary>A status on a foe that has a sound, or null.</summary>
    public static string StatusId(string status) => status switch
    {
        "wet" or "burn" or "chilled" or "frozen" or "charged" or "stunned" or "dazzled" or "revealed" => "st_" + status,
        _ => null,
    };

    static readonly Dictionary<ulong, double> _statusLast = new();
    /// <summary>A status landed on a foe: its sound, at most one per foe per 0.4 s (a burn re-applied each tick stays quiet).</summary>
    public static void StatusOn(Node3D foe, string status)
    {
        if (StatusId(status) is not string id || foe == null || !GodotObject.IsInstanceValid(foe)) return;
        double now = Time.GetTicksMsec() / 1000.0;
        ulong k = foe.GetInstanceId();
        if (_statusLast.TryGetValue(k, out var last) && now - last < 0.4) return;
        _statusLast[k] = now;
        if (_statusLast.Count > 256) _statusLast.Clear();
        AudioHooks.Play(id, foe.IsInsideTree() ? foe.GlobalPosition : null);
    }

    /// <summary>A bark id ("ai.sfx.thrall.alert") to its pack file id ("ai_sfx_thrall_alert") when that file is in the
    /// catalog; null when it stays silent (yield, retreat, panic and the rest have no file yet).</summary>
    public static string BarkFile(string barkId)
    {
        string id = barkId.Replace('.', '_');
        return AudioCatalog.Tones.ContainsKey(id) ? id : null;
    }

    /// <summary>Weave sounds heard so far, by power (tests).</summary>
    public static int Count(string id) => AudioHooks.Count(id);
}
