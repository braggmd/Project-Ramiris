using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task V623Shots()
    {
        // Load Muster Yard as the main scene content
        _main.QueueFree(); await Frames(4);
        _main = GD.Load<PackedScene>(DebugRoom.ScenePath).Instantiate<Node3D>();
        AddChild(_main); await Frames(20);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        // land on hub
        var hub = _main.FindChild("Checkpoint_DbgHub", true, false) as Node3D;
        if (hub != null) P.Movement.Teleport(hub.GlobalPosition, 0f);
        await PhysFrames(20);
        P.Cam.SetPitch(-0.15f);
        Save(await View(), "v6.2.3_01_muster_yard_hub.png");

        // Parkour wall-run strip
        var strip = _main.FindChild("WallRunStrip", true, false) as Node3D;
        if (strip != null)
        {
            // stand west of strip looking east (+x) at the teal wall-run strip and ledge ladder beyond
            P.Movement.Teleport(new Vector3(-22f, 0.05f, 32f), Mathf.Pi * 0.5f);
            P.Cam.SetPitch(0.1f); await PhysFrames(15);
            Save(await View(), "v6.2.3_02_parkour_wall_run_strip.png");
        }

        // Fighting range / metronome
        var mw = _main.FindChild("MetronomeWardenPad", true, false) as Node3D
              ?? _main.FindChild("MetronomeWarden", true, false) as Node3D;
        if (mw != null)
        {
            P.Movement.Teleport(new Vector3(0f, 0.05f, -4f), Mathf.Pi); // from DbgDuel looking south at ring + warden
            P.AimAt(mw.GlobalPosition + Vector3.Up * 1.2f); P.Cam.SetPitch(0.05f); await PhysFrames(15);
            Save(await View(), "v6.2.3_03_fighting_range_metronome.png");
        }

        // Powers / Annex
        var annex = _main.FindChild("HotZone", true, false) as Node3D;
        if (annex != null)
        {
            P.Movement.Teleport(new Vector3(28f, 0.05f, -40f), 0.4f);
            P.Cam.SetPitch(0.05f); await PhysFrames(15);
            Save(await View(), "v6.2.3_04_elements_annex_temp_box.png");
        }

        // title Test Grounds button still useful
        TitleScreen.DryRun = true;
        var title = GD.Load<PackedScene>(SceneSwitcher.TitlePath).Instantiate<TitleScreen>();
        AddChild(title); await Frames(8); title.TestGrounds?.GrabFocus(); await Frames(4);
        Save(await View(), "v6.2.3_05_test_grounds_title.png");
        title.QueueFree(); TitleScreen.DryRun = false;
    }
}
