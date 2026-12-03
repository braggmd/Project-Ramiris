using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Stormheart (Volt) on world chemistry, its room scripts, and the Linesman's twist: live posts feed his ward,
/// he mends cut lines (a hit stops the mend), wet ground carries his whip and frozen water stops it, all six dark opens
/// the finisher. Tag: volt.</summary>
public partial class CoreLoopTest
{
    async Task VoltTests()
    {
        StoryFlags.ClearPrefix("scene.sv_");
        LevelBeats.Enabled = false;
        var origin = P.GlobalPosition + new Vector3(0f, 80f, 6000f);
        var lvl = Blockout.Build(this, "volt", origin, null, spawnFoes: false);
        await Frames(3);
        var vk = lvl.Kit as VoltKit;
        // chemistry: r4's pools are water, r2's wire is metal
        bool water = vk != null && vk.Pieces.Where(p => p.Kind == "water_pool").All(p => ElementWorld.CellAt(p.At + Vector3.Up * 0.05f)?.Now == Surface.Water);
        bool metal = vk != null && vk.Pieces.Where(p => p.Kind == "wire").Any(p => ElementWorld.CellAt(p.At + Vector3.Up * 0.05f)?.Now == Surface.Metal);
        // room scripts
        lvl.Entered.Add("volt_r1"); vk?.Step(0.05f);
        lvl.Entered.Add("volt_r3"); vk?.Step(0.05f);
        vk?.Throw(vk.Order[1]); vk?.Step(0.05f);
        bool beats = vk != null && vk.Beats.Played.Contains("sv_r1") && vk.Beats.Played.Contains("sv_r3") && vk.Beats.Played.Contains("sv_r3_reset");
        vk?.Step(0.05f);
        bool once = vk != null && vk.Beats.Played.Count(x => x == "sv_r1") == 1;

        // the Linesman
        var errs = new System.Collections.Generic.List<string>();
        var data = BossData.Load("keeper_linesman", errs);
        var va = lvl.Arena;
        EnemyWard.Holds = _ => true;
        bool wasWard = EnemyWard.Enabled; EnemyWard.Enabled = true;
        var body = EnemyAI.Spawn(_main, data.Body, va.Centre + Vector3.Up * 0.05f, 0f);
        await Frames(3);
        body.Freeze_(true);
        var run = BossRunner.Attach(body, data, P, _ => true);
        await Frames(2);
        run.Moves.SetPhysicsProcess(false);
        var lf = LinesmanFight.Attach(va, run);
        lf.SetPhysicsProcess(false);
        lf.Beats.Player = () => null;
        await Frames(1);
        bool feeds = false, mends = false, stopped = false, wet = false, frozen = false, dark = false;
        var ward = run.Ward;
        if (ward != null)
        {
            // live posts feed the ward
            body.Health.Damage(Remiris.Shared.Constants.WardWearDamage * 0.4f / Mathf.Max(0.01f, Remiris.Shared.Constants.WardDamageMult));
            float w0 = ward.Integrity; lf.Step(1f); feeds = ward.Integrity > w0 && va.HealingSwitches == 6;
            // he mends a cut line; a hit on it first stops the mend
            va.Break(0);
            for (int i = 0; i < 12 && va.Mending < 0; i++) lf.Step(1f);
            int m = va.Mending;
            va.Break(m); stopped = m >= 0 && va.Mending < 0 && va.HealingSwitches == 5;
            for (int i = 0; i < 20 && va.HealingSwitches < 6; i++) lf.Step(0.5f);
            mends = va.HealingSwitches == 6 && lf.Mends >= 1;
        }
        // wet ground carries the whip past his reach; frozen water stops it
        var whip = data.Moves.First(x => x.Id == "line_whip");
        var ch = lf.Channels[0].GetCenter();
        var stand = new Vector3(ch.X, lf.ChannelTop + 0.05f, ch.Y);
        var away = (stand - body.GlobalPosition) with { Y = 0f };
        float reach = Mathf.Max(whip.Range, Remiris.Shared.Constants.BossMoveMinRange) + 2f;
        body.GlobalPosition = stand - (away.LengthSquared() > 0.01f ? away.Normalized() : Vector3.Forward) * reach;
        P.TeleportTo(stand, 0f); P.Velocity = Vector3.Zero;
        await Frames(1);
        float hp0 = P.Health.Current;
        string wetWhy = $"carries={lf.Carries(stand)} cell={ElementWorld.CellAt(stand)?.Now} dist={P.GlobalPosition.DistanceTo(body.GlobalPosition):0.0} reach={reach - 2f:0.0} p={P.GlobalPosition} stand={stand}";
        wet = lf.Carries(stand) && lf.WhipLanded(whip) && lf.WetHits == 1;
        ElementWorld.ApplyElementAt(stand, Polarity.Kinetic, 3f, 2f);
        frozen = !lf.Carries(stand) && !lf.WhipLanded(whip) && lf.WetHits == 1;
        // all six dark at once: ward down, finisher open
        int fin = 0; va.Finisher += () => fin++;
        for (int i = 0; i < 6; i++) va.Break(i);
        lf.Step(0.1f);
        bool stunnedOpen = va.HealingSwitches == 0 && lf.FinisherOpen && va.Stunned && fin == 0 && (ward == null || !ward.Up) && lvl.States.Contains("vk_switches.dark");
        for (int i = 0; i < 6; i++) { va.PlayerClose(i); lf.Step(0.1f); }
        dark = stunnedOpen && fin == 1 && lvl.States.Contains("vk_switches.finish");
        bool keeperBeats = lf.Beats.Played.Contains("sv_keeper_dark") && lf.Beats.Played.Contains("sv_keeper_wet") && lf.Beats.Played.Contains("sv_keeper_mend");
        body.QueueFree(); lvl.QueueFree();
        EnemyWard.Enabled = wasWard; LevelBeats.Enabled = true;
        P.Health.SetCurrent(P.Health.MaxHealth);
        await Frames(2);
        Check(water && metal && beats && once && feeds && mends && stopped && wet && frozen && dark && keeperBeats && errs.Count == 0,
            "volt: Stormheart's pools are water and its wire is metal; room scripts play once on the kit's events; the Linesman's live posts feed his ward, he mends a cut line and a hit stops the mend, wet ground carries his whip and frozen water stops it, all six dark drops the ward and opens the finisher",
            $"water={water} metal={metal} beats={beats} ({string.Join(",", vk?.Beats.Played ?? new())}) once={once} feeds={feeds} mends={mends} stopped={stopped} wet={wet} frozen={frozen} dark={dark} (fin {fin}, stunned {va.Stunned}, inOrder {va.InOrder}) keeperBeats={keeperBeats} ({string.Join(",", lf.Beats.Played)}) ward={ward != null} {wetWhy}", "volt");
    }

