using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>--overtime-shots (12/31): the gate and the bike, the ride with the pack, the river, the steading, the camp, the village. user://shots_overtime.</summary>
public partial class ScreenshotDirector
{
    async Task OvertimeShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_overtime"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(23f); var sky = Remiris.World.SkyDriver.Attach(_main, P); sky.Apply(1f); if (_main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } own) own.Visible = false;
        var r = OutskirtsRace.Raise(_main, new Vector3(0f, 1560f, -15800f), P); P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        // frames nobody saves are not drawn (needs --fixed-fps 60; take this out if the place gets GPU particles)
        RenderingServer.RenderLoopEnabled = false;
        async Task Snap(string file) { RenderingServer.RenderLoopEnabled = true; await Frames(5); (await View()).SavePng($"{dir}/{file}.png"); RenderingServer.RenderLoopEnabled = false; }
        var cam = new Camera3D { Fov = 65f, Far = 900f }; r.AddChild(cam); var mine = GetViewport().GetCamera3D(); void Cam(Vector3 at, Vector3 look) { cam.Position = at; cam.LookAt(r.W(look), Vector3.Up); cam.MakeCurrent(); }
        P.Movement.Teleport(r.W(OutskirtsRace.StartAt + new Vector3(-3.4f, 0.05f, -4f)), 0f); Cam(new(-3.6f, 1.9f, -10f), new(1.4f, 1.1f, -3f)); await Frames(20); await Snap("1_gate");
        r.Begin(); r.Bike.Mount(P); mine?.MakeCurrent(); async Task Ride(float s, float speed, int frames, bool kick = false) { r.Bike.Place(r.W(OutskirtsRace.Road(s)), OutskirtsRace.Heading(s)); r.Bike.Push(speed); for (int i = 0; i < frames; i++) { var l = r.L(r.Bike); float w = OutskirtsRace.Heading(-l.Z + 8f); var want = OutskirtsRace.Road(-l.Z + 14f) - l; r.Bike.Auto(1f, Mathf.Clamp(-Mathf.Wrap(Mathf.Atan2(-want.X, -want.Z) - r.Bike.Yaw, -Mathf.Pi, Mathf.Pi) * 4f, -1f, 1f), kick && i == frames - 14); await Frames(1); } r.Bike.Auto(null, 0f, false); }
        await Ride(120f, 24f, 60); await Snap("2_ride");
        await Ride(195f, 26f, 70); var b = r.L(r.Bike); var f = r.Bike.Forward; Cam(b + new Vector3(2.6f, 1.5f, 0f) + f * 2f, b + Vector3.Up * 0.9f); await Snap("3_side"); Cam(b + new Vector3(f.Z, 0f, -f.X) * 3.4f + Vector3.Up * 1.1f, b + Vector3.Up * 0.9f); await Snap("3b_side");
        mine?.MakeCurrent(); r.Bike.Place(r.W(new(OutskirtsRace.FordX(612f), 0f, -612f)), 0f); r.Bike.Push(26f); for (int i = 0; i < 40; i++) { r.Bike.Auto(1f, 0f, false); await Frames(1); } r.Bike.Auto(null, 0f, false); b = r.L(r.Bike); Cam(b + new Vector3(-5f, 2.6f, 7f), b + new Vector3(2f, 0.6f, -3f)); await Snap("4_river");
        var y0 = OutskirtsRace.Yard(0); r.DebugTime(15f); r.Bike.Place(r.W(y0 + new Vector3(-17f, 0f, 20f)), -0.7f); Cam(y0 + new Vector3(-11f, 4.4f, 13f), y0 + new Vector3(4f, 1.2f, -2f)); await Frames(6); await Snap("5_steading");
        r.DebugBreak(); await Frames(140); var y1 = OutskirtsRace.Yard(1); r.Bike.Place(r.W(y1 + new Vector3(26f, 0f, 22f)), 0.6f); Cam(y1 + new Vector3(22f, 8f, 20f), y1 + new Vector3(-1f, 0.6f, -1f)); await Frames(6); await Snap("6_camp");
        r.DebugBreak(); await Frames(140); var y2 = OutskirtsRace.Yard(2); r.Bike.Place(r.W(y2 + new Vector3(0f, 0f, 40f)), 0f); r.DebugTime(24f); Cam(y2 + new Vector3(-7f, 4.6f, 19f), y2 + new Vector3(1f, 1.4f, -4f)); await Frames(6); await Snap("7_village");
    }
}
