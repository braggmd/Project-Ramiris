using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9.0 M5: builds any room block-out (data/levels/&lt;name&gt;_blockout.json) as playable grey-box
/// geometry: room floors (with gaps, stairs and shafts), walls with door holes, sloped corridors between rooms, a round
/// Keeper arena, every listed object as a simple shape or marker, the listed foes, and each room's Echo path.
/// One loader for every labyrinth (agreed with the game build thread): it owns Pyre's and Hoarfrost's puzzle code
/// on top. Entry point: <see cref="Build"/>. Events: RoomEntered, RoomCleared. The Keeper spot is left for the game
/// thread to spawn the boss on. Doors open when their "opensWhen" flags are all set (story flags, or states set with
/// SetState such as "r1_sconce_l.lit"); a door whose condition is written in words waits for OpenDoor(id).
/// Positions: each room's "at" is in the level frame; everything inside a room is room-local (see BlockoutData).</summary>
public partial class Blockout : Node3D
{
    public sealed class Door
    {
        public string Id = "", Kind = "", OpensWhen = "", Room = "";
        public CsgBox3D Body;
        public bool Open { get; internal set; }
    }

    public BlockoutData Data { get; private set; }
    public PlayerController Player;
    public bool SpawnFoes = true;
    /// <summary>The still grey-box shapes (floors, walls, corridors). Nothing in it moves or opens, so it can be baked
    /// into merged meshes (the co-op line's StaticBatcher.Bake(Geometry) takes it from about 50 shapes to about 12 draws).</summary>
    public Node3D Geometry => _geo;
    public static bool ShowLabels => OS.GetCmdlineUserArgs().Contains("--level-labels");

    public event Action<string> RoomEntered, RoomCleared;
    public event Action<string> DoorOpened;
    public string CurrentRoom { get; private set; } = "";
    public readonly HashSet<string> Entered = new(), Cleared = new();
    public readonly Dictionary<string, Node3D> Markers = new();
    public readonly Dictionary<string, Door> Doors = new();
    /// <summary>Named spawn points (v9.0 slice): the Festival course's starts and after_stair, a slice file's spawn_point objects.</summary>
    public readonly Dictionary<string, (Vector3 at, float yaw)> Spawns = new();
    /// <summary>A named spawn point, else a room's entry by that id; false when neither exists.</summary>
    public bool SpawnAt(string id, out Vector3 at, out float yaw)
    {
        if (Spawns.TryGetValue(id, out var s)) { at = s.at; yaw = s.yaw; return true; }
        yaw = Mathf.Pi; at = GlobalPosition;
        if (Data.RoomById(id) == null) return false;
        at = Entry(id); return true;
    }
    public readonly Dictionary<string, List<EnemyAI>> FoesByRoom = new();
    /// <summary>States puzzle code sets ("r1_sconce_l.lit"); door conditions read them beside story flags.</summary>
    public readonly HashSet<string> States = new();
    /// <summary>Rooms whose kit catches a fall itself (Draw's shaft and side drops): the pit rule leaves them alone.</summary>
    public readonly HashSet<string> KitFalls = new();
    public int Respawns { get; private set; }

    Node3D _geo;
    readonly Dictionary<string, (Vector3 min, Vector3 max)> _bounds = new();
    readonly Dictionary<string, float> _exitY = new();
    /// <summary>The height (room-local) the room's exit door sits at.</summary>
    public float ExitY(string room) => _exitY.TryGetValue(room, out var y) ? y : 0f;
    float _groundY;
    float _lowT;

    public static Blockout Build(Node root, string name, Vector3 origin, PlayerController player, bool spawnFoes = true)
    {
        var data = BlockoutData.Load(name);
        var b = new Blockout { Name = "Blockout_" + name, Data = data, Player = player, SpawnFoes = spawnFoes };
        b.Make();
        // v9 art swap: the labyrinth's kit pieces over the block-out boxes (collision unchanged); v10: a file with no labyrinth
        // (the slice's spaces) looks up its kit by the file's name
        if (!(data.Labyrinth == "moon" && MoonKit.LookOn && Remiris.Art.ProxyArt.On)) Remiris.Art.ProxyLevel.Dress(b._geo, string.IsNullOrEmpty(data.Labyrinth) ? name : data.Labyrinth, box => box.Material == b._wall ? "wall" : box.Material == b._floor ? "floor" : box.Material == b._pit ? "pit" : null);   // before entering the tree, so the kit and anything else in _Ready see the whole level
        b.Position = root is Node3D r3 && r3.IsInsideTree() ? r3.GlobalTransform.AffineInverse() * origin : origin;   // kits read world points in _Ready
        if (player != null && IsInstanceValid(player)) { b._returnBefore = player.ReturnPoint; b._returnYawBefore = player.ReturnYaw; b._haveReturnBefore = true; }   // given back when the level goes (_ExitTree)
        root.AddChild(b);
        b.GlobalPosition = origin;
        return b;
    }

    // ------------------------------------------------------------------ frames
    /// <summary>A room-local point in the level frame.</summary>
    public static Vector3 Local(BlockoutData.Room r, Vector3 p) => r.At + p;
    /// <summary>A room-local point in the world.</summary>
    public Vector3 World(BlockoutData.Room r, Vector3 p) => ToGlobal(Local(r, p));
    public Vector3 Entry(string room)
    {
        var r = Data.RoomById(room);
        if (r == null) return Course != null ? Course.Start : GlobalPosition;
        return r.Open ? World(r, new Vector3(0, 0.1f, -(r.Radius - 1.5f))) : World(r, new Vector3(0, 0.1f, 1.2f));
    }
    /// <summary>Where a run starts: the first room's entry, or the Festival course's start (inside the family flat).</summary>
    public Vector3 Start => Course != null ? Course.Start : Entry(Data.Rooms.FirstOrDefault()?.Id ?? "");
    /// <summary>The Festival escape course when this file is a beat script, else null.</summary>
    public FestivalCourse Course { get; private set; }
    /// <summary>Open-scale labyrinths: the ground plane's level-frame bounds (x0, z0, x1, z1).</summary>
    public Rect2 OpenGround { get; private set; }
    /// <summary>Where the boss stands (arena centre) and which way it faces (toward the entry). Spawning is the game thread's.</summary>
    public (Vector3 pos, float yaw) KeeperSpot =>
        Data.Keeper == null ? (GlobalPosition, 0f)
        : Data.Keeper.Open ? (World(Data.Keeper, new Vector3(0, 0.05f, 0)), Mathf.Pi + GlobalRotation.Y)
        : (World(Data.Keeper, new Vector3(0, 0.05f, Data.Keeper.Radius > 0 ? Data.Keeper.Radius * 1.4f : Data.Keeper.L * 0.7f)), Mathf.Pi + GlobalRotation.Y);
    public IReadOnlyList<Vector3> EchoPath(string room) { var r = Data.RoomById(room); return r == null ? Array.Empty<Vector3>() : r.Echo.Select(p => World(r, p)).ToList(); }

