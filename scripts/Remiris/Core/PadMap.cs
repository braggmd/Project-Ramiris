using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Core;

/// <summary>
/// v6 (Oriid t75u, Nov 4): THE one place for the controller shoulder / stick-click / D-pad-up layout. Change a line here
/// and the game, the prompts' fallback and the tests follow (applied at startup before the user's saved overrides;
/// project.godot carries the same defaults).
///   LB (L1)  = power wheel          (was D-pad up)
///   RB (R1)  = in combat tap = parry, hold = block / tap while charging = cancel / double tap = crouch (the quiet move). Reversed by Oriid direct, Nov 14, 2026. /
///              double tap = crouch
///   R3       = lock-on (+ magnet; right-stick flick switches target)
///   Crouch   = double tap RB; prone = double tap RB and HOLD the second tap. No Offense / Defense toggle (hold RB = block).
/// v6.2.10 (chords are read in the player, not as solo InputMap buttons, so a modifier does not also fire the other action):
///   D-pad left = cycle the left hand's power. D-pad right = cycle the right hand's power.
///   D-pad down alone does nothing. It is not a polarity swap.
///   D-pad up is the bandage heal. It does not install a magazine.
///   L2 or R2 + Square twin-casts that hand's power, or two-hands that hand's weapon. The same combo undoes it. The other hand's combo switches.
///   Keyboard: hold Q, then LMB or RMB. While either trigger is held, Square does not reload, pick up, or use.
///   D-pad Down + Square installs a magazine only when neither trigger is held. Circle + trigger does not two-hand.
///   Triangle / Y alone = unbound
///   L1 + Triangle, only while the power wheel is held open = inventory
///   R1 + Triangle = embodiment toggle
///   L1 + R1 + L3 = the F2 debug menu. L1 + R1 + R3 = the F3 tuning menu.
///   Those two are read from the held buttons in the player. They are not InputMap bindings, so remapping sprint or lock-on does not remove them, and they do not take L3 or R3 off sprint and lock-on.
/// Keyboard is unchanged: Left Ctrl = stealth key, T = lock-on, C = crouch, R = power wheel, F = embodied, Tab = inventory, G / MMB = polarity swap, Z = hotkey wheel.
/// v7.1 menus: PlayStation Cross / Xbox A = confirm, Circle / Xbox B = back (PadMap.MenuConfirm / MenuBack).
/// Cross is the south button (JoyButton.A), not Xbox X. Jump stays Cross / A. Dodge stays Circle / B.
/// </summary>
public static class PadMap
{
    public static readonly Dictionary<string, JoyButton[]> Buttons = new()
    {
        [InputActions.PolarityRadial] = new[] { JoyButton.LeftShoulder },
        [InputActions.Stealth] = new[] { JoyButton.RightShoulder },
        [InputActions.LockOn] = new[] { JoyButton.RightStick },
        [InputActions.Duck] = new JoyButton[0],
        // v7.5: D-pad up is the bandage heal. It does not install a magazine. The hotkey wheel stays on Z.
        [InputActions.HotkeyWheelToggle] = new JoyButton[0],
        // Select / Back (4) and View / Share (Misc1). Start stays pause.
        [InputActions.Manager] = new[] { JoyButton.Back, JoyButton.Misc1 },
        // systems 12/03 (DRAFT, Deck Verified): the public spare beat had keyboard keys only (Y / K). Triangle / Y spares and
        // Square / X finishes; both are read only while that prompt is up (PublicSpareBeat), so Y alone stays free elsewhere.
        [InputActions.Spare] = new[] { JoyButton.Y },
        [InputActions.MercyKill] = new[] { JoyButton.X },
        // Select / View (Back, 4). Start stays pause. v9 co-op C1: Share (Misc1) moved to the co-op HUD.
        [InputActions.Manager] = new[] { JoyButton.Back },
        // v9 co-op (Oriid 12/02 14:18 ET asked for a designated hold-to-show HUD button). PS5: touchpad press.
        // Xbox has no touchpad, so the Share button (Misc1) is the Xbox home [Claude's pick, easy to change].
        [Remiris.Shared.Constants.CoopHudAction] = new[] { JoyButton.Touchpad, JoyButton.Misc1 },
    };
    /// <summary>Buttons deliberately left free until Oriid assigns them.</summary>
    public static readonly JoyButton[] Unbound = { };

    /// <summary>v7.1 (Oriid t254u): PlayStation Cross / Xbox A confirms. Circle / Xbox B backs out. Menus only.
    /// Cross is JoyButton.A, the same south button as jump. It is not JoyButton.X (Xbox X / PlayStation Square).</summary>
    public const JoyButton MenuConfirm = JoyButton.A;   // PS Cross / Xbox A
    public const JoyButton MenuBack = JoyButton.B;       // PS Circle / Xbox B

    /// <summary>v7.4 F3, while the tuning panel is open. These are not new InputMap bindings.
    /// Right stick up/down scrolls the page until a cell is engaged. D-pad moves between cells and rows.
    /// Cross engages the slider, the number, or the note. On a slider, stick or D-pad left/right changes the value.
    /// On the number, stick or D-pad up/down changes it. Circle leaves the cell first, then closes the panel.
    /// L1 released alone switches the header and the list. Square resets the row. L1+R1+R3 still opens tuning.</summary>
    public const JoyButton TuningRowReset = JoyButton.X;

    public static bool IsMenuConfirm(InputEvent e) =>
        e is InputEventJoypadButton jb && jb.Pressed && !jb.IsEcho() && jb.ButtonIndex == MenuConfirm;

    public static bool IsMenuBack(InputEvent e) =>
        e is InputEventJoypadButton jb && jb.Pressed && !jb.IsEcho() && jb.ButtonIndex == MenuBack;

    public static void Apply()
    {
        foreach (var (action, btns) in Buttons)
        {
            if (!InputMap.HasAction(action)) InputMap.AddAction(action, 0.2f);
            foreach (var e in InputMap.ActionGetEvents(action).OfType<InputEventJoypadButton>().ToList()) InputMap.ActionEraseEvent(action, e);
            foreach (var b in btns) InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = b, Device = -1 });
        }
        foreach (var action in InputMap.GetActions())
            foreach (var e in InputMap.ActionGetEvents(action).OfType<InputEventJoypadButton>().ToList())
                if (Unbound.Contains(e.ButtonIndex)) InputMap.ActionEraseEvent(action, e);
        ApplyMenuButtons();
    }

    /// <summary>Joypad ui_accept is Cross / A. ui_cancel is Circle / B. Keyboard accept and cancel are left alone.</summary>
    public static void ApplyMenuButtons()
    {
        void Bind(string action, JoyButton btn)
        {
            if (!InputMap.HasAction(action)) InputMap.AddAction(action);
            foreach (var e in InputMap.ActionGetEvents(action).OfType<InputEventJoypadButton>().ToList())
                InputMap.ActionEraseEvent(action, e);
            InputMap.ActionAddEvent(action, new InputEventJoypadButton { ButtonIndex = btn, Device = -1 });
        }
        Bind("ui_accept", MenuConfirm);
        Bind("ui_cancel", MenuBack);
    }
}

