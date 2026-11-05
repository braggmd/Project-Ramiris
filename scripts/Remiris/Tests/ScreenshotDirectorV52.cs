using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v5.2 shots: plaza v2 top-down (hide spots, patrol loops, routes), a Thrall chasing, the child hidden, an enemy fight.</summary>
public partial class ScreenshotDirector
{
    async Task<Image> TopDown(Vector3 centre, float height, float fov, string caption)
    {
        P.SetPhysicsProcess(false);
        var cam = new Camera3D { Fov = fov, Far = 400f };
        _main.AddChild(cam);
        cam.GlobalPosition = centre + new Vector3(0, height, 0.01f);
        cam.LookAt(centre, Vector3.Forward);   // north (-Z) up on screen
        cam.MakeCurrent();
        P.Hud.Visible = false;
        var cap = new Label3D { Text = caption, FontSize = 64, OutlineSize = 14, PixelSize = height * 0.00034f, NoDepthTest = true, Modulate = new Color(1f, 0.95f, 0.8f) };
        _main.AddChild(cap);
        cap.GlobalPosition = centre + new Vector3(0, 4f, -height * 0.43f);
        cap.RotationDegrees = new Vector3(-90, 0, 0);
        await Frames(6);
        var img = await View();
        cap.QueueFree(); cam.QueueFree(); P.Cam.Camera.MakeCurrent(); P.Hud.Visible = true;
        P.SetPhysicsProcess(true);
        await Frames(2);
        return img;
    }

