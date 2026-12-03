using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v6.2.10 — HUD scale, display preview, F2/F3 layout, sustained syncs, pad chords, menu isolation, quit session.</summary>
public partial class CoreLoopTest
{
    async Task V6210Tests()
    {
        await V6210HudAndMenus();
        await V6210Display();
        await V6210Sustain();
        await V6210Pad();
        await V6210Isolation();
        await V6210Quit();
        await V6211Fixes();
        await V70FocusTests();
        await V71PlaytestTests();
        await V72Tests();
    }

    async Task V6210HudAndMenus()
    {
        float s720 = RemirisHud.ScaleFor(new Vector2(1280, 720));
        float s1080 = RemirisHud.ScaleFor(new Vector2(1920, 1080));
        float s4k = RemirisHud.ScaleFor(new Vector2(3840, 2160));
        float sShort = RemirisHud.ScaleFor(new Vector2(1024, 576));
        float sNarrow = RemirisHud.ScaleFor(new Vector2(1100, 900));
        bool scale = s1080 > s720 && s4k <= Constants.HudScaleMax + 0.001f && sShort < 1f && sShort >= Constants.HudScaleMin - 0.001f
                     && sNarrow * 780f <= 1100f * 0.93f;
        await Frames(2);
        var liveVp = GetViewport().GetVisibleRect().Size;
        float liveFloor = RemirisHud.IsSplitLayout(liveVp) ? Constants.HudSplitScaleFloor : Constants.HudScaleMin;
        bool live = P.Hud.HudScale >= liveFloor - 0.001f && P.Hud.HudScale <= Constants.HudScaleMax;
        InputDevice.Reset();
        InputDevice.Force = InputDevice.Kind.Keyboard;
        await Frames(1);
        bool kb = P.HelpVisible && RemirisHud.HelpFor(InputDevice.Kind.Keyboard).Contains("Tab inventory") && RemirisHud.Help.Contains("F Embodied");
        InputDevice.Force = InputDevice.Kind.PlayStation;
        await Frames(1);
        bool ps = RemirisHud.Help.Contains("L1 + Triangle") && RemirisHud.Help.Contains("R1 + Triangle") && !RemirisHud.Help.Contains("D-pad right Embodied");
        InputDevice.Force = InputDevice.Kind.Xbox;
        await Frames(1);
        bool xb = RemirisHud.Help.Contains("LB + Y") && RemirisHud.Help.Contains("RB + Y");
        InputDevice.Force = null;
        int sw0 = InputDevice.Switches;
        InputDevice.Note(new InputEventKey { Pressed = true, PhysicalKeycode = Key.W });
        InputDevice.Note(new InputEventJoypadButton { Pressed = true, ButtonIndex = Godot.JoyButton.A, Device = 0 });
        int afterButton = InputDevice.Switches;
        InputDevice.Note(new InputEventMouseMotion { Relative = new Vector2(40, 0) });
        bool quiet = InputDevice.Current == InputDevice.Kind.Generic && InputDevice.Switches == afterButton;
        InputDevice.Tick(Constants.InputDeviceQuiet + 0.05f);
        InputDevice.Note(new InputEventMouseMotion { Relative = new Vector2(40, 0) });
        bool later = InputDevice.Current == InputDevice.Kind.Keyboard && InputDevice.Switches == afterButton + 1;
        InputDevice.Reset();
        Check(scale && live && kb && ps && xb && afterButton == sw0 + 1 && quiet && later,
            "v6.2.10 HUD scale follows height and shrinks on a narrow frame; prompts follow keyboard / Xbox / PlayStation and ignore mouse-look noise right after a pad button",
            $"720={s720:0.00} 1080={s1080:0.00} 4k={s4k:0.00} short={sShort:0.00} narrow={sNarrow:0.00} live={P.Hud.HudScale:0.00} quiet={quiet} later={later}", "hud");

        P.ToggleDebugMenu(); await Frames(2);
        var f2 = P.DebugUi.GetChildren().OfType<PanelContainer>().FirstOrDefault();
        bool f2box = f2 != null && Near(f2.AnchorLeft, DebugMenu.RegionLeft, 0.001f) && Near(f2.AnchorRight, DebugMenu.RegionRight, 0.001f)
                     && f2.AnchorTop > 0.05f && f2.AnchorBottom < 0.75f && f2.AnchorRight < 0.9f;
        P.ToggleTuningPowers(); await Frames(2);
        var f3 = P.TuningUi.GetNodeOrNull<PanelContainer>("TuningPanelRoot");
        bool closedF2 = !P.DebugMenuOpen && P.TuningOpen && P.TuningUi.PowersMode;
        bool f3box = f3 != null && Near(f3.AnchorLeft, TuningPanel.RegionLeft, 0.002f) && Near(f3.AnchorRight, TuningPanel.RegionRight, 0.002f)
                     && Near(f3.AnchorTop, TuningPanel.RegionTop, 0.002f) && Near(f3.AnchorBottom, TuningPanel.RegionBottom, 0.002f)
                     && f3.AnchorRight < 1f && f3.AnchorBottom < 1f;
        P.ToggleDebugMenu(); await Frames(2);
        bool f2closesF3 = P.DebugMenuOpen && !P.TuningOpen;
        if (P.DebugMenuOpen) P.ToggleDebugMenu();
        await Frames(1);
        Check(f2box && closedF2 && f3box && f2closesF3,
            "v6.2.10 F2 sits in the upper middle-right and F3 fills the marked tuning region; opening either closes the other",
            $"f2={f2box} f3open={closedF2} f3box={f3box} f2 closes f3={f2closesF3}", "debug");
    }

