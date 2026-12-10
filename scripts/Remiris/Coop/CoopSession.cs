using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Coop;

/// <summary>
/// C2 (v9 co-op, OPTION): player 2 joins and leaves at safe points. Start on any pad player 1 is not using (or F11)
/// asks to join with that pad; holding player 2's Start for a second (or F11 again) asks to leave. A pad that disconnects
/// leaves the same way. Co-op input (CoopInput) is on only while player 2 is in. A request waits until the moment is safe: seat 1 is alive, not in
/// combat, not in a cutscene, and not in a child segment (Moddz's child-in-co-op rules are not built yet). Joining puts
/// seat 2 beside seat 1 in the companion slot, turns on the split camera, seat 2's HUD, the assists, the guest ledger
/// and the tougher foes. Leaving writes the guest's save and puts the solo game back exactly as it was.
/// </summary>
public partial class CoopSession : Node
{
    public PlayerController P1 { get; private set; }
    public PlayerController P2 { get; private set; }
    public DynamicSplitCamera Rig { get; private set; }
    public CoopInteract Interact { get; private set; }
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
    Vector3 _p1Was;
    float _p2Down = -1f;
    public int Follows { get; private set; }
    public int P2Downs { get; private set; }
    // ---- revive and tether (v9 co-op, OPTION)
    readonly float[] _down = { -1f, -1f }, _hold = new float[2];
    public bool Downed(int seat) => _down[seat] >= 0f;
    public float ReviveProgress(int seat) => _hold[seat] / Constants.CoopReviveHold;
    public int Revives { get; private set; }
    public int P1Downs { get; private set; }
    public int TetherPulls { get; private set; }
    public int TetherWarns { get; private set; }
    public CoopTether.State Tether { get; private set; }
    /// <summary>The tether is off in the city (its 48 m cells are not tethered). The world level sets this.</summary>
    public static System.Func<Vector3, bool> InCity;
    PlayerController Seat(int s) => s == 0 ? P1 : P2;
    /// <summary>A spot beside player 1 for player 2 (joining, following a teleport, getting up).</summary>
    public Vector3 Beside()
    {
        var side = P1.GlobalBasis.X; side.Y = 0f;
        return P1.GlobalPosition + (side.LengthSquared() > 0.01f ? side.Normalized() : Vector3.Right) * 2f;
    }
    bool _startWas, _f11Was;

    /// <summary>`--coop`: drop-in co-op in the normal game (C4 prep). Off by default until the first Steam build.</summary>
    public static bool DropInEnabled => System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--coop") >= 0;
    public static CoopSession Make(PlayerController seat1) => new() { Name = "CoopSession", P1 = seat1 };

    // ---- C4 drop-in by pad (Steam Remote Play Together hands a remote friend's controller to the game as a new local pad)
    /// <summary>The pad player 1 last used, or -1 when their last input was keyboard or mouse.</summary>
    public int Seat1Pad { get; private set; } = Input.GetConnectedJoypads().Count > 0 ? Input.GetConnectedJoypads()[0] : -1;
    /// <summary>The pad that will drive player 2 on the next join.</summary>
    public int Seat2Pad { get; private set; } = 1;
    public string LastDropIn { get; private set; } = "";

    public override void _Input(InputEvent e)
    {
        if (Joined) return;
        if (e is InputEventKey or InputEventMouseButton) { Seat1Pad = -1; return; }
        if (e is InputEventMouseMotion mm && mm.Relative.LengthSquared() > 4f) { Seat1Pad = -1; return; }
        if (e is InputEventJoypadButton jb && jb.Pressed)
        {
            if (jb.ButtonIndex == JoyButton.Start && jb.Device != Seat1Pad)
            {   // Start on a pad player 1 is not using: that pad joins as player 2 (and does not open the pause menu)
                Seat2Pad = jb.Device;
                LastDropIn = $"pad {jb.Device} joins; player 1 on {(Seat1Pad < 0 ? "keyboard and mouse" : "pad " + Seat1Pad)}";
                RequestJoin();
                GetViewport().SetInputAsHandled();
                return;
            }
            Seat1Pad = jb.Device;
        }
        else if (e is InputEventJoypadMotion jm && Mathf.Abs(jm.AxisValue) > 0.5f) Seat1Pad = jm.Device;
    }

