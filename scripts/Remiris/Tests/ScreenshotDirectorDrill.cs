using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--drill-shots (12/31): the yard, the line at hold from in front and behind, the march into the ditch, the whistle, the cadet. user://shots_drill.</summary>
public partial class ScreenshotDirector
{
    async Task DrillShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_drill"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(15f);
        var r = DrillYard.Raise(_main, new Vector3(0f, 1560f, -8800f), P);
        var sky = Remiris.World.SkyDriver.Attach(_main, P); sky.Apply(1f); if (_main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } own) own.Visible = false;
        P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        async Task Quick(int n) { RenderingServer.RenderLoopEnabled = false; for (int i = 0; i < n; i++) { P.Health.Heal(99f); await Frames(1); } RenderingServer.RenderLoopEnabled = true; await Frames(6); }
        P.Movement.Teleport(r.W(DrillYard.StartAt + Vector3.Up * 0.05f), 0f); r.Begin(4); await Quick(150); await Snap("1_line");
        var cam = new Camera3D { Fov = 68f }; r.AddChild(cam); cam.MakeCurrent(); void Cam(Vector3 at, Vector3 look) { cam.Position = at; cam.LookAt(r.W(look), Vector3.Up); }
        P.Movement.Teleport(r.W(new(-0.6f, 0.05f, -3.9f)), Mathf.Pi); Cam(new(3.6f, 2.6f, -6.4f), new(-2f, 0.9f, 0f)); await Quick(8); await Snap("2_behind");
        P.Movement.Teleport(r.W(new(DrillYard.Edge - 0.8f, 0.05f, 0f)), 1.5f); for (int i = 0; i < 60 * 20 && !(r.Formed && r.Facing.X > 0.9f); i++) { P.Health.Heal(99f); await Frames(1); }
        P.Movement.Teleport(r.W(new(5.6f, 0.05f, 6.2f)), -0.6f); for (int i = 0; i < 60 * 8 && r.Now != DrillYard.Call.March; i++) await Frames(1); await Quick(100); Cam(new(3.5f, 4.6f, 7.5f), new(9.6f, -0.4f, -0.5f)); await Frames(4); await Snap("3_ditch");
        P.Movement.Teleport(r.W(DrillYard.CaptainAt + new Vector3(0.5f, 0.05f, -1.2f)), Mathf.Pi); Cam(new(1.6f, 2f, -9.4f), new(-2f, 1f, -5f)); await Quick(12); await Snap("4_whistle");
        r.Begin(4, true, 2); P.Movement.Teleport(r.W(new(-7f, 0.05f, 0.4f)), -1.5f); await Quick(140); Cam(new(-12.2f, 3f, 6.4f), new(-5f, 0.7f, -0.8f)); await Frames(4); await Snap("5_cadet");
        Cam(new(9f, 13f, 15f), new(-1.5f, 0f, -1f)); await Frames(4); await Snap("6_above");
    }
}
