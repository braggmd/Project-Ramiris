using Godot;
using Remiris.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Remiris.Playtest;

/// <summary>
/// v9 playtest event log (systems thread; spec: v9.0 playtest plan v1).
/// Off unless the game is started with `-- --playtest` (or env RAMIRIS_PLAYTEST=1). When on, every event is one JSON
/// line in user://playtest/&lt;stamp&gt;_&lt;tester&gt;.jsonl, flushed at once so a crash keeps the log.
/// Only game events are written: no names, no machine paths, no account data. `-- --tester=T01` tags the file.
/// Calls are cheap no-ops when the log is off, so hooks can stay in shipping code.
/// </summary>
public partial class PlaytestLog : Node
{
    public static PlaytestLog I { get; private set; }
    public static bool On => I != null && I._file != null;

    /// <summary>Seconds with no logged event inside an open beat before a `stuck` event is written (plan: 90).</summary>
    public const double StuckAfter = 90.0;

    FileAccess _file;
    ulong _startUsec;
    double _lastEventAt;
    string _openBeat;
    double _openBeatAt;
    bool _stuckSent;
    public string FilePath { get; private set; }

    public override void _EnterTree()
    {
        I = this;
        ProcessMode = ProcessModeEnum.Always;
        if (Wanted()) { Open(Arg("--tester=") ?? "T00"); PacingTargets.Hook(); }
    }

    public override void _Ready()
    {
        if (FrameBench.Wanted()) AddChild(new FrameBench { Name = "FrameBench" });
        if (WorstCaseBench.Wanted()) AddChild(new WorstCaseBench { Name = "WorstCaseBench" });   // v9 perf pass: -- --level=world --bench-worst
        if (DrawCensus.Wanted()) AddChild(new DrawCensus { Name = "DrawCensus" });   // v9 draw-call pass: what the scene draws
        if (SoakLog.Wanted()) AddChild(new SoakLog { Name = "SoakLog" });   // v10 soak: memory, counts and hitches every second
        PerfOverlay.Ensure(this);
        Remiris.World.ShadowLod.Ensure(this);   // v9 draw-call pass: far foes cast one simple shadow (--no-shadow-lod)   // v9 perf pass: F12 (or -- --perf-overlay) shows frame, GPU, draw-call, memory and per-system costs
    }

    static bool Wanted()
    {
        foreach (var a in OS.GetCmdlineUserArgs()) if (a == "--playtest") return true;
        return OS.GetEnvironment("RAMIRIS_PLAYTEST") == "1";
    }

    public static string Arg(string prefix)
    {
        foreach (var a in OS.GetCmdlineUserArgs()) if (a.StartsWith(prefix)) return a.Substring(prefix.Length);
        return null;
    }

    /// <summary>Opens a log by hand (tests, or a menu toggle later). Returns false if the folder cannot be written.</summary>
    public bool Open(string tester)
    {
        if (_file != null) return true;
        DirAccess.MakeDirRecursiveAbsolute("user://playtest");
        string stamp = Time.GetDatetimeStringFromSystem(false, true).Replace(":", "").Replace(" ", "_").Replace("-", "");
        FilePath = $"user://playtest/{stamp}_{Safe(tester)}.jsonl";
        _file = FileAccess.Open(FilePath, FileAccess.ModeFlags.Write);
        if (_file == null) { GD.PushWarning($"[playtest] cannot write {FilePath}"); return false; }
        _startUsec = Time.GetTicksUsec();
        var info = Godot.Engine.GetVersionInfo();
        Write("session.start", new()
        {
            ["tester"] = Safe(tester),
            ["build"] = Remiris.Core.BuildStampGenerated.Sha,
            ["godot"] = (string)info["string"],
            ["os"] = OS.GetName(),
            ["cpu"] = OS.GetProcessorName(),
            ["cores"] = OS.GetProcessorCount(),
            ["gpu"] = RenderingServer.GetVideoAdapterName(),
            ["screen"] = DisplayServer.ScreenGetSize().ToString(),
        });
        return true;
    }

