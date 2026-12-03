using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Inventory;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    async Task V61Shots()
    {
        var c = P.Caster; var inv = P.Inventory;
        DebugSettings.UnlimitedPowers = true;
        inv.Unequip(EquipSlot.LeftHand); inv.Unequip(EquipSlot.RightHand); await PhysFrames(2);
        c.SetHands(Polarity.Thermal, Polarity.Aqua);
        await AimFrom(new Vector3(0f, 0.05f, 24f), new Vector3(0f, 1f, 14f));
        P.Hud.Picker.Open(Hand.Right); P.Hud.Picker.Point(PolarityPicker.DirectionOf(6)); await Frames(6);
        Save(await View(), "v6.1_01_power_wheel_option_A_aqua_selected.png");
        var shots = new List<Image>();
        foreach (int s in new[] { 3, 0, 5, 1 }) { P.Hud.Picker.Point(PolarityPicker.DirectionOf(s)); await Frames(4); shots.Add(await View()); }
        SaveSheet(shots, 2, "v6.1_02_wheel_hover_volt_hoarfrost_draw_pyre.png");
        P.Hud.Picker.Close(); await Frames(3);

        var d = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<Remiris.World.TrainingDummy>();
        _main.AddChild(d); d.GlobalPosition = new Vector3(0f, 0f, 17f);
        var vfx = new List<Image>();
        foreach (var p in new[] { Polarity.Electrostatic, Polarity.Aqua, Polarity.Gravitational, Polarity.Kinetic })
        {
            c.SetHands(Polarity.Thermal, p);
            await AimFrom(new Vector3(0f, 0.05f, 23f), new Vector3(0f, 1f, 17f));
            Input.ActionPress(InputActions.HandRight); await PhysFrames(40); Input.ActionRelease(InputActions.HandRight);
            await PhysFrames(p == Polarity.Electrostatic ? 2 : 8);
            vfx.Add(await View());
            await PhysFrames(60 * 4);
        }
        SaveSheet(vfx, 2, "v6.1_03_vfx_volt_core_aqua_draw_hoarfrost.png");
        // ---- 04 combo glyphs: Pyre + Volt sync popup (Plasma burst) + the Skills page row
        c.SetHands(Polarity.Thermal, Polarity.Electrostatic);
        await AimFrom(new Vector3(0f, 0.05f, 23f), new Vector3(0f, 1f, 17f));
        Input.ActionPress(InputActions.HandLeft); await PhysFrames(4); Input.ActionPress(InputActions.HandRight); await PhysFrames(30);
        Input.ActionRelease(InputActions.HandLeft); Input.ActionRelease(InputActions.HandRight); await PhysFrames(12);
        var pop = await View();
        Remiris.Skills.ComboGlyphs.Unlocked.Add("combo.cutting_rush");
        P.PauseUi.Open(); await Frames(3); P.PauseUi.SkillsButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(6);
        var page = await View();
        P.PauseUi.SkillsUi.Close(); P.PauseUi.Close(); await Frames(3);
        SaveSheet(new List<Image> { pop, page }, 2, "v6.1_04_combo_glyphs_popup_and_skills_page.png");
        Remiris.Skills.ComboGlyphs.Reset();
        d.QueueFree();
        DebugSettings.UnlimitedPowers = false;
        inv.LoadDebugKit(); c.ResetSets();
    }
}
