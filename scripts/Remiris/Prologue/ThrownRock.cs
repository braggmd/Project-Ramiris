using System.Collections.Generic;
using Godot;

namespace Remiris.AI;

/// <summary>v5.5: a rock in flight (the same debris the child carried). Integrated by hand (gravity StealthTuning.RockGravity)
/// with a ray per step; on impact it makes a StealthTuning.RockNoiseRadius world noise and lies there as a RockPickup.</summary>
public partial class ThrownRock : Node3D
{
    public Vector3 Velocity;
    public Rid Ignore;
    /// <summary>v5.7: damage on a direct hit (Constants.RockDamage); 0 = noise only.</summary>
    public float Damage;
    /// <summary>A thrown heavy object. A festival rock leaves this false and stays under BreakThrownHeavyDamage.</summary>
    public bool Heavy;
    public Node Thrower;
    public Remiris.Characters.HealthComponent HitHealth { get; private set; }
    public float Life { get; private set; }
    public bool Landed { get; private set; }
    public BreakableLamp HitLamp { get; private set; }
    public Vector3 ImpactAt { get; private set; }
    public System.Action<ThrownRock> OnImpact;
    MeshInstance3D _m;

    public override void _Ready()
    {
        _m = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.1f, Height = 0.15f, RadialSegments = 7, Rings = 4 },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.46f, 0.43f, 0.40f) }
        };
        AddChild(_m);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Landed) return;
        if (Remiris.Field.VoltField.Halt(this, GlobalPosition, Thrower))
        {
            Damage = 0f;
            Velocity = Vector3.Zero;
            Land(GlobalPosition, Vector3.Up);
            return;
        }
        float d = (float)delta;
        Life += d;
        var from = GlobalPosition;
        Velocity += Vector3.Down * StealthTuning.RockGravity * d;
        var to = from + Velocity * d;
        var hit = Ray(GetWorld3D().DirectSpaceState, from, to, Ignore);
        _m.RotateX(d * 9f);
        if (hit.Count > 0 || Life > StealthTuning.RockFlightMax)
        {
            var p = hit.Count > 0 ? (Vector3)hit["position"] : to;
            if (hit.Count > 0 && hit["collider"].AsGodotObject() is BreakableLamp lamp && !lamp.Broken)
            {   // v5.5: the rock shatters the gas lamp, then drops to the ground below it
                HitLamp = lamp;
                lamp.BreakFromHit(GetTree(), "rock");
            }
            else if (hit.Count > 0 && Remiris.World.BreakPiece.Offer(hit["collider"].AsGodotObject() as Node, Remiris.World.BreakRules.FromThrow(Damage, Heavy), p, Velocity))
            { }
            else if (hit.Count > 0 && Damage > 0f)
            {   // v5.7: rocks are a usable item for adults too - a small hit on whatever they strike
                var hc = Remiris.Characters.HealthComponent.FindOn(hit["collider"].AsGodotObject() as Node);
                if (hc != null) { hc.Damage(Damage, Thrower); HitHealth = hc; }
            }
            Land(p, hit.Count > 0 ? (Vector3)hit["normal"] : Vector3.Up);
            return;
        }
        GlobalPosition = to;
    }

    void Land(Vector3 p, Vector3 n)
    {
        Landed = true; ImpactAt = p;
        // rests on the floor below the impact point (a wall hit drops it at the wall foot)
        var space = GetWorld3D().DirectSpaceState;
        var rest = p + n * 0.12f;
        var down = Ray(space, rest + Vector3.Up * 0.2f, rest + Vector3.Down * 30f, Ignore);
        if (down.Count > 0) rest = (Vector3)down["position"];
        OnImpact?.Invoke(this);
        var parent = GetParent();
        var pick = RockPickup.Make(rest, (int)(Life * 1000));
        parent.AddChild(pick);
        QueueFree();
    }

    public static Godot.Collections.Dictionary Ray(PhysicsDirectSpaceState3D space, Vector3 from, Vector3 to, Rid ignore)
    {
        using var q = PhysicsRayQueryParameters3D.Create(from, to);
        if (ignore.IsValid) q.Exclude = new Godot.Collections.Array<Rid> { ignore };
        q.CollideWithAreas = false;
        return space.IntersectRay(q);
    }

    /// <summary>The preview arc: points every 0.04 s until it hits something (or RockFlightMax).</summary>
    public static List<Vector3> Arc(PhysicsDirectSpaceState3D space, Vector3 origin, Vector3 vel, Rid ignore, out Vector3 land, out bool hit)
    {
        var pts = new List<Vector3> { origin };
        var p = origin; var v = vel; hit = false; land = origin;
        for (float t = 0f; t < StealthTuning.RockFlightMax; t += 0.04f)
        {
            v += Vector3.Down * StealthTuning.RockGravity * 0.04f;
            var q = p + v * 0.04f;
            var h = Ray(space, p, q, ignore);
            if (h.Count > 0) { land = (Vector3)h["position"]; pts.Add(land); hit = true; return pts; }
            p = q; pts.Add(p);
        }
        land = p;
        return pts;
    }
}
