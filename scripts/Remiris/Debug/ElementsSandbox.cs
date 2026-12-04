using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>v9 world chemistry (OPTION, 12/03): a play space for the element sandbox. `-- --elements` (or run
/// res://scenes/elements_sandbox.tscn). Every power reaches the world through the caster hook, so plain play works:
/// light the meadow and push the fire with Thrum, freeze the pond and walk across, shock the pond with dummies in it,
/// burn the rope over the crate, freeze the iron gate and hit it, shock the fence into the crystal lamp until it blows,
/// melt the ice wall, crack the stone wall with a crystal blast, and try the Inheritance pillar with Dawnlight.
/// F9 = King's Restoration (everything whole), F10 = rain on or off.
/// Pictures: `--elements-demo` plays a scripted run of reactions; `--elements-shot=file.png` saves one frame after
/// `--elements-wait=seconds` from `--elements-cam=x,y,z` looking at `--elements-look=x,y,z`.</summary>
public partial class ElementsSandbox : Node3D
{
    public const string ScenePath = "res://scenes/elements_sandbox.tscn";
    public PlayerController Player { get; private set; }
    public readonly Dictionary<string, Breakable> Parts = new();
    Label _help;
    float _t;
    bool _f9, _f10;
    string _shot;
    float _wait = 3f;
    readonly List<(float at, System.Action act)> _demo = new();

    static readonly StandardMaterial3D Ground = new() { AlbedoColor = new Color(0.42f, 0.38f, 0.32f), Roughness = 1f };

    public override void _Ready()
    {
        var sky = new ProceduralSkyMaterial { SkyTopColor = new Color(0.22f, 0.26f, 0.44f), SkyHorizonColor = new Color(0.84f, 0.6f, 0.46f), GroundHorizonColor = new Color(0.4f, 0.34f, 0.3f) };
        AddChild(new WorldEnvironment
        {
            Name = "WorldEnvironment",
            Environment = new Environment { BackgroundMode = Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky }, AmbientLightSource = Environment.AmbientSource.Sky, AmbientLightEnergy = 0.7f, TonemapMode = Environment.ToneMapper.Filmic, GlowEnabled = true },
        });
        AddChild(new DirectionalLight3D { Name = "DuskSun", LightEnergy = 0.85f, LightColor = new Color("#F0A070"), ShadowEnabled = true, RotationDegrees = new Vector3(-38f, 150f, 0f) });
        BuildGround();
        BuildMeadow();
        BuildPond();
        BuildWorks();
        BuildWalls();
        BuildYard();

        var args = OS.GetCmdlineUserArgs();
        _shot = args.FirstOrDefault(a => a.StartsWith("--elements-shot="))?["--elements-shot=".Length..];
        if (args.FirstOrDefault(a => a.StartsWith("--elements-wait=")) is { } w) _wait = float.Parse(w["--elements-wait=".Length..], CultureInfo.InvariantCulture);
        if (_shot == null && !args.Contains("--elements-demo2") && !args.Contains("--elements-heat") || args.Contains("--elements-player"))
        {
            Player = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
            Player.Name = "Player";
            Player.Position = new Vector3(0f, 0.1f, 14f);
            AddChild(Player);
        }
        if (_shot != null)
        {
            var cam = new Camera3D { Name = "ShotCam", Current = true, Fov = 55f };
            AddChild(cam);
            cam.GlobalPosition = Vec(args, "--elements-cam=", new Vector3(2f, 24f, 22f));
            cam.LookAt(Vec(args, "--elements-look=", new Vector3(0f, 0f, -4f)), Vector3.Up);
        }
        else if (args.Contains("--elements-demo2"))
        {   // the clip's camera on the destruction yard (with --write-movie)
            var cam = new Camera3D { Name = "ClipCam", Current = true, Fov = 68f };
            AddChild(cam);
            cam.GlobalPosition = new Vector3(-43f, 8.5f, 16f);
            cam.LookAt(new Vector3(-23f, 1f, 23f), Vector3.Up);
        }
        else if (args.Contains("--elements-heat"))
        {   // the heat and voltage clip's camera on the east field
            var cam = new Camera3D { Name = "HeatCam", Current = true, Fov = 60f };
            AddChild(cam);
            cam.GlobalPosition = new Vector3(30f, 6.5f, 21f);
            cam.LookAt(new Vector3(30f, 0.6f, 34f), Vector3.Up);
        }
        else if (args.Contains("--elements-more"))
        {   // the additions clip's camera (smoke, steam, red-hot iron, storm warning) on the north-east corner
            var cam = new Camera3D { Name = "MoreCam", Current = true, Fov = 62f };
            AddChild(cam);
            cam.GlobalPosition = new Vector3(32.5f, 8f, -19f);
            cam.LookAt(new Vector3(32.5f, 0.8f, -33f), Vector3.Up);
        }
        else if (args.Contains("--elements-coop"))
        {   // the co-op combos and salt sea clip's camera
            var cam = new Camera3D { Name = "CoopCam", Current = true, Fov = 62f };
            AddChild(cam);
            cam.GlobalPosition = new Vector3(32.5f, 10f, -15.5f);
            cam.LookAt(new Vector3(32.5f, 0.5f, -29.5f), Vector3.Up);
        }
        else if (args.Contains("--elements-seven"))
        {   // the seven powers clip's camera, same corner as the additions clip
            var cam = new Camera3D { Name = "SevenCam", Current = true, Fov = 62f };
            AddChild(cam);
            cam.GlobalPosition = new Vector3(32.5f, 8f, -19f);
            cam.LookAt(new Vector3(32.5f, 0.8f, -33f), Vector3.Up);
        }
        if (args.Contains("--elements-more")) DemoMore();
        if (args.Contains("--elements-seven")) DemoSeven();
        if (args.Contains("--elements-labyrinth")) DemoLabyrinth();
        if (args.Contains("--elements-coop")) DemoCoop();
        if (args.Contains("--elements-bosses")) DemoBosses();
        if (args.Contains("--elements-demo")) Demo();
        if (args.Contains("--elements-heat")) DemoHeat();
        if (args.Contains("--elements-demo2")) Demo2();
        if (args.Contains("--rain")) ElementWorld.Raining = true;

        var layer = new CanvasLayer { Name = "SandboxHelp" };
        _help = new Label { Position = new Vector2(16, 12), Text = "" };
        _help.AddThemeFontSizeOverride("font_size", 18);
        _help.AddThemeColorOverride("font_outline_color", Colors.Black);
        _help.AddThemeConstantOverride("outline_size", 6);
        layer.AddChild(_help);
        if ((args.Contains("--elements-demo2") || args.Contains("--elements-heat") || args.Contains("--elements-more") || args.Contains("--elements-seven") || args.Contains("--elements-labyrinth") || args.Contains("--elements-coop") || args.Contains("--elements-bosses")) && args.Contains("--elements-nohelp")) _help.Visible = false;
        AddChild(layer);
    }

    static Vector3 Vec(string[] args, string key, Vector3 or)
    {
        var a = args.FirstOrDefault(x => x.StartsWith(key));
        if (a == null) return or;
        var p = a[key.Length..].Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray();
        return new Vector3(p[0], p[1], p[2]);
    }

    // ------------------------------------------------------------------ building
    StaticBody3D Block(string name, Vector3 size, Vector3 center, Color col, Node parent = null)
    {
        var body = new StaticBody3D { Name = name };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = new StandardMaterial3D { AlbedoColor = col, Roughness = 0.9f } });
        (parent ?? this).AddChild(body);
        body.GlobalPosition = center;
        return body;
    }

    public Breakable Part(string name, StructMat mat, Vector3 size, Vector3 center, Color col, bool cracked = false)
    {
        var body = Block(name, size, center, col);
        var b = new Breakable { Name = "Breakable", Mat = mat, Cracked = cracked };
        body.AddChild(b);
        Parts[name] = b;
        return b;
    }

    void Surf(Surface s, Vector3 at, Vector2 size) => AddChild(new ElementSurface { Name = $"Surf{s}{at.X:0}_{at.Z:0}", Kind = s, Size = size, Position = at });

    void BuildGround()
    {
        // 90 x 90 floor with a pond hole at x 6..16, z -10..-2 (pond bed 0.8 m down)
        void Floor(float x0, float x1, float z0, float z1, float top = 0f) =>
            Block($"Floor{x0}_{z0}", new Vector3(x1 - x0, 1f, z1 - z0), new Vector3((x0 + x1) / 2f, top - 0.5f, (z0 + z1) / 2f), new Color(0.36f, 0.33f, 0.27f));
        Floor(-45, 6, -45, 45); Floor(16, 45, -45, 45); Floor(6, 16, -45, -10); Floor(6, 16, -2, 45);
        Floor(6, 16, -10, -2, -0.8f);
    }

    void BuildMeadow()
    {
        Surf(Surface.Grass, new Vector3(-10f, 0f, -3f), new Vector2(18f, 14f));
        Surf(Surface.Brush, new Vector3(-21f, 0f, -3f), new Vector2(4f, 14f));
        Surf(Surface.Grass, new Vector3(-6f, 0f, 6.5f), new Vector2(6f, 7f));
        Surf(Surface.Snow, new Vector3(-22f, 0f, 12f), new Vector2(6f, 6f));
        // the fire pit: a stone ring round an ever-burning log, two metres from the grass. Push it with Thrum.
        Surf(Surface.Planks, new Vector3(-6f, 0f, 11f), new Vector2(1f, 1f));
        var pit = ElementWorld.CellAt(new Vector3(-5.5f, 0.05f, 11.5f));
        if (pit != null) { pit.Fuel = 1e9f; ElementWorld.Grid.Ignite(pit); }
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.Tau / 8f;
            Block($"PitStone{i}", new Vector3(0.4f, 0.3f, 0.4f), new Vector3(-5.5f + Mathf.Cos(a) * 0.9f, 0.15f, 11.5f + Mathf.Sin(a) * 0.9f), new Color(0.45f, 0.43f, 0.4f));
        }
        // timber hut: four walls and a door, each its own breakable
        var wood = new Color(0.52f, 0.36f, 0.22f);
        Part("HutBack", StructMat.Timber, new Vector3(5f, 3f, 0.3f), new Vector3(-13f, 1.5f, -10f), wood);
        Part("HutLeft", StructMat.Timber, new Vector3(0.3f, 3f, 4f), new Vector3(-15.35f, 1.5f, -8f), wood);
        Part("HutRight", StructMat.Timber, new Vector3(0.3f, 3f, 4f), new Vector3(-10.65f, 1.5f, -8f), wood);
        Part("HutFrontL", StructMat.Timber, new Vector3(1.6f, 3f, 0.3f), new Vector3(-14.4f, 1.5f, -6f), wood);
        Part("HutFrontR", StructMat.Timber, new Vector3(1.6f, 3f, 0.3f), new Vector3(-11.6f, 1.5f, -6f), wood);
        Part("HutDoor", StructMat.Timber, new Vector3(1.8f, 2.4f, 0.2f), new Vector3(-13f, 1.2f, -6f), wood.Darkened(0.2f));
        var roof = Part("HutRoof", StructMat.Timber, new Vector3(5.4f, 0.3f, 4.6f), new Vector3(-13f, 3.15f, -8f), wood.Darkened(0.3f));
        foreach (var w in new[] { "HutBack", "HutLeft", "HutRight", "HutFrontL", "HutFrontR" }) roof.SupportedBy.Add(Parts[w]);
        // a market awning: cloth on two posts
        var p1 = Part("AwningPostA", StructMat.Timber, new Vector3(0.2f, 2.6f, 0.2f), new Vector3(-6f, 1.3f, -1f), wood);
        var p2 = Part("AwningPostB", StructMat.Timber, new Vector3(0.2f, 2.6f, 0.2f), new Vector3(-2f, 1.3f, -1f), wood);
        var cloth = Part("Awning", StructMat.Cloth, new Vector3(4.4f, 0.08f, 2.2f), new Vector3(-4f, 2.65f, -1.9f), new Color(0.75f, 0.25f, 0.2f));
        cloth.SupportedBy.Add(p1); cloth.SupportedBy.Add(p2);
        for (int i = 0; i < 3; i++) Part($"HayBale{i}", StructMat.Timber, new Vector3(1.2f, 0.8f, 0.9f), new Vector3(-8f + i * 1.4f, 0.4f, -7.5f), new Color(0.82f, 0.7f, 0.36f));
        Dummy("MeadowDummy", new Vector3(-9f, 0f, -2f));
    }

    void BuildPond()
    {
        Surf(Surface.Water, new Vector3(11f, 0f, -6f), new Vector2(10f, 8f));
        Block("PondFarBank", new Vector3(10f, 0.4f, 3f), new Vector3(11f, 0.2f, -12f), new Color(0.5f, 0.47f, 0.4f));
        Dummy("PondDummyA", new Vector3(9f, -0.8f, -6f));
        Dummy("PondDummyB", new Vector3(13f, -0.8f, -4.5f));
        // iron floor plate beside the pond (shock it with someone standing on it)
        Surf(Surface.Metal, new Vector3(20f, 0f, 6f), new Vector2(4f, 4f));
        Dummy("PlateDummy", new Vector3(20f, 0f, 6f));
    }

    void BuildWorks()
    {
        // a rope holding a crate over the path: burn or cut the rope and the crate drops
        var wood = new Color(0.52f, 0.36f, 0.22f);
        Block("GallowsPostA", new Vector3(0.3f, 5f, 0.3f), new Vector3(1.5f, 2.5f, 2f), wood);
        Block("GallowsPostB", new Vector3(0.3f, 5f, 0.3f), new Vector3(4.5f, 2.5f, 2f), wood);
        Block("GallowsBeam", new Vector3(3.3f, 0.3f, 0.3f), new Vector3(3f, 5.1f, 2f), wood);
        var crate = new RigidBody3D { Name = "HangingCrate", Mass = 80f, Freeze = true, FreezeMode = RigidBody3D.FreezeModeEnum.Static };
        crate.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = Vector3.One * 1.1f } });
        crate.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = Vector3.One * 1.1f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = wood.Lightened(0.15f) } });
        AddChild(crate);
        crate.GlobalPosition = new Vector3(3f, 2.6f, 2f);
        var rope = Part("Rope", StructMat.Rope, new Vector3(0.07f, 1.75f, 0.07f), new Vector3(3f, 4.05f, 2f), new Color(0.8f, 0.7f, 0.45f));
        rope.Holds = crate;
        // an iron fence along the pond's east bank, touching end to end, into a crystal lamp
        for (int i = 0; i < 6; i++)
        {
            var fence = Part($"Fence{i}", StructMat.Metal, new Vector3(0.12f, 1.3f, 2.05f), new Vector3(18f, 0.65f, 1f - i * 2f), new Color(0.35f, 0.36f, 0.4f));
            Remiris.Art.ProxyCity.Row(fence.GetParent<Node3D>(), new Vector3(0.12f, 1.3f, 2.05f), "OW_fence_metal_rail", new Vector3(3.28f, 1.4f, 0.09f));   // v9 art swap (DRAFT)
        }
        Part("CrystalLamp", StructMat.Crystal, new Vector3(0.6f, 1.6f, 0.6f), new Vector3(18f, 0.8f, -10.3f), new Color(0.35f, 0.8f, 0.9f));
        Part("CrystalCrateA", StructMat.Crystal, new Vector3(0.8f, 0.8f, 0.8f), new Vector3(19.2f, 0.4f, -12.5f), new Color(0.35f, 0.8f, 0.9f));
        Part("CrystalCrateB", StructMat.Crystal, new Vector3(0.8f, 0.8f, 0.8f), new Vector3(20.6f, 0.4f, -13.6f), new Color(0.35f, 0.8f, 0.9f));
    }

    void BuildWalls()
    {
        var stone = new Color(0.58f, 0.55f, 0.5f);
        // the north line: Rebuilt stone, a cracked stretch by the crystals, an ice wall, an iron gate, an Inheritance pillar
        Part("StoneWall", StructMat.Stone, new Vector3(6f, 3.5f, 0.8f), new Vector3(0f, 1.75f, -18f), stone);
        Part("CrackedWall", StructMat.Stone, new Vector3(4f, 3.5f, 0.8f), new Vector3(22f, 1.75f, -15.5f), stone.Darkened(0.15f), cracked: true);
        Part("IceWall", StructMat.Ice, new Vector3(4f, 3.5f, 0.8f), new Vector3(-6f, 1.75f, -18f), new Color(0.75f, 0.9f, 1f));
        Part("IronGate", StructMat.Metal, new Vector3(4f, 3.2f, 0.25f), new Vector3(6f, 1.6f, -18f), new Color(0.3f, 0.31f, 0.34f));
        Part("AncientPillar", StructMat.Ancient, new Vector3(1.4f, 5f, 1.4f), new Vector3(10f, 2.5f, -18f), new Color(0.9f, 0.86f, 0.74f));
        Part("Window", StructMat.Glass, new Vector3(2f, 1.6f, 0.08f), new Vector3(-12f, 2.6f, -18f), new Color(0.75f, 0.88f, 0.95f, 0.6f));
        Block("WindowFrameL", new Vector3(0.3f, 3.5f, 0.8f), new Vector3(-13.15f, 1.75f, -18f), stone);
        Block("WindowFrameR", new Vector3(0.3f, 3.5f, 0.8f), new Vector3(-10.85f, 1.75f, -18f), stone);
        Block("WindowSill", new Vector3(2f, 1.8f, 0.8f), new Vector3(-12f, 0.9f, -18f), stone);
    }

    TrainingDummy Dummy(string name, Vector3 at)
    {
        var d = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        d.Name = name;
        d.Position = at;
        d.RespawnDelay = 2f;
        AddChild(d);
        return d;
    }

    // ------------------------------------------------------------------ the destruction yard (structure refinement, 12/04)
    readonly List<TrainingDummy> _chain = new();
    MeshInstance3D _boulder;

    /// <summary>A watchtower on brush, a bridge with a stone deck over a cart, a fence and a stone wall in a boulder's path,
    /// and a line of dummies with a puddle under the first (Aqua them, Volt the puddle: the shock arcs down the line).</summary>
    void BuildYard()
    {
        var wood = new Color(0.45f, 0.3f, 0.18f); var stone = new Color(0.55f, 0.53f, 0.5f);
        var tower = new List<Breakable>();
        Surf(Surface.Brush, new Vector3(-30f, 0f, 18f), new Vector2(5f, 5f));
        foreach (var (x, z) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
        {
            tower.Add(Part($"TowerLeg{x}{z}", StructMat.Timber, new Vector3(0.3f, 3f, 0.3f), new Vector3(-30f + x, 1.5f, 18f + z), wood));
            tower.Add(Part($"TowerPost{x}{z}", StructMat.Timber, new Vector3(0.2f, 1.9f, 0.2f), new Vector3(-30f + x * 1.1f, 4.25f, 18f + z * 1.1f), wood));
        }
        tower.Add(Part("TowerFloor", StructMat.Timber, new Vector3(2.8f, 0.3f, 2.8f), new Vector3(-30f, 3.15f, 18f), wood.Lightened(0.1f)));
        tower.Add(Part("TowerRoof", StructMat.Cloth, new Vector3(3f, 0.2f, 3f), new Vector3(-30f, 5.3f, 18f), new Color(0.6f, 0.2f, 0.15f)));
        Breakable.AutoSupport(tower);
        var bridge = new List<Breakable>
        {
            Part("BridgePillarA", StructMat.Timber, new Vector3(0.6f, 3f, 0.6f), new Vector3(-24.2f, 1.5f, 18f), wood),
            Part("BridgePillarB", StructMat.Timber, new Vector3(0.6f, 3f, 0.6f), new Vector3(-19.8f, 1.5f, 18f), wood),
            Part("BridgeDeck", StructMat.Stone, new Vector3(5.2f, 0.5f, 2f), new Vector3(-22f, 3.25f, 18f), stone),
            Part("BridgeCart", StructMat.Timber, new Vector3(1.5f, 1f, 1f), new Vector3(-22f, 0.5f, 18f), wood.Lightened(0.2f)),
        };
        Breakable.AutoSupport(bridge);
        Part("YardFence", StructMat.Timber, new Vector3(3f, 1.2f, 0.2f), new Vector3(-31f, 0.6f, 28.1f), wood);
        Part("YardWall", StructMat.Stone, new Vector3(4f, 3f, 0.8f), new Vector3(-24f, 1.5f, 28.4f), stone);
        Surf(Surface.Water, new Vector3(-17f, 0f, 24f), new Vector2(2f, 2f));
        for (int i = 0; i < 4; i++) _chain.Add(Dummy($"ChainDummy{i}", new Vector3(-17f + i * 2.4f, 0f, 24f)));
    }

    /// <summary>`--elements-demo2`: the destruction yard's scripted run (for the clip).</summary>
    void Demo2()
    {
        Node src = this;
        void At(float t, System.Action a) => _demo.Add((t, a));
        _boulder = new MeshInstance3D { Name = "Boulder", Mesh = new SphereMesh { Radius = 0.9f, Height = 1.8f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.4f, 0.38f, 0.36f) } };
        AddChild(_boulder);
        _boulder.GlobalPosition = new Vector3(-40f, 0.9f, 27.6f);
        At(0.3f, () => { ElementWorld.ApplyElementAt(new Vector3(-13.4f, 0.1f, 24f), Polarity.Aqua, 1.5f, 5f, src); foreach (var d in _chain) d.GetNodeOrNull<StatusHost>("StatusHost")?.SetTimed(StatusIds.Wet, 1, 20f); });
        At(1.0f, () => ElementWorld.ApplyElementAt(new Vector3(-30f, 0.1f, 18f), Polarity.Thermal, 1.5f, 2.5f, src));
        At(2.2f, () => ElementWorld.ApplyElementAt(new Vector3(-17f, 0.1f, 24f), Polarity.Electrostatic, 1.5f, 1f, src));
        At(4.0f, () => ElementWorld.ApplyStimulusAt(new Vector3(-30f, 1f, 18f), Stimulus.Blast, 1f, 2f, src));
        At(5.5f, () => ElementWorld.ApplyStimulusAt(new Vector3(-24.2f, 1f, 18f), Stimulus.Blast, 1f, 0.8f, src));
        At(6.5f, () => ElementWorld.ApplyStimulusAt(new Vector3(-19.8f, 1f, 18f), Stimulus.Blast, 1f, 0.8f, src));
        _demo.Sort((a, b) => a.at.CompareTo(b.at));
    }

    /// <summary>`--elements-coop` (OPTION, 12/04): co-op element combos between two stand-in players (blue and orange)
    /// and the salt sea. Live water (one soaks, the other shocks), Smoke flash (one Draws the smoke, the other lights it),
    /// Steam veil (frost meets fire); then a strip of sea: a quick frost does nothing on salt water, a charged one floes.</summary>
    void DemoCoop()
    {
        void At(float t, System.Action a) => _demo.Add((t, a));
        void Tag(string text, Vector3 at) => AddChild(new Label3D { Text = text, FontSize = 64, PixelSize = 0.006f, Position = at, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, OutlineSize = 12 });
        Node3D Seat(string name, Color col, Vector3 at, string group)
        {
            var n = new Node3D { Name = name, Position = at };
            n.AddChild(new MeshInstance3D { Mesh = new CapsuleMesh { Radius = 0.35f, Height = 1.7f }, Position = Vector3.Up * 0.85f, MaterialOverride = new StandardMaterial3D { AlbedoColor = col } });
            n.AddToGroup(group);
            AddChild(n);
            return n;
        }
        var a = Seat("CoopBlue", new Color(0.25f, 0.5f, 1f), new Vector3(30f, 0f, -29f), "player");
        var b = Seat("CoopOrange", new Color(1f, 0.55f, 0.15f), new Vector3(35f, 0f, -29f), "ally");
        At(0.05f, () => { foreach (var cl in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) cl.Visible = false; });
        Surf(Surface.Stone, new Vector3(32.5f, 0f, -33f), new Vector2(20f, 8f));
        // 1 Live water
        Tag("Soak + Shock", new Vector3(25.5f, 3.4f, -33f));
        At(1.0f, () => ElementWorld.ApplyElementAt(new Vector3(25.5f, 0.05f, -33f), Polarity.Aqua, 1f, 1.5f, a));
        At(2.6f, () => ElementWorld.ApplyElementAt(new Vector3(26f, 0.05f, -33f), Polarity.Electrostatic, 1f, 0.6f, b));
        // 2 Smoke flash
        Tag("Draw + Pyre", new Vector3(32.5f, 3.4f, -33f));
        Surf(Surface.Brush, new Vector3(32.5f, 0.02f, -33f), new Vector2(3f, 3f));
        At(3.5f, () => ElementSmoke.Puff(new Vector3(32.5f, 1.2f, -33f), 2f, indoor: false));
        At(5.0f, () => ElementWorld.ApplyElementAt(new Vector3(32.5f, 0.05f, -33f), Polarity.Gravitational, 1.2f, 2f, a));
        At(6.5f, () => ElementWorld.ApplyElementAt(new Vector3(33f, 0.05f, -33f), Polarity.Thermal, 1f, 0.6f, b));
        // 3 Steam veil
        Tag("Frost + Fire", new Vector3(39.5f, 3.4f, -33f));
        At(8.5f, () => ElementWorld.ApplyElementAt(new Vector3(39.5f, 0.05f, -33f), Polarity.Kinetic, 1f, 1f, b));
        At(9.6f, () => ElementWorld.ApplyElementAt(new Vector3(39.5f, 0.05f, -33f), Polarity.Thermal, 1f, 0.6f, a));
        // 4 the salt sea: a strip of sea; quick frost does nothing, a charged one floes
        var sea = new Rect2(24f, -27f, 17f, 4f);
        ElementWorld.Grid.PaintRegion(sea, 0.02f, Surface.Water);
        ElementSea.AddCoast(new ElementSea.Coast(sea, new Rect2(), new Rect2(), new Rect2(), 0.02f));
        AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(17f, 4f) }, Position = new Vector3(32.5f, 0.01f, -25f), MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.1f, 0.3f, 0.45f) } });
        Tag("Salt sea", new Vector3(24.5f, 1.6f, -25f));
        At(12.0f, () => { a.Position = new Vector3(28f, 0f, -22f); b.Position = new Vector3(37f, 0f, -22f); ElementWorld.ApplyElementAt(new Vector3(28f, 0.05f, -25f), Polarity.Kinetic, 0.6f, 1.2f, a); });
        At(13.5f, () => ElementWorld.ApplyElementAt(new Vector3(37f, 0.05f, -25f), Polarity.Kinetic, 1.5f, 1.2f, b));
        _demo.Sort((x, y) => x.at.CompareTo(y.at));
    }

    /// <summary>`--elements-bosses` (OPTION, 12/04): elements in two priest arenas. The Reader's stacks: Aqua on a shelf runs
    /// its ink into the aisle, Pyre lights the slick and the fire runs the loose pages. The Chandler's substation: her
    /// lamps_out surges both grate walks live; with one side's mains blown, a Volt cast on a standing main surges only the
    /// other walk.</summary>
    void DemoBosses()
    {
        void At(float t, System.Action a) => _demo.Add((t, a));
        var cam = new Camera3D { Name = "BossCam", Current = true, Fov = 64f };
        AddChild(cam);
        var rc = new Vector3(-25f, 0f, 25f); var cc = new Vector3(22f, 0f, 28f);
        var rd = Remiris.Levels.BossArenaChemistry.Build(this, "hunt_reader", rc);
        var ch = Remiris.Levels.BossArenaChemistry.Build(this, "hunt_chandler", cc);
        void Tag(string text, Vector3 at) => AddChild(new Label3D { Text = text, FontSize = 64, PixelSize = 0.006f, Position = at, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, OutlineSize = 12 });
        Tag("Aqua: the ink runs", rc + new Vector3(-6f, 4.2f, -2f));
        Tag("Pyre: the ink burns", rc + new Vector3(-6f, 4.2f, 4f));
        Tag("Her lamps go out: the mains surge the grate walks", cc + new Vector3(0f, 3.6f, 0f));
        At(0.05f, () => { foreach (var cl in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) cl.Visible = false; });
        At(0.1f, () => { cam.GlobalPosition = rc + new Vector3(-1f, 9f, 9f); cam.LookAt(rc + new Vector3(-6f, 0f, -1f), Vector3.Up); });
        At(1.0f, () => ElementWorld.ApplyElementAt(rd.Shelves[1].Center, Polarity.Aqua, 1f, 0.8f, null));
        At(2.2f, () => ElementWorld.ApplyElementAt(rd.Shelves[2].Center, Polarity.Aqua, 1f, 0.8f, null));
        At(4.5f, () => ElementWorld.ApplyStimulusAt(rd.ToGlobal(new Vector3(-6f, 0.05f, 0f)), Stimulus.Heat, 1.2f, 0.8f, null));
        At(12.0f, () => { cam.GlobalPosition = cc + new Vector3(0f, 10f, 14f); cam.LookAt(cc + new Vector3(0f, 0f, 0f), Vector3.Up); });
        foreach (var z in new[] { -6f, 6f })   // the grate walks, drawn (the ground under them is the sandbox's)
            AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(18f, 1.5f) }, Position = cc + new Vector3(0f, 0.03f, z), MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.42f, 0.44f, 0.48f), Metallic = 0.6f } });
        var live = new List<Label3D>();
        void Live(bool on) { foreach (var l in live) l.QueueFree(); live.Clear(); if (!on) return; foreach (var z in new[] { -6f, 6f }) foreach (var x in new[] { -6f, 0f, 6f }) { if (!ch.LiveAt(ch.ToGlobal(new Vector3(x, 0.05f, z)))) continue; var l = new Label3D { Text = "LIVE", FontSize = 72, PixelSize = 0.006f, Modulate = new Color(0.6f, 0.9f, 1f), OutlineSize = 12, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled }; AddChild(l); l.GlobalPosition = ch.ToGlobal(new Vector3(x, 0.6f, z)); live.Add(l); } }
        At(13.0f, () => { ch.OnMove("lamps_out"); Live(true); });
        At(16.2f, () => Live(false));
        At(17.0f, () => { foreach (var m in ch.Mains.Where(m => ch.ToLocal(m.Center).Z < 0f)) m.Break(); });
        At(18.0f, () => { ElementWorld.ApplyElementAt(ch.Mains.First(m => !m.Broken).Center, Polarity.Electrostatic, 1f, 0.6f, null); Live(true); });
        At(21.2f, () => Live(false));
        _demo.Sort((a, b) => a.at.CompareTo(b.at));
    }

    /// <summary>`--elements-labyrinth` (OPTION, 12/04): the Pyre labyrinth against the world rules, four shots. A lit sconce
    /// lights the cobweb beside it; fire in the oil trough lights the niche lamp at its end; a burning smoke bale fills the
    /// gallery with smoke; the oil spill lit from the ledge foot blows the sealed store.</summary>
    void DemoLabyrinth()
    {
        float skip = OS.GetCmdlineUserArgs().Contains("--elements-lab-end") ? 19.9f : 0f;   // only the last shot (framing)
        void At(float t, System.Action a) { if (t >= skip || t < 0.2f) _demo.Add((t < 0.2f ? t : t - skip, a)); }
        var lab = Remiris.Levels.Blockout.Build(this, "pyre", new Vector3(0f, 0f, 400f), null, spawnFoes: false);
        var cam = new Camera3D { Name = "LabCam", Current = true, Fov = 66f };
        AddChild(cam);
        cam.AddChild(new OmniLight3D { OmniRange = 18f, LightEnergy = 0.7f });
        void Shot(string room, Vector3 from, Vector3 look)
        {
            var r = lab.Data.RoomById(room);
            cam.GlobalPosition = lab.World(r, from);
            cam.LookAt(lab.World(r, look), Vector3.Up);
        }
        Remiris.Levels.PyreKit K() => (Remiris.Levels.PyreKit)lab.Kit;
        At(0.05f, () => { foreach (var cl in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) cl.Visible = false; });
        At(0.1f, () => Shot("pyre_r1", new Vector3(1.8f, -6.6f, 22.5f), new Vector3(-2f, -7.6f, 26f)));
        At(1.0f, () => K().Light(K().Lamps.First(l => l.Id == "r1_sconce_l")));
        At(6.0f, () => Shot("pyre_r3", new Vector3(2f, 3.6f, 0f), new Vector3(-5f, 0.5f, 8f)));
        At(6.5f, () => ElementWorld.ApplyStimulusAt(lab.World(lab.Data.RoomById("pyre_r3"), new Vector3(-2f, 0.05f, 8f)), Stimulus.Heat, 1f, 0.6f));
        At(13.0f, () => Shot("pyre_r5", new Vector3(2.5f, 3.5f, 5f), new Vector3(-2f, 1f, 14f)));
        At(13.3f, () => K().Ignite(K().Fuels.First(f => f.Kind == "fuel_smoke")));
        At(20.0f, () => Shot("pyre_r6", new Vector3(-3.5f, 5.5f, 0.6f), new Vector3(4.5f, 0.5f, 3.5f)));
        At(20.5f, () => ElementWorld.ApplyStimulusAt(lab.World(lab.Data.RoomById("pyre_r6"), new Vector3(4f, 0.05f, 1.2f)), Stimulus.Heat, 1f, 0.6f));
        _demo.Sort((a, b) => a.at.CompareTo(b.at));
    }

    /// <summary>`--elements-heat` (OPTION, 12/04): fire colour by temperature and Volt arcs by level, side by side.
    /// Back row: brush lit by a quick Pyre (orange), a charged Pyre (yellow-white) and a lightning-hot blast (white-blue).
    /// Front row: four pools shocked at levels 0.6, 1.2, 1.6 and 2.2 (pale blue, cyan-white, violet, white-pink).</summary>
    void DemoHeat()
    {
        Node src = this;
        void At(float t, System.Action a) => _demo.Add((t, a));
        void Tag(string text, Vector3 at) => AddChild(new Label3D { Text = text, FontSize = 64, PixelSize = 0.006f, Position = at, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, OutlineSize = 12 });
        (float x, float s, string name)[] fires = { (36f, 0.6f, "quick Pyre"), (30f, 1.5f, "charged Pyre"), (24f, 2.2f, "lightning") };
        foreach (var f in fires)
        {
            Surf(Surface.Brush, new Vector3(f.x, 0f, 38f), new Vector2(3f, 4f));
            Tag(f.name, new Vector3(f.x, 3.2f, 38f));
            At(0.6f, () => ElementWorld.ApplyStimulusAt(new Vector3(f.x, 0.05f, 37f), Stimulus.Heat, f.s, 0.6f, src));
        }
        float[] levels = { 0.6f, 1.2f, 1.6f, 2.2f };
        for (int i = 0; i < levels.Length; i++)
        {
            float x = 36.5f - i * 4.3f, lv = levels[i];   // the camera looks north, so x runs right to left
            Surf(Surface.Water, new Vector3(x, 0f, 31f), new Vector2(2.6f, 2.6f));
            Tag($"Volt {lv:0.0}", new Vector3(x, 1.6f, 31f));
            for (float t = 1f; t < 14f; t += 1.1f) At(t, () => ElementWorld.ApplyStimulusAt(new Vector3(x, 0.05f, 31f), Stimulus.Shock, lv, 0.6f, src));
        }
        _demo.Sort((a, b) => a.at.CompareTo(b.at));
    }

    // smoke in a closed hut, steam off a pond, red-hot iron quenched, a warned strike on a lightning rod (OPTION 12/04)
    void DemoMore()
    {
        Node src = this;
        void At(float t, System.Action a) => _demo.Add((t, a));
        void Tag(string text, Vector3 at) => AddChild(new Label3D { Text = text, FontSize = 64, PixelSize = 0.006f, Position = at, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, OutlineSize = 12 });
        var wood = new Color(0.45f, 0.3f, 0.18f); var iron = new Color(0.3f, 0.3f, 0.33f);
        // 1 smoke: a closed timber hut with a dummy inside (camera looks north, x runs left to right)
        AddChild(new ElementSurface { Name = "HutFloor", Kind = Surface.Planks, Size = new Vector2(4f, 4f), Position = new Vector3(23f, 0f, -33f), Outdoors = false });
        Part("MoreHutBack", StructMat.Stone, new Vector3(4.4f, 2.6f, 0.3f), new Vector3(23f, 1.3f, -35.2f), new Color(0.5f, 0.48f, 0.45f));
        Part("MoreHutL", StructMat.Stone, new Vector3(0.3f, 2.6f, 4.4f), new Vector3(20.8f, 1.3f, -33f), new Color(0.5f, 0.48f, 0.45f));
        Part("MoreHutR", StructMat.Stone, new Vector3(0.3f, 2.6f, 4.4f), new Vector3(25.2f, 1.3f, -33f), new Color(0.5f, 0.48f, 0.45f));
        Dummy("SmokeDummy", new Vector3(24f, 0f, -32f));
        Tag("smoke indoors", new Vector3(23f, 3.6f, -33f));
        At(0.6f, () => ElementWorld.ApplyStimulusAt(new Vector3(22.5f, 0.05f, -33.5f), Stimulus.Heat, 1.5f, 1.5f, src));
        // 2 steam: a pond with a wader, a charged Pyre on the water
        Surf(Surface.Water, new Vector3(29f, 0f, -33f), new Vector2(4f, 4f));
        Dummy("SteamDummy", new Vector3(29.5f, 0f, -32.5f));
        Tag("steam burst", new Vector3(29f, 3f, -33f));
        At(1.6f, () => ElementWorld.ApplyStimulusAt(new Vector3(28.6f, 0.05f, -33.2f), Stimulus.Heat, 1.5f, 1.5f, src));
        At(6.5f, () => ElementWorld.ApplyStimulusAt(new Vector3(29.4f, 0.05f, -33.4f), Stimulus.Heat, 1.5f, 1.5f, src));
        // 3 red-hot iron: brush under an iron gate, a crate against it; heat red, then white, quench, shatter
        Surf(Surface.Brush, new Vector3(35.5f, 0f, -33f), new Vector2(4f, 2f));
        var gate = Part("MoreIronGate", StructMat.Metal, new Vector3(3f, 2.4f, 0.2f), new Vector3(35.5f, 1.2f, -33.4f), iron);
        Part("MoreCrate", StructMat.Timber, new Vector3(0.9f, 0.9f, 0.9f), new Vector3(36.3f, 0.45f, -32.8f), wood);
        Tag("red-hot iron", new Vector3(35.5f, 3.4f, -33.4f));
        At(1.0f, () => gate.Receive(Stimulus.Heat, 1.5f, src));
        At(2.8f, () => gate.Receive(Stimulus.Heat, 1.5f, src));
        At(7.5f, () => gate.Receive(Stimulus.Wet, 1f, src));
        At(9.0f, () => gate.Receive(Stimulus.Force, 1f, src));
        // 4 storm warning: an iron rod by a wet pond with dummies; the bolt aimed beside it hums, then lands on the rod
        Surf(Surface.Water, new Vector3(42f, 0f, -33f), new Vector2(4f, 4f));
        Part("MoreRod", StructMat.Metal, new Vector3(0.25f, 6f, 0.25f), new Vector3(43.2f, 3f, -34.2f), iron);
        Dummy("StormDummyA", new Vector3(41.2f, 0f, -33.4f));
        Dummy("StormDummyB", new Vector3(42.4f, 0f, -32f));
        Tag("storm warning", new Vector3(42f, 6.8f, -33f));
        At(3.5f, () => ElementWorld.WarnedStrike(new Vector3(40.5f, 0.05f, -32f), 1f, 1.8f));
        At(9.5f, () => ElementWorld.WarnedStrike(new Vector3(41f, 0.05f, -33f), 1f, 1.8f));
        At(0.05f, () => { foreach (var cl in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) cl.Visible = false; });   // a clean clip
        _demo.Sort((a, b) => a.at.CompareTo(b.at));
    }

    // Dawnlight, Shadow, Draw and Thrum in the world (OPTION 12/04)
    void DemoSeven()
    {
        void At(float t, System.Action a) => _demo.Add((t, a));
        void Tag(string text, Vector3 at) => AddChild(new Label3D { Text = text, FontSize = 64, PixelSize = 0.006f, Position = at, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, OutlineSize = 12 });
        Remiris.AI.BreakableLamp Lamp(string name, Vector3 at, bool lit)
        {
            var l = new Remiris.AI.BreakableLamp { Name = name, LampName = name, Position = at };
            l.Light = new OmniLight3D { Name = "Light", Position = Vector3.Zero };
            l.AddChild(l.Light);
            l.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.2f, Height = 0.4f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.85f, 0.5f), EmissionEnabled = true, Emission = new Color(1f, 0.7f, 0.3f) } });
            AddChild(l);
            l.Setup(Remiris.AI.LampKind.Gas);
            AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.06f, BottomRadius = 0.06f, Height = at.Y }, Position = new Vector3(at.X, at.Y / 2f - 0.2f, at.Z) });
            if (!lit) l.Douse();
            return l;
        }
        var iron = new Color(0.3f, 0.3f, 0.33f); var wood = new Color(0.45f, 0.3f, 0.18f);
        At(0.05f, () => { foreach (var cl in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) cl.Visible = false; });
        // 1 Dawnlight: a sludge pool and a dark lamp; a charged cast sears the sludge to mud and relights the lamp
        Surf(Surface.Sludge, new Vector3(23f, 0f, -33f), new Vector2(4f, 4f));
        Lamp("SevenLampA", new Vector3(23f, 2.4f, -35.5f), false);
        Tag("Dawnlight", new Vector3(23f, 3.6f, -33f));
        At(1.5f, () => ElementWorld.ApplyElementAt(new Vector3(23f, 0.05f, -33.5f), Polarity.Luminous, 1.5f, 2.2f, null));
        // 2 Shadow: a brush fire and a lit lamp; the Shadow cast snuffs both and leaves a pool of dark
        Surf(Surface.Brush, new Vector3(29.5f, 0f, -33f), new Vector2(3f, 3f));
        Lamp("SevenLampB", new Vector3(29.5f, 2.4f, -35.5f), true);
        Tag("Shadow", new Vector3(29.5f, 3.6f, -33f));
        At(0.3f, () => ElementWorld.ApplyStimulusAt(new Vector3(29.5f, 0.05f, -33f), Stimulus.Heat, 0.6f, 1.3f));
        At(3.5f, () => { Remiris.Core.StoryFlags.Set("power.shadow"); ElementWorld.ApplyElementAt(new Vector3(29.5f, 0.05f, -33f), Polarity.Luminous, 1.5f, 2.2f, null); Remiris.Core.StoryFlags.Clear("power.shadow"); });
        // 3 Draw: a smoking hut's cloud gathered into a ball at the well; a rope pulled and the bridge on it drops
        AddChild(new ElementSurface { Name = "SevenHutFloor", Kind = Surface.Planks, Size = new Vector2(3f, 3f), Position = new Vector3(36f, 0f, -34f), Outdoors = false });
        Part("SevenHutBack", StructMat.Stone, new Vector3(3.4f, 2.4f, 0.3f), new Vector3(36f, 1.2f, -35.7f), new Color(0.5f, 0.48f, 0.45f));
        var rope = Part("SevenRope", StructMat.Rope, new Vector3(0.12f, 2f, 0.12f), new Vector3(41.4f, 1f, -28.5f), new Color(0.7f, 0.6f, 0.4f));
        var deck = Part("SevenDeck", StructMat.Timber, new Vector3(3f, 0.25f, 1.2f), new Vector3(39.8f, 2.1f, -28.5f), wood);
        deck.SupportedBy.Add(rope);
        Tag("Draw", new Vector3(36f, 3.8f, -33f));
        At(0.3f, () => ElementWorld.ApplyStimulusAt(new Vector3(36f, 0.05f, -34f), Stimulus.Heat, 1.5f, 1.4f));
        At(5.5f, () => ElementWorld.ApplyElementAt(new Vector3(36f, 2.5f, -31f), Polarity.Gravitational, 1.5f, 2f, null));
        At(7.5f, () => ElementWorld.ApplyElementAt(new Vector3(41.4f, 1.2f, -28.5f), Polarity.Gravitational, 1.5f, 1f, null));
        // 4 Thrum: a smoke bank blown away by the push, then the iron bell rung
        Part("SevenBell", StructMat.Metal, new Vector3(1.2f, 1.4f, 1.2f), new Vector3(42.5f, 2.6f, -35f), iron);
        Part("SevenBellPost", StructMat.Stone, new Vector3(0.3f, 1.9f, 0.3f), new Vector3(42.5f, 0.95f, -35f), new Color(0.5f, 0.48f, 0.45f));
        At(0.2f, () => ElementSmoke.Clouds.Add(new ElementSmoke.Cloud { At = new Vector3(42f, 1.5f, -32f), Radius = 3f, Density = 1.6f, Indoor = true }));
        Tag("Thrum", new Vector3(42f, 4.4f, -33f));
        At(4.5f, () => ElementWorld.ApplyElementAt(new Vector3(40f, 1.2f, -32f), Polarity.Resonant, 1.5f, 2f, null, Vector3.Right));
        At(8.5f, () => ElementWorld.ApplyElementAt(new Vector3(42.5f, 2.6f, -34.4f), Polarity.Resonant, 1f, 1f, null));
        _demo.Sort((a, b) => a.at.CompareTo(b.at));
    }

    float _rollT;
    void Roll(float d)
    {
        if (_boulder == null || _t < 0.5f || _boulder.GlobalPosition.X > -14f) return;
        // it rolls on while nothing stands in front of it, and rams what does twice a second
        var ahead = _boulder.GlobalPosition + Vector3.Right * 1.2f;
        bool blocked = Parts.Values.Any(b => !b.Broken && b.DistanceTo(ahead with { Y = 0.9f }) < 0.6f);
        if (!blocked) { _boulder.GlobalPosition += Vector3.Right * 5f * d; _boulder.RotateZ(-5f * d / 0.9f); }
        if ((_rollT -= d) <= 0f) { _rollT = 0.4f; ElementWorld.Ram(_boulder.GlobalPosition with { Y = 0f }, Vector3.Right, 60f, this); }
    }

    // ------------------------------------------------------------------ scripted demo (pictures and clips)
    void Demo()
    {
        Node src = this;
        void At(float t, System.Action a) => _demo.Add((t, a));
        At(0.5f, () => ElementWorld.ApplyElementAt(new Vector3(-17f, 0.1f, -3f), Polarity.Thermal, 1.5f, 1.5f, src));
        At(0.8f, () => ElementWorld.ApplyElementAt(new Vector3(-13f, 1.2f, -10f), Polarity.Thermal, 1.5f, 1.2f, src));
        At(1.0f, () => ElementWorld.ApplyElementAt(new Vector3(3f, 4.1f, 2f), Polarity.Thermal, 1f, 0.6f, src));
        At(1.2f, () => ElementWorld.ApplyElementAt(new Vector3(8.5f, 0f, -7.5f), Polarity.Kinetic, 1.5f, 2.6f, src));
        At(1.5f, () => ElementWorld.ApplyElementAt(new Vector3(14f, 0f, -4f), Polarity.Electrostatic, 1f, 1f, src));
        At(1.6f, () => ElementWorld.ApplyElementAt(new Vector3(18f, 0.8f, 1.5f), Polarity.Electrostatic, 1.5f, 0.5f, src));
        At(2.6f, () => ElementWorld.ApplyElementAt(new Vector3(18f, 0.8f, 1.5f), Polarity.Electrostatic, 1.5f, 0.5f, src));
        At(1.8f, () => ElementWorld.ApplyElementAt(new Vector3(6f, 1.6f, -17.5f), Polarity.Kinetic, 1.5f, 1.2f, src));
        At(2.4f, () => ElementWorld.ApplyElementAt(new Vector3(6f, 1.6f, -17.5f), Polarity.Resonant, 1.2f, 1.2f, src, Vector3.Forward));
        At(2.0f, () => ElementWorld.ApplyElementAt(new Vector3(-6f, 1.5f, -17.5f), Polarity.Thermal, 1.5f, 1.2f, src));
        At(2.2f, () => ElementWorld.ApplyElementAt(new Vector3(10f, 2f, -17f), Polarity.Luminous, 1f, 1.5f, src));
        At(3.0f, () => ElementWorld.ApplyElementAt(new Vector3(-5.5f, 0.2f, 11.5f), Polarity.Resonant, 1.2f, 1.5f, src, new Vector3(0, 0, -1)));
        At(4.0f, () => ElementWorld.ApplyElementAt(new Vector3(-6f, 1.5f, -17.5f), Polarity.Thermal, 1.5f, 1.2f, src));
        At(4.5f, () => ElementWorld.ApplyElementAt(new Vector3(-12f, 2.6f, -17.8f), Polarity.Resonant, 1f, 1f, src, Vector3.Forward));
        _demo.Sort((a, b) => a.at.CompareTo(b.at));
    }

    public override void _Process(double delta)
    {
        _t += (float)delta;
        while (_demo.Count > 0 && _demo[0].at <= _t) { var a = _demo[0].act; _demo.RemoveAt(0); a(); }
        Roll((float)delta);
        bool f9 = Input.IsKeyPressed(Key.F9), f10 = Input.IsKeyPressed(Key.F10);
        if (f9 && !_f9) ElementWorld.RestoreAll();
        if (f10 && !_f10) ElementWorld.Raining = !ElementWorld.Raining;
        _f9 = f9; _f10 = f10;
        if (_help != null)
            _help.Text = $"ELEMENT SANDBOX (OPTION)   F9 King's Restoration   F10 rain: {(ElementWorld.Raining ? "ON" : "off")}\n" +
                         $"burning cells {ElementWorld.Grid.BurningCount}   broken {Parts.Values.Count(b => b.Broken)}/{Parts.Count}   last: {(ElementWorld.Recent.Count > 0 ? ElementWorld.Recent[^1].Kind.ToString() : "-")}";
        if (_shot != null && _t >= _wait)
        {
            var path = _shot; _shot = null;
            if (_help != null) _help.Visible = !OS.GetCmdlineUserArgs().Contains("--elements-nohelp");
            CallDeferred(MethodName.Save, path);
        }
    }

    async void Save(string path)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(path);
        GD.Print($"elements shot saved {path}");
        GetTree().Quit();
    }
}
