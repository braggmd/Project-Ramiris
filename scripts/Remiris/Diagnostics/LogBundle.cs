using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Godot;

namespace Remiris.Diagnostics;

/// <summary>
/// Bug-report bundle (systems 12/03, DRAFT). No telemetry: nothing is ever sent. The player presses "Make a bug report"
/// (System tab, owed) or answers yes to the after-a-crash offer, the game writes one zip to
/// user://bug_reports/ramiris_report_&lt;stamp&gt;.zip, opens that folder, and the player attaches the file wherever they
/// report (Steam forum, Discord, email). The zip holds: README.txt (what is inside, in plain words), system.txt (build,
/// OS, CPU, GPU, RAM, screen, locale, Deck), the Godot log and its last 4 rotations, the session logs if the player turned
/// them on, settings and bindings, the crash marker, a save list (names, sizes, dates) and, only if the player ticks it,
/// the current save. Home folders and the user name are replaced with &lt;HOME&gt; / &lt;USER&gt; in every text file.
/// </summary>
public static class LogBundle
{
    public const string Folder = "user://bug_reports/";
    public const int MaxLogBytes = 4 * 1024 * 1024;   // newest 4 MB of any one log
    public const int KeepBundles = 5;
    static readonly string[] Settings = { "user://settings.cfg", "user://bindings.cfg", "user://remiris_settings.cfg" };

    public sealed class Options
    {
        public bool IncludeSave;       // the current slot's .json (ticked by the player, off by default)
        public string SaveSlot = "";
        public string Note = "";       // the player's own words, from the report box
        public string Folder = LogBundle.Folder;
        public string LogFolder = "user://logs/";
        public string SaveFolder = "user://saves/";
        public DateTime? Now;
    }

    public sealed record Result(bool Ok, string Path, List<string> Entries, string Error);

    public static Result Make(Options o = null)
    {
        o ??= new Options();
        var now = o.Now ?? DateTime.Now;
        DirAccess.MakeDirRecursiveAbsolute(o.Folder);
        string path = o.Folder + $"ramiris_report_{now:yyyyMMdd_HHmmss}.zip";
        var zip = new ZipPacker();
        if (zip.Open(path) != Error.Ok) return new Result(false, path, new(), "could not write " + path);
        var entries = new List<string>();
        void Put(string name, string text)
        {
            zip.StartFile(name);
            zip.WriteFile(Encoding.UTF8.GetBytes(Redact(text)));
            zip.CloseFile();
            entries.Add(name);
        }
        try
        {
            Put("system.txt", SystemInfo());
            if (!string.IsNullOrWhiteSpace(o.Note)) Put("note.txt", o.Note.Trim() + "\n");
            foreach (var f in ListFiles(o.LogFolder).Where(f => f.EndsWith(".log") || f.EndsWith(".jsonl") || f.EndsWith(".txt")))
                Put("logs/" + f, Tail(o.LogFolder + f, MaxLogBytes));
            foreach (var s in Settings.Where(Godot.FileAccess.FileExists))
                Put("settings/" + s.GetFile(), Godot.FileAccess.GetFileAsString(s));
            if (Godot.FileAccess.FileExists(CrashMarker.LastPath)) Put("crash/last_run.txt", Godot.FileAccess.GetFileAsString(CrashMarker.LastPath));
            Put("saves.txt", SaveList(o.SaveFolder));
            if (o.IncludeSave && o.SaveSlot != "" && Godot.FileAccess.FileExists(o.SaveFolder + o.SaveSlot + ".json"))
                Put("saves/" + o.SaveSlot + ".json", Godot.FileAccess.GetFileAsString(o.SaveFolder + o.SaveSlot + ".json"));
            Put("README.txt", Readme(entries, now));
        }
        finally { zip.Close(); }
        Prune(o.Folder, KeepBundles);
        return new Result(true, path, entries, "");
    }

    /// <summary>Shows the bug_reports folder in the OS file manager (Steam Deck desktop mode included).</summary>
    public static void ShowFolder(string folder = Folder)
    {
        DirAccess.MakeDirRecursiveAbsolute(folder);
        Godot.OS.ShellShowInFileManager(ProjectSettings.GlobalizePath(folder));
    }

