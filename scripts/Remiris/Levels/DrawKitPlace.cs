using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/30: the Draw labyrinth's place, laid over the block-out (shapes: Art/WarrenLookDeep). The block-out's
/// boxes keep their names and their part in play and stop being drawn. Earth tunnels, roots and cairns down to the listening
/// chamber, and the white Throne Well. `--old-draw` shows the grey boxes again.
/// What moves: the Fall's floor cracks, drops and knits again; the Bent Hall rolls round the player when a face is pulled down;
/// lifted stones fly to their step; the Listener's footfalls (or drips, with no guide) ring on the floor of the Dark.</summary>
public partial class DrawKit
{
    public static bool LookOn = !OS.GetCmdlineUserArgs().Contains("--old-draw");
    public const string PlaceRoot = "DrawPlace";
    /// <summary>Pictures and tests: the labyrinth's own dark, with nobody in it.</summary>
    public static bool ForceLight;
    public Node3D Place { get; private set; }
    public int PlaceTriangles { get; private set; }
    public RoadLight Dark { get; private set; }
    readonly List<Vector3> _solid = new();
    readonly List<(Node3D look, Vector3 to, float t)> _flying = new();
    readonly List<(MeshInstance3D m, float age, float life)> _rings = new();
    readonly List<Node3D> _chunks = new();
    readonly Dictionary<string, Node3D> _faceMarks = new();
    Node3D _turnLook, _entryPlug; float _turnAt, _turnTo, _turnT = 1f;
    OmniLight3D _seamLight; Node3D _listenerBody; Vector3 _stepAt; float _dripT, _ambient = 0.4f; int _dripNo; bool _late;
    const float TurnSeconds = 0.9f, FlySeconds = 0.8f;   // PROTOTYPE

    /// <summary>The Dark winds: how far its middle stands off the straight line at z (room frame).</summary>
    public static float Wind(float z) => 2.4f * Mathf.Sin(z * 0.21f) * Mathf.SmoothStep(0f, 7f, z) * Mathf.SmoothStep(60f, 53f, z);   // PROTOTYPE
    public const float PitDepth = 3f;
    /// <summary>The three side drops: z of the middle, and the side they open on.</summary>
    public static readonly (float z, int side)[] Pits = { (15f, 1), (30f, -1), (45f, 1) };
    static Vector3 PitMiddle(int i) { var (z, s) = Pits[i]; return new(Wind(z) + s * 0.78f, 0f, z); }

    MeshInstance3D Put(Mason m, string name, Node3D under = null, float range = 0f)
    {
        var o = m.Build(under ?? Place, range); o.Name = name; o.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; PlaceTriangles += m.Triangles; return o;
    }
    void Body(string name, List<Vector3> faces)
    {
        if (faces.Count == 0) return;
        var shape = new ConcavePolygonShape3D { BackfaceCollision = true }; shape.SetFaces(faces.ToArray());
        var body = new StaticBody3D { Name = name }; body.AddChild(new CollisionShape3D { Shape = shape }); Place.AddChild(body);
    }
    OmniLight3D LampLight(Vector3 at, float reach, float power, Color? c = null)
    {
        var l = new OmniLight3D { Name = "WarrenLamp", LightColor = c ?? WarrenLook.Lamp, OmniRange = reach, LightEnergy = power, DistanceFadeEnabled = true, DistanceFadeBegin = 45f, DistanceFadeLength = 12f };
        Place.AddChild(l); l.Position = at; return l;
    }
    static void Undrawn(Node3D root)
    {
        foreach (var g in root.FindChildren("*", "CSGShape3D", true, false).OfType<CsgShape3D>().Append(root as CsgShape3D).Where(g => g != null))
        {
            PlazaDress.Hide(g);
            foreach (var c in g.GetChildren().OfType<Node3D>().Where(c => c is not CsgShape3D).ToList()) { g.RemoveChild(c); c.QueueFree(); }   // the kit's floor tiles
        }
    }
    static void Pass(Node root, params string[] names) { foreach (var n in names) if (root?.GetNodeOrNull<CsgShape3D>(n) is { } c) c.UseCollision = false; }

    void PlaceBuild()
    {
        if (!LookOn || !ProxyArt.On) return;
        foreach (var n in new[] { "draw_gate", "draw_r1", "draw_r2", "draw_r3", "draw_r4", "draw_r5", "draw_r6" }) if (Room(n) == null) return;
        Place = new Node3D { Name = PlaceRoot }; Place.AddToGroup("no_batch"); AddChild(Place); Place.GlobalTransform = Level.GlobalTransform;
        Undrawn(Level.Geometry); foreach (var c in GetChildren().OfType<Node3D>().Where(c => c != Place).ToList()) Undrawn(c);
        foreach (var (id, mark) in Level.Markers) Undrawn(mark);
        var geo = Level.Geometry; Pass(geo.GetNodeOrNull("Room_draw_r2"), "WallL", "WallR", "WallBack", "WallFront"); Pass(geo.GetNodeOrNull("Room_draw_r5"), "WallL", "WallR"); foreach (var f in geo.GetNodeOrNull("Room_draw_r5").GetChildren().OfType<CsgShape3D>().Where(f => f.Name.ToString().StartsWith("Floor"))) f.UseCollision = false;
        PlaceGate(); PlaceFall(); PlaceCrawl(); PlaceFork(); PlaceHall(); PlaceDark(); PlaceWeight();
        // a cairn at the wall where a room begins again
        var c0 = new Mason(690); foreach (var (id, mark) in Level.Markers.Where(k => k.Key.StartsWith("reset_draw_") && k.Key is not ("reset_draw_r1" or "reset_draw_r2" or "reset_draw_r5"))) WarrenLook.DeepCairn(c0, mark.Position with { Y = Level.Data.RoomById(id[6..])?.At.Y ?? mark.Position.Y } + new Vector3(0.75f, 0f, 0f), 0.42f, false);
        if (c0.Triangles > 0) Put(c0, "RoomCairns");
        foreach (var l in Level.GetChildren().OfType<OmniLight3D>().Where(l => l.Name.ToString().StartsWith("Light_"))) l.Visible = false;   // every light here is a lamp, a seam or a stone
        Body("WarrenEarth", _solid);
        if (P != null || ForceLight) Dark = RoadLight.Raise(Level, "deep_warren");
    }

