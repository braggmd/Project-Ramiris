using System.Collections.Generic;
using Godot;

namespace Remiris.World;

/// <summary>Combat overhaul (Oriid playtest 12/10: "replace the pill-shaped dummies with proper detailed target dummies")
/// [DRAFT - Claude, grounded stylized look]: a straw-and-burlap practice man on a timber post, built from primitives so it
/// needs no art file. Cross-foot stand, post, straw hips and stuffed burlap torso with a padded leather plate and rope
/// bindings, a crossbar of arms ending in straw fists, staked legs with wrapped shins, a sack head tied at the neck with a
/// painted mark. Its parts line up with the hit zones (head 1.55-1.84 m, torso 0.95-1.45 m, arms at the sides, legs below
/// 0.9 m) so a blow lands where it looks like it lands. A hit flashes the whole figure; a downed dummy darkens.</summary>
public static class DummyLook
{
    static readonly Color Wood = new(0.40f, 0.28f, 0.17f), WoodDark = new(0.28f, 0.19f, 0.12f), Burlap = new(0.62f, 0.52f, 0.36f);
    static readonly Color Straw = new(0.80f, 0.68f, 0.40f), Rope = new(0.52f, 0.42f, 0.28f), Leather = new(0.32f, 0.21f, 0.14f), Paint = new(0.55f, 0.12f, 0.08f);

    static StandardMaterial3D Mat(Color c, float rough = 0.85f) => new() { AlbedoColor = c, Roughness = rough };

