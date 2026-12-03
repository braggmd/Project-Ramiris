using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.Tests;

/// <summary>v5.4 shots: the city-centre cutscene, Thralls of the Unknown (upright / all fours) + a cult handler, the
/// skill check, broke free (Thrall stunned), a handler alerting its group, the fatal grab game over, the main path map.</summary>
public partial class ScreenshotDirector
{
    async Task V54Shots()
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

        // ---- v5.4_01..03 cutscene (Oriid's opening beats)
        pd.Start();
        await WaitFor(() => pd.CutsceneT > 2.4f, 400);
        var s1 = await View();
        Save(s1, "v5.4_01_cutscene_child_hiding.png");
        await WaitFor(() => pd.CutsceneT > 6.15f, 600);
        var s2 = await View();
        await WaitFor(() => pd.CutsceneT > 12.6f, 600);
        var s3 = await View();
        SaveSheet(new List<Image> { s2, s3 }, 2, "v5.4_02_cutscene_cassius_kills_guards_thorne_overheard.png");
        await WaitFor(() => pd.CutsceneT > 14.6f, 600);
        var c1 = await View();
        await WaitFor(() => pd.CutsceneT > 17.62f, 600);
        var c2 = await View();
        await WaitFor(() => pd.CutsceneT > 22.6f, 600);
        var c3 = await View();
        SaveSheet(new List<Image> { c1, c2, c3 }, 3, "v5.4_03_cutscene_sterling_duel_warning.png");
        await WaitFor(() => pd.CutsceneT > 23.75f, 600);
        var d1 = await View();
        await WaitFor(() => pd.CutsceneT > 28.6f, 600);
        var d2 = await View();
        await WaitFor(() => pd.CutsceneT > 31.0f, 600);
        var d3 = await View();
        SaveSheet(new List<Image> { d1, d2, d3 }, 3, "v5.4_03b_cutscene_teleport_breach_run.png");
        await WaitFor(() => pd.Phase == RunPhase.Flee, 400);
        await PhysFrames(10);
        var fleeFp = await View();
        Save(fleeFp, "v5.4_04_flee_start_hud.png");
        pd.Stop();
        await PhysFrames(4);

        // ---- v5.4_05 Thrall poses + types + a cult handler (line-up)
        var lineup = new Vector3(2f, 0.05f, -31f);   // open floor north of the dais
        P.Movement.Teleport(lineup + new Vector3(0, 0, 14f), 0f);
        var ids = new[] { "thrall", "thrall", "thrall_warden", "thrall_pack", "thrall_hulk", "handler" };
        var row = new List<EnemyAI>();
        for (int i = 0; i < ids.Length; i++)
        {
            var e = EnemyAI.Spawn(_main, ids[i], lineup + new Vector3(-6.0f + i * 2.4f, 0, 0), 0f);
            e.Blind = true; e.Freeze_(true); e.Rotation = new Vector3(0, Mathf.Pi * 0.5f, 0);
            row.Add(e);
        }
        row[1].ForceAllFours = true;
        await PhysFrames(10);
        var poseFront = await SideImage(lineup + new Vector3(0f, 1.9f, 8.5f), lineup + new Vector3(0f, 0.8f, 0), "Thrall upright | on all fours | Warden (spear) | Pack Hunter | Hulk (boar, tusks) | cult handler", true, 62f);
        foreach (var e in row.Skip(2).Where(e => e.Def.IsThrall)) e.ForceAllFours = true;
        await PhysFrames(4);
        var poseSide = await SideImage(lineup + new Vector3(-1.5f, 2.2f, 6.5f), lineup + new Vector3(1.5f, 0.6f, 0), "charging: Warden levels the spear, Pack Hunter, Hulk", true, 62f);
        SaveSheet(new List<Image> { poseFront, poseSide }, 2, "v5.4_05_thrall_types_poses_handler.png");
        foreach (var e in row) e.QueueFree();
        await PhysFrames(3);

        // ---- v5.4_06 skill check, v5.4_07 broke free (Thrall stunned 3 s)
        PrologueDirector.SpawnPathGroups = false;
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        await PhysFrames(100);
        GrabRules.ForceStun = true; GrabRules.ForceZoneStart = 200f;
        var b = ShotThrall(pd, arena);
        await WaitFor(() => pd.Grabbed || pd.Failing, 400);
        await WaitFor(() => pd.NeedleDeg > 120f, 120);
        var skillFp = await View();
        Engine.TimeScale = 0.0001;   // hold the needle still for the side shot
        var skillSide = await SideImage(arena + new Vector3(3.5f, 2.0f, 2.0f), b.GlobalPosition + Vector3.Up * 0.6f + b.Forward * 0.5f, "GRABBED at full health: skill check (press F in the zone)");
        SaveSheet(new List<Image> { skillFp, skillSide }, 2, "v5.4_06_skill_check.png");
        Engine.TimeScale = 1.0;
        await WaitFor(() => pd.NeedleInZone && pd.NeedleDeg > pd.SkillZoneStart + 10f, 120);
        pd.SkillPress();
        await PhysFrames(30);
        var freeFp = await View();
        var freeSide = await SideImage(b.GlobalPosition + new Vector3(3.0f, 2.2f, 3.0f), b.GlobalPosition + Vector3.Up * 0.6f, "BROKE FREE: -1 hit, the Thrall is stunned 3 s");
        SaveSheet(new List<Image> { freeFp, freeSide }, 2, "v5.4_07_broke_free_thrall_stunned.png");
        b.Freeze_(true);
        await PhysFrames(100);

