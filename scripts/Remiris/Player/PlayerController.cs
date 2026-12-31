using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Audio;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Field;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Movement;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Player;

/// <summary>
/// Owner input via the Input Map -> movement, stance combat, the two hands, energy (IMPLEMENTATION.md player scene nodes).
///
/// v5 HAND MAPPING (the one place buttons meet hands):
///   HandLeft  (LMB / LT) -> whatever the LEFT hand holds   (default: the weapon -> swing)
///   HandRight (RMB / RT) -> whatever the RIGHT hand holds  (default: a Remiris focus -> hold to charge, release to cast)
///   A two-handed weapon (Iron Maul) fills both hands: LMB light swing (alternating), RMB hold = charged heavy; Alt+LMB/RMB cast (v5.7).
///   Element selection (wheel / Q / Z, MMB / G, radial R) acts on the RIGHT hand; hold Alt or hold LMB to act on the LEFT.
///   Releasing both foci within 0.25 s = a dual cast (PolarityCaster).
/// v5.1: the PRIMARY hand (settings, Right by default) picks the pair; the other focus hand holds the opposite side.
///   Selection (wheel / Q / Z, MMB / G, radial R) always changes the primary. Dual release = the pair's combo.
///   Sprint and Embodiment follow the Toggle / Hold / Release-slow settings. T / R3 = lock-on. F4 = settings.
/// </summary>
public partial class PlayerController : CharacterBody3D, IKnockbackable, IStealthTarget, Remiris.Coop.IPlayableActor
{
    // ------------------------------------------------------------------ v5.2 Prologue: child mode + stealth target
    /// <summary>v5.2 powerless child (Prologue): no powers, no fighting, x0.7 speed, x0.75 jump, smaller body (PROTOTYPE).</summary>
    public bool ChildMode { get; private set; }
    /// <summary>When set and it returns true, death is handled by someone else (the Prologue restarts at a checkpoint).</summary>
    public System.Func<bool> DeathOverride;
    public int ChildRefusals { get; private set; }
    public int TimesCaught { get; private set; }
    float _landNoise;
    bool _wasAirborne;
    float _airTime;
    Node3D IStealthTarget.Body => this;
    public Remiris.Coop.ActorSlot Slot => Seat == 0 ? Remiris.Coop.ActorSlot.P1 : Remiris.Coop.ActorSlot.P2;
    public Remiris.Coop.ControllerKind Control => Remiris.Coop.ControllerKind.Human;
    public bool ValidTarget => IsInsideTree() && (Health == null || !Health.IsDead);
    public Vector3 SensePoint => GlobalPosition + Vector3.Up * (ChildMode ? (Movement.IsCrouching ? StealthTuning.ChildCrouchSensePoint : StealthTuning.ChildSensePointHeight)
        : Movement.IsCrouching ? 0.6f : 1.25f);
    /// <summary>Hidden = crouched with the feet inside a hide spot (stall / footing / dais lip / fountain rim).</summary>
    public bool Hidden => Movement.IsCrouching && HideSpot.At(GlobalPosition) != null;
    /// <summary>To the foes' senses only: a perk can hide the body for a moment (Systems/Builds), with no crouch or hide spot.</summary>
    bool IStealthTarget.Hidden => Hidden || Remiris.Systems.Builds.Unseen(this);
    /// <summary>Left over for checks. Crouch is the quiet move now, so this stays false. Reversed by Oriid direct, Nov 14, 2026.</summary>
    public bool StealthHeld { get; private set; }
    public int StealthHolds { get; private set; }
    public bool Catchable => !Health.IsDead && !DebugSettings.Noclip && !DebugSettings.GodMode;
    /// <summary>Hearing radius this frame (PROTOTYPE): sprint 16 m, run 8, walk 4.5, crouch 2, prone 1, landing 6, still 0.
    /// Reversed by Oriid direct, Nov 14, 2026.</summary>
    public float NoiseRadius
    {
        get
        {
            float n = 0f;
            float sp = Movement.HorizontalSpeed;
            if (sp > 0.4f)
            {
                if (Movement.IsProne) n = LiveTuning.Get("stealth.prone_noise", StealthTuning.NoiseProne);
                else if (Movement.IsCrouching) n = LiveTuning.Get("stealth.crouch_noise", StealthTuning.NoiseCrouch);
                else if (Movement.IsSprinting) n = StealthTuning.NoiseSprint;
                else n = StealthTuning.NoiseRun;
            }
            if (_landNoise > 0f) n = Mathf.Max(n, StealthTuning.NoiseLand);
            if (ChildMode && Movement.State == MoveState.Mantle) n = StealthTuning.ChildClimbNoise;
            if (n > 0f && Remiris.World.StatusHost.FindOn(this) is { } wet && wet.Has(Remiris.World.StatusIds.Wet))
                n *= Remiris.Tuning.LiveTuning.Get("status.wet_noise", 1.2f);
            return Remiris.Systems.Builds.Noise(this, n * (1f - Remiris.Combat.SmithHooks.WornOf(this, "stealth")));   // smith: rag-wrapped armour
        }
    }
    /// <summary>v5.3: stunned by a Thrall lunge (no input) - the only time a Thrall can grab.</summary>
    public float StunT { get; private set; }
    public bool Stunned => StunT > 0f;
    public bool Sprinting => Movement.IsSprinting;
    public bool IsHeld => Grabbed;
    /// <summary>STUB (Oriid L, not built): Heroic / Infamous is a RUNNING standing that shifts over the whole game and never
    /// locks: -1 = fully Infamous .. 0 = neutral .. +1 = fully Heroic. Never a bool or a one-time flag (nothing is set after
    /// the Festival attack). Shift it with ShiftStanding; the system that reads it comes later.</summary>
    public float Standing;
    public void ShiftStanding(float delta) => Standing = Mathf.Clamp(Standing + delta, -1f, 1f);
    /// <summary>v5.3: held by a Thrall (the director runs the escape prompt and pins the body).</summary>
    public bool Grabbed;
    /// <summary>v5.4: input locked while the director's cutscene plays.</summary>
    /// <summary>The body takes no move or action input. Plain writes set the story's own lock; a cutscene or a stage
    /// beat takes a named hold instead (<see cref="HoldStill"/>), so one ending can't undo or re-arm another's lock
    /// (pad play 12/16: a stage that saved "locked" during the first death put the lock back on after it, and the child
    /// stood frozen for the rest of the Festival).</summary>
    public bool CutsceneLock { get => _lockPlain || HeldStill; set => _lockPlain = value; }
    bool HeldStill => _holds.Count > 0 && (_holds.RemoveWhere(o => o is GodotObject n && !IsInstanceValid(n)) >= 0 && _holds.Count > 0);   // a freed holder lets go
    bool _lockPlain;
    readonly HashSet<object> _holds = new();
    /// <summary>A named hold on the body (true) or its release (false).</summary>
    public void HoldStill(object who, bool on) { if (on) _holds.Add(who); else _holds.Remove(who); }
    /// <summary>Story start is Claude's default pack: cleaver, kinetic crystal, echo vials, festival skewers, and the test-kit extras.</summary>
    public void ApplyStartLoadout() => Inventory.LoadDefault();
    public void Stun(float seconds) => StunT = Mathf.Max(StunT, seconds);
    public void ClearStun() => StunT = 0f;
    /// <summary>v5.3: when set and it returns true, an enemy hit is handled by someone else (the Festival run counts hits).</summary>
    public System.Func<float, Vector3, Node, bool> HitOverride;
    /// <summary>v5.3 hit stagger: no move / jump input while it runs.</summary>
    public float StaggerT { get; private set; }
    /// <summary>v5.3: the body blinks while this is above 0 (post-hit invulnerability, driven by the run director).</summary>
    public float BlinkT;
    public void Stagger(float seconds, Vector3 knockback)
    {
        StaggerT = Mathf.Max(StaggerT, seconds);
        if (seconds >= Constants.AssistDropOnStagger) Remiris.Core.CombatAssists.Drop();   // a knockdown lets go of every toggle
        if (Movement.IsCrouching) Velocity = new Vector3(Velocity.X, 0f, Velocity.Z);
        ApplyKnockback(knockback);
    }
    public void TakeHit(float damage, Vector3 knockback, Node source)
    {
        if (HitOverride != null && HitOverride(damage, knockback, source)) return;
        // v5.7: dodge i-frames, the timed parry (context tap in combat) and the Defense guard
        var peril = (source as EnemyAI)?.CurrentPeril ?? Peril.None;   // v9 combat: perilous attacks (EnemyMoves.cs)
        if (Invulnerable) { DodgedHits++; Post("Dodged!"); if (peril != Peril.None) Remiris.Systems.Achievements.Note("perilous"); return; }
        if (peril != Peril.None) PerilousTaken++;
        if (ParryReady && InCombat && peril is Peril.Sweep or Peril.Grab) PerilParryFails++;   // a sweep or grab goes past a parry
        else if (ParryReady && InCombat) { Parries++; SinceBlockPress = 99f; NoteParryLanded(); NoteDeflectAchievement(peril); AudioHooks.Play(peril == Peril.Thrust ? "deflect" : "parry"); Remiris.Audio.Stingers.Play("perfect_parry"); Post(peril == Peril.Thrust ? "DEFLECT!" : "PARRY!");
            if (peril == Peril.Thrust && source is EnemyAI defl) { Deflects++; defl.AddPosture(defl.PostureMax * Constants.FoeDeflectPostureShare, this); } HitStop.BeginKind("parry"); Remiris.Feedback.CombatJuice.Rumble(this, "parry"); (source as EnemyAI)?.Parried(ParryStaggerOn(source as EnemyAI)); Remiris.Systems.Builds.Parried(this, source, damage); if (!Remiris.Story.CombatBarks.Foe(source as EnemyAI, "player_parry")) Remiris.Story.CombatBarks.Companion("player_parry"); return; }
        if (IsBlocking && peril != Peril.None) { PerilBlockFails++; Post(peril == Peril.Thrust ? "Smashed through your guard!" : peril == Peril.Grab ? "Seized!" : "Swept under your guard!"); }
        else if (IsBlocking && Remiris.Systems.Builds.BlockHolds(this))   // 12/29: Mirror Guard pays for a block or has none
        {
            GuardBlocks++;   // v9 M1: block stamina is dropped (Oriid 11/30). A block costs nothing; BreakGuard is the only way a guard opens.
            damage *= Constants.DefenseBlockMult; knockback *= 0.4f; AudioHooks.Play("block"); Post("Guarded");
            if (source is EnemyAI typed && GuardAnswers(typed, ref damage)) return;   // combat feel pass 2: the blow's damage type meets the guard
            HitStop.BeginKind("block");
            Remiris.Feedback.CombatJuice.Rumble(this, "block");
        }
        if (Remiris.Systems.Builds.Braced(this)) { damage *= Constants.PerkOvercommitTaken; knockback = Vector3.Zero; }
        if (Embodied.StopsProjectiles) damage *= Embodied.MeleeTakenMult;
        Health.Damage(damage, source);
        ApplyKnockback(knockback);
        if (peril == Peril.Grab) { GrabsTaken++; Stagger(Constants.FoeGrabHold, Vector3.Zero); }
    }
    public int Deflects { get; private set; }
    public int GrabsTaken { get; private set; }
    public int PerilousTaken { get; private set; }
    public int PerilParryFails { get; private set; }
    public int PerilBlockFails { get; private set; }
    public void NoteCaught() => TimesCaught++;

