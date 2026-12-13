using Godot;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Field;

/// <summary>Single-light Draw pull. Same force shape as the old well, limited to <see cref="DrawRules.CanPull"/>.</summary>
public partial class DrawTug : Node3D
{
    public float PullRadius = 5f;
    public float Life = 3f;
    public float Charge = 1f;
    public Node3D OwnerBody;
    public float Age { get; private set; }

    public override void _Ready() => PowerFlair.PullField(this, PullRadius, Life);   // 12/13 flair: the pull is seen

    public override void _PhysicsProcess(double delta)
    {
        Age += (float)delta;
        if (Age >= Life) { QueueFree(); return; }
        var c = GlobalPosition;
        float mu = Mathf.Min(0.97f, Mathf.Lerp(LiveTuning.GravMuMin, LiveTuning.GravMuMax, Charge));
        foreach (var rb in DrawQuery.Bodies(this, c, PullRadius))
        {
            if (!DrawRules.CanPull(rb, OwnerBody)) continue;
            var to = c - rb.GlobalPosition;
            float r = to.Length();
            if (r > PullRadius || r < 0.05f) continue;
            float mul = StatusHostOf(rb);
            rb.Sleeping = false;
            if (r < LiveTuning.GravCoreRadius)
            {
                rb.LinearVelocity *= 0.9f;
                continue;
            }
            float mag = rb.Mass * LiveTuning.GravG * mu * mul / Mathf.Max(r, 1f);
            rb.ApplyCentralForce(to.Normalized() * mag);
            PowerSync.Grip(Remiris.World.StatusHost.FindOn(rb));
        }
    }

    static float StatusHostOf(RigidBody3D rb) => Remiris.World.StatusHost.FindOn(rb)?.Profile.Gravitational ?? 1f;
}

/// <summary>Dual-light Draw. Pulls eligible bodies inside the pull radius, then blasts eligible bodies inside the blast radius.</summary>
public partial class DrawSingularity : Node3D
{
    public float PullRadius = 7f, BlastRadius = 9f, PullTime = 1f, Push = 10f, Damage = 10f;
    public Node3D OwnerBody;
    public PolarityCaster Caster;
    public float Age { get; private set; }
    public bool DidBlast { get; private set; }
    public int Pulled { get; private set; }
    public int Blasted { get; private set; }
    readonly System.Collections.Generic.HashSet<ulong> _pulled = new();

    public override void _Ready() => PowerFlair.PullField(this, PullRadius, PullTime, blast: true);   // 12/13 flair: pull, implode, blast

    public override void _PhysicsProcess(double delta)
    {
        Age += (float)delta;
        if (!DidBlast)
        {
            var c = GlobalPosition;
            foreach (var rb in DrawQuery.Bodies(this, c, PullRadius))
            {
                if (!DrawRules.CanPull(rb, OwnerBody)) continue;
                _pulled.Add(rb.GetInstanceId());
                var to = c - rb.GlobalPosition;
                float r = to.Length();
                if (r < 0.2f) { rb.LinearVelocity *= 0.85f; continue; }
                rb.Sleeping = false;
                rb.ApplyCentralForce(to.Normalized() * rb.Mass * LiveTuning.GravG * 0.9f / Mathf.Max(r, 1f));
                PowerSync.Grip(Remiris.World.StatusHost.FindOn(rb));
            }
            Pulled = _pulled.Count;
            if (Age >= PullTime) BlastNow();
            return;
        }
        if (Age >= PullTime + 0.4f) QueueFree();
    }

    void BlastNow()
    {
        DidBlast = true;
        var c = GlobalPosition;
        foreach (var rb in DrawQuery.Bodies(this, c, BlastRadius))
        {
            if (!DrawRules.CanPull(rb, OwnerBody)) continue;
            var to = rb.GlobalPosition - c;
            float dist = to.Length();
            float fall = 1f - 0.5f * Mathf.Clamp(dist / Mathf.Max(0.1f, BlastRadius), 0f, 1f);
            var dir = (to.LengthSquared() < 0.01f ? Vector3.Up : to.Normalized()) + Vector3.Up * 0.2f;
            rb.Sleeping = false;
            rb.ApplyCentralImpulse(dir.Normalized() * Push * fall * rb.Mass);
            Blasted++;
            if (!DrawRules.IsActor(rb)) continue;
            var host = Remiris.World.StatusHost.FindOn(rb);
            if (host != null && host.IsAlly) continue;
            var hp = Characters.HealthComponent.FindOn(rb);
            if (hp != null && !hp.IsDead && Damage > 0f) hp.Damage(Damage * fall, OwnerBody);
        }
        Caster?.NoteDrawField(Pulled, Blasted, BlastRadius);
    }
}

static class DrawQuery
{
    public static System.Collections.Generic.IEnumerable<RigidBody3D> Bodies(Node3D node, Vector3 at, float radius)
    {
        var space = node.GetWorld3D()?.DirectSpaceState;
        if (space == null) yield break;
        using var q = new PhysicsShapeQueryParameters3D
        {
            Shape = new SphereShape3D { Radius = radius },
            Transform = new Transform3D(Basis.Identity, at),
            CollideWithBodies = true,
        };
        var seen = new System.Collections.Generic.HashSet<ulong>();
        foreach (var hit in space.IntersectShape(q, 64))
        {
            if (hit["collider"].AsGodotObject() is RigidBody3D rb && seen.Add(rb.GetInstanceId()))
                yield return rb;
        }
    }
}
