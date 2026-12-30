using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>--spine-road (12/30): the road below the Spine gate, from the player's own camera at the gate, down the road, and with
/// the carts, a bell and its flock on it. user://shots_spine.</summary>
public partial class ScreenshotDirector
{
    async Task SpineRoadShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_spine"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(21.5f);
        var road = SpineRoad.Raise(_main, new Vector3(0f, 1560f, -5900f), P); road.Still = true;
        P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        P.Movement.Teleport(road.W(SpineRoad.TalkAt + Vector3.Up * 0.05f), Mathf.Pi); await Frames(60); await Snap("1_talk");
        road.Begin(SpineRoad.Stance.Hold);
        var b = new SpineRoad.Ringer { Post = 45f }; road.Ringers.Add(b); road.Raise(b); b.Body.GlobalPosition = road.W(new Vector3(2.6f, 0.05f, 52f));
        for (int i = 0; i < 4; i++) road.AddBeast(new Vector3(-5f + i * 3f, 0.05f, 56f));
        P.Movement.Teleport(road.W(new Vector3(3f, 0.05f, 22f)), Mathf.Pi);
        RenderingServer.RenderLoopEnabled = false; await Frames(150); RenderingServer.RenderLoopEnabled = true; await Frames(6); await Snap("2_road");
        var cam = new Camera3D { Fov = 60f }; road.AddChild(cam); cam.MakeCurrent();
        cam.Position = new Vector3(-7f, 6f, 62f); cam.LookAt(road.W(new Vector3(1f, 0.5f, 44f)), Vector3.Up); await Frames(4); await Snap("3_flock");
        cam.Position = new Vector3(8f, 5f, 18f); cam.LookAt(road.W(new Vector3(-1f, 1.8f, 0f)), Vector3.Up); await Frames(4); await Snap("4_gate");
    }
}
