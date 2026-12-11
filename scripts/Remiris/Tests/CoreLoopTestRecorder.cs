using System.IO;
using System.Threading.Tasks;
using Godot;
using Remiris.Diagnostics;

namespace Remiris.Tests;

/// <summary>Stability lane (12/11, Oriid's playtest): the always-on run log, the crash report a dirty exit leaves, engine
/// errors in the log, MARK lines, and the lamp row no longer re-merging its street. Tag: recorder.</summary>
public partial class CoreLoopTest
{
    async Task RecorderTests()
    {
        const string tag = "recorder";
        await Frames(2);
        // ---- the run log is open and has its header
        string text = FlightRecorder.ReadBack();
        bool open = FlightRecorder.On && File.Exists(FlightRecorder.FilePath) && text.Contains("[start] Ramiris run log") && text.Contains("[start] os ");
        Check(open, "Recorder: every run writes logs/run_<stamp>.log with a header (build, OS, GPU, pads)",
            $"on={FlightRecorder.On} path={FlightRecorder.FilePath} bytes={text.Length}", tag);

        // ---- a note, an engine error and a mark all land in the file, stamped with the run clock
        FlightRecorder.Note("test", "recorder probe 1");
        GD.PushError("recorder test error 12/11");
        int marks = FlightRecorder.Marks;
        FlightRecorder.Mark();
        text = FlightRecorder.ReadBack();
        bool noted = text.Contains("[test] recorder probe 1");
        bool err = text.Contains("[error] recorder test error 12/11");
        bool mark = FlightRecorder.Marks == marks + 1 && text.Contains("[MARK] #" + FlightRecorder.Marks);
        Check(noted && err && mark, "Recorder: notes, engine errors (push_error, C# exceptions) and MARK lines are written",
            $"noted={noted} error={err} mark={mark} marks={FlightRecorder.Marks}", tag);

        // ---- a run that never wrote its clean exit gets a CRASH report with its tail at the next start
        var dir = ProjectSettings.GlobalizePath("user://logs/recorder_test");
        Directory.CreateDirectory(dir);
        foreach (var f in Directory.GetFiles(dir)) File.Delete(f);
        File.WriteAllText(Path.Combine(dir, "run_20990101_000000.log"), "00:00:01.0 f60 [talk] start pro_ring_friend (Tam)\n00:00:02.0 f120 [hitch] 900 ms frame\n");
        var lockPath = Path.Combine(dir, ".running");
        File.WriteAllText(lockPath, "run_20990101_000000.log");
        var report = FlightRecorder.ReportCrash(dir, lockPath);
        string rep = File.Exists(report) ? File.ReadAllText(report) : "";
        bool crash = Path.GetFileName(report) == "CRASH_20990101_000000.txt" && rep.Contains("[talk] start pro_ring_friend") && rep.Contains("[hitch] 900 ms")
                     && !File.Exists(lockPath) && File.ReadAllText(Path.Combine(dir, "run_20990101_000000.log")).Contains("did not close cleanly");
        Check(crash, "Recorder: a run without its clean-exit line is reported as CRASH_<stamp>.txt with the run's last lines and Godot's log tail",
            $"report={Path.GetFileName(report)} has_tail={rep.Contains("pro_ring_friend")} lock_gone={!File.Exists(lockPath)}", tag);

        // ---- lights that switch on and off stay out of the merged scenery; pickups are not scenery holders
        bool lamps = Remiris.World.WorldBatcher.LightPart("lamp") && Remiris.World.WorldBatcher.LightPart("flame") && !Remiris.World.WorldBatcher.LightPart("wall");
        var glint = new Remiris.Levels.Glint();
        bool pick = !Remiris.World.WorldBatcher.Container(glint);
        glint.Free();
        Check(lamps && pick, "Batching: a lamp going out or a glint bobbing no longer re-merges its 128 m chunk (the Festival lamp row stall)",
            $"lamp/flame parts kept out={lamps} pickup not a container={pick}", tag);
    }
}
