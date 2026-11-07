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
        Input.ActionPress(InputActions.HandLeft);
        await Frames(21);
        bool star = c.SealOf(Hand.Left).HandCircle && c.SealOf(Hand.Left).StarTrace > 0.35f && c.SealOf(Hand.Left).StarTrace < 0.7f
                    && c.SealOf(Hand.Left).GetNodeOrNull<MeshInstance3D>("FocusMark") is MeshInstance3D mark && !mark.Visible
                    && c.ChargeSeal != null;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        ChargeLedger.Reset();
        Check(star, "v7.2 The hand circle traces the open fill on the star and hides the centre mark. The ground circle is still there",
            $"trace={c.SealOf(Hand.Left).StarTrace:0.00} hand={c.SealOf(Hand.Left).HandCircle}", "hud");
    }
}
