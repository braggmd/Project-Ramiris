using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: the outskirts road, where Overtime is ridden (quest q_main_sc_4_07, encounter enc_4_07). Canon
/// (World Frame III item 25): with every other priest dead, Cassius does his killing by hand out where death counts, and the player races the hover bike to
/// stop it. Three farms along one road at night. He kneels at each in turn; a house has six lit windows, and they go dark one after another.
///
/// The firm rules:
///   The road     is the fastest ground there is. Field and plough hold the bike back. Low walls can be jumped (the keel's kick), high ones can't.
///   The river    the bike skims it like glass. Skirlers won't go into water: they run round by the bridge. Freeze it and they come across, and lose their feet.
///   The pack     is faster than the bike in a field and slower than the bike on the road. One that draws level crouches before it springs. Brake, and it goes past
///                in front of you; lean on it while it crouches, and it goes down; a kick of the keel goes over it.
///   The Binders  fly ahead and spin one line across half of the road. A line holds the keel; it can be jumped or ridden round, and the Binder can be shot down.
///   Cassius      kneeling, his ward fills by itself. The bike at speed breaks it in one blow; powers and a blade wear it down, and then he answers whoever stands near.
/// How a clever player uses it: at the second farm the wagons are drawn up against the road, so come round by the open side or over the low cart; at the village
/// six thralls stand round him, and they'll follow a bike that goes by close, which leaves him with nobody in front of him.
/// The three farms never cost a defeat: when the last window goes, the story asks whether to ride that stretch again (Oriid card 12/13).
/// A pocket place (Story/CampaignOvertime.cs). Local axes: the gate at z 0, the road runs to -z. Numbers: Constants Ot*. Tests: tag overtime.</summary>
public partial class OutskirtsRace : Node3D
{
    public sealed class Farm { public int No; public float S, From; public Vector3 At, House; public string Fate = ""; public readonly List<MeshInstance3D> Windows = new(); public MeshInstance3D Grey; public OmniLight3D Glow; public Node3D Folk; }
    public sealed class Runner { public EnemyAI E; public int Leg; public float Side, Tell, Air, Rest, Down; public bool Loose, Lost, Awake; public Vector3 From, To, Wait; public Label3D Mark; }
    public sealed class Flyer { public EnemyAI E; public int Leg; public float Rest; public bool Loose; }
    public sealed class Strand { public Node3D N; public Vector3 At; public float X0, X1, Left; }

    public const float End = 1500f, RiverS = 640f, RiverHalf = 9f, RoadHalf = 4.2f;
    public static readonly float[] FarmS = { 430f, 930f, 1420f };
    public static readonly Vector3 RhenAt = new(3.4f, 0f, -3f), BikeAt = new(0f, 0f, -4.5f), StartAt = new(1.6f, 0f, 1.5f);

    public HoverBike Bike { get; private set; }
    public readonly List<Farm> Farms = new();
    public readonly List<Runner> Pack = new();
    public readonly List<Flyer> Flyers = new();
    public readonly List<Strand> Strands = new();
    public readonly List<EnemyAI> Ring = new();
    public readonly List<(Vector3 at, float r)> InTheWay = new();   // what stands on the road (the fight bot reads it)
    public EnemyAI Cassius { get; private set; }
    public int Leg { get; private set; }                          // 0..2, 3: done
    public float Left { get; private set; }                       // s until the last window goes
    public float Ward { get; private set; } = 1f;
    public bool Live { get; private set; }
    public bool Lapsed { get; private set; }                      // the last window is about to go: the story asks
    public bool Done => Leg >= FarmS.Length;
    public int Saved => Farms.Count(f => f.Fate == "saved");
    public bool Frozen => _ice > 0f;
    public float Thrust => _thrust;                                // s until his step along the line (the fight bot reads it)
    public int Springs { get; private set; }
    public int Caught { get; private set; }
    public int Dodged { get; private set; }
    public int Shed { get; private set; }                         // knocked down from the saddle
    public int Outrun { get; private set; }
    public int Snags { get; private set; }
    public int Spun { get; private set; }
    public int Ridden { get; private set; }                       // farms where the bike broke his ward
    public float Seconds { get; private set; }
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    /// <summary>He was stopped (true) or a farm was let go (false).</summary>
    public Action<int, bool> Resolved;
    public bool DebugUse;

    PlayerController _p; bool _hooked, _useWas, _rode; float _ice, _ahead, _fold, _thrust, _thrustRest, _rhenS; Vector3 _thrustDir; Node3D _iceLook, _thrustLook, _rhen, _wardLook, _cassLook; AnimationPlayer _cassAnim; string _cassClip = ""; readonly HashSet<string> _told = new(); readonly List<(MeshInstance3D m, float s)> _far = new(); readonly List<Node3D> _legs = new();
    float LegTime(int leg) => Constants.OtTime[Mathf.Clamp(leg, 0, 2)];
    public int WindowsLit => Mathf.Clamp(Mathf.CeilToInt(Left / LegTime(Leg) * 6f), 0, 6);

    public static OutskirtsRace Raise(Node parent, Vector3 at, PlayerController p) { var r = new OutskirtsRace { Name = "OutskirtsRace", _p = p }; parent.AddChild(r); r.GlobalPosition = at; r.Build(); return r; }
    public Vector3 W(Vector3 l) => ToGlobal(l);
    public Vector3 L(Node3D n) => ToLocal(n.GlobalPosition);
    Vector3 Me => L(_p);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    void Once(string line) { if (_told.Add(line)) Tell?.Invoke(line); }
    public Farm Here => Leg < Farms.Count ? Farms[Leg] : null;

