using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v5.7 part 1 shots (core yard): the vault catch, the Save screen without the checkpoint row (vs Load), the
/// inventory without the Focus, the power wheel click-assign.</summary>
public partial class ScreenshotDirector
{
    async Task V57Shots()
    {
        SaveSystem.Dir = "user://shot_saves"; SaveSystem.DeleteAll();
        P.Inventory.LoadDebugKit(); P.Caster.ResetSets();
        // ---- 01 vault catch: 4 m wall, jump, Jump again at the wall -> feet catch, steps, over the top
        var size = new Vector3(4f, 4f, 2f);
        var wall = new StaticBody3D { Name = "V57VaultWall4m" };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        wall.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.42f, 0.45f, 0.5f) } });
        _main.AddChild(wall); wall.GlobalPosition = new Vector3(-48f, 2f, 14f);
        P.Movement.Teleport(new Vector3(-48f, 0.05f, 21f), 0f);
        await PhysFrames(15);
        Input.ActionPress(InputActions.MoveForward);
        bool jumped = false, pressed = false;
        var imgs = new List<Image>();
        var eye = new Vector3(-42.5f, 3.2f, 20.5f); var look = new Vector3(-48f, 2.2f, 15f);
        int caughtFrames = 0;
        for (int i = 0; i < 260 && imgs.Count < 3; i++)
        {
            await PhysFrames(1);
            var pos = P.GlobalPosition;
            if (!jumped && pos.Z <= 18.2f) { jumped = true; Input.ActionPress(InputActions.Jump); await PhysFrames(2); Input.ActionRelease(InputActions.Jump); continue; }
            if (jumped && !pressed && !P.IsOnFloor() && pos.Z - 15f < P.Movement.CapRadius + 0.45f) { pressed = true; Input.ActionPress(InputActions.Jump); await PhysFrames(2); Input.ActionRelease(InputActions.Jump); }
            if (P.Movement.IsWallCatching)
            {
                caughtFrames++;
                if (caughtFrames == 4) imgs.Add(await SideImage(eye, look, "feet catch - you stick to the wall", true, 58f));
                if (caughtFrames == 11) imgs.Add(await SideImage(eye, look, "slow steps up", true, 58f));
            }
            if (P.Movement.State == Remiris.Shared.MoveState.Mantle && imgs.Count >= 1 && imgs.Count < 3) imgs.Add(await SideImage(eye, look, "grapple over the top", true, 58f));
        }
        Input.ActionRelease(InputActions.MoveForward);
        await PhysFrames(30);
        while (imgs.Count < 3) imgs.Add(await SideImage(eye, look, "on top", true, 58f));
        SaveSheet(imgs, 3, "v5.7_01_vault_wall_catch.png");
        wall.QueueFree();

        // ---- 02 Save screen: Save mode (3 slots, no checkpoint row) vs Load mode (checkpoint row kept)
        P.Movement.Teleport(new Vector3(0f, 0.05f, 8f), 0f); await PhysFrames(5);
        P.PauseUi.Open(); await Frames(6);
        P.PauseUi.Slots.Open(SaveSlotsScreen.Mode.Save); await Frames(8);
        var save = await View();
        P.PauseUi.Slots.Close(); await Frames(3);
        P.PauseUi.Slots.Open(SaveSlotsScreen.Mode.Load); await Frames(8);
        var load = await View();
        SaveSheet(new List<Image> { save, load }, 2, "v5.7_02_save_screen_no_checkpoint_row.png");
        P.PauseUi.Slots.Close(); P.PauseUi.Close(); await Frames(4);

        // ---- 03 inventory without the Focus (weapons + items only; right hand free)
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Inventory, Pressed = true }); await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Inventory, Pressed = false }); await Frames(10);
        Save(await View(), "v5.7_03_inventory_no_focus.png");
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Inventory, Pressed = true }); await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.Inventory, Pressed = false }); await Frames(6);

        // ---- 04 power wheel: hover Volt + right-click -> right hand; hover Thrum + left-click -> left hand
        P.Caster.ResetSets();
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.PolarityRadial, Pressed = true }); await Frames(3);
        Input.ParseInputEvent(new InputEventMouseMotion { Relative = PolarityPicker.DirectionOf(Elements.WheelIndex(Polarity.Electrostatic)) * 120f }); await Frames(3);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.HandRight, Pressed = true }); await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.HandRight, Pressed = false }); await Frames(4);
        var w1 = await View();
        Input.ParseInputEvent(new InputEventMouseMotion { Relative = -P.Hud.Picker.Pointer + PolarityPicker.DirectionOf(Elements.WheelIndex(Polarity.Resonant)) * 120f }); await Frames(3);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.HandLeft, Pressed = true }); await Frames(2);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.HandLeft, Pressed = false }); await Frames(4);
        var w2 = await View();
        SaveSheet(new List<Image> { w1, w2 }, 2, "v5.7_04_power_wheel_click_assign.png");
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.PolarityRadial, Pressed = false }); await Frames(4);

        // ---- 05 Iron Maul (Oriid's answers): light R->L, light L->R (clicked within 1.0 s), heavy charging, heavy release
        var cb = P.Combat;
        var maul = System.Linq.Enumerable.FirstOrDefault(P.Inventory.Items, i => i.Item.Def.Id == Remiris.Items.ItemDatabase.IronMaul)?.Item;
        if (maul != null) P.Inventory.Equip(maul);
        if (P.Inventory.HandWith(Remiris.Items.ItemDatabase.IronMaul) is { } mslot) P.Inventory.TwoHand(mslot);
        P.Movement.Teleport(new Vector3(0f, 0.05f, -1.4f), 0f);
        await PhysFrames(40);
        P.Stamina.Refill();
        var mi = new List<Image>();
        async Task WaitP(CombatPhase ph) { for (int i = 0; i < 200 && cb.Phase != ph; i++) await PhysFrames(1); }
        Input.ActionPress(InputActions.HandLeft); await PhysFrames(1); Input.ActionRelease(InputActions.HandLeft);
        await WaitP(CombatPhase.Active); await PhysFrames(6);
        mi.Add(await View());
        await WaitP(CombatPhase.Recover); await PhysFrames(4);
        Input.ActionPress(InputActions.HandLeft); await PhysFrames(1); Input.ActionRelease(InputActions.HandLeft);
        for (int i = 0; i < 120 && !(cb.MaulComboStep == 1 && cb.Phase == CombatPhase.Active); i++) await PhysFrames(1);
        await PhysFrames(6);
        mi.Add(await View());
        await WaitP(CombatPhase.Idle); await WaitP(CombatPhase.Recover); await WaitP(CombatPhase.Idle);
        P.Stamina.Refill();
        foreach (var dn in new[] { "Dummies/DummyA", "Dummies/DummyB", "Dummies/DummyC" }) _main.GetNodeOrNull<Remiris.World.TrainingDummy>(dn)?.Health.Heal(1000f);
        Input.ActionPress(InputActions.HandRight); await PhysFrames(55);
        mi.Add(await View());
        Input.ActionRelease(InputActions.HandRight);
        await WaitP(CombatPhase.Active); await PhysFrames(9);
        mi.Add(await View());
        SaveSheet(mi, 2, "v5.7_05_iron_maul_combo_and_charge.png");
        await WaitP(CombatPhase.Idle);
        P.Inventory.LoadDebugKit();
        await V57FinalShots();
    }

    /// <summary>v5.7 final shots: rock aim arc, hotkey radial, prone, Defense HUD.</summary>
    async Task V57FinalShots()
    {
        var inv = P.Inventory;
        // ---- 06 rock trajectory: rocks in the right hand, hold RMB = arc preview + landing ring
        P.Movement.Teleport(new Vector3(0f, 0.05f, 24f), 0f); P.Cam.SetPitch(0.12f);
        await PhysFrames(20);
        P.GiveRocks(10);
        var rk = System.Linq.Enumerable.FirstOrDefault(inv.Items, i => i.Item.Def.Id == Remiris.Items.ItemDatabase.DebrisRock)?.Item;
        if (rk != null) inv.EquipTo(rk, Remiris.Inventory.EquipSlot.RightHand);
        await PhysFrames(4);
        Input.ActionPress(InputActions.HandRight); await PhysFrames(12);
        Save(await View(), "v5.7_06_rock_trajectory.png");
        Input.ActionPress(InputActions.Stealth); await PhysFrames(2); Input.ActionRelease(InputActions.Stealth);   // cancel (rock kept)
        Input.ActionRelease(InputActions.HandRight); await PhysFrames(4);
        // ---- 07 hotkey radial (hold Z / D-pad down)
        var fl = System.Linq.Enumerable.FirstOrDefault(inv.Items, i => i.Item.Def.Id == Remiris.Items.ItemDatabase.GuardFlechette)?.Item;
        var ml = System.Linq.Enumerable.FirstOrDefault(inv.Items, i => i.Item.Def.Id == Remiris.Items.ItemDatabase.IronMaul)?.Item;
        if (fl != null) P.AssignHotkey(1, fl);
        if (ml != null) P.AssignHotkey(2, ml);
        P.AssignHotkey(3, Polarity.Electrostatic); P.AssignHotkey(4, Polarity.Resonant);
        if (inv.RightHand != null) P.AssignHotkey(5, inv.RightHand);
        P.AssignHotkey(7, Polarity.Thermal);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.HotkeyRadial, Pressed = true }); await Frames(3);
        P.Hud.Hotkeys.Point(HotkeyRadial.DirectionOf(2)); await Frames(4);
        Save(await View(), "v5.7_07_hotkey_radial.png");
        P.Hud.Hotkeys.Point(Vector2.Zero);
        Input.ParseInputEvent(new InputEventAction { Action = InputActions.HotkeyRadial, Pressed = false }); await Frames(4);
        inv.LoadDebugKit(); P.Caster.ResetSets(); await PhysFrames(3);
        // ---- 08 crouch vs prone (tap C vs hold C)
        P.Movement.Teleport(new Vector3(0f, 0.05f, 24f), 0f); P.Cam.SetPitch(-0.2f); await PhysFrames(10);
        Input.ActionPress(InputActions.Duck); await PhysFrames(2); Input.ActionRelease(InputActions.Duck); await PhysFrames(15);
        var crouch = await View();
        Input.ActionPress(InputActions.Duck); await PhysFrames(2); Input.ActionRelease(InputActions.Duck); await PhysFrames(6);
        Input.ActionPress(InputActions.Duck); await PhysFrames(32); Input.ActionRelease(InputActions.Duck); await PhysFrames(15);
        var prone = await View();
        SaveSheet(new List<Image> { crouch, prone }, 2, "v5.7_08_crouch_vs_prone.png");
        P.ClearCrouch(); await PhysFrames(10);
        // ---- 09 Defense HUD: in combat (locked / pursued), hold LB / Ctrl 0.5 s = Defense, keep holding = guard
        P.Movement.Teleport(new Vector3(0f, 0.05f, -1.4f), 0f); P.Cam.SetPitch(0f); await PhysFrames(10);
        P.CombatOverride = () => true;
        Input.ActionPress(InputActions.Stealth); await PhysFrames(45);
        Save(await View(), "v5.7_09_defense_guard_hud.png");
        Input.ActionRelease(InputActions.Stealth); await PhysFrames(3);
        P.Combat.SetGuard(Guard.Offense); P.CombatOverride = null; await PhysFrames(25);
    }
}
