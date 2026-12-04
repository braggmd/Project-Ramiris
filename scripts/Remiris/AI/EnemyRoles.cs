using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.AI;

/// <summary>v9 enemy variety: the two hybrid lines the Cult bible lists as candidates, built on the ordinary foe brain.
///   Skirler  small, fast, weak. Brave in a flock; when the flock is cut below its nerve the rest scatter for a moment.
///   Binder   slow and heavy. It goes for the vulnerable: it seizes the companion if one is near, else the player,
///            and squeezes. Hitting the Binder hard enough breaks the hold and leaves it reeling.
/// Names and behaviour are [DRAFT - Claude] from the vault's Cult enemy bible. PROTOTYPE [GUESS] numbers in Constants.</summary>
public partial class EnemyRole : Node
{
    public enum RoleKind { Skirler, Binder }
    public RoleKind Role;
    public static readonly List<EnemyRole> All = new();

    // Skirler
    public int Flock { get; private set; } = 1;
    public bool Brave => Flock >= Constants.SkirlerFlockNerve;
    public int Scatters { get; private set; }
    public float ScatterT { get; private set; }
    bool _wasBrave;

    // Binder
    public Node3D Holding { get; private set; }
    public float HoldT { get; private set; }
    public int Holds { get; private set; }
    public int Broken { get; private set; }
    public float HoldCooldown { get; private set; }
    /// <summary>Tests: hold off the Binder's own seize for a while.</summary>
    public void DebugHoldCooldown(float s) => HoldCooldown = s;
    float _squeezeT, _hurtInHold;

    EnemyAI _e;
    Node3D _wingL, _wingR;
    float _flap;
    // the wasp (Oriid 12/03): erratic darts, a hover, venom on the sting
    public int Jinks { get; private set; }
    public int Envenoms { get; private set; }
    float _jinkT, _jinkLeft, _bob;
    Node3D _lookSeen;
    /// <summary>m the look floats off the ground now.</summary>
    public float HoverNow { get; private set; }
    Vector3 _jinkDir;
    readonly List<(Node3D n, float y)> _hoverParts = new();
    static readonly RandomNumberGenerator Rng = new();

    static readonly NodePath RolePath = "EnemyRole";   // cached: a string path makes a new NodePath on every call
    public static EnemyRole Of(EnemyAI e) => e?.GetNodeOrNull<EnemyRole>(RolePath);

    /// <summary>Called for every foe as it is set up; only the hybrid lines get a role.</summary>
    public static EnemyRole AttachFor(EnemyAI e)
    {
        RoleKind? k = e.Def.Id switch { "skirler" => RoleKind.Skirler, "binder" => RoleKind.Binder, _ => null };
        if (k == null) return null;
        var r = new EnemyRole { Name = "EnemyRole", Role = k.Value, _e = e };
        e.AddChild(r);
        e.CorruptedOverride = true;   // sludge-made: they bleed black
        r.Dress();
        if (k == RoleKind.Skirler) e.MoveWeight = m => m.Id is "rake" or "dive" && Roofed(e.Target?.Body as Node3D) ? 0f : 1f;
        return r;
    }

    /// <summary>Skirlers: is this body under a roof (anything solid overhead within Constants.SkirlerRoofCheck)? Cached
    /// 15 physics frames per body. Foes and players don't count as a roof.</summary>
    public static bool Roofed(Node3D body)
    {
        if (body == null || !IsInstanceValid(body) || !body.IsInsideTree()) return false;
        ulong id = body.GetInstanceId(); ulong now = Engine.GetPhysicsFrames();
        if (_roofCache.TryGetValue(id, out var c) && now - c.at < 15) return c.roofed;
        var space = body.GetWorld3D().DirectSpaceState;
        var from = body.GlobalPosition + Vector3.Up * 1.9f;
        var q = PhysicsRayQueryParameters3D.Create(from, from + Vector3.Up * Constants.SkirlerRoofCheck);
        var skip = new Godot.Collections.Array<Rid>();
        if (body is CollisionObject3D co) skip.Add(co.GetRid());
        bool roofed = false;
        for (int i = 0; i < 4; i++)
        {
            q.Exclude = skip;
            var hit = space.IntersectRay(q);
            if (hit.Count == 0) break;
            var col = hit["collider"].AsGodotObject();
            if (col is EnemyAI || col is Node n && n.IsInGroup("player")) { skip.Add(hit["rid"].AsRid()); continue; }
            roofed = true; break;
        }
        _roofCache[id] = (now, roofed);
        RoofChecks++;
        return roofed;
    }
    static readonly Dictionary<ulong, (ulong at, bool roofed)> _roofCache = new();
    public static int RoofChecks { get; private set; }

