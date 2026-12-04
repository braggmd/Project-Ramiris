using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Coop;

/// <summary>
/// C1 (v9 co-op, OPTION): one InputMap per seat. Godot's Input has no device argument, so seat 2 gets its own copy of
/// every game action ("p2_Jump"), whose pad events name pad 2 only. While co-op is on, seat 1's pad events name pad 1
/// only, so the two pads never drive each other. Keyboard and mouse stay with seat 1, except a small couch-test block
/// for seat 2 (IJKL move, Enter jump, U/O turn, N HUD) that is taken off seat 1 while co-op is on.
/// End() puts the map back exactly as it was. Menus (ui_*) are not copied: they stay with whoever opens them.
/// </summary>
public static class CoopInput
{
    public const string P2Prefix = "p2_";
    /// <summary>Pad index for each seat while co-op is on. Seat 1 = pad 0, seat 2 = pad 1.</summary>
    public static readonly int[] PadOf = { 0, 1 };
    /// <summary>PadOf value for a seat with no pad (seat 1 on keyboard and mouse while a remote friend has pad 0).</summary>
    public const int NoPad = 99;
    /// <summary>Seat 2's IJKL couch-test keys. Off unless the coop yard or `--coop-keys` turns it on: with Steam Remote
    /// Play Together a remote friend's keys arrive as the host's own keyboard, so the keyboard stays with seat 1.</summary>
    public static bool KeyboardSeat2;
    public static bool Active { get; private set; }

    /// <summary>Seat 2's keyboard stand-in (for testing on one PC). Physical keys.</summary>
    public static readonly Dictionary<string, Key[]> P2Keys = new()
    {
        [InputActions.MoveForward] = new[] { Key.I },
        [InputActions.MoveBack] = new[] { Key.K },
        [InputActions.MoveLeft] = new[] { Key.J },
        [InputActions.MoveRight] = new[] { Key.L },
        [InputActions.Jump] = new[] { Key.Enter },
        [InputActions.LookLeft] = new[] { Key.U },
        [InputActions.LookRight] = new[] { Key.O },
        [Constants.CoopHudAction] = new[] { Key.N },
        [InputActions.Use] = new[] { Key.P },          // the trade window and paired emotes
        [InputActions.Dodge] = new[] { Key.Semicolon },
    };
    /// <summary>Seat 1's keyboard keys for the co-op HUD (pad: PadMap.CoopHud).</summary>
    public static readonly Key[] P1HudKeys = { Key.V };   // H is the help toggle

    static readonly Dictionary<string, string> _p2 = new();
    static readonly List<(string action, InputEvent ev)> _removed = new();
    static readonly List<(InputEventJoypadButton b, int dev)> _padButtons = new();
    static readonly List<(InputEventJoypadMotion m, int dev)> _padAxes = new();
    static readonly List<string> _added = new();

    /// <summary>The action name a seat reads. Seat 1 and menu actions are unchanged.</summary>
    /// <summary>Is this seat's own action held? False (no engine error) when the seat's action is not registered yet.</summary>
    public static bool Held(int seat, string action)
    {
        var a = Act(seat, action);
        return a != null && InputMap.HasAction(a) && Input.IsActionPressed(a);
    }

    public static string Act(int seat, string action)
    {
        if (seat <= 0 || action == null || action.StartsWith("ui_")) return action;
        if (!_p2.TryGetValue(action, out var n)) _p2[action] = n = P2Prefix + action;
        return n;
    }

    // v10 clean-up (12/04): Input.IsActionPressed(string) makes a new StringName on every call, and each one is a tracked
    // disposable. The player asks dozens a frame, which was a third of the idle garbage behind the 0.5-1 s idle GC stalls.
    static readonly System.Collections.Generic.Dictionary<string, StringName>[] _names = { new(), new() };
    /// <summary>The seat's action as a cached StringName (same name as Act).</summary>
    public static StringName ActName(int seat, string action)
    {
        if (action == null) return null;
        var d = _names[seat <= 0 ? 0 : 1];
        if (!d.TryGetValue(action, out var n)) d[action] = n = new StringName(Act(seat, action));
        return n;
    }

    /// <summary>True when this raw event belongs to the seat. Off co-op, everything belongs to seat 1.</summary>
    public static bool EventFor(int seat, InputEvent e)
    {
        if (!Active) return seat == 0;
        switch (e)
        {
            case InputEventJoypadButton or InputEventJoypadMotion:
                return e.Device == PadOf[Mathf.Clamp(seat, 0, 1)];
            case InputEventKey k:
                if (!KeyboardSeat2) return seat == 0;
                bool p2Key = P2Keys.Values.Any(ks => ks.Contains(k.PhysicalKeycode) || ks.Contains(k.Keycode));
                return seat == 1 ? p2Key : !p2Key;
            default:
                return seat == 0;   // mouse, touch, actions pressed by code: seat 1
        }
    }

