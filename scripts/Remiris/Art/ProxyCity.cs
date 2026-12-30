using System.Collections.Generic;
using Godot;

namespace Remiris.Art;

/// <summary>v9 art swap: Lucendra and the open world in proxy pieces. Every block keeps its shape and collision;
/// only its own mesh stops rendering, and the pieces are its children, so a Breakable on it (fire glow, charge, break,
/// restore) acts on the pieces too. Districts are built by material, as world chemistry sets them: the Lumen Ring,
/// Civic Heart, Crown Terraces and Citadel Spine in stone, Warrenrow, Dustveil, Inkward and Parkside in timber, and the
/// Veinworks in iron-roofed sinter sheds.</summary>
public static class ProxyCity
{
    /// <summary>District id -> (wall material, roof). Wall materials are the LU_ kits; roofs are LU_roof_* or "flat".</summary>
    public static readonly Dictionary<string, (string wall, string roof)> Districts = new()
    {
        ["lumen_ring"] = ("sinter", "copper"),
        ["civic_heart"] = ("old", "slate"),
        ["crown_terraces"] = ("slate", "slate"),
        ["citadel_spine"] = ("basalt", "slate"),
        ["warrenrow"] = ("timber", "thatch"),
        ["dustveil"] = ("wood", "thatch"),
        ["inkward"] = ("timber", "tile"),
        ["parkside"] = ("plaster", "tile"),
        ["veinworks"] = ("brick", "brass"),
    };

    const float Storey = 3.5f, Module = 3f, Far = 450f;

    static Node3D Put(Node3D parent, string id, Vector3 pos, float rotY, Vector3 scale)
    {
        var p = ProxyArt.Make($"pieces/{id}.glb");
        if (p == null) return null;
        ProxyArt.Mark(p);
        parent.AddChild(p);
        p.Position = pos;
        p.Rotation = new Vector3(0f, rotY, 0f);
        p.Scale = scale;
        foreach (var g in p.FindChildren("*", "GeometryInstance3D", true, false))
            if (g is GeometryInstance3D gi) gi.VisibilityRangeEnd = Far;
        return p;
    }

