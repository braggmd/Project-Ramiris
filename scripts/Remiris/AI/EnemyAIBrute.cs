using System;
using Godot;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>
/// Oriid 12/03 on the Hulk: "brutish" (his reference: a heavily armoured slow brute). Our own version [DRAFT - Claude,
/// PROTOTYPE numbers in Constants]. Against the grown player (the child's Prologue Hulk is unchanged: one hit ends it):
///   Armour  its front is plate: hits from the front do little and barely move its posture; the back is a soft sludge
///           core that takes extra. A winded or broken Hulk is open from every side.
///   Rhythm  it plods in, turning slowly (circle it to reach the back). Close in it raises both arms for an overhead
///           smash (an ordinary tell: block, parry or dodge). Further out it lowers its head and charges (a perilous
///           thrust: a block will not hold it; step aside). A missed or finished charge leaves it winded, back exposed.
/// A mindless puppet still: no fear, no flight, no taunts.
/// </summary>
public partial class EnemyAI
{
    public enum BrutePhase { Off, Advance, SmashWind, Smash, StampWind, ChargeWind, Charge, Winded, HandWind, Jammed }
    /// <summary>Oriid 12/04: what the left hand holds changes the fight (the codex: read the left hand first).</summary>
    public enum HulkHand { Bare, Claw, Shield }
    public HulkHand Hand => Def.Id switch { "thrall_hulk_claw" => HulkHand.Claw, "thrall_hulk_shield" => HulkHand.Shield, _ => HulkHand.Bare };
    /// <summary>Pyre heated the shield's iron until it let go.</summary>
    public bool ShieldDropped { get; private set; }
    public bool ShieldUp => Hand == HulkHand.Shield && !ShieldDropped && Brute != BrutePhase.Smash;   // a ball swing pulls the shield aside
    public int HandMoves { get; private set; }
    public int Throws { get; private set; }
    public int Snaps { get; private set; }
    public int Jams { get; private set; }
    public int Bashes { get; private set; }
    public int ShieldBlocks { get; private set; }
    float _handCd, _clackAt;
    float _backT;
    bool _turnabout;
    /// <summary>Times it wheeled round on a player who stayed at its back (v10 12/10).</summary>
    public int Turnabouts { get; private set; }
    public bool TurningAbout => _turnabout;
    /// <summary>Tests: hold off the left hand's move.</summary>
    public void DebugHandCooldown(float s) => _handCd = s;
    public void DebugChargeCooldown(float s) => _bruteChargeCd = s;
    /// <summary>A Paviser's order: charge now, if it is free to (advancing, in charge range). True when it goes.</summary>
    public bool OrderCharge()
    {
        if (!BruteOn || Brute != BrutePhase.Advance || Target?.Body == null) return false;
        float dist = Flat(Target.Body.GlobalPosition - GlobalPosition).Length();
        if (dist < Constants.BruteChargeMin || dist > Constants.BruteChargeMax * 1.5f) return false;
        Brute = BrutePhase.ChargeWind; _bruteT = Constants.BruteChargeWindup; BruteCharges++; OrderedCharges++;
        Remiris.Audio.AudioHooks.Play("hulk_scrape", GlobalPosition);
        return true;
    }
    public int OrderedCharges { get; private set; }
    /// <summary>The world's structure ram (ElementWorld.Ram: at, dir, force, source; returns structures hit). Set by the
    /// elements side; null = no structures to smash.</summary>
    public static Func<Vector3, Vector3, float, Node, int> RamWorld;
    public int ChargeRams { get; private set; }
    public int ChargeRamTries { get; private set; }
    float _chargeRamCd;
    public BrutePhase Brute { get; private set; }
    public int BruteSmashes { get; private set; }
    public int BruteCharges { get; private set; }
    public int BruteHits { get; private set; }
    public int ArmourDeflects { get; private set; }
    public int Stamps { get; private set; }
    public int GuardsBroken { get; private set; }
    int _blockedSwings;
    public int WeakSpotHits { get; private set; }
    float _bruteT, _bruteSmashCd, _bruteChargeCd;
    Vector3 _chargeDir;
    bool _bruteHitDone, _bruteHooked;

    /// <summary>The brute fights the grown player only (the Prologue's Hulk stays the child's instant end).</summary>
    bool BruteOn => Kind == ThrallKind.Hulk && !Unleashed && GetNodeOrNull("BossRunner") == null && Target?.Body is Remiris.Player.PlayerController p && !p.ChildMode && !Blind;
    public bool BruteOpen => Brute is BrutePhase.Winded or BrutePhase.Jammed || PostureBroken;

