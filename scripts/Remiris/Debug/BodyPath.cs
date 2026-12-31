using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Debugging;

/// <summary>12/31: finds a way a player's body can take through a level as it stands right now: walks, steps up to what a jump and a
/// mantle reach, jumps a gap to a ledge a running jump reaches, drops off an edge, and never goes where a standing body does not fit. It asks the live
/// physics, so a shut door, a leftover wall or a stair that stops short is simply no way. The steps go to a StepWalker, which walks
/// them with the player's own buttons. Used by the labyrinth walks.</summary>
public sealed class BodyPath
{
    public const float Cell = 0.5f, StepUp = 0.6f, Lip = 0.1f, ClimbUp = 1.6f, DropMost = 16f, LeapFar = 3.4f, LeapUp = 2.1f, Radius = 0.4f, Slim = 0.32f, Tall = 1.7f;   // PROTOTYPE (test tooling)
    public readonly List<(Vector3 At, string Act)> Steps = new();
    public bool Found { get; private set; }
    /// <summary>The nearest it got, when there is no way.</summary>
    public Vector3 Nearest { get; private set; }
    public int Looked { get; private set; }
    /// <summary>Which half-cell shift found it, 0 = the grid as it stands on the body.</summary>
    public int Shifted { get; private set; }

    readonly PhysicsDirectSpaceState3D _space;
    readonly Godot.Collections.Array<Rid> _skip;
    readonly PhysicsShapeQueryParameters3D _body;
    readonly PhysicsRayQueryParameters3D _ray;
    readonly System.Func<Vector3, bool> _avoid; readonly bool _leaps;

    BodyPath(Node3D world, IEnumerable<Rid> skip, System.Func<Vector3, bool> avoid, bool leaps)
    {
        _space = world.GetWorld3D().DirectSpaceState; _skip = new(skip); _avoid = avoid; _leaps = leaps;
        _body = new PhysicsShapeQueryParameters3D { Shape = new CapsuleShape3D { Radius = leaps ? Slim : Radius, Height = Tall }, CollisionMask = 1, Exclude = _skip };
        _ray = new PhysicsRayQueryParameters3D { CollisionMask = 1, Exclude = _skip };
    }

    /// <summary>The way from one place to another, or the nearest it can get.</summary>
    public static BodyPath Find(Node3D world, Vector3 from, Vector3 to, IEnumerable<Rid> skip, int most = 60000, System.Func<Vector3, bool> avoid = null, bool leaps = false)
    {
        var p = new BodyPath(world, skip, avoid, leaps); p.Search(from, to, most);
        // The grid is counted from the body, so a lip between two cells can shut a way that stands open: look again from half a cell over
        for (int i = 1; i < 4 && !p.Found; i++)
        {
            var o = from + new Vector3((i & 1) * Cell * 0.5f, 0f, (i >> 1) * Cell * 0.5f);
            var q = new BodyPath(world, skip, avoid, leaps); if (!q.Fits(o) || !q.Clear(from, o)) continue;
            q.Search(o, to, most); if (!q.Found) continue;
            q.Steps.Insert(0, (o, "")); q.Shifted = i; return q;
        }
        return p;
    }

    bool Fits(Vector3 feet)
    {
        _body.Transform = new Transform3D(Basis.Identity, feet + Vector3.Up * (Tall * 0.5f + 0.17f));
        return _space.IntersectShape(_body, 1).Count == 0;
    }
    float? Floor(float x, float z, float top, float bottom)
    {
        _ray.From = new Vector3(x, top, z); _ray.To = new Vector3(x, bottom, z);
        return _space.IntersectRay(_ray) is { Count: > 0 } h && h["normal"].AsVector3().Y > 0.6f ? h["position"].AsVector3().Y : null;
    }

    (int, int, int) Key(Vector3 v) => (Mathf.RoundToInt((v.X - _from.X) / Cell), Mathf.RoundToInt(v.Y / 0.5f), Mathf.RoundToInt((v.Z - _from.Z) / Cell));   // counted from the start, or a body standing between two cells loses one