    public override void _EnterTree() => All.Add(this);
    public override void _ExitTree() { All.Remove(this); Release(false); }

    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
    bool Up => _e != null && IsInstanceValid(_e) && _e.Health != null && !_e.Health.IsDead && _e.State != AiState.Dead;

    void Dress()
    {
        var dark = new StandardMaterial3D { AlbedoColor = new Color("#15121B"), Roughness = 0.6f };
        if (Role == RoleKind.Skirler)
        {
            _wingL = Wing(-1f, dark); _wingR = Wing(1f, dark);
        }
        else
        {   // Oriid 12/03: a wasp (the art thread's model replaces this look): wings, a barbed sting under the tail
            _wingL = Wing(-1f, dark); _wingR = Wing(1f, dark);
            _wingL.Position = new Vector3(-0.2f, 1.3f, 0.1f); _wingR.Position = new Vector3(0.2f, 1.3f, 0.1f);
            _e.AddChild(new MeshInstance3D { Name = "Stinger", Mesh = new CylinderMesh { TopRadius = 0.09f, BottomRadius = 0.0f, Height = 0.55f }, MaterialOverride = dark, Position = new Vector3(0f, 0.45f, 0.4f), Rotation = new Vector3(-1.0f, 0f, 0f) });
            foreach (var c in _e.GetChildren())
                if (c is Node3D n && (n is MeshInstance3D || n.Name == "Look" || n == _wingL || n == _wingR) && !n.Name.ToString().StartsWith("FeelTell") && n.Name != "SightCone" && n.Name != "WindupTell")
                { _hoverParts.Add((n, n.Position.Y)); if (n.Name == "Look") _lookSeen = n; }
            _e.OnMoveHit += (foe, mv, target, hurt) =>
            {
                if (target is not PlayerController p) return;
                if (mv.Id == "sting" && hurt)
                {   // the sting binds and burns (venom)
                    p.Afflictions.Envenom(); Envenoms++;
                    p.Afflictions.Bind(Constants.BinderBoundSeconds);
                }
                else if (mv.Id == "dive" && Holding == null && !p.Invulnerable && !p.Health.IsDead) Seize(p);   // the dive seizes
            };
            _jinkT = Rng.RandfRange(Constants.BinderJinkMin, Constants.BinderJinkMax);
        }
    }