    public void Close(string why)
    {
        if (_file == null) return;
        Write("quit", new() { ["beat"] = _openBeat ?? "", ["why"] = why });
        _file.Close();
        _file = null;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) Close("window");
        else if (what == NotificationPredelete || what == NotificationExitTree) Close("exit");
    }

    public override void _Process(double delta)
    {
        if (_file == null || _openBeat == null || _stuckSent) return;
        double now = Now();
        if (now - _lastEventAt >= StuckAfter)
        {
            _stuckSent = true;
            Write("stuck", new() { ["beat"] = _openBeat, ["seconds"] = Math.Round(now - _lastEventAt, 1) });
        }
    }

    double Now() => (Time.GetTicksUsec() - _startUsec) / 1_000_000.0;

    // ---- the event list from the playtest plan. All are no-ops while the log is off. ----

    public static void BeatStart(string id) { if (!On) return; I._openBeat = id; I._openBeatAt = I.Now(); I._stuckSent = false; I.Write("beat.start", new() { ["id"] = id, ["game"] = GameClock() }); }
    public static void BeatEnd(string id)
    {
        if (!On) return;
        double secs = I._openBeat == id ? I.Now() - I._openBeatAt : -1;
        I.Write("beat.end", new() { ["id"] = id, ["seconds"] = Math.Round(secs, 1), ["game"] = GameClock() });
        if (I._openBeat == id) I._openBeat = null;
    }
    public static void Prompt(string verb, bool repeat) => Ev("prompt.shown", ("verb", verb), ("repeat", repeat));
    public static void Fail(string cause) => Ev("fail", ("beat", I?._openBeat ?? ""), ("cause", cause));
    public static void Hint(int step) => Ev("hint", ("beat", I?._openBeat ?? ""), ("step", step));
    public static void CombatEnd(string foe, double seconds, float damageTaken, int wardBreaks, int parries, IDictionary<string, int> powerUse)
    {
        if (!On) return;
        var uses = new Godot.Collections.Dictionary();
        if (powerUse != null) foreach (var kv in powerUse) uses[kv.Key] = kv.Value;
        I.Write("combat.end", new() { ["foe"] = foe, ["seconds"] = Math.Round(seconds, 1), ["damage"] = damageTaken, ["wardBreaks"] = wardBreaks, ["parries"] = parries, ["powers"] = uses });
    }
    public static void Money(int act, int marks, string lastBuy) => Ev("money", ("act", act), ("marks", marks), ("lastBuy", lastBuy ?? ""));
    public static void Level(int soulLevel) => Ev("level", ("soulLevel", soulLevel));
    public static void Choice(string id, string option) => Ev("choice", ("id", id), ("option", option));
    public static void Menu(string tab, double seconds) => Ev("menu", ("tab", tab), ("seconds", Math.Round(seconds, 1)));
    public static void Pause(bool paused) => Ev("pause", ("on", paused));

    /// <summary>Any other event. Keys and values must be game data only.</summary>
    public static void Ev(string type, params (string key, Variant value)[] fields)
    {
        if (!On) return;
        var d = new Godot.Collections.Dictionary();
        foreach (var (k, v) in fields) d[k] = v;
        I.Write(type, d);
    }

    /// <summary>The in-game clock as text, if the city clock exists in this build; empty otherwise.</summary>
    static string GameClock()
    {
        var clock = I?.GetTree()?.Root?.FindChild("CityClock", true, false);
        return clock != null && clock.HasMethod("NowText") ? (string)clock.Call("NowText") : "";
    }

    void Write(string type, Godot.Collections.Dictionary fields)
    {
        if (_file == null) return;
        double t = Now();
        _lastEventAt = t;
        var sb = new StringBuilder(96);
        sb.Append("{\"t\":").Append(t.ToString("0.000", CultureInfo.InvariantCulture)).Append(",\"ev\":").Append(EngineCalls.Json(type));
        foreach (var key in fields.Keys) sb.Append(',').Append(EngineCalls.Json(key)).Append(':').Append(EngineCalls.Json(fields[key]));
        sb.Append('}');
        _file.StoreLine(sb.ToString());
        _file.Flush();
    }

    static string Safe(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s ?? "") if (char.IsLetterOrDigit(c) || c == '_' || c == '-') sb.Append(c);
        return sb.Length == 0 ? "T00" : sb.ToString();
    }
}