    static void Hide(GeometryInstance3D g)
    {
        if (g == null) return;
        Remiris.World.LayerSwap.Set(g, 0);
        g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    /// <summary>A city house: storeys of wall round the block, corner posts, a door on the ground floor and a pitched roof
    /// inside the block's top (ridge along the long side). Null roof = walls only (the roof is its own block).</summary>
    public static int House(CsgBox3D b, string district, int seed, (Vector3 at, float r)[] keepOut = null)
    {
        if (!Districts.TryGetValue(district ?? "", out var d)) return 0;
        if (BlockLook.OldCity) return Styled(b, district, d.roof, seed, keepOut);
        int n = Building(b, d.wall, d.roof, seed);
        if (n > 0) n += Silhouette(b, district, d.wall, d.roof, seed, keepOut);
        return n;
    }

    /// <summary>12/30: the older city in the rebuilt blocks' nine styles (BlockLook.CityHouse), two draws a house at most and
    /// far fewer once batched. The block, and the wing some houses grow, stand exactly where they stood.</summary>
    static int Styled(CsgBox3D b, string district, string roof, int seed, (Vector3 at, float r)[] keepOut)
    {
        if (b == null || !ProxyArt.On) return 0;
        var style = BlockLook.Of(district);
        var front = keepOut is { Length: > 0 } ? (keepOut[0].at - b.GlobalPosition) with { Y = 0f } : Vector3.Back;   // doors look at the street, or the district's middle
        int n = Dress(b, style, seed * 7 + district.Length, front);
        _last = Measure(b.Size, roof, seed) is var q ? (q.wallH, q.roofH, q.alongX, q.gableFront, 0) : _last;
        var r = new RandomNumberGenerator { Seed = (ulong)(seed * 2654435 + district.Length * 131 + 7) };
        if (Wing(b, r, keepOut) is { } wing) n += Dress(wing, style, seed * 7 + district.Length + 5003, front);
        return n;
    }

    static int Dress(CsgBox3D b, BlockLook.Style style, int seed, Vector3 front)
    {
        var basis = b.GlobalTransform.Basis; int side = 0; float best = -2f;
        for (int q = 0; q < 4; q++) { float k = (basis * (new Basis(Vector3.Up, q * Mathf.Pi * 0.5f) * Vector3.Back)).Dot(front.Normalized()); if (k > best + 0.001f) { best = k; side = q; } }
        var m = new Mason(seed) { At = new Transform3D(new Basis(Vector3.Up, side * Mathf.Pi * 0.5f), Vector3.Down * b.Size.Y * 0.5f) };
        BlockLook.CityHouse(m, style, seed, side % 2 == 0 ? b.Size : new Vector3(b.Size.Z, b.Size.Y, b.Size.X));
        var root = new Node3D { Name = "Look" }; ProxyArt.Mark(root); b.AddChild(root);
        m.Build(root, Far);
        return Done(b, 1);
    }

    static readonly HashSet<string> StoneDistricts = new() { "lumen_ring", "civic_heart", "crown_terraces", "citadel_spine" };
    static readonly HashSet<string> TimberDistricts = new() { "warrenrow", "dustveil", "inkward", "parkside" };
    static (float wallH, float roofH, bool alongX, bool gableFront, int doorFace) _last;

    /// <summary>12/10 (Oriid: no stock samey houses; know a thing by its silhouette): break each city house's box with
    /// its own random stream (so nothing else moves). A lower wing on one end (a CSG part of the block, so it collides),
    /// clear of the district centre and its landmark; stone districts get corner turrets and iron balconies, timber
    /// districts jettied oriels; pitched roofs get dormers. Pieces CL_turret_body/cap, CL_dormer, CL_balcony, CL_oriel.</summary>
    static int Silhouette(CsgBox3D b, string district, string wall, string roof, int seed, (Vector3 at, float r)[] keepOut)
    {
        if (!ProxyArt.Has("pieces/CL_dormer.glb")) return 0;
        var (wallH, roofH, alongX, gableFront, doorFace) = _last;
        var s = b.Size; float y0 = -s.Y * 0.5f;
        var r = new RandomNumberGenerator { Seed = (ulong)(seed * 2654435 + district.Length * 131 + 7) };
        bool stone = StoneDistricts.Contains(district), timber = TimberDistricts.Contains(district);
        int n = 0;
        float len = alongX ? s.X : s.Z, depth = alongX ? s.Z : s.X;
        var axis = alongX ? Vector3.Right : Vector3.Back;      // along the ridge
        var across = alongX ? Vector3.Back : Vector3.Right;    // the long faces' outward normal (+)
        if (Wing(b, r, keepOut) is { } wing) n += Building(wing, wall, roof, seed + 5003, false);
        // corner turret (stone districts)
        if (stone && r.Randf() < 0.4f && ProxyArt.Has("pieces/CL_turret_body.glb"))
        {
            float cx = r.Randf() < 0.5f ? -1f : 1f, cz = r.Randf() < 0.5f ? -1f : 1f;
            var c = new Vector3(cx * (s.X * 0.5f - 0.3f), 0f, cz * (s.Z * 0.5f - 0.3f));
            float k = Mathf.Clamp(Mathf.Min(s.X, s.Z) / 10f, 0.8f, 1.2f), top = wallH + roofH * 0.55f;
            if (Put(b, "CL_turret_body", c + Vector3.Up * y0, 0f, new Vector3(k, top, k)) != null) n++;
            if (Put(b, "CL_turret_cap", c + Vector3.Up * (y0 + top), 0f, Vector3.One * k) != null) n++;
        }
        // balconies (stone) or oriels (timber) on an upper storey of a long face
        int ny = Mathf.Max(1, Mathf.RoundToInt(wallH / Storey));
        float h = wallH / ny;
        if (ny >= 2 && (stone || timber))
        {
            int count = r.RandiRange(0, stone ? 2 : 2);
            for (int i = 0; i < count; i++)
            {
                float side = r.Randf() < 0.5f ? -1f : 1f;
                int j = r.RandiRange(1, ny - 1);
                float u = r.RandfRange(-0.3f, 0.3f) * len;
                var face = across * side * (depth * 0.5f);
                float rot = alongX ? (side > 0 ? 0f : Mathf.Pi) : (side > 0 ? Mathf.Pi * 0.5f : -Mathf.Pi * 0.5f);
                var pos = face + axis * u + Vector3.Up * (y0 + j * h + (stone ? 0.05f : 0.3f));
                if (Put(b, stone ? "CL_balcony" : "CL_oriel", pos, rot, Vector3.One) != null) n++;
            }
        }
        // dormers on the long roof slopes
        if ((stone || timber) && roof != null && roof != "flat" && !gableFront && roofH > 1.6f && len > 7f)
        {
            int count = r.RandiRange(0, Mathf.Min(3, (int)(len / 5f)));
            float side = r.Randf() < 0.5f ? -1f : 1f;
            for (int i = 0; i < count; i++)
            {
                float u = (count == 1 ? 0f : -0.3f + 0.6f * i / (count - 1)) * len;
                var pos = across * side * (depth * 0.5f * 0.5f) + axis * u + Vector3.Up * (y0 + wallH + roofH * 0.3f);
                float rot = alongX ? (side > 0 ? 0f : Mathf.Pi) : (side > 0 ? Mathf.Pi * 0.5f : -Mathf.Pi * 0.5f);
                if (Put(b, "CL_dormer", pos, rot, Vector3.One) != null) n++;
            }
        }
        return n;
    }

    /// <summary>A lower wing off one end of the ridge (a CSG part of the block, so it collides), or none.</summary>
    static CsgBox3D Wing(CsgBox3D b, RandomNumberGenerator r, (Vector3 at, float r)[] keepOut)
    {
        var (wallH, _, alongX, _, _) = _last; var s = b.Size; float y0 = -s.Y * 0.5f;
        float len = alongX ? s.X : s.Z, depth = alongX ? s.Z : s.X;
        var axis = alongX ? Vector3.Right : Vector3.Back; var across = alongX ? Vector3.Back : Vector3.Right;
        if (!(r.Randf() < 0.5f && wallH > Storey * 1.5f)) return null;
        float e = r.Randf() < 0.5f ? -1f : 1f;
        float wh = Mathf.Max(Storey * 0.9f, Mathf.Round(wallH * r.RandfRange(0.45f, 0.7f) / Storey) * Storey) + 2f;
        float wl = Mathf.Clamp(len * r.RandfRange(0.35f, 0.55f), 6f, 12f), wd = Mathf.Clamp(depth * r.RandfRange(0.55f, 0.8f), 6f, 14f);
        var ws = alongX ? new Vector3(wl, wh, wd) : new Vector3(wd, wh, wl);
        var at = axis * e * (len * 0.5f + wl * 0.5f - 0.3f) + across * r.RandfRange(-1f, 1f) * (depth - wd) * 0.5f + Vector3.Up * (y0 + wh * 0.5f);
        var world = b.GlobalTransform * at;
        if (keepOut != null) foreach (var (ko, kr) in keepOut) if (((world - ko) with { Y = 0f }).Length() < kr + new Vector2(ws.X, ws.Z).Length() * 0.5f) return null;
        var wing = new CsgBox3D { Name = "Wing", Size = ws, Position = at, Material = b.Material };
        b.AddChild(wing);
        return wing;
    }

    /// <summary>How a block divides into walls and roof, by its seed.</summary>
    static (float wallH, float roofH, bool alongX, bool gableFront) Measure(Vector3 s, string roof, int seed)
    {
        bool alongX = s.X >= s.Z; float len = alongX ? s.X : s.Z, depth = alongX ? s.Z : s.X, ys = Mathf.Clamp(depth / 6f, 0.8f, 1.4f);
        float roofH = roof == null ? 0f : roof == "flat" ? 0.5f : 2.2f * ys;
        var shape = new RandomNumberGenerator { Seed = (ulong)(seed * 104729 + 3) };
        float pitch = shape.RandfRange(0.7f, 1.6f); bool gableFront = shape.Randf() < 0.35f && len / Mathf.Max(depth, 0.1f) < 2.2f;
        if (roof != null && roof != "flat") roofH = Mathf.Min(roofH * pitch * (gableFront ? len / Mathf.Max(depth, 0.1f) : 1f), Mathf.Max(0.5f, s.Y - Storey * 0.8f));
        float wallH = Mathf.Max(Storey * 0.8f, s.Y - roofH);
        if (roof != null && roof != "flat" && wallH + roofH > s.Y) roofH = Mathf.Max(0.5f, s.Y - wallH);
        return (wallH, roofH, alongX, gableFront);
    }

    public static int Building(CsgBox3D b, string wall, string roof, int seed, bool chimney = true)
    {
        if (b == null || !ProxyArt.On || !ProxyArt.Has($"pieces/LU_{wall}_wall_plain.glb")) return 0;
        var s = b.Size;
        bool alongX = s.X >= s.Z;
        float len = alongX ? s.X : s.Z, depth = alongX ? s.Z : s.X;
        // 12/09 (Oriid: no stock, samey 1800s rows; know a thing by its silhouette): each house gets its own roof pitch, and some
        // turn their gable to the street.
        var (wallH, roofH, _, gableFront) = Measure(s, roof, seed);
        int ny = Mathf.Max(1, Mathf.RoundToInt(wallH / Storey));
        float h = wallH / ny, y0 = -s.Y * 0.5f;
        var rng = new RandomNumberGenerator { Seed = (ulong)(seed * 7919 + 17) };
        int n = 0;
        // four faces: (centre offset, outward rotation, face length)
        var faces = new (Vector3 at, float rot, float len)[]
        {
            (new Vector3(0f, 0f, s.Z * 0.5f - 0.2f), 0f, s.X),
            (new Vector3(0f, 0f, -s.Z * 0.5f + 0.2f), Mathf.Pi, s.X),
            (new Vector3(s.X * 0.5f - 0.2f, 0f, 0f), Mathf.Pi * 0.5f, s.Z),
            (new Vector3(-s.X * 0.5f + 0.2f, 0f, 0f), -Mathf.Pi * 0.5f, s.Z),
        };
        int doorFace = rng.RandiRange(0, 3);
        for (int f = 0; f < 4; f++)
        {
            var (at, rot, flen) = faces[f];
            var along = new Vector3(Mathf.Cos(rot), 0f, -Mathf.Sin(rot));   // the face's +X after the turn
            int nx = Mathf.Max(1, Mathf.RoundToInt(flen / Module));
            float w = flen / nx;
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    string kind = j == 0 && f == doorFace && i == nx / 2 ? "door" : rng.Randf() < (j == 0 ? 0.35f : 0.55f) ? "window" : "plain";
                    var pos = at + along * (-flen * 0.5f + (i + 0.5f) * w) + Vector3.Up * (y0 + j * h);
                    if (Put(b, $"LU_{wall}_wall_{kind}", pos, rot, new Vector3(w / Module, h / Storey, 1f)) != null) n++;
                }
        }
        // corner posts
        for (int j = 0; j < ny; j++)
            foreach (var (cx, cz) in new[] { (1f, 1f), (-1f, 1f), (1f, -1f), (-1f, -1f) })
                if (Put(b, $"LU_{wall}_wall_corner", new Vector3(cx * (s.X * 0.5f - 0.2f), y0 + j * h, cz * (s.Z * 0.5f - 0.2f)), 0f, new Vector3(1f, h / Storey, 1f)) != null) n++;
        if (roof == null) return Done(b, n);
        _last = (wallH, roofH, alongX, gableFront, doorFace);
        n += gableFront && roof != "flat" ? Roof(b, roof, y0 + wallH, depth, len, !alongX, roofH) : Roof(b, roof, y0 + wallH, len, depth, alongX, roofH);
        // Oriid 12/09: NO CHIMNEYS in Lucendra (crystals heat the homes; fireplaces are rare). The roll stays so every
        // building's later random picks are unchanged; the LU_chimney piece is no longer placed.
        if (chimney) rng.Randf();
        return Done(b, n);
    }