    Task V6210Display()
    {
        GameOptions.MonitorOverride = new Vector2I(1920, 1080);
        GameOptions.ResolutionAuto = true; GameOptions.WindowMode = 1;
        var autoFull = GameOptions.TargetSize();
        GameOptions.WindowMode = 0;
        var autoWin = GameOptions.TargetSize();
        GameOptions.ResolutionAuto = false; GameOptions.Resolution = 3; GameOptions.WindowMode = 2; // 2560x1440 on a 1080p monitor
        int fb0 = GameOptions.DisplayFallbacks;
        var fallback = GameOptions.TargetSize();
        var fallbackAgain = GameOptions.TargetSize();
        bool readQuiet = fallback == new Vector2I(1920, 1080) && fallbackAgain == fallback && GameOptions.DisplayFallbacks == fb0;
        GameOptions.Apply(GetTree());
        bool appliedOnce = GameOptions.DisplayFallbacks == fb0 + 1;
        GameOptions.TargetSize();
        bool fell = readQuiet && appliedOnce && GameOptions.DisplayFallbacks == fb0 + 1;
        GameOptions.MonitorOverride = new Vector2I(0, 0);
        var dead = GameOptions.ActiveMonitor();
        GameOptions.MonitorOverride = null;
        GameOptions.ResolutionAuto = true; GameOptions.WindowMode = 1; GameOptions.Resolution = 1;

        var cfg = new ConfigFile();
        GameOptions.CommitDisplay(save: false);
        int mode0 = GameOptions.CommittedWindowMode; bool auto0 = GameOptions.CommittedResolutionAuto;
        DisplayPreview.ResetCounts();
        DisplayPreview.Begin(0, false, 0); // windowed 1280x720, not saved yet
        bool previewing = DisplayPreview.Active && GameOptions.WindowMode == 0 && !GameOptions.ResolutionAuto && GameOptions.CommittedWindowMode == mode0;
        var mid = new ConfigFile(); GameOptions.Write(mid);
        bool unsaved = mid.GetValue("options", "window_mode").AsInt32() == mode0 && mid.GetValue("options", "resolution_auto").AsBool() == auto0;
        DisplayPreview.Confirm();
        var saved = new ConfigFile(); GameOptions.Write(saved);
        bool kept = !DisplayPreview.Active && saved.GetValue("options", "window_mode").AsInt32() == 0 && saved.GetValue("options", "resolution_auto").AsBool() == false
                    && DisplayPreview.Confirms == 1;
        DisplayPreview.Begin(1, true, 1);
        DisplayPreview.Remaining = 0.01f;
        DisplayPreview.Tick(0.05f);
        bool reverted = !DisplayPreview.Active && GameOptions.WindowMode == 0 && !GameOptions.ResolutionAuto && DisplayPreview.Reverts >= 1;
        GameOptions.ResetDefaults(); GameSettings.Save();
        Check(autoFull == new Vector2I(1920, 1080) && autoWin.X <= 1920 && autoWin.Y <= 1080 && fell && dead == new Vector2I(1280, 720)
              && previewing && unsaved && kept && reverted,
            "v6.2.11 Display: Auto uses the current monitor, an unsupported size falls back and counts once on apply (not on every read), a dead monitor report is 1280×720, and a preview reverts unless confirmed (only the confirm is what would be saved)",
            $"autoFull={autoFull} autoWin={autoWin} fallback={fallback} dead={dead} preview={previewing} unsaved={unsaved} kept={kept} reverted={reverted}", "debug");
        _ = cfg;
        return Task.CompletedTask;
    }

