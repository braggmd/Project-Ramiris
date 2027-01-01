using System;
using System.Collections.Generic;
using Godot;

namespace Remiris.City;

/// <summary>
/// 12/30: where a street's people can walk. A square of small cells round the player, read from the world's own collision
/// a few cells a frame (what stands at body height blocks, and the ground must be level with the player's), so the crowd
/// goes round fountains, stalls and houses anywhere in the city with no hand-made paths. When the player has walked off,
/// a new square is read while the old one stays in use. Only ground the player could walk to counts.
/// </summary>
public sealed class StreetGrid
{
    public const int Side = 76;            // PROTOTYPE cells a side
    public const float Cell = 1.5f;        // PROTOTYPE m
    public const int CellsPerFrame = 90;   // PROTOTYPE: cells read a frame (each is a box query and a ray)
    public const float Move = 26f;         // PROTOTYPE m: how far the player goes before a new square is read
    const float Body = 1.0f, Step = 0.7f, Indoors = 4.6f;   // PROTOTYPE

    public Vector3 Mid { get; private set; }
    public bool Ready => _now != null;
    /// <summary>Counts each finished square (walkers with a route in the old one ask again).</summary>
    public int Reading { get; private set; }
    public int Open => _now?.Open.Count ?? 0;

    sealed class Square { public Vector3 Origin; public AStarGrid2D Star; public float[] Y; public bool[] Free, Yard; public readonly List<int> Open = new(); }
    Square _now, _next; int _at;
    static readonly BoxShape3D Box = new() { Size = new(Body, 1.2f, Body) };

    /// <summary>Read a little more. <paramref name="all"/>: the whole square at once (tests, pictures).</summary>
    public void Tick(World3D world, Vector3 player, bool all = false)
    {
        if (world?.DirectSpaceState is not { } space) return;
        if (_next == null)
        {
            if (_now != null && ((player - Mid) with { Y = 0f }).Length() < Move && Mathf.Abs(player.Y - Mid.Y) < 6f) return;
            // the ground under the player (they may be in the air or on a wall)
            var down = space.IntersectRay(Ray(player + Vector3.Up * 0.5f, 12f));
            if (down.Count == 0) return;
            var g = down["position"].AsVector3();
            _next = new Square { Origin = g - new Vector3(Side * Cell * 0.5f, 0f, Side * Cell * 0.5f), Y = new float[Side * Side], Free = new bool[Side * Side], Yard = new bool[Side * Side] };
            _at = 0;
        }
        var q = new PhysicsShapeQueryParameters3D { Shape = Box, CollideWithAreas = false };
        for (int n = all ? int.MaxValue : CellsPerFrame; n > 0 && _at < Side * Side; n--, _at++)
        {
            var p = At(_next, _at);
            var hit = space.IntersectRay(Ray(p + Vector3.Up * 1.3f, 2.6f));
            if (hit.Count == 0) continue;
            float y = hit["position"].AsVector3().Y;
            if (Mathf.Abs(y - _next.Origin.Y) > 1.25f) continue;
            q.Transform = new Transform3D(Basis.Identity, p with { Y = y + 0.95f });
            bool block = false;
            foreach (var o in space.IntersectShape(q, 6)) if (Fixed(o["collider"].AsGodotObject())) { block = true; break; }
            // 12/31: somebody's room is no street: a floor with a ceiling low over it is left to whoever lives there
            if (!block && space.IntersectRay(PhysicsRayQueryParameters3D.Create(p with { Y = y + 1f }, p with { Y = y + Indoors })) is { Count: > 0 } over && Fixed(over["collider"].AsGodotObject())) block = true;
            _next.Yard[_at] = !block && (Remiris.Levels.SideStreets.InYard(p) || Remiris.Levels.CityFields.InPlot(p));   // nor is a yard: the way out of one counts, but only its own people walk there
            _next.Y[_at] = y; _next.Free[_at] = !block;
        }
        if (_at < Side * Side) return;
        Finish(_next, player);
        if (_next.Open.Count > 60 || _now == null) { _now = _next; Mid = player; Reading++; }
        else Mid = player;   // shut in somewhere small: the old square stays
        _next = null;
    }

    static bool Fixed(GodotObject o) => o is StaticBody3D or CsgShape3D or GridMap;
    static PhysicsRayQueryParameters3D Ray(Vector3 from, float down) => PhysicsRayQueryParameters3D.Create(from, from + Vector3.Down * down);
    static Vector3 At(Square s, int i) => s.Origin + new Vector3((i % Side + 0.5f) * Cell, 0f, (i / Side + 0.5f) * Cell);
    static int Of(Square s, Vector3 p)
    {
        int x = Mathf.FloorToInt((p.X - s.Origin.X) / Cell), z = Mathf.FloorToInt((p.Z - s.Origin.Z) / Cell);
        return x < 0 || z < 0 || x >= Side || z >= Side ? -1 : z * Side + x;
    }

