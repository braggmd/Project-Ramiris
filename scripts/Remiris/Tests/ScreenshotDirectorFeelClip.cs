using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;

namespace Remiris.Tests;

/// <summary>v9 movement feel (Oriid 12/03): a short clip of free look out of combat and follow look in combat, from the
/// player's own camera. Run: godot --path . --rendering-driver opengl3 res://tests/screenshots.tscn -- --feel-clip
/// Frames go to user://clip_feel/ (every second frame).</summary>
public partial class ScreenshotDirector
{
    async Task FeelClip()
    {
        var size = new Vector2I(960, 540);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://clip_feel");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        foreach (var f in DirAccess.GetFilesAt(dir)) DirAccess.RemoveAbsolute($"{dir}/{f}");
        var home = new Vector3(-40f, 0.05f, 60f);
        P.Movement.Teleport(home, 0f);
        P.Cam?.SetPitch(-0.25f);
        await Frames(30);
        var layer = new CanvasLayer { Layer = 50 };
        var caption = new Label { Position = new Vector2(24, 480), Size = new Vector2(912, 40) };
        caption.AddThemeFontSizeOverride("font_size", 24); caption.AddThemeColorOverride("font_color", Colors.White);
        caption.AddThemeColorOverride("font_outline_color", Colors.Black); caption.AddThemeConstantOverride("outline_size", 8);
        layer.AddChild(caption);
        var mode = new Label { Position = new Vector2(24, 20), Size = new Vector2(912, 40) };
        mode.AddThemeFontSizeOverride("font_size", 22); mode.AddThemeColorOverride("font_color", new Color(0.75f, 0.9f, 1f));
        mode.AddThemeColorOverride("font_outline_color", Colors.Black); mode.AddThemeConstantOverride("outline_size", 8);
        layer.AddChild(mode);
        AddChild(layer);
        layer.Visible = !NoCaptions;

        int frame = 0, saved = 0;
        float yawPerFrame = 0f;
        async Task Run(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                if (yawPerFrame != 0f) P.RotateY(yawPerFrame);
                mode.Text = P.FollowLook ? (P.Lock.Locked ? "FOLLOW LOOK (locked on)" : P.CamSwinging ? "FOLLOW LOOK (camera swings in)" : "FOLLOW LOOK") : "FREE LOOK";
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (frame++ % 2 == 0) GetViewport().GetTexture().GetImage().SavePng($"{dir}/f{saved++:00000}.png");
            }
        }
        async Task Move(string action, int frames) { Input.ActionPress(action); await Run(frames); Input.ActionRelease(action); }

        caption.Text = "Out of combat: the fighter turns to face where they walk";
        await Run(20);
        await Move(InputActions.MoveForward, 50);
        await Move(InputActions.MoveRight, 50);
        await Move(InputActions.MoveBack, 60);
        await Move(InputActions.MoveLeft, 50);
        await Run(15);
        caption.Text = "Standing still, the camera orbits freely";
        yawPerFrame = 0.03f; await Run(70); yawPerFrame = 0f;
        await Run(10);

        caption.Text = "A foe closes in: the camera swings in behind (follow look)";
        var foe = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(7f, 0f, -4f), 0f);
        await Run(3);
        foe.Freeze_(true);
        P.CombatOverride = () => true;
        await Run(50);
        caption.Text = "In combat, turning the camera turns the fighter";
        yawPerFrame = 0.035f; await Run(40); yawPerFrame = -0.035f; await Run(40); yawPerFrame = 0f;
        caption.Text = "Moving in combat strafes, facing the camera's way";
        await Move(InputActions.MoveRight, 45);
        await Move(InputActions.MoveLeft, 45);
        caption.Text = "Locked on: the fighter faces the foe while circling";
        P.Lock.Targets.Clear(); P.Lock.Targets.Add(foe);
        await Run(20);
        await Move(InputActions.MoveRight, 90);
        await Move(InputActions.MoveBack, 30);
        await Run(15);
        P.Lock.Release("clip");
        P.CombatOverride = null;
        foe.QueueFree();
        caption.Text = "Out of combat again: free look";
        await Move(InputActions.MoveBack, 60);
        await Run(20);
        GD.Print($"[feel-clip] {saved} frames in {dir}");
    }
}