    static bool _childTutorialShown;
    public void SetChildMode(bool on)
    {
        if (ChildMode == on) return;
        ChildMode = on;
        var vis = GetNodeOrNull<Node3D>("Visual");
        if (vis != null) vis.Scale = Vector3.One * (on ? StealthTuning.ChildVisualScale : 1f);
        Cam?.SetChildView(on);   // v5.3: the camera drops to child height
        // v5.5 child body: child capsule + 1.2 m ledge reach, parkour locked, crouch only inside a hide spot (moving cancels it)
        Movement.SetChildBody(on);
        Movement.CrouchGate = on && StealthTuning.ChildCrouchOnlyInHideSpot ? () => HideSpot.At(GlobalPosition) != null : null;
        if (!on) { Aiming = false; }
        if (on)
        {
            if (Caster.IsCharging || Caster.ChargeBanked) Caster.CancelCharge();
            if (Embodied.Active) Embodied.Deactivate();
            Lock?.Release("child mode");
            ApplyKidParkour();
        }
        if (Inventory?.TwoHandedEquipped == true) Inventory.TwoHand(Inventory.TwoHandFrom.Value);
        if (on)
        {
            if (!_childTutorialShown) { _childTutorialShown = true; Post("Child mode ON - no powers. Crouch (C / double tap RB) to move quietly. Crouch inside a green ring to hide."); }
        }
        else Post("Child mode OFF");
    }
    void ChildRefuse() { ChildRefusals++; Refuse("You're a child - no powers. Hide, or throw a rock."); }

    [Export] public float MouseSensitivity = 0.0025f;

    public HealthComponent Health { get; private set; }
    /// <summary>S4 body read. The capsule has no rig, so posture and the limp are hooks plus a placeholder mesh.</summary>
    public BodyCondition Condition { get; private set; }
    public StaminaComponent Stamina { get; private set; }
    /// <summary>The placeholder low-poly human (Constants.HumanPlayerModel). Null on the old capsule read.</summary>
    public Remiris.Characters.HumanRig Rig { get; private set; }
    public RemirisEnergy Energy { get; private set; }
    public PolarityCaster Caster { get; private set; }
    /// <summary>v10 (12/10): a grown player's parry on a posture elite (a Warden, a Paviser, a captain; not a boss, not a
    /// Hulk) reels it for EliteParryStagger, not the fodder's long stun: the parry still rocks its posture, but one parry
    /// no longer opens a chain to the kill (the fight bot found the whole Warden fell to one).</summary>
    public float ParryStaggerOn(EnemyAI e)
        => e != null && !ChildMode && e.HasPosture && e.Kind != EnemyAI.ThrallKind.Hulk && e.GetNodeOrNull("BossRunner") == null
            ? Constants.EliteParryStagger : StealthTuning.ParryStagger;
    public StanceCombat Combat { get; private set; }
    public ParkourMovement Movement { get; private set; }
    public EmbodiedRemiris Embodied { get; private set; }
    public RemirisCamera Cam { get; private set; }
    public RemirisHud Hud { get; private set; }
    public InventoryComponent Inventory { get; private set; }
    public EquipmentVisuals Gear { get; private set; }
    public BodyTemperature Temperature { get; private set; }
    public DebugMenu DebugUi { get; private set; }
    public TuningPanel TuningUi { get; private set; }
    public SettingsMenu SettingsUi { get; private set; }
    public PauseMenu PauseUi { get; private set; }
    public bool PauseOpen => PauseUi != null && PauseUi.IsOpen;
    public LockOn Lock { get; private set; }
    /// <summary>v5.1 stealth: standing in a mist cloud (Detection) - future enemies lose track of you.</summary>
    public bool Concealed => Detection.InMist(GlobalPosition + Vector3.Up);
    public Remiris.Feedback.CombatFeedback Feedback { get; private set; }
    public bool InventoryOpen => Hud?.Inventory != null && Hud.Inventory.IsOpen;
    public bool DebugMenuOpen => DebugUi != null && DebugUi.IsOpen;
    public bool TuningOpen => TuningUi != null && TuningUi.IsOpen;
    public bool SettingsOpen => SettingsUi != null && SettingsUi.IsOpen;
    public bool MenuOpen => InventoryOpen || DebugMenuOpen || TuningOpen || SettingsOpen;

    /// <summary>Last HUD-worthy message from any subsystem.</summary>
    public string LastMessage { get; private set; } = "";
    public float LastMessageAge { get; private set; } = 99f;
    public bool HelpVisible { get; set; } = false;   // dev key help: off for players (H shows it)

    // ---- telemetry for tests ----
    public Vector3 LastKnockback { get; private set; }
    public int BargeCount { get; private set; }
    public float PushImpulseTotal { get; private set; }
    public int GrabAttempts { get; private set; }
    public int GrabsResisted { get; private set; }
    public int BlockedActions { get; private set; }
    public Hand LastSwingHand { get; private set; } = Hand.Left;
    public int EmbodiedWeaponProcs { get; private set; }
    public int EmbodiedEndedEarly { get; private set; }
    public int LockFacings { get; private set; }

    readonly Dictionary<string, bool> _prev = new();
    readonly Dictionary<ulong, float> _bargeCooldown = new();
    Vector3 _spawnPos;
    float _spawnYaw;
    float _respawnTimer = -1f;
    uint _layer, _mask;
    bool _noclipApplied;
    Hand _pickerHand = Hand.Right;
    bool _embHeldActivation;
    /// <summary>v7.1: D-pad down toggles this. While set, each hand's own D-pad cycles backward. Left still means the left hand and right the right hand.</summary>
    public bool PadCycleReversed { get; set; }
    public int PadCycleSign => PadCycleReversed ? -1 : 1;
    readonly HashSet<JoyButton> _joyHeld = new();
    int _padLeft, _padRight, _padDown, _padUp;
    bool _qDown;
    bool _embChord, _stealthChord, _uiWas, _suppressWheelSelect, _r1Was, _menuChordL, _menuChordR, _ateL3, _ateR3;
    /// <summary>v7.0: seconds left before a lone R1 press is allowed to parry, cancel, block, or stealth. Keyboard Left Ctrl never enters this.</summary>
    float _padChordLeft;
    bool JoyDown(JoyButton b) => _joyHeld.Contains(b);
    bool StationEngaged => TuningStation.Active != null;
    /// <summary>Menus, the tuning station and pause eat gameplay buttons. The power / hotkey wheel is not in this set: its own selects stay live.</summary>
    bool UiBlocksGameplay => MenuOpen || StationEngaged || PauseOpen;

    public static EquipSlot SlotOf(Hand h) => h == Hand.Left ? EquipSlot.LeftHand : EquipSlot.RightHand;
    public static string ActionOf(Hand h) => h == Hand.Left ? InputActions.HandLeft : InputActions.HandRight;
    public ItemInstance HeldIn(Hand h) => Inventory?.Equipped(SlotOf(h));
    public bool HandHasWeapon(Hand h) => HeldIn(h)?.Def.Category == ItemCategory.Weapon;
    /// <summary>v5.7 (Oriid demo notes): powers are always equipped (no focus item). The RIGHT power casts on RMB / RT
    /// always; the LEFT power casts on LMB / LT while no weapon is drawn (with a weapon, LMB swings; Alt + LMB casts the
    /// left power). The kid (Prologue) has no powers.</summary>
    /// <summary>v5.7 (Oriid final): a hand casts its power when its slot is EMPTY (no weapon / item) and it is not
    /// two-handing. The kid has no powers unless F2 > Child mode options > Kid has powers.</summary>
    public bool HandCanCast(Hand h) => PowersAllowed && (Inventory == null || (Inventory.Equipped(SlotOf(h)) == null && !Inventory.TwoHandedEquipped));
    /// <summary>v5.7: a weapon is two-handed (Tight grip) - LT light combo, RT charged heavy.</summary>
    public bool MaulDrawn => Inventory?.TwoHandedEquipped == true;
    /// <summary>Mouse wheel / D-pad selection acts on the primary hand; Alt + wheel picks for the secondary.</summary>
    public Hand SelectionHand => Held(InputActions.LeftHandMod) ? Caster.SecondaryHand : Caster.PrimaryHand;

