using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>--boss-flair (12/13 flair round 6): the other Keepers, Cassius and the Celestial in their auras and move
/// tells, and the Stair of Seven lit. Saves user://shots_bosses/*.png (Vulkan, as --auras).</summary>
public partial class ScreenshotDirector
{
    async Task BossFlairShots()
    {
        DisplayServer.WindowSetSize(new Vector2I(960, 600));
        GetWindow().Size = new Vector2I(960, 600);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<PlayerController>("Player");
        P.HelpVisible = false;
        if (P.Hud != null) P.Hud.Visible = false;
        var dir = ProjectSettings.GlobalizePath("user://shots_bosses");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        P.Movement.Teleport(Remiris.Debugging.TestRoom.SetupPad, 0f);
        await Frames(30);
        var cam = new Camera3D { Fov = 55f };
        _main.AddChild(cam);
        cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        var feet = P.GlobalPosition;
        var fwd = -P.GlobalBasis.Z; var side = P.GlobalBasis.X;
        async Task Shot(string name, Vector3 lookAt, Vector3 from, int frames = 40)
        {
            for (int i = 0; i < frames; i++)
            {
                cam.GlobalPosition = from; cam.LookAt(lookAt, Vector3.Up);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            RenderingServer.ForceDraw();
            GetViewport().GetTexture().GetImage().SavePng($"{dir}/{name}.png");
            GD.Print($"[boss-shot] {name}");
        }
        // the Keepers
        async Task Keeper(string id, string tag, (string move, int frames)[] moves)
        {
            var errs = new System.Collections.Generic.List<string>();
            var d = BossData.Load(id, errs);
            var at = feet + fwd * 10f + Vector3.Up * 0.05f;
            var body = EnemyAI.Spawn(_main, d.Body == "none" ? "thrall_warden" : d.Body, at, P.Rotation.Y + Mathf.Pi);
            await Frames(3);
            body.Freeze_(true);
            var mv = BossRunner.Attach(body, d, P, _ => true).Moves;
            mv.Calm(999f);
            await Frames(30);
            var kf = body.GetChildren().OfType<KeeperFlair>().FirstOrDefault();
            var chest = body.GlobalPosition + Vector3.Up * 1.8f;
            var front = chest - fwd * 9f + side * 2f + Vector3.Up * 1.2f;
            await Shot($"7_{tag}_0_aura", chest, front, 50);
            mv.ForceStage(d.MaxStage);
            await Frames(10);
            await Shot($"7_{tag}_1_aura_last_stage", chest, front, 50);
            void Hold(bool hold)
            {
                var pm = hold ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
                mv.ProcessMode = pm; body.ProcessMode = pm;
                if (kf != null) kf.ProcessMode = hold ? ProcessModeEnum.Always : ProcessModeEnum.Inherit;
                foreach (var a in body.GetChildren().OfType<BodyAura>()) a.ProcessMode = hold ? ProcessModeEnum.Always : ProcessModeEnum.Inherit;
            }
            int i = 2;
            foreach (var (move, frames) in moves)
            {
                mv.DebugStart(move);
                await Frames(frames);
                Hold(true);
                await Shot($"7_{tag}_{i++}_{move}", chest - Vector3.Up * 0.8f, chest - fwd * 10f + side * 3f + Vector3.Up * 3.5f, 16);
                Hold(false);
                for (int k = 0; k < 400 && mv.Now != BossMoves.Step.Idle; k++) await Frames(1);
                await Frames(20);
            }
            body.QueueFree();
            await Frames(10);
        }
        await Keeper("keeper_linesman", "a_volt_linesman", new[] { ("line_whip", 30), ("ring_surge", 40) });
        await Keeper("keeper_drowned_mercy", "b_aqua_mercy", new[] { ("undertow", 40) });
        await Keeper("keeper_bellwright", "c_thrum_bellwright", new[] { ("toll", 40) });
        await Keeper("trial_draw", "d_draw_trial", new[] { ("pull_down", 40) });
        await Keeper("keeper_kings_shadow", "e_dawn_kings_shadow", new[] { ("eclipse", 40) });
        await Keeper("archon_cassius", "f_cassius", new[] { ("seal_pull", 40), ("hand_of_five", 40) });
        await Keeper("celestial_sky", "g_celestial_sky", new[] { ("sky_tear", 40) });
        // the Stair of Seven
        var foot = feet + fwd * 4f;
        var pols = new[] { Polarity.Thermal, Polarity.Kinetic, Polarity.Electrostatic, Polarity.Aqua, Polarity.Resonant, Polarity.Gravitational, Polarity.Luminous };
        for (int i = 0; i < 7; i++)
        {
            var at = foot + fwd * (i * 1.1f) + Vector3.Up * (i * 0.45f);
            var step = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(2.4f, 0.4f, 1.1f) } };
            _main.AddChild(step); step.GlobalPosition = at - Vector3.Up * 0.2f;
            StairFlair.StepLit(_main, at, pols[i], i == 6, foot + fwd * 6.6f + Vector3.Up * 2.7f);
        }
        var mid = foot + fwd * 3.3f + Vector3.Up * 1.4f;
        await Shot("8_stair_of_seven", mid + Vector3.Up * 1f, mid - fwd * 9f + side * 4f + Vector3.Up * 2f, 70);
    }
}
