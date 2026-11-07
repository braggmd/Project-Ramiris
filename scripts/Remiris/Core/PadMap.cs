using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Core;

/// <summary>
/// v6 (Oriid t75u, Nov 4): THE one place for the controller shoulder / stick-click / D-pad-up layout. Change a line here
/// and the game, the prompts' fallback and the tests follow (applied at startup before the user's saved overrides;
/// project.godot carries the same defaults).
///   LB (L1)  = power wheel          (was D-pad up)
///   RB (R1)  = stealth key: hold = stealth (slow) / in combat tap = parry, hold = block / tap while charging = cancel /
///              double tap = crouch
///   R3       = lock-on (+ magnet; right-stick flick switches target)
///   Crouch   = double tap RB; prone = double tap RB and HOLD the second tap. No Offense / Defense toggle (hold RB = block).
/// v6.2.10 (chords are read in the player, not as solo InputMap buttons, so a modifier does not also fire the other action):
///   D-pad left = cycle the left hand's power. D-pad right = cycle the right hand's power.
///   D-pad down = polarity swap + reverse each hand's cycle until pressed again
///   D-pad up = install a spare magazine (the reload half of Use). Not pickup, and not R1.
///   Triangle / Y alone = unbound
///   L1 + Triangle, only while the power wheel is held open = inventory
///   R1 + Triangle = embodiment toggle
/// Keyboard is unchanged: Left Ctrl = stealth key, T = lock-on, C = crouch, R = power wheel, F = embodied, Tab = inventory, G / MMB = polarity swap, Z = hotkey wheel.
/// v6.2.4 menus: Circle/Xbox B = confirm, Cross/Xbox A = back (PadMap.MenuConfirm / MenuBack). Jump stays A.
/// </summary>
public static class PadMap
{
    public static readonly Dictionary<string, JoyButton[]> Buttons = new()
    {
        [InputActions.PolarityRadial] = new[] { JoyButton.LeftShoulder },
        [InputActions.Stealth]        = new[] { JoyButton.RightShoulder },
        [InputActions.LockOn]         = new[] { JoyButton.RightStick },
        [InputActions.Duck]           = new JoyButton[0],
        // v7.1: D-pad up is read in the player as magazine install, not this toggle. The hotkey wheel stays on Z.
        [InputActions.HotkeyWheelToggle] = new JoyButton[0],
    };
    /// <summary>Buttons deliberately left free until Oriid assigns them.</summary>
    public static readonly JoyButton[] Unbound = { };

    /// <summary>v6.2.4 (Oriid via Duke Nov 5): Circle / Xbox B = confirm/enter; Cross / Xbox A = back. Every menu.</summary>
    public const JoyButton MenuConfirm = JoyButton.B;   // PS Circle / Xbox B
    public const JoyButton MenuBack = JoyButton.A;       // PS Cross / Xbox A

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

    /// <summary>Swap Godot's default ui_accept / ui_cancel joypad buttons to Oriid's Circle=confirm, Cross=back.</summary>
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

