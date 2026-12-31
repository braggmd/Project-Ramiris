using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;

namespace Remiris.Levels;

/// <summary>v10 art (12/04): the Lamp Cellars brought up to the interior concepts (pyre_1_walk, pyre_2_echo, pyre_3_keeper):
/// low brick barrel vaults with lamp shelves and dry roots hanging from the crown, lamp shelves packed with old lamps along
/// the walls, and every puzzle piece in its Pyre kit model (the sconces, the First King's lamp, the root mass and column,
/// the strand, the sagging vault, the trough and its wick doors, the caged lamps, the seal door, the bales, the balcony,
/// the brass-banded pitch store, the blast ramp, the climbing ledges, the furnace bridge and plaque; in the furnace hall
/// the great braziers, the retry stone, the north gate and the vent). Each marker keeps its collision and logic; only
/// its grey render stops. The puzzle states drive the pieces (lit, doused, burning, burnt, open, heating, blown).
/// Visual only: no layout, timing or rule changes. Pieces are static art (StaticBatcher ArtGroup) unless they change
/// state.</summary>
public partial class PyreKit
{
    /// <summary>The prop look on each marker id (or the room shell piece), for the states and the tests.</summary>
    public readonly Dictionary<string, Node3D> Looks = new();
    public int ShellPieces { get; private set; }
    public Remiris.World.StaticBatcher.Report Batch { get; private set; }
    Node3D _shell;
    /// <summary>Lamp shelf bays per metre of free wall (the "old lamps on every shelf"). PROTOTYPE</summary>
    public const float ShelfEvery = 3.2f;   // PROTOTYPE

