using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v5.6 shots: title, difficulty pick, Settings (Controls mock v1.1), Pause + save slots, the Calm Festival (wide,
/// a walk-up chat), the attack crowd, HUD kit v3.2 prompts by device, the skill ring key layer, lamp-sheet lights.</summary>
public partial class ScreenshotDirector
{
    async Task V56Shots()
    {
        SaveSystem.Dir = "user://shot_saves"; SaveSystem.DeleteAll();
        // ---- 01 title, 02 difficulty
        _main.Visible = false; P.Hud.Visible = false;
        TitleScreen.DryRun = true;
        var title = GD.Load<PackedScene>("res://scenes/title.tscn").Instantiate<TitleScreen>();
        var layer = new CanvasLayer { Layer = 50 }; AddChild(layer); layer.AddChild(title);
        await Frames(20);
        Save(await View(), "v5.6_01_title_dawn_of_romance.png");
        title.NewGame.EmitSignal(BaseButton.SignalName.Pressed); await Frames(10);
        Save(await View(), "v5.6_02_difficulty_pick.png");
        layer.QueueFree(); TitleScreen.DryRun = false; PrologueDirector.PendingStart = false;
        await Frames(3);

        _main.QueueFree(); await Frames(2);
        _main = GD.Load<PackedScene>("res://scenes/lumen_ring_plaza.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        await Frames(30);
        P.HelpVisible = false;
        GameSettings.ResetDefaults();
        StealthTuning.Mode = Difficulty.Harsh;
        var pd = PrologueDirector.Instance;

        // ---- 03 Festival wide + 04 walk-up chat with Brin Calder
        StoryFlags.Clear();
        pd.Start(intro: false, festival: true);
        await PhysFrames(240);
        var wide = await SideImage(new Vector3(-14f, 15f, -24f), new Vector3(2f, 0f, 4f), null, true, 62f);
        var wide2 = await SideImage(new Vector3(20f, 9f, 18f), new Vector3(4f, 0.5f, 6f), null, true, 60f);
        SaveSheet(new List<Image> { wide, wide2 }, 2, "v5.6_03_calm_festival_crowd_stalls.png");
        var brin = pd.StopNpcs["brin"];
        P.Movement.Teleport(brin.GlobalPosition + new Vector3(-0.4f, 0.05f, -2.0f), 0f);
        P.Cam.SetPitch(-0.12f);
        await PhysFrames(4);
        var toB = brin.GlobalPosition - P.GlobalPosition; P.Rotation = new Vector3(0, Mathf.Atan2(-toB.X, -toB.Z), 0);
        await PhysFrames(20);
        var prompt = await View();
        pd.StartChat("brin"); pd.AdvanceChat();
        await PhysFrames(10);
        var chat = await View();
        SaveSheet(new List<Image> { prompt, chat }, 2, "v5.6_04_walkup_chat_brin_calder.png");
        pd.Stop(); await PhysFrames(3);

        // ---- 05 the lamps flicker, 06 attack crowd
        pd.Start(intro: false, festival: true); await PhysFrames(10);
        pd.BeginAttack("dais"); await PhysFrames(40);
        var flick = await SideImage(new Vector3(0f, 9f, -20f), new Vector3(0f, 0f, 4f), "the lamps gutter - the chatter dies", true, 62f);
        Save(flick, "v5.6_05_attack_leadin_lamps_flicker.png");
        await WaitFor(() => pd.Phase == RunPhase.Cutscene, 300);
        await PhysFrames(10);
        pd.SkipIntro();
        await PhysFrames(200);
        var crowdA = await SideImage(new Vector3(-22f, 14f, 2f), new Vector3(0f, 0f, 2f), "guards vs Hulks + Wardens; civilians flee", true, 62f);
        await PhysFrames(160);
        var crowdB = await SideImage(new Vector3(18f, 12f, -16f), new Vector3(0f, 0f, 2f), null, true, 62f);
        SaveSheet(new List<Image> { crowdA, crowdB }, 2, "v5.6_06_attack_crowd_guards_hulks_wardens.png");
        pd.Stop(); await PhysFrames(3);

        // ---- 07 HUD kit v3.2 prompts by device (kb / xbox / ps) at a rock, 08 skill ring key layer
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        foreach (var x in pd.AllEnemies) x.Freeze_(true);
        var rock = RockPickup.All.FirstOrDefault();
        var imgs = new List<Image>();
        if (rock != null)
        {
            P.Movement.Teleport(rock.GlobalPosition + new Vector3(0f, 0.05f, 1.1f), 0f); P.Cam.SetPitch(-0.5f);
            await PhysFrames(12);
            foreach (var k in new[] { InputDevice.Kind.Keyboard, InputDevice.Kind.Xbox, InputDevice.Kind.PlayStation })
            { InputDevice.Force = k; await Frames(4); imgs.Add(await View()); }
        }
        InputDevice.Force = null;
        if (imgs.Count > 0) SaveSheet(imgs, 3, "v5.6_07_hud_v3_2_prompts_kb_xbox_ps.png");
        GrabRules.ForceZoneStart = 200f;
        var g = EnemyAI.Spawn(_main, "thrall_pack", P.GlobalPosition + (-P.GlobalBasis.Z with { Y = 0 }).Normalized() * 1.1f + Vector3.Up * 0.05f, 0f);
        g.Freeze_(true); await PhysFrames(3);
        pd.DebugSetHits(StealthTuning.ChildMaxHits);
        pd.DebugAttack(g, ThrallAttack.BiteHold);
        var ring = new List<Image>();
        Input.ActionPress(InputActions.Embodied);   // held from before the grab: the ring dims its key until released
        foreach (var k in new[] { InputDevice.Kind.Keyboard, InputDevice.Kind.Xbox, InputDevice.Kind.PlayStation })
        { InputDevice.Force = k; await PhysFrames(k == InputDevice.Kind.Keyboard ? 40 : 8); ring.Add(await View()); }
        Input.ActionRelease(InputActions.Embodied);
        InputDevice.Force = null;
        SaveSheet(ring, 3, "v5.6_08_skill_ring_key_layer_F_LB_L1.png");
        GrabRules.Reset(); g.QueueFree(); pd.Stop(); await PhysFrames(3);

        // ---- 09 Settings Controls (mock v1.1), 10 Pause + 11 save slots
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        foreach (var x in pd.AllEnemies) x.Freeze_(true);
        P.SettingsUi.Open(); await Frames(6);
        var ctl = await View();
        P.SettingsUi.ShowTab(1); await Frames(3);
        var cam = await View();
        SaveSheet(new List<Image> { ctl, cam }, 2, "v5.6_09_settings_controls_camera.png");
        P.SettingsUi.Close(); await Frames(3);
        StoryFlags.Set("fest.brin");
        SaveSystem.SaveManual(pd, "slot1"); pd.AutoSaveNow();
        P.PauseUi.Open(); await Frames(6);
        var pause = await View();
        P.PauseUi.Slots.Open(SaveSlotsScreen.Mode.Save); await Frames(6);
        var slots = await View();
        SaveSheet(new List<Image> { pause, slots }, 2, "v5.6_10_pause_save_slots.png");
        P.PauseUi.Slots.Close(); P.PauseUi.Close(); await Frames(3);
        pd.Stop(); await PhysFrames(3);

        // ---- 11 lamp-sheet lights: luminous + gas lamps, shadow pools
        var l1 = await SideImage(new Vector3(-16f, 6f, -18f), new Vector3(-6f, 0f, -6f), "luminous + gas lamps, shadow pools at the hide spots", true, 62f);
        var l2 = await SideImage(new Vector3(16f, 5f, 16f), new Vector3(8f, 0f, 8f), null, true, 62f);
        SaveSheet(new List<Image> { l1, l2 }, 2, "v5.6_11_lights_luminous_gas_shadow_pools.png");
        SaveSystem.DeleteAll();
    }
}
