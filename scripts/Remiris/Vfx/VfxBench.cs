using System.Linq;
using Godot;
using Remiris.World;

namespace Remiris.Vfx;

/// <summary>`-- --vfx-bench`: a worst-case element scene (a grass field alight in many places, burning timber buildings,
/// steam off a pond, live water, crystal blasts) under one camera. It measures the GPU frame time with the effects
/// hidden and then shown, prints the difference against the spec's 1.5 ms budget, the live particles and the lights on,
/// then quits. Run it on a real GPU (the cloud box only has a software rasterizer, so its numbers say nothing).</summary>
public partial class VfxBench : Node3D
{
    int _frame;
    double _base, _fx;
    int _baseN, _fxN;
    const int Warm = 90, Sample = 240;

    public override void _Ready()
    {
        var env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("#2a2f3a"), GlowEnabled = true };
        AddChild(new WorldEnvironment { Environment = env });
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50, 30, 0), LightEnergy = 0.4f });
        var cam = new Camera3D { Position = new Vector3(0, 14, 26), Current = true };
        AddChild(cam);
        cam.LookAt(new Vector3(0, 0, 0));
        var ground = new CsgBox3D { Size = new Vector3(80, 1, 80), Position = new Vector3(0, -0.5f, 0), UseCollision = true };
        AddChild(ground);
        ElementWorld.Reset();
        ElementWorld.Paint(new Vector3(-8, 0.02f, 0), new Vector2(40, 40), Surface.Brush, outdoors: false);
        ElementWorld.Paint(new Vector3(18, 0.02f, 0), new Vector2(10, 10), Surface.Water, outdoors: false);
        for (int i = 0; i < 8; i++)
        {
            var hut = new CsgBox3D { Size = new Vector3(4, 3, 4), Position = new Vector3(-24 + i * 5f, 1.5f, -14), UseCollision = true };
            AddChild(hut);
            hut.AddChild(new Breakable { Name = "Breakable", Mat = StructMat.Timber, Owned = false, MaxHp = 5000f });
        }
        var rng = new RandomNumberGenerator { Seed = 7 };
        for (int i = 0; i < 40; i++) ElementWorld.ApplyStimulusAt(new Vector3(rng.RandfRange(-27, 11), 0.05f, rng.RandfRange(-19, 19)), Stimulus.Heat, 1.5f, 0.6f);
        foreach (var b in Breakable.All.Where(b => b.IsInsideTree())) b.Ignite(null);
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
    }

    public override void _Process(double delta)
    {
        _frame++;
        // keep it at its worst: steam and live water every half second, a crystal blast every 2 s
        if (_frame % 30 == 0)
        {
            ElementWorld.ApplyStimulusAt(new Vector3(16, 0.05f, 0), Stimulus.Heat, 1f, 2f);
            ElementWorld.ApplyStimulusAt(new Vector3(20, 0.05f, 2), Stimulus.Shock, 1f, 1f);
        }
        if (_frame % 120 == 0) VfxDirector.Instance?.Play("fx_crystal_blow", new Vector3(rngX(), 0.5f, -4f), null, 2);
        var fx = VfxDirector.Instance;
        var vfxRoot = fx;
        double gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid());
        int phase = _frame / (Warm + Sample);
        int inPhase = _frame % (Warm + Sample);
        if (vfxRoot != null) vfxRoot.Visible = phase != 0;   // phase 0: effects hidden (the scene alone); phase 1: shown
        if (inPhase >= Warm)
        {
            if (phase == 0) { _base += gpu; _baseN++; }
            else if (phase == 1) { _fx += gpu; _fxN++; }
        }
        if (phase >= 2)
        {
            double b = _baseN > 0 ? _base / _baseN : 0, f = _fxN > 0 ? _fx / _fxN : 0;
            double d = f - b;
            GD.Print($"[vfx-bench] gpu ms: scene {b:0.000}, with effects {f:0.000}, effects cost {d:0.000} (budget {VfxSpec.GpuMs:0.0}) -> {(d <= VfxSpec.GpuMs ? "within budget" : "OVER budget")}");
            GD.Print($"[vfx-bench] live particles {fx?.LiveParticles} (cap {VfxDirector.LiveCap}), fire lights {fx?.FireLightsOn}/{VfxSpec.FireLights}, other lights {fx?.OtherLightsOn}/{VfxSpec.OtherLights}, adapter {RenderingServer.GetVideoAdapterName()}");
            GetTree().Quit();
        }
    }

    float rngX() => -20f + (_frame / 120 % 8) * 5f;
}
