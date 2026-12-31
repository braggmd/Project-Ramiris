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

/// <summary>12/31, the chandlers' porter and the cart on the fifth street (Levels/PorterLane.cs, FifthCart.cs). Tag: porter.</summary>
public partial class CoreLoopTest
{
    async Task PorterTests()
    {
        const string tag = "porter";
        ReleaseAll(); var kept = StoryFlags.All.ToList(); float off = 0f; var told = new List<string>();
        async Task Ready(BackStreet r, Vector3 start) { r.Tell = told.Add; await Frames(6); P.ClearCrouch(); P.Health.Heal(999f); P.TeleportTo(r.W(start + Vector3.Up * 0.06f), 0f); await Frames(4); }
        async Task<PorterLane> Lane() { told.Clear(); off += 400f; var r = PorterLane.Raise(_main, new Vector3(-25000f - off, 600f, -14000f), P); await Ready(r, PorterLane.StartAt); r.Begin(); return r; }
        async Task<FifthCart> Cart(int more = 0) { told.Clear(); off += 400f; var r = FifthCart.Raise(_main, new Vector3(-25000f - off, 600f, -14000f), P, more); await Ready(r, FifthCart.StartAt); r.Begin(); return r; }
        async Task Gone(BackStreet r, IEnumerable<EnemyAI> foes) { foreach (var e in foes.ToList()) if (e != null && IsInstanceValid(e)) e.QueueFree(); r.QueueFree(); P.ClearCrouch(); await Frames(3); }
        async Task<bool> Until(float s, System.Func<bool> done) { for (int i = 0; i < 60 * s && !done(); i++) { P.Health.Heal(999f); await Frames(1); } return done(); }
        void Stand(BackStreet r, Vector3 at) => P.TeleportTo(r.W(at + Vector3.Up * 0.06f), 0f);
        void Crouch() { if (!P.CrouchLatched) P.DebugCrouch(true); }

        // ---- the porter: he stops under every lamp, his back turned first; low behind a stack is out of sight, and he goes home
        {
            var r = await Lane(); int seenAt = 0; bool order = true, calm = true;
            for (int k = 0; k < PorterLane.Lamps.Length; k++)
            {
                bool stop = await Until(20f, () => r.Stopped); order &= stop && !r.Looking; float s = PorterLane.Lamps[k];
                var (a, side) = PorterLane.Stacks.Where(x => x.s < s - 3f).Last(); Stand(r, r.Beside(a - 1.35f, side)); Crouch(); await Until(6f, () => r.Looking); await Until(6f, () => !r.Stopped); calm &= !r.Spotted; if (r.Sure > 0.5f) seenAt = k + 1;
            }
            bool home = await Until(14f, () => r.Won);
            Check(order && calm && seenAt == 0 && home && r.Outcome == PorterLane.End.Followed, "porter: he stops under all five lamps, looks back after a moment, doesn't see somebody low behind a stack, and knocks at his gate", $"order={order} calm={calm} sureAt={seenAt} out={r.Outcome} lamp={r.Lamp_} me={r.MeAlong:0} t={r.Seconds:0}", tag); await Gone(r, r.Mates.Append(r.Porter));
        }
        // ---- in plain sight he whistles, two more come, and it ends when all three are down
        {
            var r = await Lane(); await Until(20f, () => r.Stopped); Stand(r, r.Along(PorterLane.Lamps[0] - 9f)); bool saw = await Until(6f, () => r.Spotted); bool four = await Until(Constants.PorterSecond + 1f, () => r.Mates.Count == 4); int n = r.Mates.Count; bool hunts = await Until(3f, () => r.Mates.All(e => e.Hunting));
            foreach (var e in r.Mates.Append(r.Porter)) e.Health.Damage(1e6f, P); bool done = await Until(2f, () => r.Won); Check(saw && four && hunts && done && r.Outcome == PorterLane.End.Spotted, "porter: seen under a lamp he whistles, four more come out of two doors, and beating them ends it", $"saw={saw} mates={n} hunts={hunts} out={r.Outcome}", tag); await Gone(r, r.Mates.Append(r.Porter));
        }
        // ---- from behind before he has turned: down at once, no whistle; too far behind for too long: gone
        {
            var r = await Lane(); await Until(1f, () => false); r.Porter.Health.Damage(5f, P); await Frames(3); bool taken = r.Outcome == PorterLane.End.Taken && r.Mates.Count == 0; await Gone(r, r.Mates.Append(r.Porter));
            var l = await Lane(); Stand(l, l.Beside(3.6f, -2.05f)); Crouch(); bool lost = await Until(45f, () => l.Won) && l.Outcome == PorterLane.End.Lost; bool warned = told.Contains(StoryDraft.PorterFar); Check(taken && lost && warned, "porter: one blow from behind and he never whistles; left too far ahead he is gone, with a warning first", $"taken={taken} lost={lost}/{l.Outcome} warned={warned} t={l.Seconds:0}", tag); await Gone(l, l.Mates.Append(l.Porter));
        }
        // ---- what the lamp-yard makes of it
        {
            int Yard(string f) { foreach (var x in new[] { "followed", "taken", "spotted", "lost" }) StoryFlags.Clear(Campaign.PorterFlag + x); if (f != "") StoryFlags.Set(Campaign.PorterFlag + f); return Encounters.Plan("enc_1_08")[0].Foes.Sum(x => x.Count); }
            var d = Encounters.Get("enc_1_08"); int plain = Yard(""), lost = Yard("lost"), taken = Yard("taken"), followed = Yard("followed"); bool unwarned = StoryAwareness.Watches(d); int spotted = Yard("spotted"); bool warned = !StoryAwareness.Watches(d); Yard("");
            Check(plain == 5 && lost == 5 && taken == 4 && followed == 3 && spotted == 5 && unwarned && warned && Campaign.HasSetPiece(Campaign.PorterTalk) && Campaign.HasSetPiece(Campaign.CartTalk), "porter: the lamp-yard has five in it, four if he was taken, three if he was followed, and is on its feet if he whistled", $"{plain}/{lost}/{taken}/{followed}/{spotted} unwarned={unwarned} warned={warned}", tag);
        }
        // ---- the cart: left alone it gets to its grate; the tally book decides who walks with it
        {
            var r = await Cart(); Stand(r, r.Beside(3.6f, -2.9f)); Crouch(); float lag = 0f; bool there = await Until(90f, () => { if (r.Hooks.Count > 0 && !r.Won) lag = Mathf.Max(lag, Mathf.Abs(-r.L(r.Hooks[0]).Z - r.CartAlong + 0.9f)); return r.Won; }); int two = r.Hooks.Count; Check(there && r.Outcome == FifthCart.End.Reached && !r.Alarm && lag < 1.5f, "fifth cart: left alone it rolls to its grate with its men beside it, and the story goes on", $"there={there} out={r.Outcome} alarm={r.Alarm} at={r.CartAlong:0} lag={lag:0.0} t={r.Seconds:0}", tag); await Gone(r, r.Carters.Concat(r.Hooks));
            var a = await Cart(1); int three = a.Hooks.Count; await Gone(a, a.Carters.Concat(a.Hooks)); var b = await Cart(-1); int one = b.Hooks.Count; await Gone(b, b.Carters.Concat(b.Hooks)); Check(two == 2 && three == 3 && one == 1, "fifth cart: two hook-men by the page, three if the book was taken, one if it was spoiled", $"{one}/{two}/{three}", tag);
        }
        // ---- the pin, unseen; and a blade before anybody has looked
        {
            var r = await Cart(); Stand(r, r.Beside(3.6f, -2.9f)); Crouch(); await Until(12f, () => r.LooksBack(0)); await Until(4f, () => !r.LooksBack(0)); Crouch(); string why = ""; bool won = false; for (int i = 0; i < 60 * 5 && !won; i++) { if ((r.L(P) - r.PinAt).Length() > 0.5f) Stand(r, r.PinAt + new Vector3(0f, -0.05f, -0.4f)); r.DebugUse = true; if (r.Who != "" && why == "") why = $"{r.Who} noise={P.NoiseRadius:0.0} low={P.CrouchLatched} looks={r.NextLook(0):0.0}/{r.NextLook(1):0.0} at={i} me={r.L(P).Snapped(0.1f)} pin={r.PinAt.Snapped(0.1f)} {r.Pin:0.0} hooks={string.Join(" ", r.Hooks.Select(e => $"{r.L(e).Snapped(0.1f)} {(r.GlobalBasis.Inverse() * e.Forward).Snapped(0.1f)}"))}"; await Frames(1); won = r.Won; }
            Check(won && r.Pinned && !r.Alarm && r.Outcome == FifthCart.End.Stopped, "fifth cart: the pin comes out from the near side while the hook-man looks ahead, and nobody has seen it", $"won={won} pin={r.Pin:0.0} alarm={r.Alarm} sure={r.Sure:0.0} {why}", tag); await Gone(r, r.Carters.Concat(r.Hooks));
            var q = await Cart(); Stand(q, q.Beside(3.6f, -2.9f)); Crouch(); q.Hooks[0].Health.Damage(5f, P); await Frames(4); bool quiet = q.Quiet == 1 && !q.Alarm && !q.Hooks[0].Health.IsDead == false; bool missed = await Until(Constants.CartMissed + 1f, () => q.Alarm); Check(quiet && missed && told.Contains(StoryDraft.CartMissedHim), "fifth cart: a hook-man struck from behind falls without a word, and is missed a little later", $"quiet={quiet} missed={missed}", tag); await Gone(q, q.Carters.Concat(q.Hooks));
        }
        // ---- a fight: a carter goes back to the shafts, a blow drives him off; the fire: smoke hurts everybody in it
        {
            var r = await Cart(); Stand(r, new(0f, 0f, -r.CartAlong - 6f)); bool alarm = await Until(6f, () => r.Alarm); float at = r.CartAlong; Stand(r, new(3f, 0f, -r.CartAlong + 3f)); bool back = await Until(Constants.CartBack + 12f, () => r.CartAlong > at + 1f); var who = r.Carters.FirstOrDefault(e => e.Errand != null); who?.Health.Damage(2f, P); await Frames(4); float then = r.CartAlong; await Until(3f, () => false);
            Check(alarm && back && who != null && who.Errand == null && r.CartAlong < then + 0.1f, "fifth cart: in a fight one carter goes back and pushes on alone, until a blow drives him off", $"alarm={alarm} back={back} who={who != null} cart={at:0.0}->{then:0.0}->{r.CartAlong:0.0}", tag);
            Stand(r, new(0f, 0f, -r.CartAlong + 9f)); r.Cast(Polarity.Kinetic, r.W(new(0f, 1f, -r.CartAlong))); bool cold = !r.Burnt; foreach (var e in r.Carters.Concat(r.Hooks)) e.GlobalPosition = r.W(new(1.8f, 0.05f, -r.CartAlong)); var hp = r.Everyone.Sum(e => e.Health.Current); r.Cast(Polarity.Thermal, r.W(new(0f, 1f, -r.CartAlong))); await Until(1.2f, () => false); float left = r.Everyone.Sum(e => e.Health.Current); Stand(r, new(-1.6f, 0f, -r.CartAlong)); P.Health.SetCurrent(P.Health.MaxHealth); float mine = P.Health.Current; await Frames(40); bool me = P.Health.Current < mine;
            Check(cold && r.Burnt && r.Down && left < hp - 5f && me, "fifth cart: Pyre lights the crates, the cart is done for, and the smoke hurts whoever stands in it", $"cold={cold} burnt={r.Burnt} foes={hp:0}->{left:0} me={mine:0}->{P.Health.Current:0}", tag); bool six = r.Hooks.Count == 4; foreach (var e in r.Everyone.ToList()) e.Health.Damage(1e6f, P); bool won = await Until(2f, () => r.Won); Check(six && won && r.Outcome == FifthCart.End.Stopped, "fifth cart: the alarm brings two more from the grate, and with nobody left the cart is stopped", $"{r.Outcome} hooks={r.Hooks.Count}", tag); await Gone(r, r.Carters.Concat(r.Hooks));
        }
        foreach (var f in StoryFlags.All.ToList()) if (!kept.Contains(f)) StoryFlags.Clear(f); StoryFlags.Load(kept); ReleaseAll(); P.ClearCrouch(); P.Health.Heal(999f); P.TeleportTo(new Vector3(0f, 0.1f, 8f), 0f); await Frames(4);
    }
}
