using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Coop;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>v9.0 M5 (OPTION): Act 5's ring tower climb to the moon gate, and Act 4's Overtime race. Tag: levels.</summary>
public partial class CoreLoopTest
{
    async Task TowerAndOvertimeTests(Vector3 origin)
    {
        StoryFlags.ClearPrefix("moon."); StoryFlags.Clear("ysra.dead"); StoryFlags.Clear("overtime");

        // ---- 18. the ring tower
        {
            var rt = Blockout.Build(this, "ring_tower", origin, null, spawnFoes: false);
            await Frames(3);
            var k = (RingTowerKit)rt.Kit;
            bool shut = rt.Doors.TryGetValue("rt_tower_door", out var door) && !door.Open;
            StoryFlags.Set("ysra.dead");
            k.Feet = k.FlameAt; k.Step(0.1f);
            string title = k.Ui?.CardTitle ?? "";
            bool wren = k.Talk.Running && k.Talk.Id == "a5m_island" && title == "Brother Wren";
            k.Talk.Pick(1); k.Talk.Through();
            bool opened = StoryFlags.Has("moon.gate_opened") && door.Open && !k.Talk.Running;
            bool built = k.Segments >= 400 && k.Landings.Count == 4 && Mathf.IsEqualApprox(k.Landings[^1].Y - k.Base, k.Rise, 0.01f);
            float? l1 = FloorY(k.Landings[0] + Vector3.Up * 1f);
            float? top = FloorY(k.Landings[^1] + Vector3.Up * 1f + (k.Centre with { Y = k.Landings[^1].Y } - k.Landings[^1]).Normalized() * 1f);
            bool solid = l1 is { } a && Mathf.Abs(a - k.Landings[0].Y) < 0.3f && top is { } b && Mathf.Abs(b - k.Landings[^1].Y) < 0.3f;
            // a landing becomes the checkpoint; a fall puts the player back on it
            k.Feet = k.Landings[0] + Vector3.Up * 0.1f; k.Step(0.1f);
            bool check = k.Checkpoint == k.Landings[0];
            k.Feet = k.Landings[0] + Vector3.Down * 15f; k.Step(0.1f);
            bool caught = k.Falls == 1 && k.Feet.Value.DistanceTo(k.Landings[0]) < 0.5f;
            // halfway: only the companions who are here speak
            k.WithPlayer = who => who == "Saiya";
            k.Feet = k.Landings[1] + Vector3.Up * 0.5f; k.Step(0.1f);
            bool climb = k.ClimbHeard && k.Talk.Id == "a5m_climb" && k.Beyond;
            k.Talk.Through();
            bool onlySaiya = k.Talk.Shown.Contains("Saiya") && !k.Talk.Shown.Contains("Rhen Windmane");
            // the gate: wait, the bell counts, then step through
            bool toMoon = false; k.ToMoon += () => toMoon = true;
            k.Feet = k.GateAt + Vector3.Up * 0.1f; k.Step(0.1f, true);
            bool gate = k.Talk.Running && k.Talk.Id == "a5m_gate";
            for (int n = 0; n < 6 && k.Talk.Running && k.Talk.Session.Options.Count == 0; n++) k.Talk.Pick(0);   // narration first
            k.Talk.Pick(1);   // "Wait."
            string waitNode = k.Talk.Session?.Current?.Id ?? "(ended)";
            k.Step(LevelTuning.BellEvery + 0.1f); k.Step(LevelTuning.BellEvery + 0.1f);
            bool bell = k.Bells == 2;
            k.Talk.Pick(0); k.Talk.Through();
            bool through = StoryFlags.Has("moon.entered") && toMoon;
            int segs = k.Segments, lands = k.Landings.Count;
            rt.QueueFree(); await Frames(2);
            StoryFlags.ClearPrefix("moon."); StoryFlags.Clear("ysra.dead");
            Check(shut && wren && opened && built && solid && check && caught && climb && onlySaiya && gate && bell && through,
                "levels (ring tower): on the island the Flame's head opens the tower (Wren when Ysra is dead) and the door opens on moon.gate_opened; the ramp climbs the inside wall and on past the 40 m walls to 120 m, with solid landings every 30 m; a fall puts the player back on the last landing; halfway a5m_climb plays only the companions who are there; at the ring of white stone 'Wait.' starts the city's bell and 'Step through.' sets moon.entered and goes to the moon",
                $"door={shut}/{opened} speaker={wren} ({title}) ramp={segs}/{lands}/{solid} ({l1}/{top}) landing={check}/{caught} climb={climb}/{onlySaiya} gate={gate}/{bell}/{through} (wait node {waitNode}, bells {k.Bells})", "levels");
        }

        // ---- 19. Overtime (the wagons: a run with a priest still alive)
        {
            var keepDead = OvertimeKit.AllPriestsDead; OvertimeKit.AllPriestsDead = () => false;
            var ov = Blockout.Build(this, "overtime", origin, null, spawnFoes: false);
            await Frames(3);
            var k = (OvertimeKit)ov.Kit;
            k.Feet = k.RhenAt; k.Step(0.1f);
            bool rhen = k.Talk.Running && k.Talk.Id == "a4_overtime";
            k.Talk.Through();
            bool ride = StoryFlags.Has("overtime");
            bool road = k.Wagons.Count == 3 && k.RoadLength > 300f && ov.ToLocal(k.Road[0]).Z > ov.ToLocal(k.Road[^1]).Z;
            k.Feet = k.BikeAt; k.Step(0.1f, true);
            bool mounted = k.Riding && k.Racing;
            k.Step(1f);
            bool rolling = Mathf.IsEqualApprox(k.Wagons[0].S, LevelTuning.WagonSpeed * 1.1f, 0.01f) && k.Wagons[1].S < k.Wagons[0].S;
            var z0 = ov.ToLocal(k.Feet.Value).Z;
            for (int i = 0; i < 30; i++) k.Ride(1f, 0f, 0.1f);
            bool fast = Mathf.IsEqualApprox(k.Speed, LevelTuning.BikeSpeed) && ov.ToLocal(k.Feet.Value).Z > z0 + 30f;
            // ram the lead wagon, cast at the other two
            k.Feet = k.Wagons[0].Body.GlobalPosition with { Y = k.Feet.Value.Y } + ov.GlobalBasis * new Vector3(0, 0, -22f);
            await Frames(2);   // the wagon's collision catches up with it
            k.Feet = k.Wagons[0].Body.GlobalPosition with { Y = k.Feet.Value.Y } + ov.GlobalBasis * new Vector3(0, 0, -22f);
            for (int i = 0; i < 40 && !k.Wagons[0].Stopped; i++) k.Ride(1f, 0f, 0.05f);
            bool rammed = k.Wagons[0].Stopped;
            k.Hit(Polarity.Thermal, k.Pieces.First(p => p.Id == "wagon_1").At);
            k.Hit(Polarity.Kinetic, k.Pieces.First(p => p.Id == "wagon_2").At);
            bool won = k.Result == "won" && WorldState.Get("overtime") == "won" && k.Talk.Id == "a4_overtime_won";
            float roadLen = k.RoadLength;
            ov.QueueFree(); await Frames(2);

            // lost: a wagon gets through the gate, the end district goes dark
            WorldState.Set("overtime", ""); WorldState.Set("overtime_lost", 0); WorldState.Set("overtime_district", ""); WorldState.Set("district_price.overtime_applied", 0);
            var ov2 = Blockout.Build(this, "overtime", origin, null, spawnFoes: false);
            await Frames(3);
            var k2 = (OvertimeKit)ov2.Kit;
            k2.Feet = k2.BikeAt; k2.Step(0.1f, true);
            for (int i = 0; i < 80 && !k2.Talk.Running; i++) k2.Step(1f);
            // 12/13 no-fail rule: a wagon at the gate offers the ride again first; riding again puts the wagons back
            bool offered = k2.Result == "" && k2.Talk.Id == OvertimeKit.AgainTalk && k2.Retries == 1 && WorldState.GetInt("overtime_lost") == 0;
            k2.Talk.Through(0);
            bool rerun = k2.Result == "" && !k2.Racing && !k2.Riding && k2.Wagons.All(w => w.S <= 0f && !w.Through && !w.Stopped)
                && !StoryFlags.Has(OvertimeKit.AgainFlag) && WorldState.GetInt("overtime_lost") == 0;
            k2.Feet = k2.BikeAt; k2.Step(0.1f, true);
            for (int i = 0; i < 80 && !k2.Talk.Running; i++) k2.Step(1f);
            bool again = k2.Talk.Id == OvertimeKit.AgainTalk && k2.Retries == 2;
            k2.Talk.Through(1);   // let it go
            bool lost = offered && rerun && again && k2.Result == "lost" && WorldState.GetInt("overtime_lost") == 1 && WorldState.Get("overtime_district") == k2.EndsIn && k2.Talk.Id == "a4_overtime_lost";
            k2.Talk.Through();
            bool priced = WorldState.Get(Remiris.Systems.DistrictPrice.StateKey(k2.EndsIn)) == "lost";
            bool dark = k2.Lamps.Count == 7 && k2.Lamps.All(l => ((StandardMaterial3D)l.Material).AlbedoColor.IsEqualApprox(new Color("#5A5A60")));
            float took = k2.RaceTime; string ends = k2.EndsIn;
            ov2.QueueFree(); await Frames(2);
            StoryFlags.Clear("overtime"); WorldState.Set("overtime", ""); WorldState.Set("overtime_lost", 0); WorldState.Set("overtime_district", ""); WorldState.Set("district_price.overtime_applied", 0); WorldState.Set(Remiris.Systems.DistrictPrice.StateKey(ends), "");
            OvertimeKit.AllPriestsDead = keepDead;
            Check(rhen && ride && road && mounted && rolling && fast && rammed && won && lost && dark && priced,
                "levels (Overtime): Rhen at the Lumen Ring's bike line starts the race; on the hover bike the wagons roll from the village toward the gate; the bike speeds up to 30 m/s up the road; ramming a wagon or casting any power at it puts it in the ditch and every wagon stopped wins; a wagon at the gate offers the ride again (12/13 no-fail) and riding again resets the wagons; letting it go loses: ws.overtime_lost and the end district are set, its lamps go dark in the Ring and a4_overtime_lost plays, whose end starts the District Price with that district lost",
                $"rhen={rhen}/{ride} road={road} ({roadLen:0}) bike={mounted}/{rolling}/{fast} stop={rammed}/{won} again={offered}/{rerun}/{again} lost={lost}/{dark}/{priced} ({took:0} s, {ends})", "levels");
        }

        // ---- 20. the co-op tether (open map)
        {
            var a = Vector3.Zero;
            bool free = CoopTether.At(a, new Vector3(390f, 50f, 0)) == CoopTether.State.Free;
            bool warn = CoopTether.At(a, new Vector3(0, 0, 450f)) == CoopTether.State.Warn;
            bool pull = CoopTether.At(a, new Vector3(500f, 0, 500f)) == CoopTether.State.Pull;
            bool city = CoopTether.At(a, new Vector3(900f, 0, 0), inCity: true) == CoopTether.State.Free;
            var to = CoopTether.PullTo(new Vector3(700f, 0, 0), a);
            bool lands = Mathf.IsEqualApprox(to.DistanceTo(a), 3f) && to.X > 0f;
            Check(free && warn && pull && city && lands && CoopTether.PullAt < CoopTether.MergeAt,
                "levels (co-op tether): on the open map two players up to 400 m apart are free, past 400 m the guest is warned, past 600 m they are pulled to 3 m from their partner on the side they came from; the city is never tethered",
                $"free={free} warn={warn} pull={pull} city={city} lands={lands}", "levels");
        }
    }
}