    void OnJoy(long device, bool connected)
    {
        if (!connected && Joined && device == CoopInput.PadOf[1]) { RequestLeave(); P1?.Post(CoopText.P2PadLeft); }
    }
    public override void _EnterTree() => Input.JoyConnectionChanged += OnJoy;
    /// <summary>Fixes the pads before a join (the coop yard: pad 1 is player 1, pad 2 is player 2).</summary>
    public void SetPads(int seat1Pad, int seat2Pad) { Seat1Pad = seat1Pad; Seat2Pad = seat2Pad; }
    /// <summary>Tests: a pad dropping out.</summary>
    public void DebugJoy(int device, bool connected) => OnJoy(device, connected);

    /// <summary>Null when it is safe to join or leave, else why not.</summary>
    public static string Unsafe(PlayerController p1)
    {
        if (p1 == null || !IsInstanceValid(p1)) return "no host";
        if (p1.Health.IsDead) return "player 1 is down";
        if (p1.CutsceneLock) return "a scene is playing";
        if (p1.ChildMode && InFestival()) return "child segment";
        if (p1.InCombat && !KeeperBetweenMoves(p1)) return "in combat";
        return null;
    }

    /// <summary>Oriid 12/09: the Festival beat is played alone. Player 2 joins after it, from Lockdown on, as their own
    /// character; while the story keeps player 1 a child (Lockdown, the errands), seat 2 is a child too.
    /// Later (parked): a co-op lobby before the game and a second Prologue path for player 2.</summary>
    public static bool InFestival()
    {
        var fc = Remiris.Levels.FestivalCourse.Live;
        if (fc != null && IsInstanceValid(fc) && fc.IsInsideTree() && !fc.Done) return true;
        var pd = Remiris.AI.PrologueDirector.Instance;
        return pd != null && IsInstanceValid(pd) && pd.Active;
    }

    /// <summary>Seat 2 matches player 1's age (child through Lockdown and the errands, grown after the time skip).</summary>
    void SyncAge()
    {
        if (!Joined || P1 == null || P2 == null || !IsInstanceValid(P1) || !IsInstanceValid(P2)) return;
        if (P2.ChildMode != P1.ChildMode) P2.SetChildMode(P1.ChildMode);
    }

    /// <summary>v9 co-op polish: a Keeper fight can take minutes, so a player may drop in or out of one, but only between
    /// its moves (never mid-swing). Ordinary fights still wait for the lull.</summary>
    public static bool KeeperBetweenMoves(PlayerController p1)
    {
        if (p1 == null || !p1.IsInsideTree()) return false;
        bool any = false;
        foreach (var n in p1.GetTree().GetNodesInGroup(Remiris.Story.BossMoves.FightGroup))
            if (n is Remiris.Story.BossMoves m && m.FightOn && m.Body.GlobalPosition.DistanceTo(p1.GlobalPosition) <= m.ArenaReach + 20f)
            { any = true; if (m.Now != Remiris.Story.BossMoves.Step.Idle) return false; }
        return any;
    }

    /// <summary>The Keeper fight the co-op view frames (the nearest live one), or null.</summary>
    (Vector3 at, float radius)? KeeperArena()
    {
        if (!IsInsideTree() || P1 == null || !IsInstanceValid(P1)) return null;
        Remiris.Story.BossMoves best = null; float bd = float.MaxValue;
        foreach (var n in GetTree().GetNodesInGroup(Remiris.Story.BossMoves.FightGroup))
            if (n is Remiris.Story.BossMoves m && m.FightOn)
            {
                float d = m.Body.GlobalPosition.DistanceTo(P1.GlobalPosition);
                if (d < bd) { bd = d; best = m; }
            }
        return best == null ? null : (best.Body.GlobalPosition, best.ArenaReach);
    }

