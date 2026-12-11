using Godot;
using Remiris.Shared;

namespace Remiris.Core;

/// <summary>v5.6 (HUD kit v3.2): the last-used input device, so prompts show its glyphs. Keyboard / mouse = "kb", an Xbox-style
/// pad = "xbox", a PlayStation pad = "ps" (by the joypad name). Fed from the SceneSwitcher autoload's _Input (and the player).
/// Stick / trigger noise below StickDeadzone does not switch devices.</summary>
public static class InputDevice
{
    public enum Kind { Keyboard, Xbox, PlayStation, Generic }
    public enum GlyphChoice { Auto, PlayStation, Xbox, Generic }
    public static Kind Last { get; private set; } = Kind.Keyboard;
    static Kind? _force;
    /// <summary>Tests / screenshots. Setting it tells listeners (menu footers via UI.Keys.Bind) like a real device swap.</summary>
    public static Kind? Force { get => _force; set { if (_force == value) return; _force = value; Changed?.Invoke(Presented); } }
    public static Kind Current => Force ?? Last;
    public static GlyphChoice GlyphOverride { get; private set; } = GlyphChoice.Auto;
    public static bool NeedsRearm { get; private set; }
    /// <summary>Prompts follow this. Auto uses the detected device. A manual choice does not claim a brand the pad did not report.</summary>
    public static Kind Presented => GlyphOverride switch
    {
        GlyphChoice.PlayStation => Kind.PlayStation,
        GlyphChoice.Xbox => Kind.Xbox,
        GlyphChoice.Generic => Kind.Generic,
        _ => Current == Kind.Generic ? Kind.Generic : Current,
    };
    public static int Switches { get; private set; }
    public const float StickDeadzone = 0.35f;
    static ulong _nowMs, _switchedAt;
    static bool _haveSwitch;
    /// <summary>Advances the quiet-window clock. SceneSwitcher calls this every frame.</summary>
    public static void Tick(float d) { _nowMs += (ulong)Mathf.Max(0f, d * 1000f); }
    public static event System.Action<Kind> Changed;

    public static string Suffix => Presented switch { Kind.Xbox => "xbox", Kind.PlayStation => "ps", Kind.Generic => "generic", _ => "kb" };
    public static void SetGlyphOverride(GlyphChoice choice) { GlyphOverride = choice; Changed?.Invoke(Presented); }
    public static void NoteDisconnect() { NeedsRearm = true; _rearmNeutral = 0; }
    static int _rearmNeutral;
    /// <summary>Clears only after two neutral frames, so a press queued for the same frame cannot slip through.</summary>
    public static void TickRearm(bool neutral)
    {
        if (!NeedsRearm) return;
        if (!neutral) { _rearmNeutral = 0; return; }
        _rearmNeutral++;
        if (_rearmNeutral >= 2) NeedsRearm = false;
    }
    public static bool IsMaskedName(string name)
    {
        var n = (name ?? "").ToLowerInvariant();
        return n.Length == 0 || n.Contains("xinput") || n.Contains("wireless controller") || n.Contains("generic");
    }

    public static bool IsPlayStationName(string name)
    {
        var n = (name ?? "").ToLowerInvariant();
        return n.Contains("playstation") || n.Contains("dualshock") || n.Contains("dualsense") || n.Contains("sony") || n.Contains("ps3") || n.Contains("ps4") || n.Contains("ps5");
    }