    /// <summary>Front, side or back, from where the hit came: 1 front, 0 side, -1 back.</summary>
    int SideOf(Node source)
    {
        if (source is not Node3D n || !IsInstanceValid(n)) return 0;
        var to = n.GlobalPosition - GlobalPosition; to.Y = 0f;
        if (to.LengthSquared() < 0.01f) return 0;
        float dot = Forward.Dot(to.Normalized());
        if (dot >= Constants.BruteFrontDot) return 1;
        if (dot <= -Constants.BruteBackDot) return -1;   // the neck and the backs of the knees
        return Forward.Cross(Vector3.Up).Dot(to.Normalized()) > 0.5f ? -1 : 0;   // the glove-arm joint on its right side
    }

    float BruteDamageMult(Node source)
    {
        if (!BruteOn || source == null) return 1f;
        if (BruteOpen) return Constants.BruteOpenMult;
        int side = SideOf(source);
        if (side == 1 && ShieldUp) return Constants.HulkShieldFrontMult;   // from the front the shield is a wall
        return side switch { 1 => Constants.BruteFrontMult, -1 => Constants.BruteBackMult, _ => 1f };
    }

    float BrutePostureMult(Node3D source)
    {
        if (Kind != ThrallKind.Hulk || !BruteOn) return 1f;
        if (Brute is BrutePhase.Winded or BrutePhase.Jammed) return Constants.BruteWindedPosture;
        if (ShieldUp && SideOf(source) == 1) return Constants.HulkShieldFrontPosture;
        return SideOf(source) switch { 1 => Constants.BruteFrontPosture, -1 => Constants.BruteBackPosture, _ => 1f };
    }

    void BruteHook()
    {
        if (_bruteHooked) return;
        _bruteHooked = true;
        Health.SourceMultiplier = BruteDamageMult;
        Health.OnDamaged += (amt, src) =>
        {
            if (!BruteOn || amt <= 0f || src == null) return;
            if (BruteOpen) return;
            int side = SideOf(src);
            if (side == 1 && ShieldUp) { ShieldBlocks++; ArmourDeflects++; Remiris.Feedback.DamageNumber.SpawnText(GetParent(), GlobalPosition + Vector3.Up * (Def.Height + 0.9f), "SHIELD", new Color("#B8BCC4")); }
            else if (side == 1) { ArmourDeflects++; Remiris.Feedback.DamageNumber.SpawnText(GetParent(), GlobalPosition + Vector3.Up * (Def.Height + 0.9f), "CLANG", new Color("#B8BCC4")); }
            else if (side == -1) { WeakSpotHits++; Remiris.Feedback.DamageNumber.SpawnText(GetParent(), GlobalPosition + Vector3.Up * (Def.Height + 0.9f), "WEAK SPOT", new Color("#F2C14E")); }
        };
    }

    void BruteTurn(Vector3 at, float rate, float d)
    {
        var to = Flat(at - GlobalPosition);
        if (to.LengthSquared() < 0.01f) return;
        float want = Mathf.Atan2(-to.X, -to.Z);
        _yaw += Mathf.Clamp(Mathf.Wrap(want - _yaw, -Mathf.Pi, Mathf.Pi), -rate * d, rate * d);
    }

    void BruteTell(float left, float total, Peril peril)
    {
        BossTellLeft = Mathf.Max(0.001f, left); BossTellTotal = total;
        BossUnblockable = peril != Peril.None; BossPeril = peril;
    }

    void BruteTellOff() { BossTellLeft = 0f; BossUnblockable = false; BossPeril = Peril.None; }

