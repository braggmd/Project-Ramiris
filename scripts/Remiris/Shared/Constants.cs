using System.Collections.Generic;

namespace Remiris.Shared;

/// <summary>
/// Port of the old Shared/Constants.cs. The raw values are the old-engine inch numbers from
/// IMPLEMENTATION.md "Tunable constants"; conversion to meters happens here, once, at the port
/// boundary (GODOT_TRANSFER.md §2: divide by 39.37). Values marked PROTOTYPE are NOT in the docs
/// and were chosen for this test run only — tune or replace them.
/// </summary>
public static class Constants
{
    public const float InchesPerMeter = 39.37f;
    public static float M(float inches) => inches / InchesPerMeter;

    // ---- Movement (IMPLEMENTATION.md, inches / inch-per-second) ----
    public const float WalkSpeedIn = 180f;
    public const float RunSpeedIn = 320f;
    public const float SprintSpeedIn = 420f;
    public const float JumpSpeedIn = 380f;
    public const float WallRunMinSpeedIn = 220f;
    public const float MantleReachIn = 64f;
    public const float GravityIn = 800f;
    // GODOT_TRANSFER.md §2: capsule height 72, radius 16.
    public const float CapsuleHeightIn = 72f;
    public const float CapsuleRadiusIn = 16f;

    public static readonly float WalkSpeed = M(WalkSpeedIn);           // ~4.57 m/s
    public static readonly float RunSpeed = M(RunSpeedIn);             // ~8.13 m/s
    public static readonly float SprintSpeed = M(SprintSpeedIn);       // ~10.67 m/s
    public static readonly float JumpSpeed = M(JumpSpeedIn);           // ~9.65 m/s
    public static readonly float WallRunMinSpeed = M(WallRunMinSpeedIn); // ~5.59 m/s
    public static readonly float MantleReach = M(MantleReachIn);       // ~1.63 m
    public static readonly float Gravity = M(GravityIn);               // ~20.32 m/s^2
    public static readonly float CapsuleHeight = M(CapsuleHeightIn);   // ~1.83 m
    public static readonly float CapsuleRadius = M(CapsuleRadiusIn);   // ~0.41 m

    public const float WallRunDuration = 1.8f; // IMPLEMENTATION.md

    // PROTOTYPE movement feel (not in docs)
    public const float CrouchHeight = 1.2f;
    public const float CrouchSpeedFactor = 0.5f;       // x WalkSpeed
    // v5.7 feel pass (Oriid demo notes: "loose / blocky"): split accel / decel / turn, a bit more air control
    public const float GroundAccel = 72f;              // m/s^2 speeding up (v5.6: 60, also used for stopping + turning)
    public const float GroundDecel = 95f;              // m/s^2 stopping / slowing (new; was GroundAccel 60) - less slide
    public const float GroundTurnAccel = 120f;         // m/s^2 when the stick points away from the current motion (new; was 60) - crisp turns
    public const float GroundTurnDot = 0.3f;           // wish . velocity below this = a turn (new)
    public const float AirAccel = 15f;                 // m/s^2 air control (v5.6: 12)
    public const float CoyoteTime = 0.12f;
    public const float WallRunGravityScale = 0.15f;
    public const float WallJumpPush = 6f;              // m/s away from wall
    public const float WallJumpUpFactor = 0.8f;        // x JumpSpeed
    public const float MantleDuration = 0.3f;
    public const float CameraBoomLength = 3.5f;        // m (old boom value not in the docs we have)
    public const float CameraProbeRadius = 0.25f;      // PROTOTYPE m: v10 polish, the boom's collision sphere (keeps the near plane out of walls)
    // v10 camera feel (12/11, Oriid: "choppy and jittery"): RemirisCameraSmooth / SoftFace / pad look
    public const float CameraSnapDistance = 1.5f;      // PROTOTYPE m: a physics step that moves further is a teleport (no smoothing)
    public const float CameraSnapYaw = 0.6f;           // PROTOTYPE rad: a turn bigger than this in one step is shown as a cut
    public const float CameraStepFollow = 14f;         // PROTOTYPE 1/s: on the ground, how fast the view catches up with steps and stairs
    public const float CameraAirFollow = 24f;          // PROTOTYPE 1/s: in the air (jumps stay readable)
    public const float CameraStepLagMax = 0.35f;       // PROTOTYPE m: the view never trails the body by more than this
    public const float CameraBoomEaseOut = 5f;         // PROTOTYPE 1/s: the boom eases back out after a wall (in is instant)
    // camera and HUD lane (12/16): close-wall body fade, lock framing, retarget, hurt and threat arcs (CoreLoopTestCamHud)
    public const float CameraBodyFadeNear = 0.7f;      // PROTOTYPE m: boom shorter than this = the fighter's own body is fully thinned out
    public const float CameraBodyFadeFar = 1.5f;       // PROTOTYPE m: boom longer than this = the body is solid
    public const float CameraBodyFadeMax = 0.75f;      // PROTOTYPE 0..1: how see-through the body gets with the camera at its back
    public const float CameraBodyFadeRate = 10f;       // PROTOTYPE 1/s
    public const float LockPitchDown = 0.5f;           // PROTOTYPE rad: the locked view never looks further down than this (a small foe at the feet)
    public const float LockPitchUp = 0.45f;            // PROTOTYPE rad: nor further up (a tall foe at arm's length)
    public const float LockFrameNear = 3.2f;           // PROTOTYPE m: a locked foe closer than this moves the boom wider so the fighter isn't drawn over it
    public const float LockFrameShoulder = 0.35f;      // PROTOTYPE m: the boom moves this much wider with the locked foe at touching distance
    public const float CameraPathGain = 0.6f;          // PROTOTYPE m: the line straight behind must reach this much further than the shoulder line before the boom slides in
    public const float CameraShoulderMargin = 0.08f;   // PROTOTYPE m: the shoulder offset stays this far clear of a side wall
    public const float CameraLintelAhead = 0.35f;      // PROTOTYPE s: how far ahead along the fighter's run the boom looks for a lintel
    public const float CameraPathHold = 0.5f;          // PROTOTYPE s: it stays in behind the fighter this long after the shoulder line clears (no flip-flop)
    public const float CameraPathIn = 12f;             // PROTOTYPE 1/s
    public const float CameraPathOut = 2.5f;           // PROTOTYPE 1/s
    public const float LockRetargetRange = 14f;        // PROTOTYPE m: a fallen target hands the lock to the nearest foe within this
    public const float LockRetargetCone = 100f;        // PROTOTYPE deg from the view centre
    public const float CamHudStairJolt = 0.6f;         // PROTOTYPE x: on a ramp, a jump or a landing the view's sharpest vertical kick stays under this share of the body's own (test line)
    public const float HudReticleCalmAlpha = 0.2f;     // PROTOTYPE: the aim mark in calm (1 in a fight, on a charge, or with a hand held)
    public const int CamHudDoorFrames = 6;             // PROTOTYPE frames: the longest the camera may sit inside 1.2 m of the fighter going through a doorway (test line)
    public const float HurtArcSeconds = 1.1f;          // PROTOTYPE s: the hurt-direction arc's life
    public const float HurtArcMinDamage = 1f;          // PROTOTYPE hp: smaller chip damage draws no arc
    public const float ThreatArcRange = 9f;            // PROTOTYPE m: a wind-up further off draws no off-screen arc
    public const float ThreatArcAlpha = 0.55f;         // PROTOTYPE: the threat arc is quieter than the hurt arc
    public const float LockMarkPixels = 26f;           // PROTOTYPE px at 720p: the wordless lock mark's size
    public const float LockEase = 9f;                  // PROTOTYPE 1/s: lock-on turn eases toward the target (capped by LockTurnRate)
    public const float CameraSpeedFov = 5f;            // PROTOTYPE deg: the view widens this much at full sprint (eased)
    public const float CameraSpeedFovRate = 3f;        // PROTOTYPE 1/s
    public const float LookCurve = 1.6f;               // PROTOTYPE: right stick response curve (1 = linear; higher = finer small moves)
    public const float LookRamp = 28f;                 // PROTOTYPE 1/s: the stick turn rate eases in (no jerk on a flick start)
    public const float CameraExcludeRefresh = 0.25f;   // PROTOTYPE s: v10 polish, how often the boom re-reads which bodies to look through

    // ---- v5.1 movement (Oriid playtest notes; every number PROTOTYPE)
    // Variable jump: a tap / short press is the v5 jump exactly; holding past the tap window lightens gravity while rising.
    public const float JumpTapWindow = 0.12f;          // s: released before this = the base jump, unchanged
    public const float JumpHoldMax = 0.45f;            // s: hold boost ends here (or at the apex, or on release)
    public const float JumpHoldGravityScale = 0.65f;   // x gravity while the hold boost runs -> ~2.9 m apex vs 2.29 m tap
    public const float LedgeMagnet = 0.35f;            // PROTOTYPE m. Extra mantle reach. Duke turned the assist on.
    public const float WallForgive = 0.25f;            // PROTOTYPE. Added to the side-on dot limit. Duke turned the assist on.
    public const float MomentumCarry = 0.5f;           // PROTOTYPE fraction of entry speed kept through a mantle. Kid is forced to 0.
    // v7.4 jump (Oriid Nov 10 2026). PROTOTYPE until a playtest locks the numbers.
    public const float JumpBufferTime = 0.1f;          // PROTOTYPE s. A press this early still jumps on landing.
    public const float JumpFallGravityMult = 1.5f;     // PROTOTYPE x gravity while descending. The hold boost and the 0.12 s coyote time stay as they are.
    public const float JumpFallSpeedCap = 25f;         // PROTOTYPE m/s. A normal jump lands near 12 m/s, so this only caps a long fall.
    public const float KidJumpHeight = 1.2f;           // PROTOTYPE m. Kid feet never rise higher than this above that jump's takeoff.
    public const float JumpDoubleEnabled = 1f;         // PROTOTYPE. 1 = the extra mid-air jump is on.
    public const float JumpDoubleKidEnabled = 0f;      // PROTOTYPE. 0 = the kid has no extra mid-air jump. The adult keeps one.
    public const float JumpDoubleCount = 1f;           // PROTOTYPE extra jumps before the next landing.
    public const float JumpDoubleVelocityMult = 0.85f; // PROTOTYPE x jump speed for each extra jump.
    // Wall kick: jump off any wall while airborne; away + up. Chains between facing walls (shaft climb).
    public const float WallKickPush = 6.5f;            // m/s away from the wall
    public const float WallKickUpFactor = 0.95f;       // x JumpSpeed (x JumpMultiplier)
    public const float WallKickReach = 0.4f;           // m from the capsule surface to the wall
    public const float WallKickGrace = 0.15f;          // s after leaving a wall you can still kick off it
    public const float WallKickControlLock = 0.2f;     // s of no air steering after a kick (so W into the wall doesn't cancel it)
    // Sprint run-up: sprint head-on into a wall + jump = run up it and vault onto the top.
    // ---- v6.2.1 (Oriid via Duke): head-on wall stick + hold-jump run-up
    public const float WallRunUpMaxHeight = 6.0f;      // PROTOTYPE (Oriid canon): ledge at most this far above the feet = run up + mantle
    public const float WallRunVerticalCap = 0f;       // PROTOTYPE m. 0 is off. A positive value stops a vertical climb.
    public const float WallRunSurfaceRule = 1f;       // PROTOTYPE. 0 any wall, 1 rule C, 2 marked only.
    public const float WallStickTime = 0.35f;          // PROTOTYPE s held on the wall at contact
    public const float WallStickMinSpeed = 5.0f;       // PROTOTYPE m/s ground speed into the wall (walk ~4.57, run ~8.13)
    public const float WallStickMaxAngle = 30f;        // PROTOTYPE deg off the wall normal
    public const float WallStickRunUpSpeed = 4.5f;     // PROTOTYPE m/s up the wall while jump is held
    public const float WallStickSlideSpeed = 1.2f;     // PROTOTYPE m/s slide down a > 6 m wall (behaviour is Oriid canon)
    public const float RunUpSpeed = 8f;                // m/s up the wall
    public const float RunUpMaxRise = 4.5f;            // m of feet rise; + mantle reach 1.63 = 6.13 m: the 6 m plaza terraces are the max
    public const float RunUpFacing = 0.7f;             // head-on: -(wall normal . forward) at least this
    // v5.7 wall catch / true vault (Oriid demo notes; PROTOTYPE values, adults only - the kid keeps the 1.2 m clamber)
    public const float WallCatchReach = 2.5f;          // m: the wall top may be up to this far above the feet at the catch (Oriid v5.7: 2.5, was 2.4)
    public const float WallCatchReachAhead = 0.6f;     // m beyond the capsule: how far ahead a wall can be when you press jump
    public const float WallCatchFacing = 0.6f;         // toward the wall: -(wall normal . forward) at least this
    public const float WallCatchSettle = 0.15f;        // s: the feet catch (you stick, no climbing yet)
    public const float WallCatchStepTime = 0.4f;       // s per step up
    public const float WallCatchStepSpeed = 1.5f;      // m/s average climb while stepping (pulse peaks at 2x)
    public const float WallCatchMaxTime = 3.0f;        // s: hanging longer than this (forward released) drops you off
    // Sprint Release-slow mode
    public const float SprintReleaseGrace = 1f;        // s at full sprint speed after release (Oriid)
    public const float SprintEaseTime = 0.6f;          // s easing back to run speed after that
    // Embodiment Release-slow / two-handed swap
    public const float EmbodiedReleaseLinger = 1f;     // s the buff lingers (fading) after release
    public const float EmbodiedSwapOverlap = 0.7f;     // s old + new buffs overlap when the two-handed primary swaps (Oriid)

    // ---- Embodied (IMPLEMENTATION.md base boost; v5 per-element buffs are Oriid's list, numbers PROTOTYPE) ----
    public const float EmbodiedSpeedMult = 1.35f;      // base boost, every element except Luminous
    public const float EmbodiedJumpMult = 1.5f;        // base boost, every element except Luminous / Resonant
    public const float EmbodiedDuration = 10f;         // Oriid v5: 10 s for testing (docs: 6 s)
    public const float EmbodiedEnergyCost = 10f;       // Oriid v5: halved from the PROTOTYPE 20
    // Kinetic: momentum
    public const float EmbodiedWeaponBonus = 1.25f;    // PROTOTYPE weapon damage x
    public const float EmbodiedSwingKnockback = 12f;   // PROTOTYPE N*s per swing hit (normal swing: 3)
    public const float SprintBargeSpeed = 4f;          // PROTOTYPE m/s given to a body the sprint barges aside (impulse = mass x this)
    public const float SprintBargeRadius = 1.3f;       // PROTOTYPE m in front of the player
    // Thermal: pyre
    public const float HeatAuraRadius = 1.6f;          // PROTOTYPE m: the flammable aura ignites flammable hosts inside it
    public const float HeatAuraTick = 0.5f;            // PROTOTYPE s between aura heat writes
    public const float HeatTrailInterval = 0.2f;       // PROTOTYPE s between trail embers
    public const float HeatTrailLife = 1.6f;           // PROTOTYPE s an ember lingers
    public const float OilFlashSelfDamage = 8f;        // PROTOTYPE: the aura flashes an oiled host within 2 m -> it burns you too
    // Electrostatic: static skin
    public const float EmbodiedShockDamage = 6f;       // PROTOTYPE extra damage per weapon hit (and per grab attempt)
    // Gravitational: anchor
    public const float HeavyKnockbackTaken = 0.2f;     // PROTOTYPE x knockback / impulses on the player
    public const float PlayerPushForce = 120f;         // PROTOTYPE N the player shoves a prop it walks into
    public const float HeavyPushMult = 4f;             // PROTOTYPE x that shove while heavy
    // Luminous: become light
    public const float LightSpeedMult = 3f;            // Oriid v5.1 (was 2.5)
    public const float LightJumpMult = 3.5f;           // Oriid v5.1 (was 3)
    public const float WallClimbSpeed = 6f;            // PROTOTYPE m/s running up a wall
    // Resonant: float
    public const float FloatGravityMult = 0.55f;       // PROTOTYPE
    public const float FloatFallGravityMult = 0.35f;   // PROTOTYPE extra drift while falling
    public const float FloatJumpMult = 1.3f;           // PROTOTYPE (replaces the base x1.5)
    public const float PlayerMass = 80f;               // PROTOTYPE kg: knockback impulse -> velocity

    // ---- Energy / magazine / overload (IMPLEMENTATION.md) ----
    public const float EnergyMax = 100f;
    public const float EnergyRegen = 4f;               // per second at the baseline pool of 100. Live regen is this as a percent of the current pool.
    public const float OverloadThreshold = 95f;        // "overload at 95" -> Warning
    public const float MagazineCapacity = 30f;
    // PROTOTYPE overload ladder above the documented 95 threshold
    public const float OverloadCritical = 120f;
    public const float OverloadExploding = 140f;
    public const float OverloadVentRate = 5f;          // per second, after delay
    public const float OverloadVentDelay = 1.5f;
    public const float OverloadDumpRadius = 5f;
    public const float OverloadDumpImpulse = 30f;
    public const float OverloadDumpDamage = 20f;
    public const int StartingSpareMagazines = 4;

    // ---- Combat (IMPLEMENTATION.md) ----
    public const float RamirisMaxCapacity = 5000f;     // PROTOTYPE ceiling. Starting pool of the Max crystal.
    public const float RamirisChildCapacity = 50f;     // PROTOTYPE. Starting pool of the child stand-in crystal.
    public const float RamirisRegenPercent = 4f;       // PROTOTYPE. Percent of the pool restored per second. At 100 this is the old 4/s.
    public const float RamirisMagazineRefillPercent = 40f; // PROTOTYPE. A spare magazine restores this percent of the pool while a Ramiris crystal is equipped.
    public const float PoolReqIgnite = 40f;            // PROTOTYPE. Child pool 50 can cast it. Baseline 100 can too.
    public const float PoolReqRepel = 60f;             // PROTOTYPE. Above the child pool.
    public const float PoolReqWell = 80f;              // PROTOTYPE. Above the child pool. Max crystal (5000) still covers it.
    public const float HealCommitSeconds = 0.6f;       // PROTOTYPE s. The bandage applies at the end of this commit.
    public const float HealCommitAmount = 35f;         // PROTOTYPE HP. Not a full heal.
    // S4 health look, Oriid lock D plus wounds. PROTOTYPE guesses from the health spec. There is no health regen.
    public const float HealthHurtEnter = 0.35f;        // PROTOTYPE. At or under this fraction the stoop starts.
    public const float HealthHurtExit = 0.38f;         // PROTOTYPE. Hysteresis. The stoop lets go only above this.
    public const float HealthDownEnter = 0.15f;        // PROTOTYPE. Below this the colour drains from the screen edge.
    public const float HealthDownExit = 0.18f;         // PROTOTYPE. Hysteresis for the colour drain.
    public const float HealthPostureBlend = 0.5f;      // PROTOTYPE s. The stoop eases back up.
    public const float HealthColourRestore = 0.8f;     // PROTOTYPE s. Colour returns from the centre outward.
    public const float HealthBreathHurt = 2.5f;        // PROTOTYPE s. Breath period at 35% HP.
    public const float HealthBreathMid = 1.5f;         // PROTOTYPE s. Breath period at 15% HP.
    public const float HealthBreathDown = 1.2f;        // PROTOTYPE s. Breath period at 1 HP.
    public const float HealthBreathExhale = 0.40f;     // PROTOTYPE. Exhale is this fraction of the cycle.
    public const float HealthBreathSprites = 3f;       // PROTOTYPE. Three irregular sprites. A stack reads as one ball.
    public const float HealthBreathSpritesDown = 3f;   // PROTOTYPE. Same count at 1 HP, spread so they do not merge.
    public const float HealthBreathStart = 0.07f;      // PROTOTYPE m. Sprite size at birth.
    public const float HealthBreathEnd = 0.32f;        // PROTOTYPE m. End size from 35% down through 25% HP.
    public const float HealthBreathEndDown = 0.32f;    // PROTOTYPE m. End size at 1 HP.
    public const float HealthBreathPeak = 0.42f;       // PROTOTYPE. Per-sprite peak from 35% through 25% HP. Stays under the 1 HP peak.
    public const float HealthBreathPeakDown = 0.58f;   // PROTOTYPE. Per-sprite peak at 15% and at 1 HP. Raised toward 0.6 so the cool tint still reads.
    public const float HealthBreathLife = 1.1f;        // PROTOTYPE s. Sprite life at 35% HP.
    public const float HealthBreathLifeDown = 0.9f;    // PROTOTYPE s. Sprite life at 1 HP.
    public const float HealthBreathForward = 0.40f;    // PROTOTYPE m/s. Forward drift at 35% HP.
    public const float HealthBreathForwardDown = 0.28f;// PROTOTYPE m/s. Forward drift at 1 HP.
    public const float HealthBreathRise = 0.12f;       // PROTOTYPE m/s. Initial rise. The puff leaves the face upward.
    public const float HealthBreathLift = 0.30f;       // PROTOTYPE m/s^2. Buoyancy.
    public const float HealthBreathRiseCap = 0.30f;    // PROTOTYPE m/s. Rise speed cap.
    public const float HealthBreathBelowCrown = 0.08f; // PROTOTYPE m. Mouth height, just under the crown.
    public const float HealthBreathSpread = 0.025f;    // PROTOTYPE m. Lateral scatter either side of the mouth.
    public const float HealthBreathLane = 0.11f;       // PROTOTYPE m. Center gap. Sprites stay apart without becoming one disc.
    public const float HealthBreathStretch = 2.8f;     // PROTOTYPE. Long axis over the short axis, along the drift.
    public const float HealthBreathComposite = 0.70f;  // PROTOTYPE. Combined read. Spacing holds this; sprites are not one solid card.
    public const float HealthBreathDrag = 1.6f;        // PROTOTYPE /s.
    public const float HealthBreathInherit = 0.30f;    // PROTOTYPE. Fraction of the body velocity.
    public const float HealthBreathHeadUp = 0.98f;     // PROTOTYPE m. Mouth height on a 1.2 m body.
    public const float HealthBreathMouth = 0.12f;      // PROTOTYPE m past the capsule surface. In front of the body, between 0.10 and 0.15.
    public const float HealthBreathJitter = 0.02f;     // PROTOTYPE m. Spawn sphere.
    public const float HealthBreathFade = 0.10f;       // PROTOTYPE m. Soft depth fade.
    public const float HealthEdgeSatMin = 0.2f;        // PROTOTYPE. Absolute outer saturation at empty, not a fraction of the source colour.
    public const float HealthDofDistance = 6f;         // PROTOTYPE m. Stage-2 softening starts past this.
    public const float HealthDofAmount = 1f;           // PROTOTYPE. Full grey-edge blur. 1 is the camera depth-of-field ceiling.
    public const float HealthEdgeInnerFull = 0.55f;    // PROTOTYPE. Inner radius of the grey edge at the 15% gate.
    public const float HealthEdgeInnerEmpty = 0.35f;   // PROTOTYPE. Inner radius as HP reaches 0.
    public const float HealthBloodGrow = 0.5f;         // PROTOTYPE s. Blood on a tear grows, then stops when bandaged.
    public const float HealthTearFade = 0.4f;          // PROTOTYPE s. The healed wound fades to bare coat. Settled by about half a second.
    public const float HealthLimpSide = -1f;           // PROTOTYPE. Look only. Negative favours the left leg. No speed change.
    public const float RamiriHealHp = 20f;             // PROTOTYPE HP. One ramiri heal. Closes the nearest wound only.
    // AI v4.1 P0-P3. PROTOTYPE guesses. The kid's attack token cap is always 1 and is not a slider.
    public const float AiCellSize = 8f;                // PROTOTYPE m. Spatial hash cell.
    public const float AiAttackTokenCap = 1f;          // PROTOTYPE. Adult Harsh. As-built one attacker (the older thrall token; the weighted AttackTickets budget sits on top).
    public const float AiAttackTokenCapEasier = 1f;    // PROTOTYPE. Adult Easier. v9 AI r3: was 2 (Easier let more swing than Harsh, inverted); never more than Harsh.
    public const float AiRingRadius = 2.6f;            // PROTOTYPE m. Front-arc wait.
    public const float AiRingArc = 120f;               // PROTOTYPE deg.
    public const float AiClaimSeconds = 10f;           // PROTOTYPE s. A noise claim then expires.
    public const float AiSwitchHold = 2f;              // PROTOTYPE s. No target flip inside this.
    public const float AiSwitchMargin = 0.25f;         // PROTOTYPE. A new target must score this much better.
    public const float AiStruckSeconds = 20f;          // PROTOTYPE s. Struck-by memory. Not saved.
    public const float AiRallyRadius = 6f;             // PROTOTYPE m.
    public const float AiRallySeconds = 2f;            // PROTOTYPE s together before a rally joins.
    public const float AiRallyLeave = 15f;             // PROTOTYPE m. Farther than this starts leaving a rally.
    public const float AiRallyLeaveTime = 5f;          // PROTOTYPE s.
    public const float AiDespawnDelay = 5f;           // PROTOTYPE s. Exposed for later. No bystander despawn in this run.
    public const float AiLapseStall = 0.6f;            // PROTOTYPE s. Named stall, not Frost freeze.
    public const float AiLapseLost = 3f;               // PROTOTYPE s without a controller before the stall starts.
    // v9 AI director and living world (AI/Squads.cs, AI/AttackTickets.cs, AI/PacingDirector.Fight.cs, AI/WorldStimuli.cs)
    public const float AiTicketBudget = 2f;            // PROTOTYPE. Attack weight that may come at one target at once (cultist 1, Hulk 2, Skirler 0.5).
    public const float AiTicketBudgetEasier = 1f;      // PROTOTYPE. The same on Easier (difficulty.json attackTokens Easier 1).
    public static float AiSlackSeconds = 2f;            // PROTOTYPE. Oriid card 12/04: a pack whose Warden dies stands slack this long, then fights feral.
    public static float AiPackPanicSeconds = 1.2f;      // PROTOTYPE [GUESS] s. Oriid 12/04 (Halo Grunts): leaderless Pack Hunters panic this long, then break away.
    public static int AiPackRoutAtOrBelow = 2;          // PROTOTYPE [GUESS]. Leaderless Pack Hunters this few (or fewer) together run for it.
    public static float AiFleeDespawn = 32f;            // PROTOTYPE [GUESS] m. A running Pack Hunter this far from every seat got away: it despawns.
    public const float AiFleeFresh = 6f, AiFleeTires = 5f, AiFleeWinded = 0.5f;   // PROTOTYPE s at full pace, s to slow down, and the share of his pace a winded runner keeps
    public static float AiSquadRadius = 14f;            // PROTOTYPE [GUESS] m. Awake foes of one side this close form a squad.
    public static float AiCalloutRadius = 20f;          // PROTOTYPE [GUESS] m. A spotter's shout reaches squad mates and idle kin this far.
    public static float AiCalloutDelay = 0.7f;          // PROTOTYPE [GUESS] s. Kill or stun the spotter before this and nobody hears.
    /// <summary>v10 fix (12/10): a foe already in the fight senses its quarry all round inside this many metres (Perception.Engaged).
    /// Walls and hiding still block it.</summary>
    public static float EngagedSenseRadius = 6f;       // PROTOTYPE
    // 12/29 stealth and awareness (AI/EnemyAIAwareness.cs, Story/StoryAwareness.cs, EncounterStage watch openings)
    public const float CrouchNearSense = 0.7f;         // PROTOTYPE m: an unwarned foe feels a crouching grown player at its back only this close
    public const float StandingThrallSight = 16f;      // PROTOTYPE m: a thrall sees a grown player standing upright from at least this far (12 to 14 m crouched)
    public const float StandingNightSight = 0.85f;     // PROTOTYPE: outdoors at night they are still seen from this share of it (crouched: 0.55 to 0.8 by the moon)
    public const float SneakProvokeRadius = 1.2f;      // PROTOTYPE m: a Warden senses a crouching grown player behind it only this close (4 m walking)
    public const int SearchPoints = 3;                 // PROTOTYPE: places a foe checks round where it lost the grown player
    public const float SearchLookSeconds = 1.5f;       // PROTOTYPE s: it looks round at each
    public const float SearchLegSeconds = 5f;          // PROTOTYPE s: the longest it walks to one
    public const float SearchSpread = 3.5f;            // PROTOTYPE m: how much wider each next place is
    public const float SearchLead = 3f;                // PROTOTYPE m: it searches this far on the way the player was running
    public const float SearchHideReach = 9f;           // PROTOTYPE m: it walks up to a hide spot this near (it never finds a hidden player there)
    public const float AmbushUnseenSeconds = 1f;       // PROTOTYPE s: a searching foe that has not seen you this long can be ambushed
    public const float AmbushFrontMult = 1.75f;        // PROTOTYPE: a blow on an unwarned foe, standing in front of it
    public const float AmbushEliteMult = 2.25f;        // PROTOTYPE: from behind or from a crouch, on an elite (fodder drops outright)
    public const float AmbushBossMult = 1.5f;          // PROTOTYPE: on a boss or a captain
    public const float AmbushPostureShare = 0.6f;      // PROTOTYPE: share of an elite's break bar an ambush fills
    public const float AmbushNoise = 5f;               // PROTOTYPE m: a silent kill is still heard this close
    public const float WatchDistance = 25f;            // PROTOTYPE m: how far ahead of the player an unwarned group stands
    public const float WatchDistanceMin = 19f;         // PROTOTYPE m: no nearer (else the fight opens the old way)
    public const float WatchRing = 5.5f;               // PROTOTYPE m: the group stands and walks this far round its middle
    public const float WatchWaveRing = 12f;            // PROTOTYPE m: a later group walks in from this far, if nobody has raised the alarm
    public const float SlipBeyond = 20f;               // PROTOTYPE m: the way past ends this far beyond the group
    public const float SlipReach = 4f;                 // PROTOTYPE m
    public const float SlipQuietSeconds = 1f;          // PROTOTYPE s: nobody may be hunting you as you go
    public const float LostLeadEvery = 12f;            // PROTOTYPE s: with nobody on the player, a story fight's foes try a new area this often
    public const float LostLeadError = 9f;             // PROTOTYPE m: how wrong that guess is
    public const float NoticeRange = 32f;              // PROTOTYPE m: foes noticing you this near show on the HUD ring
    public const float NoticeMin = 0.06f;              // PROTOTYPE: awareness below this shows nothing
    public const float SpottedMarkSeconds = 0.9f;      // PROTOTYPE s: the "!" over a foe that has just seen you
    public static float AiCorpseSight = 12f;            // PROTOTYPE [GUESS] m. A patrolling foe notices a fallen kin this close (in its cone).
    public static float AiCorpseSeconds = 90f;          // PROTOTYPE [GUESS] s. A body stays news this long.
    public static float AiDirectorPeakBonus = 0.5f;     // PROTOTYPE [GUESS]. Ticket weight added in the director's Peak.
    public static float AiDirectorMercyHp = 0.3f;       // PROTOTYPE [GUESS]. Below this share of health the director gives a breather.
    public static float AiDirectorMercySeconds = 6f;    // PROTOTYPE [GUESS] s. Breather length (one ticket less, floor one attacker).
    public static float AiDirectorRelaxSeconds = 45f;   // PROTOTYPE [GUESS] s. After a fight, no new hostile spawns this long.
    public static float AiWhiteoutCallout = 6f;         // PROTOTYPE [GUESS] m. Shout reach inside a whiteout (weather thread's event).
    public static float AiFogAmbushReach = 60f;         // PROTOTYPE [GUESS] m. A fog ambush sends foes this close to the player.
    public static int AiFogAmbushMax = 4;               // PROTOTYPE [GUESS]. At most this many foes close in.
    public static float AiStormTension = 0.1f;          // PROTOTYPE [GUESS]. Tension added in a storm, a blizzard, or at night.
    public static float LifePanicSeconds = 6f;          // PROTOTYPE [GUESS] s. A frightened townsperson runs this long, then goes on shaken.
    public static float LifePanicSpeed = 4.2f;          // PROTOTYPE [GUESS] m/s.
    public static float LifeScreamReach = 10f;          // PROTOTYPE [GUESS] m. A running, screaming person frightens others this close.
    // v9 AI round 3 (12/04, on the magic thread's ElementSense)
    public static float AiHazardLook = 0.4f;        // PROTOTYPE: a cultist checks its footing this often (s)
    public static float AiSetupWary = 12f;          // PROTOTYPE: a hunting cultist leaves a set-up when its prey is this close (m)
    public static float AiFireTension = 0.1f;       // PROTOTYPE: a growing fire near the lead seat adds this tension
    public static float AiFireTensionReach = 25f;   // PROTOTYPE
    public static float LifeHazardReach = 4f;       // PROTOTYPE: people and animals this near fire or live water move off it (m)
    // v9 AI companion head (12/04, Story/CompanionTactics.cs)
    public static float CompanionStandOff = 6f;        // PROTOTYPE m: how far back from an honour duel the companion stands
    public static float CompanionTargetHold = 1.5f;    // PROTOTYPE s: a pick is held this long before the role picks again
    public static float CompanionThreatReach = 5f;     // PROTOTYPE m: a foe winding up on the player this close comes first
    public static float CompanionFlinchEvery = 10f;    // PROTOTYPE s: a companion's plain blow stops a foe, in its windup or mid-swing, at most this often (12/30 party bot)
    public static float CompanionElitePosture = 0.5f;  // PROTOTYPE x what a companion's blow adds to an elite's break bar (12/30 party bot: two Hulks fell in 10 s without landing a blow)
    public static float CompanionSwingClear = 2.4f;    // PROTOTYPE m: the player's swing cone the companion stays out of
    public static float CompanionSetupEvery = 8f;      // PROTOTYPE s: a sprung set-up, then this long before the next
    public static float CompanionSetupCallGap = 10f;   // PROTOTYPE s: between set-up calls to the player
    public static float CompanionShockReach = 3f;      // PROTOTYPE m: Rhen's Volt into water
    public const float AiWitnessSeconds = 8f;          // PROTOTYPE s. Witnessed-threat buffer.
    public const float GrabAssistZone = 30f;           // PROTOTYPE deg. Added to the escape zone only while the assist is on.
    public const bool GrabAssistOnHarsh = false;      // PROTOTYPE. One-line flip. Off on Harsh.
    public const bool GrabAssistOnEasier = true;      // PROTOTYPE. One-line flip. On on Easier.
    public const float BoundaryPushBand = 4f;         // PROTOTYPE m. Soft push ramps across this band.
    public const float BoundaryPushMax = 80f;         // PROTOTYPE m/s^2. Cancels a sprint and a dodge across the band.
    public const float BoundaryCoverHeight = 40f;     // PROTOTYPE m. Local curtain. Above a held Dawn Light jump from the ground.
    public const float FeelBudgetAdultMs = 83f;       // PROTOTYPE ms. Input to first motion, adult.
    public const float FeelBudgetKidMs = 100f;        // PROTOTYPE ms. Input to first motion, kid.
    public const float WindupCancelFrac = 0.5f;       // PROTOTYPE. Defence cancels a swing only before this fraction. No refund.
    public const float CombatInputBuffer = 0.15f;     // PROTOTYPE s. Attack and dodge. Never parry.
    public const float HitStopBlock = 2f / 60f;       // PROTOTYPE s. a blocked blow holds 2 frames (v10 clean-up: was HitStopLight; the unused HitStopHeavy is gone, melee contact frames live in CombatJuice)
    public const float HitStopParry = 0.10f;          // PROTOTYPE s.
    public const float ParrySpamShrink = 0.03f;       // PROTOTYPE s per whiff.
    public const float ParrySpamFloor = 0.6f;         // PROTOTYPE fraction of the base window.
    public const float ParrySpamReset = 1.0f;         // PROTOTYPE s idle.
    public const float GuardBreakStun = 1.0f;         // PROTOTYPE s.
    public const float HandDialRadiusPx = 76f;       // PROTOTYPE px at 720p. [GUESS] The keyline radius. Scales with the viewport height.
    public const float HandDialOffsetPx = 161f;      // PROTOTYPE px at 720p. Each dial sits this far from the body centre.
    public const float HandDialBackingPastPx = 24f;  // PROTOTYPE px at 720p. The backing fades out across this past the ring.
    public const float HandDialKeyPx = 7f;           // PROTOTYPE px at 720p. Neutral keyline under the colour sweep.
    public const float HandDialSweepPx = 5f;         // PROTOTYPE px at 720p. Colour stroke drawn on the keyline.
    public const float HandDialTrackPx = 2f;         // PROTOTYPE px at 720p. The unfilled track, dimmer than the keyline.
    public const float HandDialGroundDim = 0.25f;    // PROTOTYPE. Ground ring while a hand dial is up.
    public const float HandDialBackingCenter = 0.80f; // PROTOTYPE. #0B0E14 opacity at the centre.
    public const float HandDialBackingEdge = 0.70f;  // PROTOTYPE. #0B0E14 opacity at the ring.
    public const float HandDialBodyGapPx = 12f;      // PROTOTYPE px at 720p. Clearance from the silhouette. 18 px at 1080p.
    public const float YardWarnDamage = 8f;            // PROTOTYPE. A lighter hit warns a neutral guard.
    public const float YardSeriousDamage = 20f;        // PROTOTYPE. At or above this the guard fights at once.
    public const float YardSight = 7f;                 // PROTOTYPE m.
    public const float YardLeash = 9f;                 // PROTOTYPE m from home before they walk back.
    public const float YardForget = 2.5f;              // PROTOTYPE s unseen at home before a hostile guard drops to warned.
    public const float CarefulWindup = 0.7f;           // PROTOTYPE s.
    public const float CarefulActive = 0.22f;          // PROTOTYPE s.
    public const float CarefulRecover = 0.95f;         // PROTOTYPE s. The readable opening.
    public const float FragileWindup = 0.28f;          // PROTOTYPE s.
    public const float FragileActive = 0.18f;          // PROTOTYPE s.
    public const float FragileRecover = 1.35f;         // PROTOTYPE s.
    public const float YardReach = 1.8f;               // PROTOTYPE m.
    public const float YardDamage = 8f;                // PROTOTYPE.
    public const float YardGuardMult = 0.4f;           // PROTOTYPE. Careful guard, damage taken while the guard is up.
    public const float AttackCooldown = 0.55f;         // full swing length in Tight stance
    public const float StanceSwitchTime = 0.35f;
    public const float SwingWatchdog = 2.5f;           // GODOT_TRANSFER.md: keep the 2.5s watchdog
    public const float BaseWeaponDamage = 20f;         // PROTOTYPE (Street Cleaver stats not in docs)

