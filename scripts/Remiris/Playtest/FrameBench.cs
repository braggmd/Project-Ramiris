using Godot;
using Remiris.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Remiris.Playtest;

/// <summary>
/// v9 frame-time bench (systems thread; spec: performance and platform budget v1).
/// Run: `godot --path . -- --bench=DIR` (DIR is any folder; default user://bench). Optional: `--bench-paths=res://...json`,
/// `--bench-seconds=N` (per path), `--bench-scale=0.75` (3D render scale), `--bench-only=id,id`.
/// For each camera path in data/playtest/bench_paths.json it loads the scene, lets it settle, then flies one camera (solo)
/// and then two cameras in two half-screen views (split) along the path, and records per frame: frame time, CPU and GPU
/// render time per view, process and physics time, draw calls per view, objects, video and static memory, and .NET GC pauses.
/// Writes bench_&lt;stamp&gt;.json (summary against the budget), bench_&lt;stamp&gt;_frames.csv, and quits.
/// A path with no "points" orbits the scene's visible bounds, so new scenes need no coordinates.
/// The scene's own camera and player stay in the tree; the root viewport stops drawing 3D while the bench views are up.
/// </summary>
public partial class FrameBench : Node
{
    sealed class PathDef
    {
        public string Id, Scene, Kind;
        public List<Vector3> Points = new();
        public Vector3? Look;
        public float Seconds;
        public bool Split = true;
        public int BudgetDrawCalls, BudgetDrawCallsDeck, BudgetDrawCallsDeckSplit;
    }

    sealed class Frame
    {
        public string Path, Mode;
        public int I;
        public double FrameMs, ProcessMs, PhysicsMs, CpuA, GpuA, CpuB, GpuB, VideoMb, StaticMb, GcMs;
        public long DrawA, DrawB, Objects;
    }

    readonly List<Frame> _frames = new();
    string _outDir;
    float _seconds = 12f;
    float _scale = 1f;
    const int SettleFrames = 90;

