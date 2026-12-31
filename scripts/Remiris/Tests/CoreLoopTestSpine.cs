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

namespace Remiris.Tests;

/// <summary>12/30, the end of Chapter 3: the road below the Spine gate (Levels/SpineRoad.cs, Story/CampaignSpine.cs). Tag: spine.</summary>
public partial class CoreLoopTest
{
    async Task SpineTests()
    {
        ReleaseAll();
        var kept = StoryFlags.All.ToList();
        var told = new List<string>(); float at = 0f;
        async Task<SpineRoad> Up(SpineRoad.Stance how, Vector3 stand, bool carts = false)
        {
            told.Clear(); at += 400f;
            var r = SpineRoad.Raise(_main, new Vector3(-7000f - at, 300f, 7000f), P);
            r.Still = true; r.Tell = told.Add;
            await Frames(6);
            P.ClearCrouch(); P.TeleportTo(r.W(stand + Vector3.Up * 0.06f), Mathf.Pi); P.Health.Heal(999f); await Frames(4);
            r.Begin(how);
            if (!carts) foreach (var c in r.Carts) c.StartT = 1e9f;
            return r;
        }
        async Task Gone(SpineRoad r)
        {
            foreach (var e in r.Flock.Select(b => b.E).Concat(r.Ringers.SelectMany(x => new[] { x.Body, x.Hulk }))) if (e != null && IsInstanceValid(e)) e.QueueFree();
            r.QueueFree(); await Frames(3);
        }
        // a Warden that stands where it is put and rings
        SpineRoad.Ringer Bell(SpineRoad r, float z, bool big = false)
        {
            if (big && r.Ringers.Count == 0) r.Ringers.Add(new SpineRoad.Ringer { Post = 200f, StartT = 1e9f });
            var b = new SpineRoad.Ringer { Post = z }; r.Ringers.Add(b); r.Raise(b);
            b.Body.GlobalPosition = r.W(new Vector3(-9f, 0.05f, z)); if (b.Hulk != null) b.Hulk.GlobalPosition = r.W(new Vector3(-6f, 0.05f, z + 3f));
            return b;
        }
        static float Gap(EnemyAI e, Vector3 to) => new Vector2(e.GlobalPosition.X - to.X, e.GlobalPosition.Z - to.Z).Length();

        // ---- a quiet road: everybody gets in, and the gate waits for the player
        {
            var r = await Up(SpineRoad.Stance.Hold, new Vector3(5f, 0f, 9f), true);
            for (int i = 0; i < 60 * 180 && r.Left > 0; i++) await Frames(1);
            bool all = r.Through == Constants.SpineCarts && r.Lost == 0; float t = r.Seconds; await Frames(30); bool waits = !r.Dropped;
            P.TeleportTo(r.W(SpineRoad.HomeAt + Vector3.Up * 0.06f), 0f); await Frames(6);
            bool down = r.Dropped && !r.ByHand && r.ShutOut == 0; Campaign.SpineSettled(r);
            Check(all && waits && down && StoryFlags.Has("spine.all") && StoryFlags.Has("encounter.enc_2_14.kept_whole") && !StoryFlags.Has("spine.few") && !StoryFlags.Has("choke3.gate_closed_early") && told.Contains(StoryDraft.SpineCartIn(6, 6)), "spine road: with nothing after them all six carts get in, and the gate comes down once the player is inside", $"in={r.Through} t={t:0} waits={waits} down={down}", "spine");
            await Gone(r);
        }
        // ---- the firm rule: in earshot a beast goes for the cart and walks past the player; when the bell stops it wants the player
        {
            var r = await Up(SpineRoad.Stance.Charge, new Vector3(9f, 0f, 46f)); var bell = Bell(r, 60f); await Frames(10);
            var cart = r.Carts[0]; var b = r.AddBeast(new Vector3(7f, 0.05f, 58f)); float full = cart.Hits, hp = P.Health.Current;
            for (int i = 0; i < 60 * 12 && cart.Hits >= full - 10f; i++) await Frames(1);
            string saw = $"{r.ToLocal(b.E.GlobalPosition).Snapped(0.1f)} {b.E.State} errand={b.E.Errand} hears={r.Hears(b.E)} rings={SpineRoad.Rings(bell)} bell={r.ToLocal(bell.Body.GlobalPosition).Snapped(0.1f)} live={r.Live} lock={P.CutsceneLock} bat={b.At?.Z} biters={cart.Biters}";
            bool bites = cart.Hits < full - 5f && b.At == cart, spared = P.Health.Current >= hp && b.E.State is not (AiState.Windup or AiState.Strike);
            bell.Body.Health.Damage(1e6f); await Frames(4); float left = cart.Hits;
            bool close = false; for (int i = 0; i < 60 * 8 && !close; i++) { P.Health.Heal(999f); await Frames(1); close = Gap(b.E, P.GlobalPosition) < 3.2f; }
            Check(bites && spared && close && Mathf.Abs(cart.Hits - left) < 12f && b.At == null, "spine bell: a beast that hears the bell goes for the cart and leaves the player alone, and with the bell silent it leaves the cart and comes for the player", $"bites={bites} spared={spared} close={close} cart={cart.Hits:0} at={(b.At == null ? "none" : "cart")} {saw} end={r.ToLocal(b.E.GlobalPosition).Snapped(0.1f)} {b.E.State}", "spine");
            await Gone(r);
        }
        // ---- a stunned bell is a silent one; a blow makes a beast forget the bell for a while
        {
            var r = await Up(SpineRoad.Stance.Charge, new Vector3(9f, 0f, 44f)); var bell = Bell(r, 60f); await Frames(10);
            var b = r.AddBeast(new Vector3(3f, 0.05f, 58f)); await Frames(20);
            bool hears = r.Hears(b.E) && b.E.Errand != null;
            b.E.Health.Damage(1f, P); await Frames(6); bool turned = b.Roused > 0f && b.E.Errand == null && b.At == null;
            for (int i = 0; i < 60 * 12 && b.Roused > 0f; i++) { P.Health.Heal(999f); await Frames(1); }
            await Frames(30); bool back = r.Hears(b.E) ? b.E.Errand != null : Gap(b.E, bell.Body.GlobalPosition) > Constants.SpineEarshot;
            bell.Body.Enter(AiState.Stunned); bool quiet = !SpineRoad.Rings(bell);
            Check(hears && turned && back && quiet, "spine blow: a beast you hit forgets the bell and comes for you, then hears it again; a stunned Warden doesn't ring", $"hears={hears} turned={turned} back={back} quiet={quiet}", "spine");
            await Gone(r);
        }
        // ---- the fodder: nobody eats while the bell rings, everybody does when it stops, and a fed beast is done
        {
            var r = await Up(SpineRoad.Stance.Charge, new Vector3(-7.2f, 0f, 58f)); var hay = r.Sledges[1]; var bell = Bell(r, 64f); await Frames(6);
            for (int i = 0; i < 150 && !hay.Open; i++) { r.DebugUse = true; await Frames(1); }
            bool open = hay.Open && told.Contains(StoryDraft.SpineFodderOpen);
            P.TeleportTo(r.W(new Vector3(9f, 0.06f, 12f)), 0f);
            var two = new[] { r.AddBeast(new Vector3(4f, 0.05f, 60f)), r.AddBeast(new Vector3(-2f, 0.05f, 66f)) };
            await Frames(120); bool none = two.All(b => !b.Fed);
            bell.Body.Health.Damage(1e6f); for (int i = 0; i < 60 * 14 && !two.All(b => b.Fed); i++) await Frames(1);
            bool ate = two.All(b => b.Fed) && r.FedCount == 2; float hp = P.Health.Current;
            P.TeleportTo(r.W(new Vector3(-5.5f, 0.06f, 56f)), 0f); await Frames(120); bool calm = P.Health.Current >= hp && two.All(b => b.Fed);
            two[0].E.Health.Damage(1f, P); await Frames(4); bool woken = !two[0].Fed && !two[0].E.FrozenByDirector;
            Check(open && none && ate && calm && woken, "spine fodder: no beast eats while it hears the bell, all of them do once it stops, and a fed one harms nobody until it is hit", $"open={open} none={none} fed={r.FedCount} calm={calm} woken={woken} at={string.Join(" ", two.Select(b => r.ToLocal(b.E.GlobalPosition).Snapped(0.1f)))}", "spine");
            await Gone(r);
        }
        // ---- the snow: it takes what is under it, whoever that is
        {
            var r = await Up(SpineRoad.Stance.Charge, SpineRoad.PropAt + new Vector3(2.4f, 0f, 0f)); await Frames(4);
            var under = r.AddBeast(new Vector3(1f, 0.05f, 42f)); var past = r.AddBeast(new Vector3(1f, 0.05f, 60f)); foreach (var b in new[] { under, past }) { b.E.Freeze_(true); }
            r.Carts[0].Z = 40f; r.Carts[0].Node.Position = new Vector3(1.5f, 0f, 40f);
            P.Rotation = new Vector3(0f, Mathf.Pi * 0.5f + Mathf.Pi, 0f); r.DebugBlade = true; await Frames(2); bool away = !told.Contains(StoryDraft.SpineSnow);
            P.TeleportTo(r.W(SpineRoad.PropAt + new Vector3(2.2f, 0.06f, 0f)), Mathf.Pi * 0.5f); await Frames(2);
            r.DebugBlade = true; await Frames(2); bool warned = away && told.Contains(StoryDraft.SpineSnow) && !r.SnowDown;
            P.TeleportTo(r.W(new Vector3(3f, 0.06f, 20f)), 0f); for (int i = 0; i < 120 && !r.SnowDown; i++) await Frames(1); await Frames(4);
            Check(warned && r.SnowDown && (!IsInstanceValid(under.E) || under.E.Health.IsDead) && !past.E.Health.IsDead && r.Carts[0].Lost && !r.Carts[1].Lost && P.Health.Current > 0f, "spine snow: a cut turned away from the prop leaves it standing; with the prop gone the shelf buries the beast and the cart under it, and nothing past the narrows", $"away={away} warned={warned} down={r.SnowDown} cart={r.Carts[0].Lost}", "spine");
            await Gone(r);
        }
        // ---- the winch: frozen, thawed by hand, and dropped on the people outside only by the player's own hand
        {
            var r = await Up(SpineRoad.Stance.Hold, SpineRoad.WinchAt + new Vector3(1.6f, 0f, 0f)); bool frozen = !r.Thawed;
            r.DebugUse = true; await Frames(2); bool still = !r.Dropped;
            for (int i = 0; i < 60 * 12 && !r.Thawed; i++) { r.DebugUse = true; await Frames(1); }
            bool thawed = r.Thawed; for (int i = 0; i < 120; i++) await Frames(1); bool stays = !r.Dropped;
            for (int i = 0; i < 60 * 4 && !r.Dropped; i++) { r.DebugUse = true; await Frames(1); }
            Campaign.SpineSettled(r); bool early = r.ByHand && r.ShutOut == Constants.SpineCarts && StoryFlags.Has("choke3.gate_closed_early") && StoryFlags.Has("spine.few") && StoryFlags.Has("encounter.enc_2_14.kept_lost");
            Check(frozen && still && thawed && stays && early, "spine winch: it is frozen until somebody beats the ice off it, and shutting the carts out takes the player's own hand", $"frozen={frozen} still={still} thawed={thawed} stays={stays} early={early} out={r.ShutOut}", "spine");
            await Gone(r);
        }
        // ---- the big one: its Hulk is on the bell's chain
        {
            var r = await Up(SpineRoad.Stance.Charge, new Vector3(9f, 0f, 20f)); var bell = Bell(r, 60f, true); var b = r.AddBeast(new Vector3(-3f, 0.05f, 66f)); await Frames(20);
            bool chained = bell.Hulk is { Unleashed: false }; b.E.Freeze_(true); bell.Body.Health.Damage(1e6f); Node3D goes = null;
            for (int i = 0; i < 60 * 6; i++) { await Frames(1); goes = bell.Hulk.RampageTarget ?? goes; if (goes == b.E) break; }
            Check(chained && r.HulkLoose && goes == b.E && told.Contains(StoryDraft.SpineHulk), "spine chain: when the second bell stops its Hulk comes loose and turns on the nearest beast", $"chained={chained} loose={r.HulkLoose} goes={goes?.Name}", "spine");
            await Gone(r);
        }
        // ---- the story round it
        {
            StoryFlags.Clear(); var errs = new List<string>(); var next = QuestData.LoadRoute(Campaign.SliceNextRoute, errs, null)?.Quests.ToList() ?? new List<string>();
            bool route = next.SkipWhile(q => q != "q_main_sc_2_12").SequenceEqual(new[] { "q_main_sc_2_12", "q_main_sc_2_11", "q_main_sc_2_13", "q_main_sc_2_14", "q_main_sc_3_01", "q_main_sc_3_02", "q_main_sc_3_03", "q_main_sc_3_04", "q_main_sc_3_05", "q_main_sc_3_11", "q_main_sc_3_12" }) && Campaign.HasSetPiece(Campaign.SpineTalk);
            var hulk = Dialogue.Load("mb_choke3_hulk", errs); string quiet = hulk.StartNow; StoryFlags.Set("spine.hulk_loose"); string loose = hulk.StartNow;
            var vale = Dialogue.Load("ch3_after_spine", errs).Nodes["vale"]; string plain = Dialogue.LineNow(vale); StoryFlags.Set("spine.all"); string six = Dialogue.LineNow(vale); StoryFlags.Set("choke3.gate_closed_early"); string shut = Dialogue.LineNow(vale);
            Check(errs.Count == 0 && route && quiet == "quiet" && loose == "n0" && plain != six && six != shut && six.Contains("Six carts"), "spine story: the slice goes from the rescue up the crane line to the gate, and Vale's count fits the night", $"route={route} errs={string.Join(";", errs)} starts={quiet}/{loose}", "spine");
            var wall = Dialogue.Load("ch3_after_spine", errs).Nodes["wall"]; var said = new List<string>();
            foreach (var (through, lost) in new[] { (6, 0), (5, 1), (3, 3), (1, 5), (0, 6) }) { Charges.Remember(Campaign.SpineFight, Campaign.SpineKept(through, lost, 6), through == 0); said.Add(Dialogue.LineNow(wall)); }
            Check(said[0].Contains("every one of them walking") && said[1] == said[2] && said[1] != said[0] && said[3].Contains("stone ones") && said[4] == said[3], "spine story: the first sight of the gate afterwards goes by the carts that came in, and one lost family is not everybody", string.Join(" | ", said.Select(x => x[..40])), "spine");
        }
        StoryFlags.Clear(); foreach (var f in kept) StoryFlags.Set(f);
        ReleaseAll(); P.TeleportTo(new Vector3(0f, 0.2f, 0f), 0f); P.Health.Heal(999f); await Frames(4);
    }
}