    /// <summary>The fire light budget and particle ratio follow the views: one view, 6 lights near the players; two views,
    /// 8 lights, the 4 nearest each player (VFX spec, Coop/CoopTuning).</summary>
    void LightsTick()
    {
        bool split = Rig != null && Rig.State.Split;
        Remiris.World.ElementView.LightCap = split ? CoopTuning.FireLightsSplit : CoopTuning.FireLightsShared;
        Remiris.World.ElementView.ParticleRatio = split ? CoopTuning.SplitParticleRatio : 1f;
    }
    System.Collections.Generic.IReadOnlyList<Vector3> LightAnchors()
    {
        if (!Joined || P1 == null || !IsInstanceValid(P1)) return null;
        return Rig != null && Rig.State.Split ? new[] { P1.GlobalPosition, P2.GlobalPosition } : new[] { (P1.GlobalPosition + P2.GlobalPosition) * 0.5f };
    }

    public void RequestJoin() { if (!Joined) { JoinPending = true; LeavePending = false; } }
    public void RequestLeave() { if (Joined) { LeavePending = true; JoinPending = false; } }

    public override void _PhysicsProcess(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_PhysicsProcess(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Coop, fc); }   // v9 perf pass: per-system meter
    void Timed_PhysicsProcess(double delta)
    {
        float d = (float)delta;
        string p2Start = CoopInput.Act(1, InputActions.ReleaseMouse);
        bool start = CoopInput.Active && InputMap.HasAction(p2Start) && Input.IsActionPressed(p2Start);
        bool f11 = Input.IsPhysicalKeyPressed(Key.F11);
        if (!Joined && f11) Seat2Pad = Seat1Pad == 1 ? 0 : 1;
        if (Joined) { _startHeld = start ? _startHeld + d : 0f; if (_startHeld >= Constants.CoopLeaveHold) { RequestLeave(); _startHeld = 0f; } }
        if (f11 && !_f11Was) { if (Joined) RequestLeave(); else RequestJoin(); }
        _startWas = start; _f11Was = f11;

        if (Joined)
        {
            // player 1 jumped far (chapter start, retry, fast travel): bring player 2 along
            if (_p1Was != Vector3.Zero && P1.GlobalPosition.DistanceTo(_p1Was) > Constants.CoopFollowJump && _p2Down < 0f)
            { P2.TeleportTo(Beside(), P1.Rotation.Y); P2.Velocity = Vector3.Zero; Follows++; }
            ReviveTick(d);
            TetherTick();
            LightsTick();
        }
        _p1Was = IsInstanceValid(P1) ? P1.GlobalPosition : Vector3.Zero;
        if (!JoinPending && !LeavePending) return;
        var why = Unsafe(P1);
        if (why != null) { if (LastRefusal != why) P1?.Post(CoopText.Waiting(why)); LastRefusal = why; return; }
        LastRefusal = "";
        if (JoinPending) Join();
        else if (LeavePending) Leave();
    }

    /// <summary>Joins now, skipping the safe-point wait (the coop yard starts with both players in).</summary>
    public void JoinNow() { if (!Joined) Join(); }

