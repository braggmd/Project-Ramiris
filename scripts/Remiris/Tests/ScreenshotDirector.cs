using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Inventory;
using Remiris.Player;
using Remiris.Shared;
using Remiris.World;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>Loads main.tscn, stages views and saves PNGs to res://screenshots/. Needs a real (non-headless) renderer.
/// v5: element pairs HUD + wheel, both hands, dual casts, Embodied auras, F2 menu, temperature box.</summary>
public partial class ScreenshotDirector : Node
{
    /// <summary>Trailer capture (-- --no-captions): the clip recorders hide their captions and step counter.</summary>
    public static bool NoCaptions;

    PlayerController P;
    Node3D _main;

    public override async void _Ready()
    {
        DebugSettings.Reset();
        var args = OS.GetCmdlineUserArgs();
        NoCaptions = System.Array.IndexOf(args, "--no-captions") >= 0;
        Remiris.Debugging.TestRoom.ShowMarks = System.Array.IndexOf(args, "--marks") >= 0;   // playtest r3: no "CENTER 0.2 m" in recorded clips
        Remiris.Story.CombatPrompts.Muted = System.Array.IndexOf(args, "--prompts") < 0;   // playtest r3: the tutorial cards stay off recorder captions unless asked for
        if (System.Array.IndexOf(args, "--gate-walk") >= 0) { await GateWalkShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--slice-review") >= 0 || System.Array.IndexOf(args, "--slice-three") >= 0 || System.Array.IndexOf(args, "--slice-two") >= 0) { await SliceReviewShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v70") >= 0) { await V70CircleShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v71") >= 0) { await V71MainShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v72") >= 0) { await V72Shots(); if (string.IsNullOrEmpty(Remiris.Debugging.TestRoom.CaptureShot)) GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--roomnear") >= 0) { await RoomNearShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--f3panel") >= 0) { await F3PanelShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--f3nav") >= 0) { await F3NavShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v73") >= 0) { await V73Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v74") >= 0) { await V74Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--health") >= 0) { await HealthShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--breath") >= 0) { await BreathFramerShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--cast") >= 0) { await CastIndicatorShot(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--bay") >= 0) { await BayShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--fight") >= 0) { await FightShot(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--ai") >= 0) { await AiMenuShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--origin") >= 0) { await OriginShot(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--frost") >= 0) { await FrostShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--aqua") >= 0) { await AquaShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--volt") >= 0) { await VoltShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--stage-a") >= 0) { await StageAShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--ws0") >= 0) { await Ws0Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--ws0b") >= 0) { await Ws0bShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--breakbay") >= 0) { await BreakBayShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--breakbay-retake") >= 0) { await BreakBayRetake(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--pyre-dph") >= 0) { await PyreDualShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--slice-rooms") >= 0) { await SliceRoomShots(); GetTree().Quit(); return; }   // v10 art sweep
        if (System.Array.IndexOf(args, "--audit") >= 0) { await AuditShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--jump") >= 0) { await JumpShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--beams") >= 0) { await BeamShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--wounds") >= 0) { await WoundShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--foes") >= 0) { await FoeShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--powers") >= 0) { await PowerShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--combat-clip") >= 0) { await CombatClip(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--foe-clip") >= 0) { await FoeClip(); GetTree().Quit(); return; }
        if (System.Array.Exists(args, a => a.StartsWith("--keeper-clip"))) { await KeeperClip(); GetTree().Quit(); return; }
        if (System.Array.Exists(args, a => a.StartsWith("--boss-lines-clip"))) { await BossLinesClip(); GetTree().Quit(); return; }
        if (System.Array.Exists(args, a => a.StartsWith("--boss-clip"))) { await BossClip(); GetTree().Quit(); return; }   // playtest r2 R5
        if (System.Array.Exists(args, a => a == "--feel-clip")) { await FeelClip(); GetTree().Quit(); return; }   // v9 movement feel
        if (System.Array.Exists(args, a => a == "--juice-clip")) { await JuiceClip(); GetTree().Quit(); return; }   // combat feel polish
        if (System.Array.Exists(args, a => a == "--tribes-clip")) { await TribesClip(); GetTree().Quit(); return; }   // Beast tribe kits
        if (System.Array.Exists(args, a => a == "--foes-clip")) { await FoesClip(); GetTree().Quit(); return; }   // v9 foe rework
        if (System.Array.IndexOf(args, "--human") >= 0) { await HumanShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--art-swap") >= 0) { await ArtSwapShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--art-city") >= 0) { await ArtCityShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--region-looks") >= 0) { await RegionLooks(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--front-end") >= 0) { await FrontEndShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--festival-art") >= 0) { await FestivalArtShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--act2-art") >= 0) { await Act2ArtShots(); GetTree().Quit(); return; }
        if (System.Array.Exists(args, a => a.StartsWith("--cutscene-stage"))) { await CutsceneStageShots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--foe-lineup") >= 0) { await FoeLineup(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--rig-sheets") >= 0) { await RigSheets(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--showcase") >= 0) { await ShowcaseA(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--showcase-elements") >= 0) { await ShowcaseB(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--showcase-foes") >= 0) { await ShowcaseC(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--showcase-beasts") >= 0) { await ShowcaseD(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--showcase-ai") >= 0) { await ShowcaseAi(); GetTree().Quit(); return; }   // v9 AI r10
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        Input.MouseMode = Input.MouseModeEnum.Visible;
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("res://screenshots"));
        // v6.2.11: --v6210 used to wait out 60 yard frames before it even looked at the flag, and that wait
        // never finished under a software renderer. Shoot as soon as the player exists.
        if (System.Array.IndexOf(args, "--v6210") >= 0) { await Frames(2); await V6210Shots(); GetTree().Quit(); return; }
        await Frames(60);
        P.HelpVisible = false;
        GameSettings.ResetDefaults();
        if (System.Array.IndexOf(args, "--v51") >= 0) { await V51Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v52") >= 0) { await V52Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v53") >= 0) { await V53Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v54") >= 0) { await V54Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v55") >= 0) { await V55Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v56") >= 0) { await V56Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v57") >= 0) { await V57Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--menus") >= 0) { await MenuShots(); GetTree().Quit(); return; }   // 12/09: menu cut-off check
        if (System.Array.IndexOf(args, "--v6") >= 0) { await V6Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v61") >= 0) { await V61Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v621") >= 0) { await V621Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v629") >= 0) { await V629Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v628") >= 0) { await V628Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v627") >= 0) { await V627Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v626") >= 0) { await V626Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v625") >= 0) { await V625Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v624") >= 0) { await V624Shots(); GetTree().Quit(); return; }
        if (System.Array.IndexOf(args, "--v5") < 0) { await V629Shots(); GetTree().Quit(); return; }

        // v5_01: spawn overview, pair HUD + both hands
        P.Movement.Teleport(new Vector3(-1.5f, 0.05f, 6.5f), 0f);
        await Frames(5);
        P.AimAt(new Vector3(0, 0.6f, -3));
        await Frames(30);
        await Shot("v5_01_spawn_pairs_hud_hands.png");

        // v5_02: the radial wheel (3 pairs x 2 sides) open, pointing at Dawnlight
        P.Caster.Select(Polarity.Electrostatic);
        await Frames(4);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.PolarityRadial, Pressed = true });
        await Frames(3);
        Input.ParseInputEvent(new InputEventMouseMotion { Relative = PolarityPicker.DirectionOf(Elements.WheelIndex(Polarity.Luminous)) * 110f });
        await Frames(10);
        await Shot("v5_02_pair_wheel.png");
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.PolarityRadial, Pressed = false });
        await Frames(3);

        // v5_03..: element casts
        var timber = _main.GetNode<Node3D>("Props/CrateTimberYard");
        P.Caster.Select(Polarity.Thermal);
        await AimFrom(new Vector3(8.0f, 0.05f, 13.5f), timber.GlobalPosition);
        await Cast(75); P.Energy.DebugRefill();
        await PhysFrames(20);
        await Cast(75); P.Energy.DebugRefill();
        await Frames(1);
        await Shot("v5_03_pyre_burning_timber.png");

        var dD = _main.GetNode<TrainingDummy>("Dummies/DummyD");
        var post = _main.GetNode<Node3D>("Props/MetalPost");
        P.Caster.Select(Polarity.Electrostatic);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(14.4f, 0.05f, 16.8f), post.GlobalPosition + Vector3.Up * 0.9f);
        await Cast(75);
        await PhysFrames(4);
        await Shot("v5_04_volt_arc_stun.png");

        var ally = _main.GetNode<TrainingDummy>("Dummies/AllyDummy");
        P.Caster.Select(Polarity.Luminous);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(4.5f, 0.05f, 18.5f), ally.GlobalPosition + Vector3.Up * 0.5f);
        await Cast(75);
        await PhysFrames(8);
        await Shot("v5_05_dawnlight_heals_ally.png");
        await PhysFrames(200);

        // dual: second focus into the left hand (v5.1: Volt primary right, Dawnlight left -> chain lightning)
        var inv = P.Inventory;
        inv.Unequip(EquipSlot.LeftHand);   // v5.7: no focus items; both powers live with no weapon drawn
        P.Caster.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(12.5f, 0.05f, 18.5f), dD.GlobalPosition + Vector3.Up);
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
        await PhysFrames(50);
        await Shot("v5_06_dual_focus_charging.png");
        await PhysFrames(25);
        Input.ActionRelease(InputActions.HandLeft); Input.ActionRelease(InputActions.HandRight);
        await PhysFrames(5);
        await Shot("v5_07_dual_combo_burning_shock.png");
        inv.LoadDebugKit();
        P.Caster.Select(Polarity.Kinetic);
        await PhysFrames(120);

        // Embodied auras: one gear view per element, combined into a 3 x 2 sheet
        var sheet = new List<Image>();
        foreach (var el in Elements.WheelOrder)
        {
            P.Embodied.Deactivate();
            P.Caster.Select(el);
            P.Energy.DebugRefill();
            P.Movement.Teleport(new Vector3(-3f, 0.05f, 22f), 0f);
            await PhysFrames(4);
            P.ActivateEmbodied();
            await PhysFrames(30);
            sheet.Add(await GearImage($"{Elements.Name(el)} - {ElementAbilities.EmbodiedOf(el).Name}"));
        }
        P.Embodied.Deactivate();
        SaveSheet(sheet, 3, "v5_08_embodied_auras_all_six.png");

        // Dawnlight Embodied running up the tower face (third-person + side camera)
        P.Caster.Select(Polarity.Luminous);
        P.Energy.DebugRefill();
        P.Movement.Teleport(new Vector3(-24.6f, 0.05f, -32f), Mathf.Pi / 2f);
        P.Cam.SetPitch(0.25f);
        await PhysFrames(4);
        P.ActivateEmbodied();
        Input.ActionPress(InputActions.MoveForward);
        await PhysFrames(55);
        var side = new Camera3D { Fov = 55f };
        _main.AddChild(side);
        side.GlobalPosition = P.GlobalPosition + new Vector3(6.5f, 1.0f, 6.5f);
        side.LookAt(P.GlobalPosition + Vector3.Up * 1.0f, Vector3.Up);
        side.MakeCurrent();
        P.SetPhysicsProcess(false);
        await Frames(4);
        await Shot("v5_09_dawnlight_embodied_wall_climb.png");
        P.SetPhysicsProcess(true);
        side.QueueFree(); P.Cam.Camera.MakeCurrent();
        Input.ActionRelease(InputActions.MoveForward);
        await PhysFrames(120);
        P.Embodied.Deactivate();

        // temperature test box, HOT + COLD zones, HUD body temperature
        P.Caster.Select(Polarity.Kinetic);
        P.Movement.Teleport(new Vector3(-25f, 0.05f, 21f), Mathf.Pi);
        await PhysFrames(180);
        P.Movement.Teleport(new Vector3(-28f, 0.05f, 10.5f), Mathf.Pi);
        P.AimAt(new Vector3(-28f, 0.8f, 18f));
        DebugSettings.ZoneDebugDraw = true;
        await PhysFrames(20);
        await Shot("v5_10_temperature_box.png");
        DebugSettings.ZoneDebugDraw = false;

        // F2 debug menu
        P.Movement.Teleport(new Vector3(-1.5f, 0.05f, 6.5f), 0f);
        await PhysFrames(5);
        P.AimAt(new Vector3(0, 0.6f, -3));
        DebugSettings.ShowFps = true;
        P.ToggleDebugMenu();
        await Frames(8);
        await Shot("v5_11_f2_debug_menu.png");
        P.ToggleDebugMenu();
        DebugSettings.ShowFps = false;
        await Frames(3);

        // inventory with both hand slots: second focus in the left hand
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Inventory, Pressed = true }); await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Inventory, Pressed = false }); await Frames(6);
        var panel = P.Hud.Inventory; var grid = panel.Grid;
        var f2 = inv.Items.First(i => i.Item.Def.Category == Remiris.Items.ItemCategory.Weapon);   // v5.7: no focus item; drag a weapon
        var from = grid.CellCenterGlobal(f2.Pos); var to = panel.LeftHandSlot.CenterGlobal;
        await Mouse(from, true);
        for (int i = 1; i <= 10; i++) await Mouse(from.Lerp(to, i / 10f), null, true);
        await Frames(4);
        await Shot("v5_12_inventory_hand_slots_dragging_focus.png");
        await Mouse(to, false);
        if (inv.LeftHand != f2.Item) inv.EquipTo(f2.Item, EquipSlot.LeftHand);
        await Frames(4);
        await Shot("v5_13_inventory_two_foci.png");
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Inventory, Pressed = true }); await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Inventory, Pressed = false }); await Frames(4);
        P.Caster.Select(Polarity.Electrostatic, Hand.Right);
        await GearShot("v5_14_gear_two_foci.png");

        GetTree().Quit();
    }

    Vector2 _lastMouse;

    // ------------------------------------------------------------------ v5.1 shots
    async Task<Image> View()
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        return GetViewport().GetTexture().GetImage();
    }

    /// <summary>Freeze the player, look from a temporary camera, grab the frame, restore.</summary>
    async Task<Image> SideImage(Vector3 eye, Vector3 look, string caption = null, bool hideHud = true, float fov = 55f)
    {
        P.SetPhysicsProcess(false);
        var cam = new Camera3D { Fov = fov };
        _main.AddChild(cam);
        cam.GlobalPosition = eye; cam.LookAt(look, Vector3.Up); cam.MakeCurrent();
        if (hideHud) P.Hud.Visible = false;
        Label3D cap = null;
        if (caption != null)
        {
            cap = new Label3D { Text = caption, FontSize = 64, OutlineSize = 14, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true };
            _main.AddChild(cap);
            cap.GlobalPosition = look + Vector3.Up * 2.6f;
        }
        await Frames(4);
        var img = await View();
        cap?.QueueFree(); cam.QueueFree(); P.Cam.Camera.MakeCurrent(); P.Hud.Visible = true;
        P.SetPhysicsProcess(true);
        await Frames(2);
        return img;
    }

    async Task<Image> FirstPerson(string caption, Vector3 at)
    {
        Label3D cap = new() { Text = caption, FontSize = 72, OutlineSize = 16, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, Modulate = new Color(1f, 0.95f, 0.8f) };
        _main.AddChild(cap); cap.GlobalPosition = at;
        await Frames(2);
        var img = await View();
        cap.QueueFree();
        return img;
    }

    async Task PairCast(Hand first, int frames, int lead)
    {
        string a = first == Hand.Left ? InputActions.HandLeft : InputActions.HandRight;
        string b = first == Hand.Left ? InputActions.HandRight : InputActions.HandLeft;
        Input.ActionPress(a); await PhysFrames(lead);
        Input.ActionPress(b); await PhysFrames(frames - lead);
        Input.ActionRelease(a); Input.ActionRelease(b);
    }

    async Task V51Shots()
    {
        var inv = P.Inventory;
        var dD = _main.GetNode<TrainingDummy>("Dummies/DummyD");
        var dE = _main.GetNode<TrainingDummy>("Dummies/DummyE");
        inv.Unequip(EquipSlot.LeftHand);
        await PhysFrames(4);

        // v5.1_01: offset dual circles - Pyre (primary right) + Hoarfrost (left) charging, first-person + overhead
        P.Caster.SetHands(Polarity.Kinetic, Polarity.Thermal);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(0f, 0.05f, 22f), new Vector3(0f, 1.0f, 12f));
        Input.ActionPress(InputActions.HandRight); await PhysFrames(10);
        Input.ActionPress(InputActions.HandLeft); await PhysFrames(40);
        var fp = await View();
        var over = await SideImage(P.GlobalPosition + new Vector3(2.2f, 3.6f, 3.4f), P.GlobalPosition + new Vector3(0, 0.6f, -0.6f), "v5.1 dual circles: offset, not stacked");
        Input.ActionRelease(InputActions.HandLeft); Input.ActionRelease(InputActions.HandRight);
        P.Caster.CancelCharge();
        SaveSheet(new List<Image> { fp, over }, 2, "v5.1_01_offset_dual_circles.png");
        await PhysFrames(40);

        // v5.1_02: pair combos sheet (explosion, mist, chain lightning, gravity collapse)
        var shots = new List<Image>();
        P.Caster.Select(Polarity.Thermal, Hand.Right);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(12.5f, 0.05f, 21f), dD.GlobalPosition + Vector3.Up * 0.9f);
        await PairCast(Hand.Right, 70, 10);
        await PhysFrames(4);
        shots.Add(await FirstPerson("Pyre first: THERMAL EXPLOSION", dD.GlobalPosition + new Vector3(0, 4.2f, 0)));
        await PhysFrames(200);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(12.5f, 0.05f, 23f), dD.GlobalPosition + Vector3.Up * 0.9f);
        await PairCast(Hand.Left, 70, 10);
        await PhysFrames(50);
        shots.Add(await FirstPerson("Hoarfrost first: MIST CLOUD (stealth)", dD.GlobalPosition + new Vector3(0, 4.8f, 0)));
        P.Caster.LastZone?.QueueFree();
        await PhysFrames(200);
        P.Caster.Select(Polarity.Electrostatic, Hand.Right);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(13.5f, 0.05f, 21f), dD.GlobalPosition + Vector3.Up * 0.9f);
        await PairCast(Hand.Right, 70, 10);
        await PhysFrames(3);
        shots.Add(await FirstPerson("Volt first: CHAIN LIGHTNING", (dD.GlobalPosition + dE.GlobalPosition) * 0.5f + new Vector3(0, 4.2f, 0)));
        await PhysFrames(200);
        var g1 = _main.GetNode<Node3D>("Props/CrateGrav1"); var g2 = _main.GetNode<Node3D>("Props/CrateGrav2");
        var mid = (g1.GlobalPosition + g2.GlobalPosition) * 0.5f; mid.Y = 0f;
        P.Caster.Select(Polarity.Gravitational, Hand.Right);
        P.Energy.DebugRefill();
        await AimFrom(new Vector3(mid.X, 0.05f, mid.Z + 9f), mid);
        await PairCast(Hand.Right, 50, 8);
        await PhysFrames(30);
        shots.Add(await FirstPerson("Draw first: GRAVITY COLLAPSE -> REPEL", mid + new Vector3(0, 4.5f, 0)));
        await PhysFrames(120);
        SaveSheet(shots, 2, "v5.1_02_pair_combos.png");

        // v5.1_03: settings panel (Toggle / Hold / Release-slow, primary hand)
        inv.LoadDebugKit();
        P.Caster.Select(Polarity.Kinetic);
        P.Movement.Teleport(new Vector3(-1.5f, 0.05f, 6.5f), 0f);
        await PhysFrames(5);
        P.AimAt(new Vector3(0, 0.6f, -3));
        P.ToggleSettings();
        await Frames(8);
        await Shot("v5.1_03_settings_panel.png");
        P.ToggleSettings();
        await Frames(3);

        // v5.1_04: climb yard - sprint run-up on the 6 m block + wall kicks in the shaft
        var climb = new List<Image>();
        P.Movement.Teleport(new Vector3(-46f, 0.05f, 2f), 0f);
        await PhysFrames(10);
        Input.ActionPress(InputActions.MoveForward);
        Input.ActionPress(InputActions.Sprint); await PhysFrames(1); Input.ActionRelease(InputActions.Sprint);
        for (int i = 0; i < 200; i++)
        {
            await PhysFrames(1);
            if (P.GlobalPosition.Z < -10f + Constants.CapsuleRadius + 0.9f) { Input.ActionPress(InputActions.Jump); await PhysFrames(2); Input.ActionRelease(InputActions.Jump); break; }
        }
        for (int i = 0; i < 40 && P.Movement.LastRunUpRise < 2.6f; i++) await PhysFrames(1);
        climb.Add(await SideImage(P.GlobalPosition + new Vector3(7.5f, 0.5f, 3.5f), P.GlobalPosition + Vector3.Up * 0.6f, "SPRINT + SPACE: RUN-UP (6 m max)"));
        await PhysFrames(60);
        Input.ActionRelease(InputActions.MoveForward);
        await PhysFrames(30);
        P.Movement.Teleport(new Vector3(-62.05f, 0.05f, -12f), -Mathf.Pi / 2f);
        await PhysFrames(20);
        for (int i = 0; i < 300; i++)
        {
            if (i % 2 == 0) Input.ActionPress(InputActions.Jump); else Input.ActionRelease(InputActions.Jump);
            await PhysFrames(1);
            if (P.Movement.WallKickCount >= 3 && P.GlobalPosition.Y > 4.5f) break;
        }
        Input.ActionRelease(InputActions.Jump);
        climb.Add(await SideImage(new Vector3(-61.3f, P.GlobalPosition.Y + 1.0f, -3.0f), P.GlobalPosition + Vector3.Up * 0.3f, "WALL KICKS: chain up the shaft"));
        await PhysFrames(120);
        SaveSheet(climb, 2, "v5.1_04_wall_climb.png");
    }

    async Task Mouse(Vector2 canvasPos, bool? pressed, bool dragging = false)
    {
        var at = GetViewport().GetScreenTransform() * canvasPos;
        var rel = at - _lastMouse; _lastMouse = at;
        if (pressed == null)
            Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at, Relative = rel, ButtonMask = dragging ? MouseButtonMask.Left : 0 });
        else
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = pressed.Value, Position = at, GlobalPosition = at, ButtonMask = pressed.Value ? MouseButtonMask.Left : 0 });
        await Frames(2);
    }

    /// <summary>Front three-quarter view of the player via a temporary camera; returns the image (HUD hidden).</summary>
    async Task<Image> GearImage(string caption = null)
    {
        var cam = new Camera3D { Fov = 42f };
        _main.AddChild(cam);
        var basis = P.GlobalBasis;
        var target = P.GlobalPosition + Vector3.Up * 1.25f;
        var eye = target - basis.Z * 4.3f + basis.X * 0.9f + Vector3.Up * 0.45f;
        cam.GlobalPosition = eye;
        cam.LookAt(target, Vector3.Up);
        cam.MakeCurrent();
        P.Hud.Visible = false;
        Label3D cap = null;
        if (caption != null)
        {
            cap = new Label3D { Text = caption, FontSize = 56, OutlineSize = 12, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true };
            _main.AddChild(cap);
            cap.GlobalPosition = P.GlobalPosition + Vector3.Up * 2.2f;
        }
        await Frames(6);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var img = GetViewport().GetTexture().GetImage();
        cap?.QueueFree();
        cam.QueueFree();
        P.Cam.Camera.MakeCurrent();
        P.Hud.Visible = true;
        await Frames(2);
        return img;
    }

    async Task GearShot(string name)
    {
        var img = await GearImage();
        Save(img, name);
    }

    void SaveSheet(List<Image> imgs, int cols, string name)
    {
        int w = imgs[0].GetWidth() / 2, h = imgs[0].GetHeight() / 2, rows = (imgs.Count + cols - 1) / cols;
        var sheet = Image.CreateEmpty(w * cols, h * rows, false, imgs[0].GetFormat());
        for (int i = 0; i < imgs.Count; i++)
        {
            var im = (Image)imgs[i].Duplicate();
            im.Resize(w, h, Image.Interpolation.Lanczos);
            sheet.BlitRect(im, new Rect2I(0, 0, w, h), new Vector2I((i % cols) * w, (i / cols) * h));
        }
        Save(sheet, name);
    }

    async Task AimFrom(Vector3 feet, Vector3 target)
    {
        P.Movement.Teleport(feet, 0f);
        await Frames(8);
        P.AimAt(target); await Frames(2); P.AimAt(target); await Frames(2);
    }

    async Task Cast(int frames, Hand hand = Hand.Right)
    {
        string a = hand == Hand.Left ? InputActions.HandLeft : InputActions.HandRight;
        Input.ActionPress(a);
        await PhysFrames(frames);
        Input.ActionRelease(a);
        await PhysFrames(2);
    }

    async Task PhysFrames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }

    async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }

    async Task Shot(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Save(GetViewport().GetTexture().GetImage(), name);
    }

    static void Save(Image img, string name)
    {
        string path = ProjectSettings.GlobalizePath("res://screenshots/" + name);
        var err = img.SavePng(path);
        GD.Print($"[Screenshot] {path} {img.GetWidth()}x{img.GetHeight()} {err}");
    }
}
