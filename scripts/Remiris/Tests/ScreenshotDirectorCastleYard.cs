using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--castleyard-shots (12/31): the yard, the standard carried, a way held, the green fires, the Warden. user://shots_castleyard.</summary>
public partial class ScreenshotDirector
{
    async Task CastleYardShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_castleyard"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(7.2f); var r = CastleYard.Raise(_main, new Vector3(0f, 1560f, -12200f), P);
        var sky = Remiris.World.SkyDriver.Attach(_main, P); sky.Apply(1f); if (_main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } own) own.Visible = false;
        P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        async Task Until(System.Func<bool> done, int s = 25) { RenderingServer.RenderLoopEnabled = false; for (int i = 0; i < 60 * s && !done(); i++) { P.Health.Heal(99f); await Frames(1); } RenderingServer.RenderLoopEnabled = true; await Frames(3); }
        P.Movement.Teleport(r.W(CastleYard.StartAt + Vector3.Up * 0.05f), 0f); r.Begin(false); await Until(() => r.Seconds > 1f); await Snap("1_yard");
        var cam = new Camera3D { Fov = 66f }; r.AddChild(cam); cam.MakeCurrent(); void Cam(Vector3 at, Vector3 look) { cam.Position = at; cam.LookAt(r.W(look), Vector3.Up); }
        Cam(new(-6f, 2.2f, 4f), new(3f, 1.4f, 11f)); await Snap("2_flame");
        r.Take(r.Standards[0]); P.Movement.Teleport(r.W(new Vector3(0f, 0.05f, 0f)), 0f); await Until(() => r.Ways[0].Warn > 0f && r.Ways[0].Warn < 5f); Cam(new(4.4f, 2.6f, 4.6f), new(-0.6f, 1.2f, -6f)); await Snap("3_carry");
        P.Movement.Teleport(r.W(r.Ways[0].In + Vector3.Up * 0.05f), 0f); await Frames(3); r.Plant(); P.Movement.Teleport(r.W(new Vector3(3.4f, 0.05f, -6f)), 0.6f); await Until(() => r.Standing.Any(f => f.E.Health.Current < f.E.Health.MaxHealth)); Cam(new(-5.4f, 3f, -7f), new(0.6f, 1f, -13f)); await Frames(12); await Snap("4_held");
        r.DebugEnd(); await Until(() => r.Boss != null); await Until(() => r.Boss.In && r.L(r.Boss.E).DistanceTo(r.Boss.By.At) > 3f); { var l = r.L(r.Boss.E); Cam(l + new Vector3(2.6f, 1.9f, 4.6f), l + new Vector3(0f, 1.3f, 0f)); } await Frames(10); await Snap("5_warden");
        r.Throw(r.Standards[1]); await Frames(20); Cam(r.Standards[1].At + new Vector3(3f, 2.2f, 5f), r.Standards[1].At + Vector3.Up * 0.5f); await Snap("6_thrown");
    }
}
