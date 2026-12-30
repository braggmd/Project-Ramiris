using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/30: the Deep Warren valley's place, laid over the blockout. Every box keeps its name, its place and
/// its part in play; only its drawing stops, and Art/WarrenLook builds what stands there. The great burrow, the homes and the
/// barrow at the mouth bring their own collision. `--old-warren` shows the blockout again.</summary>
public partial class WarrenKit
{
    public static bool LookOn = !OS.GetCmdlineUserArgs().Contains("--old-warren");
    public const string PlaceRoot = "WarrenPlace";
    public Node3D Place { get; private set; }
    /// <summary>Homes round the great burrow, the player's own not counted (tests).</summary>
    public int Homes { get; private set; }
    public int PlaceTriangles { get; private set; }
    /// <summary>The trodden ways, level frame x,z: the main way in, on to the mouth, to Nim, along the peaks' foot to her crack, from her far hole, and round by the runs.</summary>
    public readonly List<Vector2[]> Ways = new();
    Node3D _wheel; float _wheelAt;
    static readonly Vector3 Village = new(0f, 0f, -260f), WheelShut = new(0f, 3.7f, -2.75f), WheelOpen = new(11.2f, 5.1f, -2.75f);
    static Vector2 F(Vector3 v) => new(v.X, v.Z);

