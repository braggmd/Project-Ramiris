using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>12/31: Pack Hunters that hunt together (AI/EnemyAIPack.cs). Tag: pack. `--pack-table` fights the old pack and the new one at
/// three skills and prints how long, how many wounds, how many calls ([pack] lines).</summary>
public partial class CoreLoopTest
{
    async Task PackTests()
    {
        ReleaseAll(); DebugSettings.Reset(); GameSettings.ResetDefaults(); P.SetChildMode(false); EquipHand(ItemDatabase.StreetCleaver, true); bool was = PackHunt.On; float skill0 = FightBot.Skill;
        var at = new Vector3(3000f, 300f, 3000f);
        var floor = new StaticBody3D { Name = "PackYard" }; floor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(60f, 1f, 60f) }, Position = Vector3.Down * 0.5f }); _main.AddChild(floor); floor.GlobalPosition = at;

        async Task<List<EnemyAI>> Set(int n, float gap = 9f)
        {
            P.TeleportTo(at + Vector3.Up * 0.05f, 0f); P.Health.SetCurrent(9999f); P.Stamina.Refill(); await Frames(20); var foes = new List<EnemyAI>();
            for (int i = 0; i < n; i++) { var e = EnemyAI.Spawn(_main, "thrall_pack", at + new Vector3((i - (n - 1) * 0.5f) * 2.4f, 0.05f, -gap), Mathf.Pi); foes.Add(e); }
            await Frames(3); foreach (var e in foes) { e.Sense.Awareness = 1f; e.Sense.LastKnown = P.GlobalPosition; e.Sense.HasLastKnown = true; e.Enter(AiState.Chase); }
            return foes;
        }
        async Task Clear(List<EnemyAI> foes) { ReleaseAll(); foreach (var e in foes) if (IsInstanceValid(e)) e.QueueFree(); await Frames(3); }

        // a player who stands and looks one way: the caller stays in front, the other comes from behind
        PackHunt.On = true; int calls0 = PackHunt.Calls, rush0 = PackHunt.Rushes; var two = await Set(2); int inEye = 0, seen = 0, back = 0, bites = 0; float hp0 = P.Health.Current;
        for (int i = 0; i < 60 * 9; i++)
        {
            await Frame(); if (PackHunt.Current is not { Caller: { } c } h) continue;
            if (h.Now == PackHunt.Beat.Call) { seen++; if (h.Behind(c) < 75f) inEye++; }
            foreach (var e in two) if (e.State == AiState.Strike && e.StateTime < 0.02f) { bites++; if (h.Behind(e) > 90f) back++; }
        }
        float hurt = hp0 - P.Health.Current;
        Check(PackHunt.Calls - calls0 >= 2 && PackHunt.Rushes - rush0 >= 2 && inEye > seen * 0.8f && back >= 1 && hurt > 0f, "pack: with two on you, one stays in your eye and calls, and the other comes at your back", $"calls={PackHunt.Calls - calls0} rushes={PackHunt.Rushes - rush0} inEye={inEye}/{seen} bites={bites} fromBehind={back} hurt={hurt:0}", "pack");
        await Clear(two);

        // the caller is struck before the call is out
        two = await Set(2); int cut0 = PackHunt.CallsCut; rush0 = -1; bool stood = false; PackHunt hunt = null;
        for (int i = 0; i < 60 * 8; i++)
        {
            await Frame(); hunt = PackHunt.Current; if (hunt == null) continue;
            if (rush0 < 0 && hunt.Now == PackHunt.Beat.Call) { rush0 = PackHunt.Rushes; hunt.Caller.Health.Damage(20f, P); }
            else if (rush0 >= 0 && hunt.Now == PackHunt.Beat.Loose) { await Frames(20); stood = two.Where(e => e.State == AiState.Chase).All(e => (e.LinearVelocity with { Y = 0f }).Length() < 2f); break; }
        }
        Check(PackHunt.CallsCut > cut0 && PackHunt.Rushes == rush0 && stood, "pack: a blow on the caller cuts the call; no rush comes and both stand open", $"cut={PackHunt.CallsCut - cut0} rushes={PackHunt.Rushes - rush0} stood={stood}", "pack");
        // and killed: the other loses heart, then fights alone
        int lost0 = PackHunt.HeartsLost; if (PackHunt.Current is { Caller: { } dies }) dies.Health.Damage(9999f, P); await Frames(6);
        var left = two.FirstOrDefault(e => IsInstanceValid(e) && !e.Health.IsDead); bool slack = left?.SlackT > 0f; await Frames(90);
        Check(PackHunt.HeartsLost > lost0 && slack && left != null && IsInstanceValid(left) && PackHunt.For(left) == null, "pack: kill the caller and the other stands slack for a beat, then hunts alone", $"lost={PackHunt.HeartsLost - lost0} slack={slack}", "pack");
        await Clear(two);

        // the bot against them
        bool table = OS.GetCmdlineUserArgs().Contains("--pack-table"); var sum = new Dictionary<string, (float sec, float hurt, int won, int n)>();
        async Task Fight(bool on, float skill, int n, int round)
        {
            PackHunt.On = on; FightBot.Skill = skill; GD.Seed((ulong)(round + 1)); var foes = await Set(n); var bot = new FightBot(); float t = 0f, low = P.Health.Current, taken = 0f, hp = P.Health.Current; EnemyAI eye = null; float turnT = 0f; int c0 = PackHunt.Calls, x0 = PackHunt.CallsCut;
            while (t < 60f && !P.Health.IsDead && P.Health.Current > 0f)
            {
                t += 1f / 60f; await Frame(); if (P.Health.Current < hp) taken += hp - P.Health.Current; hp = P.Health.Current; low = Mathf.Min(low, hp);
                var on_ = foes.Where(e => IsInstanceValid(e) && !e.Health.IsDead).OrderBy(e => e.GlobalPosition.DistanceTo(P.GlobalPosition)).ToList(); if (on_.Count == 0) break;
                if (table && round == 0 && on && ((int)(t * 60f)) % 9 == 0) GD.Print($"[pack-t] {t:0.00} P={P.Combat.Phase} {string.Join(" | ", foes.Where(IsInstanceValid).Select(e => $"{e.State} hp={e.Health.Current:0} r={e.GlobalPosition.DistanceTo(P.GlobalPosition):0.0} behind={PackHunt.Current?.Behind(e):0} v={e.LinearVelocity.Length():0.0} {(PackHunt.Current is { } hh ? (hh.Caller == e ? "C" : hh.Runner == e ? "R" : "-") + hh.Now : "")} {e.LastReaction}"))}");
                // a person needs a moment to see who is on them now and turn: half a second for a slow one, a fifth for a quick one
                if (eye == null || !on_.Contains(eye)) { eye = on_[0]; turnT = 0f; } else if (on_[0] != eye && (turnT += 1f / 60f) > 0.65f - skill * 0.5f) { eye = on_[0]; turnT = 0f; } else if (on_[0] == eye) turnT = 0f;
                on_.Remove(eye); on_.Insert(0, eye);
                bot.PilotFor(P, on_, 1f / 60f);
            }
            bot.ReleaseAll(); bool won = foes.All(e => !IsInstanceValid(e) || e.Health.IsDead); var key = $"{(on ? "new" : "old")} n={n} skill={skill:0.0}"; var v = sum.GetValueOrDefault(key); sum[key] = (v.sec + t, v.hurt + taken, v.won + (won ? 1 : 0), v.n + 1);
            if (table) GD.Print($"[pack] {key} round {round}: {(won ? "won" : "lost")} in {t:0.0}s, took {taken:0}, lowest {low:0}, calls {PackHunt.Calls - c0} cut {PackHunt.CallsCut - x0}");
            await Clear(foes); if (P.Health.IsDead) { P.Health.SetCurrent(9999f); await Frames(4); }
        }
        foreach (float sk in table ? new[] { 0.3f, 0.6f, 0.9f } : new[] { 0.6f }) foreach (int n in table ? new[] { 2, 3 } : new[] { 2 }) for (int r = 0; r < (table ? 4 : 8); r++) foreach (bool on in new[] { false, true }) await Fight(on, sk, n, r);
        var o = sum["old n=2 skill=0.6"]; var w = sum["new n=2 skill=0.6"];
        Check(w.won == w.n && w.sec > o.sec * 1.5f && w.hurt > o.hurt, "pack: a pair that hunts together lasts longer and hurts more than two that walk straight up, and a fair player still wins", string.Join("; ", sum.Select(kv => $"{kv.Key}: {kv.Value.won}/{kv.Value.n} won, {kv.Value.sec / kv.Value.n:0.0}s, took {kv.Value.hurt / kv.Value.n:0}")), "pack");
        PackHunt.On = was; FightBot.Skill = skill0; P.Health.SetCurrent(9999f); P.TeleportTo(_main.GlobalPosition + Vector3.Up, 0f); floor.QueueFree(); await Frames(3);
    }
}
