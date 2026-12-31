using System.Threading.Tasks;
using System.Linq;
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
        Check(GameTitle.Build.StartsWith("WS0+") && GameTitle.Build.Length == 11, "v7.3 build identity", GameTitle.Build, "debug");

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
        StanceMode.ArmCombat();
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
        var keyless = InputBindings.Table.Where(a => !InputMap.HasAction(a.Action)).Select(a => a.Action).ToList();
        Check(keyless.Count == 0, "resetting the controls leaves every action in the list with its key, the two code-made ones (Strike, style swap) too", $"gone after a reset: {string.Join(", ", keyless)}", "input");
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
        bool grew = early > 0.08f && early < 0.25f && mid > early + 0.2f && later > 0.95f
                    && Mathf.IsEqualApprox(later, c.ChargeFor(Hand.Left), 0.04f);
        bool noReset = fillsLater >= 2 && fillsMid >= 1 && later > 0.95f;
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
        Input.ActionPress(InputActions.HandRight);
        await Frames(20);
        float rightTrace = c.SealOf(Hand.Right).StarTrace;
        float leftStill = c.SealOf(Hand.Left).StarTrace;
        bool staggered = rightTrace > 0.04f && rightTrace < 0.4f
                         && Mathf.IsEqualApprox(rightTrace, c.ChargeFor(Hand.Right), 0.08f)
                         && Mathf.IsEqualApprox(leftStill, c.ChargeFor(Hand.Left), 0.08f)
                         && leftStill > rightTrace + 0.05f;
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
            "v7.2 The hand star matches that hand's charge and is complete when the bar is full. It does not restart when a 0.7s fill banks. Each hand has its own trace. Release casts once. A menu clears the trace and does not cast",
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

        c.AbortCast();
        ReleaseAll();
        await Frames(2);
        bool ranges = Mathf.Abs(Constants.FlashStepMax - 5f) < 0.001f && Mathf.Abs(Constants.RadiantRange - 80f) < 0.001f
                      && Mathf.Abs(Remiris.Tuning.LiveTuning.RadiantRange - 80f) < 0.001f;
        float ColorGap(Color a, Color b) => Mathf.Abs(a.R - b.R) + Mathf.Abs(a.G - b.G) + Mathf.Abs(a.B - b.B);
        var oriid = new Color("25B091");
        var bodyMat = P.GetNode<MeshInstance3D>("Visual/Body").GetActiveMaterial(0) as StandardMaterial3D;
        var visorMat = P.GetNode<MeshInstance3D>("Visual/Visor").GetActiveMaterial(0) as StandardMaterial3D;
        MeshInstance3D belt = null;
        foreach (var n in P.Gear.GetChildren())
            if (n is MeshInstance3D mi && mi.Mesh is CylinderMesh) { belt = mi; break; }
        var beltMat = belt?.MaterialOverride as StandardMaterial3D;
        StandardMaterial3D allyMat = null, stoneMat = null;
        foreach (var n in _main.GetNode<Remiris.World.TrainingDummy>("Dummies/AllyDummy").GetChildren())
            if (n is MeshInstance3D mi && mi.MaterialOverride is StandardMaterial3D m) { allyMat = m; break; }
        foreach (var n in _main.GetNode<Remiris.World.TrainingDummy>("Dummies/DummyB").GetChildren())
            if (n is MeshInstance3D mi && mi.MaterialOverride is StandardMaterial3D m) { stoneMat = m; break; }
        bool pill = bodyMat != null && Mathf.Abs(bodyMat.AlbedoColor.R - oriid.R) < 0.01f
                    && Mathf.Abs(bodyMat.AlbedoColor.G - oriid.G) < 0.01f && Mathf.Abs(bodyMat.AlbedoColor.B - oriid.B) < 0.01f
                    && bodyMat.AlbedoColor.G > bodyMat.AlbedoColor.B && bodyMat.AlbedoColor.B > bodyMat.AlbedoColor.R
                    && bodyMat.ShadingMode == BaseMaterial3D.ShadingModeEnum.PerPixel
                    && bodyMat.Transparency == BaseMaterial3D.TransparencyEnum.Disabled && !bodyMat.EmissionEnabled;
        bool owned = visorMat != null && !ReferenceEquals(visorMat, bodyMat) && visorMat.AlbedoColor.R < 0.2f
                    && beltMat != null && !ReferenceEquals(beltMat, bodyMat) && beltMat.AlbedoColor.IsEqualApprox(EquipmentVisuals.Leather)
                    && allyMat != null && !ReferenceEquals(allyMat, bodyMat) && ColorGap(allyMat.AlbedoColor, oriid) > 0.25f
                    && stoneMat != null && !ReferenceEquals(stoneMat, bodyMat) && ColorGap(stoneMat.AlbedoColor, oriid) > 0.25f
                    && !PolarityVisuals.Color(Polarity.Luminous).IsEqualApprox(oriid);
        Check(pill && owned,
            "v7.2 The player pill uses Oriid emerald. The visor, belt, dummies, and power colors keep their own materials",
            $"body={bodyMat?.AlbedoColor.ToHtml(false)} shade={bodyMat?.ShadingMode} visor={visorMat?.AlbedoColor.ToHtml(false)} belt={beltMat?.AlbedoColor.ToHtml(false)} ally={allyMat?.AlbedoColor.ToHtml(false)} stone={stoneMat?.AlbedoColor.ToHtml(false)}", "hud");
        int casts0 = c.CastsFired;
        await Place(new Vector3(0f, 0.05f, 32f), 1.15f, 6);
        P.AimAt(new Vector3(0f, 0.02f, 26f));
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        var groundShown = c.AimPreviewPoint;
        string groundMark = c.AimPreviewMark;
        var groundPlate = c.GetNodeOrNull<MeshInstance3D>("AimMarker/Plate");
        var groundMat = groundPlate?.MaterialOverride as StandardMaterial3D;
        bool groundArt = groundMat != null && groundMat.ShadingMode == BaseMaterial3D.ShadingModeEnum.Unshaded
                         && groundMat.Transparency == BaseMaterial3D.TransparencyEnum.Alpha
                         && groundMat.DepthDrawMode == BaseMaterial3D.DepthDrawModeEnum.Disabled
                         && groundMat.AlbedoTexture != null && groundMat.AlbedoTexture.ResourcePath.Contains("tp_marker_ground");
        bool ground = c.CastsFired == casts0 && c.AimPreviewVisible && c.AimPreviewMark == "valid" && c.AimPreviewSupported
                      && groundShown.Y < c.EyeOrigin().Y - 0.7f && Mathf.Abs(groundShown.Y) < 0.45f
                      && Flat(groundShown - new Vector3(0f, 0f, 26f)).Length() < 2.2f && groundArt;
        var fromG = P.GlobalPosition;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(12);
        bool groundCast = ground && c.LastComboName == "Aimed teleport" && !c.LastLightstepAirborne
                          && (c.LastTeleportTo - groundShown).Length() < 0.75f && c.LastTeleportTo.DistanceTo(fromG) > 1.2f;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(3);

        c.AbortCast();
        ReleaseAll();
        await Frames(2);
        await Place(new Vector3(0f, 0.05f, 32f), 1.15f, 6);
        P.AimAt(P.GlobalPosition + Vector3.Up * 40f);
        await Frames(2);
        int castsAir = c.CastsFired;
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        var airShown = c.AimPreviewPoint;
        var airMat = c.GetNodeOrNull<MeshInstance3D>("AimMarker/Plate")?.MaterialOverride as StandardMaterial3D;
        var drop = c.GetNodeOrNull<MeshInstance3D>("AimMarker/DropLine");
        string airMark = c.AimPreviewMark;
        bool air = c.CastsFired == castsAir && (airMark == "air" || airMark == "out of range") && !c.AimPreviewSupported
                   && airShown.Y > 8f && airShown.Y < c.LastEyeHit.Y - 0.3f
                   && (!c.AimPreviewHasGround || c.AimPreviewGround.Y < airShown.Y - 2f)
                   && airMat != null && airMat.AlbedoTexture != null && airMat.AlbedoTexture.ResourcePath.Contains("tp_marker_air")
                   && drop != null && drop.Visible == c.AimPreviewHasGround;
        var dot = c.AimPreviewGround;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(12);
        bool airCast = air && c.LastComboName == "Aimed teleport" && c.LastLightstepAirborne
                       && (c.LastTeleportTo - airShown).Length() < 0.75f && c.LastTeleportTo.Y > 8f
                       && (!c.AimPreviewHasGround || Mathf.Abs(c.LastTeleportTo.Y - dot.Y) > 2f);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(3);

        c.AbortCast();
        ReleaseAll();
        await Frames(2);
        await Place(new Vector3(0f, 0.05f, 18f), 0f, 6);
        var lip = MakeBox(new Vector3(0f, 0.25f, 14f), new Vector3(3f, 0.5f, 0.4f));
        await Frames(3);
        P.AimAt(new Vector3(0f, 0.02f, 8f));
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        var overShown = c.AimPreviewPoint;
        bool over = c.AimPreviewMark == "valid" && overShown.Z < 13.2f && overShown.Z > 6.5f && Mathf.Abs(overShown.Y) < 0.5f;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(12);
        bool overCast = over && c.LastComboName == "Aimed teleport" && c.LastTeleportTo.Z < 13.2f && (c.LastTeleportTo - overShown).Length() < 0.75f;
        Input.ActionRelease(InputActions.HandLeft);
        lip.QueueFree();
        await Frames(2);

        await Place(new Vector3(-8f, 0.05f, 6f), 0.7f, 6);
        var wall = MakeBox(new Vector3(-8f, 1.5f, 2f), new Vector3(5f, 3.2f, 0.4f));
        await Frames(3);
        P.AimAt(new Vector3(-8f, 1.2f, -4f));
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        var wallShown = c.AimPreviewPoint;
        var wallHit = c.LastEyeHit;
        bool wallHeld = c.AimPreviewVisible && wallShown.Z > 2.15f && wallShown.Z < 5.4f
                        && wallShown.Y < wallHit.Y - 0.35f && wallShown.DistanceTo(wallHit) > 0.25f;
        var fromW = P.GlobalPosition;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(12);
        bool wallCast = wallHeld && c.LastComboName == "Aimed teleport" && c.LastTeleportTo.Z > 2.15f
                        && c.LastTeleportTo.Z < fromW.Z - 0.8f && (c.LastTeleportTo - wallShown).Length() < 0.75f;
        Input.ActionRelease(InputActions.HandLeft);
        wall.QueueFree();
        await Frames(2);

        await Place(new Vector3(20f, 0.05f, 4f), 0f, 6);
        var step = MakeBox(new Vector3(20f, 0.45f, -1f), new Vector3(2.4f, 0.9f, 2.4f));
        await Frames(3);
        P.AimAt(new Vector3(20f, 0.95f, -1f));
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        var stepShown = c.AimPreviewPoint;
        bool stair = c.AimPreviewMark == "valid" && c.AimPreviewSupported && stepShown.Y > 0.65f && stepShown.Y < 1.25f
                     && Flat(stepShown - new Vector3(20f, 0f, -1f)).Length() < 1.4f;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(12);
        bool stairCast = stair && c.LastComboName == "Aimed teleport" && !c.LastLightstepAirborne
                         && Mathf.Abs(c.LastTeleportTo.Y - stepShown.Y) < 0.2f;
        Input.ActionRelease(InputActions.HandLeft);
        step.QueueFree();
        await Frames(2);

        await Place(new Vector3(0f, 0.05f, 18f), 0f, 6);
        var roof = MakeBox(new Vector3(0f, 1.65f, 11f), new Vector3(4f, 0.4f, 6f));
        await Frames(3);
        P.AimAt(new Vector3(0f, 0.02f, 11f));
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        var blockedShown = c.AimPreviewPoint;
        var blockedMat = c.GetNodeOrNull<MeshInstance3D>("AimMarker/Plate")?.MaterialOverride as StandardMaterial3D;
        bool blocked = (c.AimPreviewMark == "obstructed" || c.AimPreviewMark == "invalid")
                       && blockedShown.Z > 13.6f && blockedShown.Z < 17.2f
                       && blockedMat != null && blockedMat.AlbedoTexture != null
                       && blockedMat.AlbedoTexture.ResourcePath.Contains("tp_marker_blocked");
        var fromB = P.GlobalPosition;
        int castsB = c.CastsFired;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(12);
        bool blockedCast = blocked && c.LastComboName == "Aimed teleport" && c.CastsFired == castsB + 1
                           && (c.LastTeleportTo - blockedShown).Length() < 0.75f
                           && c.LastTeleportTo.Z > 13.6f && c.LastTeleportTo.Z < 17.2f;
        Input.ActionRelease(InputActions.HandLeft);
        roof.QueueFree();
        await Frames(2);

        await Place(new Vector3(0f, 0.05f, 32f), 1.15f, 6);
        float standEye = c.EyeOrigin().Y - P.GlobalPosition.Y;
        P.DebugCrouch(true);
        await Frames(12);
        float lowEye = c.EyeOrigin().Y - P.GlobalPosition.Y;
        P.AimAt(new Vector3(2f, 0.02f, 26f));
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        bool crouched = P.Movement.IsCrouching && lowEye < standEye - 0.25f && c.AimPreviewMark == "valid"
                        && c.AimPreviewPoint.Y < c.EyeOrigin().Y - 0.25f && Mathf.Abs(c.AimPreviewPoint.Y) < 0.55f;
        Input.ActionRelease(InputActions.HandRight);
        Input.ActionRelease(InputActions.HandLeft);
        P.DebugCrouch(false);
        await Frames(4);

        await Place(new Vector3(6f, 0.05f, 16f), 0.8f, 6);
        var placed = P.GlobalPosition;
        Input.ActionPress(InputActions.MoveForward);
        await Frames(20);
        Input.ActionRelease(InputActions.MoveForward);
        await Frames(4);
        bool moved = Flat(P.GlobalPosition - placed).Length() > 0.5f;
        P.AimAt(P.GlobalPosition + new Vector3(0f, -1.2f, -4f));
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        var movingShown = c.AimPreviewPoint;
        Input.ActionRelease(InputActions.MoveForward);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(12);
        bool movingCast = moved && c.LastComboName == "Aimed teleport" && (c.LastTeleportTo - movingShown).Length() < 0.9f;
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(2);
        c.AbortCast();
        ReleaseAll();

        Check(ranges && groundCast && airCast && overCast && wallCast && stairCast && blockedCast && crouched && movingCast,
            "v7.2 Aimed teleport lands the capsule, not the eye point. Air stays in the air. A floor beyond a low lip is reached. A wall and a low roof stop the body. Preview matches the cast",
            $"ground={groundCast}/{groundMark} {groundShown} tex={groundMat?.AlbedoTexture?.ResourcePath} air={airCast}/{airMark} {airShown} dot={dot} over={overCast} wall={wallCast} stair={stairCast} blocked={blockedCast}/{blockedShown} crouch={crouched} eye={lowEye:0.00}/{standEye:0.00} move={movingCast} ranges={ranges}", "powers");

        await V72GodAndRange();
    }

    async Task V72GodAndRange()
    {
        var c = P.Caster;
        c.AbortCast();
        ReleaseAll();
        DebugSettings.Reset();
        if (P.Embodied.Active) P.EndEmbodied();
        if (P.ChildMode) P.SetChildMode(false);
        await Frames(2);
        c.SetPairLocked(ElementPair.A, true);
        bool locked = !c.PairUnlocked(ElementPair.A) && c.PairUnlocked(ElementPair.B);
        P.SetChildMode(true);
        await Frames(2);
        float hp0 = P.Health.Current;
        P.Health.Damage(20f, P);
        float hurt = P.Health.Current;
        bool damaged = hurt < hp0 - 10f;
        var spentPol = P.Energy.MagazinePolarity;
        float rackBefore = P.Energy.RackCharge(spentPol);
        bool spentOk = P.Energy.TrySpend(spentPol, 8f);
        float magSpent = P.Energy.MagazineCharge;
        int spareSpent = P.Energy.SpareMagazines;
        float energySpent = P.Energy.Energy;
        P.Stamina.Drain(18f);
        float stamSpent = P.Stamina.Current;
        bool spent = spentOk && P.Energy.RackCharge(spentPol) < rackBefore - 4f && stamSpent < P.Stamina.Max - 10f;

        P.DebugUi.ToggleGodmode();
        bool button = P.DebugUi.Buttons.TryGetValue("godmode", out var godButton) && godButton.Text == "Debug Godmode"
                      && godButton.Modulate.R > 0.9f;
        bool preset = DebugSettings.GodmodePreset && DebugSettings.GodMode && DebugSettings.UnlimitedPowers
                      && DebugSettings.InfiniteStamina && DebugSettings.InfiniteEmbodied && !DebugSettings.Noclip
                      && !P.ChildMode && c.PairUnlocked(ElementPair.A) && c.PairUnlocked(ElementPair.B)
                      && c.PairUnlocked(ElementPair.C) && c.PairUnlocked(ElementPair.W);
        float hpOn = P.Health.Current;
        int ignored = P.Health.DamageIgnored;
        P.Health.Damage(30f, P);
        bool safe = P.Health.Current == hpOn && P.Health.DamageIgnored > ignored;
        float magOn = P.Energy.MagazineCharge;
        int spareOn = P.Energy.SpareMagazines;
        bool freeCast = P.Energy.TrySpend(Polarity.Luminous, 12f) && Mathf.Abs(P.Energy.MagazineCharge - magOn) < 0.01f
                        && P.Energy.InstallMagazine() && P.Energy.SpareMagazines == spareOn;
        await Frames(2);
        bool stam = P.Stamina.Current >= P.Stamina.Max - 0.05f;
        int casts = c.CastsFired;
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(8);
        bool timed = c.CastsFired == casts && c.IsChargingHand(Hand.Left);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        if (P.Embodied.Active) P.EndEmbodied();
        await Tap(InputActions.Embodied);
        await Frames(40);
        bool infiniteEmb = P.Embodied.Active && P.Embodied.Remaining > P.Embodied.Duration - 0.2f;
        if (P.Embodied.Active) P.EndEmbodied();
        await Frames(2);

        P.DebugUi.ToggleGodmode();
        bool restored = !DebugSettings.GodmodePreset && !DebugSettings.GodMode && !DebugSettings.UnlimitedPowers
                        && !DebugSettings.InfiniteStamina && !DebugSettings.InfiniteEmbodied
                        && P.ChildMode && c.PairUnlocked(ElementPair.A)
                        && Mathf.Abs(P.Energy.MagazineCharge - magSpent) < 0.05f
                        && P.Energy.SpareMagazines == spareSpent
                        && Mathf.Abs(P.Energy.Energy - energySpent) < 1.5f
                        && Mathf.Abs(P.Stamina.Current - stamSpent) < 2f;
        float hpOff = P.Health.Current;
        P.Health.Damage(8f, P);
        bool mortal = P.Health.Current < hpOff - 4f;
        bool buttonOff = godButton.Modulate.G > 0.9f && godButton.Text == "Debug Godmode";

        Input.ActionPress(InputActions.DebugGodmode);
        await Frames(3);
        bool heldOn = DebugSettings.GodmodePreset && c.PairUnlocked(ElementPair.A);
        await Frames(8);
        bool noRepeat = heldOn && DebugSettings.GodmodePreset;
        Input.ActionRelease(InputActions.DebugGodmode);
        await Frames(2);
        Input.ActionPress(InputActions.DebugGodmode);
        await Frames(2);
        Input.ActionRelease(InputActions.DebugGodmode);
        await Frames(2);
        bool f1Off = !DebugSettings.GodmodePreset && !DebugSettings.GodMode && c.PairUnlocked(ElementPair.A) && P.ChildMode;

        if (!P.InventoryOpen) P.ToggleInventory();
        await Frames(2);
        Input.ActionPress(InputActions.DebugGodmode);
        await Frames(3);
        Input.ActionRelease(InputActions.DebugGodmode);
        await Frames(2);
        bool menuQuiet = P.InventoryOpen && !DebugSettings.GodmodePreset;
        if (P.InventoryOpen) P.ToggleInventory();
        await Frames(2);

        P.DebugUi.ToggleGodmode();
        bool again = DebugSettings.GodmodePreset && c.PairUnlocked(ElementPair.A) && !P.ChildMode;
        P.DebugUi.ToggleGodmode();
        bool idempotent = !DebugSettings.GodmodePreset && c.PairUnlocked(ElementPair.A) && P.ChildMode
                          && P.Caster.Abilities.Contains("elec_load");   // v9: Load is back by Oriid's card 12/03 (was parked, so the old check said absent)

        if (P.ChildMode) P.SetChildMode(false);
        if (P.Embodied.Active) P.EndEmbodied();
        c.AbortCast();
        ReleaseAll();
        DebugSettings.Reset();
        await Frames(2);

        Check(locked && damaged && spent && button && preset && safe && freeCast && stam && timed && infiniteEmb
              && restored && mortal && buttonOff && noRepeat && f1Off && menuQuiet && again && idempotent,
            "v7.2 F1 and the F2 Debug Godmode row are one preset. Off restores the cheats and the body, and the pairs stay unlocked",
            $"locked={locked} dmg={damaged} spent={spent} button={button}/{buttonOff} preset={preset} safe={safe} free={freeCast} stam={stam} time={timed} emb={infiniteEmb} restored={restored} mortal={mortal} hold={noRepeat} f1={f1Off} menu={menuQuiet} again={again} idem={idempotent}", "debug");

        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        await Place(new Vector3(0f, 0.05f, 32f), 0f, 6);
        P.AimAt(P.GlobalPosition + Vector3.Up * 40f);
        await Frames(2);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(100);
        float early = c.AimedRange;
        int fillsEarly = ChargeLedger.Completions;
        bool earlyOk = c.AimPreviewVisible && early >= Constants.AimedTeleportStart - 0.1f && early < 40f;
        await Frames(90);
        float mid = c.AimedRange;
        bool midOk = mid > early + 15f && mid < 90f;
        await Frames(110);
        float end = c.AimedRange;
        int fillsEnd = ChargeLedger.Completions;
        bool endOk = end > 99f && end <= Constants.AimedTeleportMax + 0.01f && fillsEnd > fillsEarly && end >= mid;
        await Frames(20);
        bool capped = Mathf.Abs(c.AimedRange - Constants.AimedTeleportMax) < 0.05f;
        var airShown = c.AimPreviewPoint;
        string airMark = c.AimPreviewMark;
        var airFrom = P.GlobalPosition;
        Input.ActionRelease(InputActions.HandRight);
        await Frames(14);
        float airTravel = airFrom.DistanceTo(c.LastTeleportTo);
        bool airCast = c.LastComboName == "Aimed teleport" && (c.LastTeleportTo - airShown).Length() < 0.75f
                       && airTravel > 90f && c.LastLightstepAirborne && airMark == "air";
        Input.ActionRelease(InputActions.HandLeft);
        c.AbortCast();
        ReleaseAll();
        await Frames(4);

        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(100);
        float restart = c.AimedRange;
        bool restartOk = c.AimPreviewVisible && restart < 40f && restart >= Constants.AimedTeleportStart - 0.1f;
        if (!P.InventoryOpen) P.ToggleInventory();
        await Frames(4);
        bool cancelled = !c.AimPreviewVisible && Mathf.Abs(c.AimedRange - Constants.AimedTeleportStart) < 0.1f && !c.IsCharging;
        if (P.InventoryOpen) P.ToggleInventory();
        await Frames(3);
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(3);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(100);
        bool restarted = c.AimPreviewVisible && c.AimedRange < 40f;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        c.AbortCast();
        ReleaseAll();
        await Frames(3);

        await Place(new Vector3(0f, 0.05f, 36f), 0f, 4);
        c.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(40);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(14);
        bool flash = c.LastComboName == "Flash Step" && c.LastLightstepDistance <= Constants.FlashStepMax + 0.05f
                     && c.LastLightstepDistance > 0.4f && Mathf.Abs(Constants.FlashStepMax - 5f) < 0.001f
                     && Mathf.Abs(Constants.RadiantRange - 80f) < 0.001f && Mathf.Abs(Constants.AimedTeleportMax - 100f) < 0.001f;
        Input.ActionRelease(InputActions.HandLeft);
        c.AbortCast();
        ReleaseAll();
        ChargeLedger.Reset();
        await Frames(2);

        Check(earlyOk && midOk && endOk && capped && airCast && restartOk && cancelled && restarted && flash,
            "v7.2 The aimed teleport opens at 25 m and reaches 100 m over 3 s from the dual-heavy start. A fill does not restart it. Flash Step stays 5 m",
            $"early={early:0.0} mid={mid:0.0} end={end:0.0} fills={fillsEarly}->{fillsEnd} air={airCast}/{airTravel:0.0} restart={restart:0.0} cancel={cancelled} again={restarted} flash={flash}/{c.LastLightstepDistance:0.00}", "powers");

        await V72Room();
        await V72DummyReset();
        await V72PowerRestore();
        await V73Rest();
        await V74Melee();
        await V74Manager();
        await V74PowerDual();
        await V74Hoarfrost();
        await V74Aqua();
        await V74Volt();
        await V74StageA();
        await Ws0Tests();
        await Ws0bTests();
        await BreakBayTests();
        await V74CastClock();
        await V74Audit();
        await V74ResetCasts();
        await V74BeamFixes();
        await V74Jumps();
        await V75TwoHand();
        await V75S2Gaps();
        bool shots = Remiris.Debugging.TestRoom.ShotDirectory().Contains("screenshots");
        Remiris.Debugging.TestRoom.WriteArtifactShots = true;
        bool flagged = Remiris.Debugging.TestRoom.ShotDirectory() == "/opt/cursor/artifacts";
        Remiris.Debugging.TestRoom.WriteArtifactShots = false;
        Check(shots && flagged,
            "v7.6 Test room screenshots default to user://screenshots and use the artifact folder only when asked",
            $"dir={Remiris.Debugging.TestRoom.ShotDirectory()} flagged={flagged}", "debug");
        await V76SessionLog();
        await V78Seed();
        await V75Hygiene();
        await V79Health();
        await V41AiGym();
        await V75AiLive();
        await V75AiMenu();
        await V75LiveBrain();
        await V5Comfort();
        await V6Feel();
        await V75MoveGym();
        await V6bFeel();
        await V75Bay();
        await V75CastRead();
        await V75Scene();
        await V75Spirit();
        await V75Weight();
        await V75Soul();
        await V75Encounter();
        await V79BreathContrast();
    }

    async Task V72DummyReset()
    {
        var d = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<Remiris.World.TrainingDummy>();
        d.Position = new Vector3(70f, 0.2f, 70f);
        d.RespawnDelay = 0.2f;
        _main.AddChild(d);
        await Frames(2);
        var host = Remiris.World.StatusHost.FindOn(d);
        float damp0 = d.LinearDamp;
        host.Apply(Remiris.World.StatusIds.Wet);
        host.Apply(Remiris.World.StatusIds.Burn);
        host.Apply(Remiris.World.StatusIds.Frozen);
        host.Apply(Remiris.World.StatusIds.Charged, 3);
        host.Apply(Remiris.World.StatusIds.Bound);
        host.Apply(Remiris.World.StatusIds.Stunned);
        bool loaded = host.Has(Remiris.World.StatusIds.Wet) && host.Has(Remiris.World.StatusIds.Burn)
                      && host.Has(Remiris.World.StatusIds.Frozen) && host.Stacks(Remiris.World.StatusIds.Charged) >= 1
                      && host.Has(Remiris.World.StatusIds.Bound) && host.Has(Remiris.World.StatusIds.Stunned)
                      && d.LinearDamp > damp0 + 0.01f && d.Freeze;
        d.Health.Damage(10000f, d);
        await Frames(2);
        bool down = d.Health.IsDead && host.Active.Count == 0 && !d.Freeze && Mathf.IsEqualApprox(d.LinearDamp, damp0) && !ParticlesOn(d);
        await Frames(20);
        bool up = !d.Health.IsDead && d.Health.Current >= d.Health.MaxHealth - 0.1f && host.Active.Count == 0 && !d.Freeze && !ParticlesOn(d);
        host.Apply(Remiris.World.StatusIds.Wet);
        bool fresh = !d.Health.IsDead && host.Has(Remiris.World.StatusIds.Wet) && !host.Has(Remiris.World.StatusIds.Burn) && !host.Has(Remiris.World.StatusIds.Frozen);
        d.Health.Damage(10000f, d);
        await Frames(2);
        bool again = d.Health.IsDead && host.Active.Count == 0 && !host.Has(Remiris.World.StatusIds.Wet);
        d.QueueFree();
        await Frames(2);
        Check(loaded && down && up && fresh && again,
            "v7.2 A downed dummy drops every status it owns, including freeze, damp, and particles, and a later hit can apply a new one",
            $"loaded={loaded} down={down} up={up} fresh={fresh} again={again} damp0={damp0:0.00}", "combat");
    }

    static bool ParticlesOn(Node body)
    {
        foreach (var c in body.GetChildren())
            if (c is GpuParticles3D p && p.Emitting) return true;
        return false;
    }

    static int ConfigCount(Node room)
    {
        int n = 0;
        foreach (var c in room.GetChildren()) if (c.Name.ToString().StartsWith("Config_")) n++;
        return n;
    }

    async Task V72Room()
    {
        var room = _main.GetNode<Remiris.Debugging.TestRoom>("TestRoom");
        room.EnsureShell();
        await Frames(2);
        var space = P.GetWorld3D().DirectSpaceState;
        var skip = new Godot.Collections.Array<Rid> { P.GetRid() };
        using var up = PhysicsRayQueryParameters3D.Create(new Vector3(120f, 20f, 120f), new Vector3(120f, 420f, 120f));
        up.Exclude = skip;
        var upHit = space.IntersectRay(up);
        using var east = PhysicsRayQueryParameters3D.Create(new Vector3(120f, 2f, 120f), new Vector3(420f, 2f, 120f));
        east.Exclude = skip;
        var eastHit = space.IntersectRay(east);
        bool shell = upHit.Count > 0 && ((Vector3)upHit["position"]).Y > 290f && ((Vector3)upHit["position"]).Y < 310f
                     && eastHit.Count > 0 && ((Vector3)eastHit["position"]).X > 148f && ((Vector3)eastHit["position"]).X < 156f;

        if (!DebugSettings.GodmodePreset) P.DebugUi.ToggleGodmode();
        bool armed = DebugSettings.GodmodePreset && P.Caster.PairUnlocked(ElementPair.A);
        room.OpenPanel();
        await Frames(2);
        int casts = P.Caster.CastsFired;
        Input.ActionPress(InputActions.HandLeft);
        await Frames(4);
        bool quiet = Remiris.Debugging.TestRoomPanel.IsOpen && P.Caster.CastsFired == casts && !P.Caster.IsCharging;
        Input.ActionRelease(InputActions.HandLeft);
        bool densityLabel = false, narrativeLabel = false, windLabel = false;
        // 12/11 menus overhaul: rows that are not built are hidden (still disabled), and the dead "wind unavailable" line is gone
        foreach (var n in room.Panel.FindChildren("*", "Button", true, false))
        {
            if (n is not Button b) continue;
            if (b.Text.StartsWith("Density Lab") && b.Disabled && !b.Visible) densityLabel = true;
            if (b.Text.StartsWith("Narrative Stage") && b.Disabled && !b.Visible) narrativeLabel = true;
        }
        windLabel = !System.Linq.Enumerable.Any(System.Linq.Enumerable.OfType<Label>(room.Panel.FindChildren("*", "Label", true, false)), l => l.Text.Contains("wind") && l.Text.Contains("unavailable"));
        room.Panel.Close();

        bool course = room.Select("movement") && room.GetNodeOrNull<Node3D>("Config_movement/LowCeiling") is { } lip
                      && lip.Position.Y - 0.3f - Remiris.Debugging.TestRoom.FloorTop > Constants.CrouchHeight
                      && lip.Position.Y - 0.3f - Remiris.Debugging.TestRoom.FloorTop < Constants.CapsuleHeight
                      && room.SpawnedBodies >= 4;
        bool combat = room.Select("combat") && room.GetNodeOrNull("Config_combat/CombatDummy") != null;
        bool cleared = room.ClearRoom();
        await Frames(2);
        bool empty = cleared && room.CurrentId == "empty" && room.GetNodeOrNull("Config_combat/CombatDummy") == null && room.SpawnedBodies == 0;
        bool tele = room.Select("teleport");
        var stake = room.GetNodeOrNull<Node3D>("Config_teleport/Range100");
        var stake25 = room.GetNodeOrNull<Node3D>("Config_teleport/Range25");
        var stake50 = room.GetNodeOrNull<Node3D>("Config_teleport/Range50");
        float FromPad(Node3D n)
        {
            if (n == null) return -1f;
            var p = n.GlobalPosition;
            var s = Remiris.Debugging.TestRoom.SetupPad;
            return new Vector3(p.X - s.X, 0f, p.Z - s.Z).Length();
        }
        bool hundred = tele && stake != null && Mathf.Abs(FromPad(stake) - 100f) < 1.5f
                       && stake25 != null && Mathf.Abs(FromPad(stake25) - 25f) < 1.5f
                       && stake50 != null && Mathf.Abs(FromPad(stake50) - 50f) < 1.5f;
        bool reset = room.ResetArea() && room.GetNodeOrNull("Config_teleport/Range100") != null;
        bool denied = !room.Select("density") && !room.Select("narrative") && !room.Select("wind") && room.CurrentId == "teleport";
        bool element = room.Select("elements", "Volt") && room.ElementId == "Volt" && room.GetNodeOrNull("Config_elements/ElementDummy") != null;
        bool kept = armed && DebugSettings.GodmodePreset && P.Caster.PairUnlocked(ElementPair.A) && !DebugSettings.Noclip;
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad + new Vector3(1.2f, 0f, 0.5f), 1.4f);
        P.Cam.SetPitch(0.45f);
        room.OpenPanel();
        await Frames(2);
        var held = P.GlobalPosition;
        float heldYaw = P.Rotation.Y;
        Input.ParseInputEvent(new InputEventAction { Action = "ui_down", Pressed = true });
        Input.ParseInputEvent(new InputEventMouseMotion { Relative = new Vector2(120f, 16f) });
        Input.ActionPress(InputActions.MoveForward);
        Input.ActionPress(InputActions.HandLeft);
        Input.ParseInputEvent(new InputEventJoypadMotion { Axis = Godot.JoyAxis.RightX, AxisValue = 1f, Device = 0 });
        await Frames(4);
        bool browsed = P.GlobalPosition.DistanceTo(held) < 0.08f
                       && Mathf.Abs(Mathf.AngleDifference(P.Rotation.Y, heldYaw)) < 0.03f
                       && !P.Caster.IsCharging && P.Caster.CastsFired == casts;
        Input.ActionRelease(InputActions.MoveForward);
        Input.ActionRelease(InputActions.HandLeft);
        int idx = room.Panel.Index;
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.DpadDown, Pressed = true, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.DpadDown, Pressed = false, Device = 0 });
        await Frames(1);
        bool padNav = room.Panel.Index != idx;
        for (int i = 0; i < 12 && room.Panel.Index != 1; i++) room.Panel.Move(1);
        room.Panel.Confirm();
        await Frames(3);
        var lipNear = room.GetNodeOrNull<Node3D>("Config_movement/LowCeiling");
        var stepNear = room.GetNodeOrNull<Node3D>("Config_movement/Step0");
        float FromPadNode(Node3D n)
        {
            if (n == null) return -1f;
            var p = n.GlobalPosition;
            var s = Remiris.Debugging.TestRoom.SetupPad;
            return new Vector3(p.X - s.X, 0f, p.Z - s.Z).Length();
        }
        bool closeCourse = lipNear != null && stepNear != null && FromPadNode(stepNear) > 4f && FromPadNode(stepNear) < 16f && FromPadNode(lipNear) > 6f && FromPadNode(lipNear) < 22f;
        for (int i = 0; i < 12 && room.Panel.Index != 2; i++) room.Panel.Move(1);
        room.Panel.Confirm();
        await Frames(3);
        var dummyNear = room.GetNodeOrNull<Node3D>("Config_combat/CombatDummy");
        bool closeCombat = dummyNear != null && FromPadNode(dummyNear) > 6f && FromPadNode(dummyNear) < 18f;
        bool one = room.CurrentId == "combat" && ConfigCount(room) == 1;
        Vector3 fwd = -P.GlobalTransform.Basis.Z;
        var flat = new Vector3(fwd.X, 0f, fwd.Z);
        var courseDir = new Vector3(0f, 0f, 1f);
        float face = flat.LengthSquared() < 0.0001f ? 0f : flat.Normalized().Dot(courseDir);
        bool kioskStill = room.GetNodeOrNull<Node3D>("AreaKiosk") == null;
        bool nearPad = P.GlobalPosition.DistanceTo(Remiris.Debugging.TestRoom.SetupPad) < 0.45f;
        bool faced = P.GlobalPosition.DistanceTo(Remiris.Debugging.TestRoom.SetupPad) < 0.45f && face > 0.95f && Mathf.Abs(P.Cam.Pitch) < 0.05f
                     && Remiris.Debugging.TestRoomPanel.IsOpen && nearPad
                     && closeCourse && closeCombat && kioskStill;
        bool stillKept = DebugSettings.GodmodePreset && P.Caster.PairUnlocked(ElementPair.A);
        room.Panel.Close();
        P.Movement.Teleport(new Vector3(220f, 1f, 40f), 0f);
        await Frames(3);
        bool back = P.GlobalPosition.DistanceTo(Remiris.Debugging.TestRoom.SetupPad) < 2.5f;
        if (DebugSettings.GodmodePreset) P.DebugUi.ToggleGodmode();
        room.ClearRoom();
        if (P.ChildMode) P.SetChildMode(false);
        P.Caster.AbortCast();
        ReleaseAll();
        Check(shell && quiet && densityLabel && narrativeLabel && windLabel && course && combat && empty && hundred && reset && denied && element && kept && back,
            "v7.2 The test room is a 300 m cube. One configuration at a time. Clear returns to the empty shell and does not drop Debug Godmode unlocks",
            $"shell={shell} quiet={quiet} labels={densityLabel}/{narrativeLabel}/{windLabel} course={course} combat={combat} empty={empty} range={hundred} reset={reset} denied={denied} element={element} kept={kept} back={back}", "hud");
        Check(browsed && padNav && one && faced && stillKept,
            "v7.4 Choosing a test-room module leaves the player on the setup pad facing the nearby course. Browsing does not move, turn, or cast. The physical kiosk is gone",
            $"browsed={browsed} pad={padNav} one={one} faced={faced} face={face:0.00} course={closeCourse} combat={closeCombat} kiosk={kioskStill} kept={stillKept}", "hud");
    }
}
