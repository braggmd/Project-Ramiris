using System.Collections.Generic;
using System.Linq;
using Remiris.Core;

namespace Remiris.Platform;

/// <summary>
/// Steam Cloud plan (steam.json cloud). v1 is Steam Auto-Cloud: Steam copies the listed user:// files before launch and
/// after exit, so the game writes nothing for it. This class is the part the game owns: which files sync (and which stay
/// per machine), which of two copies of a slot wins when both changed, and a quota check. A save from a newer build than
/// this one is never loaded (KI-8, SaveV2.AfterRead) so a Deck on an old build cannot eat a desktop save.
/// </summary>
public static class CloudSaves
{
    /// <summary>user://-relative path ("saves/slot1.json"). Skip rules win over sync rules.</summary>
    public static bool Syncs(string rel, PlatformHub.Config c)
    {
        rel = rel.Replace('\\', '/').TrimStart('/');
        if (rel.StartsWith("user://")) rel = rel["user://".Length..];
        if (c.CloudSkip.Any(p => Glob(p, rel))) return false;
        return c.CloudSync.Any(p => Glob(p, rel));
    }

    /// <summary>"saves/*.json": one "*" matches inside one folder level, no "/".</summary>
    public static bool Glob(string pattern, string path)
    {
        int star = pattern.IndexOf('*');
        if (star < 0) return pattern == path;
        string pre = pattern[..star], post = pattern[(star + 1)..];
        if (path.Length < pre.Length + post.Length || !path.StartsWith(pre) || !path.EndsWith(post)) return false;
        string mid = path.Substring(pre.Length, path.Length - pre.Length - post.Length);
        return mid.IndexOf('/') < 0 || post.Length == 0 && pre.EndsWith("/");
    }

    public sealed class Copy { public string Where = ""; public long SavedUnix; public float PlayTime; public string Version = ""; public bool Demo; }

    /// <summary>Two copies of one slot (local, cloud). The later save wins; a tie goes to more play time; a full-game
    /// save beats a demo save of the same moment. The loser is kept as &lt;slot&gt;.conflict.json by the caller.</summary>
    public static Copy Pick(Copy a, Copy b)
    {
        if (a == null) return b; if (b == null) return a;
        if (a.SavedUnix != b.SavedUnix) return a.SavedUnix > b.SavedUnix ? a : b;
        if (System.Math.Abs(a.PlayTime - b.PlayTime) > 0.5f) return a.PlayTime > b.PlayTime ? a : b;
        if (a.Demo != b.Demo) return a.Demo ? b : a;
        return a;
    }

    /// <summary>Files under user:// that would sync, with their size, and whether the set fits Steam's quota.</summary>
    public static (int files, long bytes, bool fits) Measure(PlatformHub.Config c, string root = "user://")
    {
        int n = 0; long bytes = 0;
        void Walk(string dir, string rel)
        {
            using var d = Godot.DirAccess.Open(dir);
            if (d == null) return;
            foreach (var f in d.GetFiles())
            {
                string r = rel + f;
                if (!Syncs(r, c)) continue;
                n++;
                using var fa = Godot.FileAccess.Open(dir + f, Godot.FileAccess.ModeFlags.Read);
                bytes += (long)(fa?.GetLength() ?? 0);
            }
            foreach (var sub in d.GetDirectories()) Walk(dir + sub + "/", rel + sub + "/");
        }
        Walk(root, "");
        return (n, bytes, n <= c.CloudMaxFiles && bytes <= c.CloudQuota);
    }

    public static List<string> Validate(PlatformHub.Config c)
    {
        var errs = new List<string>();
        if (c.CloudSync.Count == 0) return errs;
        var must = new[] { "saves/slot1.json", "saves/checkpoint.json", "saves/slot1.png", "saves/guests/friend.json", "soul.json", "soul/soul_carry.json" };
        var never = new[] { "settings.cfg", "bindings.cfg", "logs/2026.log", "qa/matrix.txt", "platform/local_unlocks.json", "dev/state.json", "screenshots/a.png", "_selftest_saves/slot1.json" };
        foreach (var m in must) if (!Syncs(m, c)) errs.Add("cloud: should sync " + m);
        foreach (var m in never) if (Syncs(m, c)) errs.Add("cloud: should stay on this machine: " + m);
        if (!Syncs(Remiris.Systems.SoulSave.FilePath, c) && Remiris.Systems.SoulSave.FilePath.StartsWith("user://soul")) errs.Add("cloud: the soul file must sync (New Game+ carries through it)");
        if (!Syncs(Remiris.Levels.Rebirth.SoulPath, c)) errs.Add("cloud: Rebirth's soul carry must sync");
        var older = new Copy { Where = "deck", SavedUnix = 100, PlayTime = 50 };
        var newer = new Copy { Where = "pc", SavedUnix = 200, PlayTime = 40 };
        if (Pick(older, newer) != newer) errs.Add("cloud: the later save should win");
        var tieA = new Copy { SavedUnix = 300, PlayTime = 10 }; var tieB = new Copy { SavedUnix = 300, PlayTime = 12 };
        if (Pick(tieA, tieB) != tieB) errs.Add("cloud: on a tie more play time should win");
        var demo = new Copy { SavedUnix = 400, PlayTime = 5, Demo = true }; var full = new Copy { SavedUnix = 400, PlayTime = 5 };
        if (Pick(demo, full) != full) errs.Add("cloud: a full-game save should beat a demo save of the same moment");
        var (_, bytes, fits) = Measure(c);
        if (!fits) errs.Add($"cloud: this machine's save set is over the quota ({bytes} bytes)");
        return errs;
    }
}
