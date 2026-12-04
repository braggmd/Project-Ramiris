using Remiris.Systems;

namespace Remiris.Coop;

/// <summary>
/// v9 co-op Trade (OPTION): one purse per seat. Seat 1 is the world's purse (Systems/Purse, world value `money`), as the
/// solo game always had. Seat 2's marks live in their own character save (CharacterSave.Marks), so a couch partner and a
/// visiting guest both take them home. Every earning in the game still goes to seat 1 (feeds, bosses, quests, pickups:
/// loot thread 12/04, nothing splits money yet); trade is how the pair shares.
/// </summary>
public static class CoopPurse
{
    /// <summary>Seat 2's profile while a session runs (CoopSession sets it at join and clears it at leave).</summary>
    public static GuestProfile Guest;
    static int _loose;   // seat 2 with no profile (tests)

    public static int Marks(int seat) => seat <= 0 ? Purse.Marks : Guest?.Marks ?? _loose;

    public static void Earn(int seat, int marks, string why = "")
    {
        if (marks <= 0) return;
        if (seat <= 0) { Purse.Earn(marks, why); return; }
        if (Guest != null) Guest.Marks += marks; else _loose += marks;
        Remiris.Playtest.PlaytestLog.Ev("money.earn", ("marks", marks), ("why", why), ("seat", 2));
    }

    public static bool Pay(int seat, int marks, string why = "")
    {
        if (marks <= 0) return true;
        if (seat <= 0) return Purse.Pay(marks, why);
        if (Marks(seat) < marks) return false;
        if (Guest != null) Guest.Marks -= marks; else _loose -= marks;
        Remiris.Playtest.PlaytestLog.Ev("money.pay", ("marks", marks), ("why", why), ("seat", 2));
        return true;
    }

    /// <summary>Moves marks from one seat to the other. False (nothing moves) if the giver is short.</summary>
    public static bool Hand(int from, int to, int marks)
    {
        if (marks <= 0 || from == to) return true;
        if (Marks(from) < marks) return false;
        Pay(from, marks, "trade");
        Earn(to, marks, "trade");
        return true;
    }

    /// <summary>Tests: seat 2's loose purse (no profile).</summary>
    public static void SetLoose(int marks) => _loose = System.Math.Max(0, marks);
}
