using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Coop;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tests;

/// <summary>v9 co-op C1 (OPTION): the real player controller once per seat, each on its own pad. Tag: coop.</summary>
public partial class CoreLoopTest
{
    async Task CoopSeatTests()
    {
        // ---- the InputMap: seat 2 gets its own copy on pad 2, seat 1 keeps pad 1, End() puts everything back
        string Snapshot() => string.Join("|", InputMap.GetActions().Select(a => a.ToString()).OrderBy(a => a)
            .Select(a => a + ":" + string.Join(",", InputMap.ActionGetEvents(a).Select(e => e.AsText() + "@" + e.Device).OrderBy(x => x))));
        string before = Snapshot();
        bool keysWas = CoopInput.KeyboardSeat2;
        CoopInput.KeyboardSeat2 = true;   // the couch-test keyboard block (the yard turns it on; Remote Play leaves it off)
        CoopInput.Begin();
        var p2Jump = InputMap.HasAction("p2_Jump") ? InputMap.ActionGetEvents("p2_Jump").ToList() : new();
        bool p2Pad = p2Jump.OfType<InputEventJoypadButton>().Any() && p2Jump.OfType<InputEventJoypadButton>().All(e => e.Device == 1)
                     && p2Jump.OfType<InputEventKey>().Any(k => k.PhysicalKeycode == Key.Enter);
        bool p1Pad = InputMap.ActionGetEvents(InputActions.Jump).OfType<InputEventJoypadButton>().All(e => e.Device == 0)
                     && InputMap.ActionGetEvents(InputActions.MoveLeft).OfType<InputEventJoypadMotion>().All(e => e.Device == 0);
        bool keysMoved = !InputMap.GetActions().Where(a => !a.ToString().StartsWith("p2_")).SelectMany(a => InputMap.ActionGetEvents(a))
            .OfType<InputEventKey>().Any(k => k.PhysicalKeycode is Key.I or Key.J or Key.K or Key.L);
        bool route = CoopInput.EventFor(1, new InputEventJoypadButton { Device = 1 }) && !CoopInput.EventFor(0, new InputEventJoypadButton { Device = 1 })
                     && CoopInput.EventFor(0, new InputEventJoypadButton { Device = 0 }) && CoopInput.EventFor(1, new InputEventKey { PhysicalKeycode = Key.I })
                     && !CoopInput.EventFor(0, new InputEventKey { PhysicalKeycode = Key.I }) && CoopInput.EventFor(0, new InputEventMouseMotion())
                     && !CoopInput.EventFor(1, new InputEventMouseMotion()) && CoopInput.Act(1, "ui_accept") == "ui_accept";
        bool hudAction = InputMap.HasAction(Constants.CoopHudAction) && InputMap.HasAction("p2_" + Constants.CoopHudAction);
        CoopInput.End();
        // the HUD action itself stays once made (it is a plain extra action); everything else must match exactly
        string SansHud(string s) => string.Join("|", s.Split('|').Where(x => !x.StartsWith(Constants.CoopHudAction + ":")));
        bool restored = SansHud(Snapshot()) == SansHud(before);
        Check(p2Pad && p1Pad && keysMoved && route && hudAction && restored,
            "coop C1 seat 2 reads its own copy of every action on pad 2 (keyboard IJKL/Enter), seat 1 keeps pad 1 and the mouse, and leaving co-op puts the input map back",
            $"p2Pad={p2Pad} p1Pad={p1Pad} keysMoved={keysMoved} route={route} hud={hudAction} restored={restored}", "coop");

        // ---- two real players: each moves on its own input only; the roster answers 'seat 1' and 'nearest'
        if (P == null) return;
        ReleaseAll();
        CoopInput.Begin();
        var p2 = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        p2.Name = "CoopSeat2"; p2.Seat = 1;
        P.GetParent().AddChild(p2);
        var hud2 = p2.GetNodeOrNull<CanvasLayer>("Hud"); if (hud2 != null) hud2.Visible = false;
        p2.GlobalPosition = P.GlobalPosition + new Vector3(6f, 0.5f, 0f);
        P.Velocity = Vector3.Zero;
        await Frames(30);
        var a0 = P.GlobalPosition; var b0 = p2.GlobalPosition;
        Input.ActionPress("p2_" + InputActions.MoveForward);
        await Frames(30);
        Input.ActionRelease("p2_" + InputActions.MoveForward);
        var a1 = P.GlobalPosition; var b1 = p2.GlobalPosition;
        bool p2Moves = Flat(b1 - b0).Length() > 1f && Flat(a1 - a0).Length() < 0.2f;
        await Frames(20);
        a0 = P.GlobalPosition; b0 = p2.GlobalPosition;
        Input.ActionPress(InputActions.MoveForward);
        await Frames(30);
        Input.ActionRelease(InputActions.MoveForward);
        a1 = P.GlobalPosition; b1 = p2.GlobalPosition;
        bool p1Moves = Flat(a1 - a0).Length() > 1f && Flat(b1 - b0).Length() < 0.2f;
        // the co-op camera owns each heading; the look stick feeds a turn back to the rig instead of turning the body
        p2.CoopYaw = () => 1.0f;
        Input.ActionPress("p2_" + InputActions.LookRight, 1f);
        await Frames(10);
        Input.ActionRelease("p2_" + InputActions.LookRight);
        float turn = p2.TakeCoopTurn();
        bool heading = Mathf.Abs(Mathf.AngleDifference(p2.Rotation.Y, 1.0f)) < 0.01f && turn < -0.05f;
        p2.CoopYaw = null;
        var roster = PlayableRoster.Players(GetTree());
        bool rosterOk = roster.Count >= 2 && roster[0] == P && PlayableRoster.Seat1(GetTree()) == P
                        && PlayableRoster.NearestPlayer(GetTree(), p2.GlobalPosition) == p2 && p2.Slot == ActorSlot.P2 && P.Slot == ActorSlot.P1
                        && PlayerSlots.Local.Body == P;
        bool hudSeat = !P.CoopHudHeld && !p2.CoopHudHeld;
        Input.ActionPress("p2_" + Constants.CoopHudAction);
        await Frames(1);
        hudSeat &= p2.CoopHudHeld && !P.CoopHudHeld;
        Input.ActionRelease("p2_" + Constants.CoopHudAction);
        p2.QueueFree();
        await Frames(2);
        CoopInput.End();
        CoopInput.KeyboardSeat2 = keysWas;
        ReleaseAll();
        Check(p2Moves && p1Moves && heading && rosterOk && hudSeat,
            "coop C1 two real player controllers each move only on their own seat's input; the co-op camera owns the heading; seat 1 stays the story player and foes find the nearer one",
            $"p2Moves={p2Moves} p1Moves={p1Moves} heading={heading} (turn {turn:0.00}) roster={rosterOk} hud={hudSeat}", "coop");
    }

}