    // ---- v5.7 (Oriid final controller + combat rework) - every number PROTOTYPE
    // LB / Left Ctrl context: in combat tap = parry (canon windows, StealthTuning), hold = toggle Offense / Defense
    public const float GuardToggleHold = 0.5f;         // s holding LB in combat: Offense -> Defense
    public const float GuardToggleBackHold = 1.2f;     // s holding LB while in Defense: back to Offense (longer, so a normal block hold keeps Defense)
    public const float DefenseSwingSpeed = 0.85f;      // Defense: attacks a bit slower (x1/0.85 swing time), same damage
    public const float DefenseIncomingMult = 0.70f;    // Defense: damage taken x0.7
    public const float DefenseBlockMult = 0.25f;       // Defense + holding LB (guard up): damage taken x0.25 (adults)
    public const float DefenseForwardMult = 0.90f;     // Defense: moving forward slightly slower
    public const float DefenseBackSideMult = 1.20f;    // Defense: moving backwards / sideways faster
    // B / Q dodge (tap) and two-hand (hold + trigger)
    public const float DodgeTapMax = 0.25f;            // s: released sooner than this (no trigger) = dodge
    public const float DodgeSpeed = 9.0f;              // m/s slide speed
    public const float DodgeTime = 0.28f;              // s slide length (~2.5 m)
    public const float DodgeIFrames = 0.30f;           // s invulnerable from the start of the slide
    public const float DodgeStamina = 20f;             // stamina per dodge
    public const float DodgeCooldown = 0.15f;          // s after a slide ends
    // R3 / C: tap = crouch toggle, hold = prone
    public const float ProneHold = 0.4f;               // s holding crouch -> prone
    public const float ProneHeight = 0.55f;            // PROTOTYPE m collider height when prone (crouch 1.0)
    public const float ProneSpeedFactor = 0.30f;       // PROTOTYPE x walk speed (very slow crawl; crouch is 0.5)
    public const float CrouchVisibility = 0.5f;        // PROTOTYPE. Sight range and rate while crouched. Reversed by Oriid direct, Nov 14, 2026.
    public const float CrouchNoise = 2f;               // PROTOTYPE m. Quieter than the 4.5 m walk. Reversed by Oriid direct, Nov 14, 2026.
    public const float ProneVisibility = 0.25f;        // PROTOTYPE. Sight range and rate while prone.
    public const float ProneNoise = 1f;                // PROTOTYPE m. Quieter than crouch.
    // light charge (Loose triggers and Tight LT): tap = quick light, hold = charged light
    public const float LightChargeMin = 0.15f;         // under this charge a release is a normal quick light (x1.0)
    public const float LightChargeMaxMult = 1.5f;      // damage x at a full charged light (linear from x1.0 at 15 %)
    // unskilled dual wield control (Oriid: dual wield is a skill; v5.7 = unskilled)
    public const float DualUnskilledTracking = 0.5f;   // a locked-on dual-wield swing turns only this fraction toward the target (single / Tight = full snap)
    // lamps (Oriid: any damaging hit breaks a lamp)
    public const float PowerLampBreakRadius = 1.0f;     // m around a damaging power's impact (combos x2)
    // hotkeys
    public const int HotkeyCount = 9;
    // rocks (any body, held in a hand slot)
    public const int RockStackMax = 10;                // per stack (Oriid)
    public const float RockDamage = 5f;                // a thrown rock deals this to whatever it hits (it is a damaging hit for lamps)

    // ---- v5.7 Tight moveset (was the Iron Maul combo). Base damage from ItemDatabase x grip efficiency.
    // LMB / LT = light swing, alternating sides; RMB / RT = hold to charge a wide heavy swing, release to swing.
    public const float MaulComboWindow = 1.0f;         // s after a light swing's strike ends: click again within this -> the next swing comes from the opposite side; later -> combo resets to swing 1
    public const float MaulLightRecover = 0.75f;       // s recovery after every Tight light swing (Oriid: the maul combo is the Tight moveset for every weapon); no recovery cancel
    public const float MaulLightDamageMult = 1.0f;     // light swing = the maul's base damage (32 x stance)
    public const float MaulLightArcDeg = 110f;         // degrees: total arc the light swing hits in front of you
    // heavy: charge time = PolarityChargeTime (shared with powers, not duplicated)
    public const float MaulHeavyMinCharge = 0.15f;     // charge fraction: below this the heavy swing still happens but deals 0 damage
    public const float MaulHeavyMultAtMin = 0.75f;     // damage multiplier at exactly the 15% threshold (24 dmg in Tight)
    public const float MaulHeavyMultAtFull = 2.25f;    // damage multiplier at full charge (72 dmg in Tight, 108 in Offensive); linear in between
    public const float MaulHeavyArcDeg = 200f;         // degrees: the wide arc (vs 110 for the light swing)
    public const float MaulHeavyReachMult = 1.25f;     // x the light swing's reach
    public const float MaulHeavyWindupMin = 0.18f;     // s wind-up after releasing an uncharged heavy (faster swing)...
    public const float MaulHeavyWindupMax = 0.40f;     // ...up to this at full charge (lerp by charge)
    public const float MaulHeavyActive = 0.30f;        // s strike window (wide sweep)
    public const float MaulHeavyRecoverMin = 0.55f;    // s recovery after an uncharged heavy...
    public const float MaulHeavyRecoverMax = 0.95f;    // ...up to this at full charge
    public const float MaulHeavyStaminaMult = 1.5f;    // x the stance's swing stamina cost

    // ---- Stamina (PROTOTYPE: stamina is not specified in the docs) ----
    public const float StaminaMax = 100f;
    public const float StaminaRegen = 20f;
    public const float StaminaRegenDelay = 0.8f;
    public const float SprintStaminaPerSecond = 15f;

    // ---- Polarity (IMPLEMENTATION.md base costs) ----
    public static readonly Dictionary<Polarity, float> PolarityBaseCost = new()
    {
        { Polarity.Kinetic, 12f },
        { Polarity.Thermal, 15f },
        { Polarity.Electrostatic, 14f },
        { Polarity.Gravitational, 18f },
        { Polarity.Luminous, 10f },
        { Polarity.Resonant, 16f },
        { Polarity.Aqua, 12f },        // v6 PROTOTYPE
    };

    // PROTOTYPE kinetic dump tuning
    public const float PolarityChargeTime = 1.0f;      // Weapon heavy charge, and the old full-potency divisor. Not reduced: 1.0 minus 1.0 is 0, under the 0.2s floor.
    public const float KineticRange = 25f;
    public const float KineticImpulseMin = 8f;         // N*s at ChargePower 0
    public const float KineticImpulseMax = 45f;        // N*s at ChargePower 1

    // ---- Five non-kinetic polarities (Build Mode step 1). Every number below is PROTOTYPE unless noted:
    // the docs give the base costs above and the verbs (FIELD_GRAMMAR_TRIAL_PAGES.md "The Six Letters"),
    // never ranges, durations, forces or damage.
    public const float PolarityRange = 25f;            // PROTOTYPE v5 shared ray length (v5.1: per pair below)
    // v5.1 ranges per pair (Oriid: Thermal slight increase, Gravitic a bit more, Radiant extreme)
    public const float ThermalRange = 30f;
    public const float GraviticRange = 35f;
    public const float RadiantRange = 80f;
    // v5.1 charge scaling: one curve on every cast's damage / heal / impulse / field radius + duration
    public const float TapPotency = 0.5f;              // a 0 % quick tap
    public const float FullPotency = 1.25f;            // a 100 % full charge

    // Thermal (signed axis; CANON §5 "Heat and cold are one signed thermal axis")
    public const int ThermalStepsMin = 1;              // PROTOTYPE: ladder steps per cast at 0% charge
    public const int ThermalStepsMax = 2;              // PROTOTYPE: ladder steps per cast at 100% charge
    public const float HeatedDuration = 8f;            // PROTOTYPE status durations (s)
    public const float SmolderDuration = 8f;
    public const float BurnDuration = 8f;
    public const float ChilledDuration = 8f;
    // Frozen = bottom of the cold ladder (art lead's pick, sheet v2 "Frozen: ice skin, slows"; pending Oriid)
    public const float FrozenDuration = 6f;            // PROTOTYPE, thaws back to chilled
    public const float FrozenSlowMult = 0.5f;          // PROTOTYPE: movement multiplier for anything that reads it (AI later)
    public const float FrozenLinearDamp = 6f;          // PROTOTYPE: extra linear damping on coated rigid bodies
    public const float SteamDuration = 3f;
    public const float BurnDamagePerSecond = 5f;       // PROTOTYPE DOT on hosts with a HealthComponent
    public const float BurnSpreadRadius = 1.2f;        // PROTOTYPE: "Spread on burn ticks" (BUILD_CONTEXT §7)
    public const float StatusTickInterval = 1f;        // PROTOTYPE
    public const float PyreDirectShare = 0.40f;        // PROTOTYPE. Direct portion of a burning hit.
    public const float PyreBurnShare = 0.60f;          // PROTOTYPE. Burn portion, dealt over the burn duration.
    public const int BurnMaxStacks = 3;                // PROTOTYPE. A new hit adds one and refreshes the timer.
    public const float CharredCooldown = 4f;           // PROTOTYPE s. Re-ignite wait. Not a permanent cap.
    public const float ScorchRatio = 0.50f;            // PROTOTYPE. Non-flammable Scorch DPS over burn DPS.

    // Electrostatic ("Load, spark, walk it down wet metal")
    public const int ChargeMaxStacks = 3;              // PROTOTYPE
    public const float ChargedDuration = 12f;          // PROTOTYPE
    public const float SparkDamagePerStack = 15f;      // PROTOTYPE: total discharge, split across struck hosts
    public const float ArcRange = 4f;                  // PROTOTYPE: max jump between conductive (metal / wet) hosts
    public const int ArcMaxHops = 4;                   // PROTOTYPE

    // Gravitational (FIELD_GRAMMAR formula sketch: mu in [0, pi), s = +1 well / -1 hill, F = -m grad Phi)
    public const float GravMuMin = 0.3f;               // PROTOTYPE: mu/pi at 0% charge
    public const float GravMuMax = 0.9f;               // PROTOTYPE: mu/pi at 100% charge (pi itself is the illegal pole)
    public const float GravG = 60f;                    // PROTOTYPE G' (m^2/s^2 per unit mu/pi)
    public const float GravRadius = 5f;                // PROTOTYPE field radius
    public const float GravDuration = 3f;              // PROTOTYPE
    public const float GravCoreRadius = 0.8f;          // PROTOTYPE: inside this, the well damps instead of pulling
    public const float HillOperatorTax = 0.6f;         // PROTOTYPE: operator gravity x(1 + tax*mu/pi) while a hill stands
                                                       // ("a hill ... paid by deepening some other well - often the operator")

    // Luminous ("Reveal, dazzle, shroud"; light is occlusion stripped from somewhere, "including their own sight")
    public const float FlareRadius = 8f;               // PROTOTYPE
    public const float FlareDuration = 5f;             // PROTOTYPE
    public const float DazzledDuration = 4f;           // PROTOTYPE
    public const float RevealedDuration = 8f;          // PROTOTYPE
    public const float ShroudRadius = 4f;              // PROTOTYPE
    public const float ShroudDuration = 6f;            // PROTOTYPE
    public const float ShroudedDuration = 1f;          // PROTOTYPE: refreshed every tick while inside
    public const float CarelessSightPenalty = 1.5f;    // PROTOTYPE: full-charge flare dims the caster's own view (s)

    // Resonant ("Tune, weld, unbind a ringing crystal"; resonant_weld / resonant_unbind on conduits)
    public const float BoundDuration = 10f;            // PROTOTYPE: weld on a loose prop
    public const float DetunedDuration = 10f;          // PROTOTYPE: crystal + resonant -> detune (FIELD_GRAMMAR "Phase and material")
    public const float ConduitRingInterval = 2.5f;     // PROTOTYPE: an unbound conduit rings ("a toy and a threat")
    public const float ConduitRingRadius = 3.5f;       // PROTOTYPE
    public const float ConduitRingImpulse = 10f;       // PROTOTYPE N*s
    public const float ConduitPlayerKnockback = 7f;   // PROTOTYPE v5: m/s shove on the player from a ringing conduit
    public const float ConduitRingDamage = 3f;         // PROTOTYPE

    // ---- v5 element casts (PROTOTYPE unless noted)
    public const float FrostDpsChilled = 3f;           // frost damage/s on an ORGANIC host while chilled
    public const float FrostDpsFrozen = 6f;            // ... while frozen
    public const float ShockDamageMin = 10f;           // total shock damage at 0% charge (split across struck living hosts)
    public const float ShockDamageMax = 20f;           // ... at 100% charge
    public const float StunDuration = 1.5f;            // stunned status on living hosts
    public const float HealMin = 15f;                  // Light heal at 0% charge
    public const float HealMax = 30f;                  // ... at 100% charge
    public const float HealRadius = 4.5f;              // allies within this of the aim point are healed
    public const float RepelImpulseMin = 8f;           // Resonance push = the v4 Kinetic push numbers
    public const float RepelImpulseMax = 45f;

    // ---- v5.1 pair combos (both hands, sides of one pair; the side charged FIRST decides). PROTOTYPE, lerp by charge.
    public const float ExplosionRadiusMin = 1.5f, ExplosionRadiusMax = 5f;
    public const float ExplosionDamageMin = 10f, ExplosionDamageMax = 45f;
    public const float ExplosionPushMin = 4f, ExplosionPushMax = 14f;      // m/s given to loose bodies at the centre
    public const float MistRadiusMin = 2.5f, MistRadiusMax = 6f;
    public const float MistDurationMin = 4f, MistDurationMax = 10f;
    public const float MistVisibility = 0.2f;                               // detection x inside mist
    public const float MistSeeThrough = 2.5f;                               // m: closer than this you are seen anyway
    public const float TeleportMin = 10f;                                   // Lightstep max distance at 0 % (100 % = RadiantRange)
    public const float BoltDamageMin = 25f, BoltDamageMax = 60f;            // total, split across everything struck
    public const float BoltChainMin = 5f, BoltChainMax = 12f;               // m jump between targets
    public const int BoltTargetsMin = 3, BoltTargetsMax = 8;
    public const float CollapseRadiusMin = 4f, CollapseRadiusMax = 8f;
    public const float CollapsePhaseMin = 0.5f, CollapsePhaseMax = 1.0f;    // s of the pull (or the trailing pull)
    public const float BlastPushMin = 6f, BlastPushMax = 16f;               // m/s outward at the centre
    public const float BlastDamageMin = 5f, BlastDamageMax = 25f;

    // ---- v5.1 lock-on
    public const float LockRange = 40f;
    public const float LockConeDeg = 30f;
    public const float LockLoseLosTime = 1f;
    public const float LockTurnRate = 11f; /* v5.7 feel pass: was 8 */              // rad/s soft yaw / pitch toward the locked target

    // ---- Body temperature test box (PROTOTYPE groundwork for weather)
    public const float BodyTempNeutral = 37f;          // deg C
    public const float BodyTempMin = 32f, BodyTempMax = 42f;
    public const float BodyTempZoneRate = 0.8f;        // deg/s toward the zone's extreme
    public const float BodyTempDriftRate = 0.4f;       // deg/s back to neutral outside zones
    public const float BodyTempColdAt = 35f;           // at or below: cold slows
    public const float BodyTempHotAt = 39f;            // at or above: heat drains stamina
    public const float ColdSlowMult = 0.85f;
    public const float HeatStaminaDrain = 4f;          // per second
    public const float HeatAuraWarmRate = 1.6f;        // deg/s Thermal Embodied adds (beats the cold zone)

    // ---- Controller (PROTOTYPE)
    public const float JoyLookYawSpeed = 3.0f;         // rad/s at full right-stick deflection
    public const float JoyLookPitchSpeed = 2.2f;
    public const float NoclipSpeed = 12f;              // m/s debug fly

    // ---- Inventory (ALPHA_SPRINT W2D1: 8x6 grid; weight + max weight labeled; refuse past max)
    public const float InventoryMaxWeight = 25f;       // PROTOTYPE: kg (not in docs). Soft line. Regen slows above this.
    public const float InventoryHardWeight = 50f;     // PROTOTYPE kg. Hard ceiling. The 8x6 grid stays the item cap.
    public const float WeightOverlimitRegenMult = 0.25f; // PROTOTYPE. [GUESS] Stamina regen scale at the 50 kg ceiling.
    public const float SoulXpPerLevel = 25f;          // PROTOTYPE. [GUESS] Soul XP for one level. Not the old attribute formula.
    public const float SpiritRadius = 25f;             // PROTOTYPE m. [GUESS] Silent cap for ranged casts. No attribute scaling.
    public const float UnarmedDamage = 5f;             // PROTOTYPE

    // ---- v6 - every number PROTOTYPE
    // Overload seal (Oriid WB-G4b: OFF for now - no failure / backfire state). Runtime flag, see FeatureFlags.
    // Aqua (7th power, Oriid A-1 / WB-G10): sprays water, applies Wet
    public const float AquaRange = 14f;                // m spray reach
    public const float AquaSprayRadius = 1.6f;         // m around the impact that gets wet
    public const float AquaDamageMin = 2f, AquaDamageMax = 6f;   // small splash damage on living targets (tap .. full)
    public const float AquaPushMin = 1.5f, AquaPushMax = 5f;     // m/s shove on loose bodies
    public const float WetDuration = 12f;              // s: Aqua's Wet (the old puddle-prop Wet stays permanent)
    public const float WetArcRangeMult = 1.6f;         // Volt arc / chain reach x through Wet hosts, water and mud
    // Aqua cross reactions (WB-G11 PROPOSED, pending Oriid - placeholders like the v5.7 twelve)
    public const float SteamVeilRadius = 4.5f, SteamVeilDuration = 8f, SteamVeilScaldPerSec = 2f;   // sight-blocking cloud, scalds slightly
    public const float BlackIceRadius = 4f, BlackIceDuration = 8f, BlackIceSlowMult = 0.6f;       // ice sheet: enemies slip + slow
    public const float BlackIceSlipImpulse = 2.5f;     // m/s random slide each slip
    public const float BlackIceSlipEvery = 0.9f;       // s between slips
    public const float ConductiveSurgeChainMult = 1.75f;   // chain reach x on top of the Wet bonus
    public const float PrismMistRadius = 5f, PrismMistDuration = 4f;   // dazzle + briefly reveal hide spots / items
    public const float MaelstromRadius = 4.5f, MaelstromDuration = 3f, MaelstromPull = 6f;   // whirlpool pull (m/s) + Wet
    public const float BreakerWaveRadius = 5f, BreakerWavePush = 9f, BreakerWaveDamage = 6f; // knockback + Wet
    // Mud (Oriid A-4): Aqua on dirt -> mud; fire dries it back; mud slows player and enemies (canon range 5-10 %)
    public const float MudSlowMult = 0.925f;           // 7.5 % slower
    public const float MudWetnessPerSpray = 1f;        // a spray soaks a patch fully (wetness 0..1)
    public const float MudDryRatePer10C = 0.02f;       // wetness lost per second per 10 deg C ambient (20 C -> 0.04/s -> ~25 s)
    public const float MudMinDryRate = 0.005f;         // floor so cold mud still dries (very slowly)
    public const float MudStillWetHold = 3f;           // s after the last spray it doesn't dry ("still being wetted")
    public const float MudAt = 0.35f;                  // wetness at / above this = mud
    public const float DefaultAmbientC = 20f;
    // Charge-and-cancel (Oriid A-9): a Tight charge holds indefinitely, no stamina drain at max; a stealth-key tap (RB / Left Ctrl, t75u) cancels free
    // (binding: InputActions.ChargeCancel - the one place)
    // Skills / attributes (alpha foundation, Nov 3 canon + A-2..A-7)
    public const float XpAir = 0.05f, XpDummy = 0.25f, XpEnemy = 1.0f, XpTeacher = 1.5f;   // x per use by target
    public const float XpPerUse = 10f;                 // base XP of one clean use
    public const float XpStatBonusPerPoint = 0.02f;    // x(1 + 0.02 per main-stat point above 10), capped
    public const float XpStatBonusCap = 2.0f;
    public const float XpDominantHand = 1.25f, XpOffHand = 1.0f;   // A-5
    public static readonly float[] SkillLevelXp = { 0, 10, 30, 60, 100, 150, 220, 300, 400, 520, 660 };   // XP to reach level 1..10 (index = level)
    public const int SkillDiscoverMax = 5;             // levels 1-5 discovered (weaker), 5-10 full (WB-G7)
    public const float DiscoveredPotencyAt1 = 0.6f;    // a discovered skill's strength at level 1, rising to 1.0 at level 5
    public const int RevealBlackGap = 20, RevealFullGap = 5;   // A-6 three-tier reveal (attribute points short)
    public const float DualSkillFactorPerLevel = 0.03f; // dual wield efficiency +3 % of the unskilled value per level
    public const float DualTrackingPerLevel = 0.05f;   // lock-on tracking +0.05 per level (0.5 -> 1.0 at 10)
    public const int AttributeStart = 10;              // every attribute's starting base value (0-100 scale)
    // Debug room / Muster Yard (phase 1 core + v6.2.1 districts)
    public const float DebugRoomSize = 40f;            // m square, 1 m grid (Systems Hub core)
    public const float DuelRingRadius = 6f;
    public const float MusterWallRunStripHeight = 4.5f; // PROTOTYPE adult wall-run strip in Parkour Gym
    public const float MusterWallRunStripLength = 12f;  // PROTOTYPE
    // HUD v3.3.1 efficiency pips: < 0.70 = 0, 0.70-0.89 = 1, 0.90-1.04 = 2, >= 1.05 = 3
    public const float PipOne = 0.70f, PipTwo = 0.90f, PipThree = 1.05f;
    // v6 pad remap (Oriid t75u): lock-on magnet + switching, stealth-key double tap. All PROTOTYPE.
    public const float LockMagnetStrength = 1.0f;      // x LockTurnRate: how hard the view is pulled to the locked target
    public const float LockAimAssist = 0.2f;           // mouse yaw damping while locked (light aim assist toward the target)
    public const float LockSwitchStick = 0.8f;         // right-stick deflection that counts as a flick toward another target
    public const float LockSwitchMousePx = 120f;       // mouse travel (px, decaying) that counts as a hard move
    public const float LockSwitchMouseWindow = 0.15f;  // s - the mouse travel decays over this window
    public const float LockSwitchCooldown = 0.35f;     // s between switches (no flicker)
    // ---- v6.2.1 (Oriid pt87u / t88u): light / heavy syncs
    public const float LightSyncMaxDualHold = 1.0f; // PROTOTYPE (Oriid canon, t89u): both hands charging together <= 1.0 s at the first release = LIGHT sync, longer = HEAVY
    public const float PlaceholderHeavyScale = 1.5f;    // PROTOTYPE: PLACEHOLDER heavies = the light effect x1.5 strength / radius
    public const float LightningStrikeDamageMin = 45f, LightningStrikeDamageMax = 90f;   // PROTOTYPE heavy Volt + Dawnlight: main target
    public const float LightningStrikeSplash = 2f;      // PROTOTYPE m splash radius
    public const float LightningStrikeSplashMult = 0.35f; // PROTOTYPE x main damage on splashed foes
    public const float StealthDoubleTapWindow = 0.3f;  // s between two stealth-key taps = crouch toggle
    // ---- v6.2.10 display / HUD / device prompts. PROTOTYPE
    public const float HudRefHeight = 900f;           // PROTOTYPE px: HUD scale 1 at the 1600×900 design height
    public const float HudScaleMin = 0.62f;           // PROTOTYPE
    public const float HudScaleMax = 1.85f;           // PROTOTYPE
    public const float HudUserSizeMin = 0.75f, HudUserSizeMax = 1.5f;   // PROTOTYPE menus overhaul 12/11: Settings > INTERFACE > HUD size range
    public const float StickRepeatDelay = 0.38f, StickRepeatRate = 0.11f;  // PROTOTYPE menus overhaul 12/11: stick in a grid: one step on a tap, repeat after the delay while held
    /// <summary>HUD layout editor: how fast a held D-pad / stick moves a piece (px/s): a tap, after the repeat delay, after HudMoveFastAfter s.</summary>
    public const float HudMoveSlow = 160f, HudMoveMid = 420f, HudMoveFast = 900f, HudMoveFastAfter = 1.2f;   // PROTOTYPE
    public const float HudSplitScaleFloor = 0.5f;     // PROTOTYPE. Short-side scale floor while a viewport is split.
    public const float HudSplitHeight = 500f;         // PROTOTYPE px. Shorter than this counts as a split viewport.
    public const float HudSplitWidth = 1000f;         // PROTOTYPE px. Narrower than this counts as a split viewport.
    public const float HudSplitCardFraction = 0.15f;  // PROTOTYPE. Bottom cards stay under this share of the height.
    public const float HudSplitRowPx = 14f;           // PROTOTYPE. Unscaled height of one thin vitals row.
    public const float HudSplitMarginPx = 8f;         // PROTOTYPE. Vertical padding of the thin vitals block.
    public const float HudSplitSepPx = 2f;            // PROTOTYPE. Gap between the three thin bars.
    public const float DisplayConfirmSeconds = 12f;   // PROTOTYPE s before an unconfirmed display change reverts
    public const float InputDeviceQuiet = 0.45f;      // PROTOTYPE s: ignore the other device's noisy look/stick after a switch
    // v6.2.11 kept the frame count so older tests can wait past the window at 60 fps.
    // v7.0 uses the time constant below. Keyboard Left Ctrl is not delayed.
    public const int PadChordWindowFrames = 8;        // PROTOTYPE
    public const float PadChordWindowSeconds = 8f / 60f; // PROTOTYPE s. Same length as 8 frames at 60 fps, independent of the frame rate.