    void Join()
    {
        JoinPending = false;
        CoopInput.End();
        CoopInput.Begin(Seat1Pad, Seat2Pad == Seat1Pad ? (Seat1Pad == 0 ? 1 : 0) : Seat2Pad);
        var p2 = GD.Load<PackedScene>(CoopYard.PlayerScenePath).Instantiate<PlayerController>();
        p2.Name = "Player2"; p2.Seat = 1;
        P1.GetParent().AddChild(p2);
        p2.GlobalPosition = Beside();
        P2 = p2;
        if (P1.ChildMode) p2.SetChildMode(true);   // Oriid 12/09: joined at Lockdown, still a child
        Remiris.Systems.Growth.Apply(p2);   // 12/04 loot art: the partner's own body armour, its guard and its look
        p2.DeathOverride = () => { _down[1] = Constants.CoopP2Respawn; _hold[1] = 0f; _p2Down = 0f; P2Downs++; P1.Post(CoopText.PartnerDown(CoopText.P2)); return true; };
        P1.DeathOverride = () =>
        {
            if (!Joined || Downed(1)) return false;   // both down: the solo game's respawn
            _down[0] = Constants.CoopP2Respawn; _hold[0] = 0f; P1Downs++; P2.Post(CoopText.PartnerDown(CoopText.P1)); return true;
        };
        StoryFlags.FlagSet += OnFlag;
        Remiris.Systems.Achievements.CoopJoin();
        Rig = new DynamicSplitCamera { Name = "CoopCamera" };
        AddChild(Rig);
        Rig.Bind(P1, P2, P1.Rotation.Y);
        CoopViews.Rig = Rig;
        Rig.Arena = KeeperArena;
        Remiris.World.ElementView.LightAnchors = LightAnchors;
        if (P1.InCombat) P2.DebugIFrames(CoopTuning.JoinIFrames);   // dropped in mid-fight (a Keeper between moves): a moment to find their feet
        P1.CoopYaw = () => Rig.YawA; P2.CoopYaw = () => Rig.YawB;
        Rig.HudHeldA = () => (ScriptedHudA?.Invoke() ?? false) || P1.CoopHudHeld;
        Rig.HudHeldB = () => (ScriptedHudB?.Invoke() ?? false) || (Joined && P2.CoopHudHeld);
        SeatHud = CoopSeatHud.Attach(this, P1, P2, Rig);
        Interact = CoopInteract.Attach(this, P1, P2, Rig);   // Oriid 12/03: the co-op interaction wheel and emotes
        Interact.Downed = Downed;
        Guest = new GuestSession(P2, GuestProfile.Read(GuestSavePath) ?? new GuestProfile { ProfileId = "local-guest" }, Remiris.AI.StealthTuning.Mode.ToString());
        Assists = new CoopAssists { Name = "CoopAssists", Guest = Guest };
        CoopPurse.Guest = Guest.Profile;   // seat 2's own purse (co-op Trade)
        Interact.Trade.Downed = Downed;
        Assists.Seats[0] = P1; Assists.Seats[1] = P2;
        AddChild(Assists);
        CoopFoes.Enable(GetTree());
        GuestSaves.Live = this;
        Joins++;
        P1.Post(CoopText.Joined); StoryFlags.Set(CoopText.TwoFlag);
    }

    void Leave()
    {
        LeavePending = false;
        StoryFlags.FlagSet -= OnFlag;
        P1.DeathOverride = null;
        if (Downed(0)) { _down[0] = -1f; P1.RespawnAt(P1.GlobalPosition, P1.Rotation.Y); }
        _down[1] = -1f;
        if (GuestSaves.Live == this) GuestSaves.Live = null;
        Guest?.End();
        Guest?.Profile.Write(GuestSavePath);
        CoopPurse.Guest = null;
        CoopFoes.Disable();
        Assists?.QueueFree(); Assists = null;
        SeatHud?.QueueFree(); SeatHud = null;
        Interact?.QueueFree(); Interact = null;
        Remiris.World.ElementView.LightAnchors = null; Remiris.World.ElementView.LightCap = CoopTuning.FireLightsShared; Remiris.World.ElementView.ParticleRatio = 1f;
        if (Rig != null) { if (CoopViews.Rig == Rig) CoopViews.Rig = null; Rig.CamA.Current = false; Rig.QueueFree(); Rig = null; }
        P1.CoopYaw = null;
        P1.Cam?.Camera?.MakeCurrent();
        P2.QueueFree(); P2 = null;
        CoopInput.End();
        Leaves++;
        P1.Post(CoopText.Left); StoryFlags.Clear(CoopText.TwoFlag);
    }

    public override void _ExitTree()
    {
        StoryFlags.FlagSet -= OnFlag;
        if (Joined) StoryFlags.Clear(CoopText.TwoFlag);
        if (CoopViews.Rig == Rig) CoopViews.Rig = null;
        if (Remiris.World.ElementView.LightAnchors == (System.Func<System.Collections.Generic.IReadOnlyList<Vector3>>)LightAnchors || Joined)
        { Remiris.World.ElementView.LightAnchors = null; Remiris.World.ElementView.LightCap = CoopTuning.FireLightsShared; Remiris.World.ElementView.ParticleRatio = 1f; }
        if (IsInstanceValid(P1)) P1.DeathOverride = null;
        Input.JoyConnectionChanged -= OnJoy;
        if (GuestSaves.Live == this) GuestSaves.Live = null;
        if (Joined) { Guest?.End(); Guest?.Profile.Write(GuestSavePath); CoopPurse.Guest = null; P2.QueueFree(); P2 = null; }
        if (IsInstanceValid(P1)) P1.Cam?.Camera?.MakeCurrent();
        CoopFoes.Disable();
        if (IsInstanceValid(P1)) P1.CoopYaw = null;
        CoopInput.End();
    }

