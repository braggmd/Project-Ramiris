using Godot;
using Remiris.Shared;

namespace Remiris.Core;

/// <summary>v5.6 (HUD kit v3.2): the last-used input device, so prompts show its glyphs. Keyboard / mouse = "kb", an Xbox-style
/// pad = "xbox", a PlayStation pad = "ps" (by the joypad name). Fed from the SceneSwitcher autoload's _Input (and the player).
/// Stick / trigger noise below StickDeadzone does not switch devices.</summary>
public static class InputDevice
{
    public enum Kind { Keyboard, Xbox, PlayStation }
    public static Kind Last { get; private set; } = Kind.Keyboard;
    public static Kind? Force;                     // tests / screenshots
    public static Kind Current => Force ?? Last;
    public static int Switches { get; private set; }
    public const float StickDeadzone = 0.35f;
    static ulong _nowMs, _switchedAt;
    static bool _haveSwitch;
    /// <summary>Advances the quiet-window clock. SceneSwitcher calls this every frame.</summary>
    public static void Tick(float d) { _nowMs += (ulong)Mathf.Max(0f, d * 1000f); }
    public static event System.Action<Kind> Changed;

    public static string Suffix => Current switch { Kind.Xbox => "xbox", Kind.PlayStation => "ps", _ => "kb" };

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
    static Kind PadKind(int device) => IsPlayStationName(Input.GetJoyName(device)) ? Kind.PlayStation : Kind.Xbox;
    public static void Reset() { Last = Kind.Keyboard; Force = null; _haveSwitch = false; _switchedAt = 0; Switches = 0; }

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
