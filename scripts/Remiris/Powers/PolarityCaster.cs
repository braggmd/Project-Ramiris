using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Characters;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Field;

public enum Hand { Left, Right }

/// <summary>
/// Hold to charge, release to fire (IMPLEMENTATION.md: PolarityCast "Hold charge, release fire").
/// v5 (Oriid): the six elements sit in three pairs (Elements table); RMB / RT = right hand, LMB / LT = left hand.
/// v5.1 (Oriid playtest):
///   * PRIMARY hand (GameSettings.PrimaryHand, Right by default; VR = the dominant controller). The primary hand's
///     power picks the pair; the SECONDARY hand can only hold the OPPOSITE side of that pair (Pyre primary means
///     Hoarfrost secondary, Volt / Dawnlight, Draw / Thrum). With only one focus equipped, that hand is the primary.
///     Scroll / MMB / wheel always change the primary; picking for the secondary (Alt + wheel) sets the primary to the
///     partner. So the v5 free mixing (cross-pair combos, same-element "twin" amplify) is gone - see README.
///   * v6.2.1: in dual mode (both charging) the FIRST release fires the sync from the still-held hand (no solo cast).
///   * Both hands released together = a PAIR COMBO, decided by which side began charging
///     FIRST and scaled by the average charge (small charge small, full charge big). See FirePairCombo.
///   * Charge time 1.0 s (was 1.2). Ranges per pair: Thermal 30, Gravitic 35, Radiant 80 m.
///   * Charge scaling: Potency(charge) = 0.5 at a quick tap .. 1.25 at full charge on damage / heal / impulse / field
///     radius and duration.
///   * Lock-on: when LockTarget returns a target, casts aim at it instead of the screen centre.
/// Every cast spends magazine + energy at the documented base cost (scaled 50-100% by charge) and loads overload.
/// </summary>
public partial class PolarityCaster : Node
{
    public const float DualWindow = 0.25f;     // PROTOTYPE s: second release within this = pair combo

    sealed class HandState
    {
        public Hand Hand;
        public bool Charging, Pending;
        /// <summary>v6.2.1: this hand just fired a dual-release sync; ignore it until its button is released.</summary>
        public bool Latched;
        public float Charge, ChargeStart;
        /// <summary>v7.0 seconds accumulated on this press. Cap is 3s solo and 4s in dual focus. Not rescaled when the cap grows.</summary>
        public float ChargeSec, PressAge;
        public bool WasDown, Falling, Effect;
        /// <summary>Playtest 12/10: seconds left before a hand that is still held after its dual fired starts charging again from 0.</summary>
        public float Recover, HoldTick;
        /// <summary>v7.0 seconds kept by an R1 store of a full charge. Not a live focus and not an active effect. How long it lasts, and how it is used, are not decided.</summary>
        public float BankedSec;
        /// <summary>v7.2 seconds the hand star has been drawing this press. Not the 0.7 s fill clock.</summary>
        public float VisualAge;
        public RuneSeal Seal;
    }
    readonly HandState _left = new() { Hand = Hand.Left };
    readonly HandState _right = new() { Hand = Hand.Right };
    HandState H(Hand h) => h == Hand.Left ? _left : _right;
    HandState Other(HandState h) => h == _left ? _right : _left;
    public static Hand OtherHand(Hand h) => h == Hand.Left ? Hand.Right : Hand.Left;

    float _clock;

    /// <summary>v5.7 (Oriid demo notes): powers are always equipped - no focus item. This only says whether a hand can
    /// cast RIGHT NOW (the player sets it: the left hand casts on LMB only while no weapon is drawn, or Alt + LMB).</summary>
    public Func<Hand, bool> HandCanCast = _ => true;
    /// <summary>The preferred primary hand (settings). Overridable for tests / a VR rig.</summary>
    public Func<Hand> PreferredPrimary = () => Remiris.Core.GameSettings.PrimaryHand;
    /// <summary>v5.1 lock-on: the locked target (or null). Casts aim at it.</summary>
    public Func<Node3D> LockTarget = () => null;
    /// <summary>Moves the caster (Lightstep teleport / dash). Defaults to setting the body position.</summary>
    public Action<Vector3> TeleportOwner;
    /// <summary>v6.2.9: teleport with carry velocity (ledge dash). Falls back to TeleportOwner then zeros vel.</summary>
    public Action<Vector3, Vector3> TeleportOwnerEx;
    /// <summary>v6.2.9: left-stick / WASD (x=right, y=back). Null/zero = dash along facing.</summary>
    public Func<Vector2> MoveStick;
    /// <summary>v6.2.9: camera/view basis for move-relative dash. Defaults to owner basis.</summary>
    public Func<Basis> ViewBasis;
    /// <summary>v6.2.9 telemetry: last Lightstep was a ground dash that went over a ledge.</summary>
    public bool LastLightstepAirborne { get; private set; }
    public Vector3 LastLightstepDir { get; private set; }
    public float LastLightstepDistance { get; private set; }

    // ---- v5.7 (Oriid final): no power sets. Each hand holds ONE power, put there from the power wheel (or a hotkey);
    // MMB / G / D-pad down swaps which hand each power is in. D-pad left cycles the left hand and D-pad right the right.
    /// <summary>The power in each hand.</summary>
    public struct PowerSet { public Polarity Left, Right; public PowerSet(Polarity l, Polarity r) { Left = l; Right = r; } public override string ToString() => $"L {Elements.Name(Left)} / R {Elements.Name(Right)}"; }
    /// <summary>Default hands = the Thermal family (L Pyre, R Hoarfrost), the old set 1.</summary>
    public static PowerSet DefaultSet(int i = 0) => new(Elements.At(Elements.Pairs[i], 1), Elements.At(Elements.Pairs[i], 0));
    PowerSet _hands = DefaultSet(0);
    public PowerSet Current => _hands;

    /// <summary>v5.7: both hands always hold a power.</summary>
    public bool TwoHanded => true;
    /// <summary>The hand whose power drives the HUD magazine / Embodiment aura (settings, right by default).</summary>
    public Hand PrimaryHand => PreferredPrimary();
    public Hand SecondaryHand => OtherHand(PrimaryHand);

    /// <summary>The primary hand's element (HUD magazine, crystal equip, Embodied read this).</summary>
    public Polarity Selected => SelectedFor(PrimaryHand);
    public Polarity SelectedFor(Hand h) => h == Hand.Left ? _hands.Left : _hands.Right;
    /// <summary>v6: which hand holds this power (null if neither); the primary hand wins a tie.</summary>
    public Hand? HandOf(Polarity p) => SelectedFor(PrimaryHand) == p ? PrimaryHand : SelectedFor(PrimaryHand == Hand.Left ? Hand.Right : Hand.Left) == p ? (PrimaryHand == Hand.Left ? Hand.Right : Hand.Left) : null;
    /// <summary>The primary element's family (Thermal / Radiant / Gravitic) - categories stay, pairs don't lock.</summary>
    public ElementPair Pair => Elements.PairOf(Selected);
    public int Side => Elements.SideOf(Selected);
    /// <summary>v5 compat (tests): true - each hand keeps its own power.</summary>
    public bool LeftFollows => true;

    public bool IsCharging => _left.Charging || _right.Charging || _left.Pending || _right.Pending;
    public bool IsChargingHand(Hand h) => H(h).Charging;
    public float ChargeFor(Hand h) => H(h).Charge;
    public float ChargePower => _right.Charging ? _right.Charge : _left.Charging ? _left.Charge : 0f;
    /// <summary>Average of the two hand charges. Full only when both hands are full, which is max power for a dual.</summary>
    public float CombinedCharge => (ChargeFor(Hand.Left) + ChargeFor(Hand.Right)) * 0.5f;

    bool MeetsPool(Polarity p)
    {
        var ab = ElementAbilities.Primary(p);
        float need = RamirisPools.Required(ab?.Id ?? "");
        float have = _energy?.MaxEnergy ?? 0f;
        if (have + 0.01f >= need) return true;
        string why = $"Ramiri pool {have:0} is below {ab?.Name ?? Elements.Name(p)} (needs {need:0})";
        Say(why);
        OnCastRefused?.Invoke(why);
        return false;
    }
    public Hand ChargingHand => _right.Charging ? Hand.Right : Hand.Left;
    public int CastsFired { get; private set; }
    /// <summary>v5.7: lamps broken by powers.</summary>
    public int LampBreaks { get; private set; }
    public string LastMessage { get; private set; } = "";
    public Node3D LastTarget { get; private set; }
    public Vector3 LastHitPoint { get; private set; }
    public FieldZone LastZone { get; private set; }
    public float LastCost { get; private set; }
    public string LastAbility { get; private set; } = "";
    public Hand LastHand { get; private set; } = Hand.Right;
    public float LastRange { get; private set; }
    public float LastPotency { get; private set; } = 1f;
    public bool LastAimedAtLock { get; private set; }
    /// <summary>v7.1 destination marker. Same feet point the aimed teleport will use. Empty when the marker is hidden.</summary>
    public bool AimPreviewVisible { get; private set; }
    public Vector3 AimPreviewPoint { get; private set; }
    public string AimPreviewMark { get; private set; } = "";
    /// <summary>The accepted feet have a floor under them. An air landing stays false even when a drop-line dot is drawn below.</summary>
    /// <summary>Current aimed-teleport reach. Starts at 25 m when the dual-heavy aim begins and reaches 100 m over the star's 3 s. Not the beam range.</summary>
    public float AimedRange { get; private set; } = Constants.AimedTeleportStart;
    public float AimRangeAge { get; private set; }
    bool _aimRangeLive;
    public bool AimPreviewSupported { get; private set; }
    /// <summary>Visual only. A floor somewhere under an air landing. Never the teleport destination.</summary>
    public bool AimPreviewHasGround { get; private set; }
    public Vector3 AimPreviewGround { get; private set; }
    /// <summary>Head/eye point spells and teleport targeting look from. A later tracked head can replace this. Not a VR camera.</summary>
    public Func<Vector3> EyeAnchor { get; set; }
    public Vector3 LastEye { get; private set; }
    public Vector3 LastEyeHit { get; private set; }
    public Vector3 LastEyeDir { get; private set; }
    /// <summary>The aim ray from the head hit a floor. Separate from <see cref="LastTravelBlocked"/>.</summary>
    public bool LastAimHitFloor { get; private set; }
    /// <summary>The capsule did not fit at the aim, so the landing stopped short. Not an aim-ray floor hit.</summary>
    public bool LastTravelBlocked { get; private set; }

    public Vector3 EyeOrigin()
    {
        if (EyeAnchor != null) return EyeAnchor();
        return _owner != null ? _owner.GlobalPosition + Vector3.Up * (Constants.CapsuleHeight * 0.85f) : Vector3.Zero;
    }
    Node3D _aimMark;
    MeshInstance3D _aimPlate, _aimDrop;
    MeshInstance3D[] _aimPath;
    /// <summary>Playtest 12/10: the teleport's travel line. Hand circle, the wall bounce if any, then the landing.</summary>
    public readonly System.Collections.Generic.List<Vector3> AimPathPoints = new();
    /// <summary>True when the current teleport aim reflected off a wall.</summary>
    public bool AimBounced { get; private set; }
    public int TeleportBounces { get; private set; }
    StandardMaterial3D _matPlate, _matDrop;
    Texture2D _texGround, _texAir, _texBlocked;
    /// <summary>"" single, "combo" = a v5.1 pair combo.</summary>
    public string LastDual { get; private set; } = "";
    public string LastComboName { get; private set; } = "";
    public Polarity LastComboFirst { get; private set; }
    public float LastComboCharge { get; private set; }
    public float LastComboRadius { get; private set; }
    public int DualCasts { get; private set; }
    public readonly List<Node3D> LastStruck = new();
    public readonly Dictionary<Node3D, float> LastComboDamage = new();
    public float LastShockTotal { get; private set; }
    public float LastHealedSelf { get; private set; }
    public float LastHealAmount { get; private set; }
    public float LastImpulse { get; private set; }
    public Vector3 LastTeleportFrom { get; private set; }
    public Vector3 LastTeleportTo { get; private set; }
    public float LastBoltEach { get; private set; }
    public ComboField LastComboField { get; private set; }
    public readonly Dictionary<Node, float> LastHealed = new();
    /// <summary>(element, charge, end point, normal, hit) after a successful cast (once per element on a combo) - feedback / audio.</summary>
    public event Action<Polarity, float, Vector3, Vector3, bool> OnCast;
    public event Action<string> OnCastRefused;
    public int CastListeners => OnCast?.GetInvocationList().Length ?? 0;
    /// <summary>Hear casts only while this node stands in the tree. (12/31: a labyrinth that listened on after it was gone broke every cast that followed.)</summary>
    public void HearCasts(Node who, Action<Polarity, float, Vector3, Vector3, bool> heard) { OnCast += heard; OnReach += heard; who.TreeExiting += () => { OnCast -= heard; OnReach -= heard; }; }
    /// <summary>12/31: casts that raise no OnCast: the Dawnlight beams, Draw's pull and lift, every held stream (once a tick) and the two-hand
    /// casts. Their number, look and sound are handled where they are made, but the world never heard them, so no Dawnlight, Draw or Aqua
    /// puzzle answered a player's hand (the tests cast straight at the pieces). HearCasts hears both.</summary>
    event Action<Polarity, float, Vector3, Vector3, bool> OnReach;
    /// <summary>12/31: a button kept down shines or pulls where it points, five times a second, before anything is let go: "hold the light on it"
    /// was only possible by tapping six times fast enough. Only Dawnlight and Draw: the rest pour a stream when they are held.</summary>
    event Action<Polarity, Vector3> OnHeld;
    public void HearHolds(Node who, Action<Polarity, Vector3> held) { OnHeld += held; who.TreeExiting += () => OnHeld -= held; }
    void HoldReach(HandState h, float d)
    {
        if (OnHeld == null || _dualFocus || h.PressAge < Constants.HoldShines || (h.HoldTick -= d) > 0f) return;
        h.HoldTick = Constants.HoldShinesEvery;
        var pol = CastPower(h.Hand);
        if (pol is not (Polarity.Luminous or Polarity.Gravitational) || !Unlocked.Contains(pol) || !MeetsPool(pol)) return;
        var c = Aim(h.Charge, RangeOf(pol));
        if (c.Hit) OnHeld.Invoke(pol, c.End);
    }
    void Reach(Polarity pol, Ctx c) => OnReach?.Invoke(pol, c.Charge, c.End, c.Normal, c.Hit);
    public RuneSeal ChargeSeal { get; private set; }
    /// <summary>v5.1: ground seal of the second charging hand, offset from the first so both read.</summary>
    public RuneSeal SecondaryChargeSeal { get; private set; }
    public RuneSeal HandSeal => _right.Seal;
    public RuneSeal LeftHandSeal => _left.Seal;
    public RuneSeal SealOf(Hand h) => H(h).Seal;
    public RuneSeal LastImpactSeal { get; private set; }
    public readonly Dictionary<Polarity, int> CastsByPolarity = Enum.GetValues<Polarity>().ToDictionary(p => p, _ => 0);

    /// <summary>Unlocked elements (ALPHA_PLAN A9 "unlocked polarities only"). PROTOTYPE: no Awakening flow yet, all six
    /// start unlocked; the F2 menu locks / unlocks whole pairs.</summary>
    public readonly HashSet<Polarity> Unlocked = new(Enum.GetValues<Polarity>());
    /// <summary>Unlocked ability ids (ElementAbilities entries with UnlockedAtStart). Grows with progression later.</summary>
    public readonly HashSet<string> Abilities = new(ElementAbilities.Table.Values.SelectMany(l => l).Where(a => a.UnlockedAtStart).Select(a => a.Id));
    public bool HasAbility(string id) => Abilities.Contains(id);


    public float SightPenalty { get; private set; }
    public float OperatorGravityMult
    {
        get
        {
            float m = 1f;
            foreach (var z in FieldZone.Active)
                if (z.Kind == FieldZoneKind.GravityHill && z.Owner3D == _owner && z.TaxOperator && IsInstanceValid(z)) m += LiveTuning.HillOperatorTax * z.MuOverPi;
            return m;
        }
    }
    public bool OperatorShrouded => FieldZone.Active.Any(z => z.Kind == FieldZoneKind.LuminousShroud && IsInstanceValid(z) && _owner != null && z.Contains(_owner.GlobalPosition + Vector3.Up));

    public event Action<string> OnMessage;
    /// <summary>The primary element changed (pair cycle, side swap, wheel, crystal).</summary>
    public event Action<Polarity> OnSelected;

    RemirisEnergy _energy;
    CharacterBody3D _owner;
    Func<Camera3D> _camera;
    MeshInstance3D _streak;
    StandardMaterial3D _streakMat;
    float _streakTime;

