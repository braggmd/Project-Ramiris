using System.Threading.Tasks;
using Godot;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--powers: each power's full-charge pose and release pose on the player rig. Saves to user://shots_powers/.
/// Run: xvfb-run -a godot --rendering-driver opengl3 --path . res://tests/screenshots.tscn -- --no-capture --powers</summary>
public partial class ScreenshotDirector
{
    async Task PowerShots()
    {
        DisplayServer.WindowSetSize(new Vector2I(640, 720));
        GetWindow().Size = new Vector2I(640, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_powers");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        await Frames(30);
        var cam = new Camera3D { Fov = 40f };
        _main.AddChild(cam);
        cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        var offset = new Vector3(-2.6f, 0.3f, -2.9f);
        foreach (var p in System.Enum.GetValues<Polarity>())
        {
            string id = CastPoses.For(p).Id;
            foreach (bool release in new[] { false, true })
            {
                P.Rig.DebugCastPose = p; P.Rig.DebugCastRelease = release;
                for (int i = 0; i < 24; i++)
                {
                    var at = P.GlobalPosition + new Vector3(0, 1.25f, 0);
                    cam.GlobalPosition = at + P.GlobalBasis * offset;
                    cam.LookAt(at, Vector3.Up);
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }
                RenderingServer.ForceDraw();
                GetViewport().GetTexture().GetImage().SavePng($"{dir}/{id}_{(release ? "2_release" : "1_charge")}.png");
                GD.Print($"[power-shot] {id} {(release ? "release" : "charge")} pose={P.Rig.Pose}");
            }
        }
        P.Rig.DebugCastPose = null;

        // impacts: each power's burst held a third of the way through its life, on open floor
        Remiris.Field.FxPulse.DebugHoldK = 0.3f;
        var spot = P.GlobalPosition + P.GlobalBasis * new Vector3(0f, 0.05f, -9f);
        foreach (var p in System.Enum.GetValues<Polarity>())
        {
            var fx = Remiris.Field.PolarityFx.Burst(_main, spot, p, false, 1.3f);
            for (int i = 0; i < 14; i++)
            {
                cam.GlobalPosition = spot + new Vector3(2.4f, 1.5f, 3.2f);
                cam.LookAt(spot + Vector3.Up * 0.8f, Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            RenderingServer.ForceDraw();
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{CastPoses.For(p).Id}_3_impact.png");
            GD.Print($"[power-shot] {CastPoses.For(p).Id} impact parts={Remiris.Field.PowerLook.LastImpactParts}");
            fx.QueueFree();
            await Frames(2);
        }
        Remiris.Field.FxPulse.DebugHoldK = null;
    }
}
