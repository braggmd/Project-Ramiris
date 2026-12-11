using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Godot;

namespace Remiris.Diagnostics;

/// <summary>
/// Always-on run recorder (stability lane, 12/11; Oriid's playtest ask: "a crash log in the game folder that you can
/// read and line up with my notes"). Every run writes one plain-text file, logs/run_&lt;date&gt;_&lt;time&gt;.log, next to the
/// game (next to the .exe in a build, in the project folder when run from Godot; user://logs/run if neither can be
/// written). One line per thing that happened, each stamped with the run clock the on-screen frame clock shows:
///   00:12:34.5 f45210 [talk] start a1_kid_race (Tam)
/// What it writes: scene loads (with how long the load froze the game), button presses by action name, pad
/// connect/drop, menu focus moves, pause, talks and cutscenes start/end, story beats, casts, hits, deaths, teleports,
/// crouch/prone/child changes, every engine error and C# exception (repeats folded), frame hitches over 50 ms, a
/// heartbeat every 10 s (fps, worst frame, memory, node count, where the player is), quiet gaps, and MARK lines (Insert, or
/// both sticks clicked on a pad) that Oriid can drop when something looks wrong.
/// Cost: a few string appends per event, one buffered write per second, a 0.5 s watchdog thread. Nothing is sent
/// anywhere. A watchdog thread writes HANG when the main thread stops for 2.5 s (a load, a stall or a freeze) and the
/// next frame writes how long it lasted. A run that ends without its clean-exit line is reported at the next start as
/// logs/CRASH_&lt;date&gt;.txt: the last 300 lines of the run plus the tail of Godot's own log (native backtrace).
/// Off only with `-- --no-recorder` (tests run it into user:// so the repo folder stays clean).
/// </summary>
public static class FlightRecorder
{
    public const float HitchMs = 50f;            // PROTOTYPE: a frame this long is written as a hitch
    public const float HeartbeatSeconds = 10f;   // PROTOTYPE
    public const float QuietSeconds = 10f;       // PROTOTYPE: input after this much silence says how long it was quiet
    public const int HangMs = 2500;              // PROTOTYPE: main thread silent this long = HANG line
    public const int KeepRuns = 20;              // PROTOTYPE: older run logs are deleted at start
    public const long MaxBytes = 24L * 1024 * 1024;   // PROTOTYPE: after this only errors, hangs and marks are written
    const int TailLines = 300;

    public static bool On { get; private set; }
    public static string Folder { get; private set; } = "";
    public static string FilePath { get; private set; } = "";
    public static string LastCrashReport { get; private set; } = "";
    public static int Marks { get; private set; }
    public static long Frame { get; private set; }
    /// <summary>Seconds since the run started (the frame clock and every log line use this).</summary>
    public static double Clock => _sw == null ? 0 : _sw.Elapsed.TotalSeconds;

    static readonly object _lock = new();
    static StreamWriter _w;
    static System.Diagnostics.Stopwatch _sw;
    static long _bytes;
    static bool _capped, _booted;
    static double _lastFlush, _lastBeat, _lastInput, _lastFrameAt;
    static long _mainTicks;   // Stopwatch ms of the last main-thread frame, read by the watchdog
    static volatile bool _hangOpen;
    static volatile string _lastEvent = "";
    static Thread _watchdog;
    static volatile bool _stop;
    // heartbeat window
    static int _beatFrames;
    static double _beatWorstMs, _beatSumMs, _smoothMs, _gcPauseMs;
    static bool _measuring;
    static int _gc2;
    // polled state
    static string _scene = "", _focus = "", _player = "", _device = "";
    static bool _paused;
    static double _sceneAskedAt = -1;
    static readonly Dictionary<string, int> _repeat = new();
    static readonly Dictionary<long, bool> _axisDown = new();
    static string[] _actions;
    static RecorderLogger _logger;

