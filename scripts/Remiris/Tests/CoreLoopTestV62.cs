using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v6.2.1 (Oriid pt84u): dual-mode release - the first released hand feeds the still-held hand, which fires the sync.</summary>
public partial class CoreLoopTest
{
    async Task<(int casts, int syncs, Hand? by, string name, string dual)> DualRelease(Polarity l, Polarity r, Hand releaseFirst, bool pad = false, int hold = 75)
    {
        var c = P.Caster;
        c.SetHands(l, r); await Frames(2);
        int cf0 = c.CastsFired, s0 = c.DualReleaseSyncs;
        void Hold(Hand h, bool on)
        {
            if (pad) Input.ParseInputEvent(new InputEventJoypadMotion { Axis = h == Hand.Left ? Godot.JoyAxis.TriggerLeft : Godot.JoyAxis.TriggerRight, AxisValue = on ? 1f : 0f, Device = 0 });
            else if (on) Input.ActionPress(h == Hand.Left ? InputActions.HandLeft : InputActions.HandRight);
            else Input.ActionRelease(h == Hand.Left ? InputActions.HandLeft : InputActions.HandRight);
        }
        Hold(Hand.Left, true); Hold(Hand.Right, true); await Frames(hold);
        Hold(releaseFirst, false); await Frames(4);
        var res = (c.CastsFired - cf0, c.DualReleaseSyncs - s0, c.LastSyncFiredBy, c.LastComboName, c.LastDual);
        await Frames(40);                                     // keep holding the other hand well past the old 0.25 s window
        int during = c.CastsFired - cf0;
        Hold(releaseFirst == Hand.Left ? Hand.Right : Hand.Left, false); await Frames(30);
        int after = c.CastsFired - cf0;
        return (res.Item1 == 1 && during == 1 && after == 1 ? 1 : -after, res.Item2, res.LastSyncFiredBy, res.LastComboName, res.LastDual);
    }

    async Task V62Tests()
    {
        var c = P.Caster; var inv = P.Inventory;
        DebugSettings.UnlimitedPowers = true;
        inv.Unequip(Remiris.Inventory.EquipSlot.LeftHand); inv.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 8); P.AimAt(new Vector3(0f, 0.5f, 18f)); await Frames(2);

        // Oriid's repro: Dawnlight LEFT + Volt RIGHT (Radiant, same family), release LEFT first
        var a = await DualRelease(Polarity.Luminous, Polarity.Electrostatic, Hand.Left);
        var b = await DualRelease(Polarity.Luminous, Polarity.Electrostatic, Hand.Right);
        Check(a.casts == 1 && a.syncs == 1 && a.by == Hand.Right && a.dual == "combo" && b.casts == 1 && b.syncs == 1 && b.by == Hand.Left && b.dual == "combo",
            "v6.2.1 (Oriid repro) Dawnlight L + Volt R both charged: releasing LEFT fires no solo Dawnlight - the held RIGHT (Volt) fires the Radiant sync at once; the mirror (release right) has the LEFT fire it; exactly one cast, nothing on the second release",
            $"release L: casts={a.casts} sync by {a.by} '{a.name}'; release R: casts={b.casts} sync by {b.by} '{b.name}'", "powers");

        // cross-family + Aqua pairs, both orders
        bool all = true; string log = "";
        foreach (var (l, r) in new[] { (Polarity.Thermal, Polarity.Electrostatic), (Polarity.Electrostatic, Polarity.Gravitational), (Polarity.Thermal, Polarity.Aqua), (Polarity.Aqua, Polarity.Kinetic) })
            foreach (var first in new[] { Hand.Left, Hand.Right })
            {
                var x = await DualRelease(l, r, first);
                var held = first == Hand.Left ? Hand.Right : Hand.Left;
                bool ok = x.casts == 1 && x.syncs == 1 && x.by == held && x.name == PolarityCaster.SyncFor(r, l, true, held == Hand.Right ? r : l).Name;
                all &= ok; log += $"{Elements.Name(l)}+{Elements.Name(r)} rel {first}->{(ok ? "ok" : $"BAD casts={x.casts} by {x.by} {x.name}")}; ";
                await Frames(20);
            }
        Check(all, "v6.2.1 Dual release (held = heavy) for cross reactions and Aqua syncs (Pyre+Volt Plasma burst, Volt+Draw Storm well, Pyre+Aqua Steam Veil, Aqua+Hoarfrost Black Ice): the held hand fires the pair's sync, in both release orders",
            log, "powers");