    /// <summary>A downed seat lies there for the bleed-out; the partner standing within reach and holding Use for
    /// CoopReviveHold gets them up with part of their health (Achievements.CoopRevive). Unrevived, player 2 gets up beside
    /// player 1 anyway and player 1 respawns as in the solo game.</summary>
    void ReviveTick(float d)
    {
        for (int s = 0; s < 2; s++)
        {
            if (!Downed(s)) continue;
            var me = Seat(s); var mate = Seat(1 - s);
            bool helping = mate != null && !Downed(1 - s) && !mate.Health.IsDead && mate.GlobalPosition.DistanceTo(me.GlobalPosition) <= Constants.CoopReviveReach && mate.CoopUseHeld;
            _hold[s] = helping ? _hold[s] + d : 0f;
            if (_hold[s] >= Constants.CoopReviveHold) { Revive(s); continue; }
            _down[s] -= d;
            if (_down[s] >= 0f) continue;
            _down[s] = -1f; _hold[s] = 0f;
            if (s == 1) { _p2Down = -1f; P2.RespawnAt(Beside(), P1.Rotation.Y); P1.Post(CoopText.PartnerUp(CoopText.P2)); }
            else P1.BeginRespawn();
        }
    }

    void Revive(int s)
    {
        var me = Seat(s);
        _down[s] = -1f; _hold[s] = 0f;
        if (s == 1) _p2Down = -1f;
        me.RespawnAt(me.GlobalPosition, me.Rotation.Y);
        me.Health.SetCurrent(me.Health.MaxHealth * Constants.CoopReviveHealth);
        Revives++;
        Remiris.Systems.Achievements.CoopRevive();
        Seat(1 - s).Post(CoopText.YouRevived(s == 1 ? CoopText.P2 : CoopText.P1));
        me.Post(CoopText.RevivedYou(s == 1 ? CoopText.P1 : CoopText.P2));
    }

    /// <summary>The soft tether on the open map (CoopTether): a warning past 400 m, a pull beside player 1 past 600 m.
    /// Off in the city and while either player is down.</summary>
    void TetherTick()
    {
        if (Downed(0) || Downed(1)) return;
        var was = Tether;
        Tether = CoopTether.At(P1.GlobalPosition, P2.GlobalPosition, InCity?.Invoke(P1.GlobalPosition) ?? false);
        if (Tether == CoopTether.State.Warn && was == CoopTether.State.Free) { TetherWarns++; P2.Post(CoopTether.WarnLine); }
        if (Tether == CoopTether.State.Pull)
        {
            P2.TeleportTo(CoopTether.PullTo(P2.GlobalPosition, P1.GlobalPosition), P1.Rotation.Y);
            P2.Velocity = Vector3.Zero;
            TetherPulls++;
            Tether = CoopTether.State.Free;
            Remiris.Systems.Achievements.CoopTether();
            P2.Post(CoopText.PulledBack(CoopText.P1));
        }
    }

    /// <summary>A Keeper beaten or a labyrinth cleared while both seats are in counts for the co-op achievements.</summary>
    void OnFlag(string f)
    {
        var parts = f.Split('.');
        if (parts.Length != 3 || parts[0] != "labyrinth") return;
        int seats = Joined ? 2 : 1;
        if (parts[2] == "keeper") Remiris.Systems.Achievements.Cleared("keeper", parts[1], seats);
        else if (parts[2] == "cleared") Remiris.Systems.Achievements.Cleared("labyrinth", parts[1], seats);
    }

    /// <summary>Turn tick from each seat's look input to its view.</summary>
    public override void _Process(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_Process(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Coop, fc); }   // v9 perf pass: per-system meter
    void Timed_Process(double delta)
    {
        if (Joined && Rig != null) Rig.Turn(P1.TakeCoopTurn() * Constants.CoopTurnSpeed, P2.TakeCoopTurn() * Constants.CoopTurnSpeed);
        SyncAge();
    }
}