    // ---- v7.0 universal focus. PROTOTYPE timings, not new effect canon.
    public const float CastTapWindow = 0.16f;       // PROTOTYPE s. Quick tap, and the "released together" window. Separate from the 1.5 s light gate.
    public const float SingleLightMax = 1.5f;       // PROTOTYPE s. Single focus at or under this is light. Over it is heavy.
    public const float SingleChargeCap = 2f;        // PROTOTYPE s. Was 3. One hand's charge bar. Holding here does not fire.
    public const float DualChargeCap = 3f;          // PROTOTYPE s. Was 4. Cap once both hands are in dual focus. A hand already at 2 s stays at 2 s.
    public const float DualHeavyPool = 3f;          // PROTOTYPE s. Pooled hand seconds at or under this is dual light. Over this is dual heavy.
    public const float DualPowerDamage = 1.10f;     // PROTOTYPE. Both hands have the same power equipped, by a normal equip or the dual-wield toggle.
    public const float DawnlightHoverDelay = 0.5f;  // PROTOTYPE s of air after the aimed teleport before hover.
    public const float DawnlightHoverGravity = 0.12f; // PROTOTYPE gravity scale while hovering. Not a flight model.
    public const float DawnlightHoverSink = 0.45f;  // PROTOTYPE m/s downward cap while hovering.
    public const float DawnlightGlideSpeed = 6f;    // PROTOTYPE m/s horizontal glide while hovering.
    public const float DawnlightBounceBonus = 3f;   // PROTOTYPE m. A teleport aimed into a wall reflects off it and goes this much farther (Oriid playtest 12/10).
    public const float DawnlightBounceHeadOn = 0.8f; // PROTOTYPE cos. A look this square to a wall does not bounce (stops on the near side).
    public const float DawnlightBounceLookUp = 0.3f;  // PROTOTYPE. A look this far up a wall always bounces up and away.
    public const float DawnlightHoverMax = 8f;      // PROTOTYPE s. A teleport into open air hovers on its own (toggle) until landing, Crouch, or this cap.
    public const float DawnlightHop = 3.2f;         // PROTOTYPE m/s upward so the teleport has air time. Not a jump move.
    public const float DawnlightBeamLight = 14f;    // PROTOTYPE damage. Not a canon number.
    public const float DawnlightBeamHeavy = 32f;    // PROTOTYPE damage for the charged beam.
    public const float DawnlightExplosionRadius = 1.6f; // PROTOTYPE m. Small impact burst on the heavy beam only.
    public const float DawnlightExplosionDamage = 10f;  // PROTOTYPE. Not canon.
    public const float ChargeBankSeconds = 5f;      // PROTOTYPE s. Retired hold. v7.5 store decays at once. Kept so older reads still compile.
    public const float RamiriDrainSeconds = 4f;     // PROTOTYPE s. Retired linear drain. v7.5 uses the two-stage curve.
    public const float StoreThreshold = 0.50f;      // PROTOTYPE. Above this, R1 stores. At or below, R1 cancels.
    public const float StoreSlowSeconds = 2f;       // PROTOTYPE s. Slow drain.
    public const float StoreSlowLoss = 0.25f;       // PROTOTYPE fraction lost during the slow drain.
    public const float StoreFastSeconds = 1.5f;     // PROTOTYPE s. Fast curve down to empty. Total about 3.5 s.
    public const float ShotHitRadius = 0.55f;       // PROTOTYPE m. Fireball, shard and arc shots are this thick: a near miss on a body still lands.
    public const float ThrumLivingPushMult = 1.6f;  // PROTOTYPE. Thrum's repulsion on a living body is this much harder than on a crate (playtest 12/10).
    public const float ThrumRepelDamageMin = 5f, ThrumRepelDamageMax = 16f;   // PROTOTYPE Force damage of a Thrum single on a living body.
    public const float ThrumWaveCharge = 0.66f;     // PROTOTYPE potency at which a Thrum single also throws a repulsion cone.
    public const float ThrumWaveRange = 7f;         // PROTOTYPE m reach of that cone.
    public const float ThrumWaveConeDeg = 35f;      // PROTOTYPE half-angle of that cone.
    public const float DawnlightLancePierceShare = 0.7f;   // PROTOTYPE. Charged beam damage on each body past the first (playtest 12/10 lance).
    public const float DawnlightLanceReach = 14f;   // PROTOTYPE m the charged beam runs on past the first body.
    public const float DawnlightLanceWidth = 0.75f;  // PROTOTYPE m. How near the line a body must be for the charged beam to run through it.
    public const float FriendlyFireScale = 0.6f;    // PROTOTYPE. Allies hit by your powers take this share of the damage (Oriid playtest 12/10: allies must be hurtable).
    public const float DualRechargeDelay = 1.0f;    // PROTOTYPE s. After a dual fires, the hand still held waits this long, then recharges from 0 (Oriid playtest 12/10).
    public const float ComboReleaseWindow = 0.15f;  // PROTOTYPE s. Both triggers released inside this fire the combo slot.
    public const float JoinThreshold = 0.25f;       // PROTOTYPE. At or below, the other hand fires its own light. Above, it flavors the heavy.
    public const float FlavorLinger = 0.5f;         // PROTOTYPE s. A flavor mist stays up this long.
    public const float SelfHitScale = 0.35f;        // PROTOTYPE. Combined casts also hit the caster, at this fraction.
    public const float SynergyBonus = 0.25f;        // PROTOTYPE extra damage for a flagged pair. Immune targets skip it.
    public const float TwoHandChordWindow = 0.12f;  // PROTOTYPE s. Square after the trigger still counts as the chord.
    public const float ThrumTcRam = 10f;            // PROTOTYPE m. Twin-Cast Thrum heavy. Not the 7 m shockwave.
    public const float DrawTcPull = 7f;             // PROTOTYPE m. Twin-Cast Draw light.
    public const float DrawTcWellSeconds = 2f;      // PROTOTYPE s. Twin-Cast Draw heavy. Not the 9 m blast.
    public const float ChargeFillSeconds = 0.7f;    // PROTOTYPE s. One completed fill. Old 8 s dual pool × 0.70 / 8. No extra 15% cut.
    // 12/13 power flair pass (Oriid: "the powers lost their visual flair"). Hand circle in the world at the casting hand,
    // wind-up particles into it, a peak flash on release, a soft fade, and a trail on every thrown shot.
    public const float FlairSigilRadius = 0.17f;     // PROTOTYPE m. Hand circle radius at the start of a charge.
    public const float FlairSigilFullRadius = 0.3f;  // PROTOTYPE m. Hand circle radius at full charge.
    public const float FlairSigilAppear = 0.12f;     // PROTOTYPE s. Wind-up: the circle opens this fast (with a small overshoot).
    public const float FlairSigilFade = 0.25f;       // PROTOTYPE s. A charge let go without a cast fades out this long, never pops.
    public const float FlairFlashLife = 0.38f;       // PROTOTYPE s. Peak on release: the circle blows out and fades over this.
    public const float FlairFlashLight = 1.8f;       // PROTOTYPE light energy of the release flash at full charge.
    // 12/13 flair round 3: body auras (PowerAura.cs)
    public const float AuraShellAlpha = 0.07f;          // PROTOTYPE the old capsule shell is only a faint sheen now
    public const float AuraShellAlphaLight = 0.12f;     // PROTOTYPE Dawnlight's shell
    public const float AuraShellGlow = 0.2f;            // PROTOTYPE shell emission (was 1.6: a glowing capsule)
    public const float AuraLight = 0.9f;                // PROTOTYPE embodied body light (was 2.2, Dawnlight 4: it flooded the floor)
    public const float AuraLightRange = 3f;
    public const float AquaFilmAlpha = 0.025f;          // PROTOTYPE Aqua bubble: alpha face-on (was a 0.16 blue ball)
    public const float AquaFilmEdge = 0.28f;             // PROTOTYPE extra alpha at the silhouette (fresnel)
    public const float AquaFilmShellAlpha = 0.06f;
    // 12/13 flair round 5: weather flair (World/WeatherFlair.cs)
    public const float WeatherDriftWind = 0.35f;        // PROTOTYPE grid wind strength from which grit and leaves blow past the player
    // 12/13 flair round 4: foe flair (Powers/FoeFlair.cs)
    public const int FoeFlairMax = 8;                   // PROTOTYPE only the 8 foes nearest the camera wear the flair (draw budget)
    public const float FoeFlairNear = 32f;              // PROTOTYPE metres from the camera
    public const float FoeFlairEmberIdle = 0.45f;       // PROTOTYPE ember amount at rest (1 = in fury or at the end of a wind-up)
    public const float FoeFlairGlintFrom = 0.6f;        // PROTOTYPE the glint starts at 60% of the wind-up and peaks at the hit
    public const float FoeFlairGlintLight = 1.6f;       // PROTOTYPE light at a perilous glint's peak
    public const float FoeFlairFuryLight = 1.2f;        // PROTOTYPE pulsing light round a raging Warden / unleashed Hulk      // PROTOTYPE the hex line shell (was 0.85, glowing)             // PROTOTYPE metres (was 4.5)
    public const float AuraOverflowLevel = 0.8f;        // PROTOTYPE not embodied: depth Flood (0.8) or Brim spills an aura while charging
    public const float AuraOverflowCharge = 0.35f;      // PROTOTYPE from this fraction of a full charge
    public const float AuraOverflowStrength = 0.5f;     // PROTOTYPE at a full charge, half an embodied aura
    public const float HandCircleTraceSeconds = 3f; // PROTOTYPE s. How long the hand star takes to draw once. The old single-hand ring pace. Not a fill and not a light/heavy gate.
    public const float AimedTeleportStart = 25f;    // PROTOTYPE m. Aimed-teleport range when a dual-heavy aim begins. Not a Flash Step distance.
    public const float AimedTeleportMax = 100f;     // PROTOTYPE m. Aimed-teleport cap. Not the beam range and not Flash Step.
    public const int ChargeBankMax = 8;             // Shared stored charges. Each hand also has one live slot that is not part of this cap.
    public const float ChargeStoreHold = 6f;        // PROTOTYPE s. Stored charges stay whole this long, then drain.
    public const float ChargeStoreDrain = 5f;       // PROTOTYPE s. Gradual drain of the shared store after the hold.
    public const int ChargeCostSingleLight = 2;
    public const int ChargeCostSingleHeavy = 3;
    public const int ChargeCostDualLight = 4;
    public const int ChargeCostDualHeavyMin = 6;    // Inclusive. Per-power values inside this range are not approved.
    public const int ChargeCostDualHeavyMax = 10;
    public const float FlashStepMax = 5f;           // PROTOTYPE m. Flash Step travel cap. Not an aimed-teleport cap. Playtest key cast.flash_step_max.

    // ---- Own-power slots (Nov 8). Radii are the stated Pyre / Draw measures.
    // No approved Pyre direct-hit number exists in git or the branch archive. These two are prototypes so the hit is separate from the 5/s burn.
    public const float TeenFightDistance = 6f;      // PROTOTYPE [GUESS] audit 12/16: the teen job's footpad steps out this far ahead
    public const float FocusScatterDamage = 60f;    // PROTOTYPE audit 12/16: the whole fan at full charge
    public const float FocusLanceDamage = 45f;      // PROTOTYPE audit 12/16
    public const float FocusLobDamage = 50f;        // PROTOTYPE audit 12/16
    public const float FocusMineDamage = 80f;       // PROTOTYPE audit 12/16: each mine
    public const float PyreImpactMin = 20f;         // PROTOTYPE. Not burn damage. Audit 12/16: was 8; with the fodder bonus a plain cast now equals one cleaver swing (32 to 51).
    public const float PyreImpactMax = 32f;         // PROTOTYPE. Audit 12/16: was 16.
    public const float DrawPullRadius = 7f;         // m. Dual-light pull. Nov 8.
    public const float DrawBlastRadius = 9f;        // m. Dual-light outward blast. Nov 8.
    public const float DrawLightObjectMass = 8f;    // kg. The yard light crate. Not a new mass ruling.
    public const float DrawHeavyActorMass = 320f;   // kg. The hulk, the only actor the data marks as the heavy tank.

    // ---- v7.3 Aqua and the Pyre heavy fireball. PROTOTYPE baselines, not recovered rulings.
    public const float PyreMassiveRadius = 9f;       // Retired dual-heavy radius. The mininuke uses PyreNukeRadius.
    public const float PyreFireballSpeed = 80f;     // PROTOTYPE m/s.
    public const float PyreSplashCharge = 0.80f;    // PROTOTYPE. Above this, the fireball splashes.
    public const float PyreSplashRadius = 2f;       // PROTOTYPE m.
    public const float PyreSplashDamage = 6f;       // PROTOTYPE.
    public const float PyreFlameSeconds = 5f;       // PROTOTYPE s. Stops here even if the trigger stays down.
    public const float PyreFlameRange = 8f;         // PROTOTYPE m.
    public const float PyreFlamePoolPercent = 8f;   // PROTOTYPE. Percent of the Ramiris pool spent per second.
    public const float PyreFlameTick = 0.2f;        // PROTOTYPE s between ignite ticks.
    public const float PyreFlameDamage = 4f;        // PROTOTYPE per tick.
    public const float PyreHeatRadius = 8f;         // PROTOTYPE m. Dual-light heat wave. Replaces the 4.5 m fireball.
    public const float PyreHeatLife = 6f;           // PROTOTYPE s.
    public const float PyreHeatRate = 0.25f;        // PROTOTYPE. Multiplied by conductivity / capacity.
    public const float HoarfrostShardSpeed = 80f;   // PROTOTYPE m/s. Same flight as the fireball.
    public const float HoarfrostSplashCharge = 0.80f; // PROTOTYPE. Above this, the shard splashes.
    public const float HoarfrostSplashRadius = 2f;  // PROTOTYPE m.
    public const float HoarfrostSplashDamage = 6f;  // PROTOTYPE.
    public const float HoarfrostImpactMin = 8f;     // PROTOTYPE. Direct hit at a tap.
    public const float HoarfrostImpactMax = 18f;    // PROTOTYPE. Direct hit at full potency.
    public const float HoarfrostFlameSeconds = 5f;  // PROTOTYPE s. Frost thrower cap.
    public const float HoarfrostFlameRange = 8f;    // PROTOTYPE m.
    public const float HoarfrostFlamePoolPercent = 8f; // PROTOTYPE. Percent of the pool per second.
    public const float HoarfrostFlameTick = 0.2f;   // PROTOTYPE s.
    public const float HoarfrostFlameDamage = 4f;   // PROTOTYPE per tick.
    public const float HoarfrostColdRadius = 8f;    // PROTOTYPE m. Dual-light cold wave.
    public const float HoarfrostColdLife = 6f;      // PROTOTYPE s.
    public const float HoarfrostColdRate = 0.25f;   // PROTOTYPE. Times conductivity / capacity, toward cold.
    public const float HoarfrostFreezeAt = 0.55f;   // PROTOTYPE. Signed heat at or below this freezes. Wet freezes sooner.
    public const float PyreNukeRadius = 12f;        // PROTOTYPE m. Dual-heavy mininuke. Replaces the 9 m fireball.
    public const float PyreNukeDamage = 40f;        // PROTOTYPE.
    public const float PyreNukePush = 14f;          // PROTOTYPE. Outward, then the inward pull uses the same strength.
    public const float PyreNukeExplode = 0.35f;     // PROTOTYPE s before the implode.
    public const float PyreNukeImplode = 0.55f;     // PROTOTYPE s of inward pull.
    public const float PyreNukeImplodeScale = 2.6f; // PROTOTYPE. Inward impulse over the outward push.
    public const float AquaHealMin = 12f;            // PROTOTYPE. Close heal at a tap.
    public const float AquaHealMax = 24f;            // PROTOTYPE. Close heal at a full charge.
    public const float AquaHealConeDeg = 65f;       // PROTOTYPE half-angle in front of the view where healing water finds an ally (playtest 12/10).
    // Playtest 12/10: per-part status from power shots (Powers/PartStatus.cs). Claude DRAFT.
    public const float ThrumWaveTrauma = 0.28f;    // PROTOTYPE: camera kick when a strong Thrum push goes out (12/11 feel)
    public const float PartFrostSeconds = 4f;      // PROTOTYPE: an iced hand/feet lasts this long
    public const float PartBurnSeconds = 3f;       // PROTOTYPE: burning feet/head mark
    public const float PartShockSeconds = 1.5f;    // PROTOTYPE: jolted limb mark
    public const float PartBurnBlind = 0.6f;       // PROTOTYPE: a burning head blinds (stun) this long
    public const float PartShockSeize = 0.5f;      // PROTOTYPE: jolted legs seize (stun) this long
    public const float AquaHealReach = 4.5f;         // PROTOTYPE m. Healing water reaches an ally this close.
    public const float AquaHealRate = 12f;           // PROTOTYPE HP/s while an ally is in that reach.
    public const float AquaMagnetRange = 6f;         // PROTOTYPE m. The player is pulled toward a locked or nearby ally.
    public const float AquaMagnetStrength = 7f;      // PROTOTYPE m/s. The ally is not moved.
    public const float AquaNpcMagnet = 0.45f;        // PROTOTYPE. Lock magnet on a non-ally while Aqua is held.
    public const float AquaHoseGate = 2f;            // PROTOTYPE s without an ally heal before the stream starts.
    public const float AquaHoseSeconds = 5f;         // PROTOTYPE s. Same cap as the flamethrower.
    public const float AquaHoseRange = 8f;           // PROTOTYPE m.
    public const float AquaHosePush = 9f;            // PROTOTYPE m/s. Weaker than a fire hose.
    public const float AquaHosePoolPercent = 8f;     // PROTOTYPE. Percent of the pool per second.
    public const float AquaWardSendRange = 12f;     // PROTOTYPE m. A full dual-light release can reach allies this far.
    public const float AquaWardTargets = 3f;        // PROTOTYPE. One release shields up to this many people.
    public const float AquaHeldShield = 60f;        // PROTOTYPE HP. The shield that stays on the caster while the dual light is held.
    public const float AquaRankSpl = 1f;            // PROTOTYPE. Healing water. A greater rank overwrites a lesser one.
    public const float AquaRankSph = 2f;            // PROTOTYPE. Water stream.
    public const float AquaRankDpl = 3f;            // PROTOTYPE. Held shield and the sent healing bubble.
    public const float AquaRankDph = 4f;            // PROTOTYPE. Bubble dome.
    public const float AquaWardLife = 7f;            // PROTOTYPE s. Personal bubble.
    public const float AquaWardShield = 60f;         // PROTOTYPE temporary HP. Ends when this breaks or the life does.
    public const float AquaWardHeal = 8f;            // PROTOTYPE HP/s inside the personal bubble.
    public const float AquaDomeRadius = 8f;          // PROTOTYPE m.
    public const float AquaDomeActive = 6f;          // PROTOTYPE s. The visual dissolve starts. Effects are still on.
    public const float AquaDomeEffects = 7f;         // PROTOTYPE s. Block, heal, thermal clear, and ally-shield block stop here.
    public const float AquaDomeGone = 8f;            // PROTOTYPE s. The dissolve finishes and the dome is removed.
    public const float AquaDomeHeal = 6f;            // PROTOTYPE HP/s for everyone inside the dome.
    public const float AquaWallDistance = 3.5f;      // PROTOTYPE m. Placed ahead of the aim.
    public const float AquaWallWidth = 4f;           // PROTOTYPE m.
    public const float AquaWallHeight = 2.5f;        // PROTOTYPE m.
    public const float AquaWallLife = 8f;            // PROTOTYPE s.
    public const float AquaWallDurability = 80f;     // PROTOTYPE. Hits that cross the face spend this. The hit does not leak through.
    public const float AquaBubbleDurability = 60f;  // PROTOTYPE. Embodiment bubble. Not a new charge cost.
    // NEW provisional own-power duals. Not recovered pair effects.
    public const float HoarfrostBurstRadius = 3.5f;
    public const float HoarfrostDeepRadius = 6.5f;   // PROTOTYPE m. Frost-mist cloud radius. Not the aim distance.
    public const float HoarfrostHeavyRange = 100f;   // PROTOTYPE m. Dual-heavy aim only. Single-hand Hoarfrost stays KineticRange (25).
    public const float HoarfrostMistFade = 6f;       // PROTOTYPE s. Visual fade starts. Effects still run until mist_life.
    public const float HoarfrostMistLife = 7f;       // PROTOTYPE s. Sight, chill, and stun extension stop.
    public const float HoarfrostMistGone = 8f;       // PROTOTYPE s. The fading cloud is removed.
    public const float HoarfrostMistFadeAlpha = 0.30f; // PROTOTYPE. Opacity the fade eases toward.
    public const float HoarfrostMistStun = 3f;       // PROTOTYPE s. Burst stun. It does not count down while inside.
    public const float HoarfrostMistSink = 2.2f;     // PROTOTYPE m. How far the cloud drops while it fades.
    public const float VoltArcSpeed = 80f;          // PROTOTYPE m/s. Arc flash, same flight as the fireball.
    public const float VoltSplashCharge = 0.80f;     // PROTOTYPE. Splash starts above this fraction of the single bar.
    public const float VoltSplashRadius = 2f;        // PROTOTYPE m.
    public const float VoltSplashDamage = 6f;        // PROTOTYPE.
    public const float VoltWetBonus = 1.5f;          // PROTOTYPE. Shock damage multiplier on a wet target.
    public const float VoltConductMin = 0.40f;       // PROTOTYPE. A material below this does not pass a shock onward.
    public const float VoltConductRadius = 1.6f;     // PROTOTYPE m. One hop to bodies touching the struck material, or this close.
    public const float VoltWetConduct = 0.55f;       // PROTOTYPE. Wet raises conductivity to at least this.
    public const float ElecMetal = 1.00f;            // PROTOTYPE. High. Passes a shock.
    public const float ElecSludge = 0.45f;           // PROTOTYPE. Medium. Just clears the conduct gate.
    public const float ElecCrystal = 0.35f;          // PROTOTYPE. Below the gate unless wet.
    public const float ElecDebris = 0.15f;           // PROTOTYPE.
    public const float ElecTimber = 0.08f;           // PROTOTYPE. Wood does not pass a shock.
    public const float ElecStone = 0.05f;            // PROTOTYPE. Stone does not pass a shock.
    public const float VoltLightningSeconds = 5f;    // PROTOTYPE s. Force lightning cap.
    public const float VoltLightningRange = 8f;      // PROTOTYPE m.
    public const float VoltLightningDamage = 5f;     // PROTOTYPE per tick.
    public const float VoltLightningTick = 0.2f;     // PROTOTYPE s.
    public const float VoltLightningPool = 8f;       // PROTOTYPE percent of the Ramiris pool per second.
    public const float VoltLightningChain = 4.5f;    // PROTOTYPE m. Jump reach from a struck body to the next (was 3.5, one jump).
    public const float VoltLightningHops = 5f;       // PROTOTYPE. Most jumps one lightning tick can chain (playtest 12/10: chain more).
    public const float VoltGazePull = 1f;            // PROTOTYPE s. Faint pull starts.
    public const float VoltGazeCapture = 2f;         // PROTOTYPE s. The object is stored over the shoulder.
    public const float VoltPullSpeed = 4f;           // PROTOTYPE m/s.
    public const float VoltHoldGap = 0.15f;          // PROTOTYPE m. Stand-off past the capsule and the piece.
    public const float VoltCaptureLife = 12f;        // PROTOTYPE s. Stored metal drops if it is not fired.
    public const float VoltCaptureMax = 3f;          // PROTOTYPE pieces.
    public const float VoltDetectorRange = 18f;      // PROTOTYPE m.
    public const float VoltRailDamage = 16f;         // PROTOTYPE per captured piece.
    public const float VoltRailSpeed = 90f;          // PROTOTYPE m/s.
    public const float VoltRailRange = 40f;          // PROTOTYPE m.
    public const float VoltEmbodyMelee = 0.65f;      // PROTOTYPE. Fraction of melee damage that still lands.
    public const float VoltEmbodyRadius = 2.4f;      // PROTOTYPE m. Incoming projectiles stop inside this.
    public const float ThrumPulseRadius = 4f;
    public const float ThrumShockRadius = 7f;
    public const float ThrumPulsePush = 8f;
    public const float ThrumShockPush = 16f;
    public const float ThrumShockDamage = 10f;

    public const float FeelGap = 3f;                 // PROTOTYPE [GUESS] m. Sprint jump across the first beat.
    public const float FeelRail = 1f;                // PROTOTYPE [GUESS] m. Waist-high rail for the run-up vault.
    public const float FeelLedge = 1.5f;             // PROTOTYPE [GUESS] m. Chest-high mantle. Under the 1.63 m reach.
    public const float FeelBeam = 1.5f;              // PROTOTYPE [GUESS] m. Underside of the duck beam. Between crouch and stand.
    public const float FeelWallLedge = 2f;           // PROTOTYPE [GUESS] m. Wall-run shelf. Inside the 2.5 m catch.
    public const float FeelDrop = 2.5f;              // PROTOTYPE [GUESS] m. Drop into the dummy pit.

    public const float BreakBayOffset = 14f;        // PROTOTYPE m. Side bay, +X from the dummy, off the locked course line.
    public const float BreakTelegraph = 0.75f;      // PROTOTYPE s. Dust before a span with no supports falls. Inside 0.5–1.0.
    public const float BreakCrack = 0.35f;          // PROTOTYPE s. Crack and dust, then the pillar crumbles. Inside 0.3–0.4. Not a dodge window.
    public const float BreakSpanSettle = 0f;       // PROTOTYPE m. One support left. 0 = the span stays level. Not locked.
    public const float BreakSpanLean = 0f;         // PROTOTYPE rad. One support left. 0 = no lean. Not locked.
    public const float BreakSag = 0.35f;            // PROTOTYPE m. Both supports gone: the warning drop before the span falls.
    public const float BreakTelegraphSag = 0.2f;    // PROTOTYPE m. Extra drop during that warning.
    public const int BreakShardCap = 12;            // PROTOTYPE live colliding shards. Sleep or skip the rest. Do not raise this to save frame time.
    public const float BreakPlayerCrush = 25f;      // PROTOTYPE. Moderate. A crush never spends the last HP.
    public const float BreakCrushStagger = 0.6f;    // PROTOTYPE s. Knockdown.
    public const float BreakCrushLight = 8f;        // PROTOTYPE
    public const float BreakCrushMedium = 25f;      // PROTOTYPE. Knockdown, not a kill.
    public const float BreakCrushHeavy = 80f;       // PROTOTYPE. Likely kill on a dummy or crate.
    public const float BreakNoiseRadius = 18f;      // PROTOTYPE m. Loud collapse. Enemies already hear WorldNoise.
    public const float BreakThrownHeavyDamage = 20f;// PROTOTYPE. A festival rock is 5, so a rock does not break a prop.
    public const int BreakCrateShards = 8;          // PROTOTYPE prepared pieces on the swap-break crate. Cut these before pillar slots.
    public const int BreakPillarReserve = 4;        // PROTOTYPE live slots held for pillar rubble. Not a locked piece count.
    public const int BreakPillarShards = 3;         // PROTOTYPE pieces asked for when a pillar crumbles. Not a locked count.
    public const float BreakStump = 0.5f;           // PROTOTYPE m. Static remnant. Inside 0.4–0.6, under the 1 m rail.
    public const float BreakRubble = 0.44f;         // PROTOTYPE m. Colliding piece. At least one 0.22 m tell cell.
    public const float BreakSettleSpeed = 0.22f;    // PROTOTYPE m/s. Supported on the pad and slower than this, a piece freezes.
    public const float BreakSettleGap = 0.2f;       // PROTOTYPE m. Support ray. Longer than this is still in the air.

    public const int SessionLogMaxBytes = 4000000;   // PROTOTYPE. One log part, then the next file.
    public const int SessionLogMaxParts = 4;         // PROTOTYPE. After this the log writes one capped line and stops.
    public const float SessionLogPerfSeconds = 1f;   // PROTOTYPE. Seconds between fps samples.

    // ---- Festival public spare polish (claude/festival-spare-polish) ----
    public static readonly bool SpareJumpAttackCrowd = true;  // PROTOTYPE [GUESS]. The F2 / --festival-spare jump spawns the attack crowd like the full flow. --spare-quiet turns it off.
    public static readonly bool SpareHidesCheckpointSigns = true; // PROTOTYPE. Hide the debug Checkpoint_* signs while the spare prompt is up, so they do not sit under it.
    public const float SparePromptPixelSize = 0.0007f;  // PROTOTYPE [GUESS]. Fixed screen size now (was 0.005 world size): up close the 3D Spare / Finish filled the screen. Flat read top-left is unchanged.
    public const float SpareWalkPixelSize = 0.0007f;    // PROTOTYPE [GUESS]. Fixed screen size, same scale as the prompt (was 0.0045 world size).

    // ---- Low-poly human player (placeholder body until Framer's rig; Oriid 12/01 picked the built-in human) ----
    public static readonly bool HumanPlayerModel = true;  // PROTOTYPE. false = the old capsule + visor read.
    public const float HumanPoseBlend = 18f;            // PROTOTYPE [GUESS] 1/s. How fast joints ease toward the target pose.
    // Rigged player body (12/13, SkinnedBody): the secondary layer over the rig's joints.
    public const float SkinWristFollow = 14f;           // PROTOTYPE [GUESS] 1/s. How fast a lagging wrist catches its forearm (lower = more follow-through).
    public const float SkinTailStiffness = 90f;         // PROTOTYPE [GUESS] coat-tail spring stiffness (1/s^2).
    public const float SkinTailDamping = 11f;           // PROTOTYPE [GUESS] coat-tail spring damping (1/s).
    public const float SkinHardLandSpeed = 13f;       // PROTOTYPE m/s fall speed at touchdown for the hard landing (a plain jump lands at ~9.7; ~4 m drop)
    public const float SkinHardLandLen = 0.75f;       // PROTOTYPE s the hard landing holds the body
    public const float SkinHitClipLen = 0.4f;         // PROTOTYPE s a light hit's flinch
    public const float SkinHitWeight = 0.85f;         // PROTOTYPE 0-1 how much of the flinch shows at the blow (fades out)
    public const float HumanStrideWalk = 1.05f;         // PROTOTYPE [GUESS] m per step at walk speed.
    public const float HumanStrideSprint = 1.7f;        // PROTOTYPE [GUESS] m per step at full sprint.
    public const float HumanSwingWalk = 0.5f;           // PROTOTYPE [GUESS] rad thigh / arm swing at walk.
    public const float HumanSwingSprint = 0.95f;        // PROTOTYPE [GUESS] rad thigh / arm swing at full sprint.
    public const float HumanLeanRun = 0.06f;            // PROTOTYPE [GUESS] rad forward lean at run.
    public const float HumanLeanSprint = 0.22f;         // PROTOTYPE [GUESS] rad extra forward lean at full sprint.
    public const float HumanCrouchDrop = 0.36f;         // PROTOTYPE [GUESS] m the hips drop in a crouch (pose, not a squash).
    public static readonly bool HumanNpcModels = true;   // PROTOTYPE. Festival NPCs, the attack crowd, guards and scripted cultists use the human rig too.
    // Festival scenes lane (12/11): the loading cover (UI/LoadVeil.cs)
    public const int VeilSettleFrames = 12;           // PROTOTYPE [GUESS]. Frames drawn after the start is built before the cover lifts.
    public const float VeilSettleSeconds = 0.5f;      // PROTOTYPE [GUESS]. And at least this long (the camera settles behind the player).
    public const float VeilFadeSeconds = 0.45f;       // PROTOTYPE [GUESS].
    public const float VeilMaxSeconds = 30f;          // PROTOTYPE [GUESS]. It never stays up longer than this.
    public const float HumanChildHeadScale = 1.2f;      // PROTOTYPE [GUESS]. The kid's head reads bigger than a scaled adult's.

    public const float HelpPanelWidthFrac = 0.4f;       // PROTOTYPE [GUESS]. Controls cheat-sheet width (was 0.56 with no backing; it ran across the player).

    // Lockdown, Day 1 scaffold (design pass 09-24 §12-14). Layout numbers only; no design numbers exist yet.
    public const float LockdownDoorInset = 4f;          // PROTOTYPE [GUESS]. Each parent's door sits this far inside its plaza gate sign.
    public const float LockdownReach = 2.6f;            // PROTOTYPE [GUESS]. Knock / rest prompt radius (flat metres).
    public const float LockdownWhistleEvery = 9f;       // PROTOTYPE [GUESS]. Seconds between the nomad's night whistles ("same interval twice").

    // Morale gaps from offload §8.5 ("not wired yet"). Every number is unsourced.
    public const float MoraleShakenSpacing = 1.4f;      // PROTOTYPE [GUESS]. Shaken agents' attack cooldowns are this many times longer (F3 morale.shaken_spacing).
    public const float MoraleAllyDeathPenalty = 15f;    // PROTOTYPE [GUESS]. Morale lost when a non-Warden ally dies nearby (F3 morale.ally_death).
    public const float MoraleAllyDeathRadius = 12f;     // PROTOTYPE [GUESS]. Same 12 m as the numbers term.
    public const float MoraleBurnPerSecond = 6f;        // PROTOTYPE [GUESS]. Morale lost per second while burning (F3 morale.burn_per_s).
    public const float MoraleRecoverDelay = 5f;         // PROTOTYPE [GUESS]. Seconds with nobody within 12 m before morale recovers.
    public const float MoraleRecoverPerSecond = 3f;     // PROTOTYPE [GUESS]. Recovery toward the agent's base value.

    // Stuck hints (offload 8.10): Gentle is the default (Oriid via widget 11/30). N starts at 3 failures or 4 minutes [GUESS].
    public const float StuckHintFails = 3f;             // PROTOTYPE [GUESS]. F3 hints.fails.
    public const float StuckHintMinutes = 4f;           // PROTOTYPE [GUESS]. F3 hints.minutes.
    public const float StuckBeaconHeight = 14f;         // PROTOTYPE [GUESS]. The world tell: a light column over the goal.

    // Campaign Acts 1-5 [DRAFT - Claude] (Oriid 12/02: drafts allowed). Every number is unsourced.
    public const float CampaignCascadeSeconds = 75f;    // PROTOTYPE [GUESS]. Act 1 Second Cascade: hold the plaza this long.
    public const float CampaignWaveEvery = 2.5f;        // PROTOTYPE [GUESS]. Seconds between spawns in a wave.
    public const int CampaignWaveCap = 8;               // PROTOTYPE [GUESS]. Most enemies alive at once in a wave.
    public const float CampaignThrallHit = 14f;         // PROTOTYPE [GUESS]. A Thrall lunge on the adult player (Thralls were kid-only).
    public const float CampaignHulkHit = 45f;           // PROTOTYPE [GUESS]. A Hulk slam on the adult player.
    public const float CampaignPriestHealthMult = 3f;   // PROTOTYPE [GUESS]. Priests are cultists with this much more health.
    public const float CampaignCassiusHealthMult = 6f;  // PROTOTYPE [GUESS].
    public const float CampaignMerrickHealthMult = 1.5f; // PROTOTYPE [GUESS]. Wade Merrick (a Hulk stand-in).
    public const float CampaignTrialDuelHealthMult = 1.6f; // PROTOTYPE. The Chapter 1 trial paymaster: a cultist who duels as an elite.
    public const int CampaignSealPerSpared = 15;        // PROTOTYPE [GUESS]. Seal integrity lost per spared priest in Act 4.
    public const int CampaignSealPerAlive = 10;         // PROTOTYPE [GUESS]. Seal integrity lost per unhunted priest.

