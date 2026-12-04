namespace Remiris.Coop;

/// <summary>v9 co-op round 2 numbers (OPTION). Kept out of the end of Constants.cs, where the combat and elements threads
/// keep adding, so the patches do not collide. All PROTOTYPE guesses.</summary>
public static class CoopTuning
{
    // ---- split-screen polish (Keeper arenas, lights, drop-in)
    public const float KeeperArenaRadius = 12f;  // PROTOTYPE [GUESS]: m, a Keeper arena's reach when its fight does not say
    public const float ArenaSplitMax = 26f;      // PROTOTYPE [GUESS]: in a Keeper fight the view stays shared up to this far apart (one arena, one picture)
    public const float ArenaFocusWeight = 0.3f;  // PROTOTYPE [GUESS]: the shared view leans this share of the way toward the Keeper
    public const float ArenaFitPerMetre = 0.75f; // PROTOTYPE [GUESS]: m of camera pull-back per m of spread to keep both players and the Keeper in frame
    public const float ArenaBoomMax = 21f;       // PROTOTYPE [GUESS]: farthest the arena view pulls back
    public const float CamWallPad = 0.4f;        // PROTOTYPE [GUESS]: m kept between the camera and a wall it would pass through
    public const int FireLightsShared = 6;       // VFX spec: 6 fire lights per view (one view)
    public const int FireLightsSplit = 8;        // decided here: two views share 8, the 4 nearest each player (about 4 to 6 per view, never 12)
    public const float SplitParticleRatio = 0.6f;// VFX spec: split-screen particle amount ratio
    public const float JoinIFrames = 2f;         // PROTOTYPE [GUESS]: s a player dropping in mid-fight cannot be hit
    public const float TandemWindow = 0.8f;      // PROTOTYPE [GUESS]: s between the two players' weave arts on one foe for a tandem move
    public const float TandemCooldown = 4f;      // PROTOTYPE [GUESS]: s before the same foe can be hit by another tandem
    public const float PackSpreadSlack = 8f;     // PROTOTYPE [GUESS]: a foe crowding one player moves to the other if that one is at most this much farther
    public const int PackSpreadExcess = 1;       // PROTOTYPE [GUESS]: ...and has at least this many fewer other foes on them (1 = moving makes it fairer)
    public const float KeeperRetargetEvery = 1f; // PROTOTYPE [GUESS]: s between a Keeper's checks of who is nearest (only between moves)
    public const float KeeperRetargetMargin = 2f;// PROTOTYPE [GUESS]: m closer the other player must be before a Keeper turns to them

    // ---- interaction wheel and emotes (Oriid 12/03: "an interaction wheel with co-op options including the emote menu")
    public const float WheelOpenHold = 0.25f;    // PROTOTYPE [GUESS]: s the co-op HUD button is held before the wheel opens (a tap still only shows the HUD)
    public const float WheelMousePx = 90f;       // PROTOTYPE [GUESS]: px of mouse travel to point fully at a wedge
    public const float WheelPick = 0.45f;        // PROTOTYPE [GUESS]: how far the stick must point before a wedge lights
    public const float WheelSubmenuDwell = 0.3f; // PROTOTYPE [GUESS]: s pointing at "Emotes" before the emote ring swaps in
    public const float TradeBreak = 6f;          // PROTOTYPE [GUESS]: m apart that ends an open trade window (bodies stand still, so only a shove does it)
    public const float TradeSealTime = 1.0f;     // PROTOTYPE [GUESS]: s both must stay Ready before the swap
    public const int TradeMarksStep = 10;        // PROTOTYPE [GUESS]: marks per press on the marks row
    public const float WheelRadiusPx = 150f;     // PROTOTYPE [GUESS]: px at 1080p, scaled with the view (never under 0.8 of it)
    public const float EmoteTime = 2.4f;         // PROTOTYPE [GUESS]: s a one-shot emote plays
    public const float CalloutTime = 3f;         // PROTOTYPE [GUESS]: s a callout line hangs over the speaker
    public const float MarkerTime = 10f;         // story thread's text: a Mark lasts 10 s
    public const float PingRange = 40f;          // PROTOTYPE [GUESS]: m a ping reaches
    public const float PingFoeCone = 14f;        // PROTOTYPE [GUESS]: degrees off the facing that still snaps a ping to a foe
    public const float PairOfferTime = 6f;       // story thread's guess (coop_wheel.json pairUi.timeout_s): s a paired emote waits for the partner
    public const float PairReach = 3f;           // PROTOTYPE [GUESS]: m the partner must be within to answer a paired emote
    public const float FollowTime = 8f;          // story thread: "Follow me" shows the caller's beacon this long
    public const float ComeHereMax = 20f;        // PROTOTYPE [GUESS]: s "Come here" waits at most for the partner to arrive
    public const float TandemCallTime = 3f;      // story thread: "Tandem now" lights the partner for 3 s
    public const float CoverRange = 30f;         // PROTOTYPE [GUESS]: m around the caller in which "Cover me" marks the foes on them
}
