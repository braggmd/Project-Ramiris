using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Levels;

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: the plaza door, Choke 4 (quest q_main_sc_4_06, encounter enc_4_06). A great door in a wall,
/// a yard on this side with the people who came to hold it, and the plaza on the other with Wade Merrick's line leaning on the wood.
///
/// The firm rules:
///   The drum    Wade never speaks. He raises a fist, the drum answers, and the front row heaves on the beat, all their weight on the door.
///               Nobody in the line looks back: they have eyes for the door and ears for the drum. No drum, no heave.
///   The bar     holds so many heaves. Pull it on the beat and the front row falls in on its face. Pull it off the beat and they walk in,
///               shields up, and the next row after them.
///   The shields turn everything from in front. Their backs are open, and the row that is struck from behind turns round.
///   The people  who hold the door tie up whoever lies on the ground, one each, and shut the door again when the way is clear.
///   The Hulk    is kept for last. On the beat it runs, straight on, whether or not there is still a door.
/// How a clever player uses it: open on the beat; or climb over the wall, take the drum, and beat it: the line leans for whoever plays.
///
/// The duel begins when the player walks up to Wade, at any time. Whoever is left of his line locks shields in a ring round the two of them
/// (the more of them, the closer the ring) and takes no part. He goes down on one knee and is not killed here: the talk after decides.
/// A pocket place (Story/CampaignPlazaDoor.cs). Local axes: the yard at +z, the plaza at -z, the door at 0. Numbers: Constants Door*. Tests: tag plazadoor.</summary>
public partial class PlazaDoor : Node3D
{
    public enum St { Lean, Down, Loose, Ring, Held }
    public sealed class Man { public EnemyAI E; public int Row, Col; public St S; public float T, Side; public bool Drummer; public Node3D Board; }
    public sealed class Friend { public Node3D Node; public Vector3 Home; public Man On; public float Tie; }

    public const float HalfX = 15f, Yard = 15f, Plaza = -33f, DoorHalf = 2.8f, Wall = 3f, DoorTall = 3.6f, WalkZ = 1.5f;
    public static readonly Vector3 StartAt = new(0f, 0f, 9f), BarAt = new(0f, 0f, 1.5f), DrumAt = new(0f, 0f, -10f), WadeAt = new(0f, 0f, -21f), HulkAt = new(7f, 0f, -11f), Stair = new(-11f, 0f, 9.4f), DropAt = new(-11f, Wall, -0.2f);

    public readonly List<Man> Line = new();
    public readonly List<Friend> Friends = new();
    public EnemyAI Hulk { get; private set; }
    public EnemyAI Wade { get; private set; }
    public BossRunner WadeRunner { get; private set; }
    public Node3D WadeBody { get; private set; }
    public bool Live { get; private set; }
    public bool Won { get; private set; }
    public bool Duel { get; private set; }
    public bool Open { get; private set; }
    /// <summary>1 whole, 0 through.</summary>
    public float Bar { get; private set; } = 1f;
    /// <summary>The front row has its weight on the door, now.</summary>
    public bool Heaving => _heave > 0f;
    public bool Raised => _beat > 0f && _beat < Constants.DoorTell && (DrumBeats || _mine);
    public bool DrumMine { get; private set; }
    public int Heaves { get; private set; }
    public int Dropped { get; private set; }
    public int Tied { get; private set; }
    public int Walked { get; private set; }
    public int Beats { get; private set; }
    public int Burst { get; private set; }
    public bool HulkRan { get; private set; }
    public bool HulkRuns => _hulkRun > 0f;
    public float Seconds { get; private set; }
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Func<Vector3, (EnemyAI, BossRunner)> SpawnWade;
    public Action<string> Tell, Prompt;
    public bool DebugUse;

    PlayerController _p; StaticBody3D _shut; readonly Node3D[] _leaf = new Node3D[2]; Node3D _bar, _drum; readonly RandomNumberGenerator _rng = new() { Seed = 406 };
    float _beat, _heave, _rest, _openFor, _swing, _hulkRun, _fist, _kneel; bool _useWas, _mine, _hulkHit, _toldFront, _toldShut, _toldTurn, _toldDrum; readonly HashSet<string> _told = new();

    public static PlazaDoor Raise(Node parent, Vector3 at, PlayerController p)
    {
        var r = new PlazaDoor { Name = "PlazaDoor", _p = p };
        parent.AddChild(r); r.GlobalPosition = at; r.Build();
        return r;
    }
    public Vector3 W(Vector3 l) => ToGlobal(l);
    public Vector3 L(Node3D n) => ToLocal(n.GlobalPosition);
    Vector3 Me => L(_p);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    public bool HulkUp => Up(Hulk);
    /// <summary>Those of the line who are still in it: neither dead nor tied up.</summary>
    public IEnumerable<Man> Left => Line.Where(m => Up(m.E) && m.S != St.Held);
    IEnumerable<Man> Leaning => Line.Where(m => Up(m.E) && m.S == St.Lean && !m.Drummer);
    public Man DrumMan => Line.FirstOrDefault(m => m.Drummer);
    /// <summary>His drummer is at the drum.</summary>
    public bool DrumBeats => DrumMan is { } d && Up(d.E) && d.S == St.Lean;
    /// <summary>The line is broken: nobody of it is left standing, nor the Hulk.</summary>
    public bool Broken => Line.Count > 0 && !Left.Any() && !HulkUp;
    void Once(string line) { if (_told.Add(line)) Tell?.Invoke(line); }

