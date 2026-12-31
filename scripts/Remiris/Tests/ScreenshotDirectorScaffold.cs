using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>--scaffold-shots (12/31): the scaffold from the floor, the first deck down, the ledge, the door. user://shots_scaffold.</summary>
public partial class ScreenshotDirector
{
    async Task ScaffoldShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_scaffold"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(23f); var sky = Remiris.World.SkyDriver.Attach(_main, P); sky.Apply(1f); if (_main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } own) own.Visible = false;
        var r = CultScaffold.Raise(_main, new Vector3(0f, 1560f, -14900f), P); P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png"); float st = CultScaffold.Step;
        P.Movement.Teleport(r.W(CultScaffold.StartAt + Vector3.Up * 0.05f), 0f); r.Begin(); await Frames(30); await Snap("1_floor");
        var cam = new Camera3D { Fov = 70f }; r.AddChild(cam); cam.MakeCurrent(); void Cam(Vector3 at, Vector3 look) { cam.Position = at; cam.LookAt(r.W(look), Vector3.Up); }
        Cam(new(-8.4f, 6.6f, 9f), new(2f, 3f, -9f)); await Frames(3); await Snap("2_decks");
        P.Movement.Teleport(r.W(r.Decks[0].Lash + new Vector3(-0.6f, 0.05f, 0.9f)), 0f); await Frames(3); r.Drop(r.Decks[0]); await Frames(40); Cam(new(-6f, 3.6f, 8.6f), new(3f, 1.4f, -4f)); await Frames(2); await Snap("3_fell");
        P.Movement.Teleport(r.W(new(-6f, st + 0.05f, -10.4f)), 0f); Cam(new(-1.6f, st + 2.2f, -9.3f), new(-7f, st + 1f, -11.6f)); await Frames(8); await Snap("4_names");
        P.Movement.Teleport(r.W(CultScaffold.DoorAt + new Vector3(0.8f, 0.05f, 1.6f)), 0f); Cam(new(3.4f, 2f * st + 2.4f, -14.6f), new(0f, 2f * st + 1.8f, -22f)); await Frames(4); await Snap("5_door");
    }
}
