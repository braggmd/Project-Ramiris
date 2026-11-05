namespace Remiris.Shared;

// CANON.md §6: four stances.
/// <summary>v5.7 (Oriid, canon): the guard mode toggled by holding LB / Left Ctrl in combat. Replaces the four stances.</summary>
public enum Guard { Offense, Defense }
/// <summary>v5.7 (Oriid, canon): how a weapon is held. Loose = one-handed (incl. dual wield), Tight = two-handed.
/// Display names live in Remiris.Combat.GripNames only.</summary>
public enum Grip { Loose, Tight }

// CANON.md §5 "Six polarities (locked)" — order kept as in canon.
// v6: Aqua (water) added as the 7th power (Oriid A-1) - appended so the old ids keep their values.
public enum Polarity { Kinetic, Thermal, Electrostatic, Gravitational, Luminous, Resonant, Aqua }

// CANON.md §5: "Overload risk is real (Warning → Critical → Exploding)". Safe is the resting state.
public enum OverloadState { Safe, Warning, Critical, Exploding }

// IMPLEMENTATION.md: StanceCombat "Phase machine Idle/Windup/Active/Recover".
public enum CombatPhase { Idle, Windup, Active, Recover }

// v5.7: WallCatch = the vault catch (feet on the wall, slow steps up, then a mantle over the top).
public enum MoveState { Grounded, Airborne, WallRun, Mantle, WallCatch, WallStick }   // v6.2.1 WallStick: head-on jump-held wall stick / run-up

// BUILD_CONTEXT.md §7 "Materials: Debris, Timber, Stone, Crystal, Metal" (MaterialProfiles is the only material table).
public enum MaterialKind { Debris, Timber, Stone, Crystal, Metal, Sludge }   // v5.5: Sludge = Thrall bodies (flammable)
