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
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        SaveShot("s1_casting_indicator_midcharge.png");
        GD.Print($"[cast-shot] L={P.Caster.ChargeSecondsOf(Hand.Left):0.00}s seal={P.Caster.LeftHandSeal.Visible} R={P.Caster.ChargeSecondsOf(Hand.Right):0.00}s seal={P.Caster.SealOf(Hand.Right).Visible} {GetWindow().Size}");
        DisplayServer.WindowSetSize(new Vector2I(1920, 1080));
        GetWindow().Size = new Vector2I(1920, 1080);
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveShot("s1_casting_indicator_midcharge_1080.png");
        GD.Print($"[cast-shot] 1080 {GetWindow().Size}");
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
        var light = new DirectionalLight3D { RotationDegrees = new Vector3(-50f, 30f, 0f), LightEnergy = 1.4f };
        _main.AddChild(light);
        var fill = new OmniLight3D { LightEnergy = 1.2f, OmniRange = 12f };
        _main.AddChild(fill);
        P.Movement.Teleport(new Vector3(0f, 0.05f, 0f), 0.4f);
        fill.GlobalPosition = new Vector3(1.2f, 2.2f, 2.4f);
        var side = new Camera3D { Current = true };
        _main.AddChild(side);
        side.GlobalPosition = new Vector3(2.4f, 1.45f, 2.2f);
        side.LookAt(new Vector3(0f, 1.05f, 0f), Vector3.Up);
        var farMat = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.35f, 0.25f) };
        for (int i = 0; i < 4; i++)
        {
            var post = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.6f, 3.2f, 0.6f) },
                MaterialOverride = farMat,
                Position = new Vector3(-2.5f + i * 1.6f, 1.6f, -14f),
            };
            _main.AddChild(post);
        }
        await Frames(8);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        await HealthFrame(100f, "s4_health_100.png", wound: false, fullEdge: false);
        await HealthFrame(75f, "s4_health_75.png", wound: false, fullEdge: false);
        await HealthFrame(50f, "s4_health_50.png", wound: true, fullEdge: false);
        await HealthFrame(25f, "s4_health_25.png", wound: true, fullEdge: false);
        int puffs = P.Condition.BreathPuffs;
        var breathCam = side.GlobalPosition;
        var breathAt = new Vector3(0f, 1.05f, 0f);
        side.GlobalPosition = new Vector3(0.4f, 1.5f, -2.3f);
        side.LookAt(new Vector3(0f, 1.35f, 0f), Vector3.Up);
        for (int i = 0; i < 180 && P.Condition.BreathPuffs == puffs; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveShot("s4_health_breath.png");
        GD.Print($"[health-shot] breath puffs={P.Condition.BreathPuffs} stage={P.Condition.Stage}");
        side.GlobalPosition = breathCam;
        side.LookAt(breathAt, Vector3.Up);
        await HealthFrame(1f, "s4_health_near0.png", wound: true, fullEdge: true);
        P.Condition.ClearWounds();
        P.Health.SetCurrent(40f);
        P.Condition.OpenWound(P.GlobalPosition + new Vector3(0.28f, 1.05f, 0.2f));
        P.Condition.OpenWound(P.GlobalPosition + new Vector3(0.1f, 1.35f, 0.15f));
        await Frames(20);
        SaveShot("s4_health_heal_before.png");
        P.ApplyRamiriHeal(P.GlobalPosition + new Vector3(0.28f, 1.05f, 0.2f));
        await Frames(80);
        SaveShot("s4_health_heal_after.png");
        GD.Print($"[health-shot] heal open={P.Condition.OpenCount} hp={P.Health.Current:0}");
        P.Condition.ClearWounds();
        P.Health.SetCurrent(40f);
        P.Condition.OpenWound(P.GlobalPosition + new Vector3(0.28f, 1.05f, 0.2f));
        P.Condition.OpenWound(P.GlobalPosition + new Vector3(-0.2f, 1.35f, 0.15f));
        await Frames(10);
        P.GiveBandages(1);
        P.DebugBeginBandage();
        for (int i = 0; i < 20 && P.HealCommitting; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        SaveShot("s4_health_bandage.png");
        for (int i = 0; i < 50 && P.HealCommitting; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await Frames(6);
        SaveShot("s4_health_bandage_after.png");
        GD.Print($"[health-shot] bandage commit={P.HealCommitting} tears={P.Condition.Open.Count(w => w.Tear != null && w.Tear.Visible)} stains={P.Condition.Open.Count(w => w.Stain != null && w.Stain.Visible)} hp={P.Health.Current:0}");
    }

    async Task HealthFrame(float hp, string file, bool wound, bool fullEdge)
    {
        P.Condition.ClearWounds();
        P.Health.SetCurrent(hp);
        if (wound)
        {
            P.Condition.OpenWound(P.GlobalPosition + new Vector3(0.25f, 1.1f, 0.15f));
            P.Condition.OpenWound(P.GlobalPosition + new Vector3(-0.05f, 1.3f, 0.3f));
        }
        if (fullEdge)
        {
            for (int i = 0; i < 90 && P.Condition.EdgeDrain < 0.97f; i++)
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
        else await Frames(36);
        SaveShot(file);
        GD.Print($"[health-shot] {file} hp={P.Health.Current:0} stage={P.Condition.Stage} posture={P.Condition.PostureWeight:0.00} edge={P.Condition.EdgeDrain:0.00}");
    }
}
