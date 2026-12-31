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

/// <summary>12/30, the vault stair and its three vaults (Levels/VaultStair.cs, VaultStairRooms.cs, Story/CampaignVaults.cs). Tag: vaults.</summary>
public partial class CoreLoopTest
{
    async Task VaultTests()
    {
        const string tag = "vaults";
        ReleaseAll();
        var kept = StoryFlags.All.ToList();
        var told = new List<string>(); var read = new List<VaultStair.Kind>(); float off = 0f;
        async Task<VaultStair> Up(bool still)
        {
            told.Clear(); read.Clear(); off += 300f;
            var r = VaultStair.Raise(_main, new Vector3(-9000f - off, 300f, 9000f), P);
            r.Still = still; r.Tell = told.Add; r.OnRead = read.Add;
            await Frames(6);
            P.ClearCrouch(); P.TeleportTo(r.W(VaultStair.StartAt + Vector3.Up * 0.06f), 0f); P.Health.Heal(999f); await Frames(4);
            r.Begin();
            return r;
        }
        async Task Gone(VaultStair r) { foreach (var e in r.Foes().ToList()) e.QueueFree(); r.QueueFree(); await Frames(3); }
        async Task Stand(VaultStair r, Vector3 at, int frames) { P.TeleportTo(r.W(at + Vector3.Up * 0.06f), 0f); await Frames(frames); }
        async Task Heal(int frames) { for (int i = 0; i < frames; i++) { P.Health.Heal(999f); await Frames(1); } }
        Vector3 L(VaultStair r, Node3D n) => r.ToLocal(n.GlobalPosition);

        // ---- one key, two doors
        {
            var r = await Up(false); var veil = r[VaultStair.Kind.Veil]; var sun = r[VaultStair.Kind.Sunscar];
            await Stand(r, veil.Dir * 6.9f, 2); r.DebugUse = true; await Frames(3);
            bool pair = veil.Open && veil.Pack.Count == Constants.VaultPack && veil.Pack.All(e => e.FrozenByDirector) && veil.BarsShape.Disabled && veil.SlabShape.Disabled;
            bool one = !r.Turn(sun) && !sun.Open;
            r.Turn(veil); await Frames(3);
            bool shut = !veil.Open && !veil.BarsShape.Disabled && r.ShutIn == 1;
            await Heal((int)(Constants.VaultPackWake * 60f) + 120);
            bool held = veil.Pack.All(e => L(r, e).Dot(veil.CellDir) > VaultStair.HallR);
            Check(pair && one && shut && held, "vaults key: turning it opens the vault and the cell with the same lamp, a second vault waits for the key, and turning it back in time shuts the hunters in", $"pair={pair} one={one} shut={shut} held={held}", tag);
            // let them follow, then lock them in
            await Stand(r, Vector3.Forward * -2.5f, 2); r.Turn(veil); await Heal((int)(Constants.VaultPackWake * 60f) + 30);
            bool out_ = false; for (int i = 0; i < 300 && !out_; i++) { P.Health.Heal(999f); await Frames(1); out_ = veil.Pack.Any(e => L(r, e).Length() < 5f); }
            await Stand(r, veil.Centre + new Vector3(-9f, 0f, 0f), 1);
            bool followed = false; for (int i = 0; i < 720 && !followed; i++) { P.Health.Heal(999f); await Frames(1); followed = veil.Pack.All(e => r.Area(L(r, e)) == veil && L(r, e).Dot(veil.Dir) > VaultStair.RoomAt - VaultStair.RoomR + 1f); }   // (inside the room, past the way in; 12/31: hunting as a pair, one goes round behind the player)
            await Stand(r, Vector3.Zero + Vector3.Back * 3f, 1); int was = r.ShutIn; bool turned = r.Turn(veil); await Heal(240);
            bool locked = turned && r.ShutIn == was + 1 && veil.Pack.All(e => r.Area(L(r, e)) == veil);
            Check(out_ && followed && locked, "vaults key: the hunters come out of the cell, follow the player through the hall into the vault, and stay there when the key is turned on them", $"out={out_} followed={followed} locked={locked}", tag);
            // 12/31: the Council's seal lies on the plinth, and can be taken or left
            await Stand(r, new Vector3(0f, 0f, 1.3f), 3); var piece = r.SealPiece; bool lies = piece != null && !piece.Taken && !EndingSpots.Carried("council"); if (piece != null) piece.DebugUse = true; await Frames(3);
            bool took = piece != null && piece.Taken && EndingSpots.Carried("council"); await Gone(r); r = await Up(true); bool once = r.SealPiece == null; Remiris.Systems.Items.Take(TokenPiece.Seal);
            Check(lies && took && once, "vaults the Council's seal can be taken off the plinth once, and it fits the iron ring", $"lies={lies} took={took} once={once}", tag);
            await Gone(r);
        }
        // ---- the Veil: halves, the flock, the Warden
        {
            var r = await Up(true); var v = r[VaultStair.Kind.Veil]; r.Turn(v);
            VaultStair.Curtain C(int line, int half) => r.Curtains.First(c => c.Line == line && c.Half == half);
            r.Brush(C(0, 0), true); r.Brush(C(1, 1), true); bool wrong = !C(0, 0).Down && r.Waiting == C(1, 1);
            r.Brush(C(1, 0), true); bool pair = C(1, 0).Down && C(1, 1).Down && r.Waiting == null;
            r.Brush(C(0, 1), true); r.Brush(C(0, 0), true); r.Brush(C(2, 0), true); r.Brush(C(2, 1), true);
            bool done = v.Read && read.SequenceEqual(new[] { VaultStair.Kind.Veil }) && StoryFlags.Has(Remiris.Systems.GrammarNotebook.Prefix + "wet_volt");
            Check(wrong && pair && done, "vaults veil: the half that spoke last waits for its other half, either way round, and three whole lines read the vault", $"wrong={wrong} pair={pair} done={done}", tag);
            await Gone(r);
            r = await Up(false); v = r[VaultStair.Kind.Veil]; r.Turn(v); foreach (var e in v.Pack.ToList()) e.QueueFree(); v.Pack.Clear();
            await Stand(r, v.Centre + new Vector3(9f, 0f, 0f), 20);
            bool asleep = v.Keepers.Count == Constants.VaultFlock && v.Keepers.All(e => e.FrozenByDirector);
            var far = r.Curtains.OrderByDescending(c => c.At.DistanceTo(L(r, P))).First();
            float hp0 = P.Health.Current; r.Cast(Polarity.Kinetic, r.W(far.At + Vector3.Up)); await Frames(210);
            int there = v.Keepers.Count(e => L(r, e).DistanceTo(far.At) < 3.5f); bool lured = there >= 4 && P.Health.Current >= hp0 - 1f && r.CastCalls == 1 && r.Waiting == null;
            foreach (var c in r.Curtains.GroupBy(c => c.Line).Take(2)) foreach (var x in c) { r.Brush(x, true); P.Health.Heal(999f); }
            await Frames(2); bool warden = r.Warden != null; float w0 = r.Warden?.Health.Current ?? 0f; var hang = r.Curtains.First(c => !c.Down);
            if (warden) { r.Warden.GlobalPosition = r.W(hang.At + Vector3.Up * 0.1f); for (int i = 0; i < 260; i++) { P.Health.Heal(999f); r.Warden.GlobalPosition = r.W(hang.At + Vector3.Up * 0.1f); await Frames(1); } }
            Check(asleep && lured && warden && r.WardenPecked > 20f && r.Warden.Health.Current < w0, "vaults veil: the flock sleeps until a curtain whispers, flies to a curtain a cast stirs and leaves the player be, and tears at the Warden when he brushes one", $"asleep={asleep} there={there} lured={lured} warden={warden} pecked={r.WardenPecked:0}", tag);
            await Gone(r);
        }
        // ---- the Sunscar: light, mirror, fire
        {
            var r = await Up(true); var v = r[VaultStair.Kind.Sunscar]; r.Turn(v);
            await Stand(r, v.Centre + new Vector3(0f, 0f, 3.6f), 1);
            float lap = 0f; bool burnt = false; P.Health.Heal(999f); float hp = P.Health.Current;
            for (int i = 0; i < 60 * 40 && !v.Read; i++)
            {   // walk along inside the light's ring, out of the light
                var on = (r.SunAt - v.Centre).Normalized() * 3.6f; P.TeleportTo(r.W(v.Centre + on + Vector3.Up * 0.06f), 0f); await Frames(1); lap += 1f / 60f; burnt |= P.Health.Current < hp - 1f;
            }
            bool walked = v.Read && !burnt;
            await Gone(r);
            r = await Up(true); v = r[VaultStair.Kind.Sunscar]; r.Turn(v);
            await Stand(r, v.Centre + new Vector3(1.3f, 0f, 0f), 3); float at0 = r.SunDeg; r.DebugBlade = true; await Frames(3);
            bool mirror = r.MirrorTurns == 1 && Mathf.Abs(Mathf.Abs(Mathf.Wrap(r.SunDeg - at0, -180f, 180f)) - 180f) < 4f;
            foreach (var s in r.Stones) r.Cast(Polarity.Thermal, r.W(s.At)); bool fire = v.Read && r.FireRead == 5;
            await Gone(r);
            r = await Up(false); v = r[VaultStair.Kind.Sunscar]; r.Turn(v); foreach (var e in v.Pack.ToList()) e.QueueFree(); v.Pack.Clear();
            await Stand(r, v.Centre + new Vector3(0f, 0f, 9.6f), 5); var hulk = v.Keepers[0]; bool sleeps = v.Keepers.Count == 2 && hulk.FrozenByDirector; float h0 = hulk.Health.Current;
            hulk.GlobalPosition = r.W(r.SunAt + Vector3.Up * 0.1f); await Frames(50); bool dazed = Remiris.World.StatusHost.FindOn(hulk)?.Has(Remiris.World.StatusIds.Stunned) == true; await Heal(20);
            bool burns = hulk.Health.Current < h0 - 15f && r.HulksBurned > 15f;
            P.Health.Heal(999f); hp = P.Health.Current; for (int i = 0; i < 60; i++) { P.TeleportTo(r.W(r.SunAt + Vector3.Up * 0.06f), 0f); await Frames(1); } bool me = P.Health.Current < hp - 3f;
            Check(walked && mirror && fire && sleeps && burns && dazed && me, "vaults sunscar: the letters are read by walking beside the light for one lap, the mirror throws it across the room, fire reads the glass too, and the light burns the player and dazes a Hulk", $"walked={walked} lap={lap:0}s mirror={mirror} fire={fire} sleeps={sleeps} burns={burns} dazed={dazed} me={me}", tag);
            await Gone(r);
        }
        // ---- the Mire: feet, stillness, a splash
        {
            var r = await Up(false); var v = r[VaultStair.Kind.Mire]; r.Turn(v); foreach (var e in v.Pack.ToList()) e.QueueFree(); v.Pack.Clear();
            await Stand(r, v.Centre, 10); bool dry = r.Heard == null && r.StillFor == 0f && v.Keepers.Count == Constants.VaultJaws + Constants.VaultHerons;
            var jaws = v.Keepers.Where(e => BeastTribe.Of(e)?.Tribe == Tribe.Brinejaw).ToList(); var herons = v.Keepers.Except(jaws).ToList();
            // a splash draws the Brinejaws, they lie there, and the Stiltwings come for them
            var to = v.Centre + new Vector3(0f, 0f, 6f); float j0 = jaws.Sum(j => j.Health.Current); bool came = false;
            for (int i = 0; i < 60 * 14; i++) { if (i % 200 == 0) r.Cast(Polarity.Kinetic, r.W(to)); P.Health.Heal(999f); await Frames(1); came |= jaws.Where(IsInstanceValid).Any(j => L(r, j).DistanceTo(to) < 2.5f); if (r.JawsStabbed > 60f) break; }
            bool stabbed = r.JawsStabbed > 20f;
            // feet are heard, stillness is seen
            bool loud = false, quiet = false, seen = false;
            for (int i = 0; i < 40; i++) { P.TeleportTo(r.W(v.Centre + new Vector3(6f, 0.06f, -3f + i * 0.06f)), 0f); await Frames(1); loud |= r.Loud && r.Heard != null; }
            await Stand(r, v.Centre + new Vector3(6.4f, 0f, 1f), 90); quiet = !r.Loud; for (int i = 0; i < 240 && !seen; i++) { P.Health.Heal(999f); await Frames(1); seen = r.StillFor > Constants.MireStill && herons.Any(h => IsInstanceValid(h) && L(r, h).DistanceTo(L(r, P)) < 3.2f); }
            Check(dry && came && stabbed && loud && quiet && seen, "vaults mire: the rocks are dry, Brinejaws go to a splash and to loud feet, Stiltwings stab a Brinejaw that lies still and come for a player who stands still", $"dry={dry} came={came} stabbed={r.JawsStabbed:0} loud={loud} quiet={quiet} seen={seen}", tag);
            await Gone(r);
            r = await Up(true); v = r[VaultStair.Kind.Mire]; r.Turn(v);
            foreach (var s in r.Carved.ToList()) await Stand(r, s.At, (int)(Constants.MireRead * 60f) + 20);
            bool byFoot = v.Read;
            bool clear = r.Carved.All(c => VaultStair.Rocks.All(k => (c.At - v.Centre - k.At).Slide(Vector3.Up).Length() > k.R + 1.7f + 1.15f));   // a stone half under a rock's dry skirt could be stood on and never read
            foreach (var k in new[] { VaultStair.Kind.Veil, VaultStair.Kind.Sunscar }) r.Known(k);
            await Stand(r, VaultStair.StairAt, 4);
            Check(byFoot && clear && r.Gone && !r.Live, "vaults mire: standing on each stone reads it, and with every line read the stair leads out", $"byFoot={byFoot} clear={clear} gone={r.Gone}", tag);
            await Gone(r);
        }
        // ---- a player's body fits through every door, and the way between two vaults leads through the hall
        {
            var r = await Up(true); bool walk = true; string where = "";
            foreach (var v in r.Vaults)
            {
                r.Turn(v); await Frames(70);
                await Stand(r, v.Dir * 6.6f, 2);
                var w = new Remiris.Debugging.StepWalker(new[] { (r.W(v.Dir * 10f), ""), (r.W(v.Dir * 12.6f), ""), (r.W(v.Dir * 15.5f), ""), (r.W(v.Dir * 12.6f), ""), (r.W(v.Dir * 6.4f), "") }); bool ok = true;
                for (int i = 0; i < 60 * 20 && ok && !w.Done; i++) { ok = w.Tick(P, 1f / 60f); await Frames(1); }
                if (!w.Done) { walk = false; where += $"{v.Kind} step {w.At} {L(r, P)} "; }
                ReleaseAll();
                await Stand(r, StartHere(), 2); r.Turn(v); await Frames(2);
            }
            static Vector3 StartHere() => VaultStair.StartAt;
            var a = r[VaultStair.Kind.Veil].Centre + new Vector3(-4f, 0f, 4f); var goal = r[VaultStair.Kind.Mire].Centre; int steps = 0; for (; steps < 8 && r.Via(a, goal) != goal; steps++) a = r.Via(a, goal) + (goal - a).Normalized() * 0.01f;
            var errs = new List<string>(); bool talks = new[] { "stair", "veil", "sunscar", "mire" }.All(x => Dialogue.Load("mb_vault_" + x, errs) != null) && errs.Count == 0;
            Check(walk && steps is > 2 and < 7 && talks, "vaults: every door can be walked through, foes find the way through the hall, and the talks are there", $"walk={walk} {where} steps={steps} talks={talks} {string.Join("; ", errs.Take(2))}", tag);
            await Gone(r);
        }
        StoryFlags.Load(kept); ReleaseAll(); P.Health.Heal(999f);
        P.TeleportTo(new Vector3(0f, 0.1f, 8f), 0f); await Frames(4);
    }
}
