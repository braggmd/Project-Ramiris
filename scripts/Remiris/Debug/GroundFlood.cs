using System.Collections.Generic;
using Godot;

namespace Remiris.Debugging;

/// <summary>12/31: pours over a level at one height and tells what a body could get to there: every cell a slim body fits in, joined to
/// the next with nothing between. Go on pouring after a door opens. For open levels, where one way round a puzzle is enough to
/// make it pointless, and where a finder of ways only ever shows the ways it looked for.</summary>
public sealed class GroundFlood
{
    public readonly float Cell, High; public readonly Rect2 Within;
    /// <summary>It ran out over the edge of the place.</summary>
    public bool Spilled { get; private set; }
    public Vector2 SpilledAt { get; private set; }
    public int Count => _wet.Count;
    readonly Node3D _level; readonly PhysicsDirectSpaceState3D _space; readonly PhysicsShapeQueryParameters3D _body; readonly PhysicsRayQueryParameters3D _ray;
    readonly HashSet<(int, int)> _wet = new(); HashSet<(int, int)> _edge = new();

    /// <param name="skip">bodies that do not count (the player, foes)</param>
    public GroundFlood(Node3D level, Rect2 within, float high, float cell, Godot.Collections.Array<Rid> skip)
    {
        _level = level; Within = within; High = high; Cell = cell; _space = level.GetWorld3D().DirectSpaceState;
        _body = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.3f }, CollisionMask = 1, Exclude = skip }; _ray = new PhysicsRayQueryParameters3D { CollisionMask = 1, Exclude = skip, HitFromInside = true };
    }
    Vector3 At((int x, int z) c) => _level.ToGlobal(new Vector3(c.x * Cell, High, c.z * Cell));
    (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.X / Cell), Mathf.RoundToInt(p.Y / Cell));
    public bool Reached(Vector2 p) { var (x, z) = Key(p); for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) if (_wet.Contains((x + i, z + j))) return true; return false; }
    bool Fits((int, int) c) { _body.Transform = new Transform3D(Basis.Identity, At(c)); return _space.IntersectShape(_body, 1).Count == 0; }
    bool Clear((int, int) a, (int, int) b) { _ray.From = At(a); _ray.To = At(b); return _space.IntersectRay(_ray).Count == 0; }

    /// <summary>From a place (level frame, x and z), or on from where it stood dammed.</summary>
    public void Pour(Vector2? from = null)
    {
        var open = new Queue<(int, int)>(); if (from is { } f) { _wet.Add(Key(f)); open.Enqueue(Key(f)); }
        foreach (var e in _edge) open.Enqueue(e); _edge = new();
        while (open.TryDequeue(out var c))
        {
            bool dam = false; foreach (var (i, j) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
            {
                var n = (c.Item1 + i, c.Item2 + j); if (_wet.Contains(n)) continue; var p = new Vector2(n.Item1 * Cell, n.Item2 * Cell);
                if (!Within.HasPoint(p)) { Spilled = true; SpilledAt = p; continue; }
                if (!Fits(n) || !Clear(c, n)) { dam = true; continue; }
                _wet.Add(n); open.Enqueue(n);
            }
            if (dam) _edge.Add(c);
        }
    }
}