    static int Done(CsgBox3D b, int n)
    {
        if (n > 0) Hide(b);
        return n;
    }

    /// <summary>Gable slices along the ridge and an end at each gable (or flat slabs), scaled to the block.</summary>
    static int Roof(Node3D b, string roof, float y, float len, float depth, bool alongX, float roofH)
    {
        float rot = alongX ? 0f : Mathf.Pi * 0.5f;
        var axis = alongX ? Vector3.Right : new Vector3(0f, 0f, -1f);   // the pieces' +X after the turn
        int nx = Mathf.Max(1, Mathf.RoundToInt(len / Module));
        float w = len / nx;
        int n = 0;
        if (roof == "flat")
        {
            for (int i = 0; i < nx; i++)
                if (Put(b, "LU_roof_flat_flat", axis * (-len * 0.5f + (i + 0.5f) * w) + Vector3.Up * y, rot, new Vector3(w / Module, 1f, depth / 6f)) != null) n++;
            return n;
        }
        float sy = roofH / 2.26f;
        for (int i = 0; i < nx; i++)
            if (Put(b, $"LU_roof_{roof}_gable", axis * (-len * 0.5f + (i + 0.5f) * w) + Vector3.Up * y, rot, new Vector3(w / 3.1f, sy, depth / 6f)) != null) n++;
        foreach (float e in new[] { -1f, 1f })
            if (Put(b, $"LU_roof_{roof}_end", axis * (e * (len * 0.5f - 0.15f)) + Vector3.Up * y, rot, new Vector3(1f, roofH / 2.1f, depth / 6.2f)) != null) n++;
        return n;
    }

