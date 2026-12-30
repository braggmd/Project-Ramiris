using System.Collections.Generic;
using Godot;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Field;

/// <summary>The twists of a built cast (Oriid's card 12/29, Systems/Casts.cs): leap (each hit jumps on to the next nearest
/// foe), echo (the cast goes off again from the same spot a moment later) and drink (each foe hit gives back Ramiri and
/// health). They sit on top of the focus shapes in PolarityCasterFoci.cs. A twist never sets off a twist, so no mix loops;
/// apart from that nothing is capped, on purpose: a strong mix is the player's to find.</summary>
public partial class PolarityCaster
{
    /// <summary>Hits landed by leaps and echoes since the last built cast.</summary>
    public int LastTwistHits { get; private set; }
    public int EchoesFired { get; private set; }
    /// <summary>Ramiri the last drinking cast was owed back (it still counts when the pool is full).</summary>
    public float LastDrink { get; private set; }
    bool _inTwist;
    Vector3 _twistHand;

    /// <summary>Where the force of a built cast comes from: the hand, the burst, or the body a leap left.</summary>
    internal Vector3 ShapeFrom;
    /// <summary>Bodies thrown by built Thrum casts.</summary>
    public int BuiltThrows { get; private set; }
    Vector3? _wellAt;

    /// <summary>A fan or a lance goes off (12/30). A built Draw cast leaves a short well at the nearest body it struck, so
    /// the rest of the line or the crowd is dragged onto it.</summary>
    int ThrowShape(Foci.Def f, Ctx aim, float dmg, Vector3 muzzle)
    {
        ShapeFrom = muzzle;
        _wellAt = null;
        int hits = f.Shape == "scatter" ? Scatter(f, aim, dmg, muzzle) : Lance(f, aim, dmg, muzzle);
        if (_wellAt is { } at) FocusWell(at, Constants.BuiltDrawWellRadius, built: true);
        _wellAt = null;
        return hits;
    }

    /// <summary>The gravity powers act on the body itself: a built Thrum cast throws it back, a Draw fan or lance notes
    /// where its well opens (a Bell and a Snare open theirs where they burst).</summary>
    void BuiltForce(Node3D body, Foci.Def f)
    {
        if (f.Polarity == Polarity.Gravitational && f.Shape is "scatter" or "lance")
        {
            var at = body.GlobalPosition + Vector3.Up * 0.6f;
            if (_wellAt is not { } was || at.DistanceSquaredTo(ShapeFrom) < was.DistanceSquaredTo(ShapeFrom)) _wellAt = at;
        }
        if (f.Polarity == Polarity.Resonant && f.Twist.Id == "echo" && !_inTwist && f.Shape is "lob" or "mine") return;   // the first burst holds them, the echo throws them (else they are gone before it)
        if (f.Polarity != Polarity.Resonant || body is not RigidBody3D rb || rb.Freeze) return;
        var away = rb.GlobalPosition - ShapeFrom; away.Y = 0f;
        var push = ((away.LengthSquared() > 0.01f ? away.Normalized() : Vector3.Zero) + Vector3.Up * 0.35f).Normalized();
        float mag = Constants.BuiltThrumImpulse / (f.Shape == "scatter" ? Mathf.Max(1, f.Count) : 1);   // a fan's whole spray on one body = one throw
        rb.Sleeping = false;
        rb.ApplyCentralImpulse(push * mag);
        (rb as IPushReactive)?.OnPushed(push * mag, "thrum");
        BuiltThrows++;
    }

    /// <summary>A built Draw well opens with a yank: a foe on its feet braces against a well's steady pull, so it is tugged
    /// off them first. Heavy foes stand (DrawRules, as with the plain pull).</summary>
    void BuiltDrag(Vector3 at, float r)
    {
        foreach (var b in FociFoesNear(at, r))
        {
            if (b is not RigidBody3D rb || !DrawRules.CanPull(rb, _owner)) continue;
            var to = at - rb.GlobalPosition; to.Y = 0f;
            if (to.Length() < 0.6f) continue;
            var pull = to.Normalized() * Constants.BuiltDrawImpulse;
            rb.Sleeping = false;
            rb.ApplyCentralImpulse(pull);
            (rb as IPushReactive)?.OnPushed(pull, "draw");
        }
    }

    /// <summary>A body took a hit from a built cast: leap on, or show the drink running back to the hand.</summary>
    void TwistHit(Node3D body, float dmg, Foci.Def f)
    {
        if (f.Twist == null) return;
        BuiltForce(body, f);
        if (_inTwist) { LastTwistHits++; return; }
        if (f.Twist.Id == "leap") Leap(body, dmg, f);
        else if (f.Twist.Id == "drink") FocusStreak(body.GlobalPosition + Vector3.Up * 0.9f, _owner is Node3D o ? o.GlobalPosition + Vector3.Up * 1.1f : _twistHand, f.Polarity, 0.035f);
    }