    /// <summary>Turns co-op input on with the given pads (seat1Pad &lt; 0 = keyboard and mouse only). Safe to call twice;
    /// call End() first to change pads.</summary>
    public static void Begin(int seat1Pad = 0, int seat2Pad = 1)
    {
        if (Active) return;
        Active = true;
        PadOf[0] = seat1Pad < 0 ? NoPad : seat1Pad;
        PadOf[1] = seat2Pad;
        KeyboardSeat2 |= System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--coop-keys") >= 0;
        EnsureHudAction();
        var p2KeySet = KeyboardSeat2 ? P2Keys.Values.SelectMany(k => k).ToHashSet() : new HashSet<Key>();
        foreach (var action in InputMap.GetActions().Select(a => a.ToString()).ToList())
        {
            if (action.StartsWith("ui_") || action.StartsWith(P2Prefix)) continue;
            var events = InputMap.ActionGetEvents(action);
            string p2 = Act(1, action);
            if (!InputMap.HasAction(p2)) { InputMap.AddAction(p2, InputMap.ActionGetDeadzone(action)); _added.Add(p2); }
            foreach (var ev in events)
            {
                if (ev is InputEventJoypadButton jb)
                {
                    var copy = (InputEventJoypadButton)jb.Duplicate(); copy.Device = PadOf[1];
                    InputMap.ActionAddEvent(p2, copy);
                    _padButtons.Add((jb, jb.Device)); jb.Device = PadOf[0];
                }
                else if (ev is InputEventJoypadMotion jm)
                {
                    var copy = (InputEventJoypadMotion)jm.Duplicate(); copy.Device = PadOf[1];
                    InputMap.ActionAddEvent(p2, copy);
                    _padAxes.Add((jm, jm.Device)); jm.Device = PadOf[0];
                }
                else if (ev is InputEventKey key && (p2KeySet.Contains(key.PhysicalKeycode) || p2KeySet.Contains(key.Keycode)))
                {
                    InputMap.ActionEraseEvent(action, ev);
                    _removed.Add((action, ev));
                }
            }
            // Re-adding an event with a changed device is how Godot notices it; erase and add the pad events back.
            foreach (var ev in InputMap.ActionGetEvents(action).Where(x => x is InputEventJoypadButton or InputEventJoypadMotion).ToList())
            { InputMap.ActionEraseEvent(action, ev); InputMap.ActionAddEvent(action, ev); }
            if (KeyboardSeat2 && P2Keys.TryGetValue(action, out var keys))
                foreach (var k in keys) InputMap.ActionAddEvent(p2, new InputEventKey { PhysicalKeycode = k, Device = -1 });
        }
    }

    /// <summary>Puts the InputMap back as it was before Begin().</summary>
    public static void End()
    {
        if (!Active) return;
        Active = false;
        foreach (var (b, dev) in _padButtons) b.Device = dev;
        foreach (var (m, dev) in _padAxes) m.Device = dev;
        foreach (var action in InputMap.GetActions().Select(a => a.ToString()).Where(a => !a.StartsWith(P2Prefix)).ToList())
            foreach (var ev in InputMap.ActionGetEvents(action).Where(x => x is InputEventJoypadButton or InputEventJoypadMotion).ToList())
            { InputMap.ActionEraseEvent(action, ev); InputMap.ActionAddEvent(action, ev); }
        foreach (var (action, ev) in _removed) if (InputMap.HasAction(action)) InputMap.ActionAddEvent(action, ev);
        foreach (var a in _added) if (InputMap.HasAction(a)) InputMap.EraseAction(a);
        _padButtons.Clear(); _padAxes.Clear(); _removed.Clear(); _added.Clear();
    }

    /// <summary>The hold-to-show co-op HUD action (Oriid 12/02 14:18 ET). PS5 touchpad or Xbox Share on the pad (PadMap), V on the keyboard.</summary>
    public static void EnsureHudAction()
    {
        string a = Constants.CoopHudAction;
        if (!InputMap.HasAction(a)) InputMap.AddAction(a, 0.2f);
        var evs = InputMap.ActionGetEvents(a);
        if (!evs.OfType<InputEventKey>().Any())
            foreach (var k in P1HudKeys) InputMap.ActionAddEvent(a, new InputEventKey { PhysicalKeycode = k, Device = -1 });
        if (!evs.OfType<InputEventJoypadButton>().Any())
            foreach (var b in PadMap.Buttons[a]) InputMap.ActionAddEvent(a, new InputEventJoypadButton { ButtonIndex = b, Device = -1 });
    }
}
