using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V6Feel()
    {
        bool rows = Mathf.IsEqualApprox(LiveTuning.Get("move.ground_accel"), Constants.GroundAccel)
                    && Mathf.IsEqualApprox(LiveTuning.Get("move.ground_decel"), Constants.GroundDecel)
                    && Mathf.IsEqualApprox(LiveTuning.Get("jump.hold_max"), Constants.JumpHoldMax)
                    && Mathf.IsEqualApprox(LiveTuning.Get("move.ledge_magnet"), Constants.LedgeMagnet)
                    && Mathf.IsEqualApprox(LiveTuning.Get("move.wall_forgive"), Constants.WallForgive)
                    && Mathf.IsEqualApprox(LiveTuning.Get("move.momentum_carry"), Constants.MomentumCarry);
        Check(rows, "v7.5 S6 Accel, stop, and hang are the as-built numbers. The assists are on",
            $"accel={LiveTuning.Get("move.ground_accel"):0} stop={LiveTuning.Get("move.ground_decel"):0}", "movement");

        ReleaseAll();
        if (P.ChildMode) P.DebugUi.SetChildMode(false);
        float hp = P.Health.Current;
        var pos = P.GlobalPosition;
        await Place(new Vector3(70f, 0.05f, -8f), Mathf.Pi, 10);
        var edge = new SoftBoundary { Name = "S6Edge", Size = new Vector3(12f, Constants.BoundaryCoverHeight, 8f) };
        _main.AddChild(edge);
        edge.GlobalPosition = new Vector3(70f, 16f, 0f);
        await Frames(3);
        Input.ActionPress(InputActions.MoveForward);
        Input.ActionPress(InputActions.Sprint);
        float maxZ = P.GlobalPosition.Z;
        for (int i = 0; i < 180; i++)
        {
            await Frame();
            maxZ = Mathf.Max(maxZ, P.GlobalPosition.Z);
        }
        bool held = maxZ < 3.5f && P.Health.Current == hp;
        ReleaseAll();
        await Frames(20);
        float after = P.GlobalPosition.Z;
        Input.ActionPress(InputActions.MoveBack);
        await Frames(20);
        bool left = P.GlobalPosition.Z < after - 0.3f;
        ReleaseAll();
        float y0 = P.GlobalPosition.Y;
        await Tap(InputActions.Jump, 2);
        float peak = y0;
        for (int i = 0; i < 50; i++) { await Frame(); peak = Mathf.Max(peak, P.GlobalPosition.Y); }
        bool jumpedAway = peak > y0 + 0.8f;
        edge.QueueFree();
        await Place(pos, 0f, 6);
        Check(held && left && jumpedAway,
            "v7.5 S6 A soft boundary pushes a sprint back, does not change HP, and a jump away from it still rises",
            $"maxZ={maxZ:0.00} hp={P.Health.Current:0} left={left} peak={peak - y0:0.00} band={LiveTuning.Get("boundary.push_band"):0} push={LiveTuning.Get("boundary.push_max"):0}", "movement");
    }
}