    public override void _Ready()
    {
        AddToGroup("player");
        Input.JoyConnectionChanged += (device, connected) => { if (!connected) { _joyHeld.Clear(); InputDevice.NoteDisconnect(); } };
        Health = GetNode<HealthComponent>("HealthComponent");
        HealthComponent.Intercept = ShieldGate.Hit;
        Condition = new BodyCondition { Name = "BodyCondition" };
        AddChild(Condition);
        AddChild(new Remiris.Story.CombatPromptWatch { Name = "CombatPromptWatch" });   // v9 combat onboarding cards
        Condition.Setup(this, Health, GetNode<Node3D>("Visual"), GetNodeOrNull<CanvasLayer>("Hud"));
        Stamina = GetNode<StaminaComponent>("StaminaComponent");
        Energy = GetNode<RemirisEnergy>("RemirisEnergy");
        Caster = GetNode<PolarityCaster>("PolarityCaster");
        Combat = GetNode<StanceCombat>("StanceCombat");
        Movement = GetNode<ParkourMovement>("ParkourMovement");
        Embodied = GetNode<EmbodiedRemiris>("EmbodiedRemiris");
        Cam = GetNode<RemirisCamera>("CameraRig");
        Hud = GetNodeOrNull<RemirisHud>("Hud");
        _layer = CollisionLayer; _mask = CollisionMask;

        Movement.Setup(this, GetNode<CollisionShape3D>("CollisionShape3D"), GetNode<Node3D>("Visual"));
        Movement.OnAirJump = AirJumpFx;   // playtest 12/10: the air jump is gravity pushed out of the feet
        // Oriid card 12/11: the air jump is Thrum's gravity repulsion, so it needs Thrum unlocked.
        Movement.AirJumpGate = () => Caster == null || (Caster.Unlocked.Contains(Polarity.Resonant) && Remiris.Story.Labyrinths.Holds(Polarity.Resonant));
        if (DisplayServer.GetName() != "headless")   // playtest 12/10: build every power's look once now, not on first use
            Callable.From(() => Remiris.Field.PowerWarmup.Start(GetTree()?.CurrentScene ?? GetParent())).CallDeferred();
        var landingShadow = new Remiris.Movement.LandingShadow { Name = "LandingShadow" };
        AddChild(landingShadow);
        landingShadow.Track(this);
        Cam.Setup(this);
        if (IsSeat1) Remiris.Coop.PlayerSlots.AttachLocal(this, Cam.Camera, Hud);
        Combat.Setup(this, Stamina, GetNodeOrNull<Node3D>("Visual/WeaponPivot"));
        Caster.Setup(this, Energy, () => Cam.Camera);
        Caster.EyeAnchor = HeadAimAnchor;
        Caster.HandCanCast = HandCanCast;
        Caster.AltCastHeld = () => Movement.IsCrouching;   // v9: crouched casts are Load / Shroud / Weld prop
        StylesSetup();   // combat overhaul: Strike, styles, attack magnet
        Combat.DominantRight = () => GameSettings.Handedness is Hand h ? h == Hand.Right : Caster.PrimaryHand == Hand.Right;   // v9 front end: the picked weapon hand leads the maul
        if (IsSeat1) Remiris.Skills.Skills.DominantHand = () => Caster.PrimaryHand;   // v6 A-5   // v5.7: maul dominant hand = the primary hand setting
        Caster.TeleportOwner = p => { Movement.Teleport(p, Rotation.Y, cause: "cast"); };
        Caster.TeleportOwnerEx = (p, v) => { Movement.Teleport(p, Rotation.Y, v, "cast"); };
        Caster.MoveStick = () => Input.GetVector(A(InputActions.MoveLeft), A(InputActions.MoveRight), A(InputActions.MoveForward), A(InputActions.MoveBack));
        Caster.ViewBasis = () => Cam?.Camera != null ? Cam.Camera.GlobalBasis : GlobalBasis;
        Embodied.Setup(this, GetNode<Node3D>("Visual"));
        Embodied.Ended += EndEmbodimentHands;
        var sight = new Remiris.Debugging.SightLines { Name = "SightLines" };
        AddChild(sight);
        sight.Setup(this);
        Lock = new LockOn { Name = "LockOn" };
        AddChild(Lock);
        Lock.Setup(this, () => Remiris.Coop.CoopViews.CamFor(this) ?? Cam.Camera);   // v9 co-op: lock switching reads the view this player sees
        Caster.LockTarget = () => Lock.Target;
        // v5.1: the power changed while embodied -> one-handed switches now, two-handed overlaps old + new for 0.7 s
        Caster.OnSelected += el =>
        {
            if (!Embodied.Active) return;
            bool two = HandCanCast(Hand.Left) && HandCanCast(Hand.Right);   // v5.7: both powers live (no weapon drawn) = two-handed overlap
            if (Embodied.SwapTo(el, two ? Constants.EmbodiedSwapOverlap : 0f))
                Post(two ? $"Embodied shifts to {Embodied.BuffName} (primary hand) - {Elements.Name(Embodied.Previous)} fades over {Constants.EmbodiedSwapOverlap:0.0}s" : $"Embodied now {Embodied.BuffName}");
        };
        Hud?.Picker?.Setup(Caster);
        if (Hud?.Hotkeys != null) Hud.Hotkeys.Entry = HotkeyWedge;

        // Inventory (BUILD_CONTEXT §7): the weapon hand drives StanceCombat stats; a focus in a hand lets that hand cast.
        Inventory = GetNode<InventoryComponent>("InventoryComponent");
        Inventory.WeaponChanged += w => { Combat.ApplyWeapon(w?.Def); };
        Inventory.HandsChanged += () =>
        {
            if (Inventory.TwoHandedEquipped) Post($"Equipped {Inventory.LeftHand.Def.Name} (two-handed)");
            else Post($"L: {HeldIn(Hand.Left)?.Def.Name ?? "empty"}   R: {HeldIn(Hand.Right)?.Def.Name ?? "empty"}");
        };
        Inventory.MagazineChanged += m =>
        {
            if (m == null) { Energy.ClampToMax(); Post("Crystal stowed"); return; }
            if (m.Def.KeepsPolarity)
            {
                Energy.ClampToMax();
                Post(m.Def.Ramiris ? $"Crystal: {m.Def.Name}. Ramiri capacity {Energy.MaxEnergy:0}." : $"Crystal: {m.Def.Name}.");
                return;
            }
            Caster.Select(m.Def.MagazinePolarity);
            Post($"Crystal: {m.Def.Name} -> {Elements.Label(m.Def.MagazinePolarity)}");
        };
        Inventory.ConsumableUsed += (i, _) =>
        {
            var d = i.Def;
            if (d.Effect == ConsumableEffect.RestoreEnergy) Energy.Restore(d.EffectAmount);
            if (d.Effect == ConsumableEffect.HealAndStamina) { Health.Heal(d.EffectAmount); Stamina.Restore(d.EffectAmount2); }
            Post($"Used {d.Name} ({Inventory.CountOf(d.Id)} left)");
        };
        Inventory.UseBlocked = () => Embodied.Intangible ? "Intangible - you are light, you can't hold anything" : null;
        Gear = new EquipmentVisuals { Name = "Gear" };
        GetNode<Node3D>("Visual").AddChild(Gear);
        Gear.FocusColor = h => PolarityVisuals.Color(Caster.SelectedFor(h));
        Gear.HandPower = h => HandCanCast(h) && Inventory?.Equipped(SlotOf(h)) == null;   // v5.7: power orb in a free, live hand
        Gear.Setup(GetNode<Node3D>("Visual/WeaponPivot"), Inventory);
        if (Constants.HumanPlayerModel)
        {
            Rig = Remiris.Characters.HumanRig.Attach(this);
            if (Rig != null)
            {
                Gear.HandAnchor = h => h == Remiris.Field.Hand.Left ? Rig.HandL : Rig.HandR;
                Gear.FitBody(0.165f, 0.98f);
                // v9 art swap: the proxy player model over the rig; the weapon rides its grip sockets
                if (Remiris.Art.ProxyRig.Dress(Rig, "player") is Remiris.Art.ProxyRig proxy)
                {
                    Gear.HandAnchor = h => proxy.GameGrip(h == Remiris.Field.Hand.Left ? 0 : 1) ?? (h == Remiris.Field.Hand.Left ? Rig.HandL : Rig.HandR);
                    Gear.GripOnClip = () => GetNodeOrNull<Remiris.Combat.CombatAnimDriver>("CombatAnim") is { } cd && cd.Playing.StartsWith("PL_");
                }
            }
        }
        ApplyStartLoadout();
        Feedback = new Remiris.Feedback.CombatFeedback { Name = "CombatFeedback" };
        AddChild(Feedback);
        Feedback.Setup(this);
        Hud?.Inventory?.Setup(Inventory);

        Temperature = new BodyTemperature { Name = "BodyTemperature" };
        AddChild(Temperature);
        Temperature.Setup(this, Stamina, Embodied);
        DebugUi = new DebugMenu { Name = "DebugMenu" };
        TuningUi = new TuningPanel { Name = "TuningPanel" };
        AddChild(DebugUi);
        AddChild(TuningUi); TuningUi.Setup(this);
        DebugUi.Setup(this);
        SettingsUi = new SettingsMenu { Name = "SettingsMenu" };
        AddChild(SettingsUi);
        PauseUi = new PauseMenu { Name = "PauseMenu", SettingsUi = SettingsUi };   // v5.6 Esc / Start
        AddChild(PauseUi);
        SettingsUi.OpenSaveSlots += () => { if (PauseUi.IsOpen) { SettingsUi.Close(); PauseUi.Slots.Open(SaveSlotsScreen.Mode.Load); } };
        PauseUi.Resumed += () => { ReleaseLatchedInputs(); if (CanCapture) Input.MouseMode = Input.MouseModeEnum.Captured; };

        Health.IncomingMultiplier = () => Combat.Profile.IncomingDamageMult;
        Health.Invulnerable = () => DebugSettings.GodMode || Embodied.Intangible || Invulnerable;   // v5.7: dodge i-frames
        Health.OnDeath += _ =>
        {
            // A sustained field keeps itself alive via HeldOpen. Death used to leave that running until respawn.
            if (Caster != null) Caster.CancelCharge();
            EndPowerDual();
            StoneOnDeath();   // v10 job 5: every defeat turns the body to stone (Oriid 12/06)
            if (DeathOverride != null && DeathOverride()) return;
            Post("You went down - respawning");
            _respawnTimer = Constants.DefeatRestartSeconds;
        };
        WireDefeat();
        Combat.ExtraDamageMult = () => Embodied.WeaponDamageMult;
        Combat.HitImpulse = () => Embodied.SwingKnockback;
        Combat.OnHit += OnWeaponHit;
        Combat.WeaveHeal += amt => Health.Heal(amt);   // v9 combat: Undertow / Dawn cut mend
        WireV6Skills();
        Caster.OnMessage += Post;
        Combat.OnMessage += Post;
        Energy.OnOverloadStateChanged += s => { if (s != OverloadState.Safe) Post($"Overload: {s}"); };

        _spawnPos = GlobalPosition;
        _spawnYaw = Rotation.Y;

        if (CanCapture && IsSeat1) Input.MouseMode = Input.MouseModeEnum.Captured;
        if (IsSeat1 && Remiris.Coop.CoopSession.DropInEnabled) CallDeferred(MethodName.AttachDropIn);
    }

    public void Post(string m) { if (string.IsNullOrEmpty(m)) return; LastMessage = m; LastMessageAge = 0f; }
    /// <summary>Age the toast out. The line stays posted once; later frames do not keep showing it.</summary>
    public void DismissPost() { LastMessageAge = 99f; }

    // ------------------------------------------------------------------ Embodied weapon procs
    void OnWeaponHit(Node target, float dmg)
    {
        var host = Remiris.World.StatusHost.FindOn(target);
        Remiris.Field.PowerSync.Strike(this, target, dmg);
        if (Embodied.FlameWeapon && host != null) { host.Apply(Remiris.World.StatusIds.HeatWrite); EmbodiedWeaponProcs++; }
        if (Embodied.ShockWeapon && host != null)
        {
            host.Apply(Remiris.World.StatusIds.Stunned); if (host.IsStunned) EmbodiedWeaponProcs++;
            HealthComponent.FindOn(target)?.Damage(LiveTuning.EmbodiedShockDamage, this);
        }
    }

    // ------------------------------------------------------------------ hooks for other actors
    /// <summary>Knockback from the world (conduit ring, explosions, future enemies). Gravitational Embodied: x0.2.</summary>
    public void ApplyKnockback(Vector3 impulse)
    {
        if (DebugSettings.Noclip) return;
        var v = impulse * Embodied.KnockbackTakenMult;
        LastKnockback = v;
        Velocity += v;
    }