    // per-cast modifiers (set while a cast resolves)
    float _pot = 1f;
    Hand _castHand = Hand.Right;

    /// <summary>v5.1 charge scaling: 0.5 at a quick tap .. 1.25 at full charge (PROTOTYPE).</summary>
    /// <summary>Tests: resolve damage as if inside a cast of this charge.</summary>
    public static void DebugSpellCharge(float? c) => SpellCharge = c;
    /// <summary>12/31: a power given to one of Ironroot's asking doors is at half strength until the Keeper's trees give it back.</summary>
    public static bool Lent(Polarity p) => Remiris.Story.WorldState.GetInt("thrum.weak." + p.ToString().ToLowerInvariant()) == 1;
    public static float Potency(float charge) => Mathf.Lerp(LiveTuning.TapPotency, LiveTuning.FullPotency, Mathf.Clamp(charge, 0f, 1f));
    /// <summary>v5.1 ranges: Thermal slight increase, Gravitic a bit more, Radiant extreme.</summary>
    public static float RangeOf(Polarity p) => p switch
    {
        Polarity.Kinetic => LiveTuning.KineticRange,
        Polarity.Thermal => LiveTuning.ThermalRange,
        Polarity.Gravitational or Polarity.Resonant => LiveTuning.GraviticRange, // ElementPair.C
        Polarity.Aqua => LiveTuning.AquaRange,
        _ => LiveTuning.RadiantRange,   // Volt / Dawnlight (ElementPair.B)
    };