    // ------------------------------------------------------------------ start / stop
    /// <summary>Called once at boot (SceneSwitcher._Ready).</summary>
    public static void Boot()
    {
        if (_booted) return;
        _booted = true;
        if (HasArg("--no-recorder")) return;
        _sw = System.Diagnostics.Stopwatch.StartNew();
        Folder = PickFolder();
        if (Folder.Length == 0) return;
        string prevLock = Path.Combine(Folder, ".running");
        if (File.Exists(prevLock)) LastCrashReport = ReportCrash(Folder, prevLock);
        Prune();
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        FilePath = Path.Combine(Folder, "run_" + stamp + ".log");
        try
        {
            _w = new StreamWriter(new FileStream(FilePath, FileMode.Create, System.IO.FileAccess.Write, FileShare.ReadWrite), new UTF8Encoding(false), 1 << 16);
            File.WriteAllText(prevLock, Path.GetFileName(FilePath));
        }
        catch (Exception e) { GD.PushWarning("[recorder] could not write " + FilePath + ": " + e.Message); _w = null; return; }
        On = true;
        Header();
        try { _logger = new RecorderLogger(); OS.AddLogger(_logger); } catch (Exception e) { Note("recorder", "no engine log hook: " + e.Message); }
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Fatal("unhandled .NET exception", e.ExceptionObject?.ToString() ?? "?");
        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, e) => Note("error", "unobserved task exception: " + OneLine(e.Exception?.ToString()));
        Input.Singleton.JoyConnectionChanged += (dev, connected) =>
            Note("pad", (connected ? "connected " : "DISCONNECTED ") + dev + " " + Input.GetJoyName((int)dev), flush: true);
        _mainTicks = _sw.ElapsedMilliseconds;
        _watchdog = new Thread(Watch) { IsBackground = true, Name = "FlightRecorderWatchdog" };
        _watchdog.Start();
        Flush();
    }

    /// <summary>Clean exit: writes the goodbye line and removes the crash lock.</summary>
    public static void Shutdown(string why = "quit")
    {
        if (!On) return;
        Note("exit", "clean exit (" + why + ") after " + Fmt(Clock) + ", " + Frame + " frames, " + Marks + " marks");
        _stop = true;
        lock (_lock)
        {
            try { _w?.Flush(); _w?.Dispose(); } catch { }
            _w = null;
        }
        try { File.Delete(Path.Combine(Folder, ".running")); } catch { }
        On = false;
    }

    // ------------------------------------------------------------------ per frame
    /// <summary>Called every frame from SceneSwitcher._Process (process mode Always, so menus and pause count).</summary>
    public static void Tick(SceneTree tree)
    {
        if (!On) return;
        Frame++;
        double now = Clock;
        double frameMs = _lastFrameAt > 0 ? (now - _lastFrameAt) * 1000.0 : 0;
        _lastFrameAt = now;
        Interlocked.Exchange(ref _mainTicks, _sw.ElapsedMilliseconds);
        double gcPause = GC.GetTotalPauseDuration().TotalMilliseconds;
        if (_hangOpen)
        {
            _hangOpen = false;
            Note("hang", "main thread back after " + frameMs.ToString("0", CultureInfo.InvariantCulture) + " ms (gc " + (gcPause - _gcPauseMs).ToString("0", CultureInfo.InvariantCulture) + " ms of it)", flush: true);
        }
        else if (frameMs >= Math.Max(HitchMs, _smoothMs * 2.5) && Frame > 2)
            Note("hitch", frameMs.ToString("0", CultureInfo.InvariantCulture) + " ms frame | process " + Ms(Performance.Monitor.TimeProcess)
                + " physics " + Ms(Performance.Monitor.TimePhysicsProcess) + " nav " + Ms(Performance.Monitor.TimeNavigationProcess)
                + " gc " + (gcPause - _gcPauseMs).ToString("0", CultureInfo.InvariantCulture) + (GC.CollectionCount(2) != _gc2 ? " (full)" : "")
                + " | nodes " + Performance.GetMonitor(Performance.Monitor.ObjectNodeCount).ToString("0", CultureInfo.InvariantCulture) + " (last: " + _lastEvent + ")");
        _gcPauseMs = gcPause; _gc2 = GC.CollectionCount(2);
        if (frameMs > 0) _smoothMs = _smoothMs <= 0 ? frameMs : _smoothMs + (Math.Min(frameMs, 1000) - _smoothMs) * 0.05;   // a slow machine's normal frame is not a hitch
        _beatFrames++;
        _beatSumMs += frameMs;
        if (frameMs > _beatWorstMs) _beatWorstMs = frameMs;
        Poll(tree);
        if (now - _lastBeat >= HeartbeatSeconds) Heartbeat(tree, now);
        if (now - _lastFlush >= 1.0) Flush();
    }

    static void Poll(SceneTree tree)
    {
        var cur = tree.CurrentScene;
        string scene = cur == null ? "(none)" : (cur.SceneFilePath.Length > 0 ? cur.SceneFilePath : cur.Name.ToString());
        if (scene != _scene)
        {
            string took = _sceneAskedAt >= 0 ? " (" + ((Clock - _sceneAskedAt) * 1000).ToString("0", CultureInfo.InvariantCulture) + " ms after the request)" : "";
            _sceneAskedAt = -1;
            _scene = scene;
            Note("scene", "now " + scene + took, flush: true);
        }
        if (tree.Paused != _paused) { _paused = tree.Paused; Note("pause", _paused ? "paused" : "unpaused"); }
        var focus = tree.Root.GuiGetFocusOwner();
        string f = focus == null ? "" : Short(focus);
        if (f != _focus) { _focus = f; Note("focus", f.Length == 0 ? "(nothing has focus)" : f); }
        string dev = Remiris.Core.InputDevice.Current.ToString();
        if (dev != _device) { _device = dev; Note("device", dev); }
        var p = Remiris.Coop.PlayableRoster.Seat1(tree);
        if (p != null && GodotObject.IsInstanceValid(p) && p.Movement != null)
        {
            string ps = (p.ChildMode ? "child" : "adult") + (p.Movement.IsProne ? " prone" : p.Movement.IsCrouching ? " crouch" : "");
            if (ps != _player) { _player = ps; Note("player", ps + " at " + V(p.GlobalPosition)); }
        }
    }

    static void Heartbeat(SceneTree tree, double now)
    {
        _lastBeat = now;
        double avg = _beatFrames > 0 ? _beatSumMs / _beatFrames : 0;
        var sb = new StringBuilder();
        sb.Append(_beatFrames > 0 ? (1000.0 / Math.Max(0.001, avg)).ToString("0", CultureInfo.InvariantCulture) : "0").Append(" fps, avg ")
          .Append(avg.ToString("0.0", CultureInfo.InvariantCulture)).Append(" ms, worst ").Append(_beatWorstMs.ToString("0", CultureInfo.InvariantCulture))
          .Append(" ms | ram ").Append(Mb(System.Environment.WorkingSet)).Append(" MB, gc ").Append(Mb(GC.GetTotalMemory(false)))
          .Append(" MB, video ").Append(Mb((ulong)Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed)))
          .Append(" MB | nodes ").Append(Performance.GetMonitor(Performance.Monitor.ObjectNodeCount).ToString("0", CultureInfo.InvariantCulture))
          .Append(", draws ").Append(Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame).ToString("0", CultureInfo.InvariantCulture));
        // GPU vs CPU: the root viewport's measured render times (GPU timestamps; switched on at the first beat). A GPU time
        // near the frame time means the graphics card is the limit; a low one with slow frames means the game code is.
        var vp = tree.Root.GetViewportRid();
        if (!_measuring) { RenderingServer.ViewportSetMeasureRenderTime(vp, true); _measuring = true; }
        else sb.Append(" | gpu ").Append(RenderingServer.ViewportGetMeasuredRenderTimeGpu(vp).ToString("0.0", CultureInfo.InvariantCulture))
               .Append(" ms, render cpu ").Append(RenderingServer.ViewportGetMeasuredRenderTimeCpu(vp).ToString("0.0", CultureInfo.InvariantCulture))
               .Append(" ms, game ").Append(Ms(Performance.Monitor.TimeProcess)).Append("+").Append(Ms(Performance.Monitor.TimePhysicsProcess)).Append(" ms");
        var p = Remiris.Coop.PlayableRoster.Seat1(tree);
        if (p != null && GodotObject.IsInstanceValid(p)) sb.Append(" | player ").Append(V(p.GlobalPosition));
        Note("beat", sb.ToString());
        _beatFrames = 0; _beatSumMs = 0; _beatWorstMs = 0;
    }

    /// <summary>From SceneSwitcher._Input: presses by action name, quiet gaps, the MARK key.</summary>
    public static void OnInput(InputEvent e)
    {
        if (!On || e == null) return;
        bool press;
        if (e is InputEventKey k) press = k.Pressed && !k.Echo;
        else if (e is InputEventJoypadButton jb) press = jb.Pressed;
        else if (e is InputEventMouseButton mb) press = mb.Pressed;
        else if (e is InputEventJoypadMotion jm)
        {
            long key = (long)jm.Device * 64 + (long)jm.Axis;
            bool down = Mathf.Abs(jm.AxisValue) > 0.6f;
            _axisDown.TryGetValue(key, out var was);
            if (down == was) return;
            _axisDown[key] = down;
            if (!down || (jm.Axis != JoyAxis.TriggerLeft && jm.Axis != JoyAxis.TriggerRight)) return;   // sticks: movement shows in the player line; triggers are buttons
            press = true;
        }
        else return;
        if (!press) return;
        double now = Clock;
        if (_lastInput > 0 && now - _lastInput >= QuietSeconds)
            Note("quiet", "no input for " + (now - _lastInput).ToString("0.0", CultureInfo.InvariantCulture) + " s");
        _lastInput = now;
        if (IsMarkKey(e)) { Mark(); return; }
        _actions ??= BuildActionList();
        var hit = new StringBuilder();
        foreach (var a in _actions)
            if (e.IsAction(a, true)) { if (hit.Length > 0) hit.Append(','); hit.Append(a); if (hit.Length > 80) break; }
        string what = e is InputEventKey kk ? "key " + OS.GetKeycodeString(kk.PhysicalKeycode != Key.None ? kk.PhysicalKeycode : kk.Keycode)
            : e is InputEventJoypadButton b ? "pad " + b.ButtonIndex
            : e is InputEventMouseButton m ? "mouse " + m.ButtonIndex
            : e is InputEventJoypadMotion mm ? "pad " + mm.Axis : "?";
        Note("input", what + (hit.Length > 0 ? " -> " + hit : ""));
    }

    /// <summary>Insert on a keyboard (F1-F10 are taken by debug keys); both sticks clicked together on a pad.</summary>
    static bool IsMarkKey(InputEvent e)
    {
        if (e is InputEventKey k && k.PhysicalKeycode == MarkKey) return true;
        if (e is InputEventJoypadButton b && b.Pressed)
        {
            if (b.ButtonIndex == JoyButton.RightStick && Input.IsJoyButtonPressed(b.Device, JoyButton.LeftStick)) return true;
            if (b.ButtonIndex == JoyButton.LeftStick && Input.IsJoyButtonPressed(b.Device, JoyButton.RightStick)) return true;
        }
        return false;
    }
    public const Key MarkKey = Key.Insert;

    /// <summary>A MARK line Oriid can call out ("mark 3, the kid ran off").</summary>
    public static void Mark()
    {
        Marks++;
        Note("MARK", "#" + Marks + " ---------------- (" + _scene + ")", flush: true);
        FrameClock.Flash(Marks);
    }

    /// <summary>SceneSwitcher.Load: the next scene line says how long the change took.</summary>
    public static void SceneRequested(string path)
    {
        if (!On) return;
        _sceneAskedAt = Clock;
        Note("scene", "load " + path, flush: true);
    }

    // ------------------------------------------------------------------ writing
    /// <summary>One line. Safe from any thread. Cheap: a format and a buffered write.</summary>
    public static void Note(string kind, string text, bool flush = false)
    {
        if (!On) return;
        bool important = kind is "error" or "fatal" or "hang" or "MARK" or "exit" or "scene" or "pad";
        if (_capped && !important) return;
        string line = Fmt(Clock) + " f" + Frame + " [" + kind + "] " + text;
        if (kind is not ("hitch" or "beat" or "hang" or "quiet")) _lastEvent = kind + " " + (text.Length > 60 ? text[..60] : text);
        lock (_lock)
        {
            if (_w == null) return;
            _w.WriteLine(line);
            _bytes += line.Length + 1;
            if (!_capped && _bytes > MaxBytes)
            {
                _capped = true;
                _w.WriteLine(Fmt(Clock) + " [recorder] log is " + (MaxBytes >> 20) + " MB: only errors, hangs, scenes and marks from here");
            }
            if (flush || important) _w.Flush();
        }
    }

    public static void Flush()
    {
        _lastFlush = Clock;
        lock (_lock) { try { _w?.Flush(); } catch { } }
    }

    /// <summary>Engine errors and warnings (RecorderLogger). The same message repeats folded: 1st, 2nd, 3rd, then every 100th.</summary>
    internal static void EngineError(string kind, string msg)
    {
        if (!On) return;
        string key = msg.Length > 160 ? msg[..160] : msg;
        int n;
        lock (_repeat) { _repeat.TryGetValue(key, out n); _repeat[key] = ++n; }
        if (n > 3 && n % 100 != 0) return;
        Note(kind, (n > 3 ? "(x" + n + ") " : "") + msg, flush: kind == "error");
    }

    static void Fatal(string what, string detail)
    {
        if (!On) return;
        Note("fatal", what + ": " + detail.Replace("\r", "").Replace("\n", "\n        "), flush: true);
        Flush();
    }

    static void Watch()
    {
        while (!_stop)
        {
            Thread.Sleep(500);
            if (!On) continue;
            long gap = _sw.ElapsedMilliseconds - Interlocked.Read(ref _mainTicks);
            if (!_hangOpen && gap >= HangMs)
            {
                _hangOpen = true;
                Note("hang", "main thread has not finished a frame for " + gap + " ms (last: " + _lastEvent + "; scene " + _scene + ")", flush: true);
            }
            else if (_hangOpen && gap >= 20000 && gap < 20500)
                Note("hang", "still stuck after " + gap / 1000 + " s: looks like a freeze, not a load", flush: true);
        }
    }

    // ------------------------------------------------------------------ files
    static string PickFolder()
    {
        var tries = new List<string>();
        if (OS.HasFeature("template")) tries.Add(Path.Combine(OS.GetExecutablePath().GetBaseDir(), "logs"));
        else if (DisplayServer.GetName() != "headless" || HasArg("--recorder-here")) tries.Add(Path.Combine(ProjectSettings.GlobalizePath("res://"), "logs"));
        tries.Add(ProjectSettings.GlobalizePath("user://logs/run"));
        foreach (var t in tries)
        {
            try
            {
                Directory.CreateDirectory(t);
                var probe = Path.Combine(t, ".probe");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                var gd = Path.Combine(t, ".gdignore");   // the editor must not import the logs
                if (!File.Exists(gd)) File.WriteAllText(gd, "");
                return t;
            }
            catch { }
        }
        return "";
    }

    static void Prune()
    {
        try
        {
            var runs = new List<string>(Directory.GetFiles(Folder, "run_*.log"));
            runs.Sort(StringComparer.Ordinal);
            for (int i = 0; i < runs.Count - (KeepRuns - 1); i++) File.Delete(runs[i]);
            var crashes = new List<string>(Directory.GetFiles(Folder, "CRASH_*.txt"));
            crashes.Sort(StringComparer.Ordinal);
            for (int i = 0; i < crashes.Count - KeepRuns; i++) File.Delete(crashes[i]);
        }
        catch { }
    }

    /// <summary>The last run never wrote its clean exit: keep its tail and Godot's own log tail as CRASH_&lt;stamp&gt;.txt.</summary>
    internal static string ReportCrash(string folder, string lockPath)
    {
        string report = "";
        try
        {
            string prevName = File.ReadAllText(lockPath).Trim();
            string prev = Path.Combine(folder, prevName);
            var sb = new StringBuilder();
            sb.AppendLine("Ramiris crash report. The run below ended without its clean-exit line (a crash, a freeze that was closed, or the game was killed).");
            sb.AppendLine("Run log: " + prevName);
            sb.AppendLine("Written at the next start: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine();
            sb.AppendLine("==== last " + TailLines + " lines of the run ====");
            if (File.Exists(prev)) foreach (var l in Tail(prev, TailLines)) sb.AppendLine(l);
            else sb.AppendLine("(run log missing)");
            string godotLog = PreviousGodotLog();
            sb.AppendLine();
            sb.AppendLine("==== Godot's own log of that run (" + (godotLog.Length > 0 ? Path.GetFileName(godotLog) : "not found") + "), last 150 lines ====");
            if (godotLog.Length > 0) foreach (var l in Tail(godotLog, 150)) sb.AppendLine(l);
            string stamp = prevName.StartsWith("run_") ? prevName[4..^4] : DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            report = Path.Combine(folder, "CRASH_" + stamp + ".txt");
            File.WriteAllText(report, sb.ToString());
            if (File.Exists(prev)) File.AppendAllText(prev, "---- this run did not close cleanly: see " + Path.GetFileName(report) + System.Environment.NewLine);
            File.Delete(lockPath);
        }
        catch (Exception e) { GD.PushWarning("[recorder] crash report failed: " + e.Message); }
        return report;
    }

    /// <summary>Tests: the run log so far (flushed first).</summary>
    public static string ReadBack()
    {
        Flush();
        try
        {
            using var fs = new FileStream(FilePath, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite);
            using var r = new StreamReader(fs);
            return r.ReadToEnd();
        }
        catch { return ""; }
    }

    /// <summary>Godot renames the last run's godot.log to godot&lt;date&gt;.log at start; the newest of those is the crashed run.</summary>
    static string PreviousGodotLog()
    {
        try
        {
            string dir = ProjectSettings.GlobalizePath("user://logs");
            if (!Directory.Exists(dir)) return "";
            string best = ""; DateTime bt = DateTime.MinValue;
            foreach (var f in Directory.GetFiles(dir, "godot*.log"))
            {
                if (Path.GetFileName(f) == "godot.log") continue;
                var t = File.GetLastWriteTime(f);
                if (t > bt) { bt = t; best = f; }
            }
            return best;
        }
        catch { return ""; }
    }

    static IEnumerable<string> Tail(string path, int n)
    {
        var q = new Queue<string>();
        try
        {
            using var fs = new FileStream(path, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite);
            using var r = new StreamReader(fs);
            string l;
            while ((l = r.ReadLine()) != null) { q.Enqueue(l); if (q.Count > n) q.Dequeue(); }
        }
        catch { }
        return q;
    }

    static void Header()
    {
        var sb = new StringBuilder();
        sb.Append("Ramiris run log | build ").Append(Remiris.Core.GameTitle.Build).Append(" | ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        Note("start", sb.ToString());
        string godot = "";
        try { var i = Engine.GetVersionInfo(); godot = i["string"].AsString(); } catch { }
        Note("start", "godot " + godot + (OS.HasFeature("template") ? " (exported game)" : " (run from Godot)") + (OS.IsDebugBuild() ? " debug" : " release"));
        Note("start", "os " + OS.GetName() + " " + OS.GetVersion() + " | cpu " + OS.GetProcessorName() + " x" + OS.GetProcessorCount());
        try
        {
            var mem = OS.GetMemoryInfo();
            Note("start", "ram " + Mb((ulong)mem["physical"].AsInt64()) + " MB total, " + Mb((ulong)mem["available"].AsInt64()) + " MB free");
        }
        catch { }
        try
        {
            Note("start", "gpu " + RenderingServer.GetVideoAdapterName() + " | " + RenderingServer.GetVideoAdapterVendor() + " | driver "
                + RenderingServer.GetVideoAdapterApiVersion() + " | " + ProjectSettings.GetSetting("rendering/rendering_device/driver").AsString());
        }
        catch { }
        try { Note("start", "screen " + DisplayServer.ScreenGetSize() + " window " + DisplayServer.WindowGetSize() + " mode " + DisplayServer.WindowGetMode()); } catch { }
        var pads = Input.GetConnectedJoypads();
        foreach (var d in pads) Note("start", "pad " + d + " " + Input.GetJoyName(d));
        Note("start", "args " + string.Join(" ", OS.GetCmdlineUserArgs()));
        Note("start", "log " + FilePath + " | Insert or L3+R3 drops a MARK; Home shows the frame clock");
    }

    // ------------------------------------------------------------------ helpers
    static string[] BuildActionList()
    {
        var list = new List<string>();
        foreach (var a in InputMap.GetActions()) list.Add(a.ToString());
        return list.ToArray();
    }

    static string Short(Node n)
    {
        string s = n.Name;
        var p = n.GetParent();
        if (p != null) s = p.Name + "/" + s;
        if (n is Button b && b.Text.Length > 0) s += " \"" + (b.Text.Length > 30 ? b.Text[..30] : b.Text) + "\"";
        return s;
    }

    public static string Fmt(double t)
    {
        int h = (int)(t / 3600), m = (int)(t / 60) % 60;
        double s = t % 60;
        return h.ToString("00") + ":" + m.ToString("00") + ":" + s.ToString("00.0", CultureInfo.InvariantCulture);
    }

    static string V(Vector3 v) => "(" + v.X.ToString("0.0", CultureInfo.InvariantCulture) + ", " + v.Y.ToString("0.0", CultureInfo.InvariantCulture) + ", " + v.Z.ToString("0.0", CultureInfo.InvariantCulture) + ")";
    static string Ms(Performance.Monitor m) => (Performance.GetMonitor(m) * 1000.0).ToString("0", CultureInfo.InvariantCulture);
    static string Mb(ulong b) => (b / (1024 * 1024)).ToString(CultureInfo.InvariantCulture);
    static string Mb(long b) => Mb((ulong)Math.Max(0, b));
    static string OneLine(string s) => s == null ? "" : s.Replace("\r", " ").Replace("\n", " | ");

    static bool HasArg(string a)
    {
        foreach (var x in OS.GetCmdlineUserArgs()) if (x == a) return true;
        foreach (var x in OS.GetCmdlineArgs()) if (x == a) return true;
        return false;
    }
}

/// <summary>Engine log hook: every push_error / push_warning / script error / C# exception goes into the run log.
/// Called from any thread; FlightRecorder.Note locks.</summary>
public partial class RecorderLogger : Logger
{
    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        string kind = errorType == (int)ErrorType.Warning ? "warning" : "error";
        string msg = (rationale.Length > 0 ? rationale : code);
        if (rationale.Length > 0 && code.Length > 0 && code != rationale) msg += " | " + code;
        msg += " @ " + System.IO.Path.GetFileName(file) + ":" + line + " " + function;
        if (kind == "error" && scriptBacktraces != null)
            foreach (var bt in scriptBacktraces)
            {
                if (bt == null || bt.IsEmpty()) continue;
                int n = Math.Min(6, bt.GetFrameCount());
                for (int i = 0; i < n; i++) msg += "\n        at " + bt.GetFrameFunction(i) + " (" + System.IO.Path.GetFileName(bt.GetFrameFile(i)) + ":" + bt.GetFrameLine(i) + ")";
            }
        FlightRecorder.EngineError(kind, msg);
    }

    public override void _LogMessage(string message, bool error)
    {
        if (!error) return;   // ordinary prints stay in Godot's log
        FlightRecorder.EngineError("error", message.TrimEnd());
    }
}
