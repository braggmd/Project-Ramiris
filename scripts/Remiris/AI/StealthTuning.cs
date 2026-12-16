using Remiris.Tuning;
using System.Collections.Generic;

namespace Remiris.AI;

/// <summary>v5.2 PROTOTYPE numbers for the Prologue stealth loop and the first enemy AI. One table per concern;
/// every value here is a graybox guess (no ruling yet).</summary>
public static class StealthTuning
{
    // child (Prologue: no Remiris)
    public const float ChildSpeedMult = 0.7f;        // x run / sprint / walk speed
    public const float ChildJumpMult = 0.75f;        // x jump speed -> ~1.3 m apex (adult 2.29 m)
    public const float ChildVisualScale = 0.66f;     // v5.5: matches the 1.2 m capsule (was 0.78 on the adult capsule)
    // ---- v5.5 child body and moves (plan section 4 item 1 defaults; Oriid has not ruled yet)
    public const float ChildCapsuleHeight = 1.2f, ChildCapsuleRadius = 0.3f;   // child-size collision (adult 1.83 x 0.41)
    public const float ChildCrouchHeight = 0.8f;      // crouched child inside a hide spot
    public const float ChildLedgeReach = 1.2f;        // low walls / crates up to ~1.2 m (plan 1.1; user "about 1.2 m or less")
    public const float ChildClimbTime = 0.5f;         // simple climb-up (clamber) duration (adult mantle 0.3 s)
    public const float ChildClimbNoise = 4.5f;        // m: a clamber is as loud as walking
    public const bool ChildParkourLocked = true;      // no wall-run, wall kick, sprint run-up or vertical climb as a child
    /// <summary>False so the child can crouch-sneak anywhere. Reversed by Oriid direct, Nov 14, 2026.
    /// Hide spots still mark Hidden. Moving no longer cancels the crouch.</summary>
    public const bool ChildCrouchOnlyInHideSpot = false;
    public const float ChildSensePointHeight = 0.8f, ChildCrouchSensePoint = 0.45f;
    public const float CrouchVisibility = Remiris.Shared.Constants.CrouchVisibility;
    public const float ProneVisibility = Remiris.Shared.Constants.ProneVisibility;
    public const float ProneSensePoint = 0.3f, ChildProneSensePoint = 0.25f; // m: chest height seen while prone
    // noise radii (m) the player makes by moving - heard if inside radius x the listener's HearingMult
    public const float NoiseSprint = 16f, NoiseRun = 8f, NoiseWalk = 4.5f, NoiseLand = 6f;
    public const float NoiseCrouch = Remiris.Shared.Constants.CrouchNoise;   // reversed by Oriid direct, Nov 14, 2026
    public const float NoiseProne = Remiris.Shared.Constants.ProneNoise;
    public const float HideRadius = 1.25f;
    // prologue flow
    public const float CatchRadius = 1.3f;            // Thrall reaches a visible child -> caught
    public const float FailRestartDelay = 1.2f;       // s of "Caught!" before the restart at the last checkpoint
    public const float RestartGrace = 2.0f;           // s after a (re)start in which the Thralls can't sense the child
    public const float CheckpointRadius = 2.5f, GoalRadius = 3.5f;

    // ---- v5.3 Festival run (Oriid H: kids take 3 hits, the 3rd is game over -> restart at the last checkpoint)
    // v5.5 difficulty (Settings / F2). Harsh (default) = the ruled 3 hits + 50 deg zone; Easier = 4 hits + 80 deg zone.
    public const int HarshHits = 3, EasierHits = 4;
    public const float HarshSkillZoneDeg = 50f, EasierSkillZoneDeg = 80f;   // at 240 deg/s: ~0.21 s / ~0.33 s
    // Oriid: Hulks stay instantly deadly on every difficulty (kids can't fight them; they're tanky) - no setting changes that.
    public const float HarshParryWindow = 0.2f, EasierParryWindow = 0.3f;   // v5.5.1 Oriid canon: blade parry window per difficulty
    public const bool EasierNoiseRing = true;         // the kid's noise radius is drawn as a ring on Easier (Settings can force it)
    static Difficulty _mode = Difficulty.Harsh;
    public static Difficulty Mode
    {
        get => _mode;
        set
        {
            _mode = value;
            Remiris.Core.GameOptions.GrabAssist = value == Difficulty.Easier ? Remiris.Shared.Constants.GrabAssistOnEasier : Remiris.Shared.Constants.GrabAssistOnHarsh;
        }
    }
    /// <summary>The difficulty table (Oriid: Harsh + Easier for now). To add a third: add an enum value and one row here -
    /// Settings, F2, the HUD tag, hits, the skill-check zone and the noise-ring default all read this table.
    /// Hulks are instantly deadly on every difficulty (not a row field on purpose).</summary>
    public static readonly DifficultyDef[] Difficulties =
    {
        new(Difficulty.Harsh,  "Harsh",  "HARSH",  HarshHits,  HarshSkillZoneDeg,  false,           HarshParryWindow),
        new(Difficulty.Easier, "Easier", "EASIER", EasierHits, EasierSkillZoneDeg, EasierNoiseRing, EasierParryWindow),
    };
    public static DifficultyDef Diff => System.Array.Find(Difficulties, x => x.Id == Mode) ?? Difficulties[0];
    public static int ChildMaxHits => Diff.Hits;   // ruling (H) on Harsh
    public const float HitInvulnerable = 1.5f;        // s of invulnerability after a hit (PROTOTYPE, asked for "about 1.5 s")
    public const float HitStagger = 0.45f;            // s with no move / jump input after a hit (PROTOTYPE)
    public const float HitKnockback = 6.5f, HitKnockUp = 3.2f;   // m/s shove away from the Thrall (PROTOTYPE)
    public const float GameOverDelay = 2.2f;          // s the GAME OVER card shows before the restart
    public const float ThrallAttackReach = 1.3f;       // + Thrall radius: a prologue Thrall starts its lunge this close
    public const float SawHideMemory = 12f;           // s a Thrall remembers the hide spot it saw you crawl into
    // festival framing (graybox, text cards only)
    public const float FestivalBeat = 5.0f, AttackBeat = 3.0f, FleeCard = 3.5f;
    public const float HandlerFollowGap = 3.0f, HandlerAlertCooldown = 4f;
    // v5.4 Thrall Warden: provoke radius (it notices you this close even out of its sight cone)
    public const float WardenProvokeSprinting = 10f, WardenProvokeWalking = 4f;
    // v5.4 Warden stances (Halo-Elite placeholder): Offense advances and attacks; Defense holds, guards and takes reduced damage.
    // Triggers: taking damage -> Defense for WardenGuardTime; engaged with the kid farther than WardenOffenseRange -> Defense (holds).
    public const float WardenOffenseRange = 8f, WardenGuardTime = 2.5f, WardenDefenseDamageMult = 0.35f;
    // v10 clean-up: blows landing on a guarding Warden keep its guard up for at most this long; then it drops the guard and
    // swings (it guarded ~10 s against a stream of light blows). PROTOTYPE.
    public const float WardenGuardMaxHold = 3.0f;
    // v5.4 Hulk: any Hulk hit on the child = instant game over (first big strength hurdle). Readable 0.9 s windup: it rears up
    // and a red ground ring shows its reach; step out of the ring to dodge. Chained to a Warden: stays within HulkLeashRadius of
    // it (chain line drawn). When the Warden dies the Hulk breaks the leash and rampages (faster, charges the nearest target).
    public const float HulkLeashRadius = 5f, HulkRampageSpeedMult = 1.6f, HulkRampageDamage = 60f, HulkRampageHitCooldown = 1.2f;
    public const float PackFollowGap = 2.2f;   // Pack Hunters trail their lead (a Warden, or the first hunter)   // v5.4 handlers: trail 3 m behind the lead Thrall
    // child camera: rig height and boom while in child mode (adult 1.55 m / 3.5 m)
    public const float ChildCamHeight = 1.15f, ChildCamBoom = 2.8f, CamLerpRate = 6f;

