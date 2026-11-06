using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task V629Shots()
    {
        _main.QueueFree(); await Frames(4);
        _main = GD.Load<PackedScene>(DebugRoom.ScenePath).Instantiate<Node3D>();
        AddChild(_main); await Frames(20);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        LiveTuning.ResetToDefaults("reset");
        DebugSettings.UnlimitedPowers = true;
        P.Caster.SetHands(Polarity.Luminous, Polarity.Electrostatic);
        P.Caster.MoveStick = () => new Vector2(0f, -1f);
        P.Movement.Teleport(new Vector3(0f, 0.05f, 8f), 0f);
        await Frames(8);

        // light Lightstep dash (held Dawnlight, dual hold ~0.9 s)
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
        await Frames(55);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(10);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(14);
        Save(await View(), "v6.2.9_01_lightstep_dash.png");

        P.TuningUi?.OpenPowers();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        await Frames(10);
        P.TuningUi?.OpenFiltered("Syncs");
        await Frames(14);
        Save(await View(), "v6.2.9_02_lightstep_keys.png");

        P.TuningUi?.Close();
        P.Movement.Teleport(new Vector3(0f, 0.05f, 40f), 0f);
        P.AimAt(new Vector3(0f, 0.5f, 20f));
        await Frames(6);
        Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight);
        await Frames(75);
        Input.ActionRelease(InputActions.HandRight);
        await Frames(10);
        Input.ActionRelease(InputActions.HandLeft);
        await Frames(14);
        Save(await View(), "v6.2.9_03_radiant_step.png");
        P.Caster.MoveStick = () => Input.GetVector(InputActions.MoveLeft, InputActions.MoveRight, InputActions.MoveForward, InputActions.MoveBack);
    }
}