    // Combat feel (Oriid 12/02 "make the game better")
    public const float EnemyHurtFlash = 0.12f;          // PROTOTYPE [GUESS]. Seconds an enemy glows white when hurt.
    public const float EnemyHurtShove = 2.2f;           // PROTOTYPE [GUESS]. Impulse (per 75 kg) pushing a hurt enemy back.
    public const float BossPhaseAt1 = 0.66f;            // PROTOTYPE [GUESS]. Boss health fraction for phase 2.
    public const float BossPhaseAt2 = 0.33f;            // PROTOTYPE [GUESS]. Boss health fraction for phase 3.
    public const float BossPhaseSpeed = 1.25f;          // PROTOTYPE [GUESS]. Boss speed multiplier per phase.
    public const float SubtitleSeconds = 4.5f;          // PROTOTYPE [GUESS]. How long a world line or boss bark stays up.
    public const float TalkFloatHeight = 2.25f;         // PROTOTYPE [GUESS]. Style C: metres above a speaker's feet where the line floats.
    public const float TalkFloatRange = 18f;            // PROTOTYPE [GUESS]. Style C: a speaker further than this talks in style B.
    public const int SubtitleMaxChars = 140;            // PROTOTYPE [GUESS] (12/13): a paragraph shown as subtitles splits at sentence ends into pieces this long.
    public const float TalkFadeSeconds = 0.06f;         // PROTOTYPE [GUESS]. A talk card fades in over this (12/13: near instant, the beat is on screen at once).
    public const float TalkReach = 2.6f;                // PROTOTYPE [GUESS]. E (or the talk ring, 12/09) starts a talk within this.
    // Campaign upgrades [DRAFT - Claude] (one pick per King's Trial crown and per 3 Field Grammar fragments; rank 3 max)
    // Cutscenes and dev tools (v9 M0)
    public const float CutsceneSkipHold = 0.6f;         // PROTOTYPE [GUESS] s. Hold Jump this long to skip a cutscene.
    public const float CutsceneMaxShotSeconds = 20f;    // PROTOTYPE [GUESS] s. Longest single shot a cutscene file may ask for.
    public const float CutsceneMaxSeconds = 90f;        // PROTOTYPE [GUESS] s. Longest whole cutscene ("short to medium").
    public const int CutsceneMaxRow = 24;               // PROTOTYPE [GUESS]. Most bodies one actor row may place.
    public const float CutsceneAnswerAt = 0.6f;         // PROTOTYPE [GUESS]. Fraction of a shot after which the crowd's answer shows.
    public const float DevShotAfterSeconds = 3f;        // PROTOTYPE [GUESS] s. Default wait before --shot saves its picture.
    public const float DevDumpAfterSeconds = 2f;        // PROTOTYPE [GUESS] s. Default wait before --dump-state writes its file.
    // v10 crash hunt (12/11): --crash-bot (Debug/CrashBot.cs)
    public const float CrashBotTimeLimit = 1800f;      // PROTOTYPE s game time before the bot stops
    public const int CrashBotChapters = 5;             // PROTOTYPE chapters it plays through (festival, lockdown, ...)
    public const float CrashBotHitchMs = 150f;         // PROTOTYPE ms: a frame slower than this is listed (the cloud box is slow)
    public const float CrashBotSettle = 2f;            // PROTOTYPE s after a chapter starts before the first visit
    public const float CrashBotChapterSeconds = 300f;  // PROTOTYPE s per chapter at most
    public const float CrashBotReach = 260f;           // PROTOTYPE m: people further than this from the start are not in the scene
    public const int CrashBotMaxTargets = 45;          // PROTOTYPE visits per chapter
    public const float CrashBotReloadSeconds = 90f;    // PROTOTYPE s: a reload that hasn't resumed its quest by then is an error (12/13)
    public const float CrashBotSoftLockSeconds = 90f;  // PROTOTYPE s of story steps on one quest before it counts as a soft-lock (12/13)
    public const float DevBotStepSeconds = 0.4f;        // PROTOTYPE [GUESS] s. How often --campaign-bot finishes the current objective.
    public const float TrialReachMargin = 0.85f;        // PROTOTYPE [GUESS]. A trial gap must fit inside this fraction of the modelled jump.
    public const float TrialMaxStepUp = 1.6f;           // PROTOTYPE [GUESS] m. Tallest rise between two trial platforms (apex ~2.3 m, mantle reach ~1.6 m).

    // ---- v9 powers pass (Claude's design, not signed off) ----
    public const float MarkedDamageMult = 1.25f;       // PROTOTYPE [GUESS]: revealed foes take this much more
    public const float RattledDamageMult = 1.3f;       // PROTOTYPE [GUESS]: foes rattled by Thrum take this much more
    public const float RattledDuration = 5f;           // PROTOTYPE [GUESS]: seconds a Thrum hit keeps a guard open
    public const float RattleFlinch = 0.3f;            // PROTOTYPE [GUESS]
    public const float DazzleFlinch = 0.35f;           // PROTOTYPE [GUESS]
    public const float JoltStagger = 0.4f;             // PROTOTYPE [GUESS]: a charged foe hit mid-windup loses the attack
    public const float SyncStrikeRadius = 3.5f;        // PROTOTYPE [GUESS]: how far a sync strike spreads its mark
    public const float SyncStrikeRefund = 6f;          // PROTOTYPE [GUESS]: energy handed back per sync strike
    public const float SyncDischargePerStack = 0.35f;  // PROTOTYPE [GUESS]: bonus damage share per charge stack spent
    public const float SyncFlareBonus = 0.4f;          // PROTOTYPE [GUESS]
    public const float SyncBlindsideBonus = 0.75f;     // PROTOTYPE [GUESS]
    public const float CompanionHealth = 140f;         // PROTOTYPE [GUESS]
    public const float CompanionSpeed = 5.2f;          // PROTOTYPE [GUESS] m/s
    public const float CompanionFollow = 2.6f;         // PROTOTYPE [GUESS] how close the companion stands to the player
    public const float CompanionReach = 1.8f;          // PROTOTYPE [GUESS] how close it stands to a foe it is fighting
    public const float CompanionSight = 14f;           // PROTOTYPE [GUESS] it joins fights this near
    public const float CompanionLeash = 25f;           // PROTOTYPE [GUESS] further than this from the player, it steps out beside them
    public const float CompanionSwingEvery = 1.3f;     // PROTOTYPE [GUESS] seconds between its strikes
    public const float CompanionDamage = 12f;          // PROTOTYPE [GUESS]
    public const float CompanionHitBackChance = 0.3f;  // PROTOTYPE [GUESS] a struck foe swings back at it this often
    public const float CompanionHitBackShare = 0.5f;   // PROTOTYPE [GUESS] share of that foe's attack damage it takes
    public const float SoulClaimRadius = 2.4f;         // PROTOTYPE [GUESS] how close the player must stand to claim a soul
    // v9 hybrid lines (AI/EnemyRoles.cs)
    public const int SkirlerFlockNerve = 3;              // PROTOTYPE [GUESS] a Skirler is brave with this many in the flock
    public const float SkirlerFlockRadius = 12f;         // PROTOTYPE [GUESS]
    public const float SkirlerScatterSeconds = 3f;       // PROTOTYPE [GUESS] how long the rest scatter when the flock breaks
    public const float BinderReach = 2.2f;               // PROTOTYPE [GUESS]
    public const float BinderPreyRange = 10f;            // PROTOTYPE [GUESS] goes for the companion inside this range
    public const float BinderHoldSeconds = 4f;           // PROTOTYPE [GUESS]
    public const float BinderHoldCooldown = 5f;          // PROTOTYPE [GUESS]
    public const float BinderSqueeze = 9f;               // PROTOTYPE [GUESS] damage per squeeze
    public const float BinderSqueezeEvery = 0.8f;        // PROTOTYPE [GUESS]
    public const float BinderPlayerShare = 0.5f;         // PROTOTYPE [GUESS] the player takes this share of a squeeze
    public const float BinderPlayerSpeedMult = 0.15f;    // PROTOTYPE [GUESS]
    public const float BinderBreakDamage = 30f;          // PROTOTYPE [GUESS] damage to the Binder that breaks its hold
    public const float BinderReelSeconds = 1.6f;         // PROTOTYPE [GUESS]
    // v9 street director trial (Story/StreetDirector.cs)
    public const float DirectorTickSeconds = 5f;         // PROTOTYPE from the systems audit v0 spec
    public const float DirectorGapSeconds = 90f;         // PROTOTYPE from the systems audit v0 spec
    public const float DirectorMoveMin = 4f;             // PROTOTYPE [GUESS] metres walked in a tick to count as moving
    public const float DirectorTeleport = 8f;            // PROTOTYPE [GUESS] a single step longer than this is a jump, not a walk
    public const float DirectorDrop = 12f;               // PROTOTYPE [GUESS] interest lost per idle walking tick
    public const float DirectorLow = 40f;                // PROTOTYPE [GUESS] nudges start at or below this
    public const float DirectorIgnoredBack = 30f;        // PROTOTYPE [GUESS] interest returned after an ignored nudge
    public const float DirectorNpcRange = 18f;           // PROTOTYPE [GUESS]
    public const float DirectorNudgeSeconds = 20f;       // PROTOTYPE [GUESS]
    public const float DirectorRunSpeed = 6.5f;          // PROTOTYPE [GUESS]
    public const float DirectorTouch = 1.8f;             // PROTOTYPE [GUESS]
    public const float DirectorNear = 3f;                // PROTOTYPE [GUESS]
    public const float DirectorShake = 7f;               // PROTOTYPE [GUESS] metres walked to lose a pickpocket
    // v9 wards trial (AI/EnemyWard.cs)
    public const float WardDamageMult = 0.2f;            // PROTOTYPE [GUESS] share of damage a warded foe takes
    public const float WardWearDamage = 30f;             // PROTOTYPE [GUESS] damage let through before a ward is worn down
    public const float WardOwnClear = 4f;            // PROTOTYPE m: another's cast this close to a warded body counts against its ward again
    public const float WardBreakStun = 1.4f;             // PROTOTYPE [GUESS]
    public const float ParryCastWindow = 2.5f;           // PROTOTYPE [GUESS] seconds the free cast lasts after a clean parry
    public const float ParryWardBreakRadius = 5f;        // PROTOTYPE [GUESS]
    public const float EchoFollowMeters = 4f;            // PROTOTYPE m: a follow-echo waits at the end of its path until the player is this close
    public const int WardAdaptMax = 3;                   // PROTOTYPE [GUESS] times a tier 3 ward comes back in one fight
    public const float WardReformSeconds = 7f;           // PROTOTYPE [GUESS] the opening after a tier 3 ward breaks
    public const int HeartMinChoices = 8;                // PROTOTYPE [GUESS] tagged choices before a route can count as absolute
    public const float HeartAbsoluteShare = 0.75f;       // PROTOTYPE from the systems audit (Oriid: about 75%)
    public const float BrazierReach = 2.0f;              // PROTOTYPE [GUESS] a blade swing this close puts a brazier out
    public const float BrazierRing = 8f;                 // PROTOTYPE [GUESS] metres from the Keeper
    public const float BrazierHealPerSecond = 0.04f;     // PROTOTYPE [GUESS] ward restored per lit brazier per second
    public const int JournalGoalMaxChars = 120;          // PROTOTYPE (story thread: a journal goal fits the HUD line)
    public const float QuestDemoCardSeconds = 3f;   // PROTOTYPE [GUESS] capture pacing: how long a card stays up when the game plays itself
    public const float QuestDemoIdleFactor = 1.5f;  // PROTOTYPE [GUESS] capture pacing: a walk or fight is passed after this many card-times
    public const float QuestPlaceGateInset = 6f;         // PROTOTYPE [GUESS] 12/13: a talk in another district waits this far inside its plaza gate sign
    public const float QuestPlaceReach = 2.6f;
    public const int FestivalSpeechPlayBeats = 3;         // PROTOTYPE 12/16 audit job 10: Festival play beats reached before the crawl gap starts the speech
    public const float FestivalGateHintEvery = 8f;        // PROTOTYPE 12/16: s between hints while the player waits in the crawl gap too early
    public const float PlazaFightRadius = 38f;            // PROTOTYPE 12/16: a story fight in the plaza is centred no further out than this (floor radius 57, spawn ring 11)
    public const float PlazaFightZone = 90f;              // PROTOTYPE 12/16: nearer the plaza's middle than this, a fight counts as a plaza fight
    public const float WorldRingWalkBack = 60f;           // PROTOTYPE 12/16: out in the world farther than this from the plaza's middle, a Ring talk walks the player back first
    public const float CartRideFrom = 340f, CartStandOut = 19f, CartRideReach = 3.2f, CartSetDown = 16f; public const int CartMinutes = 25;   // PROTOTYPE 12/31: a talk this far from the plaza has a cart waiting this far from its middle; reach of Use; metres before the place it sets you down; minutes on the road
    public const float WorldRingSpotIn = 10f;             // PROTOTYPE 12/16: and is met this far from the plaza's middle, on the side the player comes from
    public const float FightFoeFallBelow = 4f;            // PROTOTYPE 12/16: a story-fight foe this far under the fight's floor is set back in the middle
    public const int RouteEncountersPerQuest = 1;         // PROTOTYPE 12/16: a talk quest plays this many of its own encounters
    public const float QuestEncounterRing = 10f;          // PROTOTYPE [GUESS] 12/13: a talk-less quest's encounter foes stand this far round the player           // PROTOTYPE [GUESS] 12/13: how close the player walks to that waiting speaker
    public const float HuntTrailInset = 22f;
    public const float HoarGrilleBreakReach = 1.4f;     // PROTOTYPE [GUESS] 12/16: m from the brittle r3 grille at which a shoulder or blow breaks it             // PROTOTYPE [GUESS] 12/16: a priest hunt's trail marker stands this far inside its district gate sign
    public const int HuntLinesCap = 5;                   // PROTOTYPE [GUESS] 12/16: at most this many foes per wave in a hunt's first face (the priest's lines)
    public const float QuestCampaignStartHour = 10f;     // PROTOTYPE [GUESS] the Festival morning
    public const float FirstSurgeHealthFraction = 0.3f;  // PROTOTYPE (story thread: the first Embodiment comes under 30% health)
    public const float BossMoveMinRange = 2f;            // PROTOTYPE [GUESS] a fight-block move reaches at least this far
    public const float BossMoveKnockback = 4f;           // PROTOTYPE [GUESS] push from a fight-block hit
    public const float BossMoveLift = 2f;                // PROTOTYPE [GUESS] upward part of that push
    public const float BossUnblockableStagger = 0.3f;    // PROTOTYPE [GUESS] seconds staggered by an unblockable hit
    public const float MusicHearRange = 30f;             // PROTOTYPE [GUESS] foes farther than this do not move the music
    // v9 audio runtime (weather thread 12/04): sound regions and combat music layers
    public const float SoundCityRadius = 600f;           // PROTOTYPE [GUESS] the city bed inside this (Lucendra r 550 plus the walls)
    public const float SoundOldCastleRadius = 300f;      // PROTOTYPE [GUESS] around the old castle town (-640, -190)
    public const float SoundEdgeX = 4300f, SoundEdgeZ = 3700f;   // PROTOTYPE [GUESS] past these the Rotting Edge
    // sound feel pass (12/16): voices, variety, ducking, footsteps on the rig's foot plants
    public const int SoundSameIdGapFrames = 2;           // PROTOTYPE [GUESS] the same sound again inside this many frames is one sound (no doubled-up copy)
    public const int SoundMaxVoicesPerId = 3;            // PROTOTYPE [GUESS] copies of one sound that may ring at once; the next one takes the oldest copy's player
    public const float SoundJitterPitch = 0.045f;        // PROTOTYPE [GUESS] +- pitch spread on repeated sounds (hits, swings, blocks, barks)
    public const float SoundJitterDb = 1.2f;             // PROTOTYPE [GUESS] dB a repeated sound may drop below its level
    public const float SoundJitterUi = 0.35f;            // PROTOTYPE [GUESS] share of the pitch spread a menu tick gets (menus stay in tune)
    public const float SoundDuckAttackDb = 200f;         // PROTOTYPE [GUESS] dB/s the lower buses drop when a tell or a line starts (a few frames, no step)
    public const float SoundDuckReleaseDb = 10f;         // PROTOTYPE [GUESS] dB/s they come back (under a second from a tell's -8)
    public const float SoundTalkDuckMusicDb = -3f;       // PROTOTYPE [GUESS] the score under an open talk card (text only: room to read)
    public const float SoundTalkDuckAmbienceDb = -2f;    // PROTOTYPE [GUESS] the bed under an open talk card
    public const float SoundStingDipDb = -4f;            // PROTOTYPE [GUESS] the layered score under a stinger
    public const float SoundStingDipIn = 24f, SoundStingDipOut = 5f;   // PROTOTYPE [GUESS] dB/s into and out of that dip
    public const float SoundStingHold = 1.6f;            // PROTOTYPE [GUESS] s a stinger holds the dip
    public const float SoundFootLeftPitch = -0.03f;      // PROTOTYPE [GUESS] the left foot lands a touch lower than the right
    public const float SoundMenuFocusGap = 0.05f;        // PROTOTYPE [GUESS] s: one menu tick per focus move, however many pages hooked it
    public const float SoundFoeUnit = 6f, SoundFoeMax = 60f;   // PROTOTYPE [GUESS] m: full level inside the unit size, silent past the max (3D one-shots)
    public const float MusicTensionBuild = 0.15f;        // AI director tension: above this a calm moment turns tense
    public const float MusicTensionFight = 0.4f;         // AI thread scale: Build < 0.4, Fight 0.4-0.75, Peak > 0.75
    public const float MusicTensionPeak = 0.75f;
    public const float MusicPressureOn = 0.6f, MusicPressureOff = 0.4f;   // cue sheet v2: posture_rising over 60%, off under 40%
    public const float MusicOpenSeconds = 3f;            // PROTOTYPE [GUESS] the 'open' stem after a posture break (or while a foe reels)
    public const float MusicBossSwellBars = 4f;          // PROTOTYPE [GUESS] boss phase: choir and motif swell this many bars
    public const float MusicLowHealth = 0.3f, MusicHeartbeatHealth = 0.2f;   // PROTOTYPE [GUESS] danger stem / heartbeat stem
    public const float MusicStemFade = 0.35f;            // PROTOTYPE [GUESS] seconds for a stem to fade in or out
    public const float LawWitnessRange = 14f;            // PROTOTYPE [GUESS] someone this close sees a crime
    public const float LawGuardSight = 18f;              // PROTOTYPE [GUESS] a guard this close keeps the heat from draining
    public const float LawArrestRange = 2.5f;            // PROTOTYPE [GUESS] a guard this close settles the warrant
    public const float LawAssaultReach = 1.8f;           // PROTOTYPE [GUESS] a swing this close to a citizen is an assault
    public const float LawAssaultCooldown = 2f;          // PROTOTYPE [GUESS] one assault per swing, not per frame
    public const float FinisherWindow = 3f;              // PROTOTYPE [GUESS] seconds after a sync strike to cast the finisher
    public const float FinisherRadius = 4f;              // PROTOTYPE [GUESS]
    public const float FinisherDamage = 45f;             // PROTOTYPE [GUESS] to the struck foe
    public const float FinisherSplash = 0.5f;            // PROTOTYPE [GUESS] share of the damage to others in reach
    public const float UltimateRadius = 10f;             // PROTOTYPE [GUESS]
    public const float UltimateDamage = 120f;            // PROTOTYPE [GUESS] once per Embodiment
    public const int BestOwnStepsDefault = 7;            // PROTOTYPE own steps the Best ending needs when the data file does not say (Oriid card open: 7 or 2)
    public const float TideSpeedMult = 1.6f;           // PROTOTYPE [GUESS]: Aqua's water body moves this much faster
    public const float TideRadius = 1.8f;              // PROTOTYPE [GUESS]: it soaks and douses whatever is this close
    public const float TideTick = 0.3f;                // PROTOTYPE [GUESS]: how often it does so (seconds)
    public const float HoarfrostPinSeconds = 3f;       // PROTOTYPE [GUESS]: a heavy ice shard freezes a foe's feet to the ground this long
    public const float PyreGroundRadius = 2.5f;        // PROTOTYPE [GUESS]: a heavy fireball leaves burning ground this wide
    public const float PyreGroundSeconds = 4f;         // PROTOTYPE [GUESS]: and it burns this long
    public const float FocusAquaMend = 6f;            // PROTOTYPE [GUESS] 12/10: health a Tide Gourd splash gives each friend in it
    public const float FocusWellSeconds = 1.2f;       // PROTOTYPE [GUESS] 12/10: how long a Draw focus's well pulls
    public const float BuiltThrumImpulse = 60f;       // PROTOTYPE [GUESS] 12/30: N*s a built Thrum cast throws a body with (a strong plain Thrum gives about 70)
    public const float BuiltDrawImpulse = 30f;        // PROTOTYPE [GUESS] 12/30: N*s of the yank a built Draw well opens with
    public const float BuiltDrawWellRadius = 4f;      // PROTOTYPE [GUESS] 12/30: reach of the short well a built Draw fan or lance opens on the first body
    public const float FocusFrostDrop = 0.3f;         // PROTOTYPE [GUESS] 12/10: how far one Hoarfrost focus hit draws a body's temperature down (chill at -0.2)
    public const float FocusFrostRadius = 1.2f;       // PROTOTYPE [GUESS] 12/10: the rime a Hoarfrost focus hit leaves round a body
    public const float FocusFrostSeconds = 2.5f;      // PROTOTYPE [GUESS] 12/10: and how long it holds the chill
    public const float CityDistrictGive = 12f;        // PROTOTYPE [GUESS] 12/10: metres nearer a new district centre must be before the street life moves to it
    public const float DrawGripSeconds = 1.5f;         // PROTOTYPE [GUESS]: how long after Draw last moved a foe it still counts as gripped
    public const float SyncSlamBonus = 0.6f;           // PROTOTYPE [GUESS]: Draw's sync strike
    public const float SyncSlamDown = 0.8f;            // PROTOTYPE [GUESS]: seconds a slammed foe stays down
    public const float SyncRingBonus = 0.25f;          // PROTOTYPE [GUESS]: Thrum's sync strike; the rattle also spreads
    public const float SyncCrackBonus = 0.3f;          // PROTOTYPE [GUESS]

    // ---- v9 powers pass step 3: foes cast at the player (Claude's design, not signed off) ----
    public const float FoeCastWindup = 1.5f;           // PROTOTYPE [GUESS]: seconds of warning before a foe's cast lands
    public const float FoeCastCooldown = 7f;           // PROTOTYPE [GUESS]
    public const float FoeCastFirstDelay = 3f;         // PROTOTYPE [GUESS]: no cast in the first seconds of a fight
    public const float FoeCastMinRange = 3f;           // PROTOTYPE [GUESS]
    public const float FoeCastMaxRange = 16f;          // PROTOTYPE [GUESS]
    public const float FoeCastRadius = 2.4f;           // PROTOTYPE [GUESS]: ring on the ground for aimed casts
    public const float FoeThrumRadius = 4.5f;          // PROTOTYPE [GUESS]
    public const float FoeDrawRadius = 9f;             // PROTOTYPE [GUESS]
    public const float FoeAquaRadius = 6f;             // PROTOTYPE [GUESS]
    public const float FoeCastGuardMult = 0.5f;        // PROTOTYPE [GUESS]: a raised guard halves how long a mark lasts
    public const float FoePyreDamage = 12f;            // PROTOTYPE [GUESS]
    public const float FoeBurnTime = 4f;               // PROTOTYPE [GUESS]
    public const float FoeBurnPerSecond = 4f;          // PROTOTYPE [GUESS]
    public const float FoeFrostDamage = 8f;            // PROTOTYPE [GUESS]
    public const float FoeChillTime = 3.5f;            // PROTOTYPE [GUESS]
    public const float FoeChillSpeedMult = 0.6f;       // PROTOTYPE [GUESS]
    public const float FoeWetChillMult = 1.6f;         // PROTOTYPE [GUESS]: wet makes a chill last longer
    public const float FoeVoltDamage = 10f;            // PROTOTYPE [GUESS]
    public const float FoeVoltStagger = 0.35f;         // PROTOTYPE [GUESS]
    public const float FoeVoltDrain = 15f;             // PROTOTYPE [GUESS]: energy taken
    public const float FoeWetVoltMult = 2.2f;          // PROTOTYPE [GUESS]: wet makes a jolt hold longer
    public const float FoeDawnDamage = 5f;             // PROTOTYPE [GUESS]
    public const float FoeDazzleTime = 2.5f;           // PROTOTYPE [GUESS]
    public const float FoeDazzleWhiteout = 0.85f;      // PROTOTYPE [GUESS]: how white the screen goes at the start
    public const float FoeDrawPull = 11f;              // PROTOTYPE [GUESS]
    public const float FoeThrumDamage = 8f;            // PROTOTYPE [GUESS]
    public const float FoeThrumShove = 12f;            // PROTOTYPE [GUESS]
    public const float FoeWetTime = 8f;                // PROTOTYPE [GUESS]
    public const float FoeAquaHealShare = 0.12f;       // PROTOTYPE [GUESS]: share of max health an Aqua cast gives back to each ally
    public const float FoeRankCastFirst = 0.8f, FoeRankCastGap = 1.6f, FoeRankCastStandOff = 7f;   // PROTOTYPE s: an encounter's casters open one after another (12/30)
    public const float RimebackFrostPosture = 0.5f;    // PROTOTYPE x posture into a frosted Rimeback's front, when it has a bar (12/30)
    public const float FoeAdeptStrength = 0.6f;        // PROTOTYPE [GUESS]: a rank-and-file caster next to a priest

    // ---- v9 M1 ----
    public const float RingFolkWalkSpeed = 1.5f;       // PROTOTYPE [GUESS]. How fast the Ring folk walk between their places, m/s.
    public const int ClockStartMinute = 9 * 60;        // PROTOTYPE [GUESS]. The city clock starts at nine in the morning of day 1.
    public const float ClockMinutesPerSecond = 1f;     // PROTOTYPE [GUESS]. One real second is one city minute: a full day is 24 real minutes.
    public const float WeatherBlockHours = 4f;         // PROTOTYPE [GUESS]. Weather holds for this many city hours.
    public const float WeatherSoakEvery = 4f;          // PROTOTYPE [GUESS]. In rain, everyone out in it is soaked again this often (seconds).
    public const float WeatherFogSight = 0.6f;         // PROTOTYPE [GUESS]. Foes see this share of their normal range in fog.
    public const float WeatherFogDensity = 3f;         // PROTOTYPE [GUESS]. Fog thickens the scene's own fog by this factor.
    // v9 weather and day-night (12/04): regional climates, intensity, sight, sound, bodies and foes.
    public const float WeatherEaseHours = 0.5f;        // PROTOTYPE [GUESS]. Weather eases in and out over this many city hours.
    public const float WeatherRainSight = 0.85f;       // PROTOTYPE [GUESS]. Foes' sight share in rain (full intensity).
    public const float WeatherStormSight = 0.7f;       // PROTOTYPE [GUESS]. In a storm.
    public const float WeatherSnowSight = 0.8f;        // PROTOTYPE [GUESS]. In snow.
    public const float WeatherBlizzardSight = 0.45f;   // PROTOTYPE [GUESS]. In a blizzard.
    public const float WeatherHeatSight = 0.9f;        // PROTOTYPE [GUESS]. Heat haze.
    public const float WeatherRainNoiseMask = 0.35f;   // PROTOTYPE [GUESS]. Share of footstep noise rain hides.
    public const float WeatherStormNoiseMask = 0.6f;   // PROTOTYPE [GUESS]. A storm hides more.
    public const float WeatherBlizzardNoiseMask = 0.5f;// PROTOTYPE [GUESS]. A blizzard's wind.
    public const float NightSightNewMoon = 0.55f;      // PROTOTYPE [GUESS]. Foes' sight share outdoors on a moonless night.
    public const float NightSightFullMoon = 0.8f;      // PROTOTYPE [GUESS]. On a full-moon night.
    public const float MoonMonthDays = 24f;            // PROTOTYPE [GUESS]. The true moon's phases repeat every 24 city days.
    public const float WeatherSnowBodyTemp = 34f;      // PROTOTYPE [GUESS]. Snow and cold country pull body temperature here (cold below 35).
    // Oriid 12/04 weather list: mist apart from fog, snow variants, sleet, gales (PROTOTYPE [GUESS] all)
    public const float WeatherMistSight = 0.85f;        // a thin low haze: far less than fog (0.6)
    public const float WeatherFlurrySight = 0.92f, WeatherHeavySnowSight = 0.6f, WeatherSleetSight = 0.8f, WeatherGaleSight = 0.95f;
    public const float WeatherHeavySnowNoiseMask = 0.35f, WeatherGaleNoiseMask = 0.4f;   // heavy snow muffles steps; a gale howls over them
    public const float WeatherHeavySnowBodyTemp = 33f;   // between snow (34) and a blizzard (the floor)
    public const float WeatherBinderGaleSlow = 0.6f;     // a Binder (mostly wasp) fights the wind
    public const float WeatherGaleWind = 1.3f;           // wind strength in a gale (a storm is 1): fire runs downwind fast
    public const float StrikeIgniteHeat = 2.2f;          // a lightning strike's extra heat on what it hits: flash-dries wet wood and lights it
    public const float WeatherBinderSlow = 0.7f;       // PROTOTYPE [GUESS]. A Binder flies this fast in rain, snow or cold.
    public const float WeatherThrallBlizzardSlow = 0.8f; // PROTOTYPE [GUESS]. A Thrall in a blizzard.
    public const float WeatherFreezeEvery = 6f;        // PROTOTYPE [GUESS]. Seconds between a blizzard (or a snowy night) icing open water near the players.
    public const float WeatherFreezeReach = 40f;       // PROTOTYPE [GUESS]. Metres of open water round each player it ices.
    public const float WeatherFreezeSeconds = 45f;     // PROTOTYPE [GUESS]. How long that ice lasts before the grid thaws it (cold makes it longer).
    public const float WeatherStormFlashEvery = 14f;   // PROTOTYPE [GUESS]. Seconds between distant sheet lightning in a storm (look only).
    public const int SpellDays = 4;                    // PROTOTYPE [GUESS]. Wet and dry spells come in runs of this many city days.
    public const int SpellWetShift = 18;               // PROTOTYPE [GUESS]. A wet spell leans every weather roll this far toward wet (of 100).
    public const int SpellDryShift = 25;               // PROTOTYPE [GUESS]. A dry spell leans it this far toward clear.
    public const float SpellDryCatch = 1.25f;          // PROTOTYPE [GUESS]. Fuel catches this much faster in a dry spell.
    public const int ShadowLodFull = 3;                // PROTOTYPE. v9 draw-call pass: this many foes nearest a player cast their full shadow.
    public const float ShadowSmallPart = 0.3f;        // PROTOTYPE. Body pieces smaller than this (m) cast no shadow.
    public const float SmallPartRange = 25f;          // PROTOTYPE. A foe's small pieces are drawn only this close to the camera.
    public const float ShadowLodRange = 30f;          // PROTOTYPE. ...and only within this many metres; the rest cast one capsule shadow.
    public const float MergePoseNear = 8f;    // PROTOTYPE body merge (v10 perf: was 30, then 15): bodies past this (m) from every camera pose limbs every 2nd frame (the body itself still moves every frame)
    public const float MergePoseFar = 40f;    // PROTOTYPE (v10 perf: was 60) ... and past this every 4th frame
    public const int MergeFullRateMax = 6;   // PROTOTYPE v10 perf: at most this many animated bodies (nearest first) pose every frame; the rest every 2nd
    public const float MergePoseOffscreenNear = 10f;   // PROTOTYPE v10 perf: a body no camera sees, past this (m), poses and checks materials every 8th frame
    public const float MergeSegmentsPerMetre = 80f;   // PROTOTYPE body merge: round greybox pieces get this many segments per metre of width (at least 10)
    public const float GcPacerMegabytes = 8f;   // PROTOTYPE v10 clean-up: collect the young generation after this much new garbage (small, frequent, short pauses)
    public const double LifeBodyBudgetMs = 1.0;   // PROTOTYPE v10 clean-up: a life step makes more townsfolk bodies only while it has spent less than this on them (at least one)
    public const double LifeComeOutP95Ms = 8.0;   // PROTOTYPE v10 clean-up: aiperf bar for 95% of life steps while a district's people get bodies (192 timed steps; one worst step on a shared cloud box is mostly noise)
    public const double LifeComeOutWorstMs = 16.0;   // PROTOTYPE v10 clean-up: and no such step may take a whole 60 fps frame (it was 25-50 ms before the worker loads)
    public const float WorldSunShadowDistance = 90f;   // PROTOTYPE. v9 draw-call pass: open-world sun shadows reach 90 m in two cascades.
    public const float WhiteoutIntensity = 0.9f;       // PROTOTYPE [GUESS]. A blizzard this strong is a whiteout.
    public const float WhiteoutSight = 0.25f;          // PROTOTYPE [GUESS]. Foes' sight share in a whiteout.
    public const float SurgeSlow = 0.75f;              // PROTOTYPE [GUESS]. Foes wade the storm surge at this speed.
    public const float SurgeBand = 70f;                // PROTOTYPE [GUESS]. Metres inland of the coast line the surge floods.
    public const float DryLightningEvery = 18f;        // PROTOTYPE [GUESS]. Seconds between dry-lightning strikes on brush near a player.
    public const float BrushfireEvery = 45f;           // PROTOTYPE [GUESS]. Seconds between heat-wave brushfires near a player.
    public const float IceBridgeSeconds = 240f;        // PROTOTYPE [GUESS]. How long an ice bridge's ice holds without fresh cold.
    public const float WeatherBodyRate = 0.05f;        // PROTOTYPE [GUESS]. deg/s the open air pulls body temperature in snow, heat or cold country.
    public const float WeatherBlizzardBodyRate = 0.15f;// PROTOTYPE [GUESS]. deg/s in a blizzard (a fire or the heat aura is the answer).
    public const float WoundMotePerDamage = 8f;        // PROTOTYPE [GUESS]. One mote of light (or black drop) per this much damage.
    public const int WoundMoteMax = 7;                 // PROTOTYPE [GUESS].
    public const float WoundMoteTime = 0.55f;          // PROTOTYPE [GUESS]. Seconds a wound mote lasts.
    public const float WoundGlowAlpha = 0.7f;          // PROTOTYPE [GUESS]. Oriid: a faint glow, just enough to see.
    public const float WoundGlowEnergy = 0.9f;         // PROTOTYPE [GUESS].
    public const float SoulFlashEnergy = 5f;           // PROTOTYPE [GUESS]. The flash where a body dies.
    public const float SoulFlashTime = 0.5f;           // PROTOTYPE [GUESS].
    public const float CalcifyAfter = 0.6f;            // PROTOTYPE [GUESS]. Seconds after death before the body is stone (the fall finishes first).
    public const float CalcifyStay = 45f;              // PROTOTYPE [GUESS]. Seconds a stone body stays.
    public const int CalcifyMaxStatues = 16;           // PROTOTYPE [GUESS]. Oldest stone bodies go first past this many.
    public const int StandingCap = 5;                  // PROTOTYPE [GUESS]. A group's standing runs from -cap to +cap.
    public const int StandingTrusted = 3;              // PROTOTYPE [GUESS]. At or past this a group trusts (or shuts out) the player.
    public const int AffinityRank1 = 20;               // PROTOTYPE [GUESS]. Affinity points for rank I of a power.
    public const int AffinityRank2 = 60;               // PROTOTYPE [GUESS].
    public const int AffinityRank3 = 140;              // PROTOTYPE [GUESS].
    public const int AffinityPerCast = 1;              // PROTOTYPE [GUESS]. Points per cast of that power.
    public const int AffinityPerSync = 3;              // PROTOTYPE [GUESS]. Points per sync strike of that power.
    public const int AffinityPerCrown = 20;            // PROTOTYPE [GUESS]. A King's Trial crown feeds the power the player leans on.
    public const float AffinitySyncBonusPerRank = 0.2f; // PROTOTYPE [GUESS]. Sync strike bonus damage grows by this share per rank.
    public const float AffinityRefundPerRank = 2f;     // PROTOTYPE [GUESS]. Extra energy handed back per rank.
    public const float AffinityRadiusPerRank = 0.5f;   // PROTOTYPE [GUESS]. Extra spread reach per rank, metres.
    public const int CultFightAttackers = 2;           // PROTOTYPE [GUESS]. Cult fights: this many foes may come in or swing at once; the rest keep circling.
    public const float CultFightWaitMin = 0.5f;        // PROTOTYPE [GUESS]. A foe refused a turn circles this long before asking again.
    public const float CultFightWaitMax = 1.1f;        // PROTOTYPE [GUESS].
    public const float PriestWithdrawAt = 0.25f;       // PROTOTYPE [GUESS]: health share at which a priest breaks off
    // design audit 12/16, job 8: the Chapter 1 hub on the Lumen Ring (Levels/RingHub.cs)
    public const int RingHubLawCap = 2;                // PROTOTYPE: the hub's mild law; the wanted level stops here (--law lifts it)
    public const float RingHubShrineReach = 2.2f;      // PROTOTYPE m: how close to the shrine the rest prompt shows
    public const float RingHubPackPopIn = 22f;         // PROTOTYPE m: a pack steps out only when the player is farther than this
    public const float RingHubPackCalmSeconds = 30f;   // PROTOTYPE: after a story fight or talk, the hub packs wait this long before stepping out again
    public const int EndingGrammarNeed = 60;   // ending_cycle.json: the seal endings (the Watch, the Parting) need this Field Grammar %; under it, the Unmaking (one ending rule, 12/16)
    public const float StuckHintVoiceAfter = 20f;      // PROTOTYPE [GUESS]: seconds stuck before a voice names the goal
    public const float StuckHintSketchAfter = 25f;     // PROTOTYPE [GUESS]: seconds after the voice before the journal sketch
    public const float PriestLetGoReach = 60f;         // PROTOTYPE [GUESS]: m round a withdrawing priest in which their own side stops or runs
    public const float PriestWithdrawWindow = 12f;     // PROTOTYPE [GUESS]: seconds to run a withdrawing priest down

