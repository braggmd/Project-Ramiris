using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/31: the moon prison's look, laid over the block-out (shapes: Art/PrisonLook). The block-out's boxes keep their names
/// and their part in play and stop being drawn; `--old-moon` shows them again. The halls are shut in and give no hint of a sky: pale stone,
/// black ribs, thin seams of light. The long ramp whitens on the way up. The window room is a black dome with one whole side of glass, and through it
/// the dead planet with its one green haven. Only that window lets the sun in.</summary>
public partial class MoonKit
{
    public static bool LookOn = !OS.GetCmdlineUserArgs().Contains("--old-moon");
    public const string PlaceRoot = "MoonPlace";
    public const float DomeHalf = 69.5f, DomeHigh = 66f, Sill = 4f;   // PROTOTYPE m (the window's own numbers come from the level file)
    public Node3D Place { get; private set; }
    public int PlaceTriangles { get; private set; }
    public RoadLight Dark;
    ShaderMaterial _planet, _membrane; float _amb = 1f, _sunE, _there = 1f, _far; DirectionalLight3D _sun; bool _lateLook;
    readonly Dictionary<string, Mason> _open = new();

    MeshInstance3D Put(Mason m, string name, Node3D under = null, bool shadow = false)
    {
        var o = m.Build(under ?? Place, 900f); if (o == null) return null; o.Name = name; PlaceTriangles += m.Triangles;
        o.CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off; return o;
    }
    static void Undrawn(Node3D root)
    {
        foreach (var g in root.FindChildren("*", "CSGShape3D", true, false).OfType<CsgShape3D>().Append(root as CsgShape3D).Where(g => g != null))
        {
            PlazaDress.Hide(g); foreach (var c in g.GetChildren().OfType<Node3D>().Where(c => c is not CsgShape3D and not PhysicsBody3D).ToList()) { g.RemoveChild(c); c.QueueFree(); }   // the kit's wall and floor tiles
        }
    }
    Mason In(string room, int seed) => new(seed) { At = new Transform3D(Basis.Identity, Room(room).At) };
    OmniLight3D Glim(Vector3 at, float reach, float power, Color? c = null)
    {
        var l = new OmniLight3D { Name = "Glim", LightColor = c ?? PrisonLook.Light, OmniRange = reach, LightEnergy = power * 1.25f, LightSpecular = 0.3f, DistanceFadeEnabled = true, DistanceFadeBegin = 60f, DistanceFadeLength = 15f };
        Place.AddChild(l); l.Position = at; return l;
    }
    /// <summary>The level's own boxes under a node, in this place's stone.</summary>
    void Trace(Mason m, Node3D root, Color c, Pat p, Func<string, bool> which = null, float low = 0.8f, float high = 1.1f)
    {
        if (root == null) return; var was = m.At; m.At = Transform3D.Identity;
        foreach (var b in root.FindChildren("*", "CSGBox3D", true, false).OfType<CsgBox3D>().Where(b => b.Operation == CsgShape3D.OperationEnum.Union && (which == null || which(b.Name)))) PrisonLook.Retrace(m, b, Place, c, p, low, high);
        m.At = was;
    }
    Node3D Mark(string id) => Level.Markers.TryGetValue(id, out var n) ? n : null;

    void PlaceBuild()
    {
        if (!LookOn || !ProxyArt.On) return;
        foreach (var n in new[] { "moon_gate", "moon_hall1", "moon_hall2", "moon_hall3", "moon_door_landing", "moon_last_room" }) if (Room(n) == null) return;
        Place = new Node3D { Name = PlaceRoot }; Place.AddToGroup("no_batch"); AddChild(Place); Place.GlobalTransform = Level.GlobalTransform;
        Undrawn(Level.Geometry); foreach (var m in Level.Markers.Values) Undrawn(m);
        foreach (var n in new[] { "DeadPlanet", "Haven" }) if (Level.Geometry.FindChild(n, true, false) is MeshInstance3D old) old.Visible = false;
        Remiris.World.SkyDriver.OffWorld = true;
        PlaceHalls(); PlaceRamp(); PlaceLanding(); PlaceWindow(); PlaceEndings();
        foreach (var l in Level.GetChildren().OfType<OmniLight3D>().Where(l => l.Name.ToString().StartsWith("Light_"))) l.Visible = false;   // what lights a hall here is a seam, a door or the window
    }