    // ---- v5.5 pickups + rock distraction ("nothing is created": the kid throws existing debris lying on the route)
    public const int RockCarryMax = Remiris.Shared.Constants.RockStackMax;   // v5.7 (Oriid): one stack of 10 (was 3)
    public const float RockPickupRadius = 1.6f;
    public const float RockThrowSpeed = 11f, RockGravity = 9.8f;   // ~12 m on flat ground at ~40 deg
    public const float RockAimBias = 0.55f, RockAimMin = 0.15f, RockAimMax = 1.05f;   // rad: elevation = camera pitch + bias
    public const float RockFlightMax = 3f, RockRestHeight = 0.08f;
    public const float RockNoiseRadius = 10f;         // impact heard within 10 m (x the listener's hearing mult)
    public const float RockSearchTime = 4f;           // Oriid: travel to the point, search 4 s looking back and forth, return to task
    public const float NoiseLookArc = 1.1f, NoiseLookRate = 2.2f;   // rad half-sweep / rad per s of the look-round
    public const int RockSpotsAlongPath = 8;          // rocks laid beside the main route at run start
    public const float RockPathOffset = 1.4f;         // m to the side of the route line
    // ---- v5.5 chase presentation
    public const float SpottedStingCooldown = 4f;
    public const float ChasePullBackTime = 1.2f, ChasePullBackBoom = 2.5f, ChasePullBackLift = 0.9f;
    public const float HeartbeatRange = 14f, HeartbeatSlow = 1.0f, HeartbeatFast = 0.42f;
    public const int RedEdgesAtHitsLeft = 1;          // red screen edges at 1 hit left
    public const float ThrallSoundRange = 22f, ThrallStepInterval = 0.42f, ThrallGrowlCooldown = 3f;
    // ---- v5.5.1 stealth hold (Oriid canon, MGS Delta style; replaces held breath, which is removed): hold Left Ctrl.
    // The kid moves SILENTLY at normal speed (noise radius 0, no footsteps); an adult moves silently AND slowed (walk speed -
    // the old Walk action is folded into it). Sprinting is cancelled while it is held (FLAG: sprint stays loud / not allowed).
    public const float StealthNoise = 0f;             // noise radius while the stealth hold is held (footsteps, landing, clamber)
    /// <summary>v5.6 (gap B39): for the KID the stealth hold only makes it silent - it never cancels or blocks sprint. A kid that
    /// sprints while holding stealth sprints at normal sprint noise; the silence comes back once it drops out of the sprint.
    /// Adults keep the slowed, silent walk (stealth cancels their sprint).</summary>
    public const bool StealthCancelsSprintChild = false, StealthCancelsSprintAdult = true;
    public static bool StealthCancelsSprint(bool child) => child ? StealthCancelsSprintChild : StealthCancelsSprintAdult;
    public const bool StealthSlowsChild = false, StealthSlowsAdult = true;   // adult: Constants.WalkSpeed (~4.57 m/s)
    // ---- v5.5 hide-spot inspection (PLACEHOLDER rules)
    // v5.5.1 canon (Oriid, confirmed by Duke): ONLY a Thrall that SAW the kid enter a hide spot can pull them out. A Thrall
    // that only heard a noise may walk up and check a spot, but it NEVER finds or pulls out the hidden kid (stealth held or
    // not) - it searches 4 s and goes back to its task.
    public const float InspectChance = 0.6f;          // a Thrall that heard something checks a hide spot near the sound
    public const float InspectNoiseRadius = 6f;       // ... within this of where it heard the noise
    public const float InspectTime = 2.5f, InspectStandOff = 1.1f, InspectCooldown = 10f;
    public const bool AllThrallsInspect = true;       // FLAG: every Thrall type can inspect (a Hulk catch = game over)
    // ---- v5.5 corpse weapon (Oriid, Dark Cloud 2 opening): the fallen King's Guard's short blade before checkpoint 1, a
    // small combat + block tutorial against one lone Warden, then the kid keeps it. Placeholder numbers.
    public const float CorpseAlongToCP1 = 0.55f, CorpseSideOffset = 1.6f, BladePickupRadius = 2.0f;
    public const float BladeDamage = 40f;             // a Pack Hunter (140 hp) falls on the 4th hit
    // v5.5.1 (Oriid): the blade can KILL a lone Warden too. x1.3 vs a Warden = 52 per hit -> 260 hp falls on the 5th clean hit
    // (Offense stance or guard broken). Defense keeps its reduction (x0.35 = 18.2 per hit, ~15 hits), so the play is:
    // parry its lunge -> its guard is broken for WardenGuardBreakTime -> counter (2x) + hits; v5.6: 2 counters + 1 hit. Hulks: never.
    public const float BladeWardenMult = 1.3f;
    public const float WardenGuardBreakTime = 1.5f;   // after a parry the Warden can't raise Defense (= the parry stagger / stun, v5.6)
    public const int BladeHitsToKillHunter = 4, BladeHitsToKillWarden = 5;   // documentation / tests (derived from the numbers above)
    public const float BladeReach = 1.7f, BladeArcDeg = 70f, BladeSwingTime = 0.45f, BladeHitDelay = 0.12f;
    public const float BladeStagger = 0.35f, BladeKnockback = 3.5f, BladeHulkMult = 0f;   // v5.5.1: a Hulk shrugs the blade off entirely (can never be killed by the kid; no stagger)
    public const float BlockMoveMult = 0.5f, BlockArcDeg = 75f;   // blocking: half speed, no sprint; must face the attacker
    public static float ParryWindow => Mode == Difficulty.Harsh ? LiveTuning.ParryWindowHarsh : Diff.ParryWindow;   // v6.2.4: Harsh reads live Tuning; Easier stays Diff table
    // ---- v5.6 Warden balance (Oriid): a parry + counter must NOT kill a Warden outright.
    //   Warden HP 260 (Defs) = 5 clean hits at 52 (BladeDamage 40 x BladeWardenMult 1.3).
    //   A parry stuns for ParryStagger 1.5 s and breaks Defense stance for that stun (WardenGuardBreakTime = ParryStagger).
    //   The COUNTER = the first blade hit inside the stun: x CounterDamageMult 2 = 104 on a Warden (one counter per parry).
    //   Typical kill: 2 parry-counters (208) + 1 normal hit (52) = 260. Defense stance outside the stun still takes x0.35.
    //   The counter instant-kill stays for Pack Hunters only. Never a Hulk (can't be blocked, takes no blade damage).
    public const float ParryStagger = 1.5f;               // a parry stuns the Thrall this long (= the counter window)
    public const float CounterDamageMult = 2f;            // v5.6: counter hit = 2x blade damage (Warden: 104)
    public const bool ParryCounterKillsHunter = true;     // v5.6: instant-kill counter - Pack Hunters only
    public const bool ParryCounterKillsWarden = false;    // v5.6 Oriid: a Warden survives a parry-counter
    public const bool ParryCounterKills = ParryCounterKillsHunter;   // legacy name (Hunters)
    public const int WardenKillCounters = 2, WardenKillExtraHits = 1;   // documentation / tests: 2 x 104 + 1 x 52 = 260
    public const float BlockPushback = 2.5f;
    public const float TutorialBlockHold = 0.4f, TutorialSpawnAhead = 7f, TutorialDoneCard = 6f;
    public const int TutorialDriveHits = 2;

