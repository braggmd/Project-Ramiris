using Remiris.Shared;

namespace Remiris.Combat;

/// <summary>
/// v5.7 (Oriid, canon): Offense / Defense guard tunables (replaced the four stances Loose / Tight / Defensive / Offensive).
/// Every number is PROTOTYPE, around the documented 0.55 s attack cooldown.
/// </summary>
public readonly record struct StanceProfile(
    Guard Guard, float SwingSpeed, float DamageMult, float StaminaCost,
    float Reach, float IncomingDamageMult, float MobilityMult)
{
    public float SwingDuration => Constants.AttackCooldown / SwingSpeed;
}

public static class StanceProfiles
{
    // v5.7 (Oriid): Offense = the old Tight numbers (the current attack style). Defense = same damage, slower attacks,
    // less damage taken (directional movement lives in Constants.Defense*).
    public static readonly StanceProfile Offense = new(Guard.Offense, 1.00f, 1.00f, 12f, 1.6f, 1.00f, 1.00f);
    public static readonly StanceProfile Defense = new(Guard.Defense, Constants.DefenseSwingSpeed, 1.00f, 12f, 1.6f, Constants.DefenseIncomingMult, 1.00f);

    public static StanceProfile Get(Guard g) => g == Guard.Defense ? Defense : Offense;

    // Phase split of a swing (PROTOTYPE; GODOT_TRANSFER.md wants anim markers later)
    // v5.7 feel pass: faster startup, same total swing time (old 0.30 / 0.25 / 0.45)
    public const float WindupFraction = 0.24f;
    public const float ActiveFraction = 0.26f;
    public const float RecoverFraction = 0.50f;
    /// <summary>v5.7: the last part of Recover can be cancelled into the next swing (recovery blending; new, was 0).</summary>
    public const float RecoverCancelFraction = 0.40f;
    /// <summary>v5.7: an attack pressed this close before the cancel window opens is buffered (s; new, was 0 = dropped).</summary>
    public const float AttackBuffer = 0.15f;
}
