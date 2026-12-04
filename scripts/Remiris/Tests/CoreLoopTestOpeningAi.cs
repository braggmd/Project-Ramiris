using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Playtest;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v10 polish (12/04): the AI the first two hours meet. Each Act 1 fight (enc_1_06 to enc_1_11) is staged in the
/// world level with a steady player who swings at the nearest foe, and the run is read the way a player would feel it:
/// how soon the first blow comes, how many foes swing at once, foes that never join in, falls, stuck foes and the AI's
/// frame cost. Tag: openai. Prints one line per fight ([openai]).</summary>
public partial class CoreLoopTest
{
    public static readonly string[] OpeningFights = { "enc_1_06", "enc_1_07", "enc_1_08", "enc_1_09", "enc_1_10", "enc_1_11" };

    public sealed class OpeningRun
    {
        public string Id = "", Outcome = "";
        public int Foes, Hits, MaxSwinging, NeverEngaged, Falls, StuckOut, Alive;
        public string SwingWho = "", LostWhy = "";
        public int LostTrack, Minded, Killed, GotAway; public bool PlacedOk; public int Jumps; public float OverBudget = -9f;
        public readonly Dictionary<string, int> States = new(), Routes = new();
        public float FirstHit = -1f, Seconds, AiMean, AiMax, HitsPerSec;
    }

