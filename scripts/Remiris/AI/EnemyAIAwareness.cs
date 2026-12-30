using System;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>12/29 stealth and awareness: what a foe does with a grown player it has not seen, has just seen, or has lost.
/// The child's Prologue keeps its own tuned rules (nothing here runs for a child).
///   Hunting   it is on the player now. Unaware = it is not, and has not seen them for a moment.
///   Sweep     a foe that loses the player goes on a little the way they were running, looks round, checks a hide spot or two
///             nearby (it never finds a hidden player, canon) and wider points, then goes back to its post. Any glimpse or
///             footstep pulls it to the new place.
///   Ambush    a weapon blow on an unaware foe: fodder drops outright from behind or from a crouch; an elite takes a heavy
///             blow and most of its break bar; bosses a little more than usual. Kin within AmbushNoise come and look.
///   Noise     cultists, raiders and beasts now go and look at a noise too (thralls and handlers always did).
/// All numbers PROTOTYPE (Constants).</summary>
public partial class EnemyAI
{
    public bool Hunting => State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover;
    bool TargetGrown => Target?.Body is PlayerController p && IsInstanceValid(p) && !p.ChildMode;
    bool HearsAsGrown => TargetGrown && Temper == WildTemper.None && !HasMeta("boss") && Tag != "captain";

    /// <summary>It does not know the player is there: standing or walking its post, or looking for someone it has lost.</summary>
    public bool Unaware => !Dormant && !Blind && !_frozenByDirector && Health is { IsDead: false }
        && (State is AiState.Idle or AiState.Patrol or AiState.GiveUp || State is AiState.Suspicious or AiState.Search && Sense.SinceSeen > Constants.AmbushUnseenSeconds);

    /// <summary>Seconds left of the "!" over a foe that has just seen the player (UI/FoeNotice).</summary>
    public float SpottedT { get; private set; }
    public int TimesLost { get; private set; }
    /// <summary>A foe has just begun to hunt a grown player.</summary>
    public static event Action<EnemyAI> Noticed;

    // ------------------------------------------------------------------ search
    int _sweepI; float _sweepLook, _sweepLeg, _sweepYaw; Vector3 _sweepAt; bool _sweeping;
    HideSpot _sweepChecked;
    public int SweepPointsChecked { get; private set; }

    void OnEnterAware(AiState from, AiState s)
    {
        bool was = from is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Windup or AiState.Strike or AiState.Recover or AiState.Staggered or AiState.Stunned;
        if (Hunting && !was && TargetGrown) { SpottedT = Constants.SpottedMarkSeconds; Noticed?.Invoke(this); }
        _sweeping = s == AiState.Search && TargetGrown && Temper == WildTemper.None;
        if (!_sweeping) return;
        _sweepI = 0; _sweepLook = _sweepLeg = 0f; _sweepChecked = null;
        if (from is AiState.Chase or AiState.Circle or AiState.Approach && !Sense.Sees)
        {   // lost: on past the last sight of them, the way they were going
            TimesLost++;
            var v = Target.Body is PlayerController p ? Flat(p.Velocity) : Vector3.Zero;
            if (v.Length() > 0.5f && _moveTarget + v.Normalized() * Constants.SearchLead is var lead && FloorTo(lead)) _moveTarget = lead;
        }
        _sweepAt = _moveTarget;
    }

