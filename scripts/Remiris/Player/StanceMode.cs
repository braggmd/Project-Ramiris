using Godot;
namespace Remiris.Player;

/// <summary>
/// v7.2 Normal / Combat. Normal is sheathed. Combat is ready for the small melee prototype.
/// No attack button is assigned: Touchpad, View, and V are examples, not a binding.
/// The reachable control is the Controls tab. A pad button is intentionally absent.
/// </summary>
public static class StanceMode
{
    public enum Mode { Normal, Combat }
    /// <summary>C1 co-op: one stance per seat. The seat-less members below are seat 1 (the solo game, the Controls tab).</summary>
    static readonly Mode[] _seat = { Mode.Normal, Mode.Normal };
    public static Mode Current { get => _seat[0]; private set => _seat[0] = value; }
    public static Mode For(int seat) => _seat[Mathf.Clamp(seat, 0, _seat.Length - 1)];
    public static bool SheathedFor(int seat) => For(seat) == Mode.Normal;
    public static int Toggles { get; private set; }
    public static bool Sheathed => Current == Mode.Normal;
    public static bool MeleeReady => Current == Mode.Combat;
    public static string BlockedReason { get; private set; } = "";
    public const string ProposedBinding = "No D-pad button and no face button. The Controls tab toggles stance until a physical key is approved.";

    public static void Reset() { for (int i = 0; i < _seat.Length; i++) _seat[i] = Mode.Normal; Toggles = 0; BlockedReason = ""; }
    /// <summary>The suite and the test room start ready to swing (every seat). The Controls tab is still the only toggle.</summary>
    public static void ArmCombat() { for (int i = 0; i < _seat.Length; i++) _seat[i] = Mode.Combat; BlockedReason = ""; }

    public static void Toggle() => Toggle(0);
    /// <summary>Flips one seat's stance only. Each player's own Controls tab passes its seat.</summary>
    public static void Toggle(int seat)
    {
        int i = Mathf.Clamp(seat, 0, _seat.Length - 1);
        _seat[i] = _seat[i] == Mode.Normal ? Mode.Combat : Mode.Normal;
        Toggles++;
        BlockedReason = "";
    }

    /// <summary>The melee prototype has no approved button, so it does not swing.</summary>
    public static bool TryMelee()
    {
        if (!MeleeReady) { BlockedReason = "sheathed"; return false; }
        BlockedReason = "melee binding not approved";
        return false;
    }
}