    // v9 combat pass [DRAFT - Claude]: weapon strings, posture, weave arts
    public const float StringComboWindow = 0.45f;      // PROTOTYPE [GUESS]: s after a swing ends that the next press still continues the string
    public const float PostureRegenDelay = 1.4f;       // PROTOTYPE [GUESS]: s without a posture hit before the meter drains
    public const float PostureRegenPerSec = 0.18f;     // PROTOTYPE [GUESS]: share of max posture drained per second
    // v10 RAM-12 (12/09): elites duel, ordinary foes are beat-down fodder (genre lock 12/05)
    public const float PostureHealthFloor = 300f;      // PROTOTYPE: a def with this much health or more keeps a posture bar (big wildlife)
    public const float FodderDamageMult = 1.6f;        // PROTOTYPE: grown player's weapon hits on fodder (Pack Hunter 140: 4 Slash hits; cultist 90: 3)
    public const float FodderSampleMaxSeconds = 4f;    // PROTOTYPE s: v10 polish, fodder should drop to plain cleaver swings within this (fightsample)
    public const float ElitePostureMin = 80f;          // PROTOTYPE: v10 polish, the smallest break bar an elite has (one cleaver string fills 41)
    public const int WardenMinPlainHits = 8;           // PROTOTYPE: an unbroken grown-up Warden takes at least this many plain starter hits (tests)
    // v10 test tooling (12/09): the fight bot (Debug/FightBot.cs)
    public const float FightBotTimeLimit = 1500f;      // PROTOTYPE s: the bot gives up after this much game time
    public const float FightBotRange = 18f;            // PROTOTYPE m: foes this close are a fight
    public const float FightBotApproach = 7f;          // PROTOTYPE m: how far from a labyrinth room's foes it is put down
    public const float FightBotSkipEvery = 0.5f;       // PROTOTYPE s: between skips of what is not a fight
    public const float FightBotStrikeRange = 1.5f;     // PROTOTYPE m: from the foe's edge, close enough to swing
    public const float FightBotPressEvery = 0.12f;     // PROTOTYPE s: between weapon presses (press, release)
    public const float FightBotParryLead = 0.12f;      // PROTOTYPE s: parry this long before the windup ends
    public const float HoldShines = 0.35f, HoldShinesEvery = 0.2f;   // PROTOTYPE s: a held Dawnlight or Draw button works on a "hold" piece after this long, this often
    public const float FightBotStuckSeconds = 6f;      // PROTOTYPE s: no hit and no ground gained this long -> the bot is put beside its target
    public const float FightBotTurnRate = 9f;          // PROTOTYPE rad/s: how fast the bot turns to its foe (a quick stick flick)
    public const float FightBotDodgeLead = 0.25f;      // PROTOTYPE s: dodge a sweep or grab this long before it lands
    // v10 job 5 (12/10): defeat turns the body to stone; quick nearby restart; companion pull-up (Oriid 12/06)
    public const string StoneColor = "#E9E6DF";        // PROTOTYPE: rough white marble
    public const float StoneJerkSeconds = 0.25f;       // PROTOTYPE s: a standing body's jerk before the stone sets
    public const float StoneTippedDegrees = 80f;       // PROTOTYPE deg: how far a standing statue tips as it falls
    public const float StoneTipSeconds = 0.55f;        // PROTOTYPE s
    public const float DefeatRestartSeconds = 3f;      // PROTOTYPE s: stone to waking at the nearby point (Oriid card 12/06: about 3 s)
    public const float ReturnPointGroundDepth = 40f;   // PROTOTYPE m: a respawn point with no ground this far below it is dead (its place was taken down); the last floor stood on is used instead
    public const float SafeFloorSampleSeconds = 0.5f;   // PROTOTYPE s: how often the floor under the player is noted as a place to come back to
    public const float FallBackToFloorBeyond = 40f;     // PROTOTYPE m: a fall out of the world this far (flat) from the return point comes back to the floor stood on a moment before instead
    // ---- 12/16 world home (design audit blocker 1): the world level stands round the Lumen Ring plaza (Levels/WorldHome.cs)
    public const float WorldHeartDrop = 0.2f;           // PROTOTYPE m: the world's ground sits this far under the plaza floor (its paving and ground wash draw 0.17 to 0.2 m over its ground)
    public const float ShopKeeperIn = 2.3f;   // PROTOTYPE m: a shopkeeper stands this far in from where the customer stands
    public const float WorldFootRise = 0.18f;           // PROTOTYPE m: the open world is stood on this far over its flat ground, where its wash (0.17), paving (0.18) and lanes (0.2) are drawn; feet sank to the ankle before
    public const float WorldHeartRampSink = 0.1f;       // PROTOTYPE m: an exit road's outer end goes this far under the street
    public const float WorldHeartClear = 80f;           // PROTOTYPE m: nothing of the city's own stands nearer the plaza's centre than this (terraces to 57, exit roads to 73)
    public const float WorldHeartLaneHalf = 9f;         // PROTOTYPE m: half the width kept clear along each road out of the plaza
    public const float WorldHeartLaneLength = 140f;     // PROTOTYPE m: how far out from the centre a road's lane is kept clear
    public const float WorldHeartShrineBearing = 120f;  // PROTOTYPE deg (atan2(z, x)): where the Lumen shrine stands, between the Veinworks road (90) and the Dustveil road (150)
    public const float WorldPocketLift = 1500f;         // PROTOTYPE m: labyrinths, arenas and trial courses stand this high over the map while the world is open
    public const float MoonStandRing = 4.8f;             // PROTOTYPE m: how far from the seal stone the companions stand, inside its ring
    public const float MoonTalkReach = 2.6f;             // PROTOTYPE m: a companion in the window room answers from this close
    public const float WorldAwayHeight = 700f;          // PROTOTYPE m: above this the player is in a pocket place and the world is put away
    public const float WorldRingRadius = 132f;          // PROTOTYPE m: the Lumen Ring's own ground, from the plaza's centre
    public const float WorldDistrictRadius = 105f;      // PROTOTYPE m: a district's own ground, from its centre (story talks are met just inside it)
    public const float WorldWallInset = 30f;            // PROTOTYPE m: talks for places out in the land are met this far inside the city wall
    public const float StreetWake = 95f;                // PROTOTYPE m: a street pack or watch post stands there once the player is this near
    public const float StreetPopIn = 32f;               // PROTOTYPE m: and never appears nearer than this
    public const float StreetForget = 150f;             // PROTOTYPE m: past this it goes
    public const int StreetPackDays = 2;                // PROTOTYPE days a beaten pack or post stays gone
    public const float StreetCalmSeconds = 8f;          // PROTOTYPE s after a story talk or fight before a pack steps out
    public const float StreetSpotSearch = 35f;          // PROTOTYPE m: how far a pack's spot may move to find open ground
    public const float StreetStoryClear = 34f;          // PROTOTYPE m: packs keep this far from where a district's story talks are met
    public const float StreetKeepOutGap = 6f;           // PROTOTYPE m: and this far outside ground another builder keeps
    public const float StreetGuardedRadius = 86f;       // PROTOTYPE m: a guarded district begins this far from its centre (its street ends at 85)
    public const float StreetHillTrespass = 3.5f;       // PROTOTYPE m: on the Citadel's hill or its road above this, a trespasser
    public const float StreetMouthOut = 9f;             // PROTOTYPE m: a district's mouth, out along its street
    public const float StreetWarnReach = 20f;           // PROTOTYPE m: the watch at a shut district speaks up this near
    public const float StreetGateOutside = 40f;         // PROTOTYPE m: a shut gate lifts for someone this near on its far side
    public const float StreetGuardHealth = 4f;          // PROTOTYPE x a robed cultist's health: the watch duels (posture bar) and is no easy beating
    public const float StreetLeadHealth = 5f;           // PROTOTYPE x (12/30, was 2.5): a raider crew's lead, who duels too
    // 12/30: how an elite duels (AI/EnemyAIDuellist.cs)
    public const int DuelRunBlows = 2, DuelAnswerAfter = 2;      // PROTOTYPE: blows in a row before the guard goes up; blows into it before it answers
    public const float DuelRunGap = 1.3f;              // PROTOTYPE s between blows that still count as one run
    public const float DuelGuardSeconds = 1.3f, DuelGuardAgain = 1.6f;   // PROTOTYPE s: how long it holds; before it can guard again
    public const float DuelGuardThrough = 0.12f, DuelGuardPosture = 0.35f;   // PROTOTYPE x: a blade's damage and posture through the raised guard
    public const float DuelWardenPosture = 0.6f;       // PROTOTYPE x: how fast a Warden's break bar fills (one parry and a string broke it)
    public const float DuelGuardArc = 0.1f;            // PROTOTYPE dot: in front of it (a little under a half circle)
    public const float DuelAnswerWindup = 0.8f;        // PROTOTYPE x its windup: the answer comes a little quicker, still a readable tell
    public const float StreetLeadPoise = 20f, StreetLeadPostureTaken = 0.7f;   // PROTOTYPE (12/30): what it takes to flinch one, and how fast its guard goes
    public const float StreetLeadSpeed = 1.15f, StreetLeadBlow = 1.6f;   // PROTOTYPE x (12/30): and moves and hits like somebody who has done it before
    public const float StreetGuardAnger = 45f;          // PROTOTYPE s a struck post keeps after the player
    public const float WorldStreetHalf = 10f;           // PROTOTYPE m: half the width of a high street from the Ring to an outer district (houses stand past it)
    public const float WorldCitadelHillRadius = 95f;    // m: the Citadel hill's cylinder (RegionKit builds it this size)
    public const float WorldCitadelRoadSlope = 18f;     // PROTOTYPE deg: the road up the Citadel's hill (the player walks up to 45)
    public const float WorldCitadelRoadHalf = 4f;       // PROTOTYPE m: half its width, rails inside
    public const float WorldCitadelRoadTurn = 70f;      // PROTOTYPE deg: where it meets the rim, turned from the hill's city side
    public const float WorldStreetHillBend = 36f;       // PROTOTYPE deg: a high street that would run into the Citadel hill bends round it this far off the hill's bearing
    public const float WorldStreetHouseStep = 16f;      // PROTOTYPE m: one house every this many metres down each side of a high street
    public const float WorldStreetMinDistrict = 300f;   // PROTOTYPE m: districts at least this far out get a high street from the Ring
    public const float WorldStreetDistrictKeep = 85f;   // PROTOTYPE m: a high street stops this far short of its district's centre (its own houses start there)
    public const float WorldRoofProbe = 40f;            // PROTOTYPE m: a street spot is open only if nothing stands over it up to this height
    public const float WorldFightRing = 11f;            // PROTOTYPE m: a story fight in the streets needs open ground this far round its centre (the spawn ring)
    public const float FoeRingNear = 8f;                // PROTOTYPE m: the nearest a held-ground fight's foes may come in to the player
    public const float WorldFightSearch = 40f;          // PROTOTYPE m: how far from the player a street fight's centre may move to find open ground
    public const float SliceBotTimeLimit = 3600f;       // PROTOTYPE game seconds: the slice bot gives up after this
    // 12/29 slice: break-ins (Levels/BreakIn.cs)
    public const float BreakInBarrierReach = 1.9f;      // PROTOTYPE m: boards or a grate can be opened from this close
    public const float BreakInBarrierNoise = 14f;       // PROTOTYPE m: how far a barrier smashed by a blade is heard
    public const float BreakInHuntedReach = 18f;        // PROTOTYPE m: a hunter this close stops the player taking what they came for
    public const float BreakInBeatPace = 0.6f;            // PROTOTYPE x PatrolSpeed: guards in a break-in stroll, so a crouched player can follow behind and slip past
    public const float BreakInBeatStand = 1.5f;           // PROTOTYPE s they stand at each point of the beat
    public const float BreakInPasserBy = 5f;            // PROTOTYPE m: a stranger who stays this far off the walls, upright, is only passing
    public const float BreakInWakeReach = 70f;          // PROTOTYPE m: the place's people step in when the player is this near
    public const float BreakInSleepReach = 95f;         // PROTOTYPE m: and settle again when the player has walked this far off
    public const float BreakInNavHalf = 24f;            // PROTOTYPE m: half the square of walkable ground baked round the place for its foes
    // 12/30 the oath's hall (Levels/OathHall.cs)
    public const float OathSeamLight = 1.7f;            // PROTOTYPE: light off the knights' armor, all the hall has
    public const float OathKneelDrop = 0.42f;           // PROTOTYPE m: how far the hips come down on one knee
    public const float OathSetOff = 0.45f;              // PROTOTYPE s: between one knight leaving the wall and the next
    public const float OathHandSeconds = 0.45f;         // PROTOTYPE s: a hand on the player's back
    public const float OathHandLast = 1.6f;             // PROTOTYPE s: Orren's stays longer
    public const float OathKnightPace = 2.0f;           // PROTOTYPE m/s
    public const float BreakInEyeSeconds = 1.2f;        // PROTOTYPE s: how long a cast keeps one eye of a crystal lock lit (an echo comes 0.9 s behind)
    public const float BreakInEyeRadius = 0.3f;         // PROTOTYPE m: an eye's size (a cast has to land on it)
    public const float BreakInEyeRise = 0.9f;           // m: an eye's middle over its body's foot, where casts and leaps aim on any body
    public const float BreakInEyePrompt = 9f;           // PROTOTYPE m: the lock says what it wants from this near
    public const float BreakInCastShows = 1f;           // PROTOTYPE s: this long after a cast the player is no passer-by
    // 12/30: the jobs' rules (Levels/BreakInRules.cs, Story/CampaignJobs.cs)
    public const float JobWakeReach = 48f, JobSleepReach = 74f;   // PROTOTYPE m: a job's people step in this near, and settle this far off
    public const float JobClearOut = 14f;              // PROTOTYPE m past the walls: out of a house that has to be left with the goods
    public const int BookFlamePay = 200, BookSoldPay = 450;   // PROTOTYPE marks for the buyer's book: from the Flame, or from the buyer himself
    public const float BellReach = 1.9f, BellRingReach = 1.7f;    // PROTOTYPE m: the player at the rope; a guard at the rope
    public const float BellCutHold = 1.8f;             // PROTOTYPE s of holding Use to cut the rope quietly
    public const float BellRunDelay = 2.5f;            // PROTOTYPE s of being hunted before a guard thinks of the bell
    public const float BellRunAgain = 7f, BellRunGiveUp = 14f;    // PROTOTYPE s: before the next one tries; one who can't get there stops trying
    public const float BellAnswerSeconds = 6f;         // PROTOTYPE s from the bell to the squad in the street
    public const float CoatReach = 1.6f, CoatKnownReach = 5f;     // PROTOTYPE m: to put a coat on; how close someone who knows the crew has to be
    // 12/30: the street duels (Levels/StreetDuels.cs)
    public const int DuelCrewStrikes = 5; public const float DuelStrikeGap = 1f;   // PROTOTYPE: a blade that slips in a duel is shouted at; this many blows on the crew (this many s apart) and they all come in
    public const float DuelWake = 45f, DuelSleep = 70f, DuelCallReach = 4.5f, DuelVoidPast = 14f;   // PROTOTYPE m: they stand about this near; gone this far; called out from; this far past the ring is walking away
    // 12/30: the hill with the cold door (Levels/BreakInCold.cs)
    public const float ColdBrazierReach = 1.9f, ColdSmotherHold = 1.4f;   // PROTOTYPE m, s of holding Use to put a brazier out
    public const float ColdBrazierLight = 7f;            // PROTOTYPE m of light a brazier gives the keepers
    public const float ColdNoticeSeconds = 3f;           // PROTOTYPE s before a keeper feels that a fire has gone out
    public const float ColdRelightReach = 1.8f, ColdRelightSeconds = 3f;   // PROTOTYPE m, s to light it again
    public const float ColdMeltSeconds = 3f;             // PROTOTYPE s from tipped coals to a melted pen: time to get out of the way
    public const float ColdFollowGap = 1.8f, ColdFollowSpeed = 4.6f;     // PROTOTYPE m, m/s: the one you came for, behind you
    public const float BreakInFloorLift = 0f;           // PROTOTYPE m: the building's floor over the street
    public const float WorldCitadelHillFoot = 103f;     // PROTOTYPE m: Citadel Spine talks are met this far from the hill's centre (its cliff is 95 m out), on the Ring's side
    public const float WorldStorySpotIn = 14f;          // PROTOTYPE m: a district's story spot stands this far inside its edge, on the side facing the Ring
    public const float PlazaEdgeHeight = 40f;           // PROTOTYPE m: height of the unseen walls round the Lumen Ring plaza's rim and its six exit roads
    public const float CompanionPullUpReach = 14f;     // PROTOTYPE m: the companion must be this close to catch a killing blow
    public const float CompanionPullUpSeconds = 1.4f;  // PROTOTYPE s: on the ground before the companion's hand
    public const float CompanionPullUpShare = 0.35f;
    public const float CompanionPullUpGrace = 0.5f;    // PROTOTYPE s: no hits land for this long after the pull-up   // PROTOTYPE: share of health the player stands up with
    public const float FirstDeathFlashSeconds = 0.35f; // PROTOTYPE s: the white fills the screen before the corruption reaches the heart
    public const float FirstDeathWakeSeconds = 1.2f;   // PROTOTYPE s: the white fades as the child wakes
    public const int FightBotBossLives = 3;
    public const float KeeperHealthMult = 1f;          // PROTOTYPE: Keeper health over the boss file (job 7, Keeper bot)
    public const float KeeperDamageMult = 1f;          // PROTOTYPE: Keeper blow damage over the boss file (job 7, Keeper bot)
    public const int FightBotKeeperTries = 5;          // PROTOTYPE: keeper mode gives each Keeper this many attempts
    public const float FightBotCastRange = 12f;       // PROTOTYPE: m the fight bot casts from at most (inside the power's own range)
    public const float FightBotBellStand = 5f;        // PROTOTYPE: m the fight bot stands off the Bellwright between rings (inside his 6 m toll, so he tolls; it dodges the toll)
    public const int FightBotHighAimFrames = 30;      // PROTOTYPE 12/16: at most this many frames the bot holds a cast at a high mark while the reticle settles on it
    public const float BellAimUp = 0.7f;   // PROTOTYPE 12/16: fight bot aims this high above a bell's spot (the box is 1.4 m tall)
    public const int FightBotAimTillCastFrames = 24;   // PROTOTYPE 12/16: frames the bot keeps its aim after a bell cast's release until the cast leaves (DualWindow 0.25 s = 15)
    public const float FightBotWaveJumpLead = 0.12f;   // PROTOTYPE 12/16: s before a ground wave reaches its feet that the fight bot jumps
    public const float FightBotArenaFind = 40f;   // PROTOTYPE 12/16: m from a story Keeper to a Keeper arena's piece (a bell) for the fight bot to take that arena as his
    public const float FightBotReticleSlack = 0.4f;   // PROTOTYPE 12/16: m from the mark the camera line may pass for the bot to let go
    public const float FightBotBellOffDeg = 45f;      // PROTOTYPE 12/16: the bot stands this far round from the next bell (3.6 m from it: casts from 3-6 m ring it)
    public const float FightBotCastGap = 0.6f;        // PROTOTYPE: s between the fight bot's casts
    public const float FightBotKeeperAttemptSeconds = 150f;   // PROTOTYPE s: an attempt longer than this counts as lost            // PROTOTYPE: the bot gives a boss this many defeats, then records the loss and skips it
    public const float BlockoutFoeWallMargin = 1.2f;   // PROTOTYPE m: a level foe the file puts past a box room's walls is kept this far inside
    // combat options: camera follow (Off / Gentle / Strong), off by default
    public const float CameraFollowRange = 14f;          // PROTOTYPE m: the nearest foe within this is followed
    public const float CameraFollowFreeAngle = 0.6f;     // PROTOTYPE rad: no turn while the foe is within this of the view
    public const float CameraFollowGentleRate = 1.2f;    // PROTOTYPE rad/s
    public const float CameraFollowStrongRate = 3.0f;    // PROTOTYPE rad/s
    public const float ReduceFlashesScale = 0.3f;
    public const float WardLabelPixel = 0.0011f;          // PROTOTYPE: ward label pixel size at a fixed screen size (about 22 px text at 540p)        // PROTOTYPE: hurt flashes at this strength with Reduce flashes on
    // the Warden ranks (story fight passes): Paviser and Herald
    public const float PaviseFrontMult = 0.15f;          // PROTOTYPE: damage a Paviser takes from the front, through the pavise
    public const float PaviseFrontPosture = 0.25f;       // PROTOTYPE: its break bar from the front
    public const float PaviserHoldRadius = 4f;           // PROTOTYPE m: it never strays further than this from its post
    public const float KorrundLastBlow = 0.7f;           // PROTOTYPE: Korrund's blows in his only duel (enc_2_11), a share of a Paviser's
    public const float KorrundLastHealth = 0.8f;         // PROTOTYPE: and his health there

    // ---- 12/30: the archive's shelves (Story/ShelfWatch.cs). PROTOTYPE
    public const float ShelfTorchFirst = 5f, ShelfTorchEvery = 9f;   // s: from the alarm to the first torch, and between torches
    public const float ShelfTorchPace = 0.8f, ShelfTorchGiveUp = 9f; // times his chase speed; s before he drops the idea
    public const float ShelfLightSeconds = 1.6f;                     // s he stands at the shelf before it catches
    public const float ShelfBeatReach = 2.2f, ShelfBeatSeconds = 1.3f;   // m and s: beating a fire out by hand
    public const int ShelvesForTwoPages = 4, ShelvesForOnePage = 2;  // shelves standing: pages of the Field Grammar found on them

    // ---- 12/30: who and what a fight is about keeping whole (Story/Charges.cs). PROTOTYPE
    public const float ChargeHealth = 100f, ChargeOut = 4.5f, ChargeCampOut = 1.6f;   // each one's health; m from the fight's middle (open fight / a watched camp)
    public const float ChargeFirst = 2f, ChargeEvery = 3f, ChargeGiveUp = 14f;     // s to the first foe that goes for it, between two, before one drops the idea
    public const float ChargeWindup = 0.9f, ChargeBlowEvery = 1.1f;                    // s standing at it before the first blow, and between blows
    public const int ChargeBlows = 4;                                                  // blows before that foe turns back to the player
    public const float ChargeBlowSmall = 11f, ChargeBlowBeast = 16f, ChargeBlowHulk = 20f;   // what one blow takes
    public const float ChargePace = 0.9f, ChargeStay = 6f;                             // times its chase speed; s they stay in sight once it is won
    public const int ChargeWhole = 70, ChargeHurt = 40, ChargeTrust = 4;               // % left that counts as whole, and under which it came through badly (talks remember both); trust it earns with a companion


    // 12/31: the chandlers' porter and the cart on the fifth street (Levels/PorterLane.cs, FifthCart.cs), all PROTOTYPE
    public const float StreetAfter = 2.5f;                                            // s to read how it ended
    public const float PorterPace = 1.7f, PorterLook = 2.4f, PorterTell = 1.1f, PorterSight = 26f, PorterSpot = 0.7f, PorterEars = 0.8f;   // m/s; s he looks back, and s he stands with his back turned first; m he sees; s in plain sight; x the noise a player makes
    public const float PorterLead = 27f, PorterLose = 5f, PorterKnock = 2.6f, PorterSecond = 3f;   // m ahead that is too far, and for how many s; s at the gate; s after the whistle to the second door
    public const int CartHooks = 2;                                                   // hook-men by the page (one more if the book was taken, one fewer if it was spoiled)
    public const float CartPace = 0.8f, CartPaceAlone = 0.65f, CartBack = 12f, CartBackSoon = 2f;        // m/s with both carters, with one; s of a fight before one goes back to it; s before the next try when it was not your blow that stopped him // PROTOTYPE
    public const float CartRound = 7f, CartLook = 2.4f, CartSight = 16f, CartSpot = 0.8f, CartMissed = 9f, CartMoreAfter = 4f;   // s of a hook-man's round and how long he looks back in it; m; s in plain sight; s before somebody misses a man, and from the alarm until two more come
    public const float CartPinTime = 1.8f, CartCatch = 2.4f, CartBurn = 6f, CartSmoke = 4.2f, CartSmokeFoe = 0.11f, CartSmokePlayer = 7f;   // s at the pin; m a flame catches from; s of smoke, m, share of a foe's health a second, damage a second
    // 12/31: the glimpse of Wade on his seat (Levels/Causeway.cs), PROTOTYPE
    public const float GlimpseVeil = 8f, GlimpseSeconds = 6f, GlimpseHand = 3.2f, GlimpseSit = 0.4f;   // s to wait for the loading cover at most; s the shot lasts; s until he lets the hand sink; m the hips sink onto the stone

    // 12/31: the hover bike (Levels/HoverBike.cs), all PROTOTYPE
    public const float BikeTop = 30f, BikeField = 21f, BikeAccel = 11f, BikeBrake = 27f, BikeCoast = 5f, BikeDrag = 13f, BikeBack = 5f;   // m/s on a road, m/s in a field; m/s2 under power, braking, let go, over what the ground holds; m/s backward
    public const float BikeTurn = 1.75f, BikeGrip = 4.6f, BikeGlance = 0.6f;          // rad/s; how fast the way it goes follows the nose; how square a touch may be and still slide
    public const float BikeHover = 0.5f, BikeSeat = -0.1f, BikeKick = 7.4f, BikeFall = 18f, BikeKickRest = 1.1f, BikeSnag = 6f;   // m off the ground; m the rider sits higher; m/s up; m/s2; s; m/s with something round the keel
    public const float BikeReach = 2.6f, BikeOffAt = 7f, BikeLookHold = 0.9f, BikeLookBack = 3.2f;   // m to get on; m/s and under to get off; s a look aside is left alone; how fast the view comes back
    // 12/31: Overtime on the outskirts road (Levels/OutskirtsRace.cs), all PROTOTYPE
    public static readonly float[] OtTime = { 38f, 42f, 46f };                         // s until a farm's last window goes dark
    public const float OtPace = 26.5f, OtWake = 48f, OtLose = 75f, OtLetGo = 6f;      // m/s of a Skirler flat out; m it hears the bike; m behind that it gives up; m/s of the bike below which they fight on foot
    public const float OtTell = 0.65f, OtAir = 0.42f, OtRest = 3.4f, OtLean = 1.7f, OtLands = 1.7f, OtMiss = 3.2f, OtDown = 3.5f, OtSlip = 4f;   // s it crouches, s in the air, s between; m that leaning on it takes; m that a spring reaches; s down after a miss, a knock, the ice
    public const float OtSpringHurt = 9f, OtGripKeep = 0.5f, OtBlow = 0.8f, OtSkirler = 0.6f, OtBinder = 0.5f;   // health; share of speed kept; x their blows; x their health
    public const float OtRamAt = 13f, OtRamFull = 24f, OtRamKeep = 0.82f, OtRamHurt = 0.55f, OtBumpHurts = 14f, OtBumpHurt = 6f;   // m/s to knock anyone down; m/s that breaks a full ward; share of speed kept; share of their health; m/s from which a wall hurts, and how much
    public const float OtWardHealth = 230f, OtWardBack = 0.05f, OtFold = 1.6f;        // what his ward takes from powers and a blade; share a second it fills; s until he is gone
    public const float OtThrustTell = 0.8f, OtThrustRest = 2.6f, OtThrustLong = 7f, OtThrustHurt = 20f;   // s the line shows; s between; m; health
    public const float OtThanks = 0.35f, OtFresh = 0.7f;                               // share of health a saved farm gives back; at least this much for another go
    public const float RushCalmSeconds = 0.5f, RushCalmSpeed = 4f, GapCloseShort = 0.9f;   // PROTOTYPE: after a boss's rush nothing throws it faster than this for this long (s, m/s); a gap closer stops this far off the player (m, on top of its own size)
    public const float OverlapThrow = 24f;            // PROTOTYPE m/s gained in one step: above every blow (the strongest blast gives 16), so it is two bodies parting
    public const int CassiusEscortsFirst = 2;       // PROTOTYPE: who stands with him on the first try (the adept and a cultist); one fewer after a defeat, never under one
    public const float CassiusHurtKept = 0.75f; public const int CassiusHurtMost = 70;   // PROTOTYPE: the share of a lost try's damage he still carries on the next, and the most he can carry (percent)
    public const float CassiusHurtSoft = 0.6f;       // PROTOTYPE: how much lighter his blows land for the hurt he carried in (x the share: 0.7 open takes 0.42 off)
    public const float OtStepHealth = 1.15f, OtStepBlow = 1.1f;                      // DECIDED (Oriid's card 12/31) that he gains a power step if he succeeds out there; how much is a draft: x his health and x his blows at the door
    public const float OtShare = 0.14f, OtShareNear = 7f, OtRamRest = 1f;            // of each blow, for each thrall standing by him; m; s between two rams
    public const int OtRing = 6; public const float OtRingSee = 10f, OtRingBlow = 0.6f;                   // thralls round him in the village; m they come from; x their blows
    public const int OtRingFoot = 3, OtRingLeast = 2;                                 // how many come at once for somebody on foot; the fewest left standing however many tries it took
    public const float OtSpinRest = 4.2f, OtStrand = 5f, OtSnag = 1f, OtSnagHurt = 3f, OtIce = 14f, OtAhead = 8f;   // s between lines; s one stays; s it holds; health; s the river stays frozen; s for a player who remembers the road

