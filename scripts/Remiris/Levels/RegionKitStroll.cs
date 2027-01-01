using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Shared;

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

    /// <summary>1/1: the nearest person out walking with nothing between them and a spot, for a moment in the street (Story/StreetDirector.cs). Nobody on watch, behind a counter or frightened.</summary>
    public Npc WalkerNear(Vector3 at, float range)
    {
        Npc best = null; float near = range;
        foreach (var n in Npcs)
        {
            if (n.Body == null || n.Directed || n.Keeps != null || n.Errand != null || n.Word is "home" or "fleeing" || Panicking(n) || Shaken(n) || n.Job.Contains("guard") || n.Job == "noble") continue;
            float d = Flat(n.Pos - at); if (d < near && d > 2f && OpenLine(n.Pos, at)) { near = d; best = n; }
        }
        return best;
    }
    /// <summary>Nothing that stands still between two spots, at the height of a chest.</summary>
    public bool OpenLine(Vector3 a, Vector3 b)
    {
        a.Y = b.Y = CityCentre.Y + Constants.WorldFootRise + 1.1f; var q = PhysicsRayQueryParameters3D.Create(a, b, 1);
        if (P != null && IsInstanceValid(P)) q.Exclude = new Godot.Collections.Array<Rid> { P.GetRid() };
        return GetWorld3D().DirectSpaceState.IntersectRay(q) is var hit && (hit.Count == 0 || hit["collider"].AsGodotObject() is not StaticBody3D and not CsgShape3D);
    }
    /// <summary>Tests: where somebody's day sends them now.</summary>
    public static Vector3 Goal(RegionKit k, Npc n) => k.Target(n);
    /// <summary>A street moment moves somebody: which way they go and what they are doing.</summary>
    public static void Act(Npc n, Vector3 to, string word)
    {
        if (n.Body?.GetNodeOrNull<Node3D>(LookPath) is not { } look) return;
        if ((to with { Y = 0f }).LengthSquared() > 0.01f) look.GlobalRotation = new Vector3(0f, Mathf.Atan2(to.X, to.Z), 0f);
        Remiris.Art.LivingBodies.Play(look, word);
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

    /// <summary>12/30: whose street a point is on: the outer half of a high street belongs to the district it leads to (its own
    /// people walk it), the rest of the city to the nearest district's centre.</summary>
    public string StreetDistrictOf(Vector3 at)
    {
        foreach (var (id, path) in HeartStreetPaths)
        {
            if (!CityDistricts.ContainsKey(id)) continue;
            float gone = 0f, len = LengthOf(path);
            for (int i = 1; i < path.Count; i++)
            {
                var a = path[i - 1]; var b = path[i];
                var q = Geometry3D.GetClosestPointToSegment(at with { Y = a.Y }, a, b);
                if (Flat(q - at) < Constants.WorldStreetHalf + 3f && gone + a.DistanceTo(q) > len * 0.4f) return id;
                gone += a.DistanceTo(b);
            }
        }
        return CityDistrictOf(at);
    }

    /// <summary>12/30: the line the night watch walks in a district: its high street, or the walk round the plaza. Null = none.</summary>
    public List<Vector3> WatchPath(string district) => district == "lumen_ring" ? RingWalk ??= RingRound() : HeartStreetPaths.GetValueOrDefault(district);
    public static float PathLength(List<Vector3> path) => LengthOf(path);
    public static Vector3 PathPoint(List<Vector3> path, float at, float side = 0f) => Along(path, at, side);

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
