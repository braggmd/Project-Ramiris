using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task V626Shots()
    {
        _main.QueueFree(); await Frames(4);
        _main = GD.Load<PackedScene>(DebugRoom.ScenePath).Instantiate<Node3D>();
        AddChild(_main); await Frames(20);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        LiveTuning.ResetToDefaults("reset");
        LiveTuning.Set("power.charge_time", 1.4f, "menu", "shot");
        LiveTuning.Set("aqua.damage_max", 8f, "menu");

        P.TuningUi?.OpenPowers();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        await Frames(16);
        Save(await View(), "v6.2.6_01_powers_tab.png");

        // scroll / filter to Aqua via OpenFiltered powers
        P.TuningUi?.OpenFiltered("Aqua");
        await Frames(12);
        Save(await View(), "v6.2.6_02_powers_aqua.png");

        P.TuningUi?.OpenFiltered("Syncs");
        await Frames(12);
        Save(await View(), "v6.2.6_03_powers_syncs.png");

        P.TuningUi?.Close();
        LiveTuning.ResetToDefaults("reset");
    }
}
