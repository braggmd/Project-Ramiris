using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--vault-shots (12/31): the vault stair's hall, the Whispering Veil with its flock on a curtain, the Sunscar with a Hulk caught in
/// the light, and the Mire. user://shots_vaults.</summary>
public partial class ScreenshotDirector
{
    async Task VaultShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_vaults"); DirAccess.MakeDirRecursiveAbsolute(dir);
        var r = VaultStair.Raise(_main, new Vector3(0f, 1560f, -7400f), P);
        P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        async Task Snap(string file) => (await View()).SavePng($"{dir}/{file}.png");
        async Task Quick(int n) { RenderingServer.RenderLoopEnabled = false; await Frames(n); RenderingServer.RenderLoopEnabled = true; await Frames(6); }
        void Put(Vector3 at, Vector3 look) => P.Movement.Teleport(r.W(at + Vector3.Up * 0.05f), Mathf.Atan2(-(look - at).X, -(look - at).Z));
        Put(VaultStair.StartAt, Vector3.Zero); await Frames(40); await Snap("1_hall");
        r.Begin(); var veil = r[VaultStair.Kind.Veil]; r.Turn(veil); Put(veil.Dir * 6f, veil.Centre); await Frames(40); await Snap("2_key");
        foreach (var e in veil.Pack.ToList()) e.QueueFree(); veil.Pack.Clear();
        var cam = new Camera3D { Fov = 72f }; r.AddChild(cam); cam.MakeCurrent();
        void Cam(Vector3 at, Vector3 look) { cam.Position = at; cam.LookAt(r.W(look), Vector3.Up); }
        Put(veil.Centre - veil.Dir * 6f, veil.Centre); r.Cast(Polarity.Kinetic, r.W(r.Curtains[2].At + Vector3.Up)); await Quick(90);
        Cam(veil.Centre - veil.Dir * 9.4f + Vector3.Up * 4f, veil.Centre + Vector3.Up); await Frames(4); await Snap("3_veil");
        r.Turn(veil); var sun = r[VaultStair.Kind.Sunscar]; r.Turn(sun); foreach (var e in sun.Pack.ToList()) e.QueueFree(); sun.Pack.Clear();
        Put(sun.Centre - sun.Dir * 8.5f, sun.Centre); Cam(sun.Centre - sun.Dir * 9.4f + Vector3.Up * 4.4f, sun.Centre + Vector3.Up * 0.6f); await Quick(300); await Snap("4_sunscar");
        r.Turn(sun); var mire = r[VaultStair.Kind.Mire]; r.Turn(mire); foreach (var e in mire.Pack.ToList()) e.QueueFree(); mire.Pack.Clear();
        Put(mire.Centre, mire.Centre + mire.Dir); Cam(mire.Centre - mire.Dir * 9.4f + Vector3.Up * 4f, mire.Centre + Vector3.Up * 0.6f); r.Cast(Polarity.Kinetic, r.W(mire.Centre + new Vector3(0f, 0f, 5f))); await Quick(120); await Snap("5_mire");
        Cam(mire.Centre + mire.Dir * 8f + Vector3.Up * 3.2f, mire.Centre - mire.Dir * 6f); await Frames(4); await Snap("6_mire_back");
    }
}