    void PlaceBuild()
    {
        if (!LookOn || !ProxyArt.On) return;
        Place = new Node3D { Name = PlaceRoot }; Place.AddToGroup("no_batch"); AddChild(Place); Place.GlobalTransform = Level.GlobalTransform;
        Vector3 Loc(Node3D n) => Level.ToLocal(n.GlobalPosition);
        void Off(Node3D n, bool body = true) { if (n is not GeometryInstance3D g) return; PlazaDress.Hide(g); if (!body && n is CsgShape3D c) c.UseCollision = false; }
        // the blockout's own drawing stops
        var hills = new List<WarrenLook.Hill>();
        foreach (var n in GetChildren().OfType<CsgCylinder3D>().Where(c => c.Name.ToString().StartsWith("Hill_"))) { hills.Add(new(F(Loc(n)), n.Radius, n.Height)); Off(n); foreach (var s in n.GetChildren().OfType<CsgShape3D>()) Off(s); }
        foreach (var n in GetChildren().OfType<Node3D>().Where(n => n.Name.ToString() is var s && (s.StartsWith("WarrenWall_") || s.StartsWith("RunsRail") || s.StartsWith("River_") || s.StartsWith("Landmark_") || s.StartsWith("Door_rv") || s is "WarrenGate" or "NimCrack" or "BurrowDoor"))) Off(n);
        if (Level.GetNodeOrNull<Node3D>("Woods") is { } woods) woods.Visible = false;
        foreach (var n in Level.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) if (n.Name.ToString() is "Ground" or "Edge" or "Landmark" ) Off(n);
        foreach (var (id, mark) in Level.Markers) if (id.StartsWith("rv_") || id.StartsWith("reset_")) foreach (var g in mark.GetChildren().OfType<CsgBox3D>()) { Off(g); if (id == "rv_great_burrow") g.UseCollision = false; }
        // who speaks here is a person of the Warren, not a post
        foreach (var s in Spots.Where(s => s.Body != null && s.Id.StartsWith("rv_"))) Talker(s.Body, s.Speaker is { Length: > 0 } who ? who : "Listener", "rabbit_valley", s.Id);
        if (Level.GetNodeOrNull<Node3D>("LandmarkLight") is { } tip) tip.Visible = false;
        if (Landmarks.TryGetValue("rv_great_burrow", out var box)) Off(box, false);   // the mound brings its own
        var solid = new List<Vector3>();
        MeshInstance3D Put(Mason m, string name, Node3D under = null, float range = 0f) { var o = m.Build(under ?? Place, range); o.Name = name; PlaceTriangles += m.Triangles; return o; }

        // the land
        var peaks = new Mason(301); WarrenLook.Peaks(peaks, hills, new Rect2(-460f, -1010f, 920f, 1640f), 13f); Put(peaks, "Peaks");
        var ground = new Mason(302); WarrenLook.SnowField(ground, new Rect2(-240f, -520f, 480f, 900f), 6f, p => WarrenLook.Height(hills, p.X, p.Y) > 14f);
        var homes = new List<(Vector3 at, float yaw, float r)>();
        foreach (var (deg, r) in new[] { (74f, 50f), (101f, 47f), (127f, 48f), (153f, 47f), (207f, 47f), (231f, 49f), (256f, 47f), (281f, 49f), (307f, 47f), (333f, 48f), (88f, 64f), (115f, 65f), (243f, 65f), (268f, 66f), (294f, 65f), (320f, 64f), (140f, 66f), (219f, 66f) })
        { float a = Mathf.DegToRad(deg); homes.Add((Village + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * r, a + Mathf.Pi, r > 60f ? 5.2f : 5.8f)); }
        Homes = homes.Count;
        foreach (var (at, yaw, r) in homes)
        {   // a trodden way from each door to the yard
            var to = (Village - at).Normalized(); float far = at.DistanceTo(Village);
            var side = new Vector3(to.Z, 0f, -to.X) * (far > 60f ? 7.5f : 0f);
            WarrenLook.Strip(ground, far > 60f ? new[] { F(at + to * r), F(at + to * (r + 5f) + side * 0.5f), F(at + to * (far - 46f) + side * 1.1f), F(at + to * (far - 31f) + side * 0.8f) } : new[] { F(at + to * r), F(at + to * (far - 31f)) }, 1.1f, 0.035f, WarrenLook.Trod, WarrenLook.SnowEdge, Pat.Earth, 0.3f);
        }
        WarrenLook.Trodden(ground, F(Village), 10f, 30f, 5f);
        foreach (var (way, half) in new (Vector2[], float)[] { (new Vector2[] { new(0, 326), new(4, 270), new(10, 200), new(4, 100), new(0, 10), new(0, -60), new(-4, -150), new(0, -230) }, 2.6f), (new Vector2[] { new(0, -290), new(7, -360), new(0, -466) }, 2.2f),
            (new Vector2[] { new(8, 214), new(-60, 236), new(-188, 233) }, 1.1f), (new Vector2[] { new(-190, 228), new(-198, 140), new(-203.6f, 60) }, 0.8f), (new Vector2[] { new(-120, -428), new(-60, -440), new(-2, -430) }, 0.8f), (new Vector2[] { new(5, 120), new(60, 104), new(150, 90), new(186, 70), new(196, 0), new(190, -90), new(120, -170), new(30, -226) }, 0.9f) })
        {
            Ways.Add(way); WarrenLook.Strip(ground, way, half, 0.045f, WarrenLook.Trod, WarrenLook.SnowEdge, Pat.Earth);
        }
        foreach (var r in Rivers) WarrenLook.Strip(ground, r.Select(p => F(Level.ToLocal(p))).ToList(), 4.6f, 0.07f, WarrenLook.IceDeep, WarrenLook.SnowEdge, Pat.Glass, 1.6f);
        ground.Box(new(9f, 0.35f, 2.2f), new(53f, 0.3f, 107f), WarrenLook.Stone, Pat.Flags, rot: new(0f, 0.25f, 0f)); foreach (float s in new[] { -4.2f, 4.2f }) ground.Box(new(1f, 0.5f, 2.3f), new(53f + s, 0.15f, 107f - s * 0.25f), WarrenLook.StoneDark, Pat.Setts);
        Put(ground, "Snowfield").CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

        // the village: the great burrow, its yard, three wedges of homes
        var great = new Mason(310) { At = new Transform3D(Basis.Identity, Village) }; WarrenLook.Great(great, solid); Put(great, "GreatBurrow");
        var yard = new Mason(311) { At = new Transform3D(Basis.Identity, Village) }; WarrenLook.Yard(yard, new Vector3(29f, 0f, -18f)); WarrenLook.WarmWall(yard, Mathf.DegToRad(56f), Mathf.DegToRad(98f), 37.5f); Put(yard, "Yard");
        var wedge = Enumerable.Range(0, 3).Select(i => new Mason(320 + i)).ToArray(); int no = 0;
        foreach (var (at, yaw, r) in homes) { var m = wedge[at.X > 0f ? 0 : at.Z > Village.Z ? 1 : 2]; m.Frame(at, yaw, () => WarrenLook.Home(m, no++, r, r * 0.62f, solid)); }
        var mine = Level.ToLocal(BurrowAt); wedge[0].Frame(mine + new Vector3(0f, 0f, -5.6f), 0f, () => WarrenLook.Home(wedge[0], 3, 5.6f, 3.6f, solid));   // the one that may be the player's, by the warm wall
        for (int i = 0; i < 3; i++) Put(wedge[i], $"Homes{i}");
        var posts = new Mason(330); foreach (var (x, z, i) in Enumerable.Range(0, 16).Select(i => (i % 2 == 0 ? 4.2f : -4.4f, 196f - i * 27f, i))) if (Mathf.Abs(z) > 12f) WarrenLook.LampAt(posts, new Vector3(x + (z > 60f ? 6f * Mathf.SmoothStep(60f, 200f, z) : 0f), 0f, z), i % 2 == 0 ? -1.57f : 1.57f);
        Put(posts, "WayLamps");

        // the wall, its gate, the runs
        var wall = new[] { new Mason(340), new Mason(341) }; WarrenLook.Wall(wall[0], -236f, -9f); WarrenLook.Wall(wall[1], 9f, _runsX0); WarrenLook.GateHouse(wall[0]); Put(wall[0], "WallWest"); Put(wall[1], "WallEast");
        _wheel = new Node3D { Name = "GateWheel" }; Place.AddChild(_wheel); var wheel = new Mason(342); WarrenLook.Wheel(wheel); Put(wheel, "Wheel", _wheel); _wheelAt = GateOpen ? 1f : 0f; WheelSet();
        var runs = new Mason(343); WarrenLook.Kerb(runs, _runsX0, -78f, 78f); Put(runs, "Runs");
        foreach (var post in FindChildren("ListenerPost_*", "", true, false).OfType<CsgBox3D>())
        {   // under the box, so a post that burns down takes its look with it
            Off(post); var m = new Mason(350 + post.GetIndex()); WarrenLook.Post(m); var o = Put(m, "PostLook", post); o.Position = Vector3.Down * post.Size.Y * 0.5f;
        }

        // the ends: falls, Nim, the burrow mouth, the run's far hole
        var ends = new Mason(360); ends.Frame(new Vector3(0f, 0f, 329.8f), Mathf.Pi, () => WarrenLook.Falls(ends)); Put(ends, "Falls");
        var nim = new Mason(361); nim.Frame(new Vector3(-190f, 0f, 233f), Mathf.Pi * 0.8f, () => WarrenLook.LeanTo(nim)); nim.Frame(Level.ToLocal(NimTunnel), Mathf.Pi * 0.5f, () => WarrenLook.Crack(nim)); Put(nim, "Nim");
        var mouth = new Mason(362); mouth.Frame(new Vector3(0f, 0f, -470f), 0f, () => WarrenLook.Mouth(mouth, solid)); mouth.Frame(Level.ToLocal(NimExit) + new Vector3(-1.5f, 0f, -1f), 0.9f, () => WarrenLook.RunHole(mouth)); Put(mouth, "Mouth");
        Scatter(hills, homes);

        // lamps that light the snow round them
        if (GetNodeOrNull<OmniLight3D>("Light_rv_great_burrow") is { } big) { big.GlobalPosition = Level.ToGlobal(Village + new Vector3(0f, 5.5f, 23f)); big.OmniRange = 26f; big.LightEnergy = 1.8f; big.LightColor = WarrenLook.Lamp; }
        foreach (var (at, reach, power) in new[] { (Village + new Vector3(25f, 4.5f, -4f), 20f, 1.2f), (Village + new Vector3(-25f, 4.5f, -4f), 20f, 1.2f), (Village + new Vector3(0f, 4.5f, -25f), 20f, 1.2f), (mine + new Vector3(0f, 2.6f, 3f), 11f, 1.2f), (new Vector3(0f, 4f, 6f), 18f, 1.5f), (new Vector3(0f, 4f, -8f), 16f, 1.2f), (new Vector3(0f, 3.5f, -460f), 20f, 1.4f), (new Vector3(-189f, 2.2f, 230f), 9f, 1.2f) })
        { var l = new OmniLight3D { Name = "WarrenLamp", LightColor = WarrenLook.Lamp, OmniRange = reach, LightEnergy = power, DistanceFadeEnabled = true, DistanceFadeBegin = 110f, DistanceFadeLength = 30f }; Place.AddChild(l); l.Position = at; }

        var shape = new ConcavePolygonShape3D { BackfaceCollision = true }; shape.SetFaces(solid.ToArray());
        var body = new StaticBody3D { Name = "WarrenGround" }; body.AddChild(new CollisionShape3D { Shape = shape }); Place.AddChild(body);
    }

