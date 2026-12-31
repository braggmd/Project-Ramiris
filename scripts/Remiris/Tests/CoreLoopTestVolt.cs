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
        await VoltLinesTest(origin + new Vector3(900f, 0f, 0f));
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
            // a post taken for good softens every blow of his
            float hard = run.Moves.Blow; va.Taken.Add(5); lf.Step(0f); float soft = run.Moves.Blow; va.Taken.Remove(5); lf.Step(0f);
            Check(soft < hard && hard < 1f && Mathf.IsEqualApprox(run.Moves.Blow, hard), $"volt: the Linesman hits softer for each post taken for good", $"volt: the Linesman does not soften ({hard} -> {soft})");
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

    /// <summary>12/30: Stormheart's sites feed the lines, three drop the fence, the rest take posts; a load keeps them; the storm goes for bare steel.</summary>
    async Task VoltLinesTest(Vector3 origin)
    {
        StoryFlags.ClearPrefix("labyrinth.volt.");
        var lvl = Blockout.Build(this, "volt", origin, null, spawnFoes: false);
        await Frames(3);
        var vk = (VoltKit)lvl.Kit; var va = lvl.Arena;
        var hill = va.Centre; var space = P.GetWorld3D().DirectSpaceState;
        bool Shut() { using var ray = PhysicsRayQueryParameters3D.Create(hill + new Vector3(5f, 1f, -26f), hill + new Vector3(5f, 1f, -12f), 1); return space.IntersectRay(ray).Count > 0; }
        bool shut = vk.FenceUp && Shut();
        // 12/30 bot: nobody could walk up a raised site's ramp, its top was a lip a foot too low
        float lip = 0f; string where = ""; var open6 = lvl.Data.AllRooms.Where(x => x.Open).ToList();
        for (int i = 1; i < open6.Count; i++)
        {
            var r = open6[i]; if (r.At.Y < 0.5f) continue;
            var dir = lvl.RampDir[r.Id]; float last = float.NaN;
            var foot = lvl.RampFoot(r.Id) ?? Vector3.Zero; if (open6.Any(o => o != r && o.At.Y > 0.3f && ((o.At - foot) with { Y = 0f }).Length() < o.Radius)) { lip = 9f; where = r.Id + " foot inside a hill"; }
            for (float s = r.Radius + Mathf.Max(6f, r.At.Y * LevelTuning.SiteRampRun) - 1f; s > r.Radius - 2f; s -= 0.1f)
            {
                var at = lvl.World(r, dir * s); using var ray = PhysicsRayQueryParameters3D.Create(at + Vector3.Up * 3f, at + Vector3.Down * 20f, 1);
                var hit = space.IntersectRay(ray); if (hit.Count == 0) { lip = 9f; where = r.Id + " no ground"; break; }
                float y = hit["position"].AsVector3().Y; if (!float.IsNaN(last) && y - last > lip) { lip = y - last; where = $"{r.Id} at {s - r.Radius:0.0}"; }
                last = y;
            }
        }
        Check(lip < 0.12f, "volt: every raised site's ramp can be walked up, with no lip at its top", $"worst step {lip:0.00} m, {where}", "volt");
        vk.Feet = origin; vk.Step(0.05f);
        lvl.SetState("v3_board.done"); vk.Step(0.05f); lvl.SetState("v6_circuit.done"); vk.Step(0.05f);
        bool two = vk.FenceUp && vk.Lines.Count == 2 && vk.Goal.Contains("2 of 3");
        lvl.SetState("v2_switch.closed"); vk.Step(0.05f);
        await Frames(3);
        bool open = !vk.FenceUp && !Shut() && va.HealingSwitches == 6;
        lvl.SetState("v4_adept.down"); vk.Step(0.05f);
        int k = va.Taken.Count == 1 ? va.Taken.First() : -1; va.BossClose(k);
        bool post = va.HealingSwitches == 5 && k >= 0;
        lvl.QueueFree(); await Frames(2);
        // a load: what was finished stands finished
        lvl = Blockout.Build(this, "volt", origin, null, spawnFoes: false);
        await Frames(3);
        vk = (VoltKit)lvl.Kit; vk.Feet = origin; vk.Step(0.05f);
        bool kept = !vk.FenceUp && vk.Lines.Count == 4 && vk.WireLive && lvl.Arena.HealingSwitches == 5 && !vk.Lines.Contains("volt_r5");
        // the ridge: a charge from the hand runs out, three quick ones do it
        lvl.Entered.Add("volt_r5"); vk.Feet = origin;
        vk.Hit(Polarity.Electrostatic, vk.RidgeAt(0)); bool took = vk.RidgeSwitches[0];
        for (int i = 0; i < 100; i++) vk.Step(0.1f);
        bool leaks = took && !vk.RidgeSwitches[0];
        // and a bolt brought to a foe
        var foe = EnemyAI.Spawn(_main, "thrall", vk.RidgeAt(1) + Vector3.Up * 0.05f, 0f);
        await Frames(2); foe.Freeze_(true);
        vk.DebugBare = true; float hp = foe.Health.Current;
        for (int i = 0; i < 60 && vk.FoesStruck == 0; i++) { vk.Feet = vk.RidgeAt(1) + (vk.Warned ? Vector3.Back * 5f : Vector3.Back); vk.Step(0.1f); }
        bool struck = vk.FoesStruck == 1 && (foe.Health.IsDead || foe.Health.Current < hp) && vk.RidgeSwitches[1];
        vk.DebugBare = false; foe.QueueFree();
        for (int i = 0; i < 3; i++) vk.Hit(Polarity.Electrostatic, vk.RidgeAt(i));
        vk.Step(0.05f);
        bool quick = lvl.States.Contains("v5_switches.done") && vk.Lines.Count == 5 && vk.PostsTaken == 2;
        lvl.QueueFree(); StoryFlags.ClearPrefix("labyrinth.volt.");
        await Frames(2);
        Check(shut && two && open && post && kept, "volt: a live fence stands round the Linesman's ring until any three sites are finished; a fourth takes one of his posts for good, and a load keeps what was finished",
            $"shut={shut} two={two} open={open} post={post} kept={kept}", "volt");
        Check(leaks && struck && quick, "volt: on the storm ridge the bolt falls where bare steel stood, on a switch or a foe; a charge from the hand leaks away, and three quick ones still do it",
            $"leaks={leaks} struck={struck} ({vk.FoesStruck}) quick={quick}", "volt");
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
