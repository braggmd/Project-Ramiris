using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Godot;
using Remiris.Core;
using Remiris.Platform;

namespace Remiris.UI;

/// <summary>UI rework (12/10): the ONE place a button name on screen comes from. It reads the live bindings (InputMap,
/// so a rebind shows at once) for the device the player is using now (InputDevice.Presented, so pad and keyboard swap
/// as soon as the other is touched). Every HUD prompt, story prompt and menu footer asks here instead of writing "E",
/// "RB" or "Cross / A" by hand. Keyboard words stay as before (E, LMB, Esc), so text on a keyboard does not change.</summary>
public static class Keys
{
    public static InputGlyphs.Family Family => Remiris.Story.CombatPrompts.FamilyNow();
    public static bool Pad => Family != InputGlyphs.Family.Keyboard;

    /// <summary>Short chip label for an action on the device in use: "E", "LMB", "CTRL", "RB", "R1", "CROSS". "" when unbound.</summary>
    public static string Chip(string action) => Chip(action, Family);

    public static string Chip(string action, InputGlyphs.Family f)
    {
        if (action == "ui_cancel" && f == InputGlyphs.Family.Keyboard) return "Esc";
        if (action == "ui_accept" && f == InputGlyphs.Family.Keyboard) return "Enter";
        var g = InputGlyphs.For(action, f);
        if (g.Length == 0) return "";
        var t = Remiris.Story.CombatPrompts.ChipText(g);
        return t switch { "ESCAPE" => "Esc", "ENTER" => "Enter", "TAB" => "Tab", "SPACE" => "Space", "SHIFT" => "Shift", "CTRL" => "Ctrl", "ALT" => "Alt",
            "CROSS" => "Cross", "CIRCLE" => "Circle", "SQUARE" => "Square", "TRIANGLE" => "Triangle", _ => t };
    }

    /// <summary>"[E] Talk", "[X] Talk" or "[SQUARE] Talk".</summary>
    public static string Bracket(string action) { var c = Chip(action); return c.Length == 0 ? "" : $"[{c}]"; }

    /// <summary>A footer for a menu, for the device in use only: Hint(("ui_accept","choose"),("ui_cancel","back")) =
    /// "Enter choose   Esc back" on a keyboard, "A choose   B back" on an Xbox pad, "CROSS choose   CIRCLE back" on a PlayStation pad.</summary>
    public static string Hint(params (string action, string verb)[] parts)
    {
        var sb = new StringBuilder();
        foreach (var (a, v) in parts)
        {
            var c = a.StartsWith("=") ? a[1..] : Chip(a);
            if (c.Length == 0) continue;
            if (sb.Length > 0) sb.Append("    ");
            sb.Append(c).Append("  ").Append(v);
        }
        return sb.ToString();
    }

    /// <summary>Keyboard words and pad words, picked by the device in use (for moves that are not one action, such as "W S" vs "D-pad").</summary>
    public static string Either(string keyboard, string pad) => Pad ? pad : keyboard;

    /// <summary>Confirm on the device in use: Enter on a keyboard page that takes Enter, the pad's south button.</summary>
    public static string Accept => Pad ? Chip("ui_accept") : "Enter";
    /// <summary>Take / use on a ledger page: E on a keyboard (pages read Use), the pad's south button.</summary>
    public static string Take => Pad ? Chip("ui_accept") : Chip(InputActions.Use);
    public static string Back => Pad ? Chip("ui_cancel") : "Esc";
    /// <summary>Moving through a list.</summary>
    /// <summary>The pad's west face button (Xbox X, PlayStation Square), read raw by a few pages; the keyboard twin is given.</summary>
    public static string West(string keyboard) => Pad ? (Family == InputGlyphs.Family.PlayStation ? "Square" : Family == InputGlyphs.Family.Nintendo ? "Y" : "X") : keyboard;
    /// <summary>The pad's north face button (Xbox Y, PlayStation Triangle).</summary>
    public static string North(string keyboard) => Pad ? (Family == InputGlyphs.Family.PlayStation ? "Triangle" : Family == InputGlyphs.Family.Nintendo ? "X" : "Y") : keyboard;
    public static string Nav => Pad ? "D-pad" : "W S";
    public static string NavSides => Pad ? "D-pad" : "← →";

    /// <summary>Keeps a label's text in step with the device in use: sets it now and again whenever the device or the glyph
    /// choice changes. Use for every menu footer.</summary>
    public static void Bind(Label l, System.Func<string> make)
    {
        if (l == null) return;
        l.Text = make();
        System.Action<InputDevice.Kind> h = _ => { if (GodotObject.IsInstanceValid(l)) l.Text = make(); };
        InputDevice.Changed += h;
        l.Draw += () => { var t = make(); if (l.Text != t) l.Text = t; };   // also catches a rebind
        l.TreeExited += () => { if (!GodotObject.IsInstanceValid(l) || l.IsQueuedForDeletion()) InputDevice.Changed -= h; };
    }

    static readonly Regex Lead = new(@"^(\[E\]|E:|E / X|E)(\s+)", RegexOptions.Compiled);

    /// <summary>Story and festival prompts were written with the keyboard Use key ("[E] Ring the bell", "E  take the sword",
    /// "E / X  pick up rock"). This swaps that lead for the Use binding of the device in use. Other text passes through.</summary>
    public static string Live(string text)
    {
        if (string.IsNullOrEmpty(text)) return text ?? "";
        var m = Lead.Match(text);
        if (!m.Success) return text.Replace(TalkInput.Glyph, Bracket(InputActions.Use));
        var use = Chip(InputActions.Use);
        if (use.Length == 0) return text;
        string head = m.Groups[1].Value switch { "[E]" => $"[{use}]", "E:" => use + ":", _ => use };
        return head + m.Groups[2].Value + text[m.Length..].Replace(TalkInput.Glyph, $"[{use}]");
    }

    /// <summary>For tests: every prompt token this file knows, per family.</summary>
    public static IEnumerable<(InputGlyphs.Family f, string use)> UseByFamily()
    {
        foreach (InputGlyphs.Family f in System.Enum.GetValues(typeof(InputGlyphs.Family))) yield return (f, Chip(InputActions.Use, f));
    }
}