    /// <summary>Firs, boulders and shatter-glass along the foot of the peaks: three draws for the whole valley.</summary>
    void Scatter(List<WarrenLook.Hill> hills, List<(Vector3 at, float yaw, float r)> homes)
    {
        var rng = new RandomNumberGenerator { Seed = 71 };
        void Many(string name, Mesh mesh, int n, float s0, float s1, float up, bool wood)
        {
            var xs = new List<Transform3D>();
            for (int tries = 0; xs.Count < n && tries < n * 14; tries++)
            {
                var p = new Vector2(rng.RandfRange(-235f, 235f), rng.RandfRange(-500f, 330f)); float y = WarrenLook.Height(hills, p.X, p.Y);
                if (y > up || Mathf.Abs(p.Y) < 9f || p.X > _runsX0 - 6f && Mathf.Abs(p.Y) < 90f || p.DistanceTo(F(Village)) < 82f || p.DistanceTo(new(0f, -462f)) < 32f || p.DistanceTo(new(-190f, 230f)) < 12f || p.DistanceTo(new(-207f, 60f)) < 10f || p.DistanceTo(new(-120f, -430f)) < 9f || Mathf.Abs(p.X) < 17f || p.Y > 296f && Mathf.Abs(p.X) < 34f) continue;
                if (Rivers.Any(r => NearLine(r, p, 9f))) continue;
                // the wood thickens to the west and thins toward the way
                if (wood && rng.Randf() > (p.X < -40f ? 0.95f : 0.4f) * Mathf.Clamp(Mathf.Abs(p.X) / 70f, 0.12f, 1f)) continue;
                xs.Add(new Transform3D(new Basis(Vector3.Up, rng.Randf() * Mathf.Tau).Scaled(Vector3.One * rng.RandfRange(s0, s1)), new Vector3(p.X, Mathf.Max(0f, y) - (y > 0f ? 0.8f : 0.1f), p.Y)));
            }
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = xs.Count };
            for (int i = 0; i < xs.Count; i++) mm.SetInstanceTransform(i, xs[i]);
            Place.AddChild(new MultiMeshInstance3D { Name = name, Multimesh = mm });
        }
        Many("Firs", WarrenLook.Fir(401), 420, 0.7f, 1.5f, 70f, true);
        Many("Boulders", WarrenLook.Boulder(402), 90, 0.5f, 1.9f, 30f, false);
        Many("Shards", WarrenLook.Shards(403), 60, 0.7f, 2.1f, 60f, false);
    }

    void WheelSet()
    {
        if (_wheel == null) return;
        float t = Mathf.SmoothStep(0f, 1f, _wheelAt); _wheel.Position = WheelShut.Lerp(WheelOpen, t); _wheel.Rotation = new Vector3(0f, 0f, -t * (WheelOpen.X - WheelShut.X) / 5.1f);
    }
    /// <summary>Pictures: the round door shut or rolled aside, whatever the story says.</summary>
    public void ShowGate(bool open) { _wheelAt = open ? 1f : 0f; WheelSet(); }
    /// <summary>The gate rolls aside over three seconds once it is opened.</summary>
    void PlaceStep(float d)
    {
        if (_wheel == null || !GateOpen || _wheelAt >= 1f) return;
        _wheelAt = Mathf.Min(1f, _wheelAt + d / 3f); WheelSet();
    }
}
