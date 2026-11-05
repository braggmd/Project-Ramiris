using System.Threading.Tasks;
using Godot;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v6.2.1 head-on wall stick / hold-jump run-up (Oriid via Duke). Tag: movement.</summary>
public partial class CoreLoopTest
{
    const float StickFaceZ = 15f;

    /// <summary>Run head-on at a wall (face z = 15) from z 21, jump at z 18.2 and HOLD jump. Optional: release after the
    /// stick starts and press again (kick). yaw = facing (0 = straight at the wall).</summary>
    async Task<(float maxY, bool stuck, bool slid, float zKick, float zEnd, float minYDuringSlide)> StickRun(float x, float yaw = 0f, bool kick = false, int frames = 260, float startZ = 21f)
    {
        var start = new Vector3(x, 0.05f, startZ);
        if (yaw != 0f) start = new Vector3(x - Mathf.Sin(yaw) * 0f, 0.05f, startZ);
        await Place(start, yaw, 15);
        Input.ActionPress(InputActions.MoveForward);
        var m = P.Movement;
        float maxY = 0f, zKick = 0f, slideTopY = -1f; bool jumped = false, stuck = false, slid = false, kicked = false;
        for (int i = 0; i < frames; i++)
        {
            await Frame();
            var pos = P.GlobalPosition; maxY = Mathf.Max(maxY, pos.Y);
            if (!jumped && pos.Z <= 18.2f) { jumped = true; Input.ActionPress(InputActions.Jump); continue; }
            if (m.State == MoveState.WallStick) stuck = true;
            if (m.IsStickSliding) { slid = true; if (slideTopY < 0f) slideTopY = pos.Y; }
            if (kick && stuck && !kicked)
            {
                await Frames(4); Input.ActionRelease(InputActions.Jump); await Frames(3);
                zKick = P.GlobalPosition.Z; await Tap(InputActions.Jump, 2); kicked = true; await Frames(20);
                break;
            }
            if (jumped && i > 60 && m.State == MoveState.Grounded) break;
        }
        float zEnd = P.GlobalPosition.Z, yEnd = P.GlobalPosition.Y;
        ReleaseAll(); await Frames(20);
        return (maxY, stuck, slid, zKick, zEnd, slideTopY < 0f ? -1f : slideTopY - yEnd);
    }

