using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.Levels;

/// <summary>12/16 playtest bots: the Lumen Ring plaza the campaign plays in is a disc with six exit roads that end in the
/// open. The fight bot chased a Skirler flock out the Warrenrow road, ran off its end and fell out of the world (three times
/// in one chapter); a player walking to a gate sign and a few steps on does the same. Unseen walls now stand along both
/// sides of each exit road, across its far end, and round the floor's rim between the roads (the ring terraces' roofs are
/// climbable, and their outer edge dropped to the same fall). Built from the scene's own pieces (Level/Floor and
/// Level/Exit_*), so a re-generated plaza keeps its walls. [DRAFT - Claude]</summary>
public static class PlazaEdge
{
    public const string RootName = "PlazaEdge";
    /// <summary>Walls built by the last Build (tests).</summary>
    public static int LastWalls { get; private set; }

    public static Node3D Build(Node plaza)
    {
        if (plaza == null || plaza.GetNodeOrNull<Node3D>(RootName) is { } old && GodotObject.IsInstanceValid(old)) return plaza?.GetNodeOrNull<Node3D>(RootName);
        var level = plaza.GetNodeOrNull("Level");
        var floor = level?.GetNodeOrNull<CsgCylinder3D>("Floor");
        if (floor == null) return null;
        var root = new Node3D { Name = RootName };
        plaza.AddChild(root);
        LastWalls = 0;
        float h = Constants.PlazaEdgeHeight, t = 0.6f;
        var centre = floor.GlobalPosition with { Y = 0f };
        float rim = floor.Radius + t * 0.5f;
        var gaps = new List<(float ang, float half)>();
        foreach (var exit in level.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("Exit_")))
        {
            var x = exit.GlobalTransform;
            float halfW = exit.Size.X * 0.5f, halfL = exit.Size.Z * 0.5f;
            // which end of the road is the far one
            float sign = (x * new Vector3(0, 0, halfL) - centre).Length() > (x * new Vector3(0, 0, -halfL) - centre).Length() ? 1f : -1f;
            float far = ((x * new Vector3(0, 0, sign * halfL)) with { Y = 0f } - centre).Length();
            // side rails from just inside the floor's rim to the road's end, and a wall across the end
            float len = Mathf.Clamp(far - (floor.Radius - 1.5f), 2f, exit.Size.Z) + t;
            foreach (float side in new[] { -1f, 1f })
                Wall(root, $"{exit.Name}_Rail{(side < 0 ? "L" : "R")}", x * new Transform3D(Basis.Identity, new Vector3(side * (halfW + t * 0.5f), 0f, sign * (halfL - len * 0.5f + t))), new Vector3(t, h, len));
            Wall(root, $"{exit.Name}_End", x * new Transform3D(Basis.Identity, new Vector3(0f, 0f, sign * (halfL + t * 0.5f))), new Vector3(exit.Size.X + t * 2f, h, t));
            var mid = exit.GlobalPosition with { Y = 0f } - centre;
            gaps.Add((Mathf.Atan2(mid.Z, mid.X), Mathf.Asin(Mathf.Clamp((halfW + t) / rim, 0f, 1f))));
        }
        // the rim between the roads, in short straight pieces
        gaps = gaps.OrderBy(g => g.ang).ToList();
        if (gaps.Count == 0) gaps.Add((-Mathf.Pi, 0f));
        for (int i = 0; i < gaps.Count; i++)
        {
            float a0 = gaps[i].ang + gaps[i].half;
            float a1 = (i + 1 < gaps.Count ? gaps[i + 1].ang : gaps[0].ang + Mathf.Tau) - (i + 1 < gaps.Count ? gaps[i + 1].half : gaps[0].half);
            if (a1 <= a0) continue;
            int n = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / Mathf.DegToRad(5f)));
            float step = (a1 - a0) / n;
            for (int k = 0; k < n; k++)
            {
                float a = a0 + step * (k + 0.5f);
                var at = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * rim;
                float chord = 2f * rim * Mathf.Tan(step * 0.5f) + t;
                // the piece's long side lies along the rim: its local X points round the circle
                var basis = new Basis(Vector3.Up, -a + Mathf.Pi * 0.5f);
                Wall(root, $"Rim_{i}_{k}", new Transform3D(basis, at), new Vector3(chord, h, t));
            }
        }
        return root;
    }

    static void Wall(Node3D root, string name, Transform3D world, Vector3 size)
    {
        var body = new StaticBody3D { Name = name };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        root.AddChild(body);
        body.GlobalTransform = new Transform3D(world.Basis.Orthonormalized(), world.Origin);
        LastWalls++;
    }
}
