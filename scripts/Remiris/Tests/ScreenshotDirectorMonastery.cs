using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--monastery-shots (12/31): the yard at nightfall, the Cult at the one burning lamp, the barred door, the ice, the fire and the shelf. user://shots_monastery.</summary>
public partial class ScreenshotDirector
{
    async Task MonasteryShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_monastery"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(21.5f);
        var r = Monastery.Raise(_main, new Vector3(0f, 1560f, -8100f), P); r.Still = true;
        var sky = Remiris.World.SkyDriver.Attach(_main, P); sky.Apply(1f); if (_main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } own) own.Visible = false;   // the city's own night, as in play
        P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        // drawing is off while the game plays on; needs --fixed-fps
        async Task Quick(int n) { RenderingServer.RenderLoopEnabled = false; await Frames(n); RenderingServer.RenderLoopEnabled = true; await Frames(6); }
        P.Movement.Teleport(r.W(Monastery.StartAt + Vector3.Up * 0.05f), Mathf.Pi); await Quick(50); await Snap("1_yard");
        var cam = new Camera3D { Fov = 70f }; r.AddChild(cam); cam.MakeCurrent();
        void Cam(Vector3 at, Vector3 look) { cam.Position = at; cam.LookAt(r.W(look), Vector3.Up); }
        Cam(new(1f, 2.4f, -15.4f), new(0.6f, 1f, -21f)); await Frames(4); await Snap("2_shelf");
        r.Begin(); r.SetLamp(r[Monastery.Hall.Rite], false, true); r.SetLamp(r[Monastery.Hall.Cistern], false, true); P.Movement.Teleport(r.W(new(-9f, 0.05f, 6f)), 0.9f);
        for (int i = 0; i < 4; i++) r.Raider("thrall_pack", new(-3f + i * 1.6f, 0.05f, 9f + i % 2)); r.Raider("thrall_hulk_shield", new(2f, 0.05f, 12f));
        await Quick(90); Cam(new(7f, 6.5f, 11f), new(-8f, 0.5f, 0f)); await Frames(4); await Snap("3_lamp");
        await Quick(200); r.Cast(Polarity.Thermal, r.W(r[Monastery.Hall.Planks].Centre)); await Quick(30); Cam(new(-5f, 2.8f, 3.5f), new(-19f, 1f, 0f)); await Frames(4); await Snap("4_fire");
        foreach (var e in r.Foes().ToList()) e.QueueFree(); await Frames(3); r.SetLamp(r[Monastery.Hall.Cistern], true, true);
        for (int i = 0; i < 3; i++) r.Raider("thrall_pack", Monastery.PoolAt + new Vector3(i - 1f, 0.1f, i % 2)).Freeze_(true);
        P.Movement.Teleport(r.W(new(11f, 0.05f, 0f)), -Mathf.Pi / 2f); Cam(new(15.2f, 3.1f, 2.6f), new(22f, 0.6f, 0f)); await Quick(20); await Snap("5_ice");
        Cam(new(20f, 17f, 26f), new(0f, 0f, -3f)); await Frames(4); await Snap("6_above");
    }
}
