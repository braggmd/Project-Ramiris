using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task CastIndicatorShot()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        if (P.Inventory.LeftHand != null) P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand);
        if (P.Inventory.RightHand != null) P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        P.Caster.SetHands(Polarity.Thermal, Polarity.Electrostatic);
        P.Energy.DebugRefill();
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        P.Cam?.Camera?.MakeCurrent();
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        for (int i = 0; i < 90; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        foreach (var n in _main.FindChildren("*", "Label3D", true, false))
            if (n is Node3D label) label.Visible = false;
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        HideCastDiscs();
        SaveShot("s1_casting_indicator_midcharge_v3.png");
        GD.Print($"[cast-shot] L={P.Caster.ChargeSecondsOf(Hand.Left):0.00}s world={P.Caster.LeftHandSeal.WorldDrawn} R={P.Caster.ChargeSecondsOf(Hand.Right):0.00}s {GetWindow().Size}");
        DisplayServer.WindowSetSize(new Vector2I(1920, 1080));
        GetWindow().Size = new Vector2I(1920, 1080);
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        HideCastDiscs();
        SaveShot("s1_casting_indicator_midcharge_1080_v3.png");
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        var wallVisor = P.GetNodeOrNull<MeshInstance3D>("Visual/Visor");
        if (wallVisor != null) wallVisor.Visible = false;
        // Face the parkour wall (+X). Lift the follow camera off the spring arm so the shot and the dial overlay share one view, at chest height, with both rings on the wall.
        P.Movement.Teleport(new Vector3(32.6f, 0.05f, 8f), -Mathf.Pi * 0.5f);
        for (int i = 0; i < 8; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        var wallCam = P.Cam?.Camera;
        var wallArm = P.Cam?.Arm;
        P.Cam?.SetProcess(false);
        if (wallCam != null)
        {
            wallCam.Reparent(_main);
            wallCam.GlobalPosition = new Vector3(29.2f, 0.55f, 8f);
            wallCam.LookAt(new Vector3(36f, 0.9f, 8f), Vector3.Up);
            wallCam.MakeCurrent();
        }
        for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        HideCastDiscs();
        SaveShot("s1_casting_indicator_wall_v4.png");
        if (wallCam != null && wallArm != null) wallCam.Reparent(wallArm);
        P.Cam?.SetProcess(true);
        Input.ActionRelease(InputActions.HandLeft);
        Input.ActionRelease(InputActions.HandRight);
        P.Caster.AbortCast();
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        P.Caster.SetHands(Polarity.Gravitational, Polarity.Aqua);
        P.Energy.DebugRefill();
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        P.Cam?.Camera?.MakeCurrent();
        Input.ActionPress(InputActions.HandLeft);
        Input.ActionPress(InputActions.HandRight);
        for (int i = 0; i < 90; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        HideCastDiscs();
        SaveShot("s1_casting_indicator_draw_aqua_v2.png");
        GD.Print($"[cast-shot] wall and draw/aqua {GetWindow().Size}");
    }

    void HideCastDiscs()
    {
        if (_main == null) return;
        foreach (var n in _main.FindChildren("*", "MeshInstance3D", true, false))
            if (n is MeshInstance3D mesh && (mesh.Name == "FocusLeft" || mesh.Name == "FocusRight")) mesh.Visible = false;
        if (P?.Caster?.LeftHandSeal != null) P.Caster.LeftHandSeal.Scale = new Vector3(0.001f, 0.001f, 0.001f);
        if (P?.Caster?.HandSeal != null) P.Caster.HandSeal.Scale = new Vector3(0.001f, 0.001f, 0.001f);
        if (P?.Caster != null)
            foreach (var n in P.Caster.GetChildren())
                if (n is MeshInstance3D ball && ball.Mesh is SphereMesh) ball.Visible = false;
    }

    async Task HealthShots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null)
            foreach (var n in P.Hud.FindChildren("*", "Label", true, false))
                if (n is Label plus && plus.Text == "+") plus.Visible = false;
        var visorHide = P.GetNodeOrNull<MeshInstance3D>("Visual/Visor");
        if (visorHide != null) visorHide.Visible = false;
        var weaponHide = P.GetNodeOrNull<Node3D>("Visual/WeaponPivot");
        if (weaponHide != null) weaponHide.Visible = false;
        var light = new DirectionalLight3D { RotationDegrees = new Vector3(-50f, 30f, 0f), LightEnergy = 1.4f };
        _main.AddChild(light);
        var fill = new OmniLight3D { LightEnergy = 1.2f, OmniRange = 12f };
        _main.AddChild(fill);
        P.Movement.Teleport(new Vector3(0f, 0.05f, 0f), 0.4f);
        fill.GlobalPosition = new Vector3(1.2f, 2.2f, 2.4f);
        var side = new Camera3D { Current = true, Near = 0.05f, Far = 40f };
        _main.AddChild(side);
        side.GlobalPosition = new Vector3(2.4f, 1.45f, 2.2f);
        side.LookAt(new Vector3(0f, 1.05f, 0f), Vector3.Up);
        var farMat = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.35f, 0.25f) };
        var bandMat = new StandardMaterial3D { AlbedoColor = new Color(0.95f, 0.85f, 0.2f) };
        for (int i = 0; i < 4; i++)
        {
            var post = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.6f, 3.2f, 0.6f) },
                MaterialOverride = farMat,
                Position = new Vector3(-2.5f + i * 1.6f, 1.6f, -14f),
            };
            post.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.7f, 0.12f, 0.7f) },
                MaterialOverride = bandMat,
                Position = new Vector3(0f, 0.6f, 0f),
            });
            _main.AddChild(post);
        }
        await Frames(8);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        await HealthFrame(100f, "s4_health_100_v4.png", wound: false, fullEdge: false);
        await HealthFrame(75f, "s4_health_75_v4.png", wound: false, fullEdge: false);
        await HealthFrame(50f, "s4_health_50_v4.png", wound: true, fullEdge: false);
        await HealthFrame(25f, "s4_health_25_v4.png", wound: true, fullEdge: false);
        await BreathSet(25f, "s4_health_breath_25");
        var sideHome = side.GlobalPosition;
        var sideRot = side.GlobalRotation;
        side.GlobalPosition = new Vector3(2.6f, 1.75f, 0.05f);
        side.LookAt(new Vector3(0f, 1.6f, 0.15f), Vector3.Up);
        P.Movement.Teleport(new Vector3(0f, 0.05f, 0f), 0.4f);
        P.Health.SetCurrent(25f);
        for (int i = 0; i < 8; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        P.Condition.DebugBeginExhale();
        for (int i = 0; i < 24; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveShot("s4_health_breath_25_side.png");
        side.GlobalPosition = sideHome;
        side.GlobalRotation = sideRot;
        await HealthFrame(1f, "s4_health_near0_v4.png", wound: true, fullEdge: true);
        await BreathSet(1f, "s4_health_breath_1");
        P.Movement.Teleport(new Vector3(0f, 0.05f, 0f), 0.4f);
        P.Condition.ClearWounds();
        P.Health.SetCurrent(40f);
        for (int i = 0; i < 50 && (P.Condition.Stage != 0 || P.Condition.PostureWeight > 0.05f); i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        PlaceCameraWounds();
        await Frames(8);
        SaveShot("s4_health_heal_before_v5.png");
        P.ApplyRamiriHeal(P.GlobalPosition + new Vector3(0.28f, 1.05f, 0.2f));
        await Frames(70);
        SaveShot("s4_health_heal_after_v5.png");
        GD.Print($"[health-shot] heal open={P.Condition.OpenCount} hp={P.Health.Current:0}");
        P.Movement.Teleport(new Vector3(0f, 0.05f, 0f), 0.4f);
        P.Condition.ClearWounds();
        P.Health.SetCurrent(40f);
        PlaceCameraWounds();
        await Frames(10);
        P.GiveBandages(1);
        P.DebugBeginBandage();
        for (int i = 0; i < 20 && P.HealCommitting; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveShot("s4_health_bandage_v4.png");
        for (int i = 0; i < 50 && P.HealCommitting; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await Frames(6);
        SaveShot("s4_health_bandage_after_v5.png");
        GD.Print($"[health-shot] bandage commit={P.HealCommitting} tears={P.Condition.Open.Count(w => w.Tear != null && w.Tear.Visible)} stains={P.Condition.Open.Count(w => w.Stain != null && w.Stain.Visible)} hp={P.Health.Current:0}");
    }

    async Task HealthFrame(float hp, string file, bool wound, bool fullEdge)
    {
        P.Movement.Teleport(new Vector3(0f, 0.05f, 0f), 0.4f);
        P.Condition.ClearWounds();
        P.Health.SetCurrent(hp);
        if (wound) PlaceCameraWounds();
        if (fullEdge)
        {
            for (int i = 0; i < 90 && P.Condition.EdgeDrain < 0.97f; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
        else await Frames(36);
        SaveShot(file);
        GD.Print($"[health-shot] {file} hp={P.Health.Current:0} stage={P.Condition.Stage} posture={P.Condition.PostureWeight:0.00} edge={P.Condition.EdgeDrain:0.00}");
    }

    async Task BreathSet(float hp, string stem)
    {
        P.Movement.Teleport(new Vector3(0f, 0.05f, 0f), 0.4f);
        P.Health.SetCurrent(hp);
        for (int i = 0; i < 20; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        P.Condition.DebugBeginExhale();
        await BreathStill(stem, 0.15f, 9);
        await BreathStill(stem, 0.40f, 15);
        await BreathStill(stem, 0.80f, 24);
        GD.Print($"[health-shot] {stem} live={P.Condition.LivePuffs} puffs={P.Condition.BreathPuffs}");
    }

    async Task BreathStill(string stem, float at, int frames)
    {
        for (int i = 0; i < frames; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveShot($"{stem}_{Mathf.RoundToInt(at * 100f):000}.png");
    }

    void PlaceCameraWounds()
    {
        var cam = P.GetViewport().GetCamera3D();
        var to = (cam != null ? cam.GlobalPosition : P.GlobalPosition + Vector3.Back) - P.GlobalPosition;
        to.Y = 0f;
        if (to.LengthSquared() < 0.01f) to = Vector3.Back;
        to = to.Normalized();
        var sideDir = new Vector3(to.Z, 0f, -to.X);
        P.Condition.OpenWound(P.GlobalPosition + to * 0.7f + Vector3.Up * 1.15f + sideDir * 0.16f);
        P.Condition.OpenWound(P.GlobalPosition + to * 0.65f + Vector3.Up * 1.42f - sideDir * 0.1f);
    }

    async Task BreathFramerShots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var light = new DirectionalLight3D { RotationDegrees = new Vector3(-50f, 30f, 0f), LightEnergy = 1.4f };
        _main.AddChild(light);
        _main.AddChild(new OmniLight3D { LightEnergy = 1.2f, OmniRange = 12f, Position = new Vector3(1.2f, 2.2f, 2.4f) });
        var cam = new Camera3D { Current = true, Near = 0.05f, Far = 40f, Fov = 70f };
        _main.AddChild(cam);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        await BreathView(cam, new Vector3(2.7f, 1.55f, 0.05f), new Vector3(0f, 1.4f, 0f), 25f, "s4_health_breath_side_040.png");
        await BreathView(cam, new Vector3(0f, 1.55f, -2.7f), new Vector3(0f, 1.4f, 0f), 25f, "s4_health_breath_front_25_040.png");
        await BreathView(cam, new Vector3(0f, 1.55f, -2.7f), new Vector3(0f, 1.4f, 0f), 1f, "s4_health_breath_front_1_040.png");
    }

    async Task BreathView(Camera3D cam, Vector3 at, Vector3 look, float hp, string file)
    {
        cam.GlobalPosition = at;
        cam.LookAt(look, Vector3.Up);
        cam.MakeCurrent();
        foreach (var n in _main.FindChildren("BreathSprite", "", true, false))
            n.QueueFree();
        foreach (var n in P.FindChildren("*", "MeshInstance3D", true, false))
            if (n is MeshInstance3D ball && ball.Mesh is SphereMesh) ball.Visible = false;
        P.Movement.Teleport(new Vector3(0f, 0.05f, 0f), 0f);
        P.Health.SetCurrent(hp);
        for (int i = 0; i < 8; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        cam.MakeCurrent();
        P.Condition.DebugBeginExhale();
        for (int i = 0; i < 24; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        foreach (var n in P.FindChildren("*", "", true, false))
            if (n is MeshInstance3D ball && ball.Mesh is SphereMesh) ball.Visible = false;
        SaveShot(file);
        GD.Print($"[breath-shot] {file} live={P.Condition.LivePuffs}");
    }
}