    // ------------------------------------------------------------------ the shape of the road
    static float Soft(float a, float b, float s) { float t = Mathf.Clamp((s - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
    /// <summary>How far to the right the way across is at the river: the bridge.</summary>
    public const float BridgeOff = 52f;
    static float Wander(float s) => Soft(30f, 130f, s) * (30f * Mathf.Sin(s / 105f) + 13f * Mathf.Sin(s / 46f + 1f));
    /// <summary>The road's middle at a distance along it. It leaves the straight line to cross the river by its bridge.</summary>
    public static float RoadX(float s) => Mathf.Lerp(Wander(s), Wander(RiverS) + BridgeOff, Soft(540f, 622f, s) * (1f - Soft(658f, 740f, s)));
    /// <summary>The old way, straight through the water.</summary>
    public static float FordX(float s) => Wander(s);
    public static bool InRiver(Vector3 l) => Mathf.Abs(-l.Z - RiverS) < RiverHalf;
    public static bool OnBridge(Vector3 l) => Mathf.Abs(l.X - RoadX(-l.Z)) < 3.6f && Mathf.Abs(-l.Z - RiverS) < RiverHalf + 4f;
    public static bool OnRoad(Vector3 l) => Mathf.Abs(l.X - RoadX(-l.Z)) < RoadHalf + 0.8f || Farmside(l);
    /// <summary>The trodden ground: the lanes to the farms, their yards, the old ford road, the village.</summary>
    static bool Farmside(Vector3 l) { float s = -l.Z; return s is > 520f and < 760f && Mathf.Abs(l.X - FordX(s)) < 3.2f || Yard(0).DistanceTo(l) < 16f || Yard(1).DistanceTo(l) < 19f || Way(LaneOn(0), l) || s > FarmS[2] - 34f && Mathf.Abs(l.X - Yard(2).X) < 26f || Lane(0, l) || Lane(1, l); }
    static bool Lane(int farm, Vector3 l) => Way(LaneOf(farm), l) || farm == 0 && Way(LaneOn(0), l);
    static bool Way((Vector3 a, Vector3 b) way, Vector3 l) { var (a, b) = way; var ab = b - a; float t = Mathf.Clamp((l - a).Dot(ab) / ab.LengthSquared(), 0f, 1f); return Flat(l - (a + ab * t)) < 3.6f; }
    /// <summary>Where a farm's lane leaves the road, and where it comes into the yard.</summary>
    public static (Vector3 from, Vector3 to) LaneOf(int farm) => farm switch { 0 => (Road(FarmS[0] - 62f), Yard(0)), 1 => (Road(FarmS[1] + 22f), Yard(1) + new Vector3(-4f, 0f, -17f)), _ => (Road(FarmS[2] - 60f), Yard(2)) };
    /// <summary>The way on from a farm: the gap in its yard, and where that meets the road again.</summary>
    public static (Vector3 gate, Vector3 road) LaneOn(int farm) { if (farm == 1) { var (r, g) = LaneOf(1); return (g, r); } var on = Road(FarmS[0] + 58f); return (Yard(0) + (on - Yard(0)).Normalized() * 15f, on); }
    public static Vector3 Road(float s) => new(RoadX(s), 0f, -s);
    public static Vector3 Yard(int farm) => farm switch { 0 => Road(FarmS[0]) + new Vector3(36f, 0f, 0f), 1 => Road(FarmS[1]) + new Vector3(-27f, 0f, 0f), _ => Road(FarmS[2]) };
    float Ground(Vector3 world) { var l = ToLocal(world); return InRiver(l) || OnRoad(l) ? Constants.BikeTop : Constants.BikeField; }

    // ------------------------------------------------------------------ building
    StaticBody3D Solid(string name, Vector3 size, Vector3 at, Material m, Vector3 rot = default)
    {
        var b = new StaticBody3D { Name = name, Position = at, RotationDegrees = rot }; AddChild(b); b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } }); if (m != null) b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } }); return b;
    }
    static MeshInstance3D Dress(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }
    static BoxMesh Cube(float x, float y, float z) => new() { Size = new(x, y, z) };
    static CylinderMesh Pole(float r, float h, int n = 8) => new() { TopRadius = r, BottomRadius = r, Height = h, RadialSegments = n };
    static StandardMaterial3D Plain(string c, float rough = 0.95f, float metal = 0f) => new() { AlbedoColor = new Color(c), Roughness = rough, Metallic = metal };
    static StandardMaterial3D Glow(string c, float power, float alpha = 1f) => new() { AlbedoColor = new Color(c) with { A = alpha }, EmissionEnabled = true, Emission = new Color(c), EmissionEnergyMultiplier = power, Transparency = alpha < 1f ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled };
    MultiMeshInstance3D Many(Mesh mesh, Material m, List<Transform3D> at, float seen = 0f)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = at.Count }; for (int i = 0; i < at.Count; i++) mm.SetInstanceTransform(i, at[i]);
        var n = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = seen }; AddChild(n); return n;
    }
    Node3D Piece(string id, Vector3 at, float yaw, float scale = 1f)
    {
        var n = Remiris.Art.ProxyArt.Make($"pieces/{id}.glb"); if (n == null) return null; AddChild(n); n.Position = at; n.RotationDegrees = new(0f, yaw, 0f); n.Scale = Vector3.One * scale; Remiris.Art.ProxyProps.SetState(n, "idle"); return n;
    }
    /// <summary>A strip laid along a line of points (a road, a river).</summary>
    void Ribbon(Func<float, Vector3> mid, float s0, float s1, float half, float y, Material m, float step = 5f)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); st.SetNormal(Vector3.Up); Vector3? la = null, lb = null;
        for (float s = s0; s <= s1 + 0.01f; s += step)
        {
            var c = mid(s); var dir = (mid(s + 1f) - mid(s - 1f)).Normalized(); var side = new Vector3(-dir.Z, 0f, dir.X) * (half + Mathf.Sin(s * 0.7f) * half * 0.06f); var a = c - side + Vector3.Up * y; var b = c + side + Vector3.Up * y;
            if (la is { } pa && lb is { } pb) foreach (var v in new[] { pa, a, pb, pb, a, b }) { st.SetNormal(Vector3.Up); st.AddVertex(v); }
            la = a; lb = b;
        }
        var mat = (StandardMaterial3D)m.Duplicate(); mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled; AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = mat });
    }

    void Build()
    {
        var grass = BreakIn.Rough("#4E5A3A", "#38432C"); var mud = BreakIn.Rough("#7A6A52", "#5A4C3A"); var stone = BreakIn.Rough("#8A867C", "#66625A"); var wood = BreakIn.Rough("#6A5038", "#463424"); var plough = BreakIn.Rough("#54442F", "#3A2F22"); var hay = BreakIn.Rough("#B89A54", "#8A7038");
        var rng = new RandomNumberGenerator { Seed = 407 }; float mid = -End * 0.5f + 40f;
        Solid("Ground", new(420f, 1f, End + 160f), new(0f, -0.5f, mid), grass);
        foreach (float s in new[] { -1f, 1f }) Solid("Edge", new(1f, 12f, End + 160f), new(s * 150f, 6f, mid), null); Solid("Back", new(300f, 12f, 1f), new(0f, 6f, 14f), null); Solid("Far", new(300f, 12f, 1f), new(0f, 6f, -End - 6f), null);
        Ribbon(Road, 0f, End - 30f, RoadHalf, 0.03f, mud); Ribbon(s => new(FordX(s), 0f, -s), 536f, 744f, 2.7f, 0.025f, mud); foreach (int f in new[] { 0, 1 }) { var (a, b) = LaneOf(f); float len = a.DistanceTo(b); Ribbon(s => a.Lerp(b, s / len), 0f, len, 2.9f, 0.02f, mud, 4f); }
        { var a = Yard(0); var b = LaneOn(0).road; float len = a.DistanceTo(b); Ribbon(s => a.Lerp(b, s / len), 0f, len, 2.9f, 0.022f, mud, 4f); }
        foreach (float o in new[] { -1.1f, 1.1f }) Ribbon(s => Road(s) + new Vector3(o, 0f, 0f), 0f, End - 30f, 0.24f, 0.036f, plough);   // the ruts
        // the gate behind, with its lamps
        Solid("Wall", new(60f, 11f, 3f), new(0f, 5.5f, 12f), stone); Dress(this, Cube(7f, 7.4f, 0.4f), new(0f, 3.7f, 10.3f), wood); foreach (float s in new[] { -1f, 1f }) { Solid("Tower", new(6f, 15f, 6f), new(s * 8f, 7.5f, 10f), stone); Lamp(new(s * 4.6f, 2.6f, 6.6f), 14f, stone); }
        // the river, its banks, the bridge
        var water = new StandardMaterial3D { AlbedoColor = new Color("#1E3440") with { A = 0.93f }, Roughness = 0.04f, Metallic = 0.4f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha }; Dress(this, Cube(300f, 0.02f, RiverHalf * 2f), new(0f, 0.045f, -RiverS), water); foreach (float s in new[] { -1f, 1f }) Dress(this, Cube(300f, 0.025f, 2.2f), new(0f, 0.035f, -RiverS + s * (RiverHalf + 0.8f)), plough);
        AddChild(_iceLook = new Node3D { Name = "Ice", Visible = false }); Dress(_iceLook, Cube(300f, 0.03f, RiverHalf * 2f), new(0f, 0.06f, -RiverS), new StandardMaterial3D { AlbedoColor = new Color("#BFD8E4"), Roughness = 0.12f, EmissionEnabled = true, Emission = new Color("#7FA8C0"), EmissionEnergyMultiplier = 0.25f });
        float bx = RoadX(RiverS), bl = RiverHalf * 2f + 5f; Dress(this, Cube(7.4f, 0.1f, bl), new(bx, 0.09f, -RiverS), wood); foreach (float s in new[] { -1f, 1f }) { Solid("Rail", new(0.4f, 1f, bl), new(bx + s * 3.7f, 0.5f, -RiverS), stone); Lamp(new(bx + s * 3.7f, 1.9f, -RiverS + s * bl * 0.5f), 9f, stone); }
        Walls(stone); Growth(rng, wood, hay); OnTheRoad(wood, hay); Homes(stone, wood, rng);
        Bike = HoverBike.Stand(this, W(BikeAt), 0f); Bike.TopSpeed = Ground; Bike.Rammed = Ram; Bike.Bumped = v => { if (_p != null && v > Constants.OtBumpHurts) _p.Health.Damage(Constants.OtBumpHurt, this); };
        Rhen(wood);
        AddChild(new DirectionalLight3D { Name = "MoonLight", RotationDegrees = new(-48f, 34f, 0f), LightColor = new Color("#9FB2DC"), LightEnergy = 0.5f, ShadowEnabled = false });
        AddChild(_thrustLook = new Node3D { Name = "Thrust", Visible = false }); Dress(_thrustLook, Cube(1.1f, 0.04f, Constants.OtThrustLong), new(0f, 0.06f, -Constants.OtThrustLong * 0.5f), Glow("#E04A3A", 1.8f, 0.5f));
        AddChild(_wardLook = new Node3D { Name = "Ward", Visible = false }); for (int i = 0; i < 7; i++) Dress(_wardLook, Cube(0.5f, 1.3f, 0.05f), new Vector3(Mathf.Sin(i * Mathf.Tau / 7f), 0.8f, Mathf.Cos(i * Mathf.Tau / 7f)) * new Vector3(1.2f, 1f, 1.2f), Glow("#8A5AC8", 1.4f, 0.42f), new(0f, i * 360f / 7f, 0f));
    }
    void Lamp(Vector3 at, float reach, Material post) { Dress(this, Pole(0.07f, at.Y), at with { Y = at.Y * 0.5f }, post); Dress(this, Cube(0.24f, 0.34f, 0.24f), at, Glow("#FFCF86", 2.6f)); AddChild(new OmniLight3D { Position = at, LightColor = new Color("#FFC27A"), LightEnergy = 1.7f, OmniRange = reach }); }

    /// <summary>Low field walls along the road, with gaps: the keel's kick clears them. Collision per stretch, one draw for the stones.</summary>
    void Walls(Material stone)
    {
        var at = new List<Transform3D>(); var body = new StaticBody3D { Name = "FieldWalls" }; AddChild(body);
        void Run(Func<float, Vector3> line, float s0, float s1) { for (float s = s0; s < s1; s += 4f) { var a = line(s); var b = line(s + 4f); var t = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(b.X - a.X, b.Z - a.Z)), (a + b) * 0.5f + Vector3.Up * 0.45f); at.Add(t); body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(0.6f, 0.95f, a.DistanceTo(b) + 0.1f) }, Transform = t }); } }
        foreach (var (s0, s1, side) in new[] { (50f, 110f, 1f), (90f, 200f, -1f), (230f, 330f, 1f), (300f, 420f, -1f), (502f, 530f, 1f), (770f, 850f, 1f), (800f, 880f, -1f), (1010f, 1090f, -1f), (1060f, 1180f, 1f), (1220f, 1330f, -1f), (1270f, 1340f, 1f) }) Run(s => Road(s) + new Vector3(side * 7.5f, 0f, 0f), s0, s1);
        Many(Cube(0.6f, 0.9f, 4.1f), stone, at);
    }
    void Growth(RandomNumberGenerator rng, Material wood, Material hay)
    {
        var trunk = new List<Transform3D>(); var crown = new List<Transform3D>(); var tuft = new List<Transform3D>(); var rows = new List<Transform3D>(); var body = new StaticBody3D { Name = "Trees" }; AddChild(body);
        bool Clear(Vector3 v, float m) => Mathf.Abs(v.X - RoadX(-v.Z)) > m && Mathf.Abs(v.X - FordX(-v.Z)) > m && Enumerable.Range(0, 3).All(i => Yard(i).DistanceTo(v) > 30f) && !Lane(0, v) && !Lane(1, v) && Mathf.Abs(-v.Z - RiverS) > RiverHalf + 2f && Mathf.Abs(v.X) < 140f;
        for (int i = 0; i < 260; i++)
        {
            float s = rng.RandfRange(20f, End); var v = Road(s) + new Vector3((i % 2 == 0 ? -1f : 1f) * rng.RandfRange(11f, 95f), 0f, 0f); if (!Clear(v, 10f)) continue; float h = rng.RandfRange(0.8f, 1.5f); trunk.Add(new(Basis.Identity.Scaled(Vector3.One * h), v + Vector3.Up * 1.3f * h));
            for (int k = 0; k < 3; k++) crown.Add(new(Basis.FromEuler(new(0f, k * 2.1f, 0f)).Scaled(new Vector3(1.5f, 1.2f, 1.5f) * h * (1.1f - k * 0.22f)), v + new Vector3(Mathf.Sin(k * 2.4f) * 0.5f, (2.7f + k * 0.85f) * h, Mathf.Cos(k * 2.4f) * 0.5f))); body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.35f * h, Height = 5f }, Position = v + Vector3.Up * 2.5f });
        }
        for (int i = 0; i < 11000; i++) { float s = rng.RandfRange(0f, End); var v = Road(s) + new Vector3((i % 2 == 0 ? -1f : 1f) * (4.6f + rng.Randf() * rng.Randf() * 34f), 0.16f, 0f); if (Clear(v, 4.6f)) tuft.Add(new(Basis.FromEuler(new(0f, rng.Randf() * 6f, 0f)).Scaled(new(1f, rng.RandfRange(0.6f, 1.9f), 1f)), v)); }
        for (int f = 0; f < 9; f++) { float s = 70f + f * 160f, x = (f % 2 == 0 ? 1f : -1f) * 42f; for (int i = 0; i < 16; i++) { var v = Road(s) + new Vector3(x + (i - 8f) * 2.2f, 0.06f, 0f); if (Clear(v, 12f)) rows.Add(new(Basis.Identity, v)); } }
        Many(Pole(0.28f, 2.8f), wood, trunk); Many(new SphereMesh { Radius = 1f, Height = 1.8f, RadialSegments = 8, Rings = 5 }, BreakIn.Rough("#3C4A2E", "#26301E"), crown); Many(new PrismMesh { Size = new(0.09f, 0.32f, 0.05f) }, new StandardMaterial3D { AlbedoColor = new Color("#26331F"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }, tuft); Many(Cube(0.7f, 0.16f, 58f), BreakIn.Rough("#5E4C34", "#40341F"), rows);
        for (int i = 0; i < 14; i++) { float s = 60f + i * 103f, side = i % 2 == 0 ? 1f : -1f; var v = Road(s) + new Vector3(side * rng.RandfRange(13f, 26f), 0f, 0f); if (!Clear(v, 9f)) continue; Dress(this, new SphereMesh { Radius = 1.7f, Height = 4.4f, RadialSegments = 12, Rings = 6 }, v + Vector3.Up * 1.1f, hay); body.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 1.5f, Height = 3f }, Position = v + Vector3.Up * 1.5f }); }
        for (int i = 0; i < 22; i++) { float s = i * 72f, side = i % 2 == 0 ? 1f : -1f; Dress(this, new SphereMesh { Radius = 60f, Height = 44f, RadialSegments = 20, Rings = 8 }, new(side * rng.RandfRange(165f, 205f), -8f, -s), BreakIn.Rough("#36402C", "#262E20")); }
        // the other farms, far off on both sides: their lights go out one at a time as he comes
        for (int i = 0; i < 34; i++) { float s = 60f + i * 43f, side = rng.Randf() < 0.5f ? 1f : -1f; var v = Road(s) + new Vector3(side * rng.RandfRange(62f, 98f), 0f, 0f); if (Mathf.Abs(v.X) > 140f) v.X = Mathf.Sign(v.X) * 138f; Dress(this, Cube(6f, 3.4f, 5f), v + Vector3.Up * 1.7f, BreakIn.Rough("#5A5248", "#403A32")); Dress(this, new PrismMesh { Size = new(6.8f, 2.6f, 5.6f) }, v + Vector3.Up * 4.7f, BreakIn.Rough("#3E342A", "#2A231C")); _far.Add((Dress(this, Cube(0.1f, 0.9f, 0.8f), v + new Vector3(-side * 3.05f, 1.7f, rng.RandfRange(-1.4f, 1.4f)), Glow("#FFC46A", 3f)), s)); }
    }
    /// <summary>What was left standing on the road when people ran.</summary>
    void OnTheRoad(Material wood, Material hay)
    {
        void Block(float s, float off, Vector3 size, bool low, string look, float yaw)
        {
            var at = Road(s) + new Vector3(off, 0f, 0f); bool art = Piece(look, at, yaw, look == "VG_wagon_wreck" ? 0.9f : 1f) != null; Solid("InTheWay", size, at + Vector3.Up * size.Y * 0.5f, art ? null : low ? hay : wood); InTheWay.Add((at, Mathf.Max(size.X, size.Z) * 0.5f));
        }
        Block(150f, -1.8f, new(3f, 2f, 3.4f), false, "VG_hay_wagon", 70f); Block(275f, 2.2f, new(3f, 1.8f, 3f), false, "VG_wagon_wreck", 20f); Block(565f, -2f, new(2.4f, 1f, 1.6f), true, "VG_handcart", 80f); Block(790f, 1.9f, new(3f, 2f, 3.4f), false, "VG_hay_wagon", 100f); Block(1035f, -2f, new(3f, 1.8f, 3f), false, "VG_wagon_wreck", 160f); Block(1150f, 1.8f, new(2.4f, 1f, 1.6f), true, "VG_handcart", 10f); Block(1255f, -1.6f, new(3f, 2f, 3.4f), false, "VG_hay_wagon", 60f);
        for (float s = 100f; s < End - 60f; s += 100f) { var m = Road(s) + new Vector3(5.6f, 0f, 0f); if (Piece("VG_milestone", m, 90f, 1.2f) == null) Dress(this, Cube(0.4f, 1.3f, 0.3f), m + Vector3.Up * 0.65f, hay); Dress(this, new SphereMesh { Radius = 0.09f, Height = 0.18f }, m + Vector3.Up * 1.62f, Glow("#BFE0F0", 2.2f)); }
        // people who tried to run, turned to stone, on the last stretch
        for (int i = 0; i < 7; i++) { float s = 1180f + i * 24f; var n = new Node3D { Position = Road(s) + new Vector3((i % 2 == 0 ? 1f : -1f) * (5.4f + i % 3), 0f, 0f), RotationDegrees = new(0f, 180f + i * 23f, 0f) }; AddChild(n); var grey = Plain("#7E7C78", 1f); Dress(n, new CapsuleMesh { Radius = 0.24f, Height = 1.1f }, new(0f, 0.85f, 0f), grey, new(12f, 0f, 0f)); Dress(n, new SphereMesh { Radius = 0.15f, Height = 0.32f }, new(0f, 1.56f, -0.14f), grey); foreach (float a in new[] { -1f, 1f }) { Dress(n, new CapsuleMesh { Radius = 0.075f, Height = 0.7f }, new(a * 0.27f, 1.15f, -0.2f), grey, new(60f, a * 12f, 0f)); Dress(n, new CapsuleMesh { Radius = 0.1f, Height = 0.8f }, new(a * 0.12f, 0.4f, a * 0.16f), grey, new(a * -20f, 0f, 0f)); } }
    }
    void House(Farm f, Vector3 at, float yaw, int windows, Material stone, Material wood)
    {
        var n = new StaticBody3D { Name = "House", Position = at, RotationDegrees = new(0f, yaw, 0f) }; AddChild(n); n.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(9f, 6f, 7f) }, Position = Vector3.Up * 3f });
        var plaster = BreakIn.Rough("#9A8E78", "#776C5A"); Dress(n, Cube(9f, 3.4f, 7f), new(0f, 1.9f, 0f), plaster); Dress(n, Cube(9.2f, 0.5f, 7.2f), new(0f, 0.25f, 0f), stone); Dress(n, new PrismMesh { Size = new(8.2f, 3.4f, 10f) }, new(0f, 5.3f, 0f), BreakIn.Rough("#5E4A34", "#3E3022"), new(0f, 90f, 0f)); Dress(n, Cube(1.1f, 2.1f, 0.12f), new(0f, 1.3f, 3.5f), wood);
        foreach (float x in new[] { -4.45f, -2.2f, 2.2f, 4.45f }) Dress(n, Cube(0.22f, 3.4f, 0.22f), new(x, 1.9f, 3.48f), wood); Dress(n, Cube(9.2f, 0.22f, 0.22f), new(0f, 3.5f, 3.5f), wood);
        for (int i = 0; i < windows; i++) { float x = -3.3f + i * (6.6f / Mathf.Max(1, windows - 1)); if (Mathf.Abs(x) < 0.7f) x = 0f; var at0 = new Vector3(x, x == 0f ? 3f : 1.9f, 3.53f); Dress(n, Cube(0.95f, 0.95f, 0.06f), at0, wood); f.Windows.Add(Dress(n, Cube(0.75f, 0.75f, 0.1f), at0, Glow("#FFC46A", 2.8f))); }
    }
    void Homes(Material stone, Material wood, RandomNumberGenerator rng)
    {
        for (int i = 0; i < 3; i++)
        {
            var f = new Farm { No = i, S = FarmS[i], At = Yard(i), From = i == 0 ? 0f : FarmS[i - 1] + 6f }; Farms.Add(f); f.Grey = Dress(this, new CylinderMesh { TopRadius = 1f, BottomRadius = 1f, Height = 0.03f, RadialSegments = 32 }, f.At + Vector3.Up * 0.055f, new StandardMaterial3D { AlbedoColor = new Color("#5C5D62"), Roughness = 1f }); f.Grey.Visible = false;
            if (i == 0)
            {   // the steading: one house, a low wall round the yard, its gate toward the lane
                f.House = f.At + new Vector3(11f, 0f, -4f); House(f, f.House, -90f, 6, stone, wood); var back = (LaneOf(0).from - f.At).Normalized(); var on = (LaneOn(0).road - f.At).Normalized(); for (int k = 0; k < 14; k++) { float a = k * Mathf.Tau / 14f; var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); if (dir.Dot(back) > 0.86f || dir.Dot(on) > 0.86f || dir.X > 0.35f) continue; Solid("YardWall", new(6.9f, 1f, 0.6f), f.At + dir * 14.5f + Vector3.Up * 0.5f, stone, new(0f, Mathf.RadToDeg(a), 0f)); }
                Lamp(f.At + new Vector3(4f, 2.4f, 8f), 13f, wood);
            }
            else if (i == 1)
            {   // the Clans' camp: wagons drawn up against the road, tents in a half ring, the far side open
                f.House = f.At + new Vector3(-13f, 0f, 2f); House(f, f.House, 90f, 4, stone, wood); for (int k = 0; k < 6; k++) { if (k == 3) continue; float z = 13f - k * 5.2f; var at = f.At + new Vector3(12.5f, 0f, z); bool art = Piece("VG_wagon", at, 0f, 0.95f) != null; Solid("Wagon", new(3f, 3.2f, 5.3f), at + Vector3.Up * 1.6f, art ? null : wood); }
                Solid("LowCart", new(2.2f, 0.95f, 5f), f.At + new Vector3(12.5f, 0.475f, 13f - 15.6f), BreakIn.Rough("#B89A54", "#8A7038")); foreach (var (x, z, y) in new[] { (2f, 15.5f, 0f), (-6f, 14f, 40f), (7.5f, 17f, -30f) }) { Tent(f.At + new Vector3(x, 0f, z), y, f); } Lamp(f.At + new Vector3(-5f, 2.2f, 8f), 13f, wood);
            }
            else
            {   // the village: houses on both sides of the end of the road
                f.House = f.At + new Vector3(0f, 0f, -21f); House(f, f.House, 0f, 2, stone, wood); House(f, f.At + new Vector3(-17f, 0f, -8f), 62f, 1, stone, wood); House(f, f.At + new Vector3(17f, 0f, -8f), -62f, 1, stone, wood); House(f, f.At + new Vector3(-20f, 0f, 9f), 90f, 1, stone, wood); House(f, f.At + new Vector3(20f, 0f, 9f), -90f, 1, stone, wood);
                Solid("Well", new(2f, 0.95f, 2f), f.At + new Vector3(8.5f, 0.475f, 4f), stone); Lamp(f.At + new Vector3(-8f, 2.6f, 12f), 14f, wood); Lamp(f.At + new Vector3(8f, 2.6f, -9f), 14f, wood);
            }
            AddChild(f.Glow = new OmniLight3D { Position = f.House.Lerp(f.At, 0.42f) + Vector3.Up * 2.4f, LightColor = new Color("#FFC070"), LightEnergy = 2.2f, OmniRange = 15f });
        }
    }
    void Tent(Vector3 at, float yaw, Farm f)
    {
        if (Piece("OW_tent_raider", at, yaw, 1.3f) == null) Dress(this, new PrismMesh { Size = new(4f, 2.6f, 4f) }, at + Vector3.Up * 1.3f, BreakIn.Rough("#8A6A4A", "#5E4632")); Solid("Tent", new(3.4f, 2f, 3.4f), at + Vector3.Up, null, new(0f, yaw, 0f)); if (f.Windows.Count < 6) f.Windows.Add(Dress(this, Cube(0.3f, 0.4f, 0.3f), at + (f.At - at).Normalized() * 2.6f + Vector3.Up * 1.5f, Glow("#FFC46A", 2.8f)));
    }
    /// <summary>Rhen and a Clan horse, ahead with a lantern.</summary>
    void Rhen(Material wood)
    {
        AddChild(_rhen = new Node3D { Name = "Rhen", Position = RhenAt }); var coat = Plain("#5A3E2A"); var dark = Plain("#2A1E16");
        Dress(_rhen, new CapsuleMesh { Radius = 0.34f, Height = 1.7f }, new(0f, 1.25f, 0f), coat, new(90f, 0f, 0f)); Dress(_rhen, new CapsuleMesh { Radius = 0.2f, Height = 1.05f }, new(0f, 1.72f, -0.9f), coat, new(-38f, 0f, 0f)); Dress(_rhen, new CapsuleMesh { Radius = 0.14f, Height = 0.62f }, new(0f, 2.02f, -1.38f), coat, new(66f, 0f, 0f)); Dress(_rhen, Cube(0.06f, 0.5f, 0.75f), new(0f, 1.98f, -0.78f), dark, new(-38f, 0f, 0f)); Dress(_rhen, new CapsuleMesh { Radius = 0.07f, Height = 0.8f }, new(0f, 1.1f, 0.98f), dark, new(-22f, 0f, 0f)); foreach (float s in new[] { -1f, 1f }) Dress(_rhen, new PrismMesh { Size = new(0.07f, 0.17f, 0.05f) }, new(s * 0.08f, 2.22f, -1.2f), coat);
        for (int i = 0; i < 4; i++) { var hip = new Node3D { Position = new((i % 2 == 0 ? -1f : 1f) * 0.2f, 1.1f, i < 2 ? -0.55f : 0.6f) }; _rhen.AddChild(hip); _legs.Add(hip); Dress(hip, new CapsuleMesh { Radius = 0.075f, Height = 1.1f }, new(0f, -0.55f, 0f), dark); }
        var rider = new Node3D { Name = "Rider", Position = new(0f, 0.72f, 0.05f) }; _rhen.AddChild(rider); var rig = HumanRig.MakeNpc(rider, 1.74f, HumanRig.CastLook("Rhen Windmane") ?? new HumanRig.Look());
        if (rig != null) rig.PoseOverlay = (r, _) => { for (int j = 0; j < HumanRig.Joint.Count; j++) r.SetTarget(j, 0f); r.SetTarget(HumanRig.Joint.ThLX, 0.9f); r.SetTarget(HumanRig.Joint.ThRX, 0.9f); r.SetTarget(HumanRig.Joint.ThLZ, -0.5f); r.SetTarget(HumanRig.Joint.ThRZ, 0.5f); r.SetTarget(HumanRig.Joint.KnL, -1.1f); r.SetTarget(HumanRig.Joint.KnR, -1.1f); r.SetTarget(HumanRig.Joint.ShLX, 0.8f); r.SetTarget(HumanRig.Joint.ShRX, 0.8f); r.SetTarget(HumanRig.Joint.ElL, 0.5f); r.SetTarget(HumanRig.Joint.ElR, 0.5f); r.SetTarget(HumanRig.Joint.SpineX, _rhenGo ? -0.4f : -0.05f); return true; };
        Dress(_rhen, Cube(0.18f, 0.26f, 0.18f), new(0.42f, 1.5f, 0.5f), Glow("#FFD38A", 3f)); _rhen.AddChild(new OmniLight3D { Position = new(0.5f, 1.7f, 0.5f), LightColor = new Color("#FFC27A"), LightEnergy = 1.6f, OmniRange = 11f }); _rhen.RotationDegrees = new(0f, 100f, 0f);
    }
    bool _rhenGo;

    // ------------------------------------------------------------------ the race
    /// <param name="leg">Where to begin: the stretches before it are already settled.</param>
    /// <param name="ahead">Seconds the player knew to save (they remember this road).</param>
    public void Begin(int leg = 0, float ahead = 0f)
    {
        _ahead = ahead;
        if (Cassius == null) { Cassius = SpawnFoe != null ? SpawnFoe("cultist", W(Yard(leg)), "overtime:cassius") : EnemyAI.Spawn(this, "cultist", W(Yard(leg)), 0f, null, "overtime:cassius"); DressCassius(); }
        Leg = leg; SetLeg(true); Live = true; if (leg == 0) Tell?.Invoke(StoryDraft.OtBegin);
    }
    public void SetFate(int farm, string fate) { if (farm < Farms.Count) Settle(Farms[farm], fate); }
    /// <summary>Ride this stretch again: back to its beginning, everything as it was.</summary>
    public void Again() { if (Leg == 2) RingFell = Mathf.Min(Constants.OtRing - Constants.OtRingLeast, RingFell + Ring.Count(e => !Up(e))); if (_p != null && IsInstanceValid(_p) && !_p.Health.IsDead) _p.Health.Heal(Mathf.Max(0f, _p.Health.MaxHealth * Constants.OtFresh - _p.Health.Current)); Lapsed = false; SetLeg(true); Live = true; }
    /// <summary>12/31: thralls of the village put down in a lost try stay down in the next.</summary>
    public int RingFell { get; private set; }
    public void Ahead(float s) => _ahead = s;
    /// <summary>Let this farm go.</summary>
    public void LetGo() { Lapsed = false; Live = true; Resolve(false); }

    Vector3 Back(int leg) => leg == 0 ? BikeAt : Road(Farms[leg].From + 12f);
    void SetLeg(bool move)
    {
        foreach (var r in Pack) if (Up(r.E)) r.E.QueueFree(); foreach (var f in Flyers) if (Up(f.E)) f.E.QueueFree(); foreach (var e in Ring) if (Up(e)) e.QueueFree(); Pack.Clear(); Flyers.Clear(); Ring.Clear(); foreach (var s in Strands) s.N.QueueFree(); Strands.Clear();
        if (Leg >= FarmS.Length) return;
        var f0 = Farms[Leg]; Left = LegTime(Leg) + _ahead; Ward = 1f; _fold = 0f; _thrust = 0f; _thrustRest = 2f; f0.Fate = "";
        Cassius.GlobalPosition = W(f0.At + Vector3.Up * 0.05f); Cassius.LinearVelocity = Vector3.Zero; ShowCassius(true); Clip("BS_cassius_kneel");
        if (move) { var at = Back(Leg); bool on = Bike.Ridden; float yaw = Heading(-at.Z + 1f); Bike.Place(W(at), yaw); if (!on && _p != null && IsInstanceValid(_p) && Leg > 0) { _p.TeleportTo(W(at + new Vector3(1.2f, 0.05f, 0.6f)), yaw); } }
        foreach (var (s, side) in Leg switch { 0 => new[] { (140f, 1f), (205f, -1f), (300f, 1f) }, 1 => new[] { (520f, -1f), (555f, 1f), (610f, -1f), (810f, 1f) }, _ => new[] { (1030f, 1f), (1090f, -1f), (1200f, 1f) } }) Hunter(s, side);
        foreach (float s in Leg switch { 1 => new[] { 760f }, 2 => new[] { 1120f }, _ => Array.Empty<float>() }) Spinner(s);
        if (Leg == 2) for (int i = 0; i < Constants.OtRing - RingFell; i++) { float a = i * Mathf.Tau / (Constants.OtRing - RingFell); var e = Foe("thrall_pack", f0.At + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 4.6f); e.BlowScale = Constants.OtRingBlow; Hold(e, true); Ring.Add(e); }
    }
    public static float Heading(float s) { var d = Road(s + 6f) - Road(s); return Mathf.Atan2(-d.X, -d.Z); }
    EnemyAI Foe(string def, Vector3 at) => SpawnFoe != null ? SpawnFoe(def, W(at + Vector3.Up * 0.08f), "overtime") : EnemyAI.Spawn(this, def, W(at + Vector3.Up * 0.08f), 0f, null, "overtime");
    static void Hold(EnemyAI e, bool on) { if (on) { e.DropErrand(); if (e.HasToken) AttackToken.Release(e); if (e.State is not (AiState.Dead or AiState.Idle)) e.Enter(AiState.Idle); e.Sense.Reset(); } e.Blind = on; e.Freeze_(on); e.SteerAdd = Vector3.Zero; if (!on) e.AccelOverride = 0f; }
    void Set(EnemyAI e) { Hold(e, false); e.Target = _p; e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f; e.Enter(AiState.Chase); }
    void Hunter(float s, float side)
    {
        var at = Road(s) + new Vector3(side * 8.5f, 0f, 0f); var e = Foe("skirler", at); e.BlowScale = Constants.OtBlow; e.Health.Rescale(e.Health.MaxHealth * Constants.OtSkirler); Hold(e, true); e.SetYawForTest(Mathf.Atan2(side, 0f)); e.AccelOverride = 70f; var r = new Runner { E = e, Leg = Leg, Side = side, Wait = at, Rest = 1f }; Pack.Add(r);
    }
    void Spinner(float s) { var e = Foe("binder", Road(s) + Vector3.Up * 4f); e.BlowScale = Constants.OtBlow; e.Health.Rescale(e.Health.MaxHealth * Constants.OtBinder); Hold(e, true); Flyers.Add(new Flyer { E = e, Leg = Leg, Rest = 1.5f }); }

    void Settle(Farm f, string fate)
    {
        f.Fate = fate; WorldState.Set($"overtime.rite.{f.No + 1}", fate); bool lit = fate == "saved"; foreach (var w in f.Windows) w.Visible = lit; f.Glow.Visible = lit; f.Grey.Visible = !lit; f.Grey.Scale = lit ? Vector3.One : new(15f, 1f, 15f);
    }
    void Resolve(bool saved)
    {
        var f = Here; if (f == null) return; Settle(f, saved ? "saved" : "lost"); int no = Leg; Leg++; if (saved && IsInstanceValid(_p) && !_p.Health.IsDead) _p.Health.Heal(_p.Health.MaxHealth * Constants.OtThanks); _fold = Constants.OtFold; Ward = 1f; _thrustLook.Visible = _wardLook.Visible = false; Clip(saved ? "BS_cassius_broken" : "BS_cassius_idle"); if (saved) Remiris.Audio.AudioHooks.Play("stone_crack", Cassius.GlobalPosition);
        foreach (var e in Ring) if (Up(e) && saved) Set(e); Resolved?.Invoke(no, saved);
    }
    /// <summary>Tests, a skip: this farm is saved now.</summary>
    public void DebugBreak() { if (!Done && Live && _fold <= 0f) Resolve(true); }
    public void DebugTime(float s) => Left = s;

    // ------------------------------------------------------------------ Cassius
    void DressCassius()
    {
        var c = Cassius; Hold(c, true); c.Health.Rescale(c.Health.MaxHealth * 30f); c.Health.LethalGuard = (_, _) => true; c.TakesTurns = false; c.Health.OnDamaged += (amt, src) => { if (_fold > 0f || !Live || Lapsed || amt <= 0f) return; c.Health.Heal(amt); Wear(amt / Constants.OtWardHealth); };
        _cassLook = Remiris.Art.ProxyArt.Make("anim/cassius_anims.glb"); if (_cassLook != null) { AddChild(_cassLook); _cassAnim = Remiris.Combat.CombatAnim.FindPlayer(_cassLook); }
        else { AddChild(_cassLook = new Node3D()); HumanRig.MakeNpc(_cassLook, 1.86f, HumanRig.CastLook("Cassius Thorne") ?? new HumanRig.Look()); }
        _cassLook.Name = "CassiusLook"; _cassLook.AddChild(new OmniLight3D { Position = new(0f, 1.6f, 0f), LightColor = new Color("#B07AE0"), LightEnergy = 1.6f, OmniRange = 9f });
    }
    void ShowCassius(bool on) { _cassLook.Visible = on; if (on) { Cassius.CollisionLayer = 1; } else { Cassius.CollisionLayer = 0; Cassius.GlobalPosition = W(new(0f, -20f, 60f)); Cassius.LinearVelocity = Vector3.Zero; } }
    void Clip(string name) { if (_cassClip == name || _cassAnim == null || !_cassAnim.HasAnimation(name)) return; _cassClip = name; _cassAnim.Play(name, 0.12); }
    /// <summary>How many of the thralls round him stand near enough to take part of each blow on themselves.</summary>
    public int Shared => Ring.Count(e => Up(e) && e.State != AiState.Stunned && Flat(L(e) - L(Cassius)) < Constants.OtShareNear);
    public float RamRest { get; private set; }
    void Wear(float share)
    {
        if (Done || !Live || Lapsed || _fold > 0f) return; share *= 1f - Constants.OtShare * Shared; Ward = Mathf.Max(0f, Ward - share); if (Ward <= 0f) Resolve(true); else Once(StoryDraft.OtWard);
    }
    void CassiusTick(float d)
    {
        foreach (var n in Cassius.GetChildren()) if (n is Node3D v and not CollisionShape3D && v.Visible) v.Visible = false;   // his own look is worn over the body
        if (_fold > 0f)
        {
            _fold -= d; Cassius.LinearVelocity = Vector3.Zero; if (_fold > 0f) { if (_fold < 0.6f) _cassLook.Scale = new(Mathf.Max(0.02f, _fold / 0.6f), 1f, Mathf.Max(0.02f, _fold / 0.6f)); return; }
            _cassLook.Scale = Vector3.One; if (Done) { ShowCassius(false); Live = false; return; } SetLeg(false); return;
        }
        RamRest = Mathf.Max(0f, RamRest - d); if (Here is not { } f) return; Cassius.LinearVelocity = Vector3.Zero; Cassius.GlobalPosition = W(f.At + Vector3.Up * 0.05f); _cassLook.GlobalPosition = W(f.At); var to = Me - f.At; float gap = Flat(to); Ward = Mathf.Min(1f, Ward + Constants.OtWardBack * d);
        _wardLook.Visible = gap < 60f; _wardLook.Position = f.At; _wardLook.Rotation = new(0f, _wardLook.Rotation.Y + d * 0.8f, 0f); _wardLook.Scale = new(1f, 0.25f + Ward * 0.75f, 1f);
        if (_thrust > 0f)
        {   // the line on the ground first, then the step along it
            _thrust -= d; if (_thrust > 0f) return; _thrustLook.Visible = false; _thrustRest = Constants.OtThrustRest; var rel = Me - f.At; float along = rel.Dot(_thrustDir), off = Flat(rel - _thrustDir * along); if (along is > -0.5f and < Constants.OtThrustLong && off < 1f && rel.Y < 1.4f) { _p.TakeHit(Constants.OtThrustHurt, _thrustDir * 5f + Vector3.Up * 2f, Cassius); if (Bike.Ridden) Bike.Slow(0.3f); } _cassClip = ""; return;
        }
        Clip(gap < 9f && (!Bike.Ridden || Bike.Speed < 9f) ? "BS_cassius_idle" : "BS_cassius_kneel"); _thrustRest -= d; if (gap < Constants.OtThrustLong - 0.6f && _thrustRest <= 0f && (!Bike.Ridden || Bike.Speed < 9f))
        {
            _thrustDir = (to with { Y = 0f }).Normalized(); _thrust = Constants.OtThrustTell; _thrustLook.Visible = true; _thrustLook.Position = f.At; _thrustLook.Rotation = new(0f, Mathf.Atan2(-_thrustDir.X, -_thrustDir.Z), 0f); _cassLook.Rotation = new(0f, Mathf.Atan2(_thrustDir.X, _thrustDir.Z), 0f); Clip("BS_cassius_cut_1"); Remiris.Audio.AudioHooks.Play("perilous_horn", W(f.At)); Once(StoryDraft.OtThrust);
        }
    }

    // ------------------------------------------------------------------ what the bike runs into
    bool Ram(EnemyAI e, float speed)
    {
        if (e == Cassius)
        {
            if (_fold > 0f || Lapsed || RamRest > 0f) return true; if (speed < Constants.OtRamAt) { Bike.Slow(0.2f); return false; }
            // the hull breaks the ward or glances off it, and rides on past him either way
            RamRest = Constants.OtRamRest; int leg = Leg, held = Shared; Wear(speed / Constants.OtRamFull); if (Leg != leg) Ridden++; else if (held > 1) Once(StoryDraft.OtShared); Bike.Slow(Leg != leg ? 0.45f : 0.7f); Remiris.Audio.AudioHooks.Play("posture_break", e.GlobalPosition); return true;
        }
        if (Pack.FirstOrDefault(r => r.E == e) is { Down: > 0f } || !Up(e)) return true;
        if (speed < Constants.OtRamAt) { Bike.Slow(0.6f); return true; }
        Floor(e, (L(e) - L(Bike)).Normalized()); Bike.Slow(Constants.OtRamKeep); return true;
    }
    /// <summary>Knocked off its feet from the saddle.</summary>
    void Floor(EnemyAI e, Vector3 push)
    {
        Shed++; if (Ring.Contains(e) && e.FrozenByDirector) Set(e); e.Health.Damage(e.Health.MaxHealth * Constants.OtRamHurt, _p); Remiris.Audio.AudioHooks.Play("rock_impact", e.GlobalPosition); if (!Up(e)) return;
        if (Pack.FirstOrDefault(x => x.E == e) is { } r) { r.Down = Constants.OtDown; r.Tell = r.Air = 0f; if (r.Mark != null) r.Mark.Visible = false; } e.SteerAdd = Vector3.Zero; e.LinearVelocity = GlobalBasis * (push with { Y = 0f }) * 5f + Vector3.Up * 2f; e.StunFor(Constants.OtDown);
    }

    // ------------------------------------------------------------------ the pack
    void PackTick(Runner r, float d)
    {
        var e = r.E; if (!Up(e) || r.Lost) return; var at = L(e); var b = L(Bike); bool ride = Bike.Ridden && Bike.Speed > Constants.OtLetGo; float gap = Flat(b - at);
        if (!r.Awake) { if (Flat(Me - at) > Constants.OtWake || !Bike.Ridden && Flat(Me - at) > 14f) return; r.Awake = true; Once(StoryDraft.OtPack); if (!ride) { r.Loose = true; Set(e); return; } }
        if (r.Down > 0f) { r.Down -= d; e.SteerAdd = Vector3.Zero; if (r.Down <= 0f && !r.Loose) Hold(e, true); return; }
        if (r.Air > 0f) { Spring(r, d); return; }
        if (gap > Constants.OtLose) { r.Lost = true; Outrun++; e.QueueFree(); Once(StoryDraft.OtOutrun); return; }
        if (r.Loose) { if (ride && gap > 7f) { r.Loose = false; Hold(e, true); e.AccelOverride = 70f; } return; }
        if (!ride && gap < 12f || !Bike.Ridden) { r.Loose = true; Set(e); return; }
        r.Rest -= d; e.AccelOverride = 70f; var go = Bike.Moving; var fwd = go.Length() > 1f ? GlobalBasis.Inverse() * go.Normalized() : new(0f, 0f, -1f); var right = new Vector3(-fwd.Z, 0f, fwd.X); var rel = at - b; float along = rel.Dot(fwd), side = rel.Dot(right); if (Mathf.Abs(side) > 1.2f) r.Side = Mathf.Sign(side);
        if (r.Tell > 0f)
        {   // it runs level, low to the ground, and then it goes
            r.Tell -= d; e.SteerAdd = GlobalBasis * (fwd * Mathf.Min(Bike.Speed, Constants.OtPace + 2f)); Face(e, -rel); if (Mathf.Abs(side) < Constants.OtLean && Mathf.Abs(along) < 1.8f && Bike.Lift < 0.8f) { Floor(e, right * r.Side); Once(StoryDraft.OtLean); return; }
            if (r.Tell <= 0f) { if (r.Mark != null) r.Mark.Visible = false; r.Air = Constants.OtAir; r.From = at; r.To = b + (GlobalBasis.Inverse() * go) * Constants.OtAir; Springs++; }
            return;
        }
        // where it wants to be: level with the bike, a length off to its own side; the river sends it round by the bridge
        var want = b + right * r.Side * 3.1f + fwd * Mathf.Clamp(Bike.Speed * 0.12f, 0f, 3.5f); float s = -at.Z, bs = -b.Z; bool across = bs > RiverS + RiverHalf - 1f && s < RiverS + RiverHalf || bs < RiverS - RiverHalf + 1f && s > RiverS - RiverHalf;
        if (Mathf.Abs(bs - RiverS) < RiverHalf && !OnBridge(b) && s < RiverS) { across = true; }
        if (Frozen && InRiver(at) && !OnBridge(at)) { r.Down = Constants.OtSlip; e.LinearVelocity = GlobalBasis * (fwd with { Y = 0f }) * 9f; e.StunFor(Constants.OtSlip); e.Health.Damage(e.Health.MaxHealth * 0.3f, null); Shed++; Once(StoryDraft.OtSlip); return; }
        if (across && !Frozen) { float bx = RoadX(RiverS); bool past = s >= RiverS - RiverHalf - 5f && s < RiverS + RiverHalf + 2f && Mathf.Abs(at.X - bx) < 3f; want = past ? new(bx, 0f, -(RiverS + RiverHalf + 5f)) : new(bx, 0f, -(RiverS - RiverHalf - 4f)); if (s < RiverS && Flat(want - at) > 8f) Once(StoryDraft.OtRiver); }
        var to = (want - at) with { Y = 0f }; float pace = Constants.OtPace; var dir = to.Normalized(); foreach (var (o, rad) in InTheWay) { var off = (at - o) with { Y = 0f }; if (off.Length() < rad + 1.6f) dir = (dir + off.Normalized() * 1.4f).Normalized(); }
        e.SteerAdd = GlobalBasis * dir * Mathf.Min(pace, to.Length() * 4f + (across ? 0f : Mathf.Max(0f, go.Dot(GlobalBasis * dir)))); Face(e, dir);
        if (r.Rest <= 0f && !across && Mathf.Abs(along) < 3.2f && Mathf.Abs(side) is > 1.7f and < 5f && !Pack.Any(x => x != r && x.Tell > 0f)) { r.Tell = Constants.OtTell; r.Rest = Constants.OtRest; Marked(r); Remiris.Audio.AudioHooks.Play("ai_sfx_pack_tell", e.GlobalPosition); }
    }
    void Marked(Runner r) { if (r.Mark == null || !IsInstanceValid(r.Mark)) { r.Mark = new Label3D { Text = "!", FontSize = 120, PixelSize = 0.006f, OutlineSize = 18, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new Color("#FF6A4A"), Position = Vector3.Up * 1.9f, NoDepthTest = true }; r.E.AddChild(r.Mark); } r.Mark.Visible = true; }
    void Face(EnemyAI e, Vector3 dir) { dir = GlobalBasis * dir; if (Flat(dir) > 0.05f) e.SetYawForTest(Mathf.Atan2(-dir.X, -dir.Z)); }
    void Spring(Runner r, float d)
    {
        var e = r.E; r.Air -= d; float t = 1f - Mathf.Max(0f, r.Air) / Constants.OtAir; var at = r.From.Lerp(r.To, t); at.Y = Mathf.Sin(t * Mathf.Pi) * 1.3f + 0.1f; e.GlobalPosition = W(at); e.LinearVelocity = Vector3.Zero; e.SteerAdd = Vector3.Zero; Face(e, r.To - r.From);
        if (r.Air > 0f) return; var rel = L(Bike) - r.To;
        if (Bike.Ridden && Flat(rel) < Constants.OtLands && Bike.Lift < 0.75f) { Caught++; Bike.Slow(Constants.OtGripKeep); _p.TakeHit(Constants.OtSpringHurt, Vector3.Zero, e); Once(StoryDraft.OtCaught); r.Rest = Constants.OtRest; return; }
        Dodged++; r.Down = Constants.OtMiss; e.StunFor(Constants.OtMiss); Once(StoryDraft.OtMissed);
    }

    // ------------------------------------------------------------------ the Binders
    void FlyTick(Flyer f, float d)
    {
        var e = f.E; if (!Up(e)) return; var b = L(Bike); float bs = -b.Z; var at = L(e);
        if (!Bike.Ridden && Flat(Me - at) < 26f) { if (!f.Loose) { f.Loose = true; e.GlobalPosition = W(at with { Y = 0.3f }); Set(e); } return; }
        if (f.Loose && Bike.Ridden && Bike.Speed > Constants.OtLetGo) { f.Loose = false; Hold(e, true); } if (f.Loose) return;
        if (Mathf.Abs(bs + at.Z) > 90f && bs < -at.Z) { e.LinearVelocity = Vector3.Zero; e.GlobalPosition = W(at with { Y = 4f + Mathf.Sin(Seconds * 2f) * 0.3f }); return; }
        if (bs > FarmS[f.Leg] - 45f) { e.GlobalPosition = W(at.MoveToward(at with { Y = 40f }, 14f * d)); e.LinearVelocity = Vector3.Zero; if (at.Y > 38f) e.QueueFree(); return; }   // it leaves the yard to him
        float s = Mathf.Max(-at.Z, bs + 20f); s = Mathf.MoveToward(s, bs + 27f, 34f * d); var want = Road(s) + new Vector3(Mathf.Sin(Seconds * 1.3f) * 2.6f, 3.4f + Mathf.Sin(Seconds * 3f) * 0.35f, 0f); e.GlobalPosition = W(at.Lerp(want, 1f - Mathf.Exp(-6f * d))); e.LinearVelocity = Vector3.Zero; Face(e, b - at);
        f.Rest -= d; if (f.Rest > 0f || Bike.Speed < 10f || s + 24f > FarmS[f.Leg] - 40f || Mathf.Abs(s + 24f - RiverS) < 30f) return; f.Rest = Constants.OtSpinRest; Spin(s + 24f, Spun % 2 == 0 ? 1f : -1f);
    }
    public void Spin(float s, float half)
    {
        Spun++; float x = RoadX(s), a = half > 0f ? x - 0.7f : x - 7.4f, b = half > 0f ? x + 7.4f : x + 0.7f; var n = new Node3D { Name = "Strand", Position = new(0f, 0f, -s) }; AddChild(n); var silk = Glow("#7BE06A", 2.2f); Dress(n, Cube(b - a, 0.06f, 0.06f), new((a + b) * 0.5f, 0.95f, 0f), silk); Dress(n, Cube(b - a, 0.04f, 0.04f), new((a + b) * 0.5f, 0.55f, 0f), silk); foreach (float e in new[] { a, b }) Dress(n, Pole(0.05f, 1.3f), new(e, 0.65f, 0f), silk);
        Strands.Add(new Strand { N = n, At = new(0f, 0f, -s), X0 = a, X1 = b, Left = Constants.OtStrand }); Once(StoryDraft.OtLine);
    }
    Vector3 _bikeWas;
    void StrandTick(float d)
    {
        var b = L(Bike);
        foreach (var s in Strands.ToList())
        {
            s.Left -= d; if (Bike.Ridden && (_bikeWas.Z - s.At.Z) * (b.Z - s.At.Z) <= 0f && Mathf.Abs(b.Z - _bikeWas.Z) is > 0.001f and < 3f && b.X > s.X0 - 0.3f && b.X < s.X1 + 0.3f && Bike.Lift < 0.7f) { Snags++; Bike.Snag(Constants.OtSnag); _p.Health.Damage(Constants.OtSnagHurt, this); s.Left = 0f; }
            if (s.Left <= 0f) { s.N.QueueFree(); Strands.Remove(s); }
        }
        _bikeWas = b;
    }

    // ------------------------------------------------------------------ every step
    public void Cast(Polarity pol, Vector3 end)
    {
        var l = ToLocal(end); if (pol == Polarity.Kinetic && Mathf.Abs(-l.Z - RiverS) < RiverHalf + 2f && l.Y < 2f) { _ice = Constants.OtIce; _iceLook.Visible = true; Once(StoryDraft.OtIced); }
        foreach (var s in Strands.ToList()) if (pol == Polarity.Thermal && Mathf.Abs(l.Z - s.At.Z) < 1.6f && l.X > s.X0 - 1f && l.X < s.X1 + 1f) s.Left = 0f;
    }
    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta; RhenTick(d); if (_p == null || !IsInstanceValid(_p)) return; if (Me.Y is < -2f and > -60f && Mathf.Abs(Me.X) < 200f && !Bike.Ridden) { _p.TeleportTo(W(Road(Mathf.Clamp(-Me.Z, 0f, End - 20f)) + Vector3.Up * 0.06f), 0f); _p.Velocity = Vector3.Zero; }
        if (!Live || Lapsed) return;
        if (_p.CutsceneLock) return;
        if (!_hooked && _p.Caster is { } caster) { _hooked = true; caster.HearCasts(this, (pol, _, end, _, hit) => { if (hit) Cast(pol, end); }); }
        Seconds += d; if (_ice > 0f && (_ice -= d) <= 0f) _iceLook.Visible = false;
        bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use; DebugUse = false;
        if (!Bike.Ridden) { bool near = Bike.Near(_p); Prompt?.Invoke(near ? $"{Remiris.UI.Keys.Bracket(InputActions.Use)} {StoryDraft.OtMount}" : ""); if (near && pressed && !_rode) { Prompt?.Invoke(""); Bike.Mount(_p); Once(StoryDraft.OtRide); } }
        _rode = Bike.Ridden;
        CassiusTick(d); if (!Live) return;
        foreach (var r in Pack.ToList()) PackTick(r, d); foreach (var f in Flyers) FlyTick(f, d); StrandTick(d);
        if (Ring.Any(e => Up(e) && e.FrozenByDirector) && Ring.Any(e => Up(e) && Flat(Me - L(e)) < Constants.OtRingSee))
        {   // 12/31: a bike going by draws all of them; somebody on foot gets a few at a time, and the rest stay by him
            int room = Bike.Ridden && Bike.Speed > Constants.OtLetGo ? Ring.Count : Constants.OtRingFoot - Ring.Count(e => Up(e) && !e.FrozenByDirector);
            foreach (var e in Ring.Where(e => Up(e) && e.FrozenByDirector).OrderBy(e => Flat(Me - L(e))).Take(Mathf.Max(0, room)).ToList()) Set(e);
        }
        if (_fold > 0f || Here is not { } farm) return;
        Left -= d; int lit = WindowsLit; for (int i = 0; i < farm.Windows.Count; i++) farm.Windows[i].Visible = i < lit; farm.Glow.LightEnergy = 0.3f + 1.9f * lit / 6f; float gone = 1f - Mathf.Clamp(Left / LegTime(Leg), 0f, 1f); farm.Grey.Visible = gone > 0.02f; farm.Grey.Scale = new(1f + gone * 14f, 1f, 1f + gone * 14f);
        float reach = Mathf.Lerp(farm.From, farm.S, gone); foreach (var (m, s) in _far) if (m.Visible && s < reach) m.Visible = false;
        if (lit <= 2) Once(StoryDraft.OtHurry[Leg]); if (Left <= 0f) { Left = 0f; Lapsed = true; if (Bike.Ridden) Bike.Slow(0f); }
    }
    void RhenTick(float d)
    {
        if (_rhen == null) return; float t = Time.GetTicksMsec() * 0.001f; float bs = Bike != null ? -L(Bike).Z : 0f, stop = Done ? End : FarmS[Leg] - 62f, want = Live && Bike.Ridden ? Mathf.Min(Mathf.Max(_rhenS, bs + 42f), stop) : _rhenS; float was = _rhenS; _rhenS = Mathf.MoveToward(_rhenS, want, 31f * d); _rhenGo = _rhenS - was > 0.05f;
        if (_rhenS > 0f) { var at = Road(_rhenS) + new Vector3(3f, 0f, 0f); _rhen.Position = at + Vector3.Up * (_rhenGo ? Mathf.Abs(Mathf.Sin(t * 9f)) * 0.14f : 0f); _rhen.Rotation = new(_rhenGo ? Mathf.Sin(t * 9f) * 0.05f : 0f, Heading(_rhenS), 0f); }
        for (int i = 0; i < _legs.Count; i++) _legs[i].Rotation = new(_rhenGo ? Mathf.Sin(t * 13f + (i < 2 ? 0f : 2.2f) + i % 2 * 0.6f) * 0.85f : 0f, 0f, 0f);
    }
    public override void _ExitTree() { if (Bike != null && IsInstanceValid(Bike)) Bike.Dismount(false); }
}