        // ---- v5.4_08 fatal grab (damaged) -> capture hook -> game over
        pd.DebugSetHits(2);
        b = ShotThrall(pd, arena);
        await WaitFor(() => pd.Failing, 500);
        await PhysFrames(8);
        Save(await View(), "v5.4_08_fatal_grab_game_over.png");
        await WaitFor(() => !pd.Failing, 200);
        GrabRules.Reset();
        pd.Stop();
        PrologueDirector.SpawnPathGroups = true;
        await PhysFrames(4);

        // ---- v5.4_09 a handler spots the kid and alerts its Thralls
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        var mh = pd.Handlers.First(h => h.Group == "GroupMarket");
        var mates = pd.Thralls.Where(x => x.Group == mh.Group).ToList();
        foreach (var x in pd.AllEnemies) x.Freeze_(!(x == mh || mates.Contains(x)));
        var spot = new Vector3(-31.5f, 0.05f, -1.5f);   // on the main path, between CP1 and CP2
        P.Movement.Teleport(spot, Mathf.Pi);
        mh.GlobalPosition = spot + new Vector3(0.5f, 0.05f, -8.5f); mh.Sense.Reset(); mh.Enter(AiState.Patrol);
        for (int i = 0; i < mates.Count; i++) { mates[i].GlobalPosition = spot + new Vector3(-3f + 2.5f * i, 0.05f, -14f); mates[i].Sense.Reset(); mates[i].Enter(AiState.Patrol); }
        await WaitFor(() => mh.Alerts > 0, 300);
        await PhysFrames(25);
        var alertSide = await SideImage(spot + new Vector3(9f, 6f, -4f), spot + new Vector3(0, 0.5f, -7f), "cult handler: \"THERE!\" -> its Thralls charge on all fours");
        P.Cam.SetPitch(0.05f);
        await PhysFrames(2);
        var alertFp = await View();
        SaveSheet(new List<Image> { alertSide, alertFp }, 2, "v5.4_09_handler_alerts_thralls.png");
        pd.Stop();
        await PhysFrames(4);

        // ---- v5.4_11 Pack Hunter bite-hold (no stun) -> the same skill check
        PrologueDirector.SpawnPathGroups = true;
        pd.Start(intro: false);
        await WaitFor(() => !pd.InGrace, 200);
        GrabRules.ForceBite = true; GrabRules.ForceStun = false; GrabRules.ForceZoneStart = 220f;
        var hunter = pd.Thralls.First(x => x.Kind == EnemyAI.ThrallKind.PackHunter);
        foreach (var x in pd.AllEnemies) x.Freeze_(x != hunter);
        P.Movement.Teleport(arena, 0f); P.Cam.SetPitch(-0.12f);
        hunter.GlobalPosition = arena + new Vector3(0, 0.05f, -2.4f); hunter.LinearVelocity = Vector3.Zero;
        hunter.Sense.Reset(); hunter.Sense.Awareness = 1f; hunter.Sense.LastKnown = arena; hunter.Sense.HasLastKnown = true; hunter.Sense.SinceSeen = 0f;
        hunter.Enter(AiState.Chase);
        await WaitFor(() => pd.Grabbed || pd.Failing, 400);
        await WaitFor(() => pd.NeedleDeg > 100f, 120);
        var biteFp = await View();
        Engine.TimeScale = 0.0001;
        var biteSide = await SideImage(arena + new Vector3(3.2f, 1.8f, 1.5f), hunter.GlobalPosition + Vector3.Up * 0.5f + hunter.Forward * 0.6f, "Pack Hunter BITE-HOLD (no stun): same skill check");
        Engine.TimeScale = 1.0;
        SaveSheet(new List<Image> { biteFp, biteSide }, 2, "v5.4_11_pack_hunter_bite_hold.png");
        GrabRules.Reset();
        pd.Stop();
        await PhysFrames(4);

