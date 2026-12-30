using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>--oath-hall (12/30): the oath's hall from the player's own camera at the door and before Dame Vale, then the
/// kneeling from the side. Saves to user://shots_oath/.</summary>
public partial class ScreenshotDirector
{
    async Task OathHallShots()
    {
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;   // no test-room text over the picture
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_oath");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(0f);
        var hall = OathHall.Raise(_main, new Vector3(0f, 1560f, -5200f), P);
        P.DebugIFrames(600f);
        await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);   // it sets anyone who leaves back on its pad
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        P.Movement.Teleport(hall.ToGlobal(OathHall.DoorIn + Vector3.Up * 0.05f), 0f);
        await Frames(60); await Snap("1_door");
        P.Movement.Teleport(hall.ToGlobal(OathHall.Before + Vector3.Up * 0.05f), 0f);
        await Frames(40); await Snap("2_vale");
        hall.Kneel();
        RenderingServer.RenderLoopEnabled = false;   // nothing to see until the sixth hand (needs --fixed-fps)
        for (int i = 0; i < 1800 && hall.Hands < 6; i++) await Frames(1);
        RenderingServer.RenderLoopEnabled = true;
        await Frames(8); await Snap("3_kneel_player_view");
        var cam = new Camera3D { Fov = 50f };
        hall.AddChild(cam); cam.MakeCurrent();
        cam.Position = OathHall.Before + new Vector3(3.6f, 1.7f, -2.0f); cam.LookAt(hall.ToGlobal(OathHall.Before + new Vector3(0f, 0.9f, 0.6f)), Vector3.Up);
        await Frames(4); await Snap("4_kneel_side");
        cam.Position = new Vector3(0f, 5.8f, 11f); cam.LookAt(hall.ToGlobal(new Vector3(0f, 0.8f, -5f)), Vector3.Up);
        await Frames(4); await Snap("5_hall");
    }
}