    void Leap(Node3D from, float dmg, Foci.Def f)
    {
        var met = new HashSet<Node3D> { from };
        var shapeFrom = ShapeFrom;
        var at = from.GlobalPosition + Vector3.Up * 0.9f;
        _inTwist = true;
        try
        {
            for (int i = 0; i < f.Twist.Jumps; i++)
            {
                dmg *= f.Twist.Keep;
                Node3D next = null;
                float best = float.MaxValue;
                foreach (var b in FociFoesNear(at, f.Twist.Range))
                {
                    if (met.Contains(b)) continue;
                    float d = b.GlobalPosition.DistanceSquaredTo(at);
                    if (d < best && LeapClear(at, b.GlobalPosition + Vector3.Up * 0.9f)) { best = d; next = b; }
                }
                if (next == null) break;
                met.Add(next);
                var to = next.GlobalPosition + Vector3.Up * 0.9f;
                FocusStreak(at, to, f.Polarity, 0.09f);
                PolarityFx.Burst(World, to, f.Polarity, false, 0.4f);
                ShapeFrom = at;
                FocusHurt(next, dmg, f);
                at = to;
            }
        }
        finally { _inTwist = false; ShapeFrom = shapeFrom; }
    }

    /// <summary>Nothing solid between two bodies (other bodies don't block a leap).</summary>
    bool LeapClear(Vector3 from, Vector3 to)
    {
        var space = _owner.GetWorld3D().DirectSpaceState;
        var ex = new Godot.Collections.Array<Rid> { _owner.GetRid() };
        for (int k = 0; k < 10; k++)
        {
            var q = PhysicsRayQueryParameters3D.Create(from, to);
            q.Exclude = ex;
            var hit = space.IntersectRay(q);
            if (hit.Count == 0) return true;
            if (hit["collider"].AsGodotObject() is not CollisionObject3D co || Remiris.Characters.HealthComponent.FindOn(co) == null && StatusHost.FindOn(co) == null) return false;
            ex.Add(co.GetRid());
        }
        return false;
    }

    /// <summary>Leaves an echo at <paramref name="at"/> that runs <paramref name="again"/> after the twist's delay.</summary>
    internal void LeaveEcho(Foci.Def f, Vector3 at, System.Action again)
    {
        if (f.Twist?.Id != "echo" || _inTwist) return;
        var e = new CastEcho { Caster = this, Def = f, Again = again, TopLevel = true };
        World.AddChild(e);
        e.GlobalPosition = at;
    }

    internal void EchoNow(System.Action again)
    {
        _inTwist = true;
        EchoesFired++;
        try { again(); }
        finally { _inTwist = false; }
    }

    /// <summary>A drinking cast landed on <paramref name="hits"/> foes: Ramiri and health come back for each.</summary>
    void Drink(Foci.Def f, int hits, float potency)
    {
        if (f.Twist?.Id != "drink" || hits <= 0 || _energy == null) return;
        LastDrink = _energy.PoolCost(BaseCost(f.Polarity, potency)) * f.Twist.Refund * hits;
        _energy.Restore(LastDrink);
        if (_owner is PlayerController pc && !pc.Health.IsDead) pc.Health.Heal(f.Twist.Heal * hits);
    }
}

/// <summary>What an echoing cast leaves behind: a small light in the power's colour that swells, then the cast again.</summary>
public partial class CastEcho : Node3D
{
    public PolarityCaster Caster;
    public Foci.Def Def;
    public System.Action Again;
    float _t;
    MeshInstance3D _light;

    public override void _Ready()
    {
        _light = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.14f, Height = 0.28f, RadialSegments = 12, Rings = 6 }, MaterialOverride = PolarityFx.Glow(PolarityVisuals.Color(Def.Polarity), 2.4f, 0.9f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(_light);
    }

    public override void _PhysicsProcess(double delta)
    {
        _t += (float)delta;
        _light.Scale = Vector3.One * Mathf.Lerp(0.4f, 1.6f, Mathf.Clamp(_t / Def.Twist.Delay, 0f, 1f));
        if (_t < Def.Twist.Delay) return;
        SetPhysicsProcess(false);
        if (Caster != null && IsInstanceValid(Caster) && Caster.IsInsideTree())
        {
            PolarityFx.Burst(Caster.WorldNode, GlobalPosition, Def.Polarity, false, 0.6f);
            Caster.EchoNow(Again);
        }
        QueueFree();
    }
}
