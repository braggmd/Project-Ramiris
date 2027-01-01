using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;
using Remiris.Characters;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/31, tag "laneday": the lane neighbours go down to their square in the morning, at noon once somebody cooks there, and in the
/// afternoon once the district is full (Levels/SideStreetsDay.cs).</summary>
public partial class CoreLoopTest
{
    async Task LaneDayTests()
    {
        const string T = "laneday";
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityWorks.Reset(); CityClock.SkipTo(12f); WorldState.Set("act", 1); bool imm = LivingBodies.Immediate; LivingBodies.Immediate = true; var forced = Weather.Forced; Weather.Forced = WeatherKind.Clear;
        var errs = SideStreets.LoadHomes(true); var folk = SideStreets.HomeDefs; var bad = new List<string>();
        foreach (var h in folk) for (int stage = 0; stage < 4; stage++)
            {
                var day = SideStreets.DayOf(h.Id, stage); for (int i = 0; i < day.Count; i++) if (day[i].To > Constants.SitFrom || i > 0 && day[i].From < day[i - 1].To) bad.Add($"{h.Id}@{stage} {day[i].Kind}");
                if (day.Count == 0 || (stage >= 1) != day.Any(t => t.Kind == "noon")) bad.Add($"{h.Id}@{stage}: {string.Join("/", day.Select(t => t.Kind))}");
            }
        int walks0 = folk.Sum(h => SideStreets.DayOf(h.Id, 0).Count), walks1 = folk.Sum(h => SideStreets.DayOf(h.Id, 1).Count), walks3 = folk.Sum(h => SideStreets.DayOf(h.Id, 3).Count);
        Check(errs.Count == 0 && bad.Count == 0 && walks0 < walks1 && walks1 < walks3, "laneday everybody has a day of their own, and it fills as the district does: a noon meal with the first people back, the counter once it is full", $"walks={walks0}/{walks1}/{walks3} {string.Join("; ", errs.Concat(bad).Take(6))}", T);

        var at = new Vector3(-3000f, 300f, -3000f); var plaza = TestPlaza(at); await Frames(2); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Quiet = false; WorldHome.Build(plaza, P); await Frames(3);
        var k = WorldHome.Kit; var ss = k.Lanes; k.SetPhysicsProcess(false); k.FreezeFoes = true; ss.MomentsManual = true;
        void Go(Vector3 l) => P.TeleportTo(ss.ToGlobal(l + Vector3.Up * 0.3f), 0f);
        void Run(float s, System.Func<bool> until = null) { for (float t = 0f; t < s && until?.Invoke() != true; t += 0.1f) ss.LifeTick(0.1f, P.GlobalPosition); }
        // 1. nobody on the square at noon while the district is dead
        var mab = ss.ResidentOf("mabet"); var well = SideStreets.SquareOf("mabet"); var mid = new Vector3(well.X, 0f, well.Z);
        CityClock.SkipTo(12.4f); Go(mid); Run(4f); bool empty = SideStreets.TripOf("mabet") == null && mab.Out == null;
        foreach (var b in CityWorks.Blocks) RegionKit.Demo(b, b.Plots.Count); for (int i = 0; i < 20; i++) ss._Process(1.1); await Frames(3);

        string What(Vector3 l) { using var qs = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.35f }, Transform = new(Basis.Identity, ss.ToGlobal(l + Vector3.Up * 0.9f)), Exclude = new Godot.Collections.Array<Rid> { P.GetRid() } }; return string.Join(",", P.GetWorld3D().DirectSpaceState.IntersectShape(qs, 4).Select(h => ((Node)h["collider"].AsGodotObject()).GetPath().ToString().Split('/').TakeLast(3)).Select(x => string.Join("/", x))); }
        void Afresh() { Go(new Vector3(-900f, 0f, -900f)); Run(1f); }   // out of sight, so everybody is where the hour says when they are next seen

        // 2. a body fits every way, with the carts and seats of a full district standing
        var stuck = new List<string>();
        foreach (var h in folk) for (int cart = -1; cart < 2; cart++)
            {
                var way = SideStreets.WayToSquare(h.Id, cart); if (way.Count < 4) stuck.Add($"{h.Id}.{cart} short");
                for (int i = 0; i + 1 < way.Count; i++) { int n = Mathf.Max(1, Mathf.CeilToInt(way[i].DistanceTo(way[i + 1]) / 0.5f)); for (int j = 0; j <= n; j++) { var q = way[i].Lerp(way[i + 1], j / (float)n); if (Campaign.StreetBlocked(ss.ToGlobal(q + Vector3.Up * 0.1f), 0.28f)) { stuck.Add($"{h.Id}.{cart} at {q:0.0} leg {i}/{way.Count} by {What(q)}"); i = 999; break; } } }
            }
        Check(stuck.Count == 0, "laneday a body fits every way from the doors to the middle, the food cart and the counter of a square", $"{stuck.Count}: {string.Join("; ", stuck.Take(8))}", T);

        // 3. with somebody cooking they eat there, both neighbours, and the house is shut
        Afresh(); CityClock.SkipTo(12.4f); Go(mid); Run(6f, () => ss.ResidentOf("hask").Body != null && mab.Body != null); Run(1f); var hask = ss.ResidentOf("hask"); var cart0 = SideStreets.CartAt(well, 0);
        bool two = mab.Body is { Visible: true } && hask.Body is { Visible: true } && mab.Pos.DistanceTo(cart0) < 2.2f && hask.Pos.DistanceTo(cart0) < 2.2f && mab.Pos.DistanceTo(hask.Pos) > 0.7f;
        Go(hask.Pos + (hask.Pos - mab.Pos).Normalized() * 0.9f); hask.Said = 0; Run(0.3f); bool asks = ss.LifePrompt.Contains("Hask"); ss.Use(P.GlobalPosition); bool said = P.LastMessage.Contains(hask.Def.Day["noon"]);
        Go(mab.Frame * new Vector3(0f, 0f, 6.4f)); Run(1f); bool shut = mab.Home.Swing <= 0f; ss.Use(P.GlobalPosition); bool gone = P.LastMessage.Contains("gone down to the square");
        Check(empty && two && asks && said && shut && gone, "laneday at noon the two neighbours eat at the cart the player brought back, say so, and their houses are shut behind them", $"empty={empty} two={two} ({mab.Pos.DistanceTo(cart0):0.0}, {hask.Pos.DistanceTo(cart0):0.0}) asks={asks} said={said} shut={shut} gone={gone}", T);

        // 4. seen from the door: they set out, never jump, get there on time and come home with it in their hands
        foreach (var t in SideStreets.Tales) WorldState.Set(t.Key, t.Parts.Length);   // no story left to tell: an ordinary half hour at the cart (1/1: a story keeps them there till past two)
        var trip = SideStreets.DayOf("mabet", 3).First(t => t.Kind == "noon"); Afresh(); CityClock.SkipTo(trip.From - 0.1f); Go(mab.Frame * new Vector3(6f, 0f, 9f)); Run(3f); bool home = mab.Out == null && mab.Body != null;
        float jump = 0f; var last = mab.Pos; int beat = 0; void Watch(float s) { for (int i = 0; i < s * 10f; i++) { if (beat++ % 10 == 0) CityClock.Advance(1); ss.LifeTick(0.1f, P.GlobalPosition); jump = Mathf.Max(jump, last.DistanceTo(mab.Pos)); last = mab.Pos; } }
        Watch(20f); bool off = mab.Out != null; Watch(trip.Walk * 60f); float late = mab.Along / trip.Length; Watch(Constants.LaneTripStay * 60f); bool carries = mab.Has == "parcel"; Watch(trip.Walk * 60f + 20f); bool back = mab.Out == null && mab.At is "door" or "bench" && mab.Has == "";
        Check(home && off && late > 0.97f && carries && back && jump < 0.45f, "laneday somebody watched from their door walks to the square, gets there on time and comes home with a meal", $"home={home} off={off} there={late:0.00} carries={carries} back={back} jump={jump:0.00} at={mab.At}", T);

        // 5. rain, an errand of the player's, and a hand full of water
        CityClock.SkipTo(12.4f); bool out1 = SideStreets.TripOf("mabet") != null; bool act = Weather.Active; Weather.Active = true; Weather.Forced = WeatherKind.Rain; bool rain = SideStreets.TripOf("mabet") == null; Weather.Forced = WeatherKind.Clear; Weather.Active = act;
        var job = SideStreets.Jobs.First(j => j.Giver == "mabet"); Afresh(); Go(mid); Run(5f, () => mab.Body != null); WorldState.Set("lanes.job.soup", SideStreets.Asked); bool waits = SideStreets.TripOf("mabet") == null && SideStreets.TripOf("hask") == null; float u0 = mab.Along; Run(4f); bool turns = mab.Along < u0; WorldState.Set("lanes.job.soup", 0);
        Afresh(); CityClock.SkipTo(8.95f); Go(mid); Run(5f, () => mab.Has == "bucket"); bool water = mab.Has == "bucket";
        Check(out1 && rain && waits && turns && water, "laneday rain and the player's own errand keep them home or send them there, and in the morning they carry water", $"out={out1} rain={rain} waits={waits} turns={turns} water={water} errand={SideStreets.Errand?.Id}", T);
        LivingBodies.Immediate = imm; Weather.Forced = forced; CityWorks.Reset(); StoryFlags.Clear(); P.Health.Heal(9999f); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; await Frames(3);
    }
}
