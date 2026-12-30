using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Art;

namespace Remiris.Levels;

/// <summary>12/10 grounded look: the Hoarfrost labyrinth dressed at the street-lamp fidelity ceiling (pieces from vault
/// Claude/art/tools/models/labyrinth_hq.py). Blue glacier halls: the rooms' kit walls and floors are the HQ glacier rock and
/// snow tiles (ProxyArt.Kits); over them, a dark ice cap with icicle fringes along both side walls, ice crystal clusters
/// at the wall feet, and a cold blue fill. Warm light only from Edda's lantern and the player's Pyre (the level's art
/// note). The puzzle markers wear their pieces: frozen knights on the statue movers (they move with them), ice-sheathed
/// rock pillars over the Melt, the frozen door's ice plug (gone when it opens), the iron door, the rune stones at the
/// resets and the brass lantern. Each marker keeps its collision and logic; only its grey render stops. Visual only.</summary>
public partial class HoarfrostKit
{
    /// <summary>The prop look on each marker id, for the states and the tests.</summary>
    public readonly Dictionary<string, Node3D> Looks = new();
    public int ShellPieces { get; private set; }
    Node3D _shell;
    /// <summary>Icicle fringes and crystal clusters per metre of side wall. PROTOTYPE</summary>
    public const float FringeEvery = 4f, ClusterEvery = 7f;   // PROTOTYPE
    static readonly Color ColdFill = new("#9FC4E8");

    void DressArt()
    {
        if (!ProxyArt.On || !ProxyArt.Has("pieces/HF_statue.glb")) return;
        _shell = new Node3D { Name = "HoarfrostShellArt" };
        AddChild(_shell);
        foreach (var r in Level.Data.AllRooms) foreach (var o in r.Objects) DressObject(r, o);
        foreach (var m in Level.Markers.Values.Where(x => x.GetMeta("kind", "").AsString() == "reset_stone"))
            if (Put(m, "HF_retry_stone", Vector3.Zero, 0f, Vector3.One * 0.85f, false) is { } rs) { Grey(m); Looks[m.GetMeta("id", "").AsString()] = rs; }
        foreach (var r in Level.Data.AllRooms) Shell(r);
        Level.DoorOpened += id => { if (Looks.TryGetValue(id, out var l)) ProxyProps.SetState(l, "open"); };
        // no StaticBatcher.Bake here: it drops the pieces' shader colours (they came out white); the world batcher handles them
        GD.Print($"[hoarfrost-art] {Looks.Count} props, {ShellPieces} shell pieces");
    }

    void DressObject(BlockoutData.Room r, BlockoutData.Obj o)
    {
        if (!Level.Markers.TryGetValue(o.Id, out var m)) return;
        Node3D look = null;
        switch (o.Kind)
        {
            case "statue_mover":
                look = Put(m, "HF_statue", Vector3.Zero, Mathf.Pi, Vector3.One, true);   // facing back down the hall, toward the player
                break;
            case "pillar" when m.GetNodeOrNull<CsgCylinder3D>("Shape") is { } c:
                {
                    float bottom = c.Position.Y - c.Height * 0.5f;
                    look = Put(m, "HF_pillar_rest", Vector3.Up * bottom, 0f, new Vector3(0.85f, c.Height / 7.95f, 0.85f), false);
                    break;
                }
            case "carry_item":
                look = Put(m, "HF_lantern_edda", Vector3.Zero, 0f, Vector3.One * 1.3f, true);
                break;
            case "door_frozen" or "door_iron" when Level.Doors.TryGetValue(o.Id, out var door) && door.Body is { } leaf:
                {
                    string id = o.Kind == "door_frozen" ? "HF_door_frozen" : "PY_door_iron";
                    var unit = o.Kind == "door_frozen" ? new Vector2(3f, 3.6f) : new Vector2(3f, 4f);
                    look = Put(m, id, Vector3.Zero, 0f, new Vector3(leaf.Size.X / unit.X, leaf.Size.Y / unit.Y, 1f), true);
                    if (look != null) { Grey(leaf); if (door.Open) ProxyProps.SetState(look, "open"); }
                    break;
                }
        }
        if (look == null) return;
        Grey(m);
        Looks[o.Id] = look;
    }