    public static void Note(InputEvent e)
    {
        Kind? k = e switch
        {
            InputEventKey { Pressed: true } => Kind.Keyboard,
            InputEventMouseButton { Pressed: true } => Kind.Keyboard,
            InputEventMouseMotion mm when mm.Relative.LengthSquared() > 4f => Kind.Keyboard,
            InputEventJoypadButton { Pressed: true } jb => PadKind(jb.Device),
            InputEventJoypadMotion jm when Mathf.Abs(jm.AxisValue) > StickDeadzone => PadKind(jm.Device),
            _ => null,
        };
        if (k == null) return;
        bool noisy = e is InputEventMouseMotion or InputEventJoypadMotion;
        if (k == Last) { if (!noisy) { _switchedAt = _nowMs; _haveSwitch = true; } return; }
        // A button or key switches at once. Stick drift and mouse look do not bounce the prompts right after the other device was used.
        if (noisy && _haveSwitch && _nowMs - _switchedAt < (ulong)(Constants.InputDeviceQuiet * 1000f)) return;
        Last = k.Value; _switchedAt = _nowMs; _haveSwitch = true; Switches++;
        Changed?.Invoke(Last);
    }
    static Kind PadKind(int device)
    {
        string name = Input.GetJoyName(device);
        if (IsPlayStationName(name)) return Kind.PlayStation;
        var n = (name ?? "").ToLowerInvariant();
        if (n.Contains("xbox")) return Kind.Xbox;
        return Kind.Generic;
    }
    /// <summary>Menus overhaul 12/11 (test world: "auto-detect controller"): before the player has touched anything, a
    /// connected pad wins, so the first prompts already name its buttons. A real key or button press decides after that.</summary>
    public static bool PreferConnectedPad()
    {
        if (Switches > 0 || Last != Kind.Keyboard) return false;
        var pads = Input.GetConnectedJoypads();
        if (pads.Count == 0) return false;
        Last = PadKind(pads[0]); Switches++;
        Changed?.Invoke(Last);
        return true;
    }
    public static void Reset() { Last = Kind.Keyboard; Force = null; GlyphOverride = GlyphChoice.Auto; NeedsRearm = false; _rearmNeutral = 0; _haveSwitch = false; _switchedAt = 0; Switches = 0; }

    // ---- HUD kit v3.2 prompt map: action -> (keyboard, xbox, playstation) button names in hud_prompt_<action>_<dev>_<button>.png
    public static readonly System.Collections.Generic.Dictionary<string, (string kb, string xbox, string ps)> PromptButtons = new()
    {
        ["stealth"] = ("Ctrl", "RB", "R1"),   // v6 t75u
        ["escape"] = ("F", "RB", "R1"),   // v6 t75u          // the grab skill check (only mid-grab, so it never clashes with stealth)
        ["attack"] = ("LMB", "RB", "R1"),
        ["block"] = ("RMB", "LT", "L2"),
        ["throw"] = ("X", "RT", "R2"),
        ["pickup"] = ("E", "X", "Square"),
        ["take_sword"] = ("E", "X", "Square"),
        ["hide"] = ("C", "B", "Circle"),
        ["climb"] = ("Space", "A", "Cross"),
    };
    public static string ButtonFor(string action, Kind k) => PromptButtons.TryGetValue(action, out var b) ? k switch { Kind.Xbox => b.xbox, Kind.PlayStation => b.ps, _ => b.kb } : "";
    public static string SuffixFor(Kind k) => k switch { Kind.Xbox => "xbox", Kind.PlayStation => "ps", _ => "kb" };
    /// <summary>"pickup" -> "pickup_xbox_X" (texture res://textures/hud/hud_prompt_{this}.png).</summary>
    public static string PromptId(string action, Kind? k = null) { var kk = k ?? Current; return $"{action}_{SuffixFor(kk)}_{ButtonFor(action, kk)}"; }
    public static string PromptPath(string action, Kind? k = null) => $"res://textures/hud/hud_prompt_{PromptId(action, k)}.png";
    /// <summary>Skill-check ring key layer (F / LB / L1).</summary>
    public static string SkillKeyPath(Kind? k = null) { var kk = k ?? Current; return $"res://textures/hud/hud_skillcheck_layer_key_{SuffixFor(kk)}_{ButtonFor("escape", kk)}.png"; }
    public static string GlyphPath(string button, Kind? k = null) => $"res://textures/hud/hud_glyph_{SuffixFor(k ?? Current)}_{button}.png";
}
