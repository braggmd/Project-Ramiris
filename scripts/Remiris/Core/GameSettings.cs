using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Field;

namespace Remiris.Core;

/// <summary>v5.1 (Oriid playtest): how a held-or-toggled ability button behaves.</summary>
public enum ActivationMode { Toggle, Hold, ReleaseSlow }

/// <summary>One player-facing setting as data: the settings panel lists these, so adding a setting is one entry here.
/// Options are display strings; Index reads / writes the current choice.</summary>
public sealed record SettingDef(string Id, string Label, string Help, string[] Options, Func<int> Get, Action<int> Set);

/// <summary>
/// v5.1 player settings (saved to user://settings.cfg, loaded by the SceneSwitcher autoload at startup).
///   SprintMode     Toggle (default) / Hold / Release-slow
///   EmbodiedMode   Toggle (default) / Hold / Release-slow
///   PrimaryHand    Right (default) / Left - the hand whose power sets the pair and the Embodiment aura. Written as a
///                  "primary controller" choice so a VR build maps it to the dominant controller unchanged.
/// </summary>
public static class GameSettings
{
    public const string Path = "user://settings.cfg";

    public static ActivationMode SprintMode = ActivationMode.Toggle;
    public static ActivationMode EmbodiedMode = ActivationMode.Toggle;
    public static Hand PrimaryHand = Hand.Right;
    /// <summary>v9 front end (12/04, quests thread [DRAFT]): the weapon hand the player picked on New Game ("handed", to match
    /// the HR_R_* / HR_L_* clip sets). Null = never picked: weapons go in the left hand slot as before (the old default, shown as "Left",
    /// which every older test and save assumes). Picking a hand also makes the other hand the primary (power) hand, so the
    /// free hand casts, and the maul's opening swing comes from the weapon hand.</summary>
    public static Hand? Handedness;
    public static void SetHandedness(Hand h, bool save = true)
    {
        Handedness = h;
        PrimaryHand = h == Hand.Right ? Hand.Left : Hand.Right;
        if (save) Save();
        Changed?.Invoke();
    }
    /// <summary>v5.5 noise ring: 0 = Auto (shown on Easier), 1 = always on, 2 = off.</summary>
    public static int NoiseRingMode = 0;
    public static bool NoiseRingOn => NoiseRingMode == 1 || NoiseRingMode == 0 && Remiris.AI.StealthTuning.Diff.NoiseRingAuto;

    public static event Action Changed;

    static readonly string[] ModeNames = { "Toggle", "Hold", "Release-slow" };

    public static readonly SettingDef[] Defs =
    {
        new("sprint_mode", "Sprint", "Toggle: press to sprint, press again (or stop) to walk.  Hold: sprint while held.  Release-slow: sprint while held, keep sprint speed 1 s after release, then ease down.",
            ModeNames, () => (int)SprintMode, i => SprintMode = (ActivationMode)i),
        new("embodied_mode", "Embodiment", "Toggle: press to embody, press again to end early.  Hold: embodied while held.  Release-slow: embodied while held; on release it lingers 1 s, fading, then ends.",
            ModeNames, () => (int)EmbodiedMode, i => EmbodiedMode = (ActivationMode)i),
        new("handedness", "Weapon hand", "The hand that holds a one-handed weapon (right- or left-handed swings). The other hand casts and becomes the primary hand. Takes effect on the next weapon you equip.",
            new[] { "Right", "Left" }, () => Handedness == Hand.Right ? 0 : 1, i => { Handedness = i == 1 ? Hand.Left : Hand.Right; PrimaryHand = i == 1 ? Hand.Right : Hand.Left; }),
        new("primary_hand", "Primary hand", "The primary hand's power picks the pair and the Embodiment aura; the other hand holds the opposite side of that pair. (VR: the dominant controller.)",
            new[] { "Right", "Left" }, () => PrimaryHand == Hand.Right ? 0 : 1, i => PrimaryHand = i == 0 ? Hand.Right : Hand.Left),
        // v5.5
        new("difficulty", "Difficulty", "Harsh (default): the child takes 3 hits and the grab skill-check zone is 50 deg (~0.21 s).  Easier: 4 hits, an 80 deg zone (~0.33 s) and the noise ring.  Hulks still kill instantly on both.",
            System.Array.ConvertAll(Remiris.AI.StealthTuning.Difficulties, x => x.Label),
            () => System.Array.FindIndex(Remiris.AI.StealthTuning.Difficulties, x => x.Id == Remiris.AI.StealthTuning.Mode),
            i => Remiris.AI.StealthTuning.Mode = Remiris.AI.StealthTuning.Difficulties[Mathf.Clamp(i, 0, Remiris.AI.StealthTuning.Difficulties.Length - 1)].Id),
        new("noise_ring", "Noise ring", "Draws how far the child's footsteps carry (the radius a Thrall can hear).  Auto: on with Easier only.",
            new[] { "Auto", "On", "Off" }, () => NoiseRingMode, i => NoiseRingMode = i),
    };

