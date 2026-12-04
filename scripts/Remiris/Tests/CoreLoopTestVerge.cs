using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 world chemistry (OPTION, 12/04): the Verge's raid fires and ember beds, the weather's road hazards and the
/// Rabbit Folk valley's straw and hay (Levels/LevelChemistryVerge.cs). Tag chem.</summary>
public partial class CoreLoopTest
{
    async Task VergeChemTests()
    {
        bool wasRain = Remiris.Field.WeatherHooks.Raining;
        Remiris.Field.WeatherHooks.Raining = false;
        string raided0 = WorldState.Get("settle.hollin_farm.state"), burned0 = WorldState.Get("settle.two_wells.state");
        WorldState.Set("settle.hollin_farm.state", "raided");
        WorldState.Set("settle.two_wells.state", "burned");
        WorldState.Set("settle.hollin_farm.doused", "");
        // ---- the raid cycle reads the doused mark: rebuilding a day short instead of burned; no mark, burned
        {
            WorldState.Set("settle.hollin_farm.state", "raided"); WorldState.Set("settle.hollin_farm.doused", 3);
            RaidCycle.RaidNight("hollin_farm", live: false, defended: false);
            bool saved = RaidCycle.StateOf("hollin_farm") == "rebuilding" && WorldState.GetInt("settle.hollin_farm.days") == RaidCycle.RebuildDays - 1 && WorldState.Get("settle.hollin_farm.doused").Length == 0;
            WorldState.Set("settle.hollin_farm.state", "raided");
            RaidCycle.RaidNight("hollin_farm", live: false, defended: false);
            bool burnt = RaidCycle.StateOf("hollin_farm") == "burned";
            Check(saved && burnt,
                "verge chemistry the raid cycle reads a doused raid: a settlement whose fires were all put out skips burned and starts rebuilding a day short; without it, it burns",
                $"saved={saved} burnt={burnt}", "chem");
        }
        WorldState.Set("settle.hollin_farm.state", "raided");
        ElementWorld.Reset();
        Blockout lv = null, rv = null;
        try
        {
            lv = Blockout.Build(this, "world", new Vector3(-48000f, 0f, -40000f), null, spawnFoes: false);
            await Frames(4);
            var lc = lv.Chemistry; var k = (RegionKit)lv.Kit;

            // ---- the raid night: every third house burns; Aqua on them all, and the settlement is written down as doused
            var fires = lc.RaidFires.GetValueOrDefault("hollin_farm");
            bool burning = fires is { Count: > 0 } && fires.All(f => f.Burning);
            var glows = (fires ?? new()).Where(lc.RaidLights.ContainsKey).Select(f => lc.RaidLights[f]).ToList();
            bool glowOn = glows.Count > 0 && glows.Count == fires.Count && glows.All(g => g.Visible);
            foreach (var f in fires ?? new()) ElementWorld.ApplyStimulusAt(f.Center, Stimulus.Wet, 2f, 4f, P);
            await Frames(75);
            bool doused = fires != null && fires.All(f => !f.Burning) && WorldState.Get("settle.hollin_farm.doused").Length > 0;
            bool glowOff = glows.All(g => !g.Visible);
            Check(burning && doused && glowOn && glowOff,
                "verge chemistry a raided settlement has every third house burning (its glow lighting the yard) when the region opens, and Aqua on them all puts the glow out and writes the settlement down as doused",
                $"fires={fires?.Count} burning={burning} doused={doused} glows={glows.Count} on={glowOn} off={glowOff}", "chem");

            // ---- a burned settlement smoulders: in a wind an ember bed sparks the grass downwind; wet ground puts it out
            var beds = lc.Smoulders.Where(s => s.Settle == "two_wells").ToList();
            bool ash = beds.Count == 3 && ElementWorld.CellAt(beds[0].At) is { Now: Surface.Ash };
            var bed = beds.FirstOrDefault();
            bool spark = false, still = false, wetOut = false;
            if (bed != null)
            {
                ElementWorld.Paint(bed.At + new Vector3(8f, 0f, 0f), new Vector2(10f, 6f), Surface.Grass, true);
                ElementWorld.Grid.Wind = Vector2.Zero;
                int s0 = lc.SmoulderSparks;
                lc.SmoulderStep(500f);
                still = lc.SmoulderSparks == s0;
                ElementWorld.Grid.Wind = new Vector2(2f, 0f);
                lc.SmoulderStep(500f);
                spark = lc.SmoulderSparks > s0 && ElementWorld.Grid.In(bed.At + new Vector3(8f, 0f, 0f), 6f).Any(c => c.Burning);
                ElementWorld.ApplyStimulusAt(beds[1].At, Stimulus.Wet, 1.5f, 1.5f, P);
                lc.SmoulderStep(0.1f);
                wetOut = beds[1].Out && !beds[2].Out;
                ElementWorld.Grid.Wind = Vector2.Zero;
            }
            Check(ash && still && spark && wetOut,
                "verge chemistry a burned settlement's frames stand on ash with three ember beds: in still air they hold, in a wind one sparks the grass downwind, and wet ground puts a bed out for good",
                $"beds={beds.Count} ash={ash} still={still} spark={spark} wet={wetOut}", "chem");

            // ---- road hazards: the weather picks one and puts it in the road ahead
            var road = k.Roads.First(r => r.Count > 1);
            var mid = (road[0] + road[1]) * 0.5f;
            var onRoad = LevelChemistry.RoadAhead(k, mid + new Vector3(3f, 0f, 3f), 60f);
            LevelChemistry.HazardWeatherOverride = "snow";
            string snowKind = lc.HazardFor();
            LevelChemistry.HazardWeatherOverride = null;
            var spots = new[] { "storm", "rain", "snow", "gale", "dry_wind" };
            var made = spots.Select((w, i) => (w, kind: lc.RoadHazard(w, road[0] + (road[1] - road[0]).Normalized() * (i * 30f + 10f)), at: lc.LastHazardAt)).ToList();
            await Frames(2);
            var tree = lv.FindChild("StruckTree", true, false) as Node3D;
            bool storm = tree != null && ElementWorld.FindBreakable(tree) is { Burning: true };
            bool ford = ElementWorld.CellAt(made[1].at) is { Now: Surface.Water };
            bool ice = ElementWorld.Slippery(made[2].at);
            bool bough = lv.FindChild("FallenBough", true, false) is Node3D fb && ElementWorld.FindBreakable(fb) != null;
            bool grass = made[4].kind == "grass_fire" && ElementWorld.Grid.In(made[4].at, 20f).Any(c => c.Burning);
            Check(onRoad != null && snowKind == "snow" && storm && ford && ice && bough && grass && lc.HazardsRun == 5,
                "verge chemistry road hazards follow the weather: a storm's struck tree burns by the road, rain floods a ford across it, snow ices a stretch, a gale drops a bough across it, and a dry wind runs a grass fire at it",
                $"road={onRoad != null} pick={snowKind} storm={storm} ford={ford} ice={ice} bough={bough} grass={grass} run={lc.HazardsRun}", "chem");

            // ---- the road events' Lightning in the hay: it really burns, and putting the fire out resolves the event
            var hayAt = road[0] + (road[1] - road[0]).Normalized() * 200f;
            string ended = "";
            void OnEnd(string id, string how) => ended = id + ":" + how;
            Remiris.Systems.RoadEvents.Ended += OnEnd;
            Remiris.Systems.RoadEvents.Finish("lapsed");
            Remiris.Systems.RoadEvents.Start("storm_fire", lv, hayAt, null, 2, CityClock.Day);
            lc.RoadEventWorld();
            bool lit = lc.RoadEventStaged == "struck_tree";
            lc.RoadEventWorld();   // no frames here: the RoadWatch would lapse an event with no player near
            foreach (var t in lv.FindChildren("StruckTree", "", true, false).OfType<Node3D>()) if (ElementWorld.FindBreakable(t) is { } tb) { tb.Receive(Stimulus.Wet, 2f, P, Vector3.Zero); }
            for (int i = 0; i < 4; i++) ElementWorld.ApplyStimulusAt(hayAt + lv.GlobalBasis.X * 5f, Stimulus.Wet, 2f, 6f, P);
            lc.RoadEventWorld();
            Remiris.Systems.RoadEvents.Ended -= OnEnd;
            bool helped = ended == "storm_fire:helped" && Remiris.Systems.RoadEvents.Live.Length == 0;
            if (Remiris.Systems.RoadEvents.Live.Length > 0) Remiris.Systems.RoadEvents.Finish("lapsed");
            Check(lit && helped,
                "verge chemistry the road events' Lightning in the hay gets a real fire by the road, and putting it out with Aqua resolves the event as helped",
                $"staged={lit} ended={ended}", "chem");

            // ---- burn risk: dry brush in a drought wind is ready to go; rain makes it nothing
            var brushAt = made[0].at + lv.GlobalBasis.X * 5f;
            ElementWorld.Grid.CatchScale = 1.5f; ElementWorld.Grid.Wind = new Vector2(2f, 0f);
            float dry = LevelChemistry.BurnRisk(brushAt);
            ElementWorld.Raining = true;
            float wet = LevelChemistry.BurnRisk(brushAt);
            ElementWorld.Raining = false; ElementWorld.Grid.CatchScale = 1f; ElementWorld.Grid.Wind = Vector2.Zero;
            Check(dry > 0.7f && wet == 0f,
                "verge chemistry burn risk reads the land: brush in a drought wind is near tinder, the same brush in rain won't burn",
                $"dry={dry:0.00} rain={wet:0.00}", "chem");
            lv.QueueFree(); lv = null; ElementWorld.Reset(); await Frames(2);

            // ---- the Rabbit Folk valley: straw-thatched posts, dry grass on the runs, winter hay; fire gives a sneak away
            rv = Blockout.Build(this, "rabbit_valley", new Vector3(-48000f, 0f, -44000f), null, spawnFoes: false);
            await Frames(4);
            var vc = rv.Chemistry; var wk = (WarrenKit)rv.Kit;
            var railW = wk.FindChild("RunsRailW", true, false) as Node3D; var railE = wk.FindChild("RunsRailE", true, false) as Node3D;
            var runs = railW != null && railE != null ? (railW.GlobalPosition + railE.GlobalPosition) * 0.5f : Vector3.Zero;
            bool runsDry = ElementWorld.CellAt(runs with { Y = rv.GlobalPosition.Y + 0.02f }) is { Now: Surface.Brush };
            bool built = vc.Thatch.Count == wk.Posts.Count && wk.Posts.Count > 0 && vc.Hay.Count == 4 && runsDry;
            bool quiet = !wk.Heard;
            vc.Thatch[0].Ignite(P);
            await Frames(75);
            bool heard = wk.Heard;
            vc.Hay[0].Break();
            bool hay = WorldState.GetInt("rf.hay.burned") == 1;
            Check(built && quiet && heard && hay,
                "verge chemistry the Rabbit Folk valley: the Listener posts are straw-thatched, the outer runs carry dry grass, the Warren's winter hay stands by the mouth; a fire by a post gives a sneak away, and burnt hay is written down",
                $"thatch={vc.Thatch.Count}/{wk.Posts.Count} hay={vc.Hay.Count} runs={runsDry} quiet={quiet} heard={heard} hayLost={hay}", "chem");
            while (wk.Talk.Running) { wk.Talk.Through(); wk.Step(0.05f); }
            // the Warren on burnt hay (story's rf_hay_lost / rf_hay_gone): one talk on the next arrival at the mouth
            if (Dialogue.Ids().Contains("rf_hay_lost"))
            {
                StoryFlags.Clear("rf.hay.lost.told"); StoryFlags.Clear("rf.hay.gone.told");
                wk.Feet = rv.ToGlobal(new Vector3(0f, 0f, wk.MouthZ + 10f));
                wk.Step(0.1f);
                string said = wk.Talk.Id;
                bool lost = wk.Talk.Running && said == "rf_hay_lost";
                while (wk.Talk.Running) wk.Talk.Through();
                wk.Step(3f);
                bool once = !wk.Talk.Running;
                Check(lost && once,
                    "verge chemistry burnt winter hay: the next arrival at the burrow mouth plays the Warren's rf_hay_lost once",
                    $"said={said} once={once}", "chem");
                StoryFlags.Clear("rf.hay.lost.told"); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "rf.hay.owed="); StoryFlags.Clear("rf.hay.scorned");
            }
        }
        finally
        {
            LevelChemistry.HazardWeatherOverride = null;
            if (lv != null && IsInstanceValid(lv)) lv.QueueFree();
            if (rv != null && IsInstanceValid(rv)) rv.QueueFree();
            WorldState.Set("settle.hollin_farm.state", raided0); WorldState.Set("settle.two_wells.state", burned0);
            WorldState.Set("settle.hollin_farm.doused", ""); WorldState.Set("rf.hay.burned", ""); StoryFlags.Clear("settle.hollin_farm.doused_once");
            ElementWorld.Reset(); Remiris.Field.WeatherHooks.Raining = wasRain;
            await Frames(2);
        }
    }
}
