using Godot;
using Remiris.Coop;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Characters;

namespace Remiris.Story;

/// <summary>v9 co-op (OPTION, [DRAFT - Claude], PROTOTYPE numbers): a Keeper fights both players. Between moves it looks
/// again every CoopTuning.KeeperRetargetEvery seconds and turns to the other player when that player is nearer by more than
/// CoopTuning.KeeperRetargetMargin metres, or when its player is down. Strings it watched (the Rime Bride's echo) start over
/// on a switch. Solo nothing changes.</summary>
public partial class BossMoves
{
    float _retargetT;
    public int Switches { get; private set; }
    public PlayerController Target => _p;

    /// <summary>Turn to this player (tests, and the co-op pick).</summary>
    public void SetTarget(PlayerController p)
    {
        if (p == null || p == _p || !IsInstanceValid(p)) return;
        _p = p;
        if (Now != Step.Idle) { Now = Step.Idle; Current = null; Body?.Freeze_(false); }   // only when its player left mid-move
        Switches++;
        _swingsSeen = -1;   // the new player's swing count is its own
        _open.Clear();
    }

    void CoopPick(float d)
    {
        if (!IsInsideTree()) return;
        bool lost = _p == null || !IsInstanceValid(_p) || _p.Health == null || _p.Health.IsDead;
        if (!lost && !CoopWorld.TwoIn(GetTree())) return;
        _retargetT -= d;
        if (!lost && _retargetT > 0f) return;
        _retargetT = CoopTuning.KeeperRetargetEvery;
        var at = Body.GlobalPosition;
        var near = CoopWorld.Nearest(GetTree(), at, lost ? null : _p);
        if (near == null || near == _p) return;
        if (lost || at.DistanceTo(near.GlobalPosition) + CoopTuning.KeeperRetargetMargin < at.DistanceTo(_p.GlobalPosition)) SetTarget(near);
    }
}

/// <summary>v9 co-op split-screen polish: a Keeper fight in progress is findable (group keeper_fight) so the co-op view can
/// frame its arena and a player can drop in between its moves.</summary>
public partial class BossMoves
{
    public const string FightGroup = "keeper_fight";
    /// <summary>How far its arena reaches round it (m), for the co-op view.</summary>
    public float ArenaReach = CoopTuning.KeeperArenaRadius;
    public override void _EnterTree() => AddToGroup(FightGroup);
    public bool FightOn => Body != null && IsInstanceValid(Body) && Body.Health != null && !Body.Health.IsDead;
}

/// <summary>v9 co-op: the duels (Cassius, Wade) with two players. Every player's casts and blows count: either player's
/// Thrum blow breaks Wade's iron guard, either player's Dawnlight burns Cassius's mantle, and each player anchors
/// themselves against the well or the seal with their own Hoarfrost or Draw cast. With two players the iron guard blocks
/// only blows from in front of him, so the partner behind him lands theirs (solo: unchanged, all blows while it faces you).</summary>
public partial class BossMoves
{
    sealed class SeatHook
    {
        public Remiris.Field.PolarityCaster Caster; public Remiris.Combat.StanceCombat Combat;
        public System.Action<Polarity, float, Vector3, Vector3, bool> Cast;
        public System.Action<Node, float, Vector3, Vector3> Hit;
        public int Dawn, Frost, Draw;   // casts counted so far (only Pyre, Hoarfrost and Volt raise OnCast; the counts cover every power)
    }
    readonly System.Collections.Generic.Dictionary<PlayerController, SeatHook> _seatHooks = new();
    readonly System.Collections.Generic.Dictionary<PlayerController, float> _anchorBy = new();
    public int DuelSeatsHooked => _seatHooks.Count;

    System.Collections.Generic.List<PlayerController> DuelSeats() => IsInsideTree() ? CoopWorld.Seats(GetTree(), _p) : new() { _p };

    float AnchorAt(PlayerController who) => Mathf.Max(_anchorBy.TryGetValue(who, out var t) ? t : -99f, who == _p ? _lastAnchorCast : -99f);