    async Task OpeningAiTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        bool keepAuto = ElementWorld.AutoStep; ElementWorld.AutoStep = false;
        var lv = Remiris.Levels.Blockout.Build(this, "world", new Vector3(-72000f, 0f, -72000f), null, spawnFoes: false);
        await Frames(4);
        var at = lv.Markers.TryGetValue("w_cellar_prop_n", out var m) ? m.GlobalPosition + new Vector3(-8f, 0f, 0f) : lv.GlobalPosition;
        var runs = new List<OpeningRun>();
        bool godWas = P.Health.GodMode;
        bool onWas = FrameCost.On;
        // the full suite: an earlier test leaves the test room's shell up, and the room puts a player found outside it
        // back on its pad every physics frame; the fights are 100 km away, so hold the room still while they run
        var room = Remiris.Debugging.TestRoom.Live;
        bool roomWas = room != null && IsInstanceValid(room) && room.IsPhysicsProcessing();
        if (roomWas) room.SetPhysicsProcess(false);
        try
        {
            foreach (var id in OpeningFights)
            {
                if (Encounters.Get(id) == null) continue;
                runs.Add(await OpeningRunOne(lv, id, at));
            }
        }
        finally
        {
            FrameCost.On = onWas;
            if (roomWas && IsInstanceValid(room)) room.SetPhysicsProcess(true);
            P.Health.GodMode = godWas; P.DebugIFrames(0f); StealthWorld.Reset();
            P.Health.SetCurrent(P.Health.MaxHealth);
            lv.QueueFree();
            await Frames(3);
            ElementWorld.Reset(); ElementWorld.AutoStep = keepAuto;
        }
        foreach (var r in runs)
            GD.Print($"[openai] {r.Id}: foes {r.Foes} outcome '{r.Outcome}' in {r.Seconds:0.0}s, first blow {r.FirstHit:0.0}s, blows {r.Hits} ({r.HitsPerSec:0.00}/s), most swinging at once {r.MaxSwinging}, never engaged {r.NeverEngaged}, falls {r.Falls}, stuck outs {r.StuckOut}, AI {r.AiMean:0.00} ms mean / {r.AiMax:0.00} max; most at once: {r.SwingWho} (minded {r.Minded}); slain {r.Killed}, got away {r.GotAway}; lost track {r.LostTrack} ({r.LostWhy}); states: {string.Join(" ", r.States.OrderByDescending(kv => kv.Value).Take(8).Select(kv => $"{kv.Key}={kv.Value * 100 / System.Math.Max(1, r.States.Values.Sum())}%"))}");
        Check(runs.Count >= 5 && runs.All(r => r.PlacedOk && r.Jumps == 0 && r.Falls == 0 && r.NeverEngaged == 0),
            "openai every Act 1 fight in the world level: no foe falls out of the world and every foe joins the fight",
            string.Join(" | ", runs.Select(r => $"{r.Id} placed={r.PlacedOk} falls={r.Falls} idle={r.NeverEngaged}")), "openai");
        Check(runs.All(r => r.Outcome == "won" && r.Seconds < 40f && r.LostTrack == 0),
            "openai every Act 1 fight ends against a steady player inside 40 s, and no foe loses a player standing in the open (a broken cultist that gets clear escapes, a boss never runs)",
            string.Join(" | ", runs.Select(r => $"{r.Id} {r.Outcome} {r.Seconds:0}s lost={r.LostTrack} away={r.GotAway}")), "openai");
        Check(runs.Where(r => r.Id != "enc_1_09").All(r => r.FirstHit >= 0.4f && r.OverBudget <= 0.01f && r.Routes.Keys.All(k => k is "Circle>Approach" or "Approach>Windup" or "Strike>Windup")),
            "openai Act 1 fights read fair: the first blow comes after a beat and minded foes take turns: they come in only through the turn budget (two, the director opens a third at its peak; a leaderless feral pack takes no turns: canon)",
            string.Join(" | ", runs.Select(r => $"{r.Id} first={r.FirstHit:0.0}s minded={r.Minded} all={r.MaxSwinging} over={r.OverBudget:0.0} routes={string.Join(",", r.Routes.Select(kv => kv.Key + "=" + kv.Value))}")), "openai");
    }

    string OpeningState()
    {
        var it = (IStealthTarget)P;
        var busy = GetTree().GetNodesInGroup("enemy").OfType<EnemyAI>().Where(e => IsInstanceValid(e) && e.Target?.Body == P && e.Attacking)
            .Select(e => $"{e.Name}@{e.GlobalPosition.DistanceTo(P.GlobalPosition):0}m{(e.Freeze ? "/frozen" : "")}");
        return $"child={P.ChildMode} vis={it.Visibility:0.00} hidden={it.Hidden} catchable={it.Catchable} dead={P.Health.IsDead} paused={StealthWorld.Paused} dark={StealthTuning.DarknessAffectsSight} light={(Perception.LightLevelAt == Perception.DefaultLight ? "default" : Perception.LightLevelAt?.Method.DeclaringType?.Name)} lvl={Perception.LightLevelAt?.Invoke(P.GlobalPosition):0.00} token={AttackToken.Holder?.Name} inUse={AttackTickets.InUse(GetTree(), P, null):0.0} budget={AttackTickets.Budget(P):0.0} busy=[{string.Join(",", busy)}] dir={EncounterDirector.Readout} wx={Weather.Active}/{Weather.Forced} clock={Remiris.World.CityClock.Part} sight={Weather.SightMultAt(P.GlobalPosition):0.00} veto={AttackTickets.Veto.Count}";
    }

    async Task<OpeningRun> OpeningRunOne(Remiris.Levels.Blockout lv, string id, Vector3 at)
    {
        var r = new OpeningRun { Id = id };
        await Place(at, 0f, 4);
        r.PlacedOk = Flat(P.GlobalPosition - at).Length() <= 3f;
        P.Health.GodMode = true; P.Health.SetCurrent(P.Health.MaxHealth);
        StealthWorld.Reset();
        int fell0 = EnemyAI.FellOut, stuck0 = EnemyAI.StuckEscalations;
        var st = EncounterStage.Begin(lv, id, at, P);   // round the player, the way a fight finds them on the road
        await Frames(2);
        var engaged = new HashSet<EnemyAI>();
        var hooked = new HashSet<EnemyAI>();
        var hits0 = new Dictionary<EnemyAI, int>();
        var lastState = new Dictionary<EnemyAI, AiState>();
        var dead = new HashSet<EnemyAI>();
        float t = 0f, swingCd = 0f, recentBudget = 0f;
        var ai = new List<double>();
        FrameCost.On = true; FrameCost.Reset();
        const float Limit = 45f, Dt = 1f / 60f;
        while (t < Limit && !st.Ended)
        {
            foreach (var e in st.Spawned.Concat(st.Bosses))
            {
                if (!IsInstanceValid(e) || !hooked.Add(e)) continue;
                r.Foes++; hits0[e] = e.Hits;   // counted from Hits: a listener on OnAttackLanded would change how a Thrall's blow lands
            }
            foreach (var e in hooked)
            {
                if (IsInstanceValid(e) && e.Health.IsDead) dead.Add(e);
                if (!IsInstanceValid(e) || e.Health.IsDead) continue;
                var was = lastState.GetValueOrDefault(e, AiState.Idle); lastState[e] = e.State;
                if (was != e.State && e.State is AiState.Approach or AiState.Windup && Factions.Minded(e)) { var k = $"{was}>{e.State}"; r.Routes[k] = r.Routes.GetValueOrDefault(k) + 1; }
                if (e.State == AiState.Search && was is AiState.Chase or AiState.Circle or AiState.Approach or AiState.Recover)
                { if (r.LostTrack == 0) GD.Print($"[openai] {id} first lost: {e.Name} {e.Sense.Blocked} at {e.GlobalPosition.DistanceTo(P.GlobalPosition):0.0} m; " + OpeningState()); r.LostTrack++; var k = $"{e.Sense.Blocked}@{e.GlobalPosition.DistanceTo(P.GlobalPosition):0}m"; if (r.LostWhy.Length < 160) r.LostWhy += k + " "; }
            }
            int swinging = 0, minded = 0;
            foreach (var e in hooked)
            {
                if (!IsInstanceValid(e) || e.Health.IsDead) continue;
                if (e.State is not (AiState.Idle or AiState.Patrol)) engaged.Add(e);
                if (e.State is AiState.Windup or AiState.Strike && e.Target?.Body == P) { swinging++; if (Factions.Minded(e)) minded++; }
            }
            if (swinging > r.MaxSwinging) r.SwingWho = string.Join("+", hooked.Where(e => IsInstanceValid(e) && !e.Health.IsDead && e.State is AiState.Windup or AiState.Strike && e.Target?.Body == P).Select(e => e.Def.Id));
            foreach (var e in hooked) if (IsInstanceValid(e) && !e.Health.IsDead) { var k = $"{e.Def.Id}:{e.State}"; r.States[k] = r.States.GetValueOrDefault(k) + 1; }
            r.MaxSwinging = Mathf.Max(r.MaxSwinging, swinging);
            recentBudget = Mathf.Max(AttackTickets.Budget(P), recentBudget - Dt / 3f);   // a turn already granted runs on when the director tightens
            if (minded > 0) r.OverBudget = Mathf.Max(r.OverBudget, minded - recentBudget);   // the director may open a third turn at its peak
            r.Minded = Mathf.Max(r.Minded, minded);
            int hits = hooked.Where(IsInstanceValid).Sum(e => e.Hits - hits0[e]);
            if (hits > 0 && r.FirstHit < 0f) r.FirstHit = t;
            r.Hits = Mathf.Max(r.Hits, hits);
            // a steady player: a blow at the nearest foe in reach every 0.6 s
            swingCd -= Dt;
            if (swingCd <= 0f)
            {
                var near = hooked.Where(e => IsInstanceValid(e) && !e.Health.IsDead && e.GlobalPosition.DistanceTo(P.GlobalPosition) < 3.2f)
                    .OrderBy(e => e.GlobalPosition.DistanceSquaredTo(P.GlobalPosition)).FirstOrDefault();
                if (near != null) { near.Health.Damage(30f, P); swingCd = 0.6f; }
            }
            var pWas = P.GlobalPosition;
            await Frame();
            t += Dt;
            if (Flat(P.GlobalPosition - pWas).Length() > 20f) { r.Jumps++; GD.Print($"[openai] {id}: the player jumped {Flat(P.GlobalPosition - pWas).Length():0} m at {t:0.0}s"); }
            var c = FrameCost.Take();
            double ms = c.TryGetValue(FrameCost.Ai, out var x) ? x.ms : 0.0;
            ai.Add(ms);
        }
        FrameCost.On = false;
        r.Seconds = t; r.Outcome = st.Outcome;
        r.NeverEngaged = hooked.Count(e => !engaged.Contains(e));
        foreach (var e in hooked) if (IsInstanceValid(e) && e.Health.IsDead) dead.Add(e);
        r.Killed = dead.Count;
        r.GotAway = hooked.Count(e => !dead.Contains(e) && (!IsInstanceValid(e) || e.IsQueuedForDeletion()));
        r.Alive = hooked.Count(e => IsInstanceValid(e) && !e.Health.IsDead);
        r.Falls = EnemyAI.FellOut - fell0; r.StuckOut = EnemyAI.StuckEscalations - stuck0;
        r.HitsPerSec = t > 0f ? r.Hits / t : 0f;
        r.AiMean = ai.Count > 0 ? (float)ai.Average() : 0f; r.AiMax = ai.Count > 0 ? (float)ai.Max() : 0f;
        foreach (var e in st.Spawned.Concat(st.Bosses)) if (IsInstanceValid(e)) e.QueueFree();
        st.QueueFree();
        await Frames(3);
        return r;
    }
}
