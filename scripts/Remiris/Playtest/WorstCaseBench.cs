using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.AI;
using Remiris.Coop;
using Remiris.Player;
using Remiris.World;

namespace Remiris.Playtest;

/// <summary>v9 performance pass (12/04): the worst-case benchmark for a real PC or Steam Deck.
/// Run: `Ramiris -- --level=world --bench-worst` (or `godot --path . -- --level=world --bench-worst`). Options:
/// `--bench=DIR` (default user://bench), `--bench-seconds=N` (measured time, default 30), `--perf-target=pc|deck`,
/// `--bench-solo` (no second player), `--perf-skip=foes,fire,coop,weather` (leave parts out to see what costs what), `--bench-stay` (do not quit at the end).
/// In the open world at the player's spawn it stages the heaviest case the game allows: night (22:00), a full blizzard
/// in the ice range, a second player joined and far enough away for split screen, a 160 m grass field set alight in
/// four places with the wind up, and a full pack (<see cref="Pack"/>) hunting both players, who cannot die. The performance
/// overlay is on so a person can watch. It settles for 4 s, then records every frame: frame time, process and physics
/// time, GPU and render-CPU time per view, draw calls, objects, video memory, GC pauses and each system's FrameCost.
/// Writes worst_&lt;stamp&gt;.json (summary and verdict against the target) and worst_&lt;stamp&gt;_frames.csv, prints the
/// summary, and quits. The headless test tag perfworst covers the CPU side in CI; this is for the GPU side.</summary>
public partial class WorstCaseBench : Node
{
    /// <summary>The full pack: a Warden, six Pack Hunters, two Hulks, six Thralls, two Binders and three Cultists.</summary>
    /// <summary>The boss of a `--bench-boss=ID` run, for the report.</summary>
    public static string BossName = "";

    public static readonly string[] Pack =
    {
        "thrall_warden", "thrall_pack", "thrall_pack", "thrall_pack", "thrall_pack", "thrall_pack", "thrall_pack",
        "thrall_hulk", "thrall_hulk", "thrall", "thrall", "thrall", "thrall", "thrall", "thrall", "binder", "binder",
        "cultist", "cultist", "cultist",
    };

    public static bool Wanted() => OS.GetCmdlineUserArgs().Contains("--bench-worst");

    sealed class Row
    {
        public int I;
        public double FrameMs, ProcessMs, PhysicsMs, GpuA, CpuA, GpuB, CpuB, VideoMb, GcMs, SystemsMs;
        public long DrawA, DrawB, Objects, DrawsTotal;
        public int Burning;
    }

