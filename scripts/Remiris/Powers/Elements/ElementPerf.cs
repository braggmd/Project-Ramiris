using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>v9 world chemistry (OPTION, 12/03): the CPU worst case for the element world, as a repeatable bench. Two
/// players in an open grass field 300 m across with a lake, 40 bodies standing in it, a dry wind-driven grass fire
/// that grows to the burning cap, then a storm: rain and a lightning strike every half second (some on the lake, which
/// carries the whole body of water), while both players keep casting (Pyre, Volt, Hoarfrost, Aqua, Thrum) twice a second.
/// Every frame is one ElementWorld.Step at 60 fps; the bench times each one. Budget (PC, one core of the main thread):
/// <see cref="BudgetMeanMs"/> mean and <see cref="BudgetPeakMs"/> for the worst 1 % of frames (a 16.7 ms frame keeps
/// most of itself for everything else). `-- --chem-bench` prints the numbers.</summary>
public static class ElementPerf
{
    public const float BudgetMeanMs = 0.6f, BudgetPeakMs = 2.5f;

    public sealed class Result
    {
        public int Frames; public double MeanMs, P99Ms, MaxMs; public int PeakBurning, PeakActive, Strikes, Casts, Cells;
        public override string ToString() => $"frames={Frames} mean={MeanMs:0.000} ms p99={P99Ms:0.000} ms max={MaxMs:0.00} ms burning<={PeakBurning} active<={PeakActive} cells={Cells} strikes={Strikes} casts={Casts}";
    }

    public static Result Run(Node parent, float fireSeconds = 20f, float stormSeconds = 20f, int bodies = 40, int seed = 7)
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)seed };
        var origin = new Vector3(20000f, 0f, 20000f);
        ElementWorld.Reset();
        ElementWorld.ClimateOn = false;
        ElementWorld.Grid.PaintRegion(new Rect2(origin.X - 150f, origin.Z - 150f, 300f, 300f), origin.Y, Surface.Grass, true);
        ElementWorld.Paint(origin + new Vector3(60f, 0.01f, 60f), new Vector2(50f, 50f), Surface.Water, true);
        ElementWorld.Grid.Wind = new Vector2(1.2f, 0.4f);
        var root = new Node3D { Name = "ChemBench" };
        parent.AddChild(root);
        for (int i = 0; i < bodies; i++)
        {
            var b = new Node3D { Name = "Body" + i };
            root.AddChild(b);
            b.GlobalPosition = origin + new Vector3(rng.RandfRange(-60f, 60f), 0.1f, rng.RandfRange(-60f, 60f));
            b.AddChild(new StatusHost { Name = "StatusHost", Organic = true });
        }
        var seats = new[] { origin + new Vector3(-20f, 0f, 0f), origin + new Vector3(30f, 0f, 30f) };
        Remiris.Vfx.VfxDirector.Instance?.Prewarm();   // as at level load
        var r = new Result();
        if (OS.GetCmdlineUserArgs().Contains("--chem-bench-detail")) ElementWorld.ProfileListeners = new();
        var times = new List<double>();
        var tags = new List<string>();
        var sw = new Stopwatch();
        const float dt = 1f / 60f;
        float t = 0f, nextCast = 0f, nextStrike = 0f;
        ElementWorld.ApplyStimulusAt(origin + new Vector3(-40f, 0.05f, -10f), Stimulus.Heat, 1.5f, 2f);
        ElementWorld.ApplyStimulusAt(origin + new Vector3(10f, 0.05f, -40f), Stimulus.Heat, 1.5f, 2f);
        Polarity[] kit = { Polarity.Thermal, Polarity.Electrostatic, Polarity.Kinetic, Polarity.Aqua, Polarity.Resonant };
        while (t < fireSeconds + stormSeconds)
        {
            bool storm = t >= fireSeconds;
            ElementWorld.Raining = storm;
            ElementWorld.ListenMs = 0; ElementWorld.ListenEvents = 0;
            sw.Restart();
            string tag = "";
            if (t >= nextCast)
            {
                nextCast += 0.5f;
                foreach (var s in seats)
                {
                    var at = s + new Vector3(rng.RandfRange(-8f, 8f), 0.05f, rng.RandfRange(-8f, 8f));
                    ElementWorld.ApplyElementAt(at, kit[r.Casts % kit.Length], 1.2f, -1f, null, Vector3.Forward);
                    tag += "cast:" + kit[r.Casts % kit.Length] + " ";
                    r.Casts++;
                }
            }
            if (storm && t >= nextStrike)
            {
                nextStrike += 0.5f;
                var at = r.Strikes % 3 == 0 ? origin + new Vector3(60f + rng.RandfRange(-20f, 20f), 0.05f, 60f + rng.RandfRange(-20f, 20f))
                                            : origin + new Vector3(rng.RandfRange(-120f, 120f), 0.05f, rng.RandfRange(-120f, 120f));
                Remiris.Field.WeatherHooks.RequestSkyStrike(at, 1f);
                tag += (r.Strikes % 3 == 0 ? "strike:lake " : "strike:field ");
                r.Strikes++;
            }
            ElementWorld.Step(dt);
            sw.Stop();
            times.Add(sw.Elapsed.TotalMilliseconds);
            tags.Add($"t={t:0.00} grid={ElementWorld.LastGridMs:0.00} pieces={ElementWorld.LastPiecesMs:0.00} bodies={ElementWorld.LastBodiesMs:0.00} listen={ElementWorld.ListenMs:0.00}/{ElementWorld.ListenEvents} active={ElementWorld.Grid.Active.Count} {tag}");
            r.PeakBurning = Mathf.Max(r.PeakBurning, ElementWorld.Grid.BurningCount);
            r.PeakActive = Mathf.Max(r.PeakActive, ElementWorld.Grid.Active.Count);
            t += dt;
        }
        r.Cells = ElementWorld.Grid.Count;
        if (ElementWorld.ProfileListeners != null)
            foreach (var kv in ElementWorld.ProfileListeners.OrderByDescending(kv => kv.Value)) GD.Print($"[chem-bench] listener {kv.Key} {kv.Value:0.0} ms");
        if (OS.GetCmdlineUserArgs().Contains("--chem-bench-detail"))
            foreach (var i in Enumerable.Range(0, times.Count).OrderByDescending(i => times[i]).Take(15)) GD.Print($"[chem-bench] {times[i]:0.00} ms {tags[i]}");
        // the first frames warm the JIT; leave them out
        var steady = times.Skip(30).OrderBy(x => x).ToList();
        r.Frames = steady.Count;
        r.MeanMs = steady.Average();
        r.P99Ms = steady[(int)(steady.Count * 0.99)];
        r.MaxMs = steady[^1];
        root.QueueFree();
        ElementWorld.Raining = false;
        ElementWorld.ClimateOn = true;
        ElementWorld.Reset();
        return r;
    }
}
