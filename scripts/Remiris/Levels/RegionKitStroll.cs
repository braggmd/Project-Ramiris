using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Levels;

/// <summary>12/30 people on the high streets. A schedule word ("street", "route", "errand") was one spot per district, so
/// everyone with that word stood in one knot and the roads the story walks were empty: a bot walked 1,300 m through the
/// city and nobody came nearer than 12 m. In the world home the people whose word is an outdoor walk are now spread along
/// their district's high street in pairs, and stroll it: walk a stretch, stand, walk on. The Ring's own walk
/// round the plaza. At night one pair of each trade is still out. The body cap and the street mood stay as they were.</summary>
public partial class RegionKit
{
    static readonly HashSet<string> StrollWords = new() { "street", "route", "errand", "patrol", "promenade", "road", "square" };
    public static float StrollPace = 0.8f, StrollWalk = 14f, StrollStand = 10f, StrollSide = 2.6f, StrollRing = 88f, StrollRingIn = 77f, StrollLateCrowd = 0.2f;   // PROTOTYPE [GUESS]
    float _strollT;
    readonly Dictionary<Npc, (List<Vector3> path, float len, float at, float side, float back, float phase)> _strolls = new();

    /// <summary>Where a strolling person is on their street now; null = their word is a place, or there is no street.</summary>
    Vector3? StrollTarget(Npc n)
    {
        if (!Heart || HeartStreetPaths.Count == 0 || !StrollWords.Contains(n.Word)) return null;
        if (!_strolls.TryGetValue(n, out var s)) _strolls[n] = s = StrollOf(n);
        if (s.path == null) return null;
        float t = _strollT + s.phase, beat = StrollWalk + StrollStand;
        float gone = (Mathf.Floor(t / beat) * StrollWalk + Mathf.Min(t % beat, StrollWalk)) * StrollPace;
        return Along(s.path, Mathf.PingPong(s.at + gone, s.len) - s.back, s.side);
    }

    (List<Vector3>, float, float, float, float, float) StrollOf(Npc n)
    {
        int i = TradeIndex(n), pair = i / 2;   // two by two, of one trade (so they keep the same hours): there is somebody to talk to
        float spot = (pair * 0.618034f + Hash(n.District + n.Job) % 97 / 97f) % 1f, side = pair % 2 == 0 ? StrollSide : -StrollSide;
        List<Vector3> path;
        if (n.District == "lumen_ring") path = RingWalk ??= RingRound();
        else if (!HeartStreetPaths.TryGetValue(n.District, out path)) return default;
        float len = LengthOf(path);
        if (path.Count < 2 || len < 10f) return default;
        return (path, len, spot * len, side, i % 2 * 1.4f, (pair * 7f + Hash(n.Job) % 11) % (StrollWalk + StrollStand));
    }

    /// <summary>The n-th of their trade in their district (0, 1 = the first pair).</summary>
    int TradeIndex(Npc n)
    {
        if (_trade.TryGetValue(n, out int i)) return i;
        foreach (var g in Npcs.GroupBy(m => (m.District, m.Job))) { int c = 0; foreach (var m in g) _trade[m] = c++; }
        return _trade.GetValueOrDefault(n);
    }
    readonly Dictionary<Npc, int> _trade = new();

    /// <summary>The first pair of every trade that sleeps at night is still out, on the way home: the story walks the
    /// streets at night, and nobody at all was in them. A storm sends these in too.</summary>
    bool OutLate(Npc n) => Heart && n.Word == "home" && World.CityClock.Part == World.DayPart.Night && TradeIndex(n) < 2 && HasStroll(n);
    bool HasStroll(Npc n) => n.District == "lumen_ring" || HeartStreetPaths.ContainsKey(n.District);

    /// <summary>The walk round the plaza, outside its terraces (tests).</summary>
    public List<Vector3> RingWalk { get; private set; }
    List<Vector3> RingRound()
    {
        var l = new List<Vector3>();
        // the Ring's landmark stands across it: the walk bows in between the building and the terraces there
        var mark = GetNodeOrNull<CsgBox3D>("Landmark_lumen_ring");
        for (int i = 0; i <= 48; i++)
        {
            float a = i * Mathf.Tau / 48f, r = StrollRing;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            if (mark != null)
            {
                float keep = new Vector2(mark.Size.X, mark.Size.Z).Length() * 0.5f + StrollSide + 1f;
                while (r > StrollRingIn && ((CityCentre + dir * r - mark.GlobalPosition) with { Y = 0f }).Length() < keep) r -= 1f;
            }
            l.Add(CityCentre + dir * r);
        }
        return l;
    }

    static float LengthOf(List<Vector3> path) { float l = 0f; for (int i = 1; i < path.Count; i++) l += path[i - 1].DistanceTo(path[i]); return l; }

    /// <summary>The point <paramref name="at"/> metres along a street, <paramref name="side"/> metres off its middle.</summary>
    static Vector3 Along(List<Vector3> path, float at, float side)
    {
        at = Mathf.Max(0f, at);
        for (int i = 1; i < path.Count; i++)
        {
            var leg = path[i] - path[i - 1]; float l = leg.Length();
            if (at > l && i + 1 < path.Count) { at -= l; continue; }
            var dir = leg / Mathf.Max(l, 0.01f);
            return path[i - 1] + dir * Mathf.Min(at, l) + dir.Cross(Vector3.Up).Normalized() * side;
        }
        return path[^1];
    }
}
