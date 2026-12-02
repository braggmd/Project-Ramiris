using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--foes: a warded Cult caster, the same foe after the ward breaks, a Skirler flock and a Binder. Saves to user://shots_foes/.</summary>
public partial class ScreenshotDirector
{
    async Task FoeShots()
    {
        DisplayServer.WindowSetSize(new Vector2I(640, 720));
        GetWindow().Size = new Vector2I(640, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_foes");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        await Frames(30);
        var cam = new Camera3D { Fov = 40f };
        _main.AddChild(cam);
        cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        var spot = P.GlobalPosition + P.GlobalBasis * new Vector3(0f, 0.05f, -9f);
        async Task Snap(string name, int frames, float back = 4.2f)
        {
            for (int i = 0; i < frames; i++)
            {
                cam.GlobalPosition = spot + new Vector3(back * 0.55f, 1.7f, back);
                cam.LookAt(spot + Vector3.Up * 1.1f, Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            RenderingServer.ForceDraw();
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
            GD.Print($"[foe-shot] {name}");
        }
        EnemyWard.Enabled = true;
        var e = EnemyAI.Spawn(_main, "cultist", spot, 0f);
        await Frames(6);
        e.Freeze_(true);
        var w = EnemyWard.Attach(e, Polarity.Thermal);
        await Snap("1_ward_up", 3);
        w.Break("Aqua");
        await Snap("2_ward_broken", 3);
        e.QueueFree(); await Frames(3);
        EnemyWard.Enabled = false;
        var flock = new System.Collections.Generic.List<EnemyAI>();
        for (int i = 0; i < 3; i++) { var s = EnemyAI.Spawn(_main, "skirler", spot + new Vector3(i * 1.4f - 1.4f, 0f, i == 1 ? -0.8f : 0f), 0f); flock.Add(s); }
        await Frames(6);
        foreach (var s in flock) s.Freeze_(true);
        await Snap("3_skirler_flock", 3, 5f);
        foreach (var s in flock) s.QueueFree();
        await Frames(3);
        var b = EnemyAI.Spawn(_main, "binder", spot, 0f);
        await Frames(6);
        b.Freeze_(true);
        await Snap("4_binder", 3, 5f);
    }
}