    /// <summary>A mason whose frame is a room's.</summary>
    Mason In(string room, int seed) => new(seed) { At = new Transform3D(Basis.Identity, Room(room).At) };

    void PlaceGate()
    {
        var m = In("draw_gate", 601); WarrenLook.Shell(m, _solid, new(6f, 3.4f, 10f), 1.5f, 0.3f, new WarrenLook.Hole[] { new(0, 0f, 0f, 2f, 2.2f), new(1, 0f, 0f, 2f, 2.2f) });
        WarrenLook.Ground(m, -3f, 3f, 0f, 10f, new Vector2[] { new(0, 0), new(0.2f, 5), new(0, 10) }, 0.9f);
        // the door it came in by, shut behind: planks in a hoop of stone
        m.Frame(new Vector3(0f, 1.15f, 0.08f), 0f, () => WarrenLook.Hatch(m, 1.15f));
        m.Frame(new Vector3(0f, 0f, 9.9f), 0f, () => WarrenLook.RootArch(m, 2f, 2.2f));
        foreach (float s in new[] { -1f, 1f }) { WarrenLook.DeepCairn(m, new(s * 1.9f, 0f, 1.1f), 0.8f); WarrenLook.DeepCairn(m, new(s * 1.75f, 0f, 8.7f), 0.65f, s > 0f); WarrenLook.RootFall(m, new(s * 1.6f, 3.2f, 5f + s), new(s * 2.7f, -0.1f, 5.6f + s), 0.16f); WarrenLook.RootFall(m, new(s * 0.6f, 3.3f, 3f - s), new(s * 2.7f, -0.1f, 3.4f - s), 0.13f); }
        WarrenLook.Rootlets(m, new(0f, 3.1f, 5f), 1.6f, 14, 0.8f); WarrenLook.Rubble(m, new(-2.2f, 0f, 6.4f), 0.5f, 5, WarrenLook.StoneDark);
        Put(m, "Gate"); LampLight(new(0f, 1.9f, 1.8f), 7.5f, 1.3f); LampLight(new(1.4f, 1.6f, 8.2f), 6f, 1.0f);
    }

    void PlaceFall()
    {
        var r = Room("draw_r1"); float deep = LevelTuning.DrawShaftDepth, w = r.W, l = r.L;
        var m = In("draw_r1", 611); WarrenLook.Shell(m, _solid, new(w, 5f, l), 1.6f, 0.45f, new WarrenLook.Hole[] { new(0, 0f, 0f, 2f, 2.2f), new(1, 2.9f, -20f, 1.5f, 1.4f) }, -deep, 1.5f);
        m.Frame(new Vector3(0f, 0f, 0.05f), 0f, () => WarrenLook.RootArch(m, 2f, 2.2f)); m.Frame(new Vector3(2.9f, -20f, l - 0.1f), 0f, () => WarrenLook.RootArch(m, 1.5f, 1.35f, 0.16f));
        // the lip that stays, and roots down the whole shaft
        m.Box(new(w - 0.4f, 0.5f, 1.4f), new(0f, -0.24f, 0.7f), WarrenLook.Earth, Pat.Earth, 0.6f, 1f);
        for (int i = 0; i < 26; i++) { float a = i * 2.4f, y = 1.5f - i * 1.5f; var at = new Vector3(Mathf.Sin(a) * 3.95f, y, l * 0.5f + Mathf.Cos(a) * 3.95f); if (at.X > 2.6f && y < -8f && y > -30f) continue; WarrenLook.RootFall(m, at, at + new Vector3(Mathf.Cos(a) * 1.4f, -m.R(3f, 7f), -Mathf.Sin(a) * 1.4f), m.R(0.08f, 0.2f)); }
        WarrenLook.Rootlets(m, new(0f, 4.6f, l * 0.5f), 2.4f, 16, 1.1f);
        foreach (float s in new[] { -1f, 1f }) WarrenLook.DeepCairn(m, new(s * 2.5f, 0f, 0.75f), 0.62f, s < 0f);
        // the ledge under the seam, on to the crawl
        m.Frame(new Vector3(w * 0.5f - 1f, -20.27f, (4f + l) * 0.5f), 0f, () => WarrenLook.Slab(m, new(2.1f, 0.52f, l - 2f), WarrenLook.EarthPale)); WarrenLook.DeepCairn(m, new(3.4f, -20f, 7.1f), 0.42f);
        m.Frame(new Vector3(w * 0.5f - 0.3f, -18.4f, 4f), -Mathf.Pi * 0.5f, () =>
        {
            WarrenLook.Split(m, 7f, 0.32f, WarrenLook.PullPale);
            for (int i = 0; i < 3; i++) foreach (float s in new[] { -1f, 1f }) WarrenLook.Chevron(m, new(s * 0.7f, 6f + i * 2.1f, 0.05f), new(-s * 0.25f, -1f), 0.7f, WarrenLook.Pull);
            foreach (float s in new[] { -1f, 1f }) WarrenLook.Chevron(m, new(s * 2.2f, 0.6f, 0.05f), new(-s, -0.1f), 0.7f, WarrenLook.Pull);
        });
        m.Frame(new Vector3(0f, -deep, l * 0.5f), 0f, () => { WarrenLook.MossBed(m, 3.2f, 3.2f, 26); WarrenLook.Rubble(m, new(-2f, 0.2f, 1.5f), 1f, 6, WarrenLook.StoneDark); });
        WarrenLook.Ground(m, -4f, 4f, 0f, l, null, 0f, -deep + 0.02f);
        Put(m, "Fall");
        // the floor that gives: nine clods knit by roots
        for (int i = 0; i < 9; i++)
        {
            float cx = (i % 3 - 1) * 2.55f, cz = 2.5f + i / 3 * 2.05f; var k = new Mason(620 + i); WarrenLook.Ground(k, -1.31f, 1.31f, -1.06f, 1.06f, null, 0f, 0.0f);
            k.Ball(new(1.45f, 0.42f, 1.18f), Vector3.Down * 0.32f, WarrenLook.Earth.Darkened(0.15f), Pat.Earth, sides: 8, rings: 4, rough: 0.12f); WarrenLook.RootFall(k, new(-1.3f, 0.02f, k.R(-0.8f, 0.8f)), new(1.3f, 0.02f, k.R(-0.8f, 0.8f)), 0.07f, 4); WarrenLook.Rootlets(k, Vector3.Down * 0.6f, 0.8f, 3, 0.9f);
            var n = new Node3D { Name = $"Clod_{i}", Position = r.At + new Vector3(cx, 0f, cz) }; Place.AddChild(n); Put(k, "Look", n); n.SetMeta("home", n.Position); _chunks.Add(n);
        }
        LampLight(r.At + new Vector3(-1.9f, 1.7f, 1.2f), 11f, 1.6f); _seamLight = LampLight(r.At + new Vector3(2.4f, -17.5f, 4f), 13f, 2.2f, WarrenLook.PullPale); _seamLight.DistanceFadeBegin = 90f; LampLight(r.At + new Vector3(0f, -36.5f, 4f), 8f, 0.7f, WarrenLook.Foot); LampLight(r.At + new Vector3(3f, -19.2f, 6.6f), 4.5f, 0.9f);
    }