    // 12/31: the Cult's scaffold (Levels/CultScaffold.cs), all PROTOTYPE
    public const float ScafBlow = 1.2f, ScafWarden = 1.2f, ScafSee = 10f, ScafHeels = 7f, ScafDaze = 4f;            // x their blows; x the Warden's health; m a thrall sees on the floor; m from the door nobody awake may be; s dazed
    public const float ScafFall = 0.4f, ScafCrush = 0.8f, ScafFallLead = 0.35f, ScafCrushLead = 0.5f, ScafSelfOn = 16f, ScafSelfUnder = 34f;   // share of health for whoever was on a deck and under it, and for a Warden; health it costs the player

    // 12/31: the gallery over the core (Levels/CoreRing.cs), all PROTOTYPE
    public const int CRingCrystals = 6;
    public const float CRingPace = 1.7f, CRingSee = 8.5f, CRingBlow = 1.1f, CRingHulk = 1.35f;                       // a Hulk's m/s on its round; m it sees ahead (about half for somebody who crouches); x its blow and health
    public const float CRingHum = 1.8f, CRingBurst = 5f, CRingHurt = 0.32f, CRingDaze = 5f, CRingSelf = 20f;        // s a struck crystal hums; m it reaches; share of a Hulk's health; s dazed; health it costs the player close by

    // 12/31: the district gates (Levels/DistrictGate.cs), all PROTOTYPE
    public const float TokenReach = 1.9f;   // m: the seal, the signet and the badges (Levels/TokenPiece.cs)
    public const float DGateFirst = 6f, DGateRest = 5f, DGateRun = 4.6f, DGateWalk = 2.2f, DGateWade = 0.45f, DGateInWay = 1.6f, DGateLeader = 5f;   // s to the first rush; s between; m/s of a beast and of whoever leads; x in the water; m in front of a beast that turns it; m at which a leader looks up
    public const float DGateGap = 1.5f, DGateBite = 0.055f, DGateBiteLeader = 0.08f, DGateHome = 0.4f, DGateAgain = 0.5f, DGateBlow = 1.3f;             // s between blows at the gate; share of it a blow takes; what a fire that comes home takes; what it has at least on another try; x blows at the player
    public const float DGateHurt = 0.6f, DGateHurtLeader = 0.4f, DGateDaze = 3.5f, DGateSelf = 24f;                 // share of health the ground takes from a beast, and from a leader; s dazed; health it costs the player who stands on it
    public const float DGatePaviser = 0.65f, DGateRewind = 28f, DGateChoked = 12f, DGateShelf = 1.6f, DGateWind = 9f, DGateBurns = 7f;    // x the Paviser's health; s to wind the cable up; s the pass is choked; s between the noise and the snow; s the wind holds; s the grass burns

    // 12/31: the first bell in the castle yard (Levels/CastleYard.cs), all PROTOTYPE
    public const int YardKnights = 3;                                                  // to a standard
    public const float YardFirst = 5f, YardWarn = 6f, YardRest = 3.5f, YardBossAfter = 8f;   // s before the first bell; s the fires sink before anything comes; s of quiet between rushes; s before the Warden
    public const float YardPace = 4.6f, YardArm = 2.5f, YardSwing = 1.3f, YardCut = 9f, YardNear = 4f, YardDown = 7f;   // a knight's m/s, m, s between blows, health a blow; m from a way that a standard holds it; s on the ground
    public const float YardBlow = 1f, YardWarden = 2f, YardTry = 6.5f, YardLook = 2.6f, YardBreak = 3.5f;   // x a foe's blow; x the Warden's health; s a hunter waits at a shut way before it goes round; s they look for the way out; s he needs to throw a standard down

    // 12/31: the infected street (Levels/InfectedStreet.cs), all PROTOTYPE
    public const int SickPerHouse = 2, SickLines = 2, SickSide = 2;                    // people in a house; lines at once; hunters beside each
    public const float SickStagger = 9f, SickCall = 4f, SickRest = 3f, SickPace = 1.5f, SickPaceOut = 2.4f, SickRun = 5f;   // s the second line starts after the first; s he stands at a door; s before the next; m/s with people, without, and of people who run
    public const float SickInWay = 3.2f, SickHear = 11f, SickSlide = 1.4f, SickIce = 25f, SickCastReach = 2.2f;             // m in front of him that stops him; m a cover is heard; s it takes; s ice holds a drain; m from the drain a cast may land
    public const float SickFire = 7f, SickBurn = 0.7f, SickBurnLead = 0.35f;            // m/s down the street; share of a hunter's health, and of a Warden's
    public const float SickBlow = 0.8f, SickWarden = 0.7f, SickHessa = 2.6f, SickHessaBlow = 0.9f, SickDuelNear = 8f, SickTalk = 3f, SickHornsUntil = 0.6f;   // x their blows; x a line's Warden's health; x hers; m to her before she speaks; s she speaks; share of her health at which she drops the horn, calls left or not
    public const float SickLeapTime = 1.6f, SickLeapPace = 18f, SickLeapRest = 7f;     // s at most; m/s; s before she leaps again

    // 12/31: the plaza door (Levels/PlazaDoor.cs), all PROTOTYPE
    public const int DoorRows = 3, DoorCols = 4, DoorFlame = 2;                        // of the line; how many of the Flame hold the door whatever the player did
    public const float DoorFirst = 7f, DoorGapMin = 3.4f, DoorGapMax = 5.6f, DoorTell = 1f, DoorHeave = 0.9f;   // s to the first beat; s between beats; s the fist is up before one; s their weight is on the door
    public const float DoorBite = 0.13f, DoorBrace = 0.08f, DoorBarAgain = 0.7f, DoorHulkBite = 0.55f, DoorSlam = 18f;   // of the bar per heave; less for each one who holds it; the bar once it is back in; what a Hulk takes off it; health the leaves cost whoever stands behind them
    public const float DoorSprawl = 7f, DoorStartle = 9f, DoorFollow = 3.5f, DoorShutAfter = 2.6f, DoorTie = 1.8f, DoorFriendPace = 4.2f;   // s on the ground; s an open door stands before the next row comes; s behind the row before; s before it can be shut; s a rope takes; m/s
    public const float DoorBlow = 0.8f, DoorHealth = 1f, DoorBack = 2.5f, DoorDownMult = 2.5f, DoorDuelNear = 6.5f, DoorBreath = 0.7f;   // x a soldier's blow and health; x a blow from behind, and on the ground; m to Wade before he salutes; at least this share of health when he does (he lets them get their breath)
    public const float DoorHulkWind = 1.8f, DoorHulkPace = 10f, DoorHulkBlow = 28f, DoorHulkFall = 0.6f, DoorHulkDaze = 5f;   // s before it runs; m/s; health it costs whoever stands there; share of its health the trough takes; s dazed

    // 12/31: the causeway (Levels/Causeway.cs), all PROTOTYPE
    public const float CausePaviserHealth = 0.75f, CauseBlow = 0.65f, CauseWade = 2.8f, CauseBack = 0.45f, CauseHurt = 4f, CauseLose = 3f, CauseGape = 5f;   // x his health and his blows; m/s the Hulk wades; share of his health a blow from behind takes while he watches the road; s he looks for whoever struck him; s until he has lost a player he can't see; s his shield is down after the span breaks
    public const float CauseOrderFirst = 2f, CauseOrderReach = 13f, CauseTurnRest = 0.9f, CauseDrain = 0.3f, CauseFall = 0.25f, CauseShock = 30f;   // s to his first order; m a Hulk runs on one; s a turn of the wheel takes; ponds per s; share of its health the fall costs the Hulk; health Volt costs a player who stands in the water

    // 12/31: the Guard's drill yard (Levels/DrillYard.cs), all PROTOTYPE
    public const int DrillSoldiers = 4, DrillMutineers = 6, DrillFriends = 2, DrillWary = 2;         // in the drill; in the bout for the coat; how many step out of the line after a drill without a foul
    public const float DrillGap = 1.5f, DrillLoose = 5f, DrillFallIn = 2.4f, DrillHold = 3.5f, DrillHoldYours = 7f, DrillMarch = 4f, DrillPace = 3.4f;   // m between shoulders; s of each call (yours = blown by the player); m/s of the march
    public const float DrillFront = 0.35f, DrillBack = 1.7f, DrillShove = 9f, DrillFoul = 12f;   // cosine a shield covers; x a blow from behind; health a marching line costs; s everybody comes after a foul
    public const float DrillReach = 1.7f, DrillBreath = 1.6f, DrillBlow = 1.4f, DrillHealth = 3.6f, DrillHitCap = 0.26f, DrillHitFront = 0.4f;   // m to the whistle; s between two calls of the player's; x a soldier's blow and health; most of their health one blow takes from behind, and x that from anywhere else
    public const int DrillCoatPrice = 400;                                            // marks the cadet owes for the coat

    // 12/31: the night at the monastery (Levels/Monastery.cs), all PROTOTYPE
    public const int MonPages = 12, MonWaves = 3, MonBarBears = 3, MonIceBears = 3;   // pages on the shelf; waves; bodies the barred door and the ice bear
    public const float MonPrepare = 14f, MonPrepareEarly = 26f, MonWaveEvery = 45f;   // s before the first wave (and for a player who remembered); s between waves at most
    public const float MonLook = 5f, MonSearch = 14f, MonPageEvery = 3.2f, MonNear = 2.6f, MonWardenSees = 6f, MonRouse = 5f;   // s at a lamp before it is put out; s a dark room is searched; s a page; m a thrall minds the player at; m a Warden does; s a hit thrall stays on the player
    public const float MonBellPull = 6f, MonBellRest = 14f, MonCastReach = 2.4f;      // s everybody stands at the bell; s until it can ring again; m from a lamp a cast works at
    public const float MonBarHold = 75f, MonHulkPush = 9f, MonFire = 9f, MonBurnFoe = 22f, MonBurnPlayer = 9f;   // body-seconds the bar holds; bodies a Hulk pushes like; s of fire; a second in it
    public const float MonIceGives = 0.5f, MonRefreeze = 22f, MonColdBath = 14f;      // s of too much weight; s of open water; health a cold bath costs
    public const float MonBlow = 0.6f, MonHealth = 0.85f, MonHulkHealth = 0.7f;       // x a raider's blow; x health

    // ---- 12/30: Stormheart's lines, fence and lightning (Levels/VoltLines.cs)
    public const int VoltLinesNeeded = 3;                                // PROTOTYPE finished sites that drop the fence (of five)
    public const float VoltFenceRadius = 20.5f;                          // PROTOTYPE m: between the Linesman's posts and the edge of his hill
    public const float VoltBareSeconds = 2.5f;                           // PROTOTYPE s a swung blade stays bare to the sky
    public const float VoltStrikeReach = 2.2f, VoltStrikeHurt = 18f, VoltStrikeFoe = 60f;   // PROTOTYPE m from the bolt; what it does to the player and to a foe
    public const float VoltHandCharge = 8f;                              // PROTOTYPE s a ridge switch keeps a charge from the hand
    // ---- 12/30: the Preview Chamber under the Crucible (Levels/CrucibleChamber.cs)
    public const float ChamberCarry = 12f, ChamberLoad = 0.8f, ChamberLoadWet = 1.6f, ChamberHitLoses = 3f;   // PROTOTYPE s a plate's sign stays in the hands; s to load, dry and under water; s a blow costs
    public const float ChamberReach = 2.6f, ChamberCastReach = 2.4f, ChamberPostHold = 20f;                   // PROTOTYPE m to give by hand, m from a cast's end, s a door post keeps a sign
    public const float ChamberWaterPer = 0.24f, ChamberRise = 0.06f, ChamberDrain = 0.12f;                   // PROTOTYPE m of water for each open vent, m/s up and down
    public const float ChamberDoorWater = 0.3f, ChamberWade = 0.45f, ChamberWadeSpeed = 0.72f, ChamberIsleHigh = 0.95f;   // PROTOTYPE m the door still folds in, m that slows a walker, x pace, m of the dry island
    public const int ChamberHunterCap = 3;                                                                    // PROTOTYPE pack hunters up at once
    public const float ChamberHunterEvery = 6f, ChamberHunterBlow = 0.5f, ChamberHunterHealth = 0.7f;         // PROTOTYPE s between hunters, from all the open vents in turn; x blow; x health; health a read line gives back
    public const float ChamberWardenAfter = 7f, ChamberWardenBlow = 0.7f, ChamberWardenHealth = 1f;         // PROTOTYPE s from the third vent shut to the Warden
    public const float ChamberBurstReach = 4f, ChamberBurstHurt = 160f, ChamberBurstSelf = 22f;               // PROTOTYPE m and damage of a vent given its opposite
    // ---- 12/30: the vault stair and its three vaults (Levels/VaultStair.cs, VaultStairRooms.cs). PROTOTYPE
    public const int VaultPack = 3, VaultFlock = 6, VaultHerons = 2, VaultJaws = 2;     // hunters in each cell; Skirlers in the Veil; Stiltwings and Brinejaws in the Mire
    public const float VaultPackWake = 5f, VaultPackBlow = 0.6f, VaultPackHealth = 0.8f, VaultHeal = 40f; // s from the key to the cell waking; x blow; x health
    public const float VeilBrush = 1.0f, VeilCallSeconds = 7f, VeilNear = 2.6f, VeilRouse = 5f;   // m to brush a curtain; s the flock stays at one; m it notices somebody; s it stays angry when hit
    public const float VeilPeck = 7f, VeilBlow = 0.6f, VeilWardenBlow = 0.7f, VeilWardenHealth = 0.9f;   // a second of one Skirler on whoever the curtain caught; x blows; x health
    public const float SunLap = 34f, SunRing = 6.8f, SunSpot = 2.2f, SunRead = 1.1f, SunReadReach = 4.4f;   // s for the light to go round; m ring and spot; s of light on a stone; m from which it can be read
    public const float SunBurnPlayer = 9f, SunBurnFoe = 55f, SunDaze = 2.2f, SunMirrorRest = 2.5f, SunHulkBlow = 0.6f, SunHulkHealth = 0.75f, SunWake = 3f;   // a second in the light; s a Hulk is dazed; s the mirror rests; m a Hulk wakes at
    public const float MireDeep = 0.34f, MireWade = 0.8f, MireLoud = 1.4f, MireForget = 0.9f, MireStill = 1.5f, MireRead = 1.8f;   // m of water; x pace; m/s that a Brinejaw hears; s of quiet it forgets after; s a Stiltwing needs; s to read a stone by foot
    public const float MireSplash = 4f, MireStab = 45f, MireBlow = 0.6f, MireHealth = 0.8f;   // s a splash is heard for; a second of a Stiltwing on a Brinejaw that lies still
    // ---- 12/30: the road below the Spine gate (Levels/SpineRoad.cs)
    public const int SpineCarts = 6, SpineFlockCap = 7;                  // PROTOTYPE carts on the road; beasts up at once
    public const float SpineCartHits = 100f, SpineCartEvery = 14f, SpineCartPace = 1.9f;   // PROTOTYPE a cart's strength, s between carts, m/s
    public const float SpineBite = 5f, SpineBiteReach = 3f;              // PROTOTYPE a beast at a cart: strength taken a second, m
    public const float SpineEarshot = 17f, SpineBellEvery = 2.2f;        // PROTOTYPE m the bell carries, s between strokes
    public const float SpineRingerPace = 1.5f, SpineRingerNotice = 6f;   // PROTOTYPE m/s up the road; m at which it turns on the player
    public const float SpineRingerAt = 10f, SpineSecondAt = 44f;         // PROTOTYPE s: when each Warden comes round the bend
    public const float SpineRingerHealth = 0.8f, SpineRingerBlow = 0.6f, SpineHulkHealth = 0.7f, SpineHulkBlow = 0.6f, SpineBeastHealth = 0.6f, SpineBeastBlow = 0.5f;   // PROTOTYPE shares: this fight is about the road
    public const float SpineRouseSeconds = 7f, SpineBeastPace = 0.8f;    // PROTOTYPE s a struck beast forgets the bell; its run to a cart, a share of its chase
    public const float SpineFodderScent = 60f, SpineEatReach = 3f, SpineFodderHold = 1.2f;   // PROTOTYPE
    public const float SpineThawSeconds = 45f, SpineThawByHand = 8f, SpineDropHold = 1.5f;   // PROTOTYPE the winch: s to thaw, how much faster by hand, s to let it go
    public const float SpinePropHold = 1.2f, SpineSnowDelay = 1.6f, SpineSnowHalf = 5f, SpineSnowHurt = 400f, SpineSnowSelf = 35f;   // PROTOTYPE the shelf over the narrows
    public const float SpinePikeReach = 5f, SpinePikeHurt = 25f, SpineSafeZ = 7f;            // PROTOTYPE the Guard's pikes: m out from the gate, hurt a second; carts nearer than this are home
    public const float SpineFireLight = 2.2f;
    public const int SpineFedCounts = 4;                                 // PROTOTYPE beasts fed before people talk of it
    public static readonly (float At, int Count)[] SpineWaves = { (3f, 2), (14f, 3), (30f, 2), (46f, 3), (60f, 2), (72f, 2) };   // PROTOTYPE
    public const float PaviserOrderFirst = 1.5f;           // PROTOTYPE s: its first order to a chained Hulk
    public const float PaviserOrderGap = 8f;             // PROTOTYPE s: between orders
    public const float HeraldCallFirst = 4f;             // PROTOTYPE s: its first horn call after it engages
    public const float HeraldCallGap = 14f;              // PROTOTYPE s: between calls
    public const float HeraldHornWindup = 1.6f;          // PROTOTYPE s: the horn's long windup (hit it to choke the call)
    public const float HeraldChokeDamage = 1f;           // PROTOTYPE: damage taken during the windup that chokes the call (any real hit)
    public const float HeraldKeepAway = 5f;              // PROTOTYPE m: it backs off a player closer than this
    public const float HeraldBackOff = 0.8f;             // PROTOTYPE: its back-off speed, a share of its chase speed
    // trust 30 payoff: a companion steps in when the player is down
    public const float CompanionStepInCooldown = 30f;    // PROTOTYPE s
    public const float CompanionStepInSeconds = 2.5f;    // PROTOTYPE s: the rush and the cover
    public const float CompanionStepInRush = 2.5f;       // PROTOTYPE: rush speed, times the companion's speed
    public const float CompanionStepInStagger = 0.8f;    // PROTOTYPE s: a stagger this long counts as down
    public const float CompanionStepInStaggerFoe = 0.9f; // PROTOTYPE s: the foe's swing is broken for this long
    public const float CompanionStepInPosture = 0.35f;   // PROTOTYPE: share of the foe's break bar the step-in blow fills
    // quest encounters (EncounterStage)
    public const float TurnBreath = 0.7f;                // PROTOTYPE share of health a player has at least when the next pair of elites comes to an empty field
    public const float EncounterSpawnRadius = 11f;       // PROTOTYPE m: waves come in on a ring this far from the centre
    public const int EncounterNextWaveAt = 2;            // PROTOTYPE: the next wave comes when the field is down to this many
    public const float EncounterSurviveSeconds = 90f;    // PROTOTYPE s: survive's clock
    public const float EncounterCaptainTalk = 2.5f;      // PROTOTYPE s: a dueling captain talks this long first
    public const float EncounterSparLoseAt = 0.15f;      // PROTOTYPE: a spar is lost under this share of health (no death)
    public const float EncounterSparWinAt = 0.4f;        // PROTOTYPE: a sparring partner yields under this share (or its guard broken)
    public const float EncounterReachRadius = 3f;        // PROTOTYPE m
    public const float BossTauntAfter = 8f;              // PROTOTYPE s: a priest's or Cassius's taunt comes this far into a stage
    public const float BossTauntSilence = 6f;            // PROTOTYPE s: ...when nobody has spoken for this long
    public const float BossSeesHealShare = 0.05f;        // PROTOTYPE: a heal this share of max health or more draws the boss's line
    public const int JuiceFinisherFrames = 5;            // PROTOTYPE frames: a finisher's contact stop
    // ---- combat feel probe and fixes (12/16, tag fightfeel) [DRAFT - Claude]
    public const float LightTapCredit = 0.12f;           // PROTOTYPE s: the most of a tap's hold that counts toward the wind-up (the swing starts from the press)
    public const float SwingPressBuffer = 0.32f;         // PROTOTYPE s: a press during a swing's blade or early recovery waits this long for the next step
    public const float FodderReelSeconds = 0.22f;        // PROTOTYPE s: a landed blow stops a fodder foe this long (elites hold until their guard breaks)
    public const float MagnetStepMax = 1.0f;             // PROTOTYPE m: the most a swing steps in toward the foe the magnet picked
    public const float MagnetStepSpeed = 8.0f;           // PROTOTYPE m/s of that step (through the wind-up and the blade)
    public const float MagnetStepReachFrac = 0.85f;      // PROTOTYPE: the step ends with the foe this far into the blade's reach
    public const float OffscreenTellAngle = 62f;         // PROTOTYPE deg off the view: past this a winding-up foe counts as out of view
    public const float OffscreenTellRange = 9f;          // PROTOTYPE m: no edge mark for foes further than this
    public const int FeelTapSlackFrames = 2;             // PROTOTYPE frames a tapped light may add on top of the wind-up (probe floor)
    public const int FeelBufferFromFrame = 8;            // PROTOTYPE frame of a swing from which a second press must be kept (the blade's first hit frame)
    public const float FeelReactionSeconds = 0.25f;      // PROTOTYPE s: a person's reaction to a tell (probe floor)
    public const float FeelTellMargin = 0.05f;           // PROTOTYPE s on top of reaction + dodge start (probe floor)
    public const int FeelWhiffMaxFrames = 36;            // PROTOTYPE frames: a missed starter-weapon swing frees the hands by here (probe floor)
    public const float JuiceArcSeconds = 0.09f;          // PROTOTYPE s: a Volt weave's arc flicker
    public const float JuiceFinisherFov = 6f;            // PROTOTYPE deg: a finisher's camera punch-in
    public const float JuiceFinisherFovSeconds = 0.4f;   // PROTOTYPE s
    // Beast tribe kits (AI/BeastTribes.cs) [DRAFT - Claude]
    public const float HollowhornHealth = 1.25f, StiltwingHealth = 0.8f, RimebackHealth = 1.6f, BrinejawHealth = 0.9f;   // PROTOTYPE x the beast body
    public const float TribeWeakMult = 1.4f;              // PROTOTYPE damage taken while the tribe's weakness holds
    public const float FaunaOpeningMult = 1.6f;           // PROTOTYPE charged fauna: damage taken in a kit opening (drake climb, hulk underside, behemoth after the bite)
    public const float FaunaWeakStun = 1.2f;              // PROTOTYPE charged fauna: stagger when its weakness lands (Volt on the reef warden, Dawnlight on the behemoth)
    public const float BarnacleShellMult = 0.35f;         // PROTOTYPE barnacle hulk: damage through the shell outside an opening
    public const float BarnacleCrackSeconds = 8f;         // PROTOTYPE barnacle hulk: Thrum cracks the shell this long
    public const float SirenSongBreakStun = 1.5f;         // PROTOTYPE abyssal siren: stagger when a hit breaks the song
    public const float SirenSongReach = 10f;              // PROTOTYPE abyssal siren: the song pulls from this far
    public const float SirenSongPull = 7f;                // PROTOTYPE abyssal siren: pull speed added toward it
    public const float HollowhornStuckRecover = 2.2f;     // PROTOTYPE x recovery when the charge whiffs (horns in the ground)
    public const float HollowhornTripStun = 2.2f;         // PROTOTYPE s a chilled Hollowhorn trips on its charge
    public const float StiltwingUnderRange = 1.4f;        // PROTOTYPE m "under the legs"
    public const float StiltwingUnderMult = 1.35f;        // PROTOTYPE damage taken from under the legs
    public const float StiltwingBuckleStun = 1.8f;        // PROTOTYPE s Thrum buckles it
    public const float RimebackTurnMult = 0.22f;          // PROTOTYPE x turn rate (slow to turn)
    public const float RimebackBackMult = 1.5f, RimebackFrostFront = 0.7f;   // PROTOTYPE damage from behind / into the frost
    public const float RimebackRattleAfter = 2.0f;        // PROTOTYPE s behind it before the spine rattle comes
    public const float RimebackMeltSeconds = 8f;          // PROTOTYPE s the frost stays melted after fire
    public const float BrinejawDrySeconds = 12f;          // PROTOTYPE s out of water until bone dry
    public const float BrinejawDryClipAt = 0.7f;          // PROTOTYPE Brinejaw: past this dryness it plays its bone-dry idle once (art 12/04)
    public const float BrinejawWetSpeed = 1.2f, BrinejawDrySpeed = 0.55f, BrinejawDryRecover = 1.8f;   // PROTOTYPE
    public const float BrinejawShockStun = 1.6f;          // PROTOTYPE s Volt drops it
    public const float CultistParryReel = 1.6f;           // PROTOTYPE x stagger on a parried Cultist
    public const float TellArtFit = 1.12f;   // PROTOTYPE the ring texture's ring sits a little inside its square: the plane is this much wider than the reach
    public const float DotNumberEvery = 1f;   // PROTOTYPE damage over time on a foe shows as one number this often (playtest r4)
    public const float SmithPoisonDps = 4f, SmithPoisonSeconds = 5f;   // PROTOTYPE smith work poison_on_hit: a slow poison on an unwarded foe
    public const float EncounterBossHealthHeavy = 1.5f;   // PROTOTYPE a heavy body (Hulk, Warden) standing as a fight's boss (quests balance sim 12/04)
    public const float EncounterBossHealth = 2.5f, EncounterBossSize = 1.35f;   // PROTOTYPE a plain body standing as a fight's boss (bounty nest mothers)
    public const float SkirlerRoofCheck = 8f;             // PROTOTYPE m a roof this close overhead stops the rake and dive
    public const float CompanionSetupScan = 0.5f;        // PROTOTYPE s: how often a companion looks for an element setup to call
    public const float PostureBreakTime = 2.2f;        // PROTOTYPE [GUESS]: s a broken foe reels (open, takes more weapon damage)
    public const float PostureBrokenDamageMult = 1.5f; // PROTOTYPE [GUESS]: weapon damage on a broken foe
    public const float PostureCrushMult = 2.5f;        // PROTOTYPE [GUESS]: a finisher or heavy on a broken foe (ends the break)
    public const float EliteFlinchCooldown = 2.5f;     // PROTOTYPE (12/10): s before a posture elite can be flinched out of a windup again
    public const float WardenGrownDamageMult = 0.45f;  // PROTOTYPE (12/30, was 0.6; 12/10): the grown player's weapon damage on a Warden (its health stays for the child's Prologue)
    public const float WardenPoise = 20f;              // PROTOTYPE (12/10, was 14): the hit that flinches a Warden's windup (a string's light steps don't; a heavy does)
    public const float EliteParryStagger = 0.6f;       // PROTOTYPE (12/10): s a grown player's parry reels a posture elite (fodder keep StealthTuning.ParryStagger 1.5 s)
    public const float PostureParryShare = 0.4f;       // PROTOTYPE [GUESS]: share of max posture a parry deals
    public const float FlinchStagger = 0.3f;           // PROTOTYPE [GUESS]: s a flinch interrupts a windup
    public const float WeaveEnergyCost = 14f;          // PROTOTYPE [GUESS]: energy a weave art costs
    public const float WeaveBurnSeconds = 4f;          // PROTOTYPE [GUESS]
    public const float WeaveChillSeconds = 3f;         // PROTOTYPE [GUESS]
    public const float WeaveFrostCrackPosture = 12f;   // PROTOTYPE [GUESS]: extra posture when Shatter slam hits a chilled foe
    public const float WeaveStunSeconds = 0.6f;        // PROTOTYPE [GUESS]
    public const float WeaveWetSeconds = 6f;           // PROTOTYPE [GUESS]
    public const float WeaveDazzleSeconds = 2f;        // PROTOTYPE [GUESS]
    public const float WeldFoeSeconds = 2f;            // PROTOTYPE [GUESS]: a welded living foe is pinned this long (x0.6-1.4 by charge)
    public const float WeaveWorldStrength = 1.0f;      // PROTOTYPE [GUESS]: a weave art's strength on the world (a cast is 0.6 tap to 1.5 full)
    // v9 combat pass: enemy attack patterns (AI/EnemyMoves.cs)
    public const float FoeLeapSpeed = 13f, FoeLeapShare = 0.55f, FoeLeapFrom = 0.8f;   // PROTOTYPE (12/31) m/s a foe comes in at, the most of a windup it may spend in the air, and the shortest way worth leaping
    public const float FoeCommit = 0.1f, FoeThrustCommit = 0.25f, FoeThrustCone = 32f, FoeLeapWide = 0.4f;   // PROTOTYPE (12/31) s before the blow a foe stops turning after the player (a thrust: sooner), how wide a thrust lands (degrees either side), and how far past its own flank a leaping body still catches somebody (m)
    public const float FoeLandGap = 0.22f, FoeLandWaitMost = 0.5f;   // PROTOTYPE (12/31) s kept between two foes' blows at one player, and the longest a foe holds its own back for that
    public const float FoeSpringHeight = 0.7f, FoeSpringTilt = 0.35f, FoeDipDepth = 0.6f, FoeLeanTilt = 0.22f, FoeSwingThrough = 0.05f;   // PROTOTYPE (12/31) looks of a leap: metres up, radians, metres down for a flyer, lean of a thrust; the arm is through this long after a clip's marked hit
    public const float FoeStandRoom = 0.4f, FoePullUp = 12f, FoeStepBack = 2.5f;   // PROTOTYPE (12/31) m of the player's own room after a leap, how hard the body pulls up (1/s), and m/s it gives back if it came too near
    public const float HitJolt = 0.28f, HitJoltElite = 0.17f, HitJoltHulk = 0.07f, HitJoltSeconds = 0.28f, HitJoltRise = 0.05f;   // PROTOTYPE (12/31) radians a struck body rocks away from the blow
    public const float FoeChainWindup = 0.18f;         // PROTOTYPE [GUESS]: windup of a chained follow-up strike
    public const float FoeAntiTurtleSeconds = 1.2f;    // PROTOTYPE [GUESS]: a block held this long draws perilous moves (x4 weight)
    public const float FoePunishCooldown = 3f;         // PROTOTYPE [GUESS]: s between one foe's punishes of an opening
    public const float FoeDeflectPostureShare = 0.2f;  // PROTOTYPE [GUESS]: extra posture share when a perilous thrust is parried
    public const float FoeGrabHold = 0.8f;             // PROTOTYPE [GUESS]: s a landed grab holds the player
    // v9 combat round 2: boss fights (Story/BossMovesFight.cs)
    public const float BossSlamFireRadius = 3f;        // PROTOTYPE [GUESS]: m of ground a fire slam sets burning
    public const float BossDrinkRadius = 8f;           // PROTOTYPE [GUESS]: m around the boss it drinks burning ground from
    public const float BossDrinkWardPerCell = 0.02f;   // PROTOTYPE [GUESS]: ward integrity mended per burning cell drunk
    public const float BossDrinkPosturePerCell = 15f;  // PROTOTYPE [GUESS]: posture taken off per burning cell drunk
    public const float BossRushLockSeconds = 0.4f;     // PROTOTYPE [GUESS]: a rush stops tracking this long before it goes
    public const float BossRushWidth = 1.3f;           // PROTOTYPE [GUESS]: half-width of a rush's hit line, m
    // v9 combat onboarding (Story/CombatPrompts.cs, Story/CampaignYard.cs)
    public const float PromptCardSeconds = 6f;         // story thread: prompt cards fade after 6 s
    public const float PromptCardMinSeconds = 3f;      // PROTOTYPE [GUESS]: a card stays at least this long before the next one replaces it
    public const float KitCardGapSeconds = 20f;        // PROTOTYPE: staged teaching, play seconds between two new prompt cards (campaign only)
    public const int KitStageSeenToAdvance = 5;        // PROTOTYPE: stage 3 cards seen that open stage 4 without the first trial
    public const float YardCallRange = 6f;             // PROTOTYPE [GUESS]: m from Holm at which he calls out
    public const float YardLessonSeconds = 60f;        // PROTOTYPE [GUESS]: a lesson moves on after this long, done or not
    public const float YardKnightDamageMult = 0.35f;   // PROTOTYPE [GUESS]: practice blades hit soft
    public const float YearsFrameSeconds = 40f;        // PROTOTYPE [GUESS] (story lane 12/09): each of the three years frames moves on after this, done or not
    public const int YearsBlocks = 2;                  // PROTOTYPE [GUESS]: blocks that pass the stance frame
    public const float RailRideSeconds = 2.5f;         // PROTOTYPE [GUESS]: the fade on the Ring line ride to the west gate
    public const float SliceEndDuskHour = 18.5f;       // PROTOTYPE [GUESS] (story lane 12/09): the slice ends on the Crowns at dusk
    public const float LockedLineSeconds = 2.2f;       // PROTOTYPE [GUESS] (story lane 12/10): a locked first-view line (the first death) stays this long before Continue takes
    // v9 combat voice (Story/CombatBarks.cs)
    public const float BarkSpeakerGap = 4f;            // story thread: at most one bark per 4 s per speaker
    public const float KeeperLineGap = 5f;             // story thread: never more than one Keeper line every 5 s
    public const float BarkShowSeconds = 2.5f;         // PROTOTYPE [GUESS]: a bark stays over the speaker this long; nobody else talks meanwhile
    // v9 combat round 3: the Rime Bride and the Linesman (Story/BossMovesFight.cs)
    public const int BrideEchoUnblockableRepeats = 2;  // PROTOTYPE [GUESS]: the same string this many times in a row comes back unblockable
    public const float BrideEchoDamagePerRepeat = 6f;  // PROTOTYPE [GUESS]: extra echo damage per repeat past the first
    public const float BrideCopyRadius = 2.5f;         // PROTOTYPE [GUESS]: m of her copied cast
    public const float BrideSetdownRest = 4f;          // PROTOTYPE [GUESS]: s the Rime Bride copies nothing after the player sets the lantern down mid-fight (hf_keeper_setdown)
    public const float MercyBasinNear = 2.5f;          // PROTOTYPE [GUESS]: m past a basin sensor's radius that still counts as "at a basin" (as_mercy_thrash)
    public const float KeeperWardLineWait = 6f;       // PROTOTYPE [GUESS]: s a Keeper's ward line may wait for the subtitle bar after the ward re-forms
    public const float BellLeanDegrees = 18f;          // PROTOTYPE [GUESS]: how far the next bell leans back the beat before it rings (ic_bell_next)
    public const float LinesmanBlow = 0.7f, LinesmanBlowPerPost = 0.1f;   // PROTOTYPE 12/30: x his blows, less for each post taken for good (VoltLines)
    public const float LinesmanJumpStrike = 3f;        // PROTOTYPE [GUESS]: m he strikes on landing from an arc jump
    public const float LinesmanRailWidth = 1.5f;       // PROTOTYPE [GUESS]: half-width of a live rail in a ring surge
    // v9 combat round 4: Drowned Mercy, Bellwright, King's Shadow (Story/BossMovesFight.cs)
    public const float MercyPullDistance = 4f;     // boss data: undertow pulls the player 4 m
    public const float MercyPullSeconds = 0.35f;   // PROTOTYPE [GUESS]
    public const float MercySweepReach = 3f;       // PROTOTYPE [GUESS]: m her arm sweep reaches after the pull
    public const float MercySludgeSize = 6f;       // PROTOTYPE [GUESS]: m across the sludge pool a sore burst leaves
    public const float MercyBasinCalm = 6f;        // boss data: a cleansed basin calms her 6 s
    public const float BossWaveSpeed = 9f;         // PROTOTYPE [GUESS]: m/s a tide or rattle wave rolls out
    public const float BossWaveMaxRadius = 28f;    // PROTOTYPE [GUESS]
    public const float BellTollGap = 0.83f;        // boss data: a double toll rings again one beat (0.83 s) later
    public const float BellDoubleTollRange = 9f;   // boss data: double toll reaches 9 m
    public const float BellSilenceSeconds = 4f;    // boss data: silence hides tells 4 s
    public const int BellHelpAfter = 1;            // PROTOTYPE (2 until 12/31): defeats before the fight helps (longer window, beat ring shown)
    public const float BellMissMult = 0.3f;        // PROTOTYPE x his toll's damage when a bell goes unanswered (0.5 until 12/31)
    public const float BellStaggerSeconds = 1.5f;  // boss data: a bell answered on the beat stuns him 1.5 s
    public const float BellFinisherSeconds = 6f;   // boss data: a run of three bells opens a 6 s stagger
    public const float ShadowStepBehind = 1.6f;    // PROTOTYPE [GUESS]: m behind the player he appears
    public const float ShadowEclipseSeconds = 8f;  // PROTOTYPE [GUESS]
    public const float ShadowEclipseHitMult = 1.3f; // boss data: his hits +30% in the dark
    public const float ShadowCrownRadius = 3.5f;   // PROTOTYPE [GUESS]: m of the crown's ring (boss data range 7 = across)
    public const float ShadowSafeRadius = 4f;      // PROTOTYPE [GUESS]: m of the safe circle a Dawnlight or Pyre cast lights
    // v9 combat round 4: companions in combat (Story/CompanionCombat.cs; story thread's numbers are guesses too)
    public const float CompanionCalloutGap = 6f;     // story thread: at most one callout every 6 s
    public const float KaelinOverheadPosture = 0.4f; // story thread: her Overhead fills 40% of a break bar
    public const float RattledPostureMult = 1.5f;    // PROTOTYPE [GUESS]: a rattled foe's guard is down
    public const float OpenedPostureMult = 1.25f;    // story thread: opened up fills 25% faster
    public const float RhenArc = 2.5f;               // PROTOTYPE [GUESS]: m the last swing's arc reaches past his target
    public const float LiraelSoakRadius = 4f;        // story thread
    public const float LiraelMendBelow = 0.3f;       // story thread: mends once a fight under 30%
    public const float LiraelMendShare = 0.35f;      // PROTOTYPE [GUESS]
    public const float SaiyaSaltSeconds = 2f;        // story thread: the salt flask blinds 2 s
    public const float WadeGuardEvery = 8f;          // PROTOTYPE [GUESS]
    public const float WadeParryEvery = 10f;         // story thread: once per 10 s
    public const float WadeParryReach = 2.6f;        // PROTOTYPE [GUESS]
    public const float TandemBurstRadius = 3f;       // story thread: the charged burst stuns within 3 m
    public const float TandemStunSeconds = 2f;       // PROTOTYPE [GUESS]
    // v9 combat round 4: the duels, Cassius and Wade (Story/BossMovesFight.cs; story thread's big fight scripts)
    public const float WadeGuardSeconds = 2.5f;      // story thread: iron guard takes nothing from the front for 2.5 s
    public const float WadeGuardThrumPosture = 0.4f; // PROTOTYPE [GUESS]: Thrum breaks the guard and fills this much bar
    public const int WadeRows = 6;                   // PROTOTYPE [GUESS]: shield rows round the arena
    public const float WadeRowRadius = 9f;           // PROTOTYPE [GUESS]: m the rows shrink the arena to
    public const float WellReachMult = 1.4f;         // PROTOTYPE [GUESS]: the well pulls from this far (x its ring)
    public const float WellPullSpeed = 3f;           // PROTOTYPE [GUESS] m/s
    public const float SealPullSpeed = 3.5f;         // PROTOTYPE [GUESS] m/s
    public const float AnchorCastWindow = 2f;        // PROTOTYPE [GUESS]: a Hoarfrost or Draw cast this recent anchors
    public const float CassiusCraftDamage = 12f;     // PROTOTYPE [GUESS]
    // ---- v9 co-op prototype: shared overhead view that splits when the players part ----
    public const float CoopSplitDistance = 18f;        // PROTOTYPE [GUESS]. Flat metres apart before the view splits. Godot's demo uses 20.
    public const float CoopMergeDistance = 13f;        // PROTOTYPE [GUESS]. Must close to this before the views join again (the hysteresis gap).
    public const float CoopSplitHeight = 4.5f;         // PROTOTYPE [GUESS]. A floor and a half: rooftop vs street splits even when close (BG3 patch 8 rule).
    public const float CoopMergeHeight = 3f;           // PROTOTYPE [GUESS].
    public const float CoopMergeDwell = 0.6f;          // PROTOTYPE [GUESS]. Seconds inside the merge band before the views join.
    public const float CoopHeightBlendRate = 6f;       // PROTOTYPE [GUESS]. How fast a floor split recentres each view on its own player.
    public const float CoopBoomNear = 9f;              // PROTOTYPE [GUESS]. Shared view distance when side by side ("a little wider" than the 3.5 m solo boom).
    public const float CoopBoomFar = 14f;              // PROTOTYPE [GUESS]. Shared view distance at the split point, and each split view's distance.
    public const float CoopPitch = -0.78f;             // PROTOTYPE [GUESS]. About 45 degrees down: overhead, still reads rooftops.
    public const float CoopLookHeight = 1.1f;          // PROTOTYPE [GUESS]. The view aims at chest height.
    public const float CoopDividerPx = 4f;             // PROTOTYPE [GUESS]. Framer's thin neutral divider, fades in with distance.
    public const float CoopSplitRenderScale = 0.72f;   // PROTOTYPE [GUESS]. 3D render scale per view while split: two views at 0.72 is about one view's pixels.
    public const float CoopTurnSpeed = 2.2f;           // PROTOTYPE [GUESS]. Radians a second for the camera turn keys or right stick.
    public const float CoopYawAlignRate = 5f;          // PROTOTYPE [GUESS]. Split views ease to one heading before they may join.
    public const float CoopYawJoinGap = 0.12f;         // PROTOTYPE [GUESS]. Radians apart the two headings may be when the views join.
    public const float CoopPointerInset = 44f;         // PROTOTYPE [GUESS]. Pixels the partner arrow keeps from the screen edge and the split line.
    public const float CoopPointerScale = 0.9f;        // PROTOTYPE [GUESS]. Partner arrow size (Oriid 12/02: smaller than the first pass's 1.5).
    public const float CoopPointerAlpha = 0.45f;       // PROTOTYPE [GUESS]. Partner arrow at rest: see-through, never in the way.
    public const float CoopPointerAlphaHud = 0.9f;     // PROTOTYPE [GUESS]. While the HUD button is held.
    public const float CoopStandInSpeed = 5.5f;        // PROTOTYPE [GUESS]. Stand-in body run speed in the co-op yard.
    public const string CoopHudAction = "CoopHud";   // C1: hold-to-show co-op HUD (PS5 touchpad, V; seat 2 N)
    public const float BatchCellSize = 48f;   // PROTOTYPE [GUESS]. Ground cell (m) for merged static city meshes; smaller culls better, larger draws fewer.
    public static bool BatchCity = true;   // v9 speed track: merge the plaza's still CSG into a few meshes at load (StaticBatcher).
    public const float CoopGuestXpRate = 0.5f;        // PROTOTYPE [GUESS]. A guest's XP rate in a friend's world (Souls style; Oriid 12/02 asked for a reduced rate).
    public const float CoopGuestXpRateHarsh = 0.4f;   // PROTOTYPE [GUESS]. The same on Harsh.
    public const float CoopKillXp = 4f;               // PROTOTYPE [GUESS]. Base soul XP for a foe the guest finishes (no kill XP exists in solo yet).
    public const float CoopAssistRange = 20f;         // PROTOTYPE [GUESS]. A guest this close when a foe falls gets half the kill share.
    public const float CoopFoeHealthMult = 1.6f;      // PROTOTYPE [GUESS]. Foe health while two players are in (no level scaling; attack turns are already per player).
    public const float CoopAssistHold = 0.25f;        // PROTOTYPE [GUESS]. Hold Use this long near your partner to start an assist (a tap stays pick-up).
    public const float CoopSteadyHold = 0.6f;         // Moddz v0 [GUESS]. Total hold to Steady a staggered or grabbed partner.
    public const float CoopSteadyRange = 1.5f;        // Moddz v0 [GUESS].
    public const float CoopCoverRange = 2.0f;         // Moddz v0 [GUESS].
    public const float CoopCoverTime = 2.0f;          // Moddz v0 [GUESS].
    public const float CoopCoverRangedMult = 0.5f;    // Moddz v0 [GUESS]. Ranged damage the covered partner takes.
    public const float CoopBoostRange = 1.2f;         // Moddz v0 [GUESS].
    public const float CoopBoostWindow = 1.5f;        // Moddz v0 [GUESS].
    public const float CoopBoostVelocity = 9.5f;      // PROTOTYPE [GUESS]. Upward speed of a boost (about a 2.4 m ledge).
    public const float CoopLeaveHold = 1.0f;          // PROTOTYPE [GUESS]. Hold Start this long on pad 2 to leave.
    public const float CoopFollowJump = 20f;          // PROTOTYPE [GUESS]. Player 1 moving this far in one frame (a chapter teleport, a retry) brings player 2 along.
    public const float CoopP2Respawn = 12f;           // PROTOTYPE [GUESS]. Bleed-out: seconds a downed player lies there for their partner to revive. Player 2 then gets up beside player 1 anyway (the fight goes on); player 1 respawns as in the solo game.
    public const float CoopReviveHold = 2f;           // PROTOTYPE [GUESS]. Hold Use this long beside a downed partner to revive them.
    public const float CoopReviveReach = 2.5f;        // PROTOTYPE [GUESS]. How close the reviver must stand.
    public const float CoopReviveHealth = 0.4f;       // PROTOTYPE [GUESS]. A revived player gets up with this share of their health.
    public const float CoopRetargetEvery = 1.5f;      // PROTOTYPE [GUESS]. With two players in, a chasing foe re-checks who is nearest this often.
    public const float CoopRetargetMargin = 4f;       // PROTOTYPE [GUESS]. ...and switches only when the other player is this much closer.
    // v9 combat round 5: the priests' Stands (Story/BossMovesFight.cs)
    public const float PriestSummonRing = 4f;        // PROTOTYPE [GUESS]: m from the priest its summons appear
    public const float PriestSprayRadius = 2.5f;     // PROTOTYPE [GUESS]
    public const float PriestStitchWard = 0.25f;     // PROTOTYPE [GUESS]: ward share the Mender's stitch mends
    public const float PriestStitchHealth = 0.05f;   // PROTOTYPE [GUESS]
    public const float PriestEdgePosture = 0.35f;    // PROTOTYPE [GUESS]: break bar share an edge-power weave art fills
    // v9 combat round 5: the Celestial (Story/BossMovesFight.cs; story thread's Big fight scripts)
    public const float CelPuppetReel = 2.2f;          // PROTOTYPE: the slack window (story script)
    public const float CelCaughtKnockback = 6f;       // PROTOTYPE: m thrown back when caught (story script)
    public const float CelThreadSlow = 0.75f;         // PROTOTYPE: a cut thread slows its next game by a quarter (story script)
    public const float CelGameRest = 4f;            // PROTOTYPE tier 1: the puppet calms this long between games (celestial.json calmsAfterSeconds)
    public const float CelSweepGap = 1.5f;          // PROTOTYPE tier 1 sweep: half width of the band's gap (+1 m after 4 catches)
    public const float CelLullRadius = 6f;          // PROTOTYPE tier 1 lull: the half-speed circle
    public const float CelGatherPull = 2.5f;        // PROTOTYPE tier 1 gather: pull speed toward it
    public const float CelStandOff = 9f;              // m from its middle the player stands when tiers 2 and 3 begin
    public const float CelUndoBelow = 0.2f;           // PROTOTYPE tiers 2-3: once a phase, a hit that would take the player below this share is undone
    public const float CelPullDownAt = 0.01f;         // PROTOTYPE tier 2: at this health share it pulls you both down (tier 3)
    public const float CelStepSeconds = 1.5f;         // PROTOTYPE tiers 2-3: a perfect dodge stops the attack this long (step through time)
    public const float CelStepCooldown = 3f;          // PROTOTYPE tiers 2-3: step-through cooldown
    public const float CelTearGap = 8f;               // PROTOTYPE sky tear: the three cracks are this far apart
    public const float CelTearWidth = 1.5f;           // PROTOTYPE sky tear: half width of a crack
    public const float CelEchoLag = 0.6f;             // PROTOTYPE mirror flight: the copy strikes where you were one beat ago
    public const float CelEchoRadius = 1.8f;          // PROTOTYPE mirror flight: strike radius
    public const float CelPerchRadius = 3f;           // PROTOTYPE horizon fold: a perch holds you within this
    public const float CelStormVirtueMult = 0.3f;     // PROTOTYPE sin storm: damage in the colour of the virtue you lean on (celestial.json)
    public const int CelPuppetThreads = 7;            // PROTOTYPE [GUESS]: one thread per game
    public const float CelPuppetParryPosture = 0.3f;  // PROTOTYPE [GUESS]: bar share a parried slap fills
    // v9 combat round 5: combat assists (Core/CombatAssists.cs; vault Combat_difficulty_and_accessibility_v1_OPTION.md)
    public const float AssistTimingStep = 0.05f;      // PROTOTYPE: s added to parry and dodge safe time per Timing window step
    public const float AssistLeadStep = 0.15f;        // PROTOTYPE [GUESS]: windup stretch per Tell lead step
    public const float AssistBufferShort = 0.10f;     // PROTOTYPE: input buffer Short (Normal is CombatInputBuffer)
    public const float AssistBufferLong = 0.25f;      // PROTOTYPE
    public const float AssistPerilSlow = 0.5f;        // PROTOTYPE: time scale when a perilous windup starts
    public const float AssistPerilSlowSeconds = 0.3f; // PROTOTYPE: real seconds of that slow
    public const float AssistDropOnStagger = 0.5f;    // PROTOTYPE [GUESS]: a stagger this long counts as a knockdown for toggles
    public const float TellRimOrdinary = 1.10f;       // PROTOTYPE: rim disc scale (thin; was 1.06, too faint over yellow floors in playtest r2)
    public const float TellRimOrdinaryAlpha = 0.95f;  // PROTOTYPE: the ordinary white rim (was 0.6)
    public const float TellEdgeScale = 1.12f;         // PROTOTYPE: the dark band outside the rim (playtest r3: was 1.06, still lost on the yellow pad)
    public const float TellEdgeAlpha = 0.9f;          // PROTOTYPE (playtest r3: was 0.75)
    public const float TellRimPerilous = 1.14f;       // PROTOTYPE: rim disc scale (thick)
    public const int AchDeflectsInFight = 10;         // achievement.deflect_ten: deflects in one fight without being hit (story text)
    // v9 combat round 6: wildlife tempers and the great beasts (AI/EnemyAIWild.cs, data/bosses/hunt_thunderhoof.json)
    public const float WildSkittishRange = 12f;       // PROTOTYPE: small game bolts when the player is this close
    public const float WildCornerRange = 3.5f;        // PROTOTYPE: a boar fights when the player comes this close
    public const float WildHuntRange = 25f;           // PROTOTYPE: wolves at night start a hunt inside this
    public const float WildPredatorDayGap = 8f;       // PROTOTYPE: by day wolves keep at least this far off
    public const float WildSpookSeconds = 4f;         // PROTOTYPE: how long a spooked animal runs
    public const float WildHerdAlarm = 18f;           // PROTOTYPE: herd members this close answer a hurt one
    public const float WildSettleRange = 20f;         // PROTOTYPE: a roused animal settles when the player is this far ...
    public const float WildSettleSeconds = 5f;        // PROTOTYPE: ... for this long
    public const float WildBreakOffAt = 0.25f;        // PROTOTYPE [GUESS]: health share at which most animals run
    public const float WildBreakOffSeconds = 8f;      // PROTOTYPE
    public const float WildCalmSeconds = 20f;         // PROTOTYPE [GUESS]: a calmed Thunderhoof herd or Windstrider stands this long
    public const int WindstriderKillStanding = 2;     // PROTOTYPE [GUESS]: Windborne (nomads) standing lost for killing one
    public const float ThunderhoofStompRadius = 3f;   // PROTOTYPE: the stomp's charged ground
    public const float ThunderhoofBoltRadius = 2.6f;  // PROTOTYPE: the storm call's strike
    // v9 combat round 6: the fights read the arena chemistry (Story/BossMovesArena.cs)
    public const float ArenaShockEvery = 1.5f;        // PROTOTYPE: s between a live runnel's or puddle's bites on the boss
    public const float ArenaRunnelPosture = 0.2f;     // PROTOTYPE [GUESS]: Cassius's bar share per runnel bite
    public const float ArenaPlatePosture = 0.3f;      // PROTOTYPE [GUESS]: Wade's bar share when the charge runs through his plate
    public const float ArenaPlateStun = 1.2f;         // PROTOTYPE: s Wade is stunned
    public const float ArenaSlidePosture = 0.25f;     // PROTOTYPE [GUESS]: bar share when Wade slides past on ice
    public const float ArenaPropDamage = 0.06f;       // PROTOTYPE [GUESS]: Celestial health share a thrown stopped prop takes
    public const float ArenaPropPosture = 0.3f;       // PROTOTYPE [GUESS]
    public const float ArenaFlockScatter = 6f;        // PROTOTYPE: s the Shepherd's flock runs from a lit bale

