using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

/// <summary>Stuck hints, Gentle default (offload §8.10). Tag: hints.</summary>
public partial class CoreLoopTest
{
    async Task HintTests()
    {
        var h = new StuckHints();
        _main.AddChild(h);
        await Frames(1);
        h.SetProcess(false);
        h.Step(1f);
        bool calm = !h.Stuck && !h.BeaconShown;
        for (int i = 0; i < (int)Constants.StuckHintFails; i++) h.NoteFail();
        h.Step(0.1f);
        bool byFails = h.Stuck && h.BeaconShown;
        h.Reset();
        bool reset = !h.Stuck && !h.BeaconShown && h.FailsSinceCheckpoint == 0;
        Check(calm && byFails && reset, "hints a run is stuck after N game overs since the checkpoint: the world tell (a light over the goal) shows; a checkpoint clears it",
            $"calm={calm} after {Constants.StuckHintFails} fails={byFails} reset={reset}", "hints");

        float was = LiveTuning.Get("hints.minutes", Constants.StuckHintMinutes);
        LiveTuning.Set("hints.minutes", 0.5f);
        h.Step(29f);
        bool early = !h.Stuck;
        h.Step(2f);
        bool byTime = h.Stuck && h.BeaconShown;
        LiveTuning.Set("hints.minutes", was);
        bool gentle = h.DirectHint == "" && !Remiris.Core.GameOptions.DirectHints;
        Check(early && byTime && gentle, "hints the minutes threshold is live in F3, and Gentle (no direct hint) is the default",
            $"before={early} after={byTime} direct hints on={Remiris.Core.GameOptions.DirectHints}", "hints");
        h.QueueFree();
        await Frames(1);
    }
}