    // ------------------------------------------------------------------ building
    StaticBody3D Solid(string name, Vector3 size, Vector3 at, Material m, Vector3 rot = default)
    {
        var b = new StaticBody3D { Name = name, Position = at, RotationDegrees = rot }; AddChild(b);
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } }); b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } });
        return b;
    }
    void Ramp(string name, Vector3 top, Vector3 low, float wide, Material m)
    {
        var run = low - top; var b = Solid(name, new(wide, 0.4f, run.Length() + 0.3f), Vector3.Zero, m);
        var z = run.Normalized(); var x = Vector3.Up.Cross(z).Normalized(); var y = z.Cross(x); b.Transform = new Transform3D(new Basis(x, y, z), (top + low) * 0.5f - y * 0.2f);
    }
    static MeshInstance3D Dress(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }
    static BoxMesh Cube(float x, float y, float z) => new() { Size = new(x, y, z) };
    static StandardMaterial3D Plain(string c, float rough = 0.9f, float metal = 0f) => new() { AlbedoColor = new Color(c), Roughness = rough, Metallic = metal };

    void Build()
    {
        var pave = BreakIn.Rough("#8E867A", "#6E675D"); var yard = BreakIn.Rough("#75695A", "#594F43"); var stone = BreakIn.Rough("#8A8376", "#6A6458"); var dark = BreakIn.Rough("#57524A", "#3F3B35"); var wood = BreakIn.Rough("#6A4A2E", "#4A3320"); var iron = Plain("#3A3A3E", 0.5f, 0.6f); var brass = Plain("#B08A3A", 0.35f, 0.7f); var grey = Plain("#5E5C5A");
        Solid("Yard", new(HalfX * 2f, 1f, Yard), new(0f, -0.5f, Yard * 0.5f), yard); Solid("Plaza", new(HalfX * 2f, 1f, -Plaza), new(0f, -0.5f, Plaza * 0.5f), pave);
        foreach (float s in new[] { -1f, 1f })
        {
            float w = HalfX - DoorHalf; Solid("Wall", new(w, Wall, 3f), new(s * (DoorHalf + w * 0.5f), Wall * 0.5f, WalkZ - 1.5f + 0.3f), stone);
            Solid("Jamb", new(0.7f, 5.6f, 3.2f), new(s * (DoorHalf + 0.35f), 2.8f, 0.3f), dark);
            Solid("Edge", new(1f, 12f, Yard - Plaza + 2f), new(s * (HalfX + 0.5f), 5f, (Yard + Plaza) * 0.5f), dark);
            for (int i = 0; i < 5; i++) Dress(this, Cube(1.1f, 0.8f, 0.5f), new(s * (4.6f + i * 2.4f), Wall + 0.4f, 1.55f), stone);   // the breastwork stands on the yard's side of the walk; the plaza side is a drop
        }
        Solid("Lintel", new(DoorHalf * 2f + 1.4f, 1.6f, 3.2f), new(0f, DoorTall + 1.1f, 0.3f), dark); Dress(this, Cube(DoorHalf * 2f, 0.5f, 0.12f), new(0f, DoorTall + 1.1f, 1.95f), brass); Dress(this, Cube(DoorHalf * 2f, 0.5f, 0.12f), new(0f, DoorTall + 1.1f, -1.35f), brass);
        Ramp("Stair", new(Stair.X, Wall, 1.7f), new(Stair.X, 0f, 8.4f), 2.6f, dark); foreach (float s in new[] { -1f, 1f }) Dress(this, Cube(0.16f, 0.9f, 7.4f), new(Stair.X + s * 1.3f, 1.9f, 5f), wood, new(24f, 0f, 0f));
        // the way back up: a festival stall and its crates against the plaza side of the wall
        for (int i = 0; i < 3; i++) Solid("Crate", new(1.7f, 0.85f * (i + 1), 1.7f), new(8.2f + i * 1.7f, 0.425f * (i + 1), -2.1f), wood);
        // the door: two leaves that swing into the yard, one shape while shut
        _shut = new StaticBody3D { Name = "Door" }; AddChild(_shut); _shut.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(DoorHalf * 2f, DoorTall, 0.4f) }, Position = new(0f, DoorTall * 0.5f, 0f) });
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f; AddChild(_leaf[i] = new Node3D { Name = "Leaf", Position = new(s * DoorHalf, 0f, 0f) }); float w = DoorHalf - 0.03f;
            Dress(_leaf[i], Cube(w, DoorTall, 0.26f), new(-s * w * 0.5f, DoorTall * 0.5f, 0f), wood);
            foreach (float y in new[] { 0.5f, 1.8f, 3.1f }) { Dress(_leaf[i], Cube(w - 0.1f, 0.16f, 0.32f), new(-s * w * 0.5f, y, 0f), iron); for (int k = 0; k < 4; k++) Dress(_leaf[i], new SphereMesh { Radius = 0.07f, Height = 0.14f, RadialSegments = 8, Rings = 4 }, new(-s * (0.4f + k * 0.65f), y, -0.17f), brass); }
            Dress(_leaf[i], new CylinderMesh { TopRadius = 0.5f, BottomRadius = 0.5f, Height = 0.05f, RadialSegments = 20 }, new(-s * w * 0.55f, 2.45f, -0.15f), brass, new(90f, 0f, 0f));   // half of the Equinox sun on each leaf
        }
        AddChild(_bar = new Node3D { Name = "Bar", Position = new(0f, 1.35f, 0.3f) }); Dress(_bar, Cube(DoorHalf * 2f + 0.5f, 0.3f, 0.26f), Vector3.Zero, BreakIn.Rough("#8A6440", "#684A2C")); foreach (float s in new[] { -1f, 1f }) Dress(_bar, Cube(0.14f, 0.42f, 0.34f), new(s * 1.5f, 0f, 0f), iron);
        // the yard: a horse trough on the far wall that a Hulk can find, sacks, the back wall
        Solid("Back", new(HalfX * 2f, 7f, 1f), new(0f, 2.5f, Yard + 0.5f), stone); Solid("Trough", new(5f, 0.9f, 1.2f), new(0f, 0.45f, Yard - 0.7f), dark); Dress(this, Cube(4.6f, 0.04f, 0.8f), new(0f, 0.86f, Yard - 0.7f), Plain("#25333A", 0.1f));
        for (int i = 0; i < 6; i++) Dress(this, Cube(0.9f, 0.45f, 0.6f), new(12.2f + i % 2 * 1.1f, 0.22f + i / 4 * 0.45f, 5f + i % 4 * 0.75f), Plain(i % 2 == 0 ? "#A08A62" : "#8E7A56"), new(0f, i * 23f, 0f));
        // the drum, on a cart whose wheels are chocked
        AddChild(_drum = new Node3D { Name = "Drum", Position = DrumAt }); Dress(_drum, new CylinderMesh { TopRadius = 0.75f, BottomRadius = 0.75f, Height = 0.7f, RadialSegments = 20 }, new(0f, 1.15f, 0f), Plain("#4A2E2A"), new(90f, 0f, 0f)); foreach (float s in new[] { -1f, 1f }) { Dress(_drum, new CylinderMesh { TopRadius = 0.7f, BottomRadius = 0.7f, Height = 0.02f, RadialSegments = 20 }, new(0f, 1.15f, s * 0.36f), Plain("#CDBE9E"), new(90f, 0f, 0f)); Dress(_drum, Cube(0.12f, 0.6f, 0.9f), new(s * 0.6f, 0.3f, 0f), wood); }
        var body = new StaticBody3D { Name = "DrumBody" }; _drum.AddChild(body); body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new(1.4f, 1.9f, 0.7f) }, Position = new(0f, 0.95f, 0f) });
        // the plaza: paving rings, his banners, the houses round it
        for (int i = 0; i < 4; i++) Dress(this, new TorusMesh { InnerRadius = 3.4f + i * 3.6f, OuterRadius = 3.55f + i * 3.6f, Rings = 48, RingSegments = 4 }, new(0f, -0.04f, WadeAt.Z), dark, default);
        foreach (float s in new[] { -1f, 1f }) for (int i = 0; i < 4; i++) { var at = new Vector3(s * 13.2f, 0f, -6f - i * 7f); Dress(this, new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.07f, Height = 5.4f, RadialSegments = 6 }, at + Vector3.Up * 2.7f, iron); Dress(this, Cube(0.05f, 2.6f, 1.2f), at + new Vector3(0f, 3.9f, 0.65f), grey); }
        foreach (var (x, z, w, h) in new[] { (-13f, -38f, 11f, 13f), (-2f, -40f, 10f, 17f), (10f, -38f, 12f, 12f), (-21f, -12f, 9f, 14f), (21f, -14f, 9f, 16f), (-21f, -27f, 9f, 11f), (21f, -28f, 9f, 13f), (0f, 24f, 22f, 15f) })
        {
            Dress(this, Cube(w, h, 8f), new(x, h * 0.5f, z), BreakIn.Rough("#6E6A66", "#4F4C49")); Dress(this, new PrismMesh { Size = new(w + 0.8f, 3.2f, 8.6f) }, new(x, h + 1.6f, z), BreakIn.Rough("#4A3A38", "#352A29"));
            for (int i = 0; i < 6; i++) Dress(this, Cube(0.9f, 1.5f, 8.1f), new(x + (i % 3 - 1) * w * 0.29f, 4f + i / 3 * 4f, z), (i * 7 + (int)w) % 5 == 0 ? new StandardMaterial3D { AlbedoColor = new Color("#FFC870"), EmissionEnabled = true, Emission = new Color("#FFB45A"), EmissionEnergyMultiplier = 1.4f } : Plain("#25242A", 0.3f));
        }
        Solid("PlazaEnd", new(HalfX * 2f, 8f, 1f), new(0f, 0f, Plaza - 0.5f), dark);
        AddChild(new OmniLight3D { Name = "Dusk", Position = new(-14f, 17f, -30f), LightColor = new Color("#FFB98A"), LightEnergy = 4.6f, OmniRange = 62f, OmniAttenuation = 0.5f, ShadowEnabled = true });
        AddChild(new OmniLight3D { Name = "Sky", Position = new(9f, 18f, 8f), LightColor = new Color("#A9B4E0"), LightEnergy = 1.7f, OmniRange = 42f, OmniAttenuation = 0.6f });
        foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { 2.1f, -1.6f }) { Dress(this, new SphereMesh { Radius = 0.16f, Height = 0.32f }, new(s * 3.2f, 3.2f, z), new StandardMaterial3D { AlbedoColor = new Color("#FFE0A8"), EmissionEnabled = true, Emission = new Color("#FFC870"), EmissionEnergyMultiplier = 3f }); AddChild(new OmniLight3D { Position = new(s * 3.2f, 3.2f, z + Mathf.Sign(z) * 0.5f), LightColor = new Color("#FFC870"), LightEnergy = 1.3f, OmniRange = 8f }); }
        WadeBody = Person("Wade Merrick", WadeAt, Vector3.Back, HumanRig.CastLook("Wade Merrick"), HumanRig.CastHeight("Wade Merrick", 1.86f));
        if (WadeBody.GetChildren().OfType<HumanRig>().FirstOrDefault() is { } rig) rig.PoseOverlay = (r, _) =>
        {
            if (_kneel > 0f)
            {
                for (int j = 0; j < HumanRig.Joint.Count; j++) r.SetTarget(j, 0f);
                r.SetTarget(HumanRig.Joint.ThLX, 1.45f); r.SetTarget(HumanRig.Joint.KnL, -1.5f); r.SetTarget(HumanRig.Joint.ThRX, -0.12f); r.SetTarget(HumanRig.Joint.KnR, -1.55f); r.SetTarget(HumanRig.Joint.ShLX, 0.7f); r.SetTarget(HumanRig.Joint.ElL, 0.6f);
                r.SetRoot(Vector3.Down * Constants.OathKneelDrop, Vector3.Zero); return true;
            }
            if (_fist <= 0.02f) return false;
            r.SetTarget(HumanRig.Joint.ShRX, 2.7f * _fist); r.SetTarget(HumanRig.Joint.ElR, 0.5f); return true;
        };
    }
    Node3D Person(string who, Vector3 at, Vector3 face, HumanRig.Look look, float tall)
    {
        var n = new Node3D { Name = who.Replace(" ", "") + "Body", Position = at, Rotation = new(0f, Mathf.Atan2(-face.X, -face.Z), 0f) }; n.SetMeta("who", who); AddChild(n);
        HumanRig.MakeNpc(n, tall, look ?? new HumanRig.Look()); return n;
    }

    // ------------------------------------------------------------------ the beginning
    /// <param name="friends">How many came to hold the door (two of them wear the Flame's plates).</param>
    public void Begin(int friends)
    {
        for (int i = 0; i < friends; i++)
        {
            var at = new Vector3((i % 2 == 0 ? -1f : 1f) * (1.1f + i / 2 * 0.8f), 0f, 1.35f + i / 2 * 0.25f);
            var look = i < Constants.DoorFlame ? HumanRig.FlameLook(i == 0 ? "bulwark" : "scout", 2, i == 0) : new HumanRig.Look { Shirt = new Color(new[] { "#7A6A52", "#5C6A72", "#80604A", "#6A7058" }[i % 4]), Pants = new Color("#3E3832"), Hair = new Color(new[] { "#3A2A1E", "#8A6A44", "#2A2422" }[i % 3]) };
            Friends.Add(new Friend { Home = at, Node = Person(i < Constants.DoorFlame ? "Veiled knight" : "Neighbour", at, Vector3.Forward, look, 1.7f + i % 3 * 0.05f) });
        }
        for (int r = 0; r < Constants.DoorRows; r++) for (int c = 0; c < Constants.DoorCols; c++) Soldier(r, c, false);
        Soldier(0, 0, true);
        Hulk = Foe("thrall_hulk", HulkAt); Hulk.Target = _p; Still(Hulk, Mathf.Pi);
        Start(); _beat = Constants.DoorFirst; Tell?.Invoke(StoryDraft.DoorBegin);
    }
    /// <summary>After a defeat in the duel: straight back to it, with the ring that was left.</summary>
    public void BeginDuel(int left)
    {
        Open = true; _shut.GetChild<CollisionShape3D>(0).Disabled = true; _bar.Visible = false; _swing = 1f;
        for (int i = 0; i < left; i++) Soldier(0, i, false, DrumAt + new Vector3((i % 2 == 0 ? -1f : 1f) * (2f + i * 0.5f), 0f, -3f));
        Start(); StartDuel();
    }
    void Start() { Live = true; Seconds = 0f; }
    EnemyAI Foe(string def, Vector3 at) => SpawnFoe != null ? SpawnFoe(def, W(at + Vector3.Up * 0.05f), "door") : EnemyAI.Spawn(this, def, W(at + Vector3.Up * 0.05f), Mathf.Pi, null, "door");
    static void Still(EnemyAI e, float yaw) { e.DropErrand(); if (e.State != AiState.Idle) e.Enter(AiState.Idle); e.Sense.Reset(); e.Blind = true; e.Freeze_(true); e.SteerAdd = Vector3.Zero; e.SetYawForTest(yaw); }
    static Vector3 Slot(int row, int col) => new((col - (Constants.DoorCols - 1) * 0.5f) * 1.3f, 0f, -0.85f - row * 1.5f);

    void Soldier(int row, int col, bool drummer, Vector3? at = null)
    {
        var e = Foe("cultist", at ?? (drummer ? DrumAt + new Vector3(0f, 0f, -0.95f) : Slot(row, col))); if (e == null) return;
        var m = new Man { E = e, Row = row, Col = col, Drummer = drummer, Side = col % 2 == 0 ? -1f : 1f }; Line.Add(m);
        e.Target = _p; e.BlowScale = Constants.DoorBlow; e.SetMeta("role_name", drummer ? "Drummer" : "Shield bearer"); e.Health.Rescale(e.Health.MaxHealth * Constants.DoorHealth);
        var was = e.Health.SourceMultiplier; e.Health.SourceMultiplier = src => (was?.Invoke(src) ?? 1f) * Guard(m, src);
        e.Health.OnDamaged += (amt, _) => { if (amt > 0f && m.S == St.Lean) Turn(m); };
        foreach (var o in Line) if (o != m && IsInstanceValid(o.E)) e.AddCollisionExceptionWith(o.E);
        if (!drummer)
        {
            m.Board = ProxyArt.Mark(new Node3D { Name = "Board" }); Dress(m.Board, Cube(0.95f, 1.35f, 0.07f), Vector3.Zero, Plain("#4A4F5A", 0.5f, 0.5f)); Dress(m.Board, Cube(0.12f, 1.35f, 0.1f), Vector3.Zero, Plain("#5E5C5A")); foreach (var n in m.Board.GetChildren()) ProxyArt.Mark(n);
            e.AddChild(m.Board); m.Board.Position = new(0f, 1f, -0.5f);
        }
        Still(e, Mathf.Pi);
    }
    /// <summary>What a blow counts for: nothing against the shields of a row that leans, more against its backs, most against somebody on the ground.</summary>
    public float Guard(Man m, Node src)
    {
        if (m.S is St.Held or St.Ring) return 0f;
        if (m.S == St.Down) return Constants.DoorDownMult;
        if (m.Drummer) return m.S == St.Lean ? Constants.DoorBack : 1f;   // no shield, and both hands full
        if (m.S != St.Lean || src is not Node3D n || !IsInstanceValid(n)) return 1f;
        var from = (n.GlobalPosition - m.E.GlobalPosition) with { Y = 0f }; if (from.Length() < 0.05f) return 1f;
        if (from.Normalized().Dot(GlobalBasis.Z) < 0.25f) return Constants.DoorBack;
        Once(StoryDraft.DoorFront); return 0f;
    }
    /// <summary>Struck from behind: that row lets go of the door and turns round. The drummer drops his sticks.</summary>
    void Turn(Man m)
    {
        if (m.Drummer) { Loose(m); Once(StoryDraft.DoorNoDrum); return; }
        Once(StoryDraft.DoorTurn); foreach (var o in Leaning.Where(o => o.Row == m.Row).ToList()) Loose(o);
    }
    void Loose(Man m)
    {
        if (m.S == St.Loose || !Up(m.E)) return;
        m.S = St.Loose; m.E.SteerAdd = Vector3.Zero; m.E.Freeze_(false); m.E.Blind = false; Wake(m.E);
    }
    void Wake(EnemyAI e) { e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f; if (e.State is AiState.Idle or AiState.Patrol or AiState.Search or AiState.GiveUp) e.Enter(AiState.Chase); }
    /// <summary>The row that leans now: the first that still has somebody in it.</summary>
    public int Front => Leaning.Select(m => m.Row).DefaultIfEmpty(-1).Min();

    // ------------------------------------------------------------------ the door
    /// <summary>The bar comes out. On the beat the row that leans falls in; off it, they walk in.</summary>
    public bool Pull()
    {
        if (Open || !Live) return false;
        bool caught = Heaving; Swing(); int row = Front;
        if (row >= 0)
        {
            var front = Leaning.Where(m => m.Row == row).ToList();
            if (caught) { foreach (var m in front) Fall(m); Dropped += front.Count; Tell?.Invoke(StoryDraft.DoorFell); }
            else { foreach (var m in front) Loose(m); Walked += front.Count; _openFor = Constants.DoorStartle - Constants.DoorFollow; Tell?.Invoke(StoryDraft.DoorWalked); }
        }
        return true;
    }
    void Swing() { Open = true; _openFor = 0f; _heave = 0f; _shut.GetChild<CollisionShape3D>(0).SetDeferred("disabled", true); _bar.Visible = false; Remiris.Audio.AudioHooks.Play("rock_impact", W(BarAt)); }
    void Fall(Man m) { m.S = St.Down; m.T = Constants.DoorSprawl; m.E.Freeze_(true); m.E.SteerAdd = Vector3.Zero; }
    /// <summary>The bar gave way under them.</summary>
    void Give()
    {
        Burst++; Swing(); Tell?.Invoke(StoryDraft.DoorBurst); int row = Front; foreach (var m in Leaning.Where(m => m.Row <= row + 1).ToList()) Loose(m);
        if (Me.Z > 0f && Me.Z < 3.2f && Mathf.Abs(Me.X) < DoorHalf) _p.TakeHit(Constants.DoorSlam, W(Vector3.Back) - W(Vector3.Zero) + Vector3.Up * 3f, this);
    }
    bool WayClear => !Line.Any(m => Up(m.E) && m.S != St.Lean && Mathf.Abs(L(m.E).Z) < 1.6f && Mathf.Abs(L(m.E).X) < DoorHalf) && !(HulkUp && Mathf.Abs(L(Hulk).Z) < 2.4f) && !(Mathf.Abs(Me.Z) < 1.2f && Mathf.Abs(Me.X) < DoorHalf && Me.Y < 2f) && _hulkRun <= 0f;
    void Shut() { Open = false; Bar = Mathf.Max(Bar, Constants.DoorBarAgain); _shut.GetChild<CollisionShape3D>(0).SetDeferred("disabled", false); _bar.Visible = true; if (DrumBeats) _beat = _rng.RandfRange(Constants.DoorGapMin, Constants.DoorGapMax); Once(StoryDraft.DoorShut); }

    // ------------------------------------------------------------------ the drum
    /// <summary>The player's own beat. The line leans for whoever plays.</summary>
    public bool Beat()
    {
        if (DrumBeats || _beat > 0f || Heaving || _hulkRun > 0f || !Live || Duel) return false;
        DrumMine = _mine = true; Beats++; _beat = Constants.DoorTell; Remiris.Audio.AudioHooks.Play("hit_heavy", W(DrumAt)); Once(StoryDraft.DoorYourDrum); return true;
    }
    void Heave()
    {
        Remiris.Audio.AudioHooks.Play("hit_heavy", W(DrumAt)); bool mine = _mine; _mine = false; if (!mine) _beat = _rng.RandfRange(Constants.DoorGapMin, Constants.DoorGapMax);
        if (Front < 0) { if (HulkUp && !Loosed && Hulk.FrozenByDirector) RunHulk(); if (mine && !Open) Swing(); return; }
        if (Open) return;
        _heave = Constants.DoorHeave; Heaves++; Remiris.Audio.AudioHooks.Play("hulk_scrape", W(BarAt));
        if (mine) { Pull(); return; }   // whoever holds the door from inside knows a beat when they hear one by now
        Bar -= Constants.DoorBite * Mathf.Max(0.3f, 1f - Constants.DoorBrace * Friends.Count(f => f.On == null)); if (Bar <= 0f) { _heave = 0f; Give(); }
    }

    // ------------------------------------------------------------------ the Hulk
    /// <summary>It has come through and fights like any other now.</summary>
    public bool Loosed { get; private set; }
    void RunHulk() { _hulkRun = 0.01f; _hulkHit = false; HulkRan = true; Remiris.Audio.AudioHooks.Play("hulk_roar", Hulk.GlobalPosition); Tell?.Invoke(StoryDraft.DoorHulk); }
    void HulkTick(float d)
    {
        if (Loosed) { Across(Hulk); return; }
        if (_hulkRun <= 0f) { if (Hulk.Health.Current < Hulk.Health.MaxHealth - 0.5f) FreeHulk(); return; }   // struck where it stands: it has had enough of waiting
        _hulkRun += d; var at = L(Hulk);
        if (_hulkRun < Constants.DoorHulkWind || Mathf.Abs(at.X) > 0.35f && at.Z < -4f)
        {   // to the middle of the plaza, then head down
            var to = (new Vector3(0f, 0f, -7.6f) - at) with { Y = 0f }; Hulk.SteerAdd = to.Length() > 0.3f ? to.Normalized() * 5f : Vector3.Zero; Hulk.SetYawForTest(to.Length() > 0.6f ? Mathf.Atan2(-to.X, -to.Z) : Mathf.Pi); return;
        }
        Hulk.SetYawForTest(Mathf.Pi); Hulk.SteerAdd = new(0f, 0f, Constants.DoorHulkPace);
        if (!_hulkHit && Flat(Me - at) < 1.6f && Me.Y < 2f) { _hulkHit = true; _p.TakeHit(Constants.DoorHulkBlow, (GlobalBasis.Z * 6f) + Vector3.Up * 4f, Hulk); }
        if (!Open && at.Z > -1.9f)
        {   // there is still a door
            Bar -= Constants.DoorHulkBite; Remiris.Audio.AudioHooks.Play("rock_impact", W(BarAt)); if (Bar <= 0f) { Give(); FreeHulk(); return; }
            _hulkRun = 0f; Hulk.GlobalPosition = W(at with { Z = -2.6f }); Still(Hulk, Mathf.Pi); Tell?.Invoke(StoryDraft.DoorHulkShut); return;
        }
        if (at.Z > Yard - 2.6f || _hulkRun > 9f)
        {   // nothing in its way but the trough
            Hulk.Health.Damage(Hulk.Health.MaxHealth * Constants.DoorHulkFall, null); Remiris.Audio.AudioHooks.Play("rock_impact", Hulk.GlobalPosition); Tell?.Invoke(StoryDraft.DoorTrough); FreeHulk(); if (HulkUp) Hulk.StunFor(Constants.DoorHulkDaze);
        }
    }
    void FreeHulk() { _hulkRun = 0f; Loosed = true; if (!HulkUp) return; Hulk.SteerAdd = Vector3.Zero; Hulk.Freeze_(false); Hulk.Blind = false; Wake(Hulk); }

    /// <summary>Somebody loose on the other side of the wall from the player: through the door if it is open, else to wait before it.</summary>
    void Across(EnemyAI e)
    {
        var at = L(e); var me = Me; bool same = me.Z > 0f == at.Z > 0f || Mathf.Abs(at.Z) < 1.9f && Mathf.Abs(at.X) < DoorHalf && Open && Mathf.Abs(me.X) < DoorHalf + 2f; if (me.Y > 1.6f && at.Y < 1.5f) same = false;
        if (same) { if (e.Blind) { e.Blind = false; e.DropErrand(); } Wake(e); return; }
        if (e.State is AiState.Stunned or AiState.Staggered) return;
        if (!e.Blind) { e.Blind = true; e.Enter(AiState.Idle); }
        float s = at.Z > 0f ? 1f : -1f; float x = Mathf.Clamp(at.X, -1.4f, 1.4f);
        e.RunTo(W(!Open || me.Y > 1.6f ? new(Mathf.Clamp(me.X, -12f, 12f), 0f, s * 3.4f) : Mathf.Abs(at.X) > DoorHalf - 0.9f && Mathf.Abs(at.Z) < 3.4f ? new(x, 0f, s * 3.6f) : Mathf.Abs(at.X) > DoorHalf - 0.9f ? new(x, 0f, s * 3.2f) : new(x, 0f, -s * 2.4f)));
    }

    // ------------------------------------------------------------------ the duel
    void StartDuel()
    {
        if (_p != null && IsInstanceValid(_p) && !_p.Health.IsDead) _p.Health.Heal(Mathf.Max(0f, _p.Health.MaxHealth * Constants.DoorBreath - _p.Health.Current));   // 12/31: he waits for them to get their breath
        Duel = true; _heave = 0f; _beat = 0f; _fist = 0f; if (!Open) Swing();
        var ring = Left.ToList(); int n = ring.Count, i = 0;
        foreach (var m in ring)
        {   // they lock shields round the two of them and take no part
            m.S = St.Ring; var e = m.E; m.T = Mathf.Tau * (i++ + 0.5f) / Mathf.Max(6, n); e.Health.GodMode = true; e.RemoveFromGroup("enemy"); e.CollisionLayer = 0; e.AddCollisionExceptionWith(_p); if (e.HasToken) AttackToken.Release(e); Still(e, Mathf.Pi);
        }
        if (HulkUp) { Still(Hulk, Mathf.Pi); Hulk.Health.GodMode = true; Hulk.RemoveFromGroup("enemy"); Loosed = false; _hulkRun = 0f; }
        RingLeft = n; Tell?.Invoke(n == 0 ? StoryDraft.DoorAlone : StoryDraft.DoorRing);
        WadeBody.Visible = false; if (SpawnWade != null) (Wade, WadeRunner) = SpawnWade(W(WadeAt + Vector3.Up * 0.05f)); if (Wade == null) return;
        Wade.Health.LethalGuard = (_, _) => { Yield(); return true; };
    }
    /// <summary>How many of his line stood round the duel.</summary>
    public int RingLeft { get; private set; }
    /// <summary>He goes down on one knee.</summary>
    public void Yield()
    {
        if (Won) return;
        var at = L(Wade) with { Y = 0f }; var to = (Me - at) with { Y = 0f }; WadeBody.Position = at; if (to.Length() > 0.2f) WadeBody.Rotation = new(0f, Mathf.Atan2(-to.X, -to.Z), 0f); WadeBody.Visible = true; _kneel = 1f; Won = true; Live = false;
        Wade.Health.GodMode = true; Wade.Visible = false; Wade.CollisionLayer = 0; Wade.Freeze_(true); Wade.Blind = true; Wade.RemoveFromGroup("enemy"); WadeRunner?.SetProcess(false); WadeRunner?.SetPhysicsProcess(false); Prompt?.Invoke("");
        foreach (var r in GetTree().GetNodesInGroup("shield_row")) r.QueueFree();
    }
    public void DebugBreakLine() { foreach (var m in Left.ToList()) m.E.Health.Damage(1e6f, null); if (HulkUp) Hulk.Health.Damage(1e6f, null); }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        _swing = Mathf.MoveToward(_swing, Open ? 1f : 0f, d * (Open ? 5f : 1.6f)); float lean = Heaving && !Open ? 0.05f : 0f; _leaf[0].Rotation = new(0f, -_swing * 1.75f - lean, 0f); _leaf[1].Rotation = new(0f, _swing * 1.75f + lean, 0f);
        _bar.Position = _bar.Position with { Z = 0.3f + (Heaving ? 0.1f : 0f) }; _bar.Rotation = new(0f, 0f, (1f - Bar) * 0.05f);
        foreach (var m in Line) Pose(m, d);
        foreach (var f in Friends) FriendTick(f, d);
        if (_p == null || !IsInstanceValid(_p) || !Live || _p.CutsceneLock) return;
        Seconds += d; _rest -= d; bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use; DebugUse = false;
        if (Duel) { Prompt?.Invoke(""); DuelTick(); return; }
        if (_heave > 0f) _heave -= d;
        bool beats = DrumBeats || _mine; if (beats && !(Front < 0 && _hulkRun > 0f)) { _beat -= d; if (_beat <= 0f) { _beat = 0f; Heave(); } }
        else if (!beats) _beat = 0f;   // no drummer: the drum is free for whoever takes it
        _fist = Mathf.MoveToward(_fist, Raised && !_mine ? 1f : 0f, d * 5f); if (Raised && !_mine) Once(StoryDraft.DoorFist);
        Hands(pressed);
        if (Open)
        {
            _openFor += d; if (_openFor > Constants.DoorStartle && Front >= 0 && !DrumMine) { int row = Front; foreach (var m in Leaning.Where(m => m.Row == row).ToList()) Loose(m); _openFor = Constants.DoorStartle - Constants.DoorFollow; Once(StoryDraft.DoorNext); }
            else if (_openFor > Constants.DoorShutAfter && (Front >= 0 || HulkUp && !Loosed) && WayClear && Friends.Any(f => f.On == null) && Me.Z > 0f | DrumMine) Shut();
        }
        foreach (var m in Line) if (Up(m.E)) Tick(m, d);
        if (HulkUp) HulkTick(d);
        if (Broken) Once(StoryDraft.DoorBroken);
        if (Flat(Me - WadeAt) < Constants.DoorDuelNear && Me.Y < 2f) StartDuel();
    }

    void Hands(bool pressed)
    {
        string key = Remiris.UI.Keys.Bracket(InputActions.Use), prompt = "";
        if (!Open && Flat(Me - BarAt) < 2f && Me.Z > 0f && Me.Y < 2f) { prompt = $"{key} {StoryDraft.DoorPull}"; if (pressed) Pull(); }
        else if (!DrumBeats && Flat(Me - DrumAt) < 1.9f && (Front >= 0 || HulkUp && !Loosed)) { prompt = $"{key} {StoryDraft.DoorBeat}"; if (pressed) Beat(); }
        Prompt?.Invoke(prompt);
    }

    void Tick(Man m, float d)
    {
        var e = m.E; var at = L(e);
        switch (m.S)
        {
            case St.Lean when !m.Drummer:
            {   // up to the door behind whoever is in front; back on the raised fist, forward on the beat
                int rank = Leaning.Where(o => o.Col == m.Col && o.Row < m.Row).Count(); var to = Slot(Open ? rank + 1 : rank, m.Col) + new Vector3(0f, 0f, Raised ? -0.45f : 0f); var go = (to - at) with { Y = 0f };
                e.SteerAdd = go.Length() > 0.08f ? go.Normalized() * Mathf.Min(Heaving || Raised ? 3.5f : 2.2f, go.Length() * 6f) : Vector3.Zero; if (e.State != AiState.Idle) Still(e, Mathf.Pi); e.SetYawForTest(Mathf.Pi); break;
            }
            case St.Down:
                m.T -= d; e.SteerAdd = at.Z < 2.2f + m.Col % 2 * 1.1f && m.T > Constants.DoorSprawl - 1.2f ? new Vector3(0f, 0f, 5f) : Vector3.Zero; if (e.State != AiState.Idle) e.Enter(AiState.Idle);
                if (m.T <= 0f && !Friends.Any(f => f.On == m)) Loose(m); break;
            case St.Loose: Across(e); break;
        }
    }
    void Pose(Man m, float d)
    {
        if (!IsInstanceValid(m.E) || m.E.Health.IsDead) return;
        float tip = m.S == St.Down ? -1.45f : m.S == St.Lean && !m.Drummer && !Open ? (Heaving ? -0.32f : Raised ? 0.16f : -0.12f) : 0f; bool sits = m.S == St.Held;
        if (m.E.GetNodeOrNull<Node3D>(ProxyArt.LookName) is { } look) { look.Rotation = look.Rotation with { X = Mathf.LerpAngle(look.Rotation.X, tip, Mathf.Min(1f, d * 9f)) }; look.Position = look.Position.Lerp(new(0f, m.S == St.Down ? 0.25f : sits ? -0.55f : 0f, 0f), Mathf.Min(1f, d * 9f)); }
        if (m.Board != null) { bool up = m.S is St.Lean or St.Ring; m.Board.Visible = m.S != St.Held; m.Board.Position = m.Board.Position.Lerp(m.S == St.Down ? new(0.3f, 0.08f, -1.5f) : up ? new(0f, 1f, -0.52f) : new(-0.45f, 0.9f, -0.1f), Mathf.Min(1f, d * 9f)); m.Board.Rotation = new(m.S == St.Down ? -1.5f : up && tip != 0f ? tip * 0.5f : 0f, up || m.S == St.Down ? 0f : 1.4f, 0f); }
    }

    /// <summary>One of those who came: at the door, or on somebody's back with a rope.</summary>
    void FriendTick(Friend f, float d)
    {
        if (f.On is { } had && (!Up(had.E) || had.S != St.Down)) { f.On = null; f.Tie = 0f; }
        if (f.On == null && Live && !Duel) f.On = Line.Where(m => Up(m.E) && m.S == St.Down && L(m.E).Z > 0.9f && !Friends.Any(o => o.On == m)).OrderBy(m => Flat(L(m.E) - f.Node.Position)).FirstOrDefault();
        var to = f.On != null ? L(f.On.E) + new Vector3(0f, 0f, 0.5f) : Open ? f.Home with { X = Mathf.Sign(f.Home.X) * (DoorHalf + 1.1f), Z = 2.9f + Mathf.Abs(f.Home.X) * 0.4f } : f.Home; to.Y = 0f;
        var go = to - f.Node.Position; float near = f.On != null ? 0.5f : 0.06f;
        if (go.Length() > near) { f.Node.Position += go.Normalized() * Mathf.Min(go.Length(), d * Constants.DoorFriendPace); if (go.Length() > 0.2f) f.Node.Rotation = new(0f, Mathf.LerpAngle(f.Node.Rotation.Y, Mathf.Atan2(-go.X, -go.Z), Mathf.Min(1f, d * 10f)), 0f); return; }
        if (f.On == null) { f.Node.Rotation = new(0f, Mathf.LerpAngle(f.Node.Rotation.Y, 0f, Mathf.Min(1f, d * 6f)), 0f); return; }
        if ((f.Tie += d) < Constants.DoorTie) return;
        var m2 = f.On; m2.S = St.Held; f.On = null; f.Tie = 0f; Tied++; Once(StoryDraft.DoorTied); var e = m2.E; Still(e, Mathf.Pi); e.Health.GodMode = true; e.RemoveFromGroup("enemy"); e.CollisionLayer = 0; e.AddCollisionExceptionWith(_p); e.GlobalPosition = W(new(4.6f + (Tied - 1) % 6 * 1.2f, 0.05f, 3.4f + (Tied - 1) / 6 * 1.3f));
    }

    void DuelTick()
    {
        foreach (var m in Line.Where(m => Up(m.E) && m.S == St.Ring))
        {
            var spot = WadeAt + new Vector3(Mathf.Sin(m.T), 0f, Mathf.Cos(m.T)) * (Constants.WadeRowRadius + 0.9f); var at = L(m.E); var go = (spot - at) with { Y = 0f }; var face = go.Length() > 0.5f ? go : (WadeAt - at) with { Y = 0f };
            m.E.SteerAdd = go.Length() > 0.15f ? go.Normalized() * Mathf.Min(6f, go.Length() * 5f) : Vector3.Zero; m.E.SetYawForTest(Mathf.Atan2(-face.X, -face.Z)); if (go.Length() > 0.5f && Mathf.Abs(at.Z) < 1f) m.E.SteerAdd = new(0f, 0f, -5f);
        }
        // the rows his file raises are only as many as he has people for
        var rows = GetTree().GetNodesInGroup("shield_row"); for (int i = RingLeft; i < rows.Count; i++) rows[i].QueueFree();
        if (Wade != null && IsInstanceValid(Wade))
        {
            var at = L(Wade); var keep = new Vector3(Mathf.Clamp(at.X, -12.5f, 12.5f), at.Y, Mathf.Clamp(at.Z, Plaza + 1.5f, -3f)); if (Flat(keep - at) > 0.01f) Wade.GlobalPosition = W(keep);
        }
    }
}
