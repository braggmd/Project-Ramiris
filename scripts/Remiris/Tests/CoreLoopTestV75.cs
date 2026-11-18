using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Characters;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Field;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75TwoHand()
    {
        ReleaseAll();
        if (P.Embodied.Active) P.Embodied.Deactivate();
        var c = P.Caster;
        var inv = P.Inventory;
        if (inv.TwoHandedEquipped) inv.TwoHand(inv.TwoHandFrom ?? EquipSlot.LeftHand);
        if (inv.LeftHand != null) inv.Unequip(EquipSlot.LeftHand);
        if (inv.RightHand != null) inv.Unequip(EquipSlot.RightHand);
        DebugSettings.UnlimitedPowers = true;
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 1f);
        await JoyButton(Godot.JoyButton.X, true);
        await Frames(2);
        bool entered = c.TwinCastActive && c.TwinCastHand == Hand.Left && c.TwinCastPower == Polarity.Thermal
                       && c.SelectedFor(Hand.Left) == Polarity.Thermal && c.SelectedFor(Hand.Right) == Polarity.Kinetic
                       && P.Hud.HandsLine.Contains("TC");
        await JoyButton(Godot.JoyButton.X, false);
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 0f);
        await Frames(3);
        await JoyAxis(Godot.JoyAxis.TriggerRight, 1f);
        await JoyButton(Godot.JoyButton.X, true);
        await Frames(2);
        bool switched = c.TwinCastActive && c.TwinCastPower == Polarity.Kinetic && c.SelectedFor(Hand.Right) == Polarity.Kinetic
                        && c.SelectedFor(Hand.Left) == Polarity.Thermal;
        await JoyButton(Godot.JoyButton.X, false);
        await JoyAxis(Godot.JoyAxis.TriggerRight, 0f);
        await Frames(2);
        await JoyAxis(Godot.JoyAxis.TriggerRight, 1f);
        await JoyButton(Godot.JoyButton.X, true);
        await Frames(2);
        bool undone = !c.TwinCastActive && c.SelectedFor(Hand.Left) == Polarity.Thermal && c.SelectedFor(Hand.Right) == Polarity.Kinetic;
        await JoyButton(Godot.JoyButton.X, false);
        await JoyAxis(Godot.JoyAxis.TriggerRight, 0f);
        ReleaseAll();
        Check(entered && switched && undone,
            "v7.5 Twin-Cast keeps the other slot, the other hand's chord switches it, and the same chord leaves it",
            $"enter={entered} switch={switched} undo={undone} hud={P.Hud.HandsLine.Replace("\n", " / ")}", "input");

        c.SetHands(Polarity.Luminous, Polarity.Resonant);
        c.TogglePowerDual(Hand.Left);
        bool dawn = c.TwinCastActive && c.CastPower(Hand.Left) == Polarity.Luminous && c.SelectedFor(Hand.Right) == Polarity.Resonant;
        c.EndPowerDual();
        c.TogglePowerDual(Hand.Right);
        bool thrum = c.TwinCastActive && c.CastPower(Hand.Right) == Polarity.Resonant;
        c.EndPowerDual();
        c.SetHands(Polarity.Gravitational, Polarity.Thermal);
        c.TogglePowerDual(Hand.Left);
        bool draw = c.TwinCastActive && c.TwinCastPower == Polarity.Gravitational;
        c.EndPowerDual();
        Check(dawn && thrum && draw,
            "v7.5 Dawn Light, Thrum, and Draw can Twin-Cast",
            $"dawn={dawn} thrum={thrum} draw={draw}", "powers");

        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Q, PhysicalKeycode = Key.Q, Pressed = true });
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(3);
        Input.ActionRelease(InputActions.HandLeft);
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Q, PhysicalKeycode = Key.Q, Pressed = false });
        await Frames(3);
        bool key = c.TwinCastActive && c.TwinCastPower == Polarity.Gravitational;
        c.EndPowerDual();
        ReleaseAll();
        int dodges = P.Movement.Dodges;
        await Tap(InputActions.Dodge, 2);
        await Frames(8);
        bool dodge = P.Movement.Dodges == dodges + 1;
        Check(key && dodge,
            "v7.5 Keyboard Q plus the left mouse button Twin-Casts, and a Q tap still dodges",
            $"key={key} dodge={dodge}", "input");

        inv.LoadDefault();
        await Frames(2);
        var cleaver = inv.LeftHand;
        var rightItem = inv.RightHand;
        await JoyButton(Godot.JoyButton.DpadDown, true);
        await Frames(2);
        await JoyButton(Godot.JoyButton.LeftShoulder, true);
        await Frames(3);
        bool downNo = cleaver != null && !inv.TwoHandedEquipped && inv.LeftHand == cleaver;
        await JoyButton(Godot.JoyButton.LeftShoulder, false);
        await JoyButton(Godot.JoyButton.DpadDown, false);
        await Frames(2);
        await JoyButton(Godot.JoyButton.B, true);
        await Frames(2);
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 1f);
        await Frames(3);
        bool circleNo = !inv.TwoHandedEquipped;
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 0f);
        await JoyButton(Godot.JoyButton.B, false);
        for (int i = 0; i < 90 && P.Combat.Phase != CombatPhase.Idle; i++) await Frames(1);
        int swings = P.Combat.SwingsStarted;
        float stam = P.Stamina.Current;
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 1f);
        await Frames(2);
        await JoyButton(Godot.JoyButton.X, true);
        await Frames(2);
        bool tight = inv.TwoHandedEquipped && inv.LeftHand == cleaver && inv.RightHand == cleaver && P.Combat.Grip == Grip.Tight
                     && P.Stamina.Current >= stam - 1f;
        await JoyButton(Godot.JoyButton.X, false);
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 0f);
        await Frames(3);
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 1f);
        await JoyButton(Godot.JoyButton.X, true);
        await Frames(2);
        bool loose = !inv.TwoHandedEquipped && inv.LeftHand == cleaver && (rightItem == null || inv.RightHand == rightItem || inv.Stashed == null);
        await JoyButton(Godot.JoyButton.X, false);
        await JoyAxis(Godot.JoyAxis.TriggerLeft, 0f);
        ReleaseAll();
        Check(downNo && circleNo && tight && loose,
            "v7.5 Down plus L1 and Circle plus a trigger do not two-hand. Trigger plus Square does, and again restores the grip",
            $"down={downNo} circle={circleNo} tight={tight} loose={loose} L={inv.LeftHand?.Def.Id} R={inv.RightHand?.Def.Id}", "input");

        for (int i = 0; i < 90 && P.Combat.Phase != CombatPhase.Idle; i++) await Frames(1);
        if (inv.TwoHandedEquipped) inv.TwoHand(inv.TwoHandFrom ?? EquipSlot.LeftHand);
        cleaver = inv.LeftHand;
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Q, PhysicalKeycode = Key.Q, Pressed = true });
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(3);
        bool keyTight = inv.TwoHandedEquipped && inv.LeftHand == cleaver && inv.RightHand == cleaver && P.Combat.Grip == Grip.Tight;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Q, PhysicalKeycode = Key.Q, Pressed = false });
        await Frames(3);
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Q, PhysicalKeycode = Key.Q, Pressed = true });
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(3);
        bool keyLoose = !inv.TwoHandedEquipped && inv.LeftHand == cleaver;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Q, PhysicalKeycode = Key.Q, Pressed = false });
        ReleaseAll();
        Check(keyTight && keyLoose,
            "v7.5 Keyboard Q plus the left mouse button two-hands a weapon, and the same chord restores the grip",
            $"tight={keyTight} loose={keyLoose} L={inv.LeftHand?.Def.Id} R={inv.RightHand?.Def.Id}", "input");

        if (inv.LeftHand != null) inv.Unequip(EquipSlot.LeftHand);
        if (inv.RightHand != null) inv.Unequip(EquipSlot.RightHand);
        c.AbortCast();
        ReleaseAll();
        c.SetHands(Polarity.Thermal, Polarity.Thermal);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.SingleChargeCap * 0.4f * 60f));
        Input.ActionPress(InputActions.Stealth);
        await Frames(2);
        Input.ActionRelease(InputActions.Stealth);
        await Frames(4);
        bool cancelLow = !c.ChargeBanked && c.BankedSecondsOf(Hand.Left) < 0.02f;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        c.AbortCast();
        Input.ActionPress(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.SingleChargeCap * 0.65f * 60f));
        Input.ActionPress(InputActions.Stealth);
        await Frames(2);
        Input.ActionRelease(InputActions.Stealth);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(2);
        float stored = c.BankedSecondsOf(Hand.Left);
        await Frames(Mathf.CeilToInt(2f * 60f));
        float atTwo = c.BankedSecondsOf(Hand.Left);
        await Frames(Mathf.CeilToInt(1.6f * 60f));
        bool curve = cancelLow && c.ChargeBanked == false && stored > Constants.SingleChargeCap * 0.55f
                     && atTwo < stored * 0.82f && atTwo > stored * 0.68f && c.BankedSecondsOf(Hand.Left) < 0.05f;
        Check(curve,
            "v7.5 R1 cancels at 40% and stores at 60%. The store is about 75% after 2 s and empty at about 3.5 s",
            $"cancel={cancelLow} stored={stored:0.00} at2={atTwo:0.00} end={c.BankedSecondsOf(Hand.Left):0.00}", "powers");

        c.AbortCast();
        ReleaseAll();
        c.DebugPresentCharge(Constants.SingleChargeCap * 0.7f, 0f, dual: false);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(1);
        Input.ActionPress(InputActions.Stealth);
        await Frames(1);
        Input.ActionRelease(InputActions.Stealth);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(1f * 60f));
        float left = c.BankedSecondsOf(Hand.Left);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(2);
        bool resumed = !c.ChargeBanked && c.ChargeSecondsOf(Hand.Left) > left - 0.15f && c.ChargeSecondsOf(Hand.Left) < Constants.SingleChargeCap;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        Check(resumed,
            "v7.5 Pressing the stored hand again resumes the charge that is left",
            $"left={left:0.00} now={c.ChargeSecondsOf(Hand.Left):0.00}", "powers");

        DebugSettings.GodMode = false;
        P.Health.GodMode = false;
        if (P.Health.Current < 40f) P.Health.SetCurrent(80f);
        var before = P.Health.Current;
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        c.DebugPresentCharge(Constants.DualChargeCap, Constants.DualChargeCap, dual: true);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(4);
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.ComboReleaseWindow * 60f) + 8);
        float selfDrop = before - P.Health.Current;
        bool combo = c.ComboReleases > 0 && selfDrop > 0.5f && selfDrop < 12f;
        P.Health.SetCurrent(before);
        ReleaseAll();
        Check(combo,
            "v7.5 Releasing both triggers inside the combined window fires the combo and the caster takes a reduced self-hit",
            $"releases={c.ComboReleases} drop={selfDrop:0.00} name={c.LastComboName}", "powers");

        c.AbortCast();
        ReleaseAll();
        P.Energy.DebugRefill();
        c.SetHands(Polarity.Thermal, Polarity.Kinetic);
        var savedL = c.SelectedFor(Hand.Left);
        var savedR = c.SelectedFor(Hand.Right);
        bool emb = P.Embodied.TryActivate(P.Energy, Polarity.Aqua);
        await Frames(3);
        bool during = emb && P.Embodied.Active && c.TwinCastActive && c.CastPower(Hand.Left) == Polarity.Aqua && c.CastPower(Hand.Right) == Polarity.Aqua;
        P.Embodied.Deactivate();
        await Frames(3);
        bool back = !P.Embodied.Active && !c.TwinCastActive && c.SelectedFor(Hand.Left) == savedL && c.SelectedFor(Hand.Right) == savedR;
        Check(during && back,
            "v7.5 Embodiment turns Twin-Cast on for that power and puts the previous hands back when it ends",
            $"during={during} back={back} L={c.SelectedFor(Hand.Left)} R={c.SelectedFor(Hand.Right)}", "powers");

        bool f5Named = InputActions.AiDebugView == "AiDebugView" && InputMap.HasAction(InputActions.AiDebugView)
                       && InputMap.ActionGetEvents(InputActions.AiDebugView).OfType<InputEventKey>().Any(k => k.PhysicalKeycode == Key.F5);
        Check(f5Named,
            "v7.5 The AI debug view is bound to F5",
            InputActions.AiDebugView, "debug");

        P.Health.SetResistance(DamageKind.Fire, 0f);
        float ignored = P.Health.Damage(20f, P, DamageKind.Fire);
        P.Health.SetResistance(DamageKind.Fire, 1f);
        bool immune = ignored == 0f;
        Check(immune && LiveTuning.Has("cast.store_threshold") && LiveTuning.Has("cast.combo_release_window") && LiveTuning.Has("thrum.tc_ram"),
            "v7.5 Resistance of 0 ignores that damage type, and the new rows are in the tuning list",
            $"ignored={ignored:0.00}", "debug");

        DebugSettings.UnlimitedPowers = false;
        c.AbortCast();
        ReleaseAll();
    }

    async Task V75Hygiene()
    {
        bool hidden = LiveTuning.Meta("power.energy_regen").Hidden && !LiveTuning.All.Any(e => e.Key == "power.energy_regen")
                      && LiveTuning.Has("ramiris.regen_percent");
        P.Energy.DebugRestoreHeld(P.Energy.MaxEnergy * 0.4f, P.Energy.MagazineCharge, P.Energy.SpareMagazines);
        LiveTuning.Set("ramiris.regen_percent", 0f, "menu");
        LiveTuning.Set("power.energy_regen", 30f, "menu");
        float dead0 = P.Energy.Energy;
        await Frames(30);
        float dead1 = P.Energy.Energy;
        LiveTuning.Reset("power.energy_regen", "menu");
        LiveTuning.Set("ramiris.regen_percent", 20f, "menu");
        float on0 = P.Energy.Energy;
        await Frames(30);
        float on1 = P.Energy.Energy;
        LiveTuning.Reset("ramiris.regen_percent", "menu");
        bool regen = hidden && dead1 <= dead0 + 0.2f && on1 > on0 + 1f;

        P.DebugCrouch(true);
        await Frames(4);
        LiveTuning.Set("stealth.crouch_visibility", 0.2f, "menu");
        LiveTuning.Set("stealth.prone_visibility", 0.1f, "menu");
        await Frames(2);
        bool crouchVis = P.Movement.IsCrouching && Near(((IStealthTarget)P).Visibility, 0.2f, 0.001f);
        Input.ActionPress(InputActions.Duck);
        await Frames((int)(Constants.ProneHold * 60) + 6);
        bool proneVis = P.Movement.IsProne && Near(((IStealthTarget)P).Visibility, 0.1f, 0.001f);
        Input.ActionRelease(InputActions.Duck);
        P.DebugCrouch(false);
        LiveTuning.Reset("stealth.crouch_visibility", "menu");
        LiveTuning.Reset("stealth.prone_visibility", "menu");
        await Frames(4);
        Check(regen && crouchVis && proneVis,
            "The dead Energy regen slider stays hidden. Live regen follows ramiris.regen_percent. Crouch and prone visibility sliders still apply",
            $"hidden={hidden} dead {dead0:0.0}->{dead1:0.0} live {on0:0.0}->{on1:0.0} crouch={crouchVis} prone={proneVis}", "debug");
    }
}
