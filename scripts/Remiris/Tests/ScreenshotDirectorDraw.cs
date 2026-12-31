using System.Linq;
using Godot;
using Remiris.Levels;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    /// <summary>12/30: the inside of the Draw labyrinth from fixed spots with the draws of each view.
    /// godot --path . res://tests/screenshots.tscn -- --draw-sheet --draw-sheet=DIR [--draw-ids=fork,hall] [--old-draw]</summary>
    async System.Threading.Tasks.Task DrawSheet()
    {
        string Arg(string k, string or) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(k)) is { } a ? a[k.Length..] : or;
        var dir = Arg("--draw-sheet=", ProjectSettings.GlobalizePath("user://draw")); DirAccess.MakeDirRecursiveAbsolute(dir);
        var ids = Arg("--draw-ids=", ""); var size = OS.GetCmdlineUserArgs().Contains("--draw-small") ? new Vector2I(800, 450) : new Vector2I(1280, 720); DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        Remiris.Art.LivingBodies.Immediate = true; RenderingServer.RenderLoopEnabled = false; DrawKit.ForceLight = true;
        var root = new Node3D { Name = "DrawScene" }; AddChild(root);
        root.AddChild(new WorldEnvironment { Name = "WorldEnvironment", Environment = new Environment { BackgroundMode = Environment.BGMode.Color, BackgroundColor = new Color("#20242C"), AmbientLightSource = Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = 0.4f, TonemapMode = Environment.ToneMapper.Filmic } });
        var lv = Blockout.Build(root, "draw", Vector3.Zero, null, spawnFoes: false); await Frames(4);
        var k = (DrawKit)lv.Kit; var cam = new Camera3D { Fov = 65f, Near = 0.05f, Far = 400f }; root.AddChild(cam); cam.MakeCurrent();
        async System.Threading.Tasks.Task Run(int n) { for (int i = 0; i < n; i++) { k.Step(1f / 60f); await Frames(1); } }
        GD.Print($"[draw] triangles={k.PlaceTriangles} meshes={k.Place?.FindChildren("*", "MeshInstance3D", true, false).Count}");
        // (room or "keeper" or "well"; eye and look in its frame; what has happened first)
        foreach (var (id, room, eye, look, act) in new (string, string, Vector3, Vector3, System.Action)[] {
            ("gate", "draw_gate", new(0.6f, 1.7f, 0.9f), new(0f, 1.1f, 9f), null), ("gate_back", "draw_gate", new(-0.6f, 1.7f, 8.8f), new(0f, 1.2f, 0f), null),
            ("fall_top", "draw_r1", new(0f, 1.8f, -1.6f), new(0f, -0.2f, 5f), null), ("fall_shaft", "draw_r1", new(-2.6f, -9f, 1.4f), new(3f, -21f, 5f), () => k.DropFloor()), ("fall_moss", "draw_r1", new(-2.6f, -38f, 1.6f), new(2.5f, -24f, 6f), null),
            ("ledge", "draw_r1", new(3f, -18.6f, 2.6f), new(2.9f, -19.6f, 8f), null), ("crawl", "draw_r2", new(0f, 0.85f, 6f), new(0f, 0.6f, 14f), null),
            ("fork", "draw_r3", new(1.6f, 1.75f, 0.4f), new(-1.2f, 1.2f, 9f), null), ("fork_listener", "draw_r3", new(1.9f, 1.6f, 3.2f), new(0f, 1f, 6f), null), ("fork_right", "draw_r3", new(4.6f, 1.7f, 4f), new(0f, 1.2f, 12f), null),
            ("hall", "draw_r4", new(-3.6f, 1.75f, 1f), new(1.5f, 4.6f, 9f), null), ("hall_roll", "draw_r4", new(-1f, 1.75f, 2f), new(1f, 5f, 9f), () => k.Pull(Polarity.Gravitational, "east")), ("hall_east", "draw_r4", new(-3.6f, 1.75f, 1.4f), new(1.5f, 4.6f, 9f), null),
            ("dark", "draw_r5", new(DrawKit.SafeX(9.5f), 1.7f, 9.5f), new(DrawKit.SafeX(15f), 0.2f, 15.5f), null), ("dark_pit", "draw_r5", new(DrawKit.SafeX(13.2f), 1.7f, 13.0f), new(DrawKit.Wind(15f) + 0.9f, -2f, 15.4f), null),
            ("weight", "draw_r6", new(5.4f, 1.8f, 1.6f), new(-3f, 4.5f, 11f), null), ("weight_fly", "draw_r6", new(5.4f, 1.8f, 1.6f), new(-3f, 4.5f, 11f), () => { for (int i = 0; i < 8; i++) k.Lift(i); }), ("weight_up", "draw_r6", new(6.2f, 2.2f, 1.4f), new(-1f, 6.8f, 12f), () => { foreach (var p in k.Pieces.Where(p => p.Id == "r6_big").ToList()) for (int i = 0; i < 30 && !k.GreatStoneUp; i++) { k.Hit(Polarity.Gravitational, p.At); k.Step(0.25f); } }),
            ("chamber", "keeper", new(2.2f, 2f, 1.6f), new(0f, 1.6f, 10f), null), ("listener", "keeper", new(1.3f, 1.6f, 4f), new(0f, 1.0f, 7f), null), ("chamber_well", "keeper", new(-3f, 1.8f, 9f), new(5f, 0.6f, 7f), null),
            ("well_up", "well", new(-3f, 1.7f, -3f), new(1.5f, 34f, 3f), null), ("well_throne", "well", new(0f, 61.6f, -3.6f), new(0f, 60.8f, 5f), null), ("well_down", "well", new(-4f, 58f, -4f), new(2f, 0f, 3f), null) })
        {
            if (ids != "" && !ids.Split(',').Contains(id)) { act?.Invoke(); continue; }
            Transform3D frame = room == "keeper" ? new(Basis.Identity, lv.Data.Keeper.At) : room == "well" ? new(Basis.Identity, (lv.Sides as DrawSides)?.WellFloor ?? Vector3.Zero) : new(Basis.Identity, lv.Data.RoomById(room).At);
            var at = frame * eye; k.Feet = at with { Y = at.Y - 1.7f }; cam.LookAtFromPosition(at, frame * look);
            await Run(id == "dark" ? 90 : 25); act?.Invoke(); await Run(id is "hall_roll" or "weight_fly" ? 12 : 58);
            foreach (var l in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) l.Visible = false;
            RenderingServer.RenderLoopEnabled = true; cam.MakeCurrent(); await Frames(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{id}.png");
            int D(Viewport.RenderInfoType t) => GetTree().Root.GetRenderInfo(t, Viewport.RenderInfo.DrawCallsInFrame);
            GD.Print($"[draw] {id} view={D(Viewport.RenderInfoType.Visible)} shadow={D(Viewport.RenderInfoType.Shadow)} t={Time.GetTicksMsec() / 1000}"); RenderingServer.RenderLoopEnabled = false;
        }
    }
}
