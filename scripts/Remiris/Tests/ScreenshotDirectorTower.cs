using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Levels;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>--tower-shots (12/31): the island castle and the climb to the ring. user://shots_tower.</summary>
public partial class ScreenshotDirector
{
    async Task TowerShots()
    {
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<PlayerController>("Player"); P.HelpVisible = false;
        foreach (var n in GetTree().Root.FindChildren("*", "CanvasLayer", true, false)) if (n is CanvasLayer c) c.Visible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_tower"); DirAccess.MakeDirRecursiveAbsolute(dir);
        Remiris.Core.StoryFlags.Set("moon.climb_heard");
        var lv = Blockout.Build(_main, "ring_tower", new Vector3(0f, 1560f, 9800f), P); var k = (RingTowerKit)lv.Kit; P.DebugIFrames(600f); await Frames(10);
        if (Remiris.Debugging.TestRoom.Live is { } pad && IsInstanceValid(pad)) pad.SetPhysicsProcess(false);
        GD.Print($"[tower] triangles={k.PlaceTriangles} meshes={k.Place?.FindChildren("*", "MeshInstance3D", true, false).Count} pieces={k.Hung.Count} way={k.Way.Count}");
        var only = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--tower-ids="))?["--tower-ids=".Length..].Split(',');
        RenderingServer.RenderLoopEnabled = false;   // needs --fixed-fps: nothing is drawn while the scene settles
        var cam = new Camera3D { Fov = 70f, Far = 1500f }; _main.AddChild(cam); cam.MakeCurrent();
        async Task Shot(string file, Vector3 stand, Vector3 eye, Vector3 look)
        {
            if (only != null && !only.Contains(file)) return;
            var way = (look - stand) with { Y = 0f }; P.TeleportTo(stand + Vector3.Up * 0.05f, Mathf.Atan2(-way.X, -way.Z)); cam.GlobalPosition = eye; cam.LookAt(look, Vector3.Up);
            await Frames(75); RenderingServer.RenderLoopEnabled = true; await Frames(3); (await View()).SavePng($"{dir}/{file}.png");
            int D(Viewport.RenderInfoType t) => GetTree().Root.GetRenderInfo(t, Viewport.RenderInfo.DrawCallsInFrame);
            GD.Print($"[tower] {file} view={D(Viewport.RenderInfoType.Visible)} shadow={D(Viewport.RenderInfoType.Shadow)} dark={k.Dark:0.00} at={P.GlobalPosition - stand}"); RenderingServer.RenderLoopEnabled = false;
        }
        Vector3 W(string room, float x, float y, float z) => lv.World(lv.Data.RoomById(room), new Vector3(x, y, z)); var up = Vector3.Up; var mid = k.Centre;
        await Shot("1_quay", W("rt_landing", 0f, 0f, 3f), W("rt_landing", -3f, 2.6f, -1.5f), W("rt_landing", 1f, 7f, 20f));
        await Shot("2_court", W("rt_court", 0f, 0f, 5f), W("rt_court", 2.4f, 2.8f, 0.8f), W("rt_court", 0f, 9f, 36f));
        lv.OpenDoor("rt_tower_door"); StoryFlagsOpen();
        Vector3 On(int i) => k.Way[i].At; Vector3 Out(Vector3 p) => (p - mid with { Y = p.Y }).Normalized();
        await Shot("3_stair", On(20), On(16) + up * 2.2f, On(24) + up * 1.2f);
        await Shot("4_over_the_wall", k.Landings[1], k.Landings[1] + Out(k.Landings[1]) * 2f + up * 3f - (k.Hung[0].At.Origin - k.Landings[1]).Normalized() * 5f, k.Hung[2].At.Origin);
        var a = k.Hung[6].At.Origin; await Shot("5_pieces", a, a + (a - k.Hung[7].At.Origin).Normalized() * 6f + Out(a) * 2.5f + up * 3.2f, k.Hung[9].At.Origin);
        var t = k.Hung[^1].At.Origin; var f = (k.GateAt - t).Normalized(); await Shot("6_ring", t - f * 2.6f, t - f * 7f + up * 2.6f + f.Cross(up) * 1.4f, k.GateAt + up * 3.4f);
        await Shot("7_whole", k.Landings[1], mid + new Vector3(58f, 46f, -40f), mid + up * 36f);
        await Shot("8_from_the_sea", W("rt_landing", 0f, 0f, 3f), W("rt_landing", -34f, 9f, -34f), W("rt_court", 4f, 16f, 14f));
    }
    static void StoryFlagsOpen() => Remiris.Core.StoryFlags.Set("moon.gate_opened");
}