    /// <summary>Grab hook for future grapplers. Returns true when the grab lands. Volt (Electrostatic) Embodied and
    /// Luminous intangibility are immune.</summary>
    public bool TryGrab(Node attacker)
    {
        GrabAttempts++;
        if (Embodied.GrabImmune || Embodied.Intangible)
        {
            GrabsResisted++;
            Post(Embodied.GrabImmune ? $"Static skin - {attacker?.Name ?? "it"} can't hold you" : "Intangible - nothing to grab");
            return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ input events
    // ---- v5.7 bug fix: the mouse wheel sends press + release in the same frame, so polling Input.IsActionPressed in
    // _PhysicsProcess almost never saw it. Wheel-bound actions (PairNext / PairPrev) are now queued as EVENTS here and
    // consumed in physics; the poll still covers Input.ActionPress (tests) without double-counting an event press.
    static readonly string[] EventQueuedActions = { InputActions.PairNext, InputActions.PairPrev };
    readonly Dictionary<string, int> _queuedSteps = new();
    readonly HashSet<string> _eventPressSeen = new();
    public int WheelStepsQueued { get; private set; }
    void QueueActionEvents(InputEvent e)
    {
        foreach (var a in EventQueuedActions)
        {
            if (!e.IsActionPressed(A(a)) || e.IsEcho()) continue;
            _queuedSteps[a] = _queuedSteps.GetValueOrDefault(a) + 1;
            _eventPressSeen.Add(a);
            if (e is InputEventMouseButton) WheelStepsQueued++;
        }
    }
    /// <summary>Presses of an event-queued action this physics frame: queued events + a polled edge not already seen as an event.</summary>
    int TakeSteps(string a)
    {
        int n = _queuedSteps.GetValueOrDefault(a);
        _queuedSteps[a] = 0;
        bool polled = Pressed(a);
        if (polled && !_eventPressSeen.Contains(a)) n++;
        if (polled || !Input.IsActionPressed(A(a))) _eventPressSeen.Remove(a);
        return n;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!Remiris.Coop.CoopInput.EventFor(Seat, e)) return;   // C1: the other seat's pad and keys
        bool pickerOpen = Hud?.Picker != null && Hud.Picker.IsOpen;
        bool roomMenu = Remiris.Debugging.TestRoomPanel.IsOpen;
        if (!pickerOpen && !MenuOpen && TuningStation.Active == null && !roomMenu) QueueActionEvents(e);
        if (e.IsActionPressed(A(InputActions.DebugMenu)) && SettingsOpen) { ToggleSettings(); return; }
        if (e.IsActionPressed(A(InputActions.DebugMenu)) && DebugUi != null && !pickerOpen) { ToggleDebugMenu(); return; }
        if (e.IsActionPressed(A(InputActions.Settings)) && SettingsUi != null && !pickerOpen) { ToggleSettings(); return; }
        if (e is InputEventMouseMotion && (pickerOpen || MenuOpen || roomMenu)) { /* wheel uses it in _Input; menus use the mouse */ }
        else if (e is InputEventMouseMotion cw && CoopWheelOpen) CoopWheelMouse(cw.Relative);   // v9 co-op: the interaction wheel
        else if (e is InputEventMouseMotion mm && Input.MouseMode == Input.MouseModeEnum.Captured && !roomMenu)
        {
            float ms = MouseSensitivity * GameOptions.MouseSens;   // v5.6 Settings > Camera (mouse sensitivity, invert Y)
            if (Lock.Locked) LockMouseAccum += mm.Relative;   // v6: a hard mouse move switches the lock
            if (CoopYaw != null) CoopLookMouse(mm.Relative.X * ms);   // C1: the co-op camera owns the heading
            else RotateY(-mm.Relative.X * ms * (Lock.Locked ? 1f - Remiris.Core.AccessOptions.LockAimDamping(LiveTuning.LockAimAssist) : 1f));
            Cam.AddPitch(-mm.Relative.Y * ms * (GameOptions.InvertYMouse ? -1f : 1f));
        }
        else if (e is InputEventMouseButton mb && mb.Pressed && !MenuOpen && !roomMenu && Input.MouseMode != Input.MouseModeEnum.Captured && CanCaptureNow)
        {
            Input.MouseMode = Input.MouseModeEnum.Captured;
        }
        bool menuBack = e.IsActionPressed(A(InputActions.ReleaseMouse)) || (MenuOpen || TuningStation.Active != null) && PadMap.IsMenuBack(e);
        if (menuBack)
        {   // Esc / Start backs out of a panel, else Pause. In a menu, Circle / B backs out. Cross / A confirms and still jumps only outside a menu.
            if (SettingsOpen) ToggleSettings();
            else if (TuningOpen) { TuningUi.Close(); if (CanCapture) Input.MouseMode = Input.MouseModeEnum.Captured; }
            else if (DebugMenuOpen) ToggleDebugMenu();
            else if (Remiris.Debugging.TestRoomPanel.IsOpen) Remiris.Debugging.TestRoom.Live?.Panel?.Close();
            else if (InventoryOpen) ToggleInventory();
            else if (TuningStation.Active != null) TuningStation.Active.Exit();
            else if (!IsSeat1) { }   // C2: seat 2's Start is join / leave (CoopSession), not a second pause menu
            else if (e.IsActionPressed(A(InputActions.ReleaseMouse)) && PauseUi != null && !pickerOpen) { if (Caster.IsCharging || Caster.ChargeBanked) Caster.CancelCharge(); PauseUi.Open(); }
            else if (!e.IsActionPressed(A(InputActions.ReleaseMouse))) { GetViewport().SetInputAsHandled(); return; }
            else Input.MouseMode = Input.MouseModeEnum.Visible;
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e is InputEventJoypadButton yb && yb.Pressed && !yb.IsEcho() && yb.ButtonIndex == JoyButton.Y
            && JoyDown(JoyButton.LeftShoulder) && Hud?.Picker != null && Hud.Picker.IsOpen && !MenuOpen && !DebugMenuOpen)
        {
            // The picker is closed before L1 comes up, and that release arrives while inventory is already open
            // (the menu return below would skip it). Leaving the latch set dropped the next wheel's wedge.
            Hud.Picker.Close();
            _suppressWheelSelect = false;
            ToggleInventory();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e.IsActionPressed(A(InputActions.Inventory)) && Hud?.Inventory != null && !pickerOpen && !DebugMenuOpen) ToggleInventory();
        if (e.IsActionPressed(A(InputActions.ToggleShake)))
        {
            Remiris.Feedback.FeedbackSettings.ShakeEnabled = !Remiris.Feedback.FeedbackSettings.ShakeEnabled;
            Remiris.Audio.AudioHooks.Play("toggle");
            Post($"Camera shake {(Remiris.Feedback.FeedbackSettings.ShakeEnabled ? "ON" : "OFF")} (F7, saved)");
        }
        // v5.7 hotkeys 1-9: hover (inventory / power wheel) + number = set; otherwise use
        for (int n = 1; n <= Constants.HotkeyCount; n++)
            if (e.IsActionPressed(InputActions.Hotkey(n)) && !e.IsEcho() && !DebugMenuOpen && !SettingsOpen && TuningStation.Active == null && !TalkRingOpen) { HotkeyKey(n); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionReleased(A(InputActions.PolarityRadial)) && (GameOptions.HoldWheels || !pickerOpen || _wheelToggleShut))   // 12/04: toggle mode closes on the second press
        {
            _wheelToggleShut = false;
            // Clear the latch even when a menu is open. L1+Triangle closes the wheel first, so this release
            // often arrives with the picker already shut and must not be left for the next wheel.
            if (pickerOpen)
            {
                bool clicked = Hud.Picker.ClickAssigns > 0;
                var pick = Hud.Picker.Close();
                if (clicked || _wheelHotkeyed || _suppressWheelSelect) pick = null;
                if (Hud.Picker.PowersLocked) pick = null;   // 12/11: the child's ring picks nothing   // clicks / hotkey / inventory chord already handled; releasing L1 just closes
                _wheelHotkeyed = false;
                if (pick.HasValue && !(Embodied.Active ? PutPowerInHand(pick.Value, _pickerHand) : Caster.Select(pick.Value, _pickerHand))) Post($"{Elements.Name(pick.Value)} is locked");
                else if (pick.HasValue) Remiris.Audio.AudioHooks.Play("polarity_select");
            }
            _suppressWheelSelect = false;
        }
        if (MenuOpen) return;   // W2D1-03: no element / help hotkeys while a panel is open
        if (e.IsActionPressed(A(InputActions.HotkeyRadial)) && Hud?.Hotkeys != null && !pickerOpen && !GameOptions.HoldWheels && Hud.Hotkeys.IsOpen) _hotkeyToggleShut = true;   // 12/04: toggle mode
        else if (e.IsActionPressed(A(InputActions.HotkeyRadial)) && Hud?.Hotkeys != null && !pickerOpen) Hud.Hotkeys.Open();
        // v6 (Oriid t75u): D-pad up TOGGLES the hotkey wheel (press = open, press again = close); A / RT / LMB picks + closes
        if (e.IsActionPressed(A(InputActions.HotkeyWheelToggle)) && Hud?.Hotkeys != null && !pickerOpen)
        {
            if (Hud.Hotkeys.IsOpen) { Hud.Hotkeys.Close(); HotkeyToggleOpen = false; } else { Hud.Hotkeys.Open(); HotkeyToggleOpen = true; }
            GetViewport().SetInputAsHandled(); return;
        }
        if (HotkeyToggleOpen && Hud?.Hotkeys != null && Hud.Hotkeys.IsOpen && (e.IsActionPressed(A(InputActions.Jump)) || e.IsActionPressed(A(InputActions.HandRight))))
        {
            int k = Hud.Hotkeys.Close(); HotkeyToggleOpen = false; if (k >= 0) ActivateHotkey(k + 1);
            GetViewport().SetInputAsHandled(); return;
        }
        if (e.IsActionReleased(A(InputActions.HotkeyRadial)) && Hud?.Hotkeys != null && Hud.Hotkeys.IsOpen && (GameOptions.HoldWheels || _hotkeyToggleShut)) { _hotkeyToggleShut = false; int k = Hud.Hotkeys.Close(); if (k >= 0) ActivateHotkey(k + 1); }
        if (e.IsActionPressed(A(InputActions.PolarityRadial)) && JoyDown(JoyButton.RightShoulder))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e.IsActionPressed(A(InputActions.PolarityRadial)) && !GameOptions.HoldWheels && pickerOpen)
        {   // 12/04 hold or toggle: the wheel was toggled open; this press shuts it, and its release does the picking
            _wheelToggleShut = true; GetViewport().SetInputAsHandled(); return;
        }
        if (e.IsActionPressed(A(InputActions.PolarityRadial)) && Hud?.Picker != null && !Caster.IsCharging)
        {   // menus overhaul 12/11: a child opens the ring too (powers locked), so L1 + Triangle reaches the pack without a blade
            _pickerHand = SelectionHand;
            Hud.Picker.PowersLocked = !PowersAllowed;
            Hud.Picker.Open(_pickerHand);
        }
        // v5.7 (Oriid demo notes): while the wheel is open, hover a power and click: RMB / RT = right hand, LMB / LT = left hand
        if (pickerOpen && (e.IsActionPressed(A(InputActions.HandRight)) || e.IsActionPressed(A(InputActions.HandLeft))))
        {
            var hand = e.IsActionPressed(A(InputActions.HandRight)) ? Hand.Right : Hand.Left;
            var hov = Hud.Picker.Hovered;
            if (hov >= 0 && !Hud.Picker.PowersLocked)
            {
                var el = PolarityPicker.ElementAt(hov);
                if (PutPowerInHand(el, hand)) { Hud.Picker.NoteAssigned(hand, el); Remiris.Audio.AudioHooks.Play("polarity_select"); }
                else Post($"{Elements.Name(el)} is locked");
            }
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e.IsActionPressed(A(InputActions.ToggleHelp))) HelpVisible = !HelpVisible;
    }

    /// <summary>While the element wheel is open, mouse motion points at a wedge instead of turning the camera.
    /// Done in _Input so HUD controls can't swallow the motion first.</summary>
    public override void _Input(InputEvent e)
    {
        if (!Remiris.Coop.CoopInput.EventFor(Seat, e)) return;   // C1: the other seat's pad and keys
        if (e is InputEventJoypadButton jb && !jb.IsEcho())
        {
            if (jb.Pressed) _joyHeld.Add(jb.ButtonIndex); else _joyHeld.Remove(jb.ButtonIndex);
            if (InputDevice.NeedsRearm && (jb.Pressed || !jb.Pressed))
            {
                if (!jb.Pressed) _joyHeld.Remove(jb.ButtonIndex);
                GetViewport().SetInputAsHandled();
                return;
            }
            if (jb.Pressed)
            {
                if (jb.ButtonIndex == JoyButton.DpadLeft) _padLeft++;
                else if (jb.ButtonIndex == JoyButton.DpadRight) _padRight++;
                else if (jb.ButtonIndex == JoyButton.DpadUp) _padUp++;
            }
        }
        if (e is InputEventKey key && (key.Keycode == Key.Q || key.PhysicalKeycode == Key.Q) && !key.Echo)
            _qDown = key.Pressed;
        if (EatShoulderEvent(e) || EatPowerSquare(e)) { GetViewport().SetInputAsHandled(); return; }
        if (DismissF2F3(e)) { GetViewport().SetInputAsHandled(); return; }
        if (e is InputEventMouseMotion pm && Hud?.Picker != null && Hud.Picker.IsOpen)
        {
            Hud.Picker.Feed(pm.Relative);
            GetViewport().SetInputAsHandled();
        }
        else if (e is InputEventMouseMotion hm && Hud?.Hotkeys != null && Hud.Hotkeys.IsOpen)
        {
            Hud.Hotkeys.Feed(hm.Relative);
            GetViewport().SetInputAsHandled();
        }
    }

    public bool CanCapture => DisplayServer.GetName() != "headless" && System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--no-capture") < 0;
    bool CanCaptureNow => DisplayServer.GetName() != "headless";

    void ConsumeMenuChord()
    {
        if (Hud?.Picker != null && Hud.Picker.IsOpen) Hud.Picker.Close();
        _suppressWheelSelect = true;
        _stealthChord = true;
        _padChordLeft = 0f;
    }

