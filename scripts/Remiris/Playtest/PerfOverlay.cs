using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;

namespace Remiris.Playtest;

/// <summary>v9 performance pass (12/04, DRAFT): the built-in performance overlay. F12 shows or hides it, and
/// `-- --perf-overlay` starts with it on (handy on a Steam Deck, where F keys are awkward). It reads, once a second:
/// fps and frame time (average and worst), main-thread process and physics time, GPU and render-CPU time per view
/// (the main view plus each split-screen view), draw calls, objects and primitives, video and static memory, .NET
/// garbage collections and their pause, and each game system's CPU share from <see cref="FrameCost"/> against its budget.
/// Numbers over budget turn red. While it is up FrameCost metering is on (a few hundred timer reads a frame).
/// Budgets from the performance and platform budget v1: 60 fps on the recommended PC (16.6 ms), 40 on a Steam Deck
/// (25 ms; 30 = 33.3 ms in split screen).</summary>
public partial class PerfOverlay : CanvasLayer
{
    public static PerfOverlay I { get; private set; }
    public const Key ToggleKey = Key.F12;

    Label _text;
    PanelContainer _panel;
    double _acc, _sumMs, _worstMs;
    int _frames;
    ulong _lastUsec;
    TimeSpan _gcPauseAt;
    int _gc0At, _gc2At;
    readonly Dictionary<string, double> _sys = new();
    readonly List<Rid> _views = new();
    double _rescan;
    /// <summary>The last second's summary, for the bench and tests.</summary>
    public string Text => _text?.Text ?? "";
    public bool Shown => _panel != null && _panel.Visible;

    public static PerfOverlay Ensure(Node host)
    {
        if (I != null && IsInstanceValid(I)) return I;
        var o = new PerfOverlay { Name = "PerfOverlay" };
        host.AddChild(o);
        return o;
    }

    public override void _EnterTree() { I = this; }
    public override void _ExitTree() { if (I == this) I = null; if (FrameCost.On && !Benching) FrameCost.On = false; }

    /// <summary>A bench owns FrameCost while it runs: the overlay then only reads.</summary>
    public static bool Benching;

    public override void _Ready()
    {
        Layer = 120;
        ProcessMode = ProcessModeEnum.Always;
        _panel = new PanelContainer { Name = "Panel", Position = new Vector2(12, 12), MouseFilter = Control.MouseFilterEnum.Ignore };
        var sb = new StyleBoxFlat { BgColor = new Color(0.05f, 0.06f, 0.08f, 0.78f), ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 6, ContentMarginBottom = 6 };
        sb.SetCornerRadiusAll(4);
        _panel.AddThemeStyleboxOverride("panel", sb);
        _text = new Label { Name = "Text", Text = "perf: measuring...", MouseFilter = Control.MouseFilterEnum.Ignore };
        _text.AddThemeFontSizeOverride("font_size", 13);
        _text.AddThemeColorOverride("font_color", new Color(0.86f, 0.9f, 0.86f));
        _panel.AddChild(_text);
        AddChild(_panel);
        Show(OS.GetCmdlineUserArgs().Contains("--perf-overlay"));
        _lastUsec = Time.GetTicksUsec();
    }

