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
        g.Layers = 0;
        g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    /// <summary>A city house: storeys of wall round the block, corner posts, a door on the ground floor and a pitched roof
    /// inside the block's top (ridge along the long side). Null roof = walls only (the roof is its own block).</summary>
    public static int House(CsgBox3D b, string district, int seed) =>
        Districts.TryGetValue(district ?? "", out var d) ? Building(b, d.wall, d.roof, seed) : 0;

    public static int Building(CsgBox3D b, string wall, string roof, int seed, bool chimney = true)
    {
        if (b == null || !ProxyArt.On || !ProxyArt.Has($"pieces/LU_{wall}_wall_plain.glb")) return 0;
        var s = b.Size;
        bool alongX = s.X >= s.Z;
        float len = alongX ? s.X : s.Z, depth = alongX ? s.Z : s.X;
        float ys = Mathf.Clamp(depth / 6f, 0.8f, 1.4f);
        float roofH = roof == null ? 0f : roof == "flat" ? 0.5f : 2.2f * ys;
        // 12/09 (Oriid: no stock, samey 1800s rows; know a thing by its silhouette): each house gets its own roof pitch,
        // and some turn their gable to the street. Own random stream, so the walls' picks below are unchanged.
        var shape = new RandomNumberGenerator { Seed = (ulong)(seed * 104729 + 3) };
        float pitch = shape.RandfRange(0.7f, 1.6f);
        bool gableFront = shape.Randf() < 0.35f && len / Mathf.Max(depth, 0.1f) < 2.2f;
        if (roof != null && roof != "flat") roofH = Mathf.Min(roofH * pitch * (gableFront ? len / Mathf.Max(depth, 0.1f) : 1f), Mathf.Max(0.5f, s.Y - Storey * 0.8f));
        float wallH = Mathf.Max(Storey * 0.8f, s.Y - roofH);
        if (roof != null && roof != "flat" && wallH + roofH > s.Y) roofH = Mathf.Max(0.5f, s.Y - wallH);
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
            var w = Put(root, "OW_canal_wall", new Vector3(reach.Position.X - 0.4f, ground - 0.2f, z), Mathf.Pi * 0.5f, new Vector3(d / 4f, 1f, 1f));
            var e = Put(root, "OW_canal_wall", new Vector3(reach.End.X + 0.4f, ground - 0.2f, z), -Mathf.Pi * 0.5f, new Vector3(d / 4f, 1f, 1f));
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

    /// <summary>Dress a landmark block with its district's building (the block keeps its collision; its mesh stops drawing).</summary>
    public static Node3D Landmark(CsgBox3D b, string district)
    {
        if (b == null || !ProxyArt.On || !Landmarks.TryGetValue(district ?? "", out var l) || !ProxyArt.Has($"pieces/{l.id}.glb")) return null;
        var p = Put(b, l.id, Vector3.Down * b.Size.Y * 0.5f, 0f, Vector3.One * l.scale);
        if (p != null) ProxyArt.HideGreybox(b);
        return p;
    }
}
