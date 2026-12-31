using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>--corering-shots (12/31): the gallery from the stair, a Hulk by a crystal, the burst, a door. user://shots_corering.</summary>
public partial class ScreenshotDirector
{
    async Task CoreRingShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_corering"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(23f); var sky = Remiris.World.SkyDriver.Attach(_main, P); sky.Apply(1f); if (_main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } own) own.Visible = false;
        var r = CoreRing.Raise(_main, new Vector3(0f, 1560f, -14000f), P, new[] { "kessel", "varn", "ruhl", "saur" }); P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        P.Movement.Teleport(r.W(new Vector3(0f, 0.05f, 11.6f)), 0f); r.Begin(); await Frames(30); await Snap("1_stair");
        var cam = new Camera3D { Fov = 70f }; r.AddChild(cam); cam.MakeCurrent(); void Cam(Vector3 at, Vector3 look) { cam.Position = at; cam.LookAt(r.W(look), Vector3.Up); }
        Cam(CoreRing.Round(0.5f, 13f) + Vector3.Up * 5.4f, new(0f, 0.4f, -2f)); await Frames(3); await Snap("2_ring");
        var h = r.Hulks[0]; { var l = r.L(h.E); float a = Mathf.Atan2(l.X, l.Z); Cam(CoreRing.Round(a + 0.55f, 12.6f) + Vector3.Up * 2.2f, l + Vector3.Up * 1.2f); } await Frames(3); await Snap("3_hulk");
        var d = r.Doors[1]; P.Movement.Teleport(r.W(d.In + Vector3.Up * 0.05f), Mathf.Atan2(-d.At.X, -d.At.Z)); Cam(d.In * 0.72f + new Vector3(1.8f, 2.4f, 0f), d.At + Vector3.Up * 1.8f); await Frames(4); await Snap("4_door");
    }
}
