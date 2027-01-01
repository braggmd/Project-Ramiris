using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/31, tag "fields": the ground between the blocks is used, and what the walk over the city found stays mended: nothing hangs in the
/// air, shops and homes stand where a player can walk up to them, no place or speaker is inside a wall, and the Citadel's hill has an edge.</summary>
public partial class CoreLoopTest
{
    async Task FieldTests()
    {
        const string T = "fields";
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityWorks.Reset(); CityClock.SkipTo(11f); WorldState.Set("act", 1); bool imm = LivingBodies.Immediate; LivingBodies.Immediate = true; var forced = Weather.Forced; Weather.Forced = WeatherKind.Clear;
        var at = new Vector3(-3000f, 300f, -3000f); var plaza = TestPlaza(at); await Frames(2); P.TeleportTo(at + Vector3.Up * 0.3f, 0f);
        WorldHome.Quiet = false; WorldHome.Build(plaza, P); await Frames(3); var k = WorldHome.Kit; var ss = k?.Lanes; var errs = CityFields.Load(true);
        Check(ss != null && errs.Count == 0 && CityFields.Plots.Count > 250, "fields every plot has a kind somebody works, and the data reads", $"{CityFields.Plots.Count} plots {string.Join("; ", errs)}", T);
        if (ss == null) { WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; return; }
        k.FreezeFoes = true; ss.MomentsManual = true; await Frames(50);

        // 1. plots keep off the ways
        var bad = new List<string>();
        foreach (var p in CityFields.Plots)
            for (float x = -0.5f; x <= 0.5f; x += 0.25f) for (float z = -0.5f; z <= 0.5f; z += 0.25f)
                {
                    var g = p.Frame * new Vector3(x * p.W, 0f, z * p.D); var g2 = new Vector2(g.X, g.Z);
                    foreach (var l in SideStreets.Lanes) for (int i = 0; i + 1 < l.Points.Count; i++) if (Geometry2D.GetClosestPointToSegment(g2, l.Points[i], l.Points[i + 1]).DistanceTo(g2) < SideStreets.Half) bad.Add($"{p.Kind} at {p.X:0},{p.Z:0} on lane {l.Id}");
                    if (SideStreets.Squares.Any(s => new Vector2(s.X, s.Z).DistanceTo(g2) < SideStreets.SquareR)) bad.Add($"{p.Kind} at {p.X:0},{p.Z:0} on a square");
                }
        Check(bad.Count == 0, "fields no crop grows on a lane or a square", string.Join("; ", bad.Distinct().Take(8)), T);

        // 2. hands stand clear of walls
        var space = P.GetWorld3D().DirectSpaceState; var skip = new Godot.Collections.Array<Rid> { P.GetRid() }; foreach (var n in GetTree().GetNodesInGroup("enemy").OfType<CollisionObject3D>()) skip.Add(n.GetRid());
        var q0 = new PhysicsShapeQueryParameters3D { Shape = new CapsuleShape3D { Radius = 0.22f, Height = 1.3f }, CollisionMask = 1, Exclude = skip };
        string Hit(Vector3 world) { q0.Transform = new Transform3D(Basis.Identity, world + Vector3.Up * 1.25f); var h = space.IntersectShape(q0, 1); return h.Count == 0 ? "" : ((Node)h[0]["collider"]).Name; }
        bad.Clear(); int worked = 0; for (int i = 0; i < CityFields.Plots.Count; i++) if (SideStreets.Worked(i)) { worked++; var p = CityFields.Plots[i]; foreach (var s in SideStreets.FieldStands(p, 5200 + i)) if (Hit(ss.ToGlobal(p.Frame * s)) is { Length: > 0 } h) bad.Add($"{p.Kind}{i} in {h}"); }
        Check(worked > 60 && bad.Count == 0, $"fields the people of {worked} plots stand clear", string.Join("; ", bad.Take(8)), T);

        // 3. they come and go
        k.SetPhysicsProcess(false); void Run(float s) { for (float t = 0f; t < s; t += 0.1f) ss.LifeTick(0.1f, P.GlobalPosition); }
        int no = Enumerable.Range(0, CityFields.Plots.Count).First(i => SideStreets.Worked(i) && CityFields.Hands[CityFields.Plots[i].Kind] is { From: < 10f, To: > 12f }); var plot = CityFields.Plots[no]; P.TeleportTo(ss.ToGlobal(new Vector3(plot.X, 0.3f, plot.Z)), 0f); Run(4f);
        bool day = ss.People.Any(w => w.Field == no && w.State == "work"); CityClock.SkipTo(23f); Run(100f); bool gone = !ss.People.Any(w => w.Field == no && w.State == "work"); Check(day && gone, "fields somebody works the plot by day and has gone home at night", $"{plot.Kind} day={day} gone={gone}", T); k.SetPhysicsProcess(true);

        // 4. nothing hangs in the air, feet stand on the ground that is drawn
        var hang = k.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString() is var s && (s.StartsWith("House_") || s.StartsWith("VHouse_") || s.StartsWith("Speaker_") || s.StartsWith("Works_") || s.StartsWith("Waystone_")))
            .Where(b => k.Level.ToLocal(b.GlobalPosition) is var l && l.Y - b.Size.Y * 0.5f is var low && Mathf.Abs(low) > 0.3f && Mathf.Abs(low - 40f) > 0.3f).Select(b => $"{b.Name} {k.Level.ToLocal(b.GlobalPosition).Y - b.Size.Y * 0.5f:0.0}").ToList();
        Check(hang.Count == 0, "fields houses, speakers and waystones stand on the ground", $"{hang.Count}: {string.Join("; ", hang.Take(8))}", T);

