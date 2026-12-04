using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 combat round 2: a scripted clip of enemies fighting back (perilous tells, deflect, sweep, grab, chain)
/// and the rebuilt Cinder Warden (lamp slam fire, drinking the fire, cinder rush, posture break).
/// Run: godot --path . --rendering-driver opengl3 res://tests/screenshots.tscn -- --foe-clip
/// Frames go to user://clip_foes/ (every second frame).</summary>
public partial class ScreenshotDirector
{
    async Task FoeClip()
    {
        var size = new Vector2I(960, 540);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        P.Health.GodMode = true;
        var dir = ProjectSettings.GlobalizePath("user://clip_foes");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        foreach (var f in DirAccess.GetFilesAt(dir)) DirAccess.RemoveAbsolute($"{dir}/{f}");
        var pad = Remiris.Debugging.TestRoom.SetupPad;
        P.Movement.Teleport(pad + new Vector3(0f, 0f, 9f), 0f);   // playtest r4: off the yellow setup pad, which read as a giant amber tell
        await Frames(30);
        var cam = new Camera3D { Fov = 50f };
        _main.AddChild(cam); cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        var layer = new CanvasLayer { Layer = 50 };
        var caption = new Label { Position = new Vector2(24, 470), Size = new Vector2(912, 50) };
        caption.AddThemeFontSizeOverride("font_size", 26);
        caption.AddThemeColorOverride("font_outline_color", Colors.Black);
        caption.AddThemeConstantOverride("outline_size", 8);
        var step = new Label { Position = new Vector2(24, 20), Size = new Vector2(912, 40) };
        step.AddThemeFontSizeOverride("font_size", 22);
        step.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.4f));
        step.AddThemeColorOverride("font_outline_color", Colors.Black);
        step.AddThemeConstantOverride("outline_size", 6);
        layer.AddChild(caption); layer.AddChild(step); AddChild(layer);
        layer.Visible = !NoCaptions;   // trailer capture: -- --no-captions
        P.CombatOverride = () => true;

        Node3D focus = null; float camBack = 4.2f, camUp = 1.6f;
        int frame = 0, saved = 0;
        string note = "";
        async Task Run(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                var mid = focus != null && IsInstanceValid(focus) ? (P.GlobalPosition + focus.GlobalPosition) * 0.5f : P.GlobalPosition;
                var at = mid + Vector3.Up * 1.0f;
                cam.GlobalPosition = at + P.GlobalBasis * new Vector3(camBack, camUp, 0.6f);
                cam.LookAt(at, Vector3.Up);
                var lm = P.LastMessage ?? "";
                if (P.LastMessageAge < 0.05f && (lm.Contains("DEFLECT") || lm.Contains("guard") || lm.Contains("Seized") || lm.Contains("PARRY") || lm.Contains("Guarded"))) note = lm;
                step.Text = note;
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (frame++ % 2 == 0) GetViewport().GetTexture().GetImage().SavePng($"{dir}/f{saved++:00000}.png");
            }
        }
        EnemyAI Foe(string id, Vector3 offset)
        {
            var e = EnemyAI.Spawn(_main, id, P.GlobalPosition + P.GlobalBasis * offset + Vector3.Up * 0.05f, P.Rotation.Y + Mathf.Pi);
            e.Health.MaxHealth = 3000f; e.Health.Heal(3000f);
            e.Freeze_(true);   // playtest r4: it only moves when a beat asks, so no move of its own shows under the wrong caption
            return e;
        }
        async Task Attack(EnemyAI e, string move, bool block, bool parry)
        {
            note = "";
            e.Freeze_(false);
            e.Target = P; e.ForceMoveId = move; e.Enter(AiState.Windup);
            if (block) Input.ActionPress(InputActions.Stealth);
            int n = 0;
            while (e.State == AiState.Windup && n++ < 120)
            {
                if (parry && e.State == AiState.Windup && e.CurMove != null && e.StateTime >= e.CurMove.Windup - 0.1f && !Input.IsActionPressed(InputActions.Stealth))
                    Input.ActionPress(InputActions.Stealth);
                await Run(1);
            }
            await Run(30);
            Input.ActionRelease(InputActions.Stealth);
            e.Enter(AiState.Recover);
            await Run(30);
            e.Freeze_(true);
        }

        // 1. cultist: ordinary slash blocked, perilous thrust smashes a block, then deflected by a parry
        var c = Foe("cultist", new Vector3(0f, 0f, -1.7f));
        focus = c;
        await Frames(4);
        caption.Text = "Amber ring and \"!\": an ordinary cut. Block it";
        await Run(15); await Attack(c, "slash", true, false);
        caption.Text = "Crimson ring and a white diamond: PERILOUS. A thrust smashes a block";
        await Attack(c, "thrust", true, false);
        caption.Text = "...but a parry DEFLECTS it and rocks its break bar";
        await Attack(c, "thrust", false, true);
        caption.Text = "A leg sweep goes under a block and past a parry: dodge it";
        await Attack(c, "leg_sweep", false, true);
        caption.Text = "Two-cut: a quick follow-up with no recovery between";
        await Attack(c, "two_cut", true, false);
        c.QueueFree();

        // 2. binder seize
        var b = Foe("binder", new Vector3(0f, 0f, -1.9f));
        focus = b;
        await Frames(4);
        caption.Text = "The Binder whines, then dives: a perilous grab. No block stops it: dodge";
        await Run(10); await Attack(b, "dive", true, false);
        b.QueueFree();
        await Run(10);

        // 3. the Cinder Warden
        var errs = new System.Collections.Generic.List<string>();
        var data = BossData.Load("keeper_cinder_warden", errs);
        var w = EnemyAI.Spawn(_main, data.Body, P.GlobalPosition + P.GlobalBasis * new Vector3(0f, 0f, -6f) + Vector3.Up * 0.05f, P.Rotation.Y + Mathf.Pi);
        await Frames(3);
        w.Freeze_(true);
        var run = BossRunner.Attach(w, data, P, _ => true);
        var mv = run.Moves;
        focus = w; camBack = 9f; camUp = 3.5f;
        await Frames(3);
        async Task Move(string id) { note = ""; mv.DebugStart(id); int n = 0; while (mv.Now != BossMoves.Step.Idle && n++ < 300) { w.Freeze_(true); await Run(1); } w.Freeze_(true); }
        caption.Text = "The Cinder Warden fights on a ring of dry grass";
        await Run(40);
        caption.Text = "Lamp slam: the ground where it lands catches fire";
        await Move("lamp_slam"); await Run(40);
        caption.Text = "Drink the fire: burning ground mends its ward and break bar. Douse it first";
        await Move("drink_fire"); await Run(30);
        caption.Text = "Cinder rush: unblockable. Its line locks late: step off it";
        await Move("cinder_rush"); await Run(50);
        caption.Text = "Break bar full: BROKEN. Its move stops and its ward cracks";
        mv.DebugStart("lamp_slam"); await Run(20);
        w.AddPosture(w.PostureMax * 2f, P);
        await Run(90);
        GD.Print($"[foe-clip] frames={saved} dir={dir} drunk={mv.CellsDrunk} rushHits={mv.RushHits} interrupts={mv.Interrupts} ward={run.Ward?.Up}");
    }
}