    /// <summary>Search for a grown player. True = it handled the frame.</summary>
    bool SweepTick(float d, float sf)
    {
        if (!_sweeping) return false;
        if (Sense.Sees || Sense.Hears)
        {   // a glimpse or a footstep: that way, and start the round again
            _moveTarget = _sweepAt = Sense.LastKnown; _sweepI = 0; _sweepLook = _sweepLeg = 0f;
        }
        if (Flat(_moveTarget - GlobalPosition).Length() > 1.2f && _sweepLeg < Constants.SearchLegSeconds)
        {
            _sweepLeg += d;
            MoveTo(_moveTarget, Def.SearchSpeed * sf);
            if (EdgeStop()) _sweepLeg = Constants.SearchLegSeconds;   // the edge of a roof: it looks round from here
            _sweepYaw = _yaw;
            return true;
        }
        _sweepLook += d;
        _yaw = _sweepYaw + Mathf.Sin(_sweepLook / Constants.SearchLookSeconds * Mathf.Tau) * 1.2f;   // left, then right
        if (_sweepLook < Constants.SearchLookSeconds) return true;
        SweepPointsChecked++;
        if (++_sweepI > Constants.SearchPoints) { Enter(AiState.GiveUp); return true; }
        _sweepLook = _sweepLeg = 0f;
        var spot = HideSpot.All.Where(h => h != _sweepChecked && IsInstanceValid(h) && h.IsInsideTree() && Mathf.Abs(h.GlobalPosition.Y - GlobalPosition.Y) < 2f
                                           && Flat(h.GlobalPosition - _sweepAt).Length() <= Constants.SearchHideReach)
            .OrderBy(h => Flat(h.GlobalPosition - GlobalPosition).Length()).FirstOrDefault();
        if (spot != null && _sweepI % 2 == 1)
        {
            _sweepChecked = spot;
            var off = Flat(GlobalPosition - spot.GlobalPosition);
            _moveTarget = spot.GlobalPosition + (off.LengthSquared() > 0.01f ? off.Normalized() : Vector3.Back) * StealthTuning.InspectStandOff;
        }
        else
        {
            _moveTarget = GlobalPosition;   // nowhere safe to go: it looks round from here
            for (int i = 0; i < 5; i++)
            {
                float a = _rng.RandfRange(0f, Mathf.Tau);
                var to = _sweepAt + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * Constants.SearchSpread * _sweepI;
                if (FloorTo(to)) { _moveTarget = to; break; }
            }
        }
        return true;
    }

