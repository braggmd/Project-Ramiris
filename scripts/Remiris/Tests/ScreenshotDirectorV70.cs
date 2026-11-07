using System.Threading.Tasks;
using Godot;
using Remiris.Core;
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