    void DuelHookSeats()
    {
        // a player who dropped out is let go (their hooks off, their anchor forgotten)
        if (_seatHooks.Count > 0)
            foreach (var gone in System.Linq.Enumerable.ToList(System.Linq.Enumerable.Where(_seatHooks.Keys, k => k == null || !IsInstanceValid(k) || !k.IsInsideTree() || (k != _p && !CoopWorld.TwoIn(GetTree())))))
            {
                var h = _seatHooks[gone];
                if (h.Caster != null && IsInstanceValid(h.Caster)) h.Caster.OnCast -= h.Cast;
                if (h.Combat != null && IsInstanceValid(h.Combat)) h.Combat.OnHitDetail -= h.Hit;
                _seatHooks.Remove(gone); _anchorBy.Remove(gone);
            }
        if (!CoopWorld.TwoIn(GetTree()) && _guarding.Contains(this)) { Body.Health.GodMode = GuardLeft > 0f; GuardOff(); }
        foreach (var who in DuelSeats())
        {
            if (who == null || !IsInstanceValid(who) || who.Caster == null || who.Combat == null || _seatHooks.ContainsKey(who)) continue;
            var seat = who;
            var h = new SeatHook { Caster = who.Caster, Combat = who.Combat,
                Dawn = who.Caster.CastsByPolarity[Polarity.Luminous], Frost = who.Caster.CastsByPolarity[Polarity.Kinetic], Draw = who.Caster.CastsByPolarity[Polarity.Gravitational] };
            h.Cast = (pol, _, _, _, _) =>
            {
                if (!IsInstanceValid(this)) return;
                if (pol is Polarity.Kinetic or Polarity.Gravitational) _anchorBy[seat] = _clock;
                if (pol == Polarity.Luminous && MantleOn) Dazzle();
            };
            h.Hit = (target, dmg, point, dir) =>
            {
                if (!IsInstanceValid(this) || Body == null || !IsInstanceValid(Body)) return;
                for (var n = target; n != null; n = n.GetParent()) if (n == Body) { DuelHit(seat.Combat.CurrentWeave); return; }
            };
            who.Caster.OnCast += h.Cast;
            who.Combat.OnHitDetail += h.Hit;
            _seatHooks[who] = h;
        }
        // every power's casts, read from the counts: Dawnlight burns the mantle, Hoarfrost or Draw anchors that player
        foreach (var (who, h) in _seatHooks)
        {
            if (h.Caster == null || !IsInstanceValid(h.Caster)) continue;
            var c = h.Caster.CastsByPolarity;
            if (c[Polarity.Luminous] > h.Dawn && MantleOn) Dazzle();
            if (c[Polarity.Kinetic] > h.Frost || c[Polarity.Gravitational] > h.Draw) _anchorBy[who] = _clock;
            h.Dawn = c[Polarity.Luminous]; h.Frost = c[Polarity.Kinetic]; h.Draw = c[Polarity.Gravitational];
        }
    }

    void DuelUnhookSeats()
    {
        foreach (var (who, h) in _seatHooks)
        {
            if (h.Caster != null && IsInstanceValid(h.Caster)) h.Caster.OnCast -= h.Cast;
            if (h.Combat != null && IsInstanceValid(h.Combat)) h.Combat.OnHitDetail -= h.Hit;
        }
        _seatHooks.Clear();
        GuardOff();
    }

    // ---- the iron guard with two players: blocks by where the blow comes from
    static readonly System.Collections.Generic.HashSet<BossMoves> _guarding = new();
    static System.Func<Node, Node, float, bool> _guardPrev;
    static bool _guardInstalled;
    /// <summary>True when the last blow on it was turned by the guard (co-op path).</summary>
    public bool GuardBlockedLast { get; private set; }
    public int GuardBlocksCoop { get; private set; }

    void GuardFront(bool frontOfTarget)
    {
        if (!IsInsideTree() || !CoopWorld.TwoIn(GetTree())) { Body.Health.GodMode = frontOfTarget; return; }
        Body.Health.GodMode = false;
        _guarding.Add(this);
        if (!_guardInstalled) { _guardPrev = HealthComponent.Intercept; HealthComponent.Intercept = GuardIntercept; _guardInstalled = true; }
    }

    void GuardOff()
    {
        _guarding.Remove(this);
        if (_guarding.Count == 0 && _guardInstalled && HealthComponent.Intercept == GuardIntercept) { HealthComponent.Intercept = _guardPrev; _guardInstalled = false; _guardPrev = null; }
    }

    static bool GuardIntercept(Node source, Node body, float amount)
    {
        foreach (var g in _guarding)
        {
            if (!IsInstanceValid(g) || g.Body != body || g.GuardLeft <= 0f) continue;
            g.GuardBlockedLast = false;
            if (source is Node3D s)
            {
                var fwd = -g.Body.GlobalBasis.Z; fwd.Y = 0f;
                var to = s.GlobalPosition - g.Body.GlobalPosition; to.Y = 0f;
                if (fwd.LengthSquared() > 0.01f && to.LengthSquared() > 0.01f && fwd.Normalized().Dot(to.Normalized()) > 0.2f)
                { g.GuardBlockedLast = true; g.GuardBlocksCoop++; return true; }
            }
        }
        return _guardPrev?.Invoke(source, body, amount) ?? false;
    }
}

/// <summary>v9 co-op: the priests' called foes split over the players (first to the one it fights, the next to the other).</summary>
public partial class BossMoves
{
    PlayerController SummonTarget(int i)
    {
        var seats = IsInsideTree() ? CoopWorld.Seats(GetTree(), _p) : new System.Collections.Generic.List<PlayerController> { _p };
        seats.RemoveAll(s => s == null || !IsInstanceValid(s) || s.Health == null || s.Health.IsDead);
        if (seats.Count < 2) return _p;
        seats.Remove(_p); seats.Insert(0, _p);
        return seats[i % seats.Count];
    }
}
