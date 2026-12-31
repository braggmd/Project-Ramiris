using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Levels;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

/// <summary>--moon-shots (12/31): the moon prison from the gate to the window room. user://shots_moon.</summary>
public partial class ScreenshotDirector
{
    async Task MoonShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_moon"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.World.CityClock.SkipTo(18.4f);
        StoryFlags.Set(EndingRule.FlagBestReady);
        var lv = Blockout.Build(_main, "moon_prison", new Vector3(0f, 1560f, 9800f), P); var k = (MoonKit)lv.Kit; k.Starter.Asleep = true;
        var sky = Remiris.World.SkyDriver.Attach(_main, P); sky.Apply(1f); if (_main.GetNodeOrNull<DirectionalLight3D>("Sun") is { } own) own.Visible = false;
        MoonLook.Raise(lv); P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        GD.Print($"[moon] triangles={k.PlaceTriangles} meshes={k.Place?.FindChildren("*", "MeshInstance3D", true, false).Count}");
        foreach (var e in lv.FoesByRoom.Values.SelectMany(x => x)) if (IsInstanceValid(e)) e.Freeze_(true);
        Vector3 W(string room, float x, float y, float z) => lv.World(lv.Data.RoomById(room), new Vector3(x, y, z));
        var only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--moon-ids="))?["--moon-ids=".Length..].Split(',');   // some of them
        RenderingServer.RenderLoopEnabled = false;   // needs --fixed-fps: nothing is drawn while the scene settles
        async Task Snap(string file)
        {
            if (only != null && !only.Contains(file)) return;
            RenderingServer.RenderLoopEnabled = true; await Frames(3); (await View()).SavePng($"{dir}/{file}.png");
            int D(Viewport.RenderInfoType t) => GetTree().Root.GetRenderInfo(t, Viewport.RenderInfo.DrawCallsInFrame);
            GD.Print($"[moon] {file} view={D(Viewport.RenderInfoType.Visible)} shadow={D(Viewport.RenderInfoType.Shadow)} t={Time.GetTicksMsec() / 1000}"); RenderingServer.RenderLoopEnabled = false;
        }
        var cam = new Camera3D { Fov = 70f }; _main.AddChild(cam); cam.MakeCurrent();
        async Task Shot(string file, string room, Vector3 stand, Vector3 eye, Vector3 look)
        {
            P.TeleportTo(W(room, stand.X, stand.Y + 0.05f, stand.Z), Mathf.Pi); cam.GlobalPosition = W(room, eye.X, eye.Y, eye.Z); cam.LookAt(W(room, look.X, look.Y, look.Z), Vector3.Up);
            await Frames(90); await Snap(file);
        }
        await Shot("1_gate", "moon_gate", new(0f, 0f, 3f), new(1.6f, 2.2f, 0.4f), new(0f, 1.4f, 14f));
        P.TeleportTo(W("moon_hall1", 0f, 0f, 35f), Mathf.Pi); cam.GlobalPosition = W("moon_hall1", 2.2f, 2.4f, 31f); cam.LookAt(W("moon_hall1", 0f, 1.6f, 40f), Vector3.Up);
        for (int i = 0; i < 110; i++) { if (i % 20 == 0) k.Hit(Polarity.Luminous, W("moon_hall1", 0f, 1f, 39.8f)); await Frames(1); }
        await Snap("2_wall"); k.LeaveOpen();
        await Shot("3_scaffold", "moon_hall2", new(0f, 0f, 3f), new(3f, 5f, 0.6f), new(-3f, 6f, 30f));
        await Shot("4_ramp", "moon_hall3", new(0f, 0f, 4f), new(3f, 3.2f, 0.6f), new(0f, 4f, 30f));
        await Shot("5_landing", "moon_door_landing", new(0f, 0f, 5f), new(3f, 3.2f, 1f), new(0f, 2f, 20f));
        await Shot("6_window", "moon_last_room", new(0f, 0f, 8f), new(4f, 5f, 2f), new(0f, 9f, 60f));
        await Shot("7_stair", "moon_last_room", new(0f, 0f, 44f), new(9f, 5f, 36f), new(0f, 5f, 60f));
        var seal = k.Endings.Spots["seal_stone"].At; var tie = k.Endings.Spots["tether_line"]; var mid = W("moon_last_room", 0f, 0f, 30f);
        async Task At(string file, Vector3 at, Vector3 look) { var off = (mid - at).Normalized(); P.TeleportTo(at + off * 2f + Vector3.Up * 0.05f, 0f); cam.GlobalPosition = at + off * 9f + Vector3.Up * 3.4f; cam.LookAt(look, Vector3.Up); await Frames(90); await Snap(file); }
        await At("8_seal", seal, seal + Vector3.Up); await At("9_tether", tie.At, tie.At.Lerp(tie.To, 0.25f));
    }
}