    /// <summary>True when the brute handled the frame.</summary>
    bool BruteTick(float d, float sf)
    {
        if (Kind != ThrallKind.Hulk) return false;
        BruteHook();
        if (Hand == HulkHand.Shield && !ShieldDropped && (Host.Has(Remiris.World.StatusIds.Burn) || Host.Has(Remiris.World.StatusIds.Heated) || Host.Has(Remiris.World.StatusIds.Scorch)))
        {   // Pyre heats the iron until it lets go
            ShieldDropped = true;
            GetNodeOrNull<Node3D>("Look")?.GetNodeOrNull<Node3D>("Shield")?.Hide();
            Remiris.Feedback.DamageNumber.SpawnText(GetParent(), GlobalPosition + Vector3.Up * (Def.Height + 1.0f), "The hot shield drops", new Color("#F2C14E"));
        }
        bool engaged = BruteOn && State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover;
        if (!engaged || State is AiState.Dead or AiState.Stunned or AiState.Staggered || PostureBroken)
        {
            AccelOverride = 0f;
            if (Brute != BrutePhase.Off) { BruteTellOff(); if (PostureBroken || State is AiState.Stunned or AiState.Staggered) Brute = BrutePhase.Advance; else Brute = BrutePhase.Off; }
            return false;
        }
        if (!Sense.Sees && Sense.SinceSeen > Def.LoseSightTime && Brute is BrutePhase.Off or BrutePhase.Advance && !Sense.ForceSight)
        {   // 12/29: it lost sight of the player: it searches like any other foe (it used to know the way through walls)
            AccelOverride = 0f; Brute = BrutePhase.Off; BruteTellOff();
            return false;
        }
        if (State != AiState.Chase) Enter(AiState.Chase);   // the brute keeps its own rhythm (the thrall lunge is the child's)
        if (Brute == BrutePhase.Off) { Brute = BrutePhase.Advance; _bruteChargeCd = Constants.BruteChargeOpen; }
        var tb = Target.Body;
        var to = Flat(tb.GlobalPosition - GlobalPosition);
        float dist = to.Length();
        Sense.Awareness = 1f;
        _bruteSmashCd -= d; _bruteChargeCd -= d; _handCd -= d;
        _drive = true;
        AccelOverride = Brute == BrutePhase.Charge ? Constants.BruteChargeAccel : 0f;
        switch (Brute)
        {
            case BrutePhase.Advance:
                BruteTurn(tb.GlobalPosition, Constants.BruteTurnRate, d);
                _desired = dist > Constants.BruteSmashRange * 0.8f ? Forward * Constants.BruteWalkSpeed * sf : Vector3.Zero;
                bool canHand = _handCd <= 0f && !(Hand == HulkHand.Shield && ShieldDropped);
                bool handReady = canHand && dist <= Constants.HulkHandRange && Forward.Dot(to.Normalized()) > 0.5f;
                // v10 (12/10): a player who stays at its back is not safe for long: it wheels round leading with the left hand
                // (the grab, the snap, the shield), so each hand asks for its own answer behind it too
                bool atBack = dist <= Constants.HulkHandRange + 1.2f && Forward.Dot(to.Normalized()) <= 0f;
                _backT = atBack ? _backT + d : 0f;
                if (!handReady && canHand && _backT >= Constants.HulkTurnaboutLinger) { handReady = true; _turnabout = true; Turnabouts++; }
                if (handReady)
                {   // the left hand's move: spread and crack (open hand), two clacks (claw), the shield drawn back (bash)
                    Brute = BrutePhase.HandWind; HandMoves++;
                    _bruteT = Hand switch { HulkHand.Claw => Constants.HulkClawWindup, HulkHand.Shield => Constants.HulkBashWindup, _ => Constants.HulkGrabWindup };
                    _clackAt = _bruteT * 0.5f;
                    Remiris.Audio.AudioHooks.Play(Hand switch { HulkHand.Claw => "hulk_claw_clack", HulkHand.Shield => "hulk_shield_scrape", _ => "hulk_fingers_crack" }, GlobalPosition);
                }
                else if (dist <= Constants.BruteSmashRange && _bruteSmashCd <= 0f && Forward.Dot(to.Normalized()) > 0.5f)
                { Brute = BrutePhase.SmashWind; _bruteT = Constants.BruteSmashWindup; BruteSmashes++; Remiris.Audio.AudioHooks.Play("hulk_roar", GlobalPosition); }
                else if (dist >= Constants.BruteChargeMin && dist <= Constants.BruteChargeMax && _bruteChargeCd <= 0f)
                { Brute = BrutePhase.ChargeWind; _bruteT = Constants.BruteChargeWindup; BruteCharges++; Remiris.Audio.AudioHooks.Play("hulk_scrape", GlobalPosition); }   // the glove scrapes stone, a snort
                break;
            case BrutePhase.SmashWind:
                _desired = Vector3.Zero;
                BruteTurn(tb.GlobalPosition, Constants.BruteTurnRate * 0.5f, d);
                _bruteT -= d; BruteTell(_bruteT, Constants.BruteSmashWindup, Peril.None);
                if (_bruteT <= 0f)
                {
                    BruteTellOff();
                    if (BruteSmash()) { Brute = BrutePhase.Smash; _bruteT = Constants.BruteSmashRecover; }
                    else { Brute = BrutePhase.StampWind; _bruteT = Constants.BruteStampWindup; Stamps++; }   // a missed swing: it stamps
                }
                break;
            case BrutePhase.Smash:
                _desired = Vector3.Zero;
                _bruteT -= d;
                if (_bruteT <= 0f) { Brute = BrutePhase.Advance; _bruteSmashCd = Constants.BruteSmashCooldown; }
                break;
            case BrutePhase.StampWind:
                _desired = Vector3.Zero;
                _bruteT -= d; BruteTell(_bruteT, Constants.BruteStampWindup, Peril.None);
                if (_bruteT <= 0f)
                {
                    BruteTellOff();
                    if (dist <= Constants.BruteStampRadius) { BruteHits++; Target.TakeHit(Constants.BruteStampDamage * BlowScale, to.Normalized() * 6f + Vector3.Up * 4f, this); }
                    Brute = BrutePhase.Smash; _bruteT = Constants.BruteSmashRecover;
                }
                break;
            case BrutePhase.HandWind:
            {
                _desired = Vector3.Zero;
                BruteTurn(tb.GlobalPosition, _turnabout ? Constants.HulkTurnaboutTurnRate : Constants.BruteTurnRate * 0.5f, d);
                float total = Hand switch { HulkHand.Claw => Constants.HulkClawWindup, HulkHand.Shield => Constants.HulkBashWindup, _ => Constants.HulkGrabWindup };
                float was = _bruteT;
                _bruteT -= d;
                if (Hand == HulkHand.Claw && was > _clackAt && _bruteT <= _clackAt) Remiris.Audio.AudioHooks.Play("hulk_claw_clack", GlobalPosition);   // the second clack
                BruteTell(_bruteT, total, Hand == HulkHand.Shield ? Peril.None : Peril.Grab);
                if (_bruteT <= 0f) { BruteTellOff(); HandStrike(to, dist); _turnabout = false; _backT = 0f; }
                break;
            }
            case BrutePhase.Jammed:
                _desired = Vector3.Zero;
                _bruteT -= d;
                if (_bruteT <= 0f) Brute = BrutePhase.Advance;
                break;
            case BrutePhase.ChargeWind:
                _desired = Vector3.Zero;
                _bruteT -= d;
                // it tracks the player for the first half of the wind, then the line is set (the tell shows where it goes)
                if (_bruteT > Constants.BruteChargeWindup * 0.5f) BruteTurn(tb.GlobalPosition, Constants.BruteTurnRate * 2f, d);
                BruteTell(_bruteT, Constants.BruteChargeWindup, Peril.Sweep);
                if (_bruteT <= 0f) { Brute = BrutePhase.Charge; _bruteT = Constants.BruteChargeSeconds; _chargeDir = Forward; _bruteHitDone = false; _chargeRamCd = 0f; }
                break;
            case BrutePhase.Charge:
                BossPeril = Peril.Sweep; BossTellLeft = 0f;
                _desired = _chargeDir * Constants.BruteChargeSpeed * Mathf.Max(0.3f, sf);
                _bruteT -= d;
                // the charge smashes the structures in its line (timber splinters, stone cracks), through the world's Ram
                if ((_chargeRamCd -= d) <= 0f && RamWorld != null)
                {
                    _chargeRamCd = Constants.BruteChargeRamGap;
                    var v = LinearVelocity with { Y = 0f };
                    if (v.Length() >= 1.5f) { ChargeRamTries++; if (RamWorld(GlobalPosition, _chargeDir, Constants.BruteChargeRamForce, this) > 0) ChargeRams++; }
                }
                if (!_bruteHitDone && dist <= Def.Radius + 0.9f && _chargeDir.Dot(to.Normalized()) > 0.2f)
                {
                    _bruteHitDone = true; BruteHits++;
                    Target.TakeHit(Constants.BruteChargeDamage * BlowScale, _chargeDir * Constants.BruteChargeKnock + Vector3.Up * 3f, this);
                }
                if (_bruteT <= 0f) { Brute = BrutePhase.Winded; _bruteT = Constants.BruteWindedSeconds; BossPeril = Peril.None; _desired = Vector3.Zero; }
                break;
            case BrutePhase.Winded:
                _desired = Vector3.Zero;
                _bruteT -= d;
                if (_bruteT <= 0f) { Brute = BrutePhase.Advance; _bruteChargeCd = Constants.BruteChargeCooldown; }
                break;
        }
        return true;
    }

