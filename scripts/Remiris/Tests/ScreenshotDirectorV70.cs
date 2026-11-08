using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.UI;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    /// <summary>
    /// Bare floor plus player.tscn. Not main.tscn and not the plaza.
    /// play_playercam_* : physics on, both triggers held, the player's own camera. Hand RuneSeals only.
    /// play_closecam_* : same seals, a side camera. Supplementary, not the gameplay view.
    /// seeded_* : charges written in, one physics step, same side camera. Layout, not gameplay.
    /// </summary>
    /// <summary>Playable main.tscn, the player's own camera. Not the bare-floor harness.</summary>
    async Task V71MainShots()
    {
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        P.Hud.Visible = false;
        P.HelpVisible = false;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, false);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        P.Movement.Teleport(new Vector3(0f, 0.05f, 18f), 0f);
        P.Cam?.Camera?.MakeCurrent();
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        Input.ActionPress(InputActions.HandLeft);
        for (int i = 0; i < 190; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var charging = Grab();
        SaveBoth(charging, "v71_main_playercam_charging_left.png");
        GD.Print($"[v71-shot] main.tscn player camera, live left charge sec={P.Caster.ChargeSecondsOf(Hand.Left):0.00} hand={P.Caster.LeftHandSeal.Visible} stored={P.Caster.LeftHandSeal.Stored}");
        Input.ActionPress(InputActions.Stealth);
        await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        Input.ActionRelease(InputActions.Stealth);
        for (int i = 0; i < 4; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        Input.ActionRelease(InputActions.HandLeft);
        for (int i = 0; i < 6; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var stored = Grab();
        SaveBoth(stored, "v71_main_playercam_stored_left.png");
        GD.Print($"[v71-shot] main.tscn player camera, stored left bank={P.Caster.ChargeBanked} sec={P.Caster.BankedSecondsOf(Hand.Left):0.00} hand={P.Caster.LeftHandSeal.Visible} dashed={P.Caster.LeftHandSeal.Stored} floor={P.Caster.ChargeSeal.Stored} msg={P.LastMessage}");

        P.Caster.AbortCast();
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var wall = new StaticBody3D { Position = new Vector3(0f, 1.2f, 12f) };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6f, 3f, 0.4f) } });
        wall.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(6f, 3f, 0.4f) } });
        _main.AddChild(wall);
        P.Movement.Teleport(new Vector3(0f, 0.05f, 18f), 0f);
        P.AimAt(new Vector3(0f, 1f, 8f));
        await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        for (int i = 0; i < 110; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var aim = Grab();
        SaveBoth(aim, "v71_main_playercam_teleport_marker.png");
        GD.Print($"[v71-shot] main.tscn player camera, marker={P.Caster.AimPreviewVisible} mark={P.Caster.AimPreviewMark} at={P.Caster.AimPreviewPoint}");

        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        if (P.Embodied.Active) P.EndEmbodied();
        P.Hud.Visible = true;
        P.HelpVisible = false;
        P.Caster.SetHands(Polarity.Luminous, Polarity.Gravitational);
        P.Movement.Teleport(new Vector3(0f, 0.05f, 18f), 0f);
        P.Cam?.Camera?.MakeCurrent();
        P.Hud.Picker.Open(Hand.Right);
        P.Hud.Picker.Point(Remiris.UI.PolarityPicker.DirectionOf(Remiris.Shared.Elements.WheelIndex(Polarity.Electrostatic)));
        for (int i = 0; i < 200; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var wheel = Grab();
        SaveBoth(wheel, "v71_main_playercam_wheel_hands.png");
        GD.Print($"[v71-shot] main.tscn player camera, wheel L={P.Hud.Picker.MarkedLeftSlot} R={P.Hud.Picker.MarkedRightSlot} hover={P.Hud.Picker.MarkedHover} gap={P.Hud.Picker.MarkedLeftAt.DistanceTo(P.Hud.Picker.MarkedRightAt):0.0}");
        P.Hud.Picker.Close();

        var mark = new StaticBody3D { Position = new Vector3(8f, 1.3f, 4f) };
        mark.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.2f, 2.4f, 0.4f) } });
        mark.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.2f, 2.4f, 0.4f) } });
        _main.AddChild(mark);
        P.Movement.Teleport(new Vector3(8f, 0.05f, 12f), 0f);
        P.AimAt(new Vector3(8f, 1.3f, 4f));
        DebugSettings.SightLines = true;
        P.HelpVisible = false;
        for (int i = 0; i < 8; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var aimLine = Grab();
        SaveBoth(aimLine, "v71_main_playercam_head_aim_line.png");
        var sight = P.GetNode<Remiris.Debugging.SightLines>("SightLines");
        var drawnEye = sight.GlobalTransform * sight.EyeStartLocal;
        GD.Print($"[v71-shot] head aim line eye={P.Caster.EyeOrigin()} drawn={drawnEye} hit={sight.EyeEndWorld} local={sight.EyeStartLocal}");
        DebugSettings.SightLines = false;
    }

    async Task V72Shots()
    {
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.HelpVisible = false;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        P.Movement.Teleport(new Vector3(6f, 0.05f, 14f), 0f);
        P.Cam?.Camera?.MakeCurrent();
        for (int i = 0; i < 4; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveBoth(Grab(), "v72_main_playercam_oriid_body.png");
        var bodyMat = P.GetNode<MeshInstance3D>("Visual/Body").GetActiveMaterial(0) as StandardMaterial3D;
        GD.Print($"[v72-shot] body={bodyMat?.AlbedoColor.ToHtml(false)} shade={bodyMat?.ShadingMode} emission={bodyMat?.EmissionEnabled}");
        P.ToggleSettings();
        for (int i = 0; i < 8; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveBoth(Grab(), "v72_main_playercam_controls.png");
        if (P.SettingsOpen) P.ToggleSettings();
        for (int i = 0; i < 6; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        StanceMode.Toggle();
        Input.ActionPress(InputActions.HandLeft);
        for (int i = 0; i < 20; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveBoth(Grab(), "v72_main_playercam_star_early.png");
        for (int i = 0; i < 70; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveBoth(Grab(), "v72_main_playercam_star_mid.png");
        for (int i = 0; i < 100; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveBoth(Grab(), "v72_main_playercam_star_held.png");
        GD.Print($"[v72-shot] stance={StanceMode.Current} charging={P.Caster.IsChargingHand(Hand.Left)} trace={P.Caster.SealOf(Hand.Left).StarTrace:0.00} fills={ChargeLedger.Completions} build={GameTitle.Build}");
        Input.ActionRelease(InputActions.HandLeft);
        P.Caster.AbortCast();
        int topA = 0, topB = 1;
        float topAy = 1e9f, topBy = 1e9f;
        for (int i = 0; i < Remiris.UI.PolarityPicker.N; i++)
        {
            float y = P.Hud.Picker.MedallionOf(i).Y;
            if (y < topAy) { topBy = topAy; topB = topA; topAy = y; topA = i; }
            else if (y < topBy) { topBy = y; topB = i; }
        }
        P.Caster.SetHands(Remiris.UI.PolarityPicker.ElementAt(topA), Remiris.UI.PolarityPicker.ElementAt(topB));
        P.Hud.Picker.Open(Hand.Right);
        P.Hud.Picker.Point(Remiris.UI.PolarityPicker.DirectionOf(3));
        for (int i = 0; i < 4; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.ProcessFrame);
        SaveBoth(Grab(), "v72_main_playercam_wheel_outward.png");
        P.Caster.SetHands(Polarity.Luminous, Polarity.Luminous);
        P.Hud.Picker.RefreshMarks();
        for (int i = 0; i < 2; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.ProcessFrame);
        SaveBoth(Grab(), "v72_main_playercam_wheel_same.png");
        GD.Print($"[v72-shot] wheel top {topA}/{topB} L={P.Hud.Picker.MarkedLeftAt} R={P.Hud.Picker.MarkedRightAt} gap={P.Hud.Picker.MarkedLeftAt.DistanceTo(P.Hud.Picker.MarkedRightAt):0.0}");
        P.Hud.Picker.Close();
        P.Caster.AbortCast();
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        for (int i = 0; i < 8; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        P.Movement.Teleport(new Vector3(0f, 0.05f, 32f), 0f);
        P.AimAt(new Vector3(0f, 0.02f, 24f));
        for (int i = 0; i < 4; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        for (int i = 0; i < 120; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveBoth(Grab(), "v72_main_playercam_tp_ground.png");
        GD.Print($"[v72-shot] ground mark={P.Caster.AimPreviewMark} at={P.Caster.AimPreviewPoint} supported={P.Caster.AimPreviewSupported}");
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        for (int i = 0; i < 6; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var airPanel = new StaticBody3D { Position = new Vector3(6f, 4.2f, 8f) };
        airPanel.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.6f, 1.6f, 0.3f) } });
        airPanel.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.6f, 1.6f, 0.3f) } });
        _main.AddChild(airPanel);
        P.Movement.Teleport(new Vector3(6f, 0.05f, 14f), 0f);
        P.AimAt(new Vector3(6f, 4.2f, 8f));
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        for (int i = 0; i < 110; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveBoth(Grab(), "v72_main_playercam_tp_air.png");
        GD.Print($"[v72-shot] air mark={P.Caster.AimPreviewMark} at={P.Caster.AimPreviewPoint} dot={P.Caster.AimPreviewHasGround}/{P.Caster.AimPreviewGround}");
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        airPanel.QueueFree();
        for (int i = 0; i < 4; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var roof = new StaticBody3D { Position = new Vector3(6f, 1.65f, 11f) };
        roof.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4f, 0.4f, 6f) } });
        roof.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(4f, 0.4f, 6f) } });
        _main.AddChild(roof);
        P.Movement.Teleport(new Vector3(6f, 0.05f, 18f), 0f);
        P.AimAt(new Vector3(6f, 0.02f, 11f));
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        for (int i = 0; i < 110; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveBoth(Grab(), "v72_main_playercam_tp_blocked.png");
        GD.Print($"[v72-shot] blocked mark={P.Caster.AimPreviewMark} at={P.Caster.AimPreviewPoint}");
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        roof.QueueFree();
        P.DebugUi.ToggleGodmode();
        P.DebugUi.Toggle();
        for (int i = 0; i < 4; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.ProcessFrame);
        SaveBoth(Grab(), "v72_main_playercam_debug_godmode.png");
        GD.Print($"[v72-shot] godmode={DebugSettings.GodmodePreset} adult={P.ChildMode == false} label={P.DebugUi.Buttons["godmode"].Text}");
        P.DebugUi.ToggleGodmode();
        P.DebugUi.Toggle();
        P.HelpVisible = false;
        if (P.Hud != null)
        {
            P.Hud.SetProcess(false);
            foreach (var child in P.Hud.GetChildren())
                if (child is CanvasItem item) item.Visible = false;
        }
        TitleScreen.DryRun = true;
        SceneSwitcher.DryRun = true;
        var title = GD.Load<PackedScene>(SceneSwitcher.TitlePath).Instantiate<TitleScreen>();
        AddChild(title);
        for (int i = 0; i < 6; i++) await ToSignal(P.GetTree(), SceneTree.SignalName.ProcessFrame);
        SaveBoth(Grab(), "v72_main_playercam_title_menu.png");
        title.TestGrounds?.GrabFocus();
        Remiris.Debugging.TestRoom.CaptureShot = "v72_main_playercam_menu_room.png";
        TitleScreen.DryRun = false;
        SceneSwitcher.DryRun = false;
        title.TestGrounds?.EmitSignal(Godot.BaseButton.SignalName.Pressed);
        GD.Print($"[v72-shot] menu request={title.LastRequest} path={SceneSwitcher.Instance?.LastRequested}");
    }

    async Task V70CircleShots()
    {
        var world = new Node3D { Name = "V70World" };
        AddChild(world);
        world.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-48f, 28f, 0f), LightEnergy = 1.4f });
        world.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.07f, 0.08f, 0.1f) } });
        var floor = new StaticBody3D();
        floor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(40f, 0.4f, 40f) }, Position = new Vector3(0f, -0.2f, 0f) });
        floor.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(40f, 0.4f, 40f) }, Position = new Vector3(0f, -0.2f, 0f) });
        world.AddChild(floor);
        var player = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        world.AddChild(player);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        player.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        player.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        player.Caster.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        player.Hud.Visible = false;
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath("res://screenshots"));

        foreach (var (w, h) in new (int w, int h)[] { (1280, 720), (1920, 1080), (960, 720) })
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, false);
            DisplayServer.WindowSetSize(new Vector2I(w, h));
            GetWindow().Size = new Vector2I(w, h);
            player.SetPhysicsProcess(true);
            Input.ActionRelease(InputActions.HandLeft);
            Input.ActionRelease(InputActions.HandRight);
            await ToSignal(player.GetTree(), SceneTree.SignalName.PhysicsFrame);
            Input.ActionPress(InputActions.HandLeft);
            await ToSignal(player.GetTree(), SceneTree.SignalName.PhysicsFrame);
            for (int i = 0; i < 150; i++) await ToSignal(player.GetTree(), SceneTree.SignalName.PhysicsFrame);
            Input.ActionPress(InputActions.HandRight);
            for (int i = 0; i < 20; i++) await ToSignal(player.GetTree(), SceneTree.SignalName.PhysicsFrame);
            var img = Grab();
            SaveBoth(img, $"v7.0_play_playercam_barefloor_{w}x{h}.png");
            Note(player, img, $"player-camera bare floor + player.tscn (not the plaza) {w}x{h}");

            var close = new Camera3D { Current = true, Fov = 32f };
            world.AddChild(close);
            var leftSeal = player.Caster.LeftHandSeal.GlobalPosition;
            close.GlobalPosition = leftSeal + new Vector3(-1.7f, 0.2f, -0.35f);
            close.LookAt(leftSeal, Vector3.Up);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            RenderingServer.ForceDraw();
            var playClose = Grab();
            SaveBoth(playClose, $"v7.0_play_closecam_barefloor_{w}x{h}.png");
            Note(player, playClose, $"close camera, same bare-floor seals, not the plaza {w}x{h}");

            player.Caster.DebugPresentCharge(3f, 1.25f, dual: true);
            Input.ActionPress(InputActions.HandLeft);
            Input.ActionPress(InputActions.HandRight);
            await ToSignal(player.GetTree(), SceneTree.SignalName.PhysicsFrame);
            leftSeal = player.Caster.LeftHandSeal.GlobalPosition;
            close.GlobalPosition = leftSeal + new Vector3(-1.7f, 0.2f, -0.35f);
            close.LookAt(leftSeal, Vector3.Up);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            RenderingServer.ForceDraw();
            var seeded = Grab();
            SaveBoth(seeded, $"v7.0_seeded_closecam_barefloor_{w}x{h}.png");
            Note(player, seeded, $"seeded layout, close camera, bare floor, not gameplay {w}x{h}");
            close.QueueFree();
            player.Cam.Camera.Current = true;
            Input.ActionRelease(InputActions.HandLeft);
            Input.ActionRelease(InputActions.HandRight);
            await ToSignal(player.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        // Seeded floor brightness at 720p. Player camera, bare floor + player.tscn, not the plaza.
        // Charges are written in. This is not a timed hold and not a canon curve.
        DisplayServer.WindowSetSize(new Vector2I(960, 720));
        GetWindow().Size = new Vector2I(960, 720);
        player.Cam.Camera.Current = true;
        await GroundLevel(player, "low", 0.75f, 0f, false);
        await GroundLevel(player, "mid", 1.5f, 0f, false);
        await GroundLevel(player, "full", 3f, 0f, false);
        await GroundLevel(player, "poolfull", 4f, 4f, true);
        if (player.Caster.TryBankFullCharge())
        {
            Input.ActionRelease(InputActions.HandLeft);
            Input.ActionRelease(InputActions.HandRight);
            await ToSignal(player.GetTree(), SceneTree.SignalName.PhysicsFrame);
            var stored = Grab();
            SaveBoth(stored, "v7.0_ground_ramiri_stored_playercam_barefloor_960x720.png");
            Note(player, stored, "stored Ramiri charge, both floor rings, not focusing, player camera, bare floor + player.tscn, not the plaza");
            for (int i = 0; i < Mathf.CeilToInt((Constants.ChargeBankSeconds + 1.5f) * 60f); i++)
                await ToSignal(player.GetTree(), SceneTree.SignalName.PhysicsFrame);
            var draining = Grab();
            SaveBoth(draining, "v7.0_ground_ramiri_drain_playercam_barefloor_960x720.png");
            Note(player, draining, "Ramiri charge during provisional drain, player camera, bare floor + player.tscn, not the plaza");
        }
    }

    async Task GroundLevel(PlayerController player, string name, float left, float right, bool dual)
    {
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        await ToSignal(player.GetTree(), SceneTree.SignalName.PhysicsFrame);
        player.Caster.AbortCast();
        player.Caster.DebugPresentCharge(left, right, dual);
        if (left > 0f) Input.ActionPress(InputActions.HandLeft);
        if (right > 0f) Input.ActionPress(InputActions.HandRight);
        await ToSignal(player.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var img = Grab();
        SaveBoth(img, $"v7.0_ground_{name}_playercam_barefloor_960x720.png");
        Note(player, img, $"seeded floor {name} player-camera bare floor + player.tscn (not the plaza) fade={player.Caster.ChargeSeal.ShaderFade:0.00}");
    }

    Image Grab()
    {
        RenderingServer.ForceDraw();
        return GetViewport().GetTexture().GetImage();
    }

    static void SaveBoth(Image img, string name)
    {
        img.SavePng("/opt/cursor/artifacts/" + name);
        img.SavePng(ProjectSettings.GlobalizePath("res://screenshots/" + name));
    }

    static void Note(PlayerController player, Image img, string tag)
    {
        var mark = Remiris.UI.CastMarkArt.For(Polarity.Luminous, player.Caster.FocusStateFor(Hand.Left));
        GD.Print($"[v7-seal] {tag} image={img.GetWidth()}x{img.GetHeight()} leftVisible={player.Caster.LeftHandSeal.Visible} rightVisible={player.Caster.SealOf(Hand.Right).Visible} fillL={player.Caster.ChargeFor(Hand.Left):0.00} fillR={player.Caster.ChargeFor(Hand.Right):0.00} stateL={player.Caster.FocusStateFor(Hand.Left)} stateR={player.Caster.FocusStateFor(Hand.Right)} mark={mark != null} leftPos={player.Caster.LeftHandSeal.GlobalPosition}");
    }
}