    // ---- v9 movement feel (Oriid 12/03: free look out of combat, follow look in combat; less stiff starts)
    public const float FacingFreeRate = 11f;          // PROTOTYPE: rad/s the model turns toward its movement out of combat
    public const float FacingSprintMult = 0.75f;      // PROTOTYPE: sprinting turns a little wider
    public const float FacingCombatRate = 14f;        // PROTOTYPE: rad/s the model follows the camera heading in combat
    public const float FacingSnapRate = 30f;          // PROTOTYPE: rad/s for swings, guards, aims and climbs (near instant)
    public const float FacingSmooth = 14f;            // PROTOTYPE: 1/s exponential finish of a turn (no hard stop)
    public const float FacingMoveMin = 0.6f;          // PROTOTYPE: m/s before the model turns to its movement
    public const float CombatCamSwing = 0.4f;         // PROTOTYPE: s the camera takes to swing in behind on entering combat
    public const float CombatCamSwingMinGap = 0.35f;  // PROTOTYPE: rad; a smaller gap is left to the follow turn
    public const float MoveStartEase = 0.4f;          // PROTOTYPE: ground accel share from a standstill, rising to full by MoveStartEaseSpeed
    public const float MoveStartEaseSpeed = 3f;       // PROTOTYPE: m/s
    // ---- Oriid 12/03: the Binder as a wasp (fast, erratic, venomous, worst in a swarm; clear tells)
    public const int BinderVenomMaxStacks = 3;        // PROTOTYPE
    public const float BinderVenomSeconds = 6f;       // PROTOTYPE: each sting refreshes it
    public const float BinderVenomPerSecond = 2.5f;   // PROTOTYPE: health per second per stack
    public const float BinderVenomFullSlow = 0.85f;   // PROTOTYPE: move speed at a full load
    public const float BinderJinkMin = 0.35f, BinderJinkMax = 0.75f;   // PROTOTYPE: s between darts sideways
    public const float BinderJinkSpeed = 6.5f;        // PROTOTYPE: m/s of a dart
    public const float BinderHover = 0.6f;            // PROTOTYPE: m the look floats off the ground
    public const float BinderSeizeTell = 0.45f;       // PROTOTYPE: s it hangs still with the perilous ring before it seizes
    // ---- Oriid 12/03: the Hulk as an armoured brute against the grown player (EnemyAIBrute.cs)
    public const float BruteFrontDot = 0.5f, BruteBackDot = 0.4f;   // PROTOTYPE: front = within 60 deg of its facing, back = beyond ~114 deg
    public const float BruteFrontMult = 0.3f;        // PROTOTYPE: damage share through the front plate
    public const float BruteBackMult = 1.75f;        // PROTOTYPE: the soft core at the back
    public const float BruteOpenMult = 1.5f;         // PROTOTYPE: winded or broken, from any side
    public const float BruteFrontPosture = 0.4f, BruteBackPosture = 1.5f, BruteWindedPosture = 2f;   // PROTOTYPE
    public const float BruteTurnRate = 1.6f;         // PROTOTYPE: rad/s, slow enough to circle behind it
    public const float BruteWalkSpeed = 3.2f;        // PROTOTYPE
    public const float BruteSmashRange = 2.8f;       // PROTOTYPE
    public const float BruteSmashWindup = 0.85f, BruteSmashRecover = 0.9f, BruteSmashCooldown = 1.2f;   // PROTOTYPE
    public const float BruteSmashDamage = 26f, BruteSmashKnock = 9f;   // PROTOTYPE
    public const float BruteChargeRamGap = 0.25f;     // PROTOTYPE s: how often the charge rams the structures in its line
    public const float BruteChargeRamForce = 90f;     // PROTOTYPE: the charge's ram force (ElementWorld.Ram)
    public const float BruteChargeMin = 5f, BruteChargeMax = 16f;     // PROTOTYPE: m it charges from
    public const float BruteChargeWindup = 0.8f, BruteChargeSeconds = 1.1f, BruteChargeSpeed = 11f;   // PROTOTYPE
    public const float BruteChargeCooldown = 5f;     // PROTOTYPE
    public const float BruteChargeOpen = 0.6f;       // PROTOTYPE: s before the first charge of a fight
    public const float BruteChargeAccel = 45f;       // PROTOTYPE: m/s^2 the charge launches with
    public const float BruteChargeDamage = 34f, BruteChargeKnock = 14f;   // PROTOTYPE
    public const float BruteWindedSeconds = 1.8f;    // PROTOTYPE: back exposed after a charge
    public const float BruteSwingArc = 110f;         // PROTOTYPE: deg half-arc of the glove swing (Oriid: wide brutish swings)
    // ---- Oriid 12/03-04: Wardens as proud leaders (EnemyAIElite.cs)
    public const float WardenEliteDamage = 16f;      // PROTOTYPE: its blow against the grown player
    public const float WardenRageAt = 0.5f;          // PROTOTYPE: health share that sets off the rage (once)
    public const float WardenRageSpeedMult = 1.3f, WardenRageWindupMult = 0.75f, WardenRageDamageMult = 1.35f;   // PROTOTYPE
    public const float WardenDuelSeconds = 12f;      // PROTOTYPE: the pack waits this long while it duels
    public const float WardenContemptGap = 10f;      // PROTOTYPE
    public const float WardenRushWindup = 0.8f, WardenRushSeconds = 0.9f, WardenRushSpeed = 10f, WardenRushAccel = 40f, WardenRushDamage = 24f;   // PROTOTYPE
    public const float BruteStampWindup = 0.45f, BruteStampRadius = 2.4f, BruteStampDamage = 18f;   // PROTOTYPE: the stamp after a missed swing
    public const float BinderBoundSeconds = 1.2f, BinderBoundSlow = 0.35f;   // PROTOTYPE: the sting binds (legs barely answer)
    // ---- Oriid 12/04: the Hulk's left hand (open hand, crushing claw, shield): EnemyAIBrute.cs
    public const float HulkHandRange = 2.8f, HulkHandCooldown = 3.5f;   // PROTOTYPE
    public const float HulkGrabWindup = 0.7f, HulkThrowDamage = 26f, HulkThrowKnock = 12f, HulkGrabMissPause = 1.4f;   // PROTOTYPE: open hand
    public const float HulkClawWindup = 0.9f, HulkSnapDamage = 30f, HulkClawJam = 1.8f;   // PROTOTYPE: claw (two clacks, then the snap)
    public const float HulkTurnaboutLinger = 1.2f, HulkTurnaboutTurnRate = 7f;   // PROTOTYPE (12/10): s a player may stay at a Hulk's back before it wheels round with its left hand; rad/s of that wheel
    public const float HulkBashWindup = 0.6f, HulkBashDamage = 14f, HulkBashKnock = 7f;    // PROTOTYPE: shield bash (scrape-back first)
    public const float HulkShieldFrontMult = 0.05f, HulkShieldFrontPosture = 0.1f;       // PROTOTYPE: the shield is a wall from the front
    public const float WardenLeaveSeconds = 4f;      // PROTOTYPE: s a Warden that spared the player takes to walk off with its pack
    public const float WardenSpareDown = 2.5f;       // PROTOTYPE: s the spared player stays down
    public const float WorldAutosaveMinutes = 8f;     // PROTOTYPE [GUESS]: v9 front end, the world's timed checkpoint (out of a fight)
    // combat 12/04: Keeper daises and the Listener's pull
    public const float KeeperDaisScale = 0.8f;        // PROTOTYPE [GUESS]: the art dais is 12.8 m across; 0.8 fits the 22-26 m Keeper halls
    public const float KeeperDaisGap = 1.5f;          // PROTOTYPE [GUESS] m between the Keeper and the dais's outer ring
    public const float ListenerPull = 0.2f;           // PROTOTYPE (boss file): m/s the warren room pulls a seated player off the stool
    public const float ListenerPullPerChapter = 0.05f; // PROTOTYPE (boss file): m/s more each chapter
    public const float ListenerSlideMax = 1.5f;       // PROTOTYPE [GUESS] m: slid this far off the stool and the talk ends early
    public const int ListenerChapterLines = 3;        // PROTOTYPE [GUESS]: lines per chapter until the story file marks chapters
    // combat 12/04: the captain duels (Warden_rivals_v1)
    public const float YsgarHookFirst = 4f;           // PROTOTYPE [GUESS] s before Ysgar's first crook hook
    public const float YsgarHookGap = 7f;             // PROTOTYPE [GUESS] s between hooks
    public const float YsgarHookWindup = 0.9f;        // PROTOTYPE: the crook's perilous sweep tell
    public const float YsgarHookMin = 2.5f;           // PROTOTYPE m: closer than this he just cuts
    public const float YsgarHookReach = 5f;           // PROTOTYPE m: the halberd's reach
    public const float YsgarHookPullTo = 1.4f;        // PROTOTYPE m: dragged to this far in front of him
    public const float YsgarHookDamage = 12f;         // PROTOTYPE
    public const float YsgarHookStagger = 0.7f;       // PROTOTYPE s
    public const int HessaWaves = 3;                  // PROTOTYPE [GUESS]: horn calls before she drops the horn
    public const float HessaAloneSpeed = 1.2f;        // PROTOTYPE: faster once she fights alone
    // combat 12/04: co-op combo hit feedback (ComboFeedback)
    public const float ComboStop = 0.09f;             // PROTOTYPE s of hit-stop when a co-op combo lands
    public const float ComboTrauma = 0.35f;           // PROTOTYPE camera trauma for seats within 20 m
    public const float ComboReach = 4f;               // PROTOTYPE m: foes inside flinch
    public const float ComboPosture = 30f;            // PROTOTYPE break bar from a combo, like a sync string's blow
    // playtest r5: the ward shell reads as a rim, not a pale mannequin (art thread ask)
    public const float WardShellAlpha = 0.12f;        // PROTOTYPE alpha through the middle of the shell
    public const float WardShellRim = 0.75f;          // PROTOTYPE alpha added at the shell's edge
    public const float WardShellGlow = 0.35f;         // PROTOTYPE edge brightening
    public const float BossBarkPixel = 0.0012f;       // PROTOTYPE playtest r5: a boss's bark bubble at a fixed screen size (about 30 px at 540p)
    // roster pass 12/04: tells are never shorter than these (before the Tell lead assist); hits are capped by the roster test
    public const float FoeTellMin = 0.34f;            // PROTOTYPE s: an ordinary tell (fightfeel 12/16: was 0.30, 17 ms over a 250 ms reaction plus the dodge start; now a 50 ms margin)
    public const float FoePerilTellMin = 0.50f;       // PROTOTYPE s: a perilous tell

    // ---- combat accessibility 12/04: power aim assist and simple controls ----
    public const float PowerAimConeFaint = 4.5f, PowerAimConeGentle = 7f, PowerAimConeStrong = 14f;   // PROTOTYPE: degrees off the view centre a cast may bend
    public const float SimpleLockGap = 0.4f;                                // PROTOTYPE: seconds between simple-controls lock tries
    // ---- companions down and up (combat 12/04) ----
    public const float CompanionReviveReach = 1.8f;      // PROTOTYPE: how close the player stands to help a companion up
    public const float CompanionReviveSeconds = 1.5f;    // PROTOTYPE: how long Use is held
    public const float CompanionReviveShare = 0.4f;      // PROTOTYPE: health they stand up with
    public const float CompanionReviveQuiet = 4f;        // PROTOTYPE: seconds with no foe in the fight before they rise alone
    public const float CompanionMendDelay = 3f;          // PROTOTYPE: seconds out of a fight before wounds close
    public const float CompanionMendPerSec = 0.08f;      // PROTOTYPE: share of health back per second after that

    // ---- traversal lane 12/10 (Jak / Sly style, marked spots only): ledge hang, rope walk, swing ----
    public const float HangDropAdult = 1.95f;      // PROTOTYPE m: hands above the feet while hanging (adult)
    public const float HangDropChild = 1.3f;       // PROTOTYPE m: the same for the child body
    public const float HangOut = 0.32f;            // PROTOTYPE m: the body hangs this far out from the ledge's face
    public const float LedgeCatchReach = 0.75f;    // PROTOTYPE m: hands this close (across) to a marked ledge catch it
    public const float LedgeCatchBelow = 0.45f;    // PROTOTYPE m: hands this far below the lip still catch
    public const float LedgeCatchAbove = 0.35f;    // PROTOTYPE m: ... and this far above it (falling past)
    public const float ShimmySpeed = 1.8f;         // PROTOTYPE m/s along a ledge
    public const float ClimbUpSeconds = 0.38f;     // PROTOTYPE s: hang to standing on top
    public const float ClimbUpIn = 0.55f;          // PROTOTYPE m: where the feet land past the lip
    public const float LedgeKickOff = 4.5f;        // PROTOTYPE m/s: jump away from a ledge (back + jump)
    public const float RopeCatchReach = 0.45f;     // PROTOTYPE m: feet this close (across) to a rope or rail land on it
    public const float RopeCatchAbove = 0.7f;      // PROTOTYPE m: feet this far above it still land
    public const float RopeWalkSpeed = 3.0f;       // PROTOTYPE m/s along a rope or rail
    public const float RopeSwayAmp = 0.06f;        // PROTOTYPE m: the body's sway on a rope (look only)
    public const float SwingCatchReach = 0.9f;     // PROTOTYPE m: hands this close to a swing rope catch it
    public const float SwingPump = 7.5f;           // PROTOTYPE m/s^2: stick push along the swing
    public const float SwingDamp = 0.12f;          // PROTOTYPE per s: air drag on a swing
    public const float SwingMaxSpeed = 12f;        // PROTOTYPE m/s: speed cap on a swing
    public const float SwingLetGoBoost = 1.12f;    // PROTOTYPE x: speed kept (plus) on a jump off a swing
    public const float SwingLetGoUp = 3.5f;        // PROTOTYPE m/s: added up on a jump off a swing
    public const float TraverseRegrab = 0.35f;     // PROTOTYPE s: after letting go, the same spot can't be caught again

