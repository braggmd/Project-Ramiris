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
using Remiris.World;

namespace Remiris.Levels;

/// <summary>12/31 [DRAFT - Claude, PROTOTYPE numbers]: the Monastery of the Pin, the night the Cult comes for the rite (quest q_main_sc_3_05,
/// encounter enc_3_05, "Hold the monastery"). A yard in the snow with a bell in the middle and three rooms round it. The rite's pages
/// lie in the north room.
///
/// The firm rule: THRALLS GO TO WHERE A LAMP BURNS. Each room has one lamp, and a raider walks to the nearest that is lit, finds nothing,
/// and puts it out. With no lamp lit they split up and search. They leave the player alone until the player hits one or stands in its way.
/// How a clever player uses it:
///   the planks hall   let them walk in after the lamp and bar the door. It holds three for a good while and more for less. Fire burns all
///                     that is inside, and the hall with it.
///   the cistern       its lamp hangs across an iced pool. The ice bears three. A Hulk is more than three.
///   the bell          whoever rings it has every raider in the yard for a few seconds, out of the pages and all in one place.
///   a cast            fire and light set a lamp burning from across the yard; cold and Thrum blow it out.
///   the Warden        keeps a mind, so he looks for what somebody hid: he goes to the lamp that was put out by hand last. The bell is a
///                     challenge, and he answers it.
/// A pocket place (Story/CampaignMonastery.cs). Local axes: the gate is at +z, the rite room at -z, the hall at -x, the cistern at +x.
/// Numbers: Constants Mon*. Tests: tag monastery.</summary>
public partial class Monastery : Node3D
{
    public enum Hall { Rite, Planks, Cistern }
    public const float Half = 14f, High = 5f, DoorHigh = 3.2f, DoorHalf = 1.4f;
    public static readonly Vector3 StartAt = new(0f, 0f, -8f), GateAt = new(0f, 0f, 19.5f), BellAt = Vector3.Zero, PoolAt = new(20.6f, 0f, 0f);
    public const float PoolR = 3.7f;
    public const string KeeperWho = "Lamp-keeper", SaiyaWho = "Saiya";

    public sealed class Room
    {
        public Hall Kind; public Vector3 Dir; public float Deep, Wide; public Vector3 LampAt; public bool Lit = true;
        public OmniLight3D Light, Spill; public StandardMaterial3D Flame;
        public Vector3 Door => Dir * Half;
        public Vector3 Out => Dir * (Half - 1.8f);
        public Vector3 In => Dir * (Half + 1.8f);
        public Vector3 Centre => Dir * (Half + Deep * 0.5f);
    }
    public readonly List<Room> Rooms = new();
    public Room this[Hall h] => Rooms[(int)h];
    public readonly List<EnemyAI> Raiders = new();
    public EnemyAI Warden { get; private set; }
    public Node3D Saiya, Keeper;
    public int Pages { get; private set; } = Constants.MonPages;
    public int Wave { get; private set; }
    public bool Live { get; private set; }
    public bool Won { get; private set; }
    public bool Stripped => Pages <= 0;
    public float Seconds { get; private set; }
    public float NextIn { get; private set; }
    // the planks hall's door
    public bool Barred { get; private set; }
    public bool BarBroken { get; private set; }
    public float Bar { get; private set; } = 1f;
    public bool HallBurnt { get; private set; }
    public float Fire { get; private set; }
    // the pool
    public bool IceOpen => _open > 0f;
    // what the night came to
    public int Drowned { get; private set; }
    public int BurntIn { get; private set; }
    public int ShutIn { get; private set; }
    public int Rung { get; private set; }
    public int LampsByCast { get; private set; }
    /// <summary>The room whose lamp a hand (or a cast of the player's) put out last. A Warden goes looking there.</summary>
    public Room Hidden { get; private set; }
    public Func<string, Vector3, string, EnemyAI> SpawnFoe;
    public Action<string> Tell, Prompt;
    public bool DebugUse, DebugBlade, Still;

    sealed class Mind { public float Rouse, Look, Take; public Room At; public Vector3 Last; public bool Answered; }
    readonly Dictionary<ulong, Mind> _minds = new();
    PlayerController _p; bool _hooked, _useWas, _bladeWas, _toldLure, _toldIce, _toldWarden, _toldPages; float _think, _open, _pull, _bellRest, _burn, _swing, _load;
    Node3D _doorLeaf, _bell, _ice, _fireLooks; CollisionShape3D _doorShape; readonly List<Node3D> _shelf = new(); MeshInstance3D _water;

