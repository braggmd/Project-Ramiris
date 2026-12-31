using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31: the open labyrinths' ground given shape. The Shallows and Ironroot were one flat plain, so every
/// puzzle on them could be walked round. Walls of the place itself (reef, close-grown trees) now stand between one site and the next,
/// each with its opening at the site, and the site's answer opens it. A Fence is a line of tall hidden boxes; Art/GroundLook draws
/// what stands there. Positions are metres in the level's frame, x across and z the way on. Numbers PROTOTYPE.</summary>
public abstract partial class SiteKit
{
    public const float FenceHigh = 14f, FenceThick = 3f;   // PROTOTYPE: higher than any jump, launch or climb reaches
    public sealed class Fence { public string Name = ""; public Vector2[] Line; public float Thick, High; public bool Drawn = true; }
    public readonly List<Fence> Fences = new();
    /// <summary>What shuts a way until its site is answered, by name.</summary>
    public readonly Dictionary<string, StaticBody3D> Stops = new();
    protected Node3D OpenPlace;
    protected RoadLight PlaceLight;

    protected Node3D GroundRoot() { if (OpenPlace == null) { OpenPlace = new Node3D { Name = "GroundPlace" }; OpenPlace.AddToGroup("no_batch"); AddChild(OpenPlace); OpenPlace.GlobalTransform = Level.GlobalTransform; } return OpenPlace; }
    protected static Vector2[] Pts(params float[] xz) => Enumerable.Range(0, xz.Length / 2).Select(i => new Vector2(xz[i * 2], xz[i * 2 + 1])).ToArray();

