using System.Threading.Tasks;
using Godot;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>--auras (12/13 flair round 3): the player embodying each power at Spill, Flood and Brim depth, plus Shadow.
/// Saves user://shots_auras/&lt;n&gt;_&lt;power&gt;_&lt;depth&gt;.png; tools/aura_sheet.sh lays them out like Oriid's L1-L3 draft.
/// Particles need Vulkan: VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json xvfb-run -a -s "-screen 0 640x720x24"
/// godot --rendering-driver vulkan --path . res://tests/screenshots.tscn -- --no-capture --auras</summary>
public partial class ScreenshotDirector
{
    async Task AuraShots()
    {
        DisplayServer.WindowSetSize(new Vector2I(480, 720));
        GetWindow().Size = new Vector2I(480, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_auras");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        P.Inventory.Unequip(Remiris.Inventory.EquipSlot.LeftHand); P.Inventory.Unequip(Remiris.Inventory.EquipSlot.RightHand);
        DebugSettings.UnlimitedPowers = true;
        DebugSettings.InfiniteEmbodied = true;
        await Frames(30);
        var cam = new Camera3D { Fov = 42f };
        _main.AddChild(cam);
        cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        var order = new (Polarity p, bool dark, string id)[]
        {
            (Polarity.Thermal, false, "1_pyre"), (Polarity.Kinetic, false, "2_hoarfrost"), (Polarity.Electrostatic, false, "3_volt"),
            (Polarity.Aqua, false, "4_aqua"), (Polarity.Resonant, false, "5_thrum"), (Polarity.Gravitational, false, "6_draw"),
            (Polarity.Luminous, false, "7_dawnlight"), (Polarity.Luminous, true, "8_shadow"),
        };
        var levels = new (float lv, string name)[] { (0.4f, "a_spill"), (0.8f, "b_flood"), (1.0f, "c_brim") };
        foreach (var (p, dark, id) in order)
        {
            if (dark) Remiris.Core.StoryFlags.Set("power.shadow"); else Remiris.Core.StoryFlags.Clear("power.shadow");
            foreach (var (lv, name) in levels)
            {
                P.Embodied.Deactivate();
                for (int i = 0; i < 40; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);   // the last aura fades
                EmbodiedRemiris.LevelOverride = lv;
                P.Energy.DebugRefill();
                P.Embodied.TryActivate(P.Energy, p);
                for (int i = 0; i < 75; i++)
                {
                    var at = P.GlobalPosition + new Vector3(0, 1.05f, 0);
                    cam.GlobalPosition = at + P.GlobalBasis * new Vector3(0.9f, 0.25f, -4.4f);
                    cam.LookAt(at, Vector3.Up);
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                }
                RenderingServer.ForceDraw();
                GetViewport().GetTexture().GetImage().SavePng($"{dir}/{id}_{name}.png");
                GD.Print($"[aura-shot] {id} {name} aura={P.Embodied.Aura?.Power} dark={P.Embodied.Aura?.Dark} draws={P.Embodied.Aura?.Draws}");
            }
        }
        P.Embodied.Deactivate();
        Remiris.Core.StoryFlags.Clear("power.shadow");
        EmbodiedRemiris.LevelOverride = -1f;
    }
}
