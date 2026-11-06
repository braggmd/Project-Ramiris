using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task V628Shots()
    {
        _main.QueueFree(); await Frames(4);
        _main = GD.Load<PackedScene>(DebugRoom.ScenePath).Instantiate<Node3D>();
        AddChild(_main); await Frames(20);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        LiveTuning.ResetToDefaults("reset");
        LiveTuning.Set("pyre.explosion_push_max", 18f, "menu");
        LiveTuning.Set("sync.mist_duration_max", 12f, "menu");
        LiveTuning.Set("volt.arc_max_hops", 6f, "menu");

        P.TuningUi?.OpenPowers();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        await Frames(16);
        Save(await View(), "v6.2.8_01_powers_extras.png");

        P.TuningUi?.OpenFiltered("Pyre");
        await Frames(12);
        Save(await View(), "v6.2.8_02_pyre_extras.png");

        P.TuningUi?.OpenFiltered("Syncs");
        await Frames(12);
        Save(await View(), "v6.2.8_03_syncs_extras.png");
    }
}
