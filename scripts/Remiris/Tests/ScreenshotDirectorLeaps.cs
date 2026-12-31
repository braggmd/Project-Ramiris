using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>12/31: every early leap and charge from the side, six moments each (start, just before it goes, half way, the blow,
/// just after, the opening), and the rock of a struck body. Run: ... res://tests/screenshots.tscn -- --no-capture --leap-shots
/// Frames: user://shots_leaps/&lt;row&gt;_&lt;moment&gt;.png, with a [leap] line of times and gaps each.</summary>
public partial class ScreenshotDirector
{
    static readonly (string kind, string move)[] LeapRows =
    {
        ("beast_hollowhorn", "drag_charge"), ("binder", "dive"), ("skirler", "dive"), ("wl_bear", "bluff"),
        ("beast_brinejaw", "unhinge"), ("raider", "thrust"), ("wl_grey_wolf", "leap"),
    };

    async Task LeapShots()
    {
        var size = new Vector2I(960, 540);
        DisplayServer.WindowSetSize(size); GetWindow().Size = size;
        var dir = ProjectSettings.GlobalizePath("user://shots_leaps");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false; P.Health.GodMode = true;
        if (P.Hud != null) P.Hud.Visible = false;
        var cam = new Camera3D { Fov = 40f }; _main.AddChild(cam);
        await Frames(20);
        P.Cam?.SetProcess(false);
        var home = new Vector3(30f, 0.05f, -40f);
        async Task Shot(string name)
        {
            cam.MakeCurrent();
            (await View()).SavePng($"{dir}/{name}.png");
        }
        void Aim(float gap, float back) { cam.MakeCurrent(); var c = home + new Vector3(0f, 1.1f, -gap * 0.5f); cam.GlobalPosition = c + new Vector3(back, 0.7f, 0f); cam.LookAt(c, Vector3.Up); }

        int row = 0;
        foreach (var (kind, move) in LeapRows)
        {
            var (def, tag) = Remiris.Story.EncounterStage.BodyFor(kind);
            if (kind.StartsWith("wl_")) tag = kind == "wl_bear" ? "eco:brown_bear" : tag;
            P.Movement.Teleport(home, 0f);
            var foe = EnemyAI.Spawn(_main, def, home + new Vector3(0f, 0.05f, -7f), Mathf.Pi, null, tag);
            if (kind == "wl_grey_wolf") foe.Tag = "";   // dressed as the wolf, but with no pack to miss: it stays
            await Frames(3); foe.Freeze_(true);
            var m = foe.KitNow?.FirstOrDefault(k => k.Id == move) ?? foe.KitNow?.OrderByDescending(k => k.ReachAdd + k.Lunge).FirstOrDefault();
            float gap = Mathf.Max(foe.Def.Radius + 0.9f, foe.Def.AttackReach + (m?.ReachAdd ?? 0f) + (m?.Lunge ?? 0f) * 0.6f - 0.2f);
            foe.Target = P; foe.GlobalPosition = home + new Vector3(0f, 0.05f, -gap); foe.LinearVelocity = Vector3.Zero;
            if (foe.GetNodeOrNull<Node3D>("SightCone") is { } cone) cone.Visible = false;
            Aim(gap, Mathf.Max(6f, gap * 1.15f)); await Frames(20);
            float Gap() => (foe.GlobalPosition - P.GlobalPosition).Slide(Vector3.Up).Length();
            foe.Freeze_(false); foe.ForceMoveId = m?.Id; foe.DebugForceWindup();
            float len = foe.WindupLen, leapLeft = -1f, t = 0f, after = 0f; int att = foe.Attacks, step = 0;
            async Task Take(string what) { GD.Print($"[leap] {row} {step} {kind}/{m?.Id} {what} t={t:0.00}/{len:0.00} gap={Gap():0.0}"); await Shot($"{row}_{step}"); step++; }
            for (int i = 0; i < 260 && step < 6 && IsInstanceValid(foe); i++)
            {
                await Frames(1); t += 1f / 60f;
                bool wind = foe.State == AiState.Windup && foe.Attacks == att;
                if (foe.Leapt && leapLeft < 0f) leapLeft = foe.WindupLeft;
                if (step == 0 && t > 0.08f) await Take("start");
                else if (step == 1 && (foe.Leapt || !wind)) await Take("goes");
                else if (step == 2 && (!wind || foe.WindupLeft < leapLeft * 0.5f)) await Take("half way");
                else if (step == 3 && !wind) await Take("blow");
                else if (step >= 4) { after += 1f / 60f; if (step == 4 && after > 0.15f) await Take("after"); else if (step == 5 && after > 0.45f) await Take("open"); }
            }
            foe.QueueFree(); await Frames(4); row++;
        }

        foreach (var kind in new[] { "raider", "thrall_warden", "thrall_hulk" })
        {
            var (def, tag) = Remiris.Story.EncounterStage.BodyFor(kind);
            P.Movement.Teleport(home, 0f);
            var foe = EnemyAI.Spawn(_main, def, home + new Vector3(0f, 0.05f, -2f), Mathf.Pi, null, tag);
            await Frames(3); foe.Freeze_(true); foe.Health.SetCurrent(foe.Health.MaxHealth);
            if (foe.GetNodeOrNull<Node3D>("SightCone") is { } cone) cone.Visible = false;
            Aim(2f, 6f); await Frames(20);
            foe.Health.Damage(25f, P);
            for (int k = 0, f = 0; k < 6; k++)
            {
                int to = new[] { 1, 3, 5, 8, 11, 16 }[k];
                while (f < to) { await Frames(1); f++; }
                GD.Print($"[leap] {row} {k} {kind}/struck frame {f} t={f / 60f:0.00}/0 gap=2.0"); await Shot($"{row}_{k}");
            }
            foe.QueueFree(); await Frames(4); row++;
        }
        GD.Print($"[leap] done, {row} rows in {dir}");
    }
}
