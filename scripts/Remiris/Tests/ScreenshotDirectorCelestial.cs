using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Art;
using Remiris.Core;
using Remiris.Player;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>--celestial-shots (12/31): the Celestial's own body, pose by pose. user://shots_celestial.</summary>
public partial class ScreenshotDirector
{
    async Task CelestialShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_celestial"); DirAccess.MakeDirRecursiveAbsolute(dir); await Frames(6);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        var o = new Vector3(0f, 900f, 4000f); var floor = new StaticBody3D(); floor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(400f, 1f, 400f) } }); floor.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(400f, 1f, 400f) }, MaterialOverride = Mason.Wall(new Color("#6E6C60"), Pat.Earth) }); _main.AddChild(floor); floor.GlobalPosition = o + Vector3.Down * 0.5f;
        P.TeleportTo(o + new Vector3(0f, 0.05f, 9f), 0f); P.DebugIFrames(600f); var light = RoadLight.Raise(_main, "stopped_sky"); await Frames(4);
        var d = BossData.Load("celestial_sky", new List<string>()); var e = EnemyAI.Spawn(_main, d.Body, o, Mathf.Pi); BossRunner.Attach(e, d, P, _ => true); e.Freeze_(true); await Frames(4);
        var b = e.GetNode<CelestialBody>(ProxyArt.LookName); GD.Print($"[cel] triangles={b.Triangles} eyes={CelestialBody.CrescentEyes + CelestialBody.OtherEyes}"); P.Lock?.Release("shot");
        var only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--cel-ids="))?["--cel-ids=".Length..].Split(',');
        RenderingServer.RenderLoopEnabled = false;   // needs --fixed-fps: nothing is drawn while the scene settles
        var cam = new Camera3D { Fov = 60f }; _main.AddChild(cam); cam.MakeCurrent();
        async Task Shot(string file, string pose, float at, Vector3 eye, Vector3 look, int frames = 100)
        {
            if (only != null && !only.Contains(file)) return;
            b.Hold = ("idle", 0f); await Frames(30); if (at > 1f) { b.Hold = (pose, 1f); await Frames(70); frames = 26; } b.Hold = (pose, at); await Frames(frames);
            cam.GlobalPosition = o + eye; cam.LookAt(o + look, Vector3.Up); RenderingServer.RenderLoopEnabled = true; await Frames(3); (await View()).SavePng($"{dir}/{file}.png"); RenderingServer.RenderLoopEnabled = false;
            GD.Print($"[cel] {file} face={b.Face:0.00} raised={b.Raised:0.00}");
        }
        var far = new Vector3(3.6f, 2.4f, 13f); var mid = new Vector3(0f, 4.4f, 0f);
        await Shot("1_idle", "idle", 0f, far, mid); await Shot("2_face", "open", 1f, new(1.4f, 3.6f, 6.6f), new(0f, 4.8f, 0f), 160); await Shot("3_tear", "tear", 1f, far, mid);
        await Shot("4_tear_blow", "tear", 2f, far, mid); await Shot("5_gather", "gather", 1f, far, mid); await Shot("6_fold", "fold", 2f, far, mid);
        await Shot("7_grasp", "grasp", 1f, far, mid); await Shot("8_lift", "lift", 2f, far, mid); await Shot("9_edge", "edge", 1f, far, mid);
        if (only != null && !only.Any(x => x.StartsWith("fight"))) return;
        // where it is really fought: the window room
        light?.QueueFree(); e.QueueFree(); floor.QueueFree(); StoryFlags.Set(EndingRule.FlagBestReady);
        var lv = Remiris.Levels.Blockout.Build(_main, "moon_prison", new Vector3(0f, 1560f, 9800f), P); var k = (Remiris.Levels.MoonKit)lv.Kit; k.Starter.Asleep = true; MoonLook.Raise(lv); k.LeaveOpen(); await Frames(10);
        foreach (var x in lv.FoesByRoom.Values.SelectMany(q => q)) if (IsInstanceValid(x)) x.Freeze_(true);
        var room = lv.Data.RoomById("moon_last_room"); var c0 = lv.World(room, new Vector3(0f, 0f, 30f)); P.TeleportTo(c0 + new Vector3(0f, 0.05f, -9f), Mathf.Pi); await Frames(20);
        var f = CelestialFight.Begin(_main, c0, P, "seal_stone"); f.Ending = () => "best"; await Frames(4);
        foreach (int tier in new[] { 2, 3 })
        {
            if (f.Moves?.Data.Id != (tier == 2 ? "celestial_sky" : "celestial_land")) f.DebugTier(tier); await Frames(200); f.Body.Freeze_(true); var look = f.Body.GetNodeOrNull<CelestialBody>(ProxyArt.LookName); if (look == null) { GD.Print("[cel] no body in the fight"); continue; }
            var at = f.Body.GlobalPosition; P.TeleportTo(at + new Vector3(0f, 0.05f, -8f), Mathf.Pi); look.Hold = tier == 2 ? ("tear", 1f) : ("open", 1f); await Frames(100);
            cam.GlobalPosition = P.GlobalPosition + new Vector3(2.4f, 2.6f, -4.6f); cam.LookAt(at + Vector3.Up * 4.6f, Vector3.Up); RenderingServer.RenderLoopEnabled = true; await Frames(3); (await View()).SavePng($"{dir}/fight_{tier}.png");
            int D(Viewport.RenderInfoType t) => GetTree().Root.GetRenderInfo(t, Viewport.RenderInfo.DrawCallsInFrame); GD.Print($"[cel] fight_{tier} view={D(Viewport.RenderInfoType.Visible)} shadow={D(Viewport.RenderInfoType.Shadow)}"); RenderingServer.RenderLoopEnabled = false;
        }
    }
}