    /// <summary>A wall along a line. It reaches past its inner bends, never past its two ends, so an opening keeps its width.</summary>
    protected Fence Wall(string name, Vector2[] line, float thick = FenceThick, float high = FenceHigh, bool drawn = true)
    {
        var body = new StaticBody3D { Name = "Fence_" + name };
        for (int i = 0; i + 1 < line.Length; i++)
        {
            Vector2 a = line[i], b = line[i + 1], way = (b - a).Normalized();
            if (i > 0) a -= way * thick * 0.4f; if (i + 2 < line.Length) b += way * thick * 0.4f;
            var mid = (a + b) * 0.5f;
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(thick, high + 1f, a.DistanceTo(b)) }, Position = new Vector3(mid.X, high * 0.5f - 0.5f, mid.Y), Rotation = new Vector3(0f, Mathf.Atan2(way.X, way.Y), 0f) });
        }
        GroundRoot().AddChild(body);
        var f = new Fence { Name = name, Line = line, Thick = thick, High = high, Drawn = drawn }; Fences.Add(f); return f;
    }

    /// <summary>A hidden box by its middle: a lintel, a sill, or the thing that shuts a way (kept by name).</summary>
    protected StaticBody3D Stop(string name, Vector3 mid, Vector3 size, float yaw = 0f)
    {
        var body = new StaticBody3D { Name = "Stop_" + name, Position = mid, Rotation = new Vector3(0f, yaw, 0f) };
        body.AddChild(new CollisionShape3D { Name = "Shape", Shape = new BoxShape3D { Size = size } }); GroundRoot().AddChild(body); Stops[name] = body; return body;
    }
    /// <summary>Over an opening: from its head to the top of the wall.</summary>
    protected void Lintel(string name, float x, float z, float wide, float head, float thick = FenceThick) => Stop(name, new Vector3(x, (head + FenceHigh) * 0.5f, z), new Vector3(wide + 0.4f, FenceHigh - head, thick));
    protected void Shut(string name, bool shut)
    {
        if (!Stops.TryGetValue(name, out var b) || b.GetChild(0) is not CollisionShape3D c || c.Disabled == !shut) return;
        c.SetDeferred(CollisionShape3D.PropertyName.Disabled, !shut);
    }
    public bool IsShut(string name) => Stops.TryGetValue(name, out var b) && b.GetChild(0) is CollisionShape3D { Disabled: false };

    /// <summary>A path that climbs: one smooth ribbon a body walks without a kerb anywhere. Feet = how deep it is under the tread.</summary>
    protected List<Vector3> Ribbon(string name, IReadOnlyList<Vector3> way, float half, float deep)
    {
        var p = new List<Vector3>();
        for (int i = 0; i + 1 < way.Count; i++)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt(way[i].DistanceTo(way[i + 1]) / 1.6f));
            for (int k = 0; k < n; k++) p.Add(way[i].CubicInterpolate(way[i + 1], way[Mathf.Max(0, i - 1)], way[Mathf.Min(way.Count - 1, i + 2)], k / (float)n));
        }
        p.Add(way[^1]);
        var faces = new List<Vector3>(); Vector3[] was = null;
        for (int i = 0; i < p.Count; i++)
        {
            var s = GroundLook.Side(p, i) * half; var now = new[] { p[i] - s, p[i] + s, p[i] + s + Vector3.Down * deep, p[i] - s + Vector3.Down * deep };
            if (was != null) for (int k = 0; k < 4; k++) { int q = (k + 1) % 4; faces.AddRange(new[] { was[k], was[q], now[q], was[k], now[q], now[k] }); }
            was = now;
        }
        var shape = new ConcavePolygonShape3D { BackfaceCollision = true }; shape.SetFaces(faces.ToArray());
        var body = new StaticBody3D { Name = "Way_" + name }; body.AddChild(new CollisionShape3D { Shape = shape }); GroundRoot().AddChild(body); return p;
    }

    public int GroundTriangles { get; protected set; }
    protected MeshInstance3D Lay(Mason m, string name, Node3D under = null, float range = 260f)
    {
        GroundTriangles += m.Triangles; var o = m.Build(under ?? GroundRoot(), range); if (o != null) { o.Name = name; o.VisibilityRangeEndMargin = 20f; } return o;
    }
    /// <summary>The drawn walls, in lengths of about forty metres so that what is out of view costs nothing.</summary>
    protected void DrawFences(System.Action<Mason, Vector2[], float, float, float> draw, int seed)
    {
        int no = 0;
        foreach (var f in Fences.Where(f => f.Drawn))
        {
            float len = GroundLook.Length(f.Line); int n = Mathf.Max(1, Mathf.RoundToInt(len / 40f));
            for (int i = 0; i < n; i++) { var m = new Mason(seed + no++); draw(m, f.Line, len * i / n, len * (i + 1) / n, f.Thick); Lay(m, $"{f.Name}_{i}"); }
        }
    }
    /// <summary>One earth over the whole plain, in place of the flat colour and the older floor tiles.</summary>
    protected void Floor(Color c)
    {
        if (Level.Geometry?.GetNodeOrNull<CsgBox3D>("Ground") is not { } g) return;
        foreach (var o in g.GetChildren().OfType<Node3D>().Where(o => o is not CsgShape3D).ToList()) { g.RemoveChild(o); o.QueueFree(); }
        PlazaDress.Hide(g); var m = new MeshInstance3D { Name = "Floor", Mesh = new BoxMesh { Size = g.Size }, MaterialOverride = Mason.Wall(c, Pat.Earth), Position = Level.ToLocal(g.GlobalPosition), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; GroundRoot().AddChild(m);
    }

    /// <summary>The block-out's bright site rings go faint, and a reset stone is a small lit cairn.</summary>
    protected void Marks(Color edge)
    {
        var faint = new StandardMaterial3D { AlbedoColor = edge with { A = 0.28f }, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.9f };
        foreach (var site in Level.Geometry?.GetChildren().OfType<Node3D>().Where(n => n.Name.ToString().StartsWith("Site_")) ?? Enumerable.Empty<Node3D>()) if (site.GetNodeOrNull<MeshInstance3D>("Edge") is { } e) { e.MaterialOverride = faint; e.Scale = new Vector3(1f, 0.15f, 1f); }
        int no = 0; foreach (var (_, mark) in Level.Markers.Where(k => k.Key.StartsWith("reset_"))) { foreach (var c in mark.FindChildren("*", "CSGShape3D", true, false).OfType<CsgShape3D>()) NotDrawn(c); var m = new Mason(1900 + no++); WarrenLook.DeepCairn(m, Vector3.Zero, 1f); Lay(m, "Cairn", mark, 120f); }
    }
    protected bool Drawn => ProxyArt.On;
    /// <summary>The stones a player touches: the trial's and the step's. Call it once the level stands.</summary>
    protected void TouchStones(int seed)
    {
        foreach (var c in Level.FindChildren("*", "CSGShape3D", true, false).OfType<CsgShape3D>())
            if ((c.Name == "TrialStone" || c.Name == "StepStone") && c.IsVisibleInTree())
            { var m = new Mason(seed++); WarrenLook.OathStone(m); NotDrawn(c); Lay(m, "Look", null, 120f).Position = Level.ToLocal(c.GlobalPosition) with { Y = 0f }; }
    }
    /// <summary>A block-out piece that is still part of play, no longer drawn.</summary>
    protected static void NotDrawn(GeometryInstance3D g) { if (g != null) PlazaDress.Hide(g); }
}
