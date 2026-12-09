using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Debugging;
using Remiris.Inventory;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Skills;
using Remiris.UI;
using Remiris.World;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    TrainingDummy Dummy(Vector3 at)
    {
        var d = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        _main.AddChild(d); d.GlobalPosition = at; return d;
    }

    async Task V6Shots()
    {
        var c = P.Caster; var inv = P.Inventory;
        DebugSettings.UnlimitedPowers = true;
        // ---- 01 7-slot power wheel
        await AimFrom(new Vector3(0f, 0.05f, 24f), new Vector3(0f, 1f, 14f));
        P.Hud.Picker.Open(Hand.Right); P.Hud.Picker.Point(PolarityPicker.DirectionOf(6)); await Frames(6);
        Save(await View(), "v6_01_power_wheel_7_slots_aqua.png");
        P.Hud.Picker.Close(); await Frames(3);

        // ---- 02 Aqua making mud on a yard dirt patch
        inv.Unequip(EquipSlot.LeftHand); inv.Unequip(EquipSlot.RightHand); await PhysFrames(2);
        c.SetHands(Polarity.Thermal, Polarity.Aqua);
        await AimFrom(new Vector3(-6f, 0.05f, 9.5f), new Vector3(-6f, 0f, 4f));
        for (int i = 0; i < 3; i++) { await Cast(20, Hand.Right); await PhysFrames(12); }
        var a = await View();
        var b = await SideImage(new Vector3(-9f, 4f, 9f), new Vector3(-6f, 0f, 4f), "Aqua on dirt = MUD (x0.925 speed)", false);
        SaveSheet(new List<Image> { a, b }, 2, "v6_02_aqua_makes_mud.png");

        // ---- 03 Steam Veil (Pyre + Aqua sync)
        var d1 = Dummy(new Vector3(0f, 0f, 14f));
        await AimFrom(new Vector3(0f, 0.05f, 22f), new Vector3(0f, 0.3f, 14f));
        c.SetHands(Polarity.Thermal, Polarity.Aqua);
        await PairCast(Hand.Left, 40, 4); await PhysFrames(25);
        a = await View();
        b = await SideImage(new Vector3(7f, 5f, 21f), new Vector3(0f, 0.5f, 14f), "SYNC: Steam Veil", false);
        SaveSheet(new List<Image> { a, b }, 2, "v6_03_steam_veil.png");
        await PhysFrames(60 * 8);

        // ---- 04 Black Ice (Hoarfrost + Aqua sync)
        c.SetHands(Polarity.Kinetic, Polarity.Aqua);
        await AimFrom(new Vector3(0f, 0.05f, 22f), new Vector3(0f, 0.1f, 14f));
        await PairCast(Hand.Left, 40, 4); await PhysFrames(25);
        a = await View();
        b = await SideImage(new Vector3(6f, 6f, 20f), new Vector3(0f, 0f, 14f), "SYNC: Black Ice", false);
        SaveSheet(new List<Image> { a, b }, 2, "v6_04_black_ice.png");
        d1.QueueFree();
        await PhysFrames(60 * 8);

        // ---- 05 skills page: reveal tiers + locked door + glow
        Remiris.Skills.Skills.Reset();
        var at = Remiris.Skills.Skills.Attrs;
        at.Base[Attr.Magical] = 31; at.Base[Attr.Physical] = 14; at.Base[Attr.Intelligence] = 22; at.Temporary[Attr.Physical] = 3;
        Remiris.Skills.Skills.Learn(Remiris.Skills.Skills.DualWield); Remiris.Skills.Skills.Of(Remiris.Skills.Skills.DualWield).Xp = Constants.SkillLevelXp[3];
        Remiris.Skills.Skills.Learn("ignite"); Remiris.Skills.Skills.Of("ignite").Xp = Constants.SkillLevelXp[6];
        Remiris.Skills.Skills.Learn("repel"); Remiris.Skills.Skills.Of("repel").Xp = Constants.SkillLevelXp[5];
        Remiris.Skills.Skills.SyncHooks();
        P.PauseUi.Open(); await Frames(3);
        P.PauseUi.SkillsButton.EmitSignal(BaseButton.SignalName.Pressed); await Frames(3);
        P.PauseUi.SkillsUi.Select("ignite"); await Frames(10);
        Save(await View(), "v6_05_skills_page_reveal_tiers_locked_door.png");
        P.PauseUi.SkillsUi.Close(); P.PauseUi.Close(); await Frames(4);
        Remiris.Skills.Skills.Reset();

        // ---- 06 DebugRoom
        var room = GD.Load<PackedScene>(DebugRoom.ScenePath).Instantiate<Node3D>();
        var rp = room.GetNodeOrNull("Player"); if (rp != null) { room.RemoveChild(rp); rp.Free(); }
        var holder = new Node3D(); _main.AddChild(holder); holder.Position = new Vector3(300f, 0f, 300f);
        holder.AddChild(room); await PhysFrames(5);
        var hub = room.FindChild("Checkpoint_DbgHub", true, false) as Node3D;
        var hubAt = hub?.GlobalPosition ?? holder.GlobalPosition;
        P.Movement.Teleport(hubAt + new Vector3(0f, 0.05f, 0f), 0f); await PhysFrames(10);
        a = await SideImage(holder.GlobalPosition + new Vector3(0f, 34f, 26f), holder.GlobalPosition, "DebugRoom 40 x 40 m (F2 > Debug Room)", true, 60f);
        b = await View();
        SaveSheet(new List<Image> { a, b }, 2, "v6_06_debug_room.png");
        P.Movement.Teleport(new Vector3(0f, 0.05f, 24f), 0f); await PhysFrames(5);
        holder.QueueFree(); await PhysFrames(3);

        // ---- 07 charge and cancel (Tight maul charge held, then RB / Ctrl tap)
        inv.LoadDebugKit(); c.ResetSets(); await PhysFrames(3);
        inv.TwoHand(EquipSlot.LeftHand); await PhysFrames(3);
        await AimFrom(new Vector3(0f, 0.05f, 24f), new Vector3(0f, 1f, 14f));
        Input.ActionPress(InputActions.HandRight); await PhysFrames(90);
        a = await View();
        Input.ActionPress(InputActions.Stealth); await PhysFrames(2); Input.ActionRelease(InputActions.Stealth); await PhysFrames(6);
        b = await View();
        Input.ActionRelease(InputActions.HandRight); await PhysFrames(10);
        SaveSheet(new List<Image> { a, b }, 2, "v6_07_charge_then_cancel.png");
        inv.LoadDebugKit(); await PhysFrames(3);

        // ---- 08 HUD prompts: locked on with two targets (switch), in combat (block), wheel pips
        var dl = Dummy(new Vector3(-2.5f, 0f, 17f)); var dr = Dummy(new Vector3(2.5f, 0f, 17f));
        await AimFrom(new Vector3(0f, 0.05f, 24f), new Vector3(-2.5f, 1f, 17f));
        Input.ActionPress(InputActions.LockOn); await PhysFrames(2); Input.ActionRelease(InputActions.LockOn); await PhysFrames(10);
        P.CombatOverride = () => true; await PhysFrames(5);
        a = await View();
        Input.ActionPress(InputActions.Stealth); await PhysFrames(30);
        b = await View();
        Input.ActionRelease(InputActions.Stealth); await PhysFrames(5);
        P.Hud.Picker.Open(Hand.Right); await Frames(5);
        var w = await View();
        P.Hud.Picker.Close(); P.CombatOverride = null; P.Lock.Release("shots");
        Input.ActionPress(InputActions.MoveLeft); Input.ActionPress(InputActions.Dodge); await PhysFrames(2); Input.ActionRelease(InputActions.Dodge); Input.ActionRelease(InputActions.MoveLeft); await PhysFrames(3);
        var dg = await View();
        SaveSheet(new List<Image> { a, b, w, dg }, 2, "v6_08_hud_prompts_pips_dodge_radial.png");
        dl.QueueFree(); dr.QueueFree();
        DebugSettings.UnlimitedPowers = false;
    }
}
