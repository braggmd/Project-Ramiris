using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>Festival squeeze slots: three kid-width gaps beside the main path. Geometry only.</summary>
public partial class CoreLoopTest
{
    async Task SqueezeTests()
    {
    }

    static bool SlotColumnClear(StaticBody3D body, float floorY)
    {
        var probe = body.GlobalTransform * new Vector3(0f, 1f, 0f);
        if (probe.Y > floorY + 2f) return false;
        foreach (var col in body.GetChildren().OfType<CollisionShape3D>())
        {
            if (col.Shape is not BoxShape3D box) return false;
            var local = col.GlobalTransform.AffineInverse() * probe;
            var half = box.Size * 0.5f;
            if (Mathf.Abs(local.X) <= half.X && Mathf.Abs(local.Y) <= half.Y && Mathf.Abs(local.Z) <= half.Z) return false;
        }
        return body.GetChildren().OfType<CollisionShape3D>().Count() == 2;
    }

    static bool CapsuleFits(PhysicsDirectSpaceState3D space, Vector3 at, float floorY, float radius, Vector3 axis)
    {
        if (radius <= 0f) return false;
        float height = Mathf.Max(1.2f, radius * 2f + 0.1f);
        var shape = new CapsuleShape3D { Radius = radius, Height = height };
        var flat = new Vector3(axis.X, 0f, axis.Z);
        if (flat.LengthSquared() < 0.01f) flat = Vector3.Forward;
        flat = flat.Normalized();
        foreach (float t in new[] { -0.35f, 0f, 0.35f })
        {
            var p = new Vector3(at.X, floorY + height * 0.5f + 0.04f, at.Z) + flat * t;
            using var q = new PhysicsShapeQueryParameters3D { Shape = shape, Transform = new Transform3D(Basis.Identity, p) };
            foreach (var hit in space.IntersectShape(q, 6))
            {
                var n = hit["collider"].As<Node>();
                if (n != null && (n.IsInGroup("squeeze_slot") || n.Name.ToString().StartsWith("Slot"))) return false;
            }
        }
        return true;
    }


}
