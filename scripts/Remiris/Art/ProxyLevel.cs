using System.Collections.Generic;
using Godot;

namespace Remiris.Art;

/// <summary>v9 art swap: dress a block-out level with its labyrinth's proxy pieces. Every collision box keeps its
/// shape and collision; its box mesh stops rendering and kit pieces are tiled over the same volume, scaled to fit
/// exactly (walls on the 4 x 6 m kit module, floors on the 2 m grid). Boxes with cut-outs, doors, props and markers
/// stay greybox, since their look carries gameplay (openings, moving leaves, interactables).</summary>
public static class ProxyLevel
{
    /// <summary>Most pieces one box may get; bigger boxes use bigger tiles.</summary>
    const int MaxTiles = 160;

    /// <summary>Dress the boxes under <paramref name="geo"/>. <paramref name="kindOf"/> says what a box is
    /// ("wall", "floor", "pit", or null to leave it). Returns how many pieces were placed.</summary>
    public static int Dress(Node3D geo, string labyrinth, System.Func<CsgBox3D, string> kindOf)
    {
        if (geo == null || !ProxyArt.On || !ProxyArt.Kits.TryGetValue(labyrinth ?? "", out var kit)) return 0;
        int n = 0;
        var boxes = new List<CsgBox3D>();
        foreach (var c in geo.FindChildren("*", "", true, false))
            if (c is CsgBox3D b && b.GetParent() is not CsgShape3D && (b.GetChildCount() == 0 || Hole(b) != null)) boxes.Add(b);
        foreach (var b in boxes)
        {
            var kind = kindOf(b);
            string id = kind switch { "wall" => kit.wall, "floor" => kit.floor, "pit" => kit.pit ?? kit.floor, _ => null };
            if (id == null || !ProxyArt.PieceSize.TryGetValue(id, out var unit) || !ProxyArt.Has($"pieces/{id}.glb")) continue;
            var s = b.Size;
            // posts, lamps, rungs and other small blocks keep their greybox: they are props, not walls or floors
            if (Mathf.Max(s.X, s.Z) < 1.5f || (kind == "wall" && Mathf.Min(s.X, s.Z) > 1.2f && Mathf.Max(s.X, s.Z) < 3f)) continue;
            // a flat box of wall stone is a ledge or a slab: floor it
            bool flat = s.Y < 0.5f * Mathf.Min(s.X, s.Z) || s.Y < 1.0f;
            if (kind == "wall" && flat) { id = kit.floor; if (id == null || !ProxyArt.PieceSize.TryGetValue(id, out unit)) continue; }
            if (Hole(b) != null && (kind != "wall" || flat)) continue;   // a floor with a cut stays greybox
            int placed = kind == "wall" && !flat ? (Hole(b) is { } hole ? HoledWall(b, id, unit, hole) : Wall(b, id, unit)) : Floor(b, id, unit);
            if (placed > 0)
            {
                Remiris.World.LayerSwap.Set(b, 0);
                b.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                n += placed;
            }
        }
        return n;
    }

    static Node3D Piece(CsgBox3D b, string id)
    {
        var p = ProxyArt.Make($"pieces/{id}.glb");
        if (p == null) return null;
        ProxyArt.Mark(p);
        b.AddChild(p);
        return p;
    }

