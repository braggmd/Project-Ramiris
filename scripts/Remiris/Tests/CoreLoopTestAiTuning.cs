using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;

namespace Remiris.Tests;

/// <summary>v9 AI r10 (OPTION, 12/04): the AI tuning file (data/ai/ai_tuning.json) is in step with the code and sets
/// what it names. Tag aitune. Run with --write-ai-tuning to rewrite the file from the code's values.</summary>
public partial class CoreLoopTest
{
    async Task AiTuningTests()
    {
        string dump = AiTuning.Dump();
        if (OS.GetCmdlineUserArgs().Contains("--write-ai-tuning"))
        {
            using var f = FileAccess.Open(AiTuning.Path, FileAccess.ModeFlags.Write);
            f.StoreString(dump);
        }
        string file = FileAccess.FileExists(AiTuning.Path) ? FileAccess.GetFileAsString(AiTuning.Path) : "";
        bool inStep = file.Replace("\r", "") == dump.Replace("\r", "") && AiTuning.Problems.Count == 0;
        int n = AiTuning.Load(file);
        bool clean = n > 30 && AiTuning.Problems.Count == 0;
        float was = StealthWorld.AlarmDelay; int bodiesWas = Remiris.Levels.RegionKit.BodiesPerStep;
        AiTuning.Load("{ \"stealth\": { \"AlarmDelay\": 3.75 }, \"crowds\": { \"BodiesPerStep\": 6 }, \"stealth_typo\": {}, \"coop\": { \"Nope\": 1 } }");
        bool sets = Mathf.IsEqualApprox(StealthWorld.AlarmDelay, 3.75f) && Remiris.Levels.RegionKit.BodiesPerStep == 6;
        bool reports = AiTuning.Problems.Count == 2;
        StealthWorld.AlarmDelay = was; Remiris.Levels.RegionKit.BodiesPerStep = bodiesWas;
        Check(inStep && clean && sets && reports, "aitune the AI tuning file matches the code's values, sets what it names, and reports unknown groups and fields",
            $"inStep={inStep} set={n} clean={clean} sets={sets} reports={reports} problems={string.Join("; ", AiTuning.Problems)}", "aitune");
        await AiOverlayDevOnly();
    }

    /// <summary>r11d: the AI debug overlay is a developer's tool: F5 does nothing in a player's game.</summary>
    async Task AiOverlayDevOnly()
    {
        bool was = AiDebugOverlay.IsShown;
        AiDebugOverlay.SetShown(false);
        Remiris.Core.DevFlag.Force(false);
        AiDebugOverlay.Toggle();
        bool hidden = !AiDebugOverlay.IsShown;
        Remiris.Core.DevFlag.Force(true);
        AiDebugOverlay.Toggle();
        await Frames(2);
        string text = AiDebugOverlay.Shown;
        bool shows = AiDebugOverlay.IsShown && text.Contains("director") && text.Contains("turns ") && text.Contains("stealth:");
        Remiris.Core.DevFlag.Force(null);
        AiDebugOverlay.SetShown(was);
        Check(hidden && shows, "aitune the AI debug overlay (F5) opens only for a developer (--dev) and shows the director, each player's attack turns and the stealth level",
            $"hidden={hidden} shows={shows} text={text.Replace("\n", " | ")}", "aitune");
    }
}
