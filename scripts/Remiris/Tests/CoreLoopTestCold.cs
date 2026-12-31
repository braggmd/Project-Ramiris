using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/30, Chapter 3: the hill with the cold door (Levels/BreakInCold.cs) and the rescue in "Who You House". Tag: cold.
/// The ways in are walked under tag breakin.</summary>
public partial class CoreLoopTest
{
    async Task ColdTests()
    {
        ReleaseAll();
        var kept = StoryFlags.All.ToList();
        var yard = new Node3D { Name = "ColdYard" }; _main.AddChild(yard);
        var floor = new CsgBox3D { Name = "ColdFloor", Size = new Vector3(120f, 1f, 120f), UseCollision = true }; yard.AddChild(floor);
        var c = new Vector3(6400f, 300f, 5000f); floor.GlobalPosition = c + Vector3.Down * 0.5f;
        var told = new List<string>(); var d = BreakIn.Get("cold_pens");
        async Task<BreakIn> Up(bool still = true)
        {
            told.Clear(); var b = BreakIn.Build(yard, d, c - d.At); b.Tell = told.Add; await Frames(4);
            P.ClearCrouch(); P.TeleportTo(b.W(new Vector3(0f, 0.06f, -40f)), 0f); await Frames(2);
            b.Begin(P); await Frames(6);
            if (still) foreach (var e in b.Foes) { e.Freeze_(true); e.Blind = true; }
            return b;
        }
        async Task Gone(BreakIn b) { b.End(); b.QueueFree(); await Frames(3); }
        BreakIn.Barrier Ice(BreakIn b, string id) => b.Barriers.First(x => x.Def.Id == id);
        BreakIn.Sleeper Of(BreakIn b, string id) => b.Sleepers.First(s => s.Def.Id == id);
        // the player stands out of everybody's way: on the bank of the hill
        void Aside(BreakIn b) => P.TeleportTo(b.W(new Vector3(0f, 0.06f, -44f)), 0f);

        // ---- heat on the ice wakes what is behind it, and a stolen beast goes for the keepers
        {
            var b = await Up(); int asleep = b.Sleepers.Count(s => !s.Awake && s.Body.Blind);
            Ice(b, "ice_left").Host.Apply(StatusIds.HeatWrite, 2); await Frames(4);
            var s = Of(b, "hollowhorn"); bool woke = s.Awake && s.How == "fire", rest = !Of(b, "second").Awake && !Of(b, "turned").Awake;
            var keepers = b.Foes.Where(e => e != s.Body).ToList(); bool hit = false; EnemyAI at = null;
            for (int i = 0; i < 60 * 14 && !hit; i++) { await Frames(1); if (IsInstanceValid(s.Body) && s.Body.RampageTarget is EnemyAI k) at = k; hit = keepers.Any(e => !IsInstanceValid(e) || e.Health.Current < e.Health.MaxHealth); }
            Check(asleep == 3 && woke && rest && hit && at is { CultKin: true } && !b.Seen, "cold heat: fire on a pen's ice wakes that beast and no other, and a stolen beast goes for the Cult's own keepers", $"st={s.Body?.State} err={s.Body?.Errand} un={s.Body?.Unleashed} pos={b.ToLocal(s.Body.GlobalPosition).Snapped(0.1f)} rt={s.Body?.RampageTarget?.Name} asleep={asleep} woke={woke} rest={rest} hit={hit} at={at?.Def.Id} seen={b.Seen}", "cold");
            await Gone(b);
        }
        // ---- the chalked one is the Shepherd's already: it walks past them, and wants the player
        {
            var b = await Up(); b.DebugBlade = false;
            Ice(b, "ice_mid").Host.Apply(StatusIds.HeatWrite, 2); await Frames(4);
            var s = Of(b, "turned"); var keepers = b.Foes.Where(e => e != s.Body).ToList(); bool never = true;
            P.TeleportTo(b.W(new Vector3(6.2f, 0.06f, -10f)), 0f);
            Node3D want = null;
            for (int i = 0; i < 60 * 4; i++) { P.Health.Heal(999f); await Frames(1); want = s.Body.RampageTarget ?? want; never &= s.Body.RampageTarget is not EnemyAI { CultKin: true }; }
            Check(s.Awake && never && want == P && keepers.All(e => e.Health.Current >= e.Health.MaxHealth) && told.Contains(StoryDraft.SleeperTurned), "cold chalk: the marked beast never touches a keeper and comes for the player", $"awake={s.Awake} never={never} want={want?.Name}", "cold");
            await Gone(b);
        }
        // ---- frost puts a loose one back to sleep, and warmth wakes it again
        {
            var b = await Up(); Ice(b, "ice_right").Host.Apply(StatusIds.HeatWrite, 2); await Frames(4);
            var s = Of(b, "second"); bool up = s.Awake && b.Foes.Contains(s.Body);
            var host = StatusHost.FindOn(s.Body);
            for (int i = 0; i < 6 && s.Awake; i++) { host.Apply(StatusIds.StripWrite, 1); await Frames(2); }
            bool down = !s.Awake && s.Body.FrozenByDirector && !b.Foes.Contains(s.Body); int slept = s.Slept;
            var lay = s.Body.GlobalPosition; await Frames(90); bool still = lay.DistanceTo(s.Body.GlobalPosition) < 0.6f && !s.Awake;
            for (int i = 0; i < 6 && !s.Awake; i++) { host.Apply(StatusIds.HeatWrite, 2); await Frames(2); }
            Check(up && down && slept == 1 && still && s.Awake, "cold frost: freezing a loose beast puts it back to sleep where it stands, until something warms it", $"host={string.Join(",", host.Active.Keys)} fz={s.Body.FrozenByDirector} up={up} down={down} still={still} again={s.Awake}", "cold");
            await Gone(b);
        }
        // ---- a brazier put out by hand brings one keeper over to light it, and they go back to their beat
        {
            var b = await Up(still: false); var fire = b.Braziers[0];
            foreach (var e in b.Foes) e.Blind = true;
            P.TeleportTo(b.W(fire.Def.At + new Vector3(0.9f, 0.06f, 0f)), 0f); await Frames(2);
            for (int i = 0; i < 60 * 3 && fire.Lit; i++) { b.DebugUse = true; await Frames(1); }
            bool dark = !fire.Lit && told.Contains(StoryDraft.BrazierOut), quiet = !b.Seen; Aside(b);
            EnemyAI who = null; int most = 0;
            for (int i = 0; i < 60 * 40 && !fire.Lit; i++) { await Frames(1); who ??= fire.Coming; most = Mathf.Max(most, b.Foes.Count(e => e.Errand != null)); }
            bool lit = fire.Lit && fire.Relit == 1; await Frames(60 * 8);
            Check(dark && quiet && who != null && lit && most == 1 && who.State is AiState.Patrol or AiState.Idle or AiState.GiveUp, "cold brazier: smother one and exactly one keeper comes to light it again, then goes back", $"dark={dark} quiet={quiet} who={(who == null ? "none" : who.Def.Id)} lit={lit} most={most} then={who?.State}", "cold");
            await Gone(b);
        }
        // ---- tipped with a blade, its coals melt the pen beside it a moment later, and it stays dark
        {
            var b = await Up(); var fire = b.Braziers[1];
            P.TeleportTo(b.W(fire.Def.At + new Vector3(0.9f, 0.06f, 0f)), 0f); await Frames(2);
            b.DebugBlade = true; b.Tick(0.016f); bool shut = !Ice(b, "ice_left").Open && fire.Tipped; Aside(b);
            await Frames((int)(60 * (Constants.ColdMeltSeconds + 0.5f)));
            bool open = Ice(b, "ice_left").Open && Of(b, "hollowhorn").Awake; await Frames(60 * 6);
            Check(shut && open && !fire.Lit && fire.Relit == 0, "cold coals: a tipped brazier melts the ice beside it after a moment, not at once, and nobody lights it again", $"shut={shut} open={open} lit={fire.Lit}", "cold");
            await Gone(b);
        }
        // ---- the one you came for walks out behind you, and it is only over once you are both clear
        {
            var b = await Up(); P.TeleportTo(b.W(d.Goal + new Vector3(0f, 0.06f, -0.6f)), 0f); await Frames(2);
            var one = b.Captive; bool there = IsInstanceValid(one); b.DebugUse = true; b.Tick(0.016f); bool cut = b.Reached, early = b.Finished;
            foreach (var bar in b.Barriers.Where(x => x.Def.Id == "cold_door")) bar.Host?.Apply(StatusIds.HeatWrite, 2);
            await Frames(3); var way = d.Ways.First(w => w.Id == "front").Walk; float far = 0f;
            for (int s = way.Count - 1; s >= 0; s--) { P.TeleportTo(b.W(way[s].At) + Vector3.Up * 0.06f, 0f); await Frames(70); far = Mathf.Max(far, one.GlobalPosition.DistanceTo(P.GlobalPosition)); }
            bool outside = Mathf.Abs(b.ToLocal(one.GlobalPosition).Z) > d.Half.Y; Aside(b); await Frames(2);
            Check(there && cut && !early && outside && far < 8f && b.Finished, "cold rescue: cut loose, they follow the player out, and it counts once the player is clear", $"there={there} cut={cut} early={early} outside={outside} far={far:0.0} done={b.Finished}", "cold");
            await Gone(b);
        }
        // ---- the grate at the back opens from the inside, for whoever dropped in by the shaft
        {
            var b = await Up(); P.TeleportTo(b.W(new Vector3(-9.2f, 0.06f, 11.6f)), 0f); await Frames(2); var grate = b.Barriers.First(x => x.Def.Id == "drain");
            bool shut = !grate.Open; b.DebugUse = true; for (int i = 0; i < 80 && !grate.Open; i++) { P.TeleportTo(b.W(new Vector3(-9.2f, 0.06f, 11.6f)), 0f); b.DebugUse = true; b.Tick(0.05f); }
            Check(shut && grate.Open, "cold grate: someone who came in by the shaft can open the channel from the inside", $"shut={shut} open={grate.Open} hint={b.D.Ways.Count}", "cold");
            await Gone(b);
        }
        // ---- the story: only a refusal sends the player there, and paying still ends the quest
        {
            StoryFlags.Clear(); bool shut = !QuestCheck.Holds(d.After); var q = QuestData.Load("q_main_sc_2_11", new List<string>()); string step = q.Steps.First(s => s.Id == "cold").Done[0];
            bool waits = !QuestCheck.Holds(step);   // (before the answer the step must stay open: it once closed itself while the note was still being read)
            StoryFlags.Set("house.ransom_paid"); bool paid = QuestCheck.Holds(step) && !QuestCheck.Holds(d.After);
            StoryFlags.Clear(); StoryFlags.Set("house.rescued"); bool goes = QuestCheck.Holds(d.After) && !QuestCheck.Holds(step);
            StoryFlags.Set("breakin.cold_pens.done"); bool done = QuestCheck.Holds(step);
            StoryFlags.Set("origin.family"); string home = StoryDraft.JobWon("cold_pens"); StoryFlags.Clear("origin.family"); string other = StoryDraft.JobWon("cold_pens");
            var jq = Campaign.JobQuests.FirstOrDefault(x => x.Final == "cold_pens");
            Check(shut && waits && paid && goes && done && home.StartsWith("Your parent") && !other.Contains("parent") && jq?.Quest == "q_main_sc_2_11", "cold story: refusing the deal sends the player to the hill, every other answer goes straight on, and the words fit who raised them", $"shut={shut} waits={waits} paid={paid} goes={goes} done={done}", "cold");
            var errs = new List<string>(); var next = QuestData.LoadRoute(Campaign.SliceNextRoute, errs, null)?.Quests.ToList() ?? new List<string>();
            Check(next.Count > 0 && next.Contains("q_main_sc_2_11") && next.IndexOf("q_main_sc_2_06") == next.IndexOf("q_main_ch3_market") + 2 && next.IndexOf("q_lab_volt") == next.IndexOf("q_main_ch3_market") + 1, "cold route: the slice's second part goes from the buyer's book to Stormheart, then the fence and the hill", string.Join(",", next.TakeLast(4)), "cold");
        }
        ReleaseAll(); P.ClearCrouch(); yard.QueueFree(); StoryFlags.Clear(); foreach (var f in kept) StoryFlags.Set(f);
        await Frames(2);
    }
}
