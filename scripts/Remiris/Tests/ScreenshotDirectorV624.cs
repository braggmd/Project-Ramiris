using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Tuning;
using Remiris.UI;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task V624Shots()
    {
        _main.QueueFree(); await Frames(4);
        _main = GD.Load<PackedScene>(DebugRoom.ScenePath).Instantiate<Node3D>();
        AddChild(_main); await Frames(20);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;

        // Make a visible change so amber / export rows show
        LiveTuning.ResetToDefaults("reset");
        LiveTuning.Set("combat.parry_window", 0.28f, "world:fighting", "shot demo");
        LiveTuning.Set("stamina.regen", 35f, "menu");

        // Hub hologram station (TuningPillar + stamina dial)
        var hub = _main.FindChild("Checkpoint_DbgHub", true, false) as Node3D;
        var pillar = _main.FindChild("TuningPillar", true, false) as Node3D;
        if (pillar != null)
        {
            P.Movement.Teleport(pillar.GlobalPosition + new Vector3(0f, 0.05f, 2.4f), Mathf.Pi);
            P.AimAt(pillar.GlobalPosition + Vector3.Up * 1.3f); P.Cam.SetPitch(-0.1f);
        }
        else if (hub != null) { P.Movement.Teleport(hub.GlobalPosition, 0f); P.Cam.SetPitch(-0.15f); }
        await PhysFrames(20);
        Save(await View(), "v6.2.4_01_hub_hologram_station.png");

        // Fighting Range parry dial
        var dial = _main.FindChild("ParryDial", true, false) as Node3D;
        if (dial != null)
        {
            P.Movement.Teleport(dial.GlobalPosition + new Vector3(-2.2f, 0.05f, 1.5f), Mathf.Pi * 0.75f);
            P.AimAt(dial.GlobalPosition + Vector3.Up * 1.2f); P.Cam.SetPitch(-0.05f);
            await PhysFrames(18);
            Save(await View(), "v6.2.4_02_fighting_parry_dial.png");
        }

        // Parkour wall-stick lever
        var lever = _main.FindChild("WallStickLever", true, false) as Node3D;
        if (lever != null)
        {
            P.Movement.Teleport(lever.GlobalPosition + new Vector3(2.0f, 0.05f, 1.5f), -Mathf.Pi * 0.6f);
            P.AimAt(lever.GlobalPosition + Vector3.Up * 0.8f); P.Cam.SetPitch(0.05f);
            await PhysFrames(18);
            Save(await View(), "v6.2.4_03_parkour_stick_lever.png");
        }

        // F2 Tuning panel (open + filter Combat so changed parry shows amber)
        P.TuningUi?.OpenFiltered("Fighting");
        Input.MouseMode = Input.MouseModeEnum.Visible;
        await Frames(12);
        Save(await View(), "v6.2.4_04_f2_tuning_panel.png");

        // Export / changed rows: show-only-changed if available, else just panel with amber
        // Toggle show-only-changed via finding the CheckButton is fragile; rebuild by setting filter empty + only changed isn't public.
        // Capture export text to a Label overlay for the shot.
        string export = LiveTuning.BuildExportText("DebugRoom");
        var overlay = new CanvasLayer { Layer = 40 };
        AddChild(overlay);
        var panel = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = new Color(0.05f, 0.05f, 0.1f, 0.92f) };
        sb.SetContentMarginAll(16); panel.AddThemeStyleboxOverride("panel", sb);
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        panel.CustomMinimumSize = new Vector2(720, 280);
        overlay.AddChild(panel);
        var lbl = new Label { Text = "EXPORT MY CHANGES\n\n" + export };
        lbl.AddThemeFontSizeOverride("font_size", 16);
        lbl.Modulate = new Color(1f, 0.85f, 0.4f);
        panel.AddChild(lbl);
        await Frames(8);
        Save(await View(), "v6.2.4_05_export_changed_rows.png");
        overlay.QueueFree();
        P.TuningUi?.Close();
        LiveTuning.ResetToDefaults("reset");
    }
}