        // pad path (LT / RT triggers)
        var pd = await DualRelease(Polarity.Luminous, Polarity.Electrostatic, Hand.Left, pad: true);
        // single-hand release still fires solo, at once
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic); await Frames(2);
        int cf0 = c.CastsFired, s0 = c.DualReleaseSyncs;
        Input.ActionPress(InputActions.HandLeft); await Frames(40); Input.ActionRelease(InputActions.HandLeft); await Frames(3);
        bool solo = c.CastsFired == cf0 + 1 && c.DualReleaseSyncs == s0 && c.LastDual != "combo";
        await Frames(30);
        // cancel in dual mode: nothing fires
        cf0 = c.CastsFired;
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight); await Frames(75);
        await Tap(InputActions.Stealth, 2);
        Input.ActionRelease(InputActions.HandLeft); await Frames(5); Input.ActionRelease(InputActions.HandRight); await Frames(20);
        bool cancel = c.CastsFired == cf0 && !c.IsCharging;
        Check(pd.casts == 1 && pd.by == Hand.Right && solo && cancel,
            "v6.2.1 Pad (LT / RT) dual release behaves the same; a single-hand charge + release still fires solo immediately; a RB / Ctrl cancel in dual mode fires nothing",
            $"pad: casts={pd.casts} by {pd.by}; solo={solo}; cancel={cancel}", "powers");

        // kid: no powers -> nothing; EarlyPowers -> dual release works
        P.DebugUi.SetChildMode(true); await Frames(4);
        cf0 = c.CastsFired;
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight); await Frames(30);
        Input.ActionRelease(InputActions.HandLeft); Input.ActionRelease(InputActions.HandRight); await Frames(10);
        bool kidNone = c.CastsFired == cf0;
        SaveFlags.EarlyPowers = true; await Frames(2);
        var k = await DualRelease(Polarity.Thermal, Polarity.Electrostatic, Hand.Left);
        SaveFlags.EarlyPowers = false;
        P.DebugUi.SetChildMode(false); await Frames(4);
        Check(kidNone && k.casts == 1 && k.by == Hand.Right,
            "v6.2.1 Kid: no powers = no casts; with EarlyPowers the dual release fires the sync from the held hand",
            $"kid no powers={kidNone}; EarlyPowers: casts={k.casts} by {k.by} '{k.name}'", "powers");
        DebugSettings.UnlimitedPowers = false; inv.LoadDefault(); c.ResetSets(); await Frames(3);
    }

    async Task V62bTests()
    {
        var c = P.Caster; var inv = P.Inventory;
        DebugSettings.UnlimitedPowers = true;
        inv.Unequip(Remiris.Inventory.EquipSlot.LeftHand); inv.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        // ---- Volt solo: one target, no jumps even on Wet / mud
        var d1 = NewDummy(new Vector3(0f, 0f, 22f)); var d2 = NewDummy(new Vector3(1.6f, 0f, 22f)); var d3 = NewDummy(new Vector3(-1.6f, 0f, 22f));
        await Frames(4);
        foreach (var d in new[] { d1, d2, d3 }) Remiris.World.StatusHost.FindOn(d)?.Apply(Remiris.World.StatusIds.Wet);
        await Place(new Vector3(0f, 0.05f, 30f), 0f, 8); P.AimAt(d1.GlobalPosition + Vector3.Up * 0.9f); await Frames(2);
        c.SetHands(Polarity.Thermal, Polarity.Electrostatic); await Frames(2);
        Input.ActionPress(InputActions.HandRight); await Frames(40); Input.ActionRelease(InputActions.HandRight); await Frames(4);
        int struck = c.LastStruck.Count;
        Check(struck == 1 && c.LastStruck.Contains(d1) && !PolarityCaster.SoloShockChains,
            "v6.2.1 (Oriid pt87u) Volt alone affects ONE target: the solo Shock no longer jumps through Wet / metal / mud hosts (damage, stun, stack bonus kept)",
            $"struck {struck} (3 wet dummies 1.6 m apart)", "powers");
        await Frames(30);

        // ---- light / heavy threshold (averaged dual charge, Oriid t88u: <= 15 % = light)
        P.AimAt(new Vector3(-12f, 0.5f, 40f)); await Frames(2);   // edge casts away from the dummies
        var e60 = await DualRelease(Polarity.Luminous, Polarity.Electrostatic, Hand.Left, hold: 60); bool e60h = c.LastSyncHeavy; float e60t = c.LastDualHold;
        var e62 = await DualRelease(Polarity.Luminous, Polarity.Electrostatic, Hand.Left, hold: 62); bool e62h = c.LastSyncHeavy;
        bool edge = !PolarityCaster.IsHeavyHold(1.0f) && !PolarityCaster.IsHeavyHold(0.1f) && PolarityCaster.IsHeavyHold(1.02f) && PolarityCaster.IsHeavyHold(3f)
                    && Mathf.IsEqualApprox(Constants.LightSyncMaxDualHold, 1.0f) && !e60h && e62h && e60.name == "Chain lightning" && e62.name == "Lightning Strike"
                    && PolarityCaster.SyncFor(Polarity.Luminous, Polarity.Electrostatic, false).Name == "Chain lightning" && PolarityCaster.SyncFor(Polarity.Electrostatic, Polarity.Luminous, false).Name == "Chain lightning"
                    && PolarityCaster.SyncFor(Polarity.Luminous, Polarity.Electrostatic, true).Name == "Lightning Strike" && PolarityCaster.SyncFor(Polarity.Electrostatic, Polarity.Luminous, true).Name == "Lightning Strike";
        Check(edge, "v6.2.1 Light / heavy rule: dual hold 1.0 s = LIGHT, just over = HEAVY (LightSyncMaxDualHold 1.0, Oriid t89u); live 60 frames light, 62 heavy; the pair + light / heavy decides the sync, not which hand charged first",
            $"IsHeavyHold(1.0)=false, (1.02)=true; live 60f({e60t:0.000}s)={e60.name}/{e60h} 62f={e62.name}/{e62h}; Volt+Dawnlight either order: light Chain lightning, heavy Lightning Strike", "powers");

        // ---- v6.2.1 (Oriid t91u) the four Volt + Dawnlight syncs, keyed on the HELD power; both hand placements
        foreach (var d in new[] { d1, d2, d3 }) d.QueueFree();
        await Frames(2);
        var four = new List<string>(); bool fourOk = true;
        foreach (bool voltRight in new[] { true, false })
        {
            Polarity L_ = voltRight ? Polarity.Luminous : Polarity.Electrostatic, R_ = voltRight ? Polarity.Electrostatic : Polarity.Luminous;
            Hand voltHand = voltRight ? Hand.Right : Hand.Left, dawnHand = voltRight ? Hand.Left : Hand.Right;
            Hand OtherH(Hand h) => h == Hand.Left ? Hand.Right : Hand.Left;
            // held Volt: light + heavy (fresh dummies each time)
            foreach (int hold in new[] { 30, 75 })
            {
                var ds = new[] { 0f, 1.5f, 3f, 4.5f }.Select(x => NewDummy(new Vector3(x, 0f, 22f))).ToList();
                await Frames(4);
                await Place(new Vector3(0f, 0.05f, 30f), 0f, 6); P.AimAt(ds[0].GlobalPosition + Vector3.Up * 0.9f); await Frames(2);
                var x = await DualRelease(L_, R_, OtherH(voltHand), hold: hold);
                bool heavy = hold > 60;
                int extra = ds.Skip(1).Count(dd => c.LastStruck.Contains(dd));
                bool ok = x.casts == 1 && x.by == voltHand && c.LastSyncHeldPower == Polarity.Electrostatic && c.LastSyncHeavy == heavy && !c.LastSyncSameFrame
                          && (heavy ? x.name == "Lightning Strike" && c.LastStruck.Contains(ds[0]) && c.LastChainJumps >= 2 && extra >= 2 && Remiris.Skills.ComboGlyphs.LastHeavy && P.Hud.ReactionName.Text.Contains("[HEAVY]")
                                  : x.name == "Chain lightning" && !P.Hud.ReactionName.Text.Contains("HEAVY"));
                fourOk &= ok; four.Add($"Volt{(voltRight ? "R" : "L")} {(heavy ? "heavy" : "light")}: {x.name} by {x.by} extra={extra} jumps={c.LastChainJumps} {(ok ? "ok" : "BAD")}");
                foreach (var dd in ds) dd.QueueFree();
                await Frames(20);
            }
            // held Dawnlight: light Lightstep + heavy Radiant step (the player moves)
            foreach (int hold in new[] { 30, 75 })
            {
                await Place(new Vector3(0f, 0.05f, 40f), 0f, 6); P.AimAt(new Vector3(0f, 0f, 30f)); await Frames(2);
                var from = P.GlobalPosition;
                var x = await DualRelease(L_, R_, OtherH(dawnHand), hold: hold);
                bool heavy = hold > 60;
                float moved = Flat(c.LastTeleportTo - from).Length();
                bool ok = x.casts == 1 && x.by == dawnHand && c.LastSyncHeldPower == Polarity.Luminous && c.LastSyncHeavy == heavy && moved > 3f
                          && x.name == (heavy ? "Radiant step" : "Lightstep") && Remiris.Skills.ComboGlyphs.LastName == x.name && Remiris.Skills.ComboGlyphs.LastHeavy == heavy;
                fourOk &= ok; four.Add($"Dawn{(voltRight ? "L" : "R")} {(heavy ? "heavy" : "light")}: {x.name} by {x.by} moved {moved:0.0} m {(ok ? "ok" : "BAD")}");
            }
        }
        Check(fourOk,
            "v6.2.1 (Oriid t91u) Volt + Dawnlight = FOUR syncs keyed on the HELD power (not the hand), both placements: held Volt light = Chain lightning, heavy = Lightning Strike + chain out to 2+ more; held Dawnlight light = Lightstep, heavy = Radiant step; gold [HEAVY] on heavies",
            string.Join("; ", four), "powers");

        // same-frame release: no held power -> primary hand's power (flagged)
        var sf = new List<string>(); bool sfOk = true;
        foreach (bool voltRight in new[] { true, false })
        {
            c.SetHands(voltRight ? Polarity.Luminous : Polarity.Electrostatic, voltRight ? Polarity.Electrostatic : Polarity.Luminous); await Frames(2);
            await Place(new Vector3(0f, 0.05f, 40f), 0f, 6); P.AimAt(new Vector3(-12f, 0.5f, 30f)); await Frames(2);
            Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight); await Frames(75);
            Input.ActionRelease(InputActions.HandLeft); Input.ActionRelease(InputActions.HandRight); await Frames(6);
            var prim = c.SelectedFor(c.PrimaryHand);
            string want = prim == Polarity.Electrostatic ? "Lightning Strike" : "Radiant step";
            bool ok = c.LastSyncSameFrame && c.LastSyncHeldPower == prim && c.LastComboName == want;
            sfOk &= ok; sf.Add($"primary {c.PrimaryHand} = {Elements.Name(prim)} -> {c.LastComboName}");
            await Frames(30);
        }
        Check(sfOk, "v6.2.1 Same-frame dual release (no held power): falls back to the PRIMARY hand's power (flagged judgement call)", string.Join("; ", sf), "powers");
        await Frames(30);

        // ---- another pair: Pyre + Volt light vs heavy (heavy = PLACEHOLDER x1.5)
        var pl = await DualRelease(Polarity.Thermal, Polarity.Electrostatic, Hand.Left, hold: 5); bool plH = c.LastSyncHeavy, plP = c.LastSyncPlaceholderHeavy;
        var ph = await DualRelease(Polarity.Thermal, Polarity.Electrostatic, Hand.Left, hold: 75); bool phH = c.LastSyncHeavy, phP = c.LastSyncPlaceholderHeavy;
        var sh = PolarityCaster.SyncFor(Polarity.Thermal, Polarity.Electrostatic, true);
        // cancel in a heavy hold still fires nothing
        int cf0 = c.CastsFired;
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight); await Frames(75);
        await Tap(InputActions.Stealth, 2);
        Input.ActionRelease(InputActions.HandLeft); await Frames(5); Input.ActionRelease(InputActions.HandRight); await Frames(20);
        bool cancel = c.CastsFired == cf0;
        Check(pl.name == "Plasma burst" && !plH && !plP && ph.name == "Plasma burst" && phH && phP && Mathf.IsEqualApprox(sh.Scale, 1.5f) && cancel,
            "v6.2.1 Every pair has a light and a heavy slot: Pyre + Volt light = Plasma burst, heavy = Plasma burst x1.5 (PLACEHOLDER heavy); a RB / Ctrl cancel during a heavy hold fires nothing",
            $"light {pl.name} heavy={plH}; heavy {ph.name} heavy={phH} placeholder={phP} scale {sh.Scale}; cancel={cancel}", "powers");
        DebugSettings.UnlimitedPowers = false; inv.LoadDefault(); c.ResetSets(); await Frames(3);
    }
}