    /// <summary>The left hand lands (or not). Open hand: a grab and throw (no guard stops it; it reaches from its left, so a
    /// dodge to its left side slips it), then a pause. Claw: a snap that crushes any guard; a missed snap jams it, open.
    /// Shield: a bash (amber, blockable) that shoves and staggers.</summary>
    void HandStrike(Vector3 to, float dist)
    {
        _handCd = Constants.HulkHandCooldown;
        var pl = Target.Body as Remiris.Player.PlayerController;
        bool inFront = dist <= Constants.HulkHandRange + 0.4f && Forward.AngleTo(to) <= Mathf.DegToRad(75f);
        // its left side, from where the hand comes: a player who went there is outside the reach
        bool toItsLeft = Forward.Cross(Vector3.Up).Dot(to.Normalized()) < -0.35f;
        bool dodged = pl != null && pl.Invulnerable;
        switch (Hand)
        {
            case HulkHand.Bare:
                if (inFront && !toItsLeft && !dodged)
                {
                    Throws++; BruteHits++;
                    BossPeril = Peril.Grab;
                    Target.TakeHit(Constants.HulkThrowDamage * BlowScale, to.Normalized() * Constants.HulkThrowKnock + Vector3.Up * 6f, this);
                    BossPeril = Peril.None;
                    Brute = BrutePhase.Smash; _bruteT = Constants.BruteSmashRecover;
                }
                else { Brute = BrutePhase.Winded; _bruteT = Constants.HulkGrabMissPause; }   // the pause after a miss
                break;
            case HulkHand.Claw:
                Snaps++;
                if (inFront && !dodged)
                {
                    BruteHits++;
                    bool guarded = pl != null && pl.IsBlocking;
                    BossPeril = Peril.Grab;
                    Target.TakeHit(Constants.HulkSnapDamage * BlowScale, to.Normalized() * 4f, this);
                    BossPeril = Peril.None;
                    if (guarded && pl != null) { GuardsBroken++; pl.BreakGuard(); }   // it crushes any guard
                    Brute = BrutePhase.Smash; _bruteT = Constants.BruteSmashRecover;
                }
                else { Jams++; Brute = BrutePhase.Jammed; _bruteT = Constants.HulkClawJam; Remiris.Feedback.DamageNumber.SpawnText(GetParent(), GlobalPosition + Vector3.Up * (Def.Height + 0.9f), "The claw sticks", new Color("#F2C14E")); }
                break;
            case HulkHand.Shield:
                if (inFront && !dodged)
                {
                    Bashes++; BruteHits++;
                    Target.TakeHit(Constants.HulkBashDamage * BlowScale, to.Normalized() * Constants.HulkBashKnock + Vector3.Up * 2f, this);
                    if (pl != null && !pl.IsBlocking) pl.Stagger(0.5f, Vector3.Zero);
                }
                Brute = BrutePhase.Smash; _bruteT = Constants.BruteSmashRecover * 0.7f;
                break;
        }
    }

    /// <summary>The glove swing (amber, blockable). Two blocked in a row break the guard. False = it missed.</summary>
    bool BruteSmash()
    {
        var tb = Target?.Body;
        if (tb == null || !IsInstanceValid(tb)) return false;
        var to = Flat(tb.GlobalPosition - GlobalPosition);
        if (to.Length() > Constants.BruteSmashRange + 0.4f || Forward.AngleTo(to) > Mathf.DegToRad(Constants.BruteSwingArc)) return false;
        BruteHits++;
        var pl = tb as Remiris.Player.PlayerController;
        bool invuln = pl != null && pl.Invulnerable;
        if (invuln) { Target.TakeHit(0f, Vector3.Zero, this); return false; }
        bool blocked = pl != null && pl.IsBlocking && !pl.ParryReady;
        Target.TakeHit(Constants.BruteSmashDamage * BlowScale, to.Normalized() * Constants.BruteSmashKnock + Vector3.Up * 2f, this);
        _blockedSwings = blocked ? _blockedSwings + 1 : 0;
        if (blocked && _blockedSwings >= 2 && pl != null) { _blockedSwings = 0; GuardsBroken++; pl.BreakGuard(); }
        return true;
    }
}