    static void Finish(Square s, Vector3 player)
    {
        // what can be reached from where the player stands (or the nearest open cell to them)
        int start = Of(s, player), best = -1; float bd = 1e9f;
        if (start < 0 || !s.Free[start])
        {
            for (int i = 0; i < s.Free.Length; i++) if (s.Free[i] && At(s, i).DistanceSquaredTo(player with { Y = s.Origin.Y }) is var d && d < bd) { bd = d; best = i; }
            start = best;
        }
        var seen = new bool[s.Free.Length]; var todo = new Queue<int>();
        if (start >= 0) { seen[start] = true; todo.Enqueue(start); }
        while (todo.Count > 0)
        {
            int i = todo.Dequeue(); if (!s.Yard[i]) s.Open.Add(i);
            int x = i % Side, z = i / Side;
            foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                int a = x + dx, b = z + dz, j = b * Side + a;
                if (a < 0 || b < 0 || a >= Side || b >= Side || seen[j] || !s.Free[j] || Mathf.Abs(s.Y[j] - s.Y[i]) > Step) continue;
                seen[j] = true; todo.Enqueue(j);
            }
        }
        s.Star = new AStarGrid2D { Region = new Rect2I(0, 0, Side, Side), CellSize = Vector2.One * Cell, DiagonalMode = AStarGrid2D.DiagonalModeEnum.OnlyIfNoObstacles };
        s.Star.Update();
        for (int i = 0; i < seen.Length; i++)
        {
            if (s.Yard[i]) seen[i] = false;
            s.Free[i] = seen[i];
            if (!seen[i]) s.Star.SetPointSolid(new Vector2I(i % Side, i / Side));
        }
        // a little room from walls and stalls, where there is some
        foreach (int i in s.Open)
        {
            int x = i % Side, z = i / Side; bool edge = false;
            for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++) { int a = x + dx, b = z + dz; if (a >= 0 && b >= 0 && a < Side && b < Side && !seen[b * Side + a]) edge = true; }
            if (edge) s.Star.SetPointWeightScale(new Vector2I(x, z), 2.5f);
        }
    }

    public bool Inside(Vector3 p) => _now != null && Of(_now, p) >= 0;
    public bool Walkable(Vector3 p) => _now != null && Of(_now, p) is var i && i >= 0 && _now.Free[i];
    /// <summary>The ground there, or the height given when it is not known.</summary>
    public float Ground(Vector3 p) => _now != null && Of(_now, p) is var i && i >= 0 && _now.Free[i] ? _now.Y[i] : p.Y;

    /// <summary>The nearest open cell to a point (within <paramref name="reach"/> cells), or null.</summary>
    public Vector3? Near(Vector3 p, int reach = 8, bool byWall = false)
    {
        if (_now == null || Of(_now, p) is var c && c < 0) return null;
        int cx = c % Side, cz = c / Side; float bd = 1e9f; int best = -1;
        for (int z = Math.Max(0, cz - reach); z <= Math.Min(Side - 1, cz + reach); z++)
            for (int x = Math.Max(0, cx - reach); x <= Math.Min(Side - 1, cx + reach); x++)
            {
                int i = z * Side + x;
                if (!_now.Free[i]) continue;
                if (byWall && !(x > 0 && !_now.Free[i - 1] || x < Side - 1 && !_now.Free[i + 1] || z > 0 && !_now.Free[i - Side] || z < Side - 1 && !_now.Free[i + Side])) continue;
                float d = At(_now, i).DistanceSquaredTo(p with { Y = _now.Origin.Y });
                if (d < bd) { bd = d; best = i; }
            }
        return best < 0 ? null : At(_now, best) with { Y = _now.Y[best] };
    }

    /// <summary>An open cell between two distances of a point (null after a few tries).</summary>
    public Vector3? Somewhere(Random rng, Vector3 from, float min, float max)
    {
        if (_now == null || _now.Open.Count == 0) return null;
        for (int t = 0; t < 14; t++)
        {
            int i = _now.Open[rng.Next(_now.Open.Count)]; var p = At(_now, i) with { Y = _now.Y[i] };
            float d = ((p - from) with { Y = 0f }).Length();
            if (d >= min && d <= max) return p;
        }
        return null;
    }

    /// <summary>The way from here to there as a few straight legs (null = no way on this square).</summary>
    public List<Vector3> Path(Vector3 from, Vector3 to)
    {
        if (Near(from, 4) is not { } a || Near(to, 4) is not { } b) return null;
        int ia = Of(_now, a), ib = Of(_now, b);
        var ids = _now.Star.GetIdPath(new Vector2I(ia % Side, ia / Side), new Vector2I(ib % Side, ib / Side));
        if (ids.Count == 0) return null;
        var l = new List<Vector3>();
        int keep = 0;
        for (int k = 1; k < ids.Count; k++)
            if (k == ids.Count - 1 || !Clear(ids[keep], ids[k + 1])) { int i = ids[k].Y * Side + ids[k].X; l.Add(At(_now, i) with { Y = _now.Y[i] }); keep = k; }
        if (l.Count == 0) l.Add(b);
        return l;
    }

    /// <summary>Nothing in the way on the straight line between two cells (with the next cell over open too).</summary>
    bool Clear(Vector2I a, Vector2I b)
    {
        int n = Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y)) * 2;
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)Math.Max(1, n);
            int x = Mathf.RoundToInt(Mathf.Lerp(a.X, b.X, t)), z = Mathf.RoundToInt(Mathf.Lerp(a.Y, b.Y, t));
            if (!_now.Free[z * Side + x] || _now.Star.GetPointWeightScale(new Vector2I(x, z)) > 2f && i > 1 && i < n - 1) return false;
        }
        return true;
    }
}
