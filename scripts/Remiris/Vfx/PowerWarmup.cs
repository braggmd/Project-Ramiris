using Godot;
using Remiris.Shared;

namespace Remiris.Vfx;

/// <summary>
/// Stability lane (12/11, Oriid's playtest: "every new power freezes for a second the first time"). While the loading
/// cover (UI/LoadVeil) settles, each power's burst (both sides, with its PowerLook impact) and the element world's effects
/// are drawn once a few metres in front of the camera, behind the cover, then freed. Their shaders, particle pipelines and
/// cast code are built then instead of on the first cast in play. Once a run per scene load; `-- --no-power-warmup` skips it.
/// The run log (logs/run_*.log) says how many were drawn and how long the frame took.
/// </summary>
public static class PowerWarmup
{
    public const float Distance = 4f;   // PROTOTYPE: metres in front of the camera
    public const float LifeSeconds = 3f;   // PROTOTYPE: the bursts free themselves first (1.6 s); freeing them early with their lights tripped an engine "unpair" error
    public static int Runs { get; private set; }
    public static int LastCount { get; private set; }
    public static bool Off => System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--no-power-warmup") >= 0;

    public static void Run(SceneTree tree)
    {
        if (Off || tree?.CurrentScene == null || DisplayServer.GetName() == "headless") return;
        var cam = tree.Root.GetViewport().GetCamera3D();
        if (cam == null) return;
        var host = new Node3D { Name = "PowerWarmup" };
        tree.CurrentScene.AddChild(host);
        var at = cam.GlobalPosition - cam.GlobalBasis.Z * Distance;
        host.GlobalPosition = at;
        ulong t0 = Time.GetTicksUsec();
        int n = 0;
        try
        {
            foreach (Polarity p in System.Enum.GetValues(typeof(Polarity)))
            {
                Remiris.Field.PolarityFx.Burst(host, at, p, false, 0.5f);
                Remiris.Field.PolarityFx.Burst(host, at, p, true, 0.5f);
                n += 2;
            }
            if (VfxDirector.Instance is { } fx)
                foreach (var id in VfxDirector.WorldIds) { fx.Play(id, at, null, 0); n++; }
        }
        catch (System.Exception e) { Remiris.Diagnostics.FlightRecorder.Note("warmup", "stopped: " + e.Message); }
        Runs++; LastCount = n;
        tree.CreateTimer(LifeSeconds, true).Timeout += () => { if (GodotObject.IsInstanceValid(host)) host.QueueFree(); };
        Remiris.Diagnostics.FlightRecorder.Note("warmup", n + " power and world effects drawn under the loading cover ("
            + ((Time.GetTicksUsec() - t0) / 1000.0).ToString("0") + " ms to make)");
    }
}