    /// <summary>Wall pieces along the box's long side, stacked to its height; the module is scaled to fit.</summary>
    static int Wall(CsgBox3D b, string id, Vector3 unit)
    {
        var s = b.Size;
        bool alongX = s.X >= s.Z;
        float len = alongX ? s.X : s.Z, thick = alongX ? s.Z : s.X;
        int nx = Mathf.Max(1, Mathf.RoundToInt(len / unit.X)), ny = Mathf.Max(1, Mathf.RoundToInt(s.Y / unit.Y));
        while (nx * ny > MaxTiles) { nx = Mathf.Max(1, nx / 2); ny = Mathf.Max(1, ny / 2); }
        float w = len / nx, h = s.Y / ny;
        int n = 0;
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < ny; j++)
            {
                var p = Piece(b, id);
                if (p == null) return n;
                float u = -len * 0.5f + (i + 0.5f) * w, y = -s.Y * 0.5f + j * h;
                p.Position = alongX ? new Vector3(u, y, 0f) : new Vector3(0f, y, u);
                p.Rotation = alongX ? Vector3.Zero : new Vector3(0f, Mathf.Pi * 0.5f, 0f);
                p.Scale = new Vector3(w / unit.X, h / unit.Y, thick / unit.Z);
                n++;
                // v10 (12/04): the city's facade modules (LU_) have one face; a room wall is seen from both sides, so a
                // second piece turned round backs onto the first
                if (id.StartsWith("LU_") && Piece(b, id) is { } back)
                {
                    back.Position = p.Position; back.Rotation = p.Rotation + new Vector3(0f, Mathf.Pi, 0f); back.Scale = p.Scale;
                    n++;
                }
            }
        return n;
    }

    /// <summary>v10 (12/04): the one subtraction box cut through a wall (a door hole or a window), or null.</summary>
    static CsgBox3D Hole(CsgBox3D b) =>
        b.GetChildCount() == 1 && b.GetChild(0) is CsgBox3D h && h.Operation == CsgShape3D.OperationEnum.Subtraction && h.GetChildCount() == 0 && h.Rotation == Vector3.Zero ? h : null;

    /// <summary>v10 (12/04): a wall with a door or window cut: wall pieces on the spans left and right of the hole, full
    /// height, and over (and under) it, so the opening stays open and the rest is kit wall.</summary>
    static int HoledWall(CsgBox3D b, string id, Vector3 unit, CsgBox3D hole)
    {
        var s = b.Size;
        bool alongX = s.X >= s.Z;
        float len = alongX ? s.X : s.Z, thick = alongX ? s.Z : s.X;
        float hc = alongX ? hole.Position.X : hole.Position.Z, hw = alongX ? hole.Size.X : hole.Size.Z;
        float u0 = Mathf.Max(-len * 0.5f, hc - hw * 0.5f), u1 = Mathf.Min(len * 0.5f, hc + hw * 0.5f);
        float y0 = Mathf.Max(-s.Y * 0.5f, hole.Position.Y - hole.Size.Y * 0.5f), y1 = Mathf.Min(s.Y * 0.5f, hole.Position.Y + hole.Size.Y * 0.5f);
        int n = 0;
        n += Span(b, id, unit, alongX, thick, -len * 0.5f, u0, -s.Y * 0.5f, s.Y * 0.5f);
        n += Span(b, id, unit, alongX, thick, u1, len * 0.5f, -s.Y * 0.5f, s.Y * 0.5f);
        n += Span(b, id, unit, alongX, thick, u0, u1, y1, s.Y * 0.5f);
        n += Span(b, id, unit, alongX, thick, u0, u1, -s.Y * 0.5f, y0);
        return n;
    }

    /// <summary>Wall pieces over one rectangle of a wall's face (u along the wall, y up, both box-local).</summary>
    static int Span(CsgBox3D b, string id, Vector3 unit, bool alongX, float thick, float u0, float u1, float y0, float y1)
    {
        float len = u1 - u0, ht = y1 - y0;
        if (len < 0.2f || ht < 0.2f) return 0;
        int nx = Mathf.Max(1, Mathf.RoundToInt(len / unit.X)), ny = Mathf.Max(1, Mathf.RoundToInt(ht / unit.Y));
        while (nx * ny > MaxTiles) { nx = Mathf.Max(1, nx / 2); ny = Mathf.Max(1, ny / 2); }
        float w = len / nx, h = ht / ny;
        int n = 0;
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < ny; j++)
            {
                var p = Piece(b, id);
                if (p == null) return n;
                float u = u0 + (i + 0.5f) * w, y = y0 + j * h;
                p.Position = alongX ? new Vector3(u, y, 0f) : new Vector3(0f, y, u);
                p.Rotation = alongX ? Vector3.Zero : new Vector3(0f, Mathf.Pi * 0.5f, 0f);
                p.Scale = new Vector3(w / unit.X, h / unit.Y, thick / unit.Z);
                n++;
                // v10 (12/04): the city's facade modules (LU_) have one face; a room wall is seen from both sides, so a
                // second piece turned round backs onto the first
                if (id.StartsWith("LU_") && Piece(b, id) is { } back)
                {
                    back.Position = p.Position; back.Rotation = p.Rotation + new Vector3(0f, Mathf.Pi, 0f); back.Scale = p.Scale;
                    n++;
                }
            }
        return n;
    }

    /// <summary>Floor tiles over the box's top face (the piece's top is its origin).</summary>
    static int Floor(CsgBox3D b, string id, Vector3 unit)
    {
        var s = b.Size;
        int nx = Mathf.Max(1, Mathf.RoundToInt(s.X / unit.X)), nz = Mathf.Max(1, Mathf.RoundToInt(s.Z / unit.Z));
        while (nx * nz > MaxTiles) { nx = Mathf.Max(1, (nx + 1) / 2); nz = Mathf.Max(1, (nz + 1) / 2); }
        float w = s.X / nx, d = s.Z / nz;
        float sy = Mathf.Min(1f, s.Y / Mathf.Max(0.05f, unit.Y));
        int n = 0;
        for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
            {
                var p = Piece(b, id);
                if (p == null) return n;
                p.Position = new Vector3(-s.X * 0.5f + (i + 0.5f) * w, s.Y * 0.5f, -s.Z * 0.5f + (k + 0.5f) * d);
                p.Scale = new Vector3(w / unit.X, sy, d / unit.Z);
                n++;
            }
        return n;
    }

    /// <summary>The Citadel on its hill: the assembled proxy castle over the greybox keep, curtain and towers (which
    /// stop rendering; they have no collision in the Festival backdrop, and keep theirs in the open world).</summary>
    public static Node3D Citadel(Node3D parent, Vector3 at, float width, IEnumerable<GeometryInstance3D> greybox)
    {
        var c = ProxyArt.Make("pieces/CT_citadel_assembled.glb");
        if (c == null) return null;
        ProxyArt.Mark(c);
        c.Name = "CitadelProxy";
        parent.AddChild(c);
        c.Position = at;
        c.Scale = Vector3.One * (width / 50f);   // the assembled castle is about 50 m across
        foreach (var g in greybox)
        {
            if (g == null) continue;
            Remiris.World.LayerSwap.Set(g, 0);
            g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        return c;
    }
}