        // 5. shops and homes: each stands, its customer's spot is free and something solid is in front
        bad.Clear(); bad.AddRange(k.NoRoom.Select(x => "no room " + x)); int shops = 0;
        foreach (var (id, what, t) in k.Counters)
        {
            if (what == "shop") shops++; if (Hit(t.Origin) is { Length: > 0 } h) bad.Add($"{id} customer in {h}");
            var ray = PhysicsRayQueryParameters3D.Create(t * new Vector3(0f, 0.7f, 0f), t * new Vector3(0f, 0.7f, 3f), 1u, skip); if (space.IntersectRay(ray).Count == 0) bad.Add($"{id} nothing there");
        }
        Check(shops == k.Shops.Count && k.Shops.All(s => k.Counters.Any(c => c.id == s.Id && c.at.Origin.DistanceTo(s.At) < 0.1f)) && bad.Count == 0, $"fields {shops} shops and {k.Homes.Count} homes stand where a player can walk up to them", string.Join("; ", bad.Take(8)), T);

        // 5b. each open shop has its keeper behind the counter, customers stay on the street side, and at night the counters are empty
        CityClock.SkipTo(11f); bad.Clear(); var shop = k.Counters.First(c => c.id == "shop_lumen_ring_bakery"); P.TeleportTo(shop.at.Origin + Vector3.Up * 0.3f, 0f); for (int i = 0; i < 12; i++) k.LifeStep(P.GlobalPosition, 0.25f); await Frames(2);
        foreach (var (id, what, t) in k.Counters.Where(c => c.kind == "shop"))
        {
            var who = k.Npcs.FirstOrDefault(n => n.Keeps?.Id == id); if (who == null) { bad.Add(id + " nobody"); continue; }
            if (who.Word != "counter" || (t.AffineInverse() * who.Pos).Z is < 1.9f or > 3f || Hit(who.Pos) is { Length: > 0 }) bad.Add($"{id} {who.Word} {t.AffineInverse() * who.Pos} {Hit(who.Pos)}");
            foreach (var n in k.Npcs.Where(n => n.Keeps == null && n.Body == null && n.Errand == null && id == $"shop_{n.District}_{n.Word}")) if ((t.AffineInverse() * n.Pos).Z > 0.5f) bad.Add($"{n.Id} behind {id}");
        }
        var baker = k.Npcs.First(n => n.Keeps?.Id == shop.id); var seen = baker.Body?.GetNodeOrNull<Node3D>(ProxyArt.LookName); bool faces = seen != null && seen.GlobalBasis.Z.Dot(-shop.at.Basis.Z) > 0.9f;
        CityClock.SkipTo(23.5f); k.LifeStep(P.GlobalPosition, 0.25f); bool shut = k.Npcs.Where(n => n.Keeps != null).All(n => n.Word == "home" && n.Body == null); CityClock.SkipTo(11f);
        Check(bad.Count == 0 && faces && shut, "fields every shop has its keeper behind the counter by day, facing the street, and nobody there at night", $"body={baker.Body != null} look={seen != null} faces={faces} {(seen?.GlobalBasis.Z ?? default).Dot(-shop.at.Basis.Z):0.0} shut={shut} {string.Join("; ", bad.Take(8))}", T);

        // 6. no place or speaker inside a wall
        bad.Clear(); foreach (var (id, p) in k.Places) if (new Vector2(p.X - k.CityCentre.X, p.Z - k.CityCentre.Z).Length() < k.CityRadius && space.IntersectRay(PhysicsRayQueryParameters3D.Create(p + Vector3.Up * 100f, p + Vector3.Up * 1.5f, 1u, skip)).Count > 0) bad.Add(id);
        foreach (var s in k.Spots.Where(s => s.Id.StartsWith("talk_") || s.Id.StartsWith("works_"))) if (new Vector2(s.At.X - k.CityCentre.X, s.At.Z - k.CityCentre.Z).Length() < k.CityRadius && space.IntersectRay(PhysicsRayQueryParameters3D.Create(s.At + Vector3.Up * 100f, s.At + Vector3.Up * 1.5f, 1u, skip)).Count > 0) bad.Add(s.Id);
        Check(bad.Count == 0, "fields nobody is asked to go to a place inside a wall", string.Join("; ", bad.Take(8)), T);

        // 7. the hill's edge
        var top = k.CityDistricts["citadel_spine"]; int open = 0; for (int i = 0; i < 180; i++) { float a = i * Mathf.Tau / 180f; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); if (space.IntersectRay(PhysicsRayQueryParameters3D.Create(top + o * 90f + Vector3.Up * 0.8f, top + o * 97f + Vector3.Up * 0.8f, 1u, skip)).Count == 0) open++; }
        Check(open is > 0 and < 16, "fields a low wall runs round the Citadel's hilltop, open only where the road comes in", $"{open * 2} degrees open", T);

        var over = k.GetChildren().OfType<CsgBox3D>().Where(b => b.Name.ToString().StartsWith("CityHouse_citadel_spine") && new Vector2(b.GlobalPosition.X - top.X, b.GlobalPosition.Z - top.Z).Length() + new Vector2(b.Size.X, b.Size.Z).Length() * 0.5f > Constants.WorldCitadelHillRadius).Select(b => b.Name.ToString()).ToList();
        Check(over.Count == 0, "fields no house on the Citadel's hill sticks out over the cliff", string.Join("; ", over), T);

        WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; LivingBodies.Immediate = imm; Weather.Forced = forced; CityClock.SkipTo(12f); await Frames(2);
    }
}
