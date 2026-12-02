using System.Collections.Generic;
using Godot;

namespace Remiris.Core;

/// <summary>
/// Hold-or-toggle for accessibility (systems thread 12/02; AccessOptions.ToggleSprint / ToggleAim / ToggleCrouch). With the
/// option off it returns the held state unchanged, so today's game plays exactly as before. With it on, a press flips the
/// state and it stays until the next press or a stop (sprint: the stick lets go; aim: the throw is cancelled). Safe to call
/// more than once a frame: a press flips the state only once per process frame.
/// </summary>
public static class HoldToggle
{
    static readonly Dictionary<string, bool> _on = new();
    static readonly Dictionary<string, ulong> _flippedAt = new();

    public static bool On(string key) => _on.TryGetValue(key, out var v) && v;
    public static void Clear(string key) => _on[key] = false;
    public static void ClearAll() { _on.Clear(); _flippedAt.Clear(); }

    public static bool Resolve(string key, bool toggleMode, bool pressed, bool held, bool stop = false) =>
        Resolve(key, toggleMode, pressed, held, stop, Engine.GetProcessFrames());

    public static bool Resolve(string key, bool toggleMode, bool pressed, bool held, bool stop, ulong frame)
    {
        if (!toggleMode) { _on[key] = false; return held; }
        if (pressed && !(_flippedAt.TryGetValue(key, out var f) && f == frame)) { _on[key] = !On(key); _flippedAt[key] = frame; }
        else if (stop && !pressed) _on[key] = false;
        return On(key);
    }

    /// <summary>Self-test with explicit frames (no engine loop needed).</summary>
    public static List<string> Validate()
    {
        var errs = new List<string>();
        const string k = "_selftest";
        Clear(k);
        if (Resolve(k, false, true, true, false, 1) != true || Resolve(k, false, false, false, false, 2) != false) errs.Add("hold-toggle self-test: hold mode does not follow the button");
        if (!Resolve(k, true, true, true, false, 3)) errs.Add("hold-toggle self-test: a press did not turn the toggle on");
        if (!Resolve(k, true, false, false, false, 4)) errs.Add("hold-toggle self-test: the toggle dropped when the button was let go");
        if (!Resolve(k, true, true, true, false, 3)) errs.Add("hold-toggle self-test: a second read in the same frame flipped it twice");
        if (Resolve(k, true, true, true, false, 5)) errs.Add("hold-toggle self-test: a second press did not turn it off");
        Resolve(k, true, true, true, false, 6);
        if (Resolve(k, true, false, false, true, 7)) errs.Add("hold-toggle self-test: a stop did not end the toggle");
        Clear(k); _flippedAt.Remove(k); _on.Remove(k);
        return errs;
    }
}
