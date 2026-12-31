using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9.0 M5 (OPTION): the Draw gravity rooms, Dawnlight's light and the Shadow flip, the moon's light-held wall and
/// sludge, and the Keeper arenas' pieces. Tag: levels.</summary>
public partial class CoreLoopTest
{
    static Vector3 ObjWorld(Blockout b, string id) { var r = b.Data.AllRooms.First(x => x.Objects.Any(o => o.Id == id)); return b.World(r, r.Objects.First(o => o.Id == id).Pos); }

    async Task GravityLightTests(Vector3 origin)
    {
        StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix("dawn."); StoryFlags.Clear("heart.evil_run");

        // ---- 11. Draw
        {
            var lv = Blockout.Build(this, "draw", origin, null, spawnFoes: false);
            await Frames(4);
            var k = (DrawKit)lv.Kit;
            var r1 = lv.Data.RoomById("draw_r1"); var r2 = lv.Data.RoomById("draw_r2"); var r3 = lv.Data.RoomById("draw_r3");
            var r4 = lv.Data.RoomById("draw_r4"); var r6 = lv.Data.RoomById("draw_r6");
            k.Feet = lv.World(r1, new Vector3(0, 0.1f, 4f));
            k.Step(1f); bool holds = !k.FloorGone;
            k.Step(1.1f); bool gives = k.FloorGone && k.FallState == DrawKit.Fall.Falling;
            k.Feet = lv.World(r1, new Vector3(0, -39f, 4f)); k.Step(0.1f);
            bool moss = k.FallState == DrawKit.Fall.InMoss && k.Misses == 1 && !StoryFlags.Has("power.draw");
            k.Step(LevelTuning.DrawMossSeconds + 0.1f);
            bool retry = k.FallState == DrawKit.Fall.Standing && !k.FloorGone && k.Feet.Value.Y > lv.World(r1, Vector3.Zero).Y - 0.5f;
            k.DropFloor();
            k.Feet = lv.World(r1, new Vector3(2f, -16f, 4f)); k.Step(0.1f);
            k.Hit(Polarity.Gravitational, lv.World(r1, new Vector3(4f, -20f, 4f))); k.Step(0.1f);
            bool seam = k.FallState == DrawKit.Fall.OnSeam && StoryFlags.Has("power.draw");
            bool ledge = FloorY(lv.World(r1, new Vector3(r1.W * 0.5f - 1f, -18f, 6f))) is { } ly && Mathf.Abs(ly - (origin.Y - 20f)) < 0.5f;
            k.CastFrom(lv.World(r2, new Vector3(0, 0.2f, 10f))); k.CastFrom(lv.World(r3, new Vector3(0, 0.2f, 4f)));
            bool bump = k.Bumps == 1 && k.BumpLeft > 0f;
            k.TakeLeft(); k.Feet = lv.World(r3, new Vector3(0, 0, 5.5f)); k.Step(0.1f, false); k.Step(0.1f, true);
            bool fork = k.Loops == 1 && k.AskedWay;
            int turns = 0; k.FaceChanged += (_, _) => turns++;
            bool early = !k.Pull(Polarity.Gravitational, "ceiling") && !k.Pull(Polarity.Thermal, "east");
            var wallR = k.Pivot.GetNode<Node3D>("Room_draw_r4/WallR");
            bool east = k.Pull(Polarity.Gravitational, "east");
            await Frames(2);
            // the hall turned round the player: the old east wall is under them now, at the old floor's height
            bool eastLedge = east && Mathf.IsEqualApprox(k.Turn, -90f) && wallR.GlobalPosition.Y < origin.Y - 20f + 0.2f
                             && FloorY(lv.World(r4, new Vector3(0, 4f, r4.L * 0.5f))) is { } el && Mathf.Abs(el - (origin.Y - 20f)) < 0.3f;
            bool order = east && k.Pull(Polarity.Gravitational, "ceiling") && Mathf.IsEqualApprox(Mathf.Abs(k.Turn), 180f) && k.Pull(Polarity.Gravitational, "west");
            k.Hit(Polarity.Gravitational, lv.World(r4, new Vector3(0, 6f, r4.L - 0.2f)));
            bool cube = early && order && k.FaceName == "far" && lv.States.Contains("r4_faces.done") && turns == 4;
            k.StepInDrop(1);
            bool dark = k.Drops == 1 && k.Listener != null;
            foreach (var pc in k.Pieces.Where(p => p.Kind == "liftable").ToList()) k.Hit(Polarity.Gravitational, pc.At);
            bool stair = k.StonesLifted == 8 && lv.States.Contains("r6_small.stair");
            var big = k.Pieces.First(p => p.Id == "r6_big").At;
            k.SecondPuller = false;
            for (int i = 0; i < 6; i++) { k.Hit(Polarity.Gravitational, big); k.Step(0.5f); }
            bool alone = !k.GreatStoneUp;
            k.SecondPuller = true;
            for (int i = 0; i < 6; i++) { k.Hit(Polarity.Gravitational, big); k.Step(0.5f); }
            bool great = k.GreatStoneUp && (!lv.Doors.TryGetValue("r6_exit", out var ex) || ex.Open);
            // the Last Listener's seat: sit, hear a line, stand up mid-story, sit again and hear it to the end
            var a = lv.Arena;
            a.Sit(); bool asked = a.Ui != null && a.Ui.CardOpen && a.Ui.CardTitle == "THE LAST LISTENER";
            // standing up mid-story still carries it (Keeper Fight Looks, story 1a4fcd8): keeper set, left early noted
            a.Pick(0); a.Pick(0); a.Pick(1); bool left = !a.Sitting && a.Story != null && StoryFlags.Has("labyrinth.draw.keeper") && StoryFlags.Has("draw_listener_left_early");
            StoryFlags.Clear("labyrinth.draw.keeper"); StoryFlags.Clear("draw_listener_left_early");
            a.Sit();
            for (int i = 0; i < 60 && !StoryFlags.Has("labyrinth.draw.keeper"); i++) a.Pick(0);
            bool heard = StoryFlags.Has("labyrinth.draw.keeper") && a.Story.Done && !StoryFlags.Has("draw_listener_left_early");
            Check(holds && gives && moss && retry && seam && ledge && bump && fork && cube && eastLedge && dark && stair && alone && great && asked && left && heard,
                "levels (Draw kit): the Fall's floor gives after 2 s, a miss lands in moss and climbs back, a held pull at the seam lands on its ledge and grants Draw; a cast in the crawl bumps the head; the left fork loops; Bent Hall turns round the player so each face is the floor in order (east, ceiling, west), and the far face stands them at the exit; side drops are never deaths; eight stones build the stair and the great stone needs two pullers; standing up from the Last Listener mid-story still carries her story, and sitting through plays it to the end",
                $"fall={holds}/{gives}/{moss}/{retry}/{seam} ledge={ledge} bump={bump} fork={fork} cube={early}/{order}/{eastLedge}/{k.FaceName}/{turns} dark={dark} stair={stair} great={alone}/{great} listener={asked}/{left}/{heard}", "levels");
            lv.QueueFree(); await Frames(2);
        }
        StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("labyrinth.");

        // ---- 12. Dawnlight and the moon
        {
            var lv = Blockout.Build(this, "dawnlight", origin, null, spawnFoes: false);
            await Frames(4);
            var k = (DawnKit)lv.Kit;
            var d1 = lv.Data.RoomById("dawn_r1"); var d2 = lv.Data.RoomById("dawn_r2"); var d4 = lv.Data.RoomById("dawn_r4"); var d6 = lv.Data.RoomById("dawn_r6");
            k.Feet = null; k.Step(LevelTuning.DawnCycle * 0.5f - k.Clock);   // the band at the site's middle
            k.Feet = lv.World(d1, new Vector3(-30f, 0.1f, 0)); k.Step(0.01f);
            bool pushed = k.Push.Z < -0.1f;
            k.Feet = lv.World(d1, new Vector3(k.BandX, 0.1f, 0)); k.Step(0.01f);
            bool band = k.Push == Vector3.Zero;
            StoryFlags.Set("power.shadow"); k.Step(0.01f); bool flipIn = k.Push != Vector3.Zero;
            k.Feet = lv.World(d1, new Vector3(-30f, 0.1f, 0)); k.Step(0.01f); bool flipOut = k.Push == Vector3.Zero;
            StoryFlags.Clear("power.shadow");
            k.Feet = lv.World(d2, LevelTuning.WaitLightSpot + Vector3.Up * 0.1f); k.Step(30f);
            k.Feet += new Vector3(1f, 0, 0); k.Step(0.1f); bool reset = k.Waited < 1f;
            for (int i = 0; i < 3; i++) k.Step(30.1f);
            bool waited = lv.States.Contains("d2_door.open") && (!lv.Doors.TryGetValue("d2_door", out var dd) || dd.Open);
            StoryFlags.Set("heart.evil_run");
            k.Feet = ObjWorld(lv, "d3_lamp") with { Y = lv.World(lv.Data.RoomById("dawn_r3"), Vector3.Zero).Y + 0.1f }; k.Step(0.1f);
            bool offered = k.Offering && k.Ui != null && k.Ui.CardOpen;
            bool tookFirst = StoryFlags.Has("power.dawnlight");
            k.Offer(true);
            bool shadow = tookFirst && StoryFlags.Has("power.shadow") && StoryFlags.Has("dawn.sacrificed") && !StoryFlags.Has("power.dawnlight")
                          && WorldState.Get("heart.major.shadow_lamp") == "offered" && k.Log.Contains("\"" + DawnKit.OfferLine + "\"");
            StoryFlags.Clear("power.shadow"); StoryFlags.Clear("dawn.sacrificed"); StoryFlags.Clear("heart.evil_run"); StoryFlags.Clear("shadow_lamp");
            WorldState.Set("heart.major.shadow_lamp", "");
            StoryFlags.Set("saiya.rite_done"); k.Step(0.1f);
            bool light = StoryFlags.Has("power.dawnlight") && StoryFlags.Has("dawn.full") && !k.Offering;
            StoryFlags.Clear("saiya.rite_done");
            var gap = lv.World(d4, new Vector3(5f, 0.1f, -d4.Radius * 0.6f));
            k.Feet = gap; k.Step(0.01f); bool gapPush = k.Push != Vector3.Zero;
            k.Hit(Polarity.Luminous, gap); k.Step(0.01f); bool pool = k.Push == Vector3.Zero && k.PoolsLit == 1;
            k.Step(LevelTuning.LightPoolSeconds + 0.1f); bool poolGone = k.PoolsLit == 0 && k.Push != Vector3.Zero;
            StoryFlags.Set("power.pyre"); StoryFlags.Set("power.volt");
            k.Hit(Polarity.Thermal, k.Pieces.First(p => p.Id == "d5_pyre").At);
            k.Hit(Polarity.Aqua, k.Pieces.First(p => p.Id == "d5_aqua").At);
            bool half = !k.EveryPowerDone;
            k.Hit(Polarity.Electrostatic, k.Pieces.First(p => p.Id == "d5_volt").At);
            bool every = k.EveryPowerDone && lv.States.Contains("d5_rooms.done") && !k.RoomsDone.Contains("aqua");
            k.Feet = lv.World(d6, new Vector3(0, 0.1f, 6f)); k.Step(60f); bool notYet = !lv.States.Contains("d6_edge.open");
            k.Step(31f); bool edge = lv.States.Contains("d6_edge.open");
            var a = lv.Arena;
            bool cycle = a != null && a.InLight(a.ShaftAt) && !a.InLight(a.ShaftAt + lv.GlobalBasis.X * 12f);
            lv.QueueFree(); await Frames(2);
            StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("dawn.");

            var mp = Blockout.Build(this, "moon_prison", origin, null, spawnFoes: false);
            await Frames(4);
            int slowsBefore = Ground.Slows.Count;
            var m = (MoonKit)mp.Kit;
            var wall = m.Pieces.First(p => p.Id == "h1_far_wall").At;
            m.Feet = mp.World(mp.Data.RoomById("moon_hall1"), new Vector3(0, 0.1f, 10f));
            m.Step(LevelTuning.FarWallHintSeconds + 1f); bool hint = m.HintShown && m.Log.Contains(MoonKit.Hint);
            m.Hit(Polarity.Thermal, wall); m.Step(0.5f); bool marked = m.Marks == 1 && !m.WallOpen;
            m.Hit(Polarity.Luminous, wall); m.Step(0.5f); m.Step(1f); bool lapsed = m.LightHeld == 0f;
            for (int i = 0; i < 8 && !m.WallOpen; i++) { m.Hit(Polarity.Luminous, wall); m.Step(0.5f); }
            bool opened = m.WallOpen && mp.Doors["h1_far_wall"].Open;
            var pa = m.Pools.First(p => p.Id == "h2_sludge_a"); var crack = m.Pools.First(p => p.Crack);
            bool slow = m.InSludge(pa.At) && Mathf.IsEqualApprox(Ground.PlayerSpeedAt(pa.At), LevelTuning.SludgeSlow);
            m.Hit(Polarity.Aqua, pa.At); bool clean = !m.InSludge(pa.At) && pa.Cleansed;
            bool crackOn = m.InSludge(crack.At);
            m.Hit(Polarity.Aqua, crack.At); bool back = !m.InSludge(crack.At) && !crack.Cleansed;
            m.Step(LevelTuning.CrackPushSeconds + 0.1f); bool returns = m.InSludge(crack.At);
            mp.QueueFree(); await Frames(2);
            bool unhooked = Ground.Slows.Count == slowsBefore - 1;
            Check(pushed && band && flipIn && flipOut && reset && waited && offered && shadow && light && gapPush && pool && poolGone && half && every && notYet && edge && cycle
                  && hint && marked && lapsed && opened && slow && clean && crackOn && back && returns && unhooked,
                "levels (Dawnlight and moon kits): the band of light crosses and the dark pushes back toward the gate (for a Shadow, the light does); the Waiting Room wants a still full cycle; the Open Hand gives Dawnlight (whole after Saiya's rite) and, on the dark path, a second card offers it up for the Shadow; light pools carry across the dark gaps for 8 s; every held power's room answers; the Last Step waits a cycle; the Keeper's sun shaft marks where breaks count. Moon: the hint after 45 s, other powers mark the far wall, Dawnlight held 3 s opens it; sludge slows by half until Aqua cleanses it, and the crack's seep only goes back for 10 s",
                $"band={pushed}/{band} shadow={flipIn}/{flipOut} wait={reset}/{waited} lamp={offered}/{shadow}/{light} gaps={gapPush}/{pool}/{poolGone} rooms={half}/{every} edge={notYet}/{edge} cycle={cycle} | moon hint={hint} mark={marked} lapse={lapsed} open={opened} sludge={slow}/{clean} crack={crackOn}/{back}/{returns} unhooked={unhooked}", "levels");
        }

        // ---- 13. the other Keeper arenas
        {
            string rep = "";
            var pyre = Blockout.Build(this, "pyre", origin, null, spawnFoes: false);
            await Frames(3);
            var pa = pyre.Arena;
            var b1 = ObjWorld(pyre, "k_B1");
            bool all = pa.LitCount == 6;
            pa.BladeHit(b1); bool one = pa.LitCount == 6;
            pa.BladeHit(b1); bool outOne = pa.LitCount == 5;
            pa.Hit(Polarity.Thermal, b1); bool relit = pa.LitCount == 6;
            bool pyreOk = all && one && outOne && relit;
            rep += $"pyre={all}/{one}/{outOne}/{relit}; ";
            pyre.QueueFree(); await Frames(2);

            var hoar = Blockout.Build(this, "hoarfrost", origin, null, spawnFoes: false);
            await Frames(3);
            var ha = hoar.Arena;
            ha.Record("slash"); ha.Step(0.3f); bool notYet = ha.ReplayDue().Count == 0;
            ha.Step(0.4f); var due = ha.ReplayDue();
            bool hoarOk = notYet && due.Count == 1 && due[0] == "slash" && !ha.LanternShowsNextMove;
            rep += $"hoarfrost={notYet}/{due.Count}; ";
            hoar.QueueFree(); await Frames(2);

            var volt = Blockout.Build(this, "volt", origin, null, spawnFoes: false);
            await Frames(3);
            var va = volt.Arena;
            var sw = va.Pieces.Where(p => p.Kind == "switch").ToList();
            bool six = sw.Count == 6 && va.HealingSwitches == 6;
            va.Hit(Polarity.Electrostatic, sw[0].At); bool broke = va.HealingSwitches == 5;
            bool needStun = !va.PlayerClose(0);
            va.BossClose(0); bool healed = va.HealingSwitches == 6;
            int fin = 0; va.Finisher += () => fin++;
            va.Stunned = true;
            for (int i = 0; i < 6; i++) va.Break(i);
            bool wrong = !va.PlayerClose(2);
            for (int i = 0; i < 6; i++) va.PlayerClose(i);
            bool voltOk = six && broke && needStun && healed && wrong && fin == 1 && volt.States.Contains("vk_switches.finish");
            rep += $"volt={six}/{broke}/{needStun}/{healed}/{wrong}/{fin}; ";
            volt.QueueFree(); await Frames(2);

            var thrum = Blockout.Build(this, "thrum", origin, null, spawnFoes: false);
            await Frames(3);
            var ta = thrum.Arena;
            var bells = ta.Pieces.Where(p => p.Kind == "bell").Select(p => p.At).ToList();
            int staggers = 0, misses = 0, soon = 0, tfin = 0;
            bool answer = true;
            ta.Ring += b => { if (answer) ta.Hit(Polarity.Resonant, bells[b]); };
            ta.Stagger += () => staggers++; ta.Missed += () => misses++; ta.RingSoon += _ => soon++; ta.Finisher += () => tfin++;
            ta.KaelinHums = true;
            async Task Play(int[] pat) { ta.StartPattern(pat); for (int i = 0; i < 30; i++) ta.Step(0.25f); await Task.CompletedTask; }
            await Play(new[] { 0, 1, 2 });
            answer = false; await Play(new[] { 2, 1 }); bool missRow = ta.BellsInRow == 0 && misses == 2 && tfin == 1;
            answer = true;
            await Play(new[] { 1, 0, 2 }); await Play(new[] { 2 }); await Play(new[] { 2, 0 }); await Play(new[] { 0, 1 });
            bool thrumOk = bells.Count == 3 && missRow && staggers == 11 && soon >= 10 && tfin == 3 && ta.BellsInRow == 2 && thrum.States.Contains("tk_bells.finish");
            rep += $"thrum={bells.Count}/{missRow}/{staggers}/{soon}/{tfin}; ";
            thrum.QueueFree(); await Frames(2);

            var aqua = Blockout.Build(this, "aqua", origin, null, spawnFoes: false);
            await Frames(3);
            bool aquaOk = aqua.Arena != null && aqua.Arena.Pieces.Count == 0 && ((AquaKit)aqua.Kit).Pieces.Count(p => p.Kind == "sore") == 5;
            rep += $"aqua={aquaOk}";
            aqua.QueueFree(); await Frames(2);
            StoryFlags.ClearPrefix("power."); StoryFlags.ClearPrefix("labyrinth.");
            Check(pyreOk && hoarOk && voltOk && thrumOk && aquaOk,
                "levels (Keeper arenas): Pyre's six braziers (two blade hits put one out, the player's own fire relights it); the Rime Bride's one-beat input replay; Volt's six switches heal the Linesman while it holds them and finish it closed in order during a stun; the Bellwright's rings answered with Thrum stagger it and three patterns in a row finish it (Kaelin hums a beat early); Aqua's five sores stay AquaKit's",
                rep, "levels");
        }
    }
}
