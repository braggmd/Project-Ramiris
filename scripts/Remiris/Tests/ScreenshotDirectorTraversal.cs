using System.Threading.Tasks;
using Godot;
using Remiris.Movement;

namespace Remiris.Tests;

/// <summary>Traversal lane (12/10): the rooftop run with the runner hanging on a lip, walking the rope and on the swing.
/// `res://tests/screenshots.tscn -- --traversal`.</summary>
public partial class ScreenshotDirector
{
    async Task TraversalShots()
    {
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        GetWindow().Size = new Vector2I(1280, 720);
        _main = GD.Load<PackedScene>("res://scenes/main.tscn").Instantiate<Node3D>();
        AddChild(_main);
        P = _main.GetNode<Remiris.Player.PlayerController>("Player");
        P.HelpVisible = false;
        for (int i = 0; i < 30; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var run = Remiris.Levels.RooftopRun.Spawn(this, "warrenrow_roofs", P.GlobalPosition + new Vector3(0f, 0f, -20f) - new Vector3(60f, 0f, 0f), P);
        if (run == null) return;
        for (int i = 0; i < 5; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        float yaw = run.GlobalRotation.Y + Mathf.Pi;
        var t = P.Traverse;
        async Task Wait(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
        // 1. hanging on the tall roof's lip (E)
        P.Movement.Teleport(run.ToGlobal(new Vector3(0.5f, 7f - Remiris.Shared.Constants.HangDropAdult + 0.3f, 63f - Remiris.Shared.Constants.HangOut)), yaw);
        await Wait(30);
        Save(await View(), "traversal_1_hang.png");
        t.Release();
        // 2. on the rope between B and C
        P.Movement.Teleport(run.ToGlobal(new Vector3(0f, 5.4f, 25f)), yaw);
        await Wait(30);
        Save(await View(), "traversal_2_rope.png");
        t.Release();
        // 3. on the swing between C and D, mid-arc
        P.Movement.Teleport(run.ToGlobal(new Vector3(0.3f, 10f - 4.0f - Remiris.Shared.Constants.HangDropAdult, 45f)), yaw, new Vector3(0f, 0f, 6f));
        Input.ActionPress(Remiris.Core.InputActions.MoveForward);
        await Wait(70);
        Save(await View(), "traversal_3_swing.png");
        Input.ActionRelease(Remiris.Core.InputActions.MoveForward);
        t.Release();
        GD.Print($"[shots] traversal: run {run.Data.Id}");
    }
}
