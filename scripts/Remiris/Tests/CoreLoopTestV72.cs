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
    }
}
