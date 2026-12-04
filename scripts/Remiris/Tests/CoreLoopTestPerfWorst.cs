using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Audio;
using Remiris.Coop;
using Remiris.Playtest;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 performance pass (12/04, DRAFT): the combined worst case. Two players in split screen at night in a full
/// blizzard, a wind-driven grass fire round them, a full pack (Warden, six Pack Hunters, two Hulks, six Thralls, two
/// Binders, three Cultists) hunting both, the sky, the weather, the sound bed and the layered score all running. Times
/// each system per frame with FrameCost and checks the means against FrameCost.Budget and the whole main thread against
/// the budget doc (logic + audio 5 ms of 16.6). CPU only: headless draws nothing, so GPU and draw calls stay with
/// FrameBench. Explicit tag only (`-- --tag perfworst`): it takes about a minute and the numbers depend on the machine.</summary>
public partial class CoreLoopTest
{
    public static string[] WorstPack => WorstCaseBench.Pack;   // one pack for the headless bench and the real-hardware bench

    async Task PerfWorstBench()
    {
        const string T = "perfworst";
        if (P == null) return;
        ReleaseAll();
        bool keepAuto = ElementWorld.AutoStep;
        var keepStart = CityClock.StartOverride;
        var foes = new List<EnemyAI>();
        CoopSession session = null; SkyDriver sky = null; SoundManager sm = null; MusicLayers ml = null;
        var win = GetWindow(); var winWas = win.Size;
        var skip = (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--perf-skip=")) ?? "--perf-skip=")["--perf-skip=".Length..].Split(',');   // isolate a system: foes, fire, coop, weather, audio
        if (skip.Length == 1 && skip[0] == "") skip = Array.Empty<string>();
        try
        {
            ElementWorld.Reset(); Weather.Reset(); CityClock.Reset();
            var home = new Vector3(30f, 0.05f, -55f);
            await Place(home, 0f, 10);
            session = CoopSession.Make(P);
            session.GuestSavePath = "user://test_coop/guest_perf.json";
            AddChild(session);
            if (!skip.Contains("coop")) session.JoinNow();
            await Frames(5);
            var p2 = session.Joined ? session.P2 : null;
            win.Size = new Vector2I(1280, 720);
            p2?.TeleportTo(home + new Vector3(Constants.CoopSplitDistance + 8f, 0f, 0f), 0f);

            // night, a full blizzard in the ice range, the sky and weather driven as in the open world
            WxAt(2, 22f);
            if (!skip.Contains("weather")) Weather.Active = true;
            Weather.Forced = WeatherKind.Blizzard; Weather.ForcedZone = ClimateZone.IceRange; Weather.Lead = P;
            sky = SkyDriver.Attach(_main, P, drive: true); sky.OwnsWeather = true;
            if (!skip.Contains("audio")) { sm = SoundManager.Attach(_main, P); ml = MusicLayers.Attach(_main, P, () => true, () => false); }

            // a grass field 160 m across, lit in four places, with a stiff wind
            ElementWorld.AutoStep = true;
            var mid = home + new Vector3(Constants.CoopSplitDistance * 0.5f + 4f, 0f, 0f);
            ElementWorld.Paint(mid, new Vector2(160f, 160f), Surface.Grass, outdoors: true);
            if (!skip.Contains("fire")) foreach (var o in new[] { new Vector3(-30f, 0f, -20f), new Vector3(25f, 0f, -25f), new Vector3(-20f, 0f, 30f), new Vector3(35f, 0f, 20f) })
                ElementWorld.ApplyStimulusAt(mid + o, Stimulus.Heat, 1.6f, 3f);

            // the pack, round both players, hunting
            var rng = new RandomNumberGenerator { Seed = 41 };
            for (int i = 0; i < (skip.Contains("foes") ? 0 : WorstPack.Length); i++)
            {
                var who = i % 2 == 0 || p2 == null ? (Remiris.Player.PlayerController)P : p2;
                float a = rng.RandfRange(0f, Mathf.Tau), r = rng.RandfRange(10f, 18f);
                var e = EnemyAI.Spawn(_main, WorstPack[i], who.GlobalPosition + new Vector3(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r), 0f);
                if (e == null) continue;
                foes.Add(e);
            }
            await Frames(3);
            for (int i = 0; i < foes.Count; i++)
            {
                var e = foes[i];
                if (!IsInstanceValid(e)) continue;
                e.Target = i % 2 == 0 || p2 == null ? P : p2;
                e.Enter(AiState.Chase);
            }
            if (P.Health != null) P.Health.GodMode = true;
            if (p2?.Health != null) p2.Health.GodMode = true;
            await Frames(60);   // settle and warm the JIT

            // measure
            FrameCost.Reset(); FrameCost.On = true;
            int gc0 = System.GC.CollectionCount(0), gc1 = System.GC.CollectionCount(1), gc2 = System.GC.CollectionCount(2);
            long alloc0 = System.GC.GetAllocatedBytesForCurrentThread();
            var spikes = new List<string>();
            var rows = new List<Dictionary<string, (double ms, int calls)>>();
            var proc = new List<double>(); var phys = new List<double>();
            int peakBurning = 0, frames = 900;
            for (int f = 0; f < frames; f++)
            {
                await Frame();
                var row = FrameCost.Take();
                rows.Add(row);
                if (row.Values.Sum(v => v.ms) > 4.0) spikes.Add($"f{f}: " + string.Join(" ", row.Where(kv => kv.Value.ms > 0.5).Select(kv => $"{kv.Key} {kv.Value.ms:0.0}")) + $" gc0={System.GC.CollectionCount(0) - gc0}");
                proc.Add(Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0);
                phys.Add(Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0);
                peakBurning = Math.Max(peakBurning, ElementWorld.Grid.BurningCount);
            }
            FrameCost.On = false;
            double allocKbPerFrame = (System.GC.GetAllocatedBytesForCurrentThread() - alloc0) / 1024.0 / frames;
            string gcLine = $"gc gen0 {System.GC.CollectionCount(0) - gc0} gen1 {System.GC.CollectionCount(1) - gc1} gen2 {System.GC.CollectionCount(2) - gc2}, {allocKbPerFrame:0.0} KB allocated a frame";
            GD.Print("[perfworst] " + gcLine);
            foreach (var kv in FrameCost.TakeBytes().OrderByDescending(kv => kv.Value)) GD.Print($"[perfworst] alloc {kv.Key} {kv.Value / 1024.0 / frames:0.0} KB a frame");
            foreach (var sp1 in spikes.Take(12)) GD.Print("[perfworst] spike " + sp1);

            var keys = rows.SelectMany(r => r.Keys).Distinct().OrderBy(k => k).ToList();
            var report = new List<string>();
            var over = new List<string>();
            double total = 0;
            foreach (var k in keys)
            {
                var ms = rows.Select(r => r.TryGetValue(k, out var v) ? v.ms : 0.0).OrderBy(x => x).ToList();
                double mean = ms.Average(), p99 = ms[(int)(ms.Count * 0.99)];
                int calls = rows.Max(r => r.TryGetValue(k, out var v) ? v.calls : 0);
                total += mean;
                float budget = FrameCost.Budget.GetValueOrDefault(k, 0.5f);
                report.Add($"{k} {mean:0.00}/{budget:0.00} ms p99 {p99:0.00} ({calls} calls)");
                if (mean > budget) over.Add(k);
            }
            int alive = foes.Count(e => IsInstanceValid(e) && e.Health != null && !e.Health.IsDead);
            var sp = proc.OrderBy(x => x).ToList(); var sph = phys.OrderBy(x => x).ToList();
            string head = $"split={session.Rig?.State.Split} foes {alive}/{WorstPack.Length} burning<={peakBurning} weather {Weather.State.Kind} " +
                          $"process {sp.Average():0.00} ms (p99 {sp[(int)(sp.Count * 0.99)]:0.00}) physics {sph.Average():0.00} ms (p99 {sph[(int)(sph.Count * 0.99)]:0.00}) metered {total:0.00} ms";
            GD.Print("[perfworst] " + head);
            foreach (var line in report) GD.Print("[perfworst]   " + line);
            Last = (head, report);
            Check((skip.Length > 0 || alive >= WorstPack.Length - 2 && peakBurning > 20) && session.Rig != null,
                "perf worst case set up: two players in split, a blizzard at night, a grass fire and a full pack hunting", head, T);
            Check(over.Count == 0, "perf worst case: every system stays inside its frame budget (FrameCost.Budget)",
                (over.Count == 0 ? "" : "OVER: " + string.Join(", ", over) + " | ") + string.Join(" | ", report), T);
            Check(total <= 5.0, "perf worst case: the metered systems together stay under the budget doc's 5 ms of logic and audio", $"{total:0.00} ms", T);

            // the built-in overlay (F12) reads the same scene: frame, GPU per view, draw calls, memory, GC and systems
            var ov = PerfOverlay.Ensure(GetTree().Root);
            ov.Show(true);
            await Frames(75);
            string txt = ov.Text;
            ov.Show(false);
            Check(txt.Contains("fps") && txt.Contains("draws") && txt.Contains("vram") && txt.Contains("systems") && txt.Contains("ai "),
                "perf overlay: F12 shows fps, frame time, GPU per view, draw calls, memory, GC and each system against its budget", txt.Replace("\n", " | "), T);
        }
        finally
        {
            FrameCost.On = false;
            foreach (var e in foes) if (IsInstanceValid(e)) e.QueueFree();
            if (ml != null && IsInstanceValid(ml)) ml.QueueFree();
            if (sm != null && IsInstanceValid(sm)) sm.QueueFree();
            if (sky != null && IsInstanceValid(sky)) sky.QueueFree();
            if (session != null && IsInstanceValid(session)) { session.RequestLeave(); await Frames(3); session.QueueFree(); }
            if (P.Health != null) P.Health.GodMode = false;
            win.Size = winWas;
            ElementWorld.AutoStep = keepAuto; ElementWorld.Reset();
            Weather.Reset(); CityClock.Reset(); CityClock.StartOverride = keepStart;
            await Frames(3);
        }
    }

    /// <summary>The last bench's summary, for a dev overlay or a log.</summary>
    public static (string head, List<string> rows) Last;
}
