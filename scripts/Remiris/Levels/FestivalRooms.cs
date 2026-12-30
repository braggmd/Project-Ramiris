using System.Linq;
using Godot;
using Remiris.Art;

namespace Remiris.Levels;

/// <summary>v10 first two hours (art thread, 12/04): the rooms the escape starts in, the plaza's festival stalls and the
/// Lockdown gate room get their art. Every greybox box keeps its collision, name and logic (beats, chemistry, hide spots,
/// tests); only its own mesh stops rendering and the pieces sit over it. With the art set off nothing here runs.
/// - The family flat: sinter walls, a copper-roofed storey above (the flat is a ground-floor home in the street row),
///   floorboards, an open door with a step, the supper table, a bed, a shelf, a rug and a crystal wall lamp.
/// - The Warrenrow shelter yard: timber walls, worn flagstones, the small fountain, the three stalls (the rope stall
///   third, in red), the rope post, the names wall with its tallow stubs, bedrolls along the north wall.
/// - The Dustveil hiding room: weathered wood walls, a thatch roof, floorboards, the bedroll with its tallow stub, crates.
///   The tally marks stay the course's own (the walls are as thin as the boxes, so the marks still show).
/// - The six plaza stalls: striped canvas roofs at the child-ledge height (the tag game's roofs), counters with fruit and
///   a crystal lamp. The pieces sit under the roof boxes, so world chemistry's fire acts on them.
/// - The gate room: basalt walls, flagstones on the landing, the iron-bound Lockdown gate, a lit brazier.
/// Pieces are pieces/FE_*.glb (vault Claude/art/tools/models/festival_rooms.py) plus the LU_ wall and roof kit.</summary>
public partial class FestivalCourse
{
    public int RoomPieces { get; private set; }
    readonly System.Collections.Generic.List<Node3D> _grateLeaves = new();
    /// <summary>Called each step: the grate leaves swing up (55 degrees about the hinge) once the Cascade has started.</summary>
    void StepGrates(float d)
    {
        if (_grateLeaves.Count == 0 || !Has("course.fest.cascade.start")) return;
        foreach (var l in _grateLeaves)
            if (IsInstanceValid(l)) l.Rotation = l.Rotation with { Z = Mathf.MoveToward(l.Rotation.Z, Mathf.DegToRad(55f), d * 6f) };
    }

    /// <summary>Course-local yaw that turns a piece's +Z toward a file-frame direction (dx east toward the Citadel, dz north).</summary>
    public static float FaceYaw(float dx, float dz) { var d = F(dx, dz); return Mathf.Atan2(d.X, d.Z); }

    Node3D Art(Node parent, string id, Vector3 local, float yaw = 0f, Vector3? scale = null)
    {
        if (!ProxyArt.On || ProxyArt.Make($"pieces/{id}.glb") is not { } p) return null;
        ProxyArt.Mark(p);
        parent.AddChild(p);
        p.Position = local;
        p.Rotation = new Vector3(0f, yaw, 0f);
        p.Scale = scale ?? Vector3.One;
        ProxyProps.Rest(p);
        RoomPieces++;
        return p;
    }