    /// <summary>Not a step off a ledge while it searches or walks back (kin and corners push the way it goes). True = it stopped.</summary>
    bool EdgeStop()
    {
        if (!TargetGrown || _desired.LengthSquared() < 0.01f) return false;
        var at = GlobalPosition + _desired.Normalized() * (Def.Radius + 0.5f);
        using var ray = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 0.8f, at + Vector3.Down * 1.5f, 1, new Godot.Collections.Array<Rid> { GetRid() });
        if (GetWorld3D().DirectSpaceState.IntersectRay(ray).Count > 0) return false;
        _desired = Vector3.Zero;
        return true;
    }

    /// <summary>Ground all the way there, no more than a step down: a search never sends a foe off a roof or a bridge.</summary>
    bool FloorTo(Vector3 to)
    {
        var from = GlobalPosition; var space = GetWorld3D().DirectSpaceState;
        var way = Flat(to - from); int steps = Mathf.Max(1, Mathf.CeilToInt(way.Length() / 1.5f));
        for (int i = 1; i <= steps; i++)
        {
            var at = from + way * ((float)i / steps);
            using var ray = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 1.5f, at + Vector3.Down * 1.5f, 1, new Godot.Collections.Array<Rid> { GetRid() });
            if (space.IntersectRay(ray).Count == 0) return false;
        }
        return true;
    }

    /// <summary>Go and look somewhere (a guess, not a sighting). Refused by a foe that is on the player or reeling.</summary>
    public bool LookFor(Vector3 at)
    {
        if (Hunting || State is AiState.Dead or AiState.Stunned or AiState.Staggered || Dormant || Blind || _frozenByDirector) return false;
        Sense.LastKnown = at; Sense.HasLastKnown = true;
        Sense.Awareness = Mathf.Clamp(Mathf.Max(Sense.Awareness, 0.5f), 0f, 0.9f);
        Enter(AiState.Search);
        return true;
    }

    /// <summary>It loses the player at once: whatever it knew is gone, and it looks round where it last saw them, then goes
    /// back to its post. For perks and powers (Vanish). Bosses, captains and the dead are not fooled. True = it lost them.</summary>
    public bool LoseTrack()
    {
        if (State is AiState.Dead or AiState.Idle or AiState.Patrol || Dormant || HasMeta("boss") || Tag == "captain" || GetNodeOrNull("BossRunner") != null) return false;
        if (HasToken) AttackToken.Release(this);
        var at = Sense.HasLastKnown ? Sense.LastKnown : GlobalPosition;
        Sense.Reset();
        Sense.LastKnown = at; Sense.HasLastKnown = true;
        if (State is not (AiState.Stunned or AiState.Staggered)) Enter(AiState.Search);
        Sense.Awareness = 0f;
        return true;
    }

    /// <summary>Put it on watch: it does not know the player is near. One point = it stands there; more = it walks them.</summary>
    public void StandWatch(IStealthTarget target, System.Collections.Generic.IEnumerable<Vector3> post, float yaw)
    {
        Target = target;
        Loop = post.ToList();
        Sense.Reset();
        _yaw = yaw; _wp = 0;
        State = AiState.Idle;
        Enter(Def.IsThrall || Loop.Count > 1 ? AiState.Patrol : AiState.Idle);
    }

    // ------------------------------------------------------------------ ambush
    /// <summary>A perk's extra on every ambush that does not drop the foe outright (First Blood). Null = x1.</summary>
    public static Func<PlayerController, float> AmbushBonus;
    /// <summary>An ambush landed (after its damage): the foe, and whether it fell.</summary>
    public static event Action<EnemyAI, bool> Ambushed;
    public static int Ambushes { get; private set; }
    public static int AmbushKills { get; private set; }

    /// <summary>The damage of a weapon blow on <paramref name="n"/>, raised when it is an unaware foe. The foe is returned
    /// only when the blow is an ambush (then call <see cref="AmbushLanded"/> after the damage).</summary>
    public static (EnemyAI foe, float damage) Ambush(Node n, Node owner, float dmg, HealthComponent hp)
    {
        if (owner is not PlayerController p || p.ChildMode || dmg <= 0f) return (null, dmg);
        if (FindAI(n) is not { } e || e.Target?.Body != p || !e.Unaware || e.Temper != WildTemper.None) return (null, dmg);
        float more = AmbushBonus?.Invoke(p) ?? 1f;
        if (e.HasMeta("boss") || e.Tag == "captain" || e.GetNodeOrNull("BossRunner") != null) return (e, dmg * Constants.AmbushBossMult * more);
        var to = Flat(e.GlobalPosition - p.GlobalPosition);
        bool quiet = p.Movement.IsCrouching || to.LengthSquared() > 1e-4f && e.Forward.Dot(to.Normalized()) > 0f;   // from a crouch, or behind it
        if (!quiet) return (e, dmg * Constants.AmbushFrontMult * more);
        if (e.HasPosture) return (e, dmg * Constants.AmbushEliteMult * more);
        return (e, e.HasWard ? dmg * Constants.AmbushEliteMult * more : Mathf.Max(dmg, hp.Current * 4f + 1f));   // fodder drops (x4: past any part or armour cut)
    }

    bool HasWard => GetChildren().OfType<EnemyWard>().Any();

    /// <summary>After the blow: kin close by hear it and come to look. Returns the break bar it adds.</summary>
    public float AmbushLanded(Node owner)
    {
        Ambushes++;
        if (Health.IsDead) AmbushKills++;
        var tree = GetTree();
        if (tree != null) WorldNoise.Emit(tree, GlobalPosition, Constants.AmbushNoise, "ambush");
        Ambushed?.Invoke(this, Health.IsDead);
        return HasPosture && !Health.IsDead ? PostureMax * Constants.AmbushPostureShare : 0f;
    }

    // ------------------------------------------------------------------ an errand (12/30: a guard who runs for the bell)
    /// <summary>It drops the fight and runs here. A blow that lands on it ends that (Levels/BreakInRules.cs sets it).</summary>
    public Vector3? Errand { get; private set; }
    /// <summary>12/30: how fast it goes there, times its chase (the night watch walks up to somebody).</summary>
    public float ErrandPace = 1f;
    bool _errandHooked; Vector3? _errandLook;
    /// <param name="look">Which way it stands once there (null: as it came).</param>
    public void RunTo(Vector3 at, Vector3? look = null)
    {
        Errand = at; _errandLook = look;
        if (HasToken) AttackToken.Release(this);
        if (_errandHooked) return;
        _errandHooked = true;
        Health.OnDamaged += (amt, _) => { if (amt > 0f) Errand = null; };
    }
    public void DropErrand() => Errand = null;
    /// <summary>12/30: the errand is done: calm again, and back to its beat.</summary>
    public void ReturnToPost() { Errand = null; if (!Hunting && !Health.IsDead) Enter(AiState.GiveUp); }
    bool ErrandTick(float sf)
    {
        if (Errand is not { } at || State is AiState.Stunned or AiState.Staggered or AiState.Dead) return false;
        if (_errandLook is { } look && Flat(at - GlobalPosition).Length() < 0.7f) { FaceTo(GlobalPosition + look, (float)GetPhysicsProcessDeltaTime()); }
        else MoveTo(at, Def.ChaseSpeed * ErrandPace * sf);
        return true;
    }

    /// <summary>12/30: how hard this one hits, times its own blow (the named fighters and crew leads; 1 = as the data says).</summary>
    public float BlowScale = 1f;

    void AwareTick(float d) { if (SpottedT > 0f) SpottedT -= d; }
}
