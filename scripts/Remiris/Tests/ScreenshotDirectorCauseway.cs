using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--causeway-shots (12/31): the road, the order, the broken span, the empty pond, behind the pavise, the seat. user://shots_causeway.</summary>
public partial class ScreenshotDirector
{
    async Task CausewayShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_causeway"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(17f);
        var r = Causeway.Raise(_main, new Vector3(0f, 1560f, -9500f), P);
        var sky = Remiris.World.SkyDriver.Attach(_main, P); sky.Apply(1f); if (_main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } own) own.Visible = false;
        P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        async Task Quick(int n) { RenderingServer.RenderLoopEnabled = false; for (int i = 0; i < n; i++) { P.Health.Heal(99f); await Frames(1); } RenderingServer.RenderLoopEnabled = true; await Frames(6); }
        P.Movement.Teleport(r.W(Causeway.StartAt + Vector3.Up * 0.05f), 0f); r.Begin(); await Quick(70); await Snap("1_road");
        var cam = new Camera3D { Fov = 68f }; r.AddChild(cam); cam.MakeCurrent(); void Cam(Vector3 at, Vector3 look) { cam.Position = at; cam.LookAt(r.W(look), Vector3.Up); }
        for (int i = 0; i < 60 * 14 && r.L(r.Hulk).Z < 8f; i++) { P.Health.Heal(99f); await Frames(1); }
        P.Movement.Teleport(r.W(new(0f, 0.05f, -3f)), Mathf.Pi); Cam(new(7f, 3.4f, 1f), new(0f, 0f, 2.4f)); for (int i = 0; i < 60 * 14 && !r.SpanDown; i++) { P.Health.Heal(99f); await Frames(1); }
        await Frames(16); await Snap("2_span"); await Quick(90); Cam(new(6f, 2.6f, 8f), new(0f, -1f, 0.5f)); await Frames(4); await Snap("3_held");
        for (int i = 0; i < 3; i++) { r.Turn(); await Quick(60); } P.Movement.Teleport(r.W(new(8.5f, Causeway.Bed + 0.05f, -6f)), 0f); await Quick(260); Cam(new(13f, 3.4f, 0f), new(2f, -1f, -9f)); await Frames(4); await Snap("4_empty");
        P.Movement.Teleport(r.W(new(0f, 0.05f, -13.6f)), Mathf.Pi); Cam(new(2.6f, 2.4f, -17.5f), new(0f, 1f, -8f)); await Quick(12); await Snap("5_behind");
        Cam(new(2f, 1.7f, -18f), new(3.7f, 0.9f, -13f)); await Frames(4); await Snap("6_seat");
        r.GlimpseBegin(); for (int i = 0; i < 100; i++) { r.GlimpseTick(1f / 60f); await Frames(1); } await Snap("8_glimpse_hand"); for (int i = 0; i < 170; i++) { r.GlimpseTick(1f / 60f); await Frames(1); } await Snap("9_glimpse_door"); r.GlimpseEnd(); cam.MakeCurrent();
        Cam(new(13f, 17f, 27f), new(0f, -1f, -4f)); await Frames(4); await Snap("7_above");
    }
}