    public static bool Wanted() => PlaytestLog.Arg("--bench=") != null || OS.GetCmdlineUserArgs().Contains("--bench");

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _outDir = PlaytestLog.Arg("--bench=") ?? "user://bench";
        if (float.TryParse(PlaytestLog.Arg("--bench-seconds=") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var s) && s > 1) _seconds = s;
        if (float.TryParse(PlaytestLog.Arg("--bench-scale=") ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out var sc) && sc > 0.2f) _scale = sc;
        _ = Run();
    }

    async Task Run()
    {
        var paths = LoadPaths(PlaytestLog.Arg("--bench-paths=") ?? "res://data/playtest/bench_paths.json");
        var only = PlaytestLog.Arg("--bench-only=");
        if (only != null) { var keep = only.Split(','); paths = paths.Where(p => keep.Contains(p.Id)).ToList(); }
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = 0;
        var tree = GetTree();
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);   // let the boot scene finish adding its children first
        var summaries = new List<Godot.Collections.Dictionary>();
        foreach (var p in paths)
        {
            if (!ResourceLoader.Exists(p.Scene)) { GD.PushWarning($"[bench] {p.Id}: no scene {p.Scene}, skipped"); continue; }
            tree.ChangeSceneToFile(p.Scene);
            for (int i = 0; i < SettleFrames; i++) await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            if (p.Points.Count == 0) Orbit(p);
            PlaytestLog.BeatStart("bench." + p.Id);   // also exercises the playtest log when -- --playtest is on
            summaries.Add(await Fly(p, false));
            if (p.Split) summaries.Add(await Fly(p, true));
            PlaytestLog.BeatEnd("bench." + p.Id);
        }
        Save(summaries);
        tree.Quit();
    }

    async Task<Godot.Collections.Dictionary> Fly(PathDef p, bool split)
    {
        var tree = GetTree();
        var root = tree.Root;
        var world = root.FindWorld3D();
        var size = root.GetVisibleRect().Size;
        root.Disable3D = true;
        var views = new List<(SubViewportContainer box, SubViewport vp, Camera3D cam)>();
        int n = split ? 2 : 1;
        for (int v = 0; v < n; v++)
        {
            var box = new SubViewportContainer { Stretch = true, Position = new Vector2(split ? v * size.X / 2 : 0, 0), Size = new Vector2(split ? size.X / 2 : size.X, size.Y) };
            var vp = new SubViewport { World3D = world, Size = new Vector2I((int)box.Size.X, (int)box.Size.Y), Scaling3DScale = _scale, Msaa3D = root.Msaa3D, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
            var cam = new Camera3D { Current = true, Far = 800f };
            vp.AddChild(cam);
            box.AddChild(vp);
            AddChild(box);
            RenderingServer.ViewportSetMeasureRenderTime(vp.GetViewportRid(), true);
            views.Add((box, vp, cam));
        }
        string mode = split ? "split" : "solo";
        var mine = new List<Frame>();
        double t = 0;
        ulong last = Time.GetTicksUsec();
        TimeSpan gcLast = GC.GetTotalPauseDuration();
        int i = 0;
        // Two warm-up frames so the new views exist before the first measured frame.
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        last = Time.GetTicksUsec();
        while (t < p.Seconds)
        {
            float u = (float)(t / p.Seconds);
            Place(views[0].cam, p, u);
            if (split) Place(views[1].cam, p, (u + 0.5f) % 1f);   // the second player is half a path behind, as two players drift apart
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            ulong now = Time.GetTicksUsec();
            double ms = (now - last) / 1000.0;
            last = now;
            t += ms / 1000.0;
            var gcNow = GC.GetTotalPauseDuration();
            var f = new Frame
            {
                Path = p.Id,
                Mode = mode,
                I = i++,
                FrameMs = ms,
                ProcessMs = Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000.0,
                PhysicsMs = Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000.0,
                VideoMb = Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1048576.0,
                StaticMb = Performance.GetMonitor(Performance.Monitor.MemoryStatic) / 1048576.0,
                Objects = (long)Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame),
                GcMs = (gcNow - gcLast).TotalMilliseconds,
            };
            gcLast = gcNow;
            var ra = views[0].vp.GetViewportRid();
            f.CpuA = RenderingServer.ViewportGetMeasuredRenderTimeCpu(ra);
            f.GpuA = RenderingServer.ViewportGetMeasuredRenderTimeGpu(ra);
            f.DrawA = RenderingServer.ViewportGetRenderInfo(ra, RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.DrawCallsInFrame);
            if (split)
            {
                var rb = views[1].vp.GetViewportRid();
                f.CpuB = RenderingServer.ViewportGetMeasuredRenderTimeCpu(rb);
                f.GpuB = RenderingServer.ViewportGetMeasuredRenderTimeGpu(rb);
                f.DrawB = RenderingServer.ViewportGetRenderInfo(rb, RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.DrawCallsInFrame);
            }
            mine.Add(f);
        }
        foreach (var v in views) v.box.QueueFree();
        root.Disable3D = false;
        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        _frames.AddRange(mine);
        return Summary(p, mode, mine);
    }

    static void Place(Camera3D cam, PathDef p, float u)
    {
        int segs = p.Points.Count - 1;
        if (segs < 1) { cam.Position = p.Points.Count == 1 ? p.Points[0] : Vector3.Up * 10; return; }
        float x = u * segs;
        int k = Math.Min((int)x, segs - 1);
        var pos = p.Points[k].Lerp(p.Points[k + 1], x - k);
        var ahead = p.Points[Math.Min(k + 1, segs)];
        var look = p.Look ?? (ahead.DistanceTo(pos) > 0.5f ? ahead : pos + Vector3.Forward);
        cam.Position = pos;
        if (look.DistanceTo(pos) > 0.01f) cam.LookAt(look, Vector3.Up);
    }

    /// <summary>No points given: a ring at a third of the bounds' radius, 12 m up, looking at the centre (a street-height
    /// path for kind "street", 1.6 m up through the middle).</summary>
    void Orbit(PathDef p)
    {
        var box = new Aabb();
        bool any = false;
        foreach (var node in GetTree().CurrentScene?.FindChildren("*", "VisualInstance3D", true, false) ?? new Godot.Collections.Array<Node>())
        {
            if (node is not VisualInstance3D vi || !vi.IsVisibleInTree()) continue;
            var b = vi.GlobalTransform * vi.GetAabb();
            if (b.Size.Length() > 2000f) continue;   // sky and huge ground planes would swamp the bounds
            box = any ? box.Merge(b) : b;
            any = true;
        }
        var c = any ? box.GetCenter() : Vector3.Zero;
        float r = any ? Math.Max(8f, new Vector2(box.Size.X, box.Size.Z).Length() / 6f) : 20f;
        float floor = any ? box.Position.Y : 0f;
        if (p.Kind == "street")
        {
            p.Points.Add(new Vector3(c.X - r * 1.5f, floor + 1.6f, c.Z));
            p.Points.Add(new Vector3(c.X + r * 1.5f, floor + 1.6f, c.Z));
            p.Look = null;
            return;
        }
        for (int a = 0; a <= 16; a++)
        {
            float ang = a / 16f * Mathf.Tau;
            p.Points.Add(new Vector3(c.X + Mathf.Cos(ang) * r, floor + 12f, c.Z + Mathf.Sin(ang) * r));
        }
        p.Look = new Vector3(c.X, floor + 1.5f, c.Z);
    }

    Godot.Collections.Dictionary Summary(PathDef p, string mode, List<Frame> fs)
    {
        var ms = fs.Select(f => f.FrameMs).OrderBy(x => x).ToList();
        double Pct(double q) => ms.Count == 0 ? 0 : ms[Math.Min(ms.Count - 1, (int)Math.Floor(q * (ms.Count - 1)))];
        double avg = ms.Count == 0 ? 0 : ms.Average();
        // 1% low: the average frame rate of the slowest 1% of frames.
        var slow = ms.Skip((int)(ms.Count * 0.99)).ToList();
        double low1 = slow.Count == 0 ? 0 : 1000.0 / slow.Average();
        long drawFrame = fs.Count == 0 ? 0 : (long)fs.Average(f => f.DrawA + f.DrawB);
        long drawView = fs.Count == 0 ? 0 : (long)fs.Average(f => Math.Max(f.DrawA, f.DrawB));
        int budget = p.BudgetDrawCalls * (mode == "split" ? 2 : 1);
        return new Godot.Collections.Dictionary
        {
            ["path"] = p.Id,
            ["scene"] = p.Scene,
            ["mode"] = mode,
            ["frames"] = fs.Count,
            ["avgMs"] = R(avg),
            ["avgFps"] = R(avg > 0 ? 1000.0 / avg : 0),
            ["p99Ms"] = R(Pct(0.99)),
            ["maxMs"] = R(ms.LastOrDefault()),
            ["low1Fps"] = R(low1),
            ["framesOver50Ms"] = ms.Count(x => x > 50.0),
            ["cpuRenderMs"] = R(fs.Average(f => f.CpuA + f.CpuB)),
            ["gpuRenderMs"] = R(fs.Average(f => f.GpuA + f.GpuB)),
            ["processMs"] = R(fs.Average(f => f.ProcessMs)),
            ["physicsMs"] = R(fs.Average(f => f.PhysicsMs)),
            ["drawCallsPerView"] = drawView,
            ["drawCallsFrame"] = drawFrame,
            ["drawCallsMax"] = fs.Count == 0 ? 0 : fs.Max(f => f.DrawA + f.DrawB),
            ["drawBudgetPc"] = budget,
            ["drawBudgetDeck"] = mode == "split" ? p.BudgetDrawCallsDeckSplit : p.BudgetDrawCallsDeck,
            ["drawOverPc"] = budget > 0 && drawFrame > budget,
            ["objects"] = fs.Count == 0 ? 0 : (long)fs.Average(f => f.Objects),
            ["videoMb"] = R(fs.Count == 0 ? 0 : fs.Max(f => f.VideoMb)),
            ["staticMb"] = R(fs.Count == 0 ? 0 : fs.Max(f => f.StaticMb)),
            ["gcPauseMs"] = R(fs.Sum(f => f.GcMs)),
            ["gcPauseMaxMs"] = R(fs.Count == 0 ? 0 : fs.Max(f => f.GcMs)),
        };
    }

    static double R(double v) => Math.Round(v, 2);

    void Save(List<Godot.Collections.Dictionary> summaries)
    {
        bool absolute = _outDir.StartsWith("/") || _outDir.Contains(":\\") || _outDir.StartsWith("user://") || _outDir.StartsWith("res://");
        string dir = absolute ? _outDir : ProjectSettings.GlobalizePath("res://") + _outDir;
        DirAccess.MakeDirRecursiveAbsolute(dir);
        string stamp = Time.GetDatetimeStringFromSystem(false, true).Replace(":", "").Replace(" ", "_").Replace("-", "");
        var info = Engine.GetVersionInfo();
        var machine = new Godot.Collections.Dictionary
        {
            ["build"] = Remiris.Core.BuildStampGenerated.Sha,
            ["godot"] = (string)info["string"],
            ["os"] = OS.GetName(),
            ["cpu"] = OS.GetProcessorName(),
            ["cores"] = OS.GetProcessorCount(),
            ["gpu"] = RenderingServer.GetVideoAdapterName(),
            ["gpuVendor"] = RenderingServer.GetVideoAdapterVendor(),
            ["gpuApi"] = RenderingServer.GetVideoAdapterApiVersion(),
            ["gpuType"] = RenderingServer.GetVideoAdapterType().ToString(),
            ["renderer"] = (string)ProjectSettings.GetSetting("rendering/renderer/rendering_method"),
            ["driver"] = RenderingServer.GetCurrentRenderingDriverName(),
            ["window"] = GetTree().Root.GetVisibleRect().Size.ToString(),
            ["scale3d"] = _scale,
            ["steamDeck"] = OS.GetEnvironment("SteamDeck") == "1",
        };
        var doc = new Godot.Collections.Dictionary { ["machine"] = machine, ["seconds"] = _seconds, ["results"] = new Godot.Collections.Array(summaries.Select(s => (Variant)s)) };
        using (var f = FileAccess.Open($"{dir}/bench_{stamp}.json", FileAccess.ModeFlags.Write)) f?.StoreString(EngineCalls.Json(doc, "  "));
        var csv = new StringBuilder("path,mode,i,frameMs,processMs,physicsMs,cpuA,gpuA,cpuB,gpuB,drawA,drawB,objects,videoMb,staticMb,gcMs\n");
        foreach (var r in _frames)
            csv.Append(string.Join(",", r.Path, r.Mode, r.I, F(r.FrameMs), F(r.ProcessMs), F(r.PhysicsMs), F(r.CpuA), F(r.GpuA), F(r.CpuB), F(r.GpuB), r.DrawA, r.DrawB, r.Objects, F(r.VideoMb), F(r.StaticMb), F(r.GcMs))).Append('\n');
        using (var f = FileAccess.Open($"{dir}/bench_{stamp}_frames.csv", FileAccess.ModeFlags.Write)) f?.StoreString(csv.ToString());
        GD.Print($"[bench] wrote {dir}/bench_{stamp}.json ({summaries.Count} runs, {_frames.Count} frames)");
    }

    static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    List<PathDef> LoadPaths(string file)
    {
        var list = new List<PathDef>();
        var text = FileAccess.GetFileAsString(file);
        var parsed = string.IsNullOrEmpty(text) ? default : Json.ParseString(text);
        if (parsed.VariantType != Variant.Type.Dictionary) { GD.PushWarning($"[bench] cannot read {file}"); return list; }
        var d = parsed.AsGodotDictionary();
        foreach (var v in d["paths"].AsGodotArray())
        {
            var o = v.AsGodotDictionary();
            var p = new PathDef
            {
                Id = (string)o["id"],
                Scene = (string)o["scene"],
                Kind = o.ContainsKey("kind") ? (string)o["kind"] : "orbit",
                Seconds = o.ContainsKey("seconds") ? (float)o["seconds"].AsDouble() : _seconds,
                Split = !o.ContainsKey("split") || o["split"].AsBool(),
                BudgetDrawCalls = o.ContainsKey("budgetDrawCalls") ? (int)o["budgetDrawCalls"] : 600,
                BudgetDrawCallsDeck = o.ContainsKey("budgetDrawCallsDeck") ? (int)o["budgetDrawCallsDeck"] : 400,
                BudgetDrawCallsDeckSplit = o.ContainsKey("budgetDrawCallsDeckSplit") ? (int)o["budgetDrawCallsDeckSplit"] : 700,
            };
            if (PlaytestLog.Arg("--bench-seconds=") != null) p.Seconds = _seconds;
            if (o.ContainsKey("points")) foreach (var pt in o["points"].AsGodotArray()) { var a = pt.AsGodotArray(); p.Points.Add(new Vector3((float)a[0], (float)a[1], (float)a[2])); }
            if (o.ContainsKey("look")) { var a = o["look"].AsGodotArray(); p.Look = new Vector3((float)a[0], (float)a[1], (float)a[2]); }
            list.Add(p);
        }
        return list;
    }
}