    // ---- v5.5 sludge corruption (Oriid): any Thrall grab - escaped or not - leaves the kid Corrupted for 3 s: violet burn
    // visuals, a slight slow, the hit pips flicker. It costs NO extra hit for now (the escape already costs one).
    public const float CorruptedTime = 3f, CorruptedSlowMult = 0.80f;   // v5.5.1 Oriid canon: 80 % speed for 3 s
    public const bool CorruptedCostsHit = false;      // Oriid: no extra hit, ever
    // Oriid: the burn is a slow + damage-over-time debuff. The Prologue (child mode) applies ONLY the slow; the DoT is a hook
    // for the adult game (placeholder rate), disabled in child mode. The HUD pips no longer flicker (it read as damage).
    public const float CorruptedDotPerSec = 4f;
    public const bool CorruptedDotInChildMode = false;
    public static bool CorruptedDotOn(bool childMode) => !childMode || CorruptedDotInChildMode;
    // ---- v5.5 (Oriid): a sprinting kid must NOT outrun Pack Hunters - child sprint = 10.67 x 0.7 = 7.47 m/s, so the Hunter
    // chases at 8.2 (was 7.0). Breaking line of sight or hiding is the only escape (a Hunter that loses sight searches the
    // spot it last SAW you, it isn't steered to you by sound).
    // ---- v5.5 climbables on the Festival route (alpha scope: the kid climbs low walls and crates; gaps are post-alpha)
    public const float RouteCrateHeight = 1.0f, RouteLowWallHeight = 1.1f;   // both under ChildLedgeReach (1.2 m)
    public const float RouteClimbSideOffset = 2.6f;                           // beside the main path line, never on it
    public static readonly float[] RouteClimbAt = { 0.3f, 0.7f };            // fractions of the main path: crate, low wall
    // ---- lamp light values (v5.6: Framer's lamp set + LIGHTING_NOTE_for_GW, Nov 3 2026). Gas street lamps (the plaza's 12) and
    // Luminous conduit lamps (crystal, no flame - added round the dais / stalls in v5.6).
    public const string LampLuminousColor = Remiris.Art.LightPalette.Lumen; public const float LampLuminousEnergy = 1.6f, LampLuminousRange = 7f, LampLuminousAttenuation = 1.5f;
    public const string LampGasColor = Remiris.Art.LightPalette.Lamp; public const float LampGasEnergy = 1.2f, LampGasRange = 5f, LampGasAttenuation = 2.0f;
    public const float LampGasFlicker = 0.05f, LampGasFlickerRate = 1.5f;   // idle flicker: +-5 % at 1-2 Hz (gas only)
    public const float LampCrackedMin = 0.3f, LampCrackedMax = 0.9f, LampCrackedJitterHz = 11f;   // cracked: random 30-90 % at 8-14 Hz
    public const float LampCrackedDropoutMin = 0.05f, LampCrackedDropoutMax = 0.1f, LampCrackedDropoutChance = 0.08f;   // ... with 0.05-0.1 s dropouts to 0
    public const float LampCrackedRangeMult = 0.7f;
    public const float LampShatterFlashTime = 0.3f, LampShatterFlashMult = 3f;   // shattered: a 0.3 s flash + spark / glass burst, then dark
    public const float LampPoolDecalLuminous = 11f, LampPoolDecalGas = 8f;     // ground light-pool decal size (m across)
    // ---- v5.6 light & shadow: darkness affects Thrall sight
    /// <summary>A Thrall's sight range on a kid standing OUTSIDE every lit area (x0.5). Inside any lit area: full range.</summary>
    public const float DarknessSightRangeMult = 0.5f;
    /// <summary>A light counts as a lit area out to this fraction of its range ("bright core to ~2 m, readable edge at 5-6 m"
    /// of a 7 m luminous lamp). Cracked lamps are smaller (range x0.7); shattered lamps light nothing.</summary>
    public const float LitAreaRangeFrac = 0.8f;
    /// <summary>Shadow pools beside the hide spots: always dark, even inside a lamp's pool (radius m).</summary>
    public const float ShadowPoolRadius = 3.2f;
    /// <summary>Tests / dev: false = darkness never shortens sight (isolates the older sight tests). Default true.</summary>
    public static bool DarknessAffectsSight = true;
    /// <summary>Night ambient for the locked era-v2 mood: deep blue fill, warm lamps doing the pools. Applied by LightSystem.</summary>
    public const string NightAmbientColor = "#243656"; public const float NightAmbientEnergy = 0.55f, NightSunEnergy = 0.24f;
    public const float PackHunterChaseSpeed = 8.2f;
    // ---- v5.5 (Oriid): Wardens block low-level spells in Defense stance - casts below 50 % charge (quick casts) are negated
    // with a block flash; charged casts get through at reduced damage.
    public const float WardenSpellBlockCharge = 0.5f, WardenChargedSpellMult = 0.5f;
    // ---- v5.5 hooks (later builds)
    /// <summary>v5.5 awareness-gain hook; v5.6 uses a sight RANGE cut instead (DarknessSightRangeMult), so this stays 1.0.</summary>
    public const float DarknessSightMult = 1.0f;
    // ---- v5.6 attack token (only one Thrall attacks the kid at a time; a Pack Hunter bite-hold is exempt)
    /// <summary>A Thrall without the token stops this far from the kid and waits its turn.</summary>
    public const float AttackTokenWaitRadius = 2.6f;
    // ---- v5.6 attack crowd (scripted). Oriid: the tougher enemies that fight the King's Guards are Hulks and Wardens; the
    // Thralls (pawns) hunt the kid. Swappable list:
    /// <summary>Enemy def ids that go after the guards (default: Hulks + Wardens). Everything else (basic Thralls, Pack Hunters,
    /// cult handlers) hunts the kid.</summary>
    public static readonly string[] GuardEngagersDefault = { "thrall_hulk", "thrall_warden" };
    public static string[] GuardEngagers = { "thrall_hulk", "thrall_warden" };
    public const float GuardDuelGap = 1.8f, GuardHp = 18f, GuardBlowEvery = 1.6f, ScriptedCultistHp = 10f, ScreamFarEvery = 5.5f, ScreamFarFor = 45f;
    /// <summary>Damage per blow on a guard by engager id (others 1). A Hulk fells a guard in 12 blows (~19 s), a cultist in 18 (~29 s): the guards hold long enough to matter.</summary>
    public static readonly System.Collections.Generic.Dictionary<string, float> GuardBlowDamage = new() { ["thrall_hulk"] = 1.5f, ["thrall_warden"] = 1f, ["handler"] = 1f };
    public const int CivilianCount = 14, CivilianFallers = 5, ExtraGuardDuels = 3;
    public const float CivilianRunSpeed = 5.2f, ScreamNearRadius = 15f;
    public const float LampBreakNoise = RockNoiseRadius;   // v5.5.1 Oriid canon: a shattered lamp is a 10 m noise that draws Thralls (= a rock hit)

