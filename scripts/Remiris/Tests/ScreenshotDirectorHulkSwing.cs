using System.Threading.Tasks;
using Godot;
using Remiris.AI;

namespace Remiris.Tests;

/// <summary>1/1: a berserk Hulk's swing as the player sees it, from the player's own camera. Run: ... res://tests/screenshots.tscn -- --no-capture --hulk-swing=DIR</summary>
public partial class ScreenshotDirector
{
    async Task HulkSwingShots(string dir)
    {
        var size = new Vector2I(960, 540); DisplayServer.WindowSetSize(size); GetWindow().Size = size; DirAccess.MakeDirRecursiveAbsolute(dir);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>(); AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player"); P.HelpVisible = false;
        await Frames(20);
        var home = new Vector3(-60f, 0.05f, -60f); P.Movement.Teleport(home, 0f); await Frames(20);
        var foe = EnemyAI.Spawn(_main, "thrall_hulk", home + new Vector3(0f, 0.05f, -7f), Mathf.Pi); await Frames(3);
        foe.Target = P; foe.SnapLeash();
        if (foe.GetNodeOrNull<Node3D>("SightCone") is { } cone) cone.Visible = false;
        float t = 0f; int step = 0; var at = new[] { 0.1f, 0.35f, 0.6f, 0.82f };
        for (int i = 0; i < 900 && step < 6; i++)
        {
            P.GlobalPosition = home; P.Health.SetCurrent(P.Health.MaxHealth); await Frames(1);
            if (i == 110) GD.Print($"[swing] catchable {P.Catchable} sees {foe.Sense.Sees} hidden {P.Hidden} free {StealthTuning.ThrallAttackReach}");
            if (t == 0f && foe.State == AiState.Chase && (foe.GlobalPosition - home).Slide(Vector3.Up).Length() < 2.05f) foe.DebugForceWindup();
            if (foe.State != AiState.Windup && t == 0f) continue;
            t += 1f / 60f;
            if (step < 4 ? t >= at[step] : t >= (step == 4 ? 0.98f : 1.4f)) { GD.Print($"[swing] {step} t={t:0.00} {foe.State} left={foe.WindupLeft:0.00}"); (await View()).SaveJpg($"{dir}/{step}_{t:0.00}.jpg"); step++; }
        }
    }
}