    /// <summary>A roof block on its own (a town house's roof): the gable fills the block's footprint.</summary>
    public static int RoofBlock(CsgBox3D b, string roof)
    {
        if (b == null || !ProxyArt.On || !ProxyArt.Has($"pieces/LU_roof_{roof}_gable.glb")) return 0;
        var s = b.Size;
        bool alongX = s.X >= s.Z;
        float len = alongX ? s.X : s.Z, depth = alongX ? s.Z : s.X;
        return Done(b, Roof(b, roof, -s.Y * 0.5f, len, depth, alongX, Mathf.Clamp(depth * 0.3f, 1.5f, 3f)));
    }

    /// <summary>Tile a piece along a block's long side, scaled to the block (stockades, fences).</summary>
    public static int Row(Node3D b, Vector3 size, string id, Vector3 unit, GeometryInstance3D hide = null)
    {
        if (b == null || !ProxyArt.On || !ProxyArt.Has($"pieces/{id}.glb")) return 0;
        bool alongX = size.X >= size.Z;
        float len = alongX ? size.X : size.Z;
        int nx = Mathf.Max(1, Mathf.RoundToInt(len / unit.X));
        float w = len / nx;
        int n = 0;
        for (int i = 0; i < nx; i++)
        {
            float u = -len * 0.5f + (i + 0.5f) * w;
            var pos = (alongX ? new Vector3(u, 0f, 0f) : new Vector3(0f, 0f, u)) + Vector3.Down * size.Y * 0.5f;
            if (Put(b, id, pos, alongX ? 0f : Mathf.Pi * 0.5f, new Vector3(w / unit.X, size.Y / unit.Y, 1f)) != null) n++;
        }
        if (n > 0) { if (hide != null) Hide(hide); else ProxyArt.HideGreybox(b); }
        return n;
    }