    public void Setup(CharacterBody3D owner, RemirisEnergy energy, Func<Camera3D> camera)
    {
        _owner = owner; _energy = energy; _camera = camera;
        _streakMat = PolarityFx.Glow(PolarityVisuals.Color(Polarity.Kinetic), 3f, 0.8f);
        _streak = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.06f, 0.06f, 1f) }, MaterialOverride = _streakMat, Visible = false, TopLevel = true };
        AddChild(_streak);
        ChargeSeal = RuneSeal.Create(1.3f, Selected); ChargeSeal.TopLevel = true; ChargeSeal.Visible = false;
        AddChild(ChargeSeal);
        SecondaryChargeSeal = RuneSeal.Create(1.0f, Elements.Partner(Selected)); SecondaryChargeSeal.TopLevel = true; SecondaryChargeSeal.Visible = false;
        AddChild(SecondaryChargeSeal);
        foreach (var h in new[] { _left, _right })
        {
            h.Seal = RuneSeal.Create(1.0f, SelectedFor(h.Hand)); h.Seal.TopLevel = true; h.Seal.Visible = false;
            AddChild(h.Seal);
        }
        BuildAimMarker();
        _energy.SwapTo(Selected);
        HandDialOverlay.Attach(this, this);
    }

    public Camera3D Camera => _camera?.Invoke();
    public Vector3 ChestPoint => _owner == null ? Vector3.Zero : _owner.GlobalPosition + Vector3.Up * 1.05f;

    Node World => _owner.GetParent() ?? _owner;

    // ------------------------------------------------------------------ v5.7 selection (Oriid final: no sets)
    /// <summary>Mouse wheel (v5.7 final: repurposed - sets are gone): cycle one hand's power through the unlocked powers in
    /// wheel order, skipping the other hand's power. Right hand by default, Alt = left hand. With nothing else unlocked a
    /// HUD message says so.</summary>
    public bool CyclePair(int dir, Hand hand = Hand.Right) => IsCharging ? false : CycleHand(dir, hand);
    public int CycledSets { get; private set; }
    public int CycleRefusals { get; private set; }

    bool CycleHand(int dir, Hand hand)
    {
        var order = Elements.WheelOrder;
        var mine = SelectedFor(hand); var other = SelectedFor(OtherHand(hand));
        int at = Array.IndexOf(order, mine);
        for (int i = 1; i < order.Length; i++)
        {
            var p = order[((at + dir * i) % order.Length + order.Length) % order.Length];
            if (p == other || !Unlocked.Contains(p)) continue;
            Assign(p, hand, quiet: true); CycledSets++; Announce(); return true;
        }
        CycleRefusals++;
        Say($"Only one power unlocked for the {(hand == Hand.Left ? "left" : "right")} hand - nothing to cycle");
        return false;
    }

    /// <summary>v5 compat: put a family's two powers in the hands (L side 1, R side 0).</summary>
    public bool SelectPair(ElementPair pair, Hand hand = Hand.Right, bool quiet = false)
    {
        if (IsCharging) return false;
        var a = Elements.At(pair, 0); var b = Elements.At(pair, 1);
        if (!Unlocked.Contains(a) && !Unlocked.Contains(b)) return false;
        SetHands(b, a, quiet: true);
        if (!quiet) Announce();
        return true;
    }

    /// <summary>MMB / G / D-pad down: polarity swap - the two hands' powers change places.</summary>
    public bool ToggleSide(Hand hand = Hand.Right)
    {
        if (IsCharging) return false;
        _hands = new PowerSet(_hands.Right, _hands.Left);
        ClearStoredCharge();
        Swaps++;
        Changed();
        Announce();
        return true;
    }
    public int Swaps { get; private set; }
    public bool SwapHands() => ToggleSide();

    /// <summary>Put any (unlocked) power in a hand (wheel: hover + RMB = right, LMB = left; hotkeys; crystal equip; F2
    /// menu). If the other hand already holds it, the hands swap.</summary>
    public bool Select(Polarity p, Hand hand = Hand.Right) => Assign(p, hand);
    public bool Assign(Polarity p, Hand hand, bool quiet = false)
    {
        if (IsCharging) return false;
        if (!Unlocked.Contains(p)) { Say($"{Elements.Label(p)} is locked"); return false; }
        var before = _hands;
        var s = _hands;
        var other = hand == Hand.Left ? s.Right : s.Left;
        var mine = hand == Hand.Left ? s.Left : s.Right;
        if (other == p) other = mine;   // already in the other hand: swap
        _hands = hand == Hand.Left ? new PowerSet(p, other) : new PowerSet(other, p);
        // Playtest 12/10: while dual-wielding a power, picking a new power for either hand changes what both hands cast.
        if (PowerDualActive && !_tcEmbodied) { TwinCastPower = p; PowerDualHand = hand; }
        if (before.Left != _hands.Left || before.Right != _hands.Right) ClearStoredCharge();
        Changed();
        if (!quiet) Announce();
        return true;
    }

    /// <summary>Set both hands at once (tests, Prologue, reactions).</summary>
    public bool SetHands(Polarity left, Polarity right, bool quiet = true)
    {
        if (IsCharging) return false;
        if (PowerDualActive && left != right) PowerDualActive = false;
        bool changed = _hands.Left != left || _hands.Right != right;
        _hands = new PowerSet(left, right);
        if (changed) ClearStoredCharge();
        Changed();
        if (!quiet) Announce();
        return true;
    }

    /// <summary>Twin-Cast. The slots stay as they were. Both hands cast <see cref="TwinCastPower"/>.</summary>
    public bool PowerDualActive { get; private set; }
    public bool TwinCastActive => PowerDualActive;
    public Hand PowerDualHand { get; private set; }
    public Hand TwinCastHand => PowerDualHand;
    public Polarity TwinCastPower { get; private set; }
    Polarity _powerDualLeft, _powerDualRight;
    bool _tcBeforeEmbodiment;
    bool _tcEmbodied;

    public bool TogglePowerDual(Hand hand)
    {
        if (EmbodimentLock != null) return false;
        if (IsCharging) CancelCharge();
        var power = SelectedFor(hand);
        if (PowerDualActive)
        {
            // Playtest 12/10: the toggle reads the hand's power, not a stale twin. Same power as the twin = back to the pair.
            if (hand == PowerDualHand && power == TwinCastPower) { EndPowerDual(); return true; }
            PowerDualHand = hand;
            TwinCastPower = power;
            Changed();
            return true;
        }
        _powerDualLeft = SelectedFor(Hand.Left);
        _powerDualRight = SelectedFor(Hand.Right);
        PowerDualHand = hand;
        TwinCastPower = power;
        PowerDualActive = true;
        Changed();
        return true;
    }

    public void EndPowerDual()
    {
        if (!PowerDualActive || _tcEmbodied) return;
        PowerDualActive = false;
        Changed();
    }

    /// <summary>
    /// 1 when the equipped powers differ. power.dual_damage when both hands have the same power equipped,
    /// whether that pair was set normally or by the dual-wield toggle. Embodiment does not change this.
    /// </summary>
    public void NoteHeldShieldBroke() => _heldSpent = true;

    /// <summary>12/09 plan job 8: fruit perks on the tree (Growth binds it; 1 when unbound).</summary>
    public static Func<PolarityCaster, float> PowerMult;
    public float ScalePower(float dmg)
    {
        dmg *= PowerMult?.Invoke(this) ?? 1f;
        if (!PowerDualActive && SelectedFor(Hand.Left) != SelectedFor(Hand.Right)) return dmg;
        return dmg * LiveTuning.Get("power.dual_damage", Constants.DualPowerDamage);
    }

    /// <summary>Back to the default hands (L Pyre, R Hoarfrost) - new game / tests.</summary>
    public void ResetSets() { bool changed = _hands.Left != DefaultSet(0).Left || _hands.Right != DefaultSet(0).Right; _hands = DefaultSet(0); if (changed) ClearStoredCharge(); Changed(); }
    public void ResetLeftFollow() => ResetSets();

    Polarity _lastSelected = Polarity.Kinetic;
    void Changed()
    {
        var p = PowerDualActive && EmbodimentLock == null ? TwinCastPower : Selected;
        _energy?.SwapTo(p);
        if (p != _lastSelected) { _lastSelected = p; OnSelected?.Invoke(p); }
        SetsChanged?.Invoke();
    }
    /// <summary>Either hand's power changed (HUD).</summary>
    public event Action SetsChanged;

    void Announce()
    {
        var s = Current;
        Say($"LEFT: {Elements.Label(s.Left)}   RIGHT: {Elements.Label(s.Right)}   [{ReactionName(s.Left, s.Right)} - MMB / G / D-pad down swaps hands]");
    }

    public void SetPairLocked(ElementPair pair, bool locked)
    {
        foreach (var p in new[] { Elements.At(pair, 0), Elements.At(pair, 1) })
            if (locked) Unlocked.Remove(p); else Unlocked.Add(p);
        foreach (var h in new[] { Hand.Left, Hand.Right })
        {
            if (Unlocked.Contains(SelectedFor(h))) continue;
            if (IsCharging) CancelCharge();
            var free = Elements.WheelOrder.FirstOrDefault(x => Unlocked.Contains(x) && x != SelectedFor(OtherHand(h)));
            if (Unlocked.Contains(free)) Assign(free, h, quiet: true);
        }
    }
    public bool PairUnlocked(ElementPair pair) => Unlocked.Contains(Elements.At(pair, 0)) || Unlocked.Contains(Elements.At(pair, 1));

    // ------------------------------------------------------------------ charge / release, per hand
    /// <summary>v4 single-button call (right hand).</summary>
    public void Tick(float d, bool castHeld) => Tick(d, false, castHeld);

    public void Tick(float d, bool leftHeld, bool rightHeld)
    {
        _clock += d;
        if (_streakTime > 0f) { _streakTime -= d; if (_streakTime <= 0f) _streak.Visible = false; }
        if (SightPenalty > 0f) SightPenalty = Mathf.Max(0f, SightPenalty - d);

        // v7.0: per-hand focus. The existing magic circles read h.Charge as seconds/current cap.
        TickBank(d);
        ChargeLedger.Tick(d, leftHeld, rightHeld);
        AdvanceAimRange(d);
        FocusTick(d, leftHeld, rightHeld);
        TickAqua(d, leftHeld, rightHeld);
        TickPyre(d, leftHeld, rightHeld);
        TickWells(d);
        TickVolt(d, leftHeld, rightHeld);
        TickDrawHold(d);
        RefreshCircleFill();
        UpdateSeals();
        RefreshEyeAim();
        UpdateAimPreview();
    }

    /// <summary>v6.2.10: true while a sustained dual field is being held up by both inputs.</summary>
    public bool DualChannelActive { get; private set; }
    bool _sustainLatched;
    FieldZone _chZone;
    AquaField _chAqua;

    /// <summary>Field syncs whose light and heavy forms are the same ongoing kind (not a one-shot that replaces the field).</summary>
    public static bool IsSustainKind(ReactionKind k) => k is ReactionKind.Mist or ReactionKind.SteamVeil or ReactionKind.BlackIce or ReactionKind.PrismMist or ReactionKind.Maelstrom;

    public static bool IsSustainPair(Polarity a, Polarity b)
    {
        if (a == b) return false;
        var light = SyncFor(a, b, false);
        var heavy = SyncFor(a, b, true);
        return IsSustainKind(light.Kind) && light.Kind == heavy.Kind;
    }

    void ArmChannel()
    {
        _chZone = LastZone; _chAqua = LastAquaField;
        if (_chZone != null && GodotObject.IsInstanceValid(_chZone)) _chZone.HeldOpen = true;
        if (_chAqua != null && GodotObject.IsInstanceValid(_chAqua))
        {
            _chAqua.HeldOpen = true;
            if (_chAqua.Mist != null && GodotObject.IsInstanceValid(_chAqua.Mist)) _chAqua.Mist.HeldOpen = true;
        }
    }

    void EndChannel()
    {
        void Free(Node n) { if (n != null && GodotObject.IsInstanceValid(n)) n.QueueFree(); }
        if (_chAqua != null && GodotObject.IsInstanceValid(_chAqua)) { _chAqua.HeldOpen = false; Free(_chAqua.Mist); }
        if (_chZone != null) { if (GodotObject.IsInstanceValid(_chZone)) _chZone.HeldOpen = false; }
        Free(_chAqua); Free(_chZone);
        _chAqua = null; _chZone = null; DualChannelActive = false;
    }

    static void Clear(HandState h) { h.Pending = false; h.Charging = false; h.Charge = 0f; }

    public void CancelCharge()
    {
        ReleaseDrawPull();
        FocusAbort();
        EndChannel(); _sustainLatched = false;
        Clear(_left); Clear(_right); _left.Latched = _right.Latched = false; _left.Recover = _right.Recover = 0f;
        _left.WasDown = _right.WasDown = false;
        _left.Effect = _right.Effect = false;
        _left.ChargeSec = _right.ChargeSec = 0f;
        bool hadStore = ChargeBanked;
        _left.BankedSec = _right.BankedSec = 0f;
        ChargeBanked = false;
        BankSecondsLeft = 0f;
        RamiriDraining = false;
        _ramiriDrainT = 0f;
        _storeOuterKnown = false;
        StopFlame();
        ChargeSeal.Visible = SecondaryChargeSeal.Visible = _left.Seal.Visible = _right.Seal.Visible = false;
        ChargeSeal.SetStored(false);
        SecondaryChargeSeal.SetStored(false);
        _left.Seal.SetStored(false);
        _right.Seal.SetStored(false);
        HideAimMarker();
        if (hadStore) Say("Charge cleared");
    }

    Vector3 HandPos(Hand hand) => _owner.GlobalPosition + Vector3.Up * 1.2f + _owner.GlobalBasis.X * (hand == Hand.Left ? -0.3f : 0.3f);

    /// <summary>Center of this hand's magic circle. Left and right use opposite sides of the body.</summary>
    public Vector3 CircleCenter(Hand hand)
    {
        var seal = H(hand).Seal;
        if (seal != null && GodotObject.IsInstanceValid(seal) && seal.Visible)
            return seal.GlobalPosition;
        var cam = _camera?.Invoke();
        var fwd = cam != null ? -cam.GlobalBasis.Z : -_owner.GlobalBasis.Z;
        if (fwd.LengthSquared() < 0.0001f) fwd = Vector3.Forward;
        fwd = fwd.Normalized();
        var side = _owner.GlobalBasis.X;
        side.Y = 0f;
        if (side.LengthSquared() < 0.0001f) side = Vector3.Right;
        side = side.Normalized();
        float lateral = hand == Hand.Left ? -1.25f : 1.25f;
        return _owner.GlobalPosition + Vector3.Up * 1.15f + fwd * 0.95f + side * lateral;
    }

    /// <summary>Last cast's hand-circle center. Left is the body's left, right is the body's right.</summary>
    public Vector3 LastCastFrom { get; private set; }
    /// <summary>Current beam, from just in front of the circle to the aim point.</summary>
    public Vector3 BeamFrom { get; private set; }
    public Vector3 BeamTo { get; private set; }

    /// <summary>
    /// Point A is just in front of this hand's circle. Point B is the teleport aim point:
    /// the reticle, or the locked target when one is in range. The line is not re-aimed from the hand.
    /// </summary>
    (Vector3 From, Vector3 To) BeamLine(Hand hand, float range)
    {
        var look = LookFromEye(Mathf.Max(1f, range), assistLock: true);
        var circle = CircleCenter(hand);
        LastCastFrom = circle;
        var aim = look.Hit ? look.End : look.Reticle;
        var dir = aim - circle;
        if (dir.LengthSquared() < 0.0001f) dir = look.Dir.LengthSquared() > 0.0001f ? look.Dir : Vector3.Forward;
        dir = dir.Normalized();
        var from = circle + dir * 0.22f;
        var to = aim;
        if ((to - from).Dot(dir) < 0.45f) to = from + dir * Mathf.Max(1f, range);
        var space = _owner.GetWorld3D()?.DirectSpaceState;
        if (space != null)
        {
            using var q = PhysicsRayQueryParameters3D.Create(from, to);
            if (_owner is CollisionObject3D body) q.Exclude = new Godot.Collections.Array<Rid> { body.GetRid() };
            var hit = space.IntersectRay(q);
            if (hit.Count > 0) to = (Vector3)hit["position"];
        }
        BeamFrom = from;
        BeamTo = to;
        return (from, to);
    }

    void OrientSegment(MeshInstance3D beam, Vector3 from, Vector3 to, float thickness)
    {
        var delta = to - from;
        float len = delta.Length();
        if (len < 0.05f) { beam.Visible = false; return; }
        var dir = delta / len;
        var up = Mathf.Abs(dir.Dot(Vector3.Up)) > 0.92f ? Vector3.Right : Vector3.Up;
        beam.TopLevel = true;
        beam.Visible = true;
        beam.GlobalPosition = from + delta * 0.5f;
        beam.GlobalBasis = Basis.LookingAt(dir, up, true);
        beam.Scale = new Vector3(thickness, thickness, len);
    }

    /// <summary>The hand that began charging first (ties go to the primary hand).</summary>
    HandState FirstCharged()
    {
        if (Mathf.IsEqualApprox(_left.ChargeStart, _right.ChargeStart)) return H(PrimaryHand);
        return _left.ChargeStart < _right.ChargeStart ? _left : _right;
    }

    /// <summary>v5.1: when both hands charge, the two hand seals are pushed apart (and staggered in height)
    /// so both circles read instead of stacking. v7.0: spread is wide enough that each stave clears the body
    /// from the player camera, and the circle is large enough for the stave to read at about 32 px on a 720p frame.</summary>
    public const float DualSealSpread = 1.25f;     // m each hand seal moves out to its side
    public const float DualGroundSpread = 0.85f;    // m each ground seal moves toward its hand

    /// <summary>
    /// PROTOTYPE readability ease for the floor circles. Not a canon curve.
    /// 0 is hidden. 1 is the circle's original full intensity. Radius and color do not change.
    /// </summary>
    public static float GroundReadability(float fraction)
    {
        float t = Mathf.Clamp(fraction, 0f, 1f);
        return t * t;
    }

    void UpdateSeals()
    {
        if (_owner == null || !_owner.IsInsideTree()) return;
        var cam = _camera();
        var fwd = -cam.GlobalBasis.Z;
        bool liveL = _left.Charging && (_left.ChargeSec > 0.001f || _left.Recover > 0f);
        bool liveR = _right.Charging && (_right.ChargeSec > 0.001f || _right.Recover > 0f);
        bool bankL = !liveL && _left.BankedSec > 0.02f;
        bool bankR = !liveR && _right.BankedSec > 0.02f;
        bool showL = liveL || _left.Pending || bankL, showR = liveR || _right.Pending || bankR;
        bool both = showL && showR;
        var first = both ? FirstCharged() : null;
        var side = _owner.GlobalBasis.X; side.Y = 0f; side = side.Normalized();
        // A stored charge breathes so it is not a frozen full-charge ring. It never dims to empty while seconds remain.
        float pulse = 0.72f + 0.28f * Mathf.Abs(Mathf.Sin(_clock * 3.1f));
        foreach (var h in new[] { _left, _right })
        {
            bool stored = h == _left ? bankL : bankR;
            bool handLive = h == _left ? liveL : liveR;
            bool show = handLive || h.Pending || stored;
            h.Seal.Visible = show;
            h.Seal.SetStored(stored);
            if (!show) { h.Seal.SetFocusMark(null, false); continue; }
            var el = CastPower(h.Hand);
            float frac = stored
                ? Mathf.Clamp(h.BankedSec / Mathf.Max(0.01f, (bankL && bankR) ? CapDual() : CapSingle()), 0f, 1f)
                : h.Charge;
            h.Seal.SetPolarity(el);
            h.Seal.SetState(0.08f + 0.92f * frac, frac, _energy.State);
            h.Seal.SetFade(stored ? pulse * (ChargeBanked ? StoreFraction : 1f) : 1f);
            // No focus stave on a store. That stave is the live focus. The dashed ring is the store.
            h.Seal.SetFocusMark(Remiris.UI.CastMarkArt.For(el, FocusStateFor(h.Hand)), false);
            // The star is this hand's charge. It finishes when the bar does, including a stored full ring.
            float trace = stored ? 1f : Mathf.Clamp(frac, 0f, 1f);
            h.Seal.SetHandCircle(trace);
            float lateral = both ? (h.Hand == Hand.Left ? -DualSealSpread : DualSealSpread) : (h.Hand == Hand.Left ? -1.25f : 1.25f);
            float lift = both ? (h == first ? 0.12f : -0.12f) : 0f;
            float depth = both ? (h == first ? 0.06f : 0f) : 0f;
            var hand = _owner.GlobalPosition + Vector3.Up * (1.15f + lift) + fwd * (0.95f + depth) + side * lateral;
            var up = Mathf.Abs(fwd.Y) > 0.95f ? Vector3.Right : Vector3.Up;
            // -Z toward the player camera, so the stave is the front face and not a mirrored backface.
            // The readable dial is the screen overlay. This seal stays where beams and the apart-check measure it.
            h.Seal.GlobalTransform = new Transform3D(Basis.Identity, hand).LookingAt(cam.GlobalPosition, up);
            h.Seal.Scale = new Vector3(0.001f, 0.001f, 0.001f);
        }
        // Floor circles keep their original art, color, and radius. Only additive intensity follows the pool:
        // one hand uses its own seconds over the 3s cap; both hands use the pooled seconds over 8s (4s + 4s).
        // A stored charge uses the same rings, dashed, and only the hands that actually hold seconds.
        bool live = liveL || liveR;
        float secL = liveL ? _left.ChargeSec : bankL ? _left.BankedSec : 0f;
        float secR = liveR ? _right.ChargeSec : bankR ? _right.BankedSec : 0f;
        // While both hands are in a live focus, keep the pooled brightness (including a hand that has not started filling yet).
        if (liveL && liveR) { secL = _left.ChargeSec; secR = _right.ChargeSec; }
        else if (live && !bankL && !bankR)
        {
            secL = liveL ? _left.ChargeSec : 0f;
            secR = liveR ? _right.ChargeSec : 0f;
        }
        bool l = secL > 0.001f;
        bool r = secR > 0.001f;
        bool storedGround = !live && (bankL || bankR);
        float cap = (l && r) ? CapDual() * 2f : CapSingle();
        float seconds = (l && r) ? secL + secR : l ? secL : r ? secR : 0f;
        float read = GroundReadability(cap <= 0f ? 0f : seconds / cap);
        if (storedGround) read *= pulse * (ChargeBanked ? StoreFraction : 1f);
        bool handsUp = showL || showR;
        float shown = handsUp ? read * Constants.HandDialGroundDim : read;
        ChargeSeal.SetGlyphsHidden(handsUp);
        SecondaryChargeSeal.SetGlyphsHidden(handsUp);
        bool ground = (l || r) && read > 0.001f;
        ChargeSeal.Visible = ground;
        SecondaryChargeSeal.Visible = ground && l && r;
        ChargeSeal.SetStored(storedGround && ground);
        SecondaryChargeSeal.SetStored(storedGround && SecondaryChargeSeal.Visible);
        if (!ground)
        {
            ChargeSeal.SetFade(0f);
            SecondaryChargeSeal.SetFade(0f);
            ChargeSeal.SetStored(false);
            SecondaryChargeSeal.SetStored(false);
            return;
        }
        // Both rings share the player's center. One charging hand owns the only ring, so a right-hand
        // charge is not painted with the left hand's power. When both charge, the larger ring is the
        // hand that started first. Equal starts still use the left ring as the unsettled drawing slot.
        bool equalStart = Mathf.IsEqualApprox(_left.ChargeStart, _right.ChargeStart);
        HandState outer;
        HandState inner;
        if (l && !r) { outer = _left; inner = _right; }
        else if (r && !l) { outer = _right; inner = _left; }
        else if (ChargeBanked && _storeOuterKnown)
        {
            outer = H(_storeOuter);
            inner = outer == _left ? _right : _left;
        }
        else if (!equalStart && _right.ChargeStart < _left.ChargeStart) { outer = _right; inner = _left; }
        else { outer = _left; inner = _right; }
        float outerSec = outer == _left ? secL : secR;
        float innerSec = inner == _left ? secL : secR;
        float handCap = (l && r) ? CapDual() : CapSingle();
        float OuterFrac() => handCap <= 0f ? 0f : Mathf.Clamp(outerSec / handCap, 0f, 1f);
        float InnerFrac() => handCap <= 0f ? 0f : Mathf.Clamp(innerSec / handCap, 0f, 1f);
        var flat = new Basis(Vector3.Right, -Mathf.Pi / 2f);
        var center = _owner.GlobalPosition;
        ChargeSeal.SetPolarity(CastPower(outer.Hand));
        ChargeSeal.SetState(0.08f + 0.92f * OuterFrac(), OuterFrac(), _energy.State);
        ChargeSeal.SetFade(shown);
        ChargeSeal.GlobalTransform = new Transform3D(flat, center + Vector3.Up * 0.04f);
        if (!SecondaryChargeSeal.Visible) { SecondaryChargeSeal.SetFade(0f); SecondaryChargeSeal.SetStored(false); return; }
        SecondaryChargeSeal.SetPolarity(CastPower(inner.Hand));
        SecondaryChargeSeal.SetState(0.08f + 0.92f * InnerFrac(), InnerFrac(), _energy.State);
        SecondaryChargeSeal.SetFade(shown);
        SecondaryChargeSeal.GlobalTransform = new Transform3D(flat, center + Vector3.Up * 0.08f);
    }

    void StampImpactSeal(Vector3 at, Vector3 normal, Polarity p, Vector3 offset = default)
    {
        var seal = RuneSeal.Create(0.9f, p);
        seal.TopLevel = true;
        seal.Lifetime = 0.9f;
        seal.SetState(1f, 1f, _energy.State);
        World.AddChild(seal);
        var up = Mathf.Abs(normal.Y) > 0.95f ? Vector3.Forward : Vector3.Up;
        var pos = at + normal * 0.06f + offset;
        seal.GlobalTransform = new Transform3D(Basis.Identity, pos).LookingAt(pos + normal, up);
        LastImpactSeal = seal;
    }

    struct Ctx
    {
        public Vector3 From, Dir, End, Normal;
        public GodotObject Collider;
        public bool Hit;
        public float Charge, Cost;
        public StatusHost Host => Collider is Node n ? StatusHost.FindOn(n) : null;
        public string Name => Collider is Node n ? n.Name.ToString() : "nothing";
    }

    Ctx Aim(float charge, float range)
    {
        var look = LookFromEye(range, assistLock: true);
        LastRange = range;
        return new Ctx { From = look.Eye, Dir = look.Dir, End = look.End, Normal = look.Normal, Collider = look.Collider, Hit = look.Hit, Charge = charge };
    }

    float BaseCost(Polarity p, float charge) => Constants.PolarityBaseCost[p] * (0.5f + 0.5f * charge);

    AbilityDef CastAbility(Polarity p)
    {
        var a = ElementAbilities.Primary(p);
        return a != null && HasAbility(a.Id) ? a : null;
    }

    /// <summary>v5.5: charge (0..1) of the spell resolving right now, null outside a cast. Wardens in Defense read it to
    /// block quick casts (EnemyAI.WardenIncoming).</summary>
    public static float? SpellCharge { get; private set; }

    public int SpiritFizzles { get; private set; }

    /// <summary>B16. A ranged cast that would land past spirit.radius does nothing. No line, no HUD, no spend.</summary>
    public bool WouldFizzle(CastMap.Effect effect, Vector3 point)
    {
        if (!CastMap.IsRanged(effect) || _owner == null) return false;
        float radius = LiveTuning.Get("spirit.radius", Constants.SpiritRadius);
        return _owner.GlobalPosition.DistanceTo(point) > radius;
    }

    bool QuietSpirit(CastMap.Effect effect, float charge, Polarity power)
    {
        var aim = Aim(charge, RangeOf(power));
        if (!aim.Hit || !WouldFizzle(effect, aim.End)) return false;
        SpiritFizzles++;
        return true;
    }

    void FireSingle(HandState h)
    {
        var el = CastPower(h.Hand);
        var ability = (AltCastHeld?.Invoke() == true ? AltCastAbility(el) : null) ?? CastAbility(el);   // v9: crouched = the power's second cast
        if (ability == null) { Say($"{Elements.Label(el)} has no cast unlocked"); OnCastRefused?.Invoke("no ability"); return; }
        if (QuietSpirit(CastMap.Effect.ExistingSolo, h.Charge, el)) return;
        var c = Aim(h.Charge, RangeOf(el));
        c.Cost = BaseCost(el, h.Charge);
        if (!_energy.TrySpend(el, c.Cost)) { Say(_energy.LastFail); OnCastRefused?.Invoke(_energy.LastFail); return; }
        if (DebugSettings.UnlimitedPowers) c.Cost = 0f;
        LastDual = ""; LastComboName = "";
        Resolve(new[] { (el, ability) }, c, h.Hand);
        _energy.NotifyCast(c.Cost * (1f + h.Charge));
    }

    void Resolve((Polarity el, AbilityDef ab)[] list, Ctx c, Hand hand)
    {
        CastsFired++;
        LastCost = c.Cost;
        LastTarget = c.Collider as Node3D;
        LastHitPoint = c.End;
        LastZone = null;
        LastHand = hand;
        LastAbility = string.Join("+", list.Select(t => t.ab.Id));
        // v5.7 (Oriid): any damaging power breaks a lamp it hits (Dawnlight's mend does no damage)
        if (c.Hit && !list.All(t => t.el == Polarity.Luminous) && IsInsideTree())
        {
            if (Remiris.AI.BreakableLamp.HitCollider(c.Collider, GetTree(), "power")) LampBreaks++;
            else LampBreaks += Remiris.AI.BreakableLamp.HitInRadius(c.End, Constants.PowerLampBreakRadius, GetTree(), "power");
        }
        LastStruck.Clear(); LastHealed.Clear(); LastHealedSelf = 0f; LastShockTotal = 0f; LastImpulse = 0f;
        _pot = Potency(c.Charge) * (list.Any(t => Lent(t.el)) ? 0.5f : 1f); LastPotency = _pot;
        _castHand = hand;
        SpellCharge = c.Charge;
        try
        {
            foreach (var (el, ab) in list)
            {
                CastsByPolarity[el]++;
                switch (ab.Id)
                {
                    case "ice_frost": Frost(c); break;
                    case "fire_ignite": Ignite(c); break;
                    case "elec_shock": Shock(c); break;
                    case "light_mend": Mend(c); break;
                    case "grav_well": Well(c); break;
                    case "res_repel": Repel(c); break;
                    case "aqua_douse": Douse(c); break;   // v6
                    case "elec_load": LoadCharge(c); break;        // v9: back by Oriid's card 12/03
                    case "light_shroud": ShroudCast(c); break;
                    case "res_weld_prop": WeldProp(c); break;
                    default: Say($"{ab.Name}: no handler yet"); break;
                }
                if (el == Polarity.Thermal && c.Hit) DryMud(c.End, LiveTuning.AquaSprayRadius);   // v6 (A-4): fire dries mud
                var fromHand = CircleCenter(hand);
                LastCastFrom = fromHand;
                if (el == Polarity.Electrostatic) PolarityFx.Arc(World, fromHand, c.End, PolarityVisuals.Color(el), 0.35f, 9);   // 12/11: a crackling bolt, not a pink line
                else ShowStreak(fromHand, c.End, PolarityVisuals.Color(el));
                if (c.Hit && c.Host is { Living: true } && el is Polarity.Electrostatic or Polarity.Thermal or Polarity.Kinetic)   // 12/10: the limb it met
                    PartStatus.Land(c.Collider as Node, c.End, _owner.GlobalPosition, el == Polarity.Electrostatic ? PartStatus.Kind.Shock : el == Polarity.Thermal ? PartStatus.Kind.Burn : PartStatus.Kind.Frost, _owner);
                if (c.Hit) StampImpactSeal(c.End, c.Normal, el);
                OnCast?.Invoke(el, c.Charge, c.End, c.Normal, c.Hit);
            }
        }
        finally
        {
            _pot = 1f; SpellCharge = null;
            LogCast(hand, c.Charge, c.Charge >= 0.5f, PowerDualActive ? "TC" : c.Charge >= 0.5f ? "SPH" : "SPL");
        }
    }

    string _castLabel;
    string _castMode;
    bool _castLogged;

    /// <summary>One cast line. The first call for a cast wins so a later rename does not write a second line.</summary>
    void LogCast(Hand hand, float charge, bool heavy, string mode)
    {
        if (mode == "TC" && _owner is Remiris.Player.PlayerController) Remiris.Systems.Achievements.Note("twin_cast");   // v9 round 5
        if (_castLogged) return;
        _castLogged = true;
        if (!Remiris.Debugging.SessionLog.Enabled) return;
        Remiris.Debugging.SessionLog.Cast(
            Elements.Name(CastPower(hand)),
            hand == Hand.Left ? "left" : "right",
            heavy ? "heavy" : "light",
            _castMode ?? mode,
            Mathf.Clamp(charge, 0f, 1f),
            _castLabel ?? LastComboName ?? "",
            PowerDualActive);
    }

    // ------------------------------------------------------------------ v5.1 PAIR COMBOS
    /// <summary>
    /// Both hands released together (or the second within DualWindow). The hands always hold the two sides of one
    /// pair, so every dual is that pair's combo; the side that began charging FIRST picks which (ties: primary hand).
    /// Strength scales with the average charge of both hands. Both magazines pay their base cost.
    ///   Thermal  Pyre first = EXPLOSION at the hit (size by charge)       Hoarfrost first = MIST cloud (stealth)
    ///   Radiant  Dawnlight first = LIGHTSTEP ground dash (v6.2.9) / Radiant Step aimed teleport   Volt first = CHAIN LIGHTNING
    ///   Gravitic Draw first = COLLAPSE then blast                         Thrum first = BLAST then collapse (GW proposal)
    /// </summary>
    /// <summary>v6.2.1: dual-release syncs fired by the still-held hand, and which hand fired the last one.</summary>
    public int DualReleaseSyncs { get; private set; }
    public bool LastSyncHeavy { get; private set; }
    public bool LastSyncPlaceholderHeavy { get; private set; }
    public Polarity? LastSyncHeldPower { get; private set; }
    public bool LastSyncSameFrame { get; private set; }
    public Hand? LastSyncFiredBy { get; private set; }

    void FirePairCombo(HandState firer = null)
    {
        var first = FirstCharged();
        var second = Other(first);
        var a = SelectedFor(first.Hand); var b = SelectedFor(second.Hand);
        float charge = (_left.Charge + _right.Charge) * 0.5f;
        if (a == b) { var f = firer ?? first; f.Charge = (_left.Charge + _right.Charge) * 0.5f; FireSingle(f); return; }   // same power in both hands -> one cast (v6.2.1: from the held hand, average charge)
        DualCasts++;
        LastDualHold = _clock - Mathf.Max(_left.ChargeStart, _right.ChargeStart);   // v6.2.1 (t89u): time since BOTH hands were charging
        bool heavy = IsHeavyHold(LastDualHold);   // strength still = averaged charge
        // v6.2.1 (Oriid t91u): the HELD power (the hand still held, which fires) selects the sync. Same-frame release = no held
        // power -> fall back to the PRIMARY hand's power (flagged judgement call).
        LastSyncSameFrame = firer == null;
        LastSyncHeldPower = firer != null ? SelectedFor(firer.Hand) : SelectedFor(PrimaryHand);
        var reaction = SyncFor(a, b, heavy, LastSyncHeldPower);
        LastSyncHeavy = heavy; LastSyncPlaceholderHeavy = reaction.PlaceholderHeavy;
        var c = Aim(charge, RangeOf(a));
        float ca = BaseCost(a, charge), cb = BaseCost(b, charge);
        if (!_energy.TrySpendTogether(a, ca, b, cb)) { Say(_energy.LastFail); OnCastRefused?.Invoke(_energy.LastFail); return; }
        c.Cost = DebugSettings.UnlimitedPowers ? 0f : ca + cb;

        CastsFired++;
        CastsByPolarity[a]++; CastsByPolarity[b]++;
        LastCost = c.Cost; LastTarget = c.Collider as Node3D; LastHitPoint = c.End; LastZone = null; LastAquaField = null; LastHand = (firer ?? first).Hand;
        LastStruck.Clear(); LastHealed.Clear(); LastComboDamage.Clear(); LastComboField = null;
        LastDual = "combo"; LastComboFirst = a; LastComboCharge = charge; LastPotency = Potency(charge);
        LastAbility = $"combo:{a}>{b}";
        _castHand = (firer ?? first).Hand;
        LastComboName = reaction.Name;
        Remiris.Audio.SoundFeel.Reaction(reaction.Name, c.End);   // sound feel 12/16: the reaction's accent over both casts
        _castLogged = false;
        LogCast((firer ?? first).Hand, charge, heavy, "DC");
        OnMessage?.Invoke($"SYNC: {reaction.Name}");   // v6: casting with both hands = "sync" (UI term)
        Remiris.Skills.ComboGlyphs.NotifyReaction(reaction.Name, heavy);   // v6.1: glyph popup + log (v6.2.1: + light / heavy)
        if (c.Hit && IsInsideTree())   // v5.7: a reaction is a damaging hit - lamps near the impact break
            LampBreaks += (Remiris.AI.BreakableLamp.HitCollider(c.Collider, GetTree(), "power") ? 1 : 0) + Remiris.AI.BreakableLamp.HitInRadius(c.End, Constants.PowerLampBreakRadius * 2f, GetTree(), "power");
        SpellCharge = charge;
        SyncScale = reaction.Scale;
        try
        {
            switch (reaction.Kind)
            {
                case ReactionKind.Explosion: ComboExplosion(c); break;
                case ReactionKind.Mist: ComboMist(c); break;
                case ReactionKind.Lightstep: ComboLightstep(c); break;
                case ReactionKind.ChainLightning: ComboBolt(c); break;
                case ReactionKind.Collapse: ComboCollapse(c, drawFirst: true); break;
                case ReactionKind.SteamVeil: ComboSteamVeil(c); break;            // v6 Aqua reactions (WB-G11 proposed)
                case ReactionKind.BlackIce: ComboBlackIce(c); break;
                case ReactionKind.ConductiveSurge: ComboConductiveSurge(c); break;
                case ReactionKind.PrismMist: ComboPrismMist(c); break;
                case ReactionKind.Maelstrom: ComboMaelstrom(c); break;
                case ReactionKind.BreakerWave: ComboBreakerWave(c); break;
                case ReactionKind.LightningStrike: ComboLightningStrike(c); break;
                case ReactionKind.LightningStrikeChain: ComboLightningStrike(c); ComboBoltFromStrike(c); break;   // t91u: strike + chain
                case ReactionKind.RadiantStep: ComboLightstep(c, radiant: true); break;   // v6.2.1 heavy Radiant
                default: ComboCollapse(c, drawFirst: false); break;
            }
        }
        finally { SpellCharge = null; SyncScale = 1f; }
        // both elements' streaks / impact seals, the second offset so both read
        var pairFrom = CircleCenter(first.Hand);
        LastCastFrom = pairFrom;
        ShowStreak(pairFrom, c.End, PolarityVisuals.Color(a));
        if (c.Hit)
        {
            StampImpactSeal(c.End, c.Normal, a);
            var off = c.Normal.Cross(Mathf.Abs(c.Normal.Y) > 0.95f ? Vector3.Right : Vector3.Up).Normalized() * 0.9f;
            StampImpactSeal(c.End, c.Normal, b, off);
        }
        OnCast?.Invoke(a, charge, c.End, c.Normal, c.Hit);
        OnCast?.Invoke(b, charge, c.End, c.Normal, c.Hit);
        _energy.NotifyCast(c.Cost * (1f + charge));
    }

    // ------------------------------------------------------------------ v5.7 reaction lookup: ANY left + right combination
    public enum ReactionKind { Explosion, Mist, Lightstep, ChainLightning, Collapse, Recoil, SteamVeil, BlackIce, ConductiveSurge, PrismMist, Maelstrom, BreakerWave, LightningStrike, LightningStrikeChain, RadiantStep }
    /// <summary>v6.2.1: Heavy = the heavy slot; Scale = strength / radius multiplier (1.5 on PLACEHOLDER heavies).</summary>
    public readonly record struct Reaction(string Name, ReactionKind Kind, bool SameFamily, bool Heavy = false, float Scale = 1f, bool PlaceholderHeavy = false);

    /// <summary>v6.2.1 (Oriid t89u): LIGHT when both hands charged together for at most LightSyncMaxDualHold s at the first release, HEAVY longer.</summary>
    public static bool IsHeavyHold(float dualHold) => dualHold > LiveTuning.LightSyncMaxDualHold + 1e-3f;
    public float LastDualHold { get; private set; }

    /// <summary>v6.2.1: same-family syncs by PAIR (no first-charged order): (light, heavy).</summary>
    public static readonly Dictionary<ElementPair, (Reaction light, Reaction heavy)> FamilySyncs = new()
    {
        { ElementPair.B, (new("Chain lightning", ReactionKind.ChainLightning, true), new("Lightning Strike", ReactionKind.LightningStrike, true, true)) },   // Radiant (Oriid pt87u)
        { ElementPair.A, (new("Mist cloud", ReactionKind.Mist, true), new("Thermal explosion", ReactionKind.Explosion, true, true)) },   // Thermal: judgement call - the two old effects split light / heavy
        { ElementPair.C, (new("Recoil burst", ReactionKind.Recoil, true), new("Gravity collapse", ReactionKind.Collapse, true, true)) },   // Gravitic: same judgement call
    };

    /// <summary>v6.2.1: the sync for a pair at light or heavy. Order of the two powers doesn't matter any more.</summary>
    /// <summary>v6.2.1 (Oriid t91u): per-HELD-POWER syncs, keyed (pair, heavy, held power). Missing keys fall back to the pair-only entry.</summary>
    public static readonly Dictionary<((Polarity, Polarity) pair, bool heavy, Polarity held), Reaction> HeldSyncs = new()
    {
        { (Key(Polarity.Luminous, Polarity.Electrostatic), false, Polarity.Electrostatic), new("Chain lightning", ReactionKind.ChainLightning, true) },
        { (Key(Polarity.Luminous, Polarity.Electrostatic), true,  Polarity.Electrostatic), new("Lightning Strike", ReactionKind.LightningStrikeChain, true, true) },
        { (Key(Polarity.Luminous, Polarity.Electrostatic), false, Polarity.Luminous),      new("Lightstep", ReactionKind.Lightstep, true) },
        { (Key(Polarity.Luminous, Polarity.Electrostatic), true,  Polarity.Luminous),      new("Radiant step", ReactionKind.RadiantStep, true, true) },
    };

    public static Reaction SyncFor(Polarity a, Polarity b, bool heavy, Polarity? held)
    {
        if (held is Polarity hp && HeldSyncs.TryGetValue((Key(a, b), heavy, hp), out var hs)) return hs;
        return SyncFor(a, b, heavy);
    }

    public static Reaction SyncFor(Polarity a, Polarity b, bool heavy)
    {
        if (Elements.PairOf(a) == Elements.PairOf(b) && a != b && FamilySyncs.TryGetValue(Elements.PairOf(a), out var fam)) return heavy ? fam.heavy : fam.light;
        var light = AquaReactions.TryGetValue(Key(a, b), out var aq) ? aq : CrossReactions.TryGetValue(Key(a, b), out var r) ? r : new Reaction("Sync burst", ReactionKind.Recoil, false);
        return heavy ? light with { Heavy = true, Scale = LiveTuning.PlaceholderHeavyScale, PlaceholderHeavy = true } : light;   // PLACEHOLDER heavy = light x1.5
    }

    /// <summary>
    /// v5.7 free mixing: the reaction for any two different powers released together. Same family = the v5.1 pair combo,
    /// decided by the power charged FIRST (unchanged). Cross-family = one reaction per unordered combination
    /// (PROTOTYPE names / effects reuse the six combo effects - placeholders until Oriid defines each cross reaction).
    /// </summary>
    /// <summary>v5.7 compat: the LIGHT sync for a pair (v6.2.1: order no longer matters).</summary>
    public static Reaction ReactionFor(Polarity first, Polarity second) => SyncFor(first, second, false);
    static (Polarity, Polarity) Key(Polarity a, Polarity b) => a <= b ? (a, b) : (b, a);
    /// <summary>The 12 cross-family combinations (order doesn't matter). PROTOTYPE - see README "questions for Oriid".</summary>
    public static readonly Dictionary<(Polarity, Polarity), Reaction> CrossReactions = new()
    {
        { Key(Polarity.Kinetic, Polarity.Electrostatic),       new("Frozen chain",   ReactionKind.ChainLightning, false) },   // Hoarfrost + Volt
        { Key(Polarity.Kinetic, Polarity.Luminous),            new("Glitter mist",   ReactionKind.Mist,           false) },   // Hoarfrost + Dawnlight
        { Key(Polarity.Kinetic, Polarity.Gravitational),       new("Hail well",      ReactionKind.Collapse,       false) },   // Hoarfrost + Draw
        { Key(Polarity.Kinetic, Polarity.Resonant),            new("Shatter blast",  ReactionKind.Recoil,         false) },   // Hoarfrost + Thrum
        { Key(Polarity.Thermal, Polarity.Electrostatic),       new("Plasma burst",   ReactionKind.Explosion,      false) },   // Pyre + Volt
        { Key(Polarity.Thermal, Polarity.Luminous),            new("Solar flare",    ReactionKind.Explosion,      false) },   // Pyre + Dawnlight
        { Key(Polarity.Thermal, Polarity.Gravitational),       new("Firestorm",      ReactionKind.Collapse,       false) },   // Pyre + Draw
        { Key(Polarity.Thermal, Polarity.Resonant),            new("Flame wave",     ReactionKind.Recoil,         false) },   // Pyre + Thrum
        { Key(Polarity.Electrostatic, Polarity.Gravitational), new("Storm well",     ReactionKind.Collapse,       false) },   // Volt + Draw
        { Key(Polarity.Electrostatic, Polarity.Resonant),      new("Thunderclap",    ReactionKind.ChainLightning, false) },   // Volt + Thrum
        { Key(Polarity.Luminous, Polarity.Gravitational),      new("Lightstep pull", ReactionKind.Lightstep,      false) },   // Dawnlight + Draw
        { Key(Polarity.Luminous, Polarity.Resonant),           new("Radiant step",   ReactionKind.Lightstep,      false) },   // Dawnlight + Thrum
    };
    /// <summary>HUD / announce: the reaction the two hands would make (charge-order independent for cross pairs; same
    /// family shows the left-first / right-first names).</summary>
    public static string ReactionName(Polarity left, Polarity right)
    {
        if (left == right) return "same power twice - one cast";
        var r = ReactionFor(right, left);
        return $"{r.Name} / {SyncFor(left, right, true).Name} (heavy)";
    }

    /// <summary>Combo names (PROTOTYPE), keyed by the element charged first.</summary>
    public static string ComboName(Polarity first) => first switch
    {
        Polarity.Thermal => "Thermal explosion",
        Polarity.Kinetic => "Mist cloud",
        Polarity.Luminous => "Lightstep",
        Polarity.Electrostatic => "Chain lightning",
        Polarity.Gravitational => "Gravity collapse",
        _ => "Recoil burst",
    };

    /// <summary>v6.2.1: x strength / radius for PLACEHOLDER heavy syncs (1 otherwise).</summary>
    public float SyncScale { get; private set; } = 1f;
    float L(float a, float b, float t) => Mathf.Lerp(a, b, Mathf.Clamp(t, 0f, 1f)) * SyncScale;

    IEnumerable<StatusHost> LivingFoes() => StatusHost.All.ToArray().Where(h => h.IsInsideTree() && h.Body != null && h.Body != _owner && !h.IsAlly
        && HealthComponent.FindOn(h.Body) is { IsDead: false });

    /// <summary>Pyre charged first: fire + ice meet and burst at the hit. Damage / push fall off to 50 % at the rim;
    /// flammables in the blast catch heat. Allies are spared; you are shoved (no damage) if you stand inside.</summary>
    void ComboExplosion(Ctx c)
    {
        if (!c.Hit) { Say($"Fire and ice meet in empty air and hiss out (cost {c.Cost:0.0})"); return; }
        float t = c.Charge, r = L(LiveTuning.ExplosionRadiusMin, LiveTuning.ExplosionRadiusMax, t);
        float dmg = L(LiveTuning.ExplosionDamageMin, LiveTuning.ExplosionDamageMax, t), push = L(LiveTuning.ExplosionPushMin, LiveTuning.ExplosionPushMax, t);
        LastComboRadius = r;
        var at = c.End + c.Normal * 0.3f;
        foreach (var f in new[] { 1.4f * r / 3f, 0.8f * r / 3f })
            PolarityFx.Burst(World, at, Polarity.Thermal, false, f);
        var ring = PolarityFx.Ring(World, at, PolarityVisuals.Color(Polarity.Thermal), r, 0.6f); ring.RotationDegrees = new Vector3(90, 0, 0);
        PolarityFx.Ring(World, at, PolarityVisuals.Color(Polarity.Kinetic), r * 0.7f, 0.5f).RotationDegrees = new Vector3(90, 0, 0);
        var fx = PolarityFx.Pulse(World, at, 1.0f);
        var l = PolarityFx.Light(PolarityVisuals.Status(StatusIds.Burn), 10f, r + 4f); fx.AddChild(l); fx.FadeLight = l;
        int bodies = Blast(at, r, push, dmg, heat: true, heavyImpact: true);
        Say($"THERMAL EXPLOSION r {r:0.0} m: {LastComboDamage.Count} hurt ({string.Join(", ", LastComboDamage.Select(kv => $"{kv.Key.Name} -{kv.Value:0}"))}), {bodies} bodies thrown ({t * 100f:0}% charge, cost {c.Cost:0.0})");
    }

    /// <summary>Shared radial blast: push loose bodies out (velocity change, so heavy crates move too), damage living
    /// non-allies, knock back players. Returns the number of rigid bodies thrown.</summary>
    int Blast(Vector3 at, float r, float push, float dmg, bool heat, bool heavyImpact = false)
    {
        // Potency is applied by the caller. Same-power damage is applied once here.
        dmg = ScalePower(dmg);
        int bodies = 0;
        using var q = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = r }, Transform = new Transform3D(Basis.Identity, at), CollideWithBodies = true };
        var seen = new HashSet<ulong>();
        foreach (var hit in _owner.GetWorld3D().DirectSpaceState.IntersectShape(q, 64))
        {
            if (hit["collider"].AsGodotObject() is not Node3D n || !seen.Add(n.GetInstanceId())) continue;
            var to = n.GlobalPosition + Vector3.Up * 0.4f - at;
            float dist = to.Length();
            float fall = 1f - 0.5f * Mathf.Clamp(dist / r, 0f, 1f);
            var dir = (to.LengthSquared() < 0.01f ? Vector3.Up : to.Normalized()) + Vector3.Up * 0.35f;
            dir = dir.Normalized();
            var host = StatusHost.FindOn(n);
            if (n is RigidBody3D rb && !rb.Freeze)
            {
                if (rb.IsInGroup("ally")) continue;
                rb.Sleeping = false;
                rb.ApplyCentralImpulse(dir * push * fall * rb.Mass);
                bodies++;
            }
            else if (n is IKnockbackable kb) kb.ApplyKnockback(dir * push * fall);
            if (heavyImpact) BreakPiece.Offer(n, BreakKind.Force, at, dir * push);
            if (n == _owner || host == null || host.IsAlly) continue;
            if (heat && host.Profile.Flammable) host.Apply(StatusIds.HeatWrite);
            var hp = HealthComponent.FindOn(n);
            if (hp != null && !hp.IsDead && dmg > 0f) { float d = dmg * fall; hp.Damage(d, _owner); LastComboDamage[n] = d; }
        }
        return bodies;
    }

    /// <summary>Hoarfrost charged first: ice and fire make a mist cloud at the hit. Inside it hosts are shrouded and
    /// anything (you included) is near-invisible to sight checks (Detection), so enemies lose track - stealth / evasion.</summary>
    void ComboMist(Ctx c)
    {
        if (!c.Hit) { Say($"Fire and ice meet in empty air - the steam drifts away (cost {c.Cost:0.0})"); return; }
        float t = c.Charge, r = L(LiveTuning.MistRadiusMin, LiveTuning.MistRadiusMax, t), life = L(LiveTuning.MistDurationMin, LiveTuning.MistDurationMax, t);
        LastComboRadius = r;
        var z = new FieldZone { Kind = FieldZoneKind.Mist, Radius = r, Lifetime = life, Owner3D = _owner, TopLevel = true };
        z.Position = c.End + c.Normal * 0.2f + Vector3.Up * Mathf.Min(1.2f, r * 0.3f);
        World.AddChild(z);
        LastZone = z;
        // playtest 12/10 (Oriid): the red/white split disc at impacts is gone
        Say($"MIST CLOUD r {r:0.0} m for {life:0} s: inside it you (and anything) are hidden - enemies lose track ({t * 100f:0}% charge, cost {c.Cost:0.0})");
    }

    /// <summary>v6.2.9 Lightstep = ground teleport-dash (horizontal, follows floor, stops at walls, carries over ledges).
    /// Radiant Step (radiant:true) stays the aimed teleport. VFX/SFX unchanged.</summary>
    void ComboLightstep(Ctx c, bool radiant = false)
    {
        if (radiant) { ComboRadiantStep(c); return; }
        ComboLightstepDash(c);
    }

    void ComboRadiantStep(Ctx c)
    {
        float t = c.Charge;
        var from = _owner.GlobalPosition;
        var land = ResolveAimLanding();
        AimPreviewPoint = land.Point;
        AimPreviewMark = land.Mark;
        if (!land.WillMove)
        {
            LastTeleportFrom = from; LastTeleportTo = from;
            LastLightstepAirborne = false; LastLightstepDir = Vector3.Zero; LastLightstepDistance = 0f;
            Say($"AIMED TELEPORT stayed put ({land.Mark}). The reticle point is not a clear landing ({t * 100f:0}% charge, cost {c.Cost:0.0})");
            return;
        }
        PlayLightstepFx(from, land.Point, radiant: true);
        LastTeleportFrom = from; LastTeleportTo = land.Point;
        LastLightstepAirborne = land.WillMove && !land.Supported;
        var travel = land.Point - from;
        LastLightstepDir = travel.LengthSquared() > 0.0001f ? travel.Normalized() : Vector3.Zero;
        LastLightstepDistance = travel.Length();
        if (AimBounced) TeleportBounces++;
        ApplyTeleport(land.Point, Vector3.Zero);
        Say($"AIMED TELEPORT {LastLightstepDistance:0.0} m {land.Mark} ({t * 100f:0}% charge, cost {c.Cost:0.0})");
    }

    const float LightstepStep = 0.25f;
    const float LightstepMaxStepUp = 0.5f;   // normal step / stair height
    const float LightstepLedgeMomentum = 5f; // m/s forward when carrying over a ledge

    void ComboLightstepDash(Ctx c)
    {
        float t = c.Charge;
        float tuned = L(LiveTuning.LightstepDashMin, LiveTuning.LightstepDashMax, t);
        float stepCap = LiveTuning.Get("cast.flash_step_max", Constants.FlashStepMax);
        float maxD = Mathf.Min(tuned, stepCap);
        var from = _owner.GlobalPosition;
        var dir = ResolveDashDir();
        LastLightstepDir = dir;
        var space = _owner.GetWorld3D().DirectSpaceState;
        var ex = new Godot.Collections.Array<Rid> { _owner.GetRid() };
        var shape = new CapsuleShape3D { Radius = Constants.CapsuleRadius * 0.9f, Height = Constants.CapsuleHeight * 0.9f };

        Vector3 pos = from;
        float lastFloorY = from.Y;
        float traveled = 0f;
        bool overLedge = false;
        string why = "dash";

        while (traveled + 0.001f < maxD)
        {
            float dt = Mathf.Min(LightstepStep, maxD - traveled);
            var next = pos + dir * dt;
            // wall / tall obstacle: horizontal capsule motion
            if (BlockedByWall(space, ex, shape, pos, next))
            {
                why = "stopped by wall";
                break;
            }
            // floor follow
            var floorHit = RayFloor(space, ex, next);
            if (floorHit.HasValue)
            {
                float fy = floorHit.Value;
                float rise = fy - lastFloorY;
                if (rise > LightstepMaxStepUp)
                {
                    why = "stopped by step";
                    break;
                }
                next.Y = fy + 0.05f;
                lastFloorY = fy;
                overLedge = false;
            }
            else
            {
                // no floor — carry over the ledge; keep last floor height, do not stop
                next.Y = lastFloorY;
                overLedge = true;
                why = "over ledge";
            }
            pos = next;
            traveled += dt;
        }

        Vector3 dest = pos;
        Vector3 vel = overLedge ? dir * LightstepLedgeMomentum : Vector3.Zero;
        // if we never left the start (blocked immediately), stay put
        if (Flat(dest - from).LengthSquared() < 0.01f) { dest = from; vel = Vector3.Zero; why = "no room"; overLedge = false; }

        PlayLightstepFx(from, dest, radiant: false);
        LastTeleportFrom = from; LastTeleportTo = dest;
        LastLightstepAirborne = overLedge; LastLightstepDistance = Flat(dest - from).Length();
        ApplyTeleport(dest, vel);
        Say($"LIGHTSTEP {LastLightstepDistance:0.0} m {why} ({t * 100f:0}% charge, cost {c.Cost:0.0})");
    }

    Vector3 ResolveDashDir()
    {
        Vector2 stick = MoveStick?.Invoke() ?? Vector2.Zero;
        if (stick.LengthSquared() > 0.04f)
        {
            var basis = ViewBasis?.Invoke() ?? _owner.GlobalBasis;
            var wish = basis * new Vector3(stick.X, 0f, stick.Y);
            wish.Y = 0f;
            if (wish.LengthSquared() > 0.01f) return wish.Normalized();
        }
        var face = -_owner.GlobalBasis.Z; face.Y = 0f;
        return face.LengthSquared() > 0.01f ? face.Normalized() : Vector3.Forward;
    }

    static Vector3 Flat(Vector3 v) { v.Y = 0f; return v; }

    bool BlockedByWall(PhysicsDirectSpaceState3D space, Godot.Collections.Array<Rid> ex, CapsuleShape3D shape, Vector3 from, Vector3 to)
    {
        var midFrom = from + Vector3.Up * (Constants.CapsuleHeight * 0.5f + 0.06f);
        var midTo = to + Vector3.Up * (Constants.CapsuleHeight * 0.5f + 0.06f);
        using var mq = new PhysicsShapeQueryParameters3D
        {
            Shape = shape,
            Transform = new Transform3D(Basis.Identity, midFrom),
            Motion = midTo - midFrom,
            Exclude = ex,
            CollideWithBodies = true,
            CollideWithAreas = false,
        };
        var hit = space.CastMotion(mq);
        // CastMotion returns [safe, unsafe] fractions; safe < 1 means blocked before end
        if (hit.Length >= 1 && (float)hit[0] < 0.999f)
        {
            // confirm it's a wall-ish hit (not a shallow ramp): sample at unsafe
            float unsafeFrac = hit.Length >= 2 ? (float)hit[1] : (float)hit[0];
            var at = midFrom.Lerp(midTo, Mathf.Clamp(unsafeFrac, 0f, 1f));
            using var sq = new PhysicsShapeQueryParameters3D { Shape = shape, Transform = new Transform3D(Basis.Identity, at), Exclude = ex };
            var cols = space.IntersectShape(sq, 4);
            foreach (var col in cols)
            {
                // if anything solid overlaps the capsule mid-path, treat as wall
                return true;
            }
            return true;
        }
        return false;
    }

    float? RayFloor(PhysicsDirectSpaceState3D space, Godot.Collections.Array<Rid> ex, Vector3 at)
    {
        using var dq = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 1.2f, at + Vector3.Down * 6f);
        dq.Exclude = ex;
        var floor = space.IntersectRay(dq);
        if (floor.Count == 0) return null;
        return ((Vector3)floor["position"]).Y;
    }

    void PlayLightstepFx(Vector3 from, Vector3 dest, bool radiant)
    {
        PolarityFx.Burst(World, from + Vector3.Up, Polarity.Luminous, false, 1.0f);
        PolarityFx.Arc(World, from + Vector3.Up, dest + Vector3.Up, PolarityVisuals.Color(Polarity.Luminous), 0.5f, 9);
        PolarityFx.Burst(World, dest + Vector3.Up, Polarity.Luminous, false, 1.2f);
        if (radiant) PolarityFx.Burst(World, dest + Vector3.Up, Polarity.Luminous, false, 2.0f);
    }

    void ApplyTeleport(Vector3 dest, Vector3 vel)
    {
        if (TeleportOwnerEx != null) TeleportOwnerEx(dest, vel);
        else if (TeleportOwner != null) TeleportOwner(dest);
        else { _owner.GlobalPosition = dest; _owner.Velocity = vel; }
    }

    struct AimLanding
    {
        public Vector3 Point;
        public string Mark;
        public bool WillMove;
        public bool Supported;
        public bool HasGround;
        public Vector3 GroundPoint;
        public Vector3 GroundNormal;
        public Vector3 SurfaceNormal;
    }

    struct EyeLook
    {
        public Vector3 Eye, Dir, End, Normal, Reticle;
        public bool Hit, Floor;
        public GodotObject Collider;
    }

    Godot.Collections.Array<Rid> AimExclude() => new() { _owner.GetRid() };

    /// <summary>
    /// The reticle picks a world point. The gameplay ray starts at the head and goes toward that point.
    /// A floor hit under the feet is the ground the body is standing on, not a target, so it is skipped.
    /// </summary>
    /// <summary>The foe a cast bent onto last (power aim assist), or null.</summary>
    public Node3D LastAimBent { get; private set; }
    /// <summary>Tests: where a cast of this reach would aim now (lock and power aim assist applied).</summary>
    public Vector3 DebugAim(float range) => LookFromEye(range, assistLock: true).Reticle;

    /// <summary>The living foe nearest the view centre inside the cone and the cast's reach, in clear sight.</summary>
    Node3D PowerAimPick(Vector3 camPos, Vector3 camDir, float range, float coneDeg)
    {
        float cone = Mathf.DegToRad(coneDeg);
        range = Mathf.Min(range, LiveTuning.Get("spirit.radius", Constants.SpiritRadius) - 2f);   // never bend onto a foe the cast would fizzle at
        Node3D best = null; float bestA = cone;
        var space = _owner.GetWorld3D().DirectSpaceState;
        foreach (var h in StatusHost.All.ToArray())
        {
            if (h == null || !IsInstanceValid(h) || !h.IsInsideTree() || h.IsAlly || h.Body == null || h.Body == _owner) continue;
            if (HealthComponent.FindOn(h.Body) is not { IsDead: false }) continue;
            var to = LockOn.AimPoint(h.Body) - camPos;
            if (to.Length() > range + 2f) continue;
            float a = camDir.AngleTo(to);
            if (a > bestA) continue;
            using var q = PhysicsRayQueryParameters3D.Create(EyeOrigin(), LockOn.AimPoint(h.Body));
            q.Exclude = AimExclude();
            var hit = space.IntersectRay(q);
            if (hit.Count > 0 && hit["collider"].AsGodotObject() != h.Body) continue;
            best = h.Body; bestA = a;
        }
        return best;
    }

    EyeLook LookFromEye(float range, bool assistLock)
    {
        var eye = EyeOrigin();
        var cam = _camera?.Invoke();
        var camDir = cam != null ? -cam.GlobalBasis.Z : -_owner.GlobalBasis.Z;
        if (camDir.LengthSquared() < 0.0001f) camDir = Vector3.Forward;
        camDir = camDir.Normalized();
        var space = _owner.GetWorld3D().DirectSpaceState;
        var ex = AimExclude();
        Vector3 reticle = (cam != null ? cam.GlobalPosition : eye) + camDir * range;
        Vector3 reticleNormal = Vector3.Up;
        GodotObject reticleBody = null;
        bool gotReticle = false;
        if (cam != null)
        {
            using var rq = PhysicsRayQueryParameters3D.Create(cam.GlobalPosition, cam.GlobalPosition + camDir * (range + 8f));
            rq.Exclude = ex;
            var rh = space.IntersectRay(rq);
            if (rh.Count > 0)
            {
                var at = (Vector3)rh["position"];
                var n = (Vector3)rh["normal"];
                bool floorUnderFeet = n.Y > 0.7f && Flat(at - _owner.GlobalPosition).Length() < 0.5f;
                if (!floorUnderFeet)
                {
                    reticle = at;
                    reticleNormal = n;
                    reticleBody = rh["collider"].AsGodotObject();
                    gotReticle = true;
                }
            }
        }
        if (assistLock)
        {
            LastAimedAtLock = false;
            var lockT = LockTarget?.Invoke();
            if (lockT != null && IsInstanceValid(lockT) && lockT.IsInsideTree())
            {
                var aim = LockOn.AimPoint(lockT);
                if (eye.DistanceTo(aim) <= range) { reticle = aim; reticleBody = lockT; gotReticle = true; LastAimedAtLock = true; }
            }
        }
        LastAimBent = null;
        if (assistLock && !LastAimedAtLock && cam != null && Remiris.Core.CombatAssists.PowerAimCone > 0f)
        {   // combat accessibility 12/04: power aim assist. A cast aimed near a foe bends onto them; a foe already under the reticle stays
            bool onFoe = reticleBody is Node rn && StatusHost.FindOn(rn) is { IsAlly: false } && HealthComponent.FindOn(rn) is { IsDead: false };
            var bent = onFoe ? null : PowerAimPick(cam.GlobalPosition, camDir, range, Remiris.Core.CombatAssists.PowerAimCone);
            if (bent != null)
            {
                reticle = LockOn.AimPoint(bent); reticleBody = bent; gotReticle = true;
                LastAimBent = bent; Remiris.Core.CombatAssists.PowerAimBends++;
            }
        }
        var to = reticle - eye;
        float dist = to.Length();
        var dir = dist > 0.05f ? to / dist : camDir;
        var end = eye + dir * Mathf.Max(range, dist);
        using var q = PhysicsRayQueryParameters3D.Create(eye, end);
        q.Exclude = ex;
        var hit = space.IntersectRay(q);
        var look = new EyeLook { Eye = eye, Dir = dir, End = end, Normal = Vector3.Up, Reticle = reticle };
        if (hit.Count > 0)
        {
            var at = (Vector3)hit["position"];
            var n = (Vector3)hit["normal"];
            bool floorUnderFeet = n.Y > 0.7f && Flat(at - _owner.GlobalPosition).Length() < 0.5f;
            bool closerThanReticle = dist < 0.05f || eye.DistanceTo(at) < dist - 0.2f;
            if (!floorUnderFeet && closerThanReticle)
            {
                look.Hit = true;
                look.End = at;
                look.Normal = n;
                look.Collider = hit["collider"].AsGodotObject();
                look.Floor = n.Y > 0.7f;
            }
        }
        if (!look.Hit && gotReticle)
        {
            look.Hit = true;
            look.End = reticle;
            look.Normal = reticleNormal;
            look.Collider = reticleBody;
            look.Floor = reticleNormal.Y > 0.7f;
        }
        LastEye = eye;
        LastEyeDir = dir;
        LastEyeHit = look.End;
        LastAimHitFloor = look.Hit && look.Floor;
        return look;
    }

    void RefreshEyeAim()
    {
        if (_owner == null || !_owner.IsInsideTree() || _camera == null) return;
        LookFromEye(Mathf.Max(8f, LiveTuning.RadiantRange), assistLock: false);
    }

    /// <summary>
    /// The range clock starts when the dual-heavy preview starts, not when a hand was first pressed.
    /// A banked fill does not reset it. Releasing, cancelling, or a menu ends the session, so the next aim starts at 25 m.
    /// </summary>
    void AdvanceAimRange(float d)
    {
        bool resolving = _together > 0f || (_dualFocus && ((_left != null && _left.Falling) || (_right != null && _right.Falling)));
        if (AimPreviewRelevant())
        {
            if (!_aimRangeLive) { AimRangeAge = 0f; _aimRangeLive = true; }
            else if (!resolving) AimRangeAge += d;
        }
        else
        {
            _aimRangeLive = false;
            AimRangeAge = 0f;
        }
        float u = Mathf.Clamp(AimRangeAge / Constants.HandCircleTraceSeconds, 0f, 1f);
        AimedRange = Mathf.Lerp(Constants.AimedTeleportStart, Constants.AimedTeleportMax, u);
    }

    /// <summary>
    /// The head ray still picks the reticle point. The feet are a separate capsule fit:
    /// a floor hit stands on that surface, open air keeps the eye on the ray, and a wall
    /// stops the body just off the face. Nothing here drops an air point onto the ground.
    /// </summary>
    AimLanding ResolveAimLanding()
    {
        var feet = _owner.GlobalPosition;
        var cam = _camera?.Invoke();
        if (cam == null)
            return new AimLanding { Point = feet, Mark = "invalid", WillMove = false, SurfaceNormal = Vector3.Up };
        float range = Mathf.Max(1f, AimedRange);
        var look = LookFromEye(range, assistLock: false);
        BodyCapsule(out float radius, out float height);
        float eyeLift = Mathf.Max(0.35f, look.Eye.Y - feet.Y);
        bool floorTarget = look.Hit && look.Floor && Flat(look.End - feet).Length() > 0.8f;
        Vector3 proposed;
        Vector3 surfaceN = Vector3.Up;
        AimPathPoints.Clear();
        AimPathPoints.Add(CircleCenter(DawnHand()));
        AimBounced = false;
        bool wallHit = look.Hit && !look.Floor && Mathf.Abs(look.Normal.Y) < 0.55f && look.Normal.LengthSquared() > 0.01f;
        // Only a glancing look, or a look up the face, bounces. Straight into a wall still stops on the near side.
        if (wallHit && Mathf.Abs(look.Dir.Dot(look.Normal.Normalized())) > Constants.DawnlightBounceHeadOn && look.Dir.Y < Constants.DawnlightBounceLookUp)
            wallHit = false;
        if (wallHit)
        {
            // Playtest 12/10 (Oriid): a teleport into a wall reflects off it, up and away, and goes a little farther.
            var n = look.Normal.Normalized();
            var r = look.Dir - 2f * look.Dir.Dot(n) * n;
            float used = look.Eye.DistanceTo(look.End);
            float left = Mathf.Max(0f, range - used) + LiveTuning.Get("dawnlight.bounce_bonus", Constants.DawnlightBounceBonus);
            if (r.LengthSquared() > 0.01f && left > 0.5f)
            {
                r = r.Normalized();
                var spaceB = _owner.GetWorld3D().DirectSpaceState;
                var start = look.End + n * (radius + 0.15f);
                var stop = start + r * left;
                using var bq = PhysicsRayQueryParameters3D.Create(start, stop);
                bq.Exclude = AimExclude();
                var bh = spaceB.IntersectRay(bq);
                AimPathPoints.Add(look.End + n * 0.05f);
                AimBounced = true;
                range += LiveTuning.Get("dawnlight.bounce_bonus", Constants.DawnlightBounceBonus);
                if (bh.Count > 0)
                {
                    var at = (Vector3)bh["position"];
                    var bn = ((Vector3)bh["normal"]).Normalized();
                    if (bn.Y > 0.55f) { surfaceN = bn; proposed = at + bn * 0.02f; }
                    else { surfaceN = bn; proposed = at - r * (radius + 0.12f) - Vector3.Up * (height * 0.5f); }
                }
                else proposed = stop - Vector3.Up * (height * 0.5f);
                var feetB = proposed;
                var deltaB = feetB - feet;
                if (deltaB.Length() > range) proposed = feet + deltaB.Normalized() * range;
                var shapeB = new CapsuleShape3D { Radius = radius * 0.9f, Height = height * 0.9f };
                var landedB = FitClearFrom(spaceB, AimExclude(), shapeB, height, start - Vector3.Up * (height * 0.5f), proposed, out bool pulledB);
                LastTravelBlocked = pulledB;
                string markB = pulledB && proposed.DistanceTo(landedB) > 0.45f ? "obstructed" : "valid";
                if (feet.DistanceTo(landedB) < 0.12f) return DescribeLanding(spaceB, AimExclude(), feet, "invalid", false, surfaceN);
                var outB = DescribeLanding(spaceB, AimExclude(), landedB, markB, true, surfaceN);
                AimPathPoints.Add(outB.Point + Vector3.Up * (height * 0.5f));
                return outB;
            }
        }
        if (floorTarget)
        {
            surfaceN = look.Normal.LengthSquared() > 0.01f ? look.Normal.Normalized() : Vector3.Up;
            proposed = look.End + surfaceN * 0.02f;
        }
        else if (look.Hit)
        {
            // The hit is a surface, not a place to put the feet. Sit the capsule just off it.
            surfaceN = look.Normal.LengthSquared() > 0.01f ? look.Normal.Normalized() : Vector3.Up;
            var center = look.End - look.Dir * (radius + 0.12f);
            proposed = center - Vector3.Up * (height * 0.5f);
        }
        else
        {
            // Open air. The ray end is the eye's target, so the feet sit one eye-height below it.
            proposed = look.End - Vector3.Up * eyeLift;
        }
        bool clamped = false;
        var delta = proposed - feet;
        float dist = delta.Length();
        if (dist > range && dist > 0.001f)
        {
            proposed = feet + delta / dist * range;
            clamped = true;
        }
        var space = _owner.GetWorld3D().DirectSpaceState;
        var ex = AimExclude();
        var shape = new CapsuleShape3D { Radius = radius * 0.9f, Height = height * 0.9f };
        var landed = FitClear(space, ex, shape, height, feet, proposed, out bool pulled);
        LastTravelBlocked = pulled;
        if (feet.DistanceTo(landed) < 0.12f)
            return DescribeLanding(space, ex, feet, "invalid", false, surfaceN);
        string mark = "valid";
        if (pulled && proposed.DistanceTo(landed) > 0.45f) mark = "obstructed";
        else if (clamped) mark = "out of range";
        AimPathPoints.Add(landed + Vector3.Up * (height * 0.5f));
        return DescribeLanding(space, ex, landed, mark, true, surfaceN);
    }

    /// <summary>The hand that holds Dawnlight (the held hand of a dual), else the primary hand.</summary>
    Hand DawnHand()
    {
        if (_left.WasDown && CastPower(Hand.Left) == Polarity.Luminous && !(_right.WasDown && CastPower(Hand.Right) == Polarity.Luminous && _pendingRel == _right)) return Hand.Left;
        if (_right.WasDown && CastPower(Hand.Right) == Polarity.Luminous) return Hand.Right;
        return PrimaryHand;
    }

    /// <summary>Like FitClear, but steps back toward a given start (the wall bounce point), not the body.</summary>
    Vector3 FitClearFrom(PhysicsDirectSpaceState3D space, Godot.Collections.Array<Rid> ex, CapsuleShape3D shape, float height, Vector3 from, Vector3 proposed, out bool pulled)
        => FitClear(space, ex, shape, height, from, proposed, out pulled);

    void BodyCapsule(out float radius, out float height)
    {
        radius = Constants.CapsuleRadius;
        height = Constants.CapsuleHeight;
        var node = _owner?.GetNodeOrNull<CollisionShape3D>("CollisionShape3D");
        if (node?.Shape is CapsuleShape3D cap && cap.Height > 0.3f && cap.Radius > 0.05f)
        {
            radius = cap.Radius;
            height = cap.Height;
        }
    }

    /// <summary>Steps back toward the body until the capsule fits. Does not search downward for a floor.</summary>
    Vector3 FitClear(PhysicsDirectSpaceState3D space, Godot.Collections.Array<Rid> ex, CapsuleShape3D shape, float height, Vector3 from, Vector3 proposed, out bool pulled)
    {
        if (FeetClear(space, ex, shape, height, proposed)) { pulled = false; return proposed; }
        pulled = true;
        float total = from.DistanceTo(proposed);
        if (total < 0.05f) return from;
        var dir = (proposed - from) / total;
        const float step = 0.2f;
        for (float back = step; back < total; back += step)
        {
            var p = proposed - dir * back;
            if (FeetClear(space, ex, shape, height, p)) return p;
        }
        return from;
    }

    bool FeetClear(PhysicsDirectSpaceState3D space, Godot.Collections.Array<Rid> ex, CapsuleShape3D shape, float height, Vector3 feet)
    {
        using var sq = new PhysicsShapeQueryParameters3D
        {
            Shape = shape,
            Transform = new Transform3D(Basis.Identity, feet + Vector3.Up * (height * 0.5f + 0.04f)),
            Exclude = ex,
        };
        return space.IntersectShape(sq, 1).Count == 0;
    }

    /// <summary>Support is a short probe under the feet. The longer probe only feeds the air drop line.</summary>
    AimLanding DescribeLanding(PhysicsDirectSpaceState3D space, Godot.Collections.Array<Rid> ex, Vector3 point, string mark, bool will, Vector3 surfaceN)
    {
        bool supported = false;
        Vector3 supportN = Vector3.Up;
        using var probe = PhysicsRayQueryParameters3D.Create(point + Vector3.Up * 0.12f, point + Vector3.Down * 0.2f);
        probe.Exclude = ex;
        var near = space.IntersectRay(probe);
        if (near.Count > 0)
        {
            var n = (Vector3)near["normal"];
            if (n.Y > 0.55f) { supported = true; supportN = n.Normalized(); }
        }
        if (mark == "valid" && !supported) mark = "air";
        bool hasGround = false;
        Vector3 ground = point;
        Vector3 groundN = Vector3.Up;
        bool wantDot = mark == "air" || (mark == "out of range" && !supported);
        if (wantDot)
        {
            using var far = PhysicsRayQueryParameters3D.Create(point + Vector3.Up * 0.2f, point + Vector3.Down * 40f);
            far.Exclude = ex;
            var hit = space.IntersectRay(far);
            if (hit.Count > 0)
            {
                var n = (Vector3)hit["normal"];
                var at = (Vector3)hit["position"];
                if (n.Y > 0.55f && at.Y < point.Y - 0.25f)
                {
                    hasGround = true;
                    groundN = n.Normalized();
                    ground = at + groundN * 0.02f;
                }
            }
        }
        return new AimLanding
        {
            Point = point,
            Mark = mark,
            WillMove = will,
            Supported = supported && mark != "air",
            HasGround = hasGround,
            GroundPoint = ground,
            GroundNormal = groundN,
            SurfaceNormal = supported ? supportN : surfaceN.LengthSquared() > 0.01f ? surfaceN.Normalized() : Vector3.Up,
        };
    }

    Vector3 WalkCapsule(PhysicsDirectSpaceState3D space, Godot.Collections.Array<Rid> ex, CapsuleShape3D shape, Vector3 from, Vector3 to, out bool blocked)
    {
        blocked = false;
        float total = from.DistanceTo(to);
        if (total < 0.05f) return from;
        var dir = (to - from) / total;
        Vector3 pos = from;
        float traveled = 0f;
        const float step = 0.25f;
        while (traveled + 0.001f < total)
        {
            float dt = Mathf.Min(step, total - traveled);
            var next = pos + dir * dt;
            if (BlockedByWall(space, ex, shape, pos, next) || !CapsuleClear(space, ex, shape, next))
            {
                blocked = true;
                break;
            }
            pos = next;
            traveled += dt;
        }
        return pos;
    }

    bool CapsuleClear(PhysicsDirectSpaceState3D space, Godot.Collections.Array<Rid> ex, CapsuleShape3D shape, Vector3 at)
    {
        using var sq = new PhysicsShapeQueryParameters3D
        {
            Shape = shape,
            Transform = new Transform3D(Basis.Identity, at + Vector3.Up * (Constants.CapsuleHeight * 0.5f + 0.06f)),
            Exclude = ex,
        };
        return space.IntersectShape(sq, 1).Count == 0;
    }

    const float MarkerDiameter = 0.96f; // art size, about a capsule-and-a-half. Not a range or a cost.

    static StandardMaterial3D MarkerMat(Texture2D tex) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        AlbedoTexture = tex,
        AlbedoColor = Colors.White,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled,
    };

    void BuildAimMarker()
    {
        _texGround = EngineCalls.Load<Texture2D>("res://textures/v72/markers/tp_marker_ground_512.png");
        _texAir = EngineCalls.Load<Texture2D>("res://textures/v72/markers/tp_marker_air_512.png");
        _texBlocked = EngineCalls.Load<Texture2D>("res://textures/v72/markers/tp_marker_blocked_512.png");
        var dropTex = EngineCalls.Load<Texture2D>("res://textures/v72/markers/tp_air_dropline_512.png");
        _matPlate = MarkerMat(_texGround);
        _matDrop = MarkerMat(dropTex);
        _aimMark = new Node3D { Name = "AimMarker", TopLevel = true, Visible = false };
        AddChild(_aimMark);
        _aimPlate = new MeshInstance3D
        {
            Name = "Plate",
            Mesh = new QuadMesh { Size = new Vector2(MarkerDiameter, MarkerDiameter) },
            MaterialOverride = _matPlate,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            GIMode = GeometryInstance3D.GIModeEnum.Disabled,
        };
        _aimDrop = new MeshInstance3D
        {
            Name = "DropLine",
            Mesh = new QuadMesh { Size = new Vector2(0.2f, 1f) },
            MaterialOverride = _matDrop,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            GIMode = GeometryInstance3D.GIModeEnum.Disabled,
            Visible = false,
        };
        _aimMark.AddChild(_aimPlate);
        _aimMark.AddChild(_aimDrop);
        var pathMat = PolarityFx.Glow(PolarityVisuals.Color(Polarity.Luminous), 2.4f, 0.75f);
        _aimPath = new MeshInstance3D[2];
        for (int i = 0; i < _aimPath.Length; i++)
        {
            _aimPath[i] = new MeshInstance3D
            {
                Name = $"TeleportPath{i}",
                Mesh = new BoxMesh { Size = Vector3.One },
                MaterialOverride = pathMat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                GIMode = GeometryInstance3D.GIModeEnum.Disabled,
                TopLevel = true,
                Visible = false,
            };
            _aimMark.AddChild(_aimPath[i]);
        }
    }

    void ShowAimPath()
    {
        if (_aimPath == null) return;
        for (int i = 0; i < _aimPath.Length; i++)
        {
            if (i + 1 < AimPathPoints.Count) OrientSegment(_aimPath[i], AimPathPoints[i], AimPathPoints[i + 1], 0.035f);
            else _aimPath[i].Visible = false;
        }
    }

    void UpdateAimPreview()
    {
        if (_aimMark == null || _owner == null) return;
        if (!AimPreviewRelevant())
        {
            HideAimMarker();
            return;
        }
        var land = ResolveAimLanding();
        AimPreviewVisible = true;
        AimPreviewPoint = land.Point;
        AimPreviewMark = land.Mark;
        AimPreviewSupported = land.Supported;
        AimPreviewHasGround = land.HasGround;
        AimPreviewGround = land.GroundPoint;
        _aimMark.Visible = true;
        ShowAimPath();
        bool blocked = land.Mark is "obstructed" or "invalid";
        bool air = !blocked && (land.Mark == "air" || !land.Supported);
        var tex = blocked ? _texBlocked : air ? _texAir : _texGround;
        if (_matPlate != null && tex != null && _matPlate.AlbedoTexture != tex) _matPlate.AlbedoTexture = tex;
        float scale = land.Mark == "out of range" ? 0.55f : 1f;
        BodyCapsule(out _, out float height);
        var cam = _camera?.Invoke();
        Vector3 plateAt;
        if (air || blocked)
        {
            plateAt = land.Point + Vector3.Up * (height * 0.5f);
            FaceCamera(_aimPlate, plateAt, cam, scale);
        }
        else
        {
            var n = land.SurfaceNormal.LengthSquared() > 0.5f ? land.SurfaceNormal.Normalized() : Vector3.Up;
            plateAt = land.Point + n * 0.02f;
            LayFlat(_aimPlate, plateAt, n, scale);
        }
        bool showDrop = air && land.HasGround && land.GroundPoint.Y < plateAt.Y - 0.3f;
        _aimDrop.Visible = showDrop;
        if (showDrop)
        {
            var b = land.GroundPoint;
            float span = plateAt.DistanceTo(b);
            _aimDrop.Mesh = new QuadMesh { Size = new Vector2(span * (128f / 512f), span) };
            FaceVertical(_aimDrop, (plateAt + b) * 0.5f, cam);
        }
    }

    static void FaceCamera(MeshInstance3D mesh, Vector3 at, Camera3D cam, float scale)
    {
        var z = cam != null ? cam.GlobalPosition - at : Vector3.Back;
        if (z.LengthSquared() < 0.0001f) z = Vector3.Back;
        z = z.Normalized();
        var hint = Mathf.Abs(z.Dot(Vector3.Up)) > 0.95f ? Vector3.Forward : Vector3.Up;
        var x = hint.Cross(z).Normalized();
        var y = z.Cross(x).Normalized();
        mesh.GlobalTransform = new Transform3D(new Basis(x, y, z).Scaled(Vector3.One * scale), at);
    }

    static void LayFlat(MeshInstance3D mesh, Vector3 at, Vector3 normal, float scale)
    {
        var n = normal.Normalized();
        var hint = Mathf.Abs(n.Dot(Vector3.Forward)) > 0.9f ? Vector3.Right : Vector3.Forward;
        var x = hint.Cross(n).Normalized();
        var y = n.Cross(x).Normalized();
        mesh.GlobalTransform = new Transform3D(new Basis(x, y, n).Scaled(Vector3.One * scale), at);
    }

    static void FaceVertical(MeshInstance3D mesh, Vector3 mid, Camera3D cam)
    {
        Vector3 to = cam != null ? cam.GlobalPosition - mid : Vector3.Forward;
        to.Y = 0f;
        if (to.LengthSquared() < 0.0001f) to = Vector3.Forward;
        var z = to.Normalized();
        var x = Vector3.Up.Cross(z).Normalized();
        mesh.GlobalTransform = new Transform3D(new Basis(x, Vector3.Up, z), mid);
    }

    void HideAimMarker()
    {
        AimPreviewVisible = false;
        AimPreviewMark = "";
        AimPreviewSupported = false;
        AimPreviewHasGround = false;
        if (_aimDrop != null) _aimDrop.Visible = false;
        if (_aimPath != null) foreach (var seg in _aimPath) seg.Visible = false;
        if (_aimMark != null) _aimMark.Visible = false;
    }

    Vector3 FindStandSpot(Vector3 from, Vector3 dest)
    {
        var space = _owner.GetWorld3D().DirectSpaceState;
        var ex = new Godot.Collections.Array<Rid> { _owner.GetRid() };
        var shape = new CapsuleShape3D { Radius = Constants.CapsuleRadius * 0.95f, Height = Constants.CapsuleHeight * 0.95f };
        for (int i = 0; i < 12; i++)
        {
            var p = dest.Lerp(from, i / 12f);
            using var dq = PhysicsRayQueryParameters3D.Create(p + Vector3.Up * 1.5f, p + Vector3.Down * 40f); dq.Exclude = ex;
            var floor = space.IntersectRay(dq);
            if (floor.Count > 0) p.Y = ((Vector3)floor["position"]).Y + 0.05f;
            using var sq = new PhysicsShapeQueryParameters3D { Shape = shape, Transform = new Transform3D(Basis.Identity, p + Vector3.Up * (Constants.CapsuleHeight * 0.5f + 0.06f)), Exclude = ex };
            if (space.IntersectShape(sq, 1).Count == 0) return p;
        }
        return from;
    }

    /// <summary>Volt charged first: a big bolt from the hit that jumps through the air to nearby living targets (no
    /// metal needed). The more it hits, the less damage each takes (total split evenly) - but every one is fully
    /// stunned. Thunderstorm hook: in a storm (WeatherHooks) it also calls a sky strike at the point (stub).</summary>
    /// <summary>v6.2.1 (t91u) heavy held-Volt: after the strike, the existing chain jumps OUT of the struck target to others.</summary>
    void ComboBoltFromStrike(Ctx c)
    {
        var strikeStruck = LastStruck.ToList(); var strikeDmg = new Dictionary<Node3D, float>(LastComboDamage); string strikeMsg = LastMessage;
        ComboBolt(c, excludeFirst: true);
        int jumped = LastStruck.Count;
        foreach (var n in strikeStruck) if (!LastStruck.Contains(n)) LastStruck.Add(n);
        foreach (var kv in strikeDmg) LastComboDamage[kv.Key] = LastComboDamage.TryGetValue(kv.Key, out var d) ? d + kv.Value : kv.Value;
        LastChainJumps = jumped;
        Say($"{strikeMsg} + CHAIN LIGHTNING out to {jumped} more");
    }
    public int LastChainJumps { get; private set; }

    void ComboBolt(Ctx c) => ComboBolt(c, false);
    void ComboBolt(Ctx c, bool excludeFirst)
    {
        float t = c.Charge;
        float total = L(LiveTuning.BoltDamageMin, LiveTuning.BoltDamageMax, t), chain = L(LiveTuning.BoltChainMin, LiveTuning.BoltChainMax, t);
        int maxN = Mathf.RoundToInt(L(LiveTuning.BoltTargetsMin, LiveTuning.BoltTargetsMax, t));
        LastComboRadius = chain;
        var col = PolarityVisuals.Color(Polarity.Electrostatic);
        var foes = LivingFoes().ToList();
        var struck = new List<StatusHost>();
        var cursor = c.End;
        var first = c.Host;
        if (first != null && foes.Contains(first)) struck.Add(first);
        var seed = excludeFirst && first != null ? Center(first) : (Vector3?)null;
        if (excludeFirst) { struck.Clear(); LastStruck.Clear(); LastComboDamage.Clear(); if (first != null) foes.Remove(first); }   // chain jumps OUT of the strike target
        while (struck.Count < maxN)
        {
            var from = struck.Count > 0 ? Center(struck[^1]) : seed ?? cursor;
            bool wetFrom = struck.Count > 0 && struck[^1].Has(StatusIds.Wet);   // v6: Wet boosts Volt chains
            var next = foes.Where(f => !struck.Contains(f)).OrderBy(f => Center(f).DistanceTo(from)).FirstOrDefault(f => Center(f).DistanceTo(from) <= chain * (wetFrom || f.Has(StatusIds.Wet) ? LiveTuning.WetArcRangeMult : 1f));
            if (next == null) break;
            PolarityFx.Arc(World, from, Center(next), col, 0.6f, 10);
            struck.Add(next);
        }
        var boltFrom = CircleCenter(_castHand);
        LastCastFrom = boltFrom;
        PolarityFx.Arc(World, boltFrom, c.End, col, 0.5f, 12);
        PolarityFx.Burst(World, c.End, Polarity.Electrostatic, false, 1.6f);
        float each = ScalePower(struck.Count > 0 ? total / struck.Count : 0f);
        LastBoltEach = each; LastShockTotal = ScalePower(total);
        foreach (var s in struck)
        {
            HealthComponent.FindOn(s.Body)?.Damage(each, _owner);
            s.Apply(StatusIds.Stunned);
            LastStruck.Add(s.Body);
            LastComboDamage[s.Body] = each;
        }
        bool sky = WeatherHooks.Thunderstorm;
        if (sky) WeatherHooks.RequestSkyStrike(c.End, t);
        Say(struck.Count > 0
            ? $"CHAIN LIGHTNING {total:0} split over {struck.Count} ({each:0.0} each), all stunned {LiveTuning.StunDuration:0.0}s{(sky ? " + SKY STRIKE" : "")} ({t * 100f:0}% charge, cost {c.Cost:0.0})"
            : $"Chain lightning found nothing alive within {chain:0} m{(sky ? " - the storm answers anyway" : "")} (cost {c.Cost:0.0})");
    }

    /// <summary>Gravitic combo. Draw charged first: a strong well collapses everything toward the point, then it blows
    /// outward. Thrum charged first (GW proposal, unconfirmed): the reverse - blast out first, then the well drags
    /// it all back in.</summary>
    void ComboCollapse(Ctx c, bool drawFirst)
    {
        float t = c.Charge;
        float r = L(LiveTuning.CollapseRadiusMin, LiveTuning.CollapseRadiusMax, t);
        LastComboRadius = r;
        var f = new ComboField
        {
            DrawFirst = drawFirst,
            Radius = r,
            PullTime = L(LiveTuning.CollapsePhaseMin, LiveTuning.CollapsePhaseMax, t),
            Push = L(LiveTuning.BlastPushMin, LiveTuning.BlastPushMax, t),
            Damage = L(LiveTuning.BlastDamageMin, LiveTuning.BlastDamageMax, t),
            Caster = this,
            TopLevel = true,
        };
        f.Position = c.End + c.Normal * 0.5f;
        World.AddChild(f);
        LastComboField = f;
        Say(drawFirst
            ? $"GRAVITY COLLAPSE r {r:0.0} m: everything is drawn in for {f.PullTime:0.0}s, then thrown out ({t * 100f:0}% charge, cost {c.Cost:0.0})"
            : $"RECOIL BURST r {r:0.0} m (GW proposal): thrown out, then dragged back in ({t * 100f:0}% charge, cost {c.Cost:0.0})");
    }

    /// <summary>Called by ComboField when its blast fires.</summary>
    internal int ComboBlast(Vector3 at, float r, float push, float dmg) => Blast(at, r, push, dmg, heat: false, heavyImpact: true);
    internal CharacterBody3D OwnerBody => _owner;

    // ------------------------------------------------------------------ Pair A side 0 - Kinetic: ICE (frost)
    /// <summary>Frost: walks the heat ladder down (puts out fire), freezes surface water, and on ORGANIC hosts chills,
    /// then freezes them; frost damage ticks on organics while chilled / frozen (StatusHost.FrostTick).</summary>
    int Steps(float charge) => Mathf.RoundToInt(LiveTuning.ThermalStepsMin + (LiveTuning.ThermalStepsMax - LiveTuning.ThermalStepsMin) * charge);

    void Frost(Ctx c)
    {
        int steps = Steps(c.Charge);
        var col = PolarityVisuals.Color(Polarity.Kinetic);
        if (c.Hit)
        {
            var fx = PolarityFx.Pulse(World, c.End, 1.6f);
            fx.AddChild(PolarityFx.Particles(col, 50, 1.2f, 1.5f, Vector3.Down * 2f, 0.4f, true, 0f, 0.1f));   // frost settles
            var l = PolarityFx.Light(col, 4f, 4f); fx.AddChild(l); fx.FadeLight = l;
            // playtest 12/10 (Oriid): the red/white split disc at impacts is gone
        }
        var h = c.Host;
        if (h == null) { Say($"Frost into {c.Name}: nothing to hold it (cost {c.Cost:0.0})"); return; }
        var r = h.Apply(StatusIds.StripWrite, steps);
        Say(h.Organic
            ? $"Frost x{steps} on {c.Name}: {r.Note} -> {r.FinalId}, frost damage {(h.Has(StatusIds.Frozen) ? LiveTuning.FrostDpsFrozen : LiveTuning.FrostDpsChilled):0}/s (cost {c.Cost:0.0})"
            : $"Frost x{steps} on {c.Name} ({h.Material}): {r.Note} -> {r.FinalId} - no frost damage, not organic (cost {c.Cost:0.0})");
    }

    // ------------------------------------------------------------------ Pair A side 1 - Thermal: FIRE (ignite)
    /// <summary>Heat ladder heated -> smolder -> burn. Only flammable hosts reach burn. Non-flammables stop at heated and take Scorch.
    /// Charred is a re-ignite cooldown. Wet -> steam, oil flashes, frozen thaws first.</summary>
    void Ignite(Ctx c)
    {
        int steps = Steps(c.Charge);
        var col = PolarityVisuals.Color(Polarity.Thermal);
        if (c.Hit)
        {
            var fx = PolarityFx.Pulse(World, c.End, 1.6f);
            fx.AddChild(PolarityFx.Particles(col, 60, 1.0f, 2.5f, Vector3.Up * 3f, 0.3f, true, 0f, 0.2f, 30f));     // heat rises
            var l = PolarityFx.Light(col, 4f, 4f); fx.AddChild(l); fx.FadeLight = l;
            // playtest 12/10 (Oriid): the red/white split disc at impacts is gone
        }
        float hit = ApplyPyreImpact(c);
        var h = c.Host;
        if (h == null) { Say($"Ignite {c.Name}: hit {hit:0}, no host to hold the heat (cost {c.Cost:0.0})"); return; }
        var r = h.Apply(StatusIds.HeatWrite, steps);
        if (h.Has(StatusIds.Burn)) h.NoteBurnHit(hit > 0.1f ? hit : PyreImpactAmount(c.Charge));
        Say($"Ignite x{steps} on {c.Name} ({h.Material}{(h.Profile.Flammable ? ", flammable" : ", won't burn")}): hit {hit:0}, {r.Note} -> {r.FinalId} (cost {c.Cost:0.0})");
    }

    // ------------------------------------------------------------------ Pair B side 0 - Electrostatic: ELECTRICITY (shock)
    /// <summary>Shock = damage + stun. The discharge walks through metal / wet hosts (arc walk) and strikes everything in
    /// reach; the total is split across struck living hosts (conserved, as in v4). Charge loaded earlier (Static skin
    /// weapon hits) is consumed for bonus damage. Allies are never struck.</summary>
    /// <summary>v6.2.1: off - the solo Shock hits one target. The old arc walk stays in code behind this switch.</summary>
    public static bool SoloShockChains = false;

    void Shock(Ctx c)
    {
        var col = PolarityVisuals.Color(Polarity.Electrostatic);
        PolarityFx.Arc(World, HandPos(_castHand), c.End, col, 0.35f);
        LastStruck.Clear();
        bool frozenConducts = false;   // v5 cross-pair combos parked in v5.1
        var h = c.Host;
        if (h == null) { PolarityFx.Burst(World, c.End, Polarity.Electrostatic, false, 0.6f); Say($"Shock into {c.Name}: nothing to hold it, it bleeds to ground (cost {c.Cost:0.0})"); return; }

        int loaded = h.Stacks(StatusIds.Charged);
        h.Remove(StatusIds.Charged);
        float total = (Mathf.Lerp(LiveTuning.ShockDamageMin, LiveTuning.ShockDamageMax, c.Charge) + loaded * LiveTuning.SparkDamagePerStack) * _pot;
        LastShockTotal = total;
        bool Conducts(StatusHost x) => IsConductor(x) || (frozenConducts && x.Has(StatusIds.Frozen));
        var struck = new List<StatusHost> { h };
        var frontier = new List<StatusHost>();
        // v6.2.1 (Oriid pt87u): "volt alone should only effect one person" - no conductor jumps on the solo Shock
        // (metal / Wet / mud no longer carry it; the chain is the light Radiant sync). Kept: damage, stun, stack bonus.
        if (SoloShockChains && HasAbility("elec_arc_walk") && Conducts(h)) frontier.Add(h);
        for (int hop = 0; hop < LiveTuning.ArcMaxHops && frontier.Count > 0; hop++)
        {
            var next = new List<StatusHost>();
            foreach (var f in frontier)
                foreach (var o in StatusHost.All.ToArray())
                {
                    if (struck.Contains(o) || !o.IsInsideTree() || o.IsAlly) continue;
                    bool wetHop = f.Has(StatusIds.Wet) || o.Has(StatusIds.Wet) || Remiris.World.DirtPatch.MudAt(o.Body.GlobalPosition);   // v6: Wet / mud carry the arc further
                    if (Center(o).DistanceTo(Center(f)) > LiveTuning.ArcRange * (frozenConducts ? 1.5f : 1f) * (wetHop ? LiveTuning.WetArcRangeMult : 1f)) continue;
                    struck.Add(o);
                    PolarityFx.Arc(World, Center(f), Center(o), col, 0.5f);
                    if (Conducts(o)) next.Add(o);
                }
            frontier = next;
        }
        PolarityFx.Burst(World, c.End, Polarity.Electrostatic, false, 1f);
        var living = struck.Where(s => !s.IsAlly).Select(s => (s, hp: HealthComponent.FindOn(s.Body))).Where(t => t.hp != null && !t.hp.IsDead).ToList();
        float each = ScalePower(living.Count > 0 ? total / living.Count : 0f);
        foreach (var (s, hp) in living)
        {
            hp.Damage(each, _owner);
            s.Apply(StatusIds.Stunned);
            LastStruck.Add(s.Body);
        }
        Say(living.Count > 0
            ? $"Shock {total:0}{(loaded > 0 ? $" (+{loaded} loaded)" : "")} from {c.Name} split over {living.Count}: {string.Join(", ", living.Select(l => l.s.Body.Name))} - stunned {LiveTuning.StunDuration:0.0}s (cost {c.Cost:0.0})"
            : $"Shock into {c.Name}: walked to ground through {struck.Count} host(s), nothing alive (cost {c.Cost:0.0})");
    }

    static bool IsConductor(StatusHost h) => h.Profile.Conductive || h.Has(StatusIds.Wet);
    static Vector3 Center(StatusHost h) => h.Body.GlobalPosition + Vector3.Up * h.LabelHeight * 0.5f;

    // ------------------------------------------------------------------ Pair B side 1 - Luminous: LIGHT (mend)
    /// <summary>Heal: the caster always, plus every "ally"-group body within HealRadius of the aim point. Minor side effect
    /// (light_reveal): a flare at the aim point reveals hosts in line of sight and dazzles non-allies.</summary>
    void Mend(Ctx c)
    {
        float amt = Mathf.Lerp(LiveTuning.HealMin, LiveTuning.HealMax, c.Charge) * _pot;
        float radius = LiveTuning.HealRadius * Mathf.Max(1f, _pot);   // v5.1: a tap heals less, the circle never shrinks below 4.5 m
        LastHealAmount = amt;
        var col = PolarityVisuals.Color(Polarity.Luminous);
        LastHealed.Clear();
        LastHealedSelf = HealthComponent.FindOn(_owner)?.Heal(amt) ?? 0f;
        HealFx(_owner.GlobalPosition, LastHealedSelf);
        var at = c.End + c.Normal * 0.5f;
        foreach (var n in _owner.GetTree().GetNodesInGroup("ally"))
        {
            if (n == _owner || n is not Node3D a || !a.IsInsideTree()) continue;
            if (a.GlobalPosition.DistanceTo(at) > radius + 0.6f) continue;
            var hp = HealthComponent.FindOn(a);
            if (hp == null || hp.IsDead) continue;
            float got = hp.Heal(amt);
            LastHealed[a] = got;
            HealFx(a.GlobalPosition, got);
            PolarityFx.Arc(World, c.End, a.GlobalPosition + Vector3.Up, col, 0.5f, 4);
        }
        var ring = PolarityFx.Ring(World, at, col, radius, 0.9f);
        ring.RotationDegrees = new Vector3(90, 0, 0);
        if (HasAbility("light_reveal"))
        {
            var z = new FieldZone { Kind = FieldZoneKind.LuminousFlare, Radius = LiveTuning.FlareRadius, Lifetime = LiveTuning.FlareDuration, Owner3D = _owner, TopLevel = true };
            z.Position = at;
            World.AddChild(z);
            LastZone = z;
        }
        if (HasAbility("light_careless") && c.Charge >= 0.999f) SightPenalty = LiveTuning.CarelessSightPenalty;
        Say($"Mend {amt:0}: you +{LastHealedSelf:0}" + (LastHealed.Count > 0 ? ", " + string.Join(", ", LastHealed.Select(kv => $"{kv.Key.Name} +{kv.Value:0}")) : ", no ally in reach")
            + $" (cost {c.Cost:0.0})");
    }

    void HealFx(Vector3 at, float amount)
    {
        var col = PolarityVisuals.Accent(Polarity.Luminous);
        var fx = PolarityFx.Pulse(World, at + Vector3.Up * 0.3f, 1.4f);
        fx.AddChild(PolarityFx.Particles(col, 36, 1.2f, 1.2f, Vector3.Up * 2.5f, 0.6f, true, 0f, 0.14f));
        var l = PolarityFx.Light(col, 3f, 3f); fx.AddChild(l); fx.FadeLight = l;
        if (amount > 0.5f) Remiris.Feedback.DamageNumber.SpawnText(World, at + Vector3.Up * 2.3f, $"+{Mathf.RoundToInt(amount)}", PolarityVisuals.Color(Polarity.Resonant));
    }

    // ------------------------------------------------------------------ Pair C side 0 - Gravitational: GRAVITY (well / pull)
    /// <summary>A well at the aim point attracts loose bodies (v4 well). Hitting a conduit welds it quiet: gravity pulls
    /// the ringing lattice back together (v4 resonant_weld moved here - see README).</summary>
    void Well(Ctx c)
    {
        if (c.Collider is Conduit cd)
        {
            cd.Weld();
            PolarityFx.Burst(World, c.End, Polarity.Gravitational, false, 0.7f);
            Say($"Gravity on the conduit: welded - bound, quiet (cost {c.Cost:0.0})");
            return;
        }
        float mu = Mathf.Min(0.97f, Mathf.Lerp(LiveTuning.GravMuMin, LiveTuning.GravMuMax, c.Charge));
        var z = new FieldZone { Kind = FieldZoneKind.GravityWell, MuOverPi = mu, Radius = LiveTuning.GravRadius * _pot, Lifetime = LiveTuning.GravDuration * _pot, Owner3D = _owner, TopLevel = true };
        z.Position = c.End + c.Normal * 0.4f;   // top-level: set before entering the tree so _Ready sees it
        World.AddChild(z);
        LastZone = z;
        Say($"Gravity well mu={mu:0.00}pi r {z.Radius:0.0} m at {c.Name}: pulls for {z.Lifetime:0.0}s (cost {c.Cost:0.0})");
    }

    // ------------------------------------------------------------------ Pair C side 1 - Resonant: RESONANCE (repel / push)
    /// <summary>Hit a loose body: push it away (the v4 Kinetic push). Hit a conduit: unbind it (it rings pulses). A welded
    /// prop is released first; a crystal is detuned. Open ground / static geometry: a hill that repels everything around
    /// it (the v4 gravity hill, operator pays with weight).</summary>
    void Repel(Ctx c)
    {
        var col = PolarityVisuals.Color(Polarity.Resonant);
        if (c.Hit) PolarityFx.Ripples(World, c.End, col, 1.6f);
        if (c.Collider is Conduit cd)
        {
            cd.Unbind();
            Say($"Resonance on the conduit: unbound - RINGING (cost {c.Cost:0.0})");
            return;
        }
        var h = c.Host;
        if (h != null && h.Has(StatusIds.Bound)) { h.Remove(StatusIds.Bound); Say($"Resonance unbinds {c.Name}: free to move (cost {c.Cost:0.0})"); return; }
        if (h != null && h.Profile.Crystal && h.Body is not RigidBody3D) { h.Apply(StatusIds.Detuned); Say($"Detuned crystal {c.Name} (cost {c.Cost:0.0})"); return; }
        if (c.Charge >= Constants.ThrumWaveCharge) ThrumRepulseWave(c, c.Collider as Node3D);
        if (c.Collider is RigidBody3D rb)
        {
            float mul = h?.Profile.Kinetic ?? 1f;
            float mag = Mathf.Lerp(LiveTuning.KineticImpulseMin, LiveTuning.KineticImpulseMax, c.Charge) * mul * _pot;
            // Playtest 12/10 (Oriid: Thrum was meant as gravitational repulsion, and felt weak): a living body is thrown harder and takes a hit.
            if (h != null && h.Living && FriendlyFire.Hurts(h))
            {
                mag *= Constants.ThrumLivingPushMult;
                if (HealthComponent.FindOn(h.Body) is { IsDead: false } thp)
                    thp.Damage(ScalePower(Mathf.Lerp(Constants.ThrumRepelDamageMin, Constants.ThrumRepelDamageMax, c.Charge)) * FriendlyFire.Scale(h), _owner, Remiris.Characters.DamageKind.Force);
                PolarityFx.Ring(World, c.End, col, 1.4f + c.Charge, 0.5f);
            }
            LastImpulse = mag;
            Vector3 push = c.Dir;
            push.Y = Mathf.Max(push.Y, 0.1f);   // aiming down from shoulder height shoves the prop, not grinds it into the floor
            rb.Sleeping = false;
            rb.ApplyImpulse(push.Normalized() * mag, c.End - rb.GlobalPosition);
            (rb as IPushReactive)?.OnPushed(push.Normalized() * mag, "thrum");
            PowerSync.Rattle(h);
            PolarityFx.Chevrons(World, c.End - c.Dir * 0.3f, c.Dir, col);
            Say($"Resonance repels {rb.Name}: {mag:0} N*s ({c.Charge * 100f:0}% charge, cost {c.Cost:0.0})" + (rb.Freeze ? " - it is pinned, nothing moves" : ""));
            return;
        }
        float mu = Mathf.Min(0.97f, Mathf.Lerp(LiveTuning.GravMuMin, LiveTuning.GravMuMax, c.Charge));
        var z = new FieldZone { Kind = FieldZoneKind.GravityHill, MuOverPi = mu, Radius = LiveTuning.GravRadius * _pot, Lifetime = LiveTuning.GravDuration * _pot, Owner3D = _owner, TopLevel = true };
        z.Position = c.End + c.Normal * 0.4f;
        World.AddChild(z);
        LastZone = z;
        Say($"Resonance hill mu={mu:0.00}pi at {c.Name}: repels for {LiveTuning.GravDuration:0}s; you pay with weight x{1f + LiveTuning.HillOperatorTax * mu:0.00} (cost {c.Cost:0.0})");
    }

    /// <summary>Thrum waves that went off on a strong cast, and how many bodies the last one threw.</summary>
    public int ThrumWaves { get; private set; }
    public int LastWaveThrown { get; private set; }

    /// <summary>
    /// Playtest 12/10: a strong Thrum cast also throws out a cone of repulsion from the hand, like gravity turned the wrong way.
    /// Everything loose or living in front of you inside <see cref="Constants.ThrumWaveRange"/> is shoved away, nearest hardest.
    /// </summary>
    void ThrumRepulseWave(Ctx c, Node3D skip)
    {
        if (_owner == null) return;
        ThrumWaves++;
        LastWaveThrown = 0;
        var col = PolarityVisuals.Color(Polarity.Resonant);
        var origin = _owner.GlobalPosition + Vector3.Up * 1.0f;
        var dir = c.Dir; dir.Y = Mathf.Clamp(dir.Y, -0.2f, 0.4f);
        dir = dir.LengthSquared() > 0.001f ? dir.Normalized() : -_owner.GlobalBasis.Z;
        float range = LiveTuning.Get("thrum.wave_range", Constants.ThrumWaveRange);
        float cone = Mathf.DegToRad(Constants.ThrumWaveConeDeg);
        foreach (var host in StatusHost.All.ToArray())
        {
            if (!GodotObject.IsInstanceValid(host) || host.Body == null || host.Body == _owner || host.Body == skip || !host.IsInsideTree()) continue;
            if (host.Body is not RigidBody3D body || body.Freeze || HealthComponent.FindOn(host.Body) is not { IsDead: false }) continue;   // the cone throws bodies, not the crates around them
            if (!FriendlyFire.Hurts(host)) continue;
            var to = body.GlobalPosition + Vector3.Up * 0.6f - origin;
            float dist = to.Length();
            if (dist > range || dist < 0.2f || dir.AngleTo(to) > cone) continue;
            float fall = 1f - dist / range;
            var flat = new Vector3(to.X, 0f, to.Z);
            var push = ((flat.LengthSquared() > 0.01f ? flat.Normalized() : dir) + Vector3.Up * 0.35f).Normalized();   // thrown off their feet, away from the caster
            float mag = Mathf.Lerp(LiveTuning.KineticImpulseMin, LiveTuning.KineticImpulseMax, c.Charge) * Constants.ThrumLivingPushMult * Mathf.Lerp(0.7f, 1.2f, fall) * _pot;
            body.Sleeping = false;
            body.ApplyCentralImpulse(push * mag);
            (body as IPushReactive)?.OnPushed(push * mag, "thrum");
            LastWaveThrown++;
        }
        for (int i = 1; i <= 3; i++)
        {
            var at = origin + dir * (range * i / 3.5f);
            var ring = PolarityFx.Ring(World, at, col, 0.6f + i * 0.55f, 0.35f + i * 0.08f);
            var rx = dir.Cross(Mathf.Abs(dir.Y) > 0.95f ? Vector3.Right : Vector3.Up).Normalized();
            ring.GlobalBasis = new Basis(rx, dir, rx.Cross(dir).Normalized());   // the ring faces along the push
        }
        PolarityFx.Chevrons(World, origin + dir * 1.2f, dir, col, 4, 0.45f);
        PowerFlair.ThrumWave(World, origin, dir, range);   // 12/13 flair: a wave of pressed air and thrown dust
        // 12/11 feel: the push has weight. A low falling hum, a short camera kick and a rumble on the caster's pad.
        Remiris.Audio.AudioHooks.Play("thrum_wave", origin + dir * 2f);
        if (_owner is Remiris.Player.PlayerController pc)
        {
            pc.Cam?.AddTrauma(Constants.ThrumWaveTrauma);
            Remiris.Feedback.CombatJuice.Rumble(pc, "break");
        }
    }

    void ShowStreak(Vector3 a, Vector3 b, Color col)
    {
        if (a.DistanceTo(b) < 0.1f) return;
        _streak.Mesh = new BoxMesh { Size = Vector3.One };
        _streakMat.AlbedoColor = new Color(col, 0.8f); _streakMat.Emission = col;
        if (_streak.GetParent() != World)
        {
            _streak.GetParent()?.RemoveChild(_streak);
            World.AddChild(_streak);
        }
        OrientSegment(_streak, a, b, 0.08f);
        _streakTime = 0.15f;
    }

    void Say(string msg)
    {
        LastMessage = msg;
        OnMessage?.Invoke(msg);
        GD.Print("[PolarityCaster] " + msg);
    }
}
