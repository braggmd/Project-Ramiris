using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Player;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task BayShots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var room = _main.GetNode<TestRoom>("TestRoom");
        room.EnsureShell();
        room.Select("bay");
        var light = new DirectionalLight3D { RotationDegrees = new Vector3(-55f, 25f, 0f), LightEnergy = 1.5f };
        _main.AddChild(light);
        var cam = new Camera3D { Current = true };
        _main.AddChild(cam);
        var center = TestRoom.BayOrigin + new Vector3(TestRoom.BayLength * 0.5f, 0f, TestRoom.BayWidth * 0.5f);
        cam.Projection = Camera3D.ProjectionType.Orthogonal;
        cam.Size = 120f;
        cam.GlobalPosition = center + new Vector3(0f, 90f, 0f);
        cam.LookAt(center, Vector3.Forward);
        await Frames(8);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        room.SetZones(true);
        SaveBay("ta1_bay_topdown_v3.png");
        room.SetZones(false);
        await Frames(2);
        SaveBay("ta1_bay_topdown_zones_off_v3.png");
        room.SetZones(true);

        cam.Projection = Camera3D.ProjectionType.Perspective;
        cam.Fov = 68f;
        cam.GlobalPosition = TestRoom.BayOrigin + new Vector3(12f, 2.4f, 18f);
        cam.LookAt(TestRoom.BayOrigin + new Vector3(12f, 6f, 1f), Vector3.Up);
        await Frames(4);
        SaveBay("ta1_bay_eye_v3.png");
        room.SetZones(false);
        await Frames(2);
        SaveBay("ta1_bay_eye_zones_off_v3.png");
        room.SetZones(true);

        P.Movement.Teleport(TestRoom.BayOrigin + new Vector3(12f, 0.2f, 4f), 0f);
        Input.ActionPress(InputActions.MoveForward);
        Input.ActionPress(InputActions.Sprint);
        for (int i = 0; i < 50; i++) await Frames(1);
        cam.GlobalPosition = P.GlobalPosition + new Vector3(8f, 2.4f, 10f);
        cam.LookAt(TestRoom.BayOrigin + new Vector3(12f, 3f, 1f), Vector3.Up);
        await Frames(2);
        SaveBay("ta1_bay_boundary_v3.png");
        Input.ActionRelease(InputActions.MoveForward);
        Input.ActionRelease(InputActions.Sprint);
        cam.Projection = Camera3D.ProjectionType.Orthogonal;
        cam.Size = 52f;
        cam.GlobalPosition = TestRoom.BayOrigin + new Vector3(118f, 18f, 26f);
        cam.LookAt(TestRoom.BayOrigin + new Vector3(50f, 12f, 26f), Vector3.Up);
        await Frames(4);
        SaveBay("ta1_bay_side_v3.png");
        GD.Print($"[bay-shot] origin={TestRoom.BayOrigin} floor={TestRoom.FloorTop} player={P.GlobalPosition} window={GetWindow().Size}");
    }

    void SaveBay(string name)
    {
        RenderingServer.ForceDraw();
        var img = GetViewport().GetTexture()?.GetImage();
        if (img == null)
        {
            GD.PrintErr($"[bay-shot] no image for {name}");
            return;
        }
        img.SavePng("/opt/cursor/artifacts/" + name);
        GD.Print($"[bay-shot] saved {name} {img.GetWidth()}x{img.GetHeight()}");
    }

    async Task FightShot()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(new Vector2I(1280, 720));
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var room = _main.GetNode<TestRoom>("TestRoom");
        room.EnsureShell();
        room.Select("bay");
        var feet = TestRoom.BayOrigin + new Vector3(62f, 0.4f, 24f);
        P.Movement.Teleport(feet + new Vector3(0f, 0f, 6f), Mathf.Pi);
        var group = EnemyAI.Spawn(_main, "handler", feet + new Vector3(-1.6f, 0f, 0f), 0f);
        var yielder = EnemyAI.Spawn(_main, "handler", feet, 0f);
        var leader = EnemyAI.Spawn(_main, "handler", feet + new Vector3(1.6f, 0f, 0f), 0f);
        for (int i = 0; i < 5; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        LiveBrain.SetScare(group, 0.7f, 1f, 0f);
        LiveBrain.SetScare(yielder, 0.7f, 1f, 0f);
        LiveBrain.Offer(yielder, YieldChoice.Spare);
        LiveBrain.Command(leader, "duel");
        for (int i = 0; i < 8; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        var cam = new Camera3D { Current = true, Fov = 50f };
        _main.AddChild(cam);
        cam.GlobalPosition = feet + new Vector3(0f, 2.2f, 7f);
        cam.LookAt(feet + new Vector3(0f, 1.3f, 0f), Vector3.Up);
        for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        DirAccess.MakeDirRecursiveAbsolute("/opt/cursor/artifacts");
        SaveBay("n6_bay_fight.png");
        GD.Print($"[fight] band={LiveBrain.TagOf(group)} yield={LiveBrain.TagOf(yielder)} tell={LiveBrain.TagOf(leader)}");
    }
}
