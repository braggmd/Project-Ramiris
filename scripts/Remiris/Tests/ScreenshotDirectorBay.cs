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
        SaveBay("ta1_bay_topdown_v5.png");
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

        var vis = P.GetNodeOrNull<Node3D>("Visual");
        if (vis != null) vis.Visible = false;
        cam.GlobalPosition = TestRoom.BayOrigin + new Vector3(28f, 5f, 18f);
        cam.LookAt(TestRoom.BayOrigin + new Vector3(12f, 8f, 1f), Vector3.Up);
        await Frames(2);
        SaveBay("ta1_bay_boundary_v4.png");
        SaveBay("ta1_bay_boundary_v5.png");
        if (vis != null) vis.Visible = true;
        cam.Projection = Camera3D.ProjectionType.Orthogonal;
        cam.Size = 48f;
        cam.GlobalPosition = TestRoom.BayOrigin + new Vector3(118f, 22f, 24f);
        cam.LookAt(TestRoom.BayOrigin + new Vector3(50f, 22f, 24f), Vector3.Up);
        var bay = room.GetNodeOrNull<Node3D>("Config_bay");
        if (bay != null)
            foreach (var n in bay.FindChildren("*", "Label3D", true, false))
                if (n is Label3D label && label.IsInGroup("bay_floor_label")) label.Visible = false;
        await Frames(4);
        SaveBay("ta1_bay_side_v4.png");
        SaveBay("ta1_bay_side_n6b.png");
        SaveBay("ta1_bay_side_v5.png");
        if (bay != null)
        {
            var hidden = new System.Collections.Generic.List<Node3D>();
            foreach (var n in bay.GetChildren())
            {
                if (n is not Node3D d || !d.Visible) continue;
                string name = d.Name.ToString();
                if (name is "Probe55" or "Probe59" or "WallRun6" or "Probe61" or "Probe75" or "WallRun8") continue;
                if (n is Label3D lab && lab.Text is "PROBE 5.5" or "PROBE 5.9" or "RUN 6.0" or "PROBE 6.1" or "PROBE 7.5" or "RUN 8.0") continue;
                d.Visible = false;
                hidden.Add(d);
            }
            cam.Projection = Camera3D.ProjectionType.Orthogonal;
            cam.Size = 22f;
            cam.GlobalPosition = TestRoom.BayOrigin + new Vector3(24f, 6f, 22.5f);
            cam.LookAt(TestRoom.BayOrigin + new Vector3(36f, 6f, 22.5f), Vector3.Up);
            await Frames(3);
            SaveBay("ta1_wallruns_side.png");
            foreach (var d in hidden) if (GodotObject.IsInstanceValid(d)) d.Visible = true;
        }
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
