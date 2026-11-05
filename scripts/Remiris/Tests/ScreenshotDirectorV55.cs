using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>v5.5 shots: child body + crate climb, Easier difficulty HUD + noise ring, rock pickup / aim arc / impact with
/// Thralls investigating, spotted pull-back + red edges, breath meter during an inspection, the corpse blade + block
/// tutorial, a shattered gas lamp, sludge corruption, a Warden blocking a quick cast.</summary>
public partial class ScreenshotDirector
{
    async Task V55Shots()
    {
        _main.QueueFree();
        await Frames(2);
        _main = GD.Load<PackedScene>("res://scenes/lumen_ring_plaza.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        await Frames(30);
        P.HelpVisible = false;
        GameSettings.ResetDefaults();
        var pd = PrologueDirector.Instance;
        var lab = new Vector3(30f, 0.05f, -20f);

        // ---- v5.5_01 child body: kid on a 1 m crate (clamber), next to a 1.5 m wall it can't reach
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        foreach (var x in pd.AllEnemies) x.Freeze_(true);
        var crate = new StaticBody3D { Name = "ShotCrate" };
        crate.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.2f, 1f, 1.2f) } });
        crate.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.2f, 1f, 1.2f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#7A5A3A") } });
        _main.AddChild(crate); crate.GlobalPosition = lab + new Vector3(0, 0.45f, -3f);
        var wall = new StaticBody3D { Name = "ShotWall15" };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.6f, 1.5f, 1.2f) } });
        wall.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1.6f, 1.5f, 1.2f) }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#6A6A72") } });
        _main.AddChild(wall); wall.GlobalPosition = lab + new Vector3(2.2f, 0.7f, -3f);
        await PhysFrames(3);
        P.Movement.Teleport(lab + new Vector3(0f, 0f, -1.55f), 0f);
        await PhysFrames(10);
        Input.ActionPress(InputActions.MoveForward); await PhysFrames(2);
        Input.ActionPress(InputActions.Jump); await PhysFrames(2); Input.ActionRelease(InputActions.Jump);
        await WaitFor(() => P.Movement.State == Remiris.Shared.MoveState.Mantle, 60);
        await PhysFrames(12);
        var climbMid = await SideImage(lab + new Vector3(3.2f, 1.6f, 0.2f), lab + new Vector3(0.6f, 0.8f, -3f), "child (0.66 scale): simple 0.5 s climb-up onto a 1.0 m crate", true, 55f);
        await WaitFor(() => P.Movement.State != Remiris.Shared.MoveState.Mantle, 60);
        Input.ActionRelease(InputActions.MoveForward);
        await PhysFrames(20);
        var onTop = await SideImage(lab + new Vector3(3.6f, 1.8f, 0.6f), lab + new Vector3(1f, 0.9f, -3f), "on the crate; the 1.5 m wall (right) is out of a child's reach", true, 55f);
        SaveSheet(new List<Image> { climbMid, onTop }, 2, "v5.5_01_child_body_crate_climb.png");
        crate.QueueFree(); wall.QueueFree();
        pd.Stop(); await PhysFrames(3);

        // ---- v5.5_02 Easier difficulty: 4 pips, EASIER tag, the noise ring around the running kid
        GameSettings.SetIndex("difficulty", 1, false);
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        foreach (var x in pd.AllEnemies) x.Freeze_(true);
        P.Movement.Teleport(lab, 0f); P.Cam.SetPitch(-0.25f);
        Input.ActionPress(InputActions.MoveForward); Input.ActionPress(InputActions.Sprint);
        await PhysFrames(25);
        var easyFp = await View();
        var ringSide = await SideImage(P.GlobalPosition + new Vector3(6f, 7f, 6f), P.GlobalPosition, "Easier: noise ring = how far the kid is heard (running 8 m)", true, 60f);
        Input.ActionRelease(InputActions.MoveForward); Input.ActionRelease(InputActions.Sprint);
        SaveSheet(new List<Image> { easyFp, ringSide }, 2, "v5.5_02_easier_difficulty_noise_ring.png");
        pd.Stop(); GameSettings.ResetDefaults(); await PhysFrames(3);

        // ---- v5.5_03 rock pickup prompt + 04 aim arc + 05 impact: Thralls go and look round
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        foreach (var x in pd.AllEnemies) x.Freeze_(true);
        var rock = RockPickup.All.FirstOrDefault();
        if (rock != null)
        {
            var toR = rock.GlobalPosition + new Vector3(0f, 0f, 1.1f);
            P.Movement.Teleport(toR, 0f); P.Cam.SetPitch(-0.55f);
            await PhysFrames(10);
            Save(await View(), "v5.5_03_rock_pickup_prompt.png");
        }
        P.Movement.Teleport(lab, 0f); P.Cam.SetPitch(0.12f);
        await PhysFrames(5);
        P.DebugUi.GiveRocks();
        var imp = lab + new Vector3(0f, 0f, -12f);
        var lookers = new List<EnemyAI>();
        foreach (var (id, off) in new[] { ("thrall", new Vector3(-7f, 0, -4f)), ("thrall_warden", new Vector3(7f, 0, -3f)), ("thrall_pack", new Vector3(0f, 0, -9f)) })
        {
            var e = EnemyAI.Spawn(_main, id, imp + off, 0f); e.Target = null; lookers.Add(e);
        }
        await PhysFrames(5);
        Input.ActionPress(InputActions.Throw);
        await PhysFrames(25);
        var arcFp = await View();
        var arcSide = await SideImage(lab + new Vector3(5f, 3.5f, 2f), lab + new Vector3(0, 0.5f, -6f), "hold X / RT: arc preview + landing ring", false, 60f);
        SaveSheet(new List<Image> { arcFp, arcSide }, 2, "v5.5_04_rock_aim_arc.png");
        Input.ActionRelease(InputActions.Throw);
        await WaitFor(() => WorldNoise.Last is { } ln && ln.Kind == "rock", 120);
        await PhysFrames(70);
        var land = WorldNoise.Last?.At ?? imp;
        Save(await SideImage(land + new Vector3(7f, 5f, 7f), land + Vector3.Up * 0.5f, "rock impact = 10 m noise: Thralls go to the point and look round 4 s"), "v5.5_05_rock_impact_thralls_investigate.png");
        foreach (var e in lookers) e.QueueFree();
        pd.Stop(); await PhysFrames(3);

        // ---- v5.5_06 spotted: sting + camera pull-back; red edges at 1 hit left
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        pd.DebugSetHits(1);
        var arena = new Vector3(30f, 0.05f, 15f);
        var sb = pd.Thralls.First(x => x.Tag == "LoopSouth");
        foreach (var x in pd.AllEnemies) x.Freeze_(x != sb);
        P.Movement.Teleport(arena, 0f); P.Cam.SetPitch(-0.12f);
        await PhysFrames(4);
        sb.GlobalPosition = arena + new Vector3(0.8f, 0.05f, -9f); sb.LinearVelocity = Vector3.Zero; sb.Holding = false;
        sb.Sense.Reset(); sb.Sense.Awareness = 1f; sb.Sense.LastKnown = arena; sb.Sense.HasLastKnown = true; sb.Sense.SinceSeen = 0f;
        sb.Enter(AiState.Chase);
        await WaitFor(() => P.Cam.PullingBack, 60);
        await PhysFrames(20);
        Save(await View(), "v5.5_06_spotted_pullback_red_edges.png");
        pd.Stop(); await PhysFrames(3);

        // ---- v5.5_07 hidden in the fountain, holding breath while a Thrall inspects
        StealthTuning.ForceInspect = true;
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        var fount = HideSpot.All.First(h => h.Kind == "fountain");
        var ib = pd.Thralls.First(x => x.Kind == EnemyAI.ThrallKind.Basic);
        foreach (var x in pd.AllEnemies) x.Freeze_(x != ib);
        P.Movement.Teleport(fount.GlobalPosition + Vector3.Up * 0.05f, 0f);
        await PhysFrames(5);
        P.DebugCrouch(true); await PhysFrames(8);
        ib.GlobalPosition = fount.GlobalPosition + new Vector3(7f, 0.05f, 0f); ib.LinearVelocity = Vector3.Zero; ib.Sense.Reset(); ib.Target = P; ib.Enter(AiState.Patrol);
        await PhysFrames(5);
        WorldNoise.Emit(GetTree(), fount.GlobalPosition + new Vector3(1.2f, 0, 0), StealthTuning.RockNoiseRadius, "rock");
        await WaitFor(() => ib.InspectLooking, 400);
        await PhysFrames(35);
        var breathFp = await View();
        var breathSide = await SideImage(fount.GlobalPosition + new Vector3(4f, 3f, 4f), fount.GlobalPosition + Vector3.Up * 0.6f, "v5.5.1: a noise-only Thrall checks the hide spot - it never finds a kid it didn't see hide", true, 60f);
        SaveSheet(new List<Image> { breathFp, breathSide }, 2, "v5.5.1_07_noise_check_kid_safe.png");
        Input.ActionRelease(InputActions.Stealth); P.DebugCrouch(false);
        StealthTuning.ForceInspect = null;
        pd.Stop(); await PhysFrames(3);

        // ---- v5.5_08 corpse blade + block tutorial
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        foreach (var x in pd.AllEnemies) x.Freeze_(true);
        var corpse = pd.Corpse;
        if (corpse != null)
        {
            var near = corpse.GlobalPosition + (corpse.BladePos - corpse.GlobalPosition) with { Y = 0 } + new Vector3(0.6f, 0.05f, 0.6f);
            P.Movement.Teleport(near, Mathf.Atan2(near.X - corpse.GlobalPosition.X, near.Z - corpse.GlobalPosition.Z));
            P.Cam.SetPitch(-0.5f);
            await PhysFrames(10);
            var corpseFp = await View();
            var corpseSide = await SideImage(corpse.GlobalPosition + new Vector3(2.5f, 2.2f, 2.5f), corpse.GlobalPosition + Vector3.Up * 0.3f, "the fallen King's Guard and its knight's sword, before CP1", true, 55f);
            SaveSheet(new List<Image> { corpseFp, corpseSide }, 2, "v5.5.1_08_knights_sword_pickup.png");
            Input.ActionPress(InputActions.Use); await PhysFrames(2); Input.ActionRelease(InputActions.Use);
            await PhysFrames(3);
            Input.ActionPress(InputActions.ChildAttack); await PhysFrames(2); Input.ActionRelease(InputActions.ChildAttack);
            await PhysFrames(30);
            Input.ActionPress(InputActions.Block);
            await WaitFor(() => pd.TutorialThrall != null, 120);
            await PhysFrames(50);
            var tw = pd.TutorialThrall;
            if (tw != null) await WaitFor(() => tw.State == AiState.Windup || pd.Blocks > 0 || Flat(tw.GlobalPosition - P.GlobalPosition).Length() < 2.2f, 300);
            await PhysFrames(4);
            var blockFp = await View();
            var blockSide = await SideImage(P.GlobalPosition + new Vector3(3.5f, 2.2f, 1.5f), P.GlobalPosition + Vector3.Up * 0.6f - P.GlobalBasis.Z * 1.2f, "block tutorial: a lone Warden lunges - hold RMB / LT", true, 58f);
            SaveSheet(new List<Image> { blockFp, blockSide }, 2, "v5.5_09_blade_block_tutorial.png");
            Input.ActionRelease(InputActions.Block);
            // ---- v5.5.1 parry (stuns) -> counter-kill
            if (tw != null && IsInstanceValid(tw))
            {
                var f = -P.GlobalBasis.Z; f.Y = 0f; f = f.Normalized();
                await PhysFrames(10);
                tw.GlobalPosition = P.GlobalPosition + f * 1.4f + Vector3.Up * 0.05f; tw.LinearVelocity = Vector3.Zero;
                Input.ActionPress(InputActions.Block); await PhysFrames(3);
                pd.DebugLunge(tw);
                await PhysFrames(6);
                Input.ActionRelease(InputActions.Block);
                var parryFp = await View();
                tw.GlobalPosition = P.GlobalPosition + f * 1.2f + Vector3.Up * 0.05f; tw.LinearVelocity = Vector3.Zero;
                Input.ActionPress(InputActions.ChildAttack); await PhysFrames(2); Input.ActionRelease(InputActions.ChildAttack);
                await PhysFrames(24);
                var counterFp = await View();
                SaveSheet(new List<Image> { parryFp, counterFp }, 2, "v5.5.1_09_parry_stun_counter_kill.png");
            }
        }
        pd.Stop(); await PhysFrames(3);

        // ---- v5.5_10 a gas lamp shattered by a rock (light off)
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        var lamp = BreakableLamp.All.FirstOrDefault(l => l.Light != null);
        if (lamp != null)
        {
            var lp = lamp.GlobalPosition;
            var before = await SideImage(lp + new Vector3(4f, -1.5f, 4f), lp + Vector3.Down * 1.5f, "gas lamp lit", true, 60f);
            lamp.Shatter(GetTree());
            await PhysFrames(10);
            var after = await SideImage(lp + new Vector3(4f, -1.5f, 4f), lp + Vector3.Down * 1.5f, "hit by a rock: glass shatters, light off, a 10 m noise that draws Thralls (v5.5.1)", true, 60f);
            SaveSheet(new List<Image> { before, after }, 2, "v5.5.1_10_gas_lamp_shattered_10m_noise.png");
        }
        // ---- v5.5_11 sludge corruption after a grab (violet burn, slight slow)
        foreach (var x in pd.AllEnemies) x.Freeze_(true);
        P.Movement.Teleport(arena, 0f);
        await PhysFrames(5);
        P.Corrupt(StealthTuning.CorruptedTime);
        await PhysFrames(8);
        var cor1 = await SideImage(arena + new Vector3(2.2f, 1.4f, 2.2f), arena + Vector3.Up * 0.6f, "Corrupted 3 s after a Thrall grab: violet sludge burn, 80 % speed (no hit, no DoT in the Prologue)", true, 50f);
        Save(cor1, "v5.5.1_11_sludge_corruption_80pct.png");
        pd.Stop(); await PhysFrames(3);

        // ---- v5.5_12 Warden in Defense negates a quick cast (block flash)
        {
            var at = new Vector3(2f, 0.05f, -31f);
            P.Movement.Teleport(at + new Vector3(0, 0, 10f), 0f);
            var w = EnemyAI.Spawn(_main, "thrall_warden", at, 0f);
            w.Blind = true; w.Freeze_(true);
            await PhysFrames(4);
            w.DebugSetStance(EnemyAI.WardenStance.Defense);
            Remiris.Field.PolarityCaster.DebugSpellCharge(0.2f); w.Health.Damage(20f); Remiris.Field.PolarityCaster.DebugSpellCharge(null);
            w.DebugHoldBlockFlash(3f);
            await PhysFrames(2);
            Save(await SideImage(at + new Vector3(0f, 1.8f, 4.5f), at + Vector3.Up * 0.9f, "Warden in DEFENSE: a quick cast (< 50 % charge) is negated - block flash", true, 55f), "v5.5_12_warden_spell_block.png");
            w.QueueFree();
        }
        await PhysFrames(3);

        // ---- v5.5_13 grab escape second chance (Oriid): first check missed (-1 hit), the LAST CHANCE check is open
        {
            pd.Start(intro: false);
            await WaitFor(() => !pd.InGrace, 200);
            foreach (var x in pd.AllEnemies) x.Freeze_(true);
            P.Movement.Teleport(arena, 0f);
            await PhysFrames(5);
            var gt = EnemyAI.Spawn(_main, "thrall", arena + new Vector3(0f, 0f, -1.5f), 0f);
            gt.Freeze_(true);
            await PhysFrames(3);
            GrabRules.ForceStun = true; GrabRules.ForceZoneStart = 200f;
            pd.DebugSetHits(StealthTuning.ChildMaxHits);
            pd.DebugAttack(gt, ThrallAttack.Lunge); await PhysFrames(2);
            pd.DebugAttack(gt, ThrallAttack.Grab); await PhysFrames(2);
            await WaitFor(() => pd.SkillT > GrabRules.SkillReady + 0.02f, 60);
            pd.SkillPress();   // early = the first check is missed
            await WaitFor(() => pd.NeedleDeg > 120f, 120);
            Save(await View(), "v5.5_13_grab_second_chance_check.png");
            GrabRules.Reset();
            gt.QueueFree();
            pd.Stop(); await PhysFrames(3);
        }
    }

    static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
}