    /// <summary>Screenshot-only map overlay: the in-game guide lines are faint on purpose, so thicken them for the top-down.</summary>
    Node3D MapOverlay(PrologueDirector pd)
    {
        var root = new Node3D { Name = "ShotOverlay" };
        _main.AddChild(root);
        StandardMaterial3D M(string hex) => new() { AlbedoColor = new Color(hex), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        void Seg(Vector3 a, Vector3 b, float w, StandardMaterial3D m, float y)
        {
            var d = b - a; d.Y = 0; float L = d.Length(); if (L < 0.01f) return;
            var mi = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(w, 0.05f, L + w * 0.5f) }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            root.AddChild(mi);
            mi.GlobalPosition = (a + b) * 0.5f + Vector3.Up * y;
            mi.Rotation = new Vector3(0, Mathf.Atan2(d.X, d.Z), 0);
        }
        void Disc(Vector3 at, float r, StandardMaterial3D m, float y)
        {
            var mi = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = r, BottomRadius = r, Height = 0.05f }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            root.AddChild(mi); mi.GlobalPosition = at + Vector3.Up * y;
        }
        var pink = M("#E64678"); var white = M("#FFFFFF"); var orange = M("#FFA030"); var green = M("#5CF0A0"); var tan = M("#DBB878"); var red = M("#FF2020");
        foreach (var l in pd.Loops.Values) for (int i = 0; i < l.Count; i++) Seg(l[i], l[(i + 1) % l.Count], 0.45f, pink, 3.0f);
        foreach (var (n, r) in pd.Routes) for (int i = 0; i < r.Count - 1; i++) Seg(r[i], r[i + 1], 0.6f, n == "Ren" ? white : orange, 3.1f);
        foreach (var h in HideSpot.All) Disc(h.GlobalPosition, 1.6f, green, 3.2f);
        foreach (var (n, c) in pd.Checkpoints) if (n != "Checkpoint_PlazaStart") Disc(c, 1.4f, tan, 3.3f);
        foreach (var g in pd.Goals.Values) Disc(g, 1.4f, tan, 3.3f);
        foreach (var b in pd.Thralls) Disc(b.GlobalPosition, 1.0f, red, 3.4f);
        return root;
    }

    async Task V52Shots()
    {
        // ---- v5.2_04 (yard): first melee enemy - cultist telegraphing its windup, locked on
        P.Movement.Teleport(new Vector3(30f, 0.05f, 40f), 0f);
        await PhysFrames(10);
        var e = P.DebugUi.SpawnEnemy("cultist");
        var b2 = P.DebugUi.SpawnEnemy("beast");
        b2.GlobalPosition = e.GlobalPosition + new Vector3(-3.5f, 0, -2f);
        P.Health.Heal(P.Health.MaxHealth);
        for (int i = 0; i < 900 && e.State != AiState.Windup; i++) await PhysFrames(1);
        P.Lock.Acquire();
        await PhysFrames(Mathf.RoundToInt(e.Def.WindupTime * 60f * 0.55f));
        var fp = await View();
        var side = await SideImage(P.GlobalPosition + new Vector3(4.5f, 2.6f, 2.5f), (P.GlobalPosition + e.GlobalPosition) * 0.5f + Vector3.Up * 0.9f, "v5.2 cultist: windup telegraph (red, claw up, '!!')");
        // Volt stun reaction
        e.Host.Apply(Remiris.World.StatusIds.Stunned);
        await PhysFrames(10);
        var stun = await SideImage(P.GlobalPosition + new Vector3(-4f, 2.4f, 1.5f), e.GlobalPosition + Vector3.Up * 0.9f, "stunned (Volt): windup cancelled");
        e.Host.Apply(Remiris.World.StatusIds.HeatWrite); e.Host.Apply(Remiris.World.StatusIds.HeatWrite); e.Host.Apply(Remiris.World.StatusIds.HeatWrite);
        b2.Host.Apply(Remiris.World.StatusIds.HeatWrite); b2.Host.Apply(Remiris.World.StatusIds.HeatWrite); b2.Host.Apply(Remiris.World.StatusIds.HeatWrite);
        await PhysFrames(12);
        var burn = await SideImage(P.GlobalPosition + new Vector3(0.5f, 3.2f, 4.5f), (e.GlobalPosition + b2.GlobalPosition) * 0.5f + Vector3.Up * 0.8f, "burn: timber-robed cultist catches, stone beast only heats");
        SaveSheet(new List<Image> { fp, side, stun, burn }, 2, "v5.2_04_enemy_fight.png");
        P.DebugUi.ClearEnemies();
        P.Lock.Release("shots");
        await PhysFrames(10);

        // ---- plaza
        _main.QueueFree();
        await Frames(2);
        _main = GD.Load<PackedScene>("res://scenes/lumen_ring_plaza.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        await Frames(30);
        P.HelpVisible = false;
        var pd = PrologueDirector.Instance;
        pd.Start(intro: false);
        await PhysFrames(240);   // Thralls spread along their loops

        // v5.2_01: top-down overview + a closer west quarter (routes, checkpoints, hide rings)
        var overlay = MapOverlay(pd);
        var top = await TopDown(new Vector3(0, 0, 0), 120f, 52f, "v5.2 PLAZA v2 PROLOGUE (map overlay thickened for this shot)\ngreen = hide spots   pink = Thrall patrol loops   red = Thralls + sight cones\nwhite = Ren's route (Citadel Spine)   orange = Kesh's route (Dustveil)   tan = proposed checkpoints / goals");
        overlay.QueueFree();
        Save(top, "v5.2_01_plaza_v2_topdown.png");

        // v5.2_02: a Thrall chasing the exposed child
        var sb = pd.Thralls.First(x => x.Tag == "LoopSouth");
        sb.Freeze_(true); await PhysFrames(1);
        _main.GetNode<Node3D>("Signs").Visible = false;
        P.Movement.Teleport(sb.GlobalPosition + sb.Forward * 8f + Vector3.Up * 0.05f, Mathf.Atan2(-sb.Forward.X, -sb.Forward.Z));
        sb.Freeze_(false);
        for (int i = 0; i < 400 && sb.State != AiState.Chase; i++) await PhysFrames(1);
        // run away from it for a moment
        Input.ActionPress(InputActions.MoveForward);
        await PhysFrames(25);
        var chaseFp = await View();
        var mid = (P.GlobalPosition + sb.GlobalPosition) * 0.5f;
        var along = new Vector3(P.GlobalPosition.X - sb.GlobalPosition.X, 0, P.GlobalPosition.Z - sb.GlobalPosition.Z).Normalized();
        var perp = new Vector3(-along.Z, 0, along.X);
        var chaseSide = await SideImage(mid + perp * 9f - along * 2f + Vector3.Up * 5f, mid + Vector3.Up * 0.5f, "beast CHASE ('!', red sight cone)");
        Input.ActionRelease(InputActions.MoveForward);
        SaveSheet(new List<Image> { chaseSide, chaseFp }, 2, "v5.2_02_beast_chasing.png");
        await PhysFrames(150);   // it catches the child -> restart at the start

        // v5.2_03: child hidden under the start stall's counter while a Thrall searches right next to it
        var hide = _main.GetNode<HideSpot>("Prologue/HideSpots/HideStartStall");
        P.DebugCrouch(true);
        P.Movement.Teleport(hide.GlobalPosition + new Vector3(0, 0.05f, 2.4f), 0f);
        await PhysFrames(8);
        P.Movement.Teleport(hide.GlobalPosition + Vector3.Up * 0.05f, Mathf.Atan2(hide.GlobalPosition.X, hide.GlobalPosition.Z) + Mathf.Pi);
        await PhysFrames(8);
        var toward = new Vector3(-hide.GlobalPosition.X, 0, -hide.GlobalPosition.Z).Normalized();
        sb.Freeze_(true);
        sb.GlobalPosition = hide.GlobalPosition + toward * 4.5f + Vector3.Up * 0.05f; sb.LinearVelocity = Vector3.Zero;
        sb.Sense.Awareness = 0.7f; sb.Sense.LastKnown = hide.GlobalPosition + toward * 1.8f; sb.Sense.HasLastKnown = true;
        sb.Freeze_(false);
        sb.Enter(AiState.Search);
        await PhysFrames(70);
        P.AimAt(sb.GlobalPosition + Vector3.Up * 0.7f);
        await PhysFrames(2);
        var hidFp = await View();   // HUD on: PROLOGUE  HIDDEN ...
        var hidSide = await SideImage(hide.GlobalPosition + toward * 2.5f + new Vector3(3.5f, 2.8f, 0), hide.GlobalPosition + toward * 1.5f + Vector3.Up * 0.5f, "child HIDDEN under the stall; Thrall searching ('??')");
        P.DebugCrouch(false);
        SaveSheet(new List<Image> { hidSide, hidFp }, 2, "v5.2_03_child_hidden.png");
        pd.Stop();
        await PhysFrames(5);
    }
}
