using System.Linq;
using Godot;
using Remiris.Levels;
using Remiris.World;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    /// <summary>12/30: the Deep Warren valley from fixed spots with the draws of each view.
    /// godot --path . res://tests/screenshots.tscn -- --warren-sheet --warren-sheet=DIR [--warren-ids=village,gate] [--warren-hours=18.2,12]</summary>
    async System.Threading.Tasks.Task WarrenSheet()
    {
        string Arg(string k, string or) => OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(k)) is { } a ? a[k.Length..] : or;
        var dir = Arg("--warren-sheet=", ProjectSettings.GlobalizePath("user://warren")); DirAccess.MakeDirRecursiveAbsolute(dir);
        var ids = Arg("--warren-ids=", ""); var size = new Vector2I(1280, 720); DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        Remiris.Art.LivingBodies.Immediate = true; RenderingServer.RenderLoopEnabled = false;
        var root = new Node3D { Name = "WarrenScene" }; AddChild(root);
        root.AddChild(new WorldEnvironment { Name = "WorldEnvironment", Environment = new Environment { BackgroundMode = Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial() }, AmbientLightSource = Environment.AmbientSource.Sky, AmbientLightEnergy = 0.6f, TonemapMode = Environment.ToneMapper.Filmic } });
        root.AddChild(new DirectionalLight3D { Name = "DuskSun", LightEnergy = 0.7f, LightColor = new Color("#F0A070"), ShadowEnabled = true, RotationDegrees = new Vector3(-35f, 150f, 0f) });
        var lv = Blockout.Build(root, "rabbit_valley", Vector3.Zero, null, spawnFoes: false); await Frames(3);
        var k = (WarrenKit)lv.Kit; var cam = new Camera3D { Fov = 58f, Far = 3000f }; root.AddChild(cam); cam.MakeCurrent();
        var sky = SkyDriver.Attach(root, cam);
        GD.Print($"[warren] homes={k.Homes} triangles={k.PlaceTriangles}");
        foreach (var h in Arg("--warren-hours=", "18.2,12").Split(','))
        {
            float hour = float.Parse(h, System.Globalization.CultureInfo.InvariantCulture); CityClock.SkipTo(hour); sky.Apply(1f); Remiris.Art.Mason.Hour(hour);
            foreach (var (id, eye, look) in new (string, Vector3, Vector3)[] {
                ("arrive", new(4f, 2.2f, 308f), new(0f, 8f, 0f)), ("falls", new(14f, 2.4f, 268f), new(0f, 15f, 330f)), ("gate", new(7f, 2.4f, 34f), new(0f, 5f, 0f)), ("gate_in", new(-9f, 2.4f, -26f), new(3f, 4.5f, 0f)),
                ("approach", new(-3f, 2.6f, -188f), new(0f, 5.5f, -260f)), ("village", new(24f, 2.1f, -215f), new(-4f, 3.6f, -262f)), ("homes", new(-20f, 1.9f, -238f), new(-46f, 2f, -262f)), ("mine", new(24f, 2f, -216f), new(31f, 1.6f, -236f)), ("anchor", new(20f, 2f, -268f), new(36f, 2f, -286f)),
                ("above", new(70f, 42f, -170f), new(0f, 0f, -268f)), ("mouth", new(5f, 2.4f, -436f), new(0f, 4f, -472f)), ("nim", new(-181f, 2f, 222f), new(-191f, 1.2f, 233f)), ("crack", new(-192f, 2f, 66f), new(-207f, 2.6f, 60f)), ("runs", new(172f, 2.2f, 84f), new(190f, 3f, -20f)) })
            {
                if (ids != "" && !ids.Split(',').Contains(id)) continue;
                k.Feet = eye with { Y = 0f }; cam.LookAtFromPosition(eye, look); if (id == "gate_in") k.ShowGate(true); else if (id == "gate") k.ShowGate(false);
                for (int i = 0; i < 40; i++) { k.Step(1f / 60f); await Frames(1); }
                for (int i = 0; i < 12; i++) k.Talk.Through();
                foreach (var l in GetTree().Root.FindChildren("*", "CanvasLayer", true, false).OfType<CanvasLayer>()) l.Visible = false;
                RenderingServer.RenderLoopEnabled = true; cam.MakeCurrent(); await Frames(4); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                GetViewport().GetTexture().GetImage().SavePng($"{dir}/{id}_{(int)hour}.png");
                int D(Viewport.RenderInfoType t) => GetTree().Root.GetRenderInfo(t, Viewport.RenderInfo.DrawCallsInFrame);
                GD.Print($"[warren] {id} {(int)hour} view={D(Viewport.RenderInfoType.Visible)} shadow={D(Viewport.RenderInfoType.Shadow)} kin={k.KinShown} t={Time.GetTicksMsec() / 1000}"); RenderingServer.RenderLoopEnabled = false;
            }
        }
    }
}