    /// <summary>Tests / screenshots: force (true) or forbid (false) inspection rolls; null = InspectChance.</summary>
    public static bool? ForceInspect;
}

/// <summary>v5.5 difficulty: Harsh (default, the ruled numbers) or Easier.</summary>
public enum Difficulty { Harsh, Easier }   // order = Settings option order; a third difficulty goes here + a row in StealthTuning.Difficulties
public sealed record DifficultyDef(Difficulty Id, string Label, string HudTag, int Hits, float SkillZoneDeg, bool NoiseRingAuto, float ParryWindow);

/// <summary>v5.3 prologue Thrall attacks (Oriid's grab ruling, relayed by Duke): Lunge = the basic attack, costs 1 hit
/// and can stun; Grab = only on a stunned child (short grab window while the stun lasts).</summary>
public enum ThrallAttack { Lunge, Grab, BiteHold }   // v5.4: BiteHold = Pack Hunter bite (a grab without a stun)

/// <summary>v5.4 grab / escape rules (Oriid, relayed by Duke). Ruled: a kid takes 3 hits; lunge = 1 hit + can stun; grab only
/// while stunned; a grab can be escaped only at FULL health (judged on the hits before the stunning lunge - GW reading,
/// kept from v5.3), by a skill check; a successful escape costs 1 hit; no limit on how often; grabbed after any damage =
/// death (game over, last checkpoint) - routed through the CaptureOutcome hook.</summary>
public static class GrabRules
{
    public const float LungeStunChance = 0.4f;      // ruled (unchanged): 40 % of connecting lunges stun ...
    public const bool StunWhenSprinting = true;      // ... and always when the lunge catches a sprinting child
    public const float ChildStunTime = 2.0f;         // s stunned (= the grab window)
    public const float StunKnockbackScale = 0.35f;   // a stunning lunge knocks the child down close by
    public const bool EscapeCostsHit = true;         // ruled: a FIRST-check escape costs 1 hit (always on)
    // v5.5 (Oriid): a missed FIRST check costs 1 hit and opens a second check; a second-check escape is FREE (no hit) and
    // still stuns the Thrall 3 s; a missed second check = death (fatal grab, checkpoint restart)
    public const bool SecondChance = true;
    public const int MaxSkillChecksPerGrab = 2;
    public const bool SecondEscapeCostsHit = false;
    // ---- skill check (Dead by Daylight style): a needle sweeps once round a ring; press Embodiment (F / pad) in the zone
    public const float SkillReady = 0.35f;           // s the ring shows before the needle moves (presses ignored)
    public const float SkillNeedleDegPerSec = 240f;  // one full sweep = 1.5 s
    public static float SkillZoneDeg => StealthTuning.Diff.SkillZoneDeg + (Remiris.Core.GameOptions.GrabAssist ? Remiris.Shared.Constants.GrabAssistZone : 0f);
    public const float SkillZoneMinStart = 110f, SkillZoneMaxStart = 280f;   // zone start (deg clockwise from 12 o'clock)
    public const float EscapeStunsThrall = 3.0f;     // ruled: a successful check stuns the grabbing Thrall 3 s
    /// <summary>Tests / F2: null = chance, true = every connecting lunge stuns, false = never.</summary>
    public static bool? ForceStun;
    /// <summary>Tests: fixed skill-check zone start (deg), null = random.</summary>
    public static float? ForceZoneStart;
    // ---- v5.4 Pack Hunter bite-hold (CONFIRMED by Oriid): a second grab source, same escape rules. The first Hunter of a
    // pack to reach the kid bites and holds with no stun needed (the bite itself costs no hit); while the kid is held the
    // rest of the pack keeps attacking (lunges, 1 hit each). Being held while the pack attacks is meant to be deadly.
    /// <summary>Tests / F2: null = the rule (a Hunter connecting while the kid is not held bites), true = always bite, false = never.</summary>
    public static bool? ForceBite;
    public static void Reset() { ForceStun = null; ForceZoneStart = null; ForceBite = null; StealthTuning.ForceInspect = null; }
}

