using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Levels;
using Remiris.Player;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>1/1: can anybody get shut in on a rebuilt or ruined block? Moves the player's own body (its real shape, against the live physics) from the street to every half metre
/// of a block it can walk, jump or climb to, and then asks of each spot whether the same body gets out to the street again.
///   godot --headless --path . --fixed-fps 60 -- --chapter=1.3 --city-traps=FILE   (--chapter=2 --block-demo=9 for the rebuilt city)</summary>
public static class CityTraps
{
    const float Cell = 0.5f, Hop = 1.1f, Climb = 1.6f, Fall = 8f, Skin = 0.03f, Round = 7f;   // PROTOTYPE (test tooling): lower than a jump and a mantle reach
    static float _t; static bool _done;

    public static void Tick(SceneTree tree, float dt)
    {
        if (_done || OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--city-traps=")) is not { } arg || !WorldHome.Open || WorldHome.Kit is not { } kit || tree.GetFirstNodeInGroup("player") is not PlayerController p) return;
        if ((_t += dt) < 8f) return;
        _done = true; var lines = new List<string>(); int all = 0;
        foreach (var n in tree.Root.FindChildren("*", "PhysicsBody3D", true, false)) if (n != p && n is PhysicsBody3D o && n is not StaticBody3D) p.AddCollisionExceptionWith(o);   // people and foes step aside
        foreach (var b in tree.Root.FindChildren("*", "", true, false).OfType<DistrictBlock>())
        {
            var (walked, shut, hops) = Block(p, b); all += shut.Count;
            lines.Add($"{b.Data.Id}: {walked} spots, {shut.Count} with no way out, {hops} that need a jump or a climb to leave");
            foreach (var s in shut.Take(12)) lines.Add($"  shut in at {s:0.0}");
        }
        lines.Add($"ALL: {all} with no way out"); foreach (var l in lines) GD.Print("[traps] " + l);
        System.IO.File.WriteAllLines(arg["--city-traps=".Length..], lines); tree.Quit();
    }

    static (int walked, List<Vector3> shut, int hops) Block(PlayerController p, DistrictBlock b)
    {
        float hx = b.Data.Length * 0.5f + Round, hz = b.Data.Width * 0.5f + Round; var turn = p.GlobalBasis;
        bool Moves(ref Vector3 at, Vector3 by, bool part)
        {
            var hit = new KinematicCollision3D();
            if (!p.TestMove(new Transform3D(turn, at), by, hit, Skin)) { at += by; return true; }
            if (!part) return false;
            at += hit.GetTravel(); return true;
        }
        Vector3? Step(Vector3 at, Vector3 by, float lift)
        {
            var q = at; if (!Moves(ref q, Vector3.Up * lift, true) || q.Y - at.Y < lift - 0.15f) return null;
            if (!Moves(ref q, by, false)) return null;
            var from = q; Moves(ref q, Vector3.Down * (lift + Fall), true);
            return from.Y - q.Y > lift + Fall - 0.1f ? null : q;
        }
        (int, int, int) Key(Vector3 at) { var l = b.ToLocal(at); return (Mathf.RoundToInt(l.X / Cell), Mathf.RoundToInt(l.Z / Cell), Mathf.RoundToInt(l.Y * 2f)); }
        bool Out(Vector3 l) => Mathf.Abs(l.X) > hx - 1f || Mathf.Abs(l.Z) > hz - 1f;
        var spots = new Dictionary<(int, int, int), Vector3>(); var back = new Dictionary<(int, int, int), List<((int, int, int) from, bool flat)>>(); var open = new Queue<(int, int, int)>();
        var start = b.ToGlobal(new Vector3(-b.Data.Length * 0.5f - 3f, 1.2f, 0f)); Moves(ref start, Vector3.Down * 3f, true); spots[Key(start)] = start; open.Enqueue(Key(start));
        while (open.TryDequeue(out var k))
        {
            var at = spots[k]; if (Out(b.ToLocal(at))) continue;
            for (int d = 0; d < 8; d++)
            {
                var by = b.GlobalBasis.Orthonormalized() * (new Vector3(1f, 0f, 0f).Rotated(Vector3.Up, d * Mathf.Pi / 4f) * Cell * (d % 2 == 0 ? 1f : 1.414f));
                foreach (float lift in new[] { 0.3f, Hop, Climb })
                {
                    if (Step(at, by, lift) is not { } to) continue;
                    var n = Key(to); if (n == k) break;
                    if (spots.TryAdd(n, to)) open.Enqueue(n);
                    if (!back.TryGetValue(n, out var l)) back[n] = l = new(); l.Add((k, lift < 0.5f)); break;
                }
            }
        }
        HashSet<(int, int, int)> Home(bool flat)
        {
            var home = spots.Where(s => Out(b.ToLocal(s.Value))).Select(s => s.Key).ToHashSet(); var todo = new Queue<(int, int, int)>(home);
            while (todo.TryDequeue(out var k)) if (back.TryGetValue(k, out var l)) foreach (var (f, even) in l) if ((even || !flat) && home.Add(f)) todo.Enqueue(f);
            return home;
        }
        if (OS.GetCmdlineUserArgs().Contains("--traps-map"))
            for (int z = -(int)(hz / Cell); z <= hz / Cell; z += 2) GD.Print("[map] " + string.Concat(Enumerable.Range(-(int)(hx / Cell), (int)(2 * hx / Cell)).Select(x => { var h = spots.Keys.Where(k => k.Item1 == x && k.Item2 == z).Select(k => k.Item3).ToList(); return h.Count == 0 ? '#' : h.Min() <= 1 ? '.' : (char)('0' + Mathf.Min(9, h.Min())); })));
        var home = Home(false); var walk = Home(true);
        return (spots.Count, spots.Where(s => !home.Contains(s.Key)).Select(s => b.ToLocal(s.Value)).ToList(), spots.Keys.Count(k => home.Contains(k) && !walk.Contains(k)));
    }
}
