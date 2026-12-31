using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Debugging;

/// <summary>
/// Opt-in JSONL session log for playtests. Off by default: every write returns before it builds a line.
/// F3 saves the choice in user://session_log.cfg so the next editor launch still logs. A command-line
/// flag or REMIRIS_SESSION_LOG applies to this launch only and does not change the saved choice.
/// </summary>
public static class SessionLog
{
    public const string FlagPath = "user://session_log.cfg";
    public static string Folder = "user://logs";
    public static int MaxBytes = Constants.SessionLogMaxBytes;
    public static int MaxParts = Constants.SessionLogMaxParts;
    public static float PerfSeconds = Constants.SessionLogPerfSeconds;

    public static bool Enabled { get; private set; }
    public static bool Capped { get; private set; }
    public static string CurrentPath { get; private set; } = "";
    public static IReadOnlyList<string> Files => _files;

    static readonly List<string> _files = new();
    static Godot.FileAccess _file;
    static int _bytes, _part;
    static string _baseName = "";
    static bool _booted, _tuningHooked;
    static float _perfAcc = 100f;
    static string _cam = "";
    static ulong _t0;
    static CanvasLayer _badge;

    /// <summary>Called once from the scene switcher. Does not open a file when logging stays off.</summary>
    public static void Boot()
    {
        if (_booted) return;
        _booted = true;
        HookTuning();
        bool? force = Forced();
        bool on = force ?? SavedOrDebugDefault();
        if (on) SetEnabled(true, persist: false);
    }

    /// <summary>1 forces on, 0 forces off, null means use the saved F3 choice.</summary>
    public static bool? Forced()
    {
        var env = OS.GetEnvironment("REMIRIS_SESSION_LOG").Trim().ToLowerInvariant();
        if (env is "1" or "true" or "on" or "yes") return true;
        if (env is "0" or "false" or "off" or "no") return false;
        if (HasArg("--session-log=off")) return false;
        if (HasArg("--session-log")) return true;
        return null;
    }

    public static void SetEnabled(bool on, bool persist)
    {
        if (persist) SaveFlag(on);
        if (on == Enabled && (!on || _file != null)) return;
        if (!on)
        {
            CloseFile();
            Enabled = false;
            ShowBadge(false);
            return;
        }
        Enabled = true;
        Capped = false;
        _part = 0;
        _files.Clear();
        _cam = "";
        _perfAcc = PerfSeconds;
        _t0 = Time.GetTicksMsec();
        _baseName = "session_" + Stamp() + "_" + Git("sha") + ".jsonl";
        OpenPart();
        ShowBadge(Remiris.Core.DevFlag.On);   // v10: the log still records; only a developer sees the badge
        Opened?.Invoke();
    }

    /// <summary>Fired after a log file is opened, so the current seed can be written.</summary>
    public static event System.Action Opened;

    public static void Seed(string hex, int schema, string resolvedObject, string overridesArray, string source)
    {
        if (!Enabled) return;
        Line("seed",
            "\"playthrough_seed\":\"" + Esc(hex) + "\",\"seed_schema_version\":" + schema
            + ",\"resolved\":" + resolvedObject + ",\"overrides\":" + overridesArray
            + ",\"seed_source\":\"" + Esc(source) + "\"");
    }

    public static void Shutdown()
    {
        CloseFile();
        ShowBadge(false);
        Enabled = false;
    }

    public static void Tick(float dt)
    {
        if (!Enabled || Capped) return;
        _perfAcc += dt;
        if (_perfAcc >= PerfSeconds)
        {
            _perfAcc = 0f;
            float fps = (float)Engine.GetFramesPerSecond();
            float frameMs = dt > 0f ? dt * 1000f : 0f;
            Line("perf", "\"fps\":" + Num(fps) + ",\"frame_ms\":" + Num(frameMs));
        }
        PollCamera();
    }