    public void ToggleInventory()
    {
        Hud.Inventory.Toggle();
        Remiris.Audio.AudioHooks.Play(Hud.Inventory.IsOpen ? "ui_open" : "ui_close");
        if (Hud.Inventory.IsOpen) { if (Caster.IsCharging || Caster.ChargeBanked) Caster.CancelCharge(); Input.MouseMode = Input.MouseModeEnum.Visible; }
        else if (CanCapture) Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public void ToggleDebugMenu()
    {
        if (InventoryOpen) ToggleInventory();
        if (TuningOpen) TuningUi.Close();
        DebugUi.Toggle();
        if (DebugUi.IsOpen) { if (Caster.IsCharging || Caster.ChargeBanked) Caster.CancelCharge(); Input.MouseMode = Input.MouseModeEnum.Visible; }
        else if (CanCapture) Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    /// <summary>v6.2.6: F3 opens Tuning panel on the Powers tab (keyboard placeholder; remappable).</summary>
    public void ToggleTuningPowers()
    {
        if (TuningUi == null) return;
        if (TuningOpen && TuningUi.PowersMode) { TuningUi.Close(); if (CanCapture) Input.MouseMode = Input.MouseModeEnum.Captured; }
        else
        {
            if (InventoryOpen) ToggleInventory();
            if (DebugMenuOpen) DebugUi.Toggle();   // F3 closes F2
            if (Caster.IsCharging || Caster.ChargeBanked) Caster.CancelCharge();
            TuningUi.OpenPowers(); Input.MouseMode = Input.MouseModeEnum.Visible;
        }
    }

    /// <summary>v6.2.4 live Tuning panel (F2 button or Muster Yard pillar).</summary>
    public void ToggleTuning()
    {
        if (InventoryOpen) ToggleInventory();
        if (DebugMenuOpen) DebugUi.Toggle();
        if (TuningOpen) { TuningUi.Close(); if (CanCapture) Input.MouseMode = Input.MouseModeEnum.Captured; }
        else { if (Caster.IsCharging || Caster.ChargeBanked) Caster.CancelCharge(); TuningUi.Open(); Input.MouseMode = Input.MouseModeEnum.Visible; }
    }

    /// <summary>v5.1 settings panel (F4, or the F2 menu's Settings button).</summary>
    public void ToggleSettings()
    {
        if (InventoryOpen) ToggleInventory();
        if (DebugMenuOpen) DebugUi.Toggle();
        SettingsUi.Toggle();
        if (SettingsUi.IsOpen) { if (Caster.IsCharging || Caster.ChargeBanked) Caster.CancelCharge(); Input.MouseMode = Input.MouseModeEnum.Visible; }
        else if (CanCapture) Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    bool Held(string a) => Input.IsActionPressed(A(a));

    bool Pressed(string a)
    {
        bool now = Input.IsActionPressed(A(a));
        bool was = _prev.TryGetValue(a, out var p) && p;
        _prev[a] = now;
        return now && !was;
    }

    // ------------------------------------------------------------------ frame
    public string LastManagerNote { get; private set; } = "";

    /// <summary>Select, View, or F10. Polled, because the suite presses the action without an input event.</summary>
    void PollManager()
    {
        if (!Pressed(InputActions.Manager)) return;
        var own = GetParent()?.GetNodeOrNull<Remiris.Debugging.TestRoom>("TestRoom");
        var live = Remiris.Debugging.TestRoom.Live;
        var room = own != null && GodotObject.IsInstanceValid(own) && own.GetNodeOrNull("Shell") != null ? own
            : live != null && GodotObject.IsInstanceValid(live) ? live : own;
        var focus = GetViewport()?.GuiGetFocusOwner() as CanvasItem;
        bool typing = focus is LineEdit or TextEdit && focus.IsVisibleInTree();
        bool shell = room != null && GodotObject.IsInstanceValid(room) && room.GetNodeOrNull("Shell") != null;
        LastManagerNote = $"shell={shell} debug={DebugMenuOpen} settings={SettingsOpen} pause={PauseOpen} tune={TuningOpen} typing={typing}";
        if (!shell || DebugMenuOpen || SettingsOpen || PauseOpen || TuningOpen || typing) return;
        if (Remiris.Debugging.TestRoomPanel.IsOpen) room.Panel?.Close();
        else room.OpenPanel();
    }

    public override void _PhysicsProcess(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_PhysicsProcess(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Players, fc); }   // v9 perf pass: per-system meter
    void Timed_PhysicsProcess(double delta)
    {
        float d = (float)delta;
        if (IsSeat1)
        {   // once-per-world chores stay with seat 1 (C1)
            Remiris.Field.PowerFinishers.Tick(d);
        PollManager();
        InputDevice.TickRearm(_joyHeld.Count == 0);
        if (!Mathf.IsEqualApprox((float)Engine.TimeScale, DebugSettings.TimeScale) && !Remiris.Feedback.WorldFreeze.Active)
            Engine.TimeScale = DebugSettings.TimeScale;
        }
        LastMessageAge += d;

        if (_respawnTimer > 0f)
        {
            _respawnTimer -= d;
            if (_respawnTimer <= 0f) Respawn();
            return;
        }
        AquaBubble.Sync(this, !Health.IsDead && Embodied.Active && Embodied.Element == Polarity.Aqua);
        if (IsSeat1) Remiris.Story.DefeatRules.Tick(this);
        if (Downed) { DownedTick(d); MoveAndSlide(); return; }   // v10 job 5: on the ground until the companion's hand
        if (Health.IsDead) return;

        MaintainEmbodimentHands();
        bool menu = MenuOpen;
        bool station = StationEngaged;
        bool typing = GetViewport()?.GuiGetFocusOwner() is LineEdit or TextEdit;
        bool blocked = menu || station || PauseOpen || Remiris.Debugging.TestRoomPanel.IsOpen || typing || CutsceneLock || CoopTradeOpen;   // v9 co-op: the trade window holds the body
        bool hkWheel = Hud?.Hotkeys != null && Hud.Hotkeys.IsOpen;
        bool coopWheel = CoopWheelOpen;   // v9 co-op: the interaction wheel (PlayerControllerCoop.cs)
        bool talkRing = TalkRingOpen;   // v10 (12/09, RAM-14): the talk ring holds the triggers and face buttons
        bool wheel = (Hud?.Picker != null && Hud.Picker.IsOpen) || hkWheel || coopWheel || talkRing;
        WatchUi(blocked || wheel);

        // ---- right stick: camera look, or point the element wheel
        var look = Input.GetVector(A(InputActions.LookLeft), A(InputActions.LookRight), A(InputActions.LookUp), A(InputActions.LookDown));
        if (coopWheel) CoopWheelStick(look);
        else if (wheel && !talkRing) { if (look.LengthSquared() > 0.04f) { if (hkWheel) Hud.Hotkeys.Point(look); else Hud.Picker.Point(look); } }
        else if (CoopLook(blocked ? Vector2.Zero : look, d)) { }
        else if (!blocked && look != Vector2.Zero)
        {
            look = ShapeLook(look, d);   // v10 camera feel: response curve + a short ease-in (PlayerControllerLook.cs)
            RotateY(-look.X * Constants.JoyLookYawSpeed * GameOptions.StickSens * d);   // v5.6 controller sensitivity / invert Y (separate from the mouse)
            Cam.AddPitch(-look.Y * Constants.JoyLookPitchSpeed * GameOptions.StickSens * (GameOptions.InvertYPad ? -1f : 1f) * d);
        }
        else _lookShaped = Vector2.Zero;

        if (StaggerT > 0f) StaggerT -= d;
        if (StunT > 0f && !Grabbed) StunT -= d;
        if (BlinkT > 0f) BlinkT -= d;
        var visNode = GetNodeOrNull<Node3D>("Visual");
        if (visNode != null) visNode.Visible = true;
        bool stag = StaggerT > 0f || StunT > 0f || Grabbed || CutsceneLock;
        // Left Ctrl / RB is the context button. In combat only: tap = parry, hold = block.
        // Reversed by Oriid direct, Nov 14, 2026. Out of combat it does not quiet you. Crouch does.
        bool ctxHeld = Held(InputActions.Stealth), ctxPressed = Pressed(InputActions.Stealth);
        // v6 (t75u): the stealth key (RB / Left Ctrl) - a tap while a weapon or power charge is held cancels it at no cost
        // (and is consumed: no parry); a double tap out of combat toggles crouch.
        // v6.2.10: R1 + Triangle is embodiment. While that chord is held (and until R1 comes up) the stealth key
        // does not also parry, block, crouch or cancel — and the release does not carry a tap into the next action.
        // v6.2.11: R1 is sampled a few frames before Triangle can arrive. Hold the press in a short window so a
        // realistic chord (R1, then Triangle one physics frame later) does not parry, cancel, or start a block.
        // Keyboard Left Ctrl never enters this window.
        bool r1 = JoyDown(JoyButton.RightShoulder), l1 = JoyDown(JoyButton.LeftShoulder), yDown = JoyDown(JoyButton.Y);
        bool l3 = JoyDown(JoyButton.LeftStick), r3 = JoyDown(JoyButton.RightStick);
        bool r1Down = r1 && !_r1Was;
        _r1Was = r1;
        // L1+R1+L3 opens the debug menu. L1+R1+R3 opens tuning. Same calls as F2 and F3.
        // The stick click is consumed so it does not also sprint or lock on, and R1 does not parry.
        bool completeL = l1 && r1 && l3 && !r3;
        bool completeR = l1 && r1 && r3 && !l3;
        GripModTick(ref ctxPressed, ref ctxHeld, ref completeL, ref completeR);
        if (completeL && !_menuChordL && !typing && !DownMod) { ConsumeMenuChord(); ToggleDebugMenu(); }
        if (completeR && !_menuChordR && !typing && !DownMod) { ConsumeMenuChord(); ToggleTuningPowers(); }
        _menuChordL = completeL;
        _menuChordR = completeR;
        if (completeL || completeR) { _stealthChord = true; _padChordLeft = 0f; _lastStealthTap = -10f; }
        if (completeL) _ateL3 = true;
        if (completeR) _ateR3 = true;
        if (!l3) _ateL3 = false;
        if (!r3) _ateR3 = false;
        bool embChord = yDown && r1 && !l1 && !blocked && !completeL && !completeR && !DownMod && !_swallowR1;
        if (r1Down && !embChord && !blocked && !DownMod && !_swallowR1) _padChordLeft = Constants.PadChordWindowSeconds;
        if (embChord) { _stealthChord = true; _lastStealthTap = -10f; _padChordLeft = 0f; }
        if (!r1) _stealthChord = false;
        bool commitR1 = false;
        if (_padChordLeft > 0f)
        {
            if (!r1) { _padChordLeft = 0f; commitR1 = true; }   // released inside the window: still a tap
            else
            {
                _padChordLeft -= d;
                if (_padChordLeft <= 0f) commitR1 = true;       // held past the window with no Triangle
                else { ctxPressed = false; ctxHeld = false; }
            }
        }
        if (_stealthChord || DownMod || _swallowR1) { ctxPressed = false; ctxHeld = false; commitR1 = false; }
        if (commitR1 && !DownMod && !_swallowR1) ctxPressed = true;
        if (ctxPressed && !blocked && TryCancelCharge()) ctxPressed = false;
        else if (ctxPressed && !blocked) StealthDoubleTap();
        ContextTick(d, blocked, stag, ctxPressed && !Aiming, ctxHeld && !Aiming);
        // Reversed by Oriid direct, Nov 14, 2026. The stealth key no longer makes you quiet. Crouch does.
        StealthHeld = false;
        CrouchTick(d, blocked || stag || Saddle != null);
        bool pressL0 = Pressed(InputActions.HandLeft), pressR0 = Pressed(InputActions.HandRight);
        var moveRaw = Input.GetVector(A(InputActions.MoveLeft), A(InputActions.MoveRight), A(InputActions.MoveForward), A(InputActions.MoveBack));
        _moveStickLen = blocked || stag ? 0f : moveRaw.Length();   // combat overhaul: lock-on run (PlayerControllerFacing.LockRunning)
        DodgeTick(d, blocked || wheel || Saddle != null, stag, ref pressL0, ref pressR0, moveRaw);
        bool heldL0 = Held(InputActions.HandLeft) && !blocked;
        bool heldR0 = Held(InputActions.HandRight) && !blocked;
        PowerDualTick(blocked || wheel, ref pressL0, ref pressR0, ref heldL0, ref heldR0);
        var mi = new MoveInput
        {
            Move = blocked || stag || coopWheel && CoopWheelOnMove ? Vector2.Zero : Input.GetVector(A(InputActions.MoveLeft), A(InputActions.MoveRight), A(InputActions.MoveForward), A(InputActions.MoveBack)),
            JumpPressed = Pressed(InputActions.Jump) && !blocked && !stag && !talkRing,
            JumpHeld = Held(InputActions.Jump) && !blocked,
            Sprint = HoldToggle.Resolve(InputActions.Sprint, AccessOptions.ToggleSprint, Pressed(InputActions.Sprint), Held(InputActions.Sprint),
                         stop: blocked || stag || Input.GetVector(A(InputActions.MoveLeft), A(InputActions.MoveRight), A(InputActions.MoveForward), A(InputActions.MoveBack)) == Vector2.Zero) && !_ateL3 && !completeL,
            Walk = false,
            Duck = _crouchLatched,
            Prone = _prone,
        };
        if (mi.JumpPressed) FeelTrace.Input("jump");

        ApplyNoclip();
        if (DebugSettings.Noclip) Fly(d, mi);
        else
        {
            Movement.SpeedMultiplier = AfflictionSpeedMult * HoldSpeedMult * Embodied.SpeedMult * Combat.Profile.MobilityMult * Temperature.SpeedMult * (ChildMode ? StealthTuning.ChildSpeedMult : 1f)
                * (ChildMode && IsBlocking ? StealthTuning.BlockMoveMult : 1f) * (CorruptedT > 0f ? StealthTuning.CorruptedSlowMult : 1f) * Remiris.World.Ground.PlayerSpeedAt(GlobalPosition);   // v6 mud
            Movement.SpeedMultiplier *= Remiris.Characters.PlayerBuild.SpeedOf(this); Movement.DodgeMultiplier = Remiris.Characters.PlayerBuild.DodgeOf(this);   // 12/29: the body's weight
            // v5.7 Defense: forward x0.90, backward / sideways x1.20 (Constants)
            Movement.DirectionalSpeed = InCombat && Combat.Guard == Guard.Defense
                ? v => v.Y < -0.2f && Mathf.Abs(v.Y) >= Mathf.Abs(v.X) ? Constants.DefenseForwardMult : v.LengthSquared() > 0.01f ? Constants.DefenseBackSideMult : 1f
                : null;
            Movement.JumpMultiplier = Embodied.JumpMult * (ChildMode ? StealthTuning.ChildJumpMult : 1f);
            Movement.SprintAllowed = !(ChildMode && IsBlocking);
            Movement.UnlimitedWallRun = Embodied.UnlimitedWallRun;
            Movement.VerticalWallRun = Embodied.VerticalWallRun;
            Movement.NoWallSpeedLoss = Embodied.NoWallSpeedLoss;
            if (Saddle != null) Saddle(d, mi);   // 12/31: the hover bike carries the body (Levels/HoverBike.cs)
            else if (!TraverseStep(d, mi)) Movement.Tick(d, mi);   // traversal lane 12/10: ledges, ropes, swings first
            SampleMotion(d);
            CrouchAfterMove();
            bool air = !IsOnFloor();
            if (_wasAirborne && !air && _airTime > 0.45f && !Movement.IsCrouching) _landNoise = 0.3f;   // a heavy landing is loud
            _airTime = air ? _airTime + d : 0f;
            _wasAirborne = air;
            PushProps(d);
            if (Embodied.SprintBarge && Movement.IsSprinting) Barge();
        }
        foreach (var k in _bargeCooldown.Keys.ToList()) { _bargeCooldown[k] -= d; if (_bargeCooldown[k] <= 0f) _bargeCooldown.Remove(k); }

        if (blocked) { foreach (var a in GatedWhileMenu) _prev[a] = Held(a); _queuedSteps.Clear(); _eventPressSeen.Clear(); }   // swallow presses; no attacks/casts (W2D1-03)

        // ---- v5.1 lock-on (T / RB): toggle; soft-turn the view toward the target while locked
        _landNoise -= d;
        if (_ateR3) _prev[InputActions.LockOn] = true;
        if (Pressed(InputActions.LockOn) && !blocked && !_ateR3)   // v6 (t75u): R3 / T
        {
            bool was = Lock.Locked;
            bool on = Lock.Toggle();   // v5.7: the kid can lock on too (same scheme)
            Post(on ? $"Locked on {Lock.Target.Name}" : was ? "Lock released" : "No target in view to lock");
            if (!on && !was) RecenterCamera();   // overhaul: nothing to lock = the camera swings behind the fighter (no lock on empty space)
            if (was && !on) SimpleLockReleased();
            _lockByHold = on && !Remiris.Core.CombatAssists.IsToggle("lock_on");
        }
        if (_lockByHold && (!Held(InputActions.LockOn) || !Lock.Locked))
        {   // 12/04 hold or toggle: in hold mode the lock lasts while the input is held
            _lockByHold = false;
            if (Lock.Locked) { Lock.Release("let go"); Post("Lock released"); SimpleLockReleased(); }
        }
        bool aquaHeld = Caster != null && (
            (Held(InputActions.HandLeft) && Caster.CastPower(Hand.Left) == Polarity.Aqua)
            || (Held(InputActions.HandRight) && Caster.CastPower(Hand.Right) == Polarity.Aqua));
        Lock.PreferAllies = aquaHeld;
        Lock.NpcMagnet = LiveTuning.Get("aqua.npc_magnet", Constants.AquaNpcMagnet);
        Lock.MagneticOnly = Caster != null && Held(InputActions.HandLeft) && Held(InputActions.HandRight)
            && (Caster.CastPower(Hand.Left) == Polarity.Electrostatic || Caster.CastPower(Hand.Right) == Polarity.Electrostatic);
        Lock.Tick(d);
        LockSwitchTick(d, blocked || wheel);
        SimpleControlsTick(d, blocked || wheel);
        if (Lock.Locked && !menu && !wheel && !DebugSettings.Noclip) SoftFace(Lock.Target, d);

        // ---- element selection (always the primary hand in v5.1; Alt + wheel picks for the secondary)
        var selHand = SelectionHand;
        int nextSteps = TakeSteps(InputActions.PairNext), prevSteps = TakeSteps(InputActions.PairPrev);   // v5.7: wheel ticks arrive as events
        if (!wheel && !blocked && PowersAllowed) { for (int i = 0; i < nextSteps; i++) Caster.CyclePair(+1, selHand); for (int i = 0; i < prevSteps; i++) Caster.CyclePair(-1, selHand); }
        PollPadWheel(blocked, hkWheel);
        if (Pressed(InputActions.PolaritySide) && !blocked)
        {
            if (PowersAllowed) Caster.SwapHands(); else ChildRefuse();
            if (_padDown > 0) PadCycleReversed = !PadCycleReversed;   // v6.2.10: D-pad down also reverses left/right until pressed again
        }
        _padDown = 0;

        if (blocked || wheel || Grabbed || CutsceneLock)
        {
            Caster?.AbortCast();
            _handSuppressed[0] = Input.IsActionPressed(A(InputActions.HandLeft));
            _handSuppressed[1] = Input.IsActionPressed(A(InputActions.HandRight));
        }
        // ---- the two hands (v5.7: each trigger drives whatever its slot holds - PlayerControllerV57.HandsTick)
        bool castL = false, castR = false;
        HandsTick(d, blocked || wheel, pressL0 && !blocked && !wheel, pressR0 && !blocked && !wheel, heldL0 && !wheel, heldR0 && !wheel, ctxPressed, ref castL, ref castR);
        StylesTick(d, blocked || wheel);   // combat overhaul: the Strike button and the kit
        Combat.Tick(d);
        Caster.Tick(d, castL, castR);
        bool falling = Velocity.Y < 0f && !IsOnFloor();
        float hoverG = Caster.Hovering ? Constants.DawnlightHoverGravity : 1f;
        Movement.GravityMultiplier = Caster.OperatorGravityMult * Embodied.GravityMult(falling) * hoverG * Remiris.World.Ground.GravityScale;   // v9 M5: moon prison
        if (Caster.HoverLatched && (Input.IsActionJustPressed(A(InputActions.Dodge)) || Input.IsActionJustPressed(A(InputActions.Duck)) || Movement.IsCrouching))
            Caster.EndHover();   // playtest 12/10: a toggled hover drops on Circle / crouch
        if (Caster.Hovering && !IsOnFloor())
        {
            var stick = Input.GetVector(A(InputActions.MoveLeft), A(InputActions.MoveRight), A(InputActions.MoveForward), A(InputActions.MoveBack));
            var wish = GlobalBasis * new Vector3(stick.X, 0f, stick.Y);
            wish.Y = 0f;
            if (wish.LengthSquared() > 0.04f) wish = wish.Normalized() * Constants.DawnlightGlideSpeed;
            else wish = Vector3.Zero;
            Velocity = new Vector3(wish.X, Mathf.Max(Velocity.Y, -Constants.DawnlightHoverSink), wish.Z);
        }

        HealPadTick(blocked);
        bool usePressed = Pressed(InputActions.Use) && !AteUse;
        AteUse = false;
        if (usePressed && DownMod)
        {
            ReloadChords++;
            Post(Energy.InstallMagazine()
                ? $"Installed fresh {Elements.Name(Energy.MagazinePolarity)} magazine ({Energy.SpareMagazines} spare)"
                : Energy.LastFail is { Length: > 0 } f ? f : "No magazine");
            usePressed = false;
        }
        if (usePressed && !blocked && !CutsceneLock && !Grabbed && (PromptPickup != null || BladePrompt != "" || (ChildMode && !PowersAllowed))) TryPickUp();   // v5.7: E picks up rocks for everyone; no magazines as a child
        else if (usePressed && !blocked)
            Post(Energy.InstallMagazine() ? $"Installed fresh {Elements.Name(Energy.MagazinePolarity)} magazine ({Energy.SpareMagazines} spare)" : Energy.LastFail);
        // L1 + Triangle is handled on the button event (above) so it cannot also confirm a wheel wedge.
        bool embPressed = (Pressed(InputActions.Embodied) && !blocked && !wheel) || (embChord && !_embChord);
        bool embHeld = (Held(InputActions.Embodied) && !blocked && !wheel) || embChord;
        EmbodiedInput(embPressed, embHeld);
        _embChord = embChord;
        MaintainEmbodimentHands();
        ChildTickV55(d, menu, stag);
        if (Pressed(InputActions.TuningPowers)) { ToggleTuningPowers(); }
        if (Pressed(InputActions.Debug)) { DebugSettings.DebugHud = !DebugSettings.DebugHud; Post($"Debug HUD {(DebugSettings.DebugHud ? "ON" : "OFF")} (F9)"); }   // v6.2.6: F9 = debug HUD (F3 = Powers tuning)
        if (Pressed(InputActions.DebugGodmode))
        {
            var focus = GetViewport()?.GuiGetFocusOwner();
            bool text = focus is LineEdit or TextEdit;
            if (!text && !InventoryOpen && !SettingsOpen && !PauseOpen && !TuningOpen)
                DebugUi?.ToggleGodmode();
        }

        FacingTick(d);   // v9 feel: the model's own facing (free look / follow look)
        if (IsOnFloor() && !DebugSettings.Noclip && GlobalPosition.Y >= -30f)
        {
            _lastFloorPos = GlobalPosition + Vector3.Up * 0.05f; _lastFloorYaw = Rotation.Y; _haveFloor = true;
            if ((_safeFloorT -= d) <= 0f)
            {   // a spot from a moment ago (not the lip the body is about to step off): where a fall far from the return point comes back to
                _safeFloorT = Constants.SafeFloorSampleSeconds;
                _safeFloorOld = _safeFloorNew.HasValue ? _safeFloorNew : (_lastFloorPos, _lastFloorYaw);
                _safeFloorNew = (_lastFloorPos, _lastFloorYaw);
            }
        }
        if (GlobalPosition.Y < -30f && !DebugSettings.Noclip)
        {   // 12/16: say where the body left the ground (the run log, for a hole in a floor) before putting it back
            FellOut++;
            LastFellFrom = _haveFloor ? _lastFloorPos : GlobalPosition;
            Remiris.Diagnostics.FlightRecorder.Note("player", $"fell out of the world at {GlobalPosition.Snapped(0.1f)}; last floor stood on {LastFellFrom.Snapped(0.1f)}; return point {_spawnPos.Snapped(0.1f)}", flush: true);
            // a fall a long way from the return point (off an arena 600 m from the plaza, say) comes back to where the body
            // stood a moment before, so the fight it fell out of can still be finished; a fall near it uses the return point
            if (_safeFloorOld is { } safe && Flat(safe.At - _spawnPos) > Constants.FallBackToFloorBeyond && GroundUnder(safe.At))
            {
                FallsBackToFloor++;
                var keep = (_spawnPos, _spawnYaw);
                _spawnPos = safe.At; _spawnYaw = safe.Yaw;
                Respawn();
                (_spawnPos, _spawnYaw) = keep;
            }
            else Respawn();
        }
    }

    public Vector3 MotionPosition => GlobalPosition;
    public Vector3 MotionVelocity => Velocity;
    public Vector3 MotionAcceleration { get; private set; }
    Vector3 _motionPrevVel;
    int _motionTeleport = -1;

    void SampleMotion(float d)
    {
        int tel = Movement.TeleportCount;
        if (tel != _motionTeleport)
        {
            _motionTeleport = tel;
            _motionPrevVel = Velocity;
            MotionAcceleration = Vector3.Zero;
            return;
        }
        MotionAcceleration = d > 0.00001f ? (Velocity - _motionPrevVel) / d : Vector3.Zero;
        _motionPrevVel = Velocity;
    }

    void CyclePowerDualPad(int left, int right)
    {
        for (int i = 0; i < right; i++) Caster.CyclePair(PadCycleSign, Hand.Right);
        for (int i = 0; i < left; i++) Caster.CyclePair(-PadCycleSign, Hand.Left);
    }

    void CycleEmbodimentPad(int left, int right)
    {
        for (int i = 0; i < right; i++) CycleEmbodiment(+1);
        for (int i = 0; i < left; i++) CycleEmbodiment(-1);
    }

    void CycleEmbodiment(int dir)
    {
        var order = Elements.WheelOrder;
        int i = Elements.WheelIndex(Embodied.Element);
        if (i < 0) i = 0;
        for (int n = 0; n < order.Length; n++)
        {
            i = (i + dir + order.Length) % order.Length;
            var p = order[i];
            if (!Caster.Unlocked.Contains(p) || p == Embodied.Element) continue;
            Embodied.SwapTo(p, 0f);
            MaintainEmbodimentHands();
            Post($"Embodied {Elements.Name(p)}");
            return;
        }
    }

    bool DismissF2F3(InputEvent e)
    {
        bool f2 = DebugMenuOpen;
        bool f3 = TuningOpen;
        if (!f2 && !f3) return false;
        bool circle = PadMap.IsMenuBack(e);
        bool esc = e.IsActionPressed(A(InputActions.ReleaseMouse));
        bool cancel = e.IsActionPressed(A("ui_cancel"));
        if (circle || esc || cancel)
        {
            if ((f3 && TuningUi.HandleBack()) || (f2 && DebugUi.CloseFrontPopup())) return true;
            CloseF2F3();
            return true;
        }
        if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
        {
            if ((f2 && DebugUi.ContainsScreenPoint(mb.Position)) || (f3 && TuningUi.ContainsScreenPoint(mb.Position))) return false;
            CloseF2F3();
            return true;
        }
        return false;
    }

    void CloseF2F3()
    {
        if (TuningOpen) TuningUi.Close();
        if (DebugMenuOpen) DebugUi.Toggle();
        GetViewport()?.GuiReleaseFocus();
        if (CanCapture) Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    void PollPadWheel(bool blocked, bool hkWheel)
    {
        int left = _padLeft, right = _padRight, up = _padUp;
        _padLeft = _padRight = _padUp = 0;
        if (blocked) return;
        if (up > 0 && !DownMod) TryStartHeal();
        // The hotkey wheel still steps its highlight. The power wheel does not: D-pad left changes the left
        // hand's power and D-pad right the right hand's, the same as when the wheel is closed.
        if (hkWheel && Hud?.Hotkeys != null)
        {
            for (int i = 0; i < right; i++) Hud.Hotkeys.Step(PadCycleSign);
            for (int i = 0; i < left; i++) Hud.Hotkeys.Step(-PadCycleSign);
            return;
        }
        if (Hud?.Picker != null && Hud.Picker.IsOpen)
        {
            if (!PowersAllowed || (left == 0 && right == 0)) return;
            if (Embodied.Active) { CycleEmbodimentPad(left, right); return; }
            if (Caster.PowerDualActive) { CyclePowerDualPad(left, right); return; }
            int wheelStep = PadCycleSign;
            for (int i = 0; i < left; i++) Caster.CyclePair(wheelStep, Hand.Left);
            for (int i = 0; i < right; i++) Caster.CyclePair(wheelStep, Hand.Right);
            return;
        }
        if (!PowersAllowed || (left == 0 && right == 0)) return;
        if (Embodied.Active) { CycleEmbodimentPad(left, right); return; }
        if (Caster.PowerDualActive) { CyclePowerDualPad(left, right); return; }
        int step = PadCycleSign;
        for (int i = 0; i < left; i++) Caster.CyclePair(step, Hand.Left);
        for (int i = 0; i < right; i++) Caster.CyclePair(step, Hand.Right);
    }

    /// <summary>
    /// D-pad up uses the existing spare-magazine install (the reload half of Use). It does not pick up, and it is not R1.
    /// </summary>
    void UseMagazineFromPad(int presses)
    {
        if (ChildMode && !PowersAllowed) return;
        for (int i = 0; i < presses; i++)
            Post(Energy.InstallMagazine()
                ? $"Installed fresh {Elements.Name(Energy.MagazinePolarity)} magazine ({Energy.SpareMagazines} spare)"
                : Energy.LastFail);
    }

    void WatchUi(bool open)
    {
        if (_uiWas && !open) ReleaseLatchedInputs();
        _uiWas = open;
    }

    /// <summary>Drop held casts and swallow the press edge so leaving a menu does not fire whatever was held underneath it.</summary>
    public void ReleaseLatchedInputs()
    {
        if (Caster != null && (Caster.IsCharging || Caster.ChargeBanked)) Caster.CancelCharge();
        // Casts start from the held trigger, not the press edge. Swallowing the edge still left a held hand charging
        // the moment a menu or tuning station closed. Keep those hands quiet until the trigger actually comes up.
        _handSuppressed[0] = Input.IsActionPressed(A(InputActions.HandLeft));
        _handSuppressed[1] = Input.IsActionPressed(A(InputActions.HandRight));
        foreach (var a in GatedWhileMenu) _prev[a] = Input.IsActionPressed(A(a));
        _queuedSteps.Clear(); _eventPressSeen.Clear();
        _padLeft = _padRight = _padDown = _padUp = 0;
    }

    void Refuse(string why) { BlockedActions++; Post(why); }

    /// <summary>v5.1 Embodiment modes (GameSettings.EmbodiedMode):
    ///   Toggle (default) - press to embody (10 s max), press again to end it early (no refund).
    ///   Hold             - embodied while the button is held (still 10 s max); release ends it.
    ///   Release-slow     - like Hold, but on release the buff lingers 1 s, fading, then ends.</summary>
    void EmbodiedInput(bool pressed, bool held)
    {
        var mode = Remiris.Core.GameSettings.EmbodiedMode;
        if (pressed && ChildMode && !PowersAllowed) { if (!Grabbed) ChildRefuse(); return; }   // v5.7: F / D-pad right; mid-grab it is the skill check   // v5.6: LB = stealth hold for the kid (no refusal); mid-grab LB/F = the skill check   // v5.4: F while grabbed = the skill check (director); v5.5.1: no held breath
        if (pressed)
        {
            if (Embodied.Active && mode == Remiris.Core.ActivationMode.Toggle) { EndEmbodied(); return; }
            if (!Embodied.Active) _embHeldActivation = ActivateEmbodied() && mode != Remiris.Core.ActivationMode.Toggle;
        }
        if (_embHeldActivation && !held)
        {
            _embHeldActivation = false;
            if (!Embodied.Active) return;
            if (mode == Remiris.Core.ActivationMode.Hold) { Embodied.Deactivate(); Post("Embodied released"); }
            else if (mode == Remiris.Core.ActivationMode.ReleaseSlow) { Embodied.BeginLinger(Constants.EmbodiedReleaseLinger); Post($"Embodied fading ({Constants.EmbodiedReleaseLinger:0} s)"); }
        }
        if (!Embodied.Active) _embHeldActivation = false;
    }

    public void EndEmbodied()
    {
        if (!Embodied.Active) return;
        Embodied.Deactivate();
        EmbodiedEndedEarly++;
        Post("Embodied ended early");
    }

    /// <summary>Turn the body (yaw) and camera (pitch) toward a target at LockTurnRate (soft lock; mouse still adds).</summary>
    void SoftFace(Node3D t, float d)
    {
        var dir = LockOn.AimPoint(t) - Cam.Camera.GlobalPosition;
        if (dir.LengthSquared() < 0.01f) return;
        dir = dir.Normalized();
        // v9 co-op QA: steer the heading along the player-to-target line (the camera's shoulder offset put it ~30 deg off
        // at blade range, so narrow weave arcs whiffed); the camera line still sets the pitch
        var flat = LockOn.AimPoint(t) - GlobalPosition; flat.Y = 0f;
        float yaw = flat.LengthSquared() > 0.01f ? Mathf.Atan2(-flat.X, -flat.Z) : Mathf.Atan2(-dir.X, -dir.Z);
        float dy = Mathf.Wrap(yaw - Rotation.Y, -Mathf.Pi, Mathf.Pi);
        float magnet = LiveTuning.LockMagnet;
        // v10 camera feel (Oriid 12/11: "I should be able to just put my arm up and heal ... It shouldn't change my camera
        // angle"): while water is held the lock never steers the view; the heal picks its ally on its own.
        if (Lock.PreferAllies) { LockHeldStill++; return; }
        float step = Constants.LockTurnRate * magnet * d;   // v6 magnet (PROTOTYPE strength): the fastest the view may turn
        // v10 camera feel: ease toward the target (fast when far, gentle at the end) instead of a fixed-speed turn and a
        // hard stop, which read as a snap at 60 steps a second
        float ease = 1f - Mathf.Exp(-Constants.LockEase * magnet * d);
        RotateY(Mathf.Clamp(dy * ease, -step, step));
        float pitch = LockPitch(Mathf.Asin(Mathf.Clamp(dir.Y, -1f, 1f)));   // camera lane 12/16: kept inside a level band
        Cam.AddPitch(Mathf.Clamp((pitch - Cam.Pitch) * ease, -step, step));
    }

    void FaceNow(Node3D t, float fraction = 1f)
    {
        var to = t.GlobalPosition - GlobalPosition; to.Y = 0f;
        if (to.LengthSquared() < 0.01f) return;
        float want = Mathf.Atan2(-to.X, -to.Z);
        Rotation = new Vector3(0, fraction >= 1f ? want : Mathf.LerpAngle(Rotation.Y, want, fraction), 0);
        ForceUpdateTransform();
    }
    /// <summary>v5.7: lock-on tracking fraction for the current grip (unskilled dual wield tracks worse).</summary>
    public float SwingTracking => DualWielding ? Remiris.Skills.Skills.DualTracking : 1f;   // v6: Dual Wield skill level raises it (level 0 = v5.7)

    public bool ActivateEmbodied(Hand hand = Hand.Right)
    {
        var el = Caster.Selected;   // v5.1: the primary hand's power sets the aura
        bool ok = Embodied.TryActivate(Energy, el);
        Post(ok ? $"Embodied {Embodied.BuffName} for {Embodied.Duration:0}s" : $"Embodied unavailable ({(Energy.LastFail is { Length: > 0 } f ? f : "need " + LiveTuning.EmbodiedEnergyCost + " energy")})");
        if (ok) BeginEmbodimentHands();
        return ok;
    }

    bool _embCastGate;

    void BeginEmbodimentHands()
    {
        if (Caster == null || _embCastGate) return;
        _embCastGate = true;
        Caster.ApplyEmbodiment(Embodied.Element, end: false);
        Post($"Only {Elements.Name(Embodied.Element)} can cast");
    }

    void EndEmbodimentHands()
    {
        if (Caster == null || !_embCastGate) return;
        _embCastGate = false;
        Caster.ApplyEmbodiment(null, end: true);
        _handSuppressed[0] = Held(InputActions.HandLeft);
        _handSuppressed[1] = Held(InputActions.HandRight);
    }

    void MaintainEmbodimentHands()
    {
        if (Embodied == null || Caster == null || !Embodied.Active) return;
        if (!_embCastGate || Caster.EmbodimentLock != Embodied.Element)
        {
            _embCastGate = true;
            Caster.ApplyEmbodiment(Embodied.Element, end: false);
        }
    }

    public void DebugRefill()
    {
        Energy.DebugRefill(); Stamina.Refill(); Health.Heal(Health.MaxHealth); Temperature.Set(Constants.BodyTempNeutral);
        Post("Debug: refilled health, stamina, energy, magazines");
    }

    static readonly string[] GatedWhileMenu = { InputActions.HandLeft, InputActions.HandRight, InputActions.Dodge, InputActions.Duck, InputActions.Use, InputActions.Embodied,
        InputActions.PairNext, InputActions.PairPrev, InputActions.PolaritySide, InputActions.LockOn, InputActions.Jump };

    // ------------------------------------------------------------------ Kinetic barge / Gravitational push
    /// <summary>Props the player walks into get shoved (PlayerPushForce, x4 heavy under Draw/Gravitational Embodied).</summary>
    void PushProps(float d)
    {
        for (int i = 0; i < GetSlideCollisionCount(); i++)
        {
            using var col = GetSlideCollision(i);
            if (col.GetCollider() is not RigidBody3D rb || rb.Freeze) continue;
            var n = -col.GetNormal(); n.Y = 0f;
            if (n.LengthSquared() < 0.01f) continue;
            float imp = LiveTuning.PlayerPushForce * Embodied.PushMult * d;
            rb.Sleeping = false;
            rb.ApplyImpulse(n.Normalized() * imp, col.GetPosition() - rb.GlobalPosition);
            PushImpulseTotal += imp;
        }
    }

    /// <summary>Hoarfrost (Kinetic) Embodied: sprinting barges dummies and props aside.</summary>
    void Barge()
    {
        var fwd = -GlobalBasis.Z; fwd.Y = 0f; fwd = fwd.Normalized();
        using var q = new PhysicsShapeQueryParameters3D
        {
            Shape = new SphereShape3D { Radius = LiveTuning.SprintBargeRadius },
            Transform = new Transform3D(Basis.Identity, GlobalPosition + Vector3.Up + fwd * 0.6f),
            CollideWithBodies = true,
        };
        q.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
        foreach (var hit in GetWorld3D().DirectSpaceState.IntersectShape(q, 16))
        {
            if (hit["collider"].AsGodotObject() is not RigidBody3D rb || rb.Freeze) continue;
            if (_bargeCooldown.ContainsKey(rb.GetInstanceId())) continue;
            var to = rb.GlobalPosition - GlobalPosition; to.Y = 0f;
            var side = to - fwd * to.Dot(fwd);
            if (side.LengthSquared() < 0.01f) side = GlobalBasis.X;
            var dir = (side.Normalized() + fwd * 0.5f).Normalized() + Vector3.Up * 0.2f;
            rb.Sleeping = false;
            rb.ApplyCentralImpulse(dir * LiveTuning.SprintBargeSpeed * rb.Mass);
            _bargeCooldown[rb.GetInstanceId()] = 0.6f;
            BargeCount++;
        }
    }

    // ------------------------------------------------------------------ noclip (F2)
    void ApplyNoclip()
    {
        if (DebugSettings.Noclip == _noclipApplied) return;
        _noclipApplied = DebugSettings.Noclip;
        CollisionLayer = _noclipApplied ? 0 : _layer;
        CollisionMask = _noclipApplied ? 0 : _mask;
        Velocity = Vector3.Zero;
    }

    void Fly(float d, MoveInput mi)
    {
        var basis = Cam.Camera.GlobalBasis;
        var dir = basis * new Vector3(mi.Move.X, 0f, mi.Move.Y);
        if (Held(InputActions.Jump)) dir += Vector3.Up;
        if (mi.Duck) dir += Vector3.Down;
        if (dir.LengthSquared() > 1f) dir = dir.Normalized();
        GlobalPosition += dir * Constants.NoclipSpeed * (mi.Sprint ? 2.5f : 1f) * d;
        Velocity = Vector3.Zero;
    }

    public void Respawn()
    {
        EndPowerDual();
        Caster?.AbortCast();
        _handSuppressed[0] = Input.IsActionPressed(A(InputActions.HandLeft));
        _handSuppressed[1] = Input.IsActionPressed(A(InputActions.HandRight));
        Health.Revive();
        UnStone();
        RescueReturnPoint();
        Movement.Teleport(_spawnPos, _spawnYaw, cause: "respawn");
        Cam.SetPitch(0f);
        Lock?.Release("respawn");
        _respawnTimer = -1f;
    }

    public void TeleportTo(Vector3 feet, float yaw)
    {
        EndPowerDual();
        Movement.Teleport(feet, yaw, cause: "checkpoint");
        Cam.SetPitch(0f);
    }

    /// <summary>Where a fall or a test-room recovery puts the body. Does not touch powers or debug cheats.</summary>
    public void SetReturnPoint(Vector3 feet, float yaw) { _spawnPos = feet; _spawnYaw = yaw; }
    /// <summary>Where the next respawn puts the body.</summary>
    public Vector3 ReturnPoint => _spawnPos;
    public float ReturnYaw => _spawnYaw;
    /// <summary>Times a respawn found no ground under the return point and used the last floor stood on instead.</summary>
    public int ReturnPointRescues { get; private set; }
    Vector3 _lastFloorPos; float _lastFloorYaw; bool _haveFloor;
    (Vector3 At, float Yaw)? _safeFloorNew, _safeFloorOld; float _safeFloorT;
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    /// <summary>Times a fall came back to the floor stood on a moment before it (the return point was far away).</summary>
    public int FallsBackToFloor { get; private set; }
    /// <summary>Times the fall line (30 m under the world's zero) caught the body, and where it last stood before the last one.</summary>
    public int FellOut { get; private set; }
    public Vector3 LastFellFrom { get; private set; }

    /// <summary>12/16 playtest bots: a return point can outlive its place (a labyrinth's room entry after the labyrinth is
    /// taken down). A respawn there dropped the body into nothing, the fall line respawned it again, and so on for good.
    /// So before a respawn: no ground under the return point, and ground under the last floor stood on -> go there.</summary>
    void RescueReturnPoint()
    {
        if (!_haveFloor || !IsInsideTree() || GetWorld3D() == null) return;
        if (GroundUnder(_spawnPos) || !GroundUnder(_lastFloorPos)) return;
        Remiris.Diagnostics.FlightRecorder.Note("player", $"return point {_spawnPos.Snapped(0.1f)} has no ground under it; using the last floor stood on {_lastFloorPos.Snapped(0.1f)}", flush: true);
        _spawnPos = _lastFloorPos; _spawnYaw = _lastFloorYaw;
        ReturnPointRescues++;
    }

    /// <summary>Something to stand on within Constants.ReturnPointGroundDepth below this point.</summary>
    public bool GroundUnder(Vector3 feet)
    {
        var space = GetWorld3D()?.DirectSpaceState;
        if (space == null) return true;
        using var q = PhysicsRayQueryParameters3D.Create(feet + Vector3.Up * 1.0f, feet + Vector3.Down * Constants.ReturnPointGroundDepth);
        q.Exclude = new Godot.Collections.Array<Rid> { GetRid() };
        q.CollisionMask = CollisionMask != 0 ? CollisionMask : _mask;
        return space.IntersectRay(q).Count > 0;
    }

    /// <summary>v5.2 Prologue restart: revive, full health, put down at a checkpoint.</summary>
    public void RespawnAt(Vector3 feet, float yaw)
    {
        StaggerT = 0f; BlinkT = 0f; StunT = 0f; Grabbed = false;
        if (Health.IsDead) Health.Revive();
        UnStone();
        Health.Heal(Health.MaxHealth);
        _respawnTimer = -1f;
        Velocity = Vector3.Zero;
        Movement.Teleport(feet, yaw, cause: "respawn");
        Cam.SetPitch(0f);
        Lock?.Release("respawn");
    }

    /// <summary>Standing head for spells and teleport aim. Crouch and the child body use a lower point. Not a tracked VR headset.</summary>
    public override void _EnterTree()
    {
        if (Cam != null && IsSeat1) Remiris.Coop.PlayerSlots.AttachLocal(this, Cam.Camera, Hud);
        Remiris.Coop.PlayableRoster.Register(this);
        base._EnterTree();
    }

    public override void _ExitTree()
    {
        Remiris.Coop.PlayerSlots.ClearLocal(this);
        Remiris.Coop.PlayableRoster.Unregister(this);
        base._ExitTree();
    }

    Vector3 HeadAimAnchor()
    {
        bool low = Movement != null && (Movement.IsCrouching || Movement.IsProne);
        float h;
        if (low)
            h = Mathf.Max(0.35f, SensePoint.Y - GlobalPosition.Y);
        else if (ChildMode)
            h = Mathf.Clamp(Remiris.AI.StealthTuning.ChildCamHeight * 0.92f, 0.7f, Movement.CapHeight * 0.92f);
        else
            h = Cam != null && Cam.RigHeight > 0.5f ? Cam.RigHeight : Constants.CapsuleHeight * 0.85f;
        return GlobalPosition + Vector3.Up * h;
    }

    /// <summary>Point body yaw + camera pitch so the screen-center ray passes through a world point (used by tests/screenshots).</summary>
    public void AimAt(Vector3 p)
    {
        for (int i = 0; i < 4; i++)
        {
            var camPos = Cam.Camera.GlobalPosition;
            var dir = (p - camPos).Normalized();
            float yaw = Mathf.Atan2(-dir.X, -dir.Z);
            Rotation = new Vector3(0, yaw, 0);
            float pitch = Mathf.Asin(Mathf.Clamp(dir.Y, -1f, 1f));
            Cam.SetPitch(pitch);
            ForceUpdateTransform();
            Cam.Camera.ForceUpdateTransform();
        }
    }

    /// <summary>Playtest 12/10 (Oriid): an air jump pushes gravity down out of the feet. A ring presses down under the soles,
    /// chevrons point at the ground and a little dust falls, so the jump reads as repulsion and not a hop on nothing.</summary>
    public int AirJumpPulses { get; private set; }
    void AirJumpFx()
    {
        AirJumpPulses++;
        var world = GetParent();
        if (world == null || !IsInsideTree()) return;
        var col = Remiris.Shared.PolarityVisuals.Color(Polarity.Resonant);
        var feet = GlobalPosition + Vector3.Down * 0.05f;
        var ring = Remiris.Field.PolarityFx.Ring(world, feet, col, 1.1f, 0.35f);
        var ring2 = Remiris.Field.PolarityFx.Ring(world, feet + Vector3.Down * 0.35f, col, 0.7f, 0.45f);
        Remiris.Field.PolarityFx.Chevrons(world, feet + Vector3.Down * 0.25f, Vector3.Down, col, 3, 0.3f);
        var dust = Remiris.Field.PolarityFx.Pulse(world, feet, 0.6f);
        dust.AddChild(Remiris.Field.PolarityFx.Particles(col.Lightened(0.3f), 18, 0.5f, 3.5f, Vector3.Down * 5f, 0.06f));
    }
}
