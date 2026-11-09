using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.Player;

public partial class PlayerController
{
    /// <summary>v7.4: L2 or R2 plus Square copies that hand's power into both. Pressing it again puts the old pair back.
    /// Keyboard is the same chord: hold LMB or RMB, then E. It is not embodiment and it does not touch a weapon two-hand.</summary>
    public bool AteUse { get; private set; }
    bool _swallowL2, _swallowR2;

    public void EndPowerDual() => Caster?.EndPowerDual();

    /// <summary>A held trigger owns Square. Reload, pickup, and use do not see it, including Down plus Square.</summary>
    public bool EatPowerSquare(InputEvent e)
    {
        bool square = e.IsActionPressed(InputActions.Use)
                      || (e is InputEventJoypadButton jb && jb.Pressed && !jb.IsEcho() && jb.ButtonIndex == JoyButton.X);
        if (!square) return false;
        return Held(InputActions.HandLeft) || Held(InputActions.HandRight);
    }

    /// <summary>Called after the dodge chord and before the hands tick. A consumed trigger does not charge or release.</summary>
    public void PowerDualTick(bool blocked, ref bool pressL, ref bool pressR, ref bool heldL, ref bool heldR)
    {
        bool l2 = Held(InputActions.HandLeft);
        bool r2 = Held(InputActions.HandRight);
        if (_swallowL2) { pressL = false; heldL = false; }
        if (_swallowR2) { pressR = false; heldR = false; }
        if (!l2) _swallowL2 = false;
        if (!r2) _swallowR2 = false;
        if ((!l2 && !r2) || !Pressed(InputActions.Use)) return;
        bool both = l2 && r2;
        AteUse = true;
        if (l2) { _swallowL2 = true; pressL = false; heldL = false; }
        if (r2) { _swallowR2 = true; pressR = false; heldR = false; }
        Caster?.CancelCharge();
        Combat?.DropTrigger();
        if (blocked || both || !PowersAllowed || (Embodied != null && Embodied.Active)) return;
        var hand = l2 ? Hand.Left : Hand.Right;
        if (Caster != null && Caster.TogglePowerDual(hand))
            Post(Caster.PowerDualActive
                ? $"{Elements.Name(Caster.SelectedFor(hand))} in both hands"
                : $"Hands restored  L: {Elements.Name(Caster.SelectedFor(Hand.Left))}  R: {Elements.Name(Caster.SelectedFor(Hand.Right))}");
    }
}
