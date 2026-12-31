using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Levels;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    /// <summary>12/31: the reefs of the Azure Shallows and the wood of Ironroot, site by site, from a player's eye.
    /// godot --path . res://tests/screenshots.tscn -- --ground-sheet --ground-sheet=DIR [--ground-ids=a_r1,t_r2]</summary>
    async System.Threading.Tasks.Task GroundSheet()
    {
        string Arg(string k) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(k + "="))?[(k.Length + 1)..];
        var dir = Arg("--ground-sheet") ?? ProjectSettings.GlobalizePath("user://ground"); DirAccess.MakeDirRecursiveAbsolute(dir); var pick = Arg("--ground-ids")?.Split(',');
        var size = new Vector2I(1280, 720); DisplayServer.WindowSetSize(size); GetWindow().Size = size; RenderingServer.RenderLoopEnabled = false; AquaKit.ForceLight = ThrumKit.ForceLight = true; PyreKit.Register();
        var shots = new[]
        {
            ("a_basin", "aqua", new Vector3(10.5f, 2.2f, 24.5f), new Vector3(6f, 0.3f, 30.5f)), ("a_bank", "aqua", new Vector3(1.5f, 2.4f, 316f), new Vector3(-4.5f, 0.5f, 326f)),
            ("a_r1", "aqua", new Vector3(3f, 2.4f, 27f), new Vector3(0f, 3f, 48f)), ("a_r2", "aqua", new Vector3(6f, 2.6f, 104f), new Vector3(-7f, 5f, 150f)), ("a_hall", "aqua", new Vector3(-6f, 8.2f, 134f), new Vector3(-10f, 6.2f, 153f)), ("a_shelf", "aqua", new Vector3(-24f, 3f, 186f), new Vector3(-10f, 4f, 153f)),
            ("a_r3", "aqua", new Vector3(-37f, 2.4f, 216f), new Vector3(-40.5f, 2.6f, 230f)), ("a_r4", "aqua", new Vector3(2.5f, 2.8f, 291f), new Vector3(0f, 2f, 312f)), ("a_r5", "aqua", new Vector3(5f, 2.6f, 441f), new Vector3(0f, 3f, 460f)), ("a_r6", "aqua", new Vector3(5f, 2.8f, 536f), new Vector3(0f, 3f, 560f)), ("a_keeper", "aqua", new Vector3(4f, 3f, 655f), new Vector3(0f, 8f, 730f)),
            ("t_r1", "thrum", new Vector3(3.5f, 2.4f, 24f), new Vector3(0f, 4f, 46f)), ("t_r2", "thrum", new Vector3(4f, 2.6f, 76f), new Vector3(0f, 4f, 95f)), ("t_ring", "thrum", new Vector3(5f, 2.6f, 112f), new Vector3(0f, 4f, 150f)), ("t_r3", "thrum", new Vector3(4f, 2.4f, 208f), new Vector3(-0.5f, 2.8f, 220f)),
            ("t_loop", "thrum", new Vector3(-46f, 2.6f, 214f), new Vector3(-90f, 3f, 212f)), ("t_r4", "thrum", new Vector3(26f, 2.6f, 295f), new Vector3(30f, 2.4f, 310f)), ("t_climb", "thrum", new Vector3(4f, 2.6f, 338f), new Vector3(24f, 6f, 362f)), ("t_top", "thrum", new Vector3(42f, 29.4f, 353f), new Vector3(42f, 25f, 385f)), ("t_keeper", "thrum", new Vector3(5f, 3f, 500f), new Vector3(0f, 12f, 576f)),
            ("t_bells", "thrum", new Vector3(2f, 2.2f, 527f), new Vector3(0f, 6f, 542f)), ("t_stone", "thrum", new Vector3(-5f, 2f, 526f), new Vector3(-9.9f, 1.8f, 530.1f)), ("t_sap", "thrum", new Vector3(1.5f, 1.7f, 23.5f), new Vector3(0f, 0.7f, 26.6f)), ("t_shrine", "thrum", new Vector3(21f, 2f, 299f), new Vector3(18f, 1.5f, 306f)),
            ("t_hush", "thrum", new Vector3(-73.5f, 2.3f, 133f), new Vector3(-76f, 2.8f, 124f)), ("t_stump", "thrum", new Vector3(170f, 2.2f, 546f), new Vector3(165.6f, 1.1f, 552.4f)), ("t_far", "thrum", new Vector3(134f, 2.6f, 362f), new Vector3(136f, 3f, 392f)),
        };
        foreach (var lab in shots.Where(s => pick == null || pick.Contains(s.Item1)).GroupBy(s => s.Item2))
        {
            var root = new Node3D { Name = "GroundScene" }; AddChild(root); root.AddChild(new WorldEnvironment { Name = "WorldEnvironment", Environment = new Environment() });
            var lv = Blockout.Build(root, lab.Key, Vector3.Zero, null, spawnFoes: false); await Frames(14); GD.Print($"[ground] {lab.Key} triangles={((SiteKit)lv.Kit).GroundTriangles}"); var cam = new Camera3D { Fov = 68f, Near = 0.05f, Far = 700f }; root.AddChild(cam); cam.MakeCurrent();
            foreach (var (id, _, eye, look) in lab)
            {
                if (lv.Kit is AquaKit ak && id == "a_hall" && ak.Halls == AquaKit.HallStep.Flooded) { ak.Feet = lv.World(lv.Data.RoomById("aqua_r2"), new Vector3(-10f, 0f, 0f)); ak.Pump(); ak.PullLever(); ak.Pump(); await Frames(240); }
                if (lv.Kit is ThrumKit tk && id == "t_ring") { tk.Hit(Remiris.Shared.Polarity.Resonant, lv.World(lv.Data.RoomById("thrum_r2"), Vector3.Zero)); await Frames(3); }
                cam.LookAtFromPosition(eye, look); await Frames(4); if (OS.GetCmdlineUserArgs().Contains("--ground-list")) foreach (var g in lv.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>().Where(g => g.IsVisibleInTree() && g.GlobalPosition.DistanceTo(look) < 9f)) GD.Print($"[list] {id} {lv.GetPathTo(g)} at {g.GlobalPosition.Snapped(0.1f)} {g.GetAabb().Size.Snapped(0.1f)} {(g as MeshInstance3D)?.Mesh?.GetClass()} {g.MaterialOverride?.GetClass()}"); foreach (var l in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) l.Visible = false;
                RenderingServer.RenderLoopEnabled = true; cam.MakeCurrent(); await Frames(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                GetViewport().GetTexture().GetImage().SavePng($"{dir}/{id}.png"); GD.Print($"[ground] {id} view={GetTree().Root.GetRenderInfo(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.DrawCallsInFrame)}"); RenderingServer.RenderLoopEnabled = false;
            }
            root.QueueFree(); await Frames(3);
        }
    }
}
