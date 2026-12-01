using System.IO;
using System.Threading.Tasks;
using System.Linq;
using Godot;
using Remiris.Characters;
using Remiris.Debugging;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V76SessionLog()
    {
        var folder = SessionLog.Folder;
        int maxBytes = SessionLog.MaxBytes;
        int maxParts = SessionLog.MaxParts;
        SessionLog.SetEnabled(false, persist: false);
        SessionLog.Folder = "user://test_session_logs";
        WipeLogs(SessionLog.Folder);
        SessionLog.Cast("Pyre", "left", "light", "SPL", 0.4f, "should not write", false);
        var abs = ProjectSettings.GlobalizePath(SessionLog.Folder);
        bool silent = !Directory.Exists(abs) || Directory.GetFiles(abs, "*.jsonl").Length == 0;
        Check(silent, "v7.6 Session log off writes nothing", silent ? "no file" : "a file appeared", "debug");

        SessionLog.MaxBytes = Constants.SessionLogMaxBytes;
        SessionLog.MaxParts = Constants.SessionLogMaxParts;
        SessionLog.SetEnabled(true, persist: false);
        SessionLog.Cast("Pyre", "left", "light", "SPL", 0.42f, "Pyre fireball", false);
        bool wasGod = P.Health.GodMode;
        bool wasDbg = DebugSettings.GodMode;
        P.Health.GodMode = false;
        DebugSettings.GodMode = false;
        if (P.Health.IsDead) P.Health.Revive();
        if (P.Health.Current < 20f) P.Health.Heal(40f);
        float dealt = P.Health.Damage(4f, P, DamageKind.Force);
        P.Health.GodMode = wasGod;
        DebugSettings.GodMode = wasDbg;
        await Frames(2);
        var text = SessionLog.ReadFile(SessionLog.CurrentPath);
        var lines = text.Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
        SessionLog.Hit("dummy", 10f, "Generic", 0f, true, "test");
        SessionLog.Detection("Thrall", new Vector3(1f, 2f, 3f), 0.5f);
        SessionLog.Beat("ChildHiding", 3.5f);
        SessionLog.Checkpoint("Checkpoint_PlazaStart", 12f);
        text = SessionLog.ReadFile(SessionLog.CurrentPath);
        lines = text.Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
        bool header = lines.Length > 0 && IsType(lines[0], "session") && lines[0].Contains("\"sha\":\"")
                      && !lines[0].Contains("\"sha\":\"unknown\"") && lines[0].Contains("\"date\":\"") && lines[0].Contains("\"version\"");
        bool cast = lines.Any(l => IsType(l, "cast") && l.Contains("\"mode\":\"SPL\"") && l.Contains("\"charge_pct\":42"));
        bool hit = dealt > 0f && lines.Any(l => IsType(l, "hit") && l.Contains("\"who\":\"player\""));
        bool death = lines.Any(l => IsType(l, "death") && l.Contains("\"who\":\"dummy\""));
        bool detection = lines.Any(l => IsType(l, "detection") && l.Contains("\"who\":\"Thrall\"") && l.Contains("\"visibility\":0.5"));
        bool beat = lines.Any(l => IsType(l, "beat") && l.Contains("\"id\":\"ChildHiding\"") && l.Contains("\"seconds\":3.5"));
        bool checkpoint = lines.Any(l => IsType(l, "checkpoint") && l.Contains("\"id\":\"Checkpoint_PlazaStart\"") && l.Contains("\"seconds\":12"));
        bool allParse = lines.All(l => IsType(l, null));
        Check(header && cast && hit && allParse,
            "v7.6 Session log on writes a header and parseable lines",
            $"header={header} cast={cast} hit={hit} parse={allParse} lines={lines.Length} dealt={dealt:0.0}", "debug");
        Check(death && detection && beat && checkpoint,
            "Playtest log serializes a death, a detection, a beat, and a checkpoint",
            $"death={death} detection={detection} beat={beat} checkpoint={checkpoint}", "debug");
        string sampleFile = ProjectSettings.GlobalizePath("user://test_session_logs/sample.jsonl");
        System.IO.File.Copy(ProjectSettings.GlobalizePath(SessionLog.CurrentPath), sampleFile, true);

        SessionLog.SetEnabled(false, persist: false);
        SessionLog.MaxBytes = 480;
        SessionLog.MaxParts = 2;
        SessionLog.SetEnabled(true, persist: false);
        for (int i = 0; i < 30; i++)
            SessionLog.Cast("Thrum", "right", "heavy", "TC", 0.9f, "Thrum ram padding so the part fills", true);
        bool rotated = SessionLog.Files.Count >= 2 && SessionLog.Capped;
        bool partsOk = SessionLog.Files.All(f =>
        {
            var body = SessionLog.ReadFile(f);
            var first = body.Split('\n').FirstOrDefault(s => s.Trim().Length > 0) ?? "";
            return IsType(first, "session");
        });
        var cappedFile = SessionLog.Files.Count > 0 ? SessionLog.ReadFile(SessionLog.Files[^1]) : "";
        bool cappedLine = cappedFile.Contains("\"type\":\"capped\"");
        Check(rotated && partsOk && cappedLine,
            "v7.6 Session log rotates and then caps",
            $"files={SessionLog.Files.Count} capped={SessionLog.Capped} partsOk={partsOk} line={cappedLine}", "debug");

        string script = ProjectSettings.GlobalizePath("res://tools/session_log_summary.py");
        string sample = sampleFile;
        int code = -1;
        string summary = "";
        string used = "";
        foreach (var cmd in new[] { "python3", "python" })
        {
            var output = new Godot.Collections.Array();
            code = OS.Execute(cmd, new[] { script, sample }, output, true);
            summary = string.Join("\n", output.Select(v => v.ToString()));
            used = cmd;
            if (code == 0) break;
        }
        if (code != 0)
        {
            var output = new Godot.Collections.Array();
            code = OS.Execute("py", new[] { "-3", script, sample }, output, true);
            summary = string.Join("\n", output.Select(v => v.ToString()));
            used = "py -3";
        }
        bool helper = code == 0 && summary.Contains("casts:") && summary.Contains("Pyre:") && summary.Contains("events:");
        bool missing = code < 0;
        Check(helper || missing,
            helper ? "v7.6 The session log summary reads a sample file"
                   : "v7.6 The session log summary was skipped because Python is not installed",
            $"via={used} code={code} {summary.Replace("\n", " | ")}", "debug");

        SessionLog.SetEnabled(false, persist: false);
        SessionLog.Folder = folder;
        SessionLog.MaxBytes = maxBytes;
        SessionLog.MaxParts = maxParts;
        WipeLogs("user://test_session_logs");
        await Frames(1);
    }

    static void WipeLogs(string godotDir)
    {
        var abs = ProjectSettings.GlobalizePath(godotDir);
        if (!Directory.Exists(abs)) return;
        foreach (var file in Directory.GetFiles(abs)) File.Delete(file);
    }

    static bool IsType(string line, string type)
    {
        var data = Json.ParseString(line);
        if (data.VariantType != Variant.Type.Dictionary) return false;
        if (type == null) return true;
        return data.AsGodotDictionary()["type"].AsString() == type;
    }
}
