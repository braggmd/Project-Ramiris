using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Playtest;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 AI r9 (OPTION, 12/04): the AI's frame cost in a 20-foe fight, and foes that get stuck. Tag aiperf.</summary>
public partial class CoreLoopTest
{
    async Task AiPerfTests()
    {
        ReleaseAll();
        ElementWorld.Reset();
        var home = new Vector3(-80f, 0.05f, 140f);
        await Place(home, 0f, 10);
        P.DebugIFrames(900f);
        var made = new List<EnemyAI>();
        bool onWas = FrameCost.On;
        try
        {
            for (int i = 0; i < WorstCaseBench.Pack.Length; i++)
            {
                float a = Mathf.Tau * i / WorstCaseBench.Pack.Length;
                var e = EnemyAI.Spawn(_main, WorstCaseBench.Pack[i], home + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (9f + i % 3 * 2f), a + Mathf.Pi);
                made.Add(e);
            }
            await Frames(3);
            foreach (var e in made) { e.Target = P; e.Sense.Awareness = 1f; e.Sense.LastKnown = P.GlobalPosition; e.Sense.HasLastKnown = true; e.Enter(AiState.Chase); }
            await Frames(60);   // settle: squads form, tickets hand out
            FrameCost.On = true; FrameCost.Reset(); FrameCost.TakeBytes();
            var ms = new List<double>();
            var sub = new Dictionary<string, (double ms, double max, long b)>();
            long bytes = 0;
            for (int i = 0; i < 300; i++)
            {
                P.Health.SetCurrent(P.Health.MaxHealth);
                await Frame();
                var t = FrameCost.Take();
                ms.Add(t.TryGetValue(FrameCost.Ai, out var x) ? x.ms : 0.0);
                var bb = FrameCost.TakeBytes();
                bytes += bb.GetValueOrDefault(FrameCost.Ai);
                foreach (var (k, v) in t) if (k.StartsWith("p.")) { var o = sub.GetValueOrDefault(k); sub[k] = (o.ms + v.ms, System.Math.Max(o.max, v.ms), o.b + bb.GetValueOrDefault(k)); }
            }
            FrameCost.On = onWas;
            ms.Sort();
            double mean = ms.Average(), p95 = ms[(int)(ms.Count * 0.95)], max = ms[^1];
            float budget = FrameCost.Budget[FrameCost.Ai];
            GD.Print($"[aiperf] 20 foes: mean {mean:0.00} ms p95 {p95:0.00} max {max:0.00} budget {budget} alloc/frame {bytes / 300} B");
            Check(mean <= budget * 2.5f, "aiperf a 20-foe fight's AI stays near its frame budget on this machine (the container's CPU is slow; the budget is for the target PC)",
                $"mean={mean:0.00}ms p95={p95:0.00} max={max:0.00} budget={budget} alloc={bytes / 300}B/frame", "aiperf");
        }
        finally
        {
            FrameCost.On = onWas;
            foreach (var e in made) if (IsInstanceValid(e)) e.QueueFree();
            await Frames(3);
        }
    }
}