    /// <summary>One piece fitted to a block's box (tents, crates): stretched to its footprint and height.</summary>
    public static Node3D Fit(Node3D b, Vector3 size, string id, Vector3 unit, GeometryInstance3D hide = null)
    {
        if (b == null || !ProxyArt.On || !ProxyArt.Has($"pieces/{id}.glb")) return null;
        var p = Put(b, id, Vector3.Down * size.Y * 0.5f, 0f, new Vector3(size.X / unit.X, size.Y / unit.Y, size.Z / unit.Z));
        if (p != null) { if (hide != null) Hide(hide); else ProxyArt.HideGreybox(b); }
        return p;
    }

    /// <summary>The city fountain over a basin cylinder (the basin keeps its collision; the water plane stays).</summary>
    public static Node3D Fountain(CsgCylinder3D basin)
    {
        if (basin == null || !ProxyArt.On) return null;
        float k = basin.Radius / 2.5f;
        var p = Put(basin, "OW_fountain_city", Vector3.Down * basin.Height * 0.5f, 0f, new Vector3(k, basin.Height / 0.55f, k));
        if (p == null) return null;
        if (p.FindChild("water_basin", true, false) is Node3D w) w.Visible = false;   // the game's own water plane is the pool
        Hide(basin);
        return p;
    }