    void DressArt()
    {
        if (!ProxyArt.On || !ProxyArt.Has("pieces/PY_vault_brick.glb")) return;
        _shell = new Node3D { Name = "PyreShellArt" };
        AddChild(_shell);
        foreach (var r in Level.Data.Rooms) foreach (var o in r.Objects) DressObject(r, o);
        if (Level.Data.Keeper is { } k) foreach (var o in k.Objects) DressObject(k, o);
        foreach (var r in Level.Data.Rooms) Shell(r);
        // review pass: the shaft's climbing ledges (grey slabs) wear the narrow stone ledge
        foreach (var lm in Level.Markers.Values.Where(x => x.GetMeta("kind", "").AsString() == "ledge_climb"))
            foreach (var ledge in lm.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("Ledge")))
                if (Put(ledge, "PY_ledge_climb", new Vector3(0f, ledge.Size.Y * 0.5f, -ledge.Size.Z * 0.5f), 0f, new Vector3(1f, 1f, ledge.Size.Z / 0.5f), true) != null) { Remiris.World.LayerSwap.Set(ledge, 0); ShellPieces++; }
        foreach (var r in Level.Data.AllRooms.Where(x => x.Round)) Rotunda(r);
        Level.DoorOpened += id => { if (Looks.TryGetValue(id, out var l)) ProxyProps.SetState(l, "open"); };
        if (Level.Arena is { } arena)
            arena.PieceChanged += (i, lit) =>
            {
                var b = Level.Data.Keeper?.Objects.Where(o => o.Kind == "brazier").ElementAtOrDefault(i);
                if (b != null && Looks.TryGetValue(b.Id, out var l)) ProxyProps.SetState(l, lit ? "relit" : "unlit");
            };
        // the shell never changes: its pieces merge per material and cell (draw budget), like the dressed plaza. The props'
        // still parts (frames, plinths, arches, shelves: the meshes straight under the piece's root, not its named state
        // nodes) join them; flames, leaves, seals, rubble and the like stay their own nodes so the states still switch.
        var still = new Node3D { Name = "PropStill" };
        _shell.AddChild(still);
        still.AddToGroup(Remiris.World.StaticBatcher.ArtGroup);
        foreach (var look in Looks.Values)
        {
            if (!look.IsInGroup("no_batch")) continue;   // already a still piece
            // the piece's root node holds its still mesh; its children are the state nodes (flame, leaf, seal_a...)
            if ((look as MeshInstance3D ?? look.FindChild("PY_*", true, false) as MeshInstance3D) is not { Mesh: { } mesh } mi || !mi.IsVisibleInTree()) continue;
            var copy = new MeshInstance3D { Name = mi.Name, Mesh = mesh, MaterialOverride = mi.MaterialOverride, CastShadow = mi.CastShadow };
            for (int i = 0; i < mesh.GetSurfaceCount(); i++) copy.SetSurfaceOverrideMaterial(i, mi.GetActiveMaterial(i));
            still.AddChild(copy);
            copy.GlobalTransform = mi.GlobalTransform;
            mi.Mesh = null;   // the state children stay, and still switch
        }
        Batch = Remiris.World.StaticBatcher.Bake(_shell);
        GD.Print($"[pyre-art] {Looks.Count} props, {ShellPieces} shell pieces; {Batch}");
    }

    string PieceFor(BlockoutData.Obj o) => o.Kind switch
    {
        "lamp" when o.Str("cage") is { Length: > 0 } c => "PY_lamp_cage_" + c,
        "lamp" when o.Id.Contains("niche") => "PY_lamp_niche",
        "lamp" => "PY_sconce",
        "pyre_source_lamp" => "PY_lamp_plinth",
        "fuel_roots" when o.Id.Contains("strand") => "PY_strand_dry",
        "fuel_roots" when o.Size is { } s && s.Y > s.X * 2f => "PY_root_column",
        "fuel_roots" => "PY_root_mass",
        "collapse" => "PY_vault_sag",
        "door" when o.Id.StartsWith("r3_D") => "PY_door_wick",
        "door_lamp_gated" => "PY_door_iron",
        "door_seals" => "PY_door_seals",
        "fuel_smoke" => "PY_bale_fuel",
        "platform" when o.Id.Contains("balcony") => "PY_balcony",
        "fuel_store_sealed" => "PY_store_sealed",
        "ramp_crack" => "PY_blast_crack",
        "bridge" => "PY_bridge_furnace",
        "plaque" => "PY_plaque_echo",
        "brazier" => "PY_brazier_great",
        "reset_stone" => "PY_reset_stone",
        "door" when o.Id == "k_exit" => "PY_gate_north",
        "light_shaft" => "PY_vent_round",
        _ => null,
    };

    void DressObject(BlockoutData.Room r, BlockoutData.Obj o)
    {
        if (!Level.Markers.TryGetValue(o.Id, out var m) || PieceFor(o) is not { } id || !ProxyArt.Has($"pieces/{id}.glb")) return;
        Node3D parent = m; var at = Vector3.Zero; float yaw = 0f; var scale = Vector3.One;
        switch (id)
        {
            case "PY_sconce" or "PY_lamp_niche":
                // against the nearer side wall (or the end wall), facing into the room
                float half = r.W * 0.5f;
                if (Mathf.Abs(o.Pos.X) > half - 1.2f) { at = new Vector3(Mathf.Sign(o.Pos.X) * half - o.Pos.X, id == "PY_sconce" ? -1.5f : -0.5f, 0f); yaw = -Mathf.Sign(o.Pos.X) * Mathf.Pi * 0.5f; }
                else { at = new Vector3(0f, -1.4f, Mathf.Max(0f, r.L - o.Pos.Z) - 0.05f); yaw = Mathf.Pi; }
                break;
            case "PY_strand_dry":
                // the strand hangs between the root mass (A) and the column (B): origin at A, running along +Z, hung at 3.8
                var a = RoomObj(r, "fuel_roots", x => x.Id.Contains("A")); var b = RoomObj(r, "fuel_roots", x => x.Id.Contains("B"));
                if (a != null && b != null)
                {
                    var d = new Vector3(b.Pos.X - a.Pos.X, 0f, b.Pos.Z - a.Pos.Z);
                    at = new Vector3(a.Pos.X - o.Pos.X, -o.Pos.Y, a.Pos.Z - o.Pos.Z); yaw = Mathf.Atan2(d.X, d.Z); scale = new Vector3(1f, 1f, d.Length() / 6f);
                }
                break;
            case "PY_root_mass":
                scale = new Vector3((o.Size?.X ?? 3.4f) / 3.4f + 0.15f, Mathf.Min(r.H, 4.5f) / 4f, 1f);
                break;
            case "PY_root_column":
                scale = new Vector3(1.2f, r.H / 4.5f, 1.2f);
                break;
            case "PY_vault_sag":
                // the sag hangs in the vault over the entry and stays there; the fall shows its rubble with the collapse
                parent = this; at = Blockout.Local(r, o.Pos); scale = new Vector3(r.W / 6f, r.H / 4.5f, (o.Size?.Z ?? 4f) / 6f);
                break;
            case "PY_door_wick" or "PY_door_iron" or "PY_door_seals" or "PY_gate_north":
                if (Level.Doors.TryGetValue(o.Id, out var door) && door.Body is GeometryInstance3D leaf) Grey(leaf);
                if (id == "PY_door_iron") scale = new Vector3(2.4f / 3f, 3f / 4f, 1f);
                break;
            case "PY_balcony":
                scale = new Vector3((o.Size?.X ?? 6f) / 6f, 1f, (o.Size?.Z ?? 3f) / 3f); at = new Vector3(0f, -o.Pos.Y, 0f);
                break;
            case "PY_store_sealed":
                yaw = -Mathf.Pi * 0.5f; at = new Vector3(r.W * 0.5f - o.Pos.X, 0f, 0f);   // in the east wall, facing west into the shaft
                break;
            case "PY_blast_crack":
                yaw = -Mathf.Pi * 0.5f; at = new Vector3(r.W * 0.5f - o.Pos.X - 0.4f, 0f, 0f);
                break;
            case "PY_bridge_furnace":
                if (o.To is { } to) { var d = to - o.Pos; yaw = Mathf.Atan2(d.X, d.Z); scale = new Vector3(1f, 1f, Mathf.Max(d.Length(), 2f) / 8f); }
                break;
            case "PY_vent_round":
                at = new Vector3(0f, -o.Pos.Y, 0f);
                break;
            case "PY_lamp_plinth":
                at = Vector3.Down * 1.0f;   // the lamp marker sits at lamp height; the plinth stands on the floor
                break;
        }
        var look = Put(parent, id, at, yaw, scale, Changes(id));
        if (look == null) return;
        Grey(m);
        if (o.Points.TryGetValue("path", out var way)) Rubble(m, way.Select(p => p - o.Pos).ToList(), o.Num("width", 1.4f), -o.Pos.Y);
        if (o.Has("path")) foreach (var n in look.FindChildren("ramp", "", true, false).OfType<Node3D>()) n.Visible = false;   // the model's own steep slope: the rubble is laid in Rubble()
        Looks[o.Id] = look;
        ProxyProps.SetState(look, StartState(o, id));
        if (id == "PY_brazier_great" && Level.Arena is { } ar) ar.ShowFlames(false);   // the great brazier's own flame stands for the hall's flame block
    }

    BlockoutData.Obj RoomObj(BlockoutData.Room r, string kind, System.Func<BlockoutData.Obj, bool> pick) => r.Objects.FirstOrDefault(x => x.Kind == kind && pick(x));

    static string StartState(BlockoutData.Obj o, string id) => id switch
    {
        "PY_lamp_plinth" => "lit",
        "PY_brazier_great" => o.Str("state", "lit") == "lit" ? "lit" : "unlit",
        "PY_sconce" or "PY_lamp_niche" or "PY_lamp_cage_a" or "PY_lamp_cage_b" or "PY_lamp_cage_c" => "unlit",
        _ => "idle",
    };

    static bool Changes(string id) => id is not ("PY_balcony" or "PY_bridge_furnace" or "PY_plaque_echo" or "PY_reset_stone");

    Node3D Put(Node3D parent, string id, Vector3 at, float yaw, Vector3 scale, bool changes)
    {
        if (ProxyArt.Make($"pieces/{id}.glb") is not { } p) return null;
        ProxyArt.Mark(p);
        p.Name = "PropLook_" + id;
        if (changes) p.AddToGroup("no_batch"); else p.AddToGroup(Remiris.World.StaticBatcher.ArtGroup);
        parent.AddChild(p);
        p.Position = at; p.Rotation = new Vector3(0f, yaw, 0f); p.Scale = scale;
        return p;
    }

    /// <summary>A marker's grey shapes stop drawing (collision, logic, lights and status hosts stay).</summary>
    static void Grey(Node n)
    {
        if (n is GeometryInstance3D g0 && !g0.Name.ToString().StartsWith("PropLook")) { Remiris.World.LayerSwap.Set(g0, 0); g0.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
        foreach (var c in n.GetChildren())
            if (c is GeometryInstance3D g && !c.Name.ToString().StartsWith("PropLook")) { Remiris.World.LayerSwap.Set(g, 0); g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; }
    }

    // ------------------------------------------------------------------ the room shell: vaults and lamp shelves
    void Shell(BlockoutData.Room r)
    {
        if (!r.Round)
        {   // a dark brick cap over the room (no collision): the cellars are underground, no sky shows between the vaults
            var cap = new CsgBox3D { Name = "ArtCap_" + r.Id, Size = new Vector3(r.W + 1f, 0.4f, r.L + 1f), MaterialOverride = Tone("#2e221e"), UseCollision = false };
            _shell.AddChild(cap);
            float ex = Mathf.Max(0f, Level.ExitY(r.Id)), top = r.Shaft ? Mathf.Max(r.H, ex + 6f) : Mathf.Max(r.H, ex + Level.Data.CorridorH + 1f);   // as the loader tops the walls
            cap.Position = Blockout.Local(r, new Vector3(0f, top + 0.2f, r.L * 0.5f));
            ShellPieces++;
        }
        if (r.Round || r.Shaft || r.Id == "pyre_r1") { Shelves(r); return; }   // the stair room, the cold-lamp rotunda and the shaft keep their walls
        // the barrel vault, tiled down the room. A wide room gets two vaults side by side on a middle pier, lifted clear of
        // the niches and doors on its side walls
        int across = r.W > 12f ? 2 : 1;
        float bayW = r.W / across, sx = bayW / 4.4f;
        float lift = across > 1 ? 2.7f : 0f, sy = (r.H - lift) / 4.25f;
        for (int i = 0; i < across; i++)
            for (float z = 2f; z < r.L; z += 4f)
            {
                float x = -r.W * 0.5f + bayW * (i + 0.5f);
                if (Put(_shell, "PY_vault_brick", Blockout.Local(r, new Vector3(x, lift, z)), 0f, new Vector3(sx, sy, Mathf.Min(1f, (r.L - z + 2f) / 4f)), false) != null) ShellPieces++;
            }
        Shelves(r);
    }

    /// <summary>Free-standing lamp shelves (PY_brk_lampshelf, cold clay lamps) against the side walls, clear of the room's
    /// puzzle pieces and the walk. Visual only.</summary>
    void Shelves(BlockoutData.Room r)
    {
        if (r.Round || r.Shaft) return;
        foreach (int side in new[] { -1, 1 })
            for (float z = 2.5f; z < r.L - 2f; z += ShelfEvery)
            {
                float x = side * (r.W * 0.5f - 0.35f);
                var at = new Vector3(x, r.Id == "pyre_r1" ? StairFloor(r, z) : 0f, z);
                if (r.Objects.Any(o => new Vector2(o.Pos.X - x, o.Pos.Z - z).Length() < 2.2f || o.To is { } t && Mathf.Abs(t.X - x) < 1.5f && z >= Mathf.Min(o.Pos.Z, t.Z) - 1f && z <= Mathf.Max(o.Pos.Z, t.Z) + 1f)) continue;
                if (Put(_shell, "PY_brk_lampshelf", Blockout.Local(r, at), side * Mathf.Pi * 0.5f, Vector3.One, false) != null) ShellPieces++;
            }
    }

    /// <summary>A round room (the cold-lamp rotunda, the furnace hall): its grey drum turns to dark soot-stained brick with
    /// a low dome cap (no collision; the hall's cap keeps the vent's hole), and the furnace hall gets its ring of furnace
    /// wall arcs and its ember-cracked floor wedges. The arcs stand clear of the two doorways.</summary>
    void Rotunda(BlockoutData.Room r)
    {
        if (Level.FindChild("Room_" + r.Id, true, false) is not Node3D room) return;
        float rad = r.Radius > 0 ? r.Radius : r.W * 0.5f;
        var centre = room.Position + new Vector3(0f, 0f, rad);
        if (room.GetNodeOrNull<CsgShape3D>("Wall") is { } wall) wall.MaterialOverride = Tone("#3e2c26");
        if (room.GetNodeOrNull<CsgShape3D>("Floor") is { } floor) floor.MaterialOverride = Tone("#5a3e32");
        var cap = new CsgCylinder3D { Name = "ArtDome", Radius = rad + 1f, Height = 0.6f, Sides = 32, MaterialOverride = Tone("#2a201c"), UseCollision = false };
        _shell.AddChild(cap);
        cap.Position = centre + Vector3.Up * (r.H + 0.3f);
        if (r.IsKeeper) cap.AddChild(new CsgCylinder3D { Name = "VentHole", Operation = CsgShape3D.OperationEnum.Subtraction, Radius = 2f, Height = 2f, Sides = 16 });
        ShellPieces++;
        if (!r.IsKeeper) return;
        float k = rad / 16f;
        foreach (float deg in new[] { 60f, 120f, 240f, 300f })   // 0 and 180 are the doorways: the drum shows there
            if (Put(_shell, "PY_furnace_wall", centre, Mathf.DegToRad(deg), new Vector3(k, r.H / 12f, k), false) != null) ShellPieces++;
        for (int i = 0; i < 6; i++)
            if (Put(_shell, "PY_furnace_floor", centre + Vector3.Up * 0.02f, Mathf.DegToRad(60f * i), new Vector3(k, 1f, k), false) != null) ShellPieces++;
        if (room.GetNodeOrNull<GeometryInstance3D>("Floor") is { } f) Remiris.World.LayerSwap.Set(f, 0);
    }

    static StandardMaterial3D Tone(string hex) => new() { AlbedoColor = new Color(hex), Roughness = 1f };

    /// <summary>The Unlit Stair's floor height at a point along r1 (the stair drops 10 m over its 20 m).</summary>
    static float StairFloor(BlockoutData.Room r, float z)
    {
        var s = r.Objects.FirstOrDefault(o => o.Kind == "stair" && o.To != null);
        if (s == null) return 0f;
        float t = Mathf.Clamp((z - s.Pos.Z) / Mathf.Max(0.1f, s.To.Value.Z - s.Pos.Z), 0f, 1f);
        return Mathf.Lerp(s.Pos.Y, s.To.Value.Y, t);
    }

    // ------------------------------------------------------------------ states
    void LookState(string id, string state) { if (Looks.TryGetValue(id, out var l)) ProxyProps.SetState(l, state); }

    /// <summary>The sagging vault comes down: its rubble shows (the collapse marker keeps the collision).</summary>
    /// <summary>12/31: the fallen wall as a way up: flat stones to tread on along the slopes, bigger ones wedged under them.</summary>
    static void Rubble(Node3D under, List<Vector3> way, float wide, float floor)
    {
        var m = new Remiris.Art.Mason(716); var c = new Color("#6E6259");
        for (int i = 1; i < way.Count; i++)
        {
            Vector3 a = way[i - 1], d = way[i] - a; int n = Mathf.Max(1, Mathf.RoundToInt(d.Length() / 0.62f));
            for (int k = 0; k < n; k++)
            {
                var at = a + d * ((k + 0.5f) / n); float yaw = Mathf.Atan2(d.X, d.Z) + m.R(-0.16f, 0.16f);
                m.Frame(at + Vector3.Down * 0.17f, yaw, () => Remiris.Art.WarrenLook.Slab(m, new Vector3(wide * m.R(0.98f, 1.12f), 0.36f, 0.86f), c.Darkened(m.R(0f, 0.18f))));
                if (k % 2 == 0) for (float down = 0.75f; at.Y - down > floor - 0.3f; down += 0.95f)
                    m.Frame((at + Vector3.Down * down) with { X = at.X + m.R(-0.08f, 0.08f) }, yaw + m.R(-0.3f, 0.3f), () => m.Frame(new Transform3D(new Basis(Vector3.Right, m.R(-0.16f, 0.16f)) * new Basis(Vector3.Back, m.R(-0.12f, 0.12f)), new Vector3(m.R(-0.12f, 0.12f), m.R(-0.12f, 0.12f), 0f)), () => Remiris.Art.WarrenLook.Slab(m, new Vector3(wide * m.R(0.92f, 1.2f), m.R(0.95f, 1.3f), m.R(1.3f, 1.8f)), c.Darkened(m.R(0.08f, 0.4f)))));
            }
        }
        m.Build(under).Name = "PropLook_way";
    }
    void LookFallen(string id)
    {
        if (!Looks.TryGetValue(id, out var l)) return;
        foreach (var n in l.FindChildren("rubble", "", true, false)) if (n is Node3D r) r.Visible = true;
    }
}
