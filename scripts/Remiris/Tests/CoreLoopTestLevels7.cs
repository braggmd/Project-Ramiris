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
            bool rooms = sl.Data.Errors.Count == 0 && sl.Data.Rooms.Count == 6 && k.Spots.Count == 11;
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

    async Task OriginTests(Vector3 origin)
    {
        // ---- 24. the three origins: each one's own space on the same spot, its pieces, its talk on the way out
        string was = WorldState.Get("origin");
        var why = new System.Text.StringBuilder();
        bool ok = true;
        var need = new System.Collections.Generic.Dictionary<string, string[]>
        {
            ["family"] = new[] { "family_door", "parent" },
            ["orphan"] = new[] { "orphan_gate", "shelter_kid", "rope_stall", "names_wall" },
            ["escaped"] = new[] { "escaped_door", "tally_wall" },
        };
        foreach (var o in FestivalCourse.Origins)
        {
            StoryFlags.ClearPrefix("fest.");
            WorldState.Set("origin", o);
            var lv = Blockout.Build(this, "festival", origin, null, spawnFoes: false);
            await Frames(3);
            var c = lv.Course;
            string talks = "";
            c.DoorTalk += id => talks += id + ",";
            float? floor = FloorY(c.W(60f, 10.5f, 2f));
            bool pieces = need[o].All(c.Pieces.ContainsKey) && need.Where(kv => kv.Key != o).SelectMany(kv => kv.Value).All(id => !c.Pieces.ContainsKey(id));
            bool tally = o != "escaped" || c.TallyMarks == 15;
            bool alone = o != "escaped" || !c.Pieces.Values.Any(p => (string)p.GetMeta("kind") == "npc" && (string)p.GetMeta("beat") == "origin_family");
            foreach (var b in c.Beats.Take(2)) c.Step(c.W(b.At.X, b.At.Y, 0.1f), 0.05f, false);
            bool talk = talks == "pro_origin_" + o + ",";
            bool one = c.Origin == o && floor is { } f && Mathf.Abs(f - origin.Y) < 0.3f && pieces && tally && alone && talk;
            why.Append($"{o}={one}({c.Origin}/{floor}/{pieces}/{tally}/{alone}/{talks}) ");
            ok &= one;
            lv.QueueFree(); await Frames(2);
        }
        WorldState.Set("origin", was);
        StoryFlags.ClearPrefix("fest.");
        Check(ok, "levels (origins): the New Game origin picks the space the Festival starts in: the family flat with the parent, the orphan's shelter yard (fountain, rope stall third, the names wall, the shelter kid) or the escaped player's hiding room (the tally of fifteen, nobody else); leaving it plays that origin's talk",
            why.ToString(), "levels");
    }

    async Task Act2SpacesTests(Vector3 origin)
    {
        // ---- 25. the Act 2 spaces: one room per hub and talk place, every talk file there, household talks only for the player's own
        StoryFlags.ClearPrefix("household."); StoryFlags.Set("household.pell");
        var lv = Blockout.Build(this, "act2_spaces", origin, null, spawnFoes: false);
        await Frames(3);
        var k = (SliceKit)lv.Kit;
        bool rooms = lv.Data.Errors.Count == 0 && lv.Data.Rooms.Count == 11;
        var missing = k.Spots.Where(sp => !FileAccess.FileExists("res://data/dialogue/" + sp.Talk + ".json")).Select(sp => sp.Talk).ToList();
        var brin = k.Spots.First(sp => sp.Id == "a2_winter_brin");
        k.Feet = brin.At; k.Step(0.1f);
        bool notBrin = !k.Talk.Running;
        var pell = k.Spots.First(sp => sp.Id == "a2_winter_pell");
        k.Feet = pell.At; k.Step(0.1f);
        bool isPell = k.Talk.Running && k.Talk.Id == "a2_winter_pell";
        k.Talk.Through(); k.Step(0.1f);
        var gate = k.Spots.First(sp => sp.Id == "a2_choke3");
        k.Feet = gate.At; k.Step(0.1f);
        bool choke = k.Talk.Running && k.Talk.Id == "a2_choke3_moment";
        k.Talk.Through(); k.Step(0.1f);
        lv.QueueFree(); await Frames(2);
        StoryFlags.ClearPrefix("household."); StoryFlags.ClearPrefix("record."); StoryFlags.ClearPrefix("lattice."); StoryFlags.ClearPrefix("wade."); StoryFlags.ClearPrefix("moment."); StoryFlags.ClearPrefix("road_gift.");
        Check(rooms && missing.Count == 0 && notBrin && isPell && choke,
            "levels (Act 2 spaces): eleven rooms for Act 2's hub and talk places (household in winter, wall gate, trophy market, Reach camp, Dustveil cells, Listening Well, Mender's lab, tavern, Preview Chamber, crane line, Spine gate); every talk is a real file; household talks play only for the player's own household",
            $"rooms={rooms} ({lv.Data.Errors.Count}/{lv.Data.Rooms.Count}) missing={string.Join(",", missing)} brin={notBrin} pell={isPell} choke={choke}", "levels");
    }

    async Task NorthRegionTests(Vector3 origin)
    {
        // ---- 26. the north region: the lake, the Groves round it, the clearings' talks, the Chime Storm hollow
        StoryFlags.ClearPrefix("companion.kaelin");
        var lv = Blockout.Build(this, "overworld_north", origin, null, spawnFoes: false);
        await Frames(3);
        var k = (GrovesKit)lv.Kit;
        bool built = lv.Data.Errors.Count == 0 && lv.Data.Rooms.Count == 10 && lv.OpenGround.Size.X > 3000f && k.Trees > 300 && k.Road.Count == 4;
        var mm = ((MultiMeshInstance3D)lv.GetNode("Groves")).Multimesh;
        bool clear = true;
        for (int i = 0; i < mm.InstanceCount; i++) { var t = mm.GetInstanceTransform(i).Origin; if (new Vector2(t.X, t.Z).DistanceTo(k.LakeAt) < k.LakeRadius || lv.Data.Rooms.Any(r => new Vector2(t.X - r.At.X, t.Z - r.At.Z).Length() < r.Radius)) { clear = false; break; } }
        bool lake = lv.GetNodeOrNull("Kit_GrovesKit") != null || k.GetNodeOrNull("Lake") != null;
        var missing = k.Spots.Where(sp => !FileAccess.FileExists("res://data/dialogue/" + sp.Talk + ".json")).Select(sp => sp.Talk).ToList();
        var test = k.Spots.First(sp => sp.Id == "gr_kaelin_test");
        k.Feet = test.At; k.Step(0.1f);
        bool gated = !k.Talk.Running;
        var meet = k.Spots.First(sp => sp.Id == "gr_kaelin_meet");
        k.Feet = meet.At; k.Step(0.1f);
        bool met = k.Talk.Running && k.Talk.Id == "a3_kaelin_meet";
        k.Talk.Through(); k.Step(0.1f);
        bool calm = !k.ChimeStorm;
        k.Feet = k.Clearings["gr_storm"] + Vector3.Up * 0.5f + lv.GlobalBasis * new Vector3(60f, 0, 0); k.Step(0.1f);
        bool storm = k.ChimeStorm;
        lv.QueueFree(); await Frames(2);
        StoryFlags.ClearPrefix("companion.kaelin");
        Check(built && clear && lake && missing.Count == 0 && gated && met && calm && storm,
            "levels (north region): the Twin Mirrors with its dam, the grove road up the west shore to the Wardens' village, woods everywhere else and never in the lake or a clearing; each clearing's talk is a real file and plays (Kaelin's test only after meeting him); the storm hollow's reach brings a Chime Storm",
            $"built={built} ({lv.Data.Errors.Count}/{lv.Data.Rooms.Count}/{k.Trees}/{k.Road.Count}) clear={clear} lake={lake} missing={string.Join(",", missing)} kaelin={gated}/{met} storm={calm}/{storm}", "levels");
    }
}
