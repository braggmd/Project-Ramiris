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

    /// <summary>A body took a hit from a built cast: leap on, or show the drink running back to the hand.</summary>
    void TwistHit(Node3D body, float dmg, Foci.Def f)
    {
        if (f.Twist == null) return;
        if (_inTwist) { LastTwistHits++; return; }
        if (f.Twist.Id == "leap") Leap(body, dmg, f);
        else if (f.Twist.Id == "drink") FocusStreak(body.GlobalPosition + Vector3.Up * 0.9f, _owner is Node3D o ? o.GlobalPosition + Vector3.Up * 1.1f : _twistHand, f.Polarity, 0.035f);
    }

    void Leap(Node3D from, float dmg, Foci.Def f)
    {
        var met = new HashSet<Node3D> { from };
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
                FocusHurt(next, dmg, f);
                at = to;
            }
        }
        finally { _inTwist = false; }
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
