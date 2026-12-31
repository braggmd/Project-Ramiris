using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/30: the Draw labyrinth from its mouth to the Last Listener on the player's own feet and buttons. Only the Draw
    /// casts are handed in (at the pieces they are aimed at); the falls, the crawl, the winding and both stairs are a body's own.</summary>
    async Task DrawWalkTest()
    {
        if (!DrawKit.LookOn) return;
        var flags = StoryFlags.All.ToList(); var home = P.GlobalPosition; StoryFlags.ClearPrefix("power.draw"); StoryFlags.ClearPrefix("labyrinth.draw");
        bool talks = LevelBeats.Enabled; LevelBeats.Enabled = false;   // (the guide asks which way; nobody is here to answer her)
        var lv = Blockout.Build(_main, "draw", new Vector3(5200f, 400f, 5200f), P, spawnFoes: false); await Frames(4);
        var k = (DrawKit)lv.Kit; string at = "gate"; int respawns = lv.Respawns;
        Vector3 W(string room, float x, float y, float z) => lv.World(lv.Data.RoomById(room), new Vector3(x, y, z));
        P.TeleportTo(W("draw_gate", 0f, 0.1f, 1.2f), Mathf.Pi); P.ClearCrouch(); await Frames(6);
        async Task<bool> Go(string name, IEnumerable<(Vector3, string)> steps)
        {
            var w = new StepWalker(steps); bool ok = true;
            for (int i = 0; i < 60 * 60 && ok && !w.Done; i++) { ok = w.Tick(P, 1f / 60f); await Frames(1); if (name == "the stairs" && i % 6 == 0 && OS.GetCmdlineUserArgs().Contains("--draw-trace")) GD.Print($"[trace] {i} s={w.At} {(lv.ToLocal(P.GlobalPosition) - new Vector3(4f, -8f, 140f)).Snapped(0.01f)} v={P.Velocity.Snapped(0.1f)} f={P.IsOnFloor()}"); }
            w.Release(); at = $"{name}: {w.Where(P)} at={lv.ToLocal(P.GlobalPosition).Snapped(0.1f)}{(ok ? "" : " against " + Against(w))}"; return ok && w.Done;
        }
        string Against(StepWalker w)
        {   // what stands in the way, at three heights
            var to = ((w.Steps[w.At].At - P.GlobalPosition) with { Y = 0f }).Normalized(); var hits = new List<string>();
            foreach (float y in new[] { 0.1f, 0.5f, 0.9f, 1.4f, 1.7f }) if (P.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(P.GlobalPosition + Vector3.Up * y, P.GlobalPosition + Vector3.Up * y + to * 1.5f, 1, new Godot.Collections.Array<Rid> { P.GetRid() })) is { Count: > 0 } h) hits.Add($"{y}:{((Node)h["collider"].AsGodotObject()).GetPath().ToString().Split("/").TakeLast(2).Aggregate((a, b) => a + "/" + b)}@{lv.ToLocal(h["position"].AsVector3()).Snapped(0.1f)}");
            if (P.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(P.GlobalPosition + Vector3.Up * 0.3f, P.GlobalPosition + Vector3.Down * 6f, 1, new Godot.Collections.Array<Rid> { P.GetRid() })) is { Count: > 0 } g) hits.Add($"under:{((Node)g["collider"].AsGodotObject()).GetPath().ToString().Split("/")[^1]}@{lv.ToLocal(g["position"].AsVector3()).Snapped(0.1f)}");
            if (P.MoveAndCollide(to * 0.5f, true) is { } c) hits.Add($"body:{((Node)c.GetCollider()).GetPath().ToString().Split("/").TakeLast(2).Aggregate((a, b) => a + "/" + b)}@{lv.ToLocal(c.GetPosition()).Snapped(0.1f)} n={c.GetNormal().Snapped(0.1f)}");
            hits.Add($"locked={P.CutsceneLock} stones={k.StonesLifted} great={k.GreatStoneUp} vel={P.Velocity.Snapped(0.1f)} floor={P.IsOnFloor()}");
            return $"low={P.Movement.IsCrouching} " + string.Join(" ", hits);
        }
        async Task<bool> Until(string name, int frames, System.Func<bool> done) { for (int i = 0; i < frames && !done(); i++) await Frames(1); at = $"{name} at={lv.ToLocal(P.GlobalPosition).Snapped(0.1f)}"; return done(); }
        async Task<bool> Fall()
        {
            if (!await Until("the floor gives", 240, () => k.FloorGone)) return false;
            if (!await Until("falling", 300, () => lv.ToLocal(P.GlobalPosition).Y < -14f)) return false;
            k.Hit(Polarity.Gravitational, k.Pieces.First(p => p.Id == "r1_seam").At);
            return await Until("the seam", 120, () => k.FallState == DrawKit.Fall.OnSeam);
        }
        bool low = false;
        async Task<bool> Crawl()
        {
            var steps = new List<(Vector3, string)> { (W("draw_r1", 3f, -20f, 5.8f), ""), (W("draw_r1", 2.9f, -20f, 7.0f), "duck"), (W("draw_r1", 3f, -20f, 8.7f), "duck"), (W("draw_r1", 3.75f, -20f, 10.9f), "duck") };
            for (float z = 5f; z < 30f; z += 5f) steps.Add((W("draw_r2", 0f, 0f, z), "duck"));
            if (!await Go("crawl", steps)) return false;
            low = P.Movement.IsCrouching && P.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(P.GlobalPosition + Vector3.Up * 0.3f, P.GlobalPosition + Vector3.Up * 1.6f, 1, new Godot.Collections.Array<Rid> { P.GetRid() })).Count > 0;
            return await Go("fork", new[] { (W("draw_r2", 0f, 0f, 30.6f), "duck"), (W("draw_r3", 0f, 0f, 1f), "duck"), (W("draw_r3", 1.8f, 0f, 3.6f), ""), (W("draw_r3", 2.2f, 0f, 7f), ""), (W("draw_r3", 0.6f, 0f, 11f), ""), (W("draw_r4", 0f, 0f, 1.2f), ""), (W("draw_r4", 0f, 0f, 6f), "") });
        }
        async Task<bool> Hall()
        {
            foreach (var f in new[] { "east", "ceiling", "west", "far" })
            {
                k.Hit(Polarity.Gravitational, k.Pieces.First(p => p.Id == "r4_" + f).At);
                if (!await Until("the hall, " + f, 90, () => k.FaceName == f)) return false;
                await Frames(75);
            }
            return await Until("the way out of the hall", 60, () => lv.ToLocal(P.GlobalPosition).Y > -9f);
        }
        async Task<bool> Dark()
        {
            var steps = new List<(Vector3, string)> { (W("draw_r5", 0f, 0f, 0.6f), "") }; for (float z = 2f; z < 60f; z += 1.5f) steps.Add((W("draw_r5", DrawKit.SafeX(z), 0f, z), "via")); steps.Add((W("draw_r5", 0f, 0f, 60.4f), "")); steps.Add((W("draw_r6", 0f, 0f, 1.5f), ""));
            // once into a side drop first: a ladder's worth of time, never a death
            float hp = P.Health.Current; P.TeleportTo(W("draw_r5", DrawKit.Wind(15f) + 0.78f, 0.1f, 15f), 0f);
            if (!await Until("a side drop", 300, () => k.Drops == 1)) return false;
            await Frames(20); if (lv.ToLocal(P.GlobalPosition).Y < -8.5f || P.Health.Current < hp - 1f) return false;
            P.TeleportTo(W("draw_r5", 0f, 0.1f, 0.6f), Mathf.Pi); await Frames(5);
            return await Go("the dark", steps);
        }
        async Task<bool> Weight()
        {
            foreach (var pc in k.Pieces.Where(p => p.Kind == "liftable").ToList()) k.Hit(Polarity.Gravitational, pc.At);
            var big = k.Pieces.First(p => p.Id == "r6_big").At; for (int i = 0; i < 400 && !k.GreatStoneUp; i++) { if (i % 20 == 0) k.Hit(Polarity.Gravitational, big); await Frames(1); }
            if (!k.GreatStoneUp) { at = "the great stone"; return false; }
            var steps = new List<(Vector3, string)> { (W("draw_r6", -4f, 0f, 3.2f), "") }; for (int i = 0; i < 8; i++) steps.Add((W("draw_r6", -4f, (i + 1) * 0.75f, 5f + i * 1.1f), "climb"));
            steps.Add((W("draw_r6", -3.4f, 6.4f, 13.2f), "climb")); for (int i = 0; i < DrawKit.UpperSteps; i++) steps.Add((W("draw_r6", -2.1f + i * 1.15f, 6f + (i + 1) * 0.75f, 12.2f), "climb"));
            steps.Add((W("draw_r6", 5.6f, 12f, 14.6f), "")); steps.Add((W("draw_r6", 0f, 12f, 14.9f), "")); steps.Add((W("draw_r6", 0f, 12f, 17f), ""));
            var kp = lv.Data.Keeper; var to = lv.ToGlobal(kp.At); steps.Add((to + lv.GlobalBasis * new Vector3(0f, 0f, 1.5f), "")); steps.Add((to + lv.GlobalBasis * new Vector3(0f, 0f, 4.4f), ""));
            return await Go("the stairs", steps);
        }
        bool all = await Go("gate", new[] { (W("draw_gate", 0f, 0f, 5f), ""), (W("draw_gate", 0f, 0f, 9.4f), ""), (W("draw_r1", 0f, 0f, 3.4f), "") }) && await Fall() && await Crawl() && await Hall() && await Dark() && await Weight();
        int step = lv.Respawns - respawns;
        Check(all && low && step == 0, "levels (the Draw labyrinth's place): a body walks from the root gate to the Last Listener's seat with its own buttons: the floor gives, the seam catches, the crawl keeps it on its knees, the hall rolls, the Dark winds, a side drop costs a moment, and both halves of the stair reach the way out", $"all={all} low={low} respawns={step} {at}", "levels");
        var lone = k.Place?.FindChildren("*", "MeshInstance3D", true, false).Count ?? 0;
        Check(k.Place != null && lone is > 10 and < 130 && lv.GetNodeOrNull("DrawPlace") == null && k.PlaceTriangles < 260000, "levels (the Draw labyrinth's place): the whole place stays a small number of pieces", $"meshes={lone} triangles={k.PlaceTriangles}", "levels");
        LevelBeats.Enabled = talks; lv.QueueFree(); await Frames(3); P.ClearCrouch(); P.TeleportTo(home, 0f); StoryFlags.ClearPrefix("power.draw"); StoryFlags.ClearPrefix("labyrinth.draw"); foreach (var f in flags) StoryFlags.Set(f); await Frames(3);
    }
}
