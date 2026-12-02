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
    ulong _l2At = ulong.MaxValue, _r2At = ulong.MaxValue;

    public void EndPowerDual() => Caster?.EndPowerDual();

    /// <summary>A held trigger owns Square. Reload, pickup, and use do not see it, including Down plus Square.</summary>
    public bool EatPowerSquare(InputEvent e)
    {
        bool square = e.IsActionPressed(A(InputActions.Use))
                      || (e is InputEventJoypadButton jb && jb.Pressed && !jb.IsEcho() && jb.ButtonIndex == JoyButton.X);
        if (!square) return false;
        return Held(InputActions.HandLeft) || Held(InputActions.HandRight);
    }

    /// <summary>Called after the dodge chord and before the hands tick. A consumed trigger does not charge or release.</summary>
    public void PowerDualTick(bool blocked, ref bool pressL, ref bool pressR, ref bool heldL, ref bool heldR)
    {
        bool l2 = Held(InputActions.HandLeft);
        bool r2 = Held(InputActions.HandRight);
        ulong now = Godot.Time.GetTicksMsec();
        if (l2 && _l2At == ulong.MaxValue) _l2At = now;
        if (r2 && _r2At == ulong.MaxValue) _r2At = now;
        if (!l2) _l2At = ulong.MaxValue;
        if (!r2) _r2At = ulong.MaxValue;
        if (_swallowL2) { pressL = false; heldL = false; }
        if (_swallowR2) { pressR = false; heldR = false; }
        if (!l2) _swallowL2 = false;
        if (!r2) _swallowR2 = false;
        if ((!l2 && !r2) || !Pressed(InputActions.Use)) return;
        AteUse = true;
        var hand = l2 && r2 ? (_l2At <= _r2At ? Hand.Left : Hand.Right) : l2 ? Hand.Left : Hand.Right;
        if (hand == Hand.Left) { _swallowL2 = true; pressL = false; heldL = false; }
        else { _swallowR2 = true; pressR = false; heldR = false; }
        Caster?.CancelCharge();
        Combat?.DropTrigger();
        if (blocked || !PowersAllowed) return;
        ChordHand(hand);
    }

    /// <summary>Trigger plus Square, or Q plus a mouse button. A weapon two-hands. A power twin-casts. The first trigger wins.</summary>
    public void ChordHand(Hand hand)
    {
        if (HandHasWeapon(hand))
        {
            if (Caster != null && Caster.PowerDualActive) Caster.EndPowerDual();
            TwoHandToggle(hand);
            return;
        }
        if (Inventory.TwoHandedEquipped) Inventory.TwoHand(Inventory.TwoHandFrom ?? SlotOf(hand));
        if (Embodied != null && Embodied.Active) return;
        if (Caster != null && Caster.TogglePowerDual(hand))
            Post(Caster.PowerDualActive
                ? $"TC {Elements.Name(Caster.TwinCastPower)}"
                : $"Hands restored  L: {Elements.Name(Caster.SelectedFor(Hand.Left))}  R: {Elements.Name(Caster.SelectedFor(Hand.Right))}");
    }
}
