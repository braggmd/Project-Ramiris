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
        // 12/09 plan job 8: the fruit tree, a few perks taken and a few ready
        Remiris.Skills.SoulProgress.Restore(Remiris.Systems.Growth.Levels[5]);
        foreach (var id in new[] { "ignite", "repel", Remiris.Skills.Skills.LooseGrip }) { Remiris.Skills.Skills.Learn(id); Remiris.Skills.Skills.Of(id).Xp = Remiris.Shared.Constants.SkillLevelXp[5]; }
        Remiris.Systems.FruitTree.Take("pyre.kindle"); Remiris.Systems.FruitTree.Take("loose_grip.easy_swing");
        await Shot("10_fruit_tree", () => { pm.SkillsUi.Open(); pm.SkillsUi.OpenTree(); }, () => { pm.SkillsUi.TreeUi?.Close(); pm.SkillsUi.Close(); });
    }
}
