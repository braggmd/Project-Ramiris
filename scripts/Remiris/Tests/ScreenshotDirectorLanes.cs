using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--porter-shots (12/31): the porter's lanes and the cart on the fifth street. user://shots_porter.</summary>
public partial class ScreenshotDirector
{
    async Task PorterShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_porter"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(18.6f);
        P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        async Task Quick(int n) { RenderingServer.RenderLoopEnabled = false; for (int i = 0; i < n; i++) { P.Health.Heal(99f); await Frames(1); } RenderingServer.RenderLoopEnabled = true; await Frames(6); }
        BackStreet r; var cam = new Camera3D { Fov = 68f };
        void Cam(Vector3 at, Vector3 look) { if (cam.GetParent() == null) r.AddChild(cam); cam.Position = at; cam.LookAt(r.W(look), Vector3.Up); cam.MakeCurrent(); }
        var a = PorterLane.Raise(_main, new Vector3(0f, 1560f, -10200f), P); r = a; Remiris.Story.RoadLight.Raise(a, "porter_lane"); Remiris.Art.Mason.Hour(19f);
        P.Movement.Teleport(a.W(PorterLane.StartAt + Vector3.Up * 0.05f), 0f); a.Begin(); await Quick(80); await Snap("1_lane");
        P.Movement.Teleport(a.W(a.Beside(9.9f, -2.05f) + Vector3.Up * 0.05f), 0f); for (int i = 0; i < 60 * 8 && !a.Looking; i++) await Quick(1);
        Cam(new(2.2f, 1.7f, -6.5f), new(0f, 1f, -19f)); await Frames(6); await Snap("2_look");
        Cam(new(-1.5f, 2.6f, -21.5f), new(9f, 1f, -24f)); await Frames(4); await Snap("3_corner"); Cam(new(1.5f, 2.2f, -52f), new(0f, 1.4f, -66f)); await Frames(4); await Snap("4_gate"); Cam(new(12f, 46f, -20f), new(12f, 0f, -36f)); await Frames(4); await Snap("5_above");
        cam.GetParent().RemoveChild(cam); if (IsInstanceValid(a.Porter)) a.Porter.QueueFree(); _main.RemoveChild(a); a.QueueFree(); await Frames(4);
        var b = FifthCart.Raise(_main, new Vector3(0f, 1560f, -10800f), P); r = b; Remiris.Story.RoadLight.Raise(b, "fifth_street");
        P.Movement.Teleport(b.W(FifthCart.StartAt + Vector3.Up * 0.05f), 0f); b.Begin(); await Quick(60); await Snap("6_street"); Cam(new(-3f, 2f, -9.4f), new(0f, 0.8f, -16f)); await Frames(4); await Snap("7_cart");
        Cam(new(2f, 2f, -21f), new(0f, 0.8f, -14f)); await Frames(4); await Snap("8_front"); b.Cast(Polarity.Thermal, b.W(new(0f, 0.9f, -b.CartAlong))); await Quick(30); Cam(new(-2f, 3f, -5f), new(0f, 0.8f, -15f)); await Frames(4); await Snap("9_fire");
        Cam(new(1f, 2.6f, -53f), new(0f, 0f, -64f)); await Frames(4); await Snap("10_grate");
    }
}
