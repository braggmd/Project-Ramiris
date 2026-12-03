using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Platform;

/// <summary>
/// Button prompts that match the pad in the player's hands (Deck Verified asks for Deck or Xbox glyphs, never keyboard
/// keys on a pad). With Steam Input running, Steam's own glyph for the action wins (<see cref="IPlatformBackend.GlyphFor"/>);
/// otherwise the game names a glyph from the action's binding in the InputMap and the pad family. Glyph ids are
/// "&lt;family&gt;_&lt;button&gt;" (xbox_a, ps_cross, deck_a, switch_b, key_e, mouse_left); the art thread draws one image per id.
/// </summary>
public static class InputGlyphs
{
    public enum Family { Keyboard, Xbox, PlayStation, Nintendo, Deck, Generic }

    public static Family FamilyOf(string joyName)
    {
        string n = (joyName ?? "").ToLowerInvariant();
        if (n.Length == 0) return Family.Keyboard;
        if (n.Contains("steam deck") || n.Contains("valve") && n.Contains("deck")) return Family.Deck;
        if (n.Contains("dualsense") || n.Contains("dualshock") || n.Contains("ps4") || n.Contains("ps5") || n.Contains("playstation") || n.Contains("sony")) return Family.PlayStation;
        if (n.Contains("nintendo") || n.Contains("switch") || n.Contains("joy-con") || n.Contains("pro controller")) return Family.Nintendo;
        if (n.Contains("xbox") || n.Contains("xinput") || n.Contains("x-box") || n.Contains("microsoft") || n.Contains("steam virtual") || n.Contains("steam controller")) return Family.Xbox;
        return Family.Generic;
    }

    /// <summary>The family of the pad last used (device -1 = keyboard and mouse).</summary>
    public static Family Current(int device) => device < 0 ? Family.Keyboard : FamilyOf(Input.GetJoyName(device));

    static readonly string[] Face = { "a", "b", "x", "y" };                     // positions: south, east, west, north
    static readonly string[] PsFace = { "cross", "circle", "square", "triangle" };
    static readonly string[] NinFace = { "b", "a", "y", "x" };                  // Nintendo labels at the same positions
    static readonly Dictionary<JoyButton, string> Rest = new()
    {
        [JoyButton.Back] = "view", [JoyButton.Guide] = "guide", [JoyButton.Start] = "menu", [JoyButton.LeftStick] = "ls", [JoyButton.RightStick] = "rs",
        [JoyButton.LeftShoulder] = "lb", [JoyButton.RightShoulder] = "rb", [JoyButton.DpadUp] = "dpad_up", [JoyButton.DpadDown] = "dpad_down",
        [JoyButton.DpadLeft] = "dpad_left", [JoyButton.DpadRight] = "dpad_right", [JoyButton.Misc1] = "share", [JoyButton.Paddle1] = "r4",
        [JoyButton.Paddle2] = "l4", [JoyButton.Paddle3] = "r5", [JoyButton.Paddle4] = "l5", [JoyButton.Touchpad] = "touchpad",
    };

    static string Prefix(Family f) => f switch { Family.PlayStation => "ps", Family.Nintendo => "switch", Family.Deck => "deck", Family.Generic => "pad", _ => "xbox" };

    public static string ForButton(JoyButton b, Family f)
    {
        int i = (int)b;
        if (i >= 0 && i < 4) return Prefix(f) + "_" + (f == Family.PlayStation ? PsFace[i] : f == Family.Nintendo ? NinFace[i] : Face[i]);
        if (!Rest.TryGetValue(b, out var name)) return Prefix(f) + "_button" + i;
        if (f == Family.PlayStation) name = name switch { "lb" => "l1", "rb" => "r1", "view" => "create", "menu" => "options", "ls" => "l3", "rs" => "r3", _ => name };
        if (f == Family.Nintendo) name = name switch { "lb" => "l", "rb" => "r", "view" => "minus", "menu" => "plus", "share" => "capture", _ => name };
        if (f == Family.Deck) name = name switch { "view" => "view", "menu" => "menu", "share" => "quick", _ => name };
        return Prefix(f) + "_" + name;
    }

    public static string ForAxis(JoyAxis a, float dir, Family f)
    {
        string p = Prefix(f);
        return a switch
        {
            JoyAxis.TriggerLeft => p + (f == Family.PlayStation ? "_l2" : f == Family.Nintendo ? "_zl" : "_lt"),
            JoyAxis.TriggerRight => p + (f == Family.PlayStation ? "_r2" : f == Family.Nintendo ? "_zr" : "_rt"),
            JoyAxis.LeftX or JoyAxis.LeftY => p + "_ls",
            JoyAxis.RightX or JoyAxis.RightY => p + "_rs",
            _ => p + "_axis" + (int)a,
        };
    }

    static readonly Dictionary<string, JoyButton> PartButtons = new()
    {
        ["a"] = JoyButton.A, ["b"] = JoyButton.B, ["x"] = JoyButton.X, ["y"] = JoyButton.Y, ["lb"] = JoyButton.LeftShoulder, ["rb"] = JoyButton.RightShoulder,
        ["ls"] = JoyButton.LeftStick, ["rs"] = JoyButton.RightStick, ["view"] = JoyButton.Back, ["menu"] = JoyButton.Start,
        ["dpad_up"] = JoyButton.DpadUp, ["dpad_down"] = JoyButton.DpadDown, ["dpad_left"] = JoyButton.DpadLeft, ["dpad_right"] = JoyButton.DpadRight,
    };

