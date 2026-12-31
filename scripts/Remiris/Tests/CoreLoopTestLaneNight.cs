using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/31, tag "lanenight": lamps, doors and the watch's way in the side streets after dark.</summary>
public partial class CoreLoopTest
{
    async Task LaneNightTests()
    {
        const string T = "lanenight";
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityWorks.Reset(); CityClock.SkipTo(12f); WorldState.Set("act", 1); bool imm = LivingBodies.Immediate; LivingBodies.Immediate = true; var forced = Weather.Forced; Weather.Forced = WeatherKind.Clear;
        var errs = SideStreets.LoadNight(true); Check(errs.Count == 0 && SideStreets.Households.All(h => AudioHooks.HasFile(h.Sound)) && AudioHooks.HasFile("lane_knock"), "lanenight every household has its sound and its lines", string.Join("; ", errs), T);
        var at = new Vector3(-3000f, 300f, -3000f); var plaza = TestPlaza(at); await Frames(2); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Quiet = false; WorldHome.Build(plaza, P); await Frames(3);
        var k = WorldHome.Kit; var ss = k.Lanes; k.SetPhysicsProcess(false); k.FreezeFoes = true; ss.MomentsManual = true;
        void Go(Vector3 l) => P.TeleportTo(ss.ToGlobal(l + Vector3.Up * 0.3f), 0f);
        void Run(float s, System.Func<bool> until = null) { for (float t = 0f; t < s && until?.Invoke() != true; t += 0.1f) ss.LifeTick(0.1f, P.GlobalPosition); }

        // 1. the lamps
        var bare = SideStreets.Lanes.Where(l => SideStreets.LengthOf(l) > 60f && ss.Lamps.Count(p => Enumerable.Range(0, l.Points.Count - 1).Any(j => Geometry2D.GetClosestPointToSegment(new(p.At.X, p.At.Z), l.Points[j], l.Points[j + 1]).DistanceTo(new(p.At.X, p.At.Z)) < SideStreets.Half + 0.5f)) == 0).Select(l => l.Id).ToList();
        Check(ss.Lamps.Count > 120 && bare.Count == 0, "lanenight lamps stand along every lane worth the name", $"{ss.Lamps.Count} lamps, none on {string.Join(",", bare)}", T);
        int Lit(float hour) { CityClock.SkipTo(hour); Run(1f); return ss.LampsLit; }
        Go(ss.Lamps[0].At + new Vector3(1.5f, 0f, 0f)); int noon = Lit(12f), early = Lit(18.4f), eve = Lit(21f), late = Lit(23.9f), night = Lit(3f), dawn = Lit(7f);
        foreach (var b in CityWorks.Blocks) RegionKit.Demo(b, b.Plots.Count); CityWorks.Dawn(); int full = Lit(21f);
        Check(noon == 0 && dawn == 0 && early > 0 && early < eve && late < eve && late > 0 && night == late && full > eve * 1.4f, "lanenight they come on one after another at dusk, fewer after the bell, and more in a rebuilt city", $"noon={noon} 18:24={early} 21:00={eve} 23:54={late} 03:00={night} 07:00={dawn} rebuilt={full} of {ss.Lamps.Count}", T);
        var lamp = ss.Lamps.First(l => l.Lit); Go(lamp.At + new Vector3(2f, 0f, 0f)); Run(1f); bool lit = StealthWorld.Lit(P.GlobalPosition, GetTree()); int real = ss.GetChildren().OfType<OmniLight3D>().Count(o => o.Visible && ((string)o.Name).StartsWith("LanePool"));
        ElementWorld.ApplyStimulusAt(ss.ToGlobal(lamp.At + Vector3.Up * 2.7f), Stimulus.Wet, 0.3f, 1f, P); Run(1f); bool dark = !lamp.Lit && !ss.GetChildren().OfType<OmniLight3D>().Any(o => o.Visible && o.Position.DistanceTo(lamp.At + Vector3.Up * 2.8f) < 0.2f);
        CityClock.SkipTo(2f); Run(1f); bool still = !lamp.Lit; ElementWorld.ApplyStimulusAt(ss.ToGlobal(lamp.At + Vector3.Up * 2.7f), Stimulus.Heat, 0.3f, 1f, P); Run(1f); bool again = lamp.Lit;
        Check(lit && real is > 1 and <= Constants.LaneLampLights && dark && still && again, "lanenight a lamp lights whoever stands by it; water puts it out for the night and a flame brings it back", $"lit={lit} real={real} dark={dark} still={still} again={again}", T);

        // 2. the doors
        var heard = new List<string>(); void Hear(string id, Vector3? p) { if (id.StartsWith("lane_")) heard.Add(id); } AudioHooks.PlayedAt += Hear;
        CityClock.SkipTo(20.6f); int no = Enumerable.Range(0, SideStreets.Houses.Count).First(i => SideStreets.HouseholdOf(i).Id == "quarrel" && SideStreets.HomeDefs.All(h => h.House != i)); var b0 = SideStreets.Houses[no];
        var step = new Vector3(b0.X, 0f, b0.Z) + new Vector3(Mathf.Sin(Mathf.DegToRad(b0.Yaw)), 0f, Mathf.Cos(Mathf.DegToRad(b0.Yaw))) * (b0.D * 0.5f + 1.2f);
        Go(step); Run(40f); int inside = heard.Count; bool own = heard.Contains("lane_quarrel"); heard.Clear(); CityClock.SkipTo(13f); Run(30f); int day = heard.Count;
        CityClock.SkipTo(20.6f); Run(1f); bool prompt = ss.LifePrompt.Contains("Knock"); int noise = 0; void N(WorldNoise.NoiseEvent e) { if (e.Kind == "knock") noise++; } WorldNoise.Emitted += N; P.Post(" "); bool took = ss.Use(P.GlobalPosition); Run(2f); string line = P.LastMessage;
        CityClock.SkipTo(26f - 24f); ss.Use(P.GlobalPosition); Run(2f); string lateLine = P.LastMessage; WorldNoise.Emitted -= N; AudioHooks.PlayedAt -= Hear;
        Check(inside >= 3 && own && day == 0 && prompt && took && noise == 2 && line.StartsWith("Behind the door: ") && SideStreets.Households.First(h => h.Id == "quarrel").Lines.Any(line.Contains) && lateLine != line, "lanenight a home is heard through its door in its own hours, and answers a knock that others can hear", $"heard={inside} own={own} day={day} prompt={prompt} noise={noise} '{line}' '{lateLine}'", T);

        // 3. the watch's way
        var ways = NightRules.Districts.Select(d => (d, l: SideStreets.WatchLane(d))).ToList(); var s = StreetDangers.Attach(k, P, (def, tag, p, yaw, loop) => EnemyAI.Spawn(k.Level, def, p, yaw, loop, tag), () => false); s.SetPhysicsProcess(false); var w = NightWatch.Instance; await Frames(40); w.Always = true;
        var lanes = w.Patrols.Where(p => p.Lane).ToList(); var hit = lanes.Select(p => $"{p.District} {p.Round.Count(q => Campaign.StreetBlocked(q + Vector3.Up * 0.1f, 0.5f))}/{p.Round.Count}").ToList();
        Check(lanes.Count >= 3 && hit.All(h => h.Contains(" 0/")), "lanenight the watch has a clear round through a lane", $"{string.Join(", ", hit)}; {string.Join(" ", ways.Select(x => $"{x.d}:{x.l?.Id}"))}", T);
        if (lanes.Count > 0)
        {
            var pat = lanes[0]; CityClock.SkipTo(23f); P.TeleportTo(RegionKit.PathPoint(pat.Path, pat.Len * 0.5f) + Vector3.Up * 0.2f, 0f); pat.At = Mathf.Max(6f, pat.Len * 0.5f - 38f); pat.Back = false; w.DebugStepOut(pat); await Frames(5); bool two = pat.Guards.Count >= 2 && pat.Guards.Any(g => g.Lit); var from = pat.Up.First().E.GlobalPosition;
            for (int i = 0; i < 1500 && w.Stops == 0; i++) await Frame(); Check(two && pat.Up.First().E.GlobalPosition.DistanceTo(from) > 5f && w.Stops == 1, "lanenight they walk it with a lantern and stop somebody out late", $"guards={pat.Guards.Count} walked={pat.Up.First().E.GlobalPosition.DistanceTo(from):0} stops={w.Stops} {pat.Now}", T); w.DebugFree(pat);
        }
        LivingBodies.Immediate = imm; Weather.Forced = forced; CityWorks.Reset(); StoryFlags.Clear(); P.Health.Heal(9999f); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; await Frames(3);
    }
}