    // ------------------------------------------------------------------ materials
    StandardMaterial3D _floor, _wall, _pit, _prop, _mark, _door;
    void Palette()
    {
        (Color f, Color w, Color p) = Data.Labyrinth switch
        {
            "hoarfrost" => (new Color("#A9C4D6"), new Color("#6F889E"), new Color("#E2ECF2")),
            "pyre" => (new Color("#5A4636"), new Color("#4A4E63"), new Color("#2A2220")),
            "volt" => (new Color("#6E6450"), new Color("#4A4A52"), new Color("#2A2A30")),
            "aqua" => (new Color("#8FB2A4"), new Color("#C9A994"), new Color("#2E5A60")),
            "thrum" => (new Color("#4E5A3A"), new Color("#3A3028"), new Color("#2A2A22")),
            "moon" => (new Color("#D8D4CA"), new Color("#B9B4A8"), new Color("#1A1A1E")),
            _ => (new Color("#8A8478"), new Color("#5E5A52"), new Color("#3A3833")),
        };
        _floor = new StandardMaterial3D { AlbedoColor = f, Roughness = 0.8f };
        _wall = new StandardMaterial3D { AlbedoColor = w, Roughness = 0.9f };
        _pit = new StandardMaterial3D { AlbedoColor = p, Roughness = 0.6f };
        _prop = new StandardMaterial3D { AlbedoColor = w.Lightened(0.25f) };
        _door = new StandardMaterial3D { AlbedoColor = new Color(Data.Labyrinth == "pyre" ? "#3A3C46" : Data.Labyrinth == "moon" ? "#A8A396" : "#6B4E33") };
        _mark = new StandardMaterial3D { ResourceName = Remiris.World.Skyline.MarkName, AlbedoColor = new Color(1f, 0.85f, 0.4f, 0.45f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
    }

    CsgBox3D Box(Node parent, string name, Vector3 center, Vector3 size, Material mat, bool collide = true)
    {
        var b = new CsgBox3D { Name = name, Size = size, Material = mat, UseCollision = collide };
        parent.AddChild(b);
        b.Position = center;
        return b;
    }

    /// <summary>A slab from a to b (level frame), top surface on the line, this wide and thick.</summary>
    CsgBox3D Slab(Node parent, string name, Vector3 a, Vector3 b, float width, float thick, Material mat)
    {
        var d = b - a;
        float len = d.Length();
        var s = new CsgBox3D { Name = name, Size = new Vector3(width, thick, len + 0.2f), Material = mat, UseCollision = true };
        parent.AddChild(s);
        var basis = len > 0.01f && new Vector2(d.X, d.Z).Length() > 0.01f ? Basis.LookingAt(d.Normalized(), Vector3.Up) : Basis.Identity;
        s.Transform = new Transform3D(basis, (a + b) * 0.5f - basis.Y * thick * 0.5f);
        return s;
    }

    // ------------------------------------------------------------------ build
    void Make()
    {
        Palette();
        _geo = new Node3D { Name = "Geometry" };
        AddChild(_geo);
        if (Data.BeatScript) { Course = FestivalCourse.Make(this); return; }
        var all = Data.AllRooms.ToList();
        if (Data.OpenScale) MakeOpenGround(all);
        for (int i = 0; i < all.Count; i++)
        {
            var r = all[i];
            var next = i + 1 < all.Count ? all[i + 1] : null;
            if (r.Open) MakeSite(r, i > 0 ? all[i - 1] : null);
            else if (r.Round) MakeRound(r, next); else MakeRect(r, next);
            if (next != null && !r.Open && !next.Open) MakeCorridor(r, next);
            MakeObjects(r);
            MakeEcho(r);
            if (ShowLabels)
            {
                var label = new Label3D { Name = "RoomName_" + r.Id, Text = r.Name, FontSize = 48, PixelSize = 0.004f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new Color(1, 1, 1, 0.6f) };
                AddChild(label);
                label.Position = r.Open ? Local(r, new Vector3(0, 4f, -r.Radius + 2f)) : Local(r, new Vector3(0, 3.2f, 1.5f));
            }
            if (!r.Open)
            {
                AddChild(new OmniLight3D { Name = "Light_" + r.Id, Position = Local(r, new Vector3(0, Mathf.Min(r.H, 8f) - 1f, r.Length * 0.5f)), OmniRange = Mathf.Min(Mathf.Max(r.W, r.Length) * 0.9f, 60f), LightEnergy = Data.Labyrinth == "pyre" ? Remiris.Tuning.LiveTuning.Get("pyre.room_light_energy", FestivalTuningLevels.PyreRoomEnergy) : 0.9f, LightColor = Data.Labyrinth == "pyre" ? new Color("#FFB070") : new Color("#BFD8FF") });
                if (Data.Labyrinth == "pyre" && i == 0)
                    AddChild(new OmniLight3D
                    {
                        Name = "PyreForeFill",
                        LightColor = new Color(FestivalTuningLevels.PyreForeFillColor),
                        LightEnergy = Remiris.Tuning.LiveTuning.Get("pyre.fore_fill_energy", FestivalTuningLevels.PyreForeFillEnergy),
                        OmniRange = Remiris.Tuning.LiveTuning.Get("pyre.fore_fill_range", FestivalTuningLevels.PyreForeFillRange),
                        Position = Local(r, new Vector3(0f, 0.1f + FestivalTuningLevels.PyreForeFillAbove, 1.2f - FestivalTuningLevels.PyreForeFillBehind)),
                    });
                if (Data.Labyrinth == "pyre" && i == 0)
                    AddChild(new OmniLight3D
                    {
                        Name = "PyreRightFill",
                        LightColor = new Color(FestivalTuningLevels.PyreRightFillColor),
                        LightEnergy = Remiris.Tuning.LiveTuning.Get("pyre.right_fill_energy", FestivalTuningLevels.PyreRightFillEnergy),
                        OmniRange = Remiris.Tuning.LiveTuning.Get("pyre.right_fill_range", FestivalTuningLevels.PyreRightFillRange),
                        Position = Local(r, new Vector3(r.W * 0.5f - FestivalTuningLevels.PyreRightOffWall, 0.1f + FestivalTuningLevels.PyreRightAbove, 1.2f - FestivalTuningLevels.PyreRightCam)),
                    });
            }
        }
    }

    /// <summary>Puzzle kits per labyrinth, attached after the geometry. The game thread adds "pyre" here.</summary>
    public static readonly Dictionary<string, Func<Blockout, Node>> Kits = new()
    {
        ["hoarfrost"] = b => HoarfrostKit.Attach(b),
        ["volt"] = b => SiteKit.Attach<VoltKit>(b),
        ["aqua"] = b => SiteKit.Attach<AquaKit>(b),
        ["thrum"] = b => SiteKit.Attach<ThrumKit>(b),
        ["draw"] = b => SiteKit.Attach<DrawKit>(b),
        ["dawnlight"] = b => SiteKit.Attach<DawnKit>(b),
        ["moon"] = b => SiteKit.Attach<MoonKit>(b),
        ["ring_tower"] = b => SiteKit.Attach<RingTowerKit>(b),
        ["overtime"] = b => SiteKit.Attach<OvertimeKit>(b),
        ["slice_spaces"] = b => SiteKit.Attach<SliceKit>(b),
        ["act2_spaces"] = b => SiteKit.Attach<SliceKit>(b),
        ["world"] = b => SiteKit.Attach<RegionKit>(b),
        ["rabbit_valley"] = b => SiteKit.Attach<WarrenKit>(b),
    };
    public Node Kit { get; private set; }
    public LevelChemistry Chemistry { get; private set; }
    /// <summary>The Keeper arena's pieces and hooks (null when the file has no Keeper).</summary>
    public KeeperArena Arena { get; private set; }
    /// <summary>The Proving stone (null outside a labyrinth with a Keeper).</summary>
    public ProvingKit Proving { get; private set; }
    /// <summary>The King's Trial and the Awakening step, where the file has them built (Draw, Dawnlight).</summary>
    public SidesKit Sides { get; private set; }
    /// <summary>One Echo walker per room that has an Echo.</summary>
    public List<EchoWalker> Echoes { get; private set; } = new();

    /// <summary>Live labyrinth block-outs, so music can pick the labyrinth's motif (inbox ruling RAM-39, 12/09).</summary>
    static readonly List<Blockout> _labyrinths = new();
    public const float LabyrinthMusicRange = 250f;   // PROTOTYPE [GUESS]: metres from the block-out's origin that count as inside
    /// <summary>The labyrinth id of the nearest live labyrinth block-out within LabyrinthMusicRange of a point, or "".</summary>
    public static string LabyrinthNear(Vector3 at)
    {
        string best = ""; float bd = LabyrinthMusicRange;
        foreach (var b in _labyrinths)
        {
            if (!IsInstanceValid(b) || !b.IsInsideTree()) continue;
            float d = b.GlobalPosition.DistanceTo(at);
            if (d <= bd) { bd = d; best = b.Data.Labyrinth; }
        }
        return best;
    }
    public override void _EnterTree() { if (Data != null && Data.Labyrinth != "" && !_labyrinths.Contains(this)) _labyrinths.Add(this); }
    public override void _ExitTree()
    {
        _labyrinths.Remove(this);
        // 12/16: the level is going, and its room entries with it. If the player's return point is still inside this level
        // (a room entry, or a zone's first-visit point), hand back the one they had when the level was built. Else the next
        // fall, or a defeat outside a fight, woke them in nothing and the fall line caught them again, for good.
        if (_haveReturnBefore && Player != null && IsInstanceValid(Player) && HoldsReturnPoint())
        { Player.SetReturnPoint(_returnBefore, _returnYawBefore); ReturnPointsHandedBack++; }
        _haveReturnBefore = false;
    }
    bool _haveReturnBefore, _setReturn; Vector3 _returnSet, _returnBefore; float _returnYawBefore;
    /// <summary>Tests: times a level leaving the tree gave the player their earlier return point back.</summary>
    public static int ReturnPointsHandedBack { get; private set; }
    /// <summary>The player's return point is one of this level's: the last room entry it set, or a point inside a room.</summary>
    public bool HoldsReturnPoint()
    {
        if (Player == null || !IsInstanceValid(Player)) return false;
        var rp = Player.ReturnPoint;
        if (_setReturn && rp.DistanceSquaredTo(_returnSet) < 0.01f) return true;
        var local = (IsInsideTree() ? GlobalTransform : Transform).AffineInverse() * rp;
        return RoomAt(local) != "" || RoomAt(local + Vector3.Up * 0.5f) != "";
    }
    void SetPlayerReturn(Vector3 feet, float yaw)
    {
        if (Player == null || !IsInstanceValid(Player)) return;
        _setReturn = true; _returnSet = feet;
        Player.SetReturnPoint(feet, yaw);
    }

    public override void _Ready()
    {
        if (Course == null && GetTree().Root.FindChild("WorldEnvironment", true, false) == null)
            FestivalTuningLevels.AttachNight(this, Data.Labyrinth == "pyre");
        if (Kits.TryGetValue(Data.Labyrinth != "" ? Data.Labyrinth : Data.Name, out var kit)) Kit = kit(this);
        Chemistry = LevelChemistry.Attach(this);   // v9 world chemistry (OPTION): burnable fields, freezable water, breakable camps
        Arena = KeeperArena.Attach(this);
        Proving = ProvingKit.AttachTo(this);   // 12/04: the Proving stone in the Keeper's hall (quests thread)
        if (SidesKit.For.TryGetValue(Data.Labyrinth, out var sides)) { Sides = sides(this); Sides.Beasts = TrialBeasts.Attach(Sides); }
        if (SpawnFoes && Course == null) CallDeferred(MethodName.Spawn);
        if (Course == null) Echoes = EchoWalker.AttachAll(this);
    }

    /// <summary>Floor height along the room (a stair drops the floor to its far end's height).</summary>
    // 12/31: along a stair as well as a ramp: halfway down the Pyre's first stair counted as a fall, and a player who walked was put back at the top
    static float FloorAt(BlockoutData.Room r, float z)
    {
        foreach (var o in r.Objects.Where(o => o.Kind is "stair" or "ramp" && o.To != null))
        {
            var a = o.Pos; var b = o.To.Value;
            if (z >= b.Z) return b.Y;
            if (z > a.Z && b.Z > a.Z) return Mathf.Lerp(a.Y, b.Y, (z - a.Z) / (b.Z - a.Z));
        }
        return 0f;
    }

    void MakeRect(BlockoutData.Room r, BlockoutData.Room next)
    {
        var node = new Node3D { Name = "Room_" + r.Id };
        _geo.AddChild(node);
        node.Position = r.At;
        float w = r.W, l = r.L, cw = Data.CorridorW, ch = Data.CorridorH;
        // spans with no floor: gaps (near edge at pos.z, "width" metres along z) and stairs (pos.z to to.z)
        var holes = new List<(float z0, float z1, float depth)>();
        foreach (var o in r.Objects)
        {
            if (o.Kind == "gap") holes.Add((o.Pos.Z, o.Pos.Z + o.Num("width", 3f), o.Num("depth", 6f)));
            if (o.Kind is "stair" or "ramp" && o.To != null)
            {
                var to = o.To.Value;
                holes.Add((o.Pos.Z, to.Z, 0f));
                Slab(node, (o.Kind == "ramp" ? "Ramp_" : "Stair_") + o.Id, o.Pos, to, o.Num("width", o.Kind == "ramp" ? w : 3f), 0.6f, _floor);
            }
        }
        bool down = r.Shaft && next != null && next.At.Y < r.At.Y;
        float exitY = r.Shaft ? (next != null ? next.At.Y - r.At.Y : 0f) : FloorAt(r, l);
        // a door high in the end wall: the next room starts right above (moon hall 2 leaves from its top catwalk). A
        // shelf along the end wall at that height joins the door to whatever reaches it.
        if (!r.Shaft && next != null && !next.Open)
        {
            var gap = next.At - (r.At + new Vector3(0, exitY, l));
            float dy = next.At.Y - r.At.Y;
            if (Mathf.Abs(gap.Y) > new Vector2(gap.X, gap.Z).Length() + 1f && dy > exitY)
            {
                exitY = dy;
                Box(node, "ExitShelf", new Vector3(0, exitY - 0.25f, l - 1.25f), new Vector3(w, 0.5f, 2.5f), _floor);
            }
        }
        _exitY[r.Id] = exitY;
        if (down) Box(node, "Lip", new Vector3(0, -0.25f, 1f), new Vector3(w, 0.5f, 2f), _floor);
        else
        {
            float z = 0f;
            foreach (var h in holes.OrderBy(h => h.z0).Append((z0: l, z1: l, depth: 0f)))
            {
                if (h.z0 > z + 0.01f) Box(node, $"Floor_{z:0}", new Vector3(0, FloorAt(r, (z + h.z0) * 0.5f) - 0.25f, (z + h.z0) * 0.5f), new Vector3(w, 0.5f, h.z0 - z), _floor);
                if (h.depth > 0f) Box(node, $"Pit_{h.z0:0}", new Vector3(0, -h.depth - 0.25f, (h.z0 + h.z1) * 0.5f), new Vector3(w, 0.5f, h.z1 - h.z0 + 0.4f), _pit);
                z = Mathf.Max(z, h.z1);
            }
        }
        float lowY = Mathf.Min(Mathf.Min(0f, exitY), -holes.Select(h => h.depth).DefaultIfEmpty(0f).Max()) - 0.5f;
        float topY = Mathf.Max(Mathf.Max(0f, exitY) + Data.CorridorH + 1f, r.H);
        if (r.Shaft) { lowY = Mathf.Min(lowY, exitY - 1f); topY = Mathf.Max(0f, exitY) + 6f; }
        float wallH = topY - lowY, midY = (topY + lowY) * 0.5f;
        Box(node, "WallL", new Vector3(-w * 0.5f - 0.25f, midY, l * 0.5f), new Vector3(0.5f, wallH, l + 1f), _wall);
        Box(node, "WallR", new Vector3(w * 0.5f + 0.25f, midY, l * 0.5f), new Vector3(0.5f, wallH, l + 1f), _wall);
        EndWall(node, "WallBack", 0f, -0.25f, w, lowY, topY, 0f, cw, ch);
        var front = EndWall(node, "WallFront", l + 0.25f, l, w, lowY, topY, exitY, cw, ch);
        if (r.Window != Vector3.Zero) MakeWindow(r, node, front, lowY, topY);
        _bounds[r.Id] = (r.At + new Vector3(-w * 0.5f, lowY - 2f, 0f), r.At + new Vector3(w * 0.5f, topY, l));
    }

    /// <summary>An end wall with a door hole for the corridor, its sill at doorY.</summary>
    CsgBox3D EndWall(Node parent, string name, float z, float _, float w, float lowY, float topY, float doorY, float cw, float ch)
    {
        var wall = Box(parent, name, new Vector3(0, (topY + lowY) * 0.5f, z), new Vector3(w + 1f, topY - lowY, 0.5f), _wall);
        var hole = new CsgBox3D { Name = "DoorHole", Operation = CsgShape3D.OperationEnum.Subtraction, Size = new Vector3(cw, ch, 1f) };
        wall.AddChild(hole);
        hole.Position = new Vector3(0, doorY + ch * 0.5f - (topY + lowY) * 0.5f, 0);
        return wall;
    }

    /// <summary>The moon's window: a hole the size the file gives in the far wall, and the dead planet beyond it
    /// (a placeholder disc: black, one small green spot for the haven). The art thread owns the real image.</summary>
    void MakeWindow(BlockoutData.Room r, Node3D node, CsgBox3D front, float lowY, float topY)
    {
        var (ww, wh, bottom) = (r.Window.X, r.Window.Y, r.Window.Z);
        var hole = new CsgBox3D { Name = "Window", Operation = CsgShape3D.OperationEnum.Subtraction, Size = new Vector3(Mathf.Min(ww, r.W - 2f), wh, 1f) };
        front.AddChild(hole);
        hole.Position = new Vector3(0, bottom + wh * 0.5f - (topY + lowY) * 0.5f, 0);
        var planet = new MeshInstance3D { Name = "DeadPlanet", Mesh = new SphereMesh { Radius = 400f, Height = 800f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#0E0D12"), Roughness = 1f } };
        node.AddChild(planet);
        planet.Position = new Vector3(0, 40f, r.L + 700f);
        var haven = new MeshInstance3D { Name = "Haven", Mesh = new SphereMesh { Radius = 14f, Height = 28f }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#7BE38A"), EmissionEnabled = true, Emission = new Color("#7BE38A"), EmissionEnergyMultiplier = 1.5f } };
        node.AddChild(haven);
        haven.Position = new Vector3(-60f, 120f, r.L + 300f);
        Markers["window"] = node;
    }

    // ------------------------------------------------------------------ open scale
    /// <summary>One ground plane under every site, padded, at least the file's world size; a landmark at the Keeper.</summary>
    void MakeOpenGround(List<BlockoutData.Room> all)
    {
        float x0 = all.Min(r => r.At.X - r.Radius) - LevelTuning.OpenGroundPad, x1 = all.Max(r => r.At.X + r.Radius) + LevelTuning.OpenGroundPad;
        float z0 = all.Min(r => r.At.Z - r.Radius) - LevelTuning.OpenGroundPad, z1 = all.Max(r => r.At.Z + r.Radius) + LevelTuning.OpenGroundPad;
        if (Data.WorldSize.X > x1 - x0) { float c = (x0 + x1) * 0.5f; x0 = c - Data.WorldSize.X * 0.5f; x1 = c + Data.WorldSize.X * 0.5f; }
        if (Data.WorldSize.Y > z1 - z0) { float c = (z0 + z1) * 0.5f; z0 = c - Data.WorldSize.Y * 0.5f; z1 = c + Data.WorldSize.Y * 0.5f; }
        OpenGround = new Rect2(x0, z0, x1 - x0, z1 - z0);
        _groundY = Mathf.Min(0f, all.Min(r => r.At.Y));   // Dawnlight's Waste steps down: the ground is the lowest site
        Box(_geo, "Ground", new Vector3((x0 + x1) * 0.5f, _groundY - 0.25f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 0.5f, z1 - z0), _floor);
        var k = Data.Keeper ?? all[^1];
        float h = Data.Labyrinth switch { "thrum" => 140f, "aqua" => 70f, _ => 40f };
        var mark = new CsgCylinder3D { Name = "Landmark", Radius = Data.Labyrinth == "thrum" ? 9f : 2.5f, Height = h, Sides = 12, Material = _prop, UseCollision = false };
        _geo.AddChild(mark);
        mark.Position = k.At + new Vector3(0, h * 0.5f, k.Radius + 6f);
        var tip = new OmniLight3D { Name = "LandmarkLight", Position = k.At + new Vector3(0, h + 2f, k.Radius + 6f), OmniRange = 40f, LightEnergy = 2f, LightColor = Data.Labyrinth == "volt" ? new Color("#BFD8FF") : new Color("#FFE6A8") };
        AddChild(tip);
        if (Data.Labyrinth == "aqua" || Data.Tide != "")
        {
            var water = new MeshInstance3D { Name = "Tide", Mesh = new PlaneMesh { Size = new Vector2(x1 - x0, z1 - z0) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.3f, 0.6f, 0.62f, 0.45f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.1f } };
            AddChild(water);
            water.Position = new Vector3((x0 + x1) * 0.5f, 0.1f, (z0 + z1) * 0.5f);
            Markers["tide"] = water;
        }
    }

    /// <summary>A site: a round pad at the centre's height (raised sites get a ramp down toward the previous site), a
    /// faint edge ring, and a reset stone at the edge facing the way the player came.</summary>
    public readonly Dictionary<string, Vector3> RampDir = new();
    /// <summary>Where a raised site's ramp meets the ground, in the level's frame (null = the site is flat).</summary>
    public Vector3? RampFoot(string id) => RampDir.TryGetValue(id, out var d) && Data.RoomById(id) is { } r ? r.At + d * (r.Radius + Mathf.Max(6f, (r.At.Y - _groundY) * LevelTuning.SiteRampRun)) - Vector3.Up * (r.At.Y - _groundY) : null;
    /// <summary>12/30: toward the site before it, turned just far enough that the ramp does not start inside a neighbouring hill
    /// (Stormheart's last two did, so from the heath nobody could walk up them).</summary>
    Vector3 ClearRamp(BlockoutData.Room r, Vector3 dir, float run)
    {
        foreach (float deg in new[] { 0f, 20f, -20f, 40f, -40f, 60f, -60f, 80f, -80f, 100f })
        {
            var d = dir.Rotated(Vector3.Up, Mathf.DegToRad(deg)); var foot = r.At + d * (r.Radius + run);
            if (!Data.AllRooms.Any(o => o != r && o.Open && o.At.Y - _groundY > 0.3f && ((o.At - foot) with { Y = 0f }).Length() < o.Radius + 4f)) return d;
        }
        return dir;
    }

    void MakeSite(BlockoutData.Room r, BlockoutData.Room prev)
    {
        var node = new Node3D { Name = "Site_" + r.Id };
        _geo.AddChild(node);
        node.Position = r.At;
        float rad = r.Radius, y = r.At.Y - _groundY;   // height above the ground
        var from = prev != null ? (prev.At - r.At) with { Y = 0 } : Vector3.Back * -1f;
        var dir = from.LengthSquared() > 0.01f ? from.Normalized() : Vector3.Forward;
        if (y > 0.05f)
        {
            var pad = new CsgCylinder3D { Name = "Pad", Radius = rad, Height = y + 0.5f, Sides = 32, Material = _floor, UseCollision = true };
            node.AddChild(pad);
            pad.Position = new Vector3(0, -(y + 0.5f) * 0.5f + 0.0f, 0);
            float run = Mathf.Max(6f, y * LevelTuning.SiteRampRun);
            dir = ClearRamp(r, dir, run); RampDir[r.Id] = dir;
            // 12/31: the pad is a 32-sided drum, so a ramp that starts at a flat side leaves a lip at a corner that stops the feet:
            // it starts at the corners' ring, and a landing covers the sliver in between
            var top = dir * rad; Slab(node, "Landing", dir * (rad - 1.6f) + Vector3.Up * 0.005f, top + Vector3.Up * 0.005f, LevelTuning.SiteRampWidth, 0.4f, _floor); var foot = dir * (rad + run) - Vector3.Up * y;
            Slab(node, "Ramp", top, foot, LevelTuning.SiteRampWidth, 0.6f, _floor);
        }
        var ring = new MeshInstance3D { Name = "Edge", Mesh = new TorusMesh { InnerRadius = rad - 0.15f, OuterRadius = rad + 0.15f, Rings = 48 }, MaterialOverride = _mark };
        node.AddChild(ring);
        ring.Position = Vector3.Up * 0.03f;
        var stone = Marker("reset_" + r.Id, "reset_stone", r.Id, r.At + dir * (rad - 1f) + dir.Rotated(Vector3.Up, Mathf.Pi / 2f) * (y > 0.05f ? LevelTuning.SiteRampWidth * 0.5f + 0.6f : 0f) + Vector3.Up * 0.02f, new Vector3(0.6f, 1f, 0.6f), _prop, false);
        stone.AddToGroup("reset_stone");
        _exitY[r.Id] = 0f;
        _bounds[r.Id] = (r.At + new Vector3(-rad, -3f, -rad), r.At + new Vector3(rad, 30f, rad));
    }

    void MakeRound(BlockoutData.Room r, BlockoutData.Room next)
    {
        var node = new Node3D { Name = "Room_" + r.Id };
        _geo.AddChild(node);
        node.Position = r.At;
        float rad = r.Radius > 0 ? r.Radius : r.W * 0.5f, cw = Data.CorridorW, ch = Data.CorridorH;
        var floor = new CsgCylinder3D { Name = "Floor", Radius = rad + 0.5f, Height = 0.5f, Sides = 32, Material = _floor, UseCollision = true };
        node.AddChild(floor);
        floor.Position = new Vector3(0, -0.25f, rad);
        var wall = new CsgCylinder3D { Name = "Wall", Radius = rad + 1f, Height = r.H, Sides = 32, Material = _wall, UseCollision = true };
        node.AddChild(wall);
        wall.Position = new Vector3(0, r.H * 0.5f, rad);
        var inner = new CsgCylinder3D { Name = "Inside", Operation = CsgShape3D.OperationEnum.Subtraction, Radius = rad, Height = r.H + 1f, Sides = 32 };
        wall.AddChild(inner);
        foreach (var (zz, n) in new[] { (-rad, "DoorIn"), (rad, "DoorOut") })
        {
            var hole = new CsgBox3D { Name = n, Operation = CsgShape3D.OperationEnum.Subtraction, Size = new Vector3(cw, ch, 3f) };
            wall.AddChild(hole);
            hole.Position = new Vector3(0, ch * 0.5f - r.H * 0.5f, zz);
        }
        _exitY[r.Id] = 0f;
        _bounds[r.Id] = (r.At + new Vector3(-rad, -3f, 0f), r.At + new Vector3(rad, r.H, rad * 2f));
    }

    void MakeCorridor(BlockoutData.Room a, BlockoutData.Room b)
    {
        var from = a.At + new Vector3(0, _exitY.GetValueOrDefault(a.Id), a.Length);
        var to = b.At;
        if (from.DistanceTo(to) < 0.3f) return;
        var node = new Node3D { Name = $"Corridor_{a.Id}_{b.Id}" };
        _geo.AddChild(node);
        float cw = Data.CorridorW, ch = Data.CorridorH;
        Slab(node, "Floor", from, to, cw + 0.2f, 0.5f, _floor);
        var side = (to - from) with { Y = 0 };
        var right = side.LengthSquared() > 0.01f ? side.Normalized().Cross(Vector3.Up) : Vector3.Right;
        var up = Vector3.Up * ch;
        var wl = Slab(node, "WallL", from - right * (cw * 0.5f + 0.25f) + up, to - right * (cw * 0.5f + 0.25f) + up, 0.5f, ch, _wall);
        var wr = Slab(node, "WallR", from + right * (cw * 0.5f + 0.25f) + up, to + right * (cw * 0.5f + 0.25f) + up, 0.5f, ch, _wall);
        Slab(node, "Roof", from + up + Vector3.Up * 0.5f, to + up + Vector3.Up * 0.5f, cw + 1f, 0.5f, _wall);
        // a reset stone at the tunnel mouth, facing the room it resets
        var stone = Marker("reset_" + b.Id, "reset_stone", b.Id, to - (to - from).Normalized() * 1.2f + Vector3.Up * 0.5f, new Vector3(0.6f, 1f, 0.6f), _prop, false);
        stone.AddToGroup("reset_stone");
    }

    // ------------------------------------------------------------------ objects
    Node3D Marker(string id, string kind, string room, Vector3 levelPos, Vector3 size, Material mat, bool collide)
    {
        var n = new Node3D { Name = "Obj_" + (id == "" ? kind : id) };
        AddChild(n);
        n.Position = levelPos;
        n.SetMeta("id", id); n.SetMeta("kind", kind); n.SetMeta("room", room);
        n.AddToGroup("blockout_obj");
        if (size != Vector3.Zero)
        {
            var b = new CsgBox3D { Name = "Shape", Size = size, Material = mat, UseCollision = collide };
            n.AddChild(b);
            b.Position = new Vector3(0, size.Y * 0.5f, 0);
        }
        if (ShowLabels) n.AddChild(new Label3D { Text = $"{id}\n{kind}", FontSize = 24, PixelSize = 0.006f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Position = new Vector3(0, size.Y + 0.5f, 0) });
        if (id != "") Markers[id] = n;
        return n;
    }

    void MakeObjects(BlockoutData.Room r)
    {
        float pitDepth = r.Objects.Where(o => o.Kind == "gap").Select(o => o.Num("depth", 6f)).DefaultIfEmpty(10f).Max();
        foreach (var o in r.Objects)
        {
            var at = Local(r, o.Pos);
            var size = o.Size;
            switch (o.Kind)
            {
                case "gap" or "stair" or "rule":
                    if (o.Kind == "rule") Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
                    break;
                case var k when k.StartsWith("door"):
                    MakeDoor(r, o, at);
                    break;
                case "pillar" when r.Objects.Any(x => x.Kind == "gap"):
                    {
                        float top = o.Num("top", 0f), bottom = -pitDepth - 0.5f;
                        var n = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
                        var c = new CsgCylinder3D { Name = "Shape", Radius = 0.8f, Height = top - bottom, Sides = 12, Material = _prop, UseCollision = true };
                        n.AddChild(c);
                        c.Position = new Vector3(0, (top + bottom) * 0.5f, 0);
                        break;
                    }
                case "ramp":
                    Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);   // built with the floor (MakeRect)
                    break;
                case "ladder" or "chain_climb":
                    {
                        // a ladder the player climbs (Climb, below); the rungs are the look only
                        var n = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
                        var tops = new List<Vector3>();
                        if (o.To != null) tops.Add(o.To.Value);
                        else tops.Add(o.Pos + Vector3.Up * LevelTuning.LadderHeight);
                        var starts = new List<Vector3> { o.Pos };
                        if (o.Points.TryGetValue("also", out var also)) foreach (var a in also) { starts.Add(a); tops.Add(a + Vector3.Up * LevelTuning.LadderHeight); }
                        for (int k = 0; k < starts.Count; k++)
                        {
                            var a = starts[k]; var b = tops[Mathf.Min(k, tops.Count - 1)];
                            Ladders.Add(new Ladder { Id = o.Id + (k > 0 ? "_" + k : ""), Kind = o.Kind, Bottom = Local(r, a), Top = Local(r, b) });
                            int steps = Mathf.Max(1, Mathf.CeilToInt((b.Y - a.Y) / LevelTuning.LadderRung));
                            for (int i = 1; i <= steps; i++)
                            {
                                var p = a.Lerp(b, i / (float)steps);
                                Box(n, $"Rung{k}_{i}", Local(r, p) - at - Vector3.Up * 0.15f, new Vector3(1.2f, 0.3f, 0.8f), _prop, false);
                            }
                        }
                        break;
                    }
                case "ending_place":
                    MakeEndingPlace(r, o, at);
                    break;
                case "cover_pillar" or "kneel_ring" or "save_point" or "reset_stone" or "lore_pickup":
                    Marker(o.Id, o.Kind, r.Id, at, size ?? (o.Kind == "kneel_ring" ? new Vector3(0.6f, 0.1f, 0.6f) : new Vector3(0.8f, 1f, 0.8f)), o.Kind == "cover_pillar" ? _wall : _prop, o.Kind == "cover_pillar");
                    break;
                case "switch" or "water_pools" or "heal_target" or "bell" or "sludge_block" when o.Num("count", o.Num("segments", 0f)) > 1f:
                    {
                        // a ring (or a row) of count pieces: on "radius" round the spot, else 3 m apart across it
                        var n = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
                        int count = (int)o.Num("count", o.Num("segments", 1f));
                        float ringR = o.Num("radius", o.Kind == "water_pools" ? 0f : 0f);
                        for (int i = 0; i < count; i++)
                        {
                            var off = ringR > 0f && o.Kind != "water_pools"
                                ? new Vector3(Mathf.Sin(i * Mathf.Tau / count), 0, Mathf.Cos(i * Mathf.Tau / count)) * ringR
                                : new Vector3((i - (count - 1) * 0.5f) * (o.Kind == "water_pools" ? ringR * 2.4f + 1f : 3f), 0, 0);
                            var piece = Marker($"{o.Id}_{i}", o.Kind == "water_pools" ? "water_pool" : o.Kind, r.Id, at + off,
                                o.Kind == "water_pools" ? new Vector3(ringR * 1.6f, 0.05f, ringR * 1.6f) : o.Kind == "sludge_block" ? new Vector3(3f, 2f, 1f) : new Vector3(0.6f, 1.2f, 0.6f),
                                o.Kind == "sludge_block" ? _pit : _prop, o.Kind == "sludge_block");
                            piece.AddToGroup(o.Id);
                        }
                        break;
                    }
                case "sludge_pool":
                    Marker(o.Id, o.Kind, r.Id, at, new Vector3(o.Num("radius", 3f) * 2f, 0.05f, o.Num("radius", 3f) * 2f), _pit, false);
                    break;
                case "hollow_wall":
                    Marker(o.Id, o.Kind, r.Id, at, new Vector3(6f, 4f, 0.8f), _wall, true);
                    break;
                case "ramp_crack" when o.Points.TryGetValue("path", out var way):
                    {   // 12/31: a way up that turns: one slope after the other. The Pyre's rubble was a single slope of 76 degrees, which nobody could climb
                        var n = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
                        for (int i = 1; i < way.Count; i++) Slab(n, $"Shape{i}", way[i - 1] - o.Pos + (way[i] - way[i - 1]).Normalized() * 0.1f, way[i] - o.Pos - (way[i] - way[i - 1]).Normalized() * 0.1f, o.Num("width", 1.4f), 0.4f, _floor);
                        // (a slab reaches 0.1 past its ends: taken off here, or each joint is a kerb)
                        // solid under a slope down to the floor, so nobody walks in below it
                        for (int i = 1; i < way.Count; i++)
                        {
                            Vector3 a = way[i - 1], d = way[i] - a; float flat = (d with { Y = 0f }).Length(); int k = Mathf.CeilToInt(flat / 0.9f);
                            for (int j = 0; j < k; j++)
                            {
                                var mid = a + d * ((j + 0.5f) / k); float high = mid.Y - Mathf.Abs(d.Y) * 0.5f / k - 0.25f; if (high < 0.2f) continue;
                                var b = new CsgBox3D { Name = $"Under{i}_{j}", Size = new Vector3(o.Num("width", 1.4f), high, flat / k + 0.05f), Material = _floor, UseCollision = true };
                                n.AddChild(b); b.Position = (mid with { Y = high * 0.5f }) - o.Pos; b.Rotation = new Vector3(0f, Mathf.Atan2(d.X, d.Z), 0f);
                            }
                        }
                        break;
                    }
                case "platform" or "bridge" or "ramp_crack" or "ledge_walk" or "catwalk" or "conductor_line":
                    if (o.To != null) { var n = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false); Slab(n, "Shape", Vector3.Zero, o.To.Value - o.Pos, o.Num("width", 2f), 0.5f, _floor); }
                    else { var s = size ?? new Vector3(o.Num("width", 3f), 0.5f, o.Num("length", 3f)); Marker(o.Id, o.Kind, r.Id, at - Vector3.Up * s.Y, s, _floor, true); }
                    break;
                case "ledge_climb":
                    {
                        var n = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
                        if (o.Points.TryGetValue("ledges", out var ledges))
                            foreach (var (p, i) in ledges.Select((p, i) => (p, i)))
                            {
                                float deep = Mathf.Max(0.6f, o.Num("width", 0.6f) * 2f);
                                Box(n, $"Ledge{i}", Local(r, p) - at - Vector3.Up * 0.15f, new Vector3(1.4f, 0.3f, deep), _floor);
                                // traversal lane 12/10: each climbing ledge's room-side lip is a marked hang ledge (Sly)
                                var lip = Local(r, p) + Vector3.Right * 0.7f;
                                AddChild(Remiris.Movement.TraverseSpot.Ledge($"{o.Id}_lip{i}", lip + Vector3.Back * (deep * 0.5f - 0.05f), lip + Vector3.Forward * (deep * 0.5f - 0.05f), Vector3.Right));
                            }
                        break;
                    }
                case "glints" or "relic" or "focus_pickup":
                    {   // plan phase 2 (12/10): collectibles and foci. glints: pos..to, "count"; relic: "relic" id; focus_pickup: "focus" id
                        var holder = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
                        if (o.Kind == "glints")
                            Glint.Trail(holder, Data.Name + "_" + o.Id, Vector3.Zero, (o.To.HasValue ? Local(r, o.To.Value) : at) - at, (int)o.Num("count", 5f), o.Num("lift", 0.6f));
                        else if (o.Kind == "relic") holder.AddChild(new RelicPickup { Name = "Relic", Id = o.Str("relic"), Position = Vector3.Up * 0.8f });
                        else holder.AddChild(new FocusPickup { Name = "Focus", Id = o.Str("focus"), Position = Vector3.Up * 0.9f });
                        break;
                    }
                case "ledge" or "rope" or "rail" or "swing":
                    {   // traversal lane 12/10: marked spots. ledge: pos..to along the lip, "out" = the hang side; rope / rail:
                        // pos..to; swing: pos = the pivot, "length" = the rope
                        Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
                        var to = o.To.HasValue ? Local(r, o.To.Value) : at + Vector3.Back;
                        Remiris.Movement.TraverseSpot spot = o.Kind switch
                        {
                            "ledge" => Remiris.Movement.TraverseSpot.Ledge(o.Id, at, to, o.Points.TryGetValue("out", out var ol) && ol.Count == 1 ? ol[0] : Vector3.Back),
                            "swing" => Remiris.Movement.TraverseSpot.SwingRope(o.Id, at, o.Num("length", 3.5f)),
                            _ => Remiris.Movement.TraverseSpot.RopeLine(o.Id, at, to, o.Kind == "rail"),
                        };
                        AddChild(spot);
                        Spots.Add(spot);
                        break;
                    }
                case "path" or "path_squeeze":
                    {
                        float len = Mathf.Min(o.Num("length", 10f), r.L - o.Pos.Z - 0.5f);
                        Marker(o.Id, o.Kind, r.Id, at + new Vector3(0, 0.01f, len * 0.5f), new Vector3(o.Num("width", 1f), 0.02f, Mathf.Max(0.5f, len)), _mark, false);
                        break;
                    }
                case "statue_mover":
                    Marker(o.Id, o.Kind, r.Id, at, new Vector3(0.8f, 2.2f, 0.8f), _prop, true).AddToGroup("statue_mover");
                    break;
                case "npc_frozen":
                    Marker(o.Id, o.Kind, r.Id, at, new Vector3(0.9f, 1.9f, 0.9f), _pit, true);
                    break;
                case "brazier" or "plaque" or "fuel_store_sealed" or "lantern_niche":
                    Marker(o.Id, o.Kind, r.Id, at, size ?? new Vector3(0.9f, 1f, 0.9f), _prop, true);
                    break;
                case "freeze_spots":
                    {
                        var n = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
                        if (o.Points.TryGetValue("spots", out var spots))
                            foreach (var (p, i) in spots.Select((p, i) => (p, i)))
                            {
                                var v = Marker($"{o.Id}_{i}", "freeze_spot", r.Id, Local(r, p) + Vector3.Back * 0f, new Vector3(1.6f, 0.05f, 0.6f), _mark, false);
                                v.AddToGroup("freeze_spot");
                            }
                        break;
                    }
                default:   // lamps, wicks, hooks, items, drafts, smoke, light shafts...: a small marker for puzzle code to dress
                    {
                        var mk = Marker(o.Id, o.Kind, r.Id, at, size ?? new Vector3(0.35f, 0.35f, 0.35f), _mark, false);
                        // chemistry pieces dress themselves a moment later (LevelChemistry.Pieces): never a yellow ghost box meanwhile
                        if (o.Kind.StartsWith("chem_") && !ShowLabels && mk.GetNodeOrNull<Node3D>("Shape") is { } ghost) ghost.Visible = false;
                        break;
                    }
            }
        }
    }

    /// <summary>The moon's five ending places: the Stair of Seven (seven steps, a socket per power), the seal stone, the
    /// iron ring, the black seam and the lamp line. Shapes and sockets only; what each place does is the game thread's.</summary>
    void MakeEndingPlace(BlockoutData.Room r, BlockoutData.Obj o, Vector3 at)
    {
        var place = o.Str("place", o.Id);
        var n = Marker(o.Id, "ending_place", r.Id, at, Vector3.Zero, null, false);
        n.SetMeta("place", place);
        n.AddToGroup("ending_place");
        switch (place)
        {
            case "stair_of_seven":
                {
                    var size = o.Size ?? new Vector3(16f, 12f, 22f);
                    // sockets list is objects inside "sockets": read them back from the raw text (power, step, pos)
                    var raw = o.Str("sockets");
                    var m = System.Text.RegularExpressions.Regex.Matches(raw, @"""power""\s*:\s*""(\w+)"".*?""pos""\s*:\s*\[([^\]]+)\]", System.Text.RegularExpressions.RegexOptions.Singleline);
                    int steps = Mathf.Max(7, m.Count);
                    for (int i = 0; i < steps; i++)
                    {
                        float y1 = size.Y * (i + 1) / steps, z0 = size.Z * i / steps;
                        Box(n, $"Step{i + 1}", new Vector3(0, y1 * 0.5f, z0 + size.Z / steps * 0.5f), new Vector3(size.X, y1, size.Z / steps), _floor);
                    }
                    foreach (System.Text.RegularExpressions.Match x in m)
                    {
                        var v = x.Groups[2].Value.Split(',').Select(t => float.Parse(t.Trim(), System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                        if (v.Length < 3) continue;
                        var sock = Marker($"{o.Id}_{x.Groups[1].Value}", "socket", r.Id, Local(r, new Vector3(v[0], v[1], v[2])), new Vector3(0.5f, 0.3f, 0.5f), _mark, false);
                        sock.SetMeta("power", x.Groups[1].Value);
                        sock.AddToGroup("stair_socket");
                    }
                    break;
                }
            case "seal_stone":
                Box(n, "Stone", new Vector3(0, 0.55f, 0), o.Size ?? new Vector3(2f, 1.1f, 1.4f), _prop);
                break;
            case "iron_ring":
                {
                    float rr = o.Num("radius", 2.5f);
                    int sockets = (int)o.Num("sockets", 6f);
                    for (int i = 0; i < sockets; i++)
                        Box(n, $"Socket{i}", new Vector3(Mathf.Sin(i * Mathf.Tau / sockets) * rr, o.Num("socketHeight", 1f) * 0.5f, Mathf.Cos(i * Mathf.Tau / sockets) * rr), new Vector3(0.4f, o.Num("socketHeight", 1f), 0.4f), _door);
                    break;
                }
            case "black_seam":
                if (o.To != null) Slab(n, "Seam", Vector3.Up * 0.03f, o.To.Value - o.Pos + Vector3.Up * 0.03f, o.Num("width", 2f), 0.05f, _pit);
                break;
            case "tether_line":
                {   // 12/31: the chain of black stones from the anchor up the glass, a cold glint on each (it was an empty floor with a prompt)
                    Box(n, "Anchor", new Vector3(0f, 0.45f, 0f), new Vector3(1.1f, 0.9f, 1.1f), SiteKit.Mat("#14121A", 0f));
                    if (o.To is not { } far) break;
                    var span = far - o.Pos; int stones = 12;
                    for (int i = 1; i <= stones; i++)
                    {
                        var p = span * (i / (float)stones);
                        Box(n, $"Tether{i}", p + Vector3.Up * 0.4f, new Vector3(0.6f, 0.6f, 0.6f), SiteKit.Mat("#14121A", 0f));
                        Box(n, $"TetherLink{i}", span * ((i - 0.5f) / stones) + Vector3.Up * 0.4f, new Vector3(0.12f, 0.12f, 0.12f), SiteKit.Mat("#7FC8A0", 1.4f));
                    }
                    break;
                }
            case "lamp_line":
                if (o.To != null)
                {
                    int lamps = (int)o.Num("lamps", 12f);
                    for (int i = 0; i < lamps; i++)
                    {
                        var p = Vector3.Zero.Lerp(o.To.Value - o.Pos, i / (float)Mathf.Max(1, lamps - 1));
                        var l = new OmniLight3D { Name = $"Lamp{i}", Position = p + Vector3.Up * 1.5f, OmniRange = 5f, LightEnergy = 0.8f, LightColor = new Color(Remiris.Art.LightPalette.Lamp) };
                        n.AddChild(l);
                    }
                }
                break;
        }
    }

    void MakeDoor(BlockoutData.Room r, BlockoutData.Obj o, Vector3 at)
    {
        var d = new Door { Id = o.Id, Kind = o.Kind, OpensWhen = o.Str("opensWhen"), Room = r.Id };
        Doors[o.Id] = d;
        var n = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
        bool atEnd = !r.Open && (o.Pos.Z <= 0.5f || o.Pos.Z >= r.Length - 0.5f);
        // a plain door at a room end is an open doorway; any special door (frozen, seals, light held, asks...) is shut
        bool gated = d.OpensWhen != "" || !atEnd || o.Kind != "door";
        if (!gated || o.Kind == "door_entry") { d.Open = true; return; }
        float dw = r.Open ? o.Num("width", 4f) : atEnd ? Data.CorridorW : o.Num("width", 2f), dh = r.Open ? 4f : Data.CorridorH;
        d.Body = new CsgBox3D { Name = "Leaf", Size = new Vector3(dw, dh, 0.4f), Material = o.Kind == "door_frozen" ? _pit : _door, UseCollision = true };
        n.AddChild(d.Body);
        d.Body.Position = new Vector3(0, dh * 0.5f, 0);
        if (Data.Labyrinth == "pyre" && o.Kind != "door_frozen")
        {
            var rim = new StandardMaterial3D { AlbedoColor = new Color("#E0442A"), EmissionEnabled = true, Emission = new Color("#E0442A"), EmissionEnergyMultiplier = 0.8f };
            var mouth = new StandardMaterial3D { AlbedoColor = new Color("#FF7A2E"), EmissionEnabled = true, Emission = new Color("#FF7A2E"), EmissionEnergyMultiplier = 1.6f };
            n.AddChild(new MeshInstance3D { Name = "Rim", Mesh = new BoxMesh { Size = new Vector3(dw + 0.12f, dh + 0.12f, 0.06f) }, MaterialOverride = rim, Position = new Vector3(0, dh * 0.5f, -0.24f) });
            n.AddChild(new MeshInstance3D { Name = "Mouth", Mesh = new BoxMesh { Size = new Vector3(dw * 0.32f, dh * 0.4f, 0.05f) }, MaterialOverride = mouth, Position = new Vector3(0, dh * 0.48f, -0.28f) });
        }
    }

    /// <summary>True when every "a &amp;&amp; b" term is a story flag or a state; null when the condition is in words.</summary>
    public bool? Holds(string cond)
    {
        if (string.IsNullOrWhiteSpace(cond)) return null;
        var terms = cond.Split("&&").Select(t => t.Trim()).ToList();
        if (terms.Any(t => t.Length == 0 || t.Contains(' '))) return null;
        // "a|b" inside a term: either one will do (the moon gate opens to Dawnlight or to the Shadow)
        return terms.All(t => t.Split('|').Any(x => x.Length > 0 && (States.Contains(x) || StoryFlags.Has(x))));
    }

    public void SetState(string state) { States.Add(state); CheckDoors(); }

    public bool OpenDoor(string id)
    {
        if (!Doors.TryGetValue(id, out var d) || d.Open) return false;
        d.Open = true;
        if (d.Body != null && IsInstanceValid(d.Body)) { d.Body.UseCollision = false; d.Body.Visible = false; }
        DoorOpened?.Invoke(id);
        return true;
    }

    void CheckDoors()
    {
        foreach (var d in Doors.Values) if (!d.Open && Holds(d.OpensWhen) == true) OpenDoor(d.Id);
    }

    // ------------------------------------------------------------------ foes and Echo
    public static string BodyDef(string body) => body switch
    {
        "cult_adept" => "cultist",
        _ => EnemyDefs.Table.ContainsKey(body) ? body : "thrall",
    };

    void Spawn()
    {
        foreach (var r in Data.AllRooms)
        {
            var list = FoesByRoom[r.Id] = new();
            foreach (var f in r.Foes)
            {
                var at = World(r, InsideRoom(r, f.Pos));
                IEnumerable<Vector3> loop = f.Behaviour == "patrol" ? new[] { at, World(r, f.Pos + new Vector3(0, 0, Mathf.Min(6f, r.L - f.Pos.Z - 1f))) } : null;
                var e = EnemyAI.Spawn(this, BodyDef(f.Body), at, Mathf.Pi + GlobalRotation.Y, loop, "blockout:" + f.Id);
                e.TakesTurns = !e.Def.IsThrall;   // v10 polish: level foes take turns like the campaign's (thralls share the attack token)
                if (f.Ward != "" && Elements.TryParse(f.Ward, out var pol)) EnemyWard.Attach(e, pol, Mathf.Max(2, f.Tier));
                list.Add(e);
            }
        }
    }

    /// <summary>v10 fight bot: a foe the file places past a box room's walls (pyre_r3's kennel and store foes stand
    /// behind doors the blockout doesn't build yet) spawned in the void and popped up onto the corridor roof, where
    /// nobody could reach it. Keep such foes just inside the room, by the door they wait behind.</summary>
    public static Vector3 InsideRoom(BlockoutData.Room r, Vector3 pos)
    {
        if (r.Open || r.Round || r.Shaft) return pos;
        float m = Constants.BlockoutFoeWallMargin;
        return new Vector3(Mathf.Clamp(pos.X, -r.W * 0.5f + m, r.W * 0.5f - m), pos.Y, Mathf.Clamp(pos.Z, m, r.L - m));
    }

    void MakeEcho(BlockoutData.Room r)
    {
        if (r.Echo.Count < 2) return;
        var curve = new Curve3D();
        foreach (var p in r.Echo) curve.AddPoint(Local(r, p) + Vector3.Up * 0.05f);
        AddChild(new Path3D { Name = "Echo_" + r.Id, Curve = curve });
    }

    // ------------------------------------------------------------------ rooms in play
    /// <summary>The room a level-frame point is in, or "".</summary>
    public string RoomAt(Vector3 levelPos)
    {
        foreach (var (id, (min, max)) in _bounds)
        {
            var r = Data.RoomById(id);
            if (r.Open)
            {
                var d = levelPos - r.At; d.Y = 0;
                if (d.Length() <= r.Radius && levelPos.Y >= min.Y && levelPos.Y <= max.Y) return id;
            }
            else if (r.Round)
            {
                var c = r.At + new Vector3(0, 0, r.Radius);
                var d = levelPos - c; d.Y = 0;
                if (d.Length() <= r.Radius + 0.3f && levelPos.Y >= min.Y && levelPos.Y <= max.Y) return id;
            }
            else if (levelPos.X >= min.X - 0.3f && levelPos.X <= max.X + 0.3f && levelPos.Z >= min.Z && levelPos.Z <= max.Z && levelPos.Y >= min.Y && levelPos.Y <= max.Y) return id;
        }
        return "";
    }

    bool FoesDown(string room) => !FoesByRoom.TryGetValue(room, out var l) || l.All(e => !IsInstanceValid(e) || e.Health == null || e.Health.IsDead);

    /// <summary>One step of play with the player at this world point (tests call it directly).</summary>
    public void Track(Vector3 world, float d)
    {
        var p = ToLocal(world);
        string room = RoomAt(p);
        if (room != "" && room != CurrentRoom)
        {
            CurrentRoom = room;
            // The checkpoint is the room just entered (World Frame III item 29). A death outside a campaign Fight
            // uses this point. Pits still call Respawn(), which lands on the same entry.
            SetPlayerReturn(Entry(room), GlobalRotation.Y + Mathf.Pi);
            if (Entered.Add(room))
            {
                // reaching the Keeper's room finishes the walk (labyrinth.<power>.walk, the quest's first step)
                if (Data.Keeper != null && room == Data.Keeper.Id && Data.Labyrinth != "") StoryFlags.Set($"labyrinth.{Data.Labyrinth}.walk");
                RoomEntered?.Invoke(room);
            }
        }
        CheckDoors();
        foreach (var id in Entered.ToList())
        {
            if (Cleared.Contains(id)) continue;
            var r = Data.RoomById(id);
            bool far = r.Open ? CurrentRoom != id : CurrentRoom != id || p.Z - r.At.Z >= r.Length - 3f;
            bool done = r.IsKeeper ? StoryFlags.Has($"labyrinth.{Data.Labyrinth}.keeper") : FoesDown(id) && far;
            if (done && (r.IsKeeper || Entered.Contains(id) && far))
            { Cleared.Add(id); RoomCleared?.Invoke(id); }
        }
        // a fall into a pit or off the level: back to the room's entry (the reset stone) after a moment
        float lowest = _bounds.Values.Select(b => b.min.Y).DefaultIfEmpty(-50f).Min();
        var cur = Data.RoomById(CurrentRoom);
        bool inPit = cur != null && !cur.Shaft && !cur.Round && !cur.Open && p.Y < cur.At.Y + Mathf.Min(0f, FloorAt(cur, p.Z - cur.At.Z)) - 2.5f;
        if (!KitFalls.Contains(CurrentRoom) && (inPit || p.Y < lowest - 10f)) { _lowT += d; if (_lowT >= LevelTuning.PitRespawnSeconds) Respawn(); }
        else _lowT = 0f;
    }

    public void Respawn()
    {
        _lowT = 0f; Respawns++;
        if (Player != null && IsInstanceValid(Player)) Player.TeleportTo(Entry(CurrentRoom != "" ? CurrentRoom : Data.Rooms.FirstOrDefault()?.Id ?? ""), GlobalRotation.Y + Mathf.Pi);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Player == null || !IsInstanceValid(Player)) return;
        Track(Player.GlobalPosition, (float)delta);
        if (Ladders.Count == 0 || Player.CutsceneLock) return;
        bool up = InputMap.HasAction(InputActions.MoveForward) && Input.IsActionPressed(InputActions.MoveForward)
                  || InputMap.HasAction(InputActions.Jump) && Input.IsActionPressed(InputActions.Jump);
        bool down = InputMap.HasAction(InputActions.MoveBack) && Input.IsActionPressed(InputActions.MoveBack);
        var fwd = -Player.GlobalBasis.Z with { Y = 0 };
        if (Climb(Player.GlobalPosition, up ? 1 : down ? -1 : 0, fwd, (float)delta) is { } feet)
        {
            // 12/31: with a real body the climb never left the ground: the floor snap took back each frame's four centimetres, and the
            // forward press walked the body off the ladder's line. Off the floor with the first rung, and held close to the line.
            if (up && Player.IsOnFloor() && OnLadder != null) feet += Vector3.Up * LevelTuning.LadderFirstRung;
            if (OnLadder is { } on)
            {
                var p = ToLocal(feet); var seg = on.Top - on.Bottom;
                var line = on.Bottom + seg * Mathf.Clamp((p.Y - on.Bottom.Y) / Mathf.Max(0.1f, seg.Y), 0f, 1f);
                var hang = (p - line) with { Y = 0f };
                if (hang.Length() > LevelTuning.LadderHang) feet = ToGlobal((line + hang.Normalized() * LevelTuning.LadderHang) with { Y = p.Y });
            }
            Player.Velocity = Vector3.Zero;
            Player.GlobalPosition = feet;
        }
    }

    // ------------------------------------------------------------------ ladders
    public sealed class Ladder
    {
        public string Id = "", Kind = "";
        public Vector3 Bottom, Top;   // level frame
    }
    public readonly List<Ladder> Ladders = new();
    /// <summary>Traversal lane 12/10: the level's own marked spots from data (ledge, rope, rail, swing).</summary>
    public readonly List<Remiris.Movement.TraverseSpot> Spots = new();
    /// <summary>The ladder the player is on (null when not climbing).</summary>
    public Ladder OnLadder { get; private set; }
    public event Action<string> LadderTopped;

    /// <summary>12/31: off the top the way the player faces, unless there is nothing to stand on there: then the nearest way round that
    /// has a floor. (Facing the wrong way at the top of a ladder dropped the player the whole climb.)</summary>
    Vector3 StepOffTo(Vector3 top, Vector3 dir)
    {
        if (!IsInsideTree() || dir.LengthSquared() < 0.01f) return dir;
        var space = GetWorld3D().DirectSpaceState;
        for (int i = 0; i < 16; i++)
        {
            var d = dir.Rotated(Vector3.Up, (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * Mathf.Pi / 8f);
            var at = ToGlobal(top + d * LevelTuning.LadderStepOff + Vector3.Up * 0.5f);
            var q = PhysicsRayQueryParameters3D.Create(at, at + Vector3.Down * 1.2f, 1);
            if (Player != null && IsInstanceValid(Player)) q.Exclude = new() { Player.GetRid() };
            if (space.IntersectRay(q).Count > 0) return d;
        }
        return dir;
    }

    /// <summary>One climb step: on a ladder (feet within reach of its line), up or down moves along it at ClimbSpeed and
    /// holds the player there (no gravity); at the top they step off forward, at the bottom they let go. Returns the new
    /// feet (world), or null when not on a ladder. Chain climbs work the same along their slope.</summary>
    public Vector3? Climb(Vector3 feetWorld, int dir, Vector3 forward, float d)
    {
        var p = ToLocal(feetWorld);
        Ladder best = null; float bt = 0f, bd = LevelTuning.LadderReach;
        foreach (var l in Ladders)
        {
            var seg = l.Top - l.Bottom;
            float t = Mathf.Clamp((p - l.Bottom).Dot(seg) / seg.LengthSquared(), 0f, 1f);
            var on = l.Bottom + seg * t;
            float dist = (on with { Y = 0 }).DistanceTo(p with { Y = 0 });
            if (dist <= bd && p.Y >= l.Bottom.Y - 0.3f && p.Y <= l.Top.Y + 0.3f) { best = l; bt = t; bd = dist; }
        }
        if (best == null || (dir == 0 && OnLadder != best)) { OnLadder = null; return null; }
        OnLadder = best;
        var line = best.Top - best.Bottom;
        float t2 = bt + dir * LevelTuning.ClimbSpeed * d / line.Length();
        var keep = p - (best.Bottom + line * bt);   // the player's offset from the line stays (they hang in front of it)
        if (t2 >= 1f)
        {
            OnLadder = null;
            LadderTopped?.Invoke(best.Id);
            var step = forward.LengthSquared() > 0.01f ? ToLocal(GlobalPosition + forward.Normalized()) - ToLocal(GlobalPosition) : (line with { Y = 0 }).Normalized();
            return ToGlobal(best.Top + StepOffTo(best.Top, step.Normalized()) * LevelTuning.LadderStepOff + Vector3.Up * 0.05f);
        }
        if (t2 <= 0f) { OnLadder = null; return ToGlobal(best.Bottom + (keep with { Y = 0 })); }
        return ToGlobal(best.Bottom + line * t2 + (keep with { Y = 0 }));
    }
}

public static class LevelTuning
{
    public static float LanesHushReach = 5f;    // PROTOTYPE [GUESS] (story lane 12/09): m from the archivist at which running is heard
    public static float LanesHushSpeed = 4.5f;  // PROTOTYPE [GUESS]: m/s above which a step counts as running in the stacks
    public static float OldManSpeed = 1.3f;     // PROTOTYPE [GUESS]: m/s the old man walks on the player's arm
    public const float PitRespawnSeconds = 1.5f;   // PROTOTYPE [GUESS]. A fall into a pit puts the player back at the room's reset stone after this.
    public const float VeinLedgeSeconds = 10f;     // hoarfrost_blockout r6: a frozen vein ledge lasts 10 s.
    public const float VeinMissed = 8f;            // PROTOTYPE 12/31. Hoarfrost r6: ledges lie 6 m apart, so a longer fall than this has missed one.
    public const float FrozenDoorSeconds = 4f;     // hoarfrost_blockout r3: Pyre on the door for 4 s.
    public const float StatueReach = 1.1f;         // PROTOTYPE [GUESS]. A statue this close shoves the player.
    public const float StatueShove = 6f;           // hoarfrost_blockout r5: a shove back 6 m, never damage.
    public const float LanternReach = 2f;
    public const float WarmBurn = 5f;
    public const float WarmBurnRest = 2f;          // PROTOTYPE s. The trench always pushes back, but burns no more often than this (a fight across it burned a player to death).
    public const int BeastHealCasts = 6;            // PROTOTYPE [GUESS]. Aqua's Trial beast is calmed by this many Aqua casts landing on it.
    // Act 5's ring tower (PROTOTYPE [GUESS])
    public const float StairInner = 3f, StairOuter = 8.5f;   // the ramp runs between the column and the wall (radius 9)
    public const int StairSegmentsPerTurn = 24;
    public const float TowerTurnRise = 6f;          // a turn climbs 6 m (about 9 degrees of slope)
    public const int LandingSegments = 4;           // a landing is 60 degrees of flat ramp
    // 12/31 PROTOTYPE [DRAFT - Claude]: above the walls the stair is in pieces, a jump apart, and the pull on the player weakens
    public const float PieceLong = 4.2f, PieceWide = 3.6f, PieceThick = 0.7f, GateHalf = 5f;
    public const float PieceGapNear = 2.6f, PieceGapFar = 6.2f, PieceStepNear = 1.5f, PieceStepFar = 2.5f, PieceOut = 13f;   // m between pieces, up per piece, and how far out the last one hangs
    public const float SkyFrom = 22f, SkyTo = 46f, SkyPull = 0.5f;   // height over which the night turns to the dark, and gravity at the gate
    public const float FallCatch = 10f;             // falling this far below the last landing puts the player back on it
    public const float BellEvery = 2f;              // "Wait.": the city's bell counts every 2 s
    public const float TalkReach = 3f;              // walk up to a speaker this close and the talk starts
    // Act 4's Overtime race (PROTOTYPE [GUESS])
    public const float WagonSpeed = 12f, WagonGap = 25f;
    public const float BikeSpeed = 30f, BikeAccel = 15f, BikeBrake = 30f, BikeDrag = 4f, BikeTurn = 1.8f, BikeHover = 0.6f;
    public const float RamSpeed = 12f;              // ramming a wagon this fast puts it in the ditch              // PROTOTYPE [GUESS]. r3's warm trench: the minor burn when it pushes the player back.
    public const float OpenGroundPad = 60f;        // PROTOTYPE [GUESS]. Open ground beyond the outermost sites.
    public const float SiteRampRun = 3f;           // PROTOTYPE [GUESS]. A raised site's ramp runs 3 m per metre of height.
    public const float SiteRampWidth = 6f;         // PROTOTYPE [GUESS].
    public const float LadderHeight = 8f;          // moon_prison hall 2: ladders climb one catwalk level (8 m).
    public const float LadderRung = 1f;
    public const float WellOffset = 40f;           // PROTOTYPE [GUESS]. The Throne Well's pocket, beside the listening chamber.
    public const float WellDepth = 60f;            // draw awakening: a round shaft 60 deep,
    public const float WellRadius = 6f;            // 12 m across.
    public const float ThroneTapSeconds = 1f;      // PROTOTYPE [GUESS]. A pull shorter than this lifts the player to the throne.
    public const float ThroneHoldSeconds = 6f;     // draw awakening: Draw on the throne 6 s brings it down.
    public const float DrawIronSeconds = 480f;     // draw trial: iron finish under 8 minutes.
    public const float FootfallReach = 8f;         // PROTOTYPE [GUESS]. Farther than this from the Listener is leaving her footfalls,
    public const float FootfallGrace = 5f;         // PROTOTYPE [GUESS]. for longer than this.
    public const float SocketGlow = 4f;            // PROTOTYPE [GUESS]. A lit socket's light reaches this far.
    public const float DarkGrace = 10f;            // PROTOTYPE [GUESS]. Lantern finish: no more than this in the dark.
    public const float DawnIronSeconds = 1200f;    // dawnlight trial: iron finish, all seven under 20 minutes.
    public const float HallOffset = 40f;           // PROTOTYPE [GUESS]. The Unanswered Hall, behind the tomb.
    public const float HallCycle = 60f;            // dawnlight awakening: guard a full 60 s cycle.
    public const float StairTopReach = 3f;         // PROTOTYPE [GUESS]. Standing this close to the top socket is "at the top".
    public const float SealSeconds = 12f;          // ending_places seal_stone: the powers go out over about twelve seconds.
    public const float LetGoGrace = 2.5f;          // PROTOTYPE [GUESS] 12/31. Hands off the stone or the anchor (a parry, a step aside): this long before it counts as letting go.
    public const float CaughtGrace = 4f;           // PROTOTYPE [GUESS] 12/31. Thrown back mid-hold: seconds to get hands on it again.
    public const float SealReach = 1.8f;           // PROTOTYPE [GUESS]. Hands on the stone (or the anchor) from this close.
    public const float SealRing = 6f;              // moon lr_seal_stone ringRadius.
    public const float RingReach = 3f;             // PROTOTYPE [GUESS]. The iron ring takes tokens from this close.
    public const int TetherStones = 12;            // moon lr_tether_line: twelve tether stones, one per Ring district.
    public const int TetherCommit = 6;             // ending_places: half the twelve dark commits (12/31: at the sixth, as long a hold as the seal stone; it was past it).
    public const float DistrictSeconds = 2f;       // ending_places: about two seconds a district.
    public const float SeamWidth = 2f;             // moon lr_black_seam width.
    public const float MoonJump = 1.3f;            // moon_prison g_gravity: jump height x1.3 (gravity / 1.3).
    public const float LadderReach = 1f;           // PROTOTYPE [GUESS]. Within this of a ladder's line, forward climbs it.
    public const float LadderFirstRung = 0.4f;     // PROTOTYPE [GUESS] 12/31. The first step up, clear of the floor's snap.
    public const float StepSafe = 12f;             // PROTOTYPE [GUESS] 12/31. After the Celestial darkens a step of the stair, the rest hold this long.
    public const float LadderHang = 0.35f;         // PROTOTYPE [GUESS] 12/31. How far from the ladder's line a climbing body hangs.
    public const float ClimbSpeed = 2.5f;          // PROTOTYPE [GUESS]. m/s up or down a ladder or chain.
    public const float LadderStepOff = 1.2f;       // PROTOTYPE [GUESS]. At the top the player steps this far forward.
    public const float EddaTalkReach = 2.4f;       // as FestivalTuning.ChatRadius: walk up within this.
    public const float EddaAutoTalk = 1f;          // as FestivalTuning.ChatAutoStart: standing close this long starts the talk.
    public const float EddaWalkSeconds = 20f;      // PROTOTYPE [GUESS]. Thawed, she walks out for this long.
    public const float HoldWindow = 0.75f;         // PROTOTYPE [GUESS]. A "held" cast: casts of that power keep landing this often.
    public const float SourceReach = 2.5f;         // PROTOTYPE [GUESS]. Walk this close to a power's source to take it.
    public const float PocketGap = 20f;            // PROTOTYPE [GUESS]. Metres from the Keeper ring to a side pocket.
    public const int CellarLamps = 12;             // PROTOTYPE [GUESS]. The Store Below's lamps; only the last may be lit.
    public const float PartnerSpeed = 4f;          // PROTOTYPE [GUESS]. Bridal Hall partner walk speed (m/s).
    public const float InStep = 3f;                // PROTOTYPE [GUESS]. How far ahead of the partner still counts as in step (m).
    public const int LineSwitches = 8;             // PROTOTYPE [GUESS]. The Unfinished Line's switches.
    public const float LineRest = 6f;              // PROTOTYPE [GUESS]. Longest pause between two switches (s).
    public const float HealSeconds = 3f;           // PROTOTYPE [GUESS]. Heal casts to mend one wounded thing.
    public const int PoolWounded = 5;              // PROTOTYPE [GUESS]. The Warren Pool's wounded (the last is the child).
    public const int TideWounded = 6;              // PROTOTYPE [GUESS]. The Wounded Tide's wounded.
    public const float HealPerCast = 1f;           // PROTOTYPE [GUESS]. Each landed heal, hum or cleanse cast counts as 1 s of it.
    public const float WireSeconds = 1f;           // volt r2: the charge runs to the switch in 1 s.
    public const float PoolFreezeSeconds = 15f;    // volt r4: Hoarfrost freezes a pool for 15 s.
    public const float WetBridgeSeconds = 6f;      // volt r6: an Aqua wet bridge carries for 6 s.
    public const float HallFlooded = 6f;           // PROTOTYPE [GUESS]. aqua r2: hall A's water when full (the high exit's height).
    public const float WaveFreezeSeconds = 6f;     // aqua r6: Hoarfrost freezes the wave for 6 s.
    public const float ArchSeconds = 20f;          // aqua r6: held and frozen together, an arch for 20 s.
    public const float ComboWindow = 1f;           // PROTOTYPE [GUESS]. Aqua and Hoarfrost this close together make the arch.
    public const int WoundedMin = 2, WoundedMax = 5; // aqua r5: one wounded thrall per one left wounded, 2 to 5.
    public const float CurrentCarry = 10f;         // aqua r4: a cleansed segment carries the player 10 m.
    public const float TideLow = 0.1f, TideHigh = 0.5f; // aqua world: ankle-deep to knee-deep. PROTOTYPE [GUESS] heights.
    public const float TideSeconds = 240f;         // aqua world: a slow 4-minute tide.
    public const int TreeRing = 12, TreeGaps = 3;  // PROTOTYPE [GUESS]. thrum r2: twelve trees round the ring, three ways open.
    public const float TreeShiftSeconds = 20f;     // thrum r2: the trees shift every 20 s.
    public const float PulseSeconds = 6f;          // thrum r2: a pulse shows the open path for 6 s.
    public const float HumSeconds = 2f;            // PROTOTYPE [GUESS]. thrum r1: hum back this long to answer the tree.
    public const float DrawShaftDepth = 40f;       // draw r1: a shaft 40 deep.
    public const float DrawFloorSeconds = 2f;      // draw r1: the floor gives way 2 s after the player stands on it.
    public const float DrawFallSpeed = 6f;         // PROTOTYPE [GUESS]. The shaft's slowed fall, m/s (time to aim at the seam).
    public const float DrawBend = 0.6f;            // PROTOTYPE [GUESS]. The fall leans east this many m/s.
    public const float DrawMossSeconds = 3f;       // PROTOTYPE [GUESS]. In the moss this long, then the climb back up.
    public const float DrawBumpSeconds = 1f;       // draw r2: a cast in the crawl bumps the head, a 1 s stop.
    public const float ListenerLead = 4f;          // PROTOTYPE [GUESS]. draw r5: the Listener walks this far ahead.
    public const int WeightStones = 8;             // draw r6: eight stones build the stair halfway up.
    public const float WeightStep = 0.75f;         // PROTOTYPE [GUESS]. Each stone a 0.75 m step: eight make 6 m, half of 12.
    public const float GreatStoneSeconds = 2f;     // PROTOTYPE [GUESS]. Two pullers hold on the great stone this long.
    public const float DawnCycle = 90f;            // dawnlight d1, d2, d6: the slow sun's cycle.
    public const float BandWidth = 12f;            // dawnlight d1: the band of light is 12 m wide.
    public const float DarkPush = 3f;              // PROTOTYPE [GUESS]. The soft wind of dark, m/s. Never damage.
    public static readonly Vector3 WaitLightSpot = new(0, 0, 8f), WaitDarkSpot = new(-5f, 0, 8f); // PROTOTYPE [GUESS]. d2, site-local.
    public const float WaitSpot = 2.5f;            // PROTOTYPE [GUESS]. The lit (or dark) spot's radius.
    public const float WaitStill = 0.35f;          // PROTOTYPE [GUESS]. Moving more than this resets the wait.
    public const int DarkGaps = 4;                 // dawnlight d4: four stretches of full dark.
    public const float DarkGapDepth = 6f;          // PROTOTYPE [GUESS]. Each gap is this long along the way.
    public const float LightPoolRadius = 2f;       // dawnlight d4: a 4 m pool (across).
    public const float LightPoolSeconds = 8f;      // dawnlight d4: for 8 s.
    public const float LightHeldSeconds = 3f;      // moon h1: Dawnlight held on the far wall for 3 s.
    public const float MarkFadeSeconds = 4f;       // PROTOTYPE [GUESS]. Another power's mark on the far wall fades this fast.
    public const float FarWallHintSeconds = 45f;   // moon h1: the hint after 45 s.
    public const float SludgeRadius = 3f;          // moon h2: sludge pools, radius 3.
    public const float SludgeSlow = 0.5f;          // moon h2: slow 50%.
    public const float SludgeDrain = 8f;           // PROTOTYPE [GUESS]. Stamina drained per second in the sludge.
    public const float CrackPushSeconds = 10f;     // moon h2: Aqua pushes the crack's seep back for 10 s.
    public const float ReplayBeat = 0.6f;          // PROTOTYPE [GUESS]. hoarfrost Keeper: the Bride copies a move this late ("one beat").
    public const float BellRing = 4f;              // PROTOTYPE [GUESS]. thrum Keeper: the bells hang this far from the trunk.
    public const float BellBeat = 1f;              // PROTOTYPE [GUESS]. A ring a beat.
    public const float AnswerWindow = 0.75f;       // PROTOTYPE [GUESS]. Answer a ring with Thrum within this (0.6 until 12/31).
    public const float AnswerWindowHelp = 0.95f;   // PROTOTYPE: the same after two defeats (under BellBeat, or rings overlap)
    public const int BellRun = 3;                  // thrum Keeper: bells answered in a row that open him.
    public const float ShaftRadius = 4f;           // PROTOTYPE [GUESS]. dawnlight Keeper: the sun shaft's pool.
    public const float EchoWalkSpeed = 1.4f;       // PROTOTYPE [GUESS]. Walking pace.
    public const float EchoFadeSeconds = 1.5f;     // PROTOTYPE [GUESS].
    public const float EchoOnEntryDelay = 1f;      // PROTOTYPE [GUESS]. "on entry": a beat after the player steps in.            // PROTOTYPE [GUESS]. Mantle ledges this far apart.          // PROTOTYPE [GUESS]. Use within this of the lantern or the niche.
}