    public static string SystemInfo()
    {
        var sb = new StringBuilder();
        void L(string k, object v) => sb.Append(k).Append(": ").Append(v).Append('\n');
        L("game", ProjectSettings.GetSetting("application/config/name").AsString());
        L("build", Remiris.Core.BuildStampGenerated.Sha);
        L("demo", Remiris.Platform.DemoBuild.IsDemo);
        L("engine", Engine.GetVersionInfo()["string"].AsString());
        L("os", $"{Godot.OS.GetName()} {Godot.OS.GetVersion()} ({Godot.OS.GetDistributionName()})");
        L("cpu", $"{Godot.OS.GetProcessorName()} x{Godot.OS.GetProcessorCount()}");
        L("ram_mb", (long)(Godot.OS.GetMemoryInfo()["physical"].AsInt64() / (1024 * 1024)));
        L("gpu", $"{RenderingServer.GetVideoAdapterName()} / {RenderingServer.GetVideoAdapterVendor()} / {RenderingServer.GetVideoAdapterApiVersion()}");
        L("renderer", ProjectSettings.GetSetting("rendering/renderer/rendering_method").AsString());
        bool head = DisplayServer.GetName() != "headless";
        L("screen", head ? $"{DisplayServer.ScreenGetSize()} @ {DisplayServer.ScreenGetRefreshRate():0} Hz, scale {DisplayServer.ScreenGetScale()}" : "headless");
        L("window", head ? $"{DisplayServer.WindowGetSize()} mode {DisplayServer.WindowGetMode()}" : "headless");
        L("locale", $"{Godot.OS.GetLocale()} / game {Remiris.Text.GameText.Locale}{(Remiris.Text.GameText.Pseudo ? " (pseudo)" : "")}");
        L("steam_deck", Remiris.Platform.DeckSupport.IsDeck());
        L("platform", Remiris.Platform.PlatformHub.Backend.Name);
        L("pads", string.Join(", ", Input.GetConnectedJoypads().Select(i => Input.GetJoyName(i))));
        L("fps_now", Engine.GetFramesPerSecond());
        L("uptime_s", Time.GetTicksMsec() / 1000);
        return sb.ToString();
    }

    static string SaveList(string folder)
    {
        var sb = new StringBuilder("name\tbytes\tmodified\n");
        void Walk(string dir, string rel)
        {
            foreach (var f in ListFiles(dir))
            {
                using var fa = Godot.FileAccess.Open(dir + f, Godot.FileAccess.ModeFlags.Read);
                long len = (long)(fa?.GetLength() ?? 0UL);
                var mod = Time.GetDatetimeStringFromUnixTime((long)Godot.FileAccess.GetModifiedTime(dir + f), true);
                sb.Append(rel + f).Append('\t').Append(len).Append('\t').Append(mod).Append('\n');
            }
            using var d = DirAccess.Open(dir);
            foreach (var sub in d?.GetDirectories() ?? Array.Empty<string>()) Walk(dir + sub + "/", rel + sub + "/");
        }
        Walk(folder, "");
        return sb.ToString();
    }

    static string Readme(List<string> entries, DateTime now) =>
        "Ramiris bug report, made " + now.ToString("yyyy-MM-dd HH:mm") + "\n\n" +
        "This file was made on your computer when you asked for it. The game never sends it anywhere.\n" +
        "Attach it to your bug report. Your home folder and user name were replaced with <HOME> and <USER>.\n" +
        "Open the zip to see everything in it before you share it.\n\nInside:\n" +
        string.Join("\n", entries.Select(e => "  " + e)) + "\n";

    // ---- redaction --------------------------------------------------------------------------

    /// <summary>Home folders, the user name and e-mail-shaped text become placeholders. Paths inside the game's user folder
    /// keep their tail so a log still says which file.</summary>
    public static string Redact(string s, string home = null, string user = null)
    {
        if (string.IsNullOrEmpty(s)) return s;
        home ??= HomeDir();
        user ??= UserName();
        if (!string.IsNullOrEmpty(home) && home.Length > 3)
        {
            s = s.Replace(home, "<HOME>", StringComparison.OrdinalIgnoreCase);
            s = s.Replace(home.Replace('\\', '/'), "<HOME>", StringComparison.OrdinalIgnoreCase);
        }
        s = Regex.Replace(s, @"(?i)\b([A-Z]:[\\/]Users[\\/])[^\\/\s""']+", "$1<USER>");
        s = Regex.Replace(s, @"(/home/|/Users/)[^/\s""']+", "$1<USER>");
        if (!string.IsNullOrEmpty(user) && user.Length >= 3)
            s = Regex.Replace(s, @"(?i)(?<![A-Za-z0-9])" + Regex.Escape(user) + @"(?![A-Za-z0-9])", "<USER>");
        s = Regex.Replace(s, @"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}", "<EMAIL>");
        return s;
    }

    static string HomeDir()
    {
        var h = Godot.OS.GetEnvironment("HOME");
        return h != "" ? h : Godot.OS.GetEnvironment("USERPROFILE");
    }

    static string UserName()
    {
        var u = Godot.OS.GetEnvironment("USER");
        return u != "" ? u : Godot.OS.GetEnvironment("USERNAME");
    }

    // ---- helpers ----------------------------------------------------------------------------

    internal static string[] ListFiles(string dir)
    {
        using var d = DirAccess.Open(dir);
        return d?.GetFiles().OrderBy(f => f).ToArray() ?? Array.Empty<string>();
    }

    static string Tail(string path, int max)
    {
        using var f = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        if (f == null) return "";
        long len = (long)f.GetLength();
        if (len > max) f.Seek((ulong)(len - max));
        var bytes = f.GetBuffer(Math.Min(len, max));
        var s = Encoding.UTF8.GetString(bytes);
        return len > max ? $"[first {len - max} bytes cut]\n" + s : s;
    }

    static void Prune(string folder, int keep)
    {
        var all = ListFiles(folder).Where(f => f.StartsWith("ramiris_report_") && f.EndsWith(".zip")).OrderByDescending(f => f).ToList();
        foreach (var f in all.Skip(keep)) DirAccess.RemoveAbsolute(folder + f);
    }
}