    /// <summary>Stone coping down both banks of a canal reach (water along world +-X of the bank), at ground level.</summary>
    public static int CanalBanks(Node3D parent, Rect2 reach, float ground)
    {
        if (parent == null || !ProxyArt.On || !ProxyArt.Has("pieces/OW_canal_wall.glb")) return 0;
        int nz = Mathf.Max(1, Mathf.RoundToInt(reach.Size.Y / 4f));
        float d = reach.Size.Y / nz;
        int n = 0;
        var root = new Node3D { Name = "CanalProxy" };
        ProxyArt.Mark(root);
        parent.AddChild(root);
        root.GlobalTransform = Transform3D.Identity;
        for (int i = 0; i < nz; i++)
        {
            float z = reach.Position.Y + (i + 0.5f) * d;
            // west bank: water to its east (+X); east bank: water to its west
            var w = Put(root, "OW_canal_wall", new Vector3(reach.Position.X - 0.4f, ground + 0.12f, z), Mathf.Pi * 0.5f, new Vector3(d / 4f, 1f, 1f));
            var e = Put(root, "OW_canal_wall", new Vector3(reach.End.X + 0.4f, ground + 0.12f, z), -Mathf.Pi * 0.5f, new Vector3(d / 4f, 1f, 1f));
            foreach (var p in new[] { w, e })
                if (p != null) { n++; if (p.FindChild("water", true, false) is Node3D wa) wa.Visible = false; }
        }
        return n;
    }

    /// <summary>A stone bridge over the canal at a crossing, its deck level with the street (visual only: the street
    /// under it is what you walk on).</summary>
    public static Node3D Bridge(Node3D parent, Vector3 at, float width)
    {
        if (parent == null || !ProxyArt.On) return null;
        var root = new Node3D { Name = "BridgeProxy" };
        ProxyArt.Mark(root);
        parent.AddChild(root);
        root.GlobalTransform = Transform3D.Identity;
        // 12/10 grounded look: the Gilded Age bridge (stone arch, iron balustrade, crystal lamps), built at 8 m wide
        if (ProxyArt.Has("pieces/CL_canal_bridge.glb"))
            return Put(root, "CL_canal_bridge", at + Vector3.Down * 1.6f, 0f, new Vector3(1f, 1f, width / 8f));
        return Put(root, "OW_bridge_canal_stone", at + Vector3.Down * 1.6f, 0f, new Vector3(1f, 1f, width / 3.2f));
    }

    /// <summary>12/10 grounded look: each district's signature building, so a district reads by its silhouette from across
    /// the city (vault Claude/art/tools/models/city_landmarks.py). Size = the collision box (x, height, z) at that scale;
    /// Open = the walk-through part cut from the bottom of the box (the Spine gate's passage, the market floor).</summary>
    public static readonly Dictionary<string, (string id, Vector3 size, float scale, Vector3 open)> Landmarks = new()
    {
        ["lumen_ring"] = ("CL_lumen_shrine", new(18f, 11f, 18f), 1.5f, Vector3.Zero),
        ["civic_heart"] = ("CL_council_hall", new(26f, 14f, 20f), 1f, Vector3.Zero),
        ["crown_terraces"] = ("CL_noble_manor", new(26f, 14f, 18f), 1f, Vector3.Zero),
        ["citadel_spine"] = ("CL_spine_gate", new(22f, 16f, 9f), 1f, new(4.6f, 9.2f, 10f)),
        ["warrenrow"] = ("CL_tenement", new(11f, 18f, 7f), 1f, Vector3.Zero),
        ["dustveil"] = ("CL_covered_market", new(24f, 10f, 12f), 1f, new(23f, 5.3f, 11f)),
        ["inkward"] = ("CL_scriptorium", new(15f, 15f, 9f), 1f, Vector3.Zero),
        ["parkside"] = ("CL_orangery", new(13f, 11f, 13f), 1f, Vector3.Zero),
        ["veinworks"] = ("CL_refinery", new(26f, 9f, 16f), 1f, Vector3.Zero),
    };

    /// <summary>12/10 mood D streets: what each district's ground is paved with (mortar colour, face colour, cell size m).</summary>
    static readonly Dictionary<string, (Color mortar, Color face, float cell)> Paving = new()
    {
        ["stone"] = (new Color("#5c574e"), new Color("#a39a88"), 0.55f),      // pale cut cobbles
        ["timber"] = (new Color("#4a3d30"), new Color("#7d6a52"), 0.9f),      // packed earth and worn setts
        ["iron"] = (new Color("#2c2a2a"), new Color("#5a5450"), 0.7f),        // cinder and iron-stained setts
    };
    static readonly Dictionary<string, StandardMaterial3D> _paveMats = new();

