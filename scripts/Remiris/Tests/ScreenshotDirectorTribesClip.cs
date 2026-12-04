using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Beast tribe kits clip (12/04): each tribe winds up its perilous move under the new tell rings, with its counter.
/// Run: godot --path . --rendering-driver opengl3 res://tests/screenshots.tscn -- --tribes-clip  (frames to user://clip_tribes/)</summary>
public partial class ScreenshotDirector
{
    async Task TribesClip()
    {
        var size = new Vector2I(960, 540);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false; P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://clip_tribes");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        foreach (var f in DirAccess.GetFilesAt(dir)) DirAccess.RemoveAbsolute($"{dir}/{f}");
        var home = new Vector3(30f, 0.05f, -55f);
        P.Movement.Teleport(home, 0f);
        P.Cam?.SetPitch(-0.32f);
        await Frames(30);
        var layer = new CanvasLayer { Layer = 50 };
        Label L(Vector2 pos, int fs, Color c)
        {
            var l = new Label { Position = pos, Size = new Vector2(912, 40), AutowrapMode = TextServer.AutowrapMode.WordSmart };
            l.AddThemeFontSizeOverride("font_size", fs); l.AddThemeColorOverride("font_color", c);
            l.AddThemeColorOverride("font_outline_color", Colors.Black); l.AddThemeConstantOverride("outline_size", 8);
            layer.AddChild(l); return l;
        }
        var title = L(new Vector2(24, 20), 26, new Color(1f, 0.85f, 0.55f));
        var caption = L(new Vector2(24, 460), 22, Colors.White);
        AddChild(layer); layer.Visible = !NoCaptions;
        int saved = 0;
        async Task Run(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (i % 2 == 0) GetViewport().GetTexture().GetImage().SavePng($"{dir}/f{saved++:00000}.png");
            }
        }
        var fwd = (-P.GlobalBasis.Z with { Y = 0f }).Normalized();
        (string tribe, string name, string ordinary, string peril, string counter, string weak)[] rows =
        {
            ("hollowhorn", "Hollowhorn (plains)", "horn_hook", "drag_charge", "Sidestep the drag-hoof charge: its horns stick fast.", "Hoarfrost trips it."),
            ("stiltwing", "Stiltwing (marsh)", "beak_jab", "down_strike", "Close in under the legs: there it can only kick.", "Thrum buckles it."),
            ("rimeback", "Rimeback (cold hills)", "swipe", "rear_slam", "Get behind it, and leave when the antlers rattle.", "Pyre melts its frost. Cold does nothing."),
            ("brinejaw", "Brinejaw (coast)", "snap", "unhinge", "Draw it up the beach until it dries. Never wet it.", "Volt drops it."),
        };
        foreach (var r in rows)
        {
            P.Movement.Teleport(home, 0f); await Run(2);
            var e = EnemyAI.Spawn(_main, "beast", P.GlobalPosition + fwd * 4.2f + fwd.Cross(Vector3.Up) * 1.8f, Mathf.Pi, null, "eco:beast_" + r.tribe);
            await Run(4);
            if (e.GetNodeOrNull<Node3D>("SightCone") is { } cone) cone.Visible = false;
            e.Freeze_(true);
            title.Text = r.name;
            caption.Text = "Ordinary attack: the amber ring (slow motion)";
            await Run(20);
            e.Freeze_(false); e.DebugClearMoveCooldowns(); e.ForceMoveId = r.ordinary; e.Enter(AiState.Windup);
            Engine.TimeScale = 0.35;   // slow motion through the windup so the ring reads
            for (int i = 0; i < 120 && e.State == AiState.Windup; i++) await Run(1);
            Engine.TimeScale = 1.0;
            e.Freeze_(true); await Run(16);
            caption.Text = "Perilous: the crimson double ring.  " + r.counter;
            e.Freeze_(false); e.DebugClearMoveCooldowns(); e.ForceMoveId = r.peril; e.Enter(AiState.Windup);
            Engine.TimeScale = 0.35;
            for (int i = 0; i < 240 && e.State == AiState.Windup; i++) await Run(1);
            Engine.TimeScale = 1.0;
            await Run(14); e.Freeze_(true); await Run(16);
            caption.Text = "Weakness: " + r.weak;
            await Run(40);
            e.QueueFree();
            await Run(4);
        }
        GD.Print($"[tribes-clip] {saved} frames in {dir}");
    }
}
