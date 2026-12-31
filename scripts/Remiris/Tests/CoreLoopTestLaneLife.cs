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

/// <summary>12/31, tag "lanelife": the people of the side streets. Everyone has somewhere clear to stand and a clear way home, they keep
/// their hours, a square's carts follow its district, a meal is once a day, and each thing that happens in a lane can be helped or left.</summary>
public partial class CoreLoopTest
{
    async Task LaneLifeTests()
    {
        const string T = "lanelife";
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityWorks.Reset(); CityClock.SkipTo(11f); WorldState.Set("act", 1); bool imm = LivingBodies.Immediate; LivingBodies.Immediate = true; var forced = Weather.Forced; Weather.Forced = WeatherKind.Clear;
        var at = new Vector3(-3000f, 300f, -3000f); var plaza = TestPlaza(at); await Frames(2); P.TeleportTo(at + Vector3.Up * 0.3f, 0f);
        WorldHome.Quiet = false; WorldHome.Build(plaza, P); await Frames(3); var k = WorldHome.Kit; var ss = k?.Lanes; var errs = SideStreets.LoadLife(true);
        Check(ss != null && errs.Count == 0, "lanelife every yard's trade and every district's cooking has somebody", string.Join("; ", errs), T);
        if (ss == null) { WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; return; }
        k.SetPhysicsProcess(false); k.FreezeFoes = true; ss.MomentsManual = true;
        foreach (var b in CityWorks.Blocks) RegionKit.Demo(b, b.Plots.Count); CityWorks.Dawn(); for (int i = 0; i < SideStreets.Squares.Count + 2; i++) ss._Process(1.1); CityClock.SkipTo(11f); await Frames(4);

        // 1. room to stand, and a clear way home
        var space = P.GetWorld3D().DirectSpaceState; var skip = new Godot.Collections.Array<Rid> { P.GetRid() }; foreach (var n in GetTree().GetNodesInGroup("enemy").OfType<CollisionObject3D>()) skip.Add(n.GetRid());
        var q0 = new PhysicsShapeQueryParameters3D { Shape = new CapsuleShape3D { Radius = 0.22f, Height = 1.3f }, CollisionMask = 1, Exclude = skip };
        string Hit(Vector3 l) { q0.Transform = new Transform3D(Basis.Identity, ss.ToGlobal(l with { Y = 1.25f })); var h = space.IntersectShape(q0, 1); return h.Count == 0 ? "" : ((Node)h[0]["collider"]).Name; }
        var bad = new List<string>(); int stands = 0, metres = 0;
        for (int i = 0; i < SideStreets.Yards.Count; i++) for (int s = 0; s < 2; s++)
            {
                var y = SideStreets.Yards[i];
                foreach (var p in SideStreets.StandsIn(i, s)) { stands++; if (Hit(p) is { Length: > 0 } h) bad.Add($"{y.Kind}{i}.{s} stands in {h}"); }
                foreach (bool far in new[] { false, true })
                {
                    var way = SideStreets.HomeFrom(i, s, far); for (int j = 0; j + 1 < way.Count; j++) for (float t = 0f; t < 1f; t += 0.7f / Mathf.Max(0.7f, way[j].DistanceTo(way[j + 1]))) { metres++; if (Hit(way[j].Lerp(way[j + 1], t)) is { Length: > 0 } h && !h.StartsWith("Square_")) { bad.Add($"{y.Kind}{i}.{s} walks into {h} on stretch {j}"); t = 1f; } }
                }
            }
        var wall = SideStreets.Houses[0]; bool feels = Hit(new(wall.X, 0f, wall.Z)) != "";   // the probe does feel a wall
        Check(feels && bad.Count == 0, $"lanelife {stands} places to work are clear, and so is every way home from them", $"{bad.Count} of {metres}: {string.Join("; ", bad.Distinct().Take(8))}", T);
        var carts = new List<string>();
        foreach (var q in SideStreets.Squares) for (int i = 0; i < 2; i++)
            {
                var c = SideStreets.CartAt(q, i); var c2 = new Vector2(c.X, c.Z);
                foreach (var l in SideStreets.Lanes) for (int j = 0; j + 1 < l.Points.Count; j++) if (Geometry2D.GetClosestPointToSegment(c2, l.Points[j], l.Points[j + 1]).DistanceTo(c2) is var gap && gap < 2.4f) carts.Add($"{q.Id}.{i} {gap:0.0} m from lane {l.Id}");
                if (ss.GetNodeOrNull($"SquareLook_{q.Id}/Cart_{i}") == null) carts.Add($"{q.Id}.{i} missing");
            }
        Check(carts.Count == 0, "lanelife both carts of every square leave its lanes open", string.Join("; ", carts.Take(10)), T);

        // 2. they keep their hours
        void Go(Vector3 l) => P.TeleportTo(ss.ToGlobal(l + Vector3.Up * 0.3f), 0f);
        void Run(float s, System.Func<bool> until = null) { for (float t = 0f; t < s && until?.Invoke() != true; t += 0.1f) ss.LifeTick(0.1f, P.GlobalPosition); }
        var printer = SideStreets.Yards.FindIndex(y => y.Kind == "presses"); var py = SideStreets.Yards[printer]; Go(new(py.X, 0f, py.Z)); Run(4f);
        int day = ss.People.Count; bool atWork = ss.People.Any(w => w.Yard == printer && w.State == "work"); Check(day >= 2 && day <= Constants.LaneFolkCap && atWork, "lanelife by day the yards near the player have people at work, never more than the cap", $"{day}", T);
        var grid = new Remiris.City.StreetGrid(); grid.Tick(P.GetWorld3D(), P.GlobalPosition, true); Check(grid.Ready && SideStreets.InYard(P.GlobalPosition) && !grid.Walkable(P.GlobalPosition) && grid.Open > 60, "lanelife the street's passers-by leave the yards to the people who work there", $"open={grid.Open}", T);
        CityClock.SkipTo(22.2f); Run(2f); bool leaving = ss.People.Any(w => w.Yard == printer && w.State == "leaving"); Run(90f); int night = ss.People.Count(w => w.State == "work"); Check(leaving && night == 0, "lanelife when the hour comes they walk home, and the yards are empty at night", $"leaving={leaving} still={night}", T);
        CityClock.SkipTo(9f); Run(1f); bool came = ss.People.Any(w => w.State == "coming"); Run(80f); Check(came && ss.People.Any(w => w.Yard == printer && w.State == "work"), "lanelife in the morning they come in by the lane and start work", $"came={came} {string.Join(" ", ss.People.Select(w => w.Id + "=" + w.State))}", T);
        var one = ss.People.First(w => w.State == "work" && !w.Seller); Go(one.Pos + one.Face * -1.3f); Run(0.2f); P.Post(" "); bool said = ss.LifePrompt.Length > 0 && ss.Use(P.GlobalPosition) && P.LastMessage.StartsWith(ss.People.First(w => w.Said > 0).Who); Check(said, "lanelife somebody at work answers when spoken to", P.LastMessage, T);

        // 3. the square
        CityClock.SkipTo(12f); var sq = SideStreets.Squares.First(q => q.District == "warrenrow"); Go(new(sq.X, 0f, sq.Z)); Run(4f); var cook = ss.People.FirstOrDefault(w => w.Square == sq && w.Slot == 0); var trader = ss.People.FirstOrDefault(w => w.Square == sq && w.Slot == 1);
        Check(cook != null && trader != null, "lanelife a lived-in district's square has its cook and its trader", $"{ss.StageOf(sq.Id)}", T);
        if (cook != null)
        {
            Go(SideStreets.CartAt(sq, 0) + (new Vector3(sq.X, 0f, sq.Z) - SideStreets.CartAt(sq, 0)).Normalized() * 1.2f); P.Health.Heal(9999f); P.Health.Damage(P.Health.MaxHealth * 0.6f); Purse.Earn(50, "test"); WorldState.Set("lanes.treat.warrenrow", CityClock.Day); Run(0.2f); float hp = P.Health.Current; int purse = Purse.Marks; string offer = ss.LifePrompt; bool bought = ss.Use(P.GlobalPosition); float hp2 = P.Health.Current; int paid = purse - Purse.Marks; ss.Use(P.GlobalPosition);
            Check(offer.Contains("barley broth") && bought && paid == SideStreets.FoodPrice("warrenrow") && hp2 > hp && Purse.Marks == purse - paid && SideStreets.Ate(sq.Id), "lanelife a meal on the square costs a few marks, heals, and is once a day", $"offer={offer} paid={paid} {hp:0}->{hp2:0}", T);
        }

        // 4. what happens in the lanes
        var lane = SideStreets.Lanes.Where(l => SideStreets.LengthOf(l) > 90f).OrderByDescending(SideStreets.LengthOf).First(); float half = SideStreets.LengthOf(lane) * 0.4f;
        bool Begin(string id) { ss.ClearMoment(); Go(SideStreets.Along(lane, half)); return ss.Start(id); }
        int helped = WorldState.GetInt("lanes.helped");
        bool Helped(bool ok, SideStreets.Moment m) { bool h = ok && m != null && m.Helped && WorldState.GetInt("lanes.helped") == ++helped; return h; }
        bool s1 = Begin("load"); var mo = ss.Now; for (int i = 0; i < 4 && s1; i++) { Go(mo.Things[0].Position); Run(0.1f); ss.Use(P.GlobalPosition); } Run(0.2f); Check(Helped(s1, mo), "lanelife the porter's load can be picked up", $"started={s1} left={mo?.Things.Count}", T);
        bool s2 = Begin("hen"); mo = ss.Now; bool bolted = false; if (s2) { Go(mo.PropPos + new Vector3(2.5f, 0f, 0f)); Run(0.4f); bolted = mo.Burst > 0f || mo.Rest > 0f; for (int i = 0; i < 40 && !mo.Over; i++) { Go(mo.PropPos); if (!ss.Use(P.GlobalPosition)) Run(0.1f); } } Check(bolted && Helped(s2, mo), "lanelife the hen bolts from somebody close, and can be caught", $"started={s2} bolted={bolted}", T);
        CityClock.SkipTo(22f); bool s3 = Begin("lamp"); mo = ss.Now; if (s3) { Go(mo.PropPos + new Vector3(1.2f, 0f, 0f)); Run(7f); } Check(Helped(s3, mo) && mo.Light.LightEnergy > 1f, "lanelife the lamp stays lit once somebody stands in the wind for it", $"started={s3} hold={mo?.Hold}", T);
        bool s4 = Begin("walk"); mo = ss.Now; bool waited = false; if (s4) { Go(mo.Pos); Run(0.1f); ss.Use(P.GlobalPosition); float was = mo.S; Go(SideStreets.Along(lane, mo.S - mo.Way * 14f)); Run(3f); waited = mo.Taken && Mathf.Abs(mo.S - was) < 0.5f; for (int i = 0; i < 3000 && !mo.Over; i++) { Go(mo.Pos); ss.LifeTick(0.1f, P.GlobalPosition); } } Check(waited && Helped(s4, mo), "lanelife somebody walks the night lane beside the player, and waits when left behind", $"started={s4} waited={waited} at={mo?.S:0} of {mo?.End:0}", T);
        bool s5 = Begin("prowler"); mo = ss.Now; bool ran = false; if (s5) { Go(SideStreets.Along(lane, mo.S - mo.Way * 6f)); Run(1f); ran = mo.Running; Go(mo.Pos); Run(0.1f); ss.Use(P.GlobalPosition); } Check(ran && Helped(s5, mo), "lanelife somebody at the gates runs when seen, and can be caught", $"started={s5} ran={ran}", T);
        bool s6 = Begin("prowler"); mo = ss.Now; if (s6) { Go(SideStreets.Along(lane, mo.S - mo.Way * 7f)); Run(60f); } Check(s6 && mo.Over && !mo.Helped && WorldState.GetInt("lanes.helped") == helped, "lanelife let go, they are gone and nothing is lost", $"started={s6} over={mo?.Over}", T);
        Check(SideStreets.MomentsAt(12f).Select(m => m.Id).OrderBy(x => x).SequenceEqual(new[] { "hen", "load" }) && SideStreets.MomentsAt(1f).Select(m => m.Id).OrderBy(x => x).SequenceEqual(new[] { "lamp", "prowler", "walk" }), "lanelife the day and the night have their own", "", T);
        ss.ClearMoment(); ss.MomentsManual = false; int held = ss.MomentsHeld; CityClock.SkipTo(11f); Go(SideStreets.Along(lane, half)); Run(Constants.LaneMomentGapMax + 10f, () => ss.Now != null); bool began = ss.Now != null; Check(began && ss.MomentsHeld == held + 1, "lanelife after some minutes in the lanes one starts by itself", $"{ss.Now?.Kind.Id}", T);
        Check(Deeds.Validate().Count == 0 && Deeds.Log().Any(e => e.Kind == "lane_help" && e.District == mo?.District), "lanelife the district thinks better of somebody who helps", $"{Deeds.Opinion(mo?.District ?? "")}", T);

        ss.ClearMoment(); LivingBodies.Immediate = imm; Weather.Forced = forced; CityWorks.Reset(); StoryFlags.Clear(); P.Health.Heal(9999f); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; await Frames(3);
    }
}