    public static SettingDef Def(string id) => Defs.First(d => d.Id == id);

    public static void SetIndex(string id, int index, bool save = true)
    {
        var d = Def(id);
        d.Set(Mathf.Clamp(index, 0, d.Options.Length - 1));
        if (save) Save();
        Changed?.Invoke();
    }

    public static string Describe(string id) { var d = Def(id); return d.Options[d.Get()]; }

    public static void ResetDefaults()
    {
        SprintMode = ActivationMode.Toggle; EmbodiedMode = ActivationMode.Toggle; PrimaryHand = Hand.Right; Handedness = null;
        Remiris.AI.StealthTuning.Mode = Remiris.AI.Difficulty.Harsh; NoiseRingMode = 0;
        GameOptions.ResetDefaults();   // v5.6 settings screen values
        Changed?.Invoke();
    }

    public static void Save()
    {
        var cfg = new ConfigFile();
        foreach (var d in Defs) if (d.Id != "handedness" || Handedness != null) cfg.SetValue("settings", d.Id, d.Get());   // never picked: not written
        GameOptions.Write(cfg);   // v5.6: camera / audio / display / saves
        cfg.Save(Path);
    }

    public static void Load()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(Path) != Error.Ok) return;
        foreach (var d in Defs)
            if (cfg.HasSectionKey("settings", d.Id)) d.Set(Mathf.Clamp(cfg.GetValue("settings", d.Id).AsInt32(), 0, d.Options.Length - 1));
        GameOptions.Read(cfg);
        Changed?.Invoke();
    }
}

/// <summary>Resolves a button under an <see cref="ActivationMode"/> into "on" (plus a 0..1 blend for Release-slow
/// easing). Used for sprint; Embodiment uses the same modes with its own per-mode rules (PlayerController).</summary>
public sealed class ActivationLatch
{
    public bool Latched { get; private set; }
    public float Grace { get; private set; }
    public float Ease { get; private set; }
    bool _prevHeld, _used;
    float _idle;

    public void Reset() { Latched = false; Grace = 0f; Ease = 0f; _prevHeld = false; _idle = 0f; _used = false; }

    /// <summary>Returns the blend (1 = fully on, 0 = off). `active` = the caller is in a state that can use it (e.g.
    /// moving forward with stamina); a toggle unlatches after `idleCancel` s of not being able to use it.</summary>
    public float Tick(ActivationMode mode, bool held, bool active, float d, float grace, float ease, float idleCancel = 0.15f)
    {
        bool pressed = held && !_prevHeld;
        _prevHeld = held;
        switch (mode)
        {
            case ActivationMode.Toggle:
                if (pressed) { Latched = !Latched; _used = false; _idle = 0f; }
                if (Latched && active) _used = true;
                // a toggle that has been used cancels once you stop (or run out of stamina); armed-but-unused waits for you
                if (Latched && _used && !active) { _idle += d; if (_idle >= idleCancel) { Latched = false; _used = false; } } else _idle = 0f;
                Grace = Ease = 0f;
                return Latched && active ? 1f : 0f;
            case ActivationMode.Hold:
                Latched = false; Grace = Ease = 0f;
                return held && active ? 1f : 0f;
            default: // ReleaseSlow
                Latched = false;
                if (!active) { Grace = Ease = 0f; return 0f; }
                if (held) { Grace = grace; Ease = ease; return 1f; }
                if (Grace > 0f) { Grace = Mathf.Max(0f, Grace - d); return 1f; }
                if (Ease > 0f) { Ease = Mathf.Max(0f, Ease - d); return ease > 0f ? Mathf.SmoothStep(0f, 1f, Ease / ease) : 0f; }
                return 0f;
        }
    }
}
