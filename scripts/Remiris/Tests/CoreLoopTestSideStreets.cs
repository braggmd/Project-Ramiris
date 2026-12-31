using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Debugging;
using Remiris.Levels;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/31, tag "lanes": the city between its high streets. Every lane is open for a body its whole length, a bot walks some of
/// them with the player's own buttons (`--all-lanes`: every one), nothing stands on ground that is kept for something else, and
/// the squares follow their district.</summary>
public partial class CoreLoopTest
{
    async Task SideStreetTests()
    {
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityWorks.Reset(); CityClock.SkipTo(11f); WorldState.Set("act", 1);
        var at = new Vector3(-3000f, 300f, -3000f); var plaza = TestPlaza(at); await Frames(2); P.TeleportTo(at + Vector3.Up * 0.3f, 0f);
        WorldHome.Quiet = false; WorldHome.Build(plaza, P); await Frames(3); var k = WorldHome.Kit; var ss = k?.GetNodeOrNull<SideStreets>("SideStreets");
        var errs = SideStreets.Load(true);
        Check(ss != null && errs.Count == 0 && SideStreets.Houses.Count >= 300 && SideStreets.Lanes.Count >= 40, "lanes the side streets stand in the world city", $"{string.Join("; ", errs)} houses={SideStreets.Houses.Count}", "lanes");
        if (ss == null) { WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; return; }
        k.SetPhysicsProcess(false); k.FreezeFoes = true; await Frames(3);
        GD.Print($"[lanes] raised in {ss.BuiltMs} ms, {ss.Triangles} triangles");
        Check(ss.Triangles < 1_400_000, "lanes the new houses stay inside their triangles", $"{ss.Triangles}", "lanes");

        // 1. open for a body, and flat enough to run
        Vector3 W(Vector2 p) => ss.ToGlobal(new Vector3(p.X, 0f, p.Y)); var space = P.GetWorld3D().DirectSpaceState; var skip = new Godot.Collections.Array<Rid> { P.GetRid() };
        foreach (var n in GetTree().GetNodesInGroup("enemy").OfType<CollisionObject3D>()) skip.Add(n.GetRid());
        var body = new PhysicsShapeQueryParameters3D { Shape = new CapsuleShape3D { Radius = 0.8f, Height = 1.8f }, CollisionMask = 1, Exclude = skip }; var shut = new List<string>(); float metres = 0f;
        float? Floor(Vector3 p) => space.IntersectRay(new PhysicsRayQueryParameters3D { From = p + Vector3.Up * 3f, To = p + Vector3.Down * 3f, CollisionMask = 1, Exclude = skip }) is { Count: > 0 } h ? h["position"].AsVector3().Y : null;
        bool Middle(Vector2 p) => SideStreets.Squares.Any(q => new Vector2(q.X, q.Z).DistanceTo(p) < 4.5f);
        foreach (var l in SideStreets.Lanes)
        {
            float? last = null;
            for (int i = 0; i + 1 < l.Points.Count; i++)
            {
                float len = l.Points[i].DistanceTo(l.Points[i + 1]); metres += len;
                for (float s = 0f; s < len; s += 1f)
                {
                    var p = l.Points[i].Lerp(l.Points[i + 1], s / len); if (Middle(p)) { last = null; continue; }
                    var w = W(p); var y = Floor(w); body.Transform = new Transform3D(Basis.Identity, (y is { } f ? w with { Y = f } : w) + Vector3.Up * 1.15f); var hit = space.IntersectShape(body, 1);
                    if (y == null || hit.Count > 0 || last is { } b && Mathf.Abs(b - y.Value) > 0.5f) shut.Add($"{l.Id}@{p.Snapped(Vector2.One)}:{(hit.Count > 0 ? ((Node)hit[0]["collider"]).GetPath().ToString().Split('/')[^1] : "floor " + y)}");
                    last = y;
                }
            }
        }
        Check(shut.Count == 0, $"lanes all {SideStreets.Lanes.Count} lanes are open their whole length ({metres:0} m)", $"shut={shut.Count} {string.Join(" ", shut.Take(14))}", "lanes");

        // 2. nothing on kept ground
        var on = new List<string>(); Vector2 L(Vector3 g) { var q = ss.ToLocal(g); return new(q.X, q.Z); }
        void Free(string what, Vector3 g, float room) { var q = L(g); if (SideStreets.Taken(q.X, q.Y, room)) on.Add($"{what}@{q.Snapped(Vector2.One)}"); }
        foreach (var s in k.Spots) Free("spot " + s.Id, s.At, 0.6f);
        foreach (var n in k.Npcs) Free("npc " + n.Id, n.Pos, 0.3f);
        foreach (var b in k.CityBlocks) { float half = b.Data.Length * 0.5f; for (float x = -half; x <= half; x += 4f) Free(b.Data.Id, b.ToGlobal(new Vector3(x, 0f, 0f)), 3f); foreach (var p in b.People) Free(p.Def.Id, p.Lost, 0.3f); }
        foreach (var (_, pts) in k.HeartStreetPaths) for (int i = 0; i + 1 < pts.Count; i++) for (float s = 0f; s <= 1f; s += 0.1f) Free("high street", pts[i].Lerp(pts[i + 1], s), 3f);
        foreach (var (kat, r) in StreetDangers.KeepOut) Free("kept ground", k.CityCentre + kat, Mathf.Min(r, 6f));
        Check(on.Count == 0, "lanes no new house or yard stands on ground that something else needs", $"{on.Count}: {string.Join(" ", on.Take(12))}", "lanes");

        // 3. on foot
        var walk = OS.GetCmdlineUserArgs().Contains("--all-lanes") ? SideStreets.Lanes : SideStreets.Lanes.OrderByDescending(l => l.Points.Count).Where((_, i) => i % 11 == 0).Take(5).Concat(SideStreets.Lanes.Where(l => l.Id.StartsWith("ring_wells"))).Distinct().ToList(); var bad = new List<string>(); float took = 0f; int respawns = WorldHome.Level.Respawns;
        foreach (var l in walk)
        {
            var steps = new List<(Vector3, string)>();
            for (int i = 0; i < l.Points.Count; i++)
            {
                var p = l.Points[i]; if (Middle(p)) p = p.MoveToward(l.Points[i == 0 ? 1 : i - 1], 5f);
                var w = W(p); steps.Add((w with { Y = Floor(w) ?? w.Y }, ""));
            }
            P.TeleportTo(steps[0].Item1 + Vector3.Up * 0.1f, 0f); P.ClearCrouch(); P.Health.Heal(999f); await Frames(4);
            var sw = new StepWalker(steps) { High = 1.2f }; bool ok = true; for (int i = 0; i < 60 * 90 && ok && !sw.Done; i++) { ok = sw.Tick(P, 1f / 60f); await Frames(1); }
            sw.Release(); took += sw.Seconds; if (!ok || !sw.Done) bad.Add($"{l.Id}: {sw.Where(P)} at {L(P.GlobalPosition).Snapped(Vector2.One)}");
        }
        Check(bad.Count == 0 && WorldHome.Level.Respawns == respawns, $"lanes a bot walks {walk.Count} of them end to end with the player's buttons", $"bad={bad.Count} {string.Join("; ", bad.Take(8))} seconds={took:0} respawns={WorldHome.Level.Respawns - respawns}", "lanes");

        // 4. a yard is open at its gate and shut at its wall
        var yb = new List<string>();
        foreach (var y in SideStreets.Yards)
        {
            float a = Mathf.DegToRad(y.Yaw); var f = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); var c = new Vector3(y.X, 0f, y.Z);
            for (float d = -0.8f; d <= 1.6f; d += 0.8f) { var w = ss.ToGlobal(c + f * (y.D * 0.5f + d)); body.Transform = new Transform3D(Basis.Identity, w with { Y = (Floor(w) ?? w.Y) + 1.15f }); var hit = space.IntersectShape(body, 1); if (hit.Count > 0) { yb.Add($"{y.Kind}@{y.X:0},{y.Z:0}:{((Node)hit[0]["collider"]).Name}"); break; } }
        }
        Check(yb.Count == 0, $"lanes all {SideStreets.Yards.Count} yards can be entered through their gates", $"{yb.Count}: {string.Join(" ", yb.Take(10))}", "lanes");

        // 5. a square grows with its district
        var warren = SideStreets.Squares.First(q => q.District == "warrenrow"); int s0 = ss.StageOf(warren.Id);
        foreach (var b in CityWorks.Blocks.Where(b => b.District == "warrenrow")) RegionKit.Demo(b, b.Plots.Count);
        CityWorks.Dawn(); int want = CityWorks.DistrictStage("warrenrow"); for (int i = 0; i < SideStreets.Squares.Count + 2; i++) ss._Process(1.1);
        Check(s0 == 0 && want == 3 && ss.StageOf(warren.Id) == 3 && ss.GetNodeOrNull("SquareLook_" + warren.Id)?.GetNodeOrNull("SquareLamp") != null, "lanes a small square lights up and fills as its district's people come home", $"before={s0} district={want} square={ss.StageOf(warren.Id)}", "lanes");

        CityWorks.Reset(); StoryFlags.Clear(); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; await Frames(3);
    }
}
