using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Items;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/31, tag "lanefights": the bot stands in the real lane for each of the three jobs with a fight and uses the player's own
/// buttons. `--lane-table` fights every job at three skills, four times each, and prints each one ([lanefight] lines).</summary>
public partial class CoreLoopTest
{
    async Task LaneFightTests()
    {
        const string T = "lanefights"; bool table = OS.GetCmdlineUserArgs().Contains("--lane-table");
        ReleaseAll(); DebugSettings.Reset(); GameSettings.ResetDefaults(); P.SetChildMode(false); EquipHand(ItemDatabase.StreetCleaver, true); float skill0 = FightBot.Skill;
        StoryFlags.Clear(); Campaign.OpenedThisRun.Clear(); CityWorks.Reset(); CityClock.SkipTo(11f); WorldState.Set("act", 1); bool imm = LivingBodies.Immediate; LivingBodies.Immediate = true; var forced = Weather.Forced; Weather.Forced = WeatherKind.Clear;
        SideStreets.LoadHomes(true); foreach (var j in SideStreets.Jobs) WorldState.Set(j.Key, 0);
        var at = new Vector3(-3000f, 300f, -3000f); var plaza = TestPlaza(at); await Frames(2); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Quiet = false; WorldHome.Build(plaza, P); await Frames(3); var k = WorldHome.Kit; var ss = k.Lanes; k.SetPhysicsProcess(false); k.FreezeFoes = true; ss.MomentsManual = true;
        var sum = new Dictionary<string, (float sec, float hurt, int won, int n)>(); var odd = new List<string>();
        async Task Fight(string id, float skill, int round)
        {
            var j = SideStreets.Jobs.First(x => x.Id == id); var r = ss.ResidentOf(j.Giver); FightBot.Skill = skill; GD.Seed((ulong)(round + 1));
            foreach (var x in SideStreets.Jobs) WorldState.Set(x.Key, 0); ss.LifeTick(0.1f, P.GlobalPosition); CityClock.SkipTo(j.Night ? 22f : 12f); WorldState.Set(j.Key, 1);
            var post = ss.ToGlobal(r.Frame * new Vector3(2.4f, 0.3f, 6.6f)); P.TeleportTo(post, 0f); P.ClearCrouch(); P.Health.SetCurrent(9999f); P.Stamina.Refill();
            var bot = new FightBot(); float t = 0f, fight = 0f, taken = 0f, hp = P.Health.Current, first = -1f; EnemyAI eye = null; float turnT = 0f; var all = new List<EnemyAI>(); string end = "timeout";
            while (t < 120f)
            {
                t += 1f / 60f; ss.LifeTick(1f / 60f, P.GlobalPosition); await Frame(); if (P.Health.Current < hp) taken += hp - P.Health.Current; hp = P.Health.Current;
                foreach (var f in ss.JobFoes) if (!all.Contains(f)) { all.Add(f); if (first < 0f) first = t; }
                if (SideStreets.StateOf(j) == SideStreets.Got) { end = "won"; break; } if (P.Health.IsDead || hp <= 0f) { end = "lost"; break; }
                var on = ss.JobFoes.Where(e => IsInstanceValid(e) && !e.Health.IsDead).OrderBy(e => e.GlobalPosition.DistanceTo(P.GlobalPosition)).ToList();
                if (on.Count == 0 || on[0].GlobalPosition.DistanceTo(P.GlobalPosition) > 11f && fight == 0f) continue; fight += 1f / 60f;
                if (eye == null || !on.Contains(eye)) { eye = on[0]; turnT = 0f; } else if (on[0] != eye && (turnT += 1f / 60f) > 0.65f - skill * 0.5f) { eye = on[0]; turnT = 0f; } else if (on[0] == eye) turnT = 0f;
                on.Remove(eye); on.Insert(0, eye); bot.PilotFor(P, on, 1f / 60f);
            }
            bot.ReleaseAll(); ReleaseAll(); var key = $"{id} {skill:0.0}"; var v = sum.GetValueOrDefault(key); sum[key] = (v.sec + fight, v.hurt + taken, v.won + (end == "won" ? 1 : 0), v.n + 1);
            string left = string.Join(" ", ss.JobFoes.Where(IsInstanceValid).Select(e => $"{e.Name}:{e.State}@{e.GlobalPosition.DistanceTo(P.GlobalPosition):0}m,y{ss.ToLocal(e.GlobalPosition).Y:0.0}")); if (end == "timeout") odd.Add($"{key} {left}");
            GD.Print($"[lanefight] {key} round {round}: {end}, {fight:0.0}s, took {taken:0} of {P.Health.MaxHealth:0}, they came after {first:0.0}s, foes hp {string.Join("/", all.Where(IsInstanceValid).Select(e => $"{e.Health.MaxHealth:0}"))} {left}");
            WorldState.Set(j.Key, 0); ss.LifeTick(0.1f, P.GlobalPosition); if (P.Health.IsDead) { await Frames(200); P.Health.SetCurrent(9999f); await AliveAgain(); await Frames(4); } P.Health.SetCurrent(9999f); await Frames(5);
        }
        string only = OS.GetCmdlineUserArgs().Where(a => a.StartsWith("--lane-only=")).Select(a => a[12..]).LastOrDefault(""); foreach (string id in new[] { "scratching", "collectors", "hounds", "gallery", "fresh_paint" }.Where(i => only == "" || only.Contains(i))) foreach (float sk in table ? new[] { 0.3f, 0.6f, 0.9f } : new[] { 0.3f, 0.9f }) for (int i = 0; i < (table ? 3 : 1); i++) await Fight(id, sk, i);
        string all_ = string.Join("; ", sum.Select(kv => $"{kv.Key}: {kv.Value.won}/{kv.Value.n}, {kv.Value.sec / kv.Value.n:0}s, took {kv.Value.hurt / kv.Value.n:0}")); GD.Print("[lanefight] " + all_);
        Check(odd.Count == 0, "lanefights each of the five ends one way or the other", string.Join("; ", odd), T);
        Check(sum.Where(kv => kv.Key.EndsWith("0.9")).All(kv => kv.Value.won == kv.Value.n), "lanefights a careful player keeps every door", all_, T);

        foreach (var j in SideStreets.Jobs) WorldState.Set(j.Key, 0); FightBot.Skill = skill0; LivingBodies.Immediate = imm; Weather.Forced = forced; CityWorks.Reset(); StoryFlags.Clear(); P.Health.SetCurrent(9999f); P.TeleportTo(at + Vector3.Up * 0.3f, 0f); WorldHome.Close(plaza); plaza.QueueFree(); WorldHome.Quiet = true; await Frames(3);
    }
}
