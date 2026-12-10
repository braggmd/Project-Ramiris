using System.Collections.Generic;
using Godot;

namespace Remiris.Movement;

/// <summary>Traversal lane (12/10): what kind of marked spot this is.</summary>
public enum TraverseKind
{
    /// <summary>A lip the player hangs from, shimmies along and climbs up (Sly / Jak). A = one end of the lip, B = the other.</summary>
    Ledge,
    /// <summary>A rope or a rail the player walks along (A to B, either way).</summary>
    Rope,
    /// <summary>A free-hanging rope or chain the player catches and swings on. A = the pivot; Length = the rope.</summary>
    Swing,
}

/// <summary>Traversal lane (12/10): a MARKED traversal spot. Claude call (vault e569a8a): only marked ledges catch, not
/// every edge, as in Sly and Jak, so a level says where the player can hang. Points are in this node's own frame; a
/// ledge's Out is the side the player hangs on (away from the wall). Every live spot is in <see cref="All"/>.
/// Levels place these from data (kind "ledge", "rope", "rail", "swing") or in code.</summary>
public partial class TraverseSpot : Node3D
{
    public static readonly List<TraverseSpot> All = new();

    public string Id = "";
    public TraverseKind Kind;
    public Vector3 A, B;              // local
    public Vector3 Out = Vector3.Back;   // local: ledges only
    public float Length = 4f;         // swings only
    public bool Rail;                 // a rope that is a rail (the look only)

    public Vector3 WorldA => ToGlobal(A);
    public Vector3 WorldB => ToGlobal(B);
    public Vector3 WorldOut { get { var o = GlobalBasis * Out; o.Y = 0f; return o.LengthSquared() > 1e-4f ? o.Normalized() : Vector3.Back; } }

    public static TraverseSpot Ledge(string id, Vector3 a, Vector3 b, Vector3 outward) => new() { Name = "Ledge_" + id, Id = id, Kind = TraverseKind.Ledge, A = a, B = b, Out = outward };
    public static TraverseSpot RopeLine(string id, Vector3 a, Vector3 b, bool rail = false) => new() { Name = (rail ? "Rail_" : "Rope_") + id, Id = id, Kind = TraverseKind.Rope, A = a, B = b, Rail = rail };
    public static TraverseSpot SwingRope(string id, Vector3 pivot, float length) => new() { Name = "Swing_" + id, Id = id, Kind = TraverseKind.Swing, A = pivot, B = pivot + Vector3.Down * length, Length = length };

    public override void _EnterTree() { if (!All.Contains(this)) All.Add(this); }
    public override void _ExitTree() { All.Remove(this); }

    public override void _Ready()
    {
        if (GetNodeOrNull("Look") == null) BuildLook();
    }

    /// <summary>The closest point on the A-B line to <paramref name="p"/> (world), with its 0-1 position along the line.</summary>
    public Vector3 Closest(Vector3 p, out float t)
    {
        var a = WorldA; var ab = WorldB - a;
        float len2 = ab.LengthSquared();
        t = len2 < 1e-6f ? 0f : Mathf.Clamp((p - a).Dot(ab) / len2, 0f, 1f);
        return a + ab * t;
    }

    public Vector3 At(float t) => WorldA.Lerp(WorldB, Mathf.Clamp(t, 0f, 1f));
    public float WorldLength => WorldA.DistanceTo(WorldB);

    // ------------------------------------------------------------------ look (blockout proxies; art replaces them)
    static StandardMaterial3D _lip, _rope, _rail;

    void BuildLook()
    {
        _lip ??= new StandardMaterial3D { AlbedoColor = new Color("#D9C08A"), Roughness = 0.8f };    // a worn pale lip: reads as "hold here"
        _rope ??= new StandardMaterial3D { AlbedoColor = new Color("#8A6A43"), Roughness = 0.95f };
        _rail ??= new StandardMaterial3D { AlbedoColor = new Color("#5B5F66"), Metallic = 0.6f, Roughness = 0.45f };
        var look = new Node3D { Name = "Look" };
        AddChild(look);
        switch (Kind)
        {
            case TraverseKind.Ledge:
            {   // a thin lip strip along the edge, sticking out a hand's width
                var mid = (A + B) * 0.5f; float len = A.DistanceTo(B);
                var box = new MeshInstance3D { Name = "Lip", Mesh = new BoxMesh { Size = new Vector3(len, 0.08f, 0.16f) }, MaterialOverride = _lip };
                look.AddChild(box);
                var along = (B - A).Normalized(); var o = Out with { Y = 0f }; o = o.LengthSquared() > 1e-4f ? o.Normalized() : Vector3.Back;
                box.Basis = new Basis(along, Vector3.Up, along.Cross(Vector3.Up).Dot(o) >= 0f ? along.Cross(Vector3.Up) : -along.Cross(Vector3.Up)).Orthonormalized();
                box.Position = mid + o * 0.06f + Vector3.Down * 0.04f;
                break;
            }
            case TraverseKind.Rope:
                look.AddChild(Strand("Line", A, B, Rail ? 0.05f : 0.035f, Rail ? _rail : _rope));
                break;
            case TraverseKind.Swing:
            {
                look.AddChild(Strand("Line", A, A + Vector3.Down * Length, 0.04f, _rope));
                var knot = new MeshInstance3D { Name = "Knot", Mesh = new SphereMesh { Radius = 0.11f, Height = 0.22f }, MaterialOverride = _rope };
                look.AddChild(knot); knot.Position = A + Vector3.Down * Length;
                var hook = new MeshInstance3D { Name = "Hook", Mesh = new BoxMesh { Size = new Vector3(0.3f, 0.1f, 0.3f) }, MaterialOverride = _rail };
                look.AddChild(hook); hook.Position = A;
                break;
            }
        }
    }

    /// <summary>A thin cylinder from a to b (local). The swing's own strand is re-aimed while someone swings on it.</summary>
    public static MeshInstance3D Strand(string name, Vector3 a, Vector3 b, float radius, Material mat)
    {
        float len = a.DistanceTo(b);
        var mi = new MeshInstance3D { Name = name, Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = Mathf.Max(0.01f, len), RadialSegments = 6, Rings = 1 }, MaterialOverride = mat };
        Aim(mi, a, b);
        return mi;
    }

    public static void Aim(MeshInstance3D mi, Vector3 a, Vector3 b)
    {
        var dir = b - a; float len = dir.Length();
        if (len < 1e-4f) return;
        var y = dir / len;
        var x = Mathf.Abs(y.Dot(Vector3.Forward)) > 0.95f ? y.Cross(Vector3.Right).Normalized() : y.Cross(Vector3.Forward).Normalized();
        var z = x.Cross(y).Normalized();
        mi.Basis = new Basis(x, y, z).Scaled(new Vector3(1f, len / Mathf.Max(0.01f, ((CylinderMesh)mi.Mesh).Height), 1f));
        mi.Position = (a + b) * 0.5f;
    }

    /// <summary>A swing rope's line follows whoever hangs on it (world hands point), or hangs straight when let go.</summary>
    public void ShowSwing(Vector3? handsWorld)
    {
        if (Kind != TraverseKind.Swing || GetNodeOrNull<MeshInstance3D>("Look/Line") is not { } line) return;
        var end = handsWorld.HasValue ? ToLocal(handsWorld.Value) : A + Vector3.Down * Length;
        Aim(line, A, end);
        if (GetNodeOrNull<Node3D>("Look/Knot") is { } knot) knot.Position = end;
    }
}