    /// <summary>Builds the figure under a "Model" child and hides the old body and head meshes. Returns the model's meshes
    /// (for the hit flash). <paramref name="sash"/> ties a coloured sash on (allies, the teacher).</summary>
    public static List<MeshInstance3D> Dress(Node3D dummy, Color? sash = null)
    {
        var list = new List<MeshInstance3D>();
        if (dummy == null || dummy.GetNodeOrNull("Model") != null) return list;
        foreach (var n in new[] { "Body", "Head" }) if (dummy.GetNodeOrNull<MeshInstance3D>(n) is { } old) old.Visible = false;
        var root = new Node3D { Name = "Model" };
        dummy.AddChild(root);
        var wood = Mat(Wood); var woodD = Mat(WoodDark); var burlap = Mat(Burlap, 0.95f); var straw = Mat(Straw, 0.95f);
        var rope = Mat(Rope); var leather = Mat(Leather, 0.6f); var paint = Mat(Paint, 0.9f);
        MeshInstance3D Add(Mesh m, StandardMaterial3D mat, Vector3 at, Vector3 rot = default, string name = null)
        {
            var mi = new MeshInstance3D { Mesh = m, MaterialOverride = mat, Position = at, Rotation = rot };
            if (name != null) mi.Name = name;
            root.AddChild(mi); list.Add(mi);
            return mi;
        }
        Mesh Cyl(float r, float h, float r2 = -1f, int seg = 10) => new CylinderMesh { TopRadius = r, BottomRadius = r2 < 0f ? r : r2, Height = h, RadialSegments = seg, Rings = 1 };
        Mesh Box(float x, float y, float z) => new BoxMesh { Size = new Vector3(x, y, z) };
        Mesh Ring(float r, float t) => new TorusMesh { InnerRadius = r, OuterRadius = r + t, Rings = 12, RingSegments = 6 };
        // stand: two crossed feet, a short block, the post
        Add(Box(0.95f, 0.08f, 0.14f), woodD, new Vector3(0f, 0.04f, 0f));
        Add(Box(0.14f, 0.08f, 0.95f), woodD, new Vector3(0f, 0.04f, 0f));
        Add(Box(0.2f, 0.12f, 0.2f), wood, new Vector3(0f, 0.14f, 0f));
        Add(Cyl(0.055f, 1.45f, 0.065f), wood, new Vector3(0f, 0.86f, 0f), name: "Post");
        // legs: two stakes splayed from the hips, straw-wrapped shins
        foreach (float sx in new[] { -1f, 1f })
        {
            Add(Cyl(0.045f, 0.82f), wood, new Vector3(0.12f * sx, 0.5f, 0f), new Vector3(0f, 0f, 0.1f * sx), sx < 0 ? "LegL" : "LegR");
            Add(Cyl(0.075f, 0.34f, 0.085f), straw, new Vector3(0.155f * sx, 0.34f, 0f), new Vector3(0f, 0f, 0.1f * sx));
            Add(Ring(0.075f, 0.018f), rope, new Vector3(0.14f * sx, 0.5f, 0f), new Vector3(0f, 0f, 0.1f * sx));
            Add(Ring(0.085f, 0.018f), rope, new Vector3(0.165f * sx, 0.2f, 0f), new Vector3(0f, 0f, 0.1f * sx));
        }
        // hips: a straw bundle bound twice
        Add(Cyl(0.22f, 0.24f, 0.2f), straw, new Vector3(0f, 0.98f, 0f), name: "Hips");
        Add(Ring(0.215f, 0.022f), rope, new Vector3(0f, 0.92f, 0f));
        Add(Ring(0.225f, 0.022f), rope, new Vector3(0f, 1.04f, 0f));
        // torso: stuffed burlap, a padded leather plate on the front, rope crossed over it
        Add(Cyl(0.25f, 0.5f, 0.21f, 12), burlap, new Vector3(0f, 1.27f, 0f), name: "Torso");
        Add(Box(0.36f, 0.4f, 0.06f), leather, new Vector3(0f, 1.27f, -0.22f), name: "Plate");
        Add(Box(0.04f, 0.62f, 0.03f), rope, new Vector3(0f, 1.27f, -0.255f), new Vector3(0f, 0f, 0.62f));
        Add(Box(0.04f, 0.62f, 0.03f), rope, new Vector3(0f, 1.27f, -0.255f), new Vector3(0f, 0f, -0.62f));
        Add(Ring(0.24f, 0.022f), rope, new Vector3(0f, 1.5f, 0f));
        // arms: a crossbar through the shoulders, straw forearms, cloth-bound fists
        Add(Cyl(0.04f, 1.0f), wood, new Vector3(0f, 1.42f, 0f), new Vector3(0f, 0f, Mathf.Pi / 2f), "Crossbar");
        foreach (float sx in new[] { -1f, 1f })
        {
            Add(Cyl(0.075f, 0.3f, 0.065f), straw, new Vector3(0.36f * sx, 1.42f, 0f), new Vector3(0f, 0f, Mathf.Pi / 2f), sx < 0 ? "ArmL" : "ArmR");
            Add(new SphereMesh { Radius = 0.075f, Height = 0.15f, RadialSegments = 8, Rings = 5 }, burlap, new Vector3(0.53f * sx, 1.42f, 0f), name: sx < 0 ? "FistL" : "FistR");
            Add(Ring(0.07f, 0.016f), rope, new Vector3(0.46f * sx, 1.42f, 0f), new Vector3(0f, 0f, Mathf.Pi / 2f));
        }
        // head: a sack, tied at the neck, with a painted mark where the face would be
        Add(Cyl(0.06f, 0.14f), wood, new Vector3(0f, 1.54f, 0f));
        Add(new SphereMesh { Radius = 0.16f, Height = 0.34f, RadialSegments = 12, Rings = 7 }, burlap, new Vector3(0f, 1.69f, 0f), name: "HeadSack");
        Add(Ring(0.07f, 0.025f), rope, new Vector3(0f, 1.56f, 0f));
        Add(new CylinderMesh { TopRadius = 0.055f, BottomRadius = 0.055f, Height = 0.01f, RadialSegments = 12 }, paint, new Vector3(0f, 1.7f, -0.155f), new Vector3(Mathf.Pi / 2f, 0f, 0f), "Mark");
        Add(Box(0.11f, 0.06f, 0.06f), burlap, new Vector3(0f, 1.83f, 0f), new Vector3(0f, 0f, 0.3f));   // the sack's tied top
        if (sash is Color sc) Add(Box(0.08f, 0.66f, 0.3f), Mat(sc, 0.8f), new Vector3(0f, 1.3f, -0.08f), new Vector3(0f, 0f, 0.6f), "Sash");
        return list;
    }

    /// <summary>The flash overlay (white, emissive) or the downed tint, or none.</summary>
    public static void Tint(List<MeshInstance3D> parts, StandardMaterial3D overlay)
    {
        foreach (var m in parts) if (GodotObject.IsInstanceValid(m) && m.MaterialOverlay != overlay) m.MaterialOverlay = overlay;
    }
}
