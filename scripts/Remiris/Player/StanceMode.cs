namespace Remiris.Player;

/// <summary>
/// v7.2 Normal / Combat. Normal is sheathed. Combat is ready for the small melee prototype.
/// No attack button is assigned: Touchpad, View, and V are examples, not a binding.
/// The reachable control is the Controls tab. A pad button is intentionally absent.
/// </summary>
public static class StanceMode
{
    public enum Mode { Normal, Combat }
    public static Mode Current { get; private set; } = Mode.Normal;
    public static int Toggles { get; private set; }
    public static bool Sheathed => Current == Mode.Normal;
    public static bool MeleeReady => Current == Mode.Combat;
    public static string BlockedReason { get; private set; } = "";
    public const string ProposedBinding = "No D-pad button and no face button. The Controls tab toggles stance until a physical key is approved.";

    public static void Reset() { Current = Mode.Normal; Toggles = 0; BlockedReason = ""; }
    /// <summary>The suite and the test room start ready to swing. The Controls tab is still the only toggle.</summary>
    public static void ArmCombat() { Current = Mode.Combat; BlockedReason = ""; }

    public static void Toggle()
    {
        Current = Current == Mode.Normal ? Mode.Combat : Mode.Normal;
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