    public static Monastery Raise(Node parent, Vector3 at, PlayerController p)
    {
        var r = new Monastery { Name = "Monastery", _p = p };
        parent.AddChild(r); r.GlobalPosition = at; r.Build();
        return r;
    }
    public Vector3 W(Vector3 l) => ToGlobal(l);
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static bool Up(EnemyAI e) => e != null && IsInstanceValid(e) && !e.Health.IsDead;
    static bool Heavy(EnemyAI e) => e.Def.Id.Contains("hulk");
    Vector3 Me => _p != null && IsInstanceValid(_p) ? ToLocal(_p.GlobalPosition) : Vector3.Zero;
    Vector3 L(EnemyAI e) => ToLocal(e.GlobalPosition);
    public IEnumerable<EnemyAI> Foes() => Raiders.Where(Up);
    /// <summary>Those that are coming for the player now.</summary>
    public IEnumerable<EnemyAI> Loose() => Foes().Where(e => !e.HasMeta("calm") && !Held(e));
    public Room RoomOf(Vector3 l) => Rooms.FirstOrDefault(r => l.Dot(r.Dir) > Half && Mathf.Abs(l.Dot(Side(r))) < r.Wide * 0.5f + 0.4f);
    static Vector3 Side(Room r) => r.Dir.Cross(Vector3.Up).Normalized();
    /// <summary>Behind the barred door of the planks hall.</summary>
    public bool Held(EnemyAI e) => Barred && RoomOf(L(e)) == this[Hall.Planks];
    public bool OnIce(Vector3 l) => !IceOpen && Flat(l - PoolAt) < PoolR && l.Y < 1f;