    async Task V62MovementTests()
    {
        var m = P.Movement;
        var w4 = SpawnBox("V62Wall4m", new Vector3(-57f, 2f, 14f), new Vector3(3f, 4f, 2f));
        var w6 = SpawnBox("V62Wall6m", new Vector3(-62f, 3f, 14f), new Vector3(3f, 6f, 2f));
        var w8 = SpawnBox("V62Wall8m", new Vector3(-67f, 4f, 14f), new Vector3(3f, 8f, 2f));
        await Frames(3);

        int s0 = m.StickCount, r0 = m.StickRunUps, v0 = m.StickVaults;
        var a = await StickRun(-57f);
        bool top4 = P.GlobalPosition.Y > 3.9f || a.maxY > 3.9f;
        Check(a.stuck && m.StickCount == s0 + 1 && m.StickRunUps == r0 + 1 && m.StickVaults == v0 + 1 && top4,
            "v6.2.1 (Oriid) Head-on run + HOLD jump into a 4 m wall: brief stick, run up the wall, mantle on top",
            $"stick+{m.StickCount - s0} runups+{m.StickRunUps - r0} vaults+{m.StickVaults - v0} ledge above feet {m.LastStickTopAbove:0.00} m, max y {a.maxY:0.00}", "movement");

        s0 = m.StickCount; r0 = m.StickRunUps; v0 = m.StickVaults;
        var b = await StickRun(-62f);
        bool top6 = a.maxY >= 0f && (P.GlobalPosition.Y > 5.9f || b.maxY > 5.9f);
        Check(b.stuck && m.StickRunUps == r0 + 1 && m.StickVaults == v0 + 1 && top6 && m.LastStickTopAbove <= Constants.WallRunUpMaxHeight + 0.01f,
            "v6.2.1 Hold-jump run-up onto a 6.0 m wall (WallRunUpMaxHeight 6.0, Oriid canon) mantles on top",
            $"runups+{m.StickRunUps - r0} vaults+{m.StickVaults - v0} ledge {m.LastStickTopAbove:0.00} m max y {b.maxY:0.00}", "movement");

        s0 = m.StickCount; r0 = m.StickRunUps; v0 = m.StickVaults; int sl0 = m.StickSlides;
        var c = await StickRun(-67f, frames: 400);
        Check(c.stuck && c.slid && m.StickSlides == sl0 + 1 && m.StickRunUps == r0 && m.StickVaults == v0 && c.maxY < 5f && P.GlobalPosition.Y < 0.5f && c.minYDuringSlide > 0.3f,
            "v6.2.1 8 m wall (above 6 m): stick, then slow slide down, no run-up / mantle (Oriid canon)",
            $"stuck={c.stuck} slid={c.slid} ledge={m.LastStickTopAbove:0.00} max y {c.maxY:0.00} slid down {c.minYDuringSlide:0.00} m", "movement");

        int k0 = m.StickKicks, wk0 = m.WallKickCount;
        var k = await StickRun(-67f, kick: true);
        Check(k.stuck && m.StickKicks == k0 + 1 && m.WallKickCount == wk0 + 1 && k.zEnd > k.zKick + 0.8f,
            "v6.2.1 During the stick: release + press jump = wall kick away from the wall (counts as a wall kick, so it chains)",
            $"kicks+{m.StickKicks - k0} wallkicks+{m.WallKickCount - wk0} z {k.zKick:0.00} -> {k.zEnd:0.00}", "movement");

        // side-on: run at 60 deg off the normal into a long wall (contact guaranteed), jump held -> no head-on stick, wall-run still works
        var side = SpawnBox("V62SideWall", new Vector3(-60f, 2f, -10f), new Vector3(1f, 4f, 24f));   // face x = -59.5, normal +X
        await Frames(3);
        s0 = m.StickCount; int wr0 = m.WallRunCount;
        await Place(new Vector3(-55f, 0.05f, 4f), Mathf.DegToRad(30f), 15);   // heading (-0.5, 0, -0.87): 60 deg off the wall normal
        Input.ActionPress(InputActions.MoveForward);
        bool jumpedA = false; float minGap = 99f;
        for (int i = 0; i < 150; i++)
        {
            await Frame();
            if (P.GlobalPosition.Z < 1.5f && P.GlobalPosition.Z > -21.5f && P.GlobalPosition.Y < 3.2f && P.GlobalPosition.X > -59.6f) minGap = Mathf.Min(minGap, P.GlobalPosition.X - (-59.5f) - m.CapRadius);   // only alongside the wall
            if (!jumpedA && P.GlobalPosition.X <= -57.3f) { jumpedA = true; Input.ActionPress(InputActions.Jump); }
        }
        ReleaseAll(); await Frames(20);
        side.QueueFree();
        Check(jumpedA && minGap < 0.15f && minGap > -0.1f && m.StickCount == s0 && m.WallRunCount > wr0,
            "v6.2.1 Side-on (60 deg) into a long wall with jump held: contact made, NO head-on stick; the side-on wall-run still triggers (it can auto-clamber over the 4 m top, as before)",
            $"jumped={jumpedA} closest gap {minGap:0.00} m sticks+{m.StickCount - s0} wall-runs+{m.WallRunCount - wr0}", "movement");

        // kid: no run-up (parkour locked, 1.2 m climb kept)
        P.DebugUi.SetChildMode(true); await Frames(3);
        s0 = m.StickCount;
        var kid = await StickRun(-57f, frames: 200);
        P.DebugUi.SetChildMode(false); await Frames(3);
        Check(m.StickCount == s0 && !kid.stuck && kid.maxY < 2.0f && P.GlobalPosition.Y < 0.5f,
            "v6.2.1 Kid: no wall stick / 6 m run-up (keeps the 1.2 m climb limit)",
            $"sticks+{m.StickCount - s0} max y {kid.maxY:0.00}", "movement");

        w4.QueueFree(); w6.QueueFree(); w8.QueueFree();
        await Frames(3);
        // merged run-up: sprint, jump within 1.2 m of a 5.5 m wall, HOLD -> old run-up hands off and mantles on top
        var w55 = SpawnBox("V62Wall55", new Vector3(-62f, 2.75f, 14f), new Vector3(3f, 5.5f, 2f));
        await Frames(3);
        int ru0 = m.RunUpCount, ho0 = m.RunUpHandoffs, mc0 = m.MantleCount; float maxY55 = 0f; bool jumpedS = false;
        await Place(new Vector3(-62f, 0.05f, 24f), 0f, 15);
        Input.ActionPress(InputActions.MoveForward); await Tap(InputActions.Sprint);
        for (int i = 0; i < 260; i++)
        {
            await Frame();
            maxY55 = Mathf.Max(maxY55, P.GlobalPosition.Y);
            if (!jumpedS && P.GlobalPosition.Z - 15f <= m.CapRadius + 1.0f) { jumpedS = true; Input.ActionPress(InputActions.Jump); }
            if (jumpedS && i > 60 && m.State == MoveState.Grounded) break;
        }
        float y55 = P.GlobalPosition.Y;
        ReleaseAll(); await Frames(20);
        w55.QueueFree(); await Frames(2);
        Check(jumpedS && m.RunUpCount == ru0 + 1 && m.MantleCount > mc0 && y55 > 5.4f,
            "v6.2.1 Merged run-up: sprint, jump within 1.2 m of a 5.5 m wall and HOLD -> sprint run-up (hands off to the held-jump run-up at its cap when needed) and mantles on top",
            $"run-ups+{m.RunUpCount - ru0} handoffs+{m.RunUpHandoffs - ho0} mantles+{m.MantleCount - mc0} feet {y55:0.00} max {maxY55:0.00}", "movement");
    }
}

