using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Inventory;
using Remiris.Shared;
using Remiris.UI;

namespace Remiris.Tests;

public partial class ScreenshotDirector
{
    StaticBody3D Box621(string name, Vector3 center, Vector3 size)
    {
        var b = new StaticBody3D { Name = name };
        b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.42f, 0.45f, 0.5f) } });
        _main.AddChild(b); b.GlobalPosition = center; return b;
    }

    async Task V621Shots()
    {
        // ---- 01 Test Grounds on the title and pause menus
        TitleScreen.DryRun = true;
        var title = GD.Load<PackedScene>(SceneSwitcher.TitlePath).Instantiate<TitleScreen>();
        AddChild(title); await Frames(8);
        title.TestGrounds?.GrabFocus(); await Frames(4);
        var t1 = await View();
        title.QueueFree(); TitleScreen.DryRun = false; await Frames(4);
        P.PauseUi.Open(); await Frames(4); P.PauseUi.TestGrounds?.GrabFocus(); await Frames(4);
        var t2 = await View();
        P.PauseUi.Close(); GetTree().Paused = false; await Frames(4);
        SaveSheet(new List<Image> { t1, t2 }, 2, "v6.2.1_01_test_grounds_title_and_pause.png");

        // ---- 02 Volt + Dawnlight syncs: held Volt light (Chain lightning) and heavy (Lightning Strike + chain)
        var c = P.Caster; var inv = P.Inventory;
        DebugSettings.UnlimitedPowers = true;
        inv.Unequip(EquipSlot.LeftHand); inv.Unequip(EquipSlot.RightHand); await PhysFrames(2);
        var sync = new List<Image>();
        foreach (int hold in new[] { 30, 75 })
        {
            var ds = new List<Remiris.World.TrainingDummy>();
            foreach (float x in new[] { 0f, 1.6f, -1.6f, 3.2f })
            {
                var d = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<Remiris.World.TrainingDummy>();
                _main.AddChild(d); d.GlobalPosition = new Vector3(x, 0f, 17f); ds.Add(d);
            }
            c.SetHands(Polarity.Luminous, Polarity.Electrostatic);   // L Dawnlight, R Volt
            await AimFrom(new Vector3(0f, 0.05f, 24f), new Vector3(0f, 1f, 17f));
            Input.ActionPress(InputActions.HandLeft); Input.ActionPress(InputActions.HandRight); await PhysFrames(hold);
            Input.ActionRelease(InputActions.HandLeft); await PhysFrames(3);   // held Volt fires
            sync.Add(await View());
            Input.ActionRelease(InputActions.HandRight); await PhysFrames(150);
            foreach (var d in ds) d.QueueFree();
            await PhysFrames(4);
        }
        SaveSheet(sync, 2, "v6.2.1_02_volt_dawnlight_chain_lightning_and_lightning_strike_heavy.png");
        DebugSettings.UnlimitedPowers = false; inv.LoadDebugKit(); c.ResetSets();

        // ---- 03 head-on wall stick + hold-jump run-up onto a 6 m wall
        var wall = Box621("V621Wall6m", new Vector3(-62f, 3f, 14f), new Vector3(3f, 6f, 2f));
        await PhysFrames(4);
        P.Movement.Teleport(new Vector3(-62f, 0.05f, 21f), 0f); await PhysFrames(15);
        P.Cam.SetPitch(0.35f);
        Input.ActionPress(InputActions.MoveForward);
        var wr = new List<Image>(); bool jumped = false; bool shotStick = false, shotMid = false, shotTop = false;
        for (int i = 0; i < 300 && !shotTop; i++)
        {
            await PhysFrames(1);
            var m = P.Movement;
            if (!jumped && P.GlobalPosition.Z <= 18.2f) { jumped = true; Input.ActionPress(InputActions.Jump); }
            if (!shotStick && m.State == MoveState.WallStick) { shotStick = true; wr.Add(await View()); }
            if (!shotMid && m.IsStickRunningUp && P.GlobalPosition.Y > 2.5f) { shotMid = true; wr.Add(await View()); }
            if (shotMid && !shotTop && m.State == MoveState.Grounded && P.GlobalPosition.Y > 5.5f) { Input.ActionRelease(InputActions.MoveForward); P.Cam.SetPitch(-0.3f); await PhysFrames(6); shotTop = true; wr.Add(await View()); }
        }
        Input.ActionRelease(InputActions.Jump); Input.ActionRelease(InputActions.MoveForward);
        P.Cam.SetPitch(0f);
        GD.Print($"V621 wall shots: stick={shotStick} mid={shotMid} top={shotTop}");
        if (wr.Count > 0) SaveSheet(wr, wr.Count, "v6.2.1_03_wall_stick_runup_6m_mantle.png");
        wall.QueueFree();
    }
}