    // ---- combat overhaul (Oriid playtest 12/10): martial styles, body parts, lock-on run [DRAFT - Claude]
    public const float StyleArtHold = 0.35f;        // PROTOTYPE s: hold Strike this long, then release = the second style's art
    public const float StyleFistReach = 0.8f;       // PROTOTYPE x: a strike's reach against the swing profile's (fists are short)
    public const float StyleStrikeTime = 0.5f;      // PROTOTYPE s: a strike's whole length at time x1
    public const int FlurryHits = 5;                // PROTOTYPE: Lantern flurry contacts
    public const float LanternHeadJabMult = 1.25f;  // PROTOTYPE x: Lantern Hand jabs to the head
    public const float StonePostureMult = 1.3f;     // PROTOTYPE x: Stone Root posture on every blow
    public const float RiverWindow = 1.2f;          // PROTOTYPE s: River Step's opening after a dodge or parry
    public const float RiverDamageMult = 1.3f;      // PROTOTYPE x: damage inside that opening
    public const float PartDazeTime = 1.1f;         // PROTOTYPE s: fodder dazed by a blunt or heavy blow to the head
    public const float PartHeadRock = 0.25f;        // PROTOTYPE s: a duelling foe rocked by a head blow
    public const float PartThrowStun = 1.4f;        // PROTOTYPE s: fodder down after Root throw
    public const float PartTripStun = 0.9f;         // PROTOTYPE s: fodder tripped by a heavy blow to the legs
    public const float PartHobbleTime = 3.5f;       // PROTOTYPE s: legs cut or struck
    public const float PartHobbleSpeed = 0.6f;      // PROTOTYPE x: speed while hobbled
    public const float PartArmWeakTime = 4f;        // PROTOTYPE s: weapon arm struck
    public const float PartArmWeakDamage = 0.6f;    // PROTOTYPE x: its blows while weakened
    public const float AttackMagnetRange = 2.8f;    // PROTOTYPE m: a swing turns the fighter to a foe this close...
    public const float AttackMagnetAngle = 55f;     // PROTOTYPE deg: ...within this angle of the view (camera stays)
    public const float LockRunStick = 0.55f;        // PROTOTYPE: stick past this while locked = run in the stick's direction (attention stays on the target)
    public const float LockHeadTurn = 1.1f;         // PROTOTYPE rad: the head and chest turn toward the target while running locked
    public const float WallRunLean = 0.48f;         // PROTOTYPE rad (~27 deg): the body leans off the wall on a wall run
    public const float LockNonFoePenalty = 3f;      // PROTOTYPE rad: lock ranking penalty for anything not a foe
    public const float WoundLungeWeight = 0.2f;     // PROTOTYPE x: a hobbled foe's lunges and gap-closers
    public const float WoundPerilWeight = 0.4f;     // PROTOTYPE x: a weak-armed foe's perilous blows
    public const float WoundArmSpacing = 1.35f;     // PROTOTYPE x: a weak-armed foe's wait between attacks
    // 12/11 Ramiris tech weapons (Oriid card "Ramiris tech weapons": crystal-tech ranged, not firearms) [DRAFT - Claude]
    public const int TechSlingCell = 12;            // PROTOTYPE shards in the Shard Sling's cell
    public const float TechSlingDamage = 9f;        // PROTOTYPE per shard
    public const float TechSlingRange = 30f;        // PROTOTYPE m
    public const float TechSlingInterval = 0.28f;   // PROTOTYPE s between throws while held
    public const int TechBowCell = 6;               // PROTOTYPE bolts
    public const float TechBowDamage = 34f;         // PROTOTYPE at a full draw
    public const float TechBowMinDraw = 0.3f;       // PROTOTYPE share of the damage at no draw
    public const float TechBowDrawTime = 0.9f;      // PROTOTYPE s to a full draw
    public const float TechBowRange = 45f;          // PROTOTYPE m
    public const float TechBowInterval = 0.5f;      // PROTOTYPE s after a bolt before the next draw
    public const int TechBellCell = 4;              // PROTOTYPE strikes
    public const float TechBellDamage = 6f;         // PROTOTYPE per shard
    public const int TechBellShards = 7;            // PROTOTYPE shards per strike
    public const float TechBellCone = 28f;          // PROTOTYPE degrees, full cone
    public const float TechBellRange = 9f;          // PROTOTYPE m
    public const float TechBellInterval = 0.9f;     // PROTOTYPE s between strikes
    public const float TechBellPush = 4f;           // PROTOTYPE m/s fodder knockback
    public const float TechRechargeDelay = 1.5f;    // PROTOTYPE s after the last shot before the cell hums back
    public const float TechRechargeTime = 2.5f;     // PROTOTYPE s from empty to full
    public const float TechShotNoise = 9f;          // PROTOTYPE m: foes that hear a shot
    // 12/11 combat feel pass 2: foe damage types and styles (AI/EnemyAIStyles.cs) [DRAFT - Claude]
    public const float FoePierceBlockMult = 1.6f;       // PROTOTYPE x: a blocked point gets more through the guard
    public const float FoeSlashBlockMult = 0.7f;        // PROTOTYPE x: a blocked edge glances off
    public const float GuardPressureBreak = 3f;         // PROTOTYPE blocked blunt blows that batter the guard open
    public const float GuardPressureDrain = 2.5f;       // PROTOTYPE s for one point of guard pressure to drain
    public const float FoeStoneGuardPressure = 1.5f;    // PROTOTYPE pressure per blocked blow from a Stone Root fighter
    public const float FoeLanternChainWeight = 2.5f;    // PROTOTYPE x: Lantern Hand fighters favour strings
    public const float FoeLanternPerilWeight = 0.5f;    // PROTOTYPE x: and gamble less
    public const float FoeStoneBluntWeight = 2.5f;      // PROTOTYPE x: Stone Root fighters favour blunt moves
    public const float FoeRiverPunishWeight = 3f;       // PROTOTYPE x: River Step fighters punish a recovering swing with their fastest move
    // 12/11 combat feel pass 2: locomotion feel (Characters/HumanRigFeel.cs) [DRAFT - Claude]
    public const float LocoAccelSmooth = 8f;            // PROTOTYPE 1/s smoothing of the speed change
    public const float LocoAccelRef = 14f;              // PROTOTYPE m/s^2 that reads as a full start or stop
    public const float LocoStartLean = 0.16f;           // PROTOTYPE rad the body tips into a start
    public const float LocoStopLean = 0.2f;             // PROTOTYPE rad it sits back into a hard stop
    public const float LocoBank = 0.03f;                // PROTOTYPE rad per (rad/s x m/s) of turn bank
    public const float LocoBankMax = 0.3f;              // PROTOTYPE rad
    public const float LocoSprintTwist = 0.12f;         // PROTOTYPE rad shoulders against hips at full sprint
    public const float LocoBounce = 0.03f;              // PROTOTYPE m root bounce at run
    public const float LocoStrafeMinSpeed = 0.35f;      // PROTOTYPE m/s before the legs turn under lock
    public const float LocoStrafeHipYaw = 1.05f;        // PROTOTYPE rad most the legs turn from the facing under lock
    public const float LocoStrafeBlend = 10f;           // PROTOTYPE 1/s how fast the legs turn
    // body feel 12/16 (the jank meter): step rate, flight and leg tracking for the standing gaits
    public const float GaitCadenceBase = 1.9f;          // PROTOTYPE steps per second at a crawl
    public const float GaitCadencePerSpeed = 0.27f;     // PROTOTYPE extra steps per second for each m/s (about 2.7 at a jog, 4.1 at the run, 4.8 at a sprint)
    public const float GaitDutyMin = 0.16f;             // PROTOTYPE least share of a leg's cycle on the ground (a sprinter's)
    public const float GaitReachScale = 1f;             // PROTOTYPE [GUESS] planted-foot reach against the plain leg sum (tuned on the meter)
    public const float GaitFlightRise = 0.09f;          // PROTOTYPE m the body rises in a full flight (scaled by how much flight there is)
    public const float GaitLegBlend = 80f;              // PROTOTYPE 1/s leg ease in a steady gait (HumanPoseBlend elsewhere)
    public const float GaitSteadyTime = 0.25f;          // PROTOTYPE s to count a gait as steady
    public const float GaitLiftWalk = 0.07f;            // PROTOTYPE m the swinging foot lifts at a slow walk
    public const float GaitLiftSprint = 0.4f;           // PROTOTYPE m it lifts at a full sprint (the heel comes up under the body)
    public const float GaitTrailSprint = 0.2f;          // PROTOTYPE m the foot trails behind after toe-off at a full sprint
    public const float GaitStanceArc = 0.5f;            // PROTOTYPE rad of thigh arc the planted foot holds the ground over (a sprint's reach beyond it is in the air)
    public const float GaitLegStraight = 0.985f;        // PROTOTYPE how straight the leg is at touch-down and toe-off (1 = locked)
    public const float GaitStanceDip = 0.015f;         // PROTOTYPE m the hips sink through the middle of a step
    public const float GaitStanceShift = 0.3f;          // PROTOTYPE how far the planted stretch sits behind the hip (0 = centred under it)
    public const float GaitHeelLift = 0.11f;            // PROTOTYPE m the heel peels up before toe-off on a full stride
    public const float GaitLandRunLegs = 0.85f;         // PROTOTYPE share of the landing squat the legs skip at a full run
    public const float GaitShuffleMax = 0.9f;           // PROTOTYPE m/s the guarded shuffle carries; faster, the legs step
    public const float WallRunFootReach = 0.22f;        // PROTOTYPE rad thighs swing out toward the wall

    // ---- 12/13 saves lane (Oriid's 12/13 notes and cards: save anywhere, Remember and Clean load, boss retreat)
    public const float VesselOver = 0.25f;              // PROTOTYPE share: Remember carries power up to 25% over normal for that point (Oriid card 12/13)
    public const int VesselMinOver = 2;                 // PROTOTYPE levels: the vessel always holds at least this many over normal
    public const float EchoRate = 1f;                   // PROTOTYPE: Echo XP paid on top of each gain, as a share of the gain (1 = double XP until caught up)
    public const int RetreatAfterDefeats = 2;           // PROTOTYPE: boss defeats before the restart offers Retreat
    public const float RetreatStatueShare = 0.10f;      // PROTOTYPE: share of the XP toward the next level left in the statue on a Retreat
    public const float RetreatBackRadius = 9f;          // PROTOTYPE m: walking this close to the boss's spot starts the fight again
    public const float SafeSnapshotEvery = 4f;          // PROTOTYPE s: how often the world keeps an out-of-fight snapshot for a save made mid-fight
    public const float ZoneSaveDelay = 1.5f;            // PROTOTYPE s: a new zone's autosave waits this long after the player arrives
    public const float SaveBotTimeLimit = 600f;          // PROTOTYPE s: the save bot gives up after this
    public const float SaveBotSettle = 4f;              // PROTOTYPE s: the save bot lets a fresh scene settle first
    public const int SleepMinMinutes = 60;              // PROTOTYPE min: sleeping less than this from morning sleeps to the next one
    public const float WaitHealPerHour = 0.25f;         // PROTOTYPE share of max health back per hour waited (sleep heals fully)
    public const float CityStandingDrift = 2f;          // PROTOTYPE points a dawn: City standing drifts back toward Neutral

    // ---- 12/29 body variety (Characters/PlayerBuild.cs, CrowdLooks): what a body's weight costs and buys
    public const float BuildLevelsToFull = 10f;         // PROTOTYPE: skill levels to one side for a full light or heavy body
    public const float BuildMusclePerPhysical = 0.006f; // PROTOTYPE: weight a Physical point adds
    public const float BuildStepPerDay = 0.25f;         // PROTOTYPE: how far the body follows its training each day (1 = sturdy to heavy)
    public const float BuildSpeedSpan = 0.06f;          // PROTOTYPE: move speed +/- share at a full light / heavy body
    public const float BuildDodgeSpan = 0.12f;          // PROTOTYPE: dodge length +/- share
    public const float BuildHeavySoak = 0.10f;          // PROTOTYPE: share of a blow a full heavy body shrugs off
    public const float BuildLightFrail = 0.08f;         // PROTOTYPE: extra share a full light body takes
    public const float BuildHeavyBlow = 0.08f;          // PROTOTYPE: extra melee damage at a full heavy body
    public const float BuildAthleticsPerMagical = 0.0125f;   // PROTOTYPE: share of the weight's cost each Magical point takes away
    public const float BuildAthleticsSuit = 0.3f;       // PROTOTYPE: the same from wearing the Flame suit
    // ---- 12/29 PERKS: the fruit tree's rules (Systems/Builds.cs, tools/gen_fruit_tree.py). Texts on the tree name these numbers: change both.
    public const float PerkThreadPerKill = 0.12f;       // PROTOTYPE share: Red Thread, weapon damage per kill, no limit
    public const float PerkThreadSeconds = 20f;         // PROTOTYPE s: Red Thread, how long it lasts without a kill
    public const float PerkGlassEdge = 1.6f;            // PROTOTYPE x: Glass Edge, one-handed weapon damage
    public const float PerkOvercommitTaken = 0.5f;      // PROTOTYPE x: Overcommit, damage taken in a heavy's wind-up
    public const float PerkAftershockRadius = 5f;       // PROTOTYPE m
    public const float PerkAftershockShare = 0.5f;      // PROTOTYPE share of the blow
    public const float PerkFullCharge = 0.95f;          // PROTOTYPE share: a heavy counts as fully charged from here
    public const int PerkEchoEvery = 3;                 // PROTOTYPE hits: Echo Blade
    public const float PerkTempoHeal = 3f;              // PROTOTYPE health a blow: Blood Tempo
    public const float PerkTempoTaken = 1.25f;          // PROTOTYPE x: Blood Tempo, damage taken with two weapons
    public const float PerkReturnedBlow = 3f;           // PROTOTYPE x the parried blow's damage
    public const float PerkMirrorGain = 20f;            // PROTOTYPE Ramiri (of 100) a parry gives
    public const float PerkMirrorBlock = 8f;            // PROTOTYPE Ramiri (of 100) a block drains
    public const float PerkStandFastHit = 5f;           // PROTOTYPE x: the hit after Stand Fast
    public const float PerkFightGap = 4f;               // PROTOTYPE s out of a fight before a new one counts
    public const float PerkKindlingRadius = 4f;         // PROTOTYPE m
    public const float PerkKindlingDamage = 35f;        // PROTOTYPE
    public const float PerkKindlingBeat = 0.14f;        // PROTOTYPE s between chained bursts, so the chain reads
    public const float PerkBurnSeconds = 4f;            // PROTOTYPE s: White Heat and Kindling set alight for this long
    public const float PerkFeverHealth = 0.35f;         // PROTOTYPE health per point of Ramiri a Pyre cast would cost
    public const float PerkOpposedCost = 2f;            // PROTOTYPE x: White Heat and Glass Winter, the opposed powers' price
    public const float PerkColdTrailRadius = 1.8f;      // PROTOTYPE m
    public const float PerkColdTrailSeconds = 3f;       // PROTOTYPE s
    public const float PerkStillSeconds = 1f;           // PROTOTYPE s: Still Heart
    public const float PerkStillNotice = 0.5f;          // PROTOTYPE x sight speed while still
    public const float PerkStillCast = 2f;              // PROTOTYPE x
    public const float PerkCastWindow = 1.2f;           // PROTOTYPE s a one-cast bonus stays on the powers, so a thrown bolt lands with it
    public const float PerkGlassWinter = 2f;            // PROTOTYPE x weapon damage on chilled and frozen foes
    public const float PerkLiveWireReach = 2.2f;        // PROTOTYPE m from a dodging body
    public const float PerkConductorRadius = 12f;       // PROTOTYPE m
    public const float PerkConductorPerStack = 0.5f;    // PROTOTYPE share of the blow per charge stack set off
    public const float PerkWhiteOutRadius = 4f;         // PROTOTYPE m
    public const float PerkWhiteOutSeconds = 2f;        // PROTOTYPE s unseen
    public const float PerkLampMax = 1.5f;              // PROTOTYPE share added to powers at 0 health: Martyr's Lamp (x2.5)
    public const float PerkLampHeal = 0.5f;             // PROTOTYPE x healing
    public const float PerkGatherRadius = 7f;           // PROTOTYPE m
    public const float PerkGatherSpeed = 9f;            // PROTOTYPE m/s a gathered foe is thrown at you
    public const float PerkGatherReel = 0.6f;           // PROTOTYPE s a gathered foe is off its feet
    public const float PerkSharedWeight = 0.5f;         // PROTOTYPE share passed along
    public const float PerkThirdNote = 2f;              // PROTOTYPE x
    public const float PerkLoudRadius = 25f;            // PROTOTYPE m a cast is heard
    public const float PerkLoudSeconds = 1f;            // PROTOTYPE s
    public const float PerkWaveRadius = 10f;            // PROTOTYPE m
    public const float PerkOverflow = 0.5f;             // PROTOTYPE Ramiri per health of spare healing
    public const float PerkSoakedCost = 0.5f;           // PROTOTYPE x: Rain Child soaked
    public const float PerkDryCost = 1.25f;             // PROTOTYPE x: Rain Child dry
    public const float PerkSoakSeconds = 8f;            // PROTOTYPE s an Aqua cast soaks you
    public const float PerkOneWaterRadius = 8f;         // PROTOTYPE m between soaked foes
    public const float PerkFirstBlood = 4f;             // PROTOTYPE x
    public const float PerkUnawareBelow = 0.5f;         // PROTOTYPE awareness: a foe below this, not seeing you, hasn't noticed you
    public const float PerkVanishSeconds = 4f;          // PROTOTYPE s
    public const float PerkDreadRadius = 8f;            // PROTOTYPE m
    public const float PerkDreadSeconds = 5f;           // PROTOTYPE s a frightened Cultist runs
    public const float PerkFoeStudy = 0.01f;            // PROTOTYPE share per kill of a kind
    public const int PerkFoeStudyMax = 50;              // PROTOTYPE kills
    public const float PerkPolymath = 0.05f;            // PROTOTYPE share per line with a fruit
    // ---- 12/29 rebuilding districts (Oriid's cards 12/29: a corrupted block is cleared, its people come home)
    public const float BlockWakeRange = 120f;           // PROTOTYPE m: the block's people, lights and guards only run while the player is this near
    public const float BlockGuardRange = 17f;           // PROTOTYPE m: a dead plot's guards rise when the player comes this near
    public const float BlockGuardClear = 5f;            // PROTOTYPE m: and never on top of a player who is already at the root
    public const int BlockGuardsUp = 3;                 // PROTOTYPE: guards awake on one block at a time; the next plot's wait for these to fall (a root that is hit still calls its own)
    public const float BlockGuardLeave = 70f;           // PROTOTYPE m: guards sink back into the ground when the player is this far off
    public const float BlockBlightReach = 70f;          // PROTOTYPE m: the King's Restoration mends nothing this near a living root
    public const float DistrictCrowdPerStage = 0.2f;    // PROTOTYPE: more passers-by for each stage a district has come back
    public const float DistrictDressStep = 19f;         // PROTOTYPE m: between the lamps (washing, stalls) on a district's high street
    public const int DistrictFame = 3;                  // PROTOTYPE town fame when every home of a district is lived in
    public const float BlockRootsDown = 5f, BlockRootsUp = 20f;   // PROTOTYPE hour: on a "night" block the roots lie under the paving between these
    public const float BlockRootSink = 3.4f;            // PROTOTYPE m: how far under
    public const float BlockCreepSeconds = 50f;        // PROTOTYPE s: on a "creep" block, how long clean ground beside a living root holds while the player is near
    public const float BlockVigilSeconds = 20f;         // PROTOTYPE s: on a "vigil" block, how long a cut root has to be stood over
    public const float BlockVigilReach = 9f;            // PROTOTYPE m: how near counts as standing over it
    public const float BlockVigilGrace = 3f;            // PROTOTYPE s: a dodge or a knock out of that reach is forgiven this long
    public const float BlockTwinSeconds = 40f;          // PROTOTYPE s: on a "twin" block, how long a broken root waits before its living twin knits it shut
    public const int BlockWordPer = 3;                  // PROTOTYPE: each night word of a street brings one neighbour to its lantern, and one more for every this many clear plots and lit homes
    public const float BlockWordLeave = 40f;            // PROTOTYPE m: nobody sets off home from under the player's eyes
    public const float BlockUseReach = 2.6f;            // PROTOTYPE m: how near a stake, a door or a neighbour Use works
    public const float BlockWalkSpeed = 1.25f;          // PROTOTYPE m/s: a neighbour's walk
    public const float BlockPauseMin = 5f, BlockPauseMax = 14f;   // PROTOTYPE s: how long a neighbour stays at each stop
    public const float BlockUpHour = 6.5f, BlockBedHour = 20.5f;  // PROTOTYPE hour: neighbours are out between these
    // 12/31 homes on the rebuilt blocks can be entered
    public const float HomeDoorReach = 3f, HomeDoorPerson = 1.7f, HomeDoorSeconds = 0.55f;  // PROTOTYPE m, m, s: how near opens a door, and how long it swings
    public const float HomeEveningHour = 18.75f, HomeMorningHour = 7.5f, HomeDayChance = 0.4f;  // PROTOTYPE hour, hour, chance: when people are in their own room
    public const float HomeTableReach = 2.1f;           // PROTOTYPE m
    // 12/31 the people of the lanes (Levels/SideStreetsLife.cs, SideStreetsMoments.cs)
    public const float LaneFolkSee = 46f, LaneFolkWalk = 1.35f;  // PROTOTYPE m, m/s: how near a yard's people have bodies, and their walk
    public const int LaneFolkCap = 6;                   // PROTOTYPE bodies at once
    public const int LaneFoodMarks = 4;                 // PROTOTYPE marks for a meal on a square
    public const float LaneFoodHeal = 0.4f, LaneEggHeal = 0.15f;  // PROTOTYPE share of full health
    public const float LaneMomentFirst = 45f, LaneMomentGapMin = 150f, LaneMomentGapMax = 270f, LaneMomentAhead = 17f;  // PROTOTYPE s, s, s, m
    public const float LaneMomentSeconds = 100f, LaneMomentLose = 48f;  // PROTOTYPE s, m: when a moment is given up
    public const float LaneLeaveReach = 3.4f;   // m from a yard's gate or a square's middle at which a lost thing can be left there // PROTOTYPE
    public const float LaneHenRun = 9.5f, LaneHenReach = 1.9f;    // PROTOTYPE m/s, m
    public const float LaneLampReach = 2.4f, LaneLampSeconds = 5f;  // PROTOTYPE m, s
    public const float LaneWalkSpeed = 2.1f, LaneWalkApart = 9f;  // PROTOTYPE m/s, m
    public const float LaneProwlerSee = 9f, LaneProwlerLow = 3f, LaneProwlerRun = 7.2f, LaneProwlerReach = 2.2f;  // PROTOTYPE m, m, m/s, m
    public const float LaneLampStep = 24f, LaneLampHit = 2.2f;  // PROTOTYPE m between lane lamps, m from a cast to the flame
    public const int LaneLampLights = 6;                // PROTOTYPE how many lane lamps are real lights at once
    public const float LaneVoiceReach = 15f, LaneVoiceGap = 6f, LaneKnockReach = 1.7f, LaneKnockHeard = 22f;  // PROTOTYPE m a home is heard through its door, s between, m to knock, m a knock carries
    public const float LaneJarDrop = 9f, LaneCatRun = 9f, LaneCatShy = 5.5f;  // PROTOTYPE m/s landing that breaks a jar, m/s, m
    public const int LaneCatBolts = 3;                  // PROTOTYPE times she runs before she has had enough
    public const float LaneGuardWait = 7f, LaneGuardFrom = 32f, LaneGuardSees = 14f;  // PROTOTYPE s, m, m
    public const float SeatHigh = 0.48f;                 // m: a bench on a square, a stool at a table
    public const float SitFrom = 16.5f, SitTo = 18.4f, VisitFrom = 19f, VisitTo = 21f, SitReach = 2.6f;   // PROTOTYPE hours people share a bench on a small square and a friend's table, and how near the player joins in (m)
    public const float LaneTripMorning = 8.9f, LaneTripNoon = 12.2f, LaneTripTrade = 15f, LaneTripStay = 0.5f, LaneTripFar = 110f, BlockTripLead = 0.2f, ReturnFrom = 8.5f, ReturnTo = 18f;   // PROTOTYPE hours a lane neighbour gets to their square, how long they stay, and from how many metres off they go once a day
    public const float TaleHear = 7f, TaleLose = 12f, TaleLineBase = 1.7f, TaleLineLetter = 0.045f, LaneGreetGap = 25f, TaleStay = 2.2f, TaleCarry = 34f;  // PROTOTYPE m a story on the square is heard and lost at, s a line stays plus s a letter, s between two who call out
    public const int ViewDeeds = 2, ViewRound = 2, ViewGlad = 4, LaneTreatDays = 3, LaneTreatGlad = 3;  // PROTOTYPE the district's opinion that wins over whoever looks at the player, points to come round and to be glad (SideStreetsTales.cs), days between two paid dinners, how many must be glad
    public const int FamilySettles = 3;                 // PROTOTYPE days until a family that came back has its room in order
    public const int SitMinutes = 20, FriendGrowth = 1;   // PROTOTYPE minutes a talk on the bench takes, and what a friend adds to somebody's work each dawn
    public const int HomeMealMinutes = 30;              // PROTOTYPE minutes a shared meal takes
    public const int BlockFameHome = 1, BlockFameFull = 3;        // PROTOTYPE town fame for a person home, and for a full block
    // ---- 12/30 rebuilt districts at work (Systems/DistrictPosts.cs). A post opened alone is thriving after 11 dawns, with help after 5
    public const int PostCost = 100, PostCostHelped = 60;   // PROTOTYPE marks to open a post / once another district runs whole
    public const int PostTake = 10;                     // PROTOTYPE marks a day a stall takes, for each of its three sizes
    public const int PostGrowth = 2, PostSupplyHelp = 2, PostGrown2 = 8, PostGrown3 = 22;   // PROTOTYPE growth a dawn, the most supply rounds add, and what the second and third size need
    public const int PostSupplyCap = 5;                 // sizes of supply rounds that still add something
    public const float PostSupplyGain = 0.1f, PostSupplyPrice = 0.01f;   // PROTOTYPE per size: + takings, - shop prices in the district
    public const float PostUnguarded = 0.7f, PostBeatSafe = 0.1f;   // PROTOTYPE share of the takings that is safe with nobody on a beat, and + per size of a beat
    public const int PostBeatDaysCap = 4;               // PROTOTYPE most days more that a beaten pack stays away
    public const int PostStewardAt = 2, PostWeek = 7;   // posts before somebody can run them; days between payments

    // ---- 12/30 what each district remembers (Systems/Deeds.cs; the deeds' own points are in tools/gen_deeds.py)
    public const int DeedCap = 20, DeedNervesCap = 8;   // PROTOTYPE points either way a district can think, and how nervous it can get
    public const int DeedWarm = 4, DeedTrusted = 8;     // PROTOTYPE points: warm / trusted, and the same below zero for wary / shut
    public const int DeedOnEdge = 3;                    // PROTOTYPE points of nerves at which a district is on edge
    public const int DeedHome = 1, DeedBlockFull = 3, DeedWork = 2;   // PROTOTYPE points that stand: a person housed, a full block, a work's stage
    public const int DeedPinDays = 6, DeedNewsDays = 6, DeedMemoryDays = 20;   // PROTOTYPE days: an unsolved deed can still be pinned / is fresh talk / is remembered at all
    public const int DeedLogKept = 40, DeedTellings = 3;   // PROTOTYPE deeds kept; how often one is brought up
    public const int DeedCityLean = 12;                 // PROTOTYPE points of City standing the districts can add or take
    public const int DeedReturnHomes = 2, DeedReturnOpinion = 4, DeedReturnDays = 2;   // PROTOTYPE homes and opinion before people walk home by themselves, one every so many days
    public const int DeedLookAwayHeat = 10;             // PROTOTYPE heat: the worst crime a street that trusts the player lets go
    public const float DeedPriceTrusted = 0.93f, DeedPriceWarm = 0.97f, DeedPriceWary = 1.05f, DeedPriceShut = 1.12f;   // PROTOTYPE x a district's shop prices, on top of City standing's
    public const float DeedEdgeWitness = 1.3f, DeedShutReport = 0.5f;   // PROTOTYPE x how far people on edge notice a crime; x how long a hostile street takes to fetch a guard

    // ---- 12/30 the city at night (Systems/NightRules.cs, Levels/NightWatch.cs, Story/LawWitness.cs, Levels/CityRail.cs)
    public const int NightHabitDays = 3;                // PROTOTYPE nights the watch keeps up what it learnt
    public const int NightFine = 15;                    // PROTOTYPE marks for being stopped again in one night
    public const float NightFaceReach = 8f;             // PROTOTYPE m: past this a witness at night is less sure of a face
    public const float NightNoticeSeconds = 0.6f, NightNoticeLow = 1f;   // PROTOTYPE s in plain sight before a guard speaks up, upright and in a crouch (faster close by). 12/30 night bot: at 1.2 s they called a running player from 9 m
    public const float NightGrace = 1.3f;               // PROTOTYPE s between "Stand where you are" and the hand on the shoulder, whatever happens: time to answer it
    public const float NightStopReach = 2.4f;           // PROTOTYPE m: a guard this near has stopped you
    public const float NightLoseSeconds = 4f;           // PROTOTYPE s out of sight before they give up on you
    public const float NightLetBe = 60f;                // PROTOTYPE s they leave you alone after a stop
    public const float NightLampOut = 22f;              // PROTOTYPE s a doused lantern stays out
    public const float NightLampShare = 4f, NightLampStrike = 9f, NightLampApart = 6f, NightListen = 1.6f;   // PROTOTYPE a watch that has learnt the lantern trick: s to light one from the other, s to strike a new light with both out, m between the two lanterns, x how far they hear while they wait in the dark
    public const float NightDarkSight = 5f;             // PROTOTYPE m: how far they see by themselves with every lantern out, unless you stand in some other light
    public const float NightLampSight = 14f;            // PROTOTYPE m: with a lantern lit they make out somebody crouched in the open this far off (12/30 night bot: 8 m let anyone creep by)
    public const float NightLampReach = 7f;             // PROTOTYPE m: the lantern's light (its pool counts to 0.7 of it)
    public const float NightLampHit = 2.6f;             // PROTOTYPE m: a cast ending this near a lantern reaches it
    public const float NightRoof = 3f;                  // PROTOTYPE m above their heads before they fail to look up
    public const float NightWalkPace = 1.5f;            // PROTOTYPE x their round's pace, walking up to somebody
    public const float NightBellStep = 80f, NightBellReach = 2.2f, NightBellHeard = 110f;   // PROTOTYPE m between bells, to use one, and how far one carries
    public const float NightWake = 90f, NightPopIn = 34f, NightForget = 135f;   // PROTOTYPE m: a patrol gets bodies this near and never nearer than, loses them past
    public const float NightNoiseCone = 35f;            // PROTOTYPE deg either side: while they look into a noise their eyes are on it
    public const float NightNoiseLook = 7f;             // PROTOTYPE s they poke about where a noise was (12/30 night bot: 4 s was too short to creep past)
    public const int NightStones = 3;                   // PROTOTYPE loose cobbles near each street bell
    public const float NightNoiseGap = 12f;             // PROTOTYPE s before another noise draws them
    public const float WitnessRun = 4.4f;               // PROTOTYPE m/s: somebody running for the watch
    public const float WitnessCatch = 2.4f;             // PROTOTYPE m: near enough to speak to them
    public const float WitnessCorner = 2.5f;            // PROTOTYPE s in their way before they give it up
    public const float WitnessHelpReach = 120f;         // PROTOTYPE m: how far they will run for a guard or a bell
    public const float RailFarePer = 50f;               // PROTOTYPE m of line for each fare of prices.json (railFare)
    public const float RailLastCar = 23f, RailFirstCar = 5f;   // PROTOTYPE hours: no car runs between them
    public const float RailCarPace = 9f, RailCarWait = 14f, RailCarHeight = 6.5f, RailCarRise = 18f;   // PROTOTYPE m/s, s at a stop, m over the street, m to climb there
    public const int RailMinutes = 10;                  // PROTOTYPE minutes a ride takes
    public const float TakenInHealth = 0.5f; public const int TakenInMinutes = 60;   // PROTOTYPE what being taken in costs (CityWorks "death_cost" lightens both)
}
