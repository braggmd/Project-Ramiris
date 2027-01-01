using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.World;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>Story lane hooks in the Keeper fights (12/10): move and ward lines, the Bride's lantern beats, the Mercy's
/// thrash, the leaning bell and the silence, the Shadow's thrown-back arts. Tag: keeperhooks.</summary>
public partial class CoreLoopTest
{
    async Task KeeperHooksTests()
    {
        ReleaseAll();
        var origin = new Vector3(620f, 0f, 620f);
        var home = new Vector3(30f, 0.05f, -55f);
        await Place(home, 0f, 6);

        async Task<(EnemyAI body, BossRunner run)> Keeper(string id, Vector3 at)
        {
            var errs = new List<string>();
            var data = BossData.Load(id, errs);
            var body = EnemyAI.Spawn(_main, data.Body, at, 0f);
            await Frames(3); body.Freeze_(true);
            var run = BossRunner.Attach(body, data, P, _ => true);
            await Frames(3);
            return (body, run);
        }
        async Task Through(BossRunner run) { for (int i = 0; i < 400 && run.Moves.Now != BossMoves.Step.Idle; i++) { P.Health.SetCurrent(P.Health.MaxHealth); await Frame(); } }

        // ---- every bs_keeper_<boss>_<move> file names a real move of that Keeper (else it could never play)
        {
            var bad = new List<string>();
            int files = 0;
            foreach (var k in Campaign.Keepers.Values.Select(v => v.Boss).Append("keeper_last_listener").Distinct())
            {
                var data = BossData.Load(k, new List<string>());
                foreach (var id in Dialogue.Ids().Where(x => x.StartsWith("bs_" + k + "_")))
                {
                    var tail = id[("bs_" + k + "_").Length..];
                    if (tail is "defeat" or "pre_good" or "pre_evil" or "ward") continue;
                    files++;
                    if (data == null || data.Moves.All(m => m.Id != tail)) bad.Add(id);
                    else if (BossMoves.FileLines(id).Length == 0) bad.Add(id + "(empty)");
                }
            }
            Check(files >= 20 && bad.Count == 0, "keeperhooks every Keeper move line file names one of that Keeper's moves",
                $"files={files} bad=[{string.Join(",", bad)}]", "keeperhooks");
        }

        // ---- move and ward lines: the first wind-up of a move speaks its line once; a ward re-form speaks the ward line
        {
            var (body, run) = await Keeper("keeper_rime_bride", P.GlobalPosition + Vector3.Forward * 6f);
            CombatBarks.ResetTimers();
            run.Moves.DebugStart("ice_lance");
            await Frames(3);
            int first = run.Moves.KeeperMoveBarks;
            string line = CombatBarks.LastLine;
            await Through(run);
            CombatBarks.ResetTimers();
            run.Moves.DebugStart("ice_lance");
            await Frames(3);
            int again = run.Moves.KeeperMoveBarks;
            await Through(run);
            CombatBarks.ResetTimers();
            var w = run.Ward;
            int before = run.Moves.KeeperWardBarks;
            if (w != null) { if (w.Up) w.Break("test", Polarity.Thermal); w.DebugReformNow(); }
            for (int i = 0; i < 60 && run.Moves.KeeperWardBarks == before; i++) { if (i == 5) CombatBarks.ResetTimers(); await Frame(); }   // the bar frees (bark timers run on the wall clock)
            string wardLine = CombatBarks.LastLine;
            bool wardOk = w != null && w.Reforms >= 1 && run.Moves.KeeperWardBarks == before + 1 && wardLine.Contains("Promise me");
            Check(first == 1 && again == 1 && line == "Hold." && wardOk, "keeperhooks a Keeper speaks a move's line on its first wind-up only, and its ward line when the ward re-forms",
                $"first={first} again={again} line={line} ward={wardOk} reforms={w?.Reforms} wardLine={wardLine} wait={run.Moves.WardLineWait:0.0} said={run.Moves.KeeperWardBarks} sameWard={ReferenceEquals(w, run.Moves.Ward)}", "keeperhooks");
            body.QueueFree(); await Frames(3);
        }

        // ---- the Rime Bride: the lantern's first named move plays hf_keeper_lantern; setting it down plays
        // hf_keeper_setdown and she copies nothing for a while
        {
            StoryFlags.Clear("scene.hf_keeper_lantern"); StoryFlags.Clear("scene.hf_keeper_setdown");
            StoryFlags.Set("hoar_lantern_carried");
            var (body, run) = await Keeper("keeper_rime_bride", P.GlobalPosition + Vector3.Forward * 6f);
            var f = RimeFight.Attach(null, run);
            bool carry = true; f.Lantern = () => carry;
            run.Moves.DebugStart("frost_veil");
            for (int i = 0; i < 5; i++) { f.Step(); await Frame(); }
            bool lantern = f.Beats.Played.Contains("hf_keeper_lantern");
            await Through(run);
            carry = false; f.Step();
            bool setdown = f.SetDowns == 1 && f.Beats.Played.Contains("hf_keeper_setdown") && run.Moves.CopyRestLeft > 0f;
            f.Step();
            Check(lantern && setdown && f.SetDowns == 1, "keeperhooks the Rime Bride's lantern beats: the first move the lantern shows, and the lantern set down mid-fight (she stops copying for a moment)",
                $"lantern={lantern} setdown={setdown} downs={f.SetDowns} rest={run.Moves.CopyRestLeft:0.0}", "keeperhooks");
            StoryFlags.Clear("hoar_lantern_carried");
            body.QueueFree(); await Frames(3);
        }

        // ---- the Drowned Mercy thrashes while the player is at a basin
        {
            StoryFlags.Clear("scene.as_mercy_thrash");
            var (body, run) = await Keeper("keeper_drowned_mercy", P.GlobalPosition + Vector3.Forward * 6f);
            var f = MercyFight.Attach(_main, null, run);
            bool at = false; f.AtBasin = () => at;
            run.Moves.DebugStart("undertow"); f.Step();
            int away = f.Thrashes;
            await Through(run);
            at = true;
            run.Moves.DebugStart("tide_wall"); f.Step(); f.Step();
            Check(away == 0 && f.Thrashes == 1 && f.Beats.Played.Contains("as_mercy_thrash"), "keeperhooks the Drowned Mercy's move while the player works a basin plays as_mercy_thrash",
                $"away={away} thrashes={f.Thrashes} played=[{string.Join(",", f.Beats.Played)}]", "keeperhooks");
            await Through(run);
            f.QueueFree(); body.QueueFree(); await Frames(3);
        }

        // ---- the Bellwright: the next bell leans back before it rings (ic_bell_next); the silence plays ic_bell_silence
        {
            StoryFlags.Clear("scene.ic_bell_next"); StoryFlags.Clear("scene.ic_bell_silence");
            var lv = Blockout.Build(this, "thrum", origin, null, spawnFoes: false);
            await Frames(3);
            var a = lv.Arena;
            var bell0 = a.GetNodeOrNull<Node3D>("Bell_1") ?? a.FindChild("Bell_1", true, false) as Node3D;
            a.StartPattern(new[] { 0 });
            bool leaned = false;
            for (int i = 0; i < 300 && a.Leans == 0; i++) await Frame();
            leaned = a.Leans == 1 && a.Leaning == 0 && bell0 != null && Mathf.Abs(bell0.Rotation.X) > 0.1f;
            for (int i = 0; i < 300 && a.Leaning >= 0; i++) await Frame();
            bool back = bell0 != null && Mathf.Abs(bell0.Rotation.X) < 0.01f;
            bool next = a.SeatBeats != null && a.SeatBeats.Played.Contains("ic_bell_next");
            var (body, run) = await Keeper("keeper_bellwright", P.GlobalPosition + Vector3.Forward * 6f);
            const string Tries = "boss.keeper_bellwright.tries";
            int tries = WorldState.GetInt(Tries);
            WorldState.Set(Tries, 1);
            run.Moves.Calm(30f);
            for (int i = 0; i < 300 && (a.BellsPending || run.Moves.Now != BossMoves.Step.Idle); i++) await Frame();   // the bell rung above
            var f = BellFight.Attach(a, run);
            // 12/31: he lets his bells ring out before the next toll; after a defeat the fight helps
            a.StartPattern(new[] { 0, 1, 2 });
            run.Moves.Calm(0.01f);
            int tolls0 = run.Moves.Tolls;
            bool waits = run.Moves.HeldByArena();
            for (int i = 0; i < 600 && a.BellsPending; i++) await Frame();
            bool free = !run.Moves.HeldByArena(); int missed = f.Misses, tolls = run.Moves.Tolls - tolls0;
            bool alone = !a.BellHelp;
            f.Free();
            WorldState.Set(Tries, 2);
            f = BellFight.Attach(a, run);
            Check(waits && free && missed == 3 && tolls == 0 && alone && a.BellHelp, "keeperhooks the Bellwright starts no toll while his bells still ring, and from the second try his bells stay open longer",
                $"waits={waits} free={free} missed={missed} tolls={tolls} alone={alone} help={a.BellHelp}", "keeperhooks");
            WorldState.Set(Tries, tries);
            run.Moves.DebugStart("silence");
            for (int i = 0; i < 400 && f.Silences == 0; i++) await Frame();
            bool silence = f.Silences == 1 && a.SeatBeats.Played.Contains("ic_bell_silence");
            Check(leaned && back && next && silence, "keeperhooks the bell about to ring leans back first (ic_bell_next), and the Bellwright's silence plays ic_bell_silence",
                $"leaned={leaned} back={back} next={next} silence={silence} leans={a.Leans}", "keeperhooks");
            // 01/01: a missed bell costs a little health, and nothing while he reels
            run.Moves.Calm(30f); P.Health.SetCurrent(50f); f.OnMissed(); float cost = 50f - P.Health.Current; for (int i = 0; i < 900 && run.Ward is { Up: false }; i++) { run.Ward.DebugReformNow(); await Frame(); } run.Ward?.Break("test"); await Frames(2); P.Health.SetCurrent(50f); f.OnMissed();
            Check(cost > 0f && run.Moves.ReelLeft > 0f && P.Health.Current >= 50f, "keeperhooks a bell missed while the Bellwright reels costs no health", $"cost={cost:0.0} reel={run.Moves.ReelLeft:0.0} hp={P.Health.Current:0}", "keeperhooks");
            await Through(run);
            body.QueueFree(); lv.QueueFree(); await Frames(3);
        }

        // ---- 12/31: every Keeper reels when their ward breaks: the move in hand is dropped and nothing starts until it is over
        {
            string bad = ""; int held = 0;
            foreach (var (id, move) in new[] { ("keeper_cinder_warden", "lamp_slam"), ("keeper_rime_bride", "veil_cut"), ("keeper_linesman", "line_whip"), ("keeper_drowned_mercy", "undertow"), ("keeper_bellwright", "toll"), ("keeper_kings_shadow", "your_kit") })
            {
                var (body, run) = await Keeper(id, P.GlobalPosition + Vector3.Forward * 5f);
                body.Freeze_(false); run.Moves.DebugStart(move); bool busy = run.Moves.Now == BossMoves.Step.Windup, up = run.Ward is { Up: true };
                run.Ward?.Break("test"); await Frames(3);
                float left = run.Moves.ReelLeft; int begun = run.Moves.Started; bool dropped = run.Moves.Now == BossMoves.Step.Idle;
                await Frames(150);
                bool still = run.Moves.Started == begun, stands = body.State is AiState.Stunned;
                for (int i = 0; i < 200 && run.Moves.ReelLeft > 0f; i++) await Frame();
                if (busy && up && dropped && still && stands && left > run.Data.StaggerSeconds - 0.5f && run.Moves.ReelLeft <= 0f) held++;
                else bad += $" {id}: busy={busy} up={up} dropped={dropped} still={still} state={body.State} left={left:0.0};";
                body.QueueFree(); await Frames(3);
            }
            Check(held == 6, "keeperhooks every Keeper you fight reels when their ward breaks, starts nothing until it is over, and then fights on", bad, "keeperhooks");
            {   // 01/01: the double toll's second ring died with the move only on paper: it still hit from a reeling Bellwright
                var (body, run) = await Keeper("keeper_bellwright", P.GlobalPosition + Vector3.Forward * 3f); body.Freeze_(false); P.Health.SetCurrent(9999f);
                run.Moves.DebugStart("double_toll"); int t0 = run.Moves.Tolls; for (int i = 0; i < 300 && run.Moves.Tolls == t0; i++) await Frame();
                bool rang = run.Moves.Tolls > t0; await Frames(2); run.Ward?.Break("test"); float hp = P.Health.Current; await Frames(120);
                Check(rang && run.Moves.ReelLeft > 0f && P.Health.Current >= hp, "keeperhooks the second ring of a double toll dies with the ward: a reeling Bellwright hurts nobody", $"rang={rang} reel={run.Moves.ReelLeft:0.0} hp={hp:0}->{P.Health.Current:0}", "keeperhooks");
                body.QueueFree(); await Frames(3);
            }
            {   // 01/01: the Warden's berserk rush belongs to the body, not to the boss file, so the reel has to stop it too, in its wind-up and on the run
                var (body, run) = await Keeper("keeper_cinder_warden", P.GlobalPosition + Vector3.Forward * 5f); body.Freeze_(false); await Frames(20);
                body.DebugRush(); await Frames(5); bool winds = body.Rushing; run.Ward?.Break("test"); await Frames(3); bool stopped = !body.Rushing && body.State is AiState.Stunned;
                float hp = P.Health.Current; int hits = body.RageRushHits; await Frames(150);
                Check(winds && stopped && body.RageRushHits == hits && P.Health.Current >= hp, "keeperhooks the Cinder Warden's berserk rush stops when its ward breaks", $"winds={winds} stopped={stopped} hits={body.RageRushHits - hits} state={body.State}", "keeperhooks");
                body.QueueFree(); await Frames(3);
            }
        }

        // ---- 12/31: her own ice doesn't break the Rime Bride's ward; the player's does
        {
            var (body, run) = await Keeper("keeper_rime_bride", P.GlobalPosition + Vector3.Forward * 5f);
            var w = run.Ward; bool up = w is { Up: true };
            ElementWorld.ApplyElementAt(body.GlobalPosition, Polarity.Kinetic, 1f, 0.8f, body); body.Host.Apply(StatusIds.Chilled); await Frames(3);
            bool holds = w is { Up: true };
            ElementWorld.ApplyElementAt(body.GlobalPosition, Polarity.Kinetic, 1f, 0.8f, P); await Frames(3);
            bool broke = w is { Up: false };
            Check(up && holds && broke, "keeperhooks the Rime Bride's own ice doesn't break her ward, and the player's ice does", $"up={up} holds={holds} broke={broke} power={w?.Power}", "keeperhooks");
            body.QueueFree(); ElementWorld.Reset(); await Frames(3);
        }

        // ---- the King's Shadow throws the player's own arts back: ft_shadow_kit on the first your_kit
        {
            StoryFlags.Clear("scene.ft_shadow_kit");
            var lv = Blockout.Build(this, "dawnlight", origin, null, spawnFoes: false);
            await Frames(3);
            var (body, run) = await Keeper("keeper_kings_shadow", P.GlobalPosition + Vector3.Forward * 6f);
            var f = ShadowFight.Attach(lv.Arena, run);
            run.Moves.DebugStart("your_kit");
            for (int i = 0; i < 5; i++) { f.Step(1f / 60f); await Frame(); }
            int one = f.KitThrows;
            await Through(run);
            run.Moves.DebugStart("your_kit");
            for (int i = 0; i < 5; i++) { f.Step(1f / 60f); await Frame(); }
            Check(one == 1 && f.KitThrows == 2 && f.Beats.Played.Count(x => x == "ft_shadow_kit") == 1, "keeperhooks the King's Shadow's first thrown-back art plays ft_shadow_kit, once",
                $"first={one} throws={f.KitThrows} played=[{string.Join(",", f.Beats.Played)}]", "keeperhooks");
            await Through(run);
            body.QueueFree(); lv.QueueFree(); await Frames(3);
        }
        P.Health.SetCurrent(P.Health.MaxHealth);
    }
}