    // ------------------------------------------------------------------ the room shell: ice cap, fringes, clusters, cold fill
    void Shell(BlockoutData.Room r)
    {
        if (r.Open) return;
        float ex = Mathf.Max(0f, Level.ExitY(r.Id)), top = r.Shaft ? Mathf.Max(r.H, ex + 6f) : Mathf.Max(r.H, ex + Level.Data.CorridorH + 1f);
        if (!r.Round)
        {   // a dark blue ice cap over the room (no collision): the halls are under the glacier
            var cap = new MeshInstance3D { Name = "ArtCap_" + r.Id, Mesh = new BoxMesh { Size = new Vector3(r.W + 1f, 0.4f, r.L + 1f) }, MaterialOverride = Tone("#4c5e72") };
            _shell.AddChild(cap);
            cap.Position = Blockout.Local(r, new Vector3(0f, top + 0.2f, r.L * 0.5f));
            ShellPieces++;
            // rock ribs across the ice ceiling, so it reads as a roof and not a night sky
            for (float z = 3f; z < r.L - 1f; z += 6f)
            {
                var rib = new MeshInstance3D { Name = "ArtRib", Mesh = new BoxMesh { Size = new Vector3(r.W + 0.6f, 0.7f, 0.9f) }, MaterialOverride = Tone("#5d6a78") };
                _shell.AddChild(rib);
                rib.Position = Blockout.Local(r, new Vector3(0f, top - 0.3f, z));
                ShellPieces++;
            }
            foreach (int side in new[] { -1, 1 })
                for (float z = FringeEvery * 0.5f; z < r.L - 1f; z += FringeEvery)
                    if (Put(_shell, "HF_icicles_hang", Blockout.Local(r, new Vector3(side * (r.W * 0.5f - 0.4f), top, z)), Mathf.Pi * 0.5f, new Vector3(Mathf.Min(1f, (r.L - z) / FringeEvery + 0.5f), 1f, 1f), false) != null) ShellPieces++;
            if (!r.Shaft)
                foreach (int side in new[] { -1, 1 })
                    for (float z = 3f + (side > 0 ? ClusterEvery * 0.5f : 0f); z < r.L - 2f; z += ClusterEvery)
                    {
                        float x = side * (r.W * 0.5f - 0.7f);
                        if (r.Objects.Any(o => new Vector2(o.Pos.X - x, o.Pos.Z - z).Length() < 2.6f || o.Kind is "gap" or "hazard_warm" && z >= o.Pos.Z - 1f && z <= o.Pos.Z + o.Num("width", 3f) + 1f)) continue;
                        if (Put(_shell, "HF_ice_cluster", Blockout.Local(r, new Vector3(x, 0f, z)), -side * Mathf.Pi * 0.5f, Vector3.One * (0.8f + 0.25f * ((int)z % 3)), false) != null) ShellPieces++;
                    }
        }
        if (r.Round) Rotunda(r, top);
        // the cold fill: one soft blue light high in each room (no shadow); warm light stays the lantern's and the Pyre's
        var fill = new OmniLight3D { Name = "ColdFill_" + r.Id, LightColor = ColdFill, LightEnergy = 0.5f, OmniRange = Mathf.Max(r.W, r.Round ? r.Radius * 2f : r.L) * 0.9f, ShadowEnabled = false };
        _shell.AddChild(fill);
        fill.Position = r.Round ? Level.ToLocal(Level.World(r, Vector3.Zero)) + new Vector3(0f, r.H * 0.8f, r.Radius) : Blockout.Local(r, new Vector3(0f, top * 0.8f, r.L * 0.5f));
    }

    /// <summary>A round room (the Keeper's hall): its grey drum turns to glacier rock and its floor to packed snow, with a
    /// dark ice dome cap, an icicle fringe round the rim and ice crystals round the foot of the wall, clear of the doorways.</summary>
    void Rotunda(BlockoutData.Room r, float top)
    {
        if (Level.FindChild("Room_" + r.Id, true, false) is not Node3D room) return;
        float rad = r.Radius > 0 ? r.Radius : r.W * 0.5f;
        var centre = room.Position + new Vector3(0f, 0f, rad);
        if (room.GetNodeOrNull<CsgShape3D>("Wall") is { } wall) wall.MaterialOverride = Tone("#5d6a78");
        if (room.GetNodeOrNull<CsgShape3D>("Floor") is { } floor) floor.MaterialOverride = Tone("#dfe6ee");
        var cap = new MeshInstance3D { Name = "ArtDome", Mesh = new CylinderMesh { TopRadius = rad + 1f, BottomRadius = rad + 1f, Height = 0.6f, RadialSegments = 32 }, MaterialOverride = Tone("#2c3e54") };
        _shell.AddChild(cap);
        cap.Position = centre + Vector3.Up * (r.H + 0.3f);
        ShellPieces++;
        int n = Mathf.Max(8, (int)(Mathf.Tau * rad / FringeEvery));
        for (int i = 0; i < n; i++)
        {
            float a = (i + 0.5f) * Mathf.Tau / n;
            var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            if (Mathf.Abs(dir.X) < 0.25f) continue;   // the doorways are on the hall's axis (z)
            if (Put(_shell, "HF_icicles_hang", centre + dir * (rad - 0.4f) + Vector3.Up * r.H, a, Vector3.One, false) != null) ShellPieces++;
            if (i % 2 == 0 && Put(_shell, "HF_ice_cluster", centre + dir * (rad - 0.9f), a + Mathf.Pi, Vector3.One * 1.1f, false) != null) ShellPieces++;
        }
    }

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

    static StandardMaterial3D Tone(string hex) => new() { AlbedoColor = new Color(hex), Roughness = 0.6f };
}
