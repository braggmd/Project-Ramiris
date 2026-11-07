using System.Threading.Tasks;
using Godot;
using Remiris.Core;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task V6210Shots()
    {
        P.HelpVisible = true;
        InputDevice.Force = InputDevice.Kind.PlayStation;
        P.Movement.Teleport(new Vector3(0f, 0.05f, 8f), 0f);
        await Frames(10);
        foreach (var (w, h, tag) in new (int w, int h, string tag)[] { (1280, 720, "1280x720"), (1920, 1080, "1920x1080") })
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
            DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, false);
            DisplayServer.WindowSetSize(new Vector2I(w, h));
            await Frames(12);
            if (P.TuningOpen) P.TuningUi.Close();
            if (P.DebugMenuOpen) P.ToggleDebugMenu();
            await Frames(4);
            Save(await View(), $"v6.2.10_hud_{tag}.png");
            P.ToggleDebugMenu();
            await Frames(8);
            Save(await View(), $"v6.2.10_f2_{tag}.png");
            P.ToggleTuningPowers();
            await Frames(10);
            Save(await View(), $"v6.2.10_f3_{tag}.png");
            if (P.TuningOpen) P.TuningUi.Close();
        }
        InputDevice.Force = null;
    }
}
