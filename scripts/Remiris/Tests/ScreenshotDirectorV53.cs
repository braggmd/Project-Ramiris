using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>v5.3 shots: the Festival run - festival beat, Thralls attack, lunge hit (pips), grab + escape prompt, game over,
/// checkpoint, exit success, child camera, top-down run map.</summary>
public partial class ScreenshotDirector
{
    EnemyAI ShotThrall(PrologueDirector pd, Vector3 at, string tag = "LoopSouth")
    {
        var b = pd.Thralls.First(x => x.Tag == tag);
        foreach (var x in pd.Thralls) x.Freeze_(x != b);
        P.Movement.Teleport(at, 0f);
        P.Cam.SetPitch(-0.12f);
        b.GlobalPosition = at + new Vector3(0, 0.05f, -2.4f); b.LinearVelocity = Vector3.Zero; b.Holding = false;
        b.Sense.Reset(); b.Sense.Awareness = 1f; b.Sense.LastKnown = at; b.Sense.HasLastKnown = true; b.Sense.SinceSeen = 0f;
        b.Enter(AiState.Chase);
        return b;
    }

    async Task WaitFor(System.Func<bool> c, int max) { for (int i = 0; i < max && !c(); i++) await PhysFrames(1); }

    async Task V53Shots()
    {
        _main.QueueFree();
        await Frames(2);
        _main = GD.Load<PackedScene>("res://scenes/lumen_ring_plaza.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        await Frames(30);
        P.HelpVisible = false;
        var pd = PrologueDirector.Instance;
        var arena = new Vector3(30f, 0.05f, 15f);

        // v5.3_07: adult vs child camera from the same spot (before the run)
        P.Movement.Teleport(pd.Checkpoints["Checkpoint_PlazaStart"] + Vector3.Up * 0.05f, Mathf.Atan2(1f, 0.4f));
        P.Cam.SetPitch(-0.05f);
        await PhysFrames(20);
        var adult = await View();

        // ---- v5.3_01 festival beat
        pd.Start();
        await PhysFrames(60);
        P.Cam.SetPitch(-0.05f);
        await PhysFrames(40);
        var childCam = await View();
        SaveSheet(new List<Image> { adult, childCam }, 2, "v5.3_07_child_camera_adult_vs_child.png");
        P.Movement.Teleport(new Vector3(-6f, 0.05f, 22f), Mathf.Atan2(0.25f, 1f));
        P.Cam.SetPitch(0.02f);
        await PhysFrames(6);
        var festFp = await View();
        var festSide = await SideImage(new Vector3(-16f, 9f, 30f), new Vector3(0, 1f, 4f), "FESTIVAL BEAT (graybox): lanterns + crowd markers", true, 60f);
        SaveSheet(new List<Image> { festFp, festSide }, 2, "v5.3_01_festival_beat.png");

        // ---- v5.3_02 Thralls burst out of the breach
        await WaitFor(() => pd.ThrallsEmerged, 400);
        await PhysFrames(45);
        P.Movement.Teleport(new Vector3(14f, 0.05f, 16f), Mathf.Atan2(0.4f, 1f));
        P.Cam.SetPitch(0.0f);
        await PhysFrames(4);
        var atkFp = await View();
        var atkSide = await SideImage(new Vector3(22f, 7f, 14f), new Vector3(6f, 0.5f, 2f), "THRALLS! out of the Cascade breach, the crowd scatters", true, 60f);
        SaveSheet(new List<Image> { atkFp, atkSide }, 2, "v5.3_02_beasts_attack.png");

        // ---- v5.3_03 lunge hit: pips 3 -> 2, red flash, knockback
        pd.SkipIntro();
        await WaitFor(() => !pd.InGrace, 200);
        await PhysFrames(100);   // let the RUN. HIDE. card clear
        GrabRules.ForceStun = false;
        var b = ShotThrall(pd, arena);
        int h0 = pd.HitsTaken;
        await WaitFor(() => b.State == AiState.Windup, 200);
        await PhysFrames(2);
        var tele = await SideImage(arena + new Vector3(4f, 2.2f, 0.5f), arena + new Vector3(0, 0.7f, -1.2f), "lunge telegraph (0.35 s, '!!')");
        await WaitFor(() => pd.HitsTaken > h0, 120);
        await PhysFrames(3);
        var hitFp = await View();
        SaveSheet(new List<Image> { hitFp, tele }, 2, "v5.3_03_lunge_hit_pips.png");
        b.Freeze_(true);
        await PhysFrames(100);

        // ---- v5.3_04 stunned -> grabbed -> escape prompt
        pd.DebugSetHits(3);
        await PhysFrames(5);
        var arena2 = arena + new Vector3(-6f, 0, 6f);
        // restart cleanly so "full hits" applies
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        GrabRules.ForceStun = true;
        b = ShotThrall(pd, arena2);
        await WaitFor(() => pd.Grabbed || pd.Failing, 400);
        await PhysFrames(10);
        var grabFp = await View();
        var grabSide = await SideImage(arena2 + new Vector3(3.5f, 2.0f, 2.0f), b.GlobalPosition + Vector3.Up * 0.6f + b.Forward * 0.5f, "GRABBED (stunned child): mash Space to break free");
        for (int i = 0; i < 3; i++) pd.SkillPress();
        await PhysFrames(2);
        var mashFp = await View();
        SaveSheet(new List<Image> { grabFp, grabSide, mashFp }, 3, "v5.3_04_grabbed_escape_prompt.png");
        for (int i = 0; i < 3; i++) pd.SkillPress();
        await PhysFrames(8);
        var freeFp = await View();
        Save(freeFp, "v5.3_05_broke_free.png");
        b.Freeze_(true);
        await PhysFrames(100);

        // ---- v5.3_06 game over (grabbed at 2 hits)
        b = ShotThrall(pd, arena);
        await WaitFor(() => pd.Failing, 500);
        await PhysFrames(8);
        var overFp = await View();
        Save(overFp, "v5.3_06_game_over.png");
        await WaitFor(() => !pd.Failing, 200);
        GrabRules.Reset();

        // ---- v5.3_08 checkpoint card + exit success
        var cp1 = pd.Checkpoints["Checkpoint_PrologueCP1"];
        foreach (var x in pd.Thralls) x.Freeze_(true);
        P.Movement.Teleport(cp1 + new Vector3(0, 0.05f, 3.5f), 0f);
        await PhysFrames(4);
        P.Movement.Teleport(cp1 + Vector3.Up * 0.05f, Mathf.Atan2(0.6f, 1f));
        await PhysFrames(10);
        var cpFp = await View();
        var exitApproach = pd.GoalPos + new Vector3(9f, 0.05f, 4f);
        var to = pd.GoalPos - exitApproach;
        P.Movement.Teleport(exitApproach, Mathf.Atan2(-to.X, -to.Z));
        await PhysFrames(6);
        var exitView = await View();
        P.Movement.Teleport(pd.GoalPos + Vector3.Up * 0.05f, Mathf.Atan2(-to.X, -to.Z));
        await PhysFrames(10);
        var doneFp = await View();
        SaveSheet(new List<Image> { cpFp, exitView, doneFp }, 3, "v5.3_08_checkpoint_exit_success.png");

        // ---- v5.3_09 top-down run map
        pd.Start(intro: false);
        await PhysFrames(240);
        var overlay = MapOverlay(pd);
        var gold = new StandardMaterial3D { AlbedoColor = new Color("#7CFFB0"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var exitDisc = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 2.4f, BottomRadius = 2.4f, Height = 0.05f }, MaterialOverride = gold };
        overlay.AddChild(exitDisc); exitDisc.GlobalPosition = pd.GoalPos + Vector3.Up * 3.5f;
        var top = await TopDown(Vector3.Zero, 120f, 52f, "v5.3 FESTIVAL RUN (shared, origin-neutral) - map overlay thickened for this shot\ngreen = hide spots  pink = Thrall loops  red = Thralls  tan = checkpoints\nmint = FESTIVAL EXIT (placeholder goal)  white = shared path via CP1 / CP2");
        overlay.QueueFree();
        Save(top, "v5.3_09_festival_run_topdown.png");
        pd.Stop();
        await PhysFrames(5);
    }
}