    async Task V6210Sustain()
    {
        DebugSettings.UnlimitedPowers = true;
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        var c = P.Caster;
        await Place(new Vector3(0f, 0.05f, 24f), 0f, 6);
        P.AimAt(new Vector3(0f, 0.6f, 16f)); await Frames(2);
        c.SetHands(Polarity.Thermal, Polarity.Aqua);
        int casts0 = c.CastsFired;
        int pending0 = c.PendingCasts;
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
        await Frames(30);
        bool noChannel = !c.DualChannelActive && (c.LastAquaField == null || !GodotObject.IsInstanceValid(c.LastAquaField)) && c.CastsFired == casts0;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 4);
        bool pyreBall = c.PendingCasts == pending0 && c.LastComboName == "Range heat" && c.LastSyncHeldPower == Polarity.Thermal
                        && c.CastsFired == casts0 + 1 && !c.LastMessage.Contains("Steam");
        Input.ActionRelease(InputActions.HandLeft); await Frames(8);
        bool clear = !c.IsCharging && c.CastsFired == casts0 + 1;
        c.SetHands(Polarity.Kinetic, Polarity.Thermal);
        int d0 = c.DualCasts;
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
        await Frames(70);
        bool notYet = c.DualCasts == d0 && !c.DualChannelActive;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 4);
        bool fired = c.LastComboName == "Range heat" && c.DualCasts == d0 + 1 && !c.LastMessage.Contains("THERMAL EXPLOSION") && !c.LastMessage.Contains("MIST");
        Input.ActionRelease(InputActions.HandRight); await Frames(6);
        bool noExtra = c.DualCasts == d0 + 1 && !c.IsCharging;
        bool up = noChannel, still = noChannel, oneHeld = pyreBall;
        DebugSettings.UnlimitedPowers = false;
        P.Inventory.LoadDebugKit(); c.ResetSets();
        Check(up && still && oneHeld && clear && notYet && fired && noExtra,
            "v7.4 A held Pyre fires its heat wave. Steam Veil and the thermal explosion stay unused",
            $"up={up} still={still} ball={oneHeld} clear={clear} waiting={notYet} fired={fired} no extra={noExtra} name={c.LastComboName}", "powers");
    }

    async Task V6210Pad()
    {
        var c = P.Caster;
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        c.ResetSets(); P.PadCycleReversed = false; P.Energy.DebugRefill();
        await Frames(2);
        var r0 = c.SelectedFor(Hand.Right);
        await JoyButton(Godot.JoyButton.DpadRight, true); await JoyButton(Godot.JoyButton.DpadRight, false); await Frames(2);
        var r1 = c.SelectedFor(Hand.Right);
        await JoyButton(Godot.JoyButton.DpadDown, true); await JoyButton(Godot.JoyButton.DpadDown, false); await Frames(2);
        bool reversed = P.PadCycleReversed;
        var afterSwap = c.SelectedFor(Hand.Right);
        await JoyButton(Godot.JoyButton.DpadRight, true); await JoyButton(Godot.JoyButton.DpadRight, false); await Frames(2);
        var r2 = c.SelectedFor(Hand.Right);
        // reversed right-step moves back toward the power we just left
        // After the forward step the right hand is Dawnlight and the left is still Pyre. Swap puts Pyre on the right
        // and Dawnlight on the left, and reverses the cycle, so the next Right press steps backward onto Hoarfrost
        // (a forward step would have skipped Dawnlight and landed on Volt).
        bool cycled = r1 == Polarity.Luminous && afterSwap == Polarity.Luminous && !reversed && r2 == Polarity.Electrostatic;
        P.PadCycleReversed = false; c.ResetSets();
        // Y alone
        await JoyButton(Godot.JoyButton.Y, true); await JoyButton(Godot.JoyButton.Y, false); await Frames(2);
        bool yAlone = !P.Hud.Inventory.IsOpen && !P.Embodied.Active;
        // L1 opens the wheel; Triangle while it is open opens inventory and does not leave a wheel selection pending
        await JoyButton(Godot.JoyButton.LeftShoulder, true); await Frames(2);
        bool wheel = P.Hud.Picker.IsOpen;
        var handBefore = c.SelectedFor(Hand.Right);
        await JoyButton(Godot.JoyButton.Y, true); await JoyButton(Godot.JoyButton.Y, false); await Frames(2);
        bool inv = P.Hud.Inventory.IsOpen && !P.Hud.Picker.IsOpen;
        await JoyButton(Godot.JoyButton.LeftShoulder, false); await Frames(3);
        bool noSelect = c.SelectedFor(Hand.Right) == handBefore && P.Hud.Inventory.IsOpen;
        if (P.InventoryOpen) P.ToggleInventory();
        await Frames(2);
        // R1 + Triangle toggles embodiment and does not leave a block / parry behind
        int parries = P.ParryTaps; bool block0 = P.IsBlocking;
        await JoyButton(Godot.JoyButton.RightShoulder, true); await Frames(1);
        await JoyButton(Godot.JoyButton.Y, true); await Frames(3);
        bool emb = P.Embodied.Active && !P.IsBlocking && P.ParryTaps == parries;
        await JoyButton(Godot.JoyButton.Y, false); await JoyButton(Godot.JoyButton.RightShoulder, false); await Frames(4);
        bool noCarry = !P.IsBlocking && !P.StealthHeld && P.ParryTaps == parries && !block0;
        if (P.Embodied.Active) P.EndEmbodied();
        int spareBeforeUp = P.Energy.SpareMagazines;
        int castsBeforeUp = c.CastsFired;
        int refuse0 = P.HealRefusals;
        Remiris.Systems.Pickups.ClearHeals();   // no bandage and no forage heal: D-pad up refuses
        await JoyButton(Godot.JoyButton.DpadUp, true); await JoyButton(Godot.JoyButton.DpadUp, false); await Frames(2);
        bool upMag = P.Energy.SpareMagazines == spareBeforeUp && P.HealRefusals == refuse0 + 1 && c.CastsFired == castsBeforeUp
                     && !P.Hud.Hotkeys.IsOpen && !P.Embodied.Active && !P.Hud.Inventory.IsOpen;
        Check(cycled && !reversed && yAlone && wheel && inv && noSelect && emb && noCarry && upMag,
            "v7.4 D-pad right cycles the right hand. D-pad down alone does not swap. Y alone does nothing. L1+Y opens inventory only from the power wheel. R1+Y embodies without a parry. D-pad up asks for a bandage and does not reload",
            $"cycled={cycled} ({r0}->{r1}, reverse {afterSwap}->{r2}) yAlone={yAlone} wheel={wheel} inv={inv} noSelect={noSelect} emb={emb} carry={noCarry} up={upMag} spare {spareBeforeUp}->{P.Energy.SpareMagazines}", "input");
        P.Inventory.LoadDebugKit(); c.ResetSets(); P.PadCycleReversed = false;
    }

    async Task V6210Isolation()
    {
        var c = P.Caster;
        c.ResetSets(); P.Energy.DebugRefill();
        if (P.Embodied.Active) P.EndEmbodied();
        var station = TuningStation.Make("V6210Dial", "stamina.regen", "Hub", TuningStationKind.Dial, P.GlobalPosition + new Vector3(0, 0, 1.2f));
        _main.AddChild(station); await Frames(2);
        float before = LiveTuning.Get("stamina.regen");
        var right = c.SelectedFor(Hand.Right);
        station.Enter(P); await Frames(2);
        Input.ActionPress(InputActions.MoveLeft); await Frames(3);
        await JoyButton(Godot.JoyButton.DpadDown, true); await JoyButton(Godot.JoyButton.DpadDown, false); await Frames(2);
        Input.ActionPress(InputActions.Embodied); await Frames(2); Input.ActionRelease(InputActions.Embodied);
        Input.ActionPress(InputActions.HandRight); await Frames(4);
        bool tuned = LiveTuning.Get("stamina.regen") < before - 0.01f;
        bool isolated = c.SelectedFor(Hand.Right) == right && !P.Embodied.Active && !c.IsCharging && !P.Movement.IsSprinting;
        float speed = P.Movement.HorizontalSpeed;
        station.Exit(); await Frames(3);
        Input.ActionRelease(InputActions.MoveLeft); Input.ActionRelease(InputActions.HandRight); await Frames(4);
        bool released = !c.IsCharging && !P.Embodied.Active;
        bool leftStation = !station.Engaged;
        station.QueueFree();
        LiveTuning.Reset("stamina.regen");
        Check(leftStation && tuned && isolated && speed < 0.2f && released,
            "v6.2.10 A tuning station consumes A/D and D-pad: the dial moves, powers / embodiment / the cast / walking do not, and leaving it does not fire a held trigger",
            $"tuned {before:0.##}->{LiveTuning.Get("stamina.regen"):0.##} isolated={isolated} speed={speed:0.00} released={released}", "input");
    }

    async Task V6210Quit()
    {
        TitleScreen.DryRun = true;
        P.PauseUi.Open(); await Frames(2);
        bool named = P.PauseUi.QuitToTitle.Text == "QUIT SESSION";
        P.PauseUi.QuitToTitle.EmitSignal(BaseButton.SignalName.Pressed); await Frames(2);
        bool dialog = P.PauseUi.ConfirmOpen && P.PauseUi.ConfirmNo.HasFocus() && P.PauseUi.ConfirmDesktop != null;
        // back returns to the menu, it does not quit
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = PadMap.MenuBack, Pressed = true, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = PadMap.MenuBack, Pressed = false, Device = 0 });
        await Frames(1);
        bool stayed = !P.PauseUi.ConfirmOpen && P.PauseUi.IsOpen && P.PauseUi.DesktopQuits == 0;
        P.PauseUi.QuitToTitle.EmitSignal(BaseButton.SignalName.Pressed); await Frames(1);
        P.PauseUi.DoQuitToDesktop();
        bool desktop = P.PauseUi.DesktopQuits == 1 && !P.PauseUi.IsOpen;
        TitleScreen.DryRun = false;
        GetTree().Paused = false;
        Check(named && dialog && stayed && desktop,
            "v6.2.10 Quit Session opens Stay / Quit to Title / Quit to Desktop, focuses Stay, and Circle / B dismisses the dialog without quitting",
            $"named={named} dialog={dialog} stayed={stayed} desktop={desktop}", "debug");
    }

    async Task V6211Fixes()
    {
        ReleaseAll();
        if (P.Embodied.Active) P.EndEmbodied();
        if (P.InventoryOpen) P.ToggleInventory();
        if (P.PauseOpen) P.PauseUi.Close();
        P.ClearCrouch();
        P.CombatOverride = () => true;
        P.Lock?.Release("v6211");
        var c = P.Caster;
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        c.ResetSets();
        DebugSettings.UnlimitedPowers = true;
        P.Energy.DebugRefill();
        await Frames(2);

        // Keyboard Left Ctrl is not the pad chord: a two-frame hold already parries and blocks.
        int kb0 = P.ParryTaps;
        Input.ActionPress(InputActions.Stealth);
        await Frames(2);
        bool kbNow = P.ParryTaps == kb0 + 1 && P.IsBlocking;
        Input.ActionRelease(InputActions.Stealth);
        await Frames(4);

        // R1, one physics frame, then Triangle, while a charge is already building.
        Input.ActionPress(InputActions.HandRight);
        await Frames(8);
        int parries = P.ParryTaps;
        int cancels = P.ChargeCancels;
        bool wasCharging = c.IsCharging;
        await JoyBtn(Godot.JoyButton.RightShoulder, true);
        await JoyBtn(Godot.JoyButton.Y, true);
        await Frames(3);
        bool chord = wasCharging && P.Embodied.Active && P.ParryTaps == parries && !P.IsBlocking
                     && c.IsCharging && P.ChargeCancels == cancels;
        await JoyBtn(Godot.JoyButton.Y, false);
        await JoyBtn(Godot.JoyButton.RightShoulder, false);
        await Frames(3);
        bool noCarry = !P.IsBlocking && !P.StealthHeld && P.ParryTaps == parries && c.IsCharging && P.Embodied.Active;
        if (P.Embodied.Active) P.EndEmbodied();
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        Check(kbNow && chord && noCarry && !c.IsCharging,
            "v6.2.11 R1 waits a few frames for Triangle: a one-frame-later chord embodies without a parry, a block, or a charge cancel; Left Ctrl still parries immediately",
            $"kb={kbNow} charging={wasCharging} chord={chord} carry={noCarry} parries={P.ParryTaps - parries} cancels={P.ChargeCancels - cancels}", "input");

        // Short R1 tap: parry, cancel a charge, double-tap crouch. A hold past the window blocks.
        int pt = P.ParryTaps;
        await JoyBtn(Godot.JoyButton.RightShoulder, true);
        await JoyBtn(Godot.JoyButton.RightShoulder, false);
        await Frames(3);
        bool tapParry = P.ParryTaps == pt + 1 && !P.IsBlocking;
        Input.ActionPress(InputActions.HandRight);
        await Frames(6);
        int c0 = P.ChargeCancels;
        await JoyBtn(Godot.JoyButton.RightShoulder, true);
        await JoyBtn(Godot.JoyButton.RightShoulder, false);
        await Frames(3);
        bool tapCancel = !c.IsCharging && P.ChargeCancels == c0 + 1;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(3);
        int pt2 = P.ParryTaps;
        await JoyBtn(Godot.JoyButton.RightShoulder, true);
        await Frames(Constants.PadChordWindowFrames + 2);
        bool heldBlock = P.IsBlocking && P.ParryTaps == pt2 + 1;
        await JoyBtn(Godot.JoyButton.RightShoulder, false);
        await Frames(3);
        bool blockUp = !P.IsBlocking;
        P.CombatOverride = null;
        P.ClearCrouch();
        await Frames(2);
        int dt = P.StealthDoubleTaps;
        await JoyBtn(Godot.JoyButton.RightShoulder, true);
        await JoyBtn(Godot.JoyButton.RightShoulder, false);
        await Frames(3);
        await JoyBtn(Godot.JoyButton.RightShoulder, true);
        await JoyBtn(Godot.JoyButton.RightShoulder, false);
        await Frames(4);
        bool crouch = P.Movement.IsCrouching && P.StealthDoubleTaps == dt + 1;
        P.ClearCrouch();
        await Frames(2);
        Check(tapParry && tapCancel && heldBlock && blockUp && crouch,
            "v6.2.11 A short R1 tap with no Triangle still parries, cancels a charge, and double-taps crouch; R1 held past the chord window blocks in combat and drops when released",
            $"parry={tapParry} cancel={tapCancel} block={heldBlock} released={blockUp} crouch={crouch}", "input");

        // Inventory Cross / Esc close the panel. Tab still toggles it.
        if (!P.InventoryOpen) P.ToggleInventory();
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = PadMap.MenuBack, Pressed = true, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = PadMap.MenuBack, Pressed = false, Device = 0 });
        await Frames(2);
        bool cross = !P.InventoryOpen;
        P.ToggleInventory();
        await Frames(2);
        Input.ParseInputEvent(new InputEventKey { Pressed = true, Keycode = Key.Escape, PhysicalKeycode = Key.Escape });
        await Frames(2);
        Input.ParseInputEvent(new InputEventKey { Pressed = false, Keycode = Key.Escape, PhysicalKeycode = Key.Escape });
        await Frames(2);
        bool esc = !P.InventoryOpen;
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Inventory, Pressed = true });
        await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Inventory, Pressed = false });
        await Frames(1);
        bool tabOpen = P.InventoryOpen;
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Inventory, Pressed = true });
        await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Inventory, Pressed = false });
        await Frames(1);
        bool tabShut = !P.InventoryOpen;
        Check(cross && esc && tabOpen && tabShut,
            "v6.2.11 Inventory back reaches the player: Circle / B and Esc close it, and Tab still toggles it",
            $"cross={cross} esc={esc} tab open={tabOpen} tab shut={tabShut}", "input");

        // Held trigger across a station exit and an inventory exit must not start a cast. The prompt names the real back buttons.
        var station = TuningStation.Make("V6211Dial", "stamina.regen", "Hub", TuningStationKind.Dial, P.GlobalPosition + new Vector3(0f, 0f, 1.2f));
        _main.AddChild(station);
        await Frames(2);
        station.Enter(P);
        await Frames(2);
        string promptText = station.PromptText;
        bool prompt = promptText.Contains("Circle / B / E / Esc back") && !promptText.Contains("Cross / A / E");
        Input.ActionPress(InputActions.HandRight);
        await Frames(6);
        bool quietIn = !c.IsCharging;
        station.Exit();
        await Frames(8);
        bool noCast = !c.IsChargingHand(Hand.Right) && !c.IsCharging;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool stayedQuiet = !c.IsCharging;
        Input.ActionPress(InputActions.HandRight);
        await Frames(6);
        bool recast = c.IsChargingHand(Hand.Right);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        P.ToggleInventory();
        Input.ActionPress(InputActions.HandLeft);
        await Frames(4);
        P.ToggleInventory();
        await Frames(8);
        bool menuQuiet = !c.IsChargingHand(Hand.Left);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(3);
        Check(prompt && quietIn && noCast && stayedQuiet && recast && menuQuiet,
            "v6.2.11 Leaving a tuning station or inventory while a trigger is held does not start a cast; the dial back prompt is Circle / B / E / Esc",
            $"prompt={prompt} text='{promptText}' in={quietIn} exit={noCast} after release={stayedQuiet} recast={recast} menu={menuQuiet}", "input");

        P.LoadDefaultPowerHotkeys();
        c.ResetSets();
        var before = c.SelectedFor(Hand.Right);
        var item = P.Inventory.Equipped(Remiris.Inventory.EquipSlot.RightHand);
        station.Enter(P);
        await Frames(1);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Hotkey(4), Pressed = true });
        await Frames(3);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Hotkey(4), Pressed = false });
        await Frames(2);
        bool gated = c.SelectedFor(Hand.Right) == before && P.Inventory.Equipped(Remiris.Inventory.EquipSlot.RightHand) == item && station.Engaged;
        station.Exit();
        await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Hotkey(4), Pressed = true });
        await Frames(3);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Hotkey(4), Pressed = false });
        await Frames(2);
        bool fired = c.SelectedFor(Hand.Right) == Polarity.Electrostatic && !station.Engaged;
        station.QueueFree();
        LiveTuning.Reset("stamina.regen");
        Check(gated && fired,
            "v6.2.11 Number keys do not fire hotkeys while a tuning station is engaged, and they do once it closes",
            $"gated={gated} before={before} during={c.SelectedFor(Hand.Right)} fired={fired}", "input");

        // Death ends a sustained field instead of leaving HeldOpen running through the respawn.
        ReleaseAll();
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        c.SetHands(Polarity.Thermal, Polarity.Aqua);
        await Place(new Vector3(4f, 0.05f, 28f), 0f, 6);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(24);
        bool up = c.IsCharging && !c.DualChannelActive;
        P.Health.Damage(100000f);
        await Frames(3);
        bool cleaned = P.Health.IsDead && !c.IsCharging && !c.Hovering;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        P.Respawn();
        await Frames(6);
        bool back = !P.Health.IsDead && !c.DualChannelActive && !c.IsCharging;
        Check(up && cleaned && back,
            "v7.0 Dying while both hands are charging clears that charge, and respawn does not resume it",
            $"up={up} cleaned={cleaned} back={back} dead={P.Health.IsDead}", "powers");

        // L1+Triangle must not poison the next wheel release.
        c.ResetSets();
        P.PadCycleReversed = false;
        if (P.InventoryOpen) P.ToggleInventory();
        await Frames(2);
        var start = c.SelectedFor(Hand.Right);
        await JoyBtn(Godot.JoyButton.LeftShoulder, true);
        await Frames(2);
        await JoyBtn(Godot.JoyButton.Y, true);
        await JoyBtn(Godot.JoyButton.Y, false);
        await Frames(2);
        bool openedInv = P.InventoryOpen && !P.Hud.Picker.IsOpen;
        await JoyBtn(Godot.JoyButton.LeftShoulder, false);
        await Frames(2);
        if (P.InventoryOpen) P.ToggleInventory();
        await Frames(2);
        await JoyBtn(Godot.JoyButton.LeftShoulder, true);
        await Frames(2);
        await JoyBtn(Godot.JoyButton.DpadRight, true);
        await JoyBtn(Godot.JoyButton.DpadRight, false);
        await Frames(2);
        int hov = P.Hud.Picker.Hovered;
        var stepped = c.SelectedFor(Hand.Right);
        var leftKept = c.SelectedFor(Hand.Left);
        await JoyBtn(Godot.JoyButton.LeftShoulder, false);
        await Frames(3);
        bool picked = openedInv && hov < 0 && stepped == Polarity.Luminous && stepped != start && leftKept == Polarity.Thermal
                      && c.SelectedFor(Hand.Right) == stepped && c.SelectedFor(Hand.Left) == leftKept;
        Check(picked,
            "v7.1 After L1+Triangle opens inventory, the next wheel's D-pad right changes the right hand and the release does not apply a second wedge",
            $"inv={openedInv} hover={hov} {start} -> {c.SelectedFor(Hand.Right)} left={c.SelectedFor(Hand.Left)}", "input");

        ReleaseAll();
        P.CombatOverride = null;
        P.ClearCrouch();
        if (P.Embodied.Active) P.EndEmbodied();
        if (P.InventoryOpen) P.ToggleInventory();
        if (P.PauseOpen) P.PauseUi.Close();
        DebugSettings.UnlimitedPowers = false;
        P.Inventory.LoadDebugKit();
        c.ResetSets();
        P.PadCycleReversed = false;
        P.Energy.DebugRefill();
        await Frames(2);
    }
}