    void Search(Vector3 from, Vector3 to, int most)
    {
        var open = new PriorityQueue<Vector3, float>(); var cost = new Dictionary<(int, int, int), float>(); var came = new Dictionary<(int, int, int), (Vector3 At, string Act)>();
        // the grid starts at the body, so the first step is where it stands
        if (Floor(from.X, from.Z, from.Y + 0.6f, from.Y - 3f) is { } y0) from.Y = y0;
        _from = from; open.Enqueue(from, 0f); cost[Key(from)] = 0f; Nearest = from; float best = from.DistanceTo(to); Vector3 end = from;
        while (open.TryDequeue(out var at, out _) && Looked++ < most)
        {
            float left = at.DistanceTo(to);
            if (left < best) { best = left; Nearest = at; }
            if (((to - at) with { Y = 0f }).Length() <= Cell * 0.75f && Mathf.Abs(to.Y - at.Y) < 1.2f) { Found = true; end = at; break; }
            float g = cost[Key(at)];
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
            {
                if (i == 0 && j == 0) continue;
                float x = at.X + i * Cell, z = at.Z + j * Cell, run = Cell * (i != 0 && j != 0 ? 1.4142f : 1f);
                if (Floor(x, z, at.Y + StepUp + 0.05f, at.Y - DropMost) is { } low && Try(new Vector3(x, low, z), low < at.Y - 1f ? 2f : 0f, "")) continue;
                if (Floor(x, z, at.Y + ClimbUp, at.Y + Lip) is { } up) Try(new Vector3(x, up, z), 3f, "climb");
                bool Try(Vector3 n, float extra, string act)
                {
                    if (!Fits(n)) return false;
                    if (i != 0 && j != 0 && !Fits(((n + at) * 0.5f) with { Y = Mathf.Max(n.Y, at.Y) })) return false;   // not through the corner of a wall
                    if (!Clear(at, n)) return false;
                    if (act == "" && Mathf.Abs(n.Y - at.Y) > 0.06f && !Sloped(at, n))
                    {   // a slope is walked; a kerb is a small step up at best, and the way round is better
                        if (n.Y > at.Y + Lip) return false;
                        extra += 1.5f;
                    }
                    if (_avoid?.Invoke(n) == true) return true;
                    if (act == "climb" && !Fits(at + Vector3.Up * (n.Y - at.Y))) return false;   // room to jump from
                    if (n.Y < at.Y - 1f && !Fits(n with { Y = at.Y })) return false;
                    var k = Key(n); float c = g + run + Mathf.Abs(n.Y - at.Y) * 0.5f + extra + Brink(k, n);
                    if (cost.TryGetValue(k, out var was) && was <= c + 0.01f) return true;
                    cost[k] = c; came[k] = (at, act); open.Enqueue(n, c + n.DistanceTo(to) * 1.3f); return true;
                }
            }
            if (_leaps && Fits(at + Vector3.Up * LeapUp * 0.6f)) Leaps(at, g, to, open, cost, came);
        }
        if (!Found) return;
        var way = new List<(Vector3 At, string Act)>(); var w = end; int guard = 0;
        while (came.TryGetValue(Key(w), out var b) && guard++ < 20000) { way.Add((w, b.Act)); w = b.At; if (w.DistanceTo(from) < 0.01f) break; }
        way.Reverse(); Thin(way); Steps.Add((to, ""));
    }

