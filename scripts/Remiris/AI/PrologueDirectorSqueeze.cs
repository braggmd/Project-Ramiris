using System.Collections.Generic;
using Godot;

namespace Remiris.AI;

/// <summary>
/// Geometry-only kid slots on the Festival flee. Three openings, spawned with the run and freed when it stops.
/// A real squeeze movement state is not this pass. Width, depth, and height live here, not in StealthTuning.
/// The three places are the slots already chosen for the three path groups. Nothing else is added.
/// </summary>
public partial class PrologueDirector
{
    /// <summary>Clear width between the inner faces. Inside 0.62–0.68 m. The 0.60 m kid fits; the 0.70 m handler does not.</summary>
    public const float SqueezeGap = 0.66f;
    /// <summary>Short gap, not a corridor.</summary>
    public const float SqueezeDepth = 1.2f;
    /// <summary>Side walls. No lintel. The opening above the floor is this tall and then open.</summary>
    public const float SqueezeWallHeight = 2.2f;
    const float SqueezeWallThick = 0.28f;

    public readonly List<StaticBody3D> SqueezeSlots = new();
    /// <summary>One line per slot that had to move off its authored point. Empty when every slot landed on that point.</summary>
    public readonly List<string> SqueezeOffsets = new();

    /// <summary>Authored XZ, and the group centre used only to aim the opening out of that loop.</summary>
    static readonly (string name, Vector3 at, Vector3 group)[] SqueezePlaces =
    {
        ("SlotStalls", new Vector3(-10.3f, 0f, 29.0f), new Vector3(-16.5f, 0f, 23.5f)),
        ("SlotFountain", new Vector3(-31.8f, 0f, 12.5f), new Vector3(-29.5f, 0f, 8.5f)),
        ("SlotMarket", new Vector3(-26.3f, 0f, -11.5f), new Vector3(-30.5f, 0f, -9.0f)),
    };

    void LaySqueezeSlots()
    {
        ClearSqueezeSlots();
        if (Child == null || !IsInstanceValid(Child)) return;
        var space = GetWorld3D().DirectSpaceState;
        foreach (var (name, at, group) in SqueezePlaces)
        {
            var axis = Flat(at - group);
            if (axis.LengthSquared() < 0.01f) axis = Vector3.Forward;
            axis = axis.Normalized();
            if (!TryPlaceSqueeze(space, name, at, axis, out var floor, out var note))
            {
                SqueezeOffsets.Add($"{name} skipped ({note})");
                continue;
            }
            if (note != "") SqueezeOffsets.Add($"{name} {note}");
            var side = new Vector3(-axis.Z, 0f, axis.X);
            var body = new StaticBody3D { Name = name };
            body.AddToGroup("squeeze_slot");
            body.SetMeta("squeeze_authored", at);
            AddSqueezeWall(body, -(SqueezeGap * 0.5f + SqueezeWallThick * 0.5f));
            AddSqueezeWall(body, SqueezeGap * 0.5f + SqueezeWallThick * 0.5f);
            AddChild(body);
            body.GlobalTransform = new Transform3D(new Basis(side, Vector3.Up, axis), floor);
            SqueezeSlots.Add(body);
        }
    }

    static void AddSqueezeWall(StaticBody3D body, float along)
    {
        var size = new Vector3(SqueezeWallThick, SqueezeWallHeight, SqueezeDepth);
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = new Vector3(along, SqueezeWallHeight * 0.5f, 0f) });
        body.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            Position = new Vector3(along, SqueezeWallHeight * 0.5f, 0f),
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#E4DCC8"), Roughness = 0.9f },
        });
    }

    bool TryPlaceSqueeze(PhysicsDirectSpaceState3D space, string name, Vector3 authored, Vector3 axis, out Vector3 floor, out string note)
    {
        floor = authored;
        note = "";
        var shifts = new[] { Vector3.Zero, new Vector3(0.4f, 0, 0), new Vector3(-0.4f, 0, 0), new Vector3(0, 0, 0.4f), new Vector3(0, 0, -0.4f),
            new Vector3(0.35f, 0, 0.35f), new Vector3(-0.35f, 0, 0.35f), new Vector3(0.35f, 0, -0.35f), new Vector3(-0.35f, 0, -0.35f) };
        foreach (var shift in shifts)
        {
            var want = authored + shift;
            if (!FloorUnder(space, want, out floor)) continue;
            floor.X = want.X; floor.Z = want.Z;
            if (!SqueezeClear(space, floor, axis)) continue;
            if (shift != Vector3.Zero) note = $"offset ({shift.X:0.00}, {shift.Z:0.00}) m, floor y {floor.Y:0.00}";
            return true;
        }
        note = "no clear floor within 0.4 m";
        return false;
    }

    bool FloorUnder(PhysicsDirectSpaceState3D space, Vector3 at, out Vector3 floor)
    {
        floor = at;
        var down = ThrownRock.Ray(space, new Vector3(at.X, at.Y + 3f, at.Z), new Vector3(at.X, at.Y - 6f, at.Z), Child.GetRid());
        if (down.Count == 0) return false;
        floor = (Vector3)down["position"];
        return ((Vector3)down["normal"]).Y >= 0.7f;
    }

    bool SqueezeClear(PhysicsDirectSpaceState3D space, Vector3 floor, Vector3 axis)
    {
        foreach (var h in HideSpot.All)
            if (IsInstanceValid(h) && Flat(h.GlobalPosition - floor).Length() < h.Radius + 0.4f) return false;
        if (DistToPath(floor) < 2.2f) return false;
        foreach (var c in RouteClimbables)
            if (IsInstanceValid(c) && Flat(c.GlobalPosition - floor).Length() < 2.2f) return false;
        var side = new Vector3(-axis.Z, 0f, axis.X);
        var size = new Vector3(SqueezeWallThick, SqueezeWallHeight - 0.3f, SqueezeDepth);
        foreach (float along in new[] { -1f, 1f })
        {
            var p = floor + side * along * (SqueezeGap * 0.5f + SqueezeWallThick * 0.5f) + Vector3.Up * (0.15f + size.Y * 0.5f);
            using var q = new PhysicsShapeQueryParameters3D { Shape = new BoxShape3D { Size = size }, Transform = new Transform3D(new Basis(side, Vector3.Up, axis), p) };
            q.Exclude = new Godot.Collections.Array<Rid> { Child.GetRid() };
            if (space.IntersectShape(q, 1).Count > 0) return false;
        }
        return true;
    }

    float DistToPath(Vector3 p)
    {
        if (!Paths.TryGetValue(Path.ToString(), out var pts) || pts.Count < 2) return 99f;
        float best = 99f;
        for (int i = 1; i < pts.Count; i++)
        {
            var a = pts[i - 1]; var b = pts[i];
            var ab = Flat(b - a);
            float l2 = ab.LengthSquared();
            float t = l2 < 1e-4f ? 0f : Mathf.Clamp(Flat(p - a).Dot(ab) / l2, 0f, 1f);
            var q = a + (b - a) * t;
            best = Mathf.Min(best, Flat(p - q).Length());
        }
        return best;
    }

    void ClearSqueezeSlots()
    {
        foreach (var s in SqueezeSlots) if (IsInstanceValid(s)) s.QueueFree();
        SqueezeSlots.Clear();
        SqueezeOffsets.Clear();
    }
}
