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
    public enum BrutePhase { Off, Advance, SmashWind, Smash, StampWind, ChargeWind, Charge, Winded }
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
    bool BruteOn => Kind == ThrallKind.Hulk && !Unleashed && Target?.Body is Remiris.Player.PlayerController p && !p.ChildMode && !Blind;
    public bool BruteOpen => Brute == BrutePhase.Winded || PostureBroken;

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
        return SideOf(source) switch { 1 => Constants.BruteFrontMult, -1 => Constants.BruteBackMult, _ => 1f };
    }

    float BrutePostureMult(Node3D source)
    {
        if (Kind != ThrallKind.Hulk || !BruteOn) return 1f;
        if (Brute == BrutePhase.Winded) return Constants.BruteWindedPosture;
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
            if (side == 1) { ArmourDeflects++; Remiris.Feedback.DamageNumber.SpawnText(GetParent(), GlobalPosition + Vector3.Up * (Def.Height + 0.9f), "CLANG", new Color("#B8BCC4")); }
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
        bool engaged = BruteOn && State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover;
        if (!engaged || State is AiState.Dead or AiState.Stunned or AiState.Staggered || PostureBroken)
        {
            AccelOverride = 0f;
            if (Brute != BrutePhase.Off) { BruteTellOff(); if (PostureBroken || State is AiState.Stunned or AiState.Staggered) Brute = BrutePhase.Advance; else Brute = BrutePhase.Off; }
            return false;
        }
        if (State != AiState.Chase) Enter(AiState.Chase);   // the brute keeps its own rhythm (the thrall lunge is the child's)
        if (Brute == BrutePhase.Off) { Brute = BrutePhase.Advance; _bruteChargeCd = Constants.BruteChargeOpen; }
        var tb = Target.Body;
        var to = Flat(tb.GlobalPosition - GlobalPosition);
        float dist = to.Length();
        Sense.Awareness = 1f; Sense.LastKnown = tb.GlobalPosition; Sense.HasLastKnown = true; Sense.SinceSeen = 0f;
        _bruteSmashCd -= d; _bruteChargeCd -= d;
        _drive = true;
        AccelOverride = Brute == BrutePhase.Charge ? Constants.BruteChargeAccel : 0f;
        switch (Brute)
        {
            case BrutePhase.Advance:
                BruteTurn(tb.GlobalPosition, Constants.BruteTurnRate, d);
                _desired = dist > Constants.BruteSmashRange * 0.8f ? Forward * Constants.BruteWalkSpeed * sf : Vector3.Zero;
                if (dist <= Constants.BruteSmashRange && _bruteSmashCd <= 0f && Forward.Dot(to.Normalized()) > 0.5f)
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
                    if (dist <= Constants.BruteStampRadius) { BruteHits++; Target.TakeHit(Constants.BruteStampDamage, to.Normalized() * 6f + Vector3.Up * 4f, this); }
                    Brute = BrutePhase.Smash; _bruteT = Constants.BruteSmashRecover;
                }
                break;
            case BrutePhase.ChargeWind:
                _desired = Vector3.Zero;
                _bruteT -= d;
                // it tracks the player for the first half of the wind, then the line is set (the tell shows where it goes)
                if (_bruteT > Constants.BruteChargeWindup * 0.5f) BruteTurn(tb.GlobalPosition, Constants.BruteTurnRate * 2f, d);
                BruteTell(_bruteT, Constants.BruteChargeWindup, Peril.Sweep);
                if (_bruteT <= 0f) { Brute = BrutePhase.Charge; _bruteT = Constants.BruteChargeSeconds; _chargeDir = Forward; _bruteHitDone = false; }
                break;
            case BrutePhase.Charge:
                BossPeril = Peril.Sweep; BossTellLeft = 0f;
                _desired = _chargeDir * Constants.BruteChargeSpeed * Mathf.Max(0.3f, sf);
                _bruteT -= d;
                if (!_bruteHitDone && dist <= Def.Radius + 0.9f && _chargeDir.Dot(to.Normalized()) > 0.2f)
                {
                    _bruteHitDone = true; BruteHits++;
                    Target.TakeHit(Constants.BruteChargeDamage, _chargeDir * Constants.BruteChargeKnock + Vector3.Up * 3f, this);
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
        Target.TakeHit(Constants.BruteSmashDamage, to.Normalized() * Constants.BruteSmashKnock + Vector3.Up * 2f, this);
        _blockedSwings = blocked ? _blockedSwings + 1 : 0;
        if (blocked && _blockedSwings >= 2 && pl != null) { _blockedSwings = 0; GuardsBroken++; pl.BreakGuard(); }
        return true;
    }
}