/// <summary>v5.4 hook: what a fatal grab (grabbed after taking damage, or a missed skill check) leads to.
/// Only GameOver is built. TakenAsCultSlave is the future story branch (an alternate Prologue ending where the kid is
/// taken as a cult slave) - NOT built; if selected today it still routes to game over.</summary>
public enum CaptureOutcome { GameOver, TakenAsCultSlave }

/// <summary>Perception + behaviour data for one enemy kind (data-driven; add a row to add an enemy).</summary>
public sealed record EnemyDef(
    string Id, string Name, bool IsThrall,
    float MaxHealth, float Mass, float Radius, float Height, string ColorHex,
    Remiris.Shared.MaterialKind Gear, bool Organic,
    // perception
    float SightRange, float SightHalfAngleDeg, float NearSense, float SightRateNear, float SightRateFar, float HearingMult, float HearRate,
    float AwarenessDecay, float SuspiciousAt, float LoseSightTime, float SearchTime,
    // movement
    float PatrolSpeed, float SearchSpeed, float ChaseSpeed, float Accel,
    // combat (melee)
    float EngageRange, float CircleRadius, float CircleSpeed, float AttackReach, float AttackDamage, float AttackKnockback,
    float WindupTime, float StrikeTime, float RecoverTime, float CooldownMin, float CooldownMax)
{
    /// <summary>RAM-12 (12/09, genre lock 12/05): elites duel, ordinary foes are beat-down fodder. True = this body has a
    /// posture bar (Wardens and their ranks, Hulks, anything big); false = fodder (no bar, no break, drops in a few hits).</summary>
    public bool Posture => EnemyDefs.PostureIds.Contains(Id) || MaxHealth >= Remiris.Shared.Constants.PostureHealthFloor;
    /// <summary>12/16: what this thrall body's lunge or slam does to a grown player, wherever it was spawned (0 for bodies
    /// that are not thralls: they use AttackDamage).</summary>
    public float ThrallHit => !IsThrall ? 0f : Id.StartsWith("thrall_hulk") ? Remiris.Shared.Constants.CampaignHulkHit : Remiris.Shared.Constants.CampaignThrallHit;
}

public static class EnemyDefs
{
    /// <summary>RAM-12 (12/09): the per-foe posture flag. Wardens (with the Paviser and Herald ranks and the captains on
    /// their bodies) and the three Hulks duel; thralls, Pack Hunters, cultists, handlers, Skirlers, Binders and plated
    /// beasts are fodder. Any def at or over Constants.PostureHealthFloor health (big wildlife) keeps a bar too, and a
    /// boss or a scripted fight can turn one on per body (EnemyAI.PostureOverride).</summary>
    public static readonly HashSet<string> PostureIds = new()
    {
        "thrall_warden", "thrall_paviser", "thrall_herald", "thrall_hulk", "thrall_hulk_claw", "thrall_hulk_shield",
    };