    static void Unseen(GeometryInstance3D g)
    {
        if (g == null) return;
        Remiris.World.LayerSwap.Set(g, 0);
        g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    /// <summary>A wall box dressed with one LU_ wall kit along its long side, as thin as the box (so marks on its face show).</summary>
    void WallArt(Node geo, string name, string kit)
    {
        if (geo.GetNodeOrNull<CsgBox3D>(name) is not { } b) return;
        var s = b.Size;
        bool alongX = s.X >= s.Z;
        float len = alongX ? s.X : s.Z, thick = alongX ? s.Z : s.X;
        int n = Mathf.Max(1, Mathf.RoundToInt(len / 3f));
        float w = len / n;
        int made = 0;
        for (int i = 0; i < n; i++)
        {
            float u = -len * 0.5f + (i + 0.5f) * w;
            var at = (alongX ? new Vector3(u, 0f, 0f) : new Vector3(0f, 0f, u)) + Vector3.Down * s.Y * 0.5f;
            if (Art(b, $"LU_{kit}_wall_plain", at, alongX ? 0f : Mathf.Pi * 0.5f, new Vector3(w / 3f, s.Y / 3.5f, thick / 0.45f)) != null) made++;
        }
        if (made > 0) Unseen(b);
    }

    /// <summary>Floor tiles (2 m pieces, stretched to fit) over a file-frame rectangle, their tops at y.</summary>
    void FloorArt(Node geo, string under, string id, float x0, float x1, float z0, float z1, float y = 0f)
    {
        int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 2f)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 2f));
        float wx = (x1 - x0) / nx, wz = (z1 - z0) / nz;
        int made = 0;
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
                if (Art(geo, id, F(x0 + (i + 0.5f) * wx, z0 + (j + 0.5f) * wz, y), 0f, new Vector3(wx / 2f, 1f, wz / 2f)) != null) made++;
        if (made > 0 && under != null) Unseen(geo.GetNodeOrNull<GeometryInstance3D>(under));
    }

    /// <summary>A piece over a named box (hidden): at a file-frame spot, turned to face a file direction.</summary>
    Node3D Over(Node geo, string box, string id, float x, float z, float y, float yaw, Vector3? scale = null)
    {
        var p = Art(geo, id, F(x, z, y), yaw, scale);
        if (p != null && box != null) Unseen(geo.GetNodeOrNull<GeometryInstance3D>(box));
        return p;
    }

    /// <summary>A collision-only block (furniture the player should not walk through), invisible.</summary>
    void Solid(Node geo, string name, float x0, float x1, float z0, float z1, float h)
    {
        var b = Span(geo, name, x0, x1, z0, z1, 0f, h, Wall);
        Unseen(b);
    }

    void DressRooms(Node geo)
    {
        if (!ProxyArt.On || !ProxyArt.Has("pieces/FE_fest_stall.glb")) return;
        float south = FaceYaw(0f, -1f), north = FaceYaw(0f, 1f), west = FaceYaw(-1f, 0f), east = FaceYaw(1f, 0f);
        switch (Origin)
        {
            case "orphan":
                foreach (var w in new[] { "YardWallN", "YardWallW", "YardWallE", "YardWallS_L", "YardWallS_R" }) WallArt(geo, w, "timber");
                FloorArt(geo, "YardFloor", "FE_floor_cobble", 54f, 66f, 5f, 14f);
                Over(geo, "Fountain", "OW_fountain_basin_small", 58f, 10f, 0f, 0f, new Vector3(1.375f, 0.8f, 1.375f));
                for (int i = 0; i < 3; i++)
                    Over(geo, $"YardStall_{i}", i == 2 ? "FE_yard_stall_rope" : "FE_yard_stall", 64.7f, 12.5f - i * 2.4f, 0f, west);
                Over(geo, "RopePost", "FE_rope_post", 63.4f, 7.5f, 0f, west);
                Over(geo, "NamesWall", "FE_names_wall", 57.4f, 6.1f, 0.6f, north);
                Art(geo, "VG_bedrolls", F(58.5f, 12.4f, 0.01f), 0f, new Vector3(0.75f, 1f, 0.35f));
                Art(geo, "PY_crate", F(55f, 13.2f), 0.3f);
                Art(geo, "PY_crate", F(55.1f, 12.2f), -0.2f, Vector3.One * 0.8f);
                break;
            case "escaped":
                foreach (var w in new[] { "HideWallN", "HideWallW", "HideWallE", "HideWallS_L", "HideWallS_R" }) WallArt(geo, w, "wood");
                FloorArt(geo, "HideFloor", "FE_floor_planks", 57.5f, 62.5f, 5f, 11.5f);
                if (geo.GetNodeOrNull<CsgBox3D>("HideRoof") is { } hr) ProxyCity.RoofBlock(hr, "thatch");
                Over(geo, "HideBedroll", "FE_hide_bedroll", 58.2f, 10.1f, 0f, 0f);
                Over(geo, null, "FE_door_open", 60f, 5.875f, 0f, south, new Vector3(1f, 1f, 0.9f));
                Art(geo, "PY_crate", F(61.9f, 10.9f), 0.2f, Vector3.One * 0.8f);
                Art(geo, "PY_crate", F(61.9f, 10.9f, 0.72f), 0.9f, Vector3.One * 0.6f);
                Solid(geo, "HideCrates", 61.5f, 62.4f, 10.5f, 11.4f, 1.1f);
                break;
            default:
                foreach (var w in new[] { "FlatWallN", "FlatWallW", "FlatWallE", "FlatWallS_L", "FlatWallS_R" }) WallArt(geo, w, "sinter");
                FloorArt(geo, "FlatFloor", "FE_floor_planks", 56f, 64f, 5f, 12f);
                // the storey above: the flat is the ground-floor home of a Lumen Ring house in the street row
                var upper = new CsgBox3D { Name = "FlatUpper", Size = new Vector3(8.5f, 4.5f, 6.5f), UseCollision = false, Material = Wall };
                geo.AddChild(upper);
                upper.Position = F(60f, 9f, 3.25f + 2.25f);
                RoomPieces += ProxyCity.Building(upper, "sinter", "copper", 7777, chimney: true);
                Over(geo, null, "FE_door_open", 60f, 5.875f, 0f, south);
                Over(geo, "FlatTable", "FE_table_set", 62.25f, 10.25f, 0f, Mathf.Pi * 0.5f);
                Over(geo, null, "FE_bed", 57.1f, 10.4f, 0f, Mathf.Pi * 0.5f);
                Solid(geo, "FlatBed", 56.6f, 57.6f, 9.4f, 11.4f, 0.55f);
                Over(geo, null, "FE_shelf", 59.6f, 11.82f, 0f, south);
                Solid(geo, "FlatShelf", 59f, 60.2f, 11.65f, 12f, 1.8f);
                Over(geo, null, "FE_rug", 60.2f, 8.8f, 0.005f, 0f);
                if (Over(geo, null, "FE_wall_lamp", 63.95f, 8.6f, 1.9f, west) is { } lamp) ProxyProps.SetState(lamp, "lit");
                break;
        }

        // the plaza's festival stalls: the piece is a child of the roof box, so fire on the roof acts on it
        for (int i = 0; i < 6; i++)
        {
            if (geo.GetNodeOrNull<CsgBox3D>($"StallRoof{i}") is not { } roof) continue;
            if (Art(roof, "FE_fest_stall", Vector3.Down * 1.05f, 0f) is not { } st) continue;
            ProxyProps.SetState(st, "idle");
            Unseen(roof);
            Unseen(geo.GetNodeOrNull<GeometryInstance3D>($"StallCounter{i}"));
        }

        DressPlazaProps(geo);
        DressLeftovers(geo);

        // the Lockdown gate room on the Spine landing
        WallArt(geo, "GateWallN", "basalt");
        WallArt(geo, "GateWallS", "basalt");
        FloorArt(geo, null, "FE_floor_cobble", 230f, 243f, -81f, -69f, 2.11f);
        if (geo.GetNodeOrNull<CsgBox3D>("GateFloor") is { } gf) gf.Material = ToonKit.Make(new Color("#7e776c"));
        Over(geo, "LockdownGate", "FE_gate_lockdown", 242.875f, -75f, 2.1f, east, new Vector3(1f, 1f, 0.8f));
        if (Over(geo, "GateBrazier", "PY_brazier_room", 240.3f, -71.3f, 2.1f, 0f) is { } br) ProxyProps.SetState(br, "lit");
    }

    /// <summary>The plaza's last grey props (v10, 12/04 later): the three bells and their posts, the bell game's pebble bowl,
    /// the speech galleries (deck, balustrade with a festival cloth, posts). Boxes and the bells' bodies stay for collision and
    /// the bell logic.</summary>
    void DressPlazaProps(Node geo)
    {
        foreach (var (bp, _) in _bells)
            if (bp.GetNodeOrNull<Node3D>("Bell") is { } body && Art(body, "FE_bell_small", Vector3.Zero) != null)
                foreach (var m in body.GetChildren().OfType<MeshInstance3D>()) if (!m.HasMeta(ProxyArt.ProxyMeta)) Unseen(m);
        float south = FaceYaw(0f, -1f);
        Over(geo, "BellPost", "FE_bell_post", 12f, -12f, 0f, south);
        Over(geo, "SpineBellPost", "FE_bell_post", 190f, -57.5f, 0f, south);
        Over(geo, null, "FE_bell_post", 103f, -2.6f, 0f, south);
        WallArt(geo, "BellNiche", "sinter");   // the lamp row bell had no post: it hung in the air by its niche
        Over(geo, "PebbleBowl", "FE_pebble_bowl", 6f, -12f, 0f, 0f);
        foreach (var side in new[] { "W", "E" })
        {
            // the plaza is toward the pillar: a gallery's cloth hangs on that side
            float toPlaza = FaceYaw(side == "W" ? 1f : -1f, 0f) - Mathf.Pi * 0.5f;
            if (geo.GetNodeOrNull<CsgBox3D>("Balcony" + side) is { } deck)
            {
                var s = deck.Size;
                if (Art(deck, "FE_balcony_deck", Vector3.Down * s.Y * 0.5f, 0f, new Vector3(s.X / 3f, s.Y / 0.2f, s.Z / 12f)) != null) Unseen(deck);
            }
            if (geo.GetNodeOrNull<CsgBox3D>("BalconyRail" + side) is { } rail)
            {
                var s = rail.Size;
                if (Art(rail, "FE_balcony_rail", Vector3.Down * s.Y * 0.5f, toPlaza, new Vector3(1f, s.Y, s.Z / 12f)) != null) Unseen(rail);
            }
            for (int k = 0; k < 2; k++)
                if (geo.GetNodeOrNull<CsgBox3D>($"BalconyPost{side}{k}") is { } post && Art(post, "FE_balcony_post", Vector3.Down * post.Size.Y * 0.5f, 0f, new Vector3(1f, post.Size.Y / 3.8f, 1f)) != null) Unseen(post);
        }
    }

    /// <summary>The course's last grey boxes (v10, 12/04 night; the first-two-hours review): the hooded alley's stall backs, back wall
    /// and the cart over its crawl space (seen past the bell game), the halo stair's foot by the lamp tender, and the collapsed
    /// stall frame over the pinned runner with his satchel. Boxes keep their collision; the frame's piece rides the frame,
    /// so lifting it still lifts the boards.</summary>
    void DressLeftovers(Node geo)
    {
        float alongX = Mathf.Pi * 0.5f;   // these pieces run along Z; the boxes run along the file's x
        if (geo.GetNodeOrNull<CsgBox3D>("StallBacks") is { } backs && Art(geo, "FE_stall_backs", F(35f, -18.35f), alongX, new Vector3(1f, 1f, backs.Size.X / 14f)) != null) Unseen(backs);
        WallArt(geo, "AlleyWall", "sinter");
        if (Art(geo, "FE_hand_cart", F(35f, -20f), alongX) != null)
        {   // the deck, and the four wheel posts (same-named boxes get renamed, so found by where they stand)
            var cart = F(35f, -20f);
            foreach (var n in geo.GetChildren().OfType<CsgBox3D>().Where(g => g.Name == "CartDeck" || g.Position.DistanceTo(cart with { Y = 0.4f }) < 1.3f && g.Size.X < 0.2f && Mathf.IsEqualApprox(g.Size.Y, 0.8f))) Unseen(n);
        }
        if (geo.GetNodeOrNull<CsgBox3D>("HaloStairStep") is { } step && Art(geo, "FE_stair_foot", F(20f, 27.75f), -alongX) != null) Unseen(step);
        // the Citadel Spine stair (12/09, lamp ceiling): six worn steps over the six boxes, which keep their collision
        if (Art(geo, "FE_spine_stair", F(222f, -75f), FaceYaw(1f, 0f)) != null)
            for (int i = 0; i < 6; i++) Unseen(geo.GetNodeOrNull<CsgBox3D>($"SpineStair{i}"));
        // the Spine street (12/09): worn setts, a gutter and kerbs laid every 8 m along the box, which keeps its collision
        if (geo.GetNodeOrNull<CsgBox3D>("SpineStreet") is { } spine)
        {
            Vector3 a = F(132f, -30f), b = F(222f, -75f), dir = (b - a).Normalized();
            float len = a.DistanceTo(b) + 4f, yaw = Mathf.Atan2(dir.X, dir.Z);
            int tiles = Mathf.CeilToInt(len / 8f), laid = 0;
            for (int k = 0; k < tiles; k++)
                if (Art(geo, "FE_spine_paving", a - dir * 2f + dir * (4f + 8f * k), yaw) != null) laid++;
            if (laid == tiles) Unseen(spine);
        }
        // the Cascade's three grates (12/09): stone rims and iron leaves, shut until the Cascade, then wrenched open
        for (int i = 0; i < 3; i++)
            if (geo.GetNodeOrNull<CsgBox3D>($"Grate{i}") is { } g && Art(geo, "FE_burst_grate", g.Position with { Y = 0f }) is { } art)
            {
                Unseen(g);
                if (art.FindChild("leaf", true, false) is Node3D leaf) _grateLeaves.Add(leaf);
            }
        if (_frame?.GetNodeOrNull<CsgBox3D>("Frame") is { } frame && Art(frame, "FE_fallen_frame", Vector3.Zero) != null) Unseen(frame);
        if (_satchel?.GetNodeOrNull<GeometryInstance3D>("Satchel") is { } bag && Art(_satchel, "FE_satchel", Vector3.Zero) != null) Unseen(bag);
    }
}
