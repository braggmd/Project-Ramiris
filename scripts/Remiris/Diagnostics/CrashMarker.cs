using System;
using Godot;

namespace Remiris.Diagnostics;

/// <summary>
/// Did the last run end badly? (systems 12/03, DRAFT). <see cref="Begin"/> at boot writes user://running.lock (build, time,
/// scene); <see cref="End"/> at a clean quit deletes it. If the lock is still there at the next boot the last run crashed or
/// was killed: it is kept as user://logs/last_run.txt, and <see cref="CrashedLastTime"/> is true so the title screen can
/// offer "The game closed unexpectedly last time. Make a bug report?" (owed: the game thread's title screen). Unhandled C#
/// exceptions are written to the Godot log with a CRASH tag first, so the bundle has the stack.
/// </summary>
public static class CrashMarker
{
    public static string LockPath = "user://running.lock";
    public static string LastPath = "user://logs/last_run.txt";
    public static bool CrashedLastTime { get; private set; }
    public static string LastRun { get; private set; } = "";
    static bool _hooked;

    public static void Begin(string scene = "")
    {
        CrashedLastTime = Godot.FileAccess.FileExists(LockPath);
        if (CrashedLastTime)
        {
            LastRun = Godot.FileAccess.GetFileAsString(LockPath);
            DirAccess.MakeDirRecursiveAbsolute(LastPath.GetBaseDir());
            using var w = Godot.FileAccess.Open(LastPath, Godot.FileAccess.ModeFlags.Write);
            w?.StoreString(LastRun);
            if (LockPath == "user://running.lock") GD.PushWarning("[crash] the last run did not close cleanly: " + LastRun.Replace('\n', ' '));
        }
        using (var f = Godot.FileAccess.Open(LockPath, Godot.FileAccess.ModeFlags.Write))
            f?.StoreString($"build: {Remiris.Core.BuildStampGenerated.Sha}\nstarted: {Time.GetDatetimeStringFromSystem()}\nscene: {scene}\n");
        if (!_hooked)
        {
            _hooked = true;
            AppDomain.CurrentDomain.UnhandledException += (_, e) => Note("unhandled " + e.ExceptionObject);
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, e) => Note("unobserved task " + e.Exception);
        }
    }

    /// <summary>Adds a line to the lock (the scene the player is in, the last save) so a crash report says where.</summary>
    public static void Stamp(string key, string value)
    {
        if (!Godot.FileAccess.FileExists(LockPath)) return;
        using var f = Godot.FileAccess.Open(LockPath, Godot.FileAccess.ModeFlags.ReadWrite);
        if (f == null) return;
        f.SeekEnd();
        f.StoreString($"{key}: {value}\n");
    }

    static void Note(string what)
    {
        GD.PrintErr("[CRASH] " + what);
        Stamp("crash", what.Split('\n')[0]);
    }

    /// <summary>Clean quit (owed: one line where the game quits, and in _Notification(NotificationWMCloseRequest)).</summary>
    public static void End() => DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(LockPath));

    /// <summary>The player said no to the offer: forget the old run.</summary>
    public static void Dismiss() { CrashedLastTime = false; DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(LastPath)); }
}