    /// <summary>The clods shiver while a body stands on them, fall when the floor goes, and are back for the climb.</summary>
    void LookFall(float d)
    {
        if (_chunks.Count == 0) return;
        for (int i = 0; i < _chunks.Count; i++)
        {
            var n = _chunks[i]; var home = n.GetMeta("home").AsVector3();
            if (!FloorGone)
            {
                float t = _stood / LevelTuning.DrawFloorSeconds; n.Visible = true; n.Rotation = new Vector3(Mathf.Sin(i * 2.1f), 0f, Mathf.Cos(i * 1.7f)) * 0.05f * t; n.Position = home + Vector3.Down * (0.10f * t * (0.4f + i % 3 * 0.3f)) + Vector3.Right * Mathf.Sin((_stood * 40f) + i) * 0.012f * t;
            }
            else if (n.Visible)
            {
                float fell = home.Y - n.Position.Y; n.Position += Vector3.Down * (4f + fell * 0.8f) * d; n.Rotation += new Vector3(Mathf.Sin(i * 2.1f), 0.2f, Mathf.Cos(i * 1.7f)) * d * 1.3f; if (fell > LevelTuning.DrawShaftDepth - 1f) n.Visible = false;
            }
        }
        if (_seamLight != null) _seamLight.LightEnergy = 2.2f + 1.2f * Misses;
    }

    void PlaceCrawl()
    {
        var a = Room("draw_r1").At + new Vector3(2.9f, -20f, 7.7f); var b = Room("draw_r2"); var end = b.At + new Vector3(0f, 0f, b.L);
        var way = new List<Vector3> { a, a + new Vector3(0.1f, 0f, 1f), a + new Vector3(0.45f, 0f, 2.1f), a + new Vector3(0.85f, 0f, 3.2f), b.At + new Vector3(0f, 0f, 4.2f) }; way.AddRange(WarrenLook.Line(b.At + new Vector3(0f, 0f, 5.2f), end, 1.05f));
        var m = new Mason(631); WarrenLook.Tunnel(m, _solid, way, 0.78f, CrawlHigh, 0.12f, 3.4f);
        for (int i = 0; i < 9; i++)
        {   // hands, pressed in the wall at the height of someone on their knees
            float z = 5f + i * 2.6f, s = i % 2 == 0 ? 1f : -1f; m.Frame(b.At + new Vector3(s * 0.7f, 0.5f + 0.1f * (i % 3), z), -s * Mathf.Pi * 0.5f, () => { m.Ball(new(0.055f, 0.06f, 0.012f), Vector3.Zero, WarrenLook.Cairn, sides: 6, rings: 3); for (int f = 0; f < 5; f++) m.Box(new(0.018f, 0.075f, 0.012f), new((f - 2) * 0.026f, 0.085f - Mathf.Abs(f - 2) * 0.012f, 0f), WarrenLook.Cairn, rot: new(0f, 0f, -(f - 2) * 0.16f)); });
        }
        foreach (float z in new[] { 9f, 18f, 27f }) { var at = b.At + new Vector3(0.55f, 0.02f, z); WarrenLook.DeepCairn(m, at, 0.22f); LampLight(at + new Vector3(-0.35f, 0.65f, 0f), 5.5f, 0.8f); }
        Put(m, "Crawl");
        var link = new Mason(632); WarrenLook.Tunnel(link, _solid, WarrenLook.Line(end + Vector3.Back * 0.02f, Room("draw_r3").At, 1f), 1f, 2.2f, 0f, 0f); link.Frame(end + Vector3.Back * 0.05f, 0f, () => WarrenLook.RootArch(link, 1.5f, CrawlHigh, 0.14f)); link.Frame(end, 0f, () => Rim(link, 1f, 2.2f, 0.74f, CrawlHigh)); Put(link, "CrawlEnd");
    }
    public const float CrawlHigh = 1.4f;   // PROTOTYPE m: a crouched body passes, a standing one does not
    /// <summary>An earth face round a small way in the end of a bigger one.</summary>
    void Rim(Mason m, float w, float h, float hole, float holeH)
    {
        void Bit(float x0, float x1, float y0, float y1) { m.Quad(new(x0, y0, 0f), new(x1, y0, 0f), new(x1, y1, 0f), new(x0, y1, 0f), WarrenLook.Earth, Pat.Earth, 0.7f, 0.5f); foreach (var v in new Vector3[] { new(x0, y0, 0f), new(x1, y0, 0f), new(x1, y1, 0f), new(x0, y0, 0f), new(x1, y1, 0f), new(x0, y1, 0f) }) _solid.Add(m.At * v); }
        Bit(-w - 0.2f, -hole, -0.1f, h + 0.2f); Bit(hole, w + 0.2f, -0.1f, h + 0.2f); Bit(-hole, hole, holeH - 0.05f, h + 0.2f);
    }

