using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--infected-shots (12/31): the street, a line walking, a line broken, a shut drain, the fire, Hessa. user://shots_infected.</summary>
public partial class ScreenshotDirector
{
    async Task InfectedShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_infected"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(22.5f);
        var sky = Remiris.World.SkyDriver.Attach(_main, P); sky.Apply(1f); if (_main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } own) own.Visible = false;
        P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        async Task Until(System.Func<bool> done) { RenderingServer.RenderLoopEnabled = false; for (int i = 0; i < 60 * 25 && !done(); i++) { P.Health.Heal(99f); await Frames(1); } RenderingServer.RenderLoopEnabled = true; await Frames(3); }
        float off = 0f; Camera3D cam = null; InfectedStreet r = null;
        void Cam(Vector3 at, Vector3 look) { cam.Position = at; cam.LookAt(r.W(look), Vector3.Up); }
        void Up() { if (r != null) { foreach (var e in r.Foes.ToList()) e.QueueFree(); r.QueueFree(); } r = InfectedStreet.Raise(_main, new Vector3(0f, 1560f, -11300f - off), P); off += 200f; }
        Up(); P.Movement.Teleport(r.W(InfectedStreet.StartAt + Vector3.Up * 0.05f), 0f); r.Begin(InfectedStreet.Stance.Cleanse); await Until(() => r.Seconds > 1f); await Snap("1_street");
        cam = new Camera3D { Fov = 65f }; r.AddChild(cam); cam.MakeCurrent();
        await Until(() => r.Lines[0].S == InfectedStreet.Do.March && r.Lines[0].T < -0.1f || r.Out.Count > 0 && r.L(r.Out[0].Node).DistanceTo(r.Houses[4].Door) > 3f); await Until(() => r.Lines[0].People.Count > 0 && Mathf.Abs(r.L(r.Lines[0].Lead).X) < 2.6f); { var l = r.L(r.Lines[0].Lead); Cam(l + new Vector3(3.4f, 2f, -4.6f), l + new Vector3(0f, 0.9f, 1.2f)); } await Snap("2_line");
        { var l = r.L(r.Lines[0].Lead); P.Movement.Teleport(r.W(l + new Vector3(0f, 0.05f, -2.6f)), Mathf.Pi); Cam(l + new Vector3(-3.6f, 2.3f, -5f), l + new Vector3(0f, 0.9f, 2f)); } await Frames(26); await Snap("3_stood");
        P.Movement.Teleport(r.W(new Vector3(1.9f, 0.05f, 2f)), -1.2f); r.ShutDrain(r.Drains[0]); r.Cast(Polarity.Kinetic, r.W(r.Drains[1].At)); await Until(() => r.Drains[0].Grey < 0.3f); Cam(new(-1f, 2.6f, 6.5f), new(1.6f, 0.2f, -3f)); await Snap("4_drain");
        Cam(new(1.6f, 1.6f, -9.4f), InfectedStreet.ChildAt + new Vector3(0f, 0.6f, 0f)); await Snap("5_child");
        Up(); cam = new Camera3D { Fov = 65f }; r.AddChild(cam); cam.MakeCurrent(); P.Movement.Teleport(r.W(new Vector3(0f, 0.05f, 10f)), 0f); r.Begin(InfectedStreet.Stance.Clear); foreach (var h in r.Houses) r.Knock(h); await Frames(40); Cam(new(3f, 3.4f, 13f), new(0f, 1f, -4f)); await Snap("6_knock");
        await Until(() => r.CanLight); r.Light(); await Until(() => r.ShutCount == 3); Cam(new(0f, 4f, 12f), new(0f, 1.2f, -14f)); await Snap("7_fire");
        r.DebugBreak(); P.Movement.Teleport(r.W(InfectedStreet.HessaAt + new Vector3(-1f, 0.05f, 4.5f)), 0f); await Until(() => r.Hessa.Sounding); { var l = r.L(r.Hessa); Cam(new Vector3(Mathf.Clamp(l.X - 2f, -2.5f, 2.5f), 1.7f, l.Z + 3.4f), l + new Vector3(0f, 1.3f, 0f)); } await Frames(8); await Snap("8_hessa");
    }
}
