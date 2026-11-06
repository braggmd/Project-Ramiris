using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task V627Shots()
    {
        _main.QueueFree(); await Frames(4);
        _main = GD.Load<PackedScene>(DebugRoom.ScenePath).Instantiate<Node3D>();
        AddChild(_main); await Frames(20);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        LiveTuning.ResetToDefaults("reset");
        LiveTuning.Set("combat.parry_window", 0.28f, "menu", "shot");
        LiveTuning.Set("stamina.regen", 33f, "menu");

        P.TuningUi?.Open();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        await Frames(16);
        Save(await View(), "v6.2.7_01_tuning_save_export.png");

        P.TuningUi?.OpenPowers();
        await Frames(12);
        Save(await View(), "v6.2.7_02_powers_export_bar.png");

        // trigger export so status toast shows path
        LiveTuning.ExportChanges("DebugRoom");
        P.TuningUi?.Open();
        await Frames(10);
        Save(await View(), "v6.2.7_03_export_status.png");
    }
}
