using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9.0 slice (OPTION): the Trial beasts, the slice's small spaces and the Festival to Pyre chain. Tag: levels.</summary>
public partial class CoreLoopTest
{
    async Task SliceTests(Vector3 origin)
    {
        StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("carried."); StoryFlags.ClearPrefix("power.");
        // ---- 22. Trial beasts
        {
            var was = TrialBeasts.FileFor;
            TrialBeasts.Missing.Clear();
            StoryFlags.Set("carried.pyre"); StoryFlags.Set("carried.aqua");
            var py = Blockout.Build(this, "pyre", origin, null, spawnFoes: false);
            await Frames(3);
            var ps = (FiveSides)py.Sides;
            ps.Feet = ps.T(0, 1f);
            TrialBeasts.FileFor = pw => "res://data/bosses/none_" + pw + ".json";
            ps.StartTrial();
            bool listed = TrialBeasts.Missing.Contains("trial_pyre") && ps.Beasts.Body == null;
            py.QueueFree(); await Frames(2);
            StoryFlags.ClearPrefix("labyrinth.");
            // with its boss file (the systems thread's trial_pyre.json), the beast spawns at the spot and its death passes the Trial
            TrialBeasts.FileFor = was;
            var py2 = Blockout.Build(this, "pyre", origin, null, spawnFoes: false);
            await Frames(3);
            var ps2 = (FiveSides)py2.Sides;
            ps2.Beasts.FreezeBodies = true;
            ps2.Feet = ps2.T(0, 1f);
            ps2.StartTrial();
            await Frames(2);
            var body = ps2.Beasts.Body;
            if (body == null) { Check(false, "levels (Trial beasts): trial_pyre spawns", string.Join(",", TrialBeasts.Missing) + " " + TrialBeasts.LastError, "levels"); py2.QueueFree(); TrialBeasts.FileFor = was; return; }
            bool spawned = body != null && body.GlobalPosition.DistanceTo(ps2.BeastSpot) < 2f && ps2.Beasts.Runner != null;
            ps2.Hit(Polarity.Thermal, ps2.Pieces.First(p => p.Id == $"cellar_lamp_{ps2.LampCount - 1}").At);
            body.Health.Damage(1e6f);
            await Frames(3);
            bool down = StoryFlags.Has("labyrinth.pyre.trial");
            py2.QueueFree(); await Frames(2);
            // Aqua: six Aqua casts calm it and pass with everything healed; killing it fails and it comes back
            var aq = Blockout.Build(this, "aqua", origin, null, spawnFoes: false);
            await Frames(3);
            var qs = (FiveSides)aq.Sides;
            qs.Beasts.FreezeBodies = true;
            qs.Feet = qs.T(0, 1f); qs.StartTrial();
            await Frames(2);
            qs.Beasts.Body.Health.Damage(1e6f);
            await Frames(3);
            string aqWhy = $"{qs.Resets}/{qs.Beasts.Spawns}/{qs.Beasts.HealCasts}";
            bool killedFails = qs.Resets == 1 && qs.Beasts.Spawns == 2 && qs.Beasts.Body != null && IsInstanceValid(qs.Beasts.Body);
            await Frames(2);
            for (int i = 0; i < LevelTuning.PoolWounded; i++) for (int c = 0; c < 3; c++) qs.Hit(Polarity.Aqua, qs.Pieces.First(p => p.Id == $"pool_wounded_{i}").At);
            for (int i = 0; i < qs.Beasts.HealCasts; i++) qs.Hit(Polarity.Aqua, qs.Beasts.At ?? qs.BeastSpot);
            bool healed = qs.Beasts.Calmed && qs.BeastWasHealed && StoryFlags.Has("labyrinth.aqua.trial");
            aq.QueueFree(); await Frames(2);
            TrialBeasts.FileFor = was;
            StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("carried."); StoryFlags.ClearPrefix("campaign.grammar");
            Check(listed && spawned && down && killedFails && healed,
                "levels (Trial beasts): a Trial with no boss file spawns nothing and lists the missing id; with a file the beast spawns at the Trial's spot under its BossRunner and its death passes the Trial; Aqua's beast killed fails the Trial and comes back, six Aqua casts calm it and pass",
                $"missing={listed} ({string.Join(",", TrialBeasts.Missing)}) spawn={spawned} down={down} aqua={killedFails}/{healed} ({aqWhy}/{qs.Beasts.Heals})", "levels");
        }

        // ---- 23. the slice's spaces and the chain to Pyre
        {
            StoryFlags.ClearPrefix("household."); StoryFlags.Clear("labyrinth.pyre.known");
            var sl = Blockout.Build(this, "slice_spaces", origin, null, spawnFoes: false);
            await Frames(3);
            var k = (SliceKit)sl.Kit;
            string roomsWhy = $"{sl.Data.Errors.Count}/{sl.Data.Rooms.Count}/{k.Spots.Count}";
            bool rooms = sl.Data.Errors.Count == 0 && sl.Data.Rooms.Count == 6 && k.Spots.Count == 8;
            string talked = ""; k.Talked += id => talked = id;
            k.IsNight = () => false;
            var brin = k.Spots.First(s => s.Id == "sl_door_brin");
            k.Feet = brin.At; k.Step(0.1f);
            bool door = k.Talk.Running && k.Talk.Id == "a1_door_brin";
            k.Talk.Through(); k.Step(0.1f);
            bool doorDone = talked == "a1_door_brin" && brin.Done;
            var tovik = k.Spots.First(s => s.Id == "sl_door_tovik");
            k.Feet = tovik.At; k.Step(0.1f);
            bool dayShut = !k.Talk.Running && !tovik.Body.Visible;
            k.IsNight = () => true; k.Step(0.1f);
            bool night = k.Talk.Running && k.Talk.Id == "a1_door_tovik";
            k.Talk.Through(); k.Step(0.1f);
            k.Feet = k.CotsAt; k.Step(0.1f, true);
            bool slept = k.Sleeps == 1 && Mathf.IsEqualApprox(CityClock.Hour, 7f, 0.05f);
            var job = k.Spots.First(s => s.Id == "sl_brin_job");
            bool needs = StoryFlags.Has("household.brin") || !k.Spots.First(s => s.Id == "sl_brin_job").Done;
            var shut = sl.Doors["sl_oven_door"];
            bool closed = !shut.Open;
            k.Feet = k.StoneAt; k.Step(0.1f); k.Step(0.1f, true);
            bool stone = k.Talk.Running && k.Talk.Id == "a1_awaken";
            k.Talk.Through(); k.Step(0.1f);
            bool known = StoryFlags.Has("labyrinth.pyre.known") && shut.Open;
            bool toPyre = false; k.ToPyre += () => toPyre = true;
            k.Feet = k.OvenDoorAt + sl.GlobalBasis * new Vector3(0, 0.1f, 0.3f); k.Step(0.1f, false);
            sl.QueueFree(); await Frames(2);
            // in Pyre: reaching the Keeper's room sets the walk, the last Echo sets the echo flag (the first word of its "sets")
            StoryFlags.ClearPrefix("labyrinth.");
            var py = Blockout.Build(this, "pyre", origin, null, spawnFoes: false);
            await Frames(3);
            py.Track(py.Entry(py.Data.Keeper.Id) + Vector3.Up * 0.5f + py.GlobalBasis * new Vector3(0, 0, 2f), 0.1f);
            bool walk = StoryFlags.Has("labyrinth.pyre.walk");
            var r6 = py.Echoes.First(e => e.Room.Id == "pyre_r6");
            r6.Begin(); for (int i = 0; i < 80 && r6.Now != EchoWalker.State.Done; i++) r6.Step(0.5f);
            bool echo = StoryFlags.Has("labyrinth.pyre.echo") && !StoryFlags.All.Any(f => f.Contains(' '));
            py.QueueFree(); await Frames(2);
            bool chain = BlockoutScene.SliceNext["festival"] == "slice_spaces" && BlockoutScene.SliceNext["slice_spaces"] == "pyre";
            StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("household."); StoryFlags.ClearPrefix("record."); StoryFlags.Clear("aging.adult"); CityClock.Reset();
            Check(rooms && door && doorDone && dayShut && night && slept && needs && closed && stone && known && toPyre && walk && echo && chain,
                "levels (slice spaces): the shelter's household doors play their talks once (Tovik's only at night), a cot sleeps to 07:00, the temple stone plays the Awakening and its labyrinth.pyre.known opens the Observatory's oven door, which goes on to Pyre; in Pyre the Keeper's room sets the walk and the last Echo sets the echo flag; --slice chains the Festival, these spaces and Pyre",
                $"rooms={rooms} ({roomsWhy}) door={door}/{doorDone} tovik={dayShut}/{night} cot={slept} stone={closed}/{stone}/{known} pyre={toPyre} walk={walk} echo={echo} chain={chain}", "levels");
        }
    }
}