    static StandardMaterial3D PaveMat(string kind)
    {
        if (_paveMats.TryGetValue(kind, out var m)) return m;
        var (mortar, face, cell) = Paving[kind];
        var ramp = new Gradient();
        ramp.SetColor(0, mortar); ramp.SetColor(1, face);
        ramp.AddPoint(0.12f, mortar.Lerp(face, 0.6f));
        var tex = new NoiseTexture2D
        {
            Width = 256, Height = 256, Seamless = true, ColorRamp = ramp,
            Noise = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular, CellularReturnType = FastNoiseLite.CellularReturnTypeEnum.Distance2Sub, Frequency = 0.045f, Seed = kind.Length },
        };
        // one texture tile = 256 px at Frequency 0.045 = about 11.5 cells: scale so a cell is `cell` metres
        float tile = 11.5f * cell;
        m = new StandardMaterial3D { AlbedoTexture = tex, Roughness = 0.92f, Uv1Triplanar = true, Uv1WorldTriplanar = true, Uv1Scale = Vector3.One / tile, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
        return _paveMats[kind] = m;
    }

    /// <summary>12/10 mood D: a district's paved ground (a thin disc over the climate wash at 0.17, under the roads, canal
    /// water and bridge decks) and a ring of crystal street lamps round its centre, every other one lit (warm, no shadow),
    /// kept off its houses and landmark (circles). Look only: no collision. Returns pieces placed.</summary>
    public static int Streets(Node3D parent, string district, Vector3 at, float paveR, int order, IReadOnlyList<(Vector3 at, float r)> blocked, float lampR = 40f)
    {
        if (parent == null || !ProxyArt.On) return 0;
        string kind = StoneDistricts.Contains(district) ? "stone" : TimberDistricts.Contains(district) ? "timber" : "iron";
        var root = new Node3D { Name = "Streets_" + district };
        ProxyArt.Mark(root);
        parent.AddChild(root);   // v10 perf: the lamp posts batch with the street (only the paving disc stays out); unbatched they were ~290 draws
        root.GlobalTransform = new Transform3D(Basis.Identity, at);
        var disc = new MeshInstance3D { Name = "Paving", Mesh = new CylinderMesh { TopRadius = paveR, BottomRadius = paveR, Height = 0.02f, RadialSegments = 48, Rings = 1 }, MaterialOverride = PaveMat(kind), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        disc.AddToGroup("no_batch");
        root.AddChild(disc);
        disc.Position = Vector3.Up * (0.172f + order * 0.0015f);
        int n = 1;
        if (!ProxyArt.Has("pieces/LU_lamp_post.glb")) return n;
        const int Lamps = 10; float R = lampR;
        for (int i = 0; i < Lamps; i++)
        {
            float a = (i + 0.5f) * Mathf.Tau / Lamps;
            var p = new Vector3(Mathf.Cos(a) * R, 0f, Mathf.Sin(a) * R);
            bool free = true;
            foreach (var (bc, br) in blocked) if (((at + p) - bc) with { Y = 0f } is var dv && dv.Length() < br + 1.5f) { free = false; break; }
            if (!free) continue;
            if (Put(root, "LU_lamp_post", p, -a, Vector3.One) is not { } lamp) continue;
            n++;
            if (i % 2 == 1) continue;
            var l = new OmniLight3D { Name = "StreetLamp", LightColor = LightPalette.C(LightPalette.Lamp), LightEnergy = 1.4f, OmniRange = 13f, ShadowEnabled = false, DistanceFadeEnabled = true, DistanceFadeBegin = 120f, DistanceFadeLength = 40f };
            lamp.AddChild(l); l.Position = Vector3.Up * 3.1f;
        }
        return n;
    }

    /// <summary>Dress a landmark block with its district's building (the block keeps its collision; its mesh stops drawing).</summary>
    public static Node3D Landmark(CsgBox3D b, string district)
    {
        if (b == null || !ProxyArt.On || !Landmarks.TryGetValue(district ?? "", out var l) || !ProxyArt.Has($"pieces/{l.id}.glb")) return null;
        var p = Put(b, l.id, Vector3.Down * b.Size.Y * 0.5f, 0f, Vector3.One * l.scale);
        if (p != null) ProxyArt.HideGreybox(b);
        return p;
    }
}