    async Task HoarBeatsTests()
    {
        StoryFlags.ClearPrefix("scene.hf_");
        LevelBeats.Enabled = false;
        var lvl = Blockout.Build(this, "hoarfrost", P.GlobalPosition + new Vector3(0f, 80f, 6800f), null, spawnFoes: false);
        await Frames(3);
        var hk = lvl.Kit as HoarfrostKit;
        hk?.Step(0.02f);
        lvl.Entered.Add("hoar_r1"); hk?.Step(0.02f);
        lvl.Respawn(); hk?.Step(0.02f);
        lvl.Entered.Add("hoar_r2"); hk?.Step(0.02f); hk?.Step(0.02f);
        var played = hk?.Beats?.Played ?? new System.Collections.Generic.List<string>();
        bool ok = played.Contains("hf_r1") && played.Contains("hf_r1_fall") && played.Contains("hf_r2") && played.Count(x => x == "hf_r1") == 1;
        lvl.QueueFree(); LevelBeats.Enabled = true;
        await Frames(2);
        Check(ok, "hoarfrost: the Ice Dungeon's room scripts play once on entering each room, and the first fall in a room plays its line",
            $"played={string.Join(",", played)}", "volt");
    }

    async Task DrawDawnBeatsTests()
    {
        StoryFlags.ClearPrefix("scene.dw_"); StoryFlags.ClearPrefix("scene.ft_");
        LevelBeats.Enabled = false;
        var lvl = Blockout.Build(this, "draw", P.GlobalPosition + new Vector3(0f, 80f, 7600f), null, spawnFoes: false);
        await Frames(3);
        var dk = lvl.Kit as DrawKit;
        lvl.Entered.Add("draw_r1"); dk?.Step(0.02f);
        lvl.Entered.Add("draw_r5"); dk?.StepInDrop(0); dk?.Step(0.02f);
        var dp = dk?.Beats?.Played ?? new System.Collections.Generic.List<string>();
        bool draw = dp.Contains("dw_r1") && dp.Contains("dw_r5") && dp.Contains("dw_r5_lost");
        // the Last Listener: standing up mid-story still carries it
        StoryFlags.Clear("labyrinth.draw.keeper"); StoryFlags.Clear("draw_listener_left_early");
        var seat = lvl.Arena;
        seat?.Sit(); seat?.Pick(0); seat?.Pick(0);
        seat?.Leave();
        bool left = StoryFlags.Has("labyrinth.draw.keeper") && StoryFlags.Has("draw_listener_left_early") && (seat?.SeatBeats?.Played.Contains("dw_ll_left") ?? false)
                    && (seat?.SeatBeats?.Played.Contains("dw_ll_look") ?? false);
        lvl.QueueFree(); await Frames(2);
        var dl = Blockout.Build(this, "dawnlight", P.GlobalPosition + new Vector3(0f, 80f, 8600f), null, spawnFoes: false);
        await Frames(3);
        var wk = dl.Kit as DawnKit;
        dl.Entered.Add("dawn_r1"); wk?.Step(0.02f);
        dl.Entered.Add("dawn_r4"); wk?.MakePool(dl.GlobalPosition); wk?.Step(0.02f);
        var fp = wk?.Beats?.Played ?? new System.Collections.Generic.List<string>();
        bool dawn = fp.Contains("ft_r1") && fp.Contains("ft_r4") && fp.Contains("ft_r4_pool");
        dl.QueueFree(); LevelBeats.Enabled = true;
        StoryFlags.Clear("labyrinth.draw.keeper"); StoryFlags.Clear("draw_listener_left_early");
        P.CutsceneLock = false;
        await Frames(2);
        Check(draw && left && dawn, "draw and dawnlight: the Deep Warren's and the King's Tomb's room scripts play on the kits' events; standing up from the Last Listener mid-story still carries her story",
            $"draw={draw} ({string.Join(",", dp)}) left={left} dawn={dawn} ({string.Join(",", fp)})", "volt");
    }

