using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--districtgate-shots (12/31): each of the four gates, before and after its ground is used. user://shots_districtgate.</summary>
public partial class ScreenshotDirector
{
    async Task DistrictGateShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_districtgate"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(17.6f); var sky = Remiris.World.SkyDriver.Attach(_main, P); sky.Apply(1f); if (_main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } own) own.Visible = false;
        P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        async Task Until(System.Func<bool> done, int s = 25) { RenderingServer.RenderLoopEnabled = false; for (int i = 0; i < 60 * s && !done(); i++) { P.Health.Heal(99f); await Frames(1); } RenderingServer.RenderLoopEnabled = true; await Frames(3); }
        int k = 0; foreach (var g in new[] { DistrictGate.Ground.Lake, DistrictGate.Ground.Mountains, DistrictGate.Ground.Plains, DistrictGate.Ground.River })
        {
            var r = DistrictGate.Raise(_main, new Vector3(0f, 1560f, -13100f - 200f * k), P, g); P.Movement.Teleport(r.W(new Vector3(1.5f, 0.05f, 4f)), 0f); r.Begin(1); var cam = new Camera3D { Fov = 66f }; r.AddChild(cam); cam.MakeCurrent(); void Cam(Vector3 at, Vector3 look) { cam.Position = at; cam.LookAt(r.W(look), Vector3.Up); }
            await Until(() => r.Standing.Any(f => r.L(f.E).Z > DistrictGate.A + (g == DistrictGate.Ground.Mountains ? -1f : 4f))); Cam(new(2.4f, 3f, 8.4f), new(-0.4f, 1f, -10f)); await Snap($"{++k}a_{g}");
            r.DebugWind(true); r.Use(); await Until(() => r.Caught > 0 || r.Seconds > 40f); Cam(new(-4.6f, 3.6f, 1f), new(0.6f, 0.5f, -12f)); await Frames(6); await Snap($"{k}b_{g}"); foreach (var f in r.Foes) if (IsInstanceValid(f.E)) f.E.QueueFree(); if (k == 1) { Cam(new(3f, 3f, -12f), new(0f, 2.4f, 13f)); await Frames(2); await Snap("9_gate"); } r.QueueFree(); await Frames(3);
        }
    }
}
