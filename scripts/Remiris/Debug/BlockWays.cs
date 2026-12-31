using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Levels;
using Remiris.Story;

namespace Remiris.Debugging;

/// <summary>[DRAFT - Claude] 12/31. Finds the way on foot from both ends of every rebuilt block to the nearest small square of its district and
/// writes data/world/block_ways.json. Run it again when a block, a lane or a high street moves:
///   godot --headless --path . --fixed-fps 60 -- --chapter=2 --block-demo=9 --block-ways=FILE</summary>
public static class BlockWays
{
    static float _t;
    public static void Tick(SceneTree tree, float dt)
    {
        string path = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--block-ways="))?["--block-ways=".Length..];
        if (path == null || !WorldHome.Open || WorldHome.Kit is not { Lanes: { } ss } kit || (_t += dt) < 6f) return;
        var all = new Dictionary<string, object>();
        foreach (var b in kit.CityBlocks)
        {
            (string square, List<Vector2> way, float len, int end) best = ("", null, 1e9f, 0);
            foreach (int end in new[] { -1, 1 })
            {
                var from = ss.ToLocal(b.EndAt(end)); var (sq, way) = Find(ss, new(from.X, from.Z), b.Data.District); if (way == null) continue;
                float len = 0f; for (int i = 0; i + 1 < way.Count; i++) len += way[i].DistanceTo(way[i + 1]); if (len < best.len) best = (sq, way, len, end);
            }
            GD.Print($"BLOCK WAYS: {b.Data.Id} end {best.end} to {best.square}, {best.len:0} m, {best.way?.Count} points");
            if (best.way != null) for (int i = 0; i + 1 < best.way.Count; i++)
                {   // how level the ground is on the way
                    var hs = new List<string>(); int n = Mathf.CeilToInt(best.way[i].DistanceTo(best.way[i + 1]) / 3f);
                    for (int j = 0; j <= n; j++) { var v = best.way[i].Lerp(best.way[i + 1], j / (float)n); var hit = ss.GetWorld3D().DirectSpaceState.IntersectRay(new PhysicsRayQueryParameters3D { From = ss.ToGlobal(new Vector3(v.X, 1.4f, v.Y)), To = ss.ToGlobal(new Vector3(v.X, -2f, v.Y)), CollisionMask = 1 }); hs.Add(hit.Count > 0 ? ss.ToLocal(hit["position"].AsVector3()).Y.ToString("0.00") : "none"); }
                    GD.Print($"  leg {i}: {string.Join(" ", hs)}");
                }
            if (best.way != null) all[b.Data.Id] = new { end = best.end, square = best.square, way = best.way.Select(p => new[] { Mathf.Round(p.X * 10f) / 10f, Mathf.Round(p.Y * 10f) / 10f }).ToArray() };
        }
        using (var f = FileAccess.Open(path, FileAccess.ModeFlags.Write)) f.StoreString(JsonSerializer.Serialize(new { status = "DRAFT - Claude 12/31. The way on foot from each rebuilt block to its district's nearest small square, in city metres. Made by --block-ways (Debug/BlockWays.cs).", ways = all }, new JsonSerializerOptions { WriteIndented = false }).Replace("},\"", "},\n\"") + "\n");
        tree.Quit();
    }

    static (string, List<Vector2>) Find(SideStreets ss, Vector2 from, string district)
    {
        var goals = SideStreets.Squares.Where(q => q.District == district).ToList(); var seen = new Dictionary<Vector2I, float>();
        bool Shut(Vector2 p, float r) => Campaign.StreetBlocked(ss.ToGlobal(new Vector3(p.X, 0.3f, p.Y)), r);
        float Cost(Vector2I c) { if (seen.TryGetValue(c, out float k)) return k; var p = from + (Vector2)c; return seen[c] = Shut(p, 0.5f) ? -1f : Shut(p, 1.1f) ? 2.2f : 1f; }
        var far = new Dictionary<Vector2I, float> { [Vector2I.Zero] = 0f }; var back = new Dictionary<Vector2I, Vector2I>(); var open = new PriorityQueue<Vector2I, float>(); open.Enqueue(Vector2I.Zero, 0f); var done = new HashSet<Vector2I>();
        float Left(Vector2 p) => goals.Min(q => p.DistanceTo(new(q.X, q.Z))) - SideStreets.SquareR;
        while (open.TryDequeue(out var c, out _))
        {
            if (!done.Add(c)) continue; if (done.Count > 160000) return ("", null); var at = from + (Vector2)c;
            if (Left(at) < 0f)
            {
                var raw = new List<Vector2> { at }; for (var u = c; back.TryGetValue(u, out var v); u = v) raw.Add(from + (Vector2)v); raw.Reverse();
                var way = new List<Vector2> { raw[0] }; int i = 0;   // only the corners stay
                while (i < raw.Count - 1) { int j = Mathf.Min(raw.Count - 1, i + 40); while (j > i + 1 && !Clear(raw[i], raw[j])) j--; way.Add(raw[j]); i = j; }
                return (goals.MinBy(q => at.DistanceTo(new(q.X, q.Z))).Id, way);
            }
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && z == 0) continue; var n = c + new Vector2I(x, z); if (done.Contains(n)) continue; float k = Cost(n); if (k < 0f) continue;
                    float d = far[c] + k * (x != 0 && z != 0 ? 1.4142f : 1f); if (d < far.GetValueOrDefault(n, 1e9f)) { far[n] = d; back[n] = c; open.Enqueue(n, d + Mathf.Max(0f, Left(from + (Vector2)n))); }
                }
        }
        return ("", null);
        bool Clear(Vector2 a, Vector2 b) { int n = Mathf.CeilToInt(a.DistanceTo(b) / 0.4f); for (int i = 0; i <= n; i++) if (Shut(a.Lerp(b, i / (float)n), 0.6f)) return false; return true; }
    }
}