    /// <summary>A chord the player reads from held buttons (steam.json input.padChords, written in Xbox names): "rb+y" is
    /// RB and Y together, "rb rb" a double tap. Returns the family's glyph ids joined the same way.</summary>
    public static string Chord(string chord, Family f)
    {
        var sb = new System.Text.StringBuilder();
        string part = "";
        void Flush() { if (part.Length == 0) return; sb.Append(part == "lt" ? ForAxis(JoyAxis.TriggerLeft, 1, f) : part == "rt" ? ForAxis(JoyAxis.TriggerRight, 1, f) : PartButtons.TryGetValue(part, out var b) ? ForButton(b, f) : Prefix(f) + "_" + part); part = ""; }
        foreach (char ch in chord)
            if (ch == '+' || ch == ' ') { Flush(); sb.Append(ch); }
            else part += ch;
        Flush();
        return sb.ToString();
    }

    /// <summary>The glyph id for an action on this family, or "" when the action has no binding of that kind.</summary>
    public static string For(string action, Family f)
    {
        if (f != Family.Keyboard)
        {
            string steam = PlatformHub.Backend.GlyphFor(action);
            if (steam.Length > 0) return steam;
        }
        if (f != Family.Keyboard && PlatformHub.Cfg.PadChords.TryGetValue(action, out var chord) && chord.Length > 0) return Chord(chord, f);
        if (!InputMap.HasAction(action)) return "";
        foreach (var e in InputMap.ActionGetEvents(action))
        {
            if (f == Family.Keyboard)
            {
                if (e is InputEventKey k) { var code = k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode; return "key_" + OS.GetKeycodeString(code).ToLowerInvariant().Replace(' ', '_'); }
                if (e is InputEventMouseButton m) return "mouse_" + m.ButtonIndex.ToString().ToLowerInvariant();
            }
            else
            {
                if (e is InputEventJoypadButton jb) return ForButton(jb.ButtonIndex, f);
                if (e is InputEventJoypadMotion jm) return ForAxis(jm.Axis, jm.AxisValue, f);
            }
        }
        return "";
    }

    /// <summary>Actions the player needs that have no pad binding (each is a Deck Verified failure until bound).</summary>
    public static List<string> PadGaps(PlatformHub.Config c)
    {
        var need = c.InputSets.Values.SelectMany(x => x).Distinct().Where(a => !c.DevOnly.Contains(a) && !c.KeyboardOnly.Contains(a) && !c.PadChords.ContainsKey(a) && InputMap.HasAction(a));
        return need.Where(a => !InputMap.ActionGetEvents(a).Any(e => e is InputEventJoypadButton || e is InputEventJoypadMotion)).OrderBy(a => a).ToList();
    }

    public static readonly string[] Core = { "MoveForward", "MoveBack", "MoveLeft", "MoveRight", "LookLeft", "LookRight", "Jump", "Dodge", "Use", "HandLeft", "HandRight", "ui_accept", "ui_cancel" };

    public static List<string> Validate(PlatformHub.Config c)
    {
        var errs = new List<string>();
        if (c.InputSets.Count == 0) return errs;
        var cases = new (string name, Family f)[]
        {
            ("Xbox Wireless Controller", Family.Xbox), ("PS5 Controller", Family.PlayStation), ("DualSense Wireless Controller", Family.PlayStation),
            ("Nintendo Switch Pro Controller", Family.Nintendo), ("Steam Deck", Family.Deck), ("Steam Virtual Gamepad", Family.Xbox), ("", Family.Keyboard), ("8BitDo SN30", Family.Generic),
        };
        foreach (var (n, f) in cases) if (FamilyOf(n) != f) errs.Add($"glyphs: '{n}' read as {FamilyOf(n)}, expected {f}");
        if (ForButton(JoyButton.A, Family.PlayStation) != "ps_cross" || ForButton(JoyButton.A, Family.Nintendo) != "switch_b" || ForButton(JoyButton.A, Family.Deck) != "deck_a") errs.Add("glyphs: south button names are wrong");
        if (ForButton(JoyButton.LeftShoulder, Family.PlayStation) != "ps_l1" || ForAxis(JoyAxis.TriggerRight, 1, Family.Xbox) != "xbox_rt") errs.Add("glyphs: shoulder or trigger names are wrong");
        foreach (var set in c.InputSets)
            foreach (var a in set.Value)
                if (!InputMap.HasAction(a)) errs.Add($"glyphs: input set {set.Key} names {a}, which is not an input action");
        foreach (var a in Core.Where(x => InputMap.HasAction(x)))
        {
            if (For(a, Family.Deck).Length == 0) errs.Add($"glyphs: core action {a} has no pad binding (Deck Verified needs every action on the pad)");
            if (For(a, Family.Keyboard).Length == 0 && !a.StartsWith("ui_")) Godot.GD.PushWarning($"[glyphs] {a} has no keyboard binding");
        }
        if (Chord("rb+y", Family.PlayStation) != "ps_r1+ps_triangle" || Chord("rb rb", Family.Deck) != "deck_rb deck_rb") errs.Add("glyphs: chord names are wrong");
        var gaps = PadGaps(c);
        // a gap that is not on the known open list is new (someone removed a binding or added an action without one)
        foreach (var g in gaps.Where(g => !c.PadOpen.Contains(g))) errs.Add($"glyphs: {g} has no pad binding and no chord (Deck Verified needs every action on the pad)");
        foreach (var g in c.PadOpen.Where(g => !gaps.Contains(g))) Godot.GD.PushWarning($"[glyphs] {g} is on padOpen but now has a pad way; take it off the list");
        if (gaps.Count > 0) Godot.GD.PushWarning("[glyphs] still no pad way (Deck checklist, padOpen): " + string.Join(", ", gaps));
        return errs;
    }
}
