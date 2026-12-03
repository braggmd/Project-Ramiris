namespace Remiris.Coop;

/// <summary>v9 co-op round 2 numbers (OPTION). Kept out of the end of Constants.cs, where the combat and elements threads
/// keep adding, so the patches do not collide. All PROTOTYPE guesses.</summary>
public static class CoopTuning
{
    public const float TandemWindow = 0.8f;      // PROTOTYPE [GUESS]: s between the two players' weave arts on one foe for a tandem move
    public const float TandemCooldown = 4f;      // PROTOTYPE [GUESS]: s before the same foe can be hit by another tandem
    public const float PackSpreadSlack = 8f;     // PROTOTYPE [GUESS]: a foe crowding one player moves to the other if that one is at most this much farther
    public const int PackSpreadExcess = 1;       // PROTOTYPE [GUESS]: ...and has at least this many fewer other foes on them (1 = moving makes it fairer)
    public const float KeeperRetargetEvery = 1f; // PROTOTYPE [GUESS]: s between a Keeper's checks of who is nearest (only between moves)
    public const float KeeperRetargetMargin = 2f;// PROTOTYPE [GUESS]: m closer the other player must be before a Keeper turns to them
}
