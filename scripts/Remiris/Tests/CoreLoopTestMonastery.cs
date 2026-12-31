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

/// <summary>12/31, the night at Saiya's monastery (Levels/Monastery.cs, Story/CampaignMonastery.cs). Tag: monastery.</summary>
public partial class CoreLoopTest
{
    async Task MonasteryTests()
    {
        const string tag = "monastery";
        ReleaseAll(); var kept = StoryFlags.All.ToList(); float off = 0f; var told = new List<string>();
        async Task<Monastery> Up()
        {
            told.Clear(); off += 300f;
            var r = Monastery.Raise(_main, new Vector3(-9000f - off, 600f, -9000f), P); r.Still = true; r.Tell = told.Add;
            await Frames(6); P.ClearCrouch(); P.Health.Heal(999f); P.TeleportTo(r.W(Monastery.StartAt + Vector3.Up * 0.06f), 0f); await Frames(4); r.Begin();
            return r;
        }
        async Task Gone(Monastery r) { foreach (var e in r.Foes().ToList()) e.QueueFree(); r.QueueFree(); await Frames(3); }
        async Task Heal(int n) { for (int i = 0; i < n; i++) { P.Health.Heal(999f); await Frames(1); } }
        Vector3 L(Monastery r, Node3D n) => r.ToLocal(n.GlobalPosition);
        void Stand(Monastery r, Vector3 at) => P.TeleportTo(r.W(at + Vector3.Up * 0.06f), 0f);
        const Monastery.Hall Rite = Monastery.Hall.Rite, Planks = Monastery.Hall.Planks, Pool = Monastery.Hall.Cistern;

        // ---- the lamp draws them, they leave the player be, and then they put it out; the bar holds three
        {
            var r = await Up(); r.SetLamp(r[Rite], false, true); r.SetLamp(r[Pool], false, true); Stand(r, new(9f, 0f, -9f));
            var pack = new[] { -2f, 0f, 2f }.Select(x => r.Raider("thrall_pack", new(x, 0.05f, 11f))).ToList(); float hp = P.Health.Current; bool inside = false;
            for (int i = 0; i < 60 * 14 && !inside; i++) { await Frames(1); inside = pack.All(e => r.RoomOf(L(r, e)) == r[Planks] && L(r, e).X < -Monastery.Half - 1.2f); }
            bool calm = P.Health.Current >= hp - 0.5f, barred = inside && r.SetBar(true); await Heal(60 * 6);
            bool holds = barred && pack.All(r.Held) && r.Bar is > 0.5f and < 1f && r.Pages == Constants.MonPages;
            Check(inside && calm && holds && told.Contains(StoryDraft.MonBarFew), "monastery lamps: raiders walk to the lamp that burns, pass the player by, and a barred door holds three of them", $"inside={inside} calm={calm} holds={holds} bar={r.Bar:0.00}", tag);
            r.Cast(Polarity.Thermal, r.W(r[Planks].Door + Vector3.Up)); await Heal((int)(Constants.MonFire * 60f) + 20);
            Check(r.HallBurnt && r.BurntIn == 3 && !r[Planks].Lit && !r.Barred, "monastery fire: fire on the old door takes the hall and everything shut inside it, and the hall is gone after", $"burnt={r.HallBurnt} in={r.BurntIn}", tag);
            await Gone(r);
            r = await Up(); r.SetLamp(r[Rite], false, true); r.SetLamp(r[Pool], false, true); Stand(r, new(9f, 0f, -9f)); var one = r.Raider("thrall_pack", new(0f, 0.05f, 11f)); bool dark = false;
            for (int i = 0; i < 60 * 20 && !dark; i++) { await Frames(1); dark = !r[Planks].Lit; }
            r.SetLamp(r[Planks], true, true); var hulk = r.Raider("thrall_hulk_shield", new(-19f, 0.05f, 1f)); await Frames(10); r.SetBar(true); bool breaks = false; for (int i = 0; i < 60 * 14 && !breaks; i++) { await Heal(1); breaks = r.BarBroken; }
            Check(dark && breaks, "monastery lamps: a raider puts the lamp out when nobody is under it, and a Hulk breaks the bar", $"dark={dark} breaks={breaks}", tag);
            await Gone(r);
        }
        // ---- the ice bears three
        {
            var r = await Up(); Stand(r, new(9f, 0f, -9f)); var three = Enumerable.Range(0, 3).Select(i => r.Raider("thrall_pack", Monastery.PoolAt + new Vector3(i - 1f, 0.12f, 0f))).ToList(); foreach (var e in three) e.Freeze_(true); await Frames(60);
            bool bears = !r.IceOpen && r.Weight() == 3; var four = r.Raider("thrall_pack", Monastery.PoolAt + new Vector3(0f, 0.12f, 1.4f)); four.Freeze_(true); await Frames(50);
            bool gives = r.IceOpen && r.Drowned == 4; var late = r.Raider("thrall_pack", new(0f, 0.05f, 9f)); r.SetLamp(r[Rite], false, true); r.SetLamp(r[Planks], false, true); bool round = r.Wanted(late) != r[Pool];
            r.Cast(Polarity.Kinetic, r.W(Monastery.PoolAt)); await Frames(2); bool shut = !r.IceOpen; bool back = r.Wanted(late) == r[Pool];
            var hulk = r.Raider("thrall_hulk", Monastery.PoolAt + new Vector3(0f, 0.12f, 0f)); hulk.Freeze_(true); await Frames(50); bool big = r.IceOpen && r.Drowned == 5; r.Cast(Polarity.Kinetic, r.W(Monastery.PoolAt)); await Frames(2);
            Stand(r, Monastery.PoolAt); await Frames(20); bool alone = !r.IceOpen; float hp = P.Health.Current; r.Cast(Polarity.Thermal, r.W(Monastery.PoolAt)); await Frames(3); bool bath = P.Health.Current < hp - 3f && !r.OnIce(L(r, P));
            Check(bears && gives && round && shut && back && big && alone && bath, "monastery ice: it bears three, a fourth or a Hulk goes through with all who stand there, nobody walks into open water, cold shuts it again, and fire opens it under the player too", $"bears={bears} gives={gives} drowned={r.Drowned} round={round} shut={shut} back={back} big={big} alone={alone} bath={bath}", tag);
            await Gone(r);
        }
        // ---- the shelf, the bell and the Warden
        {
            var r = await Up(); Stand(r, new(9f, 0f, -9f)); r.SetLamp(r[Planks], false, false); r.SetLamp(r[Pool], false, false); var a = r.Raider("thrall_pack", new(0f, 0.05f, -9f)); bool taken = false;
            for (int i = 0; i < 60 * 14 && !taken; i++) { await Frames(1); taken = r.Pages < Constants.MonPages; }
            Stand(r, new(0f, 0f, 2.2f)); await Frames(3); P.DebugIFrames(12f); r.DebugUse = true; await Frames(3); bool rang = r.Rung == 1; int at = r.Pages; bool comes = false; for (int i = 0; i < 60 * 5 && !comes; i++) { await Frames(1); comes = L(r, a).Length() < 4.5f; }
            bool safe = r.Pages >= at - 1;
            Check(taken && rang && comes && safe, "monastery bell: a raider at the shelf takes pages, and the bell has it out in the yard", $"taken={taken} rang={rang} comes={comes} pages={r.Pages}", tag);
            await Gone(r);
            r = await Up(); Stand(r, new(-11f, 0f, 11f)); r.SetLamp(r[Rite], false, true); r.SetLamp(r[Pool], false, true); var w = r.Raider("thrall_warden", new(0f, 0.05f, 11f)); bool fooled = false, knows = false, page = false;
            for (int i = 0; i < 60 * 40 && !page; i++) { await Heal(1); var at2 = r.RoomOf(L(r, w)); fooled |= at2 == r[Pool]; knows |= fooled && at2 == r[Rite]; page = r.Pages < Constants.MonPages; }
            r.Ring(); bool duel = false; for (int i = 0; i < 60 * 25 && !duel; i++) { await Heal(1); duel = L(r, w).DistanceTo(L(r, P)) < 4f && !w.HasMeta("calm"); }
            Check(fooled && knows && page && duel, "monastery warden: he looks where a lamp was put out last, then for the pages, and a bell brings him to the player", $"fooled={fooled} knows={knows} page={page} duel={duel} at={L(r, w).Snapped(0.1f)} me={L(r, P).Snapped(0.1f)} {w.State} calm={w.HasMeta("calm")} errand={(w.Errand is { } er ? r.ToLocal(er).Snapped(0.1f).ToString() : "-")}", tag);
            await Gone(r);
        }
        // ---- every door can be walked, casts work the lamps, and the talks fit the night
        {
            var r = await Up(); bool walk = true; string where = "";
            foreach (var x in r.Rooms)
            {
                Stand(r, x.Out); await Frames(2); var to = x.Kind == Pool ? x.LampAt - x.Dir * 1.4f : x.In + x.Dir * 3f;
                var w = new Remiris.Debugging.StepWalker(new[] { (r.W(x.In), ""), (r.W(to), ""), (r.W(x.In), ""), (r.W(x.Out), "") }); bool ok = true;
                for (int i = 0; i < 60 * 25 && ok && !w.Done; i++) { ok = w.Tick(P, 1f / 60f); await Frames(1); }
                if (!w.Done) { walk = false; where += $"{x.Kind} step {w.At} {L(r, P)} "; } ReleaseAll();
            }
            r.Cast(Polarity.Kinetic, r.W(r[Rite].LampAt + Vector3.Up * 2f)); bool blown = !r[Rite].Lit && r.Hidden == r[Rite]; r.Cast(Polarity.Thermal, r.W(r[Rite].LampAt + Vector3.Up * 2f)); bool lit = r[Rite].Lit && r.Hidden == null;
            r.Cast(Polarity.Resonant, r.W(Vector3.Up * 2f)); bool rung = r.Rung == 1;
            var errs = new List<string>(); var dawn = Dialogue.Load("mb_monastery_dawn", errs); bool night = Dialogue.Load("mb_monastery_night", errs) != null; StoryFlags.Clear(); string most = dawn.StartNow; Campaign.MonasterySettled(r); string all = dawn.StartNow;
            Check(walk && blown && lit && rung && night && errs.Count == 0 && most == "most" && all == "all" && Campaign.HasSetPiece(Campaign.MonasteryTalk), "monastery: every room can be walked in and out of, casts blow lamps out and light them and ring the bell, and the morning counts the pages", $"walk={walk} {where} blown={blown} lit={lit} rung={rung} talks={most}/{all} {string.Join(";", errs)}", tag);
            await Gone(r);
        }
        StoryFlags.Load(kept); ReleaseAll(); P.Health.Heal(999f); P.TeleportTo(new Vector3(0f, 0.1f, 8f), 0f); await Frames(4);
    }
}
