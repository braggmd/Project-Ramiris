using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;
using Remiris.Systems;
using Attr = Remiris.Skills.Attr;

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
            bool rooms = sl.Data.Errors.Count == 0 && sl.Data.Rooms.Count == 11 && k.Spots.Count == 19;   // story lane 12/09: + roofs, lanes, rail, west gate, Crowns road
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
            var py = Blockout.Build(this, "pyre", origin, P, spawnFoes: false);
            await Frames(3);
            py.Track(py.Entry(py.Data.Keeper.Id) + Vector3.Up * 0.5f + py.GlobalBasis * new Vector3(0, 0, 2f), 0.1f);
            bool walk = StoryFlags.Has("labyrinth.pyre.walk");
            var r6 = py.Echoes.First(e => e.Room.Id == "pyre_r6");
            r6.Begin();
            for (int i = 0; i < 40; i++) r6.Step(0.5f);
            if (r6.Now != EchoWalker.State.Done && r6.Figures.Count > 0) P.TeleportTo(r6.Figures[0].GlobalPosition, 0f);
            for (int i = 0; i < 20 && r6.Now != EchoWalker.State.Done; i++) r6.Step(0.5f);
            bool echo = StoryFlags.Has("labyrinth.pyre.echo") && !StoryFlags.All.Any(f => f.Contains(' '));
            py.QueueFree(); await Frames(2);
            bool chain = BlockoutScene.SliceNext["festival"] == "slice_spaces" && BlockoutScene.SliceNext["slice_spaces"] == "pyre";
            StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("household."); StoryFlags.ClearPrefix("record."); StoryFlags.Clear("aging.adult"); CityClock.Reset();
            Check(rooms && door && doorDone && dayShut && night && slept && needs && closed && stone && known && toPyre && walk && echo && chain,
                "levels (slice spaces): the shelter's household doors play their talks once (Tovik's only at night), a cot sleeps to 07:00, the temple stone plays the Awakening and its labyrinth.pyre.known opens the Observatory's oven door, which goes on to Pyre; in Pyre the Keeper's room sets the walk and the last Echo sets the echo flag; --slice chains the Festival, these spaces and Pyre",
                $"rooms={rooms} ({roomsWhy}) door={door}/{doorDone} tovik={dayShut}/{night} cot={slept} stone={closed}/{stone}/{known} pyre={toPyre} walk={walk} echo={echo} chain={chain}", "levels");
        }

        // ---- 23b. story lane 12/09: the teen job's roofs, the Guard in the crowd, the gate post, the shrine rest and the road west
        {
            StoryFlags.ClearPrefix("household."); StoryFlags.ClearPrefix("labyrinth."); StoryFlags.Clear("scene.a1_job_brin"); StoryFlags.Clear("scene.a1_job_brin_pay");
            Remiris.Systems.LawDriver.Load();
            float heat0 = Remiris.Systems.LawDriver.Heat;
            var sl = Blockout.Build(this, "slice_spaces", origin, null, spawnFoes: false);
            await Frames(3);
            var k = (SliceKit)sl.Kit;
            bool built = k.RoofsBuilt == 6 && k.CrowdBuilt >= 6 && SliceKit.OpenSky.All(r => !SliceKit.Indoors(r)) && SliceKit.Indoors("sl_shelter")
                && sl.Data.RoomById("sl_observatory") != null && k.RailCarAt != Vector3.Zero;
            var guard = k.Spots.First(s => s.Id == "sl_job_warned");
            var post = k.Spots.First(s => s.Id == "sl_gate_post");
            k.Feet = guard.At; k.Step(0.1f);
            bool shutBefore = !k.Talk.Running;   // no job taken yet: the Guard lets the player by
            StoryFlags.Set("household.brin");
            var job = k.Spots.First(s => s.Id == "sl_brin_job");
            k.Feet = job.At; k.Step(0.1f);
            bool jobTalk = k.Talk.Running && k.Talk.Id == "a1_job_brin";
            k.Talk.Through(); k.Step(0.1f);
            k.Feet = guard.At; k.Step(0.1f);
            bool warned = k.Talk.Running && k.Talk.Id == "a1_job_warned";
            k.Talk.Through(); k.Step(0.1f);
            bool law = k.Warnings == 1 && Remiris.Systems.LawDriver.Heat > heat0;
            k.Feet = post.At; k.Step(0.1f);
            bool paid = k.Talk.Running && k.Talk.Id == "a1_job_brin_pay";
            k.Talk.Through(); k.Step(0.1f);
            bool rested = false; k.Rested += () => rested = true;
            var shrine = k.Spots.First(s => s.Id == "sl_shrine_keeper");
            k.Feet = shrine.At; k.Step(0.1f); k.Talk.Through(); k.Step(0.1f);
            // the road west: the car waits for the Awakening, then rides to the west gate
            k.Feet = k.RailCarAt; k.Step(0.1f, true);
            bool chained = k.Rides == 0;
            StoryFlags.Set("labyrinth.pyre.known");
            k.Step(0.1f); k.Step(0.1f, true);
            k.DebugRideNow(); k.Step(0.1f);
            sl.SpawnAt("sl_gate_rail_stop", out var stop, out _);
            bool rode = k.Rides == 1 && k.Feet is { } f && f.DistanceTo(stop) < 0.5f;
            var sergeant = k.Spots.First(s => s.Id == "sl_gate_sergeant");
            k.Feet = sergeant.At; k.Step(0.1f);
            bool gate = k.Talk.Running && k.Talk.Id == "a1_west_gate";
            k.Talk.Through(); k.Step(0.1f);
            sl.QueueFree(); await Frames(2);
            StoryFlags.ClearPrefix("household."); StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("record."); StoryFlags.ClearPrefix("scene.a1_");
            WorldState.Set("law.heat", 0); WorldState.Set("wanted", 0); WorldState.Set("law.rep.civic_heart.disorder", "");
            Check(built && shutBefore && jobTalk && warned && law && paid && rested && chained && rode && gate,
                "levels (slice, story lane 12/09): Brin's teen job has a roof way (ladder and six roofs) beside a packed street; the King's Guard in the crowd's gap stops the player only once the job is taken, and shoving past reports disorder; the gate post pays; the shrine rests (save); the Ring line car waits for the Awakening, then rides to the west gate, where the gate sergeant talks",
                $"built={built} (roofs {k.RoofsBuilt}, crowd {k.CrowdBuilt}) guard={shutBefore}/{warned} job={jobTalk} law={law} (warnings {k.Warnings}, heat {Remiris.Systems.LawDriver.Heat}) paid={paid} rested={rested} rail={chained}/{rode} gate={gate}", "levels");
        }

        // ---- 23c. story lane 12/09: the Warrenrow lanes, the other households' teen jobs
        {
            var why = new System.Text.StringBuilder();
            bool ok = true;
            foreach (var house in new[] { "pell", "rook", "tovik" })
            {
                StoryFlags.ClearPrefix("household."); StoryFlags.ClearPrefix("scene.a1_job_"); StoryFlags.ClearPrefix("quest.main_sc_1_05.");
                StoryFlags.Set("household." + house);
                var sl = Blockout.Build(this, "slice_spaces", origin, null, spawnFoes: false);
                await Frames(3);
                var k = (SliceKit)sl.Kit;
                var job = k.Spots.First(s => s.Id == $"sl_{house}_job");
                k.Feet = job.At; k.Step(0.1f);
                bool talk = k.Talk.Running && k.Talk.Id == $"a1_job_{house}";
                k.Talk.Through(); k.Step(0.1f);
                bool lane = false; string pay = "";
                if (house == "pell")
                {
                    k.Feet = k.ArchivistAt + new Vector3(2f, 0f, 0f); k.Step(0.1f);
                    k.Feet = k.ArchivistAt + new Vector3(0.5f, 0f, 0f); k.Step(0.05f);   // 30 m/s: running
                    bool sent = k.Hushes == 1 && k.Feet is { } f && f.DistanceTo(k.StacksDoor) < 0.5f;
                    k.Feet = k.ArchivistAt + new Vector3(2f, 0f, 0f); k.Step(0.1f);
                    k.Feet = k.ArchivistAt + new Vector3(1.9f, 0f, 0f); k.Step(0.1f);   // 1 m/s: walking
                    lane = sent && k.Hushes == 1;
                    pay = "sl_tax_clerk";
                }
                else if (house == "rook")
                {
                    k.Feet = k.LockboxAt + new Vector3(0f, 0f, -1f); k.Step(0.1f, true);
                    bool seen = k.RookSeen == 1 && !StoryFlags.Has("quest.main_sc_1_05.parcel");
                    k.Feet = k.LockboxAt + new Vector3(0f, 0f, -1f);
                    for (int i = 0; i < 200 && !k.GuardTurned; i++) k.Step(0.1f);
                    bool turned = k.GuardTurned;
                    k.Step(0.01f, true);
                    lane = seen && turned && StoryFlags.Has("quest.main_sc_1_05.parcel");
                    pay = "sl_rook_pay";
                }
                else
                {
                    k.Feet = k.OldMan.GlobalPosition + new Vector3(1f, 0f, 0f); k.Step(0.1f);
                    bool follows = k.OldManFollowing;
                    var from = k.Feet.Value;
                    for (int i = 0; i <= 60; i++) { k.Feet = from.Lerp(k.GreenDoorAt, i / 60f); k.Step(1f); }
                    k.Step(0.1f);
                    lane = follows && StoryFlags.Has("quest.main_sc_1_05.home") && k.OldMan.GlobalPosition.DistanceTo(k.GreenDoorAt) < 4f;
                    pay = "sl_tovik_pay";
                }
                var paySpot = k.Spots.First(s => s.Id == pay);
                k.Feet = paySpot.At; k.Step(0.1f);
                bool paid = k.Talk.Running && k.Talk.Id == $"a1_job_{house}_pay";
                k.Talk.Through(); k.Step(0.1f);
                ok &= talk && lane && paid;
                why.Append($"{house}: talk={talk} lane={lane} paid={paid} (hush {k.Hushes}, seen {k.RookSeen}); ");
                sl.QueueFree(); await Frames(2);
            }
            StoryFlags.ClearPrefix("household."); StoryFlags.ClearPrefix("scene.a1_job_"); StoryFlags.ClearPrefix("quest.main_sc_1_05.");
            Check(ok,
                "levels (slice, story lane 12/09): the other households' teen jobs play in the Warrenrow lanes: Pell's ledger through the stacks (running near the archivist sends you back), Rook's lockbox (taken only while the Guard turns for the cart bell), Tovik's old man walked home to the green door; each pays at its own spot",
                why.ToString(), "levels");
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
            bool alone = o != "escaped" || !c.Pieces.Values.Any(p => (string)p.GetMeta("kind", "") == "npc" && (string)p.GetMeta("beat", "") == "origin_family");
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

        // v10 art (12/04): the escape's streets have houses, and none of them stands on a beat, a door or the route
        {
            var lv = Blockout.Build(this, "festival", origin, null, spawnFoes: false);
            await Frames(3);
            var c = lv.Course;
            var houses = c.FindChildren("*House*", "", true, false).OfType<CsgBox3D>().Where(h => (h.UseCollision || h.GetNodeOrNull<StaticBody3D>("Solid") != null) && h.Size.Y >= 6f).ToList();   // perf 0012: houses collide through a box body
            string hit = "";
            foreach (var b in c.Beats)
                foreach (var h in houses)
                {
                    var l = h.ToLocal(c.W(b.At.X, b.At.Y, 1f));
                    var half = h.Size * 0.5f + new Vector3(0.6f, 0f, 0.6f);
                    if (Mathf.Abs(l.X) < half.X && Mathf.Abs(l.Y) < half.Y && Mathf.Abs(l.Z) < half.Z) hit += $"{b.Data.Id} in {h.Name}; ";
                }
            bool dressed = !Remiris.Art.ProxyArt.On || c.HousePieces > 0;
            Check(c.Houses >= 30 && houses.Count >= c.Houses && hit == "" && dressed,
                "levels (festival streets): houses line the escape's streets and the plaza edge, clear of every beat spot; with the art set on they wear the Ring's kit",
                $"{c.Houses} houses, {c.HousePieces} pieces, on beats: {(hit == "" ? "none" : hit)}", "levels");
            lv.QueueFree(); await Frames(2);
        }

        // v10 art (12/04): Act 1's city rooms wear a kit; walls with a door cut are dressed round the opening
        if (Remiris.Art.ProxyArt.On)
        {
            var lv = Blockout.Build(this, "slice_spaces", origin, null, spawnFoes: false);
            await Frames(3);
            var walls = lv.FindChildren("Wall*", "", true, false).OfType<CsgBox3D>().ToList();
            int dressed = walls.Count(w => w.Layers == 0 && w.GetChildren().Any(c => c.HasMeta(Remiris.Art.ProxyArt.ProxyMeta)));
            int holed = walls.Count(w => w.GetNodeOrNull("DoorHole") != null && w.Layers == 0);
            bool doorOpen = walls.Where(w => w.GetNodeOrNull("DoorHole") is CsgBox3D).All(w =>
            {
                var h = w.GetNode<CsgBox3D>("DoorHole");
                return !w.GetChildren().OfType<Node3D>().Where(c => c.HasMeta(Remiris.Art.ProxyArt.ProxyMeta))
                    .Any(c => Mathf.Abs((w.Size.X >= w.Size.Z ? c.Position.X : c.Position.Z) - (w.Size.X >= w.Size.Z ? h.Position.X : h.Position.Z)) < 0.2f && c.Position.Y > h.Position.Y - h.Size.Y * 0.5f - 0.05f && c.Position.Y < h.Position.Y + h.Size.Y * 0.5f - 0.05f);
            });
            var kit = lv.FindChildren("*", "", true, false).OfType<SliceKit>().FirstOrDefault();
            int cots = kit?.FindChildren("Cot_*", "", true, false).OfType<CsgBox3D>().Count(c => c.Layers == 0 && c.UseCollision) ?? 0;
            int ceilings = kit?.FindChildren("Ceiling_*", "", false, false).Count ?? 0;
            bool posted = kit?.FindChildren("Post_*", "", true, false).OfType<CsgBox3D>().All(c => c.Layers == 0) ?? false;
            bool stone = kit?.FindChild("AwakenStone", true, false) is CsgBox3D st && st.Layers == 0 && st.UseCollision;
            bool oven = lv.Doors.TryGetValue("sl_oven_door", out var od) && od.Body != null && od.Body.Layers == 0 && od.Body.UseCollision;
            Check(dressed >= 20 && holed >= 6 && doorOpen && cots >= 8 && ceilings == lv.Data.Rooms.Count(r => SliceKit.Indoors(r.Id)) && posted && stone && oven,
                "levels (Act 1 rooms): the city rooms wear timber walls, brick floors and timber ceilings; end walls are dressed round their doors and the doorways stay open; the cots, the Muster post, the waking stone and the oven door are models (blocks keep their collision)",
                $"{dressed} walls dressed, {holed} with a door, doorways open {doorOpen}, {cots} cots, {ceilings} ceilings, post {posted}, stone {stone}, oven door {oven}", "levels");
            lv.QueueFree(); await Frames(2);
        }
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

    async Task OuterRegionTests(Vector3 origin)
    {
        // ---- 27. the edge storm's bands and gaps (pure)
        {
            var was = EdgeStorm.ReefOpen;
            EdgeStorm.ReefOpen = () => false;
            var B = EdgeStorm.Band.None;
            bool bands = EdgeStorm.At(0, -3300).band == B && EdgeStorm.At(0, -3700).band == EdgeStorm.Band.Rotting && EdgeStorm.At(0, -4050).band == EdgeStorm.Band.Hem
                && EdgeStorm.At(-1500, -4150).band == EdgeStorm.Band.WhiteWall && EdgeStorm.At(2000, -4250).band == EdgeStorm.Band.Gone;
            // the SE corner is cut on the diagonal x + z = 5650; the warren gap sits on it (a thin Hem, then land out to Draw)
            bool warren = EdgeStorm.At(3362, 2372).band == EdgeStorm.Band.Hem && EdgeStorm.At(3674, 2684) is { band: EdgeStorm.Band.None, gap.Id: "warren_gap" }
                && EdgeStorm.At(3660, 2370) is { band: EdgeStorm.Band.None, gap.Id: "warren_gap" } && EdgeStorm.At(4133, 3143).band == EdgeStorm.Band.Hem
                && EdgeStorm.At(2160, 3574).band == EdgeStorm.Band.Hem && EdgeStorm.At(2330, 3744).band == EdgeStorm.Band.Gone
                && EdgeStorm.At(4060, 1000).band == EdgeStorm.Band.Hem && EdgeStorm.At(4300, 1000).band == EdgeStorm.Band.Gone;
            bool colony = EdgeStorm.At(-4400, -300) is { band: EdgeStorm.Band.None, gap.Id: "colony_pass" } && EdgeStorm.At(-4950, -300).band == EdgeStorm.Band.Hem && EdgeStorm.At(-4400, 600).band == EdgeStorm.Band.Gone;
            bool reefShut = EdgeStorm.At(-400, 4050).band == EdgeStorm.Band.Currents && EdgeStorm.At(-400, 3500).band == B && EdgeStorm.At(-400, 3850).band == EdgeStorm.Band.Rotting;
            EdgeStorm.ReefOpen = () => true;
            bool reefOpen = EdgeStorm.At(-400, 4800) is { band: EdgeStorm.Band.None, gap.Id: "graveyard_gap" } && EdgeStorm.At(1500, 4050).band == EdgeStorm.Band.Currents;
            EdgeStorm.ReefOpen = was;
            // the bands applied: Hem hurts and strikes, the White Wall slows, past it the flash and white stone; the warren's land sets its flag
            StoryFlags.ClearPrefix("edge.");
            var st = new EdgeStorm { Name = "StormTest" };
            AddChild(st);
            for (int i = 0; i < 300; i++) st.Step(new Vector3(0, 0, -4050), 0.05f);   // 15 s of Hem
            bool hem = st.Taken >= EdgeStorm.HemDps * 14f && st.Strikes >= 2;
            float before = st.Taken;
            for (int i = 0; i < 40; i++) st.Step(new Vector3(0, 0, -4150), 0.05f);
            bool wall = st.Taken > before && st.Slow < 0.85f;
            st.Step(new Vector3(0, 0, -4210), 0.05f);
            bool stone = st.Calcified;
            var st2 = new EdgeStorm { Name = "StormTest2" };
            AddChild(st2);
            st2.Step(new Vector3(3362, 0, 2372), 0.1f); st2.Step(new Vector3(3674, 0, 2684), 0.1f);
            bool found = StoryFlags.Has("edge.gap.rabbit_folk") && st2.Found.Contains("warren_gap");
            bool ids = Godot.FileAccess.GetFileAsString("res://data/world/overworld.json") is var ow && EdgeStorm.Gaps.All(g => ow.Contains("\"" + g.Id + "\"") && ow.Contains(g.Flag));
            st.QueueFree(); st2.QueueFree(); await Frames(1);
            StoryFlags.ClearPrefix("edge.");
            Check(bands && warren && colony && reefShut && reefOpen && hem && wall && stone && found && ids,
                "levels (edge storm): the rotting edge warns, the Hem burns 3/s with lightning, the White Wall burns and slows, past 200 m white stone; the SE corner is cut on the drawn diagonal and the warren gap there is a thin Hem then unmarked land out to Draw, the colony pass stands the storm 900 m out, the reef's gap opens only on the calm night and the sea's currents turn swimmers back; the gaps and flags are overworld.json's",
                $"bands={bands} warren={warren} colony={colony} reef={reefShut}/{reefOpen} hem={hem} ({st.Taken:0}/{st.Strikes}) wall={wall} stone={stone} found={found} ids={ids}", "levels");
        }

        await WorldTests(origin);
        await WorldMapTests(origin);
        await MenusV9Tests();
        await LooseEndsTests(origin);
        await FrontEndTests(origin);
        await BountyTests(origin);
        await LabyrinthPlanTests(origin);
        await RunStatsTests(origin);
        await LootTests(origin);
        await LootArtHookTests();
        await SmithWorkTests();
        SeaFaunaQuestTests();
        RoadEventTests();
        VergeTests();
        CompanionTalkTests();
        await CityWorksTests();
        QuestFlowTests();
        CompletionTests();
        QuestRemixTests();
        QuestSaveTests();
        await SilentContentTests();
        await WorldLifeTests(origin);
        await ValleyTests(origin);
        await FestivalStageTests(origin);
    }

    async Task WorldTests(Vector3 origin)
    {
        // ---- 28. the whole overworld as one streaming level on map v3
        StoryFlags.ClearPrefix("travel."); StoryFlags.ClearPrefix("companion.kaelin"); CityClock.Reset();
        var lv = Blockout.Build(this, "world", origin, null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        Vector3 L(float x, float z) => lv.ToGlobal(new Vector3(x, 0, z));
        bool built = lv.Data.Errors.Count == 0 && lv.OpenGround.Size.X >= 10000f && k.Settlements.Count == 6 && k.Camps.Count == 4 && k.Gates.Count == 5 && k.Rivers.Count == 2;
        // the seven labyrinth entrances at their map v3 sites, each a door to its block-out
        var want = new System.Collections.Generic.Dictionary<string, Vector2> { ["pyre"] = new(-2620, -300), ["hoarfrost"] = new(-1930, 1110), ["volt"] = new(2170, -2520), ["aqua"] = new(450, 2370), ["thrum"] = new(2570, 590), ["dawnlight"] = new(-1780, -2120), ["draw"] = new(3660, 2370) };
        bool labs = want.All(w => k.Doors.Any(d => d.Level == w.Key && lv.ToLocal(d.At) is var p && new Vector2(p.X, p.Z).DistanceTo(w.Value) < 5f && Godot.FileAccess.FileExists(BlockoutData.Folder + w.Key + "_blockout.json")))
            && k.Doors.Any(d => d.Level == "ring_tower");
        bool pyreWest = k.Doors.First(d => d.Level == "pyre") is var pd && lv.ToLocal(pd.At).X < -2000f && EdgeStorm.At(-2620, -300).band == EdgeStorm.Band.None;
        bool insideStorm = k.Doors.Where(d => d.Level != "rabbit_valley").All(d => lv.ToLocal(d.At) is var p && EdgeStorm.At(p.X, p.Z).band is EdgeStorm.Band.None);
        string level = ""; k.ToLevel += l => level = l;
        k.Feet = k.Doors.First(d => d.Level == "thrum").At + Vector3.Up * 0.5f; k.Step(0.1f);
        bool door = level == "thrum";
        // streaming: near the city only the near cells exist; walking to the Reach swaps them
        k.StreamAt(Vector3.Zero);
        int nearCity = k.Loaded.Count; var cityCells = k.Loaded.Keys.ToHashSet();
        k.StreamAt(new Vector3(1900, 0, -1900));
        bool stream = k.TotalCells > 60 && nearCity > 0 && nearCity < k.TotalCells / 2 && k.Loaded.Count > 0 && !k.Loaded.Keys.All(cityCells.Contains) && k.Trees > 12000;
        var treesFree = k.Loaded.Values.All(n => { var mm = n.Multimesh; for (int i = 0; i < mm.InstanceCount; i++) { var t = mm.GetInstanceTransform(i).Origin; if (((t.X - 50f) / 365f) * ((t.X - 50f) / 365f) + ((t.Z + 1680f) / 735f) * ((t.Z + 1680f) / 735f) < 1f) return false; } return true; });
        // waystones: eight from overworld.json, lit by Use; travel costs an hour a km; refused when wanted
        bool stones = k.Waystones.Count == 8 && Godot.FileAccess.GetFileAsString("res://data/world/overworld.json") is var ow && k.Waystones.All(w => ow.Contains(w.Flag));
        var farms = k.Waystones.First(w => w.Region == "east_farms"); var reach = k.Waystones.First(w => w.Region == "endless_reach");
        k.Feet = farms.At; k.Step(0.1f, true); k.Step(0.1f, false);
        bool refusedUnlit = !k.TravelTo(reach.Id, farms);
        k.Feet = reach.At; k.Step(0.1f, true); k.Step(0.1f, false);
        bool lit = farms.Lit && reach.Lit;
        float h0 = CityClock.Hour;
        WorldState.Set("wanted", 2);
        bool refusedWanted = !k.TravelTo(farms.Id, reach);
        WorldState.Set("wanted", 0);
        k.Feet = null;
        bool went = k.TravelTo(farms.Id, reach);
        float hours = (CityClock.Hour - h0 + 24f) % 24f;
        int km = Mathf.CeilToInt((farms.At with { Y = 0 }).DistanceTo(reach.At with { Y = 0 }) / 1000f);
        bool clock = Mathf.IsEqualApprox(hours, km, 0.05f);
        // roads and the river: the west road leads from the west gate to Pyre, the river from the south gate to the sea
        bool roads = k.Roads.Count == 7 && lv.ToLocal(k.Roads[0][^1]) is var end && new Vector2(end.X, end.Z).DistanceTo(new Vector2(-2620, -300)) < 1f
            && k.Rivers.Any(r => lv.ToLocal(r[^1]).Z > 2100f && lv.ToLocal(r[0]).Z < 600f);
        // the Groves' talks and storm came along
        bool groves = k.Spots.Any(sp => sp.Talk == "a3_kaelin_meet") && k.Spots.Where(sp => sp.Talk.Length > 0).All(sp => Godot.FileAccess.FileExists("res://data/dialogue/" + sp.Talk + ".json"));
        k.Feet = lv.ToGlobal(new Vector3(-450, 0.5f, -3050)); k.Step(0.1f);
        bool storm = k.ChimeStorm;
        k.Feet = null;
        lv.QueueFree(); await Frames(2);
        StoryFlags.ClearPrefix("travel."); StoryFlags.ClearPrefix("raid."); StoryFlags.ClearPrefix("settle."); StoryFlags.ClearPrefix("rf."); CityClock.Reset();
        Check(built && labs && pyreWest && insideStorm && door && stream && treesFree && stones && refusedUnlit && lit && refusedWanted && went && clock && roads && groves && storm,
            "levels (world): the whole overworld is one level on map v3: the walled city with five gates, the Old Castle and the lake where overworld.json now has them, the seven labyrinth entrances at their sites (Pyre in the west Crowns) each loading its block-out, the ring tower's door, woods streamed by cell near the player, eight waystones lit by Use with travel costing an hour a km and refused when wanted, the roads and the river to the sea, the Groves' clearings and Chime Storm",
            $"built={built} ({lv.Data.Errors.Count}/{k.Settlements.Count}/{k.Camps.Count}/{k.Gates.Count}/{k.Rivers.Count}) labs={labs} pyre={pyreWest} inside={insideStorm} door={door} stream={stream} ({nearCity}/{k.Loaded.Count}/{k.TotalCells}/{k.Trees}) clear={treesFree} stones={stones} travel={refusedUnlit}/{lit}/{refusedWanted}/{went} clock={clock} ({hours}/{km}) roads={roads} groves={groves} storm={storm}", "levels");
    }

    async Task LooseEndsTests(Vector3 origin)
    {
        // ---- 12/04: the vaults set their cleared flags; the gates stage their guards; the ACCESS options are read
        StoryFlags.ClearPrefix("vault."); StoryFlags.ClearPrefix("encounter.enc_3_02");
        Encounters.Report("enc_3_02a", "won"); Encounters.Report("enc_3_02b", "spared"); Encounters.Report("enc_3_02c", "lost");
        bool vaults = StoryFlags.Has("vault.veil.cleared") && StoryFlags.Has("vault.sunscar.cleared") && !StoryFlags.Has("vault.mire.cleared");
        StoryFlags.ClearPrefix("vault."); StoryFlags.ClearPrefix("encounter.enc_3_02");
        // gates: walking up to the Windborne camp calls the stage once; leaving and coming back calls it again
        var staged = new List<string>(); var stage0 = Remiris.Systems.GateStage.Stage;
        Remiris.Systems.GateStage.Stage = (root, gate, at, pl) => { staged.Add(gate); return null; };
        var lv = Blockout.Build(this, "world", origin, null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        k.Feet = lv.ToGlobal(Vector3.Zero); k.Step(0.6f);
        var camp = new { At = lv.ToGlobal(k.GateSpots["windborne"]) };
        k.Feet = camp.At + new Vector3(20, 0, 0); k.Step(0.6f); k.Step(0.6f);
        int first = staged.Count(g => g == "windborne");
        k.Feet = camp.At + new Vector3(300, 0, 0); k.Step(0.6f);
        k.Feet = camp.At; k.Step(0.6f);
        bool gates = first == 1 && staged.Count(g => g == "windborne") == 2 && k.GateSpots.Count == 4;
        // auto pick-up takes a ready node in reach
        Remiris.Core.AccessOptions.AutoPickUp = true;
        var node = k.Nodes.FirstOrDefault(n => k.NodeReady(n));
        bool picked = true;
        if (node != null) { k.Feet = node.At; k.Step(0.6f); picked = k.AutoPicked > 0 && !k.NodeReady(node); }
        Remiris.Core.AccessOptions.AutoPickUp = false;
        k.Feet = null; lv.QueueFree(); await Frames(2);
        Remiris.Systems.GateStage.Stage = stage0;
        // captions and the beat ring
        Remiris.UI.AccessOverlay.Install(this); await Frames(2);
        Remiris.Core.AccessOptions.SoundCaptions = true; Remiris.UI.AccessOverlay.Lines.Clear();
        Remiris.Audio.AudioHooks.Play("hulk_roar"); Remiris.Audio.AudioHooks.Play("ui_move");
        bool captions = Remiris.UI.AccessOverlay.Lines.Count == 1 && Remiris.UI.AccessOverlay.Lines[0].Text.StartsWith("[roar");
        Remiris.Core.AccessOptions.SoundCaptions = false; Remiris.UI.AccessOverlay.Lines.Clear();
        Remiris.Core.AccessOptions.VisualBeatRing = true; int b0 = Remiris.UI.AccessOverlay.Beats; Remiris.UI.AccessOverlay.Beat();
        bool beat = Remiris.UI.AccessOverlay.Beats == b0 + 1 && Remiris.UI.AccessOverlay.BeatLeft > 0f;
        Remiris.Core.AccessOptions.VisualBeatRing = false;
        Remiris.Core.AccessOptions.PuzzleTimingAssist = true; float slow = Remiris.Core.AccessOptions.PuzzleTimeScale; Remiris.Core.AccessOptions.PuzzleTimingAssist = false;
        Remiris.Core.AccessOptions.AimHelp = true; float aim = Remiris.Core.AccessOptions.LockAimDamping(0.2f); Remiris.Core.AccessOptions.AimHelp = false;
        Remiris.Core.AccessOptions.TextSize = 2; await Frames(2);
        bool text = Mathf.IsEqualApprox(GetTree().Root.ContentScaleFactor, 1.5f)
            && Mathf.IsEqualApprox(Remiris.UI.AccessOverlay.WindowFit(new Vector2I(1280, 720)), 0.8f) && Remiris.UI.AccessOverlay.WindowFit(new Vector2I(1920, 1080)) == 1f && Mathf.IsEqualApprox(Remiris.UI.AccessOverlay.WindowFit(new Vector2I(1280, 800)), 0.8f);   // 12/09: menus shrink to fit a window under 1600x900
        Remiris.Core.AccessOptions.TextSize = 0; await Frames(2);
        Check(vaults && gates && picked && captions && beat && slow < 1f && aim > 0.2f && text,
            "levels (loose ends 12/04): a vault fight won or spared sets its vault.<id>.cleared; coming within reach of a gate calls the gate stage once per visit; auto pick-up gathers a ready node in reach; captions name a sound with its side and skip uncaptioned ones; the beat ring pulses; puzzle time slows, aim help rises and text size scales the interface",
            $"vaults={vaults} gates={gates} ({string.Join(",", staged)}) picked={picked} captions={captions} beat={beat} slow={slow} aim={aim} text={text}", "levels");
    }

    async Task FrontEndTests(Vector3 origin)
    {
        // ---- 12/04 front end: New Game asks the weapon hand; the world saves, checkpoints and loads; co-op rows carry seat 2's purse
        var hand0 = GameSettings.Handedness; var prim0 = GameSettings.PrimaryHand;
        var hp = Remiris.UI.HandednessPicker.Make(); AddChild(hp); await Frames(1);
        Remiris.Field.Hand? picked = null; hp.Chosen += h => picked = h;
        GameSettings.Handedness = null;
        hp.Open();
        bool sides = hp.Selected == Remiris.UI.HandednessPicker.IndexOf(Remiris.Field.Hand.Right) && Remiris.UI.HandednessPicker.Plates[0].hand == Remiris.Field.Hand.Left && Remiris.UI.HandednessPicker.Plates[^1].hand == Remiris.Field.Hand.Right;   // 12/11: left on the left, right on the right, right first
        hp.Move(-1); hp.Confirm();
        bool leftPick = picked == Remiris.Field.Hand.Left && GameSettings.Handedness == Remiris.Field.Hand.Left && GameSettings.PrimaryHand == Remiris.Field.Hand.Right
                        && Remiris.Inventory.InventoryComponent.WeaponSlot == Remiris.Inventory.EquipSlot.LeftHand;
        hp.Open(); hp.Move(1); hp.Confirm();
        var blade = Remiris.Items.ItemDatabase.Create(Remiris.Items.ItemDatabase.All.Values.First(d => d.Category == Remiris.Items.ItemCategory.Weapon && d.Holdable).Id);
        bool rightPick = GameSettings.Handedness == Remiris.Field.Hand.Right && GameSettings.PrimaryHand == Remiris.Field.Hand.Left
                         && Remiris.Inventory.InventoryComponent.SlotFor(blade) == Remiris.Inventory.EquipSlot.RightHand && P.Combat.DominantRight();
        hp.QueueFree();
        GameSettings.Handedness = null; GameSettings.PrimaryHand = Remiris.Field.Hand.Right;
        bool legacy = Remiris.Inventory.InventoryComponent.SlotFor(blade) == Remiris.Inventory.EquipSlot.LeftHand;
        GameSettings.Save();
        GameSettings.Handedness = hand0; GameSettings.PrimaryHand = prim0;
        Check(leftPick && rightPick && legacy && sides,
            "front end: New Game's weapon-hand step sets the hand a blade goes to (right-handed = right hand, powers from the left) and leads the maul; never picked keeps the old left-hand slot; the left plate sits left, the right plate right, right chosen first",
            $"left={leftPick} right={rightPick} legacy={legacy} sides={sides}", "levels");

        // ---- world saves: manual save in the overworld, checkpoint on a waystone, Continue picks it, the sheet comes back
        var flags0 = StoryFlags.All.ToList(); float xp0 = Remiris.Skills.SoulProgress.Xp; var auto0 = GameOptions.AutoSave;
        GameOptions.AutoSave = true; SaveSystem.DeleteAll();
        var lv = Blockout.Build(this, "world", origin, null, spawnFoes: false);
        await Frames(3);
        var ws = new WorldSaves { Name = "WorldSavesTest", Player = P, LevelOf = () => lv };
        AddChild(ws); await Frames(1);
        var k = (RegionKit)lv.Kit;
        P.TeleportTo(k.DistrictAt["lumen_ring"].at + Vector3.Up * 2f, 0.5f); await Frames(2);
        Remiris.Systems.Purse.Earn(1234, "test");
        Remiris.Skills.SoulProgress.Restore(777f);
        int marks = Remiris.Systems.Purse.Marks;
        P.Inventory.Clear(); P.Inventory.TryAdd(blade); P.Inventory.Equip(blade);
        string why = SaveSystem.SaveHere("slot2");
        var s2 = SaveSystem.Read("slot2");
        bool manual = why == "" && s2 != null && s2.Phase == WorldSaves.Phase && s2.Checkpoint == "world" && s2.Location == "Lumen Ring"
                      && s2.PurseMarks == marks && s2.Character.Contains(blade.Def.Id);
        int cps = WorldSaves.Checkpoints;
        StoryFlags.Set("travel.test_waystone"); await Frames(2);
        bool checkpoint = WorldSaves.Checkpoints == cps + 1 && SaveSystem.Read(SaveSystem.Checkpoint)?.Phase == WorldSaves.Phase && WorldSaves.LastWhy == "waystone";
        GameOptions.AutoSave = false; StoryFlags.Set("travel.test_waystone2"); await Frames(2);
        bool offStops = WorldSaves.Checkpoints == cps + 1;
        P.CutsceneLock = true; bool cutRefused = SaveSystem.SaveHere("slot3") == SaveRules.Cutscene; P.CutsceneLock = false;
        bool checkpointRefused = SaveSystem.SaveHere(SaveSystem.Checkpoint) != "";
        // co-op: a save with a guest in lists both seats and seat 2's purse; loading hands seat 2's purse back
        var seat2Get = Remiris.Coop.GuestSaves.Seat2Marks; var seat2Set = Remiris.Coop.GuestSaves.SetSeat2Marks; int seat2 = 0;
        Remiris.Coop.GuestSaves.Seat2Marks = () => 35; Remiris.Coop.GuestSaves.SetSeat2Marks = m => seat2 = m;
        var coopSave = ws.Capture("slot1");
        coopSave.SlotRecords = new List<SlotRecord> { new() { Id = "p1", Profile = "host", Marks = marks }, new() { Id = "p2", Profile = "guest", Marks = Remiris.Coop.GuestSaves.Seat2Marks() } };
        var back = SaveData.FromDict(coopSave.ToDict());
        WorldSaves.BeginLoad(back);
        bool coop = back.CoopLine.Contains("35") && seat2 == 35 && Remiris.Coop.GuestSaves.LoadedSeat2Marks == 35;
        Remiris.Coop.GuestSaves.Seat2Marks = seat2Get; Remiris.Coop.GuestSaves.SetSeat2Marks = seat2Set;
        // load: the sheet and the purse come back after the run moved on
        Remiris.Systems.Purse.Earn(500, "later"); Remiris.Skills.SoulProgress.Restore(5f); P.Inventory.Clear();
        SaveSystem.DryRunLoad = true;
        bool loadOk = SaveSystem.Load("slot2", GetTree()) && SaveSystem.Pending?.Phase == WorldSaves.Phase;
        var pend = SaveSystem.Pending; SaveSystem.Pending = null; SaveSystem.DryRunLoad = false;
        string lvl = WorldSaves.BeginLoad(pend);
        bool sheet = WorldSaves.ApplyCharacter(P, pend.Character);
        bool restored = lvl == "world" && Remiris.Systems.Purse.Marks == marks && Mathf.IsEqualApprox(Remiris.Skills.SoulProgress.Xp, 777f) && sheet && P.Inventory.EquippedWeapon?.Def.Id == blade.Def.Id;
        // the slot screen shows the purse; Continue picks the newest save
        var slots = Remiris.UI.SaveSlotsScreen.Make(); AddChild(slots); await Frames(1);
        slots.Open(Remiris.UI.SaveSlotsScreen.Mode.Load); await Frames(1);
        bool shown = slots.VisibleRows == 4;
        slots.QueueFree();
        bool latest = SaveSystem.Latest?.Phase == WorldSaves.Phase;
        ws.QueueFree(); lv.QueueFree(); await Frames(2);
        P.Inventory.Clear(); SaveSystem.DeleteAll();
        StoryFlags.Load(flags0); Remiris.Skills.SoulProgress.Restore(xp0); GameOptions.AutoSave = auto0;
        Check(manual && checkpoint && offStops && cutRefused && checkpointRefused && coop && loadOk && restored && shown && latest,
            "front end: Pause > Save works in the open world (place line, purse, the character sheet), lighting a waystone writes the checkpoint (not with auto save off), cutscenes and the checkpoint slot refuse a manual save, co-op rows keep seat 2's purse, and Load brings the level, the purse, Soul XP and the blade back",
            $"manual={manual} ({why}; {s2?.Location}) checkpoint={checkpoint} off={offStops} cut={cutRefused} cpSlot={checkpointRefused} coop={coop} load={loadOk} restored={restored} shown={shown} latest={latest}", "levels");

        // ---- controls: the map and journal keys are actions now, and the remap screen warns about a shared key
        bool actions = InputMap.HasAction(InputActions.Map) && InputMap.HasAction(InputActions.Journal)
                       && InputBindings.Table.Any(a => a.Action == InputActions.Map) && InputBindings.Table.Any(a => a.Action == InputActions.Spare) && InputBindings.Table.Any(a => a.Action == InputActions.MercyKill);
        var shared = InputBindings.SharedWith(InputActions.Journal, new InputEventKey { PhysicalKeycode = Key.M });
        var free = InputBindings.SharedWith(InputActions.Journal, new InputEventKey { PhysicalKeycode = Key.F12 });
        Check(actions && shared.Contains("Map") && free.Count == 0,
            "front end: Map and Journal are remappable actions, Spare and Finish are on the remap list, and binding a key another action uses says so",
            $"actions={actions} shared=[{string.Join(",", shared)}] free={free.Count}", "levels");
    }

    async Task BountyTests(Vector3 origin)
    {
        // ---- 12/04 work board: bounties post at dawn, a taken one stages at its site, the fight's win pays at a board
        var errs = Bounties.Validate();
        Bounties.Install();
        var flags0 = StoryFlags.All.ToList(); string act0 = QuestLog.Act; int m0 = Purse.Marks;
        var stage0 = Bounties.Stage; var seeder0 = Bounties.Seeder;
        QuestLog.Act = "3";
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "bounty."); StoryFlags.Clear(Bounties.FirstPaidFlag);
        Bounties.Seeder = day => new[] { ("verdant_veil", "binder_nest", "the director saw a swarm") };
        Bounties.Dawn(200);
        bool posted = Bounties.Regions().Count(r => Bounties.BoardIds(r).Count > 0) >= 4 && Bounties.BoardIds("verdant_veil").Contains("binder_nest")
                      && Bounties.Show("binder_nest.verdant_veil") is { Seeded: true } seeded && seeded.Text.Contains("swarm");
        string id = "hulk_empty.verdant_veil";
        if (!Bounties.BoardIds("verdant_veil").Contains("hulk_empty")) Bounties.Seed("verdant_veil", "hulk_empty", "", 200);
        // the board page takes it
        var page = new Remiris.UI.WorkBoardPage(); AddChild(page); await Frames(1);
        page.Open(null, "city"); await Frames(1);
        bool listed = page.Rows.Any(r => r.Kind == "take" && r.Id == id);
        bool took = page.Act("take", id) && Bounties.StateOf(id) == "taken" && Encounters.Get(Bounties.EncounterOf(id)) != null;
        page.Close();
        // the world stages it near the site
        var staged = new List<string>();
        Bounties.Stage = (root, enc, at, pl) => { staged.Add(enc); return null; };
        var lv = Blockout.Build(this, "world", origin, null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        var (sx, sz, sname) = Bounties.SiteOf(id);
        k.Feet = lv.ToGlobal(new Vector3(sx + 20, 0, sz)); k.Step(0.6f); k.Step(0.6f);
        bool stagedOnce = staged.Count(e => e == Bounties.EncounterOf(id)) == 1;
        k.Feet = null; lv.QueueFree(); await Frames(2);
        Bounties.Stage = null;
        // the plain stage: spawn, fall, report won; then collect at the board
        var bs = BountyStage.Run(this, Bounties.EncounterOf(id), origin + new Vector3(0, 1, 40), null);
        await Frames(2);
        bool spawned = bs != null && bs.Live.Count >= 2;
        for (int i = 0; i < 4 && bs != null && IsInstanceValid(bs) && !bs.Ended; i++) { bs.KillAll(); await Frames(3); }
        bool won = Bounties.StateOf(id) == "done";
        int pay = Bounties.PayFor(id);
        page.Open(null, "verdant_veil"); await Frames(1);
        int before = Purse.Marks;
        bool collected = page.Rows.Any(r => r.Kind == "collect" && r.Id == id) && page.Act("collect", id) && Purse.Marks == before + pay
                         && StoryFlags.Has(Bounties.FirstPaidFlag) && !Bounties.BoardIds("verdant_veil").Contains("hulk_empty");
        page.Close(); page.QueueFree();
        foreach (var n in GetChildren().OfType<Remiris.AI.EnemyAI>().ToList()) n.QueueFree();
        // Holm's "I'll take the rats" takes the canal rats
        QuestLog.Act = "1"; StoryFlags.Set(Bounties.FirstTakenFlag);
        bool rats = Bounties.StateOf("canal_rats.city") == "taken";
        Bounties.Stage = stage0; Bounties.Seeder = seeder0; QuestLog.Act = act0;
        StoryFlags.Load(flags0); Encounters.Load(new List<string>());
        Check(errs.Count == 0 && posted && listed && took && stagedOnce && spawned && won && collected && rats,
            "work board: bounties go up at dawn in every region (the director's seed is marked urgent with its reason), the Guard post lists them all, a taken one stages once near its site, the fight's win makes it collectable and the board pays it (work.first_paid), and Holm's first notice takes the canal rats",
            $"errs=[{string.Join("; ", errs)}] posted={posted} listed={listed} took={took} staged={stagedOnce} ({sname}) spawned={spawned} won={won} collected={collected} ({pay}) rats={rats}", "levels");
    }

    async Task LabyrinthPlanTests(Vector3 origin)
    {
        // ---- 12/04 the seven labyrinths as one structure: plan + ward lessons + the Proving + map states
        var errs = LabyrinthPlan.Validate();
        LabyrinthPlan.Install();
        var flags0 = StoryFlags.All.ToList(); int m0 = Purse.Marks; var stage0 = Bounties.Stage;
        Bounties.Stage = null;
        bool loot0 = Loot.Enabled; Loot.Enabled = false;   // the Proving's cultists would drop marks
        bool seven = LabyrinthPlan.All.Count == 7 && LabyrinthPlan.All.All(e => e.Rooms.Count == 6 && e.LessonRoom != "")
                     && LabyrinthPlan.Of("dawnlight").LessonWard == "Resonant";
        StoryFlags.ClearPrefix("labyrinth.aqua.");
        bool unknown = LabyrinthPlan.StateOf("aqua") is LabyrinthPlan.State.Unknown or LabyrinthPlan.State.Rumoured or LabyrinthPlan.State.Found;
        // the block-out's "Pyre" ward now reads (it was dropped before: only internal names parsed)
        var lv = Blockout.Build(this, "aqua", origin + new Vector3(0, 0, 400), null, spawnFoes: true);
        await Frames(4);
        bool lesson = lv.FoesByRoom.TryGetValue("aqua_r2", out var r2) && r2.Any(e => Remiris.AI.EnemyWard.Of(e) is { Power: Polarity.Thermal });
        var kit = lv.Proving;
        bool shut = kit != null && !kit.Begin();
        StoryFlags.Set("labyrinth.aqua.walk"); StoryFlags.Set("labyrinth.aqua.cleared");
        bool cleared = LabyrinthPlan.StateOf("aqua") == LabyrinthPlan.State.Cleared && LabyrinthPlan.MapLine("aqua").Contains("Proving");
        bool began = kit != null && kit.Begin() && kit.Running is BountyStage;
        var bs = kit?.Running as BountyStage;
        await Frames(2);
        bool warded = bs != null && bs.Live.Any(e => Remiris.AI.EnemyWard.Of(e) is { Power: Polarity.Thermal });
        bool once = kit != null && !kit.Begin();
        int before = Purse.Marks;
        for (int i = 0; i < 5 && bs != null && IsInstanceValid(bs) && !bs.Ended; i++) { bs.KillAll(); await Frames(3); }
        bool paid = StoryFlags.Has("labyrinth.aqua.proving") && Purse.Marks == before + LabyrinthPlan.Of("aqua").ProvingMarks
                    && LabyrinthPlan.StateOf("aqua") == LabyrinthPlan.State.Proven;
        before = Purse.Marks;
        bool again = kit != null && kit.Begin();
        var bs2 = kit?.Running as BountyStage;
        for (int i = 0; i < 5 && bs2 != null && IsInstanceValid(bs2) && !bs2.Ended; i++) { bs2.KillAll(); await Frames(3); }
        bool practice = again && Purse.Marks == before;
        StoryFlags.Set("labyrinth.aqua.trial"); StoryFlags.Set("labyrinth.aqua.own_step");
        bool mastered = LabyrinthPlan.StateOf("aqua") == LabyrinthPlan.State.Mastered;
        lv.QueueFree();
        foreach (var n in GetChildren().OfType<Remiris.AI.EnemyAI>().ToList()) n.QueueFree();
        await Frames(2);
        Bounties.Stage = stage0; StoryFlags.Load(flags0); Loot.Enabled = loot0;
        Check(errs.Count == 0 && seven && unknown && lesson && shut && cleared && began && warded && once && paid && practice && mastered,
            "labyrinths: the plan joins all seven (six rooms in the pattern, a room whose fight teaches a ward the power breaks), the Proving stone in the Keeper hall is dark until cleared, runs three waves with wards, pays once then runs as practice, and the map state follows the flags",
            $"errs=[{string.Join("; ", errs)}] seven={seven} unknown={unknown} lesson={lesson} shut={shut} cleared={cleared} began={began} warded={warded} once={once} paid={paid} practice={practice} mastered={mastered} marks0={m0}", "levels");
    }

    async Task RunStatsTests(Vector3 origin)
    {
        // ---- 12/04 the fight record, completion and the feats (RECORD and FEATS notebook tabs)
        RunStats.Install();
        var flags0 = StoryFlags.All.ToList();
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + RunStats.Prefix);
        StoryFlags.ClearPrefix("achievement."); StoryFlags.ClearPrefix("ngplus.seen."); StoryFlags.ClearPrefix("campaign.ending.");
        for (int i = 0; i < RunStats.ParryFeat - 1; i++) Achievements.Note("deflect");
        bool notYet = RunStats.Get("deflects") == RunStats.ParryFeat - 1 && !StoryFlags.Has("achievement.parry_100");
        Achievements.Note("deflect"); Achievements.Note("finisher_landed"); Achievements.Note("weave.volt");
        bool parries = StoryFlags.Has("achievement.parry_100") && RunStats.Get("finishers") == 1 && RunStats.Get("weaves") == 1;
        // a real death: a shielded Hulk
        var hulk = Remiris.AI.EnemyAI.Spawn(this, "thrall_hulk", origin + new Vector3(0, 1, 60), 0f);
        hulk.SetMeta("hulk_hand", "shield");
        await Frames(1);
        hulk.Health.Damage(999999f);
        await Frames(2);
        bool shield = RunStats.Get("hulk.shield") == 1 && RunStats.Get("hulks_down") == 1 && RunStats.Get("foes_down") == 1 && StoryFlags.Has("achievement.hulk.shield");
        RunStats.Note("thrall_hulk", "empty"); RunStats.Note("thrall_hulk", "claw"); RunStats.Note("thrall_warden");
        var hands = Remiris.Platform.StoreAchievements.Get("cb_hulk_hands");
        bool allHands = hands != null && Remiris.Platform.StoreAchievements.Holds(hands.Rule, new Remiris.Platform.StoreAchievements.Facts()) && RunStats.Get("wardens_down") == 1;
        // a captain duel
        Encounters.Report("enc_3_10", "won");
        bool duel = RunStats.Get("duels_won") == 1 && StoryFlags.Has("achievement.duel_won");
        // endings and lives
        StoryFlags.Set("ngplus.seen.road_a"); StoryFlags.Set("campaign.ending.road_b");
        bool two = !StoryFlags.Has("achievement.endings_three");
        StoryFlags.Set("ngplus.seen.road_c");
        bool three = two && StoryFlags.Has("achievement.endings_three");
        WorldState.Set(DifficultyRows.RunKey, 2);
        bool lives = StoryFlags.Has("achievement.ng_third_life");
        // completion and the notebook
        var parts = RunStats.Completion();
        int overall = RunStats.Overall(parts);
        bool completion = parts.Count == 10 && parts.All(p => p.Total > 0 && p.Got <= p.Total) && overall is >= 0 and <= 100;
        var (rc, rb) = Remiris.UI.FieldBookPage.Record();
        var (fc, fb) = Remiris.UI.FieldBookPage.Feats();
        var hiddenLocked = Remiris.Platform.StoreAchievements.All.Where(d => d.Hidden && !Remiris.Platform.PlatformHub.Backend.IsUnlocked(d.Api)).ToList();
        bool spoilerFree = rc.EndsWith("% complete") && rb.Contains("Blows deflected: 100") && rb.Contains("shielded: 1")
                           && hiddenLocked.Count > 0 && hiddenLocked.All(d => !fb.Contains(d.Name)) && fc.Contains("of " + Remiris.Platform.StoreAchievements.All.Count)
                           && !rb.Contains("Ascension") && !rb.Contains("Final King");
        bool tabs = Remiris.UI.FieldBookPage.TabNames.SequenceEqual(new[] { "FIELD GRAMMAR", "FOES", "PEOPLE", "RECORD", "FEATS", "ROADS", "CODEX", "GUIDE", "MOVES" });
        var errs = Remiris.Platform.StoreAchievements.Validate();
        StoryFlags.Load(flags0); Encounters.Load(new List<string>());
        Check(notYet && parries && shield && allHands && duel && three && lives && completion && spoilerFree && tabs && errs.Count == 0,
            "fight record: deflects, finishers and weaves count, a Hulk's death counts under its hand, a captain duel won counts, the hundredth deflect, every Hulk hand, three endings and a third life set their feats; the RECORD tab shows completion by part and the record, FEATS hides every locked hidden feat, ROADS stays last",
            $"notYet={notYet} parries={parries} shield={shield} allHands={allHands} duel={duel} three={three} lives={lives} completion={completion} ({overall}%) spoilerFree={spoilerFree} tabs={tabs} errs=[{string.Join("; ", errs)}]", "levels");
    }

    async Task LootTests(Vector3 origin)
    {
        // ---- 12/04 loot: drop tables, labyrinth rewards, merchants by district, armour guard, the money scale
        Loot.Install();
        var errs = Loot.Validate().Concat(Merchants.Validate()).Concat(Remiris.Systems.Items.Load()).ToList();
        var flags0 = StoryFlags.All.ToList(); var here0 = Merchants.Here; var rng0 = Loot.Rng; string worn0 = Growth.Worn;
        Loot.Rng = new System.Random(7);
        bool keys = Loot.KeyOf("thrall_hulk", "claw") == "thrall_hulk.claw" && Loot.KeyOf("thrall_hulk_shield") == "thrall_hulk.shield" && Loot.KeyOf("thrall_hulk") == "thrall_hulk.empty"
                    && Loot.KeyOf("binder", boss: true) == "binder_queen" && Loot.KeyOf("beast_rimeback") == "beast_rimeback" && Loot.KeyOf("cult_adept") == "cult_adept";
        var claw = Loot.Roll("thrall_hulk.claw", 3);
        var thrall = Loot.Roll("thrall", 3);
        var cult = Loot.Roll("cultist", 3);
        bool rolls = claw.Items.Any(x => x.Item == "hulk_plate") && thrall.Marks == 0 && cult.Marks > 0 && Loot.Graded("thermal_shard_chip", 5) == "thermal_shard_flawless";
        var cap1 = Loot.Roll("thrall_warden", 4, "", false, "ysgar"); var cap2 = Loot.Roll("thrall_warden", 4, "", false, "ysgar");
        bool captain = cap1.Items.Any(x => x.Item == "ysgar_cleaver") && !cap2.Items.Any(x => x.Item == "ysgar_cleaver");
        // a real death pays into the pack
        int plates = Remiris.Systems.Items.Count("hulk_plate");
        var hulk = Remiris.AI.EnemyAI.Spawn(this, "thrall_hulk", origin + new Vector3(4, 1, 70), 0f);
        hulk.SetMeta("hulk_hand", "shield");
        await Frames(1);
        hulk.Health.Damage(999999f); await Frames(2);
        bool death = Remiris.Systems.Items.Count("hulk_plate") > plates && Loot.Last?.Key == "thrall_hulk.shield";
        // labyrinth rewards, once each
        StoryFlags.Clear(Loot.GivenPrefix + "linesman_hook_pike"); int pikes = Remiris.Systems.Items.Count("linesman_hook_pike");
        StoryFlags.Clear("labyrinth.volt.keeper"); StoryFlags.Set("labyrinth.volt.keeper"); StoryFlags.Clear("labyrinth.volt.keeper"); StoryFlags.Set("labyrinth.volt.keeper");
        bool lab = Remiris.Systems.Items.Count("linesman_hook_pike") == pikes + 1 && Remiris.Systems.Items.Get("linesman_hook_pike").Unsellable;
        // merchants
        Merchants.Here = () => "crown_terraces";
        StoryFlags.Clear("purse.comfortable");
        bool refused = Merchants.Shut("crown_terraces").Length > 0;
        StoryFlags.Set("purse.comfortable");
        var stock4 = Merchants.StockNow("crown_terraces", 4);
        int price = Merchants.PriceOf("crown_terraces", "terrace_gilded_plate");
        Purse.Earn(price + 10);
        int m0 = Purse.Marks;
        bool luxury = refused && stock4.Contains("terrace_gilded_plate") && !Merchants.StockNow("crown_terraces", 1).Contains("terrace_gilded_plate")
                      && price >= 24000 && Merchants.Buy("crown_terraces", "terrace_gilded_plate", 4) == "" && Purse.Marks == m0 - price && Remiris.Systems.Items.Has("terrace_gilded_plate");
        Growth.Wear("scale_hauberk");
        bool guard = Mathf.Abs(Growth.Guard - (0.12f + Smith.GuardFor("scale_hauberk"))) < 0.001f;
        Remiris.Systems.Items.Give("hulk_plate", 1); Remiris.Systems.Items.Give("cult_sigil_ring", 1);
        bool sells = Merchants.OfferFor("veinworks", "hulk_plate") == 30 && Merchants.OfferFor("lumen_ring", "cult_sigil_ring") == 0 && Merchants.OfferFor("outskirts", "cult_sigil_ring") > 0
                     && Merchants.OfferFor("veinworks", "linesman_hook_pike") == 0;
        var page = new Remiris.UI.MerchantPage(); AddChild(page); await Frames(1);
        page.Open(null, "veinworks"); await Frames(1);
        int before = Purse.Marks;
        bool pageOk = page.Rows.Any(r => r.Kind == "buy") && page.Rows.Any(r => r.Kind == "sell" && r.Id == "hulk_plate") && page.Act("sell", "hulk_plate") && Purse.Marks == before + 30;
        page.Close(); page.QueueFree();
        bool scale = Remiris.Systems.Items.Get("knights_sword").Price == 600 && Remiris.Systems.Items.Get("solari_sunsabre").Price >= 2000;
        // NG+ loot: later lives drop more and find a second rare on the counter
        int rares1 = Merchants.StockNow("warrenrow", 1, 0).Count;
        WorldState.Set(DifficultyRows.RunKey, 1);
        int rares2 = Merchants.StockNow("warrenrow", 1, 0).Count;
        WorldState.Set(DifficultyRows.RunKey, 0);
        bool ng = rares2 == rares1 + 1 && Loot.ChanceMult(3) > 1.2f && Loot.MarksMult(9) == Loot.MarksMult(5) && NgPlus.Validate().Count == 0;
        scale = scale && ng;
        Merchants.Here = here0; Loot.Rng = rng0; Growth.Wear(worn0);
        StoryFlags.Load(flags0);
        Check(errs.Count == 0 && keys && rolls && captain && death && lab && luxury && guard && sells && pageOk && scale,
            "loot: drop tables key Hulks by hand and Binder queens, only the Cult drops marks, shards grade by act, a captain's mark drops once, a death pays into the pack, labyrinth rewards come once, the Terraces sell 24,000-mark plate to the comfortable only, armour guard reads its item, specialists pay more and only a fence takes cult rings, and the counter page buys and sells",
            $"errs=[{string.Join("; ", errs)}] keys={keys} rolls={rolls} captain={captain} death={death} ({Loot.Last?.Key}) lab={lab} luxury={luxury} ({price}) guard={guard} ({Growth.Guard}) sells={sells} page={pageOk} scale={scale}", "levels");
    }

    async Task LootArtHookTests()
    {
        // ---- 12/04 loot art hooks: icons with grade rims on the counter, the pack page, armour worn per seat and dressed on the body
        var flags0 = StoryFlags.All.ToList(); var icon0 = ItemArt.Icon; var dress0 = Growth.Dress;
        Growth.Install();
        var dressed = new List<(Node3D Body, string Item)>();
        ItemArt.Icon = (id, size, grade) => new ColorRect { Name = "icon_" + (grade ?? "none"), CustomMinimumSize = new Vector2(size, size) };
        Growth.Dress = (b, it) => dressed.Add((b, it));
        var seen = new List<(int, string)>(); System.Action<int, string> onWorn = (s, it) => seen.Add((s, it)); Growth.WornChanged += onWorn;
        bool grades = ItemArt.GradeOf("cinder_brand") == "relic" && ItemArt.GradeOf("ysgar_cleaver") == "relic" && ItemArt.GradeOf("hulk_plate") == null
                      && ItemArt.GradeOf("scale_hauberk") == Smith.GradeName(Smith.Grade("scale_hauberk")).ToLowerInvariant();
        bool twin = Remiris.Items.ItemDatabase.Has("cinder_brand") && Remiris.Items.ItemDatabase.Get("cinder_brand").Damage > Remiris.Shared.Constants.BaseWeaponDamage
                    && Remiris.Items.ItemDatabase.Get("ysgar_cleaver").SwingTimeMult > 1f && !Remiris.Items.ItemDatabase.Has("hulk_plate");
        var page = new Remiris.UI.MerchantPage(); AddChild(page); await Frames(1);
        Remiris.Systems.Items.Give("hulk_plate", 1);
        page.Open(null, "veinworks"); await Frames(1);
        bool counterIcons = page.FindChildren("icon_*", "", true, false).Count > 0;
        page.Close(); page.QueueFree();
        // seat 2 wears its own armour; the guard reads per seat; worn armour can't be sold out from under you
        Remiris.Systems.Items.Give("scale_hauberk", 1);
        string w0 = Growth.WornOf(0);
        bool seat2 = PackGear.Wear("scale_hauberk", 1) == "" && Growth.WornOf(1) == "scale_hauberk" && Growth.WornOf(0) == w0
                     && seen.Contains((1, "scale_hauberk")) && Growth.GuardOf(1) > 0f
                     && Merchants.OfferFor("outskirts", "scale_hauberk") == 0 && Merchants.Sell("outskirts", "scale_hauberk") == 0;
        bool off = PackGear.Wear("scale_hauberk", 1) == "" && Growth.WornOf(1) == "" && Merchants.OfferFor("outskirts", "scale_hauberk") > 0;
        // the pack page on the player's seat: wear dresses the body, a Keeper's weapon goes into the hands' kit
        Remiris.Systems.Items.Give("cinder_brand", 1);
        var pack = new Remiris.UI.PackPage(); AddChild(pack); await Frames(1);
        pack.Open(P); await Frames(1);
        bool rows = pack.Rows.Contains(("wear", "scale_hauberk")) && pack.Rows.Contains(("hand", "cinder_brand")) && pack.Rows.Any(r => r.Id == "hulk_plate")
                    && pack.FindChildren("icon_*", "", true, false).Count >= 3;
        dressed.Clear();
        bool wore = pack.Act("wear", "scale_hauberk") && Growth.WornOf(P.Seat) == "scale_hauberk" && dressed.Any(d => d.Body == P && d.Item == "scale_hauberk");
        int brands = Remiris.Systems.Items.Count("cinder_brand");
        bool handed = pack.Act("hand", "cinder_brand");
        bool hand = handed ? Remiris.Systems.Items.Count("cinder_brand") == brands - 1 && P.Inventory.TakeOne("cinder_brand")
                           : Remiris.Systems.Items.Count("cinder_brand") == brands && pack.LastSay.Length > 0;
        pack.Close(); pack.QueueFree();
        Growth.WornChanged -= onWorn; ItemArt.Icon = icon0;
        StoryFlags.Load(flags0);
        Growth.Dress = dress0;
        Growth.Apply(P);
        Check(grades && twin && counterIcons && seat2 && off && rows && wore && hand,
            "loot art hooks: icons with grade rims (relic for Keeper and captain uniques) on the counter and in the pack, Keeper weapons have a hands' twin, seat 2 wears its own armour and guard, worn armour can't be sold, wearing dresses the body, a Keeper weapon goes into the hands' kit",
            $"grades={grades} twin={twin} counterIcons={counterIcons} seat2={seat2} off={off} rows={rows} wore={wore} hand={hand} (handed={handed} say={pack.LastSay})", "levels");
    }

    async Task SmithWorkTests()
    {
        // ---- 12/04 smith work: foe parts feed the smith (works, foe-part grades and reforges), loot gear at the smith
        var flags0 = StoryFlags.All.ToList(); string act0 = QuestLog.Act;
        var errs = SmithWork.Validate().Concat(Smith.Load()).Concat(Growth.Validate()).ToList(); string w1 = "", w2 = "", w3 = "", w4 = "";
        Smith.Reload();
        QuestLog.Act = "3";
        Purse.Earn(20000, "test");
        Remiris.Systems.Items.Give("scale_hauberk", 1); Remiris.Systems.Items.Give("hulk_plate", 3);
        Growth.Wear("scale_hauberk");
        float g0 = Growth.GuardOf(0);
        int m0 = Purse.Marks;
        bool armour = SmithWork.TryWork("scale_hauberk", "shell_plate", 3, out w1) && Remiris.Systems.Items.Count("hulk_plate") == 0
                      && Mathf.Abs(Growth.GuardOf(0) - g0 - 0.04f) < 0.001f && Purse.Marks == m0 - SmithWork.Price(SmithWork.Get("shell_plate"))
                      && SmithWork.WornValue("guard") > 0f;
        Remiris.Systems.Items.Give("cinder_brand", 1); Remiris.Systems.Items.Give("warden_blade_shard", 3); Remiris.Systems.Items.Give("thrall_sludge", 4); Remiris.Systems.Items.Give("thrall_tooth", 3);
        var brand = Remiris.Items.ItemDatabase.Get("cinder_brand");
        float d0 = Growth.StatDamageMult(brand);
        bool weapon = SmithWork.TryWork("cinder_brand", "shard_edge", 3, out w2) && Mathf.Abs(Growth.StatDamageMult(brand) / d0 - 1.06f) < 0.001f
                      && !SmithWork.TryWork("scale_hauberk", "shard_edge", 3, out var wrong) && wrong.Contains("weapon")
                      && SmithWork.TryWork("cinder_brand", "sludge_quench", 3, out _) && SmithWork.On("cinder_brand") == "sludge_quench"
                      && !SmithWork.TryWork("cinder_brand", "queen_stinger", 3, out var early) && early.Contains("yet")
                      && Growth.Quality("cinder_brand") == "relic";
        // a grade and a reforge paid in foe parts
        WorldState.Set(Smith.GradeKey + "scale_hauberk", 1);
        Remiris.Systems.Items.Give("binder_chitin", 2); int ore = Remiris.Systems.Items.Count("ore_scrap");
        bool altGrade = Smith.Next("scale_hauberk", Smith.Line.Armor)?.Alt != null && Smith.TryUpgrade("scale_hauberk", Smith.Line.Armor, out w3, alt: true)
                        && Smith.Grade("scale_hauberk") == 2 && Remiris.Systems.Items.Count("binder_chitin") == 0 && Remiris.Systems.Items.Count("ore_scrap") == ore;
        WorldState.Set(Growth.QualityKey + "street_cleaver", "");
        Remiris.Systems.Items.Give("warden_blade_shard", 2); int shards = Remiris.Systems.Items.Count("warden_blade_shard");
        bool altReforge = Growth.TryReforge("street_cleaver", out w4, alt: true) && Growth.Quality("street_cleaver") == "fine" && Remiris.Systems.Items.Count("warden_blade_shard") == shards - 2;
        // the smith page lists pack armour and offers the works you hold parts for
        Remiris.Systems.Items.Give("rimeback_frost_hide", 2);
        var page = new Remiris.UI.SmithPage(); AddChild(page); await Frames(1);
        page.Open(P); await Frames(1);
        bool listed = page.Rows.Any(r => r.Id == "scale_hauberk") && page.Rows.Any(r => r.Id == "cinder_brand")
                      && page.ExtraRows.Contains(("work:frost_lined", "scale_hauberk")) && !page.ExtraRows.Any(r => r.Kind == "work:slab_backed");
        bool pressed = page.DoExtra("work:frost_lined", "scale_hauberk") && SmithWork.On("scale_hauberk") == "frost_lined" && SmithWork.WornValue("chill_resist") > 0.3f;
        page.Close(); page.QueueFree();
        QuestLog.Act = act0;
        StoryFlags.Load(flags0);
        Check(errs.Count == 0 && armour && weapon && altGrade && altReforge && listed && pressed,
            "smith work: foe parts worked into armour (guard) and weapons (damage), one work an item and a new one replaces it, works open by act and go on their line, grades and reforges can be paid in foe parts, Keeper weapons are relics, and the smith page takes pack armour and offers the works you hold parts for",
            $"errs=[{string.Join("; ", errs)}] armour={armour} ({w1}) weapon={weapon} ({w2}) altGrade={altGrade} ({w3}) altReforge={altReforge} ({w4} q={Growth.Quality("street_cleaver")} shards={Remiris.Systems.Items.Count("warden_blade_shard")}) listed={listed} pressed={pressed}", "levels");
    }

    void SeaFaunaQuestTests()
    {
        // ---- 12/04 Azure Expanse: sea drops and works, sea bounties, the reef warden calmed, the siren's lure, the whale road
        var flags0 = StoryFlags.All.ToList(); string act0 = QuestLog.Act;
        var errs = Fauna.Validate().Concat(SmithWork.Validate()).Concat(Loot.Validate()).ToList();
        bool bounty = Bounties.Offered("azure_expanse", 3).Any(t => t.Id == "siren_fleet") && !Bounties.Offered("azure_expanse", 1).Any(t => t.Id == "siren_fleet");
        bool drops = Loot.Foes.TryGetValue("wl_trench_behemoth", out var bt) && bt.Rows.Any(r => r.Item == "behemoth_lure")
                     && !Loot.Foes.ContainsKey("wl_sky_whale") && SmithWork.All.Values.Any(w => w.Parts.ContainsKey("behemoth_scale"));
        var qs = new[] { "q_az_reef_warden", "q_az_siren", "q_az_behemoth", "q_az_sky_whale" };
        bool quests = QuestLog.Loaded && qs.All(QuestLog.All.ContainsKey)
                      && qs.SelectMany(q => QuestLog.All[q].Steps).SelectMany(s => s.Done).All(c => QuestCheck.Problem(c) == null)
                      && new[] { "enc_az_reef_sludge", "enc_az_siren", "enc_az_behemoth" }.All(e => Encounters.Get(e) != null);
        foreach (var c in Fauna.Charged) { StoryFlags.Clear(Fauna.SeenPrefix + c); StoryFlags.Clear(Fauna.CalmedPrefix + c); StoryFlags.Clear(Fauna.KilledPrefix + c); }
        StoryFlags.Clear(Fauna.WonderFlag);
        bool calmed = !QuestCheck.Holds("fauna.calmed.reef_warden|fauna.killed.reef_warden") && Fauna.Calmed("wl_reef_warden") && !Fauna.Calmed("reef_warden")
                      && QuestCheck.Holds("fauna.calmed.reef_warden|fauna.killed.reef_warden") && Fauna.HasSeen("reef_warden");
        bool whale = Fauna.Seen("sky_whale") && StoryFlags.Has(Fauna.WonderFlag) && StoryFlags.Has(Codex.SeenPrefix + "sky_whale") && !Fauna.Seen("sky_whale");
        WorldState.Set(QuestLog.Key("q_az_siren"), "active");
        while (Remiris.Systems.Items.Count("siren_lure") > 0) Remiris.Systems.Items.Take("siren_lure", 1);
        Fauna.Killed("abyssal_siren");
        bool lure = Remiris.Systems.Items.Count("siren_lure") == 1 && StoryFlags.Has(Fauna.KilledPrefix + "abyssal_siren");
        Fauna.Killed("abyssal_siren");
        lure &= Remiris.Systems.Items.Count("siren_lure") == 1;
        Remiris.Systems.Items.Take("siren_lure", 1);
        QuestLog.Act = act0;
        StoryFlags.Load(flags0);
        Check(errs.Count == 0 && bounty && drops && quests && calmed && whale && lure,
            "azure expanse: sea creatures drop parts the smith works, the siren fleet goes on the board in act 3, the reef warden is calmed with Aqua (or put down) for its quest, the siren's lure always comes for its quest, and the sky whale is a wonder that is never hunted",
            $"errs=[{string.Join("; ", errs)}] bounty={bounty} drops={drops} quests={quests} calmed={calmed} whale={whale} lure={lure}", "levels");
    }

    void RoadEventTests()
    {
        // ---- 12/04 roadside world events: by region, act, day part and weather; about 3 in 5 a fight; the director can hold the road
        var flags0 = StoryFlags.All.ToList(); int m0 = Purse.Marks; var hold0 = RoadEvents.Hold; var stage0 = RoadEvents.Stage;
        var errs = RoadEvents.Validate();
        RoadEvents.Reset();
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + RoadEvents.Prefix);
        var clear = RoadEvents.Eligible("endless_reach", 3, "day", "clear", 100).Select(d => d.Id).ToList();
        bool eligible = clear.Contains("caravan_hollowhorns") && clear.Contains("dry_grassfire") && !clear.Contains("storm_fire") && !clear.Contains("cult_patrol_passing")
                        && RoadEvents.Eligible("endless_reach", 3, "day", "storm", 100).Any(d => d.Id == "storm_fire")
                        && !RoadEvents.Eligible("ice_range", 1, "day", "clear", 100).Any(d => d.Waves.Count > 0);
        var burned = RaidCycle.Settlements.FirstOrDefault(s => RoadEvents.Get("refugees_hunted").Regions.Contains(s.Region));
        bool refugees = burned != null && !RoadEvents.Eligible(burned.Region, 3, "day", "clear", 100).Any(d => d.Id == "refugees_hunted");
        if (burned != null) WorldState.Set("settle." + burned.Id + ".state", "burned");
        refugees &= burned != null && RoadEvents.Eligible(burned.Region, 3, "day", "clear", 100).Any(d => d.Id == "refugees_hunted");
        var rng = new System.Random(7);
        RoadEvents.SinceLast = 9999f; RoadEvents.Hold = () => true;
        bool held = Enumerable.Range(0, 50).All(_ => !RoadEvents.Roll(rng));
        RoadEvents.Hold = () => false;
        held &= Enumerable.Range(0, 200).Any(_ => RoadEvents.Roll(rng));
        // a fight: staged as enc_road_<id>, paid when won
        string staged = "";
        RoadEvents.Stage = (root, enc, at, pl) => { staged = enc; return null; };
        RoadEvents.Start("caravan_tithe", this, P.GlobalPosition + new Vector3(60, 0, 0), P, 3, 100);
        int before = Purse.Marks;
        bool fight = staged == "enc_road_caravan_tithe" && Encounters.Get(staged) is { } ed && ed.Waves.Count > 0 && ed.Protect == "merchant" && !RoadEvents.Roll(rng);
        Encounters.Report(staged, "won");
        fight &= RoadEvents.Live == "" && Purse.Marks == before + RoadEvents.Get("caravan_tithe").Marks[2] && RoadEvents.Count("caravan_tithe") == 1
                 && !RoadEvents.Eligible("verdant_crowns", 3, "day", "clear", 100).Any(d => d.Id == "caravan_tithe")
                 && !RoadEvents.Roll(rng);   // the gap after an event
        // peaceful: stay and help; a fire is doused
        RoadEvents.Start("caravan_axle", this, P.GlobalPosition, P, 3, 100);
        before = Purse.Marks;
        bool help = !RoadEvents.HelpTick(1f, false) && Enumerable.Range(0, 10).Any(_ => RoadEvents.HelpTick(1f, false)) && RoadEvents.Live == "" && Purse.Marks == before + RoadEvents.Get("caravan_axle").Marks[2];
        RoadEvents.Start("storm_fire", this, P.GlobalPosition, P, 3, 100);
        help &= !RoadEvents.Douse(P.GlobalPosition + new Vector3(200, 0, 0)) && RoadEvents.Douse(P.GlobalPosition) && RoadEvents.Live == "";
        RoadEvents.Hold = hold0; RoadEvents.Stage = stage0; RoadEvents.Reset();
        StoryFlags.Load(flags0); WorldState.Set(Purse.MoneyKey, m0);
        Check(errs.Count == 0 && eligible && refugees && held && fight && help,
            "road events: caravans, migrations, Cult patrols and weather events by region, act, day part and weather; about 3 in 5 a fight; refugees only after a burning; the director's hold keeps the road quiet; fights are staged and paid when won, a peaceful event is helped or doused",
            $"errs=[{string.Join("; ", errs)}] eligible={eligible} ({string.Join(",", clear)}) refugees={refugees} held={held} fight={fight} ({staged}) help={help}", "levels");
    }

    void VergeTests()
    {
        // ---- 12/04 the Verge: devalued marks by distance, trade posts, Verge bounties paid in kind, Rabbit Folk side quests
        var flags0 = StoryFlags.All.ToList(); int m0 = Purse.Marks; string act0 = QuestLog.Act;
        var verge0 = Wealth.InVerge; var reg0 = Wealth.RegionNow; var pm0 = Purse.PlaceMult;
        var errs = Merchants.Validate().Concat(Wealth.Validate()).Concat(Bounties.Validate()).ToList();
        Wealth.Install();
        Wealth.InVerge = () => false;
        bool cityNote = Wealth.VergeNote() == "";
        Wealth.InVerge = () => true;
        Wealth.RegionNow = () => "east_farms"; int near = Merchants.PriceOf("post_two_wells", "clan_jerky"); int offerNear = Merchants.OfferFor("post_two_wells", "salt");
        Wealth.RegionNow = () => "frostshatter_peaks"; int far = Merchants.PriceOf("post_two_wells", "clan_jerky"); int offerFar = Merchants.OfferFor("post_two_wells", "salt");
        bool devalued = cityNote && far > near && offerFar > offerNear && Wealth.VergeNote().Contains("100 city marks");
        bool posts = Merchants.Posts().Count() >= 8 && Merchants.Shut("post_two_wells") == "" && Merchants.Shut("post_warren") != "";
        StoryFlags.Set("labyrinth.rabbit_way"); WorldState.Set("settle.two_wells.state", "burned");
        posts &= Merchants.Shut("post_warren") == "" && Merchants.Shut("post_two_wells") != "";
        // a Verge bounty: posted by the people, paid partly in goods
        QuestLog.Act = "3"; Wealth.InVerge = () => false;
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "bounty.");
        string id = Bounties.Id("well_poisoners", "endless_reach");
        bool seeded = Bounties.Seed("endless_reach", "well_poisoners", "test", 100);
        int jerky = Remiris.Systems.Items.Count("clan_jerky");
        bool bounty = seeded && Bounties.Show(id).Text.Contains("in kind") && Bounties.Take(id) == "";
        Encounters.Report(Bounties.EncounterOf(id), "won");
        bounty &= Bounties.Collect(id) > 0 && Remiris.Systems.Items.Count("clan_jerky") == jerky + 3;
        // Rabbit Folk side quests: loaded, gated on a way into the Warren, 3 in 5 with a fight
        var rf = QuestLog.All.Values.Where(q => q.Id.StartsWith("q_rf_sq_")).ToList();
        bool rabbit = rf.Count == 5 && rf.Count(q => q.Steps.Any(s => s.Done.Any(c => c.StartsWith("fight:")))) == 3
                      && rf.SelectMany(q => q.Steps).SelectMany(s => s.Done).All(c => QuestCheck.Problem(c) == null);
        // the story thread's lines over the road events
        bool lines = RoadEvents.Get("caravan_hollowhorns") is { Ask.Length: > 0, Who.Length: > 0 } && RoadEvents.CompanionLine("caravan", "rhen", "start").Length > 0
                     && QuestLog.All.TryGetValue("q_az_siren", out var siren) && siren.Steps[0].Done.Contains("quest.az_siren.met");
        Wealth.InVerge = verge0; Wealth.RegionNow = reg0; Purse.PlaceMult = pm0; QuestLog.Act = act0;
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "bounty.");
        StoryFlags.Load(flags0); WorldState.Set(Purse.MoneyKey, m0);
        Check(errs.Count == 0 && devalued && posts && bounty && rabbit && lines,
            "the Verge: a city mark buys less the farther from the wall (both ways, and the counter says so), eight trade posts that shut when their village burns or the Warren doesn't know you, Verge bounties that pay partly in goods, five Rabbit Folk side quests (three with a fight), and the story thread's road and sea lines",
            $"errs=[{string.Join("; ", errs)}] devalued={devalued} (near {near}/{offerNear}, far {far}/{offerFar}) posts={posts} bounty={bounty} rabbit={rabbit} ({rf.Count}) lines={lines}", "levels");
    }

    async Task SilentContentTests()
    {
        // ---- 12/04 v10: the written-but-silent content plays (12/16: + 7 Kept Word scenes in 3 groups): 177 quest talks (73 + the 12/13 rite pages and district retake, + round 8: 21 city side-quest givers, 81 region quest talks and 11 faction door and Kin talks) at speaker spots, the city works people, 27 road meetings
        var flags0 = StoryFlags.All.ToList(); var hour0 = TalkSpots.Hour;
        var errs = TalkSpots.Validate();
        var all = TalkSpots.Entries();
        bool data = all.Count == 230 && all.Select(e => e.Group).Distinct().Count() == 83 && all.All(e => Dialogue.Playable(e.Talk) || Dialogue.Load(e.Talk, new List<string>()) != null);
        // a talk is ready once its own need holds, at its time of day, until played
        var work = all.First(e => e.Talk == "qd_sq_lumen_hours_work"); var turn = all.First(e => e.Talk == "qd_sq_lumen_hours_turn");
        StoryFlags.Clear("sq.lumen_hours.on"); StoryFlags.Clear("scene." + work.Talk);
        StoryFlags.Set("scene.sq_lumen_hours");   // dialogue round 8: the giver stands in the same group; heard already here
        bool r0 = TalkSpots.Ready(work);
        StoryFlags.Set("sq.lumen_hours.on");
        bool r1 = TalkSpots.Ready(work);
        StoryFlags.Set("quest.sq_lumen_hours.do"); StoryFlags.Clear("scene." + turn.Talk);
        TalkSpots.Hour = () => 12f; bool noon = TalkSpots.Ready(turn);
        TalkSpots.Hour = () => 19f; bool dusk = TalkSpots.Ready(turn);
        // the Act 1 region quests' fights have map places to stage at (the story thread puts the steps' "where" on them)
        bool fightPlaces = new[] { ("cr_first_lamp", "verdant_crowns"), ("gr_wolf_track", "whispering_groves"), ("ic_toll_house", "ice_range") }
            .All(x => Remiris.Systems.WorldMap.Resolve(x.Item1) is { place: true } r && r.region == x.Item2);
        bool ready = fightPlaces && !r0 && r1 && work.At == "lumen_ring" && work.Group == turn.Group && turn.When == "dusk" && !noon && dusk;
        // in the overworld: a speaker per group, shown while a talk is ready; walking up plays it; the works people stand in the city
        var lv = Blockout.Build(this, "world", new Vector3(-64000f, 0f, -64000f), null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        k.FreezeFoes = true;
        bool placed = false, shown = false, hidden = false, played = false, works = false, fights = false; string fightEnc = "";
        string playedId = "", worksTalk = "", next0 = "";
        try
        {
            placed = k.TalkGroups.Count == 83 && k.WorksPeople.Count == 9 && CityWorks.WalkUp && k.TalkGroups.ContainsKey(work.Group);
            var spot = k.TalkGroups[work.Group];
            var far = k.TalkGroups.First(g => g.Key.StartsWith("fac_guard")).Value;
            k.Feet = spot.At + new Vector3(30f, 0f, 0f); await Frames(40);
            shown = spot.Body.Visible; hidden = !far.Body.Visible;
            await Frames(60);   // 12/30: whoever has something to say stands there as a person, feet on the ground
            var folk = spot.Body.GetChildren().OfType<Node3D>().FirstOrDefault(n => n.HasMeta("living")); float soles = folk?.GlobalPosition.Y ?? 99f;
            var under = lv.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(spot.At + Vector3.Up * 1.4f, spot.At + Vector3.Down * 5f, 1u));
            float ground = under.Count > 0 ? under["position"].AsVector3().Y : 88f;
            var bare = Remiris.Systems.TalkSpots.Entries().Where(e => e.Who != "Narration" && Remiris.Levels.RegionKit.TalkerJob(e.Who, true) == "").Select(e => e.Who).Distinct().ToList();
            Check(folk != null && ((CsgBox3D)spot.Body).Layers == 0 && Mathf.Abs(soles - ground) < 0.05f && Remiris.Levels.RegionKit.TalkerJob("Bell-keeper", true) == "lamp_trimmer" && bare.Count == 2,
                "talk spots: a quest giver is a person dressed for their trade, standing on the ground, and no longer a tan post", $"person={folk != null} post layers={((CsgBox3D)spot.Body).Layers} soles={soles:0.00} ground={ground:0.00} dressed={k.TalkersDressed} lights={k.TalkerLights} nobody=[{string.Join(",", bare)}]", "levels");
            // 12/30: the Warrenkin have bodies of their own where they live, and in the city they pass for people
            {
                string J(string who, string at) => Remiris.Levels.RegionKit.TalkerJob(who, k.CityDistricts.ContainsKey(at), at);
                var home = all.Where(e => e.At is "w_warren_falls" or "fp_anchor_stone" or "rc_road" && e.Who is not ("Drover" or "Narration")).ToList();
                var wrong = home.Where(e => e.Who is not ("Drover" or "Narration") && J(e.Who, e.At) != "warrenkin").Select(e => e.Who)
                    .Concat(all.Where(e => !home.Contains(e) && J(e.Who, e.At) == "warrenkin").Select(e => e.Who + "@" + e.At)).Distinct().ToList();
                bool cover = J("Listener", "lumen_ring") == "warrenkin_hidden" && J("Drover", "w_warren_falls") == "stable_hand" && J("Hesper Coyle", "saltmouth") != "warrenkin" && J("Warrenrow neighbour", "warrenrow") == "beggar";
                var kin = Enumerable.Range(0, 6).Select(i => Remiris.Characters.CrowdLooks.For("warrenkin", "outskirts", i)).ToList();
                bool people = kin.All(x => x.Look.Folk == "f_kin" && x.Look.EyeScale > 1.1f) && kin.Count(x => x.Old) == 2 && kin.Count(x => x.Woman) == 3
                    && Remiris.Characters.CrowdLooks.For("warrenkin_hidden", "lumen_ring", 1).Look.Folk == "f_kinhood";
                Remiris.Art.LivingBodies.Immediate = true;
                float Reach(string job) { var b = Remiris.Art.LivingBodies.CrowdRig(Remiris.Art.LivingBodies.Folk(job, "outskirts", 0)); return b.Skinned.Mesh.Mesh.GetAabb() is var bb ? bb.Position.Z + bb.Size.Z : 0f; }
                float ears = Reach("warrenkin"), hood = Reach("warrenkin_hidden");
                Remiris.Art.LivingBodies.Immediate = false;
                Check(home.Count >= 14 && wrong.Count == 0 && cover && people, "talk spots: the Warrenkin have bodies of their own at home, and the one in the city hides behind a hood",
                    $"home={home.Count} wrong=[{string.Join(",", wrong)}] cover={cover} people={people} ears={ears:0.00} hood={hood:0.00}", "levels");
            }
            k.Feet = spot.At; await Frames(3);
            playedId = k.Talk.Running ? k.Talk.Id : "";
            if (k.Talk.Running) k.Talk.Through();
            await Frames(2);
            string next = next0 = k.Talk.Running ? k.Talk.Id : "";   // the same speaker's other ready talk follows
            if (k.Talk.Running) k.Talk.Through();
            k.Feet = new Vector3(1e6f, 0, 1e6f); await Frames(2);
            played = playedId == turn.Talk && next == work.Talk && k.Spots.First(s => s.Talk == work.Talk).Done && !k.Talk.Running;
            // the clerk at the hall says her intro before any gift
            StoryFlags.Clear("works.given"); StoryFlags.Clear("scene.cw_clerk_intro"); WorldState.Set("act", 2);
            var clerk = k.WorksPeople["clerk"];
            k.Feet = clerk.At; await Frames(3);
            worksTalk = k.Talk.Running ? k.Talk.Id : "";
            if (k.Talk.Running) k.Talk.Through();
            works = worksTalk == "cw_clerk_intro" && CityWorks.OnArrive("civic_heart") == "";
            // side quest fights: a step that ends on a fight is staged when the player comes near its place, once
            if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
            var fq = QuestLog.All.Values.Where(q => q.Kind != "main").FirstOrDefault(q => q.Steps.Any(s => s.Done.Any(c => c.StartsWith("fight:")))
                && Remiris.Systems.WorldMap.Resolve(q.Steps.First(s => s.Done.Any(c => c.StartsWith("fight:"))).Where is { Length: > 0 } w ? w : q.Where) is { place: true });
            if (fq != null)
            {
                var st = fq.Steps.First(s => s.Done.Any(c => c.StartsWith("fight:")));
                fightEnc = st.Done.First(c => c.StartsWith("fight:"))[6..];
                Encounters.Reset();
                WorldState.Set(QuestLog.Key(fq.Id), "active");
                foreach (var s in fq.Steps.TakeWhile(s => s != st)) StoryFlags.Set($"quest.{fq.Id}.step.{s.Id}");
                var due = QuestFights.Now().FirstOrDefault(d => d.Quest == fq.Id);
                var stage0 = Bounties.Stage; var staged = new List<string>();
                Bounties.Stage = (_, enc, _, _) => { staged.Add(enc); return null; };
                k.Feet = new Vector3(1e6f, 0, 1e6f); await Frames(2);
                if (due != null) { k.Feet = lv.ToGlobal(new Vector3(due.X, 0f, due.Z)); await Frames(90); }
                Bounties.Stage = stage0;
                StoryFlags.Set($"encounter.{fightEnc}.won");
                fights = due != null && due.Encounter == fightEnc && staged.Count(e => e == fightEnc) == 1 && !QuestFights.Now().Any(d => d.Quest == fq.Id);
            }
        }
        finally { lv.QueueFree(); await Frames(2); }
        bool walkOff = !CityWorks.WalkUp;
        // road meetings: each is a talk; its choice goes to WorldContent.Choose when it ends; the gap holds
        bool road = Dialogue.Playable("rd_reach_lame_mare") && TalkSpots.RoadMeeting("endless_reach", 5f, 999f) == "";
        StoryFlags.Set("roadmeet.rd_reach_lame_mare.0");
        int ch = TalkSpots.RoadEnded("rd_reach_lame_mare");
        road &= ch == 0 && !StoryFlags.Has("roadmeet.rd_reach_lame_mare.0") && StoryFlags.Has("roadmeet.rd_reach_lame_mare.met") && TalkSpots.RoadEnded("a1_awaken") == -1;
        // Act 4's return talks can open: the districts go dark when the story reaches Act 4
        string qa0 = QuestLog.Act; StoryFlags.Clear(TalkSpots.DarkFlag);
        QuestLog.Act = "3"; bool dark3 = TalkSpots.SyncAct();
        QuestLog.Act = "4"; bool dark4 = TalkSpots.SyncAct() && StoryFlags.Has(TalkSpots.DarkFlag);
        road &= !dark3 && dark4; QuestLog.Act = qa0;
        TalkSpots.Hour = hour0; StoryFlags.Load(flags0);
        Check(errs.Count == 0 && data && ready && placed && shown && hidden && played && works && walkOff && road && fights,
            "v10 silent content: 73 quest talks on 31 speakers that show while a talk is ready and play on walking up; the works clerk and petitioners stand in the city; 27 road meetings play as talks and their choices count; side quest fights are staged at their places",
            $"errs=[{string.Join("; ", errs.Take(6))}] data={data} ready={ready} (r0={r0} r1={r1} noon={noon} dusk={dusk}) placed={placed} shown={shown} hidden={hidden} played={played} ({playedId}, {next0}) works={works} ({worksTalk}) walkOff={walkOff} road={road} ch={ch} fights={fights} ({fightEnc})", "levels");
    }

    void QuestSaveTests()
    {
        // ---- 12/04 quest state through a save: mid-quest, owed talks, city works, NG+ remixes, co-op split, an old save
        var flags0 = StoryFlags.All.ToList(); var run0 = QuestRemix.RunNow; var play0 = CompanionTalks.Play;
        CompanionTalks.Install(); ElementTrees.Install(); QuestRemix.Install();
        // a life 2 world mid-quest: a side quest at its second step, a work under scaffold, a talk handed but never ended
        QuestRemix.RunNow = () => WorldState.GetInt("ngplus.run", 1);
        WorldState.Set("ngplus.run", 2); QuestLog.Load(new List<string>());
        var remix0 = QuestRemix.Entries.Select(e => WorldState.Get("remix." + e.Quest)).ToList();
        var sq = QuestLog.All["q_rf_sq_snares"];
        WorldState.Set(QuestLog.Key(sq.Id), "active"); StoryFlags.Set($"quest.{sq.Id}.step.{sq.Steps[0].Id}");
        string step0 = QuestLog.Current(sq.Id)?.Id ?? "";
        WorldState.Set("act", 2); WorldState.Set("works.wells.paid", 2000); WorldState.Set("works.wells.build", 2);
        CompanionTalks.Play = _ => true; CompanionTalks.Hand("pq_rhen_3");   // the game started it; the save came before it ended
        Remiris.Skills.Skills.Of("douse").Xp = Remiris.Shared.Constants.SkillLevelXp[6]; ElementTrees.Sync();
        SaveV2.BeforeWrite();
        var save = new SaveData { Flags = StoryFlags.All.Where(f => !f.StartsWith("tree.")).ToList() };   // as if written before the tiers existed
        // co-op: the world keeps quest state, the guest's deeds go to the guest
        save.Flags.Add("guest.deed.helped_caravan");
        var bundle = Remiris.Coop.SaveSchema.Migrate(save);
        bool coop = bundle.World.Flags.Contains(QuestLog.Key(sq.Id) is var k ? WorldState.ValuePrefix + k + "=active" : "") && bundle.World.Flags.Any(f => f.Contains("works.wells.build"))
                    && !bundle.World.Flags.Any(f => f.StartsWith("guest."));
        save.Flags.Remove("guest.deed.helped_caravan");
        // quit, then load
        StoryFlags.Clear(); CompanionTalks.Pending.Clear(); QuestLog.Load(new List<string>());
        SaveV2.AfterRead(save); StoryFlags.Load(save.Flags); SaveV2.NoteLoaded();
        bool mid = QuestLog.State(sq.Id) == "active" && step0.Length > 0 && (QuestLog.Current(sq.Id)?.Id ?? "") == step0;
        bool works = CityWorks.Building("wells") && CityWorks.BuildDays("wells") == 2 && CityWorks.Paid("wells") == 2000;
        bool owed = CompanionTalks.Pending.Contains("pq_rhen_3");
        bool trees = StoryFlags.Has("tree.aqua.tier5") && StoryFlags.Has("tree.aqua.tier6");
        var remix1 = QuestRemix.Entries.Select(e => WorldState.Get("remix." + e.Quest)).ToList();
        bool remix = remix1.SequenceEqual(remix0) && remix1.Any(x => x.Length > 0);
        // an old save (v1, before 12/04): loads, keeps its quests, and the new systems start empty
        var old = new SaveData { Flags = new List<string> { WorldState.ValuePrefix + QuestLog.Key("q_rf_sq_forgets") + "=active", "labyrinth.rabbit_way", WorldState.ValuePrefix + "act=3" } };
        StoryFlags.Clear(); SaveV2.AfterRead(old); StoryFlags.Load(old.Flags); SaveV2.NoteLoaded();
        bool oldSave = QuestLog.State("q_rf_sq_forgets") == "active" && StoryFlags.Has(SaveV2.VersionFlag + "=" + SaveV2.Current)
                       && CityWorks.StageOf("wells") == 0 && CompanionTalks.Pending.Count == 0 && Completion.Parts().All(p => p.Got <= p.Total);
        Remiris.Skills.Skills.Of("douse").Xp = 0; CompanionTalks.Play = play0; CompanionTalks.Pending.Clear(); QuestRemix.RunNow = run0;
        StoryFlags.Load(flags0); QuestLog.Load(new List<string>());
        Check(coop && mid && works && owed && trees && remix && oldSave,
            "quest saves: a mid-quest save comes back on the same step with its city works, NG+ remixes and owed companion talks (a talk handed before the save plays after the load), tree tiers fill in for saves made before them, co-op saves keep quest state with the world, and an old save loads with the new systems empty",
            $"coop={coop} mid={mid} ({step0}) works={works} owed={owed} trees={trees} remix={remix} old={oldSave}", "levels");
    }

    void QuestRemixTests()
    {
        // ---- 12/04 NG+ quest remixes: a different set each life, the same set on a reload, none in the first life
        var flags0 = StoryFlags.All.ToList(); var run0 = QuestRemix.RunNow;
        var errs = QuestRemix.Validate();
        QuestRemix.Install();
        Dictionary<string, string> At(int run) { QuestRemix.RunNow = () => run; QuestLog.Load(new List<string>()); return QuestRemix.Entries.Where(e => WorldState.Get("remix." + e.Quest).Length > 0).ToDictionary(e => e.Quest, e => WorldState.Get("remix." + e.Quest)); }
        var r1 = At(1); var r2 = At(2);
        var amb = r2.FirstOrDefault(kv => kv.Value == "ambush").Key ?? "";
        bool ambush = amb.Length > 0 && QuestLog.All[amb].Steps[^2].Done[0] == "fight:enc_ngp_" + amb[2..] && QuestLog.All[amb].Steps[^2].Id == QuestRemix.AmbushStep;
        var early = r2.FirstOrDefault(kv => kv.Value == "early").Key ?? "";
        bool earlier = early.Length > 0 && QuestLog.All[early].Acts.Length == QuestData.Load(early, new List<string>(), new HashSet<string>(Dialogue.Ids())).Acts.Length + 1;
        // the story's lines: a remixed quest's offer line shows once when it is first heard; the ambush step reads in the story's voice
        StoryFlags.ClearPrefix(QuestRemix.ToldPrefix);
        var told = new List<string>(); var tell0 = QuestRemix.Tell; QuestRemix.Tell = told.Add;
        string o1 = QuestRemix.OnState(amb, "heard"), o2 = QuestRemix.OnState(amb, "active"), o0 = QuestRemix.OnState(r1.Keys.FirstOrDefault() ?? "q_main_sc_1_01", "heard");
        bool offer = amb.Length > 0 && o1.Length > 0 && QuestRemix.Offer["ambush"].Contains(o1) && o2 == "" && o0 == "" && told.Count == 1
                     && QuestLog.All[amb].Steps[^2].Goal == "This time something is waiting before you can finish. Drive it off.";
        QuestRemix.Tell = tell0;
        var r2again = At(2); var r3 = At(3);
        bool lives = r1.Count == 0 && r2.Count >= QuestRemix.Entries.Count / 4 && r2.Count <= QuestRemix.Entries.Count * 3 / 4
                     && r2again.OrderBy(k => k.Key).SequenceEqual(r2.OrderBy(k => k.Key)) && !r3.Keys.ToHashSet().SetEquals(r2.Keys);
        QuestRemix.RunNow = run0; StoryFlags.Load(flags0); QuestLog.Load(new List<string>());
        Check(errs.Count == 0 && ambush && earlier && lives && offer,
            "NG+ quest remixes: from the second life about half the side quests change (an ambush before the hand-in, opening an act early, or richer pay); a reload keeps the same set, the next life picks another, the first life none, and story quests never remix",
            $"errs=[{string.Join("; ", errs)}] ambush={ambush} ({amb}) early={earlier} ({early}) lives={lives} (r1={r1.Count} r2={r2.Count} r3={r3.Count} of {QuestRemix.Entries.Count}) offer={offer} ({o1})", "levels");
    }

    void CompletionTests()
    {
        // ---- 12/04 100% across lives: the life ledger, the new parts, the missable warning, the earnable holes
        var flags0 = StoryFlags.All.ToList(); string act0 = QuestLog.Act;
        var errs = Completion.Validate();
        // a quest done and a city work stood in an earlier life still count after a rebirth
        WorldState.Set(QuestLog.Key("q_rf_sq_forgets"), "done");
        WorldState.Set("works.archive.stage", 1);
        var carry = Remiris.Levels.Rebirth.Gather("the_unmaking");
        bool gathered = carry.Ever.Contains("quest.q_rf_sq_forgets") && carry.Ever.Contains("works.archive.1");
        Remiris.Levels.Rebirth.Apply(carry);
        var parts = Completion.Parts();
        var q = parts.First(p => p.Label == "Quests finished"); var w = parts.First(p => p.Label == "City works");
        bool ledger = gathered && QuestLog.State("q_rf_sq_forgets") != "done" && Completion.Ever("quest.q_rf_sq_forgets") && q.Got >= 1 && w.Got >= 1
                      && parts.Any(p => p.Label == "Bounties" && p.Total > 0) && parts.Any(p => p.Label == "Endings" && p.Total == EndingTracker.All.Length)
                      && Remiris.Levels.Rebirth.Gather("the_unmaking", null, carry).Ever.Contains("works.archive.1");   // and on into the life after
        // the missable warning: the last main quest of Act 3 names the side quests that close with it, once
        StoryFlags.Load(flags0);
        string warned = ""; var warn0 = Completion.Warn; Completion.Warn = (a, t) => warned = a + ":" + string.Join(",", t);
        var route = QuestData.LoadRoute("main", new List<string>(), new HashSet<string>(QuestLog.All.Keys))?.Quests ?? System.Array.Empty<string>();
        var rq0 = Completion.RouteQuests; Completion.RouteQuests = () => route;
        string last3 = route.Where(id => QuestLog.All.TryGetValue(id, out var x) && x.Kind == "main" && x.Acts.FirstOrDefault() == "3").LastOrDefault() ?? "";
        StoryFlags.ClearPrefix(Completion.WarnedPrefix);
        WorldState.Set(QuestLog.Key("q_rf_sq_forgets"), "active");   // acts 3-5: stays open
        var closing = QuestLog.All.Values.FirstOrDefault(x => x.Kind != "main" && x.Acts.Length > 0 && x.Acts.Last() == "3");
        if (closing != null) WorldState.Set(QuestLog.Key(closing.Id), "heard");
        string line = Completion.CheckAct(last3), again = Completion.CheckAct(last3);
        bool missable = route.Length > 0 && closing != null && (line.StartsWith("Once this is done, the story moves on.") && again.Length == 0 && warned.StartsWith("3:") && warned.Contains(closing.Title) && !warned.Contains("The One Who Forgets"));
        // the remembered dead count as met when their page opens; boss trophies are given on the win
        Codex.Hook(); StoryFlags.Set("king_finger.names_heard");
        bool people = StoryFlags.Has(Codex.MetPrefix + "horne") && StoryFlags.Has(Codex.MetPrefix + "arden");
        bool trophies = BossData.LoadAll().First(b => b.Id == "hunt_thunderhoof").Rewards.Contains("trophy_thunderhoof");
        Completion.Warn = warn0; Completion.RouteQuests = rq0; QuestLog.Act = act0;
        StoryFlags.Load(flags0);
        Check(errs.Count == 0 && ledger && missable && people && trophies,
            "completion: what an earlier life finished still counts (quests, city works, labyrinths, map, bounties) so every part can reach 100% across New Game+ lives; bounties, city works and endings are parts; the last quest of an act warns once which unfinished quests will close; the remembered dead count as met; great-beast trophies are given",
            $"errs=[{string.Join("; ", errs)}] ledger={ledger} (gathered={gathered} quests={q.Got}/{q.Total} works={w.Got}/{w.Total}) missable={missable} ({last3}: {line}) people={people} trophies={trophies}", "levels");
    }

    void QuestFlowTests()
    {
        // ---- 12/04 quest-flow audit (Acts 1-5 on eb4c310): the dead ends it found, and the pins
        var flags0 = StoryFlags.All.ToList(); float shock0 = Remiris.Skills.Skills.Of("shock").Xp; string act0 = QuestLog.Act;
        // the seven own steps start on tree.<power>.tier5, which nothing set; the power's skill at level 5 sets it now
        StoryFlags.ClearPrefix("tree.");
        ElementTrees.Install();
        Remiris.Skills.Skills.Of("shock").Xp = Remiris.Shared.Constants.SkillLevelXp[5]; ElementTrees.Sync();
        StoryFlags.Set("carried.pyre");
        bool trees = StoryFlags.Has("tree.volt.tier5") && !StoryFlags.Has("tree.volt.tier6") && StoryFlags.Has("tree.pyre.tier5") && !StoryFlags.Has("tree.aqua.tier5")
                     && QuestLog.All["q_own_volt"].Start.All(QuestCheck.Holds);
        // the King's Trials were heard on campaign.late_key, which nothing set; the late key's quest sets key.late
        StoryFlags.Set("key.late");
        bool trials = new[] { "aqua", "dawnlight", "draw", "hoarfrost", "pyre", "thrum", "volt" }.All(p => QuestLog.All["q_trial_" + p].Heard.All(QuestCheck.Holds))
                      && QuestLog.All["q_main_sc_4_08"].DoneSets.Contains("key.late");
        // pins: the current step's place leads (an at: step, or the step's own where), else the quest's
        WorldState.Set(QuestLog.Key("q_rf_sq_snares"), "active"); StoryFlags.Set("quest.rf_sq_snares.met"); StoryFlags.Clear("encounter.enc_rf_sq_snares.won");
        WorldState.Set("place", "");
        { var rq = QuestLog.All["q_rf_sq_snares"]; StoryFlags.Set($"quest.{rq.Id}.step.{rq.Steps[0].Id}"); }
        QuestTracker.Track("q_rf_sq_snares");
        string pin1 = QuestTracker.Pin();
        WorldState.Set(QuestLog.Key("q_hunt_mender"), "active"); WorldState.Set("hunt.mender.step", "");
        QuestTracker.Track("q_hunt_mender");
        string pin2 = QuestTracker.Pin();
        var mk = WorldMap.QuestMarker();
        bool pins = pin1 == "rc_road" && pin2 == "azure_expanse" && mk != null && QuestLog.All["q_comp_rhen_riders_road"].Where == "w_riders_camp";
        var bad = QuestLog.All.Values.SelectMany(q => q.Steps.Where(s => s.Where.Length > 0).Select(s => (q.Id, s.Where)).Append((q.Id, q.Where)))
            .Where(x => x.Item2.Length > 0 && WorldMap.Resolve(x.Item2) == null).Select(x => $"{x.Item1}:{x.Item2}").ToList();
        Remiris.Skills.Skills.Of("shock").Xp = shock0; QuestTracker.Track(""); QuestLog.Act = act0;
        StoryFlags.Load(flags0);
        Check(trees && trials && pins && bad.Count == 0,
            "quest flow: the own steps open when the power's tree reaches tier 5 (or it was carried into New Game+), the seven King's Trials are heard on the late key, and the map pin follows the current step (its place, or the place it sends you)",
            $"trees={trees} trials={trials} pins={pins} ({pin1}/{pin2}/{mk?.Label}) unresolved=[{string.Join(",", bad)}]", "levels");
    }

    async Task CityWorksTests()
    {
        // ---- 12/04 Oriid's gold sink: fund the city's works at the Council Hall (100,000 in all, counted as standing)
        var flags0 = StoryFlags.All.ToList(); var verge0 = Wealth.InVerge; var look0 = CityWorks.Look;
        var errs = CityWorks.Validate();
        CityWorks.Reset();
        Wealth.InVerge = () => false;
        WorldState.Set("act", 1); WorldState.Set(Purse.MoneyKey, 30000);
        bool gate = CityWorks.Fund("lamps", 500, out var why1) == 0 && why1.Length > 0;
        WorldState.Set("act", 2);
        var looks = new List<string>();
        CityWorks.Look = (_, id, st, word) => looks.Add($"{id}:{st}:{word}");
        var parent = new Node(); AddChild(parent); CityWorks.LookAll(parent); looks.Clear();
        // the talks the works hand to the game (the clerk's thanks play at once, at the hall, on the first gift)
        var handed = new List<string>(); var play0 = CompanionTalks.Play; var say0 = CityWorks.Say; bool walk0 = CityWorks.WalkUp;
        CompanionTalks.Play = id => { handed.Add(id); StoryFlags.Set("scene." + id); return true; }; CityWorks.WalkUp = false;
        int g1 = CityWorks.Fund("lamps", 1000, out _), g2 = CityWorks.Fund("lamps", 99999, out _);
        bool fund = g1 == 1000 && g2 == 500 && CityWorks.Building("lamps") && StoryFlags.Has("works.lamps.building") && Purse.Marks == 28500
                    && looks.Contains("lamps:0:scaffold");
        CityWorks.Dawn(); CityWorks.Dawn();
        fund &= CityWorks.StageOf("lamps") == 1 && StoryFlags.Has("works.lamps.1") && !CityWorks.Building("lamps") && looks.Contains("lamps:1:restored")
                && Mathf.IsEqualApprox(CityWorks.Mult("night_crime"), 0.85f);
        // the Market Hall eases city prices; the roads' crews shorten rebuilding; the act gates the later stages
        int before = Purse.BuyPrice(100) ?? 0;
        CityWorks.Fund("market", 2500, out _); for (int i = 0; i < 3; i++) CityWorks.Dawn();
        int after = Purse.BuyPrice(100) ?? 0;
        int r1 = CityWorks.Fund("roads", 6500, out _);   // only the next stage's share goes in
        for (int i = 0; i < 3; i++) CityWorks.Dawn();
        CityWorks.Fund("roads", 4500, out _); for (int i = 0; i < 4; i++) CityWorks.Dawn();
        bool effects = before == 100 && after == 97 && r1 == 2000 && CityWorks.AddUp("rebuild_days") == 1 && Mathf.IsEqualApprox(CityWorks.Mult("rail"), 0.8f);
        CityWorks.Fund("walls", 9000, out _);
        int w2 = CityWorks.Fund("walls", 100, out var why2);
        bool acts = CityWorks.Paid("walls") == 2500 && w2 == 0 && why2.Contains("ready");
        // patronage is standing: what was given counts toward the purse tiers
        effects &= CityWorks.Given == 1500 + 2500 + 6500 + 2500 && Wealth.NetWorth() >= Purse.Marks + CityWorks.Given;
        // the people: the clerk at the hall, a petitioner per work, their thanks as stages stand, a companion's first sight
        string said = ""; CityWorks.Say = (c, l) => said = c + ": " + l;
        var spots = CityWorks.Spots().ToList();
        string hall = CityWorks.OnArrive("civic_heart");   // the clerk thanked you at the first gift: the market's stall-keeper thanks you for stage 1
        string hall2 = CityWorks.OnArrive("civic_heart");  // then nobody at the hall has anything new
        string ring = CityWorks.OnArrive("lumen_ring");
        string wells = CityWorks.OnArrive("veinworks");
        bool people = spots.Count == 9 && spots[0].Work == "clerk" && handed.FirstOrDefault() == "cw_clerk_first_gift" && hall == "cw_done_market_1" && hall2 == "" && ring == "cw_done_lamps_1"
                      && wells == "cw_ask_wells" && CityWorks.TalkOf("wells") == "" && CityWorks.Plaque("lamps").StartsWith("THE LAMP ROWS");
        StoryFlags.ClearPrefix("works.mending");
        CityWorks.Install(); StoryFlags.Set("companion.rhen.recruited"); CompanionRules.Join("rhen", 2);
        WorldState.Set("works.mending.paid", 1500); WorldState.Set("works.mending.build", 1); CityWorks.Dawn();
        people &= said.StartsWith("rhen: ") && StoryFlags.Has("works.mending.seen");
        CompanionRules.Leave("rhen");
        // with the people standing in a level, talks wait for the player to walk up (no hand-off on arrival)
        CityWorks.WalkUp = true; people &= CityWorks.OnArrive("veinworks") == "" && CityWorks.TalkOf("clerk") == "";
        CompanionTalks.Play = play0; CityWorks.Say = say0; CityWorks.WalkUp = walk0; CompanionTalks.Pending.Clear();
        // the ledger page at the hall
        var page = new Remiris.UI.WorksPage(); AddChild(page); await Frames(1);
        page.Open(null);
        int pg = page.Give("archive", Remiris.UI.WorksPage.Measure);
        bool ui = page.Rows.Count == 8 && pg == 500 && page.LastSay.Contains("500") && CityWorks.Building("archive") == false;
        pg = page.Give("archive", int.MaxValue);
        ui &= pg == 500 && CityWorks.Building("archive") && page.LastSay.Contains("builders");
        page.Close(); page.QueueFree(); parent.QueueFree();
        CityWorks.Look = look0; CityWorks.LookParent = null; Wealth.InVerge = verge0;
        StoryFlags.Load(flags0);
        Check(errs.Count == 0 && gate && fund && effects && acts && ui && people,
            "city works: the Council Hall takes money from Act 2 in any amount toward the next stage, a paid stage builds for its dawns and then stands (art swaps ruined, scaffold, restored), the Market Hall eases city prices, the road crews rebuild burned villages sooner, later stages wait for their act, every mark given counts as standing (100,000 in all), the clerk and the eight petitioners hand their talks on arrival and thank you as stages stand, and a companion remarks the first time a work stands",
            $"errs=[{string.Join("; ", errs)}] gate={gate} fund={fund} effects={effects} ({before}->{after}) acts={acts} ({why2}) ui={ui} ({page.LastSay}) people={people} (spots={spots.Count} {hall}/{hall2}/{ring}/{wells} said={said}) looks=[{string.Join(",", looks)}]", "levels");
    }

    void CompanionTalkTests()
    {
        // ---- 12/04 companion pass: camp talks by bond tier, the personal quest's opener, place scene and close, the romance
        // spark, the trust-gated pair conversations on the road, and the flags those files read
        var flags0 = StoryFlags.All.ToList(); string act0 = QuestLog.Act; var play0 = CompanionTalks.Play; var age0 = AgeStage.Current;
        var errs = CompanionTalks.Validate();
        CompanionTalks.Install();
        var played = new List<string>();
        CompanionTalks.Play = id => { played.Add(id); return true; };
        StoryFlags.ClearPrefix("companion."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "companion."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "party.");
        StoryFlags.ClearPrefix("romance."); StoryFlags.ClearPrefix("party.with.");
        foreach (var id in new[] { "ct_rhen_1", "ct_rhen_2", "ct_rhen_3", "pq_rhen_1", "pq_rhen_2", "pq_rhen_3", "rm_rhen_spark", "cb_rhen_kaelin_1" }) StoryFlags.Clear("scene." + id);
        AgeStage.Set(Age.Teen);
        StoryFlags.Set("companion.rhen.recruited"); StoryFlags.Set("companion.kaelin.recruited");
        CompanionRules.Join("rhen", 3);
        var r1 = CompanionTalks.OnRest(3);
        bool camp = r1.Contains("ct_rhen_1") && StoryFlags.Has("party.with.rhen");
        StoryFlags.Set("scene.ct_rhen_1");
        camp &= CompanionTalks.OnRest(3).Count == 0;   // tier 2 not reached yet
        CompanionRules.AddTrack("rhen", "lantern", 20); CompanionRules.AddTrack("rhen", "iron", 20);   // 40: Steady
        camp &= CompanionTalks.OnRest(3).Contains("ct_rhen_2") && StoryFlags.Has("companion.rhen.payoff30");
        // the personal quest: opener at a rest, the scene at the riders' camp, the close after the fight
        StoryFlags.Set("scene.ct_rhen_2"); StoryFlags.Set("scene.ct_rhen_3");
        bool pq = CompanionTalks.OnRest(4).Contains("pq_rhen_1") && QuestLog.All.TryGetValue("q_comp_rhen_riders_road", out var rq) && rq.Acts.Contains("4");
        StoryFlags.Set("scene.pq_rhen_1");
        played.Clear();
        pq &= PlaceWatch.Reached("w_riders_camp") && played.Contains("pq_rhen_2") && QuestCheck.Holds("at:w_riders_camp");
        StoryFlags.Set("scene.pq_rhen_2");
        Encounters.Report("enc_pq_rhen", "won");
        pq &= played.Contains("pq_rhen_3");
        // romance: only for an adult, after the Test, at Steady
        StoryFlags.Set("companion.rhen.test");
        bool romance = !CompanionTalks.OnRest(4).Contains("rm_rhen_spark");
        AgeStage.Set(Age.Adult);
        romance &= CompanionTalks.OnRest(4).FirstOrDefault(t => t.StartsWith("rm_")) == "rm_rhen_spark";
        // a pair conversation on the road: both in the party, both trusting 30+
        CompanionRules.Join("kaelin", 4);
        CompanionRules.AddTrack("kaelin", "lantern", 20); CompanionRules.AddTrack("kaelin", "iron", 20);
        string walk = CompanionTalks.OnWalk();
        bool pair = walk == "cb_rhen_kaelin_1" && StoryFlags.Has("party.with.kaelin") && StoryFlags.Has("companion.kaelin.payoff30");
        CompanionRules.Leave("rhen"); CompanionRules.Leave("kaelin");
        CompanionTalks.Play = play0; CompanionTalks.Pending.Clear(); AgeStage.Set(age0); QuestLog.Act = act0;
        StoryFlags.Load(flags0);
        Check(errs.Count == 0 && camp && pq && romance && pair,
            "companions: camp talks play at a rest by bond tier, the personal quest opens at a rest and plays at its place and after its fight (Act 3 to 5), the romance spark waits for an adult and the Test, and the 20 pair conversations play on the road once both trust you",
            $"errs=[{string.Join("; ", errs)}] camp={camp} pq={pq} romance={romance} pair={pair} ({walk}) played=[{string.Join(",", played)}]", "levels");
    }

    async Task MenusV9Tests()
    {
        // ---- progression and loot thread 12/04: the pages for points, the shrine respec, reforge and Verge trade runs
        float xp0 = Remiris.Skills.SoulProgress.Xp; var a0 = System.Enum.GetValues<Attr>().ToDictionary(a => a, a => Remiris.Skills.Skills.Attrs.Base[a]); string act0 = QuestLog.Act; int m0 = Remiris.Systems.Purse.Marks;
        var verge0 = Remiris.Systems.Wealth.InVerge; var shrine0 = Remiris.Systems.Growth.AtShrine;
        Remiris.Systems.Growth.Install();
        Remiris.Skills.SoulProgress.Restore(Remiris.Systems.Growth.Levels.Length > 3 ? Remiris.Systems.Growth.Levels[2] + 1 : 500);
        foreach (var a in System.Enum.GetValues<Attr>()) Remiris.Skills.Skills.Attrs.Base[a] = Remiris.Systems.Growth.AttrStart;
        var sp = Remiris.UI.SkillsPage.Make(); AddChild(sp); await Frames(1);
        Remiris.Systems.Growth.AtShrine = () => true;
        sp.Open(); await Frames(1);
        int free = Remiris.Systems.Growth.Unspent;
        bool raised = free > 0 && sp.RaiseButtons[Attr.Physical].Visible && sp.RaiseAttr(Attr.Physical) && Remiris.Skills.Skills.Attrs.Base[Attr.Physical] == Remiris.Systems.Growth.AttrStart + 1 && Remiris.Systems.Growth.Unspent == free - 1;
        Remiris.Systems.Purse.Earn(5000, "test");
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "soul.respec");
        bool respec = sp.RespecButton.Visible && sp.DoRespec() && Remiris.Skills.Skills.Attrs.Base[Attr.Physical] == Remiris.Systems.Growth.AttrStart && !sp.DoRespec();
        sp.QueueFree();
        // reforge at the smith
        var smith = new Remiris.UI.SmithPage(); AddChild(smith); await Frames(1);
        WorldState.Set(Remiris.Systems.Growth.QualityKey + "street_cleaver", ""); QuestLog.Act = "3";
        Remiris.Systems.Items.Give("ore_fine", 1);
        bool reforge = smith.Reforge("street_cleaver") && Remiris.Systems.Growth.Quality("street_cleaver") == "fine";
        smith.QueueFree();
        // a trade run: buy cloth in the city, sell it short in the Verge
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "trade.");
        var tp = new Remiris.UI.TraderPage(); AddChild(tp); await Frames(1);
        Remiris.Systems.Wealth.InVerge = () => false;
        tp.Open(null, g => g == "cloth" ? "short" : "normal"); await Frames(1);
        bool yard = tp.Rows.Any(r => r.Kind == "cart") && tp.Take("cart", "") && tp.Take("buy", "cloth_bolts") && Remiris.Systems.Wealth.Held("cloth_bolts") == 1;
        int before = Remiris.Systems.Purse.Marks; tp.Close();
        Remiris.Systems.Wealth.InVerge = () => true;
        tp.Open(null, g => g == "cloth" ? "short" : "normal"); await Frames(1);
        bool sold = tp.Rows.Any(r => r.Kind == "sell") && tp.Take("sell", "cloth_bolts") && Remiris.Systems.Purse.Marks > before + Remiris.Systems.Wealth.CargoOf("cloth_bolts").Price;
        tp.QueueFree();
        Remiris.Systems.Wealth.InVerge = verge0; Remiris.Systems.Growth.AtShrine = shrine0;
        Remiris.Skills.SoulProgress.Restore(xp0); foreach (var a in System.Enum.GetValues<Attr>()) Remiris.Skills.Skills.Attrs.Base[a] = a0[a]; QuestLog.Act = act0;
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "trade."); WorldState.Set(Remiris.Systems.Growth.QualityKey + "street_cleaver", ""); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "soul.respec");
        WorldState.Set(Remiris.Systems.Purse.MoneyKey, m0);
        await Frames(1);
        Check(raised && respec && reforge && yard && sold,
            "levels (v9 menus): Soul Level points are spent on the skills page; at a shrine the page offers the respec once an act; the smith reforges a weapon to its next quality; the merchant's yard sells a cart and cargo, and a Verge trader buys it back at a profit",
            $"raised={raised} respec={respec} reforge={reforge} yard={yard} sold={sold}", "levels");
    }

    async Task WorldMapTests(Vector3 origin)
    {
        // ---- world map thread 12/04: the map reads the world level (fog, regions, stations) and travels through it
        StoryFlags.ClearPrefix("travel."); StoryFlags.ClearPrefix("map."); WorldState.Set(Remiris.Systems.WorldMap.FogKey, ""); Remiris.Systems.WorldMap.Reload(); CityClock.Reset();
        var lv = Blockout.Build(this, "world", origin, null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        var reach = k.Waystones.First(w => w.Region == "endless_reach"); var farms = k.Waystones.First(w => w.Region == "east_farms");
        var rl = lv.ToLocal(reach.At);
        bool fogged = !Remiris.Systems.WorldMap.Revealed(rl.X, rl.Z);
        k.Feet = reach.At; k.Step(0.1f);
        bool hooked = Remiris.Systems.WorldMap.PlayerAt() is { } at && Mathf.Abs(at.x - rl.X) < 1f && Mathf.Abs(at.z - rl.Z) < 1f;
        bool seen = Remiris.Systems.WorldMap.Revealed(rl.X, rl.Z) && Remiris.Systems.WorldMap.StateOf("endless_reach") >= Remiris.Systems.WorldMap.Known.Seen;
        StoryFlags.Set(reach.Flag); StoryFlags.Set(farms.Flag);
        var page = Remiris.UI.MapPage.Make();
        AddChild(page);
        await Frames(1);
        page.Open();
        await Frames(2);
        bool listed = page.TravelButtons.Count == 2 && page.TravelButtons.Any(b => b.Disabled) && page.TravelButtons.Any(b => !b.Disabled) && page.Draws > 0;
        string went = ""; k.Traveled += id => went = id;
        float h0 = CityClock.Hour;
        bool travel = page.Go(farms.Id) && went == farms.Id && !page.Visible && (CityClock.Hour - h0 + 24f) % 24f >= 1f;
        page.QueueFree();
        k.Feet = null;
        lv.QueueFree(); await Frames(2);
        bool unhooked = Remiris.Systems.WorldMap.PlayerAt() == null && Remiris.Systems.WorldMap.TravelHandler == null;
        StoryFlags.ClearPrefix("travel."); StoryFlags.ClearPrefix("map."); WorldState.Set(Remiris.Systems.WorldMap.FogKey, ""); Remiris.Systems.WorldMap.Reload(); CityClock.Reset();
        Check(fogged && hooked && seen && listed && travel && unhooked,
            "levels (world map): the map starts fogged; walking the world reveals the cells around you and marks the region seen; the map page lists the lit stones (the one you stand at refused), draws, and travelling from it moves you there on the clock; leaving the level unhooks the map",
            $"fogged={fogged} hooked={hooked} seen={seen} listed={listed} ({page.TravelButtons.Count}) travel={travel} unhooked={unhooked}", "levels");
    }

    async Task WorldLifeTests(Vector3 origin)
    {
        // ---- 29. the world's life: people on district schedules, shops, homes, the shelter, nodes, ecology, Cult sites, Keepers
        CityClock.Reset(); StoryFlags.ClearPrefix("home."); StoryFlags.ClearPrefix("labyrinth.");
        Remiris.Art.LivingBodies.Immediate = true;   // the cap check counts bodies after two life steps (0013 makes them over a few steps in play)
        var lv = Blockout.Build(this, "world", origin, null, spawnFoes: false);
        await Frames(3);
        var k = (RegionKit)lv.Kit;
        k.FreezeFoes = true;
        Vector3 L(float x, float z) => lv.ToGlobal(new Vector3(x, 0, z));
        // people: every district file has its regulars, on their job's place for the part of day
        var files = DirAccess.GetFilesAt("res://data/world/districts").Where(f => f.EndsWith(".json")).Select(f => f[..^5]).ToList();
        bool people = files.All(f => k.Npcs.Any(n => n.District == f)) && k.Npcs.Count > 300 && k.Settlements.All(st => k.Npcs.Any(n => n.District == st.Id));
        var dayWords = k.Npcs.Select(n => n.Word).ToList();
        CityClock.Advance(14 * 60);   // into the night
        k.LifeStep(L(0, 0), 0.25f);
        bool sched = CityClock.Part == DayPart.Night && k.Npcs.Count(n => n.Word == "home") > k.Npcs.Count / 3 && !k.Npcs.Select(n => n.Word).SequenceEqual(dayWords);
        CityClock.Reset(); CityClock.Advance(5 * 60);   // mid-morning
        k.LifeStep(L(0, 0), 0.25f);
        int bodies = k.ActiveNpcs;
        bool cap = bodies > 0 && bodies <= k.NpcCap && k.Npcs.Where(n => n.Body != null).All(n => (n.Pos with { Y = 0 }).DistanceTo(L(0, 0) with { Y = 0 }) <= k.NpcRange);
        bool director = k.NpcsNear(L(0, 0), 200f).Any() && !k.NpcsNear(L(-4500, -4500), 50f).Any();
        // shops: the four shop kinds in the city; Use opens one
        bool shops = new[] { "bakery", "stall", "tavern", "forge" }.All(w => k.Shops.Any(sh => sh.Kind == w));
        string opened = ""; k.ShopOpened += (dd, kind) => opened = dd + "/" + kind;
        var shop0 = k.Shops[0]; k.Feet = shop0.At; k.Step(0.1f, true); k.Step(0.1f, false);
        bool shopUse = opened == shop0.District + "/" + shop0.Kind;
        // homes: every district-sold home and business has a door; every world home sits at its settlement; Act 1 shuts the city's
        bool homes = Property.Defs.Values.Where(dd => !dd.World).All(dd => dd.Places.Where(k.DistrictAt.ContainsKey).All(pl => k.Homes.Any(h => h.Id == dd.Id && h.Place == pl)))
            && Property.Defs.Values.Where(dd => dd.World && dd.Id != RabbitFolk.Burrow).All(dd => k.Homes.Any(h => h.Id == dd.Id && h.World));
        var room = k.Homes.First(h => !h.World && Property.Get(h.Id).RentWeek > 0);
        bool shut = Property.Block(room.Id, room.Place).Contains("Act");
        WorldState.Set("act", 2); Purse.Earn(5000, "test");
        k.Feet = room.At; k.Step(0.1f, true); k.Step(0.1f, false); bool asked = !Property.Owns(room.Id, room.Place);
        k.Step(0.1f, true); k.Step(0.1f, false);
        bool bought = asked && Property.Owns(room.Id, room.Place);
        WorldState.Set("act", 1);
        // the shelter: a Warrenrow door to the shelter rooms
        string level = ""; k.ToLevel += l => level = l;
        var sd = k.Doors.First(dr => dr.Id == "shelter_door");
        k.Feet = sd.At + Vector3.Up * 0.5f; k.Step(0.1f); k.Step(0.1f);
        bool shelter = level == "slice_spaces" && (sd.At with { Y = 0 }).DistanceTo(k.DistrictAt["warrenrow"].at with { Y = 0 }) < 120f;
        k.Feet = null;
        // gathering: nodes in the regions ecology.json names, taken into the pack and back after their days
        var node = k.Nodes.First(n => n.Parts.Length == 0);
        int had = Remiris.Systems.Items.Count(node.Gives[0]);
        bool took = k.Gather(node) && Remiris.Systems.Items.Count(node.Gives[0]) == had + 1 && !k.NodeReady(node);
        CityClock.Advance(node.Respawn * 1440);
        bool back = k.NodeReady(node);
        bool nodes = k.Nodes.Count >= 30 && k.Nodes.All(n => k.RegionAreas.ContainsKey(n.Region)) && took && back;
        // ecology: ticks in the Reach spawn its rows behind the player, off the waystones; far ones despawn
        k.Feet = L(1750, -1600) + Vector3.Up * 0.5f;
        (string creature, int count)? got = null;
        for (int i = 0; i < 12 && got == null; i++) got = k.EcoTick(L(1750, -1600));
        bool eco = got != null && k.Wilds.Count >= 1 && k.Wilds.All(w => (w.Home with { Y = 0 }).DistanceTo(L(1750, -1600) with { Y = 0 }) >= EcologySpawner.SpawnRingMin - 1f && k.Waystones.All(ws => (ws.At with { Y = 0 }).DistanceTo(w.Home with { Y = 0 }) >= EcologySpawner.KeepClearOf));
        int spawned = k.Wilds.Count;
        k.Feet = L(-2750, 250) + Vector3.Up * 0.5f;
        for (int i = 0; i < 3; i++) k.EcoTick(L(-2750, 250));
        bool gone = k.Wilds.All(w => w.Region != "endless_reach");
        k.Feet = null;
        // Cult sites per wild region; the Keepers' lights over the seven doors go out once the Keeper falls
        bool cult = k.CultSites.Count == 8 && k.CultSites.All(c => k.RegionAreas.ContainsKey(c.Region));
        bool keepers = k.Keepers.Count == 7 && k.Keepers.ContainsKey("draw") && k.Keepers["pyre"].light.Visible;
        StoryFlags.Set("labyrinth.pyre.keeper");
        k.Feet = L(-2620, -280); k.Step(0.1f);
        keepers &= !k.Keepers["pyre"].light.Visible && k.Keepers["volt"].light.Visible;
        k.Feet = null;
        lv.QueueFree(); await Frames(2);
        Remiris.Art.LivingBodies.Immediate = false;
        StoryFlags.ClearPrefix("home."); StoryFlags.ClearPrefix("labyrinth."); CityClock.Reset();
        Check(people && sched && cap && director && shops && shopUse && homes && shut && bought && shelter && nodes && eco && gone && cult && keepers,
            "levels (world life): every district's regulars and the Reach's people walk their job's schedule by part of day (home at night), only the nearest 16 out of doors within 120 m get a body, the director can ask who is near; the bakery, stall, tavern and forge doors open their shops; every home and business sold in a district has a door and every world home sits at its settlement (city homes shut until Act 2, then Use twice rents); the Warrenrow shelter door loads the shelter rooms; gathering nodes sit in ecology.json's regions and come back after their days; the ecology spawner fills the Reach 90-160 m behind the player off the waystones and drops them once far and unseen; a Cult site in each wild region; the Keepers' lights over the six doors go out when they fall (Draw's is at the Rabbit Folk valley's mouth)",
            $"people={people} ({k.Npcs.Count}) sched={sched} cap={cap} ({bodies}) director={director} shops={shops} ({k.Shops.Count}) use={shopUse} homes={homes} ({k.Homes.Count}) shut={shut} bought={bought} shelter={shelter} ({level}) nodes={nodes} ({k.Nodes.Count} took={took}/{back}) eco={eco} ({got?.creature}x{got?.count}, {spawned}) gone={gone} cult={cult} keepers={keepers} ({k.Keepers.Count})", "levels");
    }

    async Task ValleyTests(Vector3 origin)
    {
        // ---- 30. the Rabbit Folk valley: three ways to the burrow mouth (gate, Nim's run, the outer runs), forcing, the burrow, the reckoning
        void Reset()
        {
            StoryFlags.ClearPrefix("rf."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "rf."); StoryFlags.ClearPrefix("home.");
            StoryFlags.ClearPrefix(Labyrinths.Prefix + "rabbit_way"); StoryFlags.ClearPrefix("quest.rq_rf_8"); StoryFlags.ClearPrefix("scene.rf_");
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + Purse.MoneyKey + "="); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "place=");
        }
        HeartBands.Hook();
        void Band(string b) => WorldState.Set(HeartBands.BandKey, b);
        async Task<(Blockout lv, WarrenKit k)> Open()
        {
            var lv = Blockout.Build(this, "rabbit_valley", origin, null, spawnFoes: false);
            await Frames(3);
            return (lv, (WarrenKit)lv.Kit);
        }
        void Drain(WarrenKit k) { for (int i = 0; i < 12 && k.Talk.Running; i++) { k.Talk.Through(); k.Step(0.05f); } }
        Vector3 L(Blockout lv, float x, float z) => lv.ToGlobal(new Vector3(x, 0, z));
        string level = "";

        // 1. a good heart: the read plays at the gate and it opens; the mouth's door then lets them into Draw
        Reset(); Band("good");
        var (v1, k1) = await Open();
        bool built = v1.Data.Errors.Count == 0 && k1.Posts.Count == 3 && !k1.GateOpen && k1.Doors.Any(d => d.Level == "draw") && k1.Keepers.ContainsKey("draw");
        k1.ToLevel += l => level = l;
        k1.Feet = L(v1, 0, 10); k1.Step(0.1f);
        bool read = k1.Talk.Running;
        Drain(k1); k1.Step(0.1f);
        bool front = k1.GateOpen && StoryFlags.Has(Labyrinths.Prefix + "rabbit_way") && k1.Route == "";
        // 12/30: somebody lives here
        k1.Feet = L(v1, 12, -230);
        for (int i = 0; i < 4000 && k1.Folk != null && k1.Folk.ReadyKinds < k1.Folk.Kinds.Count; i++) { k1.Step(1f / 60f); await Frame(); }
        k1.Step(0.1f); if (k1.Talk.Running) Drain(k1);
        Check(k1.KinCount == WarrenKit.VillageFolk + 5 && k1.KinShown >= WarrenKit.VillageFolk && k1.Folk.Kinds.All(q => q.Person.Class == "kin") && k1.Folk.Draws <= 12,
            "levels (the Warren): the Warrenkin are at home, round the burrow, at the gate and on the Listeners' posts", $"kin={k1.KinCount} shown={k1.KinShown} draws={k1.Folk?.Draws}", "levels");
        // 12/30: the valley is built: homes in a ring, and every trodden way can be walked by a body, the gate's too once it is open
        var space = v1.GetWorld3D().DirectSpaceState; var trunk = new PhysicsShapeQueryParameters3D { Shape = new CapsuleShape3D { Radius = 0.4f, Height = 1.5f }, CollisionMask = 1u };
        string stuck = ""; int walked = 0;
        foreach (var way in k1.Ways)
            for (int i = 0; i + 1 < way.Length; i++)
                for (float t = 0f; t <= 1f; t += 0.75f / way[i].DistanceTo(way[i + 1]))
                {
                    var p = way[i].Lerp(way[i + 1], t); if (p.DistanceTo(way[0]) < 1.5f && way == k1.Ways[0] || p.DistanceTo(new Vector2(0f, -466f)) < 2f) continue;
                    trunk.Transform = new Transform3D(Basis.Identity, L(v1, p.X, p.Y) + Vector3.Up * 1.25f); walked++;
                    var hit = space.IntersectShape(trunk, 1); if (hit.Count > 0 && stuck.Length < 300) stuck += $" ({p.X:0},{p.Y:0}):{((Node)hit[0]["collider"].AsGodotObject()).Name}";
                }
        bool nimClose = k1.Ways[3][^1].DistanceTo(new Vector2(v1.ToLocal(k1.NimTunnel).X, v1.ToLocal(k1.NimTunnel).Z)) < 3f;
        for (int i = 0; i < 40; i++) k1.Step(0.1f);
        Check(k1.Homes == 18 && k1.Ways.Count == 6 && walked > 1000 && stuck == "" && nimClose && k1.PlaceTriangles < 160000,
            "levels (the Warren): the valley is built, with eighteen homes round the great burrow, and every trodden way in it can be walked", $"homes={k1.Homes} walked={walked} stuck={stuck} nim={nimClose} tris={k1.PlaceTriangles}", "levels");
        k1.Feet = L(v1, 0, -470); k1.Step(0.1f); k1.Step(0.1f);
        bool mouth = level == "draw" && WorldState.Get("place") == "draw_gate" && StoryFlags.Has("rf.in_draw");
        k1.Feet = null; v1.QueueFree(); await Frames(2);
        // back out of Draw by the front door: nothing waits
        var (v1b, k1b) = await Open(); k1b.Feet = L(v1b, 0, -400); k1b.Step(0.1f);
        bool cleanBack = k1b.LastReckoning == "" && !StoryFlags.Has("rf.in_draw") && k1b.GateOpen;
        k1b.Feet = null; v1b.QueueFree(); await Frames(2);

        // the shut mouth: without a way in, the round door stays shut
        Reset(); Band("absolute_evil");
        var (v2, k2) = await Open(); level = ""; k2.ToLevel += l => level = l;
        k2.Feet = L(v2, 0, -470); k2.Step(0.1f); k2.Step(0.1f);
        bool shutMouth = level == "";
        // refused at the gate
        k2.Feet = L(v2, 0, 10); k2.Step(0.1f); Drain(k2); k2.Step(0.1f);
        bool refused = !k2.GateOpen && !StoryFlags.Has(Labyrinths.Prefix + "rabbit_way");
        // 2. Nim's run: the crack is just rock until she is paid; paid, it comes out by the mouth
        k2.Feet = k2.NimTunnel; k2.Step(0.1f, true); k2.Step(0.1f, false);
        bool crackShut = k2.Route == "";
        Purse.Earn(400, "test");
        k2.Feet = L(v2, -190, 230); k2.Step(0.1f);
        bool nimTalk = k2.Talk.Running;
        Drain(k2); k2.Step(0.1f);
        bool paid = k2.Route == "smuggler" && Purse.Marks == 100 && StoryFlags.Has(Labyrinths.Prefix + "rabbit_way");
        k2.Feet = k2.NimTunnel; k2.Step(0.1f, true); k2.Step(0.1f, false);
        bool through = k2.Feet is { } f2 && (f2 with { Y = 0 }).DistanceTo(k2.NimExit with { Y = 0 }) < 1f;
        k2.Step(3.1f);   // the mouth's door was tried a moment ago (its 3 s cooldown)
        k2.Feet = L(v2, 0, -470); k2.Step(0.1f); k2.Step(0.1f);
        bool nimDraw = level == "draw";
        k2.Feet = null; v2.QueueFree(); await Frames(2);
        // back out of Draw after Nim's run: the reckoning plays
        var (v2b, k2b) = await Open(); k2b.Feet = L(v2b, 0, -400); k2b.Step(0.1f);
        bool reckon = k2b.LastReckoning.StartsWith("rf_reckoning") && k2b.Talk.Running;
        Drain(k2b);
        k2b.Feet = null; v2b.QueueFree(); await Frames(2);

        // 3. the outer runs: walking under a gust is never heard; running outside one is
        Reset(); Band("absolute_evil");
        var (v3, k3) = await Open();
        k3.SetGustClock(10f);   // inside a gust (the last 4 s of each 12)
        for (float z = 40; z >= -70; z -= 2f) { k3.Feet = L(v3, 200, z); k3.Step(0.02f); }   // running hard, but inside the gust
        bool quiet = !k3.Heard && k3.Route == "sneak" && StoryFlags.Has(Labyrinths.Prefix + "rabbit_way") && RabbitFolk.Reckoning() == "";
        k3.Feet = null; v3.QueueFree(); await Frames(2);
        Reset(); Band("absolute_evil");
        var (v4, k4) = await Open();
        k4.SetGustClock(0f);
        for (float z = 40; z >= -70; z -= 2f) { k4.Feet = L(v4, 200, z); k4.Step(0.2f); if (k4.Talk.Running) Drain(k4); }
        bool heard = k4.Heard && StoryFlags.Has("rf.sneak.seen") && k4.Route == "sneak";
        k4.Feet = null; v4.QueueFree(); await Frames(2);

        // forcing the shut gate: hold Use; the Warren stays hostile
        Reset(); Band("absolute_evil");
        var (v5, k5) = await Open();
        k5.Feet = L(v5, 0, 10); k5.Step(0.1f); Drain(k5); k5.Step(0.1f);
        k5.Feet = L(v5, 0, 3);
        for (int i = 0; i < 30; i++) k5.Step(0.1f, true);
        bool forced = k5.GateOpen && k5.Route == "force" && RabbitFolk.Read() == RabbitFolk.Pass.Hostile;
        k5.Feet = null; v5.QueueFree(); await Frames(2);

        // the burrow: a good heart after the Warren's road is offered it and takes it
        Reset(); Band("good"); StoryFlags.Set("quest.rq_rf_8.done");
        var (v6, k6) = await Open();
        k6.Feet = k6.BurrowAt; k6.Step(0.1f, true); k6.Step(0.1f, false);
        bool offered = StoryFlags.Has("home." + RabbitFolk.Burrow + ".offered");
        Drain(k6);
        k6.Step(0.1f, true); k6.Step(0.1f, false);
        bool burrow = offered && Property.Owns(RabbitFolk.Burrow, RabbitFolk.BurrowPlace);
        k6.Feet = null; v6.QueueFree(); await Frames(2);

        Reset();
        Check(built && read && front && mouth && cleanBack && shutMouth && refused && crackShut && nimTalk && paid && through && nimDraw && reckon && quiet && heard && forced && burrow,
            "levels (Rabbit Folk valley): past the warren gap, three ways reach the Draw mouth: the Warrenkin gate opens on the Heart read, Nim's run opens once she is paid and comes out by the mouth, and the outer runs let you past the Listeners if you move under the gusts (running outside one is heard); forcing the shut gate leaves the Warren hostile; the mouth stays shut with no way in; Nim's way back out of Draw plays the reckoning, the front door's does not; a good heart after the Warren's road gets the burrow",
            $"built={built} read={read} front={front} mouth={mouth} ({level}) back={cleanBack} shutMouth={shutMouth} refused={refused} crack={crackShut} nim={nimTalk}/{paid}/{through}/{nimDraw} reckon={reckon} quiet={quiet} heard={heard} forced={forced} burrow={burrow}", "levels");
    }

    async Task FestivalStageTests(Vector3 origin)
    {
        // ---- 31. the Festival course in the slice run: origin starts, the Prologue stages with camera marks, the course events, the gate room
        StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest");
        var starts = new List<Vector3>();
        bool facing = true;
        foreach (var o in FestivalCourse.Origins)
        {
            WorldState.Set("origin", o);
            var l = Blockout.Build(this, "festival", origin, null, spawnFoes: false);
            await Frames(1);
            var cc = l.Course;
            starts.Add(cc.Frame(cc.Start) is var s ? new Vector3(s.X, 0, s.Y) : default);
            // each start faces the door at (60, 6): the facing vector points south-ish
            var fwd = new Vector3(-Mathf.Sin(cc.StartYaw), 0, -Mathf.Cos(cc.StartYaw));
            var toDoor = (cc.W(60f, 6f) - cc.Start) with { Y = 0 };
            facing &= fwd.Dot(toDoor.Normalized()) > 0.9f && l.Spawns.ContainsKey("fest_start_" + o) && l.SpawnAt("after_stair", out _, out _);
            l.QueueFree(); await Frames(1);
        }
        WorldState.Set("origin", "family");
        bool distinct = starts.Distinct().Count() == 3;
        var lv = Blockout.Build(this, "festival", origin, null, spawnFoes: false);
        await Frames(2);
        var c = lv.Course;
        c.PlayTalks = false;
        var cues = new List<string>(); c.StageCue += (st, n) => cues.Add(st + ":" + n);
        var spots = new List<string>(); c.TalkSpot += id => spots.Add(id);
        bool marks = c.Stages["speech"].Shots.Count == 11 && c.Stages["cascade"].Shots.Count == 7 && c.Stages.ContainsKey("spare_lift") && c.Stages.ContainsKey("spare_take")
            && GetTree().GetNodesInGroup("stage_mark").Count > 30
            && c.Stages["speech"].Shots.Where(s => s.Node != "g").All(s => s.From.Z > 12f && s.From.Z < 12.6f && s.From.Y >= 0.55f && s.From.Y <= 0.8f);
        // the Cutscene files land on the course's dais through the stage frames
        var speechCassius = Cutscene.Stages["festival_dais"] * new Vector3(0f, 1.5f, 4.6f);
        var cascadeThralls = Cutscene.Stages["festival_dais_cascade"] * new Vector3(12f, 0f, -2f);
        var sf = c.Frame(speechCassius); var cf = c.Frame(cascadeThralls);
        bool frames = Mathf.Abs(sf.X) < 0.1f && sf.Y > 12f && sf.Y < 14f && Mathf.Abs(cf.X - 12f) < 0.1f && Mathf.Abs(cf.Y - 5.4f) < 0.1f
            && Cutscene.StageOf["cs_p_cascade"] == "festival_dais_cascade";
        // walk the calm beats, then into the crawl gap: the speech stage plays from the gap, the Cascade follows
        foreach (var b in c.Beats.TakeWhile(b => b.Data.Id != "crawl_gap")) c.Step(c.W(b.At.X, b.At.Y, 0.1f), 0.05f, false);
        c.Step(c.W(0f, 13f, 0.1f), 0.05f, false);
        // festival scenes lane 12/11: the stage speaks pro_speech itself (a line per shot), so it is no longer a talk spot card
        bool speech = c.StagePlaying?.Id == "speech" && c.StageCam.Current && !spots.Contains("pro_speech") && c.StageTalkPlaying == "pro_speech" && StoryFlags.Has("course.fest.crawl_gap");
        for (int i = 0; i < 900 && c.StagePlaying != null; i++) c.StageStep(0.1f);
        bool cascade = c.StagesPlayed.SequenceEqual(new[] { "speech", "cascade" }) && cues.Count(x => x.StartsWith("speech:")) == 11 && cues.Count(x => x.StartsWith("cascade:")) == 7
            && StoryFlags.Has("fest.heard_speech") && StoryFlags.Has("scene.pro_speech") && c.Events.Contains("course.fest.cascade.control");
        for (int i = 0; i < 10; i++) c.Step(c.W(0f, 10.5f, 0.1f), 0.5f, false);
        bool handoff = c.Events.Contains("course.fest.cascade.crowd") && c.Events.Contains("course.fest.cascade.east");
        // the rest of the route, with the spare taken by hand
        foreach (var b in c.Beats.SkipWhile(b => b.Data.Id != "hooded_alley").TakeWhile(b => b.Data.Id != "spine_street")) c.Step(c.W(b.At.X, b.At.Y, 0.1f), 0.05f, false);
        bool windows = c.WindowsLit == 2 && cues.Contains("spare:assist");
        var satchel = c.Pieces["spare_satchel"].GlobalPosition;
        c.Step(satchel, 0.05f, false); c.Step(satchel, 0.05f, true);
        bool took = c.Spare == "take" && StoryFlags.Has("fest.took_satchel") && c.StagePlaying?.Id == "spare_take";
        for (int i = 0; i < 40 && c.StagePlaying != null; i++) c.StageStep(0.1f);
        foreach (var b in c.Beats.SkipWhile(b => b.Data.Id != "spine_street")) c.Step(c.W(b.At.X, b.At.Y, 0.1f), 0.05f, false);
        c.Step(c.W(228f, -75f, 2.2f), 0.05f, false);
        bool open = !c.Done;
        c.Step(c.SpawnPoint("after_stair"), 0.05f, false);
        bool gateQueued = open && !c.Done && spots.Contains("pro_lockdown_gate") && spots.Contains("pro_stair");
        c.TalkEnded("pro_lockdown_gate");
        bool gate = gateQueued && c.Done;
        var order = FestivalCourse.EventIds.Where(c.Events.Contains).ToList();
        bool events = FestivalCourse.EventIds.Length == 35 && c.Events.Where(e => e.StartsWith("course.fest.") && !e.EndsWith("assist_off")).All(FestivalCourse.EventIds.Contains) && order.Count >= 16;
        lv.QueueFree(); await Frames(2);
        // the slice's shelter has the landing spot the run ends on
        var sl = Blockout.Build(this, "slice_spaces", origin, null, spawnFoes: false);
        await Frames(2);
        bool cots = sl.SpawnAt("shelter_cots", out var cotAt, out _) && cotAt.DistanceTo(sl.Entry("sl_shelter")) < 30f && BlockoutScene.SliceSpawn["festival"] == "shelter_cots";
        sl.QueueFree(); await Frames(1);
        StoryFlags.ClearPrefix("fest."); StoryFlags.ClearPrefix("course.fest"); StoryFlags.ClearPrefix("item.fest"); StoryFlags.Clear("scene.pro_speech");
        Check(distinct && facing && marks && frames && speech && cascade && handoff && windows && took && gate && events && cots,
            "levels (Festival in the slice run): three origin starts face the door; the speech stage plays eleven finals shots from the crawl gap (lens 0.55-0.8 m), then the Cascade's seven, then hands off at the gap mouth with the crowd barks; the cutscene files land on the course dais; the spare lights two windows and plays in control; the stair top leads to the Lockdown gate room, whose talk ends the run; the shelter has the shelter_cots spawn",
            $"starts={distinct}/{facing} marks={marks} frames={frames} speech={speech} cascade={cascade} ({string.Join(",", c.StagesPlayed)}, {cues.Count} cues) handoff={handoff} windows={windows} took={took} gate={gate} events={events} ({order.Count}) cots={cots}", "levels");
    }
}