    //                                      id               name               Thrall  hp    mass  rad   h     colour     gear (burn?)                    organic
    public static readonly Dictionary<string, EnemyDef> Table = new()
    {
        ["thrall"] = new("thrall", "Thrall of the Unknown", true, 200f, 120f, 0.55f, 1.3f, "#262130", Remiris.Shared.MaterialKind.Sludge, true,   // v5.4: goat skull, black sludge with a violet shimmer (thrall_roles_v4)
            13f, 50f, 2.0f, 2.2f, 0.45f, 1.0f, 0.9f, 0.3f, 0.3f, 2.0f, 6f,   // 13 m sight keeps the plaza start (14 m from LoopSouth) safe
            2.6f, 3.6f, 6.2f, 18f,
            0f, 0f, 0f, 1.85f, 0f, 6.5f, 0.35f, 0.15f, 0.6f, 0f, 0f),   // v5.3: lunge windup 0.35 s (telegraph), recover 0.6 s
        // v5.4 Thrall types (placeholders on the Thrall base): Warden = guard, deliberate (longer windup), spear stick;
        // Pack Hunter = fast, light, bites and holds; Hulk = boar-like, slow, tanky, any hit = instant game over
        ["thrall_warden"] = new("thrall_warden", "Thrall Warden", true, 260f, 140f, 0.55f, 1.3f, "#1F1B27", Remiris.Shared.MaterialKind.Sludge, true,
            14f, 45f, 2.0f, 2.2f, 0.45f, 1.0f, 0.9f, 0.3f, 0.3f, 2.0f, 6f,
            1.6f, 3.0f, 5.4f, 16f,
            0f, 0f, 0f, 2.1f, 0f, 6.5f, 0.6f, 0.18f, 0.8f, 0f, 0f),
        // story fight passes: the Warden ranks (Warden variants; EnemyAIRanks.cs). Paviser: heavier, slower, holds a post behind
        // a pavise; Herald: lighter, carries a bone horn and hangs back
        ["thrall_paviser"] = new("thrall_paviser", "Thrall Paviser", true, 320f, 180f, 0.6f, 1.35f, "#1F1B27", Remiris.Shared.MaterialKind.Sludge, true,
            14f, 45f, 2.0f, 2.2f, 0.45f, 1.0f, 0.9f, 0.3f, 0.3f, 2.0f, 6f,
            1.4f, 2.6f, 4.4f, 14f,
            0f, 0f, 0f, 2.1f, 0f, 7.5f, 0.6f, 0.18f, 0.8f, 0f, 0f),
        ["thrall_herald"] = new("thrall_herald", "Thrall Herald", true, 220f, 120f, 0.5f, 1.3f, "#1F1B27", Remiris.Shared.MaterialKind.Sludge, true,
            14f, 45f, 2.0f, 2.2f, 0.45f, 1.0f, 0.9f, 0.3f, 0.3f, 2.0f, 6f,
            1.6f, 3.0f, 5.4f, 16f,
            0f, 0f, 0f, 2.1f, 0f, 6.0f, 0.6f, 0.18f, 0.8f, 0f, 0f),
        ["thrall_pack"] = new("thrall_pack", "Thrall Pack Hunter", true, 140f, 80f, 0.45f, 1.15f, "#2D2636", Remiris.Shared.MaterialKind.Sludge, true,
            13f, 50f, 2.0f, 2.2f, 0.45f, 1.1f, 1.0f, 0.3f, 0.3f, 2.0f, 6f,
            3.0f, 4.2f, StealthTuning.PackHunterChaseSpeed, 22f,
            0f, 0f, 0f, 1.7f, 0f, 4.0f, 0.25f, 0.12f, 0.5f, 0f, 0f),
        ["thrall_hulk"] = new("thrall_hulk", "Thrall Hulk", true, 520f, 320f, 0.75f, 1.3f, "#2B2433", Remiris.Shared.MaterialKind.Sludge, true,
            12f, 50f, 2.0f, 2.0f, 0.4f, 0.9f, 0.8f, 0.3f, 0.3f, 2.0f, 6f,
            1.7f, 2.4f, 4.0f, 10f,
            0f, 0f, 0f, 2.0f, 0f, 11f, 0.9f, 0.2f, 0.9f, 0f, 0f),   // 0.9 s readable windup (instant kill)
        // Oriid 12/04: the Hulk's left hand changes the fight (open hand = thrall_hulk, crushing claw, shield); EnemyAIBrute.cs
        ["thrall_hulk_claw"] = new("thrall_hulk_claw", "Thrall Hulk (claw)", true, 520f, 320f, 0.75f, 1.3f, "#2B2433", Remiris.Shared.MaterialKind.Sludge, true,
            12f, 50f, 2.0f, 2.0f, 0.4f, 0.9f, 0.8f, 0.3f, 0.3f, 2.0f, 6f,
            1.7f, 2.4f, 4.0f, 10f,
            0f, 0f, 0f, 2.0f, 0f, 11f, 0.9f, 0.2f, 0.9f, 0f, 0f),   // 0.9 s readable windup (instant kill)
        ["thrall_hulk_shield"] = new("thrall_hulk_shield", "Thrall Hulk (shield)", true, 520f, 320f, 0.75f, 1.3f, "#2B2433", Remiris.Shared.MaterialKind.Sludge, true,
            12f, 50f, 2.0f, 2.0f, 0.4f, 0.9f, 0.8f, 0.3f, 0.3f, 2.0f, 6f,
            1.7f, 2.4f, 4.0f, 10f,
            0f, 0f, 0f, 2.0f, 0f, 11f, 0.9f, 0.2f, 0.9f, 0f, 0f),   // 0.9 s readable windup (instant kill)
        // v5.4 low-ranking cult handler: escorts a Thrall group, slower, spots the kid and alerts its Thralls (no attack)
        ["handler"] = new("handler", "Cult handler", false, 60f, 70f, 0.35f, 1.75f, "#5A2E2E", Remiris.Shared.MaterialKind.Timber, true,
            15f, 55f, 1.8f, 2.0f, 0.5f, 0.9f, 0.9f, 0.3f, 0.3f, 2.5f, 5f,
            1.9f, 2.2f, 2.5f, 12f,
            0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f),
        ["cultist"] = new("cultist", "Cultist (robes)", false, 90f, 75f, 0.4f, 1.8f, "#6B3A2A", Remiris.Shared.MaterialKind.Timber, true,
            25f, 60f, 2.5f, 2.5f, 0.6f, 1.0f, 1.0f, 0.25f, 0.3f, 2.5f, 6f,
            2.2f, 3.4f, 5.6f, 22f,
            6f, 3.4f, 2.4f, 1.7f, 12f, 4.5f, 0.7f, 0.15f, 0.9f, 1.2f, 2.2f),
        ["beast"] = new("beast", "Plated beast", false, 140f, 110f, 0.55f, 1.3f, "#3A3A44", Remiris.Shared.MaterialKind.Stone, true,
            20f, 50f, 2.0f, 2.2f, 0.5f, 1.2f, 1.0f, 0.25f, 0.3f, 2.0f, 5f,
            2.6f, 3.6f, 6.4f, 24f,
            6f, 3.8f, 2.8f, 1.9f, 16f, 6f, 0.85f, 0.18f, 1.0f, 0.9f, 1.6f),   // v10 clean-up: wait between attacks 1.5-2.6 -> 0.9-1.6 s (a Hollowhorn circled ~3 s between blows)
        // v9 hybrid lines [DRAFT - Claude] (behaviour in AI/EnemyRoles.cs). PROTOTYPE [GUESS] numbers.
        ["skirler"] = new("skirler", "Skirler", false, 45f, 30f, 0.3f, 1.0f, "#1E1A26", Remiris.Shared.MaterialKind.Sludge, true,
            26f, 60f, 2.5f, 2.5f, 0.6f, 1.1f, 1.0f, 0.25f, 0.3f, 2.5f, 6f,
            3.0f, 4.5f, 8.2f, 30f,
            7f, 5.5f, 4.2f, 1.6f, 6f, 3f, 0.45f, 0.12f, 0.7f, 1.6f, 2.8f),
        // Oriid 12/03: the Binder is ~85-90% wasp and a nightmare for an early player (fast, erratic, venomous, worst in a
        // swarm), with clear tells (the sting is a perilous thrust, the seize a perilous grab). Flight and venom in EnemyRoles.
        ["binder"] = new("binder", "Binder", false, 160f, 70f, 0.42f, 1.6f, "#231D2B", Remiris.Shared.MaterialKind.Sludge, true,
            28f, 70f, 2.5f, 2.8f, 0.7f, 1.3f, 1.1f, 0.2f, 0.3f, 3f, 8f,
            3.2f, 5.5f, 10.5f, 42f,
            8f, 4.5f, 5.5f, 1.9f, 10f, 2f, 0.6f, 0.15f, 0.7f, 1.3f, 2.2f),
        // v9 round 6 wildlife and great beasts [DRAFT - Claude] (temper in AI/EnemyAIWild.cs, kits in FoeMoves). PROTOTYPE [GUESS] numbers.
        // Organic hide = Timber (it burns); the great beasts' storm hide = Stone.
        ["wl_small"] = new("wl_small", "Small game", false, 20f, 8f, 0.25f, 0.5f, "#8A6A4A", Remiris.Shared.MaterialKind.Timber, true,
            18f, 80f, 3.0f, 3.0f, 0.8f, 1.6f, 1.4f, 0.3f, 0.3f, 2.0f, 3f,
            1.2f, 2.0f, 7.5f, 30f,
            0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f),
        // 12/04 bounties (quests thread): canal rats the size of cats, in a swarm round a nest mother (boss scale in EncounterStage)
        ["wl_rat"] = new("wl_rat", "Canal rat", false, 22f, 10f, 0.25f, 0.45f, "#4A3E36", Remiris.Shared.MaterialKind.Timber, true,
            16f, 80f, 3.0f, 3.0f, 0.8f, 1.6f, 1.4f, 0.3f, 0.3f, 2.0f, 4f,
            1.6f, 3.0f, 7.0f, 34f,
            4f, 2.2f, 4.0f, 1.0f, 4f, 1.5f, 0.3f, 0.1f, 0.5f, 0.8f, 1.8f),
        // 12/04 Azure Expanse charged fauna (art thread's sea fauna set; kits and counters in AI/ChargedFauna.cs). PROTOTYPE [GUESS] numbers.
        ["wl_reef_warden"] = new("wl_reef_warden", "Reef warden", false, 420f, 400f, 0.9f, 1.3f, "#3E5A5A", Remiris.Shared.MaterialKind.Stone, true,
            20f, 70f, 2.5f, 2.4f, 0.6f, 1.2f, 1.1f, 0.25f, 0.3f, 2.5f, 5f,
            1.0f, 1.6f, 3.2f, 10f,
            5f, 3.2f, 1.6f, 2.0f, 16f, 7f, 0.8f, 0.2f, 1.1f, 1.6f, 2.8f),
        ["wl_azure_drake"] = new("wl_azure_drake", "Azure drake", false, 260f, 120f, 0.6f, 1.4f, "#2E5A8A", Remiris.Shared.MaterialKind.Timber, true,
            26f, 80f, 3.0f, 3.0f, 0.8f, 1.4f, 1.3f, 0.25f, 0.3f, 2.5f, 6f,
            2.0f, 3.6f, 8.0f, 28f,
            7f, 4.2f, 3.6f, 1.8f, 14f, 5f, 0.6f, 0.18f, 0.8f, 1.4f, 2.4f),
        ["wl_abyssal_siren"] = new("wl_abyssal_siren", "Abyssal siren", false, 220f, 90f, 0.5f, 2.0f, "#2A2E3A", Remiris.Shared.MaterialKind.Sludge, true,
            22f, 70f, 2.5f, 2.4f, 0.6f, 1.4f, 1.2f, 0.25f, 0.3f, 2.5f, 6f,
            1.6f, 3.0f, 6.0f, 24f,
            9f, 5.0f, 2.4f, 1.8f, 12f, 3f, 0.6f, 0.15f, 0.8f, 1.6f, 2.6f),
        ["wl_trench_behemoth"] = new("wl_trench_behemoth", "Trench behemoth", false, 3200f, 9000f, 3.0f, 4.0f, "#1A1E26", Remiris.Shared.MaterialKind.Stone, true,
            40f, 120f, 6.0f, 2.0f, 0.5f, 1.0f, 1.0f, 0.2f, 0.3f, 4f, 8f,
            0.01f, 0.01f, 0.01f, 1f,
            14f, 9.0f, 0.0f, 3.0f, 40f, 9f, 2.0f, 0.3f, 1.4f, 4.6f, 4.6f),
        ["wl_veil_phantom"] = new("wl_veil_phantom", "Veil phantom", false, 240f, 60f, 0.6f, 1.6f, "#C8C4BC", Remiris.Shared.MaterialKind.Timber, true,
            24f, 80f, 3.0f, 2.6f, 0.7f, 1.4f, 1.2f, 0.25f, 0.3f, 2.5f, 6f,
            1.4f, 2.6f, 5.2f, 20f,
            8f, 4.0f, 2.6f, 1.7f, 12f, 3f, 0.6f, 0.15f, 0.9f, 1.6f, 2.6f),
        ["wl_barnacle_hulk"] = new("wl_barnacle_hulk", "Barnacle hulk", false, 520f, 500f, 0.9f, 1.3f, "#5A5650", Remiris.Shared.MaterialKind.Stone, true,
            20f, 70f, 2.5f, 2.4f, 0.6f, 1.2f, 1.1f, 0.25f, 0.3f, 2.5f, 5f,
            0.8f, 1.4f, 3.0f, 8f,
            4f, 2.8f, 1.2f, 1.9f, 18f, 7f, 0.8f, 0.2f, 1.1f, 1.8f, 3.0f),
        ["wl_deer"] = new("wl_deer", "Deer", false, 70f, 90f, 0.4f, 1.4f, "#8A5A3A", Remiris.Shared.MaterialKind.Timber, true,
            24f, 80f, 3.0f, 2.6f, 0.7f, 1.5f, 1.3f, 0.3f, 0.3f, 2.0f, 3f,
            1.4f, 2.4f, 8.2f, 26f,
            5f, 2.8f, 2.4f, 1.6f, 8f, 4f, 0.5f, 0.15f, 0.8f, 1.6f, 2.6f),
        ["wl_wolf"] = new("wl_wolf", "Gray wolf", false, 80f, 40f, 0.35f, 0.9f, "#7A7A78", Remiris.Shared.MaterialKind.Timber, true,
            24f, 70f, 3.0f, 2.6f, 0.7f, 1.4f, 1.3f, 0.25f, 0.3f, 3.0f, 6f,
            2.0f, 3.6f, 7.4f, 28f,
            6f, 3.6f, 3.4f, 1.5f, 9f, 2.5f, 0.4f, 0.12f, 0.6f, 1.0f, 2.0f),
        ["wl_boar"] = new("wl_boar", "Wild boar", false, 110f, 90f, 0.45f, 0.9f, "#4A3A30", Remiris.Shared.MaterialKind.Timber, true,
            16f, 60f, 2.5f, 2.2f, 0.5f, 1.2f, 1.1f, 0.25f, 0.3f, 2.5f, 4f,
            1.4f, 2.4f, 6.2f, 22f,
            5f, 2.8f, 2.2f, 1.6f, 12f, 4.5f, 0.5f, 0.15f, 0.8f, 1.2f, 2.2f),
        ["wl_bear"] = new("wl_bear", "Brown bear", false, 320f, 300f, 0.65f, 1.5f, "#5A3F2A", Remiris.Shared.MaterialKind.Timber, true,
            20f, 60f, 2.5f, 2.2f, 0.5f, 1.2f, 1.1f, 0.25f, 0.3f, 3.0f, 6f,
            1.4f, 2.4f, 6.6f, 18f,
            6f, 3.2f, 2.0f, 2.0f, 20f, 6f, 0.7f, 0.18f, 1.0f, 1.4f, 2.6f),
        ["wl_bison"] = new("wl_bison", "Bison", false, 300f, 600f, 0.7f, 1.7f, "#4A3628", Remiris.Shared.MaterialKind.Timber, true,
            20f, 70f, 2.5f, 2.2f, 0.5f, 1.1f, 1.0f, 0.25f, 0.3f, 3.0f, 5f,
            1.3f, 2.2f, 7.0f, 14f,
            7f, 3.6f, 2.0f, 2.0f, 16f, 7f, 0.7f, 0.2f, 1.0f, 1.6f, 2.8f),
        ["wl_thunderhoof"] = new("wl_thunderhoof", "Thunderhoof", false, 380f, 700f, 0.75f, 1.9f, "#3A3440", Remiris.Shared.MaterialKind.Stone, true,
            22f, 70f, 2.5f, 2.2f, 0.5f, 1.1f, 1.0f, 0.25f, 0.3f, 3.0f, 5f,
            1.3f, 2.2f, 7.4f, 14f,
            7f, 3.8f, 2.0f, 2.1f, 18f, 7f, 0.7f, 0.2f, 1.0f, 1.6f, 2.8f),
        ["wl_windstrider"] = new("wl_windstrider", "Windstrider", false, 220f, 380f, 0.55f, 1.7f, "#C8B89A", Remiris.Shared.MaterialKind.Timber, true,
            26f, 80f, 3.0f, 2.6f, 0.7f, 1.4f, 1.3f, 0.25f, 0.3f, 3.0f, 5f,
            1.8f, 3.0f, 9.0f, 26f,
            7f, 4.0f, 3.2f, 1.9f, 12f, 5f, 0.6f, 0.15f, 0.9f, 1.4f, 2.4f),
    };
    public static EnemyDef Get(string id) => Table[id];
}
