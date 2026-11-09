using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v7.0 focus: per-hand seconds, pooled dual band, Dawnlight's four casts, circles not a second bar.</summary>
public partial class CoreLoopTest
{
    async Task V70FocusTests()
    {
        var c = P.Caster;
        DebugSettings.UnlimitedPowers = true;
        c.AbortCast();
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        await Frames(2);

        c.DebugPresentCharge(Constants.SingleChargeCap, 1.2f, dual: true);
        bool retained = Mathf.IsEqualApprox(c.ChargeSecondsOf(Hand.Left), Constants.SingleChargeCap, 0.02f)
                        && Mathf.IsEqualApprox(c.ChargeFor(Hand.Left), Constants.SingleChargeCap / Constants.DualChargeCap, 0.03f)
                        && Mathf.IsEqualApprox(c.ChargeCapOf(Hand.Left), Constants.DualChargeCap, 0.01f)
                        && c.PooledSeconds > 3f
                        && c.FocusStateFor(Hand.Left) == 4
                        && c.FocusStateFor(Hand.Right) == 4;
        float capWhileDual = c.ChargeCapOf(Hand.Left);
        c.DebugPresentCharge(1.2f, 1.2f, dual: true);
        bool lightState = c.PooledSeconds <= 3f && c.FocusStateFor(Hand.Left) == 3;
        c.DebugPresentCharge(0f, 0f, dual: false);
        Check(retained && lightState,
            "v7.4 A hand already at the 2s single cap stays there when the cap becomes 3s. Pooled seconds over 3 are state 4 and at or under 3 are state 3",
            $"retained={retained} light={lightState} capWhileDual={capWhileDual:0.00}", "powers");

        // Simultaneous quick taps are two single casts, not a cancelled dual.
        int fired = c.CastsFired;
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(3);
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool taps = c.CastsFired >= fired + 2 && !c.DualFocusActive && c.LastDual != "dual" && c.LastDual != "pending";
        Check(taps, "v7.0 Simultaneous quick taps cast each hand on its own. They do not become a dual and they do not cancel",
            $"casts +{c.CastsFired - fired} name={c.LastComboName} dual={c.DualFocusActive}", "powers");

        // Established dual, both released together: no cast.
        fired = c.CastsFired;
        int pending = c.PendingCasts;
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 8);
        bool focused = c.DualFocusActive && c.FocusStateFor(Hand.Left) == 3;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 4);
        bool cancelled = c.CastsFired == fired && c.PendingCasts == pending && !c.DualFocusActive && !c.IsCharging;
        Check(focused && cancelled, "v7.0 Both-release cancels only an established dual focus. Nothing is cast",
            $"focused={focused} cancelled={cancelled} casts={c.CastsFired - fired} note={c.LastCastNote}", "powers");

        // The recognition window (both hands held past the tap) and the together window (second hand up after one release) are different gates.
        await Place(new Vector3(0f, 0.05f, 40f), 0f, 6);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        c.AbortCast();
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int untilFocus = 0;
        while (!c.DualFocusActive && untilFocus < 40) { await Frames(1); untilFocus++; }
        ReleaseAll();
        await Frames(4);
        c.AbortCast();
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(Mathf.Max(1, untilFocus - 1));
        bool beforeFocus = !c.DualFocusActive;
        int solos0 = c.CastsFired;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool twoSolos = beforeFocus && c.CastsFired >= solos0 + 2 && c.LastCastNote != "dual release cancelled" && c.LastDual != "pending";
        c.AbortCast();
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(untilFocus);
        bool justFocused = c.DualFocusActive;
        int cancel0 = c.CastsFired;
        int pend0 = c.PendingCasts;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool justCancel = justFocused && c.CastsFired == cancel0 && c.PendingCasts == pend0 && c.LastCastNote == "dual release cancelled";
        Check(untilFocus > 3 && twoSolos && justCancel,
            "v7.0 Holding both hands stops one frame short of dual focus and releasing both fires two solos. One frame later, the same both-release cancels",
            $"framesToFocus={untilFocus} solos={twoSolos} casts+{c.CastsFired - solos0} justFocused={justFocused} cancel={justCancel} note={c.LastCastNote}", "powers");

        // Release one hand: the hand still held picks the effect. Dawnlight light is Flash Step. No primary-hand fallback.
        await Place(new Vector3(0f, 0.05f, 8f), 0f, 6);
        var from = P.GlobalPosition;
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(40);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 4);
        bool flash = c.LastComboName == "Flash Step" && c.LastSyncHeldPower == Polarity.Luminous && c.LastSyncFiredBy == Hand.Left && !c.LastSyncHeavy
                     && P.GlobalPosition.DistanceTo(from) > 1f;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(6);
        bool ended = !c.Hovering && !c.IsCharging;
        Check(flash && ended, "v7.0 Releasing the other hand fires the power that is still held. Dawnlight under a 3s pool is Flash Step, once, and letting go ends it",
            $"name={c.LastComboName} by={c.LastSyncFiredBy} held={c.LastSyncHeldPower} moved={P.GlobalPosition.DistanceTo(from):0.0}", "powers");

        // Unequal precharge: left sits at the 3s cap, right joins, pool crosses 3, Dawnlight heavy is the aimed teleport.
        c.DebugPresentCharge(3f, 0.05f, dual: true);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(2);
        float leftAfter = c.ChargeSecondsOf(Hand.Left);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 4);
        bool heavyTel = leftAfter > 2.5f && c.LastComboName == "Aimed teleport" && c.LastSyncHeavy && c.LastSyncHeldPower == Polarity.Luminous;
        int teleports = c.CastsFired;
        await Frames(8);
        bool stillAir = !c.Hovering && c.CastsFired == teleports;
        await Frames(32);
        bool hovering = c.Hovering && c.CastsFired == teleports;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        bool hoverOff = !c.Hovering;
        Check(heavyTel && stillAir && hovering && hoverOff, "v7.0 Retained charge counts in the pool. Held Dawnlight aims the teleport once, waits about half a second, then hovers only while that trigger stays down",
            $"leftSec={leftAfter:0.00} name={c.LastComboName} air={stillAir} hover={hovering} off={hoverOff} casts={c.CastsFired - teleports}", "powers");

        // Volt's dual is pending. It does not borrow Chain lightning.
        c.SetHands(Polarity.Electrostatic, Polarity.Luminous);
        await Frames(2);
        int casts = c.CastsFired;
        pending = c.PendingCasts;
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(40);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 4);
        bool voltPending = c.PendingCasts == pending && c.LastComboName == "Magnetic control" && c.CastsFired == casts + 1 && c.LastSyncHeldPower == Polarity.Electrostatic
                           && !c.LastMessage.Contains("Chain lightning") && !c.LastMessage.Contains("Lightning Strike");
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        Check(voltPending, "v7.3 Volt's dual light is the provisional arc. The old Chain lightning pair reaction is not fired",
            $"pending +{c.PendingCasts - pending} name={c.LastComboName} casts +{c.CastsFired - casts}", "powers");

        // A trigger still held when a menu closes does not cast.
        casts = c.CastsFired;
        Input.ActionPress(InputActions.HandRight);
        await Frames(10);
        if (!P.InventoryOpen) P.ToggleInventory();
        await Frames(2);
        if (P.InventoryOpen) P.ToggleInventory();
        await Frames(6);
        bool quiet = c.CastsFired == casts;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool stillQuiet = c.CastsFired == casts;
        Check(quiet && stillQuiet, "v7.0 Closing inventory while a trigger is held does not fire that hand",
            $"during={quiet} after release={stillQuiet}", "input");

        c.DebugPresentCharge(Constants.SingleChargeCap, 1.2f, dual: true);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(1);
        bool leftUp = c.LeftHandSeal.Visible && c.SealOf(Hand.Right).Visible;
        bool mark = c.LeftHandSeal.GetNodeOrNull<MeshInstance3D>("FocusMark") != null;
        bool art = leftUp && mark && CastMarkArt.For(Polarity.Gravitational, 4) != null && CastMarkArt.LastLoadError == "";
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        Check(art, "v7.0 The v3 state sits on the hand magic circle (RuneSeal), and Draw's art loads",
            $"shownWhileCharging={leftUp} mark={mark} load={CastMarkArt.LastLoadHow} err={CastMarkArt.LastLoadError}", "hud");

        Vector2 SealSize(Remiris.Field.RuneSeal s) => s.Mesh is QuadMesh q ? q.Size : Vector2.Zero;
        var floorSize = SealSize(c.ChargeSeal);
        var secondSize = SealSize(c.SecondaryChargeSeal);
        float easeLow = PolarityCaster.GroundReadability(0.75f / Constants.SingleChargeCap);
        float easeMid = PolarityCaster.GroundReadability(1.5f / Constants.SingleChargeCap);
        float easeFull = PolarityCaster.GroundReadability(1f);
        float easePoolLow = PolarityCaster.GroundReadability(2f / (Constants.DualChargeCap * 2f));
        float easePoolMid = PolarityCaster.GroundReadability(4f / (Constants.DualChargeCap * 2f));
        float easePoolFull = PolarityCaster.GroundReadability(1f);
        bool ease = easeLow > 0f && easeLow < easeMid && easeMid < easeFull && Mathf.IsEqualApprox(easeFull, 1f)
                    && easePoolLow < easePoolMid && easePoolMid < easePoolFull && Mathf.IsEqualApprox(easePoolFull, 1f);
        async Task<float> FloorFade(float left, float right, bool dual)
        {
            c.AbortCast();
            ReleaseAll();
            await Frames(2);
            c.DebugPresentCharge(left, right, dual);
            if (left > 0f) Input.ActionPress(InputActions.HandLeft);
            if (right > 0f) Input.ActionPress(InputActions.HandRight);
            await Frames(1);
            return c.ChargeSeal.ShaderFade;
        }
        int floorCasts = c.CastsFired;
        float liveLow = await FloorFade(0.75f, 0f, false);
        bool oneCircle = c.ChargeSeal.Visible && !c.SecondaryChargeSeal.Visible;
        float liveMid = await FloorFade(1.5f, 0f, false);
        float liveFull = await FloorFade(3f, 0f, false);
        bool handUnchanged = Mathf.IsEqualApprox(c.LeftHandSeal.ShaderFade, 1f, 0.02f);
        float livePoolLow = await FloorFade(1f, 1f, true);
        float livePoolMid = await FloorFade(2f, 2f, true);
        float livePoolFull = await FloorFade(4f, 4f, true);
        bool bothFull = c.ChargeSeal.Visible && c.SecondaryChargeSeal.Visible
                        && Mathf.Abs(c.ChargeSeal.ShaderFade - c.SecondaryChargeSeal.ShaderFade) < 0.03f;
        bool sizeSame = floorSize.IsEqualApprox(SealSize(c.ChargeSeal)) && secondSize.IsEqualApprox(SealSize(c.SecondaryChargeSeal))
                        && floorSize.IsEqualApprox(new Vector2(2.6f, 2.6f)) && secondSize.IsEqualApprox(new Vector2(2f, 2f));
        bool noFire = c.CastsFired == floorCasts;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool cleared = !c.ChargeSeal.Visible && !c.SecondaryChargeSeal.Visible && c.ChargeSeal.ShaderFade < 0.02f && c.CastsFired == floorCasts;
        bool brighter = liveLow < liveMid && liveMid < liveFull && liveFull > 0.9f
                        && livePoolLow < livePoolMid && livePoolMid < livePoolFull && livePoolFull > 0.9f;
        Check(ease && oneCircle && brighter && bothFull && sizeSame && handUnchanged && noFire && cleared,
            "v7.0 Floor circles brighten with charge and do not grow. A single hand uses its own 3s. Both hands use the 8s pool. Letting go of a full dual cancels it, clears the floor, and does not fire",
            $"ease={ease} one={oneCircle} both={bothFull} handFade={handUnchanged} single {liveLow:0.00}<{liveMid:0.00}<{liveFull:0.00} pool {livePoolLow:0.00}<{livePoolMid:0.00}<{livePoolFull:0.00} size={sizeSame} casts={c.CastsFired - floorCasts} cleared={cleared}", "powers");

        // R1 stores a full single (3s) or a full dual (both at 4s). It does not cast. A shorter charge still clears.
        // How the store is used, and how long it lasts, are not decided.
        ReleaseAll();
        await Frames(2);
        c.AbortCast();
        int bankCasts = c.CastsFired;
        c.DebugPresentCharge(Constants.SingleChargeCap, 0f, dual: false);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(1);
        bool singleFull = c.ChargePoolFull;
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        await Frames(2);
        bool singleStored = singleFull && c.ChargeBanked && !c.IsCharging && !c.Hovering
                            && c.LeftHandSeal.Visible && c.LeftHandSeal.Stored && !c.SealOf(Hand.Right).Visible
                            && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Left), Constants.SingleChargeCap, 0.05f)
                            && c.BankedSecondsOf(Hand.Right) < 0.02f
                            && c.CastsFired == bankCasts && c.ChargeSeal.Visible && c.ChargeSeal.Stored
                            && c.ChargeSeal.ShaderFade > 0.65f;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(6);
        bool singleHeld = c.ChargeBanked && !c.IsCharging && c.CastsFired == bankCasts
                          && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Left), Constants.SingleChargeCap, 0.05f);
        c.AbortCast();
        c.DebugPresentCharge(1.5f, 0f, dual: false);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(1);
        bool notFull = !c.ChargePoolFull;
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        bool shortCleared = notFull && !c.ChargeBanked && c.BankedSecondsOf(Hand.Left) < 0.02f && !c.IsCharging && c.CastsFired == bankCasts;

        c.AbortCast();
        ReleaseAll();
        await Frames(2);
        c.DebugPresentCharge(Constants.DualChargeCap, Constants.DualChargeCap, dual: true);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(2);
        bool dualFull = c.ChargePoolFull;
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        await Frames(2);
        bool dualStored = dualFull && c.ChargeBanked && !c.IsCharging && !c.Hovering
                          && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Left), Constants.DualChargeCap, 0.05f)
                          && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Right), Constants.DualChargeCap, 0.05f)
                          && c.CastsFired == bankCasts && c.LeftHandSeal.Visible && c.LeftHandSeal.Stored
                          && c.SealOf(Hand.Right).Visible && c.SealOf(Hand.Right).Stored
                          && c.ChargeSeal.Stored && c.SecondaryChargeSeal.Stored;
        string dualWhy = $"full={dualFull} bank={c.ChargeBanked} charging={c.IsCharging} hover={c.Hovering} L={c.BankedSecondsOf(Hand.Left):0.00} R={c.BankedSecondsOf(Hand.Right):0.00} seal={c.LeftHandSeal.Visible} casts+{c.CastsFired - bankCasts}";
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(6);
        bool dualHeld = c.ChargeBanked && c.CastsFired == bankCasts
                        && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Left), Constants.DualChargeCap, 0.05f)
                        && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Right), Constants.DualChargeCap, 0.05f);
        if (!P.InventoryOpen) P.ToggleInventory();
        await Frames(2);
        bool menuClears = !c.ChargeBanked && c.BankedSecondsOf(Hand.Left) < 0.02f && c.BankedSecondsOf(Hand.Right) < 0.02f;
        if (P.InventoryOpen) P.ToggleInventory();
        await Frames(2);

        if (P.InventoryOpen) P.ToggleInventory();
        if (P.PauseOpen) P.PauseUi.Close();
        if (P.SettingsOpen) P.SettingsUi.Close();
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = Godot.JoyAxis.TriggerLeft, AxisValue = 0f, Device = 0 });
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = Godot.JoyAxis.TriggerRight, AxisValue = 0f, Device = 0 });
        await JoyBtn(Godot.JoyButton.RightShoulder, false);
        await JoyBtn(Godot.JoyButton.Y, false);
        c.AbortCast();
        ReleaseAll();
        await Frames(2);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        P.CombatOverride = () => true;
        c.DebugPresentCharge(Constants.SingleChargeCap, 0f, dual: false);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(2);
        int cancelsBefore = P.ChargeCancels;
        bool wasFull = c.ChargePoolFull;
        await JoyBtn(Godot.JoyButton.RightShoulder, true);
        bool afterR1 = c.IsCharging && !c.ChargeBanked && P.ChargeCancels == cancelsBefore;
        await JoyBtn(Godot.JoyButton.Y, true);
        await Frames(3);
        bool chordKeeps = wasFull && afterR1 && c.IsCharging && !c.ChargeBanked && P.ChargeCancels == cancelsBefore && P.Embodied.Active
                          && c.SelectedFor(Hand.Left) == Polarity.Electrostatic && c.SelectedFor(Hand.Right) == Polarity.Electrostatic;
        float chordSecL = c.ChargeSecondsOf(Hand.Left);
        var chordHand = c.SelectedFor(Hand.Left);
        bool chordEmb = P.Embodied.Active;
        await JoyBtn(Godot.JoyButton.Y, false);
        await JoyBtn(Godot.JoyButton.RightShoulder, false);
        await Frames(3);
        if (P.Embodied.Active) P.EndEmbodied();
        P.CombatOverride = null;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        Check(singleStored && singleHeld && shortCleared && dualStored && dualHeld && menuClears,
            "v7.0 R1 stores a full single 3s charge or a full dual pool (both hands at 4s) and does not cast. A shorter charge still clears. Opening inventory clears a store",
            $"single={singleStored} held={singleHeld} short={shortCleared} dual={dualStored} ({dualWhy}) dualHeld={dualHeld} menu={menuClears}", "powers");
        Check(chordKeeps,
            "v7.0 R1 then Triangle does not store or cancel a full charge. It embodies",
            $"afterR1={afterR1} full={wasFull} secL={chordSecL:0.00} duringHand={chordHand} duringEmb={chordEmb} afterHand={c.SelectedFor(Hand.Left)} emb={P.Embodied.Active} bank={c.ChargeBanked} cancels+{P.ChargeCancels - cancelsBefore} name={c.LastComboName} note={c.LastCastNote}", "input");

        ReleaseAll();
        await Frames(2);
        c.AbortCast();
        int expireCasts = c.CastsFired;
        c.DebugPresentCharge(0f, Constants.SingleChargeCap, dual: false);
        Input.ActionPress(InputActions.HandRight);
        await Frames(1);
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        await Frames(2);
        float storedRight = c.BankedSecondsOf(Hand.Right);
        await Frames(Mathf.CeilToInt(3f * 60f));
        float midClock = c.BankSecondsLeft;
        await JoyBtn(Godot.JoyButton.RightShoulder, true);
        await Frames(60);
        float duringHold = c.BankSecondsLeft;
        bool stillFull = c.ChargeBanked && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Right), storedRight, 0.02f)
                         && midClock < 2.4f && midClock > 1.4f && duringHold < midClock && duringHold < 1.6f
                         && c.CastsFired == expireCasts;
        await JoyBtn(Godot.JoyButton.RightShoulder, false);
        int remain = Mathf.CeilToInt(Mathf.Max(0f, duringHold) * 60f) + 8;
        await Frames(remain);
        float drainingSec = c.BankedSecondsOf(Hand.Right);
        float fadeAtDrain = c.ChargeSeal.ShaderFade;
        bool draining = c.ChargeBanked && c.RamiriDraining && drainingSec < storedRight - 0.05f && drainingSec > Constants.SingleChargeCap * 0.5f
                        && c.ChargeSeal.Visible && fadeAtDrain < 0.98f && c.CastsFired == expireCasts;
        await Frames(Mathf.CeilToInt(Constants.RamiriDrainSeconds * 60f) + 8);
        bool drained = !c.ChargeBanked && c.BankedSecondsOf(Hand.Right) < 0.02f && !c.ChargeSeal.Visible && c.CastsFired == expireCasts;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool afterExpireQuiet = c.CastsFired == expireCasts && !c.ChargeBanked;
        Check(storedRight > Constants.SingleChargeCap - 0.15f && stillFull && draining && drained && afterExpireQuiet,
            "v7.0 A Ramiri charge stays whole for 5s. Holding R1 does not add time. It then drains to nothing and does not cast",
            $"stored={storedRight:0.00} mid={midClock:0.00} duringHold={duringHold:0.00} draining={drainingSec:0.00} fade={fadeAtDrain:0.00} drained={drained} note={c.LastCastNote}", "powers");

        ReleaseAll();
        await Frames(2);
        c.AbortCast();
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        int edgeCasts = c.CastsFired;
        c.DebugPresentCharge(Constants.SingleChargeCap, 0f, dual: false);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(1);
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        await Frames(Mathf.CeilToInt(4.5f * 60f));
        bool atFourFive = c.ChargeBanked && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Left), Constants.SingleChargeCap, 0.05f)
                          && c.BankSecondsLeft > 0.35f && c.BankSecondsLeft < 0.7f && c.CastsFired == edgeCasts;
        float plateauFade = c.ChargeSeal.ShaderFade;
        await Frames(Mathf.CeilToInt(0.8f * 60f));
        float earlyDrain = c.BankedSecondsOf(Hand.Left);
        float earlyFade = c.ChargeSeal.ShaderFade;
        bool started = c.ChargeBanked && c.RamiriDraining && earlyDrain < Constants.SingleChargeCap - 0.05f && earlyDrain > Constants.SingleChargeCap * 0.75f
                       && earlyFade < plateauFade && c.CastsFired == edgeCasts && !c.IsCharging;
        await Frames(Mathf.CeilToInt(Constants.RamiriDrainSeconds * 60f));
        bool empty = !c.ChargeBanked && c.BankedSecondsOf(Hand.Left) < 0.02f && !c.ChargeSeal.Visible && c.CastsFired == edgeCasts;
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(10);
        bool late = !c.ChargeBanked && c.ChargeSecondsOf(Hand.Left) < 0.4f && c.ChargeSecondsOf(Hand.Right) < 0.4f && c.CastsFired == edgeCasts;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        Check(atFourFive && started && empty && late,
            "v7.0 A Ramiri charge is still full at 4.5s, then drains. The ground circle fades with it. After it is gone, a press starts from zero and does not cast the store",
            $"at4.5={atFourFive} drain={earlyDrain:0.00} fade {plateauFade:0.00}->{earlyFade:0.00} empty={empty} late={late}", "powers");

        ReleaseAll();
        await Frames(2);
        c.AbortCast();
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        int resumeCasts = c.CastsFired;
        c.DebugPresentCharge(Constants.SingleChargeCap, 0f, dual: false);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(1);
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        Input.ActionPress(InputActions.HandRight);
        await Frames(3);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool otherTap = c.ChargeBanked && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Left), Constants.SingleChargeCap, 0.05f) && c.CastsFired == resumeCasts + 1;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(2);
        bool singleLive = !c.ChargeBanked && c.BankSecondsLeft <= 0f && c.IsChargingHand(Hand.Left)
                          && Mathf.IsEqualApprox(c.ChargeSecondsOf(Hand.Left), Constants.SingleChargeCap, 0.08f) && !c.DualFocusActive;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(3);
        bool singleFired = c.LastComboName == "Charged beam" && c.CastsFired == resumeCasts + 2 && !c.ChargeBanked;
        Check(otherTap && singleLive && singleFired,
            "v7.0 A stored single resumes on that same hand as a normal full focus and fires when that hand lets go. The other hand's tap does not spend the store or make it a dual",
            $"other={otherTap} live={singleLive} sec={c.ChargeSecondsOf(Hand.Left):0.00} fired={singleFired} name={c.LastComboName}", "powers");

        ReleaseAll();
        await Frames(2);
        c.AbortCast();
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        int crossCasts = c.CastsFired;
        c.DebugPresentCharge(Constants.SingleChargeCap, 0f, dual: false);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(1);
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        await Frames(Mathf.CeilToInt((Constants.ChargeBankSeconds + 2.2f) * 60f));
        float under = c.BankedSecondsOf(Hand.Left);
        float fadeBefore = c.ChargeSeal.ShaderFade;
        await Frames(20);
        float underLater = c.BankedSecondsOf(Hand.Left);
        float fadeLater = c.ChargeSeal.ShaderFade;
        bool crossed = c.ChargeBanked && c.RamiriDraining && under < Constants.SingleLightMax && under > 0.7f
                       && underLater < under && fadeLater < fadeBefore && c.CastsFired == crossCasts && !c.IsCharging;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(2);
        float resumedSec = c.ChargeSecondsOf(Hand.Left);
        bool resumedLow = !c.ChargeBanked && !c.RamiriDraining && resumedSec < Constants.SingleLightMax && resumedSec > 0.5f;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(3);
        bool lightNow = c.LastComboName == "Light beam" && c.CastsFired == crossCasts + 1;
        Check(crossed && resumedLow && lightNow,
            "v7.0 After the 5s hold, a Ramiri charge drains. Resuming keeps what is left, so a single that falls under 1.5s fires the light beam",
            $"under={under:0.00}->{underLater:0.00} fade {fadeBefore:0.00}->{fadeLater:0.00} resumed={resumedSec:0.00} name={c.LastComboName}", "powers");

        ReleaseAll();
        await Frames(2);
        c.AbortCast();
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        int partCasts = c.CastsFired;
        c.DebugPresentCharge(Constants.DualChargeCap, Constants.DualChargeCap, dual: true);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(1);
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        await Frames(Mathf.CeilToInt((Constants.ChargeBankSeconds + 0.5f) * 60f));
        float partL = c.BankedSecondsOf(Hand.Left);
        float partR = c.BankedSecondsOf(Hand.Right);
        bool proportion = c.ChargeBanked && c.RamiriDraining && partL < Constants.DualChargeCap - 0.05f && partR < Constants.DualChargeCap - 0.05f
                          && Mathf.Abs(partL - partR) < 0.08f && c.CastsFired == partCasts
                          && c.ChargeSeal.Visible && c.SecondaryChargeSeal.Visible && !c.IsCharging;
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 4);
        bool partResume = proportion && !c.ChargeBanked && !c.RamiriDraining
                          && Mathf.IsEqualApprox(c.ChargeSecondsOf(Hand.Left), partL, 0.12f)
                          && Mathf.IsEqualApprox(c.ChargeSecondsOf(Hand.Right), partR, 0.12f)
                          && c.ChargeSecondsOf(Hand.Left) < Constants.DualChargeCap - 0.02f;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool stillHeavy = partResume && c.LastComboName == "Aimed teleport" && c.LastSyncHeldPower == Polarity.Luminous && c.CastsFired == partCasts + 1;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        Check(stillHeavy,
            "v7.0 A draining dual Ramiri charge keeps both hands in proportion. Resuming uses what is left, and the still-held hand fires from that pool",
            $"L={partL:0.00} R={partR:0.00} name={c.LastComboName} by={c.LastSyncHeldPower}", "powers");

        ReleaseAll();
        await Frames(2);
        c.AbortCast();
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        await Place(new Vector3(0f, 0.05f, 40f), 0f, 6);
        int dualCasts = c.CastsFired;
        c.DebugPresentCharge(Constants.DualChargeCap, Constants.DualChargeCap, dual: true);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(1);
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        await Frames(2);
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(6);
        bool parked = c.ChargeBanked && !c.IsCharging && c.LeftHandSeal.Visible && c.LeftHandSeal.Stored
                      && c.SealOf(Hand.Right).Visible && c.SealOf(Hand.Right).Stored && c.CastsFired == dualCasts
                      && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Left), Constants.DualChargeCap, 0.05f)
                      && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Right), Constants.DualChargeCap, 0.05f)
                      && c.ChargeSeal.Visible && c.SecondaryChargeSeal.Visible
                      && Flat(c.ChargeSeal.GlobalPosition - P.GlobalPosition).Length() < 0.2f
                      && Flat(c.SecondaryChargeSeal.GlobalPosition - P.GlobalPosition).Length() < 0.2f
                      && c.ChargeSeal.ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Luminous))
                      && c.SecondaryChargeSeal.ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Electrostatic));
        Input.ActionPress(InputActions.HandLeft);
        await Frames(20);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        bool oneHand = parked && c.ChargeBanked && c.CastsFired == dualCasts
                       && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Left), Constants.DualChargeCap, 0.05f)
                       && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Right), Constants.DualChargeCap, 0.05f);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(3);
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool early = oneHand && c.ChargeBanked && c.CastsFired == dualCasts;
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 4);
        bool resumed = !c.ChargeBanked && c.BankSecondsLeft <= 0f && c.DualFocusActive
                       && Mathf.IsEqualApprox(c.ChargeSecondsOf(Hand.Left), Constants.DualChargeCap, 0.08f)
                       && Mathf.IsEqualApprox(c.ChargeSecondsOf(Hand.Right), Constants.DualChargeCap, 0.08f)
                       && c.CastsFired == dualCasts;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool aimed = resumed && c.LastComboName == "Aimed teleport" && c.LastSyncHeldPower == Polarity.Luminous
                     && c.LastSyncHeavy && c.CastsFired == dualCasts + 1;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        c.AbortCast();
        c.DebugPresentCharge(Constants.SingleChargeCap, 0f, dual: false);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(1);
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(3);
        bool storedBeforeSwap = c.ChargeBanked;
        c.SetHands(Polarity.Thermal, Polarity.Electrostatic);
        bool swapped = storedBeforeSwap && !c.ChargeBanked && c.BankedSecondsOf(Hand.Left) < 0.02f && c.CastsFired == dualCasts + 1;
        Check(oneHand && early && aimed && swapped,
            "v7.0 A stored dual resumes only after both triggers pass the recognition window, then the hand that stays held fires normally. One trigger, or a tap of both, does not spend it. Changing powers clears the store",
            $"one={oneHand} early={early} resumed={resumed} name={c.LastComboName} by={c.LastSyncHeldPower} swap={swapped} casts+{c.CastsFired - dualCasts}", "powers");

        // Single 1.5s gate and pooled 3s gate, measured in seconds. The together window keeps charging the hand that stays down, so the pool is judged at resolve.
        await Place(new Vector3(0f, 0.05f, 40f), 0f, 6);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        Input.ActionPress(InputActions.HandLeft);
        int gate = 0;
        while (c.ChargeSecondsOf(Hand.Left) + (1f / 60f) <= Constants.SingleLightMax && gate++ < 400)
            await Frames(1);
        float lightSec = c.ChargeSecondsOf(Hand.Left);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(2);
        bool at15 = lightSec <= Constants.SingleLightMax && lightSec > Constants.SingleLightMax - 0.05f
                    && c.LastComboName == "Light beam" && !c.LastSyncHeavy;
        Input.ActionPress(InputActions.HandLeft);
        gate = 0;
        while (c.ChargeSecondsOf(Hand.Left) <= Constants.SingleLightMax && gate++ < 400)
            await Frames(1);
        float heavySec = c.ChargeSecondsOf(Hand.Left);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(2);
        bool over15 = heavySec > Constants.SingleLightMax && heavySec < Constants.SingleLightMax + 0.05f
                      && c.LastComboName == "Charged beam" && c.LastSyncHeavy;

        await Place(new Vector3(0f, 0.05f, 40f), 0f, 6);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        gate = 0;
        while (c.PooledSeconds + 0.25f <= Constants.DualHeavyPool && gate++ < 400)
            await Frames(1);
        float underPool = c.PooledSeconds;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        float resolvedUnder = c.LastDualHold;
        bool pool3 = underPool <= Constants.DualHeavyPool && resolvedUnder <= Constants.DualHeavyPool + 0.02f
                     && !c.LastSyncHeavy && c.LastComboName == "Flash Step";

        await Place(new Vector3(0f, 0.05f, 40f), 0f, 6);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        gate = 0;
        while (c.PooledSeconds + 0.25f <= Constants.DualHeavyPool + 0.2f && gate++ < 400)
            await Frames(1);
        float overPool = c.PooledSeconds;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        float resolvedOver = c.LastDualHold;
        bool poolOver = resolvedOver > Constants.DualHeavyPool && resolvedOver < Constants.DualHeavyPool + 0.4f
                        && c.LastSyncHeavy && c.LastComboName == "Aimed teleport";
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        Check(at15 && over15 && pool3 && poolOver,
            "v7.0 Boundaries: a single hold at 1.5s is the light beam and the next frame is the charged beam. A resolved pool at 3s is Flash Step and just over 3s is the aimed teleport",
            $"light={lightSec:0.000} heavy={heavySec:0.000} under={underPool:0.00}->{resolvedUnder:0.00} over={overPool:0.00}->{resolvedOver:0.00} name={c.LastComboName}", "powers");

        // After Flash Step the held Dawnlight hand recharges on its own. A later release of the other hand uses that new pool and teleports once.
        await Place(new Vector3(0f, 0.05f, 40f), 0f, 6);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(36);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        bool auxLight = c.LastComboName == "Flash Step" && !c.LastSyncHeavy && c.LastSyncHeldPower == Polarity.Luminous;
        int afterLight = c.CastsFired;
        P.Movement.Teleport(new Vector3(0f, 0.05f, 40f), 0f);
        P.Velocity = Vector3.Zero;
        await Frames(2);
        Input.ActionPress(InputActions.HandRight);
        gate = 0;
        while (c.PooledSeconds < 3.25f && gate++ < 300)
            await Frames(1);
        float auxSeen = c.PooledSeconds;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 8);
        bool auxHeavy = auxSeen > 3f && c.LastDualHold > 3f && c.LastSyncHeavy && c.LastComboName == "Aimed teleport"
                        && c.LastSyncHeldPower == Polarity.Luminous && c.CastsFired == afterLight + 1;
        await Frames(20);
        bool noRepeat = c.CastsFired == afterLight + 1;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(6);
        bool auxEnded = !c.Hovering && c.CastsFired == afterLight + 1;
        Check(auxLight && auxHeavy && noRepeat && auxEnded,
            "v7.0 After Flash Step the held Dawnlight hand recharges. Releasing the other hand again, once the pool is over 3s, teleports once and does not repeat",
            $"light={auxLight} pool={auxSeen:0.00} resolved={c.LastDualHold:0.00} name={c.LastComboName} casts={c.CastsFired - afterLight} hover={c.Hovering}", "powers");

        DebugSettings.UnlimitedPowers = false;
        float energyBefore = P.Energy.Energy;
        float magBefore = P.Energy.RackCharge(Polarity.Luminous);
        bool refused = !P.Energy.TrySpendTogether(Polarity.Luminous, 40f, Polarity.Electrostatic, 40f);
        bool untouched = Mathf.IsEqualApprox(P.Energy.Energy, energyBefore) && Mathf.IsEqualApprox(P.Energy.RackCharge(Polarity.Luminous), magBefore);
        Check(refused && untouched, "v7.0 A dual spend that cannot pay both sides changes neither the energy nor the magazine",
            $"refused={refused} energy {energyBefore:0}->{P.Energy.Energy:0}", "powers");

        Input.ActionPress(InputActions.HandLeft);
        await Frames(8);
        P.Grabbed = true;
        await Frames(2);
        bool grabCleared = !c.IsCharging;
        P.Grabbed = false;
        Input.ActionRelease(InputActions.HandLeft);
        P.CutsceneLock = true;
        Input.ActionPress(InputActions.HandRight);
        await Frames(4);
        bool cutCleared = !c.IsCharging;
        P.CutsceneLock = false;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(2);
        Check(grabCleared && cutCleared, "v7.0 Grab and cutscene lock clear a charge instead of firing it",
            $"grab={grabCleared} cutscene={cutCleared}", "powers");

        ReleaseAll();
        c.AbortCast();
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        c.DebugPresentCharge(Constants.DualChargeCap, Constants.DualChargeCap, dual: true);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(1);
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(3);
        bool hadStore = c.ChargeBanked;
        P.Grabbed = true;
        await Frames(2);
        bool grabStore = hadStore && !c.ChargeBanked && c.BankedSecondsOf(Hand.Left) < 0.02f;
        P.Grabbed = false;
        c.DebugPresentCharge(Constants.SingleChargeCap, 0f, dual: false);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(1);
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(2);
        bool hadSingle = c.ChargeBanked;
        P.CutsceneLock = true;
        await Frames(2);
        bool cutStore = hadSingle && !c.ChargeBanked;
        P.CutsceneLock = false;
        await Frames(2);
        Check(grabStore && cutStore, "v7.0 Grab and a cutscene clear a stored charge. They do not keep it as a bank",
            $"grab={grabStore} cutscene={cutStore}", "powers");

        DebugSettings.UnlimitedPowers = false;
        P.Inventory.LoadDefault();
        c.ResetSets();
        await Frames(2);
    }
}
