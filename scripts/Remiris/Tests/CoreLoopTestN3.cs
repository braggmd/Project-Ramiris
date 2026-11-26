using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Field;
using Remiris.Movement;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75MoveGym()
    {
        if (P.ChildMode) P.DebugUi.SetChildMode(false);
        if (P.Embodied.Active) P.EndEmbodied();
        LiveTuning.RefreshApexPreviews();
        var turn = LiveTuning.Meta("move.turn_accel");
        var coyote = LiveTuning.Meta("jump.coyote_time");
        var hold = LiveTuning.Meta("jump.hold_gravity_scale");
        var magnet = LiveTuning.Meta("move.ledge_magnet");
        var forgive = LiveTuning.Meta("move.wall_forgive");
        var carry = LiveTuning.Meta("move.momentum_carry");
        var cap = LiveTuning.Meta("wallrun.vertical_height_cap");
        var rule = LiveTuning.Meta("wallrun.surface_rule");
        var height = LiveTuning.Meta("wallrun.max_height");
        bool rows = Mathf.IsEqualApprox(LiveTuning.Get("move.turn_accel"), Constants.GroundTurnAccel)
                    && turn.Min == 20f && turn.Max == 240f && Mathf.IsEqualApprox(turn.Step, 1f)
                    && Mathf.IsEqualApprox(LiveTuning.Get("jump.coyote_time"), Constants.CoyoteTime)
                    && coyote.Max == 0.30f && Mathf.IsEqualApprox(coyote.Step, 0.01f)
                    && Mathf.IsEqualApprox(LiveTuning.Get("jump.hold_gravity_scale"), Constants.JumpHoldGravityScale)
                    && Mathf.IsEqualApprox(hold.Step, 0.05f)
                    && Mathf.IsEqualApprox(LiveTuning.Get("move.ledge_magnet"), 0.35f) && Mathf.IsEqualApprox(magnet.Step, 0.05f)
                    && Mathf.IsEqualApprox(LiveTuning.Get("move.wall_forgive"), 0.25f) && Mathf.IsEqualApprox(forgive.Step, 0.05f)
                    && Mathf.IsEqualApprox(LiveTuning.Get("move.momentum_carry"), 0.5f) && Mathf.IsEqualApprox(carry.Step, 0.05f)
                    && Mathf.IsEqualApprox(LiveTuning.Get("wallrun.max_height"), 6f) && height.Min == 2f && height.Max == 10f
                    && Mathf.IsEqualApprox(LiveTuning.Get("wallrun.vertical_height_cap"), 0f) && cap.Max == 36f
                    && Mathf.IsEqualApprox(LiveTuning.Get("wallrun.surface_rule"), 1f) && rule.Max == 2f
                    && Mathf.IsEqualApprox(LiveTuning.Get("dawnlight.light_jump_mult"), Constants.LightJumpMult)
                    && LiveTuning.Has("jump.apex_preview") && LiveTuning.Has("dawnlight.apex_preview_tap") && LiveTuning.Has("dawnlight.apex_preview_held");
        float previewHeld = LiveTuning.Get("dawnlight.apex_preview_held");
        bool cover = Constants.BoundaryCoverHeight >= previewHeld + 6f
                     && Mathf.IsEqualApprox(LiveTuning.Get("boundary.push_band"), 4f)
                     && Mathf.IsEqualApprox(LiveTuning.Get("boundary.push_max"), 80f);
        Check(rows && cover && Mathf.IsEqualApprox(P.Movement.CarryFraction, 0.5f),
            "v7.5 N3 Turn, coyote, hold gravity, the assists, and rule C are registered. Cover stays above the held Dawn preview",
            $"rows={rows} cover={Constants.BoundaryCoverHeight:0} preview={previewHeld:0.00} carry={P.Movement.CarryFraction:0.00}", "movement");

        float tap = await BayApex(1);
        P.Caster.SetHands(Polarity.Thermal, Polarity.Thermal);
        P.Energy.DebugRefill();
        DebugSettings.UnlimitedPowers = true;
        bool embOn = P.ActivateEmbodied();
        float emb = await BayApex(1);
        if (P.Embodied.Active) P.EndEmbodied();
        P.Caster.SetHands(Polarity.Luminous, Polarity.Luminous);
        bool dawnOn = P.ActivateEmbodied();
        float dawn = await BayApex(2);
        float held = await BayApex(40);
        if (P.Embodied.Active) P.EndEmbodied();
        DebugSettings.UnlimitedPowers = false;
        bool j1 = embOn && dawnOn
                  && Mathf.Abs(tap - 2.40f) <= 0.05f
                  && Mathf.Abs(emb - 5.33f) <= 0.1f
                  && Mathf.Abs(dawn - 28.64f) <= 0.3f
                  && Mathf.Abs(held - 31.91f) <= 0.3f;
        bool f9 = dawn > 24f && held < 36f && Constants.BoundaryCoverHeight >= held + 6f;
        Check(j1 && f9,
            "v7.5 N3 J-1 and F9 The apexes stay 2.40, 5.33, 28.64, 31.91. Dawn clears 24 m and the 36 m tower stays out of reach",
            $"tap={tap:0.00} emb={emb:0.00} dawn={dawn:0.00} held={held:0.00}", "movement");

        var w6 = SpawnBox("N3Wall6", new Vector3(60f, 2.75f, 14f), new Vector3(3f, 5.5f, 2f));
        var w8 = SpawnBox("N3Wall8", new Vector3(66f, 3.75f, 14f), new Vector3(3f, 7.5f, 2f));
        await Frames(3);
        var at6 = await StickRun(60f);
        bool up6 = at6.stuck && (P.GlobalPosition.Y > 5.2f || at6.maxY > 5.2f);
        var at8 = await StickRun(66f, frames: 400);
        bool slide8 = at8.stuck && at8.slid && at8.maxY < 5f && P.GlobalPosition.Y < 0.5f;
        LiveTuning.Set("wallrun.max_height", 8f, "menu");
        var high6 = await StickRun(60f);
        var high8 = await StickRun(66f, frames: 400);
        bool both = (high6.maxY > 5.2f || P.GlobalPosition.Y > 5.2f) && high8.maxY > 7.0f;
        LiveTuning.Reset("wallrun.max_height");
        Check(up6 && slide8 && both && Mathf.IsEqualApprox(LiveTuning.Get("wallrun.max_height"), 6f),
            "v7.5 N3 WR-1 At 6 m a 6 m wall is climbed and an 8 m wall sticks then slides. 8 m is only the test value",
            $"up6={up6} slide8={slide8} both={both} y6={at6.maxY:0.00} y8={at8.maxY:0.00} high={high6.maxY:0.00}/{high8.maxY:0.00}", "movement");

        var bare = new StaticBody3D { Name = "N3BareSet" };
        bare.AddToGroup(WallRunSurface.SetPiece);
        var marked = new StaticBody3D { Name = "N3MarkedCity" };
        marked.AddToGroup(WallRunSurface.City);
        marked.AddToGroup(WallRunSurface.Mark);
        bool wr2 = !WallRunSurface.Allows(bare, 1) && WallRunSurface.Allows(marked, 1)
                   && WallRunSurface.Allows(bare, 0) && WallRunSurface.Allows(marked, 2)
                   && !WallRunSurface.Allows(bare, 2);
        var room = _main.GetNode<TestRoom>("TestRoom");
        room.Select("bay");
        var bay6 = room.GetNodeOrNull<Node>("Config_bay/WallRun6");
        var bay8 = room.GetNodeOrNull<Node>("Config_bay/WallRun8");
        bool tagged = bay6 != null && bay6.IsInGroup(WallRunSurface.Mark) && bay8 != null && bay8.IsInGroup(WallRunSurface.Mark);
        room.Select("empty");
        Check(wr2 && tagged,
            "v7.5 N3 WR-2 Rule C takes a tagged city wall and refuses an unmarked set piece. The bay wall-runs are tagged",
            $"rule={wr2} tagged={tagged}", "movement");

        LiveTuning.Set("wallrun.vertical_height_cap", 12f, "menu");
        var climb = SpawnBox("N3Climb", new Vector3(100f, 10f, -40f), new Vector3(12f, 20f, 1f));
        await Frames(2);
        P.Caster.SetHands(Polarity.Luminous, Polarity.Luminous);
        P.Energy.DebugRefill();
        DebugSettings.UnlimitedPowers = true;
        bool light = P.ActivateEmbodied();
        await Place(new Vector3(100f, 0.05f, -36f), 0f, 8);
        Input.ActionPress(InputActions.MoveForward);
        float climbTop = P.GlobalPosition.Y;
        for (int i = 0; i < 100; i++)
        {
            await Frame();
            if (P.GlobalPosition.Y > climbTop) climbTop = P.GlobalPosition.Y;
        }
        ReleaseAll();
        if (P.Embodied.Active) P.EndEmbodied();
        DebugSettings.UnlimitedPowers = false;
        LiveTuning.Reset("wallrun.vertical_height_cap");
        bool capped = light && climbTop > 6f && climbTop <= 12.4f;
        Check(capped,
            "v7.5 N3 A vertical climb stops at the 12 m test cap and the row defaults off",
            $"on={light} top={climbTop:0.00} cap={LiveTuning.Get("wallrun.vertical_height_cap"):0.0}", "movement");

        await Place(new Vector3(0f, 0.05f, -60f), Mathf.Pi, 10);
        Input.ActionPress(InputActions.MoveForward);
        Input.ActionPress(InputActions.Sprint);
        int toSprint = 0;
        for (; toSprint < 90 && P.Movement.HorizontalSpeed < LiveTuning.SprintSpeed * 0.9f; toSprint++) await Frame();
        float sprintSpeed = P.Movement.HorizontalSpeed;
        var sprintAt = P.GlobalPosition;
        ReleaseAll();
        float stop = 0f;
        for (int i = 0; i < 60 && P.Movement.HorizontalSpeed > 0.4f; i++)
        {
            await Frame();
            stop = Flat(P.GlobalPosition - sprintAt).Length();
        }
        bool er1 = toSprint < 90 && sprintSpeed > LiveTuning.SprintSpeed * 0.85f && stop < 8f && Mathf.IsEqualApprox(P.Movement.CarryFraction, 0.5f);
        Check(er1,
            "v7.5 N3 ER-1 Sprint, stop, and adult momentum carry are logged. Carry stays 0.5",
            $"frames={toSprint} speed={sprintSpeed:0.00} stop={stop:0.00} carry={P.Movement.CarryFraction:0.00}", "movement");

        await Place(new Vector3(0f, 0.05f, -30f), 0f, 8);
        float ledgeTop = P.GlobalPosition.Y + P.Movement.MantleReach + 0.25f;
        var ledge = SpawnBox("N3Ledge", new Vector3(0f, ledgeTop * 0.5f, -34f), new Vector3(3f, ledgeTop, 2f));
        await Frames(2);
        int mantles = P.Movement.MantleCount;
        await Place(new Vector3(0f, 0.05f, -32.35f), 0f, 8);
        await Tap(InputActions.Jump, 1);
        await Frames(20);
        bool pulled = P.Movement.MantleCount > mantles && P.Movement.LastMantleRise > P.Movement.MantleReach;
        LiveTuning.Set("move.ledge_magnet", 0f, "menu");
        int mantlesOff = P.Movement.MantleCount;
        await Place(new Vector3(0f, 0.05f, -32.35f), 0f, 8);
        await Tap(InputActions.Jump, 1);
        await Frames(20);
        ReleaseAll();
        await Frames(10);
        bool refused = P.Movement.MantleCount == mantlesOff;
        LiveTuning.Reset("move.ledge_magnet");
        float dot15 = Mathf.Cos(Mathf.DegToRad(15f));
        float dot40 = Mathf.Cos(Mathf.DegToRad(40f));
        bool angle = !WallRunSurface.AngleOk(dot15, 0.25f)
                     && WallRunSurface.AngleOk(dot40, 0.25f)
                     && !WallRunSurface.AngleOk(dot40, 0f);
        Check(pulled && refused && angle && Mathf.IsEqualApprox(LiveTuning.Get("move.ledge_magnet"), 0.35f),
            "v7.5 N3 ER-2 Magnet 0.35 catches a ledge 0.20 m past the bare reach. Forgive 0.25 opens 40 degrees off the normal and still refuses 15",
            $"pulled={pulled} refused={refused} angle={angle} rise={P.Movement.LastMantleRise:0.00}", "movement");

        var pad = SpawnBox("N3NoLand", new Vector3(50f, 0.2f, -50f), new Vector3(1.2f, 0.4f, 1.2f), wall: false);
        pad.AddToGroup(WallRunSurface.NoLanding);
        await Frames(2);
        await Place(new Vector3(50f, 0.5f, -50f), 0f, 4);
        for (int i = 0; i < 30; i++) await Frame();
        float off = Flat(P.GlobalPosition - new Vector3(50f, 0f, -50f)).Length();
        bool left = off > 0.7f || P.GlobalPosition.Y < 0.15f;
        Check(left,
            "v7.5 N3 F9 A no-landing top cannot be rested on",
            $"off={off:0.00} y={P.GlobalPosition.Y:0.00}", "movement");

        int runs = P.Movement.WallRunCount;
        P.DebugUi.SetChildMode(true);
        await Frames(3);
        await Place(new Vector3(8f, 0.05f, -20f), 0f, 8);
        float feet = P.GlobalPosition.Y;
        float kidTop = feet;
        Input.ActionPress(InputActions.Jump);
        for (int i = 0; i < 40; i++)
        {
            await Frame();
            if (P.GlobalPosition.Y > kidTop) kidTop = P.GlobalPosition.Y;
        }
        ReleaseAll();
        bool kid = P.Movement.ParkourLocked && Mathf.IsEqualApprox(P.Movement.CarryFraction, 0f)
                   && kidTop - feet <= LiveTuning.Get("jump.kid_height", Constants.KidJumpHeight) + 0.05f
                   && P.Movement.WallRunCount == runs;
        P.DebugUi.SetChildMode(false);
        await Frames(3);
        Check(kid && Mathf.IsEqualApprox(P.Movement.CarryFraction, 0.5f),
            "v7.5 N3 KID-1 The kid jump stays at 1.2 m, wall-run stays locked, and momentum carry stays 0",
            $"rise={kidTop - feet:0.00} runs={P.Movement.WallRunCount - runs} carry={P.Movement.CarryFraction:0.00}", "movement");

        StoryFlags.Clear();
        bool floor = !P.Movement.ParkourLocked && P.Movement.CrouchGate == null && InputMap.HasAction(InputActions.Dodge) && InputMap.HasAction(InputActions.Jump);
        await Place(new Vector3(8f, 0.05f, -24f), 0f, 6);
        int jumps = P.Movement.JumpCount;
        Input.ActionPress(InputActions.MoveForward);
        Input.ActionPress(InputActions.Sprint);
        await Frames(20);
        bool sprinted = P.Movement.HorizontalSpeed > LiveTuning.RunSpeed;
        Input.ActionPress(InputActions.Jump);
        await Frames(8);
        ReleaseAll();
        bool jumped = P.Movement.JumpCount > jumps;
        Check(floor && sprinted && jumped,
            "v7.5 N3 A4c Sprint, jump, and dodge stay on the move floor. Wall-run is the child lock. Dash is the Lightstep power",
            $"floor={floor} sprint={sprinted} jump={jumped} locked={P.Movement.ParkourLocked}", "movement");

        await Place(new Vector3(-62f, 0.05f, 21f), 0f, 20);
        float groundY = P.GlobalPosition.Y;
        float[] probeH = { 5.5f, 5.9f, 6.0f, 6.1f, 7.5f, 8.0f };
        var outcome = new System.Text.StringBuilder();
        outcome.Append($"feet={groundY:0.00} ");
        bool measured = true;
        for (int i = 0; i < probeH.Length; i++)
        {
            float h = probeH[i];
            var wall = SpawnBox($"WrMeasure{h:0.0}", new Vector3(-62f, groundY + h * 0.5f, 14f), new Vector3(3f, h, 2f));
            await Frames(3);
            int r0 = P.Movement.StickRunUps, v0 = P.Movement.StickVaults;
            bool expectClimb = h <= 6f;
            var run = await StickRun(-62f, frames: expectClimb ? 280 : 400);
            bool ranUp = run.stuck && P.Movement.StickRunUps == r0 + 1 && P.Movement.StickVaults >= v0 + 1 && !run.slid;
            bool slide = run.stuck && run.slid && P.Movement.StickRunUps == r0;
            string kind = ranUp ? "climb" : slide ? "stick-and-slide" : "other";
            if (expectClimb != ranUp || (!expectClimb && !slide)) measured = false;
            if (outcome.Length > 0) outcome.Append(" | ");
            outcome.Append($"{h:0.0} {kind} top={P.Movement.LastStickTopAbove:0.00} maxY={run.maxY:0.00}");
            wall.QueueFree();
            await Frames(2);
        }
        Check(measured,
            "v7.5 WR-1 Measured from the feet: 6.0 m climbs, 6.1 m and taller stick and slide. The cap ray was not changed",
            outcome.ToString(), "movement");

        w6.QueueFree(); w8.QueueFree(); ledge.QueueFree(); pad.QueueFree(); climb.QueueFree();
        bare.Free(); marked.Free();
        await Frames(2);
    }
}
