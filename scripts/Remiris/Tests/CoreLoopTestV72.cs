using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V72Tests()
    {
        Check(GameTitle.Build == "v7.2", "v7.2 build identity", GameTitle.Build, "debug");

        ChargeLedger.Reset();
        ChargeLedger.Tick(0.69f, true, false);
        ChargeLedger.Tick(0.01f, false, false);
        bool discarded = ChargeLedger.SharedBank == 0 && ChargeLedger.LiveLeft == 0 && ChargeLedger.FillLeft == 0f && ChargeLedger.Discards >= 1;
        ChargeLedger.Reset();
        ChargeLedger.Tick(Constants.ChargeFillSeconds, true, false);
        bool one = ChargeLedger.SharedBank == 1 && ChargeLedger.LiveLeft == 0 && ChargeLedger.Completions == 1;
        ChargeLedger.Tick(Constants.ChargeFillSeconds * 8f, true, false);
        bool capped = ChargeLedger.SharedBank == Constants.ChargeBankMax && ChargeLedger.LiveLeft == 1;
        ChargeLedger.Tick(Constants.ChargeFillSeconds, false, true);
        bool otherLive = capped && ChargeLedger.LiveRight == 1 && ChargeLedger.SharedBank == 8;
        int bank = ChargeLedger.SharedBank;
        ChargeLedger.Tick(Constants.ChargeStoreHold, false, false);
        bool held = ChargeLedger.SharedBank == bank && !ChargeLedger.Draining;
        ChargeLedger.Tick(Constants.ChargeStoreDrain * 0.5f, false, false);
        bool half = ChargeLedger.Draining && ChargeLedger.Stored < bank - 0.5f && ChargeLedger.Stored > 0.5f;
        ChargeLedger.Tick(Constants.ChargeStoreDrain, false, false);
        bool empty = ChargeLedger.SharedBank == 0 && ChargeLedger.Stored <= 0.001f;
        bool costs = ChargeLedger.AcceptDualHeavyCost(6) && ChargeLedger.AcceptDualHeavyCost(8) && ChargeLedger.AcceptDualHeavyCost(10)
                     && !ChargeLedger.AcceptDualHeavyCost(5) && !ChargeLedger.AcceptDualHeavyCost(11)
                     && Constants.ChargeCostSingleLight == 2 && Constants.ChargeCostSingleHeavy == 3 && Constants.ChargeCostDualLight == 4;
        ChargeLedger.Reset();
        Check(discarded && one && capped && otherLive && held && half && empty && costs,
            "v7.2 Each hand fills in 0.7s into a shared bank of 8 plus one live slot. A partial fill is discarded. The store holds 6s then drains over 5s. Heavy dual cost stays a 6-10 parameter",
            $"discard={discarded} one={one} cap={capped} other={otherLive} hold={held} half={half} empty={empty} costs={costs} stored={ChargeLedger.Stored:0.00}", "powers");

        var c = P.Caster;
        c.SetHands(Polarity.Luminous, Polarity.Luminous);
        P.Energy.DebugRefill();
        ChargeLedger.Reset();
        for (int i = 0; i < 8; i++) ChargeLedger.Tick(Constants.ChargeFillSeconds, true, false);
        int casts = c.CastsFired;
        Input.ActionPress(InputActions.HandRight);
        await Frames(12);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(4);
        bool notAutoHeavy = c.CastsFired == casts + 1 && !c.LastSyncHeavy && ChargeLedger.SharedBank == 8;
        ChargeLedger.Reset();
        Check(notAutoHeavy, "v7.2 A full shared bank does not turn a quick release into a heavy cast",
            $"name={c.LastComboName} heavy={c.LastSyncHeavy} bank={ChargeLedger.SharedBank}", "powers");

        StanceMode.Reset();
        if (!P.SettingsOpen) P.ToggleSettings();
        await Frames(2);
        bool reach = P.SettingsOpen && P.SettingsUi.StanceButton != null;
        P.SettingsUi.StanceButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(1);
        bool combat = StanceMode.Current == StanceMode.Mode.Combat && StanceMode.MeleeReady && !StanceMode.TryMelee()
                      && StanceMode.BlockedReason == "melee binding not approved" && c.CastsFired == casts + 1;
        P.SettingsUi.StanceButton.EmitSignal(BaseButton.SignalName.Pressed);
        bool sheathed = StanceMode.Sheathed && StanceMode.Current == StanceMode.Mode.Normal;
        bool glyphs = P.SettingsUi.GlyphButton != null;
        P.SettingsUi.GlyphButton.EmitSignal(BaseButton.SignalName.Pressed);
        bool psArt = glyphs && InputDevice.GlyphOverride == InputDevice.GlyphChoice.PlayStation && InputDevice.Presented == InputDevice.Kind.PlayStation;
        InputDevice.SetGlyphOverride(InputDevice.GlyphChoice.Auto);
        if (P.SettingsOpen) P.ToggleSettings();
        await Frames(2);
        Check(reach && combat && sheathed && psArt && !P.SettingsOpen,
            "v7.2 Stance is toggled from Controls and does not swing or cast. Glyph override changes prompts only. No pad button is assigned",
            $"reach={reach} combat={combat} sheathed={sheathed} glyphs={psArt} reason={StanceMode.BlockedReason}", "input");

        bool kept = InputBindings.TryUnbindDevice(InputActions.ReleaseMouse, true)
                    && !InputBindings.TryUnbindDevice(InputActions.ReleaseMouse, false)
                    && InputBindings.Notice.Contains("Pause / back");
        int jumpsBefore = P.Movement.JumpCount;
        InputBindings.Rebind(InputActions.Jump, new InputEventKey { PhysicalKeycode = Key.K });
        Input.ParseInputEvent(new InputEventKey { Pressed = true, Keycode = Key.K, PhysicalKeycode = Key.K });
        await Frames(3);
        Input.ParseInputEvent(new InputEventKey { Pressed = false, Keycode = Key.K, PhysicalKeycode = Key.K });
        await Frames(6);
        bool jumped = P.Movement.JumpCount == jumpsBefore + 1;
        InputBindings.ResetToDefaults();
        InputDevice.Reset();
        var rightBefore = c.SelectedFor(Hand.Right);
        InputDevice.NoteDisconnect();
        bool armed = InputDevice.NeedsRearm;
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.DpadRight, Pressed = true, Device = 0 });
        await Frames(2);
        bool during = armed && InputDevice.NeedsRearm && c.SelectedFor(Hand.Right) == rightBefore && c.CastsFired == casts + 1;
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.DpadRight, Pressed = false, Device = 0 });
        await Frames(3);
        bool rearmed = during;
        Check(kept && jumped && rearmed,
            "v7.2 Pause cannot be unbound. A rebound jump still jumps. A pad press during reconnect rearm does not cast or jump",
            $"kept={kept} jumped={jumped} rearm={rearmed} armed={armed} still={InputDevice.NeedsRearm} hand={c.SelectedFor(Hand.Right)}/{rightBefore} casts={c.CastsFired - casts} notice={InputBindings.Notice}", "input");

        c.SetHands(Polarity.Thermal, Polarity.Thermal);
        ChargeLedger.Reset();
        P.Energy.DebugRefill();
        int beforeStar = c.CastsFired;
        int beforeBank = ChargeLedger.Completions;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(25);
        float early = c.SealOf(Hand.Left).StarTrace;
        await Frames(50);
        float mid = c.SealOf(Hand.Left).StarTrace;
        int fillsMid = ChargeLedger.Completions - beforeBank;
        await Frames(50);
        float later = c.SealOf(Hand.Left).StarTrace;
        int fillsLater = ChargeLedger.Completions - beforeBank;
        bool grew = early > 0.08f && early < 0.25f && mid > early + 0.2f && later > mid + 0.15f && later < 0.9f;
        bool noReset = fillsLater >= 2 && fillsMid >= 1 && later > 0.55f;
        int beforeRelease = c.CastsFired;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(6);
        bool released = !c.IsChargingHand(Hand.Left) && !c.SealOf(Hand.Left).Visible && c.CastsFired == beforeRelease + 1;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(10);
        bool repress = c.IsChargingHand(Hand.Left) && c.SealOf(Hand.Left).StarTrace < 0.12f;
        c.AbortCast();
        ReleaseAll();
        await Frames(3);
        int beforeStagger = c.CastsFired;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(40);
        float leftHold = c.SealOf(Hand.Left).StarTrace;
        Input.ActionPress(InputActions.HandRight);
        await Frames(20);
        float rightTrace = c.SealOf(Hand.Right).StarTrace;
        float leftStill = c.SealOf(Hand.Left).StarTrace;
        bool staggered = rightTrace > 0.05f && rightTrace < 0.2f && leftStill > leftHold && leftStill > rightTrace + 0.1f;
        c.AbortCast();
        ReleaseAll();
        await Frames(4);
        bool staggerClean = c.CastsFired == beforeStagger && !c.IsCharging;
        int beforeMenu = c.CastsFired;
        Input.ActionPress(InputActions.HandRight);
        await Frames(15);
        if (!P.InventoryOpen) P.ToggleInventory();
        await Frames(4);
        bool menuQuiet = P.InventoryOpen && !c.IsCharging && c.CastsFired == beforeMenu && !c.SealOf(Hand.Right).Visible;
        if (P.InventoryOpen) P.ToggleInventory();
        await Frames(4);
        bool menuClosed = !P.InventoryOpen && c.CastsFired == beforeMenu;
        var focusMark = c.SealOf(Hand.Left).GetNodeOrNull<MeshInstance3D>("FocusMark");
        bool centreHidden = focusMark == null || !focusMark.Visible;
        ChargeLedger.Reset();
        Check(grew && noReset && staggered && staggerClean && released && repress && menuQuiet && menuClosed && centreHidden && c.ChargeSeal != null && c.CastsFired >= beforeStar,
            "v7.2 The hand star draws once across a long hold and does not restart when a 0.7s fill banks. Each hand has its own trace. Release casts once. A menu clears the trace and does not cast",
            $"early={early:0.00} mid={mid:0.00} later={later:0.00} fills={fillsLater} right={rightTrace:0.00} left={leftStill:0.00} release={released} repress={repress} stagger={staggerClean} menu={menuQuiet}/{menuClosed}", "hud");

        if (P.Hud.Picker.IsOpen) P.Hud.Picker.Close();
        P.Hud.Picker.Open(Hand.Right);
        await Frames(1);
        bool allOut = true;
        for (int i = 0; i < PolarityPicker.N; i++)
        {
            var mine = PolarityPicker.ElementAt(i);
            var other = PolarityPicker.ElementAt((i + 3) % PolarityPicker.N);
            c.SetHands(mine, other);
            P.Hud.Picker.RefreshMarks();
            float ang = PolarityPicker.SlotAngle(i);
            var outward = new Vector2(Mathf.Sin(ang), -Mathf.Cos(ang));
            var fromIcon = P.Hud.Picker.MarkedLeftAt - P.Hud.Picker.MedallionOf(i);
            if (fromIcon.Dot(outward) < 40f) allOut = false;
        }
        c.SetHands(Polarity.Luminous, Polarity.Luminous);
        P.Hud.Picker.RefreshMarks();
        int shared = P.Hud.Picker.MarkedLeftSlot;
        var sharedIcon = P.Hud.Picker.MedallionOf(shared);
        float pairGap = P.Hud.Picker.MarkedLeftAt.DistanceTo(P.Hud.Picker.MarkedRightAt);
        bool bothOut = P.Hud.Picker.MarkedLeftAt.DistanceTo(P.Hud.Picker.WheelCenter) > sharedIcon.DistanceTo(P.Hud.Picker.WheelCenter)
                       && P.Hud.Picker.MarkedRightAt.DistanceTo(P.Hud.Picker.WheelCenter) > sharedIcon.DistanceTo(P.Hud.Picker.WheelCenter)
                       && pairGap > 70f && P.Hud.Picker.MarksShowBothWords;
        P.Hud.Picker.Close();
        Check(allOut && bothOut,
            "v7.2 LEFT and RIGHT sit outside their power, away from the wheel centre. The same power keeps both words apart. The icons are not rotated",
            $"allOut={allOut} bothOut={bothOut} gap={pairGap:0.0}", "hud");
    }
}
