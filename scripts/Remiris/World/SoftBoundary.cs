using Godot;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.World;

/// <summary>
/// Soft map edge. Pushes the player back across a band. It does not damage, kill, or teleport,
/// and it is not a hard wall. AI ignores it. The volume is only as tall as its own shape, so a
/// jump away from the edge is unchanged.
/// Local +Z points into the forbidden side. The playable face is the -Z face.
/// </summary>
public partial class SoftBoundary : Area3D
{
    public Vector3 Size = new(8f, Constants.BoundaryCoverHeight, Constants.BoundaryPushBand);

    public override void _Ready()
    {
        Monitoring = true;
        Monitorable = false;
        CollisionLayer = 0;
        CollisionMask = uint.MaxValue;
        var shape = new CollisionShape3D { Shape = new BoxShape3D { Size = Size } };
        AddChild(shape);
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        float band = Mathf.Max(0.25f, LiveTuning.Get("boundary.push_band", Constants.BoundaryPushBand));
        float accel = LiveTuning.Get("boundary.push_max", Constants.BoundaryPushMax);
        foreach (var node in GetTree().GetNodesInGroup("player"))
        {
            if (node is not CharacterBody3D body) continue;
            var local = ToLocal(body.GlobalPosition);
            float depth = local.Z + Size.Z * 0.5f;
            if (depth <= 0f || Mathf.Abs(local.X) > Size.X * 0.5f + 0.4f) continue;
            if (local.Y > Size.Y * 0.5f + 1f || local.Y < -Size.Y * 0.5f - 1f) continue;
            float t = Mathf.Clamp(depth / band, 0f, 1f);
            var inward = GlobalBasis.Z;
            inward.Y = 0f;
            if (inward.LengthSquared() < 0.01f) continue;
            inward = inward.Normalized();
            var vel = body.Velocity;
            float into = vel.Dot(inward);
            if (into > 0f) vel -= inward * into * t;
            vel -= inward * accel * t * d;
            body.Velocity = vel;
        }
    }
}