public partial class CoreLoopTest
{
    /// <summary>v6.2.1 (Oriid t97u) Test Grounds entry on the title and pause menus -> DebugRoom hub, Quit to Title back.</summary>
    async Task V62MenuTests()
    {
        UI.TitleScreen.DryRun = true; SceneSwitcher.DryRun = true;
        var title = GD.Load<PackedScene>(SceneSwitcher.TitlePath).Instantiate<UI.TitleScreen>();
        AddChild(title); await Frames(4);
        int r0 = SceneSwitcher.TestGroundsRequests;
        bool hasEntry = title.TestGrounds != null && title.TestGrounds.Text.ToUpper().Contains("TEST GROUNDS") && title.TestGrounds.Visible && !title.TestGrounds.Disabled;
        title.TestGrounds?.EmitSignal(Godot.BaseButton.SignalName.Pressed); await Frames(2);
        bool titleGo = title.LastRequest == "testgrounds" && SceneSwitcher.TestGroundsRequests == r0 + 1
                       && SceneSwitcher.Instance?.LastRequested == SceneSwitcher.TestGroundsPath && SceneSwitcher.TestGroundsPath == Remiris.Debugging.DebugRoom.ScenePath
                       && UI.DebugMenu.PendingCheckpoint == "Checkpoint_DbgHub";
        title.QueueFree(); await Frames(2);
        bool pauseEntry = P.PauseUi.TestGrounds != null && P.PauseUi.TestGrounds.Text.ToUpper().Contains("TEST GROUNDS");
        P.PauseUi.Open(); await Frames(2);
        P.PauseUi.TestGrounds?.EmitSignal(Godot.BaseButton.SignalName.Pressed); await Frames(2);
        bool pauseGo = SceneSwitcher.TestGroundsRequests == r0 + 2 && !P.PauseUi.IsOpen && !GetTree().Paused && SceneSwitcher.Instance?.LastRequested == SceneSwitcher.TestGroundsPath;
        // "load" it: the DebugRoom with its own player consumes the pending checkpoint and lands on the hub
        var room = GD.Load<PackedScene>(SceneSwitcher.TestGroundsPath).Instantiate<Node3D>();
        var holder = new Node3D(); AddChild(holder); holder.Position = new Vector3(400f, 0f, 400f);
        holder.AddChild(room); await Frames(8);
        var rp = room.GetNodeOrNull<Remiris.Player.PlayerController>("Player");
        var hub = room.FindChild("Checkpoint_DbgHub", true, false) as Node3D;
        float dist = rp != null && hub != null ? new Vector3(rp.GlobalPosition.X - hub.GlobalPosition.X, 0f, rp.GlobalPosition.Z - hub.GlobalPosition.Z).Length() : 99f;
        bool landed = dist < 1.0f && UI.DebugMenu.PendingCheckpoint == null;
        // back: Quit to Title from the room's pause menu
        bool back = false;
        if (rp != null) { rp.PauseUi.Open(); await Frames(2); rp.PauseUi.DoQuitToTitle(); await Frames(2); back = SceneSwitcher.Instance?.LastRequested == SceneSwitcher.TitlePath && !rp.PauseUi.IsOpen; }
        holder.QueueFree(); await Frames(3);
        UI.TitleScreen.DryRun = false; SceneSwitcher.DryRun = false; UI.DebugMenu.PendingCheckpoint = null; GetTree().Paused = false;
        Check(hasEntry && titleGo && pauseEntry && pauseGo && landed && back,
            "v6.2.1 (Oriid t97u) TEST GROUNDS on the title and pause menus loads the Muster Yard / DebugRoom (SceneSwitcher.TestGroundsPath) at Checkpoint_DbgHub; Quit to Title returns",
            $"title entry={hasEntry} go={titleGo}; pause entry={pauseEntry} go={pauseGo}; landed {dist:0.00} m from hub={landed}; back to title={back}", "debug");
    }
}
