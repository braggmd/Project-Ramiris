using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task RoomNearShots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var room = _main.GetNode<TestRoom>("TestRoom");
        room.Select("movement");
        await Frames(8);
        P.Cam?.Camera?.MakeCurrent();
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        SaveShot("v72_room_movement_ground.png");
        var over = new Camera3D { Current = true, Projection = Camera3D.ProjectionType.Orthogonal, Size = 36f };
        _main.AddChild(over);
        var pad = TestRoom.SetupPad;
        over.GlobalPosition = pad + new Vector3(0f, 24f, 6f);
        over.LookAt(pad + new Vector3(0f, 0f, 10f), Vector3.Back);
        await Frames(2);
        SaveShot("v72_room_movement_overhead.png");
        room.Select("teleport");
        await Frames(4);
        P.Cam?.Camera?.MakeCurrent();
        over.Current = false;
        await Frames(2);
        SaveShot("v72_room_teleport_ground.png");
        GD.Print($"[room-near] stairs={room.GetNode<Node3D>("Config_teleport/Range25").GlobalPosition} hundred={room.GetNode<Node3D>("Config_teleport/Range100").GlobalPosition}");
    }

    async Task F3PanelShots()
    {
        Remiris.Tuning.LiveTuning.DocumentsRootOverride = "/tmp/remiris-f3-shots";
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        int bad = 0;
        foreach (var (w, h, name) in new (int w, int h, string name)[] { (1280, 720, "v72_f3_panel_1280.png"), (960, 540, "v72_f3_panel_960.png") })
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            DisplayServer.WindowSetSize(new Vector2I(w, h));
            GetWindow().Size = new Vector2I(w, h);
            P.TuningUi.Open();
            P.TuningUi.ClearAllTags();
            P.TuningUi.ToggleTag("Combat", true);
            P.TuningUi.ToggleTag("Movement", true);
            P.TuningUi.TagNameField.Text = "Course tags";
            P.TuningUi.TuningNameField.Text = "Yard values";
            var tags = Remiris.Tuning.LiveTuning.SaveTagGroupNew("Course tags", new[] { "Combat", "Movement" });
            var values = Remiris.Tuning.LiveTuning.SaveTuningPresetNew("Yard values");
            P.TuningUi.ShowSavedPreset("Course tags", true);
            P.TuningUi.ShowSavedPreset("Yard values", false);
            await Frames(6);
            SaveShot(name);
            var size = new Vector2(GetViewport().GetVisibleRect().Size.X, GetViewport().GetVisibleRect().Size.Y);
            GD.Print($"[f3-panel] {name} viewport={size} save={tags}/{values} tagDrop={P.TuningUi.TagNameField.Text} rows-follow");
            bad += Fit(P.TuningUi.GetNode<Control>("TuningPanelRoot"), size, name, "panel");
            bad += Fit(P.TuningUi.TagNameField, size, name, "tag name");
            bad += Fit(P.TuningUi.TuningNameField, size, name, "tuning name");
            foreach (var text in new[] { "A/B toggle", "Capture A", "Capture B", "Close", "All", "Clear all tags", "Save as New Preset" })
            {
                int n = 0;
                foreach (var node in P.TuningUi.FindChildren("*", "Button", true, false))
                {
                    if (node is Button b && b.Text == text) { bad += Fit(b, size, name, text + " " + n); n++; }
                }
                if (n == 0) { GD.Print($"[f3-geom] MISSING {text}"); bad++; }
            }
            foreach (var node in P.TuningUi.FindChildren("*", "OptionButton", true, false))
                if (node is OptionButton ob) bad += Fit(ob, size, name, "dropdown " + ob.Text);
            foreach (var node in P.TuningUi.FindChildren("*", "SpinBox", true, false))
                if (node is SpinBox spin) { bad += Fit(spin, size, name, "value"); break; }
            P.TuningUi.Close();
        }
        if (bad > 0) { GD.Print($"[f3-geom] OUTSIDE {bad}"); GetTree().Quit(1); }
    }

    async Task FrostShots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await Frames(6);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.AbortCast();
        P.Caster.SetHands(Polarity.Aqua, Polarity.Kinetic);
        DebugSettings.UnlimitedPowers = true;
        P.Movement.Teleport(new Vector3(0f, 0.05f, -20f), 0f);
        P.AimAt(new Vector3(0f, 1.1f, -12f));
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        cam.GlobalPosition = new Vector3(2.4f, 1.7f, -21.4f);
        cam.LookAt(new Vector3(0.2f, 1.15f, -18.6f), Vector3.Up);
        Input.ActionPress(InputActions.HandRight);
        int grow = 0;
        while (P.Caster.ChargeFor(Hand.Right) < 0.72f && !P.Caster.FlameActive && grow++ < 200)
            await Frames(1);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        await Frames(2);
        SaveShot("v74_ice_shard.png");
        int guard = 0;
        while (!P.Caster.FlameActive && guard++ < 180) await Frames(1);
        await Frames(12);
        SaveShot("v74_frost_thrower.png");
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        var prop = new RigidBody3D { Name = "FreezeProp", Mass = 8f, Position = new Vector3(0f, 0.5f, -14f) };
        prop.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.8f, 0.8f, 0.8f) } });
        prop.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.8f, 0.8f, 0.8f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.45f, 0.62f, 0.78f) },
        });
        prop.AddChild(new StatusHost { Material = MaterialKind.Metal });
        _main.AddChild(prop);
        var wave = HeatWave.SpawnCold(_main, prop.GlobalPosition, 3f);
        int chill = 0;
        var host = StatusHost.FindOn(prop);
        while (host != null && host.Heat > -0.4f && chill++ < 180) await Frames(1);
        cam.GlobalPosition = new Vector3(2.8f, 1.6f, -16.2f);
        cam.LookAt(prop.GlobalPosition + Vector3.Up * 0.2f, Vector3.Up);
        await Frames(2);
        SaveShot("v74_cold_wave.png");
        if (GodotObject.IsInstanceValid(wave)) wave.QueueFree();
        GD.Print($"[frost] shard scale={P.Caster.PyreBallScale(Hand.Right):0.00} heat={host?.Heat:0.00}");
    }

    async Task AquaShots()
    {
        Engine.PhysicsTicksPerSecond = 60;
        Engine.MaxPhysicsStepsPerFrame = 1;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await Frames(6);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.AbortCast();
        P.Caster.SetHands(Polarity.Aqua, Polarity.Aqua);
        DebugSettings.UnlimitedPowers = true;
        LiveTuning.Set("cast.single_cap", Constants.SingleChargeCap, "shot");
        LiveTuning.Set("cast.dual_cap", Constants.DualChargeCap, "shot");
        LiveTuning.Set("cast.dual_heavy_pool", Constants.DualHeavyPool, "shot");
        P.Movement.Teleport(new Vector3(0f, 0.05f, -40f), 0f);
        var ally = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        ally.Name = "AquaShotAlly";
        ally.IsAlly = true;
        ally.Position = new Vector3(0f, 0.2f, -36.2f);
        _main.AddChild(ally);
        ally.AddToGroup("ally");
        ally.Freeze = true;
        P.AimAt(ally.GlobalPosition + Vector3.Up);
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        cam.GlobalPosition = new Vector3(3.2f, 1.6f, -38.4f);
        cam.LookAt(new Vector3(0.2f, 1.1f, -37.2f), Vector3.Up);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        Input.ActionPress(InputActions.HandRight);
        int glowFrames = 0;
        while (P.Caster.ChargeFor(Hand.Right) < 0.4f && !P.Caster.FlameWater && glowFrames++ < 80)
            await Frames(1);
        SaveShot("v74_aqua_heal.png");
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        await Frames(8);
        ally.GlobalPosition = new Vector3(14f, 0.2f, -18f);
        P.AimAt(new Vector3(0f, 1.25f, -33f));
        Input.ActionPress(InputActions.HandRight);
        int guard = 0;
        while (!P.Caster.FlameWater && guard++ < 260) await Frames(1);
        await Frames(6);
        cam.GlobalPosition = new Vector3(3.6f, 1.7f, -38.8f);
        cam.LookAt(new Vector3(0.15f, 1.15f, -34.2f), Vector3.Up);
        SaveShot("v74_aqua_hose.png");
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        await Frames(10);
        ally.GlobalPosition = new Vector3(1.15f, 0.2f, -36.4f);
        P.Lock.PreferAllies = true;
        P.AimAt(ally.GlobalPosition + Vector3.Up);
        P.Lock.Release("shot");
        P.Lock.Acquire();
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        for (int i = 0; i < 24; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        cam.GlobalPosition = new Vector3(3.2f, 1.55f, -38.5f);
        cam.LookAt(P.GlobalPosition + Vector3.Up * 0.9f, Vector3.Up);
        SaveShot("v74_aqua_ward.png");
        Input.ActionRelease(InputActions.HandRight);
        await Frames(14);
        Input.ActionRelease(InputActions.HandLeft);
        P.Caster.AbortCast();
        await Frames(8);
        P.AimAt(new Vector3(0f, 1.2f, -32f));
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        for (int i = 0; i < 200; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        Input.ActionRelease(InputActions.HandRight);
        for (int i = 0; i < 8; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        int heavy = 200;
        AquaDome dome = null;
        foreach (var node in _main.FindChildren("*", "Node3D", true, false))
            if (node is AquaDome ad && GodotObject.IsInstanceValid(ad)) dome = ad;
        if ((dome == null || !GodotObject.IsInstanceValid(dome)) && AquaDome.All.Count > 0)
            foreach (var ad in AquaDome.All)
                if (GodotObject.IsInstanceValid(ad)) dome = ad;
        var domeAt = dome != null && GodotObject.IsInstanceValid(dome) ? dome.GlobalPosition : new Vector3(0f, 1f, -32f);
        ally.GlobalPosition = domeAt + new Vector3(2f, 0f, 1f);
        cam.GlobalPosition = domeAt + new Vector3(14f, 8f, 14f);
        cam.LookAt(domeAt + Vector3.Up * 0.4f, Vector3.Up);
        await Frames(4);
        SaveShot("v74_aqua_dome.png");
        Input.ActionRelease(InputActions.HandLeft);
        GD.Print($"[aqua] glow={P.Caster.AquaGlowOn} hoseGuard={guard} ward={AquaWard.All.Count} heavyFrames={heavy} name={P.Caster.LastComboName} dome={dome != null} at={dome?.GlobalPosition} all={AquaDome.All.Count} r={dome?.Radius:0.0}");
    }

    async Task OriginShot()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        Remiris.Debugging.TestRoom.KeepLegacy = true;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await Frames(8);
        Remiris.Debugging.TestRoom.KeepLegacy = false;
        var room = _main.GetNode<Remiris.Debugging.TestRoom>("TestRoom");
        room.EnsureShell();
        await Frames(8);
        room.ResetPlayer();
        await Frames(12);
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        cam.GlobalPosition = new Vector3(22f, 48f, -40f);
        cam.LookAt(Vector3.Zero, Vector3.Up);
        await Frames(3);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        SaveShot("v74_testroom_zones.png");
        cam.GlobalPosition = new Vector3(48f, 14f, 8f);
        cam.LookAt(new Vector3(30f, 1.5f, 6f), Vector3.Up);
        await Frames(3);
        SaveShot("v74_testroom_parkour.png");
        GD.Print($"[origin] pos={P.GlobalPosition} hud={P.Hud.MotionText.Replace("\n", " | ")}");
    }

    async Task F3NavShots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        Remiris.Tuning.LiveTuning.DocumentsRootOverride = "/tmp/remiris-f3-nav-shots";
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await Frames(4);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        P.TuningUi.Open();
        await Frames(6);
        SaveShot("v74_f3_tags.png");
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.LeftShoulder, Pressed = true, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.LeftShoulder, Pressed = false, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.A, Pressed = true, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.A, Pressed = false, Device = 0 });
        await Frames(3);
        SaveShot("v74_f3_slider.png");
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.B, Pressed = true, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.B, Pressed = false, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = "ui_right", Pressed = true });
        await Frames(1);
        Input.ParseInputEvent(new InputEventAction { Action = "ui_right", Pressed = false });
        await Frames(1);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.A, Pressed = true, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.A, Pressed = false, Device = 0 });
        await Frames(3);
        SaveShot("v74_f3_number.png");
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.B, Pressed = true, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.B, Pressed = false, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = "ui_right", Pressed = true });
        await Frames(1);
        Input.ParseInputEvent(new InputEventAction { Action = "ui_right", Pressed = false });
        await Frames(1);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.A, Pressed = true, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = Godot.JoyButton.A, Pressed = false, Device = 0 });
        await Frames(2);
        Input.ParseInputEvent(new InputEventKey { Pressed = true, Keycode = Key.H, Unicode = 'h' });
        await Frames(2);
        SaveShot("v74_f3_note.png");
        GD.Print($"[f3-nav] groups={string.Join("/", P.TuningUi.TagGroupLabels)} cell={P.TuningUi.PadCell} engaged={P.TuningUi.PadEngaged} note='{P.TuningUi.PadNoteText}'");
        P.TuningUi.Close();
    }

    int Fit(Control c, Vector2 size, string shot, string label)
    {
        if (c == null || !c.IsVisibleInTree()) { GD.Print($"[f3-geom] {shot} hidden {label}"); return 1; }
        var r = c.GetGlobalRect();
        bool ok = r.Position.X >= -1f && r.Position.Y >= -1f && r.End.X <= size.X + 1f && r.End.Y <= size.Y + 1f && r.Size.X >= 8f && r.Size.Y >= 8f;
        GD.Print($"[f3-geom] {shot} {label} x={r.Position.X:0} y={r.Position.Y:0} r={r.End.X:0} b={r.End.Y:0} ok={ok}");
        return ok ? 0 : 1;
    }

    async Task V73Shots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        DebugSettings.UnlimitedPowers = true;
        P.Energy.DebugRefill();
        P.Movement.Teleport(new Vector3(0f, 0.05f, 0f), 0f);
        P.AimAt(new Vector3(0f, 1f, 6f));
        P.Health.SetCurrent(40f);
        var ally = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        ally.Name = "HealAlly";
        ally.IsAlly = true;
        ally.Position = new Vector3(1.2f, 0f, 0.4f);
        _main.AddChild(ally);
        await Frames(2);
        ally.AddToGroup("ally");
        ally.Health.SetCurrent(40f);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.SetHands(Polarity.Aqua, Polarity.Aqua);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(24);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(12);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        cam.GlobalPosition = new Vector3(4.5f, 2.2f, 1.5f);
        cam.LookAt(new Vector3(0.4f, 1f, 0.4f), Vector3.Up);
        await Frames(3);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        SaveShot("v73_aqua_heal.png");
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(110);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(14);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(4);
        var wall = AquaWall.ForOwner(P);
        if (wall != null)
        {
            cam.GlobalPosition = wall.GlobalPosition + new Vector3(3.2f, 1.4f, 2.4f);
            cam.LookAt(wall.GlobalPosition, Vector3.Up);
        }
        await Frames(3);
        SaveShot("v73_aqua_wall.png");
        P.Cam?.Camera?.MakeCurrent();
        cam.Current = false;
        P.TuningUi?.OpenFiltered("Aqua");
        await Frames(4);
        SaveShot("v73_f3_aqua.png");
        P.TuningUi?.Close();
        P.Caster.SetHands(Polarity.Aqua, Polarity.Aqua);
        P.Energy.DebugRefill();
        P.Embodied.TryActivate(P.Energy, Polarity.Aqua);
        await Frames(10);
        cam.Current = true;
        cam.GlobalPosition = new Vector3(3.2f, 1.7f, 2.4f);
        cam.LookAt(P.GlobalPosition + Vector3.Up * 1.1f, Vector3.Up);
        await Frames(3);
        SaveShot("v73_aqua_bubble.png");
        var foe = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        foe.Position = new Vector3(0f, 0f, 3f);
        _main.AddChild(foe);
        await Frames(2);
        P.Health.Damage(24f, foe);
        await Frames(2);
        int bubbleHits = AquaBubble.Live?.Impacts ?? -1;
        SaveShot("v73_aqua_bubble_hit.png");
        P.Embodied.Deactivate();
        foe.QueueFree();
        P.Caster.SetHands(Polarity.Kinetic, Polarity.Kinetic);
        P.AimAt(new Vector3(0f, 1f, 8f));
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(30);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(12);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(3);
        cam.GlobalPosition = new Vector3(3.5f, 2.4f, 2f);
        cam.LookAt(new Vector3(0f, 1f, 6f), Vector3.Up);
        await Frames(2);
        SaveShot("v73_frost_burst.png");
        P.Cam?.Camera?.MakeCurrent();
        cam.Current = false;
        Input.ActionPress(InputActions.MoveForward);
        Input.ActionPress(InputActions.Jump);
        await Frames(12);
        SaveShot("v73_xyz_hud.png");
        Input.ActionRelease(InputActions.MoveForward);
        Input.ActionRelease(InputActions.Jump);
        GD.Print($"[v73] heal={P.Health.Current:0} ally={ally.Health.Current:0} wall={(wall != null)} bubbleHits={bubbleHits} build={GameTitle.Build} hud={P.Hud.MotionText.Replace("\n", " | ")}");
    }

    async Task V74Shots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        Remiris.Debugging.TestRoom.KeepLegacy = false;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        StanceMode.ArmCombat();
        await Frames(8);
        var pad = Remiris.Debugging.TestRoom.SetupPad;
        P.Movement.Teleport(new Vector3(pad.X + 14.4f, Remiris.Debugging.TestRoom.FloorTop + 0.05f, pad.Z + 6f), 0f);
        P.Rotation = new Vector3(0f, Mathf.Pi * 0.5f, 0f);
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        cam.GlobalPosition = pad + new Vector3(14f, 2.6f, 11f);
        cam.LookAt(pad + new Vector3(16.5f, 1.2f, 7f), Vector3.Up);
        await Frames(25);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        SaveShot("v74_yard_tell.png");
        var room = _main.GetNodeOrNull<Remiris.Debugging.TestRoom>("TestRoom");
        room?.OpenPanel();
        await Frames(3);
        SaveShot("v74_manager.png");
        room?.Panel?.Close();
        P.ToggleSettings();
        await Frames(2);
        P.SettingsUi.ShowTab(System.Array.IndexOf(Remiris.UI.SettingsMenu.TabNames, "DEBUG"));
        await Frames(2);
        SaveShot("v74_debug_tab.png");
        if (P.SettingsOpen) P.ToggleSettings();
        P.HelpVisible = false;
        P.Cam?.Camera?.MakeCurrent();
        cam.Current = false;
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.AbortCast();
        P.Caster.SetHands(Polarity.Thermal, Polarity.Aqua);
        Input.ActionPress(InputActions.HandLeft);
        await Frames(50);
        Input.ActionPress(InputActions.HandRight);
        await Frames(18);
        SaveShot("v74_charge_bars.png");
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        if (!P.InventoryOpen) P.ToggleInventory();
        await Frames(2);
        P.Hud.Inventory.FocusEquip(Remiris.Inventory.EquipSlot.Magazine);
        await Frames(2);
        SaveShot("v74_inventory_crystal.png");
        if (P.InventoryOpen) P.ToggleInventory();
        P.HelpVisible = false;
        if (!P.DebugMenuOpen) P.ToggleDebugMenu();
        await Frames(2);
        SaveShot("v74_f2_menu.png");
        if (P.DebugMenuOpen) P.ToggleDebugMenu();
        P.Cam?.Camera?.MakeCurrent();
        var mistAt = P.GlobalPosition + (-P.GlobalBasis.Z) * 8f + Vector3.Up * 1.2f;
        var mist = Remiris.Field.FrostMist.Spawn(_main, mistAt, Remiris.Shared.Constants.HoarfrostDeepRadius, P);
        await Frames(60);
        SaveShot("v74_frost_1s.png");
        await Frames(300);
        SaveShot("v74_frost_6s.png");
        await Frames(90);
        SaveShot("v74_frost_7_5s.png");
        if (GodotObject.IsInstanceValid(mist)) mist.QueueFree();
        await Frames(8);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.AbortCast();
        P.Movement.Teleport(new Vector3(0f, 0.05f, -124f), 0f);
        P.AimAt(new Vector3(0f, 1.2f, -114f));
        cam.Current = true;
        cam.GlobalPosition = new Vector3(6.2f, 2.6f, -128.5f);
        cam.LookAt(new Vector3(0.4f, 1.05f, -116f), Vector3.Up);
        P.Caster.SetHands(Polarity.Aqua, Polarity.Thermal);
        DebugSettings.UnlimitedPowers = true;
        Input.ActionPress(InputActions.HandRight);
        int grow = 0;
        while (P.Caster.ChargeFor(Hand.Right) < 0.7f && !P.Caster.FlameActive && grow++ < 200)
            await Frames(1);
        SaveShot("v74_pyre_fireball.png");
        int guard = 0;
        while (!P.Caster.FlameActive && guard++ < 180) await Frames(1);
        await Frames(10);
        SaveShot("v74_pyre_flame.png");
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        var heatAt = new Vector3(0f, 1f, -116f);
        Remiris.Field.HeatWave.Spawn(_main, heatAt, Remiris.Shared.Constants.PyreHeatRadius);
        await Frames(20);
        SaveShot("v74_pyre_heat.png");
        foreach (var wave in Remiris.Field.HeatWave.All.ToArray())
            if (GodotObject.IsInstanceValid(wave)) wave.QueueFree();
        await Frames(2);
        var nukeAt = new Vector3(0f, 1.2f, -114f);
        Remiris.Field.MiniNuke.Spawn(_main, nukeAt, Remiris.Shared.Constants.PyreNukeRadius, P);
        await Frames(8);
        SaveShot("v74_pyre_nuke.png");
        GD.Print($"[v74] build={GameTitle.Build} manager={Remiris.Debugging.TestRoomPanel.IsOpen} tab={P.SettingsUi.Tab} bars={P.Hud.ChargeRowNames}");
    }

    async Task VoltShots()
    {
        Engine.PhysicsTicksPerSecond = 60;
        Engine.MaxPhysicsStepsPerFrame = 1;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await Frames(6);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.AbortCast();
        P.Caster.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        DebugSettings.UnlimitedPowers = true;
        LiveTuning.Set("cast.single_cap", Constants.SingleChargeCap, "shot");
        LiveTuning.Set("cast.dual_cap", Constants.DualChargeCap, "shot");
        LiveTuning.Set("cast.dual_heavy_pool", Constants.DualHeavyPool, "shot");
        P.Movement.Teleport(new Vector3(0f, 0.05f, -70f), 0f);
        P.AimAt(new Vector3(0f, 1.1f, -62f));
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        cam.GlobalPosition = new Vector3(2.4f, 1.7f, -71.2f);
        cam.LookAt(new Vector3(0.15f, 1.2f, -68.4f), Vector3.Up);
        Input.ActionPress(InputActions.HandRight);
        int grow = 0;
        while (P.Caster.ChargeFor(Hand.Right) < 0.62f && !P.Caster.FlameActive && grow++ < 200)
            await Frames(1);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        await Frames(2);
        SaveShot("v74_volt_arc.png");
        int guard = 0;
        while (!P.Caster.FlameVolt && guard++ < 180) await Frames(1);
        await Frames(10);
        SaveShot("v74_volt_lightning.png");
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        await Frames(4);
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.75f, 0.8f), Metallic = 0.9f, Roughness = 0.3f };
        for (int i = 0; i < 3; i++)
        {
            var body = new RigidBody3D { Name = "ShotMetal" + i, Mass = 4f, Position = new Vector3(-1.2f + i * 1.2f, 0.4f, -64f) };
            body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.45f, 0.45f, 0.45f) } });
            body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.45f, 0.45f, 0.45f) }, MaterialOverride = mat });
            _main.AddChild(body);
            Magnetic.Mark(body);
        }
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int got = 0;
        while (P.Caster.CapturedCount < 3 && got++ < 520)
        {
            var next = Magnetic.All.Find(m => m != null && GodotObject.IsInstanceValid(m) && !m.Captured && m.Subject != null);
            if (next != null) P.AimAt(next.Subject.GlobalPosition + Vector3.Up * 0.2f);
            await Frames(1);
        }
        cam.GlobalPosition = new Vector3(2.2f, 1.8f, -71.4f);
        cam.LookAt(P.GlobalPosition + Vector3.Up * 1.6f, Vector3.Up);
        await Frames(8);
        SaveShot("v74_volt_capture.png");
        var foe = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        foe.Name = "VoltShotDummy";
        foe.Position = new Vector3(0f, 0.1f, -60f);
        _main.AddChild(foe);
        await Frames(2);
        P.AimAt(foe.GlobalPosition + Vector3.Up);
        await Frames(2);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(2);
        SaveShot("v74_volt_rail.png");
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        ReleaseAllShots();
        var scrap = new RigidBody3D { Position = new Vector3(0f, 0.4f, -66f), Mass = 4f };
        scrap.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.3f } });
        scrap.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.3f, Height = 0.6f }, MaterialOverride = mat });
        _main.AddChild(scrap);
        Magnetic.Mark(scrap);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        await Frames(10);
        cam.GlobalPosition = new Vector3(1.6f, 1.55f, -71.6f);
        cam.LookAt(new Vector3(0f, 1.3f, -67f), Vector3.Up);
        await Frames(2);
        SaveShot("v74_volt_detector.png");
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        GD.Print($"[volt] glow={P.Caster.PyreBallScale(Hand.Right):0.00} captured={P.Caster.CapturedCount} detector={P.Caster.DetectorText}");
    }

    async Task AuditShots()
    {
        Engine.PhysicsTicksPerSecond = 60;
        Engine.MaxPhysicsStepsPerFrame = 1;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await Frames(6);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        DebugSettings.UnlimitedPowers = true;
        DebugSettings.GodMode = true;
        var feet = new Vector3(0f, 0.05f, -40f);
        P.Movement.Teleport(feet, 0f);
        var ally = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        ally.Name = "PullAlly";
        ally.AddToGroup("ally");
        ally.Freeze = true;
        _main.AddChild(ally);
        ally.GlobalPosition = feet + new Vector3(0f, 0f, 4.2f);
        P.Caster.SetHands(Polarity.Kinetic, Polarity.Aqua);
        P.AimAt(ally.GlobalPosition + Vector3.Up);
        await Frames(2);
        P.Lock.Release("shot");
        P.Lock.Acquire();
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        cam.GlobalPosition = new Vector3(6.2f, 2.4f, -37.6f);
        cam.LookAt(feet + new Vector3(0f, 1f, 2f), Vector3.Up);
        Input.ActionPress(InputActions.HandRight);
        await Frames(30);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        SaveShot("v74_aqua_pull.png");
        GD.Print($"[aqua-pull] player={P.GlobalPosition} ally={ally.GlobalPosition} pull={P.Caster.AquaPull:0.00} lock={P.Lock.Target == ally}");
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();

        var metalAt = new Vector3(0f, 0.55f, -28f);
        var metal = new RigidBody3D { Name = "CondMetal", Freeze = true, Position = metalAt };
        metal.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.7f, 0.7f, 0.7f) } });
        metal.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.7f, 0.7f, 0.7f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.76f, 0.82f), Metallic = 1f, Roughness = 0.25f },
        });
        metal.AddChild(new StatusHost { Material = MaterialKind.Metal });
        _main.AddChild(metal);
        var foe = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        foe.Name = "CondFoe";
        foe.Freeze = true;
        _main.AddChild(foe);
        foe.GlobalPosition = metalAt + new Vector3(1.15f, -0.4f, 0f);
        await Frames(2);
        var arc = new PyreShot { Volt = true, Charge = 1f, Bar = 0.4f, Point = metal.GlobalPosition, OwnerBody = P, Source = P.Caster };
        P.Caster.DeliverArc(arc, metal, Vector3.Up);
        cam.GlobalPosition = new Vector3(3.4f, 2.2f, -30.2f);
        cam.LookAt(metalAt + new Vector3(0.4f, 0.6f, 0f), Vector3.Up);
        await Frames(2);
        SaveShot("v74_volt_conduct.png");
        GD.Print($"[volt-conduct] conducted={P.Caster.LastConducted} foe={foe.Health.Current:0.0}/{foe.Health.MaxHealth:0.0}");
    }

    async Task PyreDualShots()
    {
        Engine.PhysicsTicksPerSecond = 60;
        Engine.MaxPhysicsStepsPerFrame = 1;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await Frames(6);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.AbortCast();
        P.Caster.SetHands(Polarity.Thermal, Polarity.Thermal);
        DebugSettings.UnlimitedPowers = true;
        DebugSettings.GodMode = true;
        LiveTuning.Set("cast.single_cap", Constants.SingleChargeCap, "shot");
        LiveTuning.Set("cast.dual_cap", Constants.DualChargeCap, "shot");
        LiveTuning.Set("cast.dual_heavy_pool", Constants.DualHeavyPool, "shot");
        var feet = new Vector3(0f, 0.05f, -70f);
        var aim = new Vector3(0f, 1.2f, -58f);
        P.Movement.Teleport(feet, 0f);
        P.AimAt(aim);
        var mark = new MeshInstance3D
        {
            Name = "AimMark",
            Mesh = new SphereMesh { Radius = 0.35f, Height = 0.7f },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.85f, 0.2f), EmissionEnabled = true, Emission = new Color(0.95f, 0.8f, 0.2f) },
            Position = aim,
        };
        var body = new StaticBody3D { Position = aim };
        body.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.4f } });
        _main.AddChild(mark);
        _main.AddChild(body);
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        cam.GlobalPosition = new Vector3(3.4f, 5.6f, -72.4f);
        cam.LookAt(new Vector3(0.2f, 0.4f, -66f), Vector3.Up);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int grow = 0;
        while (P.Caster.ChargeFor(Hand.Right) < 0.48f && grow++ < 220) await Frames(1);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        await Frames(2);
        SaveShot("v74_pyre_dph_50.png");
        GD.Print($"[pyre-dph] half L={P.Caster.ChargeFor(Hand.Left):0.00} R={P.Caster.ChargeFor(Hand.Right):0.00} star={P.Caster.SealOf(Hand.Right).StarTrace:0.00} flame={P.Caster.FlameActive}");
        int full = 0;
        while ((P.Caster.ChargeFor(Hand.Left) < 0.995f || P.Caster.ChargeFor(Hand.Right) < 0.995f) && full++ < 260)
            await Frames(1);
        await Frames(2);
        SaveShot("v74_pyre_dph_100.png");
        GD.Print($"[pyre-dph] full L={P.Caster.ChargeFor(Hand.Left):0.00} R={P.Caster.ChargeFor(Hand.Right):0.00} star={P.Caster.SealOf(Hand.Right).StarTrace:0.00} flame={P.Caster.FlameActive}");
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 8);
        cam.GlobalPosition = new Vector3(5.5f, 3.2f, -66f);
        cam.LookAt(new Vector3(0f, 1.1f, -62f), Vector3.Up);
        SaveShot("v74_pyre_dph_cast.png");
        GD.Print($"[pyre-dph] cast={P.Caster.LastComboName} hit={P.Caster.LastHitPoint} aim={aim} flame={P.Caster.FlameActive}");
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        await Frames(4);

        P.Caster.SetHands(Polarity.Electrostatic, Polarity.Electrostatic);
        P.Movement.Teleport(new Vector3(8f, 0.05f, -70f), 0f);
        var scrap = new RigidBody3D { Name = "ShotScrap", Mass = 4f, Freeze = true, Position = new Vector3(9.2f, 0.45f, -68.2f) };
        scrap.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.4f, 0.4f, 0.4f) } });
        scrap.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.4f, 0.4f, 0.4f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.78f, 0.82f), Metallic = 0.9f },
        });
        _main.AddChild(scrap);
        Magnetic.Mark(scrap);
        var wall = new StaticBody3D { Name = "ShotWall", Position = new Vector3(8f, 1.6f, -62f) };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(5f, 3.2f, 0.4f) } });
        wall.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(5f, 3.2f, 0.4f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.35f, 0.38f, 0.42f) },
        });
        _main.AddChild(wall);
        var foe = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        foe.Name = "BehindWall";
        foe.Position = new Vector3(8f, 0.1f, -56f);
        foe.Freeze = true;
        _main.AddChild(foe);
        await Frames(2);
        P.AimAt(scrap.GlobalPosition);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int got = 0;
        while (P.Caster.CapturedCount < 1 && got++ < 400)
        {
            P.AimAt(scrap.GlobalPosition + Vector3.Up * 0.15f);
            await Frames(1);
        }
        P.AimAt(foe.GlobalPosition + Vector3.Up);
        await Frames(2);
        cam.GlobalPosition = new Vector3(13.5f, 2.6f, -66f);
        cam.LookAt(new Vector3(8f, 1.3f, -62f), Vector3.Up);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 6);
        SaveShot("v74_rail_wall.png");
        GD.Print($"[rail-wall] pieces={P.Caster.LastRailPieces} pierce={P.Caster.LastRailPierce} wall={P.Caster.LastRailWall:0.00} foe={foe.Health.Current:0.0}/{foe.Health.MaxHealth:0.0}");
        Input.ActionRelease(InputActions.HandRight);
    }

    async Task JumpShots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await Frames(8);
        P.Movement.Teleport(new Vector3(0f, 0.05f, 8f), 0f);
        await Frames(10);
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        cam.GlobalPosition = new Vector3(5.4f, 1.45f, 8.6f);
        cam.LookAt(new Vector3(0f, 0.85f, 8f), Vector3.Up);
        Input.ActionPress(InputActions.Jump);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        Input.ActionRelease(InputActions.Jump);
        for (int i = 0; i < 50; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (P.GlobalPosition.Y > 1.6f) break;
        }
        cam.LookAt(P.GlobalPosition + Vector3.Down * 0.4f, Vector3.Up);
        await Frames(2);
        SaveShot("v74_landing_shadow.png");
        GD.Print($"[jump-shadow] feet={P.GlobalPosition.Y:0.00} shadow={P.GetNode<Remiris.Movement.LandingShadow>("LandingShadow").GroundDistance:0.00}");
        Input.ActionRelease(InputActions.Jump);
        P.TuningUi.OpenFiltered("Movement");
        await Frames(4);
        P.TuningUi.RevealRow("jump.buffer_time");
        await Frames(2);
        SaveShot("v74_f3_jump_rows.png");
        P.TuningUi.RevealRow("jump.fall_gravity_mult");
        await Frames(2);
        SaveShot("v74_f3_jump_fall.png");
        P.TuningUi.Close();
    }

    async Task BeamShots()
    {
        Engine.PhysicsTicksPerSecond = 60;
        Engine.MaxPhysicsStepsPerFrame = 1;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await Frames(8);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        DebugSettings.UnlimitedPowers = true;
        var dummy = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<Node3D>();
        dummy.Name = "BeamShotDummy";
        _main.AddChild(dummy);
        dummy.GlobalPosition = new Vector3(0f, 0f, -58f);
        if (dummy is RigidBody3D body) body.Freeze = true;
        var aim = dummy.GlobalPosition + Vector3.Up * 1.15f;
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");

        async Task FrameBeam(Polarity left, Polarity right, bool useLeft, string file)
        {
            ReleaseAllShots();
            P.Caster.AbortCast();
            await Frames(4);
            P.Movement.Teleport(new Vector3(0f, 0.05f, -66f), 0f);
            P.AimAt(aim);
            P.Caster.SetHands(left, right);
            Input.ActionPress(useLeft ? InputActions.HandLeft : InputActions.HandRight);
            int guard = 0;
            while (!P.Caster.FlameActive && guard++ < 280) await Frames(1);
            P.Movement.Teleport(new Vector3(0f, 0.05f, -66f), 0f);
            P.AimAt(aim);
            await Frames(10);
            cam.GlobalPosition = new Vector3(4.2f, 2.1f, -64.2f);
            cam.LookAt(new Vector3(0.2f, 1.15f, -61f), Vector3.Up);
            await Frames(2);
            SaveShot(file);
            GD.Print($"[beam-shot] {file} from={P.Caster.BeamFrom} to={P.Caster.BeamTo} hand={(useLeft ? "L" : "R")}");
            Input.ActionRelease(useLeft ? InputActions.HandLeft : InputActions.HandRight);
            P.Caster.AbortCast();
        }

        await FrameBeam(Polarity.Luminous, Polarity.Electrostatic, false, "v74_volt_sph_aim.png");
        await FrameBeam(Polarity.Thermal, Polarity.Aqua, false, "v74_aqua_sph_aim.png");
        await FrameBeam(Polarity.Thermal, Polarity.Aqua, true, "v74_pyre_lh_sph_aim.png");

        ReleaseAllShots();
        P.Caster.AbortCast();
        await Frames(4);
        P.Movement.Teleport(new Vector3(0f, 0.05f, -66f), 0f);
        P.AimAt(aim);
        P.Caster.SetHands(Polarity.Thermal, Polarity.Gravitational);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int full = 0;
        while ((P.Caster.ChargeFor(Hand.Left) < 0.99f || P.Caster.ChargeFor(Hand.Right) < 0.99f) && full++ < 320)
            await Frames(1);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(Mathf.CeilToInt(Constants.CastTapWindow * 60f) + 4);
        cam.GlobalPosition = new Vector3(5.5f, 2.4f, -63.5f);
        cam.LookAt(new Vector3(-0.6f, 1.3f, -60f), Vector3.Up);
        await Frames(2);
        SaveShot("v74_pyre_lh_dph.png");
        GD.Print($"[beam-shot] dph from={P.Caster.LastCastFrom} hand={P.Caster.LastHand} name={P.Caster.LastComboName}");
        ReleaseAllShots();
    }

    void ReleaseAllShots()
    {
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
    }

    async Task StageAShots()
    {
        Engine.PhysicsTicksPerSecond = 60;
        Engine.MaxPhysicsStepsPerFrame = 1;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await Frames(6);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        DebugSettings.UnlimitedPowers = true;
        P.Caster.AbortCast();
        P.Caster.SetHands(Polarity.Electrostatic, Polarity.Electrostatic);
        var feet = new Vector3(0f, 0.05f, -40f);
        P.Movement.Teleport(feet, 0f);
        var mat = new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.75f, 0.8f), Metallic = 0.95f, Roughness = 0.25f };
        var body = new RigidBody3D { Name = "HoldShot", Mass = 4f, Position = feet + new Vector3(0f, 0.4f, 3f) };
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.55f, 0.55f, 0.55f) } });
        body.AddChild(new MeshInstance3D { Name = "Crate", Mesh = new BoxMesh { Size = new Vector3(0.55f, 0.55f, 0.55f) }, MaterialOverride = mat });
        _main.AddChild(body);
        Magnetic.Mark(body);
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        int got = 0;
        while (P.Caster.CapturedCount < 1 && got++ < 360)
        {
            P.AimAt(body.GlobalPosition + Vector3.Up * 0.2f);
            await Frames(1);
        }
        await Frames(6);
        cam.GlobalPosition = feet + new Vector3(-2.6f, 1.45f, 0.6f);
        cam.LookAt(feet + new Vector3(-0.45f, 1.1f, 0.15f), Vector3.Up);
        foreach (var child in P.Hud.GetChildren())
            if (child is CanvasItem item) item.Visible = false;
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        await Frames(2);
        SaveShot("v74_magnet_hold.png");
        foreach (var child in P.Hud.GetChildren())
            if (child is CanvasItem item) item.Visible = true;
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.ReleaseShoulder();
        P.Caster.AbortCast();

        P.Caster.SetHands(Polarity.Thermal, Polarity.Thermal);
        var stone = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        stone.Name = "ScorchShot";
        stone.Freeze = true;
        _main.AddChild(stone);
        stone.GlobalPosition = feet + new Vector3(0f, 0f, 3.2f);
        await Frames(2);
        var host = StatusHost.FindOn(stone);
        host.Material = MaterialKind.Stone;
        for (int i = 0; i < 3; i++) host.Apply(StatusIds.HeatWrite, 1);
        await Frames(3);
        cam.GlobalPosition = stone.GlobalPosition + new Vector3(2.2f, 1.6f, 2.4f);
        cam.LookAt(stone.GlobalPosition + Vector3.Up * 1.1f, Vector3.Up);
        await Frames(2);
        SaveShot("v74_pyre_scorch.png");
        GD.Print($"[stage-a] held={body.GlobalPosition} player={P.GlobalPosition} scorch={host.Stacks(StatusIds.Scorch)} burn={host.Has(StatusIds.Burn)}");
    }

    async Task Ws0bShots()
    {
        Engine.PhysicsTicksPerSecond = 60;
        Engine.MaxPhysicsStepsPerFrame = 1;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        GameTitle.Refresh();
        await Frames(6);
        var door = DayOneDoor.Spawn(_main, P.GlobalPosition + new Vector3(3f, 0f, 2f));
        var world = _main.GetNodeOrNull<WorldEnvironment>("WorldEnvironment");
        var env = world?.Environment;
        var oldTone = env?.TonemapMode ?? Environment.ToneMapper.Linear;
        float oldExp = env?.TonemapExposure ?? 1f;
        bool oldSsao = env?.SsaoEnabled ?? false;
        if (env != null)
        {
            env.TonemapMode = Environment.ToneMapper.Linear;
            env.TonemapExposure = 1f;
            env.SsaoEnabled = false;
        }
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        var shot = new Camera3D { Name = "Ws0bShot", Current = true, Fov = 42f, Far = 250f };
        _main.AddChild(shot);
        P.Hud.LeftPanelVisible = false;
        door.GlobalPosition += Vector3.Up * 1.4f;
        door.SetHighlight(true);
        shot.Fov = 40f;
        shot.GlobalPosition = door.GlobalPosition + new Vector3(0f, 0.15f, 4.4f);
        shot.LookAt(door.GlobalPosition, Vector3.Up);
        await Frames(3);
        SaveShot("ws0b_door_front.png");
        shot.GlobalPosition = door.GlobalPosition + new Vector3(2.4f, 1.15f, 3.4f);
        shot.LookAt(door.GlobalPosition + Vector3.Up * 0.15f, Vector3.Up);
        await Frames(2);
        SaveShot("ws0b_door_three_quarter.png");
        SaveShot("ws0b_door_outline.png");
        shot.Current = false;
        P.Cam.Camera.MakeCurrent();
        P.Hud.LeftPanelVisible = true;
        door.Card.Open();
        await Frames(2);
        SaveShot("ws0b_door_card.png");
        door.Card.Confirm();
        await Frames(6);
        var yard = FeelYard.Live;
        P.Hud.LeftPanelVisible = false;
        shot.Current = true;
        void Aim(Vector3 from, Vector3 look, float fov)
        {
            shot.Fov = fov;
            shot.GlobalPosition = from;
            shot.LookAt(look, Vector3.Up);
        }
        var start = yard.Starts[0];
        var dummyAt = yard.Dummy.GlobalPosition;
        var mid = new Vector3(100f, start.Y + 1f, (start.Z + dummyAt.Z) * 0.5f);
        yard.PlaceMannequin(start + new Vector3(-1.2f, 0f, 0.7f));
        Aim(mid + new Vector3(-26f, 26f, -4f), mid, 50f);
        await Frames(3);
        SaveShot("ws0b_course.png");
        GD.Print($"[ws0b] overview cam={shot.GlobalPosition} look={mid} playerCam={P.Cam.Camera.GlobalPosition} panel={P.Hud.LeftPanelVisible}");

        void Stand(int startIndex, Vector3 nudge)
        {
            yard.PlaceMannequin(yard.Starts[startIndex] + nudge);
        }
        Stand(0, new Vector3(0.15f, 0f, 0.15f));
        Aim(start + new Vector3(-6.5f, 2.2f, 3.6f), start + new Vector3(-0.6f, 1.2f, 0.8f), 42f);
        await Frames(2);
        SaveShot("ws0b_beat_0.png");
        Stand(0, new Vector3(-0.85f, 0f, 0.15f));
        var pit = yard.GetNode<Node3D>("Pit1");
        Aim(pit.GlobalPosition + new Vector3(-7.5f, 3.4f, -2.2f), pit.GlobalPosition + new Vector3(0f, 1.1f, 0f), 38f);
        await Frames(2);
        SaveShot("ws0b_beat_1.png");
        Stand(2, new Vector3(-0.9f, 0f, -0.4f));
        Aim(yard.GetNode<Node3D>("Rail").GlobalPosition + new Vector3(-7f, 2.4f, -2.4f), yard.GetNode<Node3D>("Rail").GlobalPosition + Vector3.Up * 0.4f, 36f);
        await Frames(2);
        SaveShot("ws0b_beat_2.png");
        Stand(3, new Vector3(-0.9f, 0f, -0.3f));
        Aim(yard.GetNode<Node3D>("Ledge").GlobalPosition + new Vector3(-7.2f, 2.2f, -2.6f), yard.GetNode<Node3D>("Ledge").GlobalPosition + new Vector3(0f, 0.5f, -0.3f), 36f);
        await Frames(2);
        SaveShot("ws0b_beat_3.png");
        Stand(4, new Vector3(-0.9f, 0f, -0.2f));
        Aim(yard.GetNode<Node3D>("Beam").GlobalPosition + new Vector3(-7f, 2.2f, -2.2f), yard.GetNode<Node3D>("Beam").GlobalPosition, 36f);
        await Frames(2);
        SaveShot("ws0b_beat_4.png");
        Stand(5, new Vector3(-0.7f, 0f, 0.2f));
        Aim(yard.GetNode<Node3D>("RunWall").GlobalPosition + new Vector3(-7.4f, 1.8f, -2.4f), yard.GetNode<Node3D>("RunWall").GlobalPosition + new Vector3(-0.3f, 0.2f, -0.6f), 34f);
        await Frames(2);
        SaveShot("ws0b_beat_5.png");
        Stand(6, new Vector3(-0.9f, 0f, -1.2f));
        var pitFloor = yard.GetNode<Node3D>("PitFloor");
        Aim(pitFloor.GlobalPosition + new Vector3(-9f, 7.5f, -8f), pitFloor.GlobalPosition + new Vector3(0f, 2.4f, -1.5f), 46f);
        await Frames(2);
        SaveShot("ws0b_beat_6.png");
        yard.PlaceMannequin(dummyAt + new Vector3(-1.3f, 0f, -0.8f));
        Aim(dummyAt + new Vector3(-4.2f, 2.2f, -3.6f), dummyAt + Vector3.Up * 1.05f, 34f);
        await Frames(2);
        SaveShot("ws0b_beat_7.png");
        P.Hud.LeftPanelVisible = true;
        GameTitle.Refresh();
        Aim(start + new Vector3(-9f, 5.5f, -3f), start + new Vector3(1f, 1.2f, 8f), 48f);
        await Frames(3);
        SaveShot("ws0b_yard_1280x720.png");
        GD.Print($"[ws0b] 1280x720 split={P.Hud.SplitLayout} scale={P.Hud.HudScale:0.00} debug={P.Hud.DebugLinesVisible} title={P.Hud.TitleText} build={GameTitle.Build}");
        DisplayServer.WindowSetSize(new Vector2I(640, 720));
        GetWindow().Size = new Vector2I(640, 720);
        await Frames(4);
        SaveShot("ws0b_yard_640x720.png");
        GD.Print($"[ws0b] 640x720 view={GetViewport().GetVisibleRect().Size} split={P.Hud.SplitLayout} scale={P.Hud.HudScale:0.00} vitals={P.Hud.VitalsOnScreenFraction:0.00} cards={P.Hud.CardsOnScreenFraction:0.00} debug={P.Hud.DebugLinesVisible}");
        DisplayServer.WindowSetSize(new Vector2I(1280, 360));
        GetWindow().Size = new Vector2I(1280, 360);
        await Frames(4);
        SaveShot("ws0b_yard_1280x360.png");
        GD.Print($"[ws0b] 1280x360 view={GetViewport().GetVisibleRect().Size} split={P.Hud.SplitLayout} scale={P.Hud.HudScale:0.00} vitals={P.Hud.VitalsOnScreenFraction:0.00} cards={P.Hud.CardsOnScreenFraction:0.00} debug={P.Hud.DebugLinesVisible} build={GameTitle.Build}");
        if (env != null)
        {
            env.TonemapMode = oldTone;
            env.TonemapExposure = oldExp;
            env.SsaoEnabled = oldSsao;
        }
    }

    async Task Ws0Shots()
    {
        Engine.PhysicsTicksPerSecond = 60;
        Engine.MaxPhysicsStepsPerFrame = 1;
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        await Frames(8);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        SaveShot("ws0_build_stamp.png");
        P.DebugUi.Toggle();
        await Frames(3);
        SaveShot("ws0_f2_players.png");
        GD.Print($"[ws0] build={GameTitle.Build} hud={P.Hud.TitleText.Replace("\n", " | ")} open={P.DebugUi.IsOpen} swap={P.DebugUi.Buttons["coop_swap"].Text}");
    }

    void SaveShot(string name)
    {
        RenderingServer.ForceDraw();
        var img = GetViewport().GetTexture().GetImage();
        img.SavePng("/opt/cursor/artifacts/" + name);
        GD.Print($"[room-near] saved {name} {img.GetWidth()}x{img.GetHeight()}");
    }
}
