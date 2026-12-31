using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Levels;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/31, tag "homes": the houses on the rebuilt blocks can be walked into. A bot goes from the lane through every door to the
/// table and out again, the doors stay shut at night, and a shared meal heals once a day.</summary>
public partial class CoreLoopTest
{
    async Task HomeTests()
    {
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityWorks.Reset(); CityClock.SkipTo(11f); WorldState.Set("act", 1); WorldState.Set(Purse.MoneyKey, 1000);
        var at = new Vector3(-3000f, 300f, -3000f); var plaza = TestPlaza(at); await Frames(2); P.TeleportTo(at + Vector3.Up * 0.3f, 0f);
        WorldHome.Quiet = false; WorldHome.Build(plaza, P); await Frames(3); var k = WorldHome.Kit; k.SetPhysicsProcess(false); k.FreezeFoes = true;
        foreach (var b in CityWorks.Blocks) RegionKit.Demo(b, b.Plots.Count); CityClock.SkipTo(11f);
        void Step(DistrictBlock b, int n) { for (int i = 0; i < n; i++) b.Tick(0.1f, P.GlobalPosition); }
        var bad = new List<string>(); int homes = 0; float seconds = 0f; var looks = new HashSet<string>();
        foreach (var b in k.CityBlocks)
        {
            P.TeleportTo(b.ToGlobal(new Vector3(-b.Data.Length * 0.5f - 2f, 0.3f, 0f)), 0f); Step(b, 30); await Frames(3);
            foreach (var n in b.Plots.Where(n => n.Home != null && n.Who.Length > 0))
            {
                homes++; looks.Add(b.Data.Person(n.Who).Look); string id = b.Data.Id + "/" + n.Who; var h = n.Home; Vector3 G(float x, float z) => h.Frame.ToGlobal(new Vector3(x, 0.2f, z));
                P.TeleportTo(G(0f, 6.7f) + Vector3.Up * 0.2f, 0f); P.ClearCrouch(); P.Health.Heal(999f); Step(b, 12); await Frames(5);
                if (!h.Open || h.Room == null) { bad.Add(id + " door shut"); continue; }
                var steps = new List<(Vector3, string)> { (G(0f, 5.2f), ""), (G(0f, 3f), ""), (G(-0.35f, 1.6f), ""), (G(0f, 3f), ""), (G(0f, 6.7f), "") }; var walk = new StepWalker(steps) { High = 1.2f }; bool ok = true, in_ = false;
                for (int i = 0; i < 60 * 25 && ok && !walk.Done; i++) { ok = walk.Tick(P, 1f / 60f); if (i % 6 == 0) b.Tick(0.1f, P.GlobalPosition); in_ |= b.HomeAt(P.GlobalPosition) == n; await Frames(1); }
                walk.Release(); seconds += walk.Seconds; if (!ok || !walk.Done || !in_) bad.Add($"{id}: {walk.Where(P)} at {h.Frame.ToLocal(P.GlobalPosition).Snapped(0.1f)} in={in_} by={string.Join(",", P.GetWorld3D().DirectSpaceState.IntersectShape(new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.7f }, Transform = new Transform3D(Basis.Identity, P.GlobalPosition + Vector3.Up * 1f), CollisionMask = 1, Exclude = new() { P.GetRid() } }).Select(o => ((Node)o["collider"]).GetPath().ToString().Split('/').TakeLast(3)).SelectMany(q => q))}");
            }
        }
        Check(homes >= 50 && bad.Count == 0, $"homes a body walks from the lane through every door ({homes} homes) to the table and out again", $"bad={bad.Count} {string.Join("; ", bad.Take(10))} seconds={seconds:0} trades={looks.Count}", "homes");

        // inside one of them: the wall is a wall, the person comes in for the evening, and shares the table once a day
        var lane = k.CityBlocks.First(x => x.Data.Id == "tallow_lane"); var one = lane.Plots.First(n => n.Home != null && n.Who.Length > 0); var who = lane.People.First(p => p.Def.Id == one.Who); var f = one.Home.Frame;
        Vector3 In(float x, float z) => f.ToGlobal(new Vector3(x, 0.4f, z));
        P.TeleportTo(In(-0.4f, 1.6f), 0f); Step(lane, 10); await Frames(5);
        var space = P.GetWorld3D().DirectSpaceState; bool Hit(Vector3 a, Vector3 b) => space.IntersectRay(new PhysicsRayQueryParameters3D { From = a, To = b, CollisionMask = 1, Exclude = new() { P.GetRid() } }).Count > 0;
        bool walls = Hit(In(0f, 1f) + Vector3.Up, In(-7f, 1f) + Vector3.Up) && Hit(In(1f, 0f) + Vector3.Up, In(1f, -7f) + Vector3.Up) && Hit(In(3f, 2f) + Vector3.Up, In(3f, 7f) + Vector3.Up) && Hit(In(0.6f, 1.5f), In(0.6f, 1.5f) + Vector3.Up * 6f) && !Hit(In(0f, 2f) + Vector3.Up, In(0f, 6f) + Vector3.Up);
        Check(walls, "homes the room has walls and a roof, and its doorway is open while a guest is in it", $"{walls}", "homes");
        CityClock.SkipTo(19.2f); for (int i = 0; i < 1200 && !lane.CanEat(one); i++) lane.Tick(0.1f, P.GlobalPosition);
        bool came = lane.CanEat(one); P.Health.Damage(30f, null, default); float hurt = P.Health.Current; int before = CityClock.Minutes; bool ate = lane.Use(P.GlobalPosition); float after = P.Health.Current; int took = CityClock.Minutes - before; bool again = lane.CanEat(one);
        Check(came && ate && after > hurt && took == Shared.Constants.HomeMealMinutes && !again, "homes they come home for the evening, and a shared meal heals once a day and takes half an hour", $"came={came} ate={ate} hp={hurt:0}->{after:0} minutes={took} again={again} where={who.Where} at={f.ToLocal(lane.ToGlobal(who.Pos)).Snapped(0.1f)}", "homes");
        CityClock.SkipTo(21.5f); Step(lane, 20); bool stays = who.Where == "home" && one.Home.Open;
        P.TeleportTo(f.ToGlobal(new Vector3(0f, 0.4f, 16f)), 0f); Step(lane, 30); P.TeleportTo(f.ToGlobal(new Vector3(0f, 0.4f, 6f)), 0f); Step(lane, 30); await Frames(3);
        bool shut = who.Where == "abed" && !one.Home.Open && Hit(f.ToGlobal(new Vector3(0f, 1f, 6f)), f.ToGlobal(new Vector3(0f, 1f, 2f)));
        Check(stays && shut, "homes nobody goes to bed on a guest, and at night the door is shut", $"stays={stays} shut={shut} where={who.Where}", "homes");
        CityClock.SkipTo(9f); Step(lane, 900); bool out_ = who.Where == "home" && lane.HomeAt(lane.ToGlobal(who.Pos)) != one || lane.People.Count(p => p.Where == "home" && lane.HomeAt(lane.ToGlobal(p.Pos)) == null) >= 2;
        Check(out_, "homes in the morning people come out into the lane again", string.Join(" ", lane.People.Select(p => p.Def.Id + "=" + p.Where + (lane.HomeAt(lane.ToGlobal(p.Pos)) != null ? "/in" : ""))), "homes");

        CityWorks.Reset(); StoryFlags.Clear(); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; await Frames(3);
    }
}
