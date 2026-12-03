using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 playtest r2 R5: a scripted clip of a big fight's moves, one after another, with each move's tell, its
/// stage, its arena and the break. For the five priests, the Celestial (puppet and land) and the Thunderhoof hunt.
/// Run: godot --path . --rendering-driver opengl3 res://tests/screenshots.tscn -- --boss-clip=hunt_almoner
/// (--boss-clip alone, or =priests, runs the five priests; =celestial runs the puppet and the land body).
/// Frames go to user://clip_boss/ (every second frame).</summary>
public partial class ScreenshotDirector
{
    static readonly string[] BossClipPriests = { "hunt_almoner", "hunt_shepherd", "hunt_mender", "hunt_reader", "hunt_chandler" };

    async Task BossClip()
    {
        var size = new Vector2I(960, 540);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        string arg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--boss-clip="))?["--boss-clip=".Length..] ?? "priests";
        var ids = arg switch
        {
            "priests" => BossClipPriests,
            "celestial" => new[] { "celestial_puppet", "celestial_land" },
            "all" => BossClipPriests.Concat(new[] { "celestial_puppet", "celestial_land", "hunt_thunderhoof" }).ToArray(),
            _ => new[] { arg },
        };
        var dir = ProjectSettings.GlobalizePath("user://clip_boss");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        foreach (var f in DirAccess.GetFilesAt(dir)) DirAccess.RemoveAbsolute($"{dir}/{f}");
        var home = new Vector3(30f, 0.05f, -55f);
        P.Movement.Teleport(home + new Vector3(0f, 0f, 3.2f), 0f);
        await Frames(30);
        var cam = new Camera3D { Fov = 55f };
        _main.AddChild(cam); cam.MakeCurrent();
        P.Cam?.SetProcess(false);
        var layer = new CanvasLayer { Layer = 50 };
        Label Lbl(Vector2 at, int font, Color col) { var l = new Label { Position = at, Size = new Vector2(912, 50) }; l.AddThemeFontSizeOverride("font_size", font); l.AddThemeColorOverride("font_color", col); l.AddThemeColorOverride("font_outline_color", Colors.Black); l.AddThemeConstantOverride("outline_size", 8); layer.AddChild(l); return l; }
        var caption = Lbl(new Vector2(24, 470), 24, Colors.White);
        var step = Lbl(new Vector2(24, 20), 22, new Color(0.75f, 0.9f, 1f));
        AddChild(layer);
        layer.Visible = !NoCaptions;
        P.CombatOverride = () => true;

        EnemyAI body = null; BossMoves mv = null;
        int frame = 0, saved = 0;
        async Task Run(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                var mid = body != null && IsInstanceValid(body) ? (P.GlobalPosition + body.GlobalPosition) * 0.5f : P.GlobalPosition;
                var at = mid + Vector3.Up * 1.0f;
                cam.GlobalPosition = at + new Vector3(5.5f, 3.0f, 3.5f);
                cam.LookAt(at, Vector3.Up);
                if (mv != null && IsInstanceValid(mv)) step.Text = $"{mv.Data.Name}  stage {mv.Stage}  {mv.Now} {mv.Current?.Name}  break {body.Posture / Mathf.Max(1f, body.PostureMax):P0}{(body.PostureBroken ? "  BROKEN" : "")}";
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (frame++ % 2 == 0) GetViewport().GetTexture().GetImage().SavePng($"{dir}/f{saved++:00000}.png");
            }
        }

        foreach (var id in ids)
        {
            var errs = new List<string>();
            var d = BossData.Load(id, errs);
            if (d == null || d.Moves.Count == 0) { GD.Print($"[boss-clip] {id}: no fight block ({string.Join(";", errs)})"); continue; }
            ElementWorld.Reset();
            P.Movement.Teleport(home + new Vector3(0f, 0f, 3.2f), Mathf.Pi);
            body = EnemyAI.Spawn(_main, d.Body, home + new Vector3(0f, 0f, -1.5f), 0f);
            await Run(3);
            body.Freeze_(true);
            var run = BossRunner.Attach(body, d, P, _ => true);
            mv = run.Moves;
            mv.Calm(999f);
            var arena = mv.BuildArena(home);
            caption.Text = d.Name;
            await Run(40);
            foreach (var m in d.Moves)
            {
                if (m.FromStage > mv.Stage) mv.ForceStage(m.FromStage);
                caption.Text = $"{m.Name}: {(m.Sight.Length > 0 ? m.Sight : m.Sound)}{(m.Defend.Length > 0 ? $"  ({m.Defend})" : "")}";
                P.Movement.Teleport(home + new Vector3(0f, 0f, 3.2f), Mathf.Pi);
                mv.DebugStart(m.Id);
                for (int n = 0; n < 360 && mv.Now != BossMoves.Step.Idle; n++) { body.Freeze_(true); await Run(1); }
                await Run(30);
            }
            caption.Text = "A full break bar: BROKEN";
            body.ForceBreak(2f);
            await Run(90);
            GD.Print($"[boss-clip] {id}: moves={d.Moves.Count} landed={mv.Landed} missed={mv.Missed} stage={mv.Stage}");
            foreach (var e in mv.Summoned.Where(IsInstanceValid)) e.QueueFree();
            if (arena != null && IsInstanceValid(arena)) arena.QueueFree();
            run.QueueFree(); body.QueueFree(); body = null; mv = null;
            await Run(5);
        }
        GD.Print($"[boss-clip] frames={saved} dir={dir}");
    }
}