    Node3D Wing(float sx, Material m)
    {
        var pivot = new Node3D { Name = sx < 0 ? "WingL" : "WingR", Position = new Vector3(0.18f * sx, 0.85f, 0f) };
        pivot.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.85f, 0.03f, 0.45f) }, MaterialOverride = m, Position = new Vector3(0.45f * sx, 0f, 0f) });
        _e.AddChild(pivot);
        return pivot;
    }

    public override void _PhysicsProcess(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_PhysicsProcess(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Ai, fc); }   // v9 perf pass: per-system meter
    void Timed_PhysicsProcess(double delta)
    {
        float d = (float)delta;
        if (!Up)
        {
            Release(false);
            if (_e != null && IsInstanceValid(_e)) { _e.SteerAdd = Vector3.Zero; if (_seizeT > 0f) { _seizeT = 0f; _e.BossTellLeft = 0f; _e.BossUnblockable = false; } }
            return;
        }
        if (Role == RoleKind.Skirler) SkirlerTick(d); else BinderTick(d);
    }

    void SkirlerTick(float d)
    {
        _flap += d * (ScatterT > 0f ? 22f : 13f);   // (a Binder beats its wings in JinkTick)
        float a = Mathf.Sin(_flap) * 0.6f;
        if (_wingL != null) { _wingL.Rotation = new Vector3(0, 0, -a); _wingR.Rotation = new Vector3(0, 0, a); }
        Flock = All.Count(o => o.Role == RoleKind.Skirler && o.Up && Flat(o._e.GlobalPosition - _e.GlobalPosition).Length() <= Constants.SkirlerFlockRadius);
        if (_wasBrave && !Brave)
        {   // the flock just lost its nerve
            Scatters++; ScatterT = Constants.SkirlerScatterSeconds;
        }
        _wasBrave = Brave;
        if (ScatterT > 0f)
        {
            ScatterT -= d;
            var m = Morale.Of(_e);
            m.Fleeing = true; m.BrokenLeft = Mathf.Max(m.BrokenLeft, 0.25f);
        }
    }

    /// <summary>The Binder's wasp flight: it hovers and darts sideways at random while it closes and circles; in a windup it hangs
    /// still (the tell), and a strike or a stagger flies straight.</summary>
    void JinkTick(float d)
    {
        _bob += d;
        _flap += d * 38f;   // a wasp's wing blur
        if (_lookSeen == null && _e.GetNodeOrNull<Node3D>("Look") is { } look) { _lookSeen = look; _hoverParts.Add((look, look.Position.Y)); }   // the art thread's model, hooked after spawn
        float a = Mathf.Sin(_flap) * 0.5f;
        if (_wingL != null) { _wingL.Rotation = new Vector3(0, 0, -a); _wingR.Rotation = new Vector3(0, 0, a); }
        float lift = Constants.BinderHover + Mathf.Sin(_bob * 7.3f) * 0.12f + Mathf.Sin(_bob * 2.1f) * 0.08f;
        HoverNow = lift;
        foreach (var (n, y) in _hoverParts) if (IsInstanceValid(n)) n.Position = n.Position with { Y = y + lift };
        bool free = Holding == null && _seizeT <= 0f && _e.State is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Search;
        if (!free) { _e.SteerAdd = Vector3.Zero; _jinkLeft = 0f; return; }
        _jinkT -= d;
        if (_jinkT <= 0f)
        {
            _jinkT = Rng.RandfRange(Constants.BinderJinkMin, Constants.BinderJinkMax);
            var fwd = _e.Forward; fwd.Y = 0f;
            var side = fwd.LengthSquared() > 0.01f ? fwd.Normalized().Cross(Vector3.Up) : Vector3.Right;
            _jinkDir = (side * (Rng.Randf() < 0.5f ? -1f : 1f) + fwd.Normalized() * Rng.RandfRange(-0.4f, 0.6f)).Normalized();
            _jinkLeft = 0.22f; Jinks++;
        }
        if (_jinkLeft > 0f) { _jinkLeft -= d; _e.SteerAdd = _jinkDir * Constants.BinderJinkSpeed; }
        else _e.SteerAdd = Vector3.Zero;
    }

    /// <summary>Who a Binder goes for: the companion if she is close, else the player.</summary>
    public Node3D Prey()
    {
        var c = Companion.Instance;
        if (c != null && IsInstanceValid(c) && c.Alive && !c.Down && Flat(c.GlobalPosition - _e.GlobalPosition).Length() <= Constants.BinderPreyRange) return c;
        return _e.Target as Node3D;
    }

    float _seizeT; Node3D _seizeOn;
    public int SeizeTells { get; private set; }
    /// <summary>The drone rising to a whine as it lines up a dive (0.6 s before it).</summary>
    public int Whines { get; private set; }
    bool _wasDiveWind;

    void BinderTick(float d)
    {
        JinkTick(d);
        bool diveWind = _e.State == AiState.Windup && _e.CurMove?.Id == "dive";
        if (diveWind && !_wasDiveWind) { Whines++; Remiris.Audio.AudioHooks.Play("binder_whine", _e.GlobalPosition); }
        _wasDiveWind = diveWind;
        HoldCooldown -= d;
        if (_seizeT > 0f)
        {   // the seize tell: it hangs still with the perilous ring, then takes whoever is still in reach
            _seizeT -= d;
            _e.Pin(0.1f);
            _e.BossTellLeft = Mathf.Max(0.001f, _seizeT); _e.BossTellTotal = Constants.BinderSeizeTell; _e.BossUnblockable = true;
            if (_seizeT > 0f) return;
            _e.BossTellLeft = 0f; _e.BossUnblockable = false;
            var on = _seizeOn; _seizeOn = null;
            bool stunned = _e.State is AiState.Stunned or AiState.Staggered || _e.PostureBroken;
            if (!stunned && on != null && IsInstanceValid(on) && Flat(on.GlobalPosition - _e.GlobalPosition).Length() <= Constants.BinderReach + 0.4f
                && !(on is PlayerController ip && ip.Invulnerable)) Seize(on);
            else HoldCooldown = Constants.BinderHoldCooldown * 0.5f;   // dodged: it darts off and tries again soon
            return;
        }
        if (Holding != null)
        {
            bool gone = !IsInstanceValid(Holding) || (Holding is Companion hc && (!hc.Alive || hc.Down)) || (Holding is PlayerController hp && hp.Health.IsDead);
            HoldT -= d;
            if (gone || HoldT <= 0f) { Release(false); return; }
            _e.Pin(0.2f);
            _squeezeT -= d;
            if (_squeezeT <= 0f)
            {
                _squeezeT = Constants.BinderSqueezeEvery;
                if (Holding is Companion c) c.TakeHit(Constants.BinderSqueeze, Vector3.Zero, _e);
                else if (Holding is PlayerController p)
                {   // held, it stings: every squeeze adds venom
                    p.TakeHit(Constants.BinderSqueeze * Constants.BinderPlayerShare, Vector3.Zero, _e);
                    p.Afflictions.Envenom(); Envenoms++;
                }
            }
            return;
        }
        if (HoldCooldown > 0f || _e.Target == null || _e.State is AiState.Stunned or AiState.Staggered || _e.FleeingNow) return;
        var prey = Prey();
        if (prey == null || !IsInstanceValid(prey)) return;
        if (prey is PlayerController pc && (pc.CutsceneLock || pc.Health.IsDead)) return;
        if (Flat(prey.GlobalPosition - _e.GlobalPosition).Length() <= Constants.BinderReach)
        { _seizeT = Constants.BinderSeizeTell; _seizeOn = prey; SeizeTells++; _e.SteerAdd = Vector3.Zero; }
    }

    void Seize(Node3D prey)
    {
        Holding = prey; HoldT = Constants.BinderHoldSeconds; _squeezeT = Constants.BinderSqueezeEvery; _hurtInHold = 0f; Holds++;
        if (prey is Companion c) c.Held = true;
        else if (prey is PlayerController p) p.HoldSpeedMult = Constants.BinderPlayerSpeedMult;
        Remiris.Feedback.DamageNumber.SpawnText(_e.GetParent(), prey.GlobalPosition + Vector3.Up * 2.3f, prey is Companion ? $"{Companion.DisplayName} is held! Strike the Binder" : "Held! Strike the Binder", new Color("#E8D9C0"));
    }

    /// <summary>Damage to a Binder while it holds someone counts toward breaking the hold.</summary>
    void OnHurt(float amount)
    {
        if (Holding == null || amount <= 0f) return;
        _hurtInHold += amount;
        if (_hurtInHold >= Constants.BinderBreakDamage) Release(true);
    }

    void Release(bool broken)
    {
        if (Holding == null) return;
        if (IsInstanceValid(Holding))
        {
            if (Holding is Companion c) c.Held = false;
            else if (Holding is PlayerController p) p.HoldSpeedMult = 1f;
        }
        Holding = null; HoldT = 0f; HoldCooldown = Constants.BinderHoldCooldown;
        if (broken && Up) { Broken++; _e.StunFor(Constants.BinderReelSeconds); }
    }

    public override void _Ready()
    {
        if (Role == RoleKind.Binder && _e?.Health != null) _e.Health.OnDamaged += (amt, _) => OnHurt(amt);
    }
}
