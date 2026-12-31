using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>--plazadoor-shots (12/31): the yard, the line from the wall, the raised fist, the row on its face, the ring. user://shots_plazadoor.</summary>
public partial class ScreenshotDirector
{
    async Task PlazaDoorShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_plazadoor"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(18.4f);
        var r = PlazaDoor.Raise(_main, new Vector3(0f, 1560f, -10400f), P);
        var sky = Remiris.World.SkyDriver.Attach(_main, P); sky.Apply(1f); if (_main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } own) own.Visible = false;
        P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        async Task Until(System.Func<bool> done) { RenderingServer.RenderLoopEnabled = false; for (int i = 0; i < 60 * 14 && !done(); i++) { P.Health.Heal(99f); await Frames(1); } RenderingServer.RenderLoopEnabled = true; await Frames(3); }
        P.Movement.Teleport(r.W(PlazaDoor.StartAt + Vector3.Up * 0.05f), 0f); r.Begin(5); await Until(() => r.Seconds > 1f); await Snap("1_yard");
        var cam = new Camera3D { Fov = 68f }; r.AddChild(cam); cam.MakeCurrent(); void Cam(Vector3 at, Vector3 look) { cam.Position = at; cam.LookAt(r.W(look), Vector3.Up); }
        P.Movement.Teleport(r.W(new(-6f, PlazaDoor.Wall + 0.05f, 0.4f)), -1.9f); Cam(new(-9f, 5.6f, 1.4f), new(1f, 0.4f, -6f)); await Until(() => r.Raised); await Frames(24); await Snap("2_line");
        Cam(new(1.8f, 1.7f, -14f), new(-0.8f, 2f, -21f)); await Until(() => r.Raised); await Frames(30); await Snap("3_fist");
        P.Movement.Teleport(r.W(PlazaDoor.BarAt + Vector3.Right * 1.8f), 0f); Cam(new(-4.8f, 2.7f, 7.5f), new(0.6f, 0.7f, 0f)); await Until(() => r.Heaving); r.Pull(); await Frames(46); await Snap("4_fell"); await Until(() => r.Tied >= 2); await Snap("5_tied");
        r.SpawnWade = at => { var e = Remiris.AI.EnemyAI.Spawn(_main, "cultist", at, 0f); Remiris.Art.ProxyFoe.DressBoss(e, BossData.Load("army_wade", new System.Collections.Generic.List<string>())); return (e, null); };
        P.Movement.Teleport(r.W(PlazaDoor.WadeAt + new Vector3(0f, 0.05f, 5f)), 0f); await Until(() => r.Duel); float t = Time.GetTicksMsec(); int f = 0; await Until(() => f++ > 60 * 6); Cam(new(6.5f, 5f, -8.5f), new(-0.5f, 0.4f, -21f)); await Frames(4); await Snap("6_ring");
        r.Yield(); await Until(() => f++ > 60 * 7); Cam(PlazaDoor.WadeAt + new Vector3(1.6f, 1.6f, 3.6f), r.L(r.WadeBody) + new Vector3(0f, 0.8f, 0f)); await Frames(4); await Snap("7_kneel");
    }
}