    async Task AquaThrumBeatsTests()
    {
        StoryFlags.ClearPrefix("scene.as_"); StoryFlags.ClearPrefix("scene.ic_");
        LevelBeats.Enabled = false;
        var lvl = Blockout.Build(this, "aqua", P.GlobalPosition + new Vector3(0f, 80f, 9600f), null, spawnFoes: false);
        await Frames(3);
        var ak = lvl.Kit as AquaKit;
        lvl.Entered.Add("aqua_r1"); ak?.Step(0.02f);
        lvl.Entered.Add("aqua_r2"); ak?.Step(0.02f);
        var ap = ak?.Beats?.Played ?? new System.Collections.Generic.List<string>();
        bool aqua = ap.Contains("as_r1") && ap.Contains("as_r2");
        lvl.QueueFree(); await Frames(2);
        var tl = Blockout.Build(this, "thrum", P.GlobalPosition + new Vector3(0f, 80f, 10600f), null, spawnFoes: false);
        await Frames(3);
        var tk = tl.Kit as ThrumKit;
        tl.Entered.Add("thrum_r1"); tk?.Step(0.02f);
        var tp = tk?.Beats?.Played ?? new System.Collections.Generic.List<string>();
        tl.Arena?.StartPattern(new[] { 0, 1, 2 });
        for (int i = 0; i < 10; i++) tl.Arena?.Step(0.5f);
        bool bell = tl.Arena?.SeatBeats?.Played.Contains("ic_bell_look") ?? false;
        bool thrum = tp.Contains("ic_r1");
        tl.QueueFree(); LevelBeats.Enabled = true;
        await Frames(2);
        Check(aqua && thrum && bell, "aqua and thrum: the Shallows' and Ironroot's room scripts play on the kits' events; the Bellwright's first toll plays its look",
            $"aqua={aqua} ({string.Join(",", ap)}) thrum={thrum} ({string.Join(",", tp)}) bell={bell}", "volt");
    }
}