    readonly List<Row> _rows = new();
    readonly Dictionary<string, double> _sys = new();
    public string ResultPath { get; private set; }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _ = Run();
    }

    async Task Run()
    {
        var tree = GetTree();
        float seconds = float.TryParse(PlaytestLog.Arg("--bench-seconds=") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var s) && s >= 2f ? s : 30f;
        string outDir = PlaytestLog.Arg("--bench=") ?? "user://bench";
        var skip = (PlaytestLog.Arg("--perf-skip=") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);   // foes, fire, coop, weather: find what a cost comes from
        bool solo = OS.GetCmdlineUserArgs().Contains("--bench-solo") || skip.Contains("coop"), stay = OS.GetCmdlineUserArgs().Contains("--bench-stay");

        // wait for the world and its player
        PlayerController p1 = null;
        for (int i = 0; i < 1800 && p1 == null; i++)
        {
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            p1 = tree.CurrentScene?.GetNodeOrNull<PlayerController>("Player") ?? tree.CurrentScene?.FindChildren("*", nameof(PlayerController), true, false).OfType<PlayerController>().FirstOrDefault();
        }
        if (p1 == null) { GD.PushError("[bench-worst] no player in the scene: run with --level=world"); if (!stay) tree.Quit(2); return; }
        for (int i = 0; i < 60; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        var scene = tree.CurrentScene;

        // night, a full blizzard in the ice range
        CityClock.Reset(); CityClock.StartOverride = 1440 + 22 * 60;
        Weather.Forced = skip.Contains("weather") ? WeatherKind.Clear : WeatherKind.Blizzard; Weather.ForcedZone = ClimateZone.IceRange; Weather.Active = true; Weather.Lead = p1;
        if (scene.FindChildren("*", nameof(SkyDriver), true, false).Count == 0) SkyDriver.Attach(scene, p1, drive: true).OwnsWeather = true;
        if (scene.FindChildren("*", nameof(Remiris.Audio.SoundManager), true, false).Count == 0) Remiris.Audio.SoundManager.AttachWorld(scene, p1);

        // the second player, far enough for split screen
        var home = p1.GlobalPosition;
        PlayerController p2 = null;
        if (!solo)
        {
            var session = p1.GetParent()?.GetNodeOrNull<CoopSession>("CoopSession");
            if (session == null)
            {
                session = CoopSession.Make(p1);
                session.GuestSavePath = "user://bench/guest_bench.json";
                p1.GetParent().AddChild(session);
            }
            session.JoinNow();
            for (int i = 0; i < 5; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            p2 = session.Joined ? session.P2 : null;
            p2?.TeleportTo(home + new Vector3(Remiris.Shared.Constants.CoopSplitDistance + 8f, 0f, 0f), 0f);
        }

        // a grass field round both, lit in four places
        var mid = home + new Vector3(Remiris.Shared.Constants.CoopSplitDistance * 0.5f + 4f, 0f, 0f);
        ElementWorld.AutoStep = true;
        ElementWorld.Paint(mid, new Vector2(160f, 160f), Surface.Grass, outdoors: true);
        if (!skip.Contains("fire")) foreach (var o in new[] { new Vector3(-30f, 0f, -20f), new Vector3(25f, 0f, -25f), new Vector3(-20f, 0f, 30f), new Vector3(35f, 0f, 20f) })
            ElementWorld.ApplyStimulusAt(mid + o, Stimulus.Heat, 1.6f, 3f);

        // the pack, hunting both
        var rng = new RandomNumberGenerator { Seed = 41 };
        var foes = new List<EnemyAI>();
        for (int i = 0; i < (skip.Contains("foes") || PlaytestLog.Arg("--bench-boss=") != null ? 0 : Pack.Length); i++)
        {
            var who = i % 2 == 0 || p2 == null ? p1 : p2;
            float a = rng.RandfRange(0f, Mathf.Tau), r = rng.RandfRange(10f, 18f);
            var e = EnemyAI.Spawn(scene, Pack[i], who.GlobalPosition + new Vector3(Mathf.Cos(a) * r, 0.5f, Mathf.Sin(a) * r), 0f);
            if (e != null) foes.Add(e);
        }
        // `--bench-boss=ID` (data/bosses/ID.json): that boss fight in its arena instead of the pack, hunting player 1
        if (PlaytestLog.Arg("--bench-boss=") is { } bossId)
        {
            var errs = new List<string>();
            var d = Remiris.Story.BossData.Load(bossId, errs);
            if (d == null) GD.PrintErr($"[bench-worst] no boss {bossId}: {string.Join("; ", errs)}");
            else
            {
                var body = EnemyAI.Spawn(scene, d.Body, p1.GlobalPosition + new Vector3(0f, 0.5f, -8f), 0f);
                var run = Remiris.Story.BossRunner.Attach(body, d, p1, _ => true);
                run.Moves.BuildArena(p1.GlobalPosition + new Vector3(0f, 0f, -4f));
                foes.Add(body);
                BossName = d.Name;
            }
        }
        for (int i = 0; i < 3; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        for (int i = 0; i < foes.Count; i++)
        {
            if (!IsInstanceValid(foes[i])) continue;
            foes[i].Target = i % 2 == 0 || p2 == null ? p1 : p2;
            foes[i].Enter(AiState.Chase);
        }
        if (p1.Health != null) p1.Health.GodMode = true;
        if (p2?.Health != null) p2.Health.GodMode = true;

        var overlay = PerfOverlay.Ensure(GetTree().Root);
        PerfOverlay.Benching = true;
        overlay.Show(true);
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
        // settle 4 s (the fire takes hold, the JIT warms)
        double settle = 0; ulong last = Time.GetTicksUsec();
        while (settle < 4.0) { await ToSignal(tree, SceneTree.SignalName.ProcessFrame); ulong n = Time.GetTicksUsec(); settle += (n - last) / 1e6; last = n; }

        // measure
        var rootRid = tree.Root.GetViewportRid();
        var viewB = p2 != null ? tree.Root.FindChildren("CoopViewB", "SubViewport", true, false).OfType<SubViewport>().FirstOrDefault() : null;
        RenderingServer.ViewportSetMeasureRenderTime(rootRid, true);
        if (viewB != null) RenderingServer.ViewportSetMeasureRenderTime(viewB.GetViewportRid(), true);
        FrameCost.Reset(); FrameCost.On = true;
        var gcAt = GC.GetTotalPauseDuration();
        double t = 0; last = Time.GetTicksUsec();
        while (t < seconds)
        {
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            ulong now = Time.GetTicksUsec();
            double ms = (now - last) / 1000.0; last = now; t += ms / 1000.0;
            var gcNow = GC.GetTotalPauseDuration();
            double sysMs = 0;
            foreach (var kv in FrameCost.Take()) { _sys[kv.Key] = _sys.GetValueOrDefault(kv.Key) + kv.Value.ms; sysMs += kv.Value.ms; }
            var row = new Row
            {
                I = _rows.Count, FrameMs = ms,
                ProcessMs = Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0,
                PhysicsMs = Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0,
                GpuA = RenderingServer.ViewportGetMeasuredRenderTimeGpu(rootRid), CpuA = RenderingServer.ViewportGetMeasuredRenderTimeCpu(rootRid),
                DrawA = RenderingServer.ViewportGetRenderInfo(rootRid, RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.DrawCallsInFrame),
                VideoMb = Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1048576.0,
                Objects = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame),
                DrawsTotal = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame),   // all views and passes; the per-view counters can stall on the compatibility renderer
                GcMs = (gcNow - gcAt).TotalMilliseconds, SystemsMs = sysMs, Burning = ElementWorld.Grid.BurningCount,
            };
            gcAt = gcNow;
            if (viewB != null && IsInstanceValid(viewB))
            {
                var rb = viewB.GetViewportRid();
                row.GpuB = RenderingServer.ViewportGetMeasuredRenderTimeGpu(rb); row.CpuB = RenderingServer.ViewportGetMeasuredRenderTimeCpu(rb);
                row.DrawB = RenderingServer.ViewportGetRenderInfo(rb, RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.DrawCallsInFrame);
            }
            _rows.Add(row);
        }
        FrameCost.On = false;
        PerfOverlay.Benching = false;
        int alive = foes.Count(e => IsInstanceValid(e) && e.Health != null && !e.Health.IsDead);
        Save(outDir, p2 != null, alive);
        if (!stay) tree.Quit();
    }

    static double Pct(List<double> sorted, double q) => sorted.Count == 0 ? 0 : sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * q))];

    void Save(string dir, bool split, int alive)
    {
        DirAccess.MakeDirRecursiveAbsolute(dir);
        string stamp = Time.GetDatetimeStringFromSystem().Replace(':', '-').Replace('T', '_');
        string target = PerfOverlay.TargetName();
        double targetMs = target == "deck" ? (split ? 33.3 : 25.0) : 16.6;
        var frame = _rows.Select(r => r.FrameMs).OrderBy(x => x).ToList();
        var gpu = _rows.Select(r => r.GpuA + r.GpuB).OrderBy(x => x).ToList();
        var cpuMain = _rows.Select(r => r.ProcessMs).OrderBy(x => x).ToList();
        var draws = _rows.Select(r => (double)r.DrawsTotal).OrderBy(x => x).ToList();
        int n = Math.Max(1, _rows.Count);
        double fps = _rows.Count / Math.Max(0.001, _rows.Sum(r => r.FrameMs) / 1000.0);
        double over = _rows.Count(r => r.FrameMs > targetMs) * 100.0 / n;
        var sys = _sys.OrderByDescending(kv => kv.Value).ToDictionary(kv => kv.Key, kv => Math.Round(kv.Value / n, 3));
        double sysTotal = sys.Values.Sum();
        string verdict = Pct(frame, 0.95) <= targetMs ? "PASS" : Pct(frame, 0.5) <= targetMs ? "MARGINAL" : "FAIL";
        var d = new Godot.Collections.Dictionary
        {
            ["bench"] = "worst_case_v1", ["when"] = Time.GetDatetimeStringFromSystem(), ["build"] = Remiris.Core.BuildStampGenerated.Sha,
            ["gpu_name"] = RenderingServer.GetVideoAdapterName(), ["gpu_vendor"] = RenderingServer.GetVideoAdapterVendor(),
            ["renderer"] = RenderingServer.GetCurrentRenderingDriverName() + " / " + RenderingServer.GetCurrentRenderingMethod(),
            ["cpu"] = OS.GetProcessorName(), ["cores"] = OS.GetProcessorCount(), ["os"] = OS.GetName(),
            ["resolution"] = GetTree().Root.Size.ToString(), ["render_scale"] = GetTree().Root.Scaling3DScale,
            ["skipped"] = PlaytestLog.Arg("--perf-skip=") ?? "", ["boss"] = BossName, ["target"] = target, ["target_ms"] = targetMs, ["split"] = split, ["foes_alive"] = alive, ["frames"] = _rows.Count,
            ["peak_burning_cells"] = _rows.Count == 0 ? 0 : _rows.Max(r => r.Burning),
            ["fps_avg"] = Math.Round(fps, 1),
            ["frame_ms_p50"] = Math.Round(Pct(frame, 0.5), 2), ["frame_ms_p95"] = Math.Round(Pct(frame, 0.95), 2), ["frame_ms_p99"] = Math.Round(Pct(frame, 0.99), 2),
            ["frames_over_target_pct"] = Math.Round(over, 1),
            ["gpu_ms_p50"] = Math.Round(Pct(gpu, 0.5), 2), ["gpu_ms_p95"] = Math.Round(Pct(gpu, 0.95), 2),
            ["main_process_ms_p50"] = Math.Round(Pct(cpuMain, 0.5), 2), ["main_process_ms_p95"] = Math.Round(Pct(cpuMain, 0.95), 2),
            ["draw_calls_p50"] = Pct(draws, 0.5), ["draw_calls_p95"] = Pct(draws, 0.95), ["draw_calls_per_view_p50"] = Pct(draws, 0.5) / (split ? 2 : 1),
            ["draw_budget_per_view"] = target == "deck" ? 400 : 600,
            ["video_mb_max"] = _rows.Count == 0 ? 0 : Math.Round(_rows.Max(r => r.VideoMb), 0),
            ["gc_pause_ms_total"] = Math.Round(_rows.Sum(r => r.GcMs), 2), ["gc_pause_ms_max"] = _rows.Count == 0 ? 0 : Math.Round(_rows.Max(r => r.GcMs), 2),
            ["systems_ms_total"] = Math.Round(sysTotal, 3), ["systems_budget_ms"] = 5.0,
            ["verdict"] = verdict,
        };
        var sd = new Godot.Collections.Dictionary();
        foreach (var kv in sys) sd[kv.Key] = kv.Value;
        d["systems_ms"] = sd;
        ResultPath = $"{dir}/worst_{stamp}.json";
        using (var f = FileAccess.Open(ResultPath, FileAccess.ModeFlags.Write)) f?.StoreString(EngineCalls.Json(d, "  "));
        var csv = new StringBuilder("i,frame_ms,process_ms,physics_ms,gpu_a_ms,cpu_a_ms,draws_a,gpu_b_ms,cpu_b_ms,draws_b,draws_total,objects,video_mb,gc_ms,systems_ms,burning\n");
        foreach (var r in _rows)
            csv.Append(string.Join(",", r.I, F(r.FrameMs), F(r.ProcessMs), F(r.PhysicsMs), F(r.GpuA), F(r.CpuA), r.DrawA, F(r.GpuB), F(r.CpuB), r.DrawB, r.DrawsTotal, r.Objects, F(r.VideoMb), F(r.GcMs), F(r.SystemsMs), r.Burning)).Append('\n');
        using (var f = FileAccess.Open($"{dir}/worst_{stamp}_frames.csv", FileAccess.ModeFlags.Write)) f?.StoreString(csv.ToString());
        GD.Print($"[bench-worst] {verdict} on {target} ({targetMs:0.0} ms): {fps:0} fps, frame p50 {Pct(frame, 0.5):0.0} / p95 {Pct(frame, 0.95):0.0} ms, gpu p50 {Pct(gpu, 0.5):0.0} ms, draws p50 {Pct(draws, 0.5):0}, systems {sysTotal:0.00} ms, split={split}, foes {alive}/{Pack.Length}");
        GD.Print($"[bench-worst] wrote {ProjectSettings.GlobalizePath(ResultPath)}");
    }

    static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
}
