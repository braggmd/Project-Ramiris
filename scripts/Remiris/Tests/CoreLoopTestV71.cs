using System.Threading.Tasks;
using Godot;
using JoyAxisE = Godot.JoyAxis;
using JoyButtonE = Godot.JoyButton;
using Remiris.Core;
using Remiris.UI;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

/// <summary>v7.1 playtest: real R1 single-hand bank, stored-circle cue, embodiment gate, dual recognition, landing marker.</summary>
public partial class CoreLoopTest
{
    async Task V71PlaytestTests()
    {
        var c = P.Caster;
        DebugSettings.UnlimitedPowers = true;
        LiveTuning.ResetToDefaults("reset");
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        if (P.Embodied.Active) P.EndEmbodied();
        ZeroPad();
        ReleaseAll();
        c.AbortCast();
        await Frames(3);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();

        int casts = c.CastsFired;
        await HoldAxis(JoyAxisE.TriggerLeft, 200);
        bool grew = c.IsChargingHand(Hand.Left) && c.ChargeSecondsOf(Hand.Left) >= Constants.SingleChargeCap - 0.05f
                    && Input.IsActionPressed(InputActions.HandLeft);
        string before = P.LastMessage;
        await JoyBtn(JoyButtonE.RightShoulder, true);
        await Frames(2);
        bool windowHolds = grew && c.IsCharging && !c.ChargeBanked && P.ChargeCancels == 0 || c.ChargeSecondsOf(Hand.Left) > 2f;
        int cancels = P.ChargeCancels;
        await JoyBtn(JoyButtonE.RightShoulder, false);
        await Frames(4);
        bool leftBank = c.ChargeBanked && !c.IsCharging && c.CastsFired == casts
                        && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Left), Constants.SingleChargeCap, 0.15f)
                        && c.BankedSecondsOf(Hand.Right) < 0.02f
                        && c.SealOf(Hand.Left).Visible && c.SealOf(Hand.Left).Stored && !c.SealOf(Hand.Right).Visible
                        && c.ChargeSeal.Visible && c.ChargeSeal.Stored && !c.SecondaryChargeSeal.Visible
                        && P.LastMessage.Contains("Charge stored");
        await HoldAxis(JoyAxisE.TriggerLeft, 0);
        await Frames(4);
        bool stillShown = leftBank && !c.IsCharging && c.SealOf(Hand.Left).Visible && c.SealOf(Hand.Left).Stored && c.ChargeBanked;
        Check(grew && leftBank && stillShown,
            "v7.1 R1 tap banks a full left-trigger charge without casting. The stored hand circle stays up, dashed, after the trigger is released",
            $"grew={grew} sec={c.ChargeSecondsOf(Hand.Left):0.00} window={windowHolds} bank={c.ChargeBanked} Lsec={c.BankedSecondsOf(Hand.Left):0.00} seal={c.SealOf(Hand.Left).Visible}/{c.SealOf(Hand.Left).Stored} floor={c.ChargeSeal.Stored} fade={c.ChargeSeal.ShaderFade:0.00} casts+{c.CastsFired - casts} cancels+{P.ChargeCancels - cancels} msg={P.LastMessage} before={before}", "input");

        await HoldAxis(JoyAxisE.TriggerLeft, 1);
        await Frames(2);
        bool resumed = c.IsChargingHand(Hand.Left) && c.ChargeSecondsOf(Hand.Left) > Constants.SingleChargeCap - 0.2f && !c.SealOf(Hand.Left).Stored && c.CastsFired == casts;
        await HoldAxis(JoyAxisE.TriggerLeft, 0);
        await Frames(6);
        bool recast = resumed && c.CastsFired == casts + 1 && !c.ChargeBanked && c.LastComboName == "Charged beam";
        Check(resumed && recast,
            "v7.1 The same trigger resumes the stored seconds and a release casts that charge",
            $"resumed={resumed} sec={c.ChargeSecondsOf(Hand.Left):0.00} name={c.LastComboName} casts+{c.CastsFired - casts}", "powers");

        casts = c.CastsFired;
        c.AbortCast();
        ZeroPad();
        await Frames(2);
        await HoldAxis(JoyAxisE.TriggerRight, 200);
        await JoyBtn(JoyButtonE.RightShoulder, true);
        await Frames(2);
        await JoyBtn(JoyButtonE.RightShoulder, false);
        await Frames(4);
        bool rightBank = c.ChargeBanked && c.CastsFired == casts
                         && Mathf.IsEqualApprox(c.BankedSecondsOf(Hand.Right), Constants.SingleChargeCap, 0.15f)
                         && c.BankedSecondsOf(Hand.Left) < 0.02f
                         && c.SealOf(Hand.Right).Visible && c.SealOf(Hand.Right).Stored && !c.SealOf(Hand.Left).Visible
                         && c.ChargeSeal.Stored && SelectedPower(c, Hand.Right) == Polarity.Electrostatic;
        await HoldAxis(JoyAxisE.TriggerRight, 0);
        await Frames(3);
        Check(rightBank && !c.IsCharging && c.SealOf(Hand.Right).Visible,
            "v7.1 R1 tap banks a full right-trigger charge. Only that hand's stored circle stays up, in that power",
            $"bank={c.ChargeBanked} R={c.BankedSecondsOf(Hand.Right):0.00} sealR={c.SealOf(Hand.Right).Visible} sealL={c.SealOf(Hand.Left).Visible} power={c.SelectedFor(Hand.Right)} casts+{c.CastsFired - casts}", "input");

        float clock = c.BankSecondsLeft;
        await Frames(30);
        float mid = c.BankSecondsLeft;
        await JoyBtn(JoyButtonE.RightShoulder, true);
        await Frames(20);
        float held = c.BankSecondsLeft;
        bool noRefresh = c.ChargeBanked && held < mid && mid < clock && c.BankedSecondsOf(Hand.Right) < Constants.SingleChargeCap - 0.05f;
        await JoyBtn(JoyButtonE.RightShoulder, false);
        await Frames(2);
        Check(noRefresh, "v7.1 Holding R1 on a store does not put time back on the 5s clock",
            $"clock={clock:0.00} mid={mid:0.00} held={held:0.00}", "input");
        c.AbortCast();
        ZeroPad();
        await Frames(2);

        casts = c.CastsFired;
        await HoldAxis(JoyAxisE.TriggerLeft, 40);
        await JoyBtn(JoyButtonE.RightShoulder, true);
        await Frames(2);
        await JoyBtn(JoyButtonE.RightShoulder, false);
        await Frames(4);
        bool partial = !c.ChargeBanked && !c.IsCharging && c.CastsFired == casts && !c.ChargeSeal.Visible && !c.SealOf(Hand.Left).Visible
                       && P.LastMessage.Contains("cancelled");
        await HoldAxis(JoyAxisE.TriggerLeft, 0);
        Check(partial, "v7.1 R1 on a short single clears it. It does not store, cast, or leave a ready circle",
            $"bank={c.ChargeBanked} charging={c.IsCharging} seal={c.ChargeSeal.Visible} hand={c.SealOf(Hand.Left).Visible} msg={P.LastMessage} casts+{c.CastsFired - casts}", "input");

        casts = c.CastsFired;
        ZeroPad();
        await Frames(4);
        P.Energy.DebugRefill();
        await HoldAxis(JoyAxisE.TriggerLeft, 200);
        int beforeCancels = P.ChargeCancels;
        await JoyBtn(JoyButtonE.RightShoulder, true);
        await Frames(2);
        await JoyBtn(JoyButtonE.Y, true);
        await Frames(4);
        bool chord = P.Embodied.Active && c.IsCharging && !c.ChargeBanked && c.CastsFired == casts && P.ChargeCancels == beforeCancels
                     && c.SelectedFor(Hand.Left) == Polarity.Electrostatic && c.SelectedFor(Hand.Right) == Polarity.Electrostatic;
        string chordDetail = $"while chord held emb={P.Embodied.Active} element={P.Embodied.Element} L={c.SelectedFor(Hand.Left)} charging={c.IsCharging} bank={c.ChargeBanked} sec={c.ChargeSecondsOf(Hand.Left):0.00} cancels+{P.ChargeCancels - beforeCancels}";
        await JoyBtn(JoyButtonE.Y, false);
        await JoyBtn(JoyButtonE.RightShoulder, false);
        if (P.Embodied.Active) P.EndEmbodied();
        await HoldAxis(JoyAxisE.TriggerLeft, 0);
        await Frames(4);
        Check(chord && c.CastsFired == casts,
            "v7.1 R1 then Triangle embodies and does not bank or cancel the live charge, and letting go afterwards does not ghost-cast",
            chordDetail + $" after release casts+{c.CastsFired - casts}", "input");

        // Recognition window: auxiliary released on the crossing frame is the still-held power, not a backwards solo.
        c.AbortCast();
        ReleaseAll();
        ZeroPad();
        await Frames(3);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        casts = c.CastsFired;
        int syncs = c.DualReleaseSyncs;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(40);
        Input.ActionPress(InputActions.HandRight);
        await Frames(9);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(14);
        bool credited = c.CastsFired == casts + 1 && c.LastSyncHeldPower == Polarity.Luminous && c.LastComboName == "Flash Step" && c.DualReleaseSyncs == syncs + 1;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        Check(credited && c.CastsFired == casts + 1,
            "v7.1 Releasing the auxiliary as it crosses the recognition window fires the hand that stays held, not the released power",
            $"name={c.LastComboName} held={c.LastSyncHeldPower} casts+{c.CastsFired - casts} note={c.LastCastNote}", "powers");

        casts = c.CastsFired;
        syncs = c.DualReleaseSyncs;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(40);
        Input.ActionPress(InputActions.HandRight);
        await Frames(3);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(6);
        bool tapSolo = c.CastsFired == casts + 1 && c.LastSyncHeldPower == Polarity.Electrostatic && c.LastComboName != "Flash Step" && c.DualReleaseSyncs == syncs;
        string tapDetail = $"name={c.LastComboName} held={c.LastSyncHeldPower} duals+{c.DualReleaseSyncs - syncs}";
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        Check(tapSolo, "v7.1 A real tap under the recognition window stays a solo of the released hand", tapDetail, "powers");

        c.AbortCast();
        ReleaseAll();
        await Frames(2);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        Input.ActionPress(InputActions.HandRight);
        await Frames(12);
        bool rightOnlyRing = c.ChargeSeal.Visible && !c.SecondaryChargeSeal.Visible
                             && c.ChargeSeal.ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Electrostatic))
                             && c.SealOf(Hand.Right).ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Electrostatic))
                             && !c.SealOf(Hand.Left).Visible;
        c.AbortCast();
        ReleaseAll();
        await Frames(3);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(12);
        bool leftOnlyRing = rightOnlyRing && c.ChargeSeal.Visible && !c.SecondaryChargeSeal.Visible
                            && c.ChargeSeal.ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Luminous))
                            && c.SealOf(Hand.Left).ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Luminous))
                            && !c.SealOf(Hand.Right).Visible;
        c.AbortCast();
        ReleaseAll();
        await Frames(3);
        Input.ActionPress(InputActions.HandRight);
        await Frames(8);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(8);
        bool rightFirst = leftOnlyRing && c.SecondaryChargeSeal.Visible
                          && c.ChargeSeal.ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Electrostatic))
                          && c.SecondaryChargeSeal.ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Luminous));
        c.AbortCast();
        ReleaseAll();
        await Frames(3);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(8);
        Input.ActionPress(InputActions.HandRight);
        await Frames(8);
        bool leftFirst = rightFirst && c.SecondaryChargeSeal.Visible
                         && c.ChargeSeal.ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Luminous))
                         && c.SecondaryChargeSeal.ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Electrostatic));
        c.AbortCast();
        ReleaseAll();
        await Frames(3);
        Check(leftFirst,
            "v7.1 A single hand's floor ring uses that hand's power. With both hands charging, the larger ring is the hand that started first",
            $"rightOnly={rightOnlyRing} leftOnly={leftOnlyRing} rightFirst={rightFirst} leftFirst={leftFirst}", "powers");

        // Embodiment: both hands show the embodied power. Dawnlight keeps light, heavy, and a normal dual.
        c.AbortCast();
        ReleaseAll();
        await Frames(2);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        await Tap(InputActions.Embodied);
        bool embVolt = P.Embodied.Active && P.Embodied.Element == Polarity.Electrostatic && c.EmbodimentLock == Polarity.Electrostatic
                       && c.SelectedFor(Hand.Left) == Polarity.Electrostatic && c.SelectedFor(Hand.Right) == Polarity.Electrostatic;
        casts = c.CastsFired;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(20);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        bool leftCastsVolt = embVolt && c.CastsFired == casts + 1 && c.LastComboName == "Arc flash" && c.LastSyncHeldPower == Polarity.Electrostatic;
        Input.ActionPress(InputActions.HandRight);
        await Frames(20);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool rightCastsVolt = leftCastsVolt && c.CastsFired == casts + 2 && c.LastComboName == "Arc flash" && c.LastSyncHeldPower == Polarity.Electrostatic;
        if (P.Embodied.Active) P.EndEmbodied();
        await Frames(2);
        bool restored = !P.Embodied.Active && c.EmbodimentLock == null && c.SelectedFor(Hand.Left) == Polarity.Luminous && c.SelectedFor(Hand.Right) == Polarity.Electrostatic;
        Check(leftCastsVolt && rightCastsVolt && restored,
            "v7.1 While embodied as Volt, the Dawnlight hand casts Volt, not a Dawnlight beam. Exit restores both selections",
            $"left={leftCastsVolt} right={rightCastsVolt} restored={restored} name={c.LastComboName}", "powers");

        c.SetHands(Polarity.Luminous, Polarity.Luminous);
        P.Energy.DebugRefill();
        await Tap(InputActions.Embodied);
        casts = c.CastsFired;
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(20);
        bool marked = c.AimPreviewVisible;
        string mark = c.AimPreviewMark;
        var preview = c.AimPreviewPoint;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(14);
        bool selfDual = P.Embodied.Element == Polarity.Luminous && c.CastsFired == casts + 1 && c.LastComboName == "Flash Step"
                        && c.LastSyncHeldPower == Polarity.Luminous;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        if (P.Embodied.Active) P.EndEmbodied();
        Check(selfDual, "v7.1 Dawnlight embodiment keeps a normal both-trigger dual. Light pool is Flash Step, not a light-only lock",
            $"name={c.LastComboName} marked={marked}/{mark} casts+{c.CastsFired - casts}", "powers");

        // Landing marker matches the teleport, and a wall stops the capsule before the far side.
        c.AbortCast();
        ReleaseAll();
        await Frames(2);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        await Place(new Vector3(0f, 0.05f, 8f), 0f, 6);
        var wall = MakeBox(new Vector3(0f, 1.2f, 2f), new Vector3(6f, 3f, 0.4f));
        await Frames(4);
        P.AimAt(new Vector3(0f, 1f, -6f));
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        bool previewOn = c.AimPreviewVisible && c.AimPreviewMark is "obstructed" or "invalid" or "valid" or "air";
        var shown = c.AimPreviewPoint;
        var hitY = c.LastEyeHit.Y;
        var from = P.GlobalPosition;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(14);
        bool same = c.LastComboName == "Aimed teleport" && (c.LastTeleportTo - shown).Length() < 0.75f
                    && c.LastTeleportTo.Z < from.Z - 0.8f && c.LastTeleportTo.Z > 2.15f
                    && shown.Y < hitY - 0.3f && shown.Y < 1.3f;
        Input.ActionRelease(InputActions.HandLeft);
        wall.QueueFree();
        await Frames(3);
        Check(previewOn && same,
            "v7.1 The aimed-teleport marker uses the same capsule landing as the cast, and a wall in the path stops it on the near side",
            $"mark={c.AimPreviewMark} shown={shown} to={c.LastTeleportTo} from={from} name={c.LastComboName} previewWas={preview}", "powers");

        ReleaseAll();
        ZeroPad();
        c.AbortCast();
        if (P.Embodied.Active) P.EndEmbodied();
        await Frames(3);
        c.ResetSets();
        P.PadCycleReversed = false;
        P.Energy.DebugRefill();
        casts = c.CastsFired;
        var left0 = c.SelectedFor(Hand.Left);
        var right0 = c.SelectedFor(Hand.Right);
        await JoyBtn(JoyButtonE.DpadLeft, true);
        await Frames(20);
        await JoyBtn(JoyButtonE.DpadLeft, false);
        await Frames(2);
        bool leftOnly = c.SelectedFor(Hand.Left) == Polarity.Luminous && c.SelectedFor(Hand.Right) == right0 && c.CastsFired == casts;
        await JoyBtn(JoyButtonE.DpadRight, true);
        await JoyBtn(JoyButtonE.DpadRight, false);
        await Frames(2);
        bool rightOnly = leftOnly && c.SelectedFor(Hand.Right) == Polarity.Thermal && c.SelectedFor(Hand.Left) == Polarity.Luminous;
        Input.ActionPress(InputActions.LeftHandMod);
        var lBeforeAlt = c.SelectedFor(Hand.Left);
        var rBeforeAlt = c.SelectedFor(Hand.Right);
        await JoyBtn(JoyButtonE.DpadRight, true);
        await JoyBtn(JoyButtonE.DpadRight, false);
        await Frames(2);
        Input.ActionRelease(InputActions.LeftHandMod);
        bool altIgnored = c.SelectedFor(Hand.Left) == lBeforeAlt && c.SelectedFor(Hand.Right) != rBeforeAlt;
        if (!P.InventoryOpen) P.ToggleInventory();
        await Frames(2);
        var lMenu = c.SelectedFor(Hand.Left);
        var rMenu = c.SelectedFor(Hand.Right);
        int spareMenu = P.Energy.SpareMagazines;
        await JoyBtn(JoyButtonE.DpadLeft, true);
        await JoyBtn(JoyButtonE.DpadLeft, false);
        await JoyBtn(JoyButtonE.DpadUp, true);
        await JoyBtn(JoyButtonE.DpadUp, false);
        await Frames(2);
        bool menuQuiet = P.InventoryOpen && c.SelectedFor(Hand.Left) == lMenu && c.SelectedFor(Hand.Right) == rMenu && P.Energy.SpareMagazines == spareMenu;
        if (P.InventoryOpen) P.ToggleInventory();
        await Frames(2);
        Check(rightOnly && altIgnored && menuQuiet && Remiris.UI.RemirisHud.HelpPad.Contains("D-pad left cycles the left hand"),
            "v7.1 D-pad left cycles only the left hand and D-pad right only the right hand. Hold does not repeat. Alt does not swap the hands. A menu eats both",
            $"start L={left0} R={right0} now L={c.SelectedFor(Hand.Left)} R={c.SelectedFor(Hand.Right)} alt={altIgnored} menu={menuQuiet}", "input");

        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        await Tap(InputActions.Embodied);
        var embEl = P.Embodied.Element;
        var lEmb = c.SelectedFor(Hand.Left);
        var rEmb = c.SelectedFor(Hand.Right);
        casts = c.CastsFired;
        await JoyBtn(JoyButtonE.DpadLeft, true);
        await JoyBtn(JoyButtonE.DpadLeft, false);
        await JoyBtn(JoyButtonE.DpadRight, true);
        await JoyBtn(JoyButtonE.DpadRight, false);
        await Frames(2);
        bool embLocked = P.Embodied.Active && P.Embodied.Element == embEl && c.EmbodimentLock == embEl
                         && c.SelectedFor(Hand.Left) == embEl && c.SelectedFor(Hand.Right) == embEl && c.CastsFired == casts;
        if (P.Embodied.Active) P.EndEmbodied();
        await Frames(2);
        Check(embLocked, "v7.1 D-pad cycling does not change hands or the embodied power, and it does not cast",
            $"locked={embLocked} element={embEl} hands stayed L={lEmb} R={rEmb}", "input");

        c.ResetSets();
        P.Energy.DebugRefill();
        c.AbortCast();
        int rocks = P.Rocks;
        int spare = P.Energy.SpareMagazines;
        casts = c.CastsFired;
        int banks = P.ChargeCancels;
        await JoyBtn(JoyButtonE.DpadUp, true);
        await Frames(15);
        await JoyBtn(JoyButtonE.DpadUp, false);
        await Frames(2);
        bool mag = P.Energy.SpareMagazines == spare && c.CastsFired == casts && P.ChargeCancels == banks && !c.ChargeBanked && P.Rocks == rocks
                   && P.LastMessage.Contains("No healing item");
        Input.ActionPress(InputActions.HandLeft);
        await Frames(8);
        spare = P.Energy.SpareMagazines;
        casts = c.CastsFired;
        await JoyBtn(JoyButtonE.DpadUp, true);
        await JoyBtn(JoyButtonE.DpadUp, false);
        await Frames(2);
        bool whileCharging = c.IsCharging && c.CastsFired == casts && P.Energy.SpareMagazines == spare && !c.ChargeBanked;
        c.AbortCast();
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        Check(mag && whileCharging && c.CastsFired == casts,
            "v7.4 D-pad up does not install a magazine, cast, bank, or pick up, including while a hand is charging",
            $"spare {spare} mag={P.Energy.MagazineCharge:0} msg={P.LastMessage} casts+{c.CastsFired - casts} rocks={P.Rocks}", "input");

        ReleaseAll();
        ZeroPad();
        c.AbortCast();
        if (P.Embodied.Active) P.EndEmbodied();
        await Frames(3);
        c.SetHands(Polarity.Electrostatic, Polarity.Luminous);
        P.Energy.DebugRefill();
        await JoyBtn(JoyButtonE.RightShoulder, true);
        await Frames(2);
        await JoyBtn(JoyButtonE.Y, true);
        await Frames(4);
        bool chordDawn = P.Embodied.Active && P.Embodied.Element == Polarity.Luminous && c.EmbodimentLock == Polarity.Luminous
                         && c.SelectedFor(Hand.Left) == Polarity.Luminous && c.SelectedFor(Hand.Right) == Polarity.Luminous
                         && P.HandSlotText(Hand.Left).Contains(Elements.Name(Polarity.Luminous))
                         && P.HandSlotText(Hand.Right).Contains(Elements.Name(Polarity.Luminous));
        await JoyBtn(JoyButtonE.Y, false);
        await JoyBtn(JoyButtonE.RightShoulder, false);
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(8);
        bool dawnColor = chordDawn && c.SealOf(Hand.Left).Visible && c.SealOf(Hand.Right).Visible
                         && c.SealOf(Hand.Left).ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Luminous))
                         && c.SealOf(Hand.Right).ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Luminous))
                         && c.ChargeSeal.ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Luminous))
                         && c.SecondaryChargeSeal.ShaderAxisColor.IsEqualApprox(PolarityVisuals.Color(Polarity.Luminous));
        await Frames(10);
        casts = c.CastsFired;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(14);
        bool holdForeign = dawnColor && c.LastComboName == "Flash Step" && c.LastSyncHeldPower == Polarity.Luminous && c.CastsFired == casts + 1;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(18);
        casts = c.CastsFired;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(14);
        bool holdDawn = holdForeign && c.LastComboName == "Flash Step" && c.LastSyncHeldPower == Polarity.Luminous && c.CastsFired == casts + 1;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        casts = c.CastsFired;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(14);
        bool heavyForeign = holdDawn && c.LastComboName == "Aimed teleport" && c.LastSyncHeldPower == Polarity.Luminous && c.LastSyncHeavy && c.CastsFired == casts + 1;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        c.EndHover();   // 12/10: an air teleport hovers as a toggle; come back down before the solo casts
        for (int i = 0; i < 180 && !P.IsOnFloor(); i++) await Frames(1);
        casts = c.CastsFired;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(20);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        bool soloForeign = heavyForeign && c.LastComboName == "Light beam" && c.LastSyncHeldPower == Polarity.Luminous && c.CastsFired == casts + 1;
        string soloDbg = $"soloName={c.LastComboName} held={c.LastSyncHeldPower} d={c.CastsFired - casts} emb={P.Embodied.Active} L={c.SelectedFor(Hand.Left)}";
        casts = c.CastsFired;
        Input.ActionPress(InputActions.HandRight);
        await Frames(100);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool heavySolo = soloForeign && c.LastComboName == "Charged beam" && c.LastSyncHeldPower == Polarity.Luminous && c.LastSyncHeavy && c.CastsFired == casts + 1;
        int castsAtEnd = c.CastsFired;
        if (P.Embodied.Active) P.EndEmbodied();
        await Frames(3);
        bool cleaned = heavySolo && !P.Embodied.Active && c.EmbodimentLock == null && c.CastsFired == castsAtEnd
                       && c.SelectedFor(Hand.Left) == Polarity.Electrostatic && c.SelectedFor(Hand.Right) == Polarity.Luminous;
        Check(cleaned,
            "v7.1 Mixed hands, Dawnlight on the right: both slots and circles show Dawnlight, light and heavy solos and duals stay Dawnlight, and exit restores the two selections",
            $"chord={chordDawn} color={dawnColor} holdForeign={holdForeign} holdDawn={holdDawn} heavy={heavyForeign} solo={soloForeign} heavySolo={heavySolo} clean={cleaned} name={c.LastComboName} note={c.LastCastNote} hover={c.Hovering} msg={P.LastMessage} {soloDbg}", "powers");

        ReleaseAll();
        c.AbortCast();
        if (P.Embodied.Active) P.EndEmbodied();
        await Frames(2);
        GameSettings.SetIndex("primary_hand", 1, save: false);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        await Tap(InputActions.Embodied);
        bool leftEntry = P.Embodied.Active && P.Embodied.Element == Polarity.Luminous
                         && c.SelectedFor(Hand.Left) == Polarity.Luminous && c.SelectedFor(Hand.Right) == Polarity.Luminous
                         && P.HandSlotText(Hand.Right).Contains(Elements.Name(Polarity.Luminous));
        casts = c.CastsFired;
        Input.ActionPress(InputActions.HandRight);
        await Frames(20);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool rightBeam = leftEntry && c.LastComboName == "Light beam" && c.LastSyncHeldPower == Polarity.Luminous && c.CastsFired == casts + 1;
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(20);
        casts = c.CastsFired;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(14);
        bool leftDual = rightBeam && c.LastComboName == "Flash Step" && c.LastSyncHeldPower == Polarity.Luminous && c.CastsFired == casts + 1;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        if (P.Embodied.Active) P.EndEmbodied();
        await Frames(3);
        GameSettings.SetIndex("primary_hand", 0, save: false);
        bool leftRestored = !P.Embodied.Active && c.SelectedFor(Hand.Left) == Polarity.Luminous && c.SelectedFor(Hand.Right) == Polarity.Electrostatic
                            && c.PrimaryHand == Hand.Right && c.CastsFired == casts + 1;
        Check(leftDual && leftRestored,
            "v7.1 Mixed hands, Dawnlight on the left: both hands show Dawnlight, the other hand's solo is the beam, the dual is Flash Step, and exit restores both selections",
            $"entry={leftEntry} beam={rightBeam} dual={leftDual} restored={leftRestored} name={c.LastComboName}", "powers");

        ReleaseAll();
        c.AbortCast();
        if (P.Embodied.Active) P.EndEmbodied();
        await Frames(2);
        await Place(new Vector3(0f, 0.05f, 40f), 0f, 6);
        P.AimAt(new Vector3(10f, 1.25f, 40f));
        await Frames(3);
        float adultEye = c.EyeOrigin().Y - P.GlobalPosition.Y;
        var far = c.LastEyeHit;
        bool headClear = adultEye > 1.3f && adultEye < 1.8f && far.DistanceTo(P.GlobalPosition) > 2f
                         && !(c.LastAimHitFloor && Flat(far - P.GlobalPosition).Length() < 0.5f);
        P.AimAt(new Vector3(4f, 0.02f, 40f));
        await Frames(3);
        bool realFloor = c.LastAimHitFloor && Flat(c.LastEyeHit - P.GlobalPosition).Length() > 1.2f;
        var cover = MakeBox(new Vector3(2.4f, 0.25f, 40f), new Vector3(0.3f, 0.5f, 4f));
        var plate = MakeBox(new Vector3(7f, 1.25f, 40f), new Vector3(0.3f, 0.7f, 2f));
        await Frames(4);
        P.AimAt(new Vector3(7f, 1.25f, 40f));
        await Frames(3);
        bool overCover = c.LastEyeHit.X > 5.5f && c.LastEye.Y > P.GlobalPosition.Y + 1.2f;
        cover.QueueFree(); plate.QueueFree();
        P.SetChildMode(true);
        await Frames(2);
        float childEye = c.EyeOrigin().Y - P.GlobalPosition.Y;
        P.SetChildMode(false);
        await Frames(2);
        Check(headClear && realFloor && overCover && childEye < adultEye - 0.25f && childEye > 0.6f,
            "v7.1 Aim starts at the head. The floor under the feet is not the target. A low cover does not block a head-height sight line. A child head is lower. A real floor ahead still counts",
            $"adult={adultEye:0.00} child={childEye:0.00} far={far} floorHit={c.LastEyeHit} over={overCover} realFloor={realFloor}", "powers");

        ReleaseAll();
        ZeroPad();
        c.AbortCast();
        if (P.Embodied.Active) P.EndEmbodied();
        if (P.Hud.Picker.IsOpen) P.Hud.Picker.Close();
        await Frames(2);
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        P.PadCycleReversed = false;
        P.Energy.DebugRefill();
        casts = c.CastsFired;
        int spareWheel = P.Energy.SpareMagazines;
        await JoyBtn(JoyButtonE.LeftShoulder, true);
        await Frames(2);
        int hover0 = P.Hud.Picker.Hovered;
        bool wheelOpen = P.Hud.Picker.IsOpen && hover0 < 0;
        await JoyBtn(JoyButtonE.DpadLeft, true);
        await JoyBtn(JoyButtonE.DpadLeft, false);
        await Frames(2);
        bool leftHand = wheelOpen && c.SelectedFor(Hand.Left) == Polarity.Luminous && c.SelectedFor(Hand.Right) == Polarity.Kinetic
                        && P.Hud.Picker.Hovered == hover0 && P.Hud.Picker.IsOpen && c.CastsFired == casts;
        await JoyBtn(JoyButtonE.DpadRight, true);
        await JoyBtn(JoyButtonE.DpadRight, false);
        await Frames(2);
        bool rightHand = leftHand && c.SelectedFor(Hand.Right) == Polarity.Thermal && c.SelectedFor(Hand.Left) == Polarity.Luminous
                         && P.Hud.Picker.Hovered == hover0 && c.CastsFired == casts;
        await JoyBtn(JoyButtonE.DpadUp, true);
        await JoyBtn(JoyButtonE.DpadUp, false);
        await Frames(2);
        bool noMag = rightHand && P.Energy.SpareMagazines == spareWheel && c.CastsFired == casts && P.Hud.Picker.IsOpen;
        P.Hud.Picker.Point(PolarityPicker.DirectionOf(Elements.WheelIndex(Polarity.Aqua)));
        await Frames(2);
        bool hoverApart = P.Hud.Picker.MarkedHover == Elements.WheelIndex(Polarity.Aqua)
                          && P.Hud.Picker.MarkedLeftSlot == Elements.WheelIndex(Polarity.Luminous)
                          && P.Hud.Picker.MarkedRightSlot == Elements.WheelIndex(Polarity.Thermal);
        await HoldAxis(JoyAxisE.TriggerRight, 3);
        await HoldAxis(JoyAxisE.TriggerRight, 0);
        await Frames(2);
        bool triggerRight = hoverApart && c.SelectedFor(Hand.Right) == Polarity.Aqua && c.SelectedFor(Hand.Left) == Polarity.Luminous
                            && c.CastsFired == casts && P.Hud.Picker.IsOpen;
        c.SetHands(Polarity.Luminous, Polarity.Luminous);
        await Frames(2);
        P.Hud.Picker.RefreshMarks();
        float sameGap = P.Hud.Picker.MarkedLeftAt.DistanceTo(P.Hud.Picker.MarkedRightAt);
        bool samePower = P.Hud.Picker.MarkedLeftSlot == P.Hud.Picker.MarkedRightSlot
                         && P.Hud.Picker.MarkedLeftSlot == Elements.WheelIndex(Polarity.Luminous)
                         && P.Hud.Picker.MarksShowBothWords && sameGap > 40f
                         && P.Hud.Picker.MarkedHover == Elements.WheelIndex(Polarity.Aqua);
        c.SetHands(Polarity.Luminous, Polarity.Gravitational);
        await Frames(2);
        P.Hud.Picker.RefreshMarks();
        bool mixedPower = P.Hud.Picker.MarkedLeftSlot == Elements.WheelIndex(Polarity.Luminous)
                          && P.Hud.Picker.MarkedRightSlot == Elements.WheelIndex(Polarity.Gravitational)
                          && P.Hud.Picker.MarkedLeftSlot != P.Hud.Picker.MarkedRightSlot
                          && P.Hud.Picker.MarksShowBothWords
                          && P.Hud.Picker.MarkedHover == Elements.WheelIndex(Polarity.Aqua);
        await JoyBtn(JoyButtonE.LeftShoulder, false);
        await Frames(3);
        bool closedQuiet = !P.Hud.Picker.IsOpen && c.CastsFired == casts && c.SelectedFor(Hand.Left) == Polarity.Luminous
                           && c.SelectedFor(Hand.Right) == Polarity.Gravitational;
        Check(noMag && triggerRight && samePower && mixedPower && closedQuiet
              && Remiris.UI.RemirisHud.HelpPad.Contains("including while that wheel is open"),
            "v7.1 With the power wheel open, D-pad left cycles the left hand and D-pad right the right hand. Hover stays put. Triggers still assign. Same-power badges stay apart",
            $"left={leftHand} right={rightHand} mag={noMag} hover={hoverApart} trigger={triggerRight} same={samePower} gap={sameGap:0.0} mixed={mixedPower} closed={closedQuiet}", "input");

        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        casts = c.CastsFired;
        await Tap(InputActions.Embodied);
        var embBefore = P.Embodied.Element;
        await JoyBtn(JoyButtonE.LeftShoulder, true);
        await Frames(2);
        await JoyBtn(JoyButtonE.DpadLeft, true);
        await JoyBtn(JoyButtonE.DpadLeft, false);
        await JoyBtn(JoyButtonE.DpadRight, true);
        await JoyBtn(JoyButtonE.DpadRight, false);
        await Frames(2);
        bool embRefused = P.Hud.Picker.IsOpen && P.Embodied.Active && P.Embodied.Element == embBefore
                          && c.SelectedFor(Hand.Left) == embBefore && c.SelectedFor(Hand.Right) == embBefore
                          && c.CastsFired == casts;
        P.Hud.Picker.Point(PolarityPicker.DirectionOf(Elements.WheelIndex(Polarity.Luminous)));
        await Frames(1);
        await HoldAxis(JoyAxisE.TriggerRight, 3);
        await HoldAxis(JoyAxisE.TriggerRight, 0);
        await Frames(2);
        bool embRetarget = embRefused && P.Embodied.Element == Polarity.Luminous
                           && c.SelectedFor(Hand.Left) == Polarity.Luminous && c.SelectedFor(Hand.Right) == Polarity.Luminous
                           && c.CastsFired == casts;
        await JoyBtn(JoyButtonE.LeftShoulder, false);
        await Frames(3);
        if (P.Embodied.Active) P.EndEmbodied();
        await Frames(2);
        bool embRestored = !P.Embodied.Active && c.SelectedFor(Hand.Left) == Polarity.Luminous
                           && c.SelectedFor(Hand.Right) == Polarity.Electrostatic && c.CastsFired == casts;
        Check(embRetarget && embRestored,
            "v7.1 The open wheel does not put a foreign power on one hand while embodied. A trigger pick retargets both hands, and exit restores the pair",
            $"refused={embRefused} retarget={embRetarget} restored={embRestored} element={P.Embodied.Element}", "powers");

        int jumps = P.Movement.JumpCount;
        float feetY = P.GlobalPosition.Y;
        if (P.PauseOpen) P.PauseUi.Close();
        P.PauseUi.Open();
        await Frames(2);
        P.PauseUi.QuitToTitle.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        int quits = P.PauseUi.DesktopQuits;
        await JoyBtn(JoyButtonE.A, true);
        await Frames(2);
        await JoyBtn(JoyButtonE.A, false);
        await Frames(2);
        bool stayOnce = P.PauseUi.IsOpen && !P.PauseUi.ConfirmOpen && P.PauseUi.DesktopQuits == quits;
        await JoyBtn(JoyButtonE.B, true);
        await Frames(2);
        await JoyBtn(JoyButtonE.B, false);
        await Frames(4);
        bool pauseBack = !P.PauseOpen && P.Movement.JumpCount == jumps && P.GlobalPosition.Y < feetY + 0.35f;
        if (!P.SettingsOpen) P.ToggleSettings();
        await Frames(2);
        bool hint = P.SettingsOpen && Remiris.UI.SettingsMenu.PadHint.Contains("Cross / A confirms")
                    && Remiris.UI.SettingsMenu.PadHint.Contains("Circle / B / Esc back");
        await JoyBtn(JoyButtonE.A, true);
        await Frames(2);
        await JoyBtn(JoyButtonE.A, false);
        await Frames(2);
        bool confirmStays = P.SettingsOpen && P.Movement.JumpCount == jumps;
        await JoyBtn(JoyButtonE.B, true);
        await Frames(2);
        await JoyBtn(JoyButtonE.B, false);
        await Frames(4);
        bool settingsBack = !P.SettingsOpen && P.Movement.JumpCount == jumps && P.GlobalPosition.Y < feetY + 0.35f;
        await JoyBtn(JoyButtonE.A, true);
        await Frames(3);
        await JoyBtn(JoyButtonE.A, false);
        await Frames(8);
        bool stillJumps = P.Movement.JumpCount == jumps + 1;
        await Place(new Vector3(P.GlobalPosition.X, 0.05f, P.GlobalPosition.Z), P.Rotation.Y, 4);
        GameSettings.ResetDefaults();
        Check(stayOnce && pauseBack && hint && confirmStays && settingsBack && stillJumps
              && PadMap.MenuConfirm == JoyButtonE.A && PadMap.MenuBack == JoyButtonE.B && PadMap.MenuConfirm != JoyButtonE.X,
            "v7.1 Menus: Cross / A confirms and Circle / B backs out. Closing does not jump. Cross still jumps outside a menu, and it is not Xbox X",
            $"stay={stayOnce} pause={pauseBack} hint={hint} confirmStays={confirmStays} settings={settingsBack} jump={stillJumps} y={P.GlobalPosition.Y:0.00}", "input");

        bool linesOff = !DebugSettings.SightLines;
        P.DebugUi.SetSightLines(true);
        await Frames(2);
        var lines = P.GetNode<Remiris.Debugging.SightLines>("SightLines");
        bool linesOn = DebugSettings.SightLines && lines.Visible;
        await Place(new Vector3(14f, 0.05f, -6f), 1.15f, 6);
        P.AimAt(new Vector3(14f, 1.3f, 6f));
        P.DebugUi.SetSightLines(true);
        await Frames(3);
        Vector3 DrawnEye() => lines.GlobalTransform * lines.EyeStartLocal;
        var standEye = c.EyeOrigin();
        var drawn = DrawnEye();
        bool atHead = drawn.DistanceTo(standEye) < 0.2f && drawn.DistanceTo(c.LastEye) < 0.2f
                      && lines.EyeStartLocal.DistanceTo(lines.EyeStartWorld) > 2f
                      && lines.EyeEndWorld.DistanceTo(c.LastEyeHit) < 0.05f
                      && lines.ReticleStartWorld.DistanceTo(P.Cam.Camera.GlobalPosition) < 0.05f;
        await Place(new Vector3(-9f, 0.05f, 22f), -0.8f, 6);
        P.AimAt(new Vector3(-2f, 1.2f, 22f));
        P.DebugUi.SetSightLines(true);
        await Frames(3);
        var turned = DrawnEye();
        bool followed = turned.DistanceTo(c.EyeOrigin()) < 0.2f && turned.DistanceTo(Vector3.Zero) > 5f
                        && lines.EyeStartLocal.DistanceTo(lines.EyeStartWorld) > 2f;
        float standY = c.EyeOrigin().Y;
        P.DebugCrouch(true);
        await Frames(8);
        var crouched = DrawnEye();
        bool lower = P.Movement.IsCrouching && crouched.Y < standY - 0.25f && crouched.DistanceTo(c.EyeOrigin()) < 0.25f;
        P.DebugCrouch(false);
        await Frames(4);
        c.SetHands(Polarity.Luminous, Polarity.Luminous);
        P.Energy.DebugRefill();
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        bool feetLine = lines.DrewLanding && lines.LandingStartWorld.DistanceTo(P.GlobalPosition) < 0.4f
                        && lines.LandingStartWorld.DistanceTo(c.EyeOrigin()) > 0.6f
                        && DrawnEye().DistanceTo(c.EyeOrigin()) < 0.25f;
        c.AbortCast();
        ReleaseAll();
        P.DebugUi.SetSightLines(false);
        await Frames(1);
        Check(linesOff && linesOn && !DebugSettings.SightLines && !lines.Visible && atHead && followed && lower && feetLine,
            "v7.1 F2 sight lines default off. The head line stays on the eye after a move, a turn, and a crouch. The landing line stays at the feet",
            $"off={linesOff} on={linesOn} head={atHead} followed={followed} crouch={lower} feet={feetLine} eye={c.EyeOrigin()} drawn={DrawnEye()} local={lines.EyeStartLocal}", "debug");

        ZeroPad();
        ReleaseAll();
        if (P.Embodied.Active) P.EndEmbodied();
        c.AbortCast();
        LiveTuning.ResetToDefaults("reset");
        await Frames(2);
    }

    static Polarity SelectedPower(PolarityCaster c, Hand h) => c.SelectedFor(h);

    async Task HoldAxis(JoyAxisE axis, int frames)
    {
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = axis, AxisValue = frames > 0 ? 1f : 0f, Device = 0 });
        if (frames > 0) await Frames(frames);
    }

    void ZeroPad()
    {
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxisE.TriggerLeft, AxisValue = 0f, Device = 0 });
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = JoyAxisE.TriggerRight, AxisValue = 0f, Device = 0 });
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = JoyButtonE.RightShoulder, Pressed = false, Device = 0 });
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = JoyButtonE.Y, Pressed = false, Device = 0 });
    }
}
