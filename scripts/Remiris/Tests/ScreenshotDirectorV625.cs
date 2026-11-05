using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Tuning;
using Remiris.UI;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task V625Shots()
    {
        _main.QueueFree(); await Frames(4);
        _main = GD.Load<PackedScene>(DebugRoom.ScenePath).Instantiate<Node3D>();
        AddChild(_main); await Frames(20);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        LiveTuning.ResetToDefaults("reset");
        LiveTuning.Set("combat.parry_window", 0.28f, "world:fighting", "dress demo");
        LiveTuning.Set("stamina.regen", 35f, "menu");

        var pillar = _main.FindChild("TuningPillar", true, false) as Node3D;
        if (pillar != null)
        {
            P.Movement.Teleport(pillar.GlobalPosition + new Vector3(0f, 0.05f, 2.6f), Mathf.Pi);
            P.AimAt(pillar.GlobalPosition + Vector3.Up * 1.3f); P.Cam.SetPitch(-0.1f);
        }
        await PhysFrames(20);
        Save(await View(), "v6.2.5_01_hub_dressed.png");

        var dial = _main.FindChild("ParryDial", true, false) as Node3D;
        if (dial != null)
        {
            P.Movement.Teleport(dial.GlobalPosition + new Vector3(-2.4f, 0.05f, 1.6f), Mathf.Pi * 0.75f);
            P.AimAt(dial.GlobalPosition + Vector3.Up * 1.2f); await PhysFrames(18);
            Save(await View(), "v6.2.5_02_parry_dial_dressed.png");
        }
        var lever = _main.FindChild("WallStickLever", true, false) as Node3D;
        if (lever != null)
        {
            P.Movement.Teleport(lever.GlobalPosition + new Vector3(2.2f, 0.05f, 1.6f), -Mathf.Pi * 0.6f);
            P.AimAt(lever.GlobalPosition + Vector3.Up * 0.9f); await PhysFrames(18);
            Save(await View(), "v6.2.5_03_lever_dressed.png");
        }
        var slider = _main.FindChild("HeavySyncSlider", true, false) as Node3D;
        if (slider != null)
        {
            P.Movement.Teleport(slider.GlobalPosition + new Vector3(0f, 0.05f, 2.5f), Mathf.Pi);
            P.AimAt(slider.GlobalPosition + Vector3.Up * 1.2f); await PhysFrames(18);
            Save(await View(), "v6.2.5_04_vslider_dressed.png");
        }
        var mud = _main.FindChild("MudWeight", true, false) as Node3D;
        if (mud != null)
        {
            P.Movement.Teleport(mud.GlobalPosition + new Vector3(0f, 0.05f, 2.2f), Mathf.Pi);
            P.AimAt(mud.GlobalPosition + Vector3.Up * 0.8f); await PhysFrames(18);
            Save(await View(), "v6.2.5_05_rail_dressed.png");
        }

        P.TuningUi?.OpenFiltered("Fighting");
        Input.MouseMode = Input.MouseModeEnum.Visible;
        await Frames(14);
        Save(await View(), "v6.2.5_06_f2_panel_dressed.png");
        P.TuningUi?.Close();
        LiveTuning.ResetToDefaults("reset");
    }
}
