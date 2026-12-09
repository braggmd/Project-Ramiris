using System;
using System.Threading.Tasks;
using Godot;

namespace Remiris.Tests;

/// <summary>12/09 clean-up: every pause-menu page, for checking cut-off on small windows (run at 1280x720 and 1600x900).</summary>
public partial class ScreenshotDirector
{
    async Task MenuShots()
    {
        var pm = P.PauseUi; string tag = $"{GetTree().Root.Size.X}x{GetTree().Root.Size.Y}";
        async Task Shot(string name, Action open, Action close)
        {
            pm.Open(); await Frames(3);
            open?.Invoke(); await Frames(8);
            Save(await View(), $"menus_{tag}_{name}.png");
            close?.Invoke(); await Frames(3); pm.Close(); await Frames(3);
        }
        await Shot("01_pause", null, null);
        await Shot("02_settings", () => pm.SettingsUi?.Open(), () => pm.SettingsUi?.Close());
        await Shot("03_skills", () => pm.SkillsButton.EmitSignal(BaseButton.SignalName.Pressed), () => pm.SkillsUi?.Close());
        await Shot("04_fieldbook", () => pm.NotebookButton?.EmitSignal(BaseButton.SignalName.Pressed), () => pm.NotebookUi?.Close());
        await Shot("05_map", () => pm.MapButton?.EmitSignal(BaseButton.SignalName.Pressed), () => pm.MapUi?.Close());
        await Shot("06_board", () => pm.OpenBoard(), () => pm.BoardUi?.Close());
        await Shot("07_pack", () => pm.OpenPack(), () => pm.PackUi?.Close());
        await Shot("08_works", () => pm.OpenWorks(), () => pm.WorksUi?.Close());
        await Shot("09_merchant", () => pm.OpenMerchant(), () => pm.MerchantUi?.Close());
    }
}
