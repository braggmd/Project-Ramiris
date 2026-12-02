using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Coop;

/// <summary>
/// C2 (v9 co-op, OPTION): player 2 joins and leaves at safe points. Pad 2 Start (or F11) asks to join; holding pad 2
/// Start for a second (or F11 again) asks to leave. A request waits until the moment is safe: seat 1 is alive, not in
/// combat, not in a cutscene, and not in a child segment (Moddz's child-in-co-op rules are not built yet). Joining puts
/// seat 2 beside seat 1 in the companion slot, turns on the split camera, seat 2's HUD, the assists, the guest ledger
/// and the tougher foes. Leaving writes the guest's save and puts the solo game back exactly as it was.
/// </summary>
public partial class CoopSession : Node
{
    public PlayerController P1 { get; private set; }
    public PlayerController P2 { get; private set; }
    public DynamicSplitCamera Rig { get; private set; }
    public CoopSeatHud SeatHud { get; private set; }
    public GuestSession Guest { get; private set; }
    public CoopAssists Assists { get; private set; }
    public bool Joined => P2 != null && IsInstanceValid(P2);
    public bool JoinPending { get; private set; }
    public bool LeavePending { get; private set; }
    public string LastRefusal { get; private set; } = "";
    public int Joins { get; private set; }
    public int Leaves { get; private set; }
    /// <summary>Where the guest's save goes (GuestProfile JSON). The coop yard and the real game set their own.</summary>
    public string GuestSavePath = GuestSaves.DefaultPath;
    public System.Func<bool> ScriptedHudA, ScriptedHudB;
    float _startHeld;
    bool _startWas, _f11Was;

    public static CoopSession Make(PlayerController seat1)
    {
        CoopInput.Begin();
        return new CoopSession { Name = "CoopSession", P1 = seat1 };
    }

    /// <summary>Null when it is safe to join or leave, else why not.</summary>
    public static string Unsafe(PlayerController p1)
    {
        if (p1 == null || !IsInstanceValid(p1)) return "no host";
        if (p1.Health.IsDead) return "player 1 is down";
        if (p1.CutsceneLock) return "a scene is playing";
        if (p1.ChildMode) return "child segment";
        if (p1.InCombat) return "in combat";
        return null;
    }

    public void RequestJoin() { if (!Joined) { JoinPending = true; LeavePending = false; } }
    public void RequestLeave() { if (Joined) { LeavePending = true; JoinPending = false; } }

    public override void _PhysicsProcess(double delta)
    {
        float d = (float)delta;
        bool start = Input.IsActionPressed(CoopInput.Act(1, InputActions.ReleaseMouse));
        bool f11 = Input.IsPhysicalKeyPressed(Key.F11);
        if (!Joined && start && !_startWas) RequestJoin();
        if (Joined) { _startHeld = start ? _startHeld + d : 0f; if (_startHeld >= Constants.CoopLeaveHold) { RequestLeave(); _startHeld = 0f; } }
        if (f11 && !_f11Was) { if (Joined) RequestLeave(); else RequestJoin(); }
        _startWas = start; _f11Was = f11;

        if (!JoinPending && !LeavePending) return;
        var why = Unsafe(P1);
        if (why != null) { if (LastRefusal != why) P1?.Post($"Co-op: waiting ({why})"); LastRefusal = why; return; }
        LastRefusal = "";
        if (JoinPending) Join();
        else if (LeavePending) Leave();
    }

    /// <summary>Joins now, skipping the safe-point wait (the coop yard starts with both players in).</summary>
    public void JoinNow() { if (!Joined) Join(); }

    void Join()
    {
        JoinPending = false;
        var p2 = GD.Load<PackedScene>(CoopYard.PlayerScenePath).Instantiate<PlayerController>();
        p2.Name = "Player2"; p2.Seat = 1;
        P1.GetParent().AddChild(p2);
        var side = P1.GlobalBasis.X; side.Y = 0f;
        p2.GlobalPosition = P1.GlobalPosition + side.Normalized() * 2f;
        P2 = p2;
        Rig = new DynamicSplitCamera { Name = "CoopCamera" };
        AddChild(Rig);
        Rig.Bind(P1, P2, P1.Rotation.Y);
        P1.CoopYaw = () => Rig.YawA; P2.CoopYaw = () => Rig.YawB;
        Rig.HudHeldA = () => (ScriptedHudA?.Invoke() ?? false) || P1.CoopHudHeld;
        Rig.HudHeldB = () => (ScriptedHudB?.Invoke() ?? false) || (Joined && P2.CoopHudHeld);
        SeatHud = CoopSeatHud.Attach(this, P1, P2, Rig);
        Guest = new GuestSession(P2, GuestProfile.Read(GuestSavePath) ?? new GuestProfile { ProfileId = "local-guest" }, Remiris.AI.StealthTuning.Mode.ToString());
        Assists = new CoopAssists { Name = "CoopAssists", Guest = Guest };
        Assists.Seats[0] = P1; Assists.Seats[1] = P2;
        AddChild(Assists);
        CoopFoes.Enable(GetTree());
        GuestSaves.Live = this;
        Joins++;
        P1.Post("Player 2 joined");
    }

    void Leave()
    {
        LeavePending = false;
        if (GuestSaves.Live == this) GuestSaves.Live = null;
        Guest?.End();
        Guest?.Profile.Write(GuestSavePath);
        CoopFoes.Disable();
        Assists?.QueueFree(); Assists = null;
        SeatHud?.QueueFree(); SeatHud = null;
        if (Rig != null) { Rig.CamA.Current = false; Rig.QueueFree(); Rig = null; }
        P1.CoopYaw = null;
        P1.Cam?.Camera?.MakeCurrent();
        P2.QueueFree(); P2 = null;
        Leaves++;
        P1.Post("Player 2 left. Their XP and loot are saved.");
    }

    public override void _ExitTree()
    {
        if (GuestSaves.Live == this) GuestSaves.Live = null;
        if (Joined) { Guest?.End(); Guest?.Profile.Write(GuestSavePath); P2.QueueFree(); P2 = null; }
        if (IsInstanceValid(P1)) P1.Cam?.Camera?.MakeCurrent();
        CoopFoes.Disable();
        if (IsInstanceValid(P1)) P1.CoopYaw = null;
        CoopInput.End();
    }

    /// <summary>Turn tick from each seat's look input to its view.</summary>
    public override void _Process(double delta)
    {
        if (Joined && Rig != null) Rig.Turn(P1.TakeCoopTurn() * Constants.CoopTurnSpeed, P2.TakeCoopTurn() * Constants.CoopTurnSpeed);
    }
}