        // ---- v5.4_13 lore hooks: Warden offense / defense stances, Warden + chained Hulk (thrall_roles_v4 A1 / A2 / C1)
        {
            var at = new Vector3(2f, 0.05f, -31f);
            P.Movement.Teleport(at + new Vector3(0, 0, 16f), 0f);
            var wOff = EnemyAI.Spawn(_main, "thrall_warden", at + new Vector3(-4.5f, 0, 0), Mathf.Pi * 0.85f);
            var wDef = EnemyAI.Spawn(_main, "thrall_warden", at + new Vector3(-1.5f, 0, 0), Mathf.Pi * 0.85f);
            var wC = EnemyAI.Spawn(_main, "thrall_warden", at + new Vector3(2.0f, 0, 0), Mathf.Pi * 0.85f);
            var hC = EnemyAI.Spawn(_main, "thrall_hulk", at + new Vector3(5.6f, 0, 0.8f), Mathf.Pi * 0.75f);
            foreach (var e in new[] { wOff, wDef, wC, hC }) { e.Blind = true; e.Freeze_(true); }
            hC.ChainedTo = wC;
            var fill = new OmniLight3D { OmniRange = 14f, LightEnergy = 2.2f, LightColor = new Color(1f, 0.92f, 0.8f) };
            _main.AddChild(fill); fill.GlobalPosition = at + new Vector3(0.5f, 3.5f, 4.5f);
            await PhysFrames(4);
            wOff.DebugSetStance(EnemyAI.WardenStance.Offense); wDef.DebugSetStance(EnemyAI.WardenStance.Defense);
            await PhysFrames(4);
            var lore1 = await SideImage(at + new Vector3(0.5f, 1.8f, 8.5f), at + new Vector3(0.5f, 0.9f, 0), "Warden OFFENSE | Warden DEFENSE (guard, 35% dmg) | Warden + chained Hulk", true, 62f);
            Save(lore1, "v5.4_13_warden_stances_hulk_chained.png");

            // ---- v5.4_14 Hulk readable windup (rears up, red reach ring) + rampage after its Warden dies (loose chain)
            hC.Enter(AiState.Windup); await PhysFrames(3);
            var tell = await SideImage(hC.GlobalPosition + new Vector3(-1.5f, 3.2f, 6.5f), hC.GlobalPosition + Vector3.Up * 0.6f, "Hulk windup 0.9 s: rears up, red ring = reach. Any hit = game over", true, 62f);
            hC.Enter(AiState.Chase);
            hC.Freeze_(false); wC.Freeze_(false);
            wC.Health.Damage(1e6f); await PhysFrames(3);
            hC.Freeze_(true); hC.ForceAllFours = true; await PhysFrames(40);
            var ramp = await SideImage(hC.GlobalPosition + new Vector3(2.5f, 2.2f, 5.5f), hC.GlobalPosition + Vector3.Up * 0.5f + Vector3.Left * 1.0f, "Warden down: chain snaps, the Hulk RAMPAGES (1.6x faster)", true, 62f);
            SaveSheet(new List<Image> { tell, ramp }, 2, "v5.4_14_hulk_windup_ring_rampage.png");
            foreach (var e in new[] { wOff, wDef, wC, hC }) if (IsInstanceValid(e)) e.QueueFree();
            fill.QueueFree();
            await PhysFrames(3);
        }

        // ---- v5.4_12 world theme: fantasy Western / 1800s industrial graybox props
        var lampSide = await SideImage(new Vector3(-20f, 4.5f, 33f), new Vector3(-32f, 1.5f, 8f), "gas lamps along the main path, barrels, handcart");
        var railSide = await SideImage(new Vector3(24f, 6f, 6f), new Vector3(36f, 1.2f, 20f), "rail spur + ore wagon (Veinworks freight road), boiler house, steam pipes");
        var railing = await SideImage(new Vector3(12f, 4f, 12f), new Vector3(19.5f, 0.6f, 2.5f), "iron railings round the east fountain");
        SaveSheet(new List<Image> { lampSide, railSide, railing }, 3, "v5.4_12_world_theme_industrial_props.png");

        // ---- v5.4_10 main path danger map
        pd.Start(intro: false);
        await PhysFrames(240);
        var overlay = MapOverlay(pd);
        StandardMaterial3D M(string hex) => new() { AlbedoColor = new Color(hex), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        var mint = M("#7CFFB0"); var crimson = M("#B0304A"); var violet = M("#C080FF"); var lime = M("#C8FF40");
        void Disc(Vector3 at, float r, StandardMaterial3D m, float y)
        {
            var mi = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = r, BottomRadius = r, Height = 0.05f }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            overlay.AddChild(mi); mi.GlobalPosition = at + Vector3.Up * y;
        }
        foreach (var l in pd.GroupLoops.Values) foreach (var p in l) Disc(p, 0.35f, crimson, 3.05f);
        foreach (var h in pd.Handlers) Disc(h.GlobalPosition, 1.0f, violet, 3.45f);
        foreach (var h in _main.GetNode("Prologue/PathHideSpots").GetChildren().OfType<HideSpot>()) Disc(h.GlobalPosition, 2.0f, lime, 3.15f);
        Disc(pd.GoalPos, 2.4f, mint, 3.5f);
        Disc(_main.GetNode<Node3D>("Markers/Cascade1Breach").GlobalPosition, 1.6f, violet, 3.5f);
        var top = await TopDown(new Vector3(-12f, 0, 6f), 105f, 52f, "v5.4 MAIN PATH to the Citadel Spine stair (map overlay thickened)\nwhite = main path  crimson = Thrall group loops  red = Thralls  violet = cult handlers\ngreen = hide spots (lime ring = new path hide spots)  tan = checkpoints  mint = exit");
        overlay.QueueFree();
        Save(top, "v5.4_10_main_path_danger_topdown.png");
        pd.Stop();
        await PhysFrames(5);
    }
}
