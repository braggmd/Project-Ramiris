using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Godot;

namespace Remiris.Playtest;

/// <summary>v10 soak (12/04, DRAFT): `-- --soak=DIR [--soak-minutes=N]` writes one row a second to DIR/soak_*.csv:
/// the scene and chapter, fps, the slowest frame and the frames over 50 ms (hitches) in that second, engine static and
/// video memory, the managed heap, object, node, orphan-node and resource counts, draw calls and GC pauses. A run that
/// leaks shows memory or counts climbing across scene changes. At the end (quit, or N minutes) it writes a summary to
/// DIR/soak_*_summary.txt. Works headless. Dev only.</summary>
public partial class SoakLog : Node
{
    public static bool Wanted() => PlaytestLog.Arg("--soak=") != null;

    StreamWriter _w;
    string _path;
    double _t, _sec, _worst, _minutes;
    int _frames, _hitch, _totalHitch, _rows;
    long _gc0;
    readonly Stopwatch _clock = Stopwatch.StartNew();
    long _lastTicks;
    double _memStart = -1, _memMax, _objStart = -1, _objMax, _nodesStart = -1, _nodesMax, _heapMax, _worstEver;
    string _worstWhere = "";

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        var dir = PlaytestLog.Arg("--soak=");
        dir = dir.StartsWith("user://") || dir.StartsWith("res://") ? ProjectSettings.GlobalizePath(dir) : dir;
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "soak_" + Time.GetDatetimeStringFromSystem().Replace(":", "-").Replace("T", "_"));
        _w = new StreamWriter(_path + ".csv") { AutoFlush = true };
        _w.WriteLine("t,scene,chapter,fps,worst_ms,hitches,static_mb,video_mb,heap_mb,objects,nodes,orphans,resources,draws,gc_ms,gc0,gc1,gc2");
        _minutes = double.TryParse(PlaytestLog.Arg("--soak-minutes=") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var m) ? m : 0;
        _gc0 = (long)System.GC.GetTotalPauseDuration().TotalMilliseconds;
        _lastTicks = _clock.ElapsedTicks;
        GD.Print($"[soak] logging to {_path}.csv; gc " + string.Join(" ", System.GC.GetConfigurationVariables().Select(kv => kv.Key + "=" + kv.Value)) + "; appctx GCgen0size=" + System.AppContext.GetData("GCgen0size"));
    }

    public override void _Process(double delta)
    {
        long now = _clock.ElapsedTicks;
        double ms = (now - _lastTicks) * 1000.0 / Stopwatch.Frequency;   // wall time, so a hitch counts even with a fixed-fps run
        _lastTicks = now;
        _frames++;
        if (_frames > 30)
        {   // the first frames load the game
            if (ms > _worst) _worst = ms;
            if (ms > 50) { _hitch++; _totalHitch++; }
            if (ms > _worstEver) { _worstEver = ms; _worstWhere = $"{_t:0}s {Where()}"; }
        }
        _sec += ms / 1000.0; _t += ms / 1000.0;
        if (_sec < 1.0) return;
        Row();
        _sec = 0; _worst = 0; _hitch = 0; _framesInSec = 0;
        if (_minutes > 0 && _t >= _minutes * 60) { Finish(); GetTree().Quit(); }
    }
    int _framesInSec;

    string Where()
    {
        var scene = GetTree().CurrentScene?.Name.ToString() ?? "";
        var ch = Remiris.Story.Campaign.Instance?.Chapter ?? "";
        return $"{scene}|{ch}";
    }

    void Row()
    {
        double stat = Performance.GetMonitor(Performance.Monitor.MemoryStatic) / 1048576.0;
        double vid = Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / 1048576.0;
        double heap = System.GC.GetTotalMemory(false) / 1048576.0;
        double obj = Performance.GetMonitor(Performance.Monitor.ObjectCount);
        double nodes = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount);
        double orph = Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
        double res = Performance.GetMonitor(Performance.Monitor.ObjectResourceCount);
        double draws = Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame);
        long gc = (long)System.GC.GetTotalPauseDuration().TotalMilliseconds - _gc0;
        var w = Where().Split('|');
        _w.WriteLine(string.Join(",", $"{_t:0.0}", w[0], w.Length > 1 ? w[1].Replace(",", ";") : "", $"{Engine.GetFramesPerSecond():0}", $"{_worst:0.0}", _hitch,
            $"{stat:0.0}", $"{vid:0.0}", $"{heap:0.0}", obj, nodes, orph, res, draws, gc, System.GC.CollectionCount(0), System.GC.CollectionCount(1), System.GC.CollectionCount(2)));
        _rows++;
        if (_rows == 20) { _memStart = stat; _objStart = obj; _nodesStart = nodes; }   // after load
        _memMax = System.Math.Max(_memMax, stat); _objMax = System.Math.Max(_objMax, obj); _nodesMax = System.Math.Max(_nodesMax, nodes); _heapMax = System.Math.Max(_heapMax, heap);
    }

    void Finish()
    {
        if (_w == null) return;
        double stat = Performance.GetMonitor(Performance.Monitor.MemoryStatic) / 1048576.0;
        var sb = new StringBuilder();
        sb.AppendLine($"soak {_t / 60:0.0} min, {_rows} rows, ended at {Where()}");
        sb.AppendLine($"static memory: start {_memStart:0} MB, max {_memMax:0} MB, end {stat:0} MB");
        sb.AppendLine($"objects: start {_objStart:0}, max {_objMax:0}, end {Performance.GetMonitor(Performance.Monitor.ObjectCount):0}; nodes: start {_nodesStart:0}, max {_nodesMax:0}, end {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount):0}; orphans end {Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount):0}");
        sb.AppendLine($"managed heap max {_heapMax:0} MB; GC pauses {(long)System.GC.GetTotalPauseDuration().TotalMilliseconds - _gc0} ms");
        sb.AppendLine($"hitches over 50 ms: {_totalHitch}; worst frame {_worstEver:0} ms at {_worstWhere}");
        File.WriteAllText(_path + "_summary.txt", sb.ToString());
        GD.Print("[soak] " + sb.ToString().Replace("\n", " | "));
        _w.Dispose(); _w = null;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest || what == NotificationPredelete) Finish();
    }

    public override void _ExitTree() => Finish();
}