    void PlaceHalls()
    {
        float cw = Level.Data.CorridorW, ch = Level.Data.CorridorH; Func<float, float> flat = _ => 0f; Func<float, Color> pale = _ => PrisonLook.Pale;
        // the gate: the same frame as the other seven, shut softly behind
        {
            var r = Room("moon_gate"); var line = PrisonLook.Line(r.W * 0.5f + 0.3f, r.H, 3.4f); var m = In("moon_gate", 801);
            PrisonLook.Nave(m, line, 0f, r.L, 1.8f, flat, pale); PrisonLook.Ground(m, r.W * 0.5f, 0f, r.L, flat, 4.6f, 2.4f, PrisonLook.Floor, true);
            for (float z = 2.4f; z < r.L; z += 4.6f) PrisonLook.Rib(m, line, z, 0.9f, 0.42f, 0f, true);
            PrisonLook.End(m, line, 0.02f, 1f, cw, ch, 0f, 0f, PrisonLook.Pale, true); PrisonLook.End(m, line, r.L - 0.02f, -1f, cw, ch, 0f, 0f, PrisonLook.Pale, true);
            m.Box(new(cw, ch, 0.1f), new(0f, ch * 0.5f, -0.35f), PrisonLook.White, Pat.Plaster, 1.1f, 0.9f); foreach (float x in new[] { -1f, 0f, 1f }) m.Lamp(new(0.05f, ch * 0.86f, 0.02f), new(x * 1.6f, ch * 0.5f, -0.28f), PrisonLook.Light);
            Stone(m, r, "g_save"); Put(m, "Gate"); Glim(r.At + new Vector3(0f, 4.6f, 4f), 12f, 1.1f); Glim(r.At + new Vector3(0f, 2.4f, 0.9f), 6f, 0.8f);
            var body = new StaticBody3D { Name = "GateShut" }; body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(cw, ch, 0.3f) } }); Place.AddChild(body); body.Position = r.At + new Vector3(0f, ch * 0.5f, -0.5f);
        }
        // the cold door: a bare wall at its end, and two places where the stone is warm
        {
            var r = Room("moon_hall1"); var line = PrisonLook.Line(r.W * 0.5f + 0.35f, r.H + 1.5f, 4.2f, 24); var m = In("moon_hall1", 802);
            PrisonLook.Nave(m, line, 0f, r.L, 1.7f, flat, pale); PrisonLook.Ground(m, r.W * 0.5f, 0f, r.L, flat, 6f, 5f, PrisonLook.Floor, true);
            for (float z = 5f; z < r.L; z += 6f) PrisonLook.Rib(m, line, z, 1.3f, 0.6f, 0f, true);
            PrisonLook.End(m, line, 0.02f, 1f, cw, ch, 0f, 0f, PrisonLook.Pale, true); PrisonLook.End(m, line, r.L - 0.16f, -1f, cw, ch, 0f, 0f, PrisonLook.Pale, false);
            foreach (float s in new[] { -1f, 1f }) { m.Frame(new Vector3(s * (r.W * 0.5f + 0.3f), 2.6f, 26f), -s * Mathf.Pi * 0.5f, () => { for (int i = 0; i < 5; i++) m.Ball(new(1.9f - i * 0.32f, 1.5f - i * 0.25f, 0.03f + i * 0.006f), Vector3.Zero, PrisonLook.Pale.Lerp(PrisonLook.Warm, 0.14f + i * 0.09f), Pat.Plaster, sides: 14, rings: 6); }); Glim(r.At + new Vector3(s * 7.6f, 2.6f, 26f), 5.5f, 0.55f, new Color("#FF9A58")); }
            Put(m, "ColdDoor"); for (float z = 8f; z < r.L; z += 12f) Glim(r.At + new Vector3(0f, 6f, z), 15f, 0.85f);
            // the wall that folds back, one with the stone round it until it does
            var k = new Mason(803); k.Box(new(cw + 0.02f, ch + 0.02f, 0.4f), new(0f, 0f, 0.04f), PrisonLook.Pale, Pat.Plain, 0.95f, 0.78f); if (Level.Doors.TryGetValue("h1_far_wall", out var d) && d.Body != null) Put(k, "Look", d.Body);
        }
        // the join, and the Cult's hall behind it
        {
            var m = new Mason(804); foreach (var c in Level.Geometry.GetChildren().OfType<Node3D>().Where(c => c.Name.ToString().StartsWith("Corridor_"))) Trace(m, c, PrisonLook.PaleLow, Pat.Plaster);
            var r = Room("moon_hall2"); m.At = new Transform3D(Basis.Identity, r.At); var line = PrisonLook.Line(r.W * 0.5f + 0.4f, r.H + 2f, 14f, 24);
            PrisonLook.Nave(m, line, 0f, r.L, 3f, flat, pale); PrisonLook.Ground(m, r.W * 0.5f, 0f, r.L, flat, 10f, 5f, PrisonLook.Floor, true);
            for (float z = 5f; z < r.L; z += 10f) PrisonLook.Rib(m, line, z, 1.8f, 0.8f, 0f, true, 0.07f);
            PrisonLook.End(m, line, 0.02f, 1f, cw, ch, 0f, 0f, PrisonLook.Pale, true); PrisonLook.End(m, line, r.L - 0.02f, -1f, cw, ch, 16f, 0f, PrisonLook.Pale, true);
            Trace(m, Level.Geometry.GetNodeOrNull<Node3D>("Room_moon_hall2"), PrisonLook.PaleLow, Pat.Plaster, n => n == "ExitShelf");
            foreach (var id in new[] { "h2_cw1", "h2_cw2" }) { Trace(m, Mark(id), PrisonLook.Iron, Pat.Metal); Rails(m, Obj(id)); }
            foreach (var id in new[] { "h2_ladders", "h2_chains" }) Trace(m, Mark(id), id == "h2_chains" ? PrisonLook.Iron : PrisonLook.Rust, Pat.Metal);
            foreach (var id in new[] { "h2_tools", "h2_bench" }) Trace(m, Mark(id), new Color("#5A4230"), Pat.Boards);
            m.Frame(new Vector3(r.W * 0.5f + 0.2f, 0f, 24f), -Mathf.Pi * 0.5f, () => PrisonLook.Seep(m, 15f, 2.6f, 9)); Put(m, "ScaffoldHall");
            foreach (var n in Pools.Where(p => p.Crack)) foreach (var c in GetChildren().OfType<CsgShape3D>().Where(c => c.Name.ToString().StartsWith("Crack_"))) PlazaDress.Hide(c);
            for (float z = 10f; z < r.L; z += 20f) Glim(r.At + new Vector3(0f, 12f, z), 24f, 1.2f);
        }
    }

    /// <summary>Posts and a rail down both sides of a catwalk.</summary>
    static void Rails(Mason m, BlockoutData.Obj o)
    {
        if (o?.To == null) return; Vector3 a = o.Pos, b = o.To.Value, way = (b - a).Normalized(), side = way.Cross(Vector3.Up).Normalized() * (o.Num("width", 2f) * 0.5f - 0.05f); int n = Mathf.Max(2, Mathf.RoundToInt(a.DistanceTo(b) / 3f));
        for (int i = 0; i <= n; i++) foreach (float s in new[] { -1f, 1f }) m.Box(new(0.08f, 1f, 0.08f), a.Lerp(b, i / (float)n) + side * s + Vector3.Up * 0.5f, PrisonLook.Iron, Pat.Metal);
        foreach (float s in new[] { -1f, 1f }) m.Limb(new[] { a + side * s + Vector3.Up, b + side * s + Vector3.Up }, 0.05f, 0.05f, PrisonLook.Iron, Pat.Metal, 5);
    }
    /// <summary>A place to rest at: a low black stone with a lit head.</summary>
    void Stone(Mason m, BlockoutData.Room r, string id)
    {
        if (r.Objects.FirstOrDefault(o => o.Id == id) is not { } o) return;
        m.Frame(o.Pos, 0f, () => { m.Drum(0.5f, 0.42f, 0.22f, Vector3.Zero, PrisonLook.Black, Pat.Plain, 10); m.Drum(0.27f, 0.2f, 0.72f, Vector3.Up * 0.22f, PrisonLook.BlackLit, Pat.Plain, 8); m.Ball(new(0.17f, 0.2f, 0.17f), Vector3.Up * 1.08f, PrisonLook.Light, glow: true, sides: 8, rings: 6); });
    }

    void PlaceRamp()
    {
        var r = Room("moon_hall3"); var to = r.Objects.First(o => o.Kind == "ramp").To.Value; float up = to.Y / to.Z; Func<float, float> rise = z => z * up;
        // whiter with every step: the stone the First King's light hardened starts past the last of the black
        Color Skin(float z) => PrisonLook.Pale.Lerp(PrisonLook.White, Mathf.SmoothStep(35f, 105f, z)); var line = PrisonLook.Line(r.W * 0.5f + 0.3f, 8.6f, 3.8f);
        for (int part = 0; part < 3; part++)
        {
            float z0 = part * 40f, z1 = z0 + 40f; var m = In("moon_hall3", 810 + part);
            PrisonLook.Nave(m, line, z0, z1, 2f, rise, Skin); PrisonLook.Ground(m, r.W * 0.5f, z0, z1, rise, 5f, z0 + 2.5f, PrisonLook.Floor.Lerp(PrisonLook.White.Darkened(0.15f), Mathf.SmoothStep(35f, 105f, z0 + 20f)), true);
            for (float z = z0 + 2.5f; z < z1; z += 5f) PrisonLook.Rib(m, line, z, 0.9f, 0.42f, rise(z), true, 0.04f + 0.05f * z / 120f);
            if (part == 0) PrisonLook.End(m, line, 0.02f, 1f, Level.Data.CorridorW, Level.Data.CorridorH, 0f, 0f, PrisonLook.Pale, true);
            if (part == 1) for (int i = 0; i < 4; i++) m.Frame(new Vector3(r.W * 0.5f + 0.2f, rise(43f + i * 5f), 43f + i * 5f), -Mathf.Pi * 0.5f, () => PrisonLook.Seep(m, 4f - i * 0.8f, 2f, 4 - i));
            if (part == 2)
            {
                PrisonLook.End(m, line, r.L - 0.02f, -1f, Level.Data.CorridorW, Level.Data.CorridorH, 0f, rise(r.L), PrisonLook.White, true);
                var done = new[] { "pyre", "hoarfrost", "volt", "aqua", "thrum", "draw", "dawnlight" };   // seven hands, one for each labyrinth; a hand is alight for a Trial that is done
                for (int i = 0; i < 7; i++) { float z = 78.6f + i * 0.62f; int k = i; m.Frame(new Vector3(-r.W * 0.5f - 0.27f, rise(z) + 1.42f, z), Mathf.Pi * 0.5f, () => PrisonLook.Hand(m, StoryFlags.Has("power." + done[k]))); }
            }
            Put(m, $"Ramp{part}"); for (float z = z0 + 10f; z < z1; z += 20f) Glim(r.At + new Vector3(0f, rise(z) + 5f, z), 13f + z * 0.02f, 0.5f + z * 0.007f);
        }
    }

    void PlaceLanding()
    {
        var r = Room("moon_door_landing"); float cw = Level.Data.CorridorW, ch = Level.Data.CorridorH; Func<float, float> flat = _ => 0f; var line = PrisonLook.Line(r.W * 0.5f + 0.4f, r.H + 2f, 5.5f, 28); var m = In("moon_door_landing", 820);
        PrisonLook.Nave(m, line, 0f, r.L, 2f, flat, _ => PrisonLook.White); PrisonLook.Ground(m, r.W * 0.5f, 0f, r.L, flat, 0f, 0f, PrisonLook.White.Darkened(0.28f), true);
        for (float z = 4f; z < r.L; z += 7.3f) PrisonLook.Rib(m, line, z, 1.6f, 0.8f, 0f, true, 0.09f);
        PrisonLook.End(m, line, 0.02f, 1f, cw, ch, 0f, 0f, PrisonLook.White, true); PrisonLook.End(m, line, r.L - 0.02f, -1f, cw, ch, 0f, 0f, PrisonLook.White, true);
        // light leaking round the last door, in rays over its wall and out along the floor
        for (int i = 0; i < 13; i++) { float a = Mathf.Pi * (0.08f + 0.84f * i / 12f), l = i % 2 == 0 ? 4.6f : 2.8f; var c = new Vector3(0f, 3.4f, r.L - 0.06f); var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); var s = new Vector3(-way.Y, way.X, 0f) * 0.06f; Vector3 p = c + way * 4.7f, q = p + way * l; PrisonLook.Strip(m, p - s, p + s, q + s * 0.2f, q - s * 0.2f, Vector3.Forward, PrisonLook.Light); }
        for (int i = 0; i < 7; i++) { float x = (i - 3) * 0.95f; PrisonLook.Strip(m, new(x - 0.04f, 0.045f, r.L - 0.2f), new(x + 0.04f, 0.045f, r.L - 0.2f), new(x * 1.9f + 0.01f, 0.045f, r.L - 6f - 3f * (i % 2)), new(x * 1.9f - 0.01f, 0.045f, r.L - 6f - 3f * (i % 2)), Vector3.Up, PrisonLook.Light); }
        foreach (float ring in new[] { 5.2f, 9f }) PrisonLook.Inlay(m, new(0f, 0.04f, 18f), ring, 0.28f, PrisonLook.BlackLit, 40);
        Stone(m, r, "c_retry"); Put(m, "Landing");
        foreach (var o in r.Objects.Where(o => o.Kind == "cover_pillar"))
        {   // hardened light: a cluster of white glassy blades, no taller than the box that stops a blow
            var k = new Mason(830 + (int)o.Pos.X); var s = o.Size ?? new Vector3(2f, 3f, 2f); foreach (var (x, z, h, w) in new[] { (0f, 0f, 1f, 0.62f), (0.5f, 0.35f, 0.8f, 0.42f), (-0.5f, 0.4f, 0.7f, 0.42f), (-0.42f, -0.45f, 0.86f, 0.45f), (0.48f, -0.42f, 0.62f, 0.4f) }) { k.Drum(w * s.X * 0.5f, w * s.X * 0.36f, h * s.Y * 0.84f, new(x, 0f, z), PrisonLook.White, Pat.Glass, 6, 0.7f, 1.1f, false); k.Drum(w * s.X * 0.36f, 0f, h * s.Y * 0.16f, new(x, h * s.Y * 0.84f, z), PrisonLook.White, Pat.Glass, 6); }
            for (int i = 0; i < 3; i++) k.Seam(new(-0.5f + i * 0.5f, 0.1f, 0.98f), new(-0.3f + i * 0.4f, 1.5f + i * 0.3f, 0.86f), Vector3.Back, 0.05f, PrisonLook.Light);
            if (Mark(o.Id) is { } at) Put(k, "Look", at, true);
        }
        var leaf = new Mason(835); leaf.Box(new(cw, ch, 0.3f), Vector3.Zero, PrisonLook.White, Pat.Glass); foreach (float z in new[] { -0.17f }) { leaf.Lamp(new(0.09f, ch, 0.02f), new(0f, 0f, z), PrisonLook.Light); for (int i = 0; i < 4; i++) foreach (float s in new[] { -1f, 1f }) leaf.Seam(new(0f, -2.4f + i * 1.35f, z), new(s * 2.8f, -1.6f + i * 1.35f, z), Vector3.Forward, 0.12f, PrisonLook.Light); }
        if (Level.Doors.TryGetValue("c_door", out var d) && d.Body != null) Put(leaf, "Look", d.Body);
        foreach (float x in new[] { -9f, 9f }) Glim(r.At + new Vector3(x, 8f, 12f), 20f, 0.9f); Glim(r.At + new Vector3(0f, 4f, r.L - 2.5f), 14f, 1.6f);
    }

    void PlaceWindow()
    {
        var r = Room("moon_last_room"); float l = r.L; var m = In("moon_last_room", 840); var low = PrisonLook.DomeShell(m, DomeHalf, DomeHigh, l, Level.Data.CorridorW, Level.Data.CorridorH);
        for (int i = 0; i <= 12; i++) if (i != 6) PrisonLook.DomeRib(m, Mathf.Lerp(0.012f, 0.988f, i / 12f), DomeHalf, DomeHigh, l, i % 3 == 0 ? 3.4f : 2.2f, i % 3 == 0 ? 2.4f : 1.5f, i % 3 != 0); PrisonLook.DomeRib(m, 0.5f, DomeHalf, DomeHigh, l, 3.4f, 2.4f, false);
        m.Frame(new Vector3(0f, 0f, 0.35f), 0f, () => PrisonLook.Portal(m, Level.Data.CorridorW, Level.Data.CorridorH)); PrisonLook.End(m, PrisonLook.Line(9f, 13f, 6f), 0.3f, 1f, Level.Data.CorridorW, Level.Data.CorridorH, 0f, 0f, PrisonLook.PaleLow.Darkened(0.35f), false);
        Put(m, "Dome");
        var f = In("moon_last_room", 841); PrisonLook.Ground(f, r.W * 0.5f, 0f, l, _ => 0f, 0f, 0f, PrisonLook.Floor, false);
        // black lines let into the floor: from the door to each of the five places, and rings round the stair
        foreach (var (to, w) in new[] { (new Vector3(0f, 0f, 49f), 1.1f), (new(-30f, 0f, 12f), 0.5f), (new(-41f, 0f, 39f), 0.5f), (new(60f, 0f, 85f), 0.5f), (new(34f, 0f, 97f), 0.5f) }) PrisonLook.Path(f, new(0f, 0.045f, 3f), to with { Y = 0.045f }, w, PrisonLook.BlackLit);
        foreach (float ring in new[] { 19f, 34f }) PrisonLook.Inlay(f, new(0f, 0.035f, 60f), ring, ring > 30f ? 0.5f : 0.9f, PrisonLook.BlackLit, 72); Stone(f, r, "lr_door_save"); Put(f, "WindowFloor");
        var t = new Mason(842) { At = new Transform3D(Basis.Identity, r.At + new Vector3(0f, 0f, l + 0.4f)) }; PrisonLook.Tracery(t, DomeHalf - 0.5f, DomeHigh, Sill); Put(t, "Tracery", null, true);   // its shadow lies over the whole floor
        var shape = new ConcavePolygonShape3D { BackfaceCollision = true }; shape.SetFaces(low.Select(p => p + r.At).ToArray()); var body = new StaticBody3D { Name = "DomeFoot" }; body.AddChild(new CollisionShape3D { Shape = shape }); Place.AddChild(body);
        MeshInstance3D Globe(string name, float rad, Vector3 at, Material mat) { var g = new MeshInstance3D { Name = name, Mesh = new SphereMesh { Radius = rad, Height = rad * 2f, RadialSegments = 96, Rings = 48 }, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; Place.AddChild(g); g.Position = r.At + at; return g; }
        _planet = new ShaderMaterial { Shader = EngineCalls.Load<Shader>("res://art/toon/moon_planet.gdshader") }; Globe("DeadPlanetLook", 340f, new(0f, 118f, l + 640f), _planet);
        var cream = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, DisableFog = true, AlbedoColor = new Color("#CFC6B0"), AlbedoTexture = new NoiseTexture2D { Width = 256, Height = 128, Seamless = true, Noise = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular, Frequency = 0.03f, Seed = 9 }, ColorRamp = new Gradient { Colors = new[] { new Color("#8E8778"), new Color("#FFFFFF") }, Offsets = new[] { 0f, 1f } } } };
        Globe("RealMoon", 26f, new(395f, 250f, l + 420f), cream);
        // the membrane at the head of the stair, and what hangs behind it
        _membrane = new ShaderMaterial { Shader = EngineCalls.Load<Shader>("res://art/toon/moon_membrane.gdshader") }; var o = r.Objects.FirstOrDefault(x => x.Kind == "celestial_membrane"); float rad = o?.Num("radius", 9f) ?? 9f;
        var disc = new MeshInstance3D { Name = "Membrane", Mesh = new QuadMesh { Size = Vector2.One * rad * 2f }, MaterialOverride = _membrane, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; Place.AddChild(disc); disc.Position = r.At + (o?.Pos ?? new Vector3(0f, 12f, 72f)) + new Vector3(0f, rad - 1f, 0.4f); disc.Rotation = new Vector3(0f, Mathf.Pi, 0f);
        Glim(disc.Position + new Vector3(0f, 0f, -4f), 26f, 2.2f); Glim(r.At + new Vector3(0f, 5f, 4f), 14f, 1.1f);
        foreach (float x in new[] { -45f, 45f }) Glim(r.At + new Vector3(x, 16f, 45f), 45f, 0.8f, new Color("#9FB0D8"));
    }

    void PlaceEndings()
    {
        var m = new Mason(850);
        // the Stair of Seven, white where feet and light have been
        if (Mark("lr_stair") is { } stair)
        {
            Trace(m, stair, PrisonLook.White.Darkened(0.12f), Pat.Plaster, n => n.StartsWith("Step"), 0.6f, 1.05f);
            foreach (var b in stair.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("Step"))) m.Frame(Place.GlobalTransform.AffineInverse() * b.GlobalTransform, () => { var h = b.Size * 0.5f; m.Box(new(b.Size.X + 0.3f, 0.16f, 0.35f), new(0f, h.Y - 0.08f, -h.Z + 0.05f), PrisonLook.BlackLit, Pat.Plain); foreach (float s in new[] { -1f, 1f }) m.Box(new(0.9f, b.Size.Y + 0.5f, b.Size.Z), new(s * (h.X + 0.45f), 0.25f, 0f), PrisonLook.Black, Pat.Plain, 1.2f, 1.2f); });
        }
        foreach (var (id, n) in Level.Markers.Where(k => k.Key.StartsWith("lr_stair_"))) m.Frame(Place.GlobalTransform.AffineInverse() * n.GlobalTransform, () => { m.Drum(0.75f, 0.62f, 0.12f, Vector3.Up * 0.01f, PrisonLook.Black, Pat.Metal, 14); m.Drum(0.42f, 0.42f, 0.02f, Vector3.Up * 0.13f, new Color("#0A0A0E"), Pat.Glass, 12); });
        Put(m, "Stair", null, true);
        var k = new Mason(851);
        if (Mark("lr_seal_stone") is { } seal) k.Frame(Place.GlobalTransform.AffineInverse() * seal.GlobalTransform, () =>
        {
            k.Box(new(2.3f, 0.2f, 1.7f), new(0f, 0.1f, 0f), PrisonLook.Black); k.Box(new(1.9f, 0.7f, 1.3f), new(0f, 0.5f, 0f), PrisonLook.Pale, Pat.Plaster, 0.7f, 1f); k.Box(new(2.1f, 0.25f, 1.5f), new(0f, 0.97f, 0f), PrisonLook.White, Pat.Plaster);
            foreach (float s in new[] { -1f, 1f }) k.Ball(new(0.3f, 0.015f, 0.34f), new(s * 0.5f, 1.1f, -0.1f), PrisonLook.PaleLow, Pat.Plain, sides: 10, rings: 4);   // worn where hands have lain
            k.Seam(new(-0.2f, 1.105f, -0.7f), new(0.35f, 1.105f, 0.7f), Vector3.Up, 0.07f, new Color("#FFE6B8")); k.Seam(new(0.1f, 1.105f, 0.1f), new(0.9f, 1.105f, 0.3f), Vector3.Up, 0.05f, new Color("#FFE6B8"));
            PrisonLook.Inlay(k, new(0f, 0.045f, 0f), LevelTuning.SealRing, 0.4f, PrisonLook.Black, 28, 0.18f); PrisonLook.Inlay(k, new(0f, 0.05f, 0f), LevelTuning.SealRing - 0.25f, 0.06f, new Color("#FFE6B8"), 28, 0.18f, true);
        });
        if (Mark("lr_iron_ring") is { } ring)
        {
            var o = Obj("lr_iron_ring"); float rr = o.Num("radius", 2.5f); int n = (int)o.Num("sockets", 6f); float hh = o.Num("socketHeight", 1f);
            k.Frame(Place.GlobalTransform.AffineInverse() * ring.GlobalTransform, () =>
            {
                var pts = Enumerable.Range(0, 33).Select(i => new Vector3(Mathf.Sin(i * Mathf.Tau / 32f) * rr, 0.16f, Mathf.Cos(i * Mathf.Tau / 32f) * rr)).ToList(); k.Limb(pts, 0.22f, 0.22f, PrisonLook.Iron, Pat.Metal, 6);
                for (int i = 0; i < n; i++) k.Frame(new Vector3(Mathf.Sin(i * Mathf.Tau / n) * rr, 0f, Mathf.Cos(i * Mathf.Tau / n) * rr), i * Mathf.Tau / n, () => { k.Drum(0.34f, 0.2f, hh * 0.86f, Vector3.Zero, PrisonLook.Iron, Pat.Metal, 6); k.Box(new(0.5f, 0.14f, 0.5f), new(0f, hh * 0.92f, 0f), PrisonLook.Black, Pat.Metal); k.Drum(0.14f, 0.14f, 0.02f, new(0f, hh, 0f), new Color("#1A0806"), Pat.Plain, 8); k.Lamp(new(0.05f, hh * 0.5f, 0.02f), new(0f, hh * 0.45f, -0.27f), PrisonLook.Ember); });
                PrisonLook.Inlay(k, new(0f, 0.05f, 0f), rr - 0.55f, 0.05f, PrisonLook.Ember, 32, 0.3f, true);
            });
            Glim(ring.Position + Vector3.Up * 1.2f, 7f, 1.2f, new Color("#FF5A34"));
        }
        if (Obj("lr_black_seam") is { To: not null } gash) { k.At = new Transform3D(Basis.Identity, Room("moon_last_room").At); PrisonLook.BlackCrack(k, gash.Pos + Vector3.Up * 0.055f, gash.To.Value + Vector3.Up * 0.055f, gash.Num("width", 2f) * 1.1f); k.At = Transform3D.Identity; }
        if (Mark("lr_tether_line") is { } line)
        {
            Trace(k, line, PrisonLook.Black, Pat.Glass, n => n.StartsWith("Tether") && !n.StartsWith("TetherLink"));
            foreach (var b in line.GetChildren().OfType<CsgBox3D>()) k.Frame(Place.GlobalTransform.AffineInverse() * b.GlobalTransform, () => { if (b.Name.ToString().StartsWith("TetherLink")) k.Ball(new(0.12f, 0.2f, 0.12f), Vector3.Zero, new Color("#7FE0A8"), glow: true, sides: 6, rings: 4); else if (b.Name == "Anchor") { k.Drum(0.95f, 0.6f, 1f, Vector3.Down * 0.45f, PrisonLook.Black, Pat.Glass, 7); PrisonLook.Inlay(k, Vector3.Down * 0.4f, 1.3f, 0.12f, new Color("#7FE0A8"), 20, 0.3f, true); } });
            var s = line.Position; var e = Room("moon_last_room").At + Obj("lr_tether_line").To.Value; k.Limb(new[] { s + Vector3.Up * 0.8f, e }, 0.035f, 0.035f, PrisonLook.Iron, Pat.Metal, 4);
        }
        Put(k, "Endings", null, true);
    }

    /// <summary>The Cult's scaffold is a place of its own under the same light: the prison stands still meanwhile, so its light is set here.</summary>
    public void LightScaffold() { if (Dark == null || !IsInstanceValid(Dark)) return; _sun ??= Dark.FindChild("RoadSun", true, false) as DirectionalLight3D; _sunE = 0.9f; _amb = 0.6f; Dark.Ambient(_amb); if (_sun != null) { _sun.LightEnergy = _sunE; _sun.Visible = true; } }

    /// <summary>The light each room has: shut halls by their seams, brighter up the ramp, and the sun only where there is a window.</summary>
    void LookTick(float d)
    {
        if (Place == null) return;
        if (!_lateLook)
        {   // pieces other systems lay down after the kit
            _lateLook = true; foreach (var id in new[] { "lr_membrane", "lr_reveal", "lr_breath", "h3_glow", "h3_seep", "h3_names", "c_seal_glow", "h1_breath", "h1_warm_l", "h1_warm_r" }) if (Mark(id) is { } n) Undrawn(n);
        }
        if (_planet != null && Endings != null) { _far = Mathf.MoveToward(_far, Endings.DistrictsDark, d * 2f); _planet.SetShaderParameter("dark", _far); }
        if (_membrane != null) { float want = Starter?.Fight != null ? 0f : 1f; if (_there != want) { _there = Mathf.MoveToward(_there, want, d * 0.5f); _membrane.SetShaderParameter("there", _there); } }
        if (Dark == null || !IsInstanceValid(Dark)) return;
        float z = (Level.ToLocal(PlayerAt)).Z; bool open = z > Room("moon_last_room").At.Z - 1.5f; if (PlayerAt.Y > 1e5f) return;
        float amb = open ? 0.5f : Mathf.Lerp(0.85f, 1.05f, Mathf.SmoothStep(150f, 250f, z)); _amb = Mathf.MoveToward(_amb, amb, d * 0.5f); Dark.Ambient(_amb);   // PROTOTYPE
        _sun ??= Dark.FindChild("RoadSun", true, false) as DirectionalLight3D; if (_sun == null) return;
        _sunE = Mathf.MoveToward(_sunE, open ? 1.15f : 0f, d * 1.2f); _sun.LightEnergy = _sunE; _sun.Visible = _sunE > 0.01f;
    }
}