    // ------------------------------------------------------------------ building
    void Solid(string name, Vector3 size, Vector3 at, Material m, float yaw = 0f)
    {
        var b = new StaticBody3D { Name = name, Position = at, RotationDegrees = new(0f, yaw, 0f) }; AddChild(b);
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } }); b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m } });
    }
    static MeshInstance3D Dress(Node3D on, Mesh mesh, Vector3 at, Material m, Vector3 rot = default) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = m, Position = at, RotationDegrees = rot }; on.AddChild(n); return n; }

    void Build()
    {
        var snow = BreakIn.Rough("#A8B2BE", "#8A96A6"); var stone = BreakIn.Rough("#7A7770", "#57544F"); var dark = BreakIn.Rough("#4A4742", "#33312E"); var wood = BreakIn.Rough("#6B4F35", "#4E3A28"); var straw = BreakIn.Rough("#B49A5E", "#8A7444");
        var bronze = new StandardMaterial3D { AlbedoColor = new Color("#7E6233"), Roughness = 0.4f, Metallic = 0.7f };
        Solid("Ground", new(90f, 1f, 90f), new(0f, -0.5f, 0f), snow);
        Rooms.Add(new Room { Kind = Hall.Rite, Dir = Vector3.Forward, Deep = 8f, Wide = 9f, LampAt = new(-3.4f, 0f, -20.6f) });
        Rooms.Add(new Room { Kind = Hall.Planks, Dir = Vector3.Left, Deep = 11f, Wide = 9f, LampAt = new(-24f, 0f, 0f) });
        Rooms.Add(new Room { Kind = Hall.Cistern, Dir = Vector3.Right, Deep = 13f, Wide = 8f, LampAt = new(26f, 0f, 0f) });
        foreach (var r in Rooms)
        {
            var side = Side(r); float yaw = Mathf.RadToDeg(Mathf.Atan2(r.Dir.X, r.Dir.Z)); float wing = Half - DoorHalf + 0.5f;
            foreach (float s in new[] { -1f, 1f })
            {
                Solid("YardWall", new(wing, High, 1f), r.Dir * (Half + 0.0f) + side * s * (DoorHalf + wing * 0.5f) + Vector3.Up * High * 0.5f, stone, yaw);
                Solid("SideWall", new(0.7f, High - 0.6f, r.Deep), r.Centre + side * s * (r.Wide * 0.5f + 0.35f) + Vector3.Up * (High - 0.6f) * 0.5f, r.Kind == Hall.Planks ? wood : dark, yaw);
            }
            Solid("Lintel", new(DoorHalf * 2f, High - DoorHigh, 1f), r.Dir * Half + Vector3.Up * (DoorHigh + (High - DoorHigh) * 0.5f), stone, yaw);
            Solid("EndWall", new(r.Wide + 1.4f, High - 0.6f, 0.7f), r.Dir * (Half + r.Deep + 0.35f) + Vector3.Up * (High - 0.6f) * 0.5f, r.Kind == Hall.Planks ? wood : dark, yaw);
            Solid("Roof", new(r.Wide + 1.8f, 0.4f, r.Deep), r.Centre + Vector3.Up * (High - 0.4f), dark, yaw);
            Dress(this, new BoxMesh { Size = new(r.Wide + 2.2f, 0.3f, r.Deep + 0.6f) }, r.Centre + Vector3.Up * (High - 0.05f), snow, new(0f, yaw, 0f));
            Dress(this, new BoxMesh { Size = new(r.Wide, 0.04f, r.Deep + 0.6f) }, r.Centre + Vector3.Up * 0.015f, r.Kind == Hall.Planks ? wood : dark, new(0f, yaw, 0f));
            // the lamp: a tall stand with a glass, and its light falls out of the door into the yard
            r.Flame = new StandardMaterial3D { AlbedoColor = new Color("#FFD48A"), EmissionEnabled = true, Emission = new Color("#FFC46A"), EmissionEnergyMultiplier = 2.4f };
            var post = new StaticBody3D { Name = "Lamp" + r.Kind, Position = r.LampAt }; AddChild(post); post.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.18f, Height = 1.8f }, Position = Vector3.Up * 0.9f });
            Dress(post, new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.2f, Height = 1.7f, RadialSegments = 8 }, Vector3.Up * 0.85f, bronze);
            Dress(post, new CylinderMesh { TopRadius = 0.16f, BottomRadius = 0.2f, Height = 0.42f, RadialSegments = 10 }, Vector3.Up * 1.9f, r.Flame);
            Dress(post, new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.26f, Height = 0.2f, RadialSegments = 10 }, Vector3.Up * 2.2f, bronze);
            // a pane over the door on the yard side, lit from within: from anywhere in the yard you can see which lamps burn
            foreach (float s in new[] { -0.62f, 0f, 0.62f }) Dress(this, new BoxMesh { Size = new(0.5f, 0.7f, 0.08f) }, r.Dir * (Half - 0.53f) + side * s + Vector3.Up * (DoorHigh + 0.75f), r.Flame, new(0f, yaw, 0f));
            Dress(this, new BoxMesh { Size = new(2.1f, 0.12f, 0.2f) }, r.Dir * (Half - 0.55f) + Vector3.Up * (DoorHigh + 0.32f), bronze, new(0f, yaw, 0f));
            AddChild(r.Spill = new OmniLight3D { Position = r.Dir * (Half - 1.6f) + Vector3.Up * 2.6f, LightColor = new Color("#FFC98A"), LightEnergy = 2f, OmniRange = 8f });
            AddChild(r.Light = new OmniLight3D { Position = r.LampAt + Vector3.Up * 2.4f, LightColor = new Color("#FFC98A"), LightEnergy = 2.6f, OmniRange = 13f });
        }
        // the gate wall, with its doors already off: they came through those last week
        foreach (float s in new[] { -1f, 1f }) Solid("GateWall", new(Half - 2f + 0.5f, High, 1f), new(s * (2f + (Half - 1.5f) * 0.5f), High * 0.5f, Half), stone);
        Solid("GateArch", new(4f, 1f, 1.2f), new(0f, High - 0.5f, Half), stone);
        foreach (float s in new[] { -1f, 1f }) Solid("RoadBank", new(1f, 3f, 12f), new(s * 6f, 1.5f, Half + 6.5f), snow);
        Solid("RoadEnd", new(13f, 6f, 1f), new(0f, 3f, Half + 12.5f), snow);
        AddChild(new Label3D { Text = "THE MONASTERY OF THE PIN\nVisitors by appointment.", FontSize = 48, PixelSize = 0.006f, Modulate = new Color("#E8DCC0"), DoubleSided = false, Position = new(0f, 4.5f, Half - 0.65f), RotationDegrees = new(0f, 180f, 0f) });

        // the bell in its frame, four posts a body can walk between
        foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) Solid("BellPost", new(0.24f, 3.8f, 0.24f), new(x * 1.5f, 1.9f, z * 1.5f), wood);
        Dress(this, new BoxMesh { Size = new(3.6f, 0.26f, 0.3f) }, Vector3.Up * 3.9f, wood); foreach (float z in new[] { -1.5f, 1.5f }) Dress(this, new BoxMesh { Size = new(3.4f, 0.22f, 0.22f) }, new(0f, 3.7f, z), wood);
        Dress(this, new PrismMesh { Size = new(4.2f, 1.2f, 4.2f) }, Vector3.Up * 4.6f, snow);
        AddChild(_bell = new Node3D { Name = "Bell", Position = Vector3.Up * 3.7f });
        Dress(_bell, new CylinderMesh { TopRadius = 0.32f, BottomRadius = 0.72f, Height = 1.1f, RadialSegments = 18 }, Vector3.Down * 0.75f, bronze); Dress(_bell, new CylinderMesh { TopRadius = 0.02f, BottomRadius = 0.02f, Height = 1.2f, RadialSegments = 5 }, Vector3.Down * 1.8f, straw);

        // the planks hall: benches along the walls, straw, and a door with a bar on the yard side
        foreach (float s in new[] { -1f, 1f }) { Solid("Bench", new(7f, 0.5f, 0.7f), new(-19.5f, 0.25f, s * 3.8f), wood); Dress(this, new BoxMesh { Size = new(6f, 0.12f, 1.2f) }, new(-19.5f, 0.08f, s * 2.6f), straw); }
        var leaf = new AnimatableBody3D { Name = "HallDoor", SyncToPhysics = false, Position = new(-Half + 0.1f, DoorHigh * 0.5f, 0f) }; AddChild(leaf); _doorLeaf = leaf;
        leaf.AddChild(_doorShape = new CollisionShape3D { Shape = new BoxShape3D { Size = new(0.35f, DoorHigh, DoorHalf * 2f) }, Disabled = true });
        Dress(leaf, new BoxMesh { Size = new(0.2f, DoorHigh, DoorHalf * 2f) }, Vector3.Zero, wood); Dress(leaf, new BoxMesh { Size = new(0.16f, 0.24f, DoorHalf * 2f + 0.8f) }, new(0.2f, 0f, 0f), bronze);
        AddChild(_fireLooks = new Node3D { Name = "HallFire", Visible = false });
        var flame = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(1f, 0.52f, 0.14f, 0.75f) };
        var core = (StandardMaterial3D)flame.Duplicate(); core.AlbedoColor = new Color(1f, 0.86f, 0.4f, 0.8f); flame.BlendMode = core.BlendMode = BaseMaterial3D.BlendModeEnum.Add; flame.CullMode = core.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        for (int i = 0; i < 44; i++)
        {   // many thin tongues along the straw, leaning every way
            float h = 0.7f + i * 7 % 5 * 0.3f, x = -15.2f - i * 0.21f, z = (i % 2 == 0 ? 1f : -1f) * (2.5f + i * 3 % 4 * 0.3f);
            Dress(_fireLooks, new PrismMesh { Size = new(0.34f, h, 0.02f), LeftToRight = 0.3f + i % 3 * 0.2f }, new(x, h * 0.5f, z), i % 3 == 0 ? core : flame, new(0f, i * 53f, i % 5 * 5f - 10f));
        }
        _fireLooks.AddChild(new OmniLight3D { Position = new(-19.5f, 2.4f, 0f), LightColor = new Color("#FF8A3A"), LightEnergy = 5f, OmniRange = 14f });

        // the cistern: a pool from wall to wall between the door and the lamp
        _water = Dress(this, new CylinderMesh { TopRadius = PoolR, BottomRadius = PoolR, Height = 0.02f, RadialSegments = 36 }, PoolAt + Vector3.Up * 0.05f, new StandardMaterial3D { AlbedoColor = new Color("#0C1A22"), Roughness = 0.06f, Metallic = 0.3f });
        AddChild(_ice = new Node3D { Name = "Ice", Position = PoolAt });
        Dress(_ice, new CylinderMesh { TopRadius = PoolR, BottomRadius = PoolR, Height = 0.05f, RadialSegments = 36 }, Vector3.Up * 0.075f, new StandardMaterial3D { AlbedoColor = new Color(0.68f, 0.84f, 0.92f, 0.82f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.12f });
        AddChild(new Label3D { Text = "THREE AT A TIME.\nThe ice counts, even if you don't.", FontSize = 48, PixelSize = 0.0045f, Modulate = new Color("#BFE2F0"), DoubleSided = false, Position = new(Half - 0.6f, 2.3f, -2.9f), RotationDegrees = new(0f, -90f, 0f) });

        // the rite room: the pages on their shelf, Saiya beside them
        Solid("Shelf", new(4f, 1.1f, 0.7f), new(0.8f, 0.55f, -21.2f), wood);
        for (int i = 0; i < Constants.MonPages; i++)
        {
            var n = new Node3D { Position = new(-0.9f + i % 6 * 0.68f, 1.22f + i / 6 * 0.3f, -21.2f) }; AddChild(n); _shelf.Add(n);
            Dress(n, new CylinderMesh { TopRadius = 0.11f, BottomRadius = 0.11f, Height = 0.56f, RadialSegments = 8 }, Vector3.Zero, new StandardMaterial3D { AlbedoColor = new Color("#E4D6B0"), Roughness = 0.9f }, new(90f, 0f, 0f));
        }
        Saiya = Person(SaiyaWho, new(3.6f, 0f, -19.6f), new(-1f, 0f, 0.6f), HumanRig.CastLook(SaiyaWho) ?? new HumanRig.Look { Shirt = new Color("#7A4A5A"), Pants = new Color("#3A3236"), Hair = new Color("#2A2024") }, HumanRig.CastHeight(SaiyaWho, 1.68f));
        Keeper = Person(KeeperWho, new(1.7f, 0f, -6.4f), new(-1f, 0f, -0.9f), new HumanRig.Look { Shirt = new Color("#8A8270"), Coat = new Color("#5E5A50"), Pants = new Color("#4A463E"), Hair = new Color("#B8B4AA") }, 1.66f);

        // the yard's own light: two baskets by the gate and the moon on the snow
        foreach (float s in new[] { -1f, 1f })
        {
            Dress(this, new CylinderMesh { TopRadius = 0.4f, BottomRadius = 0.22f, Height = 0.9f, RadialSegments = 8 }, new(s * 4.4f, 0.45f, Half - 1.6f), dark);
            Dress(this, new SphereMesh { Radius = 0.34f, Height = 0.5f, RadialSegments = 8, Rings = 4 }, new(s * 4.4f, 0.95f, Half - 1.6f), new StandardMaterial3D { AlbedoColor = new Color("#7A2E14"), EmissionEnabled = true, Emission = new Color("#FF7A2A"), EmissionEnergyMultiplier = 1.8f });
            AddChild(new OmniLight3D { Position = new(s * 4.4f, 2.2f, Half - 1.8f), LightColor = new Color("#FFB070"), LightEnergy = 1.8f, OmniRange = 11f });
        }
        AddChild(new OmniLight3D { Name = "Moon", Position = new(0f, 11f, 0f), LightColor = new Color("#9FB8E0"), LightEnergy = 1.4f, OmniRange = 26f });
    }
    Node3D Person(string who, Vector3 at, Vector3 face, HumanRig.Look look, float tall)
    {
        var n = new Node3D { Name = who.Replace("-", "") + "Body", Position = at, Rotation = new(0f, Mathf.Atan2(-face.X, -face.Z), 0f) }; n.SetMeta("who", who); AddChild(n);
        HumanRig.MakeNpc(n, tall, look); return n;
    }

    // ------------------------------------------------------------------ the night
    public void Begin(bool early = false)
    {
        Live = true; Seconds = 0f; Wave = 0; NextIn = early ? Constants.MonPrepareEarly : Constants.MonPrepare;
        if (Keeper != null && IsInstanceValid(Keeper)) Keeper.Visible = false;   // in with the others
        if (!_hooked && _p?.Caster is { } caster) { _hooked = true; caster.HearCasts(this, OnCast); }
        Tell?.Invoke(StoryDraft.MonBegin);
    }
    void OnCast(Polarity pol, float charge, Vector3 end, Vector3 normal, bool hit) { if (IsInstanceValid(this) && Live) Cast(pol, end); }
    /// <summary>A cast that ends by a lamp lights it or blows it out; fire takes the planks hall and opens the ice; Thrum rings the bell.</summary>
    public void Cast(Polarity pol, Vector3 end)
    {
        var l = ToLocal(end); bool hot = pol is Polarity.Thermal or Polarity.Luminous;
        if (pol == Polarity.Resonant && Flat(l - BellAt) < 3f) { Ring(); return; }
        if (Rooms.FirstOrDefault(r => Flat(l - r.LampAt) < Constants.MonCastReach) is { } lamp && (hot || pol is Polarity.Kinetic or Polarity.Resonant) && lamp.Lit != hot) { LampsByCast++; SetLamp(lamp, hot, true); return; }
        if (pol == Polarity.Thermal && (RoomOf(l) == this[Hall.Planks] || Flat(l - this[Hall.Planks].Door) < 1.6f)) Ignite();   // through the door as well: it is old wood
        else if (pol == Polarity.Thermal && Flat(l - PoolAt) < PoolR + 0.6f) Crack();
        else if (pol == Polarity.Kinetic && IceOpen && Flat(l - PoolAt) < PoolR + 0.6f) _open = 0f;
    }
    public void SetLamp(Room r, bool lit, bool byHand)
    {
        if (r.Lit == lit || lit && r.Kind == Hall.Planks && HallBurnt) return;
        r.Lit = lit; r.Flame.EmissionEnergyMultiplier = lit ? 2.4f : 0.05f; r.Flame.AlbedoColor = lit ? new Color("#FFD48A") : new Color("#4A4236");
        if (byHand && !lit) Hidden = r; else if (lit && Hidden == r) Hidden = null;
        foreach (var m in _minds.Values) if (!lit && m.At == r) m.Look = 0f;
    }
    public bool Ring()
    {
        if (_bellRest > 0f) return false;
        _bellRest = Constants.MonBellRest; _pull = Constants.MonBellPull; _swing = 1f; Rung++;
        if (Up(Warden) && !Held(Warden)) { MindOf(Warden).Answered = true; Tell?.Invoke(StoryDraft.MonWardenBell); } else Tell?.Invoke(StoryDraft.MonBell);
        return true;
    }
    public bool SetBar(bool on)
    {
        if (BarBroken || HallBurnt || on == Barred) return false;
        if (on && Foes().Select(L).Append(Me).Any(l => Mathf.Abs(l.X + Half) < 0.9f && Mathf.Abs(l.Z) < DoorHalf + 0.3f)) { Tell?.Invoke(StoryDraft.MonBarBlocked); return false; }
        Barred = on; _doorShape.SetDeferred("disabled", !on);
        if (on && Foes().Count(Held) is var n and > 0) { ShutIn = Math.Max(ShutIn, n); Tell?.Invoke(n > Constants.MonBarBears || Foes().Any(e => Held(e) && Heavy(e)) ? StoryDraft.MonBarMany : StoryDraft.MonBarFew); }
        return true;
    }
    void Ignite()
    {
        if (HallBurnt || Fire > 0f) return;
        Fire = Constants.MonFire; _fireLooks.Visible = true; Tell?.Invoke(StoryDraft.MonFire);
    }
    /// <summary>The ice goes, and takes with it whoever stands there.</summary>
    public void Crack()
    {
        if (IceOpen) return;
        var on = Foes().Where(e => OnIce(L(e))).ToList(); bool me = OnIce(Me);
        _open = Constants.MonRefreeze; _ice.Visible = false;
        foreach (var e in on) { Drowned++; e.Health.Damage(1e6f, _p); }
        if (me)
        {
            _p.TakeHit(Constants.MonColdBath, Vector3.Zero, this);
            var away = (Me - PoolAt).Slide(Vector3.Up); if (away.Length() < 0.2f) away = Vector3.Left;
            away = Vector3.Right * (away.X >= 0f ? 1f : -1f); _p.TeleportTo(W(PoolAt + away * (PoolR + 0.9f) + Vector3.Up * 0.06f), _p.Rotation.Y);
        }
        if (on.Count > 0 || me) Tell?.Invoke(on.Count > 0 ? string.Format(StoryDraft.MonIce, on.Count) : StoryDraft.MonIceYou);
    }

    void NextWave()
    {
        Wave++; NextIn = Constants.MonWaveEvery;
        if (Still) return;
        string[] who = Wave switch
        {
            1 => new[] { "thrall_pack", "thrall_pack", "thrall_pack", "thrall_pack", "thrall_herald" },
            2 => new[] { "thrall_pack", "thrall_pack", "thrall_hulk_shield", "thrall_pack" },
            _ => new[] { "thrall_pack", "thrall_pack", "thrall_pack", "thrall_hulk", "thrall_warden" },
        };
        for (int i = 0; i < who.Length; i++) Raider(who[i], GateAt + new Vector3((i % 3 - 1) * 1.7f, 0.05f, i / 3 * 1.8f));
        Tell?.Invoke(Wave == 1 ? StoryDraft.MonWave1 : Wave == 2 ? StoryDraft.MonWave2 : StoryDraft.MonWave3);
    }
    public EnemyAI Raider(string def, Vector3 at)
    {
        var e = SpawnFoe != null ? SpawnFoe(def, W(at), "monastery") : EnemyAI.Spawn(this, def, W(at), 0f, null, "monastery");
        if (e == null) return null;
        e.Target = _p; e.BlowScale = Constants.MonBlow; e.Health.Rescale(e.Health.MaxHealth * (Heavy(e) ? Constants.MonHulkHealth : Constants.MonHealth));
        Raiders.Add(e); if (def == "thrall_warden") Warden = e;
        var m = MindOf(e); e.Health.OnDamaged += (amt, src) => { if (amt > 0f && src is PlayerController) m.Rouse = Constants.MonRouse; };
        return e;
    }
    Mind MindOf(EnemyAI e) { ulong id = e.GetInstanceId(); return _minds.TryGetValue(id, out var m) ? m : _minds[id] = new Mind { Look = Constants.MonLook }; }

    void Know(EnemyAI e)
    {
        if (e.Errand != null) e.DropErrand();
        e.RemoveMeta("calm");
        e.Sense.Awareness = 1f; e.Sense.LastKnown = _p.GlobalPosition; e.Sense.HasLastKnown = true; e.Sense.SinceSeen = 0f;
        if (e.State is AiState.Idle or AiState.Patrol or AiState.Suspicious or AiState.GiveUp or AiState.Search) e.Enter(AiState.Chase);
    }
    void Go(EnemyAI e, Vector3 local, float pace) { e.SetMeta("calm", true); e.ErrandPace = pace; e.RunTo(W(Via(L(e), local))); }
    /// <summary>The next point between two places here: a room is left and entered by the middle of its door.</summary>
    public Vector3 Via(Vector3 from, Vector3 to)
    {
        var a = RoomOf(from); var b = RoomOf(to);
        if (a == b) { if (a == null && from.Z > Half - 0.8f && to.Z < Half - 0.8f) return Mathf.Abs(from.X) < 1.2f ? new(0f, 0f, Half - 2.4f) : new(0f, 0f, Half + 1.4f); return a == null ? RoundBell(from, to) : to; }
        var r = a ?? b; float off = Mathf.Abs(from.Dot(Side(r))), t = from.Dot(r.Dir);
        if (a != null) return off > 0.8f && t > Half + 1.2f ? a.In : a.Out;
        if (from.Z > Half - 0.8f && b.Kind != Hall.Rite || from.Z > Half - 0.8f) return Mathf.Abs(from.X) < 1.2f ? new(0f, 0f, Half - 2.4f) : new(0f, 0f, Half + 1.4f);
        return off < 0.8f && t > Half - 3.2f ? b.In : RoundBell(from, b.Out);
    }
    /// <summary>The bell's frame stands in the middle of the yard: a line that crosses it goes round.</summary>
    static Vector3 RoundBell(Vector3 from, Vector3 to)
    {
        var d = (to - from).Slide(Vector3.Up); float len = d.Length(); if (len < 0.5f || Flat(to) < 3f) return to;
        d /= len; float t = -from.Slide(Vector3.Up).Dot(d); if (t < 0.4f || t > len - 0.4f) return to;
        var near = from.Slide(Vector3.Up) + d * t; if (near.Length() > 2.5f) return to;
        var side = near.Length() > 0.15f ? near.Normalized() : new Vector3(-d.Z, 0f, d.X);
        return side * 3.4f;
    }

    /// <summary>Where a thrall goes: the nearest lamp that burns, else its own share of the search. An open pool can't be crossed.</summary>
    public Room Wanted(EnemyAI e)
    {
        var l = L(e); var here = RoomOf(l);
        bool Reach(Room r) => !(r.Kind == Hall.Cistern && IceOpen && here != r) && !(r.Kind == Hall.Planks && (Barred && here != r || HallBurnt));
        float Way(Room r) => here == r ? 0f : Flat(r.Door - l) + (here != null ? 6f : 0f);
        if (Rooms.Where(r => r.Lit && Reach(r)).OrderBy(Way).FirstOrDefault() is { } lit) return lit;
        var dark = Rooms.Where(Reach).ToList(); int i = Raiders.IndexOf(e);
        return dark.Count == 0 ? this[Hall.Rite] : dark[(i + (int)(Seconds / Constants.MonSearch)) % dark.Count];
    }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        Looks(d);
        if (_p == null || !IsInstanceValid(_p) || !Live || _p.CutsceneLock) return;
        Seconds += d; _think -= d; _bellRest -= d; _pull -= d;
        bool think = _think <= 0f; if (think) _think = 0.25f;
        bool use = DebugUse || Input.IsActionPressed(InputActions.Use), pressed = use && !_useWas; _useWas = use;
        bool blade = DebugBlade || _p.BladeInMotion, struck = blade && !_bladeWas; _bladeWas = blade;
        DebugUse = DebugBlade = false;
        Hands(pressed, struck);
        if (Wave < Constants.MonWaves && ((NextIn -= d) <= 0f || Wave > 0 && NextIn > 4f && Foes().Count(e => !Held(e)) == 0)) { if (NextIn > 4f) NextIn = 4f; else NextWave(); }
        HallTick(d); IceTick(d);
        foreach (var e in Foes().ToList()) MindTick(e, d, think);
        if (Pages <= 0) { Live = false; return; }
        if (Wave >= Constants.MonWaves && !Still && Foes().All(Held)) { Won = true; Live = false; Prompt?.Invoke(""); Tell?.Invoke(Foes().Any() ? StoryDraft.MonDawnShut : StoryDraft.MonDawn); }
    }

    void Hands(bool pressed, bool struck)
    {
        var me = Me; string key = Remiris.UI.Keys.Bracket(InputActions.Use), prompt = "";
        if (Rooms.FirstOrDefault(r => Flat(me - r.LampAt) < 1.9f && !(r.Kind == Hall.Planks && HallBurnt)) is { } lamp)
        {
            prompt = $"{key} {(lamp.Lit ? StoryDraft.MonLampOut : StoryDraft.MonLampOn)}";
            if (pressed) SetLamp(lamp, !lamp.Lit, true);
        }
        else if (Flat(me - BellAt) < 2.6f && _bellRest <= 0f) { prompt = $"{key} {StoryDraft.MonRing}"; if (pressed || struck) Ring(); }
        else if (!BarBroken && !HallBurnt && Flat(me - new Vector3(-Half + 1.2f, 0f, 0f)) < 2.2f && me.X > -Half + 0.3f) { prompt = $"{key} {(Barred ? StoryDraft.MonUnbar : StoryDraft.MonBar)}"; if (pressed) SetBar(!Barred); }
        Prompt?.Invoke(prompt);
    }

    void HallTick(float d)
    {
        var held = Foes().Where(Held).ToList();
        if (Barred && held.Count > 0)
        {
            float push = held.Count * (held.Count > Constants.MonBarBears ? 3f : 1f) + held.Count(Heavy) * Constants.MonHulkPush;
            if ((Bar -= push * d / Constants.MonBarHold) <= 0f) { Barred = false; BarBroken = true; _doorShape.SetDeferred("disabled", true); Tell?.Invoke(StoryDraft.MonBarBreaks); }
        }
        if (Fire <= 0f) return;
        Fire -= d;
        if ((_burn += d) >= 0.5f)
        {
            float t = _burn; _burn = 0f; var hall = this[Hall.Planks];
            foreach (var e in Foes().Where(e => RoomOf(L(e)) == hall).ToList())
            {
                e.Health.Damage(Constants.MonBurnFoe * t, _p); if (!Up(e)) BurntIn++; else if (!Heavy(e)) StatusHost.FindOn(e)?.SetTimed(StatusIds.Stunned, 1, 0.7f);
            }
            if (RoomOf(Me) == hall) _p.TakeHit(Constants.MonBurnPlayer * t, Vector3.Zero, this);
        }
        if (Fire > 0f) return;
        HallBurnt = true; Barred = false; _doorShape.SetDeferred("disabled", true); SetLamp(this[Hall.Planks], false, false); Tell?.Invoke(StoryDraft.MonBurnt);
    }
    /// <summary>The weight on the ice: a thrall is one, a Hulk is more than the ice bears, and the player is one too.</summary>
    public int Weight() => Foes().Where(e => OnIce(L(e))).Sum(e => Heavy(e) ? Constants.MonIceBears + 1 : 1) + (OnIce(Me) ? 1 : 0);
    void IceTick(float d)
    {
        if (IceOpen)
        {
            _open -= d;
            if (!IceOpen) { _ice.Visible = true; return; }
            // open water: nobody crosses it
            if (Flat(Me - PoolAt) < PoolR - 0.3f && Me.Y < 0.6f) { _load += d; if (_load > 0.4f) { _load = 0f; _p.TakeHit(Constants.MonColdBath * 0.25f, Vector3.Zero, this); } }
            foreach (var e in Foes().Where(e => Flat(L(e) - PoolAt) < PoolR - 0.5f).ToList()) { Drowned++; e.Health.Damage(1e6f, _p); }
            return;
        }
        int w = Weight(); _load = w > Constants.MonIceBears ? _load + d : 0f;
        if (w > 1 && !_toldIce) { _toldIce = true; Tell?.Invoke(StoryDraft.MonIceGroans); }
        if (_load > Constants.MonIceGives) { _load = 0f; Crack(); }
    }

    void MindTick(EnemyAI e, float d, bool think)
    {
        var m = MindOf(e); var l = L(e); var here = RoomOf(l); var me = Me; bool warden = e == Warden;
        m.Rouse -= d;
        // at the shelf: a page goes at a time
        if (here?.Kind == Hall.Rite && !Held(e) && e.State is not (AiState.Stunned or AiState.Staggered) && Flat(l - new Vector3(0.8f, 0f, -19.8f)) < 2.6f && (m.Rouse <= 0f || warden) && _pull <= 0f)
        {
            if ((m.Take += d) >= Constants.MonPageEvery / (warden ? 2f : 1f)) { m.Take = 0f; LosePage(); }
        }
        else m.Take = Mathf.Max(0f, m.Take - d);
        if (!think) return;
        if (Held(e)) { Go(e, new(-Half - 1.3f, 0f, (Raiders.IndexOf(e) % 3 - 1) * 0.8f), 0.8f); return; }
        bool same = here == RoomOf(me);
        if (warden)
        {
            if (m.Answered || m.Rouse > 0f || same && Flat(l - me) < Constants.MonWardenSees) { m.Answered = true; Chase(e, l, me); return; }
            var goal = m.At ?? Hidden ?? this[Hall.Rite];
            if (m.At == null) { m.At = goal; m.Look = Constants.MonLook; if (!_toldWarden && goal.Kind != Hall.Rite) { _toldWarden = true; Tell?.Invoke(StoryDraft.MonWardenFooled); } }
            if (here == goal && goal.Kind != Hall.Rite && (m.Look -= 0.25f) <= 0f) { m.At = this[Hall.Rite]; return; }   // nothing here: he has been had, and he knows it
            Go(e, Spot(goal, e), 0.75f); return;
        }
        if (_pull > 0f) { Go(e, Turned(e, 2.9f), 1.15f); return; }
        if (m.Rouse > 0f || same && Flat(l - me) < Constants.MonNear) { Chase(e, l, me); return; }
        var want = Wanted(e);
        if (want != m.At) { m.At = want; m.Look = Constants.MonLook; }
        if (here == want && want.Kind != Hall.Rite && Flat(l - want.LampAt) < 3f)
        {
            if (!_toldLure && want.Lit) { _toldLure = true; Tell?.Invoke(StoryDraft.MonLure); }
            if (want.Lit && (m.Look -= 0.25f) <= 0f) { SetLamp(want, false, false); m.At = null; }
        }
        Go(e, Spot(want, e), 0.85f);
    }
    void Chase(EnemyAI e, Vector3 l, Vector3 me) { var next = Via(l, me); if (Flat(next - me) < 0.1f && Flat(l - me) < 9f) Know(e);   // (from further off it would wait where it is)
        else Go(e, next, 1f); }
    Vector3 Turned(EnemyAI e, float r) { float a = Raiders.IndexOf(e) * 1.1f; return new(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r); }
    /// <summary>Its own place in a room, so a pack doesn't stand in one spot.</summary>
    Vector3 Spot(Room r, EnemyAI e)
    {
        int i = Raiders.IndexOf(e) % 4;
        return r.Kind == Hall.Rite ? new(-0.6f + i * 0.95f, 0f, -20.2f) : r.LampAt - r.Dir * (1.3f + i / 2 * 0.9f) + Side(r) * (i % 2 == 0 ? 0.9f : -0.9f);
    }
    void LosePage()
    {
        if (Pages <= 0) return;
        Pages--; if (Pages < _shelf.Count) _shelf[Pages].Visible = false;
        if (!_toldPages) { _toldPages = true; Tell?.Invoke(StoryDraft.MonPagesGo); } else if (Pages == 4) Tell?.Invoke(StoryDraft.MonPagesFew);
    }

    void Looks(float d)
    {
        foreach (var r in Rooms) { r.Light.LightEnergy = Mathf.MoveToward(r.Light.LightEnergy, r.Lit ? 2.6f : 0f, d * 6f); r.Spill.LightEnergy = r.Light.LightEnergy * 0.8f; }
        _doorLeaf.Position = _doorLeaf.Position with { Z = Mathf.MoveToward(_doorLeaf.Position.Z, Barred ? 0f : DoorHalf * 2f + 0.1f, d * 9f) }; _doorLeaf.Visible = !BarBroken && !HallBurnt;
        if (_swing > 0f) { _swing = Mathf.Max(0f, _swing - d * 0.25f); _bell.RotationDegrees = new(0f, 0f, Mathf.Sin((1f - _swing) * 40f) * 24f * _swing); }
        if (Fire > 0f) { int i = 0; foreach (var n in _fireLooks.GetChildren()) if (n is MeshInstance3D m) m.Scale = new(1f, 0.8f + 0.35f * Mathf.Sin((float)Seconds * 11f + i++ * 2f), 1f); }
        else _fireLooks.Visible = false;
    }

    /// <summary>Story skip: the night is over with every page left on the shelf.</summary>
    public void DebugSettle() { Wave = Constants.MonWaves; Won = true; Live = false; }
    public override void _ExitTree() { if (_hooked && _p != null && IsInstanceValid(_p) && _p.Caster is { } caster) caster.OnCast -= OnCast; }
}
