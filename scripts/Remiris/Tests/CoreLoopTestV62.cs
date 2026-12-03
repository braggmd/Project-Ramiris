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
        Hold(releaseFirst, false);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 3);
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
        Check(a.by == Hand.Right && a.name == "Magnetic control" && a.casts == 1 && b.by == Hand.Left && b.name == "Flash Step" && b.casts == 1,
            "v7.3 Dawnlight left + Volt right: the hand still held picks the effect. Held Volt is the provisional arc. Held Dawnlight, pooled under 3s, is Flash Step",
            $"release L: casts={a.casts} by {a.by} '{a.name}'; release R: casts={b.casts} by {b.by} '{b.name}'", "powers");

        // cross-family + Aqua pairs, both orders
        bool all = true; string log = "";
        foreach (var (l, r) in new[] { (Polarity.Thermal, Polarity.Electrostatic), (Polarity.Electrostatic, Polarity.Gravitational), (Polarity.Thermal, Polarity.Aqua), (Polarity.Aqua, Polarity.Kinetic) })
            foreach (var first in new[] { Hand.Left, Hand.Right })
            {
                var x = await DualRelease(l, r, first);
                var held = first == Hand.Left ? Hand.Right : Hand.Left;
                var heldPower = held == Hand.Left ? l : r;
                string expect = heldPower switch
                {
                    Polarity.Thermal => "Range heat",
                    Polarity.Gravitational => "Draw field",
                    Polarity.Aqua => "Water shield",
                    Polarity.Kinetic => "Range cold",
                    Polarity.Electrostatic => "Magnetic control",
                    Polarity.Resonant => "Thrum pulse",
                    _ => "Pending",
                };
                bool ok = x.by == held && x.name == expect && x.casts == (expect == "Pending" ? 0 : 1);
                all &= ok; log += $"{Elements.Name(l)}+{Elements.Name(r)} rel {first}->{(ok ? "ok" : $"BAD casts={x.casts} by {x.by} {x.name}")}; ";
                await Frames(20);
            }
        Check(all, "v7.4 The hand still held picks the effect. Held Pyre is the heat wave, held Draw is its field, and the other powers stay. The old pair reaction does not fire",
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
        Check(pd.by == Hand.Right && pd.name == "Magnetic control" && pd.casts == 1 && solo && cancel,
            "v7.0 Pad triggers follow the same dual rule. A single-hand release still fires that hand. Cancelling a dual focus fires nothing",
            $"pad: casts={pd.casts} by {pd.by} {pd.name}; solo={solo}; cancel={cancel}", "powers");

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
        Check(kidNone && k.by == Hand.Right && k.name == "Magnetic control" && k.casts == 1,
            "v7.3 Kid with no powers casts nothing. With EarlyPowers the held hand still resolves. Held Volt is the provisional arc, not the pair chain",
            $"kid no powers={kidNone}; EarlyPowers: casts={k.casts} by {k.by} '{k.name}'", "powers");
        DebugSettings.UnlimitedPowers = false; inv.LoadDebugKit(); c.ResetSets(); await Frames(3);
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
        Input.ActionPress(InputActions.HandRight); await Frames(40); Input.ActionRelease(InputActions.HandRight); await Frames(16);
        int struck = c.LastStruck.Count;
        Check(struck == 1 && c.LastStruck.Contains(d1) && !PolarityCaster.SoloShockChains,
            "v6.2.1 (Oriid pt87u) Volt alone affects ONE target: the solo Shock no longer jumps through Wet / metal / mud hosts (damage, stun, stack bonus kept)",
            $"struck {struck} (3 wet dummies 1.6 m apart)", "powers");
        await Frames(30);

        // ---- light / heavy threshold (averaged dual charge, Oriid t88u: <= 15 % = light)
        P.AimAt(new Vector3(-12f, 0.5f, 40f)); await Frames(2);   // edge casts away from the dummies
        var e60 = await DualRelease(Polarity.Luminous, Polarity.Electrostatic, Hand.Left, hold: 40); bool e60h = c.LastSyncHeavy; float e60t = c.LastDualHold;
        var e62 = await DualRelease(Polarity.Luminous, Polarity.Electrostatic, Hand.Left, hold: 110); bool e62h = c.LastSyncHeavy;
        bool edge = !e60h && e62h && e60.name == "Magnetic control" && e62.name == "Rail gun" && e60t <= 3f && c.LastDualHold > 3f;
        Check(edge, "v7.3 Dual light/heavy is the pooled seconds. At or under 3s is the Volt arc. Over 3s is the Volt surge",
            $"40f pool={e60t:0.000} {e60.name}/{e60h}; 110f pool={c.LastDualHold:0.000} {e62.name}/{e62h}", "powers");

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
            foreach (int hold in new[] { 30, 110 })
            {
                var ds = new[] { 0f, 1.5f, 3f, 4.5f }.Select(x => NewDummy(new Vector3(x, 0f, 22f))).ToList();
                await Frames(4);
                await Place(new Vector3(0f, 0.05f, 30f), 0f, 6); P.AimAt(ds[0].GlobalPosition + Vector3.Up * 0.9f); await Frames(2);
                var x = await DualRelease(L_, R_, OtherH(voltHand), hold: hold);
                bool heavy = hold > 90;
                int extra = ds.Skip(1).Count(dd => c.LastStruck.Contains(dd));
                bool ok = x.by == voltHand && c.LastSyncHeldPower == Polarity.Electrostatic && c.LastSyncHeavy == heavy
                          && x.name == (heavy ? "Rail gun" : "Magnetic control") && c.LastChainJumps == 0
                          && !c.LastMessage.Contains("Chain lightning") && !c.LastMessage.Contains("Lightning Strike");
                fourOk &= ok; four.Add($"Volt{(voltRight ? "R" : "L")} {(heavy ? "heavy" : "light")}: {x.name} by {x.by} extra={extra} jumps={c.LastChainJumps} {(ok ? "ok" : "BAD")}");
                foreach (var dd in ds) dd.QueueFree();
                await Frames(20);
            }
            // held Dawnlight: light Lightstep + heavy Radiant step (the player moves)
            foreach (int hold in new[] { 30, 110 })
            {
                await Place(new Vector3(0f, 0.05f, 40f), 0f, 6); P.AimAt(new Vector3(0f, 0f, 30f)); await Frames(2);
                var from = P.GlobalPosition;
                var x = await DualRelease(L_, R_, OtherH(dawnHand), hold: hold);
                bool heavy = hold > 90;
                float moved = Flat(c.LastTeleportTo - from).Length();
                bool reach = heavy ? moved > 3f : moved > 1.2f && moved <= Constants.FlashStepMax + 0.25f;
                bool ok = x.casts == 1 && x.by == dawnHand && c.LastSyncHeldPower == Polarity.Luminous && c.LastSyncHeavy == heavy && reach
                          && x.name == (heavy ? "Aimed teleport" : "Flash Step");
                fourOk &= ok; four.Add($"Dawn{(voltRight ? "L" : "R")} {(heavy ? "heavy" : "light")}: {x.name} by {x.by} moved {moved:0.0} m {(ok ? "ok" : "BAD")}");
            }
        }
        Check(fourOk,
            "v7.0 The hand still held picks the effect, on either side. Held Volt is Pending. Held Dawnlight is Flash Step at a light pool and Aimed teleport when the pool is over 3s",
            string.Join("; ", four), "powers");

        // same-frame release: no held power -> primary hand's power (flagged)
        var sf = new List<string>(); bool sfOk = true;
        foreach (bool voltRight in new[] { true, false })
        {
            c.SetHands(voltRight ? Polarity.Luminous : Polarity.Electrostatic, voltRight ? Polarity.Electrostatic : Polarity.Luminous); await Frames(2);
            await Place(new Vector3(0f, 0.05f, 40f), 0f, 6); P.AimAt(new Vector3(-12f, 0.5f, 30f)); await Frames(2);
            Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight); await Frames(75);
            Input.ActionRelease(InputActions.HandLeft); Input.ActionRelease(InputActions.HandRight); await Frames(6);
            int castsNow = c.CastsFired;
            bool ok = (c.LastDual == "dpl-combo" || c.LastDual == "dph-combo") && !c.IsCharging;
            sfOk &= ok; sf.Add($"cancelled note='{c.LastCastNote}' charging={c.IsCharging} casts={castsNow}");
            await Frames(30);
        }
        Check(sfOk, "v7.0 Releasing both hands of an established dual focus on the same frame cancels. It does not fall back to the primary hand", string.Join("; ", sf), "powers");
        await Frames(30);

        // ---- another pair: Pyre + Volt light vs heavy (heavy = PLACEHOLDER x1.5)
        var pl = await DualRelease(Polarity.Thermal, Polarity.Electrostatic, Hand.Left, hold: 24); bool plH = c.LastSyncHeavy;
        var ph = await DualRelease(Polarity.Thermal, Polarity.Electrostatic, Hand.Left, hold: 110); bool phH = c.LastSyncHeavy;
        var sh = PolarityCaster.SyncFor(Polarity.Thermal, Polarity.Electrostatic, true);
        // cancel in a heavy hold still fires nothing
        int cf0 = c.CastsFired;
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight); await Frames(75);
        await Tap(InputActions.Stealth, 2);
        Input.ActionRelease(InputActions.HandLeft); await Frames(5); Input.ActionRelease(InputActions.HandRight); await Frames(20);
        bool cancel = c.CastsFired == cf0;
        Check(pl.name == "Magnetic control" && !plH && ph.name == "Rail gun" && phH && Mathf.IsEqualApprox(sh.Scale, 1.5f) && cancel
              && !c.LastMessage.Contains("Plasma"),
            "v7.3 Held Volt with Pyre is the provisional arc or surge. The historical 1.5 placeholder stays in the table. Cancelling still fires nothing",
            $"light {pl.name} heavy={plH}; heavy {ph.name} heavy={phH}; table scale {sh.Scale}; cancel={cancel}", "powers");
        DebugSettings.UnlimitedPowers = false; inv.LoadDebugKit(); c.ResetSets(); await Frames(3);
    }
}