    /// <summary>Running jumps from here: onto anything higher or across a gap that a body lands on standing.</summary>
    void Leaps(Vector3 at, float g, Vector3 to, PriorityQueue<Vector3, float> open, Dictionary<(int, int, int), float> cost, Dictionary<(int, int, int), (Vector3 At, string Act)> came)
    {
        for (int a = 0; a < 16; a++)
        {
            var dir = Vector3.Forward.Rotated(Vector3.Up, a * Mathf.Tau / 16f);
            for (float r = 1f; r <= LeapFar; r += Cell)
            {
                var n = at + dir * r;
                if (Floor(n.X, n.Z, at.Y + LeapUp, at.Y - 1.5f) is not { } y) continue;
                if (y < at.Y + StepUp && Floor((at + dir * r * 0.5f).X, (at + dir * r * 0.5f).Z, at.Y + 0.4f, at.Y - 1f) != null) continue;   // plain walking ground
                n.Y = y; if (!Fits(n)) continue;
                float peak = Mathf.Max(at.Y, n.Y) + 0.35f;
                if (!Fits(at with { Y = peak }) || !Clear(at with { Y = peak }, n with { Y = peak })) continue;
                var k = Key(n); float c = g + r + 4f + Mathf.Abs(y - at.Y);
                if (cost.TryGetValue(k, out var was) && was <= c + 0.01f) continue;
                cost[k] = c; came[k] = (at, "leap"); open.Enqueue(n, c + n.DistanceTo(to) * 1.3f);
            }
        }
    }
    /// <summary>The ground between two cells climbs little by little.</summary>
    bool Sloped(Vector3 a, Vector3 b)
    {
        float was = a.Y;
        for (int q = 1; q <= 4; q++)
        {
            var p = a.Lerp(b, q / 4f); float y = q == 4 ? b.Y : Floor(p.X, p.Z, Mathf.Max(a.Y, b.Y) + 0.1f, Mathf.Min(a.Y, b.Y) - 0.3f) ?? -1e9f;
            if (Mathf.Abs(y - was) > 0.14f) return false; was = y;
        }
        return true;
    }
    /// <summary>The middle of a path is better than its edge: what a place costs for each side with a drop beside it.</summary>
    float Brink((int, int, int) k, Vector3 n)
    {
        if (_brink.TryGetValue(k, out var c)) return c;
        foreach (var o in new[] { Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Back }) if (Floor(n.X + o.X * 0.55f, n.Z + o.Z * 0.55f, n.Y + 0.7f, n.Y - 0.7f) == null && Fits(n + o * 0.55f)) c += 0.6f;
        return _brink[k] = c;
    }
    readonly Dictionary<(int, int, int), float> _brink = new(); Vector3 _from;
    /// <summary>Nothing between two standing places, from either side of it.</summary>
    bool Clear(Vector3 a, Vector3 b)
    {
        float y = Mathf.Max(a.Y, b.Y) + 0.7f; _ray.From = a with { Y = y }; _ray.To = b with { Y = y }; if (_space.IntersectRay(_ray).Count > 0) return false;
        (_ray.From, _ray.To) = (_ray.To, _ray.From); return _space.IntersectRay(_ray).Count == 0;
    }

    /// <summary>Straight stretches become one step; every climb, and the spot before it, stays.</summary>
    void Thin(List<(Vector3 At, string Act)> way)
    {
        // each stretch is measured from where the one before it ended, so a corner is never cut
        var from = _from; int i = 0;
        while (i < way.Count)
        {
            int j = i;
            if (way[i].Act == "")
                while (j + 1 < way.Count && way[j + 1].Act == "" && j + 1 - i < 24 && Enumerable.Range(i, j + 1 - i).All(k => Off(from, way[j + 1].At, way[k].At) < 0.12f)) j++;
            Steps.Add(way[j]); from = way[j].At; i = j + 1;
        }
    }
    /// <summary>What stands round the nearest place it reached, on the side the goal is.</summary>
    public string Why(Vector3 to)
    {
        var dir = ((to - Nearest) with { Y = 0f }).Normalized(); var said = new List<string>();
        foreach (float turn in new[] { 0f, -0.8f, 0.8f })
        {
            _body.Transform = new Transform3D(Basis.Identity, Nearest + dir.Rotated(Vector3.Up, turn) * Cell + Vector3.Up * (Tall * 0.5f + 0.17f));
            foreach (var h in _space.IntersectShape(_body, 4)) if (h["collider"].AsGodotObject() is Node n && string.Join("/", n.GetPath().ToString().Split('/').TakeLast(3)) is var s && !said.Contains(s)) said.Add(s);
        }
        var f = Nearest + dir * Cell;
        _ray.From = Nearest + Vector3.Up * 0.7f; _ray.To = f + Vector3.Up * 0.7f; if (_space.IntersectRay(_ray) is { Count: > 0 } r && r["collider"].AsGodotObject() is Node rn) said.Add("line cut by " + rn.GetPath());
        (_ray.From, _ray.To) = (_ray.To, _ray.From); if (_space.IntersectRay(_ray) is { Count: > 0 } r2 && r2["collider"].AsGodotObject() is Node rn2) said.Add("line back cut by " + rn2.GetPath());
        return (said.Count > 0 ? string.Join(" ", said) : "nothing in the way") + $", floor ahead {(Floor(f.X, f.Z, Nearest.Y + 3f, Nearest.Y - 30f) is { } y ? (y - Nearest.Y).ToString("0.0") : "none")}";
    }
    static float Off(Vector3 a, Vector3 b, Vector3 p) { var s = b - a; float t = s.LengthSquared() < 0.001f ? 0f : Mathf.Clamp((p - a).Dot(s) / s.LengthSquared(), 0f, 1f); return p.DistanceTo(a + s * t); }
}
