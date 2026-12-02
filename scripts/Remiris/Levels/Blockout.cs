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

/// <summary>v9.0 M5 (OPTION): builds any room block-out (data/levels/&lt;name&gt;_blockout.json) as playable grey-box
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
    public readonly Dictionary<string, List<EnemyAI>> FoesByRoom = new();
    /// <summary>States puzzle code sets ("r1_sconce_l.lit"); door conditions read them beside story flags.</summary>
    public readonly HashSet<string> States = new();
    public int Respawns { get; private set; }

    Node3D _geo;
    readonly Dictionary<string, (Vector3 min, Vector3 max)> _bounds = new();
    readonly Dictionary<string, float> _exitY = new();
    float _lowT;

    public static Blockout Build(Node root, string name, Vector3 origin, PlayerController player, bool spawnFoes = true)
    {
        var data = BlockoutData.Load(name);
        var b = new Blockout { Name = "Blockout_" + name, Data = data, Player = player, SpawnFoes = spawnFoes };
        b.Make();   // before entering the tree, so the kit and anything else in _Ready see the whole level
        root.AddChild(b);
        b.GlobalPosition = origin;
        return b;
    }

    // ------------------------------------------------------------------ frames
    /// <summary>A room-local point in the level frame.</summary>
    public static Vector3 Local(BlockoutData.Room r, Vector3 p) => r.At + p;
    /// <summary>A room-local point in the world.</summary>
    public Vector3 World(BlockoutData.Room r, Vector3 p) => ToGlobal(Local(r, p));
    public Vector3 Entry(string room) { var r = Data.RoomById(room); return r == null ? GlobalPosition : World(r, new Vector3(0, 0.1f, 1.2f)); }
    /// <summary>Where the boss stands (arena centre) and which way it faces (toward the entry). Spawning is the game thread's.</summary>
    public (Vector3 pos, float yaw) KeeperSpot =>
        Data.Keeper == null ? (GlobalPosition, 0f) : (World(Data.Keeper, new Vector3(0, 0.05f, Data.Keeper.Radius > 0 ? Data.Keeper.Radius * 1.4f : Data.Keeper.L * 0.7f)), Mathf.Pi + GlobalRotation.Y);
    public IReadOnlyList<Vector3> EchoPath(string room) { var r = Data.RoomById(room); return r == null ? Array.Empty<Vector3>() : r.Echo.Select(p => World(r, p)).ToList(); }

    // ------------------------------------------------------------------ materials
    StandardMaterial3D _floor, _wall, _pit, _prop, _mark, _door;
    void Palette()
    {
        (Color f, Color w, Color p) = Data.Labyrinth switch
        {
            "hoarfrost" => (new Color("#A9C4D6"), new Color("#6F889E"), new Color("#E2ECF2")),
            "pyre" => (new Color("#5A4636"), new Color("#3B2E27"), new Color("#2A2220")),
            _ => (new Color("#8A8478"), new Color("#5E5A52"), new Color("#3A3833")),
        };
        _floor = new StandardMaterial3D { AlbedoColor = f, Roughness = 0.8f };
        _wall = new StandardMaterial3D { AlbedoColor = w, Roughness = 0.9f };
        _pit = new StandardMaterial3D { AlbedoColor = p, Roughness = 0.6f };
        _prop = new StandardMaterial3D { AlbedoColor = w.Lightened(0.25f) };
        _door = new StandardMaterial3D { AlbedoColor = new Color("#6B4E33") };
        _mark = new StandardMaterial3D { AlbedoColor = new Color(1f, 0.85f, 0.4f, 0.45f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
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
        var all = Data.AllRooms.ToList();
        for (int i = 0; i < all.Count; i++)
        {
            var r = all[i];
            var next = i + 1 < all.Count ? all[i + 1] : null;
            if (r.Round) MakeRound(r, next); else MakeRect(r, next);
            if (next != null) MakeCorridor(r, next);
            MakeObjects(r);
            MakeEcho(r);
            var label = new Label3D { Name = "RoomName_" + r.Id, Text = r.Name, FontSize = 48, PixelSize = 0.004f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, Modulate = new Color(1, 1, 1, 0.6f) };
            AddChild(label);
            label.Position = Local(r, new Vector3(0, 3.2f, 1.5f));
            AddChild(new OmniLight3D { Name = "Light_" + r.Id, Position = Local(r, new Vector3(0, Mathf.Min(r.H, 8f) - 1f, r.Length * 0.5f)), OmniRange = Mathf.Max(r.W, r.Length) * 0.9f, LightEnergy = 0.9f, LightColor = Data.Labyrinth == "pyre" ? new Color("#FFB070") : new Color("#BFD8FF") });
        }
    }

    /// <summary>Puzzle kits per labyrinth, attached after the geometry. The game thread adds "pyre" here.</summary>
    public static readonly Dictionary<string, Func<Blockout, Node>> Kits = new()
    {
        ["hoarfrost"] = b => HoarfrostKit.Attach(b),
    };
    public Node Kit { get; private set; }

    public override void _Ready()
    {
        if (Kits.TryGetValue(Data.Labyrinth, out var kit)) Kit = kit(this);
        if (SpawnFoes) CallDeferred(MethodName.Spawn);
    }

    /// <summary>Floor height along the room (a stair drops the floor to its far end's height).</summary>
    static float FloorAt(BlockoutData.Room r, float z)
    {
        foreach (var o in r.Objects.Where(o => o.Kind == "stair" && o.To != null))
            if (z >= o.To.Value.Z) return o.To.Value.Y;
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
            if (o.Kind == "stair" && o.To != null)
            {
                var to = o.To.Value;
                holes.Add((o.Pos.Z, to.Z, 0f));
                Slab(node, "Stair_" + o.Id, o.Pos, to, o.Num("width", 3f), 0.6f, _floor);
            }
        }
        bool down = r.Shaft && next != null && next.At.Y < r.At.Y;
        float exitY = r.Shaft ? (next != null ? next.At.Y - r.At.Y : 0f) : FloorAt(r, l);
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
        float topY = Mathf.Max(0f, exitY) + r.H;
        if (r.Shaft) { lowY = Mathf.Min(lowY, exitY - 1f); topY = Mathf.Max(0f, exitY) + 6f; }
        float wallH = topY - lowY, midY = (topY + lowY) * 0.5f;
        Box(node, "WallL", new Vector3(-w * 0.5f - 0.25f, midY, l * 0.5f), new Vector3(0.5f, wallH, l + 1f), _wall);
        Box(node, "WallR", new Vector3(w * 0.5f + 0.25f, midY, l * 0.5f), new Vector3(0.5f, wallH, l + 1f), _wall);
        EndWall(node, "WallBack", 0f, -0.25f, w, lowY, topY, 0f, cw, ch);
        EndWall(node, "WallFront", l + 0.25f, l, w, lowY, topY, exitY, cw, ch);
        _bounds[r.Id] = (r.At + new Vector3(-w * 0.5f, lowY - 2f, 0f), r.At + new Vector3(w * 0.5f, topY, l));
    }

    /// <summary>An end wall with a door hole for the corridor, its sill at doorY.</summary>
    void EndWall(Node parent, string name, float z, float _, float w, float lowY, float topY, float doorY, float cw, float ch)
    {
        var wall = Box(parent, name, new Vector3(0, (topY + lowY) * 0.5f, z), new Vector3(w + 1f, topY - lowY, 0.5f), _wall);
        var hole = new CsgBox3D { Name = "DoorHole", Operation = CsgShape3D.OperationEnum.Subtraction, Size = new Vector3(cw, ch, 1f) };
        wall.AddChild(hole);
        hole.Position = new Vector3(0, doorY + ch * 0.5f - (topY + lowY) * 0.5f, 0);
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
                case "pillar":
                    {
                        float top = o.Num("top", 0f), bottom = -pitDepth - 0.5f;
                        var n = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
                        var c = new CsgCylinder3D { Name = "Shape", Radius = 0.8f, Height = top - bottom, Sides = 12, Material = _prop, UseCollision = true };
                        n.AddChild(c);
                        c.Position = new Vector3(0, (top + bottom) * 0.5f, 0);
                        break;
                    }
                case "platform" or "bridge" or "ramp_crack" or "ledge_walk":
                    if (o.To != null) { var n = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false); Slab(n, "Shape", Vector3.Zero, o.To.Value - o.Pos, o.Num("width", 2f), 0.5f, _floor); }
                    else { var s = size ?? new Vector3(o.Num("width", 3f), 0.5f, o.Num("length", 3f)); Marker(o.Id, o.Kind, r.Id, at - Vector3.Up * s.Y, s, _floor, true); }
                    break;
                case "ledge_climb":
                    {
                        var n = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
                        if (o.Points.TryGetValue("ledges", out var ledges))
                            foreach (var (p, i) in ledges.Select((p, i) => (p, i)))
                                Box(n, $"Ledge{i}", Local(r, p) - at - Vector3.Up * 0.15f, new Vector3(1.4f, 0.3f, Mathf.Max(0.6f, o.Num("width", 0.6f) * 2f)), _floor);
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
                    Marker(o.Id, o.Kind, r.Id, at, size ?? new Vector3(0.35f, 0.35f, 0.35f), _mark, false);
                    break;
            }
        }
    }

    void MakeDoor(BlockoutData.Room r, BlockoutData.Obj o, Vector3 at)
    {
        var d = new Door { Id = o.Id, Kind = o.Kind, OpensWhen = o.Str("opensWhen"), Room = r.Id };
        Doors[o.Id] = d;
        var n = Marker(o.Id, o.Kind, r.Id, at, Vector3.Zero, null, false);
        bool atEnd = o.Pos.Z <= 0.5f || o.Pos.Z >= r.Length - 0.5f;
        bool gated = d.OpensWhen != "" || !atEnd || o.Kind is "door_frozen" or "door_seals";
        if (!gated || o.Kind == "door_entry") { d.Open = true; return; }
        d.Body = new CsgBox3D { Name = "Leaf", Size = new Vector3(atEnd ? Data.CorridorW : 2f, Data.CorridorH, 0.4f), Material = o.Kind == "door_frozen" ? _pit : _door, UseCollision = true };
        n.AddChild(d.Body);
        d.Body.Position = new Vector3(0, Data.CorridorH * 0.5f, 0);
    }

    /// <summary>True when every "a &amp;&amp; b" term is a story flag or a state; null when the condition is in words.</summary>
    public bool? Holds(string cond)
    {
        if (string.IsNullOrWhiteSpace(cond)) return null;
        var terms = cond.Split("&&").Select(t => t.Trim()).ToList();
        if (terms.Any(t => t.Length == 0 || t.Contains(' '))) return null;
        return terms.All(t => States.Contains(t) || StoryFlags.Has(t));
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
                var at = World(r, f.Pos);
                IEnumerable<Vector3> loop = f.Behaviour == "patrol" ? new[] { at, World(r, f.Pos + new Vector3(0, 0, Mathf.Min(6f, r.L - f.Pos.Z - 1f))) } : null;
                var e = EnemyAI.Spawn(this, BodyDef(f.Body), at, Mathf.Pi + GlobalRotation.Y, loop, "blockout:" + f.Id);
                if (f.Ward != "" && Enum.TryParse<Polarity>(f.Ward, true, out var pol)) EnemyWard.Attach(e, pol, Mathf.Max(2, f.Tier));
                list.Add(e);
            }
        }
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
            if (r.Round)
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
            if (Entered.Add(room)) RoomEntered?.Invoke(room);
        }
        CheckDoors();
        foreach (var id in Entered.ToList())
        {
            if (Cleared.Contains(id)) continue;
            var r = Data.RoomById(id);
            bool done = r.IsKeeper ? StoryFlags.Has($"labyrinth.{Data.Labyrinth}.keeper") : FoesDown(id) && (CurrentRoom != id || p.Z - r.At.Z >= r.Length - 3f);
            if (done && (r.IsKeeper || Entered.Contains(id) && (CurrentRoom != id || p.Z - r.At.Z >= r.Length - 3f)))
            { Cleared.Add(id); RoomCleared?.Invoke(id); }
        }
        // a fall into a pit or off the level: back to the room's entry (the reset stone) after a moment
        float lowest = _bounds.Values.Select(b => b.min.Y).DefaultIfEmpty(-50f).Min();
        var cur = Data.RoomById(CurrentRoom);
        bool inPit = cur != null && !cur.Shaft && !cur.Round && p.Y < cur.At.Y + Mathf.Min(0f, FloorAt(cur, p.Z - cur.At.Z)) - 2.5f;
        if (inPit || p.Y < lowest - 10f) { _lowT += d; if (_lowT >= LevelTuning.PitRespawnSeconds) Respawn(); }
        else _lowT = 0f;
    }

    public void Respawn()
    {
        _lowT = 0f; Respawns++;
        if (Player != null && IsInstanceValid(Player)) Player.TeleportTo(Entry(CurrentRoom != "" ? CurrentRoom : Data.Rooms.FirstOrDefault()?.Id ?? ""), GlobalRotation.Y + Mathf.Pi);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Player != null && IsInstanceValid(Player)) Track(Player.GlobalPosition, (float)delta);
    }
}

public static class LevelTuning
{
    public const float PitRespawnSeconds = 1.5f;   // PROTOTYPE [GUESS]. A fall into a pit puts the player back at the room's reset stone after this.
    public const float VeinLedgeSeconds = 10f;     // hoarfrost_blockout r6: a frozen vein ledge lasts 10 s.
    public const float FrozenDoorSeconds = 4f;     // hoarfrost_blockout r3: Pyre on the door for 4 s.
    public const float StatueReach = 1.1f;         // PROTOTYPE [GUESS]. A statue this close shoves the player.
    public const float StatueShove = 6f;           // hoarfrost_blockout r5: a shove back 6 m, never damage.
    public const float LanternReach = 2f;          // PROTOTYPE [GUESS]. Use within this of the lantern or the niche.
}