    public void Show(bool on)
    {
        if (_panel == null) return;
        _panel.Visible = on;
        if (!Benching) FrameCost.On = on;
        if (on) { FrameCost.Reset(); Restart(); RescanViews(); }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey k && k.Pressed && !k.Echo && k.PhysicalKeycode == ToggleKey) { Show(!Shown); GetViewport().SetInputAsHandled(); }
    }

    void Restart()
    {
        _acc = 0; _sumMs = 0; _worstMs = 0; _frames = 0; _sys.Clear();
        _gcPauseAt = GC.GetTotalPauseDuration(); _gc0At = GC.CollectionCount(0); _gc2At = GC.CollectionCount(2);
        _lastUsec = Time.GetTicksUsec();
    }

    /// <summary>The main view and every 3D SubViewport (the split-screen views) get GPU timing turned on.</summary>
    void RescanViews()
    {
        _views.Clear();
        var root = GetTree().Root;
        _views.Add(root.GetViewportRid());
        foreach (var n in root.FindChildren("*", "SubViewport", true, false))
            if (n is SubViewport sv && !sv.Disable3D && sv.GetCamera3D() != null) _views.Add(sv.GetViewportRid());
        foreach (var r in _views) RenderingServer.ViewportSetMeasureRenderTime(r, true);
    }

    public override void _Process(double delta)
    {
        if (!Shown) { _lastUsec = Time.GetTicksUsec(); return; }
        ulong now = Time.GetTicksUsec();
        double ms = (now - _lastUsec) / 1000.0; _lastUsec = now;
        _sumMs += ms; _worstMs = Math.Max(_worstMs, ms); _frames++; _acc += delta;
        if (!Benching) foreach (var kv in FrameCost.Take()) _sys[kv.Key] = _sys.GetValueOrDefault(kv.Key) + kv.Value.ms;
        _rescan -= delta;
        if (_rescan <= 0) { _rescan = 2.0; RescanViews(); }
        if (_acc < 1.0) return;
        _text.Text = Compose();
        var vs = GetViewport().GetVisibleRect().Size;   // top right, under the second player's HUD card, clear of the co-op help text
        _panel.Position = new Vector2(Mathf.Max(12f, vs.X - _panel.Size.X - 12f), 130f);
        _text.AddThemeColorOverride("font_color", Over ? new Color(1f, 0.55f, 0.5f) : new Color(0.86f, 0.9f, 0.86f));
        Restart();
    }

    bool Over;

    string Compose()
    {
        double avg = _frames > 0 ? _sumMs / _frames : 0;
        double target = TargetMs();
        var s = new StringBuilder();
        s.Append($"{(_frames / Math.Max(_acc, 0.001)):0} fps  frame {avg:0.0} ms (worst {_worstMs:0.0})  target {target:0.0} ms [{TargetName()}]\n");
        s.Append($"cpu  process {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.0} ms  physics {Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess) * 1000:0.0} ms\n");
        int v = 0;
        double gpuSum = 0;
        foreach (var r in _views)
        {
            double gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(r), cpu = RenderingServer.ViewportGetMeasuredRenderTimeCpu(r);
            long draws = RenderingServer.ViewportGetRenderInfo(r, RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.DrawCallsInFrame);
            if (v > 0 && gpu <= 0 && draws == 0) { v++; continue; }
            gpuSum += gpu;
            s.Append($"view {v}  gpu {gpu:0.0} ms  render cpu {cpu:0.0} ms  draws {draws}\n");
            v++;
        }
        s.Append($"draws {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame):0}  objects {Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame):0}  prims {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame) / 1000:0}k\n");
        s.Append($"vram {Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1048576:0} MB  static {Performance.GetMonitor(Performance.Monitor.MemoryStatic) / 1048576:0} MB  managed {GC.GetTotalMemory(false) / 1048576:0} MB\n");
        double pause = (GC.GetTotalPauseDuration() - _gcPauseAt).TotalMilliseconds;
        s.Append($"gc  gen0 {GC.CollectionCount(0) - _gc0At}  gen2 {GC.CollectionCount(2) - _gc2At}  pause {pause:0.0} ms/s\n");
        double total = 0;
        bool sysOver = false;
        if (_sys.Count > 0 && _frames > 0)
        {
            s.Append("systems (ms a frame / budget)\n");
            foreach (var kv in _sys.OrderByDescending(kv => kv.Value))
            {
                double m = kv.Value / _frames; total += m;
                float b = FrameCost.Budget.GetValueOrDefault(kv.Key, 0.5f);
                bool o = m > b; sysOver |= o;
                s.Append($"  {kv.Key,-13} {m,5:0.00} / {b:0.00}{(o ? "  OVER" : "")}\n");
            }
            s.Append($"  {"total",-13} {total,5:0.00} / 5.00{(total > 5.0 ? "  OVER" : "")}");
        }
        Over = avg > target || sysOver || total > 5.0 || gpuSum > target;
        return s.ToString();
    }

    /// <summary>The frame target: `--perf-target=pc|deck` (default pc); the Deck allows 33.3 ms in split screen.</summary>
    public static string TargetName() => PlaytestLog.Arg("--perf-target=") is "deck" ? "deck" : "pc";
    public double TargetMs() => TargetName() == "deck" ? (_views.Count > 1 ? 33.3 : 25.0) : 16.6;
}
