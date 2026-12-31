using System.Linq;
using Godot;
using Remiris.Levels;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    /// <summary>12/31: the Pyre's last shaft after the store has burned, with the rubble way up.
    /// godot --path . res://tests/screenshots.tscn -- --shaft-sheet --shaft-sheet=DIR</summary>
    async System.Threading.Tasks.Task ShaftSheet()
    {
        var dir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shaft-sheet="))?["--shaft-sheet=".Length..] ?? ProjectSettings.GlobalizePath("user://shaft"); DirAccess.MakeDirRecursiveAbsolute(dir);
        var size = new Vector2I(1280, 720); DisplayServer.WindowSetSize(size); GetWindow().Size = size; RenderingServer.RenderLoopEnabled = false;
        PyreKit.Register(); var root = new Node3D { Name = "ShaftScene" }; AddChild(root);
        root.AddChild(new WorldEnvironment { Name = "WorldEnvironment", Environment = new Environment { BackgroundMode = Environment.BGMode.Color, BackgroundColor = new Color("#15120F"), AmbientLightSource = Environment.AmbientSource.Color, AmbientLightColor = new Color("#8A7A6C"), AmbientLightEnergy = 0.55f, TonemapMode = Environment.ToneMapper.Filmic } });
        var lv = Blockout.Build(root, "pyre", Vector3.Zero, null, spawnFoes: false); await Frames(8); ((PyreKit)lv.Kit).BlowStore(); await Frames(20);
        var cam = new Camera3D { Fov = 68f, Near = 0.05f, Far = 200f }; root.AddChild(cam); cam.MakeCurrent(); var at = lv.Data.RoomById("pyre_r6").At;
        foreach (var (id, eye, look) in new[] { ("shaft_foot", new Vector3(-1f, 1.7f, 0.8f), new Vector3(0.6f, 4.2f, 9f)), ("shaft_turn", new Vector3(1.2f, 6.4f, 9.1f), new Vector3(6f, 7.6f, 8.3f)), ("shaft_top", new Vector3(3.6f, 11f, 7.6f), new Vector3(-2f, 12f, 8.4f)) })
        {
            cam.LookAtFromPosition(at + eye, at + look); await Frames(30);
            foreach (var l in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) l.Visible = false;
            RenderingServer.RenderLoopEnabled = true; cam.MakeCurrent(); await Frames(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{id}.png"); GD.Print($"[shaft] {id} view={GetTree().Root.GetRenderInfo(Viewport.RenderInfoType.Visible, Viewport.RenderInfo.DrawCallsInFrame)}"); RenderingServer.RenderLoopEnabled = false;
        }
    }
}