    void PlaceFork()
    {
        var r = Room("draw_r3"); var m = In("draw_r3", 641);
        WarrenLook.Shell(m, _solid, new(r.W, r.H + 0.6f, r.L), 2.2f, 0.5f, new WarrenLook.Hole[] { new(0, 0f, 0f, 2f, 2.2f), new(1, 0f, 0f, 2f, 2.2f), new(1, -4.4f, 0f, 2f, 2.2f) });
        WarrenLook.Ground(m, -7f, 7f, 0f, r.L, new Vector2[] { new(-4.4f, 12), new(-3.6f, 7), new(-1.6f, 3.4f), new(0, 0), new(1.6f, 3.4f), new(2.2f, 7), new(0, 12) }, 0.8f);
        m.Frame(new Vector3(0f, 0f, 0.1f), 0f, () => WarrenLook.RootArch(m, 2f, 2.2f)); m.Frame(new Vector3(0f, 0f, r.L - 0.1f), 0f, () => WarrenLook.RootArch(m, 2f, 2.2f)); m.Frame(new Vector3(-4.4f, 0f, r.L - 0.1f), 0f, () => WarrenLook.RootArch(m, 2f, 2.2f));
        // the left way: a few metres of it, bending out of sight
        WarrenLook.Tunnel(m, _solid, new Vector3[] { new(-4.4f, 0f, r.L - 0.05f), new(-4.5f, 0f, r.L + 1.2f), new(-5.1f, 0f, r.L + 2.4f), new(-6.2f, 0f, r.L + 3.4f), new(-7.5f, 0f, r.L + 3.9f) }, 1f, 2.2f, 0.15f, 0f);
        m.Box(new(0.3f, 2.6f, 2.6f), new(-7.6f, 1.2f, r.L + 3.9f), WarrenLook.EarthDark.Darkened(0.5f), Pat.Earth);
        // the great root that parts the ways
        for (int i = 0; i < 9; i++) { float z = 7.3f + i * 0.58f; WarrenLook.RootFall(m, new(-1.9f + m.R(-0.5f, 0.5f), r.H + 0.7f, z + m.R(-0.3f, 0.3f)), new(-1.9f + m.R(-0.75f, 0.75f), -0.2f, z), m.R(0.3f, 0.5f), 5); }
        m.Frame(new Vector3(-1.9f, r.H * 0.5f, 9.75f), 0f, () => WarrenLook.Slab(m, new(1.7f, r.H + 1.4f, 5f), WarrenLook.Earth));
        foreach (var (x, z, s, lit) in new[] { (-5.8f, 1.6f, 0.9f, true), (5.7f, 1.8f, 0.9f, true), (5.9f, 9.8f, 1f, true), (-6f, 9.4f, 0.8f, true), (6.1f, 6f, 0.6f, false) }) { WarrenLook.DeepCairn(m, new(x, 0f, z), s, lit); if (lit) LampLight(r.At + new Vector3(x * 0.86f, 1.7f, z), 7.5f, 1.05f); }
        foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 4; i++) WarrenLook.RootFall(m, new(s * m.R(3f, 5f), r.H + 0.5f, 2f + i * 2.6f), new(s * 6.7f, -0.1f, 2.3f + i * 2.6f), m.R(0.1f, 0.2f));
        WarrenLook.Rootlets(m, new(1.5f, r.H + 0.3f, 5f), 4f, 26, 1.1f);
        if (!HasGuide) m.Frame(new Vector3(0f, 0f, 6f), Mathf.Pi, () => WarrenLook.StoneListener(m));
        else { m.Drum(0.62f, 0.55f, 0.28f, new(0f, 0f, 6f), WarrenLook.Timber, Pat.Planks, 9); m.Drum(0.5f, 0.46f, 0.1f, new(0f, 0.28f, 6f), WarrenLook.RootDeep, Pat.Thatch, 9); }
        Put(m, "Fork");
        if (HasGuide) Person("Listener", r.At + new Vector3(0f, 0.38f, 6f), Mathf.Pi, 31);
        var link = new Mason(642); WarrenLook.Tunnel(link, _solid, WarrenLook.Line(r.At + new Vector3(0f, 0f, r.L), Room("draw_r4").At, 0.9f), 1f, 2.2f, 0.1f, 0f); Put(link, "ForkOn");
    }

    readonly List<Node3D> _people = new();
    Node3D Person(string name, Vector3 at, float yaw, int seed, Node3D under = null)
    {
        for (int i = 0; i < 24; i++) { var who = Remiris.Characters.CrowdLooks.For("warrenkin", "outskirts", seed); if (who.Woman && who.Old == (name == "LastListener")) break; seed++; }
        var b = LivingBodies.Folk("warrenkin", "outskirts", seed); if (b == null) return null;
        b.Name = name; if (name is "Listener" or "LastListener") b.SetMeta("living_idle", "HR_loco_crouch");   // low on her seat, listening
        (under ?? Place).AddChild(b); b.Position = at; b.Rotation = new Vector3(0f, yaw, 0f); LivingBodies.Play(b, "idle"); ProxyArt.Mark(b); _people.Add(b); return b;
    }

    void PlaceHall()
    {
        var r = Room("draw_r4"); float s = r.W, h = s * 0.5f;
        _turnLook = new Node3D { Name = "BentHallLook", Position = r.At + new Vector3(0f, h, h) }; Place.AddChild(_turnLook);
        // five faces, each its own ground: beaten earth, roots, a hung floor of stone, the Corps' planks, and the far wall's hatch
        var m = new Mason(651) { At = new Transform3D(Basis.Identity, new Vector3(0f, -h, -h)) };
        Color Skin(Vector3 p) => p.Y > s - 0.3f ? WarrenLook.StoneDark : p.X < -h + 0.3f ? WarrenLook.Timber.Lerp(WarrenLook.Earth, 0.35f) : p.X > h - 0.3f ? WarrenLook.RootDeep.Lerp(WarrenLook.Earth, 0.5f) : WarrenLook.Earth.Lerp(WarrenLook.EarthPale, 0.3f);
        WarrenLook.Shell(m, null, new(s, s, s), 0.5f, 0.16f, new WarrenLook.Hole[] { new(0, 0f, 0f, 2f, 2.2f) }, 0f, 1.2f, true, Pat.Earth, Skin);
        WarrenLook.Ground(m, -h, h, 0f, s, new Vector2[] { new(0, 0), new(0, 6), new(0, 12) }, 1.2f); m.Frame(new Vector3(0f, 0f, 0.1f), 0f, () => WarrenLook.RootArch(m, 2f, 2.2f));
        for (int i = 0; i < 12; i++) { float z = 0.8f + i * 0.95f; WarrenLook.RootLimb(m, new Vector3[] { new(h - 0.1f, -0.1f, z), new(h - 0.12f, 4f + m.R(-1f, 1f), z + m.R(-0.6f, 0.6f)), new(h - 0.1f, 8f, z + m.R(-0.8f, 0.8f)), new(h - 0.12f, s, z) }, 0.17f, 0.1f, WarrenLook.RootDeep.Darkened(m.R(0f, 0.25f))); }   // east: a mat of roots
        for (int i = 0; i < 10; i++) m.Box(new(0.12f, 1.05f, s - 0.8f), new(-h + 0.12f, 0.7f + i * 1.18f, h), WarrenLook.Timber.Darkened(0.06f * (i % 3)), Pat.Boards);   // west: planks
        for (int i = 0; i < 16; i++) m.Box(new(2.6f, 0.1f, 2.6f), new(-4.4f + i % 4 * 2.93f, s - 0.1f, 1.6f + i / 4 * 2.93f), WarrenLook.StoneDark.Lightened(m.R(0f, 0.12f)), Pat.Flags);   // the roof is paved
        foreach (float x in new[] { -1f, 1f }) foreach (float y in new[] { 3f, 9f }) { WarrenLook.Bracket(m, new(x * 4.6f, y, 0.15f), 0f); WarrenLook.Bracket(m, new(x * 4.6f, y, s - 0.15f), Mathf.Pi); }
        m.Frame(new Vector3(0f, h, s - 0.05f), Mathf.Pi, () => WarrenLook.Hatch(m, 2.1f));
        Put(m, "Hall", _turnLook);
        foreach (var (face, local) in FaceLocal)
        {   // the face that is ready to be a floor shows it: chevrons running out from its middle
            var k = new Mason(655); var back = -local.Normalized(); var basis = Mathf.Abs(back.Y) > 0.9f ? new Basis(Vector3.Right, Mathf.Pi * 0.5f) : Basis.LookingAt(local.Normalized(), Vector3.Up);
            k.At = new Transform3D(basis, local + back * (face == "far" ? 0.42f : 0.34f)); for (int i = 0; i < 4; i++) { float a = Mathf.Tau * i / 4f + Mathf.Pi * 0.25f; var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); foreach (float o in new[] { 1.1f, 2.2f }) WarrenLook.Chevron(k, new(way.X * (face == "far" ? o + 1.5f : o), way.Y * (face == "far" ? o + 1.5f : o), 0f), -way, 0.95f, WarrenLook.PullPale); }
            var n = new Node3D { Name = "Mark_" + face, Visible = face == FaceOrder[1] }; _turnLook.AddChild(n); Put(k, "Look", n); _faceMarks[face] = n;
        }
        var plug = new Mason(656); plug.Frame(new Vector3(0f, -h + 1.1f, -h + 0.05f), 0f, () => { plug.Box(new(2.3f, 2.4f, 0.12f), Vector3.Zero, WarrenLook.EarthDark, Pat.Earth); for (int i = 0; i < 7; i++) WarrenLook.RootFall(plug, new(-1f + i * 0.33f, 1.2f, 0.12f), new(-1f + i * 0.33f, -1.1f, 0.12f), 0.12f, 4); });
        _entryPlug = new Node3D { Name = "EntryShut", Visible = false }; _turnLook.AddChild(_entryPlug); Put(plug, "Look", _entryPlug);
        foreach (var (st, i) in _stones.Select((x, i) => (x, i))) { var k = new Mason(660 + i); k.Ball(new(0.36f, 0.28f, 0.33f), Vector3.Zero, WarrenLook.StoneDark, Pat.Earth, sides: 7, rings: 4, rough: 0.14f); Put(k, "Look", st); }
        foreach (float x in new[] { -3.4f, 3.4f }) LampLight(r.At + new Vector3(x, 4f, h), 12f, 1.25f);
        // out through the hatch: the way on, with the hatch shut behind
        var link = new Mason(657); var from = r.At + new Vector3(0f, Level.ExitY("draw_r4"), r.L); WarrenLook.Tunnel(link, _solid, WarrenLook.Line(from + Vector3.Back * 0.2f, Room("draw_r5").At, 0.9f), 1f, 2.2f, 0.1f, 0f); link.Frame(from + new Vector3(0f, 1.05f, 0.2f), 0f, () => WarrenLook.Hatch(link, 1.2f)); Put(link, "HallOn");
        Block("HatchShut", Level.ToGlobal(from + new Vector3(0f, 0f, 0.15f)), new Vector3(2.4f, 2.4f, 0.3f), Dead).Visible = false; LampLight(from + new Vector3(0f, 1.8f, 1f), 4f, 0.7f);
    }
    void LookTurn(float deg)
    {
        foreach (var (f, n) in _faceMarks) n.Visible = Face + 1 < FaceOrder.Length && FaceOrder[Face + 1] == f;
        if (_turnLook == null) return;
        if (_entryPlug != null) _entryPlug.Visible = true;
        _turnAt = _turnLook.Rotation.Z; float to = Mathf.DegToRad(deg); while (to > _turnAt + 0.01f) to -= Mathf.Tau;   // it always rolls the same way
        _turnTo = to; _turnT = 0f;
    }

    void PlaceDark()
    {
        var r = Room("draw_r5"); const float step = 0.8f; int n = Mathf.RoundToInt(r.L / step);
        var way = Enumerable.Range(0, n + 1).Select(i => new Vector3(Wind(i * step), 0f, i * step)).ToList();
        int Pit(int i) { float z = (i + 0.5f) * step; foreach (var (pz, s) in Pits) if (Mathf.Abs(z - pz) < 0.85f) return s; return 0; }
        var m = In("draw_r5", 671); WarrenLook.Tunnel(m, _solid, way, 1.5f, 2.9f, 0.3f, 4.5f, Pit);
        for (int i = 0; i < Pits.Length; i++)
        {
            var (z, s) = Pits[i]; float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f;
            for (int k = 0; k < n; k++) if (Pit(k) != 0 && Mathf.Abs((k + 0.5f) * step - z) < 0.85f) { foreach (int e in new[] { k, k + 1 }) { x0 = Mathf.Min(x0, way[e].X + (s > 0 ? 0.1f : -1.5f)); x1 = Mathf.Max(x1, way[e].X + (s > 0 ? 1.5f : -0.1f)); } z0 = Mathf.Min(z0, k * step); z1 = Mathf.Max(z1, (k + 1) * step); }
            // dug sides, soft spoil at the bottom, a ladder
            var c = new Vector3[] { new(x0, 0f, z0), new(x1, 0f, z0), new(x1, 0f, z1), new(x0, 0f, z1) };
            for (int k = 0; k < 4; k++) { var a = c[k]; var b = c[(k + 1) % 4]; var d = Vector3.Down * PitDepth; m.Quad(a + d, b + d, b, a, WarrenLook.Earth, Pat.Earth, 0.5f, 0.9f); foreach (var v in new[] { b + d, a + d, a, b + d, a, b }) _solid.Add(m.At * v); }
            var mid = new Vector3((x0 + x1) * 0.5f, -PitDepth, (z0 + z1) * 0.5f); foreach (var v in new Vector3[] { new(x0, -PitDepth, z0), new(x1, -PitDepth, z0), new(x1, -PitDepth, z1), new(x0, -PitDepth, z0), new(x1, -PitDepth, z1), new(x0, -PitDepth, z1) }) _solid.Add(m.At * v);
            m.Quad(new(x0, -PitDepth, z1), new(x1, -PitDepth, z1), new(x1, -PitDepth, z0), new(x0, -PitDepth, z0), WarrenLook.EarthDark, Pat.Earth);
            m.Ball(new(0.7f, 0.35f, 0.8f), mid, WarrenLook.EarthPale, Pat.Earth, sides: 8, rings: 4, rough: 0.1f);
            foreach (float q in new[] { -0.2f, 0.2f }) m.Limb(new Vector3[] { new(s > 0 ? x0 + 0.12f : x1 - 0.12f, -PitDepth, z + q), new(s > 0 ? x0 + 0.05f : x1 - 0.05f, 0.7f, z + q) }, 0.035f, 0.03f, WarrenLook.Timber, Pat.Planks, 4);
            for (int q = 0; q < 9; q++) m.Box(new(0.05f, 0.05f, 0.44f), new(s > 0 ? x0 + 0.1f : x1 - 0.1f, -PitDepth + 0.3f + q * 0.38f, z), WarrenLook.Timber, Pat.Planks);
            WarrenLook.Rubble(m, new(mid.X, 0f, z1 + 0.5f), 0.3f, 3, WarrenLook.EarthPale);
        }
        Put(m, "TheDark");
        var link = new Mason(672); WarrenLook.Tunnel(link, _solid, WarrenLook.Line(r.At + new Vector3(0f, 0f, r.L), Room("draw_r6").At, 0.9f), 1f, 2.2f, 0.1f, 0f); foreach (float z in new[] { 0f, r.L }) link.Frame(r.At + new Vector3(0f, 0f, z), 0f, () => Rim(link, 1.5f, 2.9f, 0.98f, 2.15f)); Put(link, "DarkEnds");
        // her footfalls, or the drips: rings of light that spread on the floor
        var ring = new TorusMesh { InnerRadius = 0.86f, OuterRadius = 1f, Rings = 28, RingSegments = 4 };
        for (int i = 0; i < 6; i++)
        {
            var mat = new StandardMaterial3D { AlbedoColor = HasGuide ? WarrenLook.Foot : WarrenLook.Drip, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = false };
            var o = new MeshInstance3D { Name = $"Footfall_{i}", Mesh = ring, MaterialOverride = mat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; Place.AddChild(o); _rings.Add((o, 99f, 1f));
        }
        if (HasGuide && Listener != null) { _listenerBody = Person("ListenerGuide", Vector3.Zero, 0f, 31, Listener); _stepAt = Listener.GlobalPosition; }
    }
    /// <summary>How many footfall or drip rings show now (tests).</summary>
    public int RingsShown => _rings.Count(r => r.m.Visible);
    void Ring(Vector3 world, float life)
    {
        int i = 0; for (int k = 1; k < _rings.Count; k++) if (_rings[k].age - _rings[k].life > _rings[i].age - _rings[i].life) i = k;
        var (m, _, _) = _rings[i]; m.GlobalPosition = world + Vector3.Up * 0.05f; m.Visible = true; _rings[i] = (m, 0f, life);
    }
    void LookDark(float d)
    {
        if (_rings.Count == 0) return;
        var r = Room("draw_r5"); bool here = InRoom("draw_r5", PlayerAt, -4f, 4f);
        if (HasGuide && Listener != null)
        {
            var went = Listener.GlobalPosition - _stepAt; bool walks = went.Length() > 0.02f && _listenerBody != null;
            if (went.Length() > 0.75f || here && (_dripT += d) > 1.6f) { if (went.Length() > 0.1f && _listenerBody != null) { var way = Level.GlobalBasis.Inverse() * went; _listenerBody.Rotation = new Vector3(0f, Mathf.Atan2(way.X, way.Z), 0f); } _stepAt = Listener.GlobalPosition; _dripT = 0f; if (here) Ring(_stepAt, 1.5f); }
            if (_listenerBody != null && here) LivingBodies.Play(_listenerBody, walks ? "walk" : "idle");
        }
        else if (here && (_dripT += d) > 0.6f)
        {   // drips fall on the safe side, one after another, the way on
            _dripT = 0f; float z0 = (Level.ToLocal(PlayerAt) - r.At).Z; _dripNo = (_dripNo + 1) % 4; float z = Mathf.Min(r.L - 0.5f, z0 + 1.5f + _dripNo * 2.2f); Ring(At("draw_r5", new Vector3(SafeX(z), 0f, z)), 1.9f);
        }
        for (int i = 0; i < _rings.Count; i++)
        {
            var (m, age, life) = _rings[i]; if (!m.Visible) continue; age += d; float t = age / life; if (t >= 1f) m.Visible = false;
            m.Scale = new Vector3(0.15f + t * 0.95f, 1f, 0.15f + t * 0.95f); ((StandardMaterial3D)m.MaterialOverride).AlbedoColor = (HasGuide ? WarrenLook.Foot : WarrenLook.Drip) with { A = 0.85f * (1f - t) }; _rings[i] = (m, age, life);
        }
    }
    /// <summary>Where she walks at z: the middle, and past a drop its safe side.</summary>
    public static float SafeX(float z)
    {
        float x = Wind(z); foreach (var (pz, s) in Pits) x -= s * 0.62f * Mathf.SmoothStep(3.2f, 1.3f, Mathf.Abs(z - pz)); return x;
    }

    void PlaceWeight()
    {
        var r = Room("draw_r6"); var m = In("draw_r6", 681); float up = Level.ExitY("draw_r6");
        WarrenLook.Shell(m, _solid, new(r.W, up + 4.2f, r.L), 2.4f, 0.6f, new WarrenLook.Hole[] { new(0, 0f, 0f, 2f, 2.2f), new(1, 0f, up, 2f, 2.2f) }, 0f, 1.35f);
        WarrenLook.Ground(m, -8f, 8f, 0f, r.L, new Vector2[] { new(0, 0), new(-2, 4), new(-4, 5) }, 1f); m.Frame(new Vector3(0f, 0f, 0.1f), 0f, () => WarrenLook.RootArch(m, 2f, 2.2f)); m.Frame(new Vector3(0f, up, r.L - 0.1f), 0f, () => WarrenLook.RootArch(m, 2f, 2.2f));
        // the shelf under the way out, held up by roots
        m.Box(new(r.W - 0.6f, 0.5f, 2.5f), new(0f, up - 0.24f, r.L - 1.25f), WarrenLook.EarthPale, Pat.Earth, 0.5f, 1f); for (int i = 0; i < 9; i++) { float x = -7f + i * 1.75f; WarrenLook.RootFall(m, new(x, up - 0.2f, r.L - 0.4f), new(x + m.R(-0.8f, 0.8f), up - m.R(3f, 7f), r.L - 0.2f), 0.2f); }
        foreach (var (x, z, s) in new[] { (-6.6f, 1.6f, 1f), (6.6f, 1.6f, 1f), (6.9f, 11f, 1.2f) }) { WarrenLook.DeepCairn(m, new(x, 0f, z), s); LampLight(r.At + new Vector3(x * 0.85f, 2.4f, z + 0.6f), 12f, 1.35f); }
        foreach (float s in new[] { -1f, 1f }) { WarrenLook.DeepCairn(m, new(s * 2.1f, up, r.L - 0.9f), 0.6f); WarrenLook.Rubble(m, new(s * 6f, 0f, 14f), 1.2f, 8, WarrenLook.StoneDark); for (int i = 0; i < 4; i++) WarrenLook.RootFall(m, new(s * m.R(4f, 6f), up + 4f, 2f + i * 3.4f), new(s * 7.7f, m.R(-0.1f, 5f), 2.5f + i * 3.3f), m.R(0.15f, 0.3f), 8); }
        LampLight(r.At + new Vector3(0f, up + 1.6f, r.L - 2f), 11f, 1.4f); WarrenLook.Rootlets(m, new(0f, up + 3.8f, 7f), 5.5f, 34, 2.2f);
        Put(m, "Weight");
        foreach (var (st, i) in _stair.Select((x, i) => (x, i))) { var k = new Mason(700 + i); WarrenLook.Slab(k, st.Size, WarrenLook.StoneDark.Lerp(WarrenLook.EarthPale, 0.25f)); Undrawn(st); var o = new Node3D { Name = "StoneLook" }; st.AddChild(o); Put(k, "Look", o); }
        { var k = new Mason(710); WarrenLook.Slab(k, new(3f, 2.5f, 3f), WarrenLook.StoneDark); foreach (float a in new[] { 0f, 1f, 2f, 3f }) k.Frame(Vector3.Zero, a * Mathf.Pi * 0.5f, () => k.Seam(new(-0.9f, 0.1f, 1.56f), new(0.9f, 0.35f, 1.56f), Vector3.Back, 0.1f, WarrenLook.Pull)); var o = new Node3D { Name = "GreatLook" }; _great.AddChild(o); Put(k, "Look", o); }
        var link = new Mason(682); var from = r.At + new Vector3(0f, up, r.L); WarrenLook.Tunnel(link, _solid, WarrenLook.Line(from, Level.Data.Keeper.At + new Vector3(0f, 0f, 1.7f), 0.95f), 1f, 2.2f, 0.1f, 3f); Put(link, "WeightOn"); LampLight(from + new Vector3(0f, 1.7f, 2f), 5f, 0.7f);
    }
    /// <summary>A stone that has just moved: its look comes after it.</summary>
    void Fly(Node3D body, Vector3 was, string look)
    {
        if (body.GetNodeOrNull<Node3D>(look) is not { } n) return;
        n.GlobalPosition = was; _flying.Add((n, n.Position, 0f));
    }
    void UpperStones(IEnumerable<CsgBox3D> steps)
    {
        if (Place == null) return;
        int i = 0; foreach (var st in steps) { PlazaDress.Hide(st); var k = new Mason(720 + i++); WarrenLook.Slab(k, st.Size, WarrenLook.StoneDark); var o = new Node3D { Name = "StoneLook" }; st.AddChild(o); Put(k, "Look", o); Fly(st, st.GlobalPosition + Vector3.Down * (st.GlobalPosition.Y - At("draw_r6", Vector3.Zero).Y + 1f), "StoneLook"); }
    }

    /// <summary>The Keeper's hall and the sides, once they have built their own pieces.</summary>
    void PlaceLate()
    {
        if (_late || Place == null || Level.Arena == null) return;
        _late = true;
        foreach (var c in Level.Arena.GetChildren().OfType<CsgShape3D>()) Undrawn(c);
        if (Level.Data.Keeper is not { } k) return;
        var solid = new List<Vector3>(); float rad = k.Radius; var m = new Mason(741) { At = new Transform3D(Basis.Identity, k.At) };
        WarrenLook.Shell(m, solid, new(rad * 2f, k.H + 0.8f, rad * 2f), rad, 0.5f, new WarrenLook.Hole[] { new(0, 0f, 0f, 2.6f, 2.6f) }, 0f, 1.25f);
        WarrenLook.Ground(m, -rad, rad, 0f, rad * 2f, new Vector2[] { new(0, 0), new(0, 6) }, 1.4f, skip: p => p.DistanceTo(new(0f, rad)) > rad + 0.4f); m.Frame(new Vector3(0f, 0f, 0.3f), 0f, () => WarrenLook.RootArch(m, 2.4f, 2.4f));
        for (int i = 0; i < 11; i++)
        {   // the ring of cairns, open toward the way in
            float a = Mathf.Lerp(0.32f, Mathf.Tau - 0.32f, i / 10f) + Mathf.Pi; var at = new Vector3(Mathf.Sin(a) * 7.6f, 0f, rad + Mathf.Cos(a) * 7.6f); WarrenLook.DeepCairn(m, at, i % 2 == 0 ? 0.95f : 0.7f);
            var rib = new List<Vector3>(); float rise = (k.H + 0.8f) * 0.5f; foreach (float th in new[] { 84f, 62f, 40f, 18f, 0f, -1f, -2f }) { float t = Mathf.DegToRad(Mathf.Max(0f, th)), rr = (rad - 0.35f) * Mathf.Cos(t) + m.R(-0.12f, 0.12f), aa = a + m.R(-0.06f, 0.06f); rib.Add(new(Mathf.Sin(aa) * rr, th < 0f ? rise * (1f + th * 0.52f) : rise + (rise - 0.25f) * Mathf.Sin(t), rad + Mathf.Cos(aa) * rr)); }
            WarrenLook.RootLimb(m, rib, 0.1f, m.R(0.22f, 0.36f), WarrenLook.RootDeep.Darkened(m.R(0f, 0.25f)));   // ribs of the dome
        }
        WarrenLook.Rootlets(m, new(0f, k.H + 0.6f, rad), 4f, 30, 1.5f);
        if (k.Objects.FirstOrDefault(o => o.Kind == "npc_seat") is { } seat) { m.Frame(seat.Pos + new Vector3(0f, 0f, 0.95f), 0f, () => WarrenLook.ListenersSeat(m)); m.Drum(0.34f, 0.3f, 0.42f, seat.Pos, WarrenLook.Timber, Pat.Planks, 8); Person("LastListener", k.At + seat.Pos + new Vector3(0f, 0.48f, 0.95f), Mathf.Pi, 77); }
        if (k.Objects.FirstOrDefault(o => o.Kind == "grammar_page") is { } page) m.Frame(page.Pos + new Vector3(-0.8f, 0f, 1.4f), Mathf.Pi * 0.42f, () => WarrenLook.RollBoard(m));
        if (Level.Sides is DrawSides s)
        {
            m.Frame(Level.ToLocal(s.StepStone) - k.At, 0f, () => WarrenLook.WellMouth(m, 1.15f)); WellPlace(s);
            var gate = new Mason(742); gate.Frame(Level.ToLocal(s.TrialStone), 0f, () => WarrenLook.OathStone(gate)); Put(gate, "TrialStoneLook");
        }
        Put(m, "ListeningChamber"); Body("ChamberEarth", solid);
        foreach (var at in new Vector3[] { new(-5f, 2f, 6f), new(5f, 2f, 7f), new(0f, 2.4f, 14f) }) LampLight(k.At + at, 9.5f, 1.15f);
    }
    void WellPlace(DrawSides s)
    {
        foreach (var c in s.GetChildren().OfType<CsgShape3D>()) Undrawn(c);
        var solid = new List<Vector3>(); var m = new Mason(751) { At = new Transform3D(Basis.Identity, Level.ToLocal(s.WellFloor)) }; float r = LevelTuning.WellRadius, deep = LevelTuning.WellDepth;
        WarrenLook.Well(m, solid, r, deep); m.Frame(new Vector3(0f, deep - 0.25f, r - 1.5f), 0f, () => WarrenLook.Slab(m, new(3.2f, 0.55f, 3.2f), WarrenLook.White, Pat.Plain)); Put(m, "ThroneWell"); Body("WellStoneBody", solid);
        if (s.ThroneBox is { } t) { var k = new Mason(752); WarrenLook.Throne(k); var o = Put(k, "ThroneLook", t); o.Position = Vector3.Down * t.Size.Y * 0.5f; }
        var foot = Level.ToLocal(s.WellFloor); var cold = new Color("#C9D6F2"); foreach (var (y, reach, e) in new[] { (4f, 12f, 0.9f), (deep - 1f, 16f, 1.8f), (deep * 0.5f, 18f, 0.8f) }) { var l = LampLight(foot + new Vector3(0f, y, 0f), reach, e, cold); l.DistanceFadeBegin = 90f; }
        s.RubbleLaid = boxes => { var k = new Mason(753) { At = Transform3D.Identity }; foreach (var b in boxes) { PlazaDress.Hide(b); k.Frame(new Transform3D(new Basis(Vector3.Up, k.R(-0.3f, 0.3f)), Level.ToLocal(b.GlobalPosition)), () => k.Box(b.Size * new Vector3(1.02f, 1f, 1.02f), Vector3.Zero, WarrenLook.White.Darkened(k.R(0.05f, 0.25f)), Pat.Plain, 0.8f, 1f)); } Put(k, "ThroneStair"); };
    }

    void PlaceStep(float d)
    {
        if (Place == null) return;
        PlaceLate(); LookFall(d); LookDark(d);
        if (_turnT < 1f && _turnLook != null) { _turnT = Mathf.Min(1f, _turnT + d / TurnSeconds); _turnLook.Rotation = new Vector3(0f, 0f, Mathf.Lerp(_turnAt, _turnTo, Mathf.SmoothStep(0f, 1f, _turnT))); }
        for (int i = _flying.Count - 1; i >= 0; i--)
        {
            var (n, from, t) = _flying[i]; if (!IsInstanceValid(n)) { _flying.RemoveAt(i); continue; }
            t = Mathf.Min(1f, t + d / FlySeconds); n.Position = from.Lerp(Vector3.Zero, Mathf.SmoothStep(0f, 1f, t)) + Vector3.Up * Mathf.Sin(t * Mathf.Pi) * 0.8f; if (t >= 1f) _flying.RemoveAt(i); else _flying[i] = (n, from, t);
        }
        // the Dark is dark: the walls' own faint light goes with the lamps
        if (Dark == null) return;
        float want = InRoom("draw_r5", PlayerAt, -4f, 4f) ? 0.11f : 0.4f; _ambient = Mathf.MoveToward(_ambient, want, d * 0.4f); Dark.Ambient(_ambient);   // PROTOTYPE
    }
}
