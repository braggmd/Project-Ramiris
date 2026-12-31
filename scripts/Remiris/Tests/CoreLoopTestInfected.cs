using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>12/31, the infected street and Hessa's last duel (Levels/InfectedStreet.cs, Story/CampaignInfected.cs). Tag: infected.</summary>
public partial class CoreLoopTest
{
    async Task InfectedTests()
    {
        const string tag = "infected";
        ReleaseAll(); var kept = StoryFlags.All.ToList(); float off = 0f; var told = new List<string>(); var aside = new Vector3(0f, 0f, 14f);
        async Task<InfectedStreet> Up(InfectedStreet.Stance how = InfectedStreet.Stance.Cleanse, InfectedStreet.Kept from = null)
        {
            told.Clear(); foreach (var f in new[] { "warden.hessa.stood", "warden.hessa.struck_first", "warden.hessa.met" }) StoryFlags.Clear(f);
            off += 300f; var r = InfectedStreet.Raise(_main, new Vector3(-33000f - off, 600f, -9000f), P); r.Tell = told.Add;
            await Frames(6); P.ClearCrouch(); P.Health.Heal(999f); P.TeleportTo(r.W(aside + Vector3.Up * 0.06f), 0f); await Frames(4); r.Begin(how, from); return r;
        }
        async Task Gone(InfectedStreet r) { foreach (var e in r.Foes.Concat(r.Lines.SelectMany(l => l.Side.Append(l.Lead))).Distinct().ToList()) if (IsInstanceValid(e)) e.QueueFree(); r.QueueFree(); await Frames(3); }
        async Task<bool> Until(float s, System.Func<bool> done) { for (int i = 0; i < 60 * s && !done(); i++) { P.Health.Heal(999f); await Frames(1); } return done(); }
        void Stand(InfectedStreet r, Vector3 at) => P.TeleportTo(r.W(at + Vector3.Up * 0.06f), 0f);

        // ---- left alone: a line is led to the core, house after house, and the child stays where it is
        {
            var r = await Up(); bool called = await Until(12f, () => r.Lines[0].S == InfectedStreet.Do.Call); bool far = r.Lines[0].At?.Stretch == 2; bool line = await Until(8f, () => r.Out.Count == 2 && r.Lines[0].S == InfectedStreet.Do.March);
            bool deaf = r.Lines.All(l => !l.LeadLoose); bool lost = await Until(30f, () => r.Lost >= 2); bool next = await Until(20f, () => r.Out.Count >= 4);
            Check(called && far && line && deaf && lost && next && told.Contains(StoryDraft.SickLost), "infected lines: a Warden calls at the doors by the core first, leads the people into it, and goes back for more", $"called={called} far={far} line={line} deaf={deaf} lost={r.Lost} next={next}", tag); await Gone(r);
        }
        // ---- standing in his way, and a blow
        {
            var r = await Up(); await Until(20f, () => r.Lines[0].S == InfectedStreet.Do.March); await Until(1f, () => false); Stand(r, r.L(r.Lines[0].Lead) + new Vector3(0f, 0f, -2.4f)); await Frames(6);
            bool stop = r.Lines[0].LeadLoose && r.Freed == 2 && r.Lost == 0 && StoryFlags.Has("warden.hessa.stood") && told.Contains(StoryDraft.SickStood); Stand(r, aside); bool safe = await Until(20f, () => r.Out.Take(2).All(w => w.S == InfectedStreet.Pw.Safe)); await Gone(r);
            r = await Up(); await Until(20f, () => r.Lines[0].S == InfectedStreet.Do.March); var side = r.Lines[0].Side[0]; side.Health.Damage(3f, P); await Frames(2); bool one = !side.FrozenByDirector && r.Lines[0].S == InfectedStreet.Do.March && r.Lines[0].Side[1].FrozenByDirector;
            r.Lines[0].Lead.Health.Damage(3f, P); await Frames(2); bool all = r.Lines[0].LeadLoose && r.Freed == 2;
            Check(stop && safe, "infected lines: stand in the Warden's way and the line stops, the people run, and Hessa will have heard of it", $"stop={stop} safe={safe} freed={r.Freed}", tag);
            Check(one && all, "infected lines: a struck hunter turns alone, a struck Warden ends the line", $"one={one} all={all}", tag); await Gone(r);
        }
        // ---- the drains: noise, ice, and no pull
        {
            var r = await Up(); await Until(3f, () => false); Stand(r, r.Drains[2].At + new Vector3(1.2f, 0f, 0f)); r.DebugUse = true; await Frames(3); bool heard = r.Lines[0].Side.Any(e => !e.FrozenByDirector) && told.Contains(StoryDraft.SickHeard); await Gone(r);
            r = await Up(); Stand(r, r.Drains[0].At + new Vector3(-1.2f, 0f, 0f)); r.DebugUse = true; await Frames(3); bool quiet = r.Lines.SelectMany(l => l.Side).All(e => e.FrozenByDirector) && await Until(3f, () => r.Drains[0].Shut);
            r.Cast(Polarity.Kinetic, r.W(r.Drains[1].At)); r.Cast(Polarity.Kinetic, r.W(r.Drains[2].At)); bool ice = !r.Pulled.Any() && r.Lines.SelectMany(l => l.Side).All(e => e.FrozenByDirector); Stand(r, aside); await Until(12f, () => false); bool waits = r.Lines.All(l => !l.LeadLoose) && r.Out.Count == 0; bool melts = await Until(18f, () => r.Pulled.Any());
            Check(heard && quiet && ice && waits && melts, "infected drains: a cover is heard close by and no further, ice is silent and melts, and the Wardens wait for it", $"heard={heard} quiet={quiet} ice={ice} waits={waits} melts={melts}", tag);
            foreach (var d in r.Drains) if (!d.Shut) { d.Ice = 0f; r.ShutDrain(d); } foreach (var l in r.Lines) r.Stop(l, false); await Gone(r);
            r = await Up(); foreach (var d in r.Drains) d.Shut = true; int loose = r.Lines.SelectMany(l => l.Side).Count(e => !e.FrozenByDirector); bool leave = await Until(14f, () => r.Lines.All(l => l.S == InfectedStreet.Do.Gone));
            Check(leave && r.Left == 4 - loose && r.Left > 0 && r.Lost == 0 && r.Inside == 12 && r.Leading.Count() == 2, "infected drains: with all three shut the hunters lose the pull and leave, the Wardens stay, and nobody opens a door", $"leave={leave} left={r.Left} loose={loose} inside={r.Inside} wardens={r.Leading.Count()}", tag);
            // she calls to nobody
            Stand(r, InfectedStreet.HessaAt + new Vector3(-3f, 0f, 5f)); await Frames(4); bool duel = r.Duel && r.Captain.Last; foreach (var l in r.Lines) l.Lead.Health.Damage(1e6f, null); P.DebugIFrames(120f); await Until(6f, () => !r.Hessa.Talking); await Until(3f, () => false); Stand(r, r.L(r.Hessa) + new Vector3(0f, 0f, 1.6f)); int had = r.Leaps; bool leapt = await Until(12f, () => { if (r.Leaps == had && r.L(r.Hessa).DistanceTo(r.L(P)) > 2.4f) Stand(r, r.L(r.Hessa) + new Vector3(0f, 0f, 1.6f)); return r.Leaps > had; }) && await Until(3f, () => r.L(r.Hessa).DistanceTo(r.L(P)) > 8f); bool drop = await Until(70f, () => r.Captain.HornDropped);
            Check(leapt, "infected Hessa: with the horn in hand she leaps away from a blade", $"leaps={r.Leaps} at={r.L(r.Hessa).Snapped(0.1f)}", tag); Check(duel && drop && r.Hessa.Calls == 3 && r.Answered == 0 && told.Contains(StoryDraft.SickNobody), "infected Hessa: three calls over shut drains bring nobody, and then she drops the horn", $"duel={duel} drop={drop} calls={r.Hessa.Calls} answered={r.Answered}", tag);
            r.Hessa.Health.Damage(1e6f, P); await Frames(4); Check(r.Won && r.Hessa.Health.IsDead && told.Contains(StoryDraft.SickHessaDown), "infected Hessa: her last duel is to the death, and the street is won with her", $"won={r.Won}", tag);
            StoryFlags.Clear("street.all"); Campaign.SickSettled(r); Check(StoryFlags.Has("street.all") && StoryFlags.Has("hessa.unanswered") && StoryFlags.Has("street.drains") && StoryFlags.Has("encounter.enc_4_04.kept_whole"), "infected: what happened is kept for the talks after", "a flag is missing", tag); await Gone(r);
        }
        {
            var r = await Up(); r.ShutDrain(r.Drains[0]); r.DebugBreak(); P.DebugIFrames(120f); bool answer = await Until(30f, () => r.Answered >= 2); int first = r.Answered; var back = r.Keep(); await Gone(r);
            r = await Up(InfectedStreet.Stance.Cleanse, back); bool again = r.Duel && r.Drains[0].Shut && !r.Drains[1].Shut && r.Lines.Count == 0; Check(answer && first == 2 && again, "infected Hessa: one hunter answers from each open drain; a lost duel starts at the duel with the same drains shut", $"answer={answer} n={first} again={again}", tag); await Gone(r);
        }
        // ---- the other two answers
        {
            var r = await Up(InfectedStreet.Stance.Clear); bool early = r.Light(); foreach (var h in r.Houses) { Stand(r, h.Step); r.DebugUse = true; await Frames(3); await Frames(2); } bool empty = r.Inside == 0 && r.Freed == 12; Stand(r, InfectedStreet.BasketAt + new Vector3(1.5f, 0f, 0f)); await Until(8f, () => r.Out.All(w => w.S == InfectedStreet.Pw.Safe));
            r.DebugUse = true; await Frames(3); bool lit = r.Burning; bool burnt = await Until(10f, () => r.ShutCount == 3); bool hurt = await Until(5f, () => r.Lines.All(l => !Alive_(l.Lead) || l.Lead.Health.Current < l.Lead.Health.MaxHealth * 0.8f));
            Check(!early && empty && lit && burnt && hurt && r.Lost == 0, "infected, clear and burn: every door can be knocked at, the street lights only once it is empty, and the fire shuts the drains", $"early={early} empty={empty} lit={lit} burnt={burnt} hurt={hurt} {string.Join(",", r.Lines.Select(l => Alive_(l.Lead) ? $"{l.Lead.Health.Current:0}/{l.Lead.Health.MaxHealth:0}@{r.L(l.Lead).Snapped(0.1f)}" : "dead"))} freed={r.Freed}", tag); await Gone(r);
            r = await Up(InfectedStreet.Stance.Burn); await Frames(3); Check(r.Duel && r.ShutCount == 3 && r.Lines.Count == 0 && r.Lost == 12 && r.Inside == 0 && !r.Drains.Any(d => d.Open), "infected, burnt with them inside: Hessa alone, no horn answered, and nobody left to save", $"duel={r.Duel} shut={r.ShutCount} lost={r.Lost}", tag); await Gone(r);
        }
        WorldState.Set("infected", "burned_after"); bool c1 = Campaign.SickStance() == InfectedStreet.Stance.Clear; WorldState.Set("infected", "burned_with"); bool c2 = Campaign.SickStance() == InfectedStreet.Stance.Burn; WorldState.Set("infected", "cleansed");
        Check(c1 && c2 && Campaign.SickStance() == InfectedStreet.Stance.Cleanse && Campaign.HasSetPiece(Campaign.SickTalk), "infected: the answer to Lirael decides how the street is played", $"clear={c1} burn={c2}", tag);
        StoryFlags.Load(kept); ReleaseAll(); P.Health.Heal(999f); P.TeleportTo(new Vector3(0f, 0.1f, 8f), 0f); await Frames(4);
        static bool Alive_(EnemyAI e) => IsInstanceValid(e) && !e.Health.IsDead;
    }
}
