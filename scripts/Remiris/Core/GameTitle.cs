using System.Diagnostics;

namespace Remiris.Core;

/// <summary>The player-facing title (working title, not final) - the ONE place to change it. Shown in the window title and
/// the in-game title text. Internal names (project, folders, namespaces, README header, zip names) stay Remiris.</summary>
public static class GameTitle
{
    public const string Name = "Dawn of Romance";
    /// <summary>WS0 plus the short git SHA. Live git wins. An export uses the SHA written at compile time.</summary>
    static string _build;
    /// <summary>Drop the cached SHA so the next read follows the current git head.</summary>
    public static void Refresh() => _build = null;
    public static string Build => _build ??= "WS0+" + (LiveSha() ?? BuildStampGenerated.Sha);
    /// <summary>Window title, e.g. "Dawn of Romance - core-loop test WS0+8461a0a".</summary>
    public static string Window => Name + " - core-loop test " + Build;
    /// <summary>In-game title text (HUD top-left).</summary>
    public static string Hud => Name.ToUpperInvariant() + "  -  CORE-LOOP TEST " + Build;

    static string LiveSha()
    {
        try
        {
            var start = new ProcessStartInfo("git", "rev-parse --short=7 HEAD")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = ProjectRoot(),
            };
            using var proc = Process.Start(start);
            if (proc == null) return null;
            var sha = proc.StandardOutput.ReadToEnd().Trim();
            if (!proc.WaitForExit(2000) || proc.ExitCode != 0 || sha.Length < 7) return null;
            return sha.Length == 7 ? sha : sha[..7];
        }
        catch
        {
            return null;
        }
    }

    static string ProjectRoot()
    {
        try
        {
            var path = Godot.ProjectSettings.GlobalizePath("res://");
            if (!string.IsNullOrEmpty(path)) return path;
        }
        catch
        {
            // Static use before the engine is up.
        }
        return System.IO.Directory.GetCurrentDirectory();
    }
}