    public static void Cast(string power, string hand, string weight, string mode, float charge, string name, bool twin)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        int pct = Mathf.Clamp(Mathf.RoundToInt(charge * 100f), 0, 100);
        Line("cast",
            "\"power\":\"" + Esc(power) + "\",\"hand\":\"" + Esc(hand) + "\",\"weight\":\"" + Esc(weight)
            + "\",\"mode\":\"" + Esc(mode) + "\",\"charge_pct\":" + pct + ",\"name\":\"" + Esc(name)
            + "\",\"twin\":" + (twin ? "true" : "false"));
    }

    public static void Hit(string who, float amount, string kind, float hpAfter, bool dead, string source)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        Line("hit",
            "\"who\":\"" + Esc(who) + "\",\"amount\":" + Num(amount) + ",\"kind\":\"" + Esc(kind)
            + "\",\"hp_after\":" + Num(hpAfter) + ",\"source\":\"" + Esc(source) + "\"");
        if (dead) Line("death", "\"who\":\"" + Esc(who) + "\"");
    }

    public static void Teleport(Vector3 from, Vector3 to, string cause)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        Line("teleport",
            "\"cause\":\"" + Esc(cause) + "\",\"from\":[" + Num(from.X) + "," + Num(from.Y) + "," + Num(from.Z)
            + "],\"to\":[" + Num(to.X) + "," + Num(to.Y) + "," + Num(to.Z) + "]");
    }

    public static void TwoHand(bool on, string hand, string item)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        Line("two_hand", "\"on\":" + (on ? "true" : "false") + ",\"hand\":\"" + Esc(hand) + "\",\"item\":\"" + Esc(item) + "\"");
    }

    public static void Reload(bool ok, string polarity)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        Line("reload", "\"ok\":" + (ok ? "true" : "false") + ",\"polarity\":\"" + Esc(polarity) + "\"");
    }

    public static void Heal(string phase, float amount, float hpAfter)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        Line("heal", "\"phase\":\"" + Esc(phase) + "\",\"amount\":" + Num(amount) + ",\"hp_after\":" + Num(hpAfter));
    }

    public static void Embodiment(string phase, string power)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        Line("embodiment", "\"phase\":\"" + Esc(phase) + "\",\"power\":\"" + Esc(power) + "\"");
    }

    public static void TuningChange(string key, float from, float to, string source)
    {
        if (!Enabled || source == "file") return;
        Line("tuning", "\"key\":\"" + Esc(key) + "\",\"from\":" + Num(from) + ",\"to\":" + Num(to) + ",\"source\":\"" + Esc(source) + "\"");
    }

    public static void Motion(string action, string phase)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        Line("motion", "\"action\":\"" + Esc(action) + "\",\"phase\":\"" + Esc(phase) + "\"");
    }

    public static void Detection(string who, Vector3 where, float visibility)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        Line("detection",
            "\"who\":\"" + Esc(who) + "\",\"where\":[" + Num(where.X) + "," + Num(where.Y) + "," + Num(where.Z)
            + "],\"visibility\":" + Num(visibility));
    }

    public static void Beat(string id, float seconds)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        Line("beat", "\"id\":\"" + Esc(id) + "\",\"seconds\":" + Num(seconds));
    }

    public static void Checkpoint(string id, float seconds)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        Line("checkpoint", "\"id\":\"" + Esc(id) + "\",\"seconds\":" + Num(seconds));
    }

    public static void Scene(string path)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        Line("scene", "\"path\":\"" + Esc(path) + "\"");
    }

    public static void Room(string id)
    {
        if (!Enabled && !Remiris.Diagnostics.FlightRecorder.On) return;   // 12/11: the always-on run log gets these too
        Line("room", "\"id\":\"" + Esc(id) + "\"");
    }

    public static void RevealFolder()
    {
        var path = ProjectSettings.GlobalizePath(Folder);
        DirAccess.MakeDirRecursiveAbsolute(path);
        OS.ShellShowInFileManager(path);
    }

    public static string ReadFile(string godotPath)
    {
        _file?.Flush();
        var abs = ProjectSettings.GlobalizePath(godotPath);
        return File.Exists(abs) ? File.ReadAllText(abs) : "";
    }

    static void OpenPart()
    {
        _part++;
        if (_part > Math.Max(1, MaxParts))
        {
            Capped = true;
            return;
        }
        DirAccess.MakeDirRecursiveAbsolute(ProjectSettings.GlobalizePath(Folder));
        var name = _part == 1 ? _baseName : _baseName.Replace(".jsonl", "_p" + _part + ".jsonl");
        CurrentPath = Folder.TrimEnd('/') + "/" + name;
        _file = Godot.FileAccess.Open(CurrentPath, Godot.FileAccess.ModeFlags.Write);
        if (_file == null)
        {
            Enabled = false;
            GD.PushWarning("[SessionLog] could not open " + CurrentPath);
            return;
        }
        _files.Add(CurrentPath);
        _bytes = 0;
        WriteHeader();
    }

    static void WriteHeader()
    {
        var screen = Vector2I.Zero;
        try { screen = DisplayServer.WindowGetSize(); } catch { /* headless */ }
        string godot = "unknown";
        try
        {
            var info = Engine.GetVersionInfo();
            godot = info["major"].ToString() + "." + info["minor"].ToString() + "." + info["patch"].ToString();
        }
        catch { /* keep unknown */ }
        string osVer = "";
        try { osVer = OS.GetVersion(); } catch { osVer = ""; }
        Line("session",
            "\"sha\":\"" + Esc(Git("sha")) + "\",\"date\":\"" + Esc(Stamp()) + "\",\"branch\":\"" + Esc(Git("branch")) + "\",\"version\":\"" + Esc(GameTitle.Build)
            + "\",\"godot\":\"" + Esc(godot) + "\",\"os\":\"" + Esc(OS.GetName()) + "\",\"os_version\":\"" + Esc(osVer)
            + "\",\"device\":\"" + Esc(InputDevice.Current.ToString()) + "\",\"screen\":[" + screen.X + "," + screen.Y
            + "],\"difficulty\":\"" + Esc(Remiris.AI.StealthTuning.Mode.ToString()) + "\"");
    }

    static void Line(string type, string fields)
    {
        if (type != "perf" && type != "camera" && type != "seed" && type != "session" && type != "scene") Remiris.Diagnostics.FlightRecorder.Note(type, fields.Replace("\"", ""));
        if (!Enabled || Capped || _file == null) return;
        float t = (Time.GetTicksMsec() - _t0) / 1000f;
        var text = "{\"t\":" + Num(t) + ",\"type\":\"" + type + "\"," + fields + "}";
        int n = text.Length + 1;
        if (_bytes > 0 && _bytes + n > Math.Max(128, MaxBytes))
        {
            _file.Flush();
            _file.Close();
            _file = null;
            OpenPart();
            if (Capped)
            {
                // The previous part is full. Re-open it only to mark the stop, then leave it closed.
                MarkCapped();
                return;
            }
            if (_file == null) return;
            text = "{\"t\":" + Num(t) + ",\"type\":\"" + type + "\"," + fields + "}";
            n = text.Length + 1;
        }
        _file.StoreLine(text);
        _file.Flush();
        _bytes += n;
    }

    static void MarkCapped()
    {
        if (_files.Count == 0) return;
        var last = _files[^1];
        var abs = ProjectSettings.GlobalizePath(last);
        try
        {
            File.AppendAllText(abs, "{\"t\":" + Num((Time.GetTicksMsec() - _t0) / 1000f) + ",\"type\":\"capped\"}\n");
        }
        catch { /* the full parts are still readable */ }
        Capped = true;
    }

    static void CloseFile()
    {
        if (_file != null)
        {
            _file.Flush();
            _file.Close();
            _file = null;
        }
    }

    static void PollCamera()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        var p = Remiris.Coop.PlayableRoster.Seat1(tree);
        if (p?.Cam == null) return;
        string mode = p.Cam.ChildView ? "child" : "adult";
        if (p.Cam.PullingBack) mode = "pullback";
        if (p.Lock != null && p.Lock.Locked) mode += "+lock";
        if (mode == _cam) return;
        _cam = mode;
        Line("camera", "\"mode\":\"" + mode + "\"");
    }

    static void HookTuning()
    {
        if (_tuningHooked) return;
        _tuningHooked = true;
        LiveTuning.Changed += (key, oldV, newV, source) => TuningChange(key, oldV, newV, source);
    }

    static void ShowBadge(bool on)
    {
        if (!on)
        {
            if (_badge != null && GodotObject.IsInstanceValid(_badge)) _badge.QueueFree();
            _badge = null;
            return;
        }
        if (_badge != null && GodotObject.IsInstanceValid(_badge) && _badge.IsInsideTree()) return;
        var tree = Engine.GetMainLoop() as SceneTree;
        if (tree?.Root == null) return;
        if (_badge == null || !GodotObject.IsInstanceValid(_badge))
        {
            _badge = new CanvasLayer { Layer = 120, Name = "SessionLogBadge" };
            var label = new Label
            {
                Text = "LOG",
                MouseFilter = Control.MouseFilterEnum.Ignore,
                HorizontalAlignment = HorizontalAlignment.Right,
            };
            label.SetAnchorsPreset(Control.LayoutPreset.TopRight);
            label.OffsetLeft = -64;
            label.OffsetTop = 6;
            label.OffsetRight = -10;
            label.OffsetBottom = 28;
            label.AddThemeFontSizeOverride("font_size", 16);
            label.AddThemeColorOverride("font_color", new Color(1f, 0.69f, 0.19f));
            _badge.AddChild(label);
        }
        // Boot runs from the autoload while root is still adding children. A direct AddChild fails then.
        var badge = _badge;
        var root = tree.Root;
        Callable.From(() =>
        {
            if (_badge != badge || !GodotObject.IsInstanceValid(badge) || badge.GetParent() != null) return;
            if (!GodotObject.IsInstanceValid(root)) return;
            root.AddChild(badge);
        }).CallDeferred();
    }

    /// <summary>A saved F3 choice wins. With no saved choice, a debug build logs and a release build stays quiet.</summary>
    static bool SavedOrDebugDefault()
    {
        if (Godot.FileAccess.FileExists(FlagPath)) return LoadFlag();
        return OS.IsDebugBuild();
    }

    static bool LoadFlag()
    {
        var cfg = new ConfigFile();
        if (cfg.Load(FlagPath) != Error.Ok) return false;
        return cfg.GetValue("session", "enabled", false).AsBool();
    }

    static void SaveFlag(bool on)
    {
        var cfg = new ConfigFile();
        cfg.SetValue("session", "enabled", on);
        cfg.Save(FlagPath);
    }

    static bool HasArg(string name)
    {
        foreach (var a in OS.GetCmdlineUserArgs()) if (a == name) return true;
        foreach (var a in OS.GetCmdlineArgs()) if (a == name) return true;
        return false;
    }

    static string Stamp()
    {
        var d = Time.GetDatetimeDictFromSystem();
        int n(string k) => d[k].AsInt32();
        return $"{n("year"):0000}{n("month"):00}{n("day"):00}_{n("hour"):00}{n("minute"):00}{n("second"):00}";
    }

    /// <summary>The commit this is. An exported game (or a copy) has no .git beside it and goes by the stamp of its build.</summary>
    static string Git(string part)
    {
        var got = FromCheckout(part);
        return part == "sha" && got == "unknown" ? Remiris.Core.BuildStampGenerated.Sha : got;
    }

    static string FromCheckout(string part)
    {
        try
        {
            var root = ProjectSettings.GlobalizePath("res://").TrimEnd('/', '\\');
            var gitMeta = Path.Combine(root, ".git");
            string gitDir, headText;
            if (File.Exists(gitMeta))
            {
                var line = File.ReadAllText(gitMeta).Trim();
                if (!line.StartsWith("gitdir:")) return "unknown";
                gitDir = line["gitdir:".Length..].Trim();
                if (!Path.IsPathRooted(gitDir)) gitDir = Path.GetFullPath(Path.Combine(root, gitDir));
            }
            else if (Directory.Exists(gitMeta)) gitDir = gitMeta;
            else return "unknown";
            var headPath = Path.Combine(gitDir, "HEAD");
            if (!File.Exists(headPath)) return "unknown";
            headText = File.ReadAllText(headPath).Trim();
            if (headText.StartsWith("ref:"))
            {
                var rel = headText["ref:".Length..].Trim();
                if (part == "branch")
                    return rel.StartsWith("refs/heads/") ? rel["refs/heads/".Length..] : rel;
                headText = ReadRef(gitDir, rel);
                if (headText.Length == 0) return "unknown";
            }
            else if (part == "branch") return "detached";
            return headText.Length >= 12 ? headText[..12] : headText;
        }
        catch { return "unknown"; }
    }

    /// <summary>Worktrees keep the branch tip in the common git dir, not beside HEAD.</summary>
    static string ReadRef(string gitDir, string rel)
    {
        string Look(string dir)
        {
            var file = Path.Combine(dir, rel.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(file)) return File.ReadAllText(file).Trim();
            var packed = Path.Combine(dir, "packed-refs");
            if (!File.Exists(packed)) return "";
            foreach (var line in File.ReadLines(packed))
            {
                if (line.Length == 0 || line[0] == '#' || line[0] == '^') continue;
                int sp = line.IndexOf(' ');
                if (sp > 0 && line[(sp + 1)..] == rel) return line[..sp].Trim();
            }
            return "";
        }
        var found = Look(gitDir);
        if (found.Length > 0) return found;
        var commonFile = Path.Combine(gitDir, "commondir");
        if (!File.Exists(commonFile)) return "";
        var common = File.ReadAllText(commonFile).Trim();
        if (!Path.IsPathRooted(common)) common = Path.GetFullPath(Path.Combine(gitDir, common));
        return Look(common);
    }

    static string Esc(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        if (s.Length > 80) s = s[..80];
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ");
    }

    static string Num(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
}
