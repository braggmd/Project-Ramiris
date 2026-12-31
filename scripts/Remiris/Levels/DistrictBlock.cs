using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>[DRAFT - Claude] 12/29. One corrupted block of the city (Oriid's cards, 12/29: rebuilding districts, Dark Cloud
/// style). It shows whatever Systems/CityWorksBlocks says and holds no state of its own, so loading a save, a dawn or a
/// test all end the same way: <see cref="Tick"/> rebuilds any plot whose look is out of date.
///   Dead plot: a black shell held by a root anyone can cut or burn (a Breakable), and guards that rise near it. Killing
///   the guards is optional; the root is what counts.
///   Cleared: a bare shell and a stake (Use opens UI/BlockPage). Standing: the house, its person's things, a light at night.
///   The lane changes with the homes filled: lamps at 2, clean water at 3, washing and a stall at 4, flags when full, and more
///   passers-by all the way up. While any root lives the street itself lies wrecked: the King's Restoration can't reach
///   it, and mends it the dawn after the last one dies (12/30).
///   People: lost ones stand elsewhere in the city; found ones wait at the well; those with a home are out by day.
/// Local frame: the lane runs along X with its mouth at -X, plots on both sides of it.</summary>
public partial class DistrictBlock : Node3D
{
    public RegionKit Kit;
    public CityWorks.CityBlock Data;

    public sealed class PlotNode
    {
        public CityWorks.Plot Def;
        public Home Home;   // 12/31: a standing house has a room in it (DistrictBlockHomes.cs)
        public Node3D Holder, House;
        public Breakable Root;
        public OmniLight3D Window;
        public CityWorks.PlotState Shown; public string Who = ""; public bool Fitted;
        public readonly List<EnemyAI> Guards = new();
        public float Open = -1f;    // twin blocks: seconds left before its living twin knits this broken root shut
        public Node3D Post; public string PostOf = "";   // 12/30: what the person's work puts by their door, and whose at what size
        public float Hold = -1f, Away;   // vigil blocks: seconds left to stand over the cut root, and how long the player has been off it
        public float Creep;         // creep blocks: seconds this clean ground has lain beside a living root
        public float LastHp = -1f;  // the root's health at the last look: a root that is hit calls its guards
        public bool Sunk;           // night blocks: under the paving for the day
        public int QuietDay = -1;   // the day its guards were put down: they don't rise again before the next
        /// <summary>+1 or -1: the way from the house to the lane.</summary>
        public float Face => Def.Z < 0f ? 1f : -1f;
        /// <summary>Where Use works: the door of a standing house, the stake of a clear plot, the root of a dead one.</summary>
        public Vector3 At => new(Def.X + (Shown is CityWorks.PlotState.Cleared or CityWorks.PlotState.Promised ? 3.4f : 0f), 0f, Def.Z + Face * 5.9f);
    }
    public sealed class Person
    {
        public CityWorks.Neighbour Def;
        public Node3D Body;
        public SliceKit.Spot Spot;
        public readonly Queue<Vector3> Way = new(); public Vector3 Lost, Pos, Goal;   // Lost is global; Pos and Goal are local to the block
        public float Pause, Sit; public int Stop; public bool Placed, Said;
        public bool Leaving; public Vector3 Exit; public int End;   // on the way out: to a friend, or on their walk of the day by one end of the street
        public bool Gathered;             // lost, but come to the lantern by themselves
        public string Where = "";         // lost, waiting, home, abed, out or away
    }
    public readonly List<PlotNode> Plots = new();
    public readonly List<Person> People = new();
    public int LaneStage { get; private set; } = -1;
    public int Rebuilds { get; private set; }
    public string LastLine { get; private set; } = "";
    public string Prompt { get; private set; } = "";
    public readonly List<Node3D> Walkers = new();
    Node3D _lane;
    public bool LaneMended { get; private set; }
    /// <summary>Half the width of the street between the houses' yards, and the ground its middle (well, kiln) takes up.</summary>
    float Side => Data.Plots.Min(p => Mathf.Abs(p.Z)) - 6.6f;
    float Hub => Data.Look switch { "kiln" => 3.4f, "orrery" or "crane" => 2.7f, _ => 2.1f };
    /// <summary>The first lane was 46 m: dressing placed along it stretches with the others.</summary>
    float Along => Data.Length / 46f;
    /// <summary>The lantern at the mouth, across from the name board: whoever word of the street has brought home waits round it (12/30).</summary>
    Vector3 Lantern => new(-Data.Length * 0.5f + 0.8f, Ground, -Side - 1.4f);
    OmniLight3D _lantern; float _word = -1f;
    readonly RandomNumberGenerator _rng = new() { Seed = 1229 };
    float _slow;
    bool _awake, _raised;

    const float HouseX = 10f, HouseZ = 9f, Ground = 0.19f;
    static StandardMaterial3D M(string hex, float emit = 0f, float a = 1f)
    {
        var m = new StandardMaterial3D { AlbedoColor = new Color(hex) { A = a }, Roughness = 0.85f };
        if (a < 1f) m.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        if (emit > 0f) { m.EmissionEnabled = true; m.Emission = new Color(hex); m.EmissionEnergyMultiplier = emit; }
        return m;
    }
    static readonly StandardMaterial3D Blight = M("#120A1A", 0f, 0.74f), Rot = M("#1B1422"),
        BareWall = M("#77706A"), Clay = M("#9A5A3C"), Glass = M("#4F86B8", 0.25f), HouseWall = M("#A8865E"), Wood = M("#5C452E"), Rope = M("#8E7C5C"), Glow = M("#FFB85A", 0.9f), Enamel = M("#A23A2A"), Cream = M("#E9E1CC"), Pale = M("#FFE9B0", 1.4f);
    static readonly string[] ClothHex = { "#8C3B34", "#C9B48A", "#3F5F7A", "#D8D0BE", "#5E6B45" };
    static readonly StandardMaterial3D[] Cloths = ClothHex.Select(h => M(h)).Select(m => { m.CullMode = BaseMaterial3D.CullModeEnum.Disabled; return m; }).ToArray();

    /// <summary>Build the block as the state has it. Called once, when the city stands.</summary>
    public void Raise()
    {
        AddToGroup("no_batch");   // its looks change through play: each plot merges its own pieces (Merge) instead of the world's chunks
        foreach (var p in Data.Plots) { var n = new PlotNode { Def = p }; Plots.Add(n); BuildPlot(n, false); }
        BuildLane();
        BuildLantern();
        foreach (var p in Data.People)
        {
            var who = new Person { Def = p };
            who.Lost = p.District.Length == 0 ? ToGlobal(new Vector3(p.X, 0f, p.Z)) : Kit.ClearSpot(p.District, p.X, p.Z) ?? ToGlobal(Vector3.Zero);
            string id = p.Id;
            who.Spot = new SliceKit.Spot { Id = $"block_{id}", At = who.Lost, TalkNow = () => who.Where is "lost" or "home" ? CityWorks.BlockTalkOf(Data.Id, id) is var t && who.Where == "lost" && !who.Gathered ? t.Replace("_word", "_lost") : t : "" };
            Kit.Spots.Add(who.Spot);
            People.Add(who);
            Place(who);
        }
        CityWorks.BlockChanged += Changed;
        _raised = true;
    }

    public override void _ExitTree()
    {
        if (_raised) CityWorks.BlockChanged -= Changed;
        _raised = false;
        base._ExitTree();
    }

    // ------------------------------------------------------------------ building
    Node3D Piece(Node3D parent, string id, Vector3 at, float yaw = 0f, float scale = 1f)
    {
        var n = ProxyArt.Make($"pieces/{id}.glb");
        if (n == null) return null;
        ProxyArt.Mark(n);
        parent.AddChild(n);
        n.Position = at; n.Rotation = new Vector3(0f, yaw, 0f); n.Scale = Vector3.One * scale;
        return n;
    }

    static MeshInstance3D Shape(Node3D parent, Mesh mesh, Vector3 at, Material mat, Vector3 rot = default)
    {
        var m = new MeshInstance3D { Mesh = mesh, MaterialOverride = mat };
        parent.AddChild(m);
        m.Position = at; m.Rotation = rot;
        return m;
    }
    static MeshInstance3D Box(Node3D parent, Vector3 size, Vector3 at, Material mat, Vector3 rot = default) => Shape(parent, new BoxMesh { Size = size }, at, mat, rot);

    static void Solid(Node3D parent, Vector3 size, Vector3 at)
    {
        var b = new StaticBody3D { Name = "Solid" };
        parent.AddChild(b); b.Position = at + Vector3.Up * size.Y * 0.5f;
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
    }

    /// <summary>One mesh per material: a dressed house is sixty pieces, and six of those on one lane would be the frame's
    /// whole draw budget.</summary>
    static MeshInstance3D Merge(Node3D root, Material overlay = null) => WorldBatcher.MergeUnder(root, overlay, PropRange);
    /// <summary>A yard's crates and a lane's lamps are gone beyond this; the houses go on to 450 m (Mason.Build).</summary>
    const float PropRange = 140f;

    /// <summary>The block that carries a plot's collision. Unseen: the look is laid over it by Art/BlockLook, in the district's own style.</summary>
    static Node3D House(Node3D holder, float height)
    {
        var box = new StaticBody3D { Name = "House" };
        holder.AddChild(box);
        box.Position = Vector3.Up * height * 0.5f;
        box.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(HouseX, height, HouseZ) } });
        return box;
    }
    BlockLook.Style Style => _style ??= BlockLook.Of(Data.District);
    BlockLook.Style _style;
    /// <summary>A plot's looks have their front toward +Z; a plot on the far side of the lane is the same house turned round.</summary>
    static Node3D Turned(Node3D holder, float face) { var n = new Node3D { Name = "Walls" }; holder.AddChild(n); n.Rotation = new Vector3(0f, face > 0f ? 0f : Mathf.Pi, 0f); return n; }

    void BuildPlot(PlotNode n, bool rising)
    {
        if (n.Holder != null) { n.Holder.QueueFree(); Rebuilds++; }
        n.Root = null; n.Window = null; n.Home = null; n.Open = n.Hold = -1f; n.Sunk = false;
        n.Shown = CityWorks.PlotNow(Data.Id, n.Def.Id);
        n.Who = CityWorks.PlotWho(Data.Id, n.Def.Id);
        n.Fitted = n.Who.Length > 0 && CityWorks.Fitted(Data.Id, n.Who);
        int seed = 100 + CityWorks.Blocks.IndexOf(Data) * 700 + Data.Plots.IndexOf(n.Def) * 50;
        var h = n.Holder = new Node3D { Name = "Plot_" + n.Def.Id };
        AddChild(h);
        h.Position = new Vector3(n.Def.X, 0f, n.Def.Z);
        float f = n.Face, front = f * HouseZ * 0.5f;
        if (n.Shown != CityWorks.PlotState.Standing)
        {
            bool dead = n.Shown == CityWorks.PlotState.Dead;
            n.House = House(h, 4.2f);
            var m = new Mason(seed);
            if (dead) BlockLook.Ruin(m, Style, seed);
            else BlockLook.Cleared(m, Style, seed, n.Shown == CityWorks.PlotState.Promised);
            m.Build(Turned(h, f));
            var look = new Node3D { Name = "Look" }; h.AddChild(look);
            if (dead)
            {
                Piece(look, "MH_sludge_pool", new Vector3(3f, Ground + 0.04f, front + f * 1.6f), 0.6f, 1.2f);
                Piece(look, "MH_sludge_pool", new Vector3(-2.4f, Ground + 0.04f, front + f * 2.4f), 2.1f, 0.8f);
            }
            else
            {   // the stake: a post with a board; promised, a pale ribbon hangs on it and it glows
                var at = new Vector3(3.4f, 0f, front + f * 1.4f);
                Box(look, new Vector3(0.12f, 1.5f, 0.12f), at + Vector3.Up * 0.75f, Wood);
                Box(look, new Vector3(0.9f, 0.5f, 0.06f), at + new Vector3(0f, 1.25f, f * 0.08f), Wood);
                if (n.Shown == CityWorks.PlotState.Promised) Box(look, new Vector3(0.18f, 0.7f, 0.03f), at + new Vector3(0.3f, 1.05f, f * 0.13f), Pale);
            }
            Merge(look, dead ? Blight : null);
            if (dead) BuildRoot(n, front, f);
            else if (n.Shown == CityWorks.PlotState.Promised) Light(h, new Vector3(3.4f, 1.8f, front + f * 1.6f), "#FFE9B0", 1.2f, 6f);
            return;
        }
        float tall = BlockLook.Tall(Style, seed);
        n.Home = RaiseHome(n, tall);
        var house = new Mason(seed);
        BlockLook.House(house, Style, seed, tall, open: true);
        var walls = house.Build(Turned(h, f));
        var yard = new Node3D { Name = "Look" }; h.AddChild(yard);
        if (n.Who.Length > 0) Belongings(yard, Data.Person(n.Who).Look, n.Fitted, front, f);
        Merge(yard);
        n.Window = Light(h, new Vector3(f * 1.3f, 2.4f, front + f * 1.1f), Style.Light, 1.9f, 10f);
        n.Window.Visible = false;
        if (rising)
        {   // the Restoration raises it out of the ground, its collision already where the walls will stand
            n.Home.Leaf.Visible = false; GetTree().CreateTimer(2.8).Timeout += () => { if (IsInstanceValid(n.Home?.Leaf)) n.Home.Leaf.Visible = true; };
            walls.Scale = new Vector3(1f, 0.02f, 1f);
            walls.CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out).TweenProperty(walls, "scale", Vector3.One, 2.8);
        }
    }

    /// <summary>12/30: a person's work shows by their door, and grows with it: a stall, a beat's lamp post and bell, or a round's crates.</summary>
    void PostLook(PlotNode n)
    {
        int size = n.Shown == CityWorks.PlotState.Standing && n.Who.Length > 0 ? DistrictPosts.Level(n.Who) : 0;
        string now = size == 0 ? "" : $"{n.Who}:{size}";
        if (now == n.PostOf) return;
        n.PostOf = now; n.Post?.QueueFree(); n.Post = null;
        if (size == 0) return;
        var h = n.Post = new Node3D { Name = "Post" }; AddChild(h);
        h.Position = PostSpot(n);
        var look = new Node3D { Name = "Look" }; h.AddChild(look);
        float f = n.Face, yaw = f > 0f ? 0f : Mathf.Pi;
        switch (DistrictPosts.Of(n.Who).Kind)
        {
            case "stall":
                if (Piece(look, "LU_market_stall", Vector3.Zero, yaw, 0.6f + size * 0.1f) == null) Box(look, new Vector3(1.8f, 0.9f, 0.8f), Vector3.Up * 0.45f, Wood);
                for (int i = 1; i < size; i++) if (Piece(look, "PY_crate", new Vector3(i == 1 ? 1.5f : -1.5f, 0f, 0f), 0.4f * i, 0.6f) == null) Box(look, Vector3.One * 0.5f, new Vector3(i == 1 ? 1.5f : -1.5f, 0.25f, 0f), Wood);
                Solid(h, new Vector3(1.8f, 1f, 0.8f), Vector3.Zero);
                break;
            case "beat":
                Box(look, new Vector3(0.12f, 2.4f, 0.12f), Vector3.Up * 1.2f, Wood);
                for (int i = 0; i < size; i++) Shape(look, new SphereMesh { Radius = 0.11f, Height = 0.26f }, new Vector3(0.28f * (i - 1), 2.3f - 0.12f * (i % 2), f * 0.16f), Glow);
                Box(look, new Vector3(0.9f, 0.07f, 0.07f), new Vector3(0f, 2.42f, f * 0.1f), Wood);
                break;
            default:
                for (int i = 0; i < size * 2; i++)
                {
                    var at = new Vector3((i % 3 - 1) * 0.75f, i / 3 * 0.55f, 0f);
                    if (Piece(look, i % 2 == 0 ? "PY_crate" : "LU_barrel", at, i * 0.7f, 0.55f) == null) Box(look, Vector3.One * 0.5f, at + Vector3.Up * 0.25f, Wood);
                }
                Solid(h, new Vector3(1.8f, 0.7f, 0.7f), Vector3.Zero);
                break;
        }
        Merge(look);
    }
    /// <summary>In front of the person's own yard, at the edge of the street, clear of what a fitted trade keeps by the door.</summary>
    static Vector3 PostSpot(PlotNode n) => new(n.Def.X + 3.4f, Ground, n.Def.Z + n.Face * 7.6f);

    static OmniLight3D Light(Node3D parent, Vector3 at, string hex, float energy, float range)
    {
        var l = new OmniLight3D { LightColor = new Color(hex), LightEnergy = energy, OmniRange = range, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 70f, DistanceFadeLength = 25f };
        parent.AddChild(l); l.Position = at;
        return l;
    }

    /// <summary>The root that holds a dead plot: timber to blades and to fire, violet at the heart so it reads as the target.</summary>
    void BuildRoot(PlotNode n, float front, float f)
    {
        var body = new StaticBody3D { Name = "CorruptRoot_" + n.Def.Id };
        n.Holder.AddChild(body);
        body.Position = new Vector3(0f, 0f, front + f * 1.4f);
        var size = new Vector3(2.4f, 2.6f, 1.3f);
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = Vector3.Up * size.Y * 0.5f });
        var look = new Node3D { Name = "RootLook" }; body.AddChild(look);
        if (Piece(look, "PY_root_mass", Vector3.Zero, 0f, 0.7f) == null) Box(look, size, Vector3.Up * size.Y * 0.5f, Rot);
        else { Piece(look, "PY_root_mass", new Vector3(0f, 0f, 0.1f), 1.2f, 0.55f); Piece(look, "PY_root_mass", new Vector3(0f, 0f, -0.1f), -1.1f, 0.6f); }
        Merge(look, Blight);
        var heart = new Mason(1);
        foreach (var (p, r) in new[] { (new Vector3(0f, 1.25f, 0f), 0.34f), (new Vector3(0.5f, 0.75f, 0f), 0.17f), (new Vector3(-0.42f, 1.7f, 0f), 0.14f) })
            heart.Ball(new Vector3(r, r * 1.1f, r), p with { Z = f * 0.35f }, new Color("#6A30C0"), glow: true, sides: 9, rings: 6);
        heart.Build(body, PropRange);
        Light(body, new Vector3(0f, 1.6f, f * 1.2f), "#7A48B8", 1.1f, 7f);
        var haze = new CpuParticles3D
        {
            Name = "Haze",
            Amount = 12,
            Lifetime = 5f,
            Preprocess = 5f,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(5f, 0.3f, 2f),
            Direction = Vector3.Up,
            Spread = 25f,
            InitialVelocityMin = 0.15f,
            InitialVelocityMax = 0.4f,
            Gravity = Vector3.Zero,
            ScaleAmountMin = 0.7f,
            ScaleAmountMax = 1.6f,
            Mesh = new QuadMesh { Size = new Vector2(1.8f, 1.8f), Material = HazeMat },
            VisibilityRangeEnd = 90f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        n.Holder.AddChild(haze); haze.Position = new Vector3(0f, 0.6f, front + f * 1.5f);
        n.Root = new Breakable { Name = "Breakable", Mat = StructMat.Timber, MaxHp = Data.RootHp, Owned = false };
        string plot = n.Def.Id;
        n.Root.Broke += r => Callable.From(() =>
        {
            if (CityWorks.TwinOf(Data.Id, plot) is { Length: > 0 } twin && !CityWorks.PlotClear(Data.Id, plot))
            {   // it breaks, but it only dies with the other
                if (Plots.First(x => x.Def.Id == twin).Open > 0f) { CityWorks.ClearPair(Data.Id, plot); return; }
                n.Open = Constants.BlockTwinSeconds;
                Post(Data.Says["twin"]);
                return;
            }
            if (CityWorks.Vigil(Data.Id, plot))
            {   // down, and what is under it comes to take it back
                n.Hold = Constants.BlockVigilSeconds; n.Away = 0f;
                Post(Data.Says["vigil"]);
                Rise(n, VigilWave, true);
                return;
            }
            if (CityWorks.ClearPlot(Data.Id, plot, r.BurnedDown) || !IsInstanceValid(r)) return;
            if (CityWorks.Dark(Data.Id, plot)) { r.Restore(); Post(Data.Says["dark"]); return; }
            if (CityWorks.Asleep(Data.Id)) { r.Restore(); Post(Data.Says["asleep"]); return; }
            if (!CityWorks.Fed(Data.Id, plot)) return;
            r.Restore();   // fed from the heart root: it knits shut
            Post(Data.Says["fed"]);
        }).CallDeferred();
        body.AddChild(n.Root);
    }

    static StandardMaterial3D _haze;
    static StandardMaterial3D HazeMat => _haze ??= new StandardMaterial3D
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
        AlbedoColor = new Color("#2A1740") { A = 0.35f },
        AlbedoTexture = new GradientTexture2D { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(0.5f, 0f), Width = 32, Height = 32, Gradient = new Gradient { Colors = new[] { Colors.White, new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 1f } } },
    };

    /// <summary>What a person keeps out front. Fitted out, there is more of it.</summary>
    void Belongings(Node3D yard, string look, bool fitted, float front, float f)
    {
        Vector3 At(float x, float z = 1.1f) => new(x, Ground, front + f * z);
        float back = f > 0f ? 0f : Mathf.Pi;
        switch (look)
        {
            case "post":
                Piece(yard, "PY_crate", At(-2.6f));
                if (fitted) { Piece(yard, "LU_lamp_post", At(-4.4f, 1.6f), back); Piece(yard, "FE_table_set", At(3.4f), back); }
                break;
            case "oven":
                Piece(yard, "FE_table_set", At(-3.1f), back);
                if (fitted) { Piece(yard, "LU_market_stall", At(3.6f, 1.2f), back, 0.85f); Piece(yard, "LU_barrel", At(-4.8f, 0.7f)); }
                break;
            case "barrels":
                for (int i = 0; i < (fitted ? 7 : 2); i++) Piece(yard, "LU_barrel", At(-4.6f + i % 4 * 0.72f, 0.7f + i / 4 * 0.75f), i);
                if (fitted) Piece(yard, "FE_hand_cart", At(3.6f, 1.6f), back + 0.4f);
                break;
            case "candles":
                Piece(yard, "PY_crate", At(-3.2f)); Piece(yard, "PY_crate", At(-4.3f, 0.8f), 0.3f);
                if (fitted) { Piece(yard, "FE_yard_stall", At(3.6f), Mathf.Pi * 0.5f); for (int i = 0; i < 5; i++) Shape(yard, new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.06f, Height = 0.3f, RadialSegments = 8 }, At(-3.5f + i * 0.14f) + Vector3.Up * 1.05f, Pale); }
                break;
            case "herbs":
                Piece(yard, "VG_rf_garden", At(-3.2f, 1.2f), back);
                if (fitted) Piece(yard, "VG_rf_garden", At(3.5f, 1.2f), back);
                break;
            case "rope":
                Piece(yard, "FE_rope_post", At(-3.2f)); Piece(yard, "FE_rope_post", At(-4.6f));
                if (fitted) { Piece(yard, "FE_yard_stall_rope", At(3.6f), back); Piece(yard, "PY_bale_fuel", At(-2f, 0.8f)); }
                break;
            case "hutch":
                Piece(yard, "PY_crate", At(-3f)); Piece(yard, "PY_crate", At(-3f) + Vector3.Up * 0.95f, 0.2f, 0.8f);
                if (fitted) { Piece(yard, "OW_fence_wood", At(3.6f, 1.6f), back); Piece(yard, "PY_crate", At(3.4f, 0.8f), 0.5f, 0.8f); }
                break;
            case "cloth":
                Piece(yard, "FE_table_set", At(-3.2f), back);
                if (fitted) { Piece(yard, "FE_fest_stall", At(3.6f), back, 0.85f); for (int i = 0; i < 3; i++) Box(yard, new Vector3(0.7f, 1.2f, 0.04f), At(-4.8f + i * 0.8f, 0.3f) + Vector3.Up * 1.4f, Cloths[i + 1]); }
                break;
            case "lamps":
                Piece(yard, "LU_lamp_post", At(-4.4f, 1.6f), back);
                if (fitted) { Piece(yard, "PY_brk_lampshelf", At(3.4f, 0.6f), back); Piece(yard, "LU_lamp_post", At(4.6f, 1.6f), back); }
                break;
            case "pots":
                for (int i = 0; i < (fitted ? 8 : 3); i++) Shape(yard, new CylinderMesh { TopRadius = 0.16f + i % 3 * 0.05f, BottomRadius = 0.12f, Height = 0.4f + i % 2 * 0.2f, RadialSegments = 10 }, At(-4.6f + i % 4 * 0.6f, 0.6f + i / 4 * 0.6f) + Vector3.Up * 0.3f, Clay);
                if (fitted) Piece(yard, "PY_door_oven", At(3.6f, 0.5f), back, 0.7f);
                break;
            case "glass":
                Piece(yard, "PY_crate", At(-3.2f));
                for (int i = 0; i < (fitted ? 6 : 2); i++) Shape(yard, new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.1f, Height = 0.42f, RadialSegments = 8 }, At(-3.55f + i * 0.15f) + Vector3.Up * 1.1f, Glass);
                if (fitted) Piece(yard, "FE_yard_stall", At(3.6f), back);
                break;
            case "locks":
                Piece(yard, "FE_shelf", At(-3.4f, 0.5f), back);
                if (fitted) { Piece(yard, "VG_tithe_chest", At(3.2f), back); Piece(yard, "FE_table_set", At(-1.9f, 1.4f), back); }
                break;
            case "music":
                Piece(yard, "PY_crate", At(-3.2f));
                if (fitted) { Box(yard, new Vector3(3.2f, 0.3f, 1.8f), At(3.6f, 1.2f) + Vector3.Up * 0.15f, Wood); Piece(yard, "FE_rope_post", At(5f, 2.2f)); }
                break;
            case "shoes":
                Piece(yard, "FE_table_set", At(-3.1f), back);
                if (fitted) { Piece(yard, "FE_shelf", At(3.4f, 0.5f), back); Piece(yard, "PY_crate", At(4.6f)); }
                break;
            case "hives":
                for (int i = 0; i < (fitted ? 6 : 3); i++) { var at = At(-4.6f + i * 0.95f + (i > 2 ? 3.6f : 0f), 0.9f); Box(yard, new Vector3(0.6f, 0.75f, 0.6f), at + Vector3.Up * 0.55f, Cloths[1 + i % 3]); Box(yard, new Vector3(0.72f, 0.08f, 0.72f), at + Vector3.Up * 0.96f, Wood); }
                break;
            case "stone":
                Box(yard, new Vector3(0.9f, 1.1f, 0.8f), At(-3.4f) + Vector3.Up * 0.55f, Cloths[3]); Box(yard, new Vector3(0.7f, 0.5f, 0.6f), At(-4.7f, 0.8f) + Vector3.Up * 0.25f, Cloths[3]);
                if (fitted) { Piece(yard, "FE_yard_stall", At(3.6f), back); Box(yard, new Vector3(1.4f, 0.4f, 0.7f), At(3.4f, 1.8f) + Vector3.Up * 0.2f, Cloths[3]); }
                break;
            case "books":
                Piece(yard, "FE_table_set", At(3.3f), back);
                if (fitted) { Piece(yard, "FE_names_wall", At(-3.4f, 0.3f) + Vector3.Up * 0.5f, back); Piece(yard, "FE_table_set", At(-3.2f, 1.5f), back); }
                break;
        }
    }

    Node3D _ground; string _groundOf = "";
    string GroundNow() => string.Concat(Data.Plots.Select(p => CityWorks.PlotNow(Data.Id, p.Id) switch { CityWorks.PlotState.Dead => '0', CityWorks.PlotState.Standing => '2', _ => '1' }));
    /// <summary>The street's floor, black and split beside a living root and clean before a lived-in door, so the lane itself
    /// shows how far along it is; its name plate; and, once every house is lived in, the lamps strung over it.</summary>
    void BuildGround()
    {
        _groundOf = GroundNow();
        _ground?.QueueFree();
        _ground = new Node3D { Name = "Ground" }; AddChild(_ground);
        bool full = CityWorks.HomesFilled(Data.Id) >= Data.Plots.Count;
        var m = new Mason(CityWorks.Blocks.IndexOf(Data) + 40);
        BlockLook.Ground(m, Style, Data.Length, Side, Data.Plots.Select((p, i) => (new Vector2(p.X, p.Z), (_groundOf[i] - '0') * 0.5f)).ToList(), Ground + 0.02f, full);
        BlockLook.NamePlate(m, Style, new Vector3(-Data.Length * 0.5f + 0.4f, 0f, Side + 0.2f), Mathf.Max(2.1f, 0.21f * Data.Name.Length), full);
        if (full) BlockLook.Festoon(m, Style, Data.Length, Side, Ground);
        m.Build(_ground);
    }

    void BuildLane()
    {
        LaneStage = CityWorks.HomesFilled(Data.Id);
        LaneMended = CityWorks.Mended(Data.Id);
        _lane?.QueueFree();
        int s = LaneStage;
        float k = Along, side = Side;
        bool full = s >= Data.Plots.Count;
        var l = _lane = new Node3D { Name = "Lane" }; AddChild(l);
        var look = new Node3D { Name = "Look" }; l.AddChild(look);
        BuildGround();
        foreach (float at in new[] { -7f * k, 7f * k }) foreach (float z in new[] { -side, side })
            {
                float x = Data.Plots.Any(p => p.Z * z > 0f && Mathf.Abs(p.X - at) < 1.8f) ? at - Mathf.Sign(at) * 2.6f : at;   // 12/31: never before somebody's door
                if (Piece(look, s >= 2 ? "LU_lamp_post" : "DU_hes_dead_lamp", new Vector3(x, Ground, z), z < 0f ? 0f : Mathf.Pi) == null) Box(look, new Vector3(0.16f, 3.6f, 0.16f), new Vector3(x, 1.8f, z), Wood);
                Solid(l, new Vector3(0.35f, 3.6f, 0.35f), new Vector3(x, 0f, z));
                if (s < 2) continue;
                var lamp = Light(l, new Vector3(x, 3.3f, z * 0.9f), "#FFC982", 1.5f, 11f);
                lamp.AddToGroup(StealthWorld.LightGroup);   // crystal burns day and night, like the city's other street lamps
            }
        BuildHub(l, look, s >= 3);
        if (!LaneMended)
        {   // the Restoration hasn't been here: what broke that night still lies where it fell
            Piece(look, "VG_ruin_heap", new Vector3(-3.6f * k, Ground, side - 0.6f), 0.7f, 0.55f);
            Piece(look, "VG_wagon_wreck", new Vector3(10.5f * k, Ground, -side + 1f), 0.4f, 0.6f);
            Piece(look, "PY_crate", new Vector3(-10f * k, Ground, -side + 0.8f), 0.9f); Piece(look, "FE_fallen_frame", new Vector3(16f * k, Ground, side - 0.8f), 1.1f, 0.7f);
        }
        if (s < 3) { Piece(look, "MH_sludge_pool", new Vector3(1.7f, Ground + 0.03f, 0.9f), 0.4f, 0.8f); Piece(look, "MH_sludge_pool", new Vector3(-1.6f, Ground + 0.03f, -0.8f), 2.4f, 0.6f); }
        else Piece(look, "LU_barrel", new Vector3(1.6f, Ground, -0.7f));
        // the name board at the mouth
        var name = new Label3D { Text = Data.Name.ToUpperInvariant(), FontSize = 64, PixelSize = 0.0045f, Modulate = new Color(full ? "#FFE2A0" : "#8E8578"), OutlineSize = 4, VisibilityRangeEnd = 60f, DoubleSided = false };
        l.AddChild(name); name.Position = new Vector3(-Data.Length * 0.5f + 0.35f, 2.2f, side + 0.2f); name.Rotation = new Vector3(0f, -Mathf.Pi * 0.5f, 0f);
        if (s >= 4)
        {
            Piece(look, "LU_market_stall", new Vector3(4.6f, Ground, side - 0.8f), Mathf.Pi); Solid(l, new Vector3(2.6f, 1f, 1.2f), new Vector3(4.6f, 0f, side - 0.8f));
            if (Data.District is "warrenrow" or "dustveil" or "inkward" or "parkside") foreach (float x in new[] { -10.5f * k, 10.5f * k })   // washing: the streets of the poor and the middling
            {
                Box(look, new Vector3(0.03f, 0.03f, side * 2f + 4.2f), new Vector3(x, 4.6f, 0f), Rope);
                for (int i = 0; i < 6; i++) { float hgt = 0.8f + i % 3 * 0.25f; Box(look, new Vector3(0.03f, hgt, 0.95f), new Vector3(x, 4.58f - hgt * 0.5f, -3.4f + i * 1.35f), Cloths[(i + (x > 0f ? 2 : 0)) % Cloths.Length]); }
            }
        }
        Merge(look);
    }

    /// <summary>A lantern on a post, with a bench and somebody's crates: where people coming home stop to be asked in.</summary>
    void BuildLantern()
    {
        var h = new Node3D { Name = "Lantern" }; AddChild(h); h.Position = Lantern;
        var look = new Node3D { Name = "Look" }; h.AddChild(look);
        Box(look, new Vector3(0.14f, 2.3f, 0.14f), Vector3.Up * 1.15f, Wood);
        Box(look, new Vector3(0.5f, 0.07f, 0.07f), new Vector3(0f, 2.24f, 0.2f), Wood);
        Shape(look, new SphereMesh { Radius = 0.15f, Height = 0.36f }, new Vector3(0f, 1.98f, 0.36f), Glow);
        Box(look, new Vector3(1.7f, 0.09f, 0.42f), new Vector3(0f, 0.46f, -0.5f), Wood);
        foreach (float x in new[] { -0.7f, 0.7f }) Box(look, new Vector3(0.1f, 0.44f, 0.36f), new Vector3(x, 0.22f, -0.5f), Wood);
        Merge(look);
        Solid(h, new Vector3(1.7f, 0.9f, 0.7f), new Vector3(0f, 0f, -0.35f));
        _lantern = Light(h, new Vector3(0f, 2f, 0.7f), "#FFC46B", 1.5f, 8f);
        _lantern.Visible = false;
    }
    /// <summary>In a half ring before the lantern, open to the street.</summary>
    Vector3 GatherSpot(Person p) { float a = Mathf.Pi * (People.IndexOf(p) - 1f) / Math.Max(1, People.Count - 2); return Lantern + new Vector3(Mathf.Cos(a) * 2.5f, 0f, Mathf.Sin(a) * 1.9f - 0.1f); }
    Vector3 LostAt(Person p) => p.Gathered ? ToGlobal(GatherSpot(p)) : p.Lost;

    /// <summary>What the block is built round: a well, a ropewalk's frame, a kiln or a pump. It wakes at the third home.</summary>
    void BuildHub(Node3D l, Node3D look, bool awake)
    {
        var at = new Vector3(0f, Ground, 0f);
        switch (Data.Look)
        {
            case "rope":
                foreach (float x in new[] { -1.6f, 1.6f })
                {
                    foreach (float z in new[] { -0.6f, 0.6f }) Box(look, new Vector3(0.16f, 1.9f, 0.16f), new Vector3(x, Ground + 0.95f, z), Wood);
                    Box(look, new Vector3(0.16f, 0.16f, 1.6f), new Vector3(x, Ground + 1.8f, 0f), Wood);
                }
                Shape(look, new CylinderMesh { TopRadius = 0.62f, BottomRadius = 0.62f, Height = 0.14f, RadialSegments = 14 }, new Vector3(-1.75f, Ground + 1.25f, 0f), Wood, new Vector3(0f, 0f, Mathf.Pi * 0.5f));
                if (awake) for (int i = -1; i <= 1; i++) Box(look, new Vector3(3.2f, 0.06f, 0.06f), new Vector3(0f, Ground + 1.35f, i * 0.32f), Rope);
                Solid(l, new Vector3(3.6f, 2f, 1.5f), Vector3.Zero);
                break;
            case "kiln":
                Shape(look, new CylinderMesh { TopRadius = 1.9f, BottomRadius = 2.3f, Height = 2.2f, RadialSegments = 20 }, at + Vector3.Up * 1.1f, Clay);
                Shape(look, new SphereMesh { Radius = 1.9f, Height = 2.6f, IsHemisphere = false, RadialSegments = 20, Rings = 10 }, at + Vector3.Up * 2.2f, Clay);
                Box(look, new Vector3(0.5f, 1.2f, 1.1f), new Vector3(-2.1f, Ground + 0.6f, 0f), awake ? Glow : Rot);
                if (awake) Light(l, new Vector3(-3f, 1.2f, 0f), "#FF9A4A", 2f, 10f);
                Solid(l, new Vector3(4.2f, 3f, 4.2f), Vector3.Zero);
                break;
            case "pump":
                Piece(look, "OW_fountain_basin_small", at, 0f, 0.8f);
                Box(look, new Vector3(0.3f, 1.7f, 0.3f), at + new Vector3(0.7f, 0.85f, 0f), Wood);
                Box(look, new Vector3(0.9f, 0.1f, 0.1f), at + new Vector3(1.05f, 1.6f, 0f), Wood, new Vector3(0f, 0f, awake ? 0.5f : -0.4f));
                Solid(l, new Vector3(2.2f, 1.1f, 1.7f), Vector3.Zero);
                break;
            case "orrery":
                Shape(look, new CylinderMesh { TopRadius = 1.7f, BottomRadius = 1.9f, Height = 0.5f, RadialSegments = 24 }, at + Vector3.Up * 0.25f, BareWall);
                Piece(look, "LU_orrery", at + Vector3.Up * 0.5f, 0f, 1.5f);
                if (awake) Light(l, new Vector3(0f, 2.6f, 0f), "#FFD890", 1.4f, 9f);
                Solid(l, new Vector3(3.2f, 2.4f, 3.2f), Vector3.Zero);
                break;
            case "tree":
                Piece(look, awake ? "RG_farms_orchard_tree" : "RG_groves_dead_tree", at);
                Shape(look, new CylinderMesh { TopRadius = 1.5f, BottomRadius = 1.6f, Height = 0.4f, RadialSegments = 20 }, at + Vector3.Up * 0.2f, BareWall);
                Solid(l, new Vector3(2.6f, 2.6f, 2.6f), Vector3.Zero);
                break;
            case "crane":
                Piece(look, "AZ_crane", at, awake ? 0.9f : 0f);
                if (awake) Piece(look, "VG_cargo_stack", at + new Vector3(2.6f, 0f, -1.6f), 0.5f, 0.8f);
                Solid(l, new Vector3(3f, 3f, 3f), Vector3.Zero);
                break;
            case "lamp":
                Shape(look, new CylinderMesh { TopRadius = 1.1f, BottomRadius = 1.4f, Height = 0.5f, RadialSegments = 20 }, at + Vector3.Up * 0.25f, BareWall);
                Shape(look, new CylinderMesh { TopRadius = 0.14f, BottomRadius = 0.22f, Height = 5f, RadialSegments = 12 }, at + Vector3.Up * 3f, Wood);
                Shape(look, new SphereMesh { Radius = 0.62f, Height = 1.4f, RadialSegments = 16, Rings = 8 }, at + Vector3.Up * 6f, awake ? Pale : Rot);
                Shape(look, new CylinderMesh { TopRadius = 0.1f, BottomRadius = 0.85f, Height = 0.4f, RadialSegments = 12 }, at + Vector3.Up * 6.9f, Wood);
                if (awake) Light(l, new Vector3(0f, 5.8f, 0f), "#FFD890", 2.6f, 20f);
                Solid(l, new Vector3(2.2f, 5f, 2.2f), Vector3.Zero);
                break;
            case "board":
                foreach (float z in new[] { -1.3f, 1.3f }) Box(look, new Vector3(0.18f, 2.7f, 0.18f), at + new Vector3(0f, 1.35f, z), Wood);
                Box(look, new Vector3(0.12f, 1.6f, 2.8f), at + Vector3.Up * 1.75f, Wood);
                Box(look, new Vector3(0.7f, 0.1f, 3.2f), at + Vector3.Up * 2.75f, Wood);
                for (int i = 0; i < (awake ? 7 : 2); i++) Box(look, new Vector3(0.16f, 0.42f, 0.32f), at + new Vector3(0f, 1.42f + i % 2 * 0.62f, -1f + i * 0.33f), awake ? Cloths[3] : BareWall, new Vector3((i % 3 - 1) * 0.06f, 0f, 0f));
                Solid(l, new Vector3(0.9f, 2.7f, 3f), Vector3.Zero);
                break;
            case "trough":
                Box(look, new Vector3(3.6f, 0.75f, 1.3f), at + Vector3.Up * 0.38f, BareWall);
                Box(look, new Vector3(3.2f, 0.06f, 0.95f), at + Vector3.Up * 0.76f, awake ? Glass : Rot);
                Box(look, new Vector3(0.24f, 1.5f, 0.24f), at + new Vector3(1.6f, 0.75f, 0f), Wood);
                Box(look, new Vector3(0.7f, 0.1f, 0.1f), at + new Vector3(1.25f, 1.35f, 0f), Wood);
                Solid(l, new Vector3(3.7f, 1f, 1.4f), Vector3.Zero);
                break;
            case "banner":
                Shape(look, new CylinderMesh { TopRadius = 1.2f, BottomRadius = 1.4f, Height = 0.45f, RadialSegments = 8 }, at + Vector3.Up * 0.22f, BareWall);
                Shape(look, new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.13f, Height = 8f, RadialSegments = 10 }, at + Vector3.Up * 4.2f, Wood);
                if (awake) { Box(look, new Vector3(0.08f, 2.3f, 1.7f), at + new Vector3(0f, 6.4f, 0f), Cream); Box(look, new Vector3(0.12f, 2.1f, 1.5f), at + new Vector3(0f, 6.4f, 0f), Enamel); Box(look, new Vector3(0.15f, 1.5f, 0.16f), at + new Vector3(0f, 6.4f, 0f), Cream); Box(look, new Vector3(0.12f, 0.12f, 2.2f), at + new Vector3(0f, 7.65f, 0f), Wood); }   // an enamel standard, no cloth
                else Box(look, new Vector3(0.5f, 1.5f, 0.12f), at + new Vector3(0.3f, 1.3f, 0f), Rot);
                Solid(l, new Vector3(2.2f, 3f, 2.2f), Vector3.Zero);
                break;
            default:
                Piece(look, "VG_well", at); Solid(l, new Vector3(2.2f, 1.1f, 1.7f), Vector3.Zero);
                break;
        }
    }

    // ------------------------------------------------------------------ what changed
    void Changed(string block, string what, string id)
    {
        if (block != Data.Id || !_raised) return;
        if (what == "word") { _word = 5f; return; }   // told when the player is on the street, clear of the dawn's other news
        string who = Data.Person(id)?.Name ?? (Data.PlotOf(id) != null ? Data.Person(CityWorks.PlotWho(block, id))?.Name ?? "" : "");
        var fit = Data.Person(id)?.Fit;
        string line = what == "grown" ? int.Parse(id) < CityWorks.HomesFilled(block) && Data.Rule == "crew" ? "" : Data.Changes[int.Parse(id)]
            : what == "fit" && !CityWorks.Fitted(block, id) ? "" : Data.Says.GetValueOrDefault(what, "");
        line = line.Replace("{who}", who).Replace("{block}", Data.Name).Replace("{fit}", fit?.Name ?? "").Replace("{says}", fit?.Says ?? "");
        Post(line);
        if (what == "home" && who.Length > 0) RegionKit.Tell("lane_home", who, Constants.BlockFameHome, district: Data.District);
        if (what == "full") RegionKit.Tell("lane_full", Data.Name, Constants.BlockFameFull, district: "");
    }

    void Post(string line)
    {
        if (string.IsNullOrEmpty(line)) return;
        LastLine = line;
        Kit.Level.Player?.Post(line);
    }

    /// <summary>Is this plot's look out of date?</summary>
    bool Stale(PlotNode n)
    {
        string who = CityWorks.PlotWho(Data.Id, n.Def.Id);
        return CityWorks.PlotNow(Data.Id, n.Def.Id) != n.Shown || who != n.Who || who.Length > 0 && CityWorks.Fitted(Data.Id, who) != n.Fitted;
    }

    // ------------------------------------------------------------------ each step
    public void Tick(float d, Vector3 me)
    {
        var l = ToLocal(me);
        float dist = new Vector2(l.X, l.Z).Length();
        bool near = dist < Constants.BlockWakeRange && Mathf.Abs(l.Y) < 60f;
        if (Plots.FirstOrDefault(Stale) is { } old)
        {   // one a step, so a dawn that raises three houses spreads its cost
            bool rising = near && CityWorks.PlotNow(Data.Id, old.Def.Id) == CityWorks.PlotState.Standing && old.Shown != CityWorks.PlotState.Standing;
            if (old.Shown == CityWorks.PlotState.Dead) StandDown(old, true);
            BuildPlot(old, rising);
        }
        else if (LaneStage != CityWorks.HomesFilled(Data.Id) || LaneMended != CityWorks.Mended(Data.Id)) BuildLane();
        else if (_groundOf != GroundNow()) BuildGround();
        _slow -= d;
        if (_slow <= 0f)
        {
            _slow = 0.5f;
            foreach (var p in People) Place(p);
            foreach (var n in Plots) PostLook(n);
            _lantern.Visible = People.Any(p => p.Gathered);
            if (near && _word > 0f && !Kit.BlocksHeld && (_word -= 0.5f) <= 0f && CityWorks.AtLantern(Data.Id) is { Count: > 0 } come)
                Post(Data.Says["word"].Replace("{block}", Data.Name).Replace("{who}", string.Join(" and ", come.Select(p => p.Name))));
            float hour = CityClock.Hour;
            Mason.Hour(hour);
            foreach (var n in Plots) if (n.Window != null) n.Window.Visible = n.Who.Length > 0 && (hour < 7f || hour > 16.5f);
            if (near || _awake) { GuardTick(l, near); WalkerCount(near && hour is > Constants.BlockUpHour and < Constants.BlockBedHour ? Math.Max(0, LaneStage / 2 + (CityWorks.HomesFilled(Data.Id) == 0 ? 0 : Deeds.Band(Data.District) switch { "trusted" => 1, "shut" => -2, _ => 0 })) : 0); }
            _awake = near;
        }
        if (Data.Rule == "night") RootsByDay(near);
        else if (Data.Rule == "twin") TwinTick(d);
        else if (Data.Rule == "vigil") VigilTick(d, me);
        else if (Data.Rule == "creep" && near && !Kit.BlocksHeld) CreepTick(d);
        foreach (var p in People) MovePerson(p, d, me);
        if (near) MoveWalkers(d);
        HomesTick(d, me, near);
        Prompts(me, l, near);
    }

    // ---- roots with habits
    /// <summary>Night block: by day a root and its light lie under the paving. The guards go down with it.</summary>
    void RootsByDay(bool near)
    {
        bool down = CityWorks.Asleep(Data.Id);
        foreach (var n in Plots)
        {
            if (n.Root == null || n.Sunk == down || n.Root.GetParent() is not Node3D body) continue;
            n.Sunk = down;
            float y = down ? -Constants.BlockRootSink : 0f;
            if (near && body.IsInsideTree()) body.CreateTween().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut).TweenProperty(body, "position:y", y, 1.6);
            else body.Position = body.Position with { Y = y };
            if (n.Holder.GetNodeOrNull<CpuParticles3D>("Haze") is { } haze) haze.Emitting = !down;
            if (down) StandDown(n, true);
        }
    }

    /// <summary>Twin block: a broken root whose twin outlives its time knits shut again.</summary>
    void TwinTick(float d)
    {
        foreach (var n in Plots)
        {
            if (n.Open <= 0f || (n.Open -= d) > 0f) continue;
            n.Open = -1f;
            if (n.Root == null || !IsInstanceValid(n.Root) || CityWorks.PlotClear(Data.Id, n.Def.Id)) continue;
            n.Root.Restore();
            Post(Data.Says["knit"]);
        }
    }

    static readonly string[] VigilWave = { "thrall", "thrall_pack" };
    /// <summary>Vigil block: the cut root dies when the player has stood over it long enough, and grows back if they leave or fall.</summary>
    void VigilTick(float d, Vector3 me)
    {
        foreach (var n in Plots)
        {
            if (n.Hold <= 0f || n.Root == null || !IsInstanceValid(n.Root)) continue;
            bool there = Flat(ToGlobal(n.At), me) <= Constants.BlockVigilReach && Kit.Level.Player is { } p && !p.Health.IsDead && !p.IsStone && !p.Downed;
            n.Away = there ? 0f : n.Away + d;
            if (n.Away > Constants.BlockVigilGrace) { n.Hold = -1f; n.Root.Restore(); Post(Data.Says["lost"]); continue; }
            if (there && (n.Hold -= d) <= 0f) { n.Hold = -1f; CityWorks.ClearPlot(Data.Id, n.Def.Id, force: true); }
        }
    }

    /// <summary>Creep block: clean ground that nobody was given goes back to the living root beside it, while the player watches.</summary>
    void CreepTick(float d)
    {
        foreach (var n in Plots)
        {
            if (!CityWorks.Creeping(Data.Id, n.Def.Id)) { n.Creep = 0f; continue; }
            if ((n.Creep += d) < Constants.BlockCreepSeconds) continue;
            n.Creep = 0f; n.QuietDay = -1;
            CityWorks.Retake(Data.Id, n.Def.Id);
        }
    }

    // ---- guards
    void GuardTick(Vector3 l, bool near)
    {
        var p = Kit.Level.Player;
        int up = Plots.Sum(x => x.Guards.Count(g => IsInstanceValid(g) && g.State != AiState.Dead));
        foreach (var n in Plots)
        {
            n.Guards.RemoveAll(g => !IsInstanceValid(g) || g.IsQueuedForDeletion());
            if (n.Shown != CityWorks.PlotState.Dead || n.Sunk) continue;
            float dist = new Vector2(l.X - n.At.X, l.Z - n.At.Z).Length();
            // a root that is hit calls what guards it, however quiet the street was: nobody walks from root to root in the lull after a fight
            float hp = n.Root != null && IsInstanceValid(n.Root) ? n.Root.Hp : -1f;
            bool struck = hp >= 0f && n.LastHp >= 0f && hp < n.LastHp - 0.5f;
            n.LastHp = hp;
            if (n.Guards.Count > 0)
            {
                if (n.Guards.All(g => g.State == AiState.Dead)) n.QuietDay = CityClock.Day;
                else if (dist > Constants.BlockGuardLeave) StandDown(n, false);
                continue;
            }
            if (!near || dist > Constants.BlockGuardRange || n.QuietDay == CityClock.Day || p == null || p.ChildMode || Kit.BlocksHeld) continue;
            if (!struck && (up > 0 && up + n.Def.Guards.Length > Constants.BlockGuardsUp || dist < Constants.BlockGuardClear || PacingDirector.Fight.HoldHostiles && !Kit.FreezeFoes)) continue;
            Rise(n, n.Def.Guards, struck);
            up += n.Guards.Count;
            Post(Data.Says["guard"]);
        }
    }

    /// <summary>Guards come up at a plot. <paramref name="struck"/>: either side of the root (never under the player's feet) and awake.</summary>
    void Rise(PlotNode n, string[] who, bool struck)
    {
        for (int i = 0; i < who.Length; i++)
        {
            float side = struck ? (i % 2 == 0 ? 4.6f : -4.6f) + i / 2 * 1.5f : (i - (who.Length - 1) * 0.5f) * 3.4f + 1.9f;
            var at = ToGlobal(new Vector3(n.Def.X + side, Ground, n.Def.Z + n.Face * 7.4f));
            var g = EnemyAI.Spawn(Kit, who[i], at, GlobalRotation.Y + (n.Face > 0f ? Mathf.Pi : 0f), null, "block");
            if (Kit.FreezeFoes) g.Freeze_(true);
            n.Guards.Add(g);
            if (struck && !Kit.FreezeFoes && Kit.Level.Player is { } p) { var me = p.GlobalPosition; Callable.From(() => { if (IsInstanceValid(g)) g.AlertTo(me); }).CallDeferred(); }
        }
    }

    /// <summary>A plot's guards go: back into the ground when the player leaves, or with the root that raised them.</summary>
    static void StandDown(PlotNode n, bool rootGone)
    {
        foreach (var g in n.Guards) if (IsInstanceValid(g) && g.State != AiState.Dead && (!rootGone || g.State is AiState.Idle or AiState.Patrol)) g.QueueFree();
        n.Guards.Clear();
    }

    // ---- people
    /// <summary>Lost people can be met once the player knows of the lane: the watchman has talked, or a root is down.</summary>
    bool Known(CityWorks.Neighbour p) => p.District.Length == 0 || CityWorks.Found(Data.Id, Data.People[0].Id) || CityWorks.PlotsClear(Data.Id) > 0;

    void Place(Person p)
    {
        string plot = CityWorks.PlotFor(Data.Id, p.Def.Id), was = p.Where;
        bool day = CityClock.Hour is > Constants.BlockUpHour and < Constants.BlockBedHour;
        day |= DistrictPosts.Opened(p.Def.Id) && DistrictPosts.Of(p.Def.Id)?.Kind == "beat";   // 12/30: a beat is walked by night too
        p.Where = !CityWorks.Found(Data.Id, p.Def.Id) ? Known(p.Def) ? "lost" : "away" : !CityWorks.Homed(Data.Id, p.Def.Id) && !CityWorks.Lodges(Data.Id, p.Def.Id) ? "waiting" : day || HomeOf(p) is { } mine && Kit.Level.Player is { } guest && Within(mine.Home, guest.GlobalPosition) ? "home" : "abed";   // nobody goes to bed on a guest
        if (p.Where is "home" or "abed" && plot.Length == 0) plot = CityWorks.LodgesAt(Data.Id, p.Def.Id);
        if (p.Where == "home" && GoesOut(p, was)) p.Where = "out";   // 12/31: with a friend on a square or at their table (SideStreetsEvenings.cs)
        bool there = p.Where == "lost" && CityWorks.Here(Data.Id, p.Def.Id) && (p.Gathered || !p.Placed || Kit.Level.Player is not { } me || me.GlobalPosition.DistanceTo(p.Lost) > Constants.BlockWordLeave);
        if (p.Where == was && p.Placed && p.Gathered == there) return;
        p.Gathered = there;
        p.Placed = true; p.Pause = _rng.RandfRange(1f, 4f); p.Stop = 0;
        if (p.Where == "waiting") p.Pos = p.Goal = Waiting(p);
        else if (p.Where is "home" or "abed" && HomeOf(p) is { } own && (was == "abed" || Evening && !OnNightBeat(p))) p.Pos = p.Goal = SeatOf(own);   // up from bed, or in for the evening
        else if (p.Where is "home" or "abed") p.Pos = p.Goal = DoorOf(plot);
        if (was == "out" && p.Where == "home" && InSight(p)) { p.Pos = MouthOf(p); p.Way.Clear(); Send(p, Evening && HomeOf(p) is { } own2 ? SeatOf(own2) : DoorOf(plot)); p.Spot.At = ToGlobal(p.Pos); return; }
        p.Way.Clear();
        p.Spot.At = p.Where == "lost" ? LostAt(p) : ToGlobal(p.Pos);
    }

    Vector3 Waiting(Person p) { float a = People.IndexOf(p) * Mathf.Tau / Math.Max(1, People.Count) + 0.5f; return new Vector3(Mathf.Cos(a) * (Hub + 0.9f), Ground, Mathf.Sin(a) * Mathf.Max(2.6f, Hub + 0.6f)); }
    Vector3 DoorOf(string plot) { var n = Plots.First(x => x.Def.Id == plot); return new Vector3(n.Def.X - 0.9f, Ground, n.Def.Z + n.Face * 6.1f); }

    /// <summary>A neighbour's round: their own door, the well, the lane, a next-door neighbour's step.</summary>
    Vector3 NextStop(Person p)
    {
        var mine = Data.PlotOf(CityWorks.PlotFor(Data.Id, p.Def.Id)) ?? Data.PlotOf(CityWorks.LodgesAt(Data.Id, p.Def.Id));
        if (mine == null) return p.Pos;
        p.Stop = (p.Stop + 1) % 4;
        if (HomeOf(p) is { } house && !OnNightBeat(p) && (Evening || p.Stop == 0 && _rng.Randf() < Constants.HomeDayChance)) { p.Stop = 0; return SeatOf(house); }   // 12/31: in for the evening, and for a while by day
        if (DistrictPosts.Opened(p.Def.Id) && Plots.FirstOrDefault(n => n.Who == p.Def.Id) is { Post: not null } own)
        {   // 12/30: most of the day goes to their work
            float end = Data.Length * 0.5f - 3f;
            switch (DistrictPosts.Of(p.Def.Id).Kind)
            {
                case "stall": if (p.Stop != 2) { p.Stop = 0; return PostSpot(own) + new Vector3(_rng.RandfRange(-0.7f, 0.7f), 0f, own.Face * -1f); } break;
                case "beat": return new Vector3(p.Stop % 2 == 0 ? end : -end, Ground, (p.Stop < 2 ? 1f : -1f) * (Side - 2.6f));
                default:   // from their own crates to somebody's stall, and out to the mouth for more
                    if (p.Stop == 1) return new Vector3(-end, Ground, own.Face * -(Side - 2.6f));
                    if (p.Stop == 2 && Plots.Where(n => n.Post != null && n != own).ToList() is { Count: > 0 } others) return PostSpot(others[_rng.RandiRange(0, others.Count - 1)]) + new Vector3(1.4f, 0f, 0f);
                    if (p.Stop == 3) return PostSpot(own) + new Vector3(-1.4f, 0f, 0f);
                    break;
            }
        }
        var next = mine.Next.FirstOrDefault(q => CityWorks.PlotUp(Data.Id, q) && CityWorks.PlotWho(Data.Id, q).Length > 0);
        return p.Stop switch
        {
            1 => Waiting(p),
            2 when next != null => DoorOf(next) + new Vector3(2.1f, 0f, 0f),
            3 => new Vector3(mine.X + _rng.RandfRange(-3f, 3f), Ground, Mathf.Sign(mine.Z) * (Side - 1.2f)),
            _ => DoorOf(mine.Id),
        };
    }

    void MovePerson(Person p, float d, Vector3 me)
    {
        var at = p.Where == "lost" ? LostAt(p) : ToGlobal(p.Pos);
        bool show = p.Where is "lost" or "waiting" or "home" && at.DistanceTo(me) < 85f;
        if (show && p.Body == null)
        {
            p.Body = new Node3D { Name = "Neighbour_" + p.Def.Id }; AddChild(p.Body);
            Dress(p.Body, p.Def.Job, p.Def.Seed);
        }
        if (p.Body == null) return;
        p.Body.Visible = show;
        if (!show) return;
        bool walking = false;
        if (p.Where == "home" && !Kit.Talk.Running)
        {
            var to = (p.Goal - p.Pos) with { Y = 0f };
            if (to.Length() > 0.15f)
            {
                var way = to.Normalized();
                // round the well, whose kerb is in the middle of the lane
                var next = p.Pos + way * Constants.BlockWalkSpeed * d;
                if (new Vector2(next.X, next.Z).Length() is var r && r < Hub && r > 0.01f) next += new Vector3(next.X, 0f, next.Z) / r * (Hub - r) + new Vector3(-next.Z, 0f, next.X) / r * d;
                p.Pos = next; walking = true;
                p.Body.Rotation = new Vector3(0f, Mathf.LerpAngle(p.Body.Rotation.Y, Mathf.Atan2(way.X, way.Z), Mathf.Min(1f, d * 6f)), 0f);
            }
            else if (p.Way.Count > 0) { p.Goal = p.Way.Dequeue(); walking = true; }
            else if ((p.Pause -= d) <= 0f) { p.Pause = _rng.RandfRange(Constants.BlockPauseMin, Constants.BlockPauseMax); Send(p, NextStop(p)); }
            p.Spot.At = ToGlobal(p.Pos);
        }
        p.Body.GlobalPosition = at;
        bool seated = !walking && p.Where == "home" && p.Stop == 0 && HomeOf(p) is { } table && (p.Pos - SeatOf(table)).Length() < 0.4f;
        p.Sit = Mathf.MoveToward(p.Sit, seated ? 1f : 0f, d * 1.8f);
        if (p.Sit > 0f && HomeOf(p) is { } my)
        {   // 12/31: at their own table they sit
            p.Body.Position = p.Body.Position.Lerp(InHome(my, BlockLook.HomeTable.X, BlockLook.HomeTable.Z - 0.92f) with { Y = Ground + 0.03f }, p.Sit);
            if (seated) { p.Body.Rotation = new Vector3(0f, my.Face > 0f ? 0f : Mathf.Pi, 0f); if (p.Body.GetChildOrNull<Node3D>(0) is { } s) LivingBodies.Play(s, "sit_eat"); return; }
        }
        if (!walking && at.DistanceTo(me) < 7f)
        {   // they look at whoever walks up
            var v = ToLocal(me) - ToLocal(at);
            p.Body.Rotation = new Vector3(0f, Mathf.LerpAngle(p.Body.Rotation.Y, Mathf.Atan2(v.X, v.Z), Mathf.Min(1f, d * 4f)), 0f);
        }
        if (p.Body.GetChildOrNull<Node3D>(0) is { } look) LivingBodies.Play(look, walking ? "walk" : p.Where == "home" && p.Stop == 0 ? "work" : "idle");
    }

    void Dress(Node3D body, string job, int seed)
    {
        if (LivingBodies.Folk(job, Data.District, seed) is { } look) { ProxyArt.Mark(look); body.AddChild(look); LivingBodies.Play(look, "idle"); }
        else Shape(body, new CapsuleMesh { Radius = 0.3f, Height = 1.7f }, Vector3.Up * 0.85f, HouseWall);
    }

    // ---- passers-by, more as the lane fills
    void WalkerCount(int want)
    {
        while (Walkers.Count > want) { Walkers[^1].QueueFree(); Walkers.RemoveAt(Walkers.Count - 1); }
        if (Walkers.Count >= want) return;
        int i = Walkers.Count;   // one a step
        var b = new Node3D { Name = "Passer_" + i }; AddChild(b);
        Dress(b, new[] { "sweeper", "bread_seller", "beggar" }[i % 3], 300 + i * 7);
        b.Position = new Vector3(-20f + i * 13f, Ground, (i % 2 == 0 ? 1f : -1f) * (Hub + 0.1f - 0.3f));
        b.Rotation = new Vector3(0f, i % 2 == 0 ? Mathf.Pi * 0.5f : -Mathf.Pi * 0.5f, 0f);
        Walkers.Add(b);
    }

    void MoveWalkers(float d)
    {
        foreach (var b in Walkers)
        {
            float way = Mathf.Sin(b.Rotation.Y) > 0f ? 1f : -1f, end = Data.Length * 0.5f + 3f;
            b.Position += new Vector3(way * Constants.BlockWalkSpeed * d, 0f, 0f);
            if (b.Position.X * way > end) { b.Rotation = new Vector3(0f, -way * Mathf.Pi * 0.5f, 0f); b.Position = b.Position with { Z = -b.Position.Z }; }
            if (b.GetChildOrNull<Node3D>(0) is { } look) LivingBodies.Play(look, "walk");
        }
    }

    // ---- prompts and Use
    (Person who, PlotNode plot) Target(Vector3 me)
    {
        Person who = null; PlotNode plot = null; float best = Constants.BlockUseReach;
        foreach (var p in People)
            if (p.Where is "lost" or "waiting" or "home" && Flat(p.Spot.At, me) is var r && r < best) { best = r; who = p; }
        if (HomeAt(me) == null) foreach (var n in Plots)
            if (Flat(ToGlobal(n.At), me) is var r && r < best + (n.Hold > 0f ? Constants.BlockVigilReach : n.Shown == CityWorks.PlotState.Dead ? 1.5f : 0f)) { best = r; plot = n; who = null; }
        return (who, plot);
    }
    static float Flat(Vector3 a, Vector3 b) => Mathf.Abs(a.Y - b.Y) > 3f ? 1e6f : new Vector2(a.X - b.X, a.Z - b.Z).Length();

    void Prompts(Vector3 me, Vector3 l, bool near)
    {
        Prompt = "";
        if (Kit.BlocksHeld) return;
        if (!near && !People.Any(p => p.Where == "lost" && Flat(LostAt(p), me) < Constants.BlockUseReach)) return;
        if (TableNear(me) is { } table && TablePrompt(table) is { Length: > 0 } eat) { Prompt = eat; if (Kit.Level.Player is { } g && IsInstanceValid(g) && !g.CutsceneLock && !g.InCombat) g.Hud?.SetRingPrompt(Prompt); return; }
        var (who, plot) = Target(me);
        string use = Keys.Bracket(InputActions.Use);
        Prompt = who != null ? $"{use}  {who.Def.Name}, {who.Def.Trade}" : plot == null ? ""
            : plot.Shown == CityWorks.PlotState.Dead ? plot.Hold > 0f ? $"{Data.Says["dead_hold"]} {Mathf.CeilToInt(plot.Hold)}" : plot.Open > 0f ? $"{Data.Says["dead_open"]} {Mathf.CeilToInt(plot.Open)}" : Data.Says[CityWorks.Fed(Data.Id, plot.Def.Id) ? "dead_fed" : CityWorks.Dark(Data.Id, plot.Def.Id) ? "dead_dark" : Data.Rule == "vigil" ? "dead_vigil" : CityWorks.Asleep(Data.Id) ? "dead_asleep" : CityWorks.TwinOf(Data.Id, plot.Def.Id).Length > 0 ? "dead_twin" : "dead"]
            : plot.Shown == CityWorks.PlotState.Standing && plot.Who.Length > 0 ? $"{use}  {Data.Person(plot.Who).Name}'s house{(DistrictPosts.Opened(plot.Who) ? "" : ". Ready for work")}" : plot.Creep > 0f ? $"{Data.Says["clear_creep"]} {Mathf.CeilToInt(Constants.BlockCreepSeconds - plot.Creep)}\n{use}  Choose who lives here" : $"{use}  Choose who lives here";
        if (Prompt.Length > 0 && Kit.Level.Player is { } pl && IsInstanceValid(pl) && !pl.CutsceneLock && !pl.InCombat) pl.Hud?.SetRingPrompt(Prompt);
    }

    /// <summary>Use near a neighbour (their short line) or a clean plot (its page). False when there is nothing here.</summary>
    public bool Use(Vector3 me)
    {
        if (TableNear(me) is { } table && Eat(table)) return true;
        var (who, plot) = Target(me);
        if (who != null)
        {
            string line = who.Where == "lost" ? "" : CityWorks.BlockLineOf(Data.Id, who.Def.Id);
            if (who.Where == "home" && (who.Said = !who.Said) && DistrictPosts.LineOf(who.Def.Id) is { Length: > 0 } job) line = job;   // 12/30: their work, then their home, in turn
            if (line.Length > 0) Post($"{who.Def.Name}: {line}");
            return true;
        }
        if (plot == null || plot.Shown == CityWorks.PlotState.Dead) return false;
        Kit.Level.Player?.PauseUi?.BlockUi?.Open(Kit.Level.Player, Data.Id, plot.Def.Id);
        return true;
    }
}
