using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>--wounds: a clean body hit (pale light), a Cult body hit (black), and a stone body after death. Saves to user://shots_wounds/.</summary>
public partial class ScreenshotDirector
{
    async Task WoundShots()
    {
        DisplayServer.WindowSetSize(new Vector2I(640, 720));
        GetWindow().Size = new Vector2I(640, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_wounds");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        await Frames(30);
        var cam = new Camera3D { Fov = 40f };
        _main.AddChild(cam);
        cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        var spot = P.GlobalPosition + P.GlobalBasis * new Vector3(0f, 0.05f, -9f);
        async Task Snap(string name, int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                cam.GlobalPosition = spot + new Vector3(2.2f, 1.5f, 3.4f);
                cam.LookAt(spot + Vector3.Up * 0.9f, Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            RenderingServer.ForceDraw();
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
            GD.Print($"[wound-shot] {name}");
        }
        foreach (bool cult in new[] { false, true })
        {
            var e = EnemyAI.Spawn(_main, "cultist", spot, 0f);
            e.CorruptedOverride = cult;
            await Frames(6);
            e.Freeze_(true);
            e.Health.Damage(40f, cam);
            await Snap(cult ? "2_cult_black" : "1_clean_glow", 2);
            e.Freeze_(false);
            e.Health.Damage(9999f, cam);
            await Snap(cult ? "4_cult_flash" : "3_clean_flash", 2);
            if (cult) { await Frames(170); await Snap("5_stone_body", 4); }
            else { await Frames(170); foreach (var s in GetTree().GetNodesInGroup("calcified")) s.QueueFree(); await Frames(3); }
        }
    }
}
