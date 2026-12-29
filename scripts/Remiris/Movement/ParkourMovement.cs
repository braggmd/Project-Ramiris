using Godot;
using Remiris.Core;
using Remiris.Debugging;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Movement;

public struct MoveInput
{
    public Vector2 Move;       // x = right, y = back (Godot Input.GetVector convention; forward is -1)
    public bool JumpPressed;
    public bool JumpHeld;      // v5.1 variable jump: holding past the tap window gives a higher, longer arc
    public bool Sprint;        // the raw Sprint button; ParkourMovement resolves it through GameSettings.SprintMode
    public bool Walk;
    public bool Duck;
    public bool Prone;         // v5.7 (Oriid): hold crouch = prone (very slow crawl, lower collider)
}

/// <summary>
/// Locomotion, crouch, wall-run, mantle on a CharacterBody3D. Velocity + MoveAndSlide; wall-run and mantle use
/// ray queries (GODOT_TRANSFER.md). Body origin is at the feet.
/// v5.1 (Oriid playtest): sprint modes (Toggle / Hold / Release-slow), variable jump (tap = v5 jump, hold = higher and
/// longer), wall kicks (jump off any wall while airborne, away + up, chainable between facing walls), and the sprint
/// run-up (sprint head-on into a wall + jump: run up it and vault onto the top; 6 m plaza terraces are the max).
/// Jump priority: mantle > run-up (sprinting into a wall) > ground / coyote jump > wall kick.
/// v5.7 (Oriid demo notes): WALL CATCH / true vault (adults only). Jump first, then press jump again in the air while
/// pushing toward a wall ahead: the feet catch the wall (you stick), take slow steps up, and grapple over the top once
/// the ledge is within mantle reach. Works from a sprint too (jump before the run-up reach, then jump at the wall).
/// Jump while caught = bounce away (a wall kick off the caught wall). Airborne jump priority is now
/// mantle > wall catch (pushing toward a wall ahead) > wall kick. The short-obstacle sprint run-up is unchanged.
/// </summary>
public partial class ParkourMovement : Node
{
    public MoveState State { get; private set; } = MoveState.Airborne;
    public bool IsCrouching { get; private set; }
    /// <summary>v5.7 (Oriid): prone (IsCrouching stays true while prone - it is the lowest crouch).</summary>
    public bool IsProne { get; private set; }
    /// <summary>v5.7: Defense guard - a multiplier by the stick direction (x = right, y = back; forward is -1).</summary>
    public System.Func<Vector2, float> DirectionalSpeed;
    public float LastDirectionalMult { get; private set; } = 1f;
    /// <summary>v5.7 (Oriid): B / Q tap = slide dodge.</summary>
    public bool IsDodging => _dodgeT > 0f;
    public int Dodges { get; private set; }
    /// <summary>Increments on every teleport so acceleration does not treat the jump in position as motion.</summary>
    public int TeleportCount { get; private set; }
    public Vector3 LastDodgeDir { get; private set; }
    float _dodgeT;
    Vector3 _dodgeDir;
    public bool StartDodge(Vector3 worldDir)
    {
        if (_dodgeT > 0f || State != MoveState.Grounded) return false;
        worldDir.Y = 0f;
        if (worldDir.LengthSquared() < 0.01f) return false;
        _dodgeDir = worldDir.Normalized(); _dodgeT = Constants.DodgeTime;
        LastDodgeDir = _dodgeDir; Dodges++;
        if (IsCrouching) ForceStand();
        return true;
    }
    /// <summary>The crouch latch was cancelled by the movement rules this frame (child: moving stands you up).</summary>
    public bool CrouchCancelledNow => _crouchCancelled;
    public bool IsSprinting { get; private set; }
    public bool SprintAllowed = true;
    public float SpeedMultiplier = 1f;
    /// <summary>12/29: the dodge's length for the body's weight (PlayerBuild).</summary>
    public float DodgeMultiplier = 1f;
    public float JumpMultiplier = 1f;
    public float GravityMultiplier = 1f;   // e.g. operator weight while their own hill stands; Resonant Embodied float
    /// <summary>v5 Embodied: Electrostatic / Luminous wall-run has no timer and no sink (you stay on the wall).</summary>
    public bool UnlimitedWallRun;
    /// <summary>v5 Luminous Embodied: push forward into a wall to run straight UP it.</summary>
    public bool VerticalWallRun;
    public bool IsClimbing { get; private set; }
    public float TotalClimbRise { get; private set; }
    public int ClimbCount { get; private set; }
    /// <summary>v5.1 Dawnlight (Luminous) Embodied: wall-runs and climbs keep your full ground speed.</summary>
    public bool NoWallSpeedLoss;

    // v5.1 telemetry
    public float SprintBlend { get; private set; }
    public ActivationLatch SprintLatch { get; } = new();
    public bool IsRunningUp { get; private set; }
    /// <summary>Traversal lane 12/10: the marked-spot pose ("hang", "shimmy", "climb_up", "rope", "swing"), "" when none.</summary>
    public string TraversePose = "";
    public int RunUpCount { get; private set; }
    public int RunUpVaults { get; private set; }
    public int RunUpFalls { get; private set; }
    public float LastRunUpRise { get; private set; }
    public int WallKickCount { get; private set; }
    public Vector3 LastKickNormal { get; private set; }
    // v5.7 wall catch telemetry
    public bool IsWallCatching => State == MoveState.WallCatch;
    public int CatchCount { get; private set; }
    public int CatchVaults { get; private set; }
    public int CatchBounces { get; private set; }
    public int CatchDrops { get; private set; }
    public int CatchSteps { get; private set; }
    public float LastCatchRise { get; private set; }
    public float LastCatchTopAbove { get; private set; }
    public bool JumpBoosting => _holdActive && _holdT > Constants.JumpTapWindow;
    public int BoostedJumps { get; private set; }
    public int BufferedJumps { get; private set; }
    public int CoyoteJumps { get; private set; }
    public int DoubleJumps { get; private set; }
    public int Landings { get; private set; }
    public int AirJumpsLeft => _airJumpsLeft;

    // Telemetry (HUD + tests)
    /// <summary>The wall being run or held (outward normal). Animation reads it (combat overhaul wall-run pose).</summary>
    public Vector3 WallNormal => _wallNormal;
    public float WallRunTimeLeft { get; private set; }
    public float TotalWallRunTime { get; private set; }
    public int WallRunCount { get; private set; }
    public int MantleCount { get; private set; }
    public int JumpCount { get; private set; }
    public float HorizontalSpeed { get; private set; }

    // ---- v5.5 child body (Prologue): child capsule + ledge reach, parkour locked, crouch only where allowed.
    // All numbers live in StealthTuning; adult values come from Constants.
    public bool ChildBody { get; private set; }
    /// <summary>v5.5: wall-run, wall kick, sprint run-up and vertical climb are all off (the child can't reach roofs).</summary>
    public bool ParkourLocked;
    /// <summary>v5.5: when set, crouch only starts while this returns true (child: only inside a hide spot).</summary>
    public System.Func<bool> CrouchGate;
    /// <summary>Moving used to cancel a crouch. Reversed by Oriid direct, Nov 14, 2026. Crouch-sneak is allowed.</summary>
    public bool MoveCancelsCrouch;
    public float CapHeight { get; private set; } = Constants.CapsuleHeight;
    /// <summary>v5.7: the live collider height (lower while crouched / prone).</summary>
    public float ColliderHeight => _capsule?.Height ?? CapHeight;
    public float CapRadius { get; private set; } = Constants.CapsuleRadius;
    public float CrouchH { get; private set; } = Constants.CrouchHeight;
    public float MantleReach { get; private set; } = Constants.MantleReach;
    public float MantleTime { get; private set; } = Constants.MantleDuration;
    /// <summary>Base visual scale (child 0.66); crouch squashes Y on top of it.</summary>
    public float VisualBase = 1f;
    public int CrouchRefused { get; private set; }
    public int CrouchCancelledByMove { get; private set; }
    public float LastMantleRise { get; private set; }
    float _floorY;
    bool _crouchCancelled;
    public void SetChildBody(bool on)
    {
        if (on == ChildBody && _capsule != null) return;
        ChildBody = on;
        if (IsCrouching) ForceStand();
        CapHeight = on ? Remiris.AI.StealthTuning.ChildCapsuleHeight : Constants.CapsuleHeight;
        CapRadius = on ? Remiris.AI.StealthTuning.ChildCapsuleRadius : Constants.CapsuleRadius;
        CrouchH = on ? Remiris.AI.StealthTuning.ChildCrouchHeight : Constants.CrouchHeight;
        MantleReach = on ? LiveTuning.KidClimbLimit : Constants.MantleReach;
        MantleTime = on ? Remiris.AI.StealthTuning.ChildClimbTime : Constants.MantleDuration;
        VisualBase = on ? Remiris.AI.StealthTuning.ChildVisualScale : 1f;
        ParkourLocked = on && Remiris.AI.StealthTuning.ChildParkourLocked;
        MoveCancelsCrouch = on && Remiris.AI.StealthTuning.ChildCrouchOnlyInHideSpot;
        if (_capsule != null)
        {
            _capsule.Radius = CapRadius; _capsule.Height = CapHeight;
            _shapeNode.Position = new Vector3(0, CapHeight * 0.5f, 0);
        }
        if (_visual != null) _visual.Scale = Vector3.One * VisualBase;
        if (on) { IsRunningUp = false; IsClimbing = false; if (State == MoveState.WallRun) EndWallRun(); }
        if (on && !LiveTuning.JumpDoubleKidEnabled) _airJumpsLeft = 0;
    }
    /// <summary>v5.5: stand up regardless of the head check (a Thrall drags the child out of a hide spot).</summary>
    public void ForceStand()
    {
        _crouchCancelled = true;   // a held C doesn't drop you straight back down
        if (!IsCrouching) return;
        IsCrouching = false; IsProne = false;
        _capsule.Height = CapHeight;
        _shapeNode.Position = new Vector3(0, CapHeight * 0.5f, 0);
        if (_visual != null) _visual.Scale = Vector3.One * VisualBase;
    }

    CharacterBody3D _body;
    CollisionShape3D _shapeNode;
    CapsuleShape3D _capsule;
    Node3D _visual;
    /// <summary>v9 feel: ease the first step from a standstill (Constants.MoveStartEase).</summary>
    public bool SoftStart = true;
    float _coyote, _wallRunCooldown, _mantleT;
    Vector3 _carry;
    Vector3 _wallNormal, _lastWallNormal, _mantleFrom, _mantleTo;
    bool _touchedFloorSinceWallRun = true;
    // v5.1
    bool _holdActive, _holdCounted;
    float _holdT, _controlLock, _wallTouchT = 99f, _runUpStartY;
    float _jumpBuffer;
    int _airJumpsLeft;
    bool _kidCeilingOn, _leftGround;
    float _kidCeilingY;
    Vector3 _wallTouchN;
    bool _touchedFloorSinceKick = true;
    // v5.7 wall catch
    float _catchT, _catchStartY;
    Vector3 _catchN, _catchLastN = Vector3.Zero;
    bool _touchedFloorSinceCatch = true;

    public void Setup(CharacterBody3D body, CollisionShape3D shapeNode, Node3D visual)
    {
        _body = body; _shapeNode = shapeNode; _visual = visual;
        _capsule = (CapsuleShape3D)shapeNode.Shape.Duplicate();
        _capsule.Radius = CapRadius;
        _capsule.Height = CapHeight;
        shapeNode.Shape = _capsule;
        shapeNode.Position = new Vector3(0, CapHeight * 0.5f, 0);
        _body.FloorSnapLength = 0.25f;
    }

    public void Teleport(Vector3 feet, float yaw, Vector3? velocity = null, string cause = "shift")
    {
        var from = _body != null ? _body.GlobalPosition : feet;
        Remiris.Debugging.SessionLog.Teleport(from, feet, cause);
        IsClimbing = false; IsRunningUp = false; _holdActive = false; _controlLock = 0f; _wallTouchT = 99f; _touchedFloorSinceKick = true; _touchedFloorSinceCatch = true;
        _jumpBuffer = 0f; _kidCeilingOn = false; _leftGround = true; _airJumpsLeft = AirJumpBudget();
        SprintLatch.Reset(); SprintBlend = 0f;
        _body.GlobalPosition = feet;
        _body.Rotation = new Vector3(0, yaw, 0);
        _body.Velocity = velocity ?? Vector3.Zero;
        TeleportCount++;
        State = MoveState.Airborne;
    }

    public void Tick(float d, MoveInput input)
    {
        if (Remiris.Combat.HitStop.Left > 0f) { Remiris.Combat.HitStop.Tick(d); return; }
        if (State == MoveState.Mantle) { UpdateMantle(d); return; }
        if (State == MoveState.WallCatch) { UpdateCatch(d, input); return; }
        if (State == MoveState.WallStick) { UpdateStick(d, input); return; }

        var vel = _body.Velocity;
        bool onFloor = _body.IsOnFloor();
        _wallRunCooldown -= d;
        _controlLock = Mathf.Max(0f, _controlLock - d);
        if (onFloor) { _stickLastN = Vector3.Zero; }
        if (!onFloor) _airHoriz = new Vector3(vel.X, 0f, vel.Z).Length() > 0.1f ? new Vector3(vel.X, 0f, vel.Z) : _airHoriz; else _airHoriz = new Vector3(vel.X, 0f, vel.Z);
        if (onFloor)
        {
            if (_leftGround) { _leftGround = false; Landings++; _kidCeilingOn = false; Dbg.Log("jump.land", $"{_body.GlobalPosition.Y:0.00}"); }
            _floorY = _body.GlobalPosition.Y; _coyote = LiveTuning.CoyoteTime; _touchedFloorSinceWallRun = true; _touchedFloorSinceKick = true; _touchedFloorSinceCatch = true;
            _airJumpsLeft = AirJumpBudget();
        }
        else { _coyote -= d; _leftGround = true; }
        _jumpBuffer = Mathf.Max(0f, _jumpBuffer - d);

        // Crouch gate is off for the child. Reversed by Oriid direct, Nov 14, 2026.
        bool wantDuck = input.Duck;
        if (!input.Duck) _crouchCancelled = false;
        if (wantDuck && !IsCrouching && (_crouchCancelled || (CrouchGate != null && !CrouchGate()))) { if (!_crouchCancelled) CrouchRefused++; wantDuck = false; _crouchCancelled = true; }
        if (MoveCancelsCrouch && IsCrouching && input.Move.LengthSquared() > 0.04f)
        {
            if (!_crouchCancelled) CrouchCancelledByMove++;
            wantDuck = false; _crouchCancelled = true;
        }
        UpdateCrouch(wantDuck, wantDuck && input.Prone);
        if (_dodgeT > 0f)
        {   // v5.7 slide dodge: fixed direction and speed, no steering
            _dodgeT -= d;
            var dv = _dodgeDir * LiveTuning.DodgeSpeed * DodgeMultiplier;
            vel.X = dv.X; vel.Z = dv.Z;
            if (!onFloor) vel.Y -= Constants.Gravity * GravityMultiplier * d;
            _body.Velocity = vel; _body.MoveAndSlide();
            State = _body.IsOnFloor() ? MoveState.Grounded : MoveState.Airborne;
            return;
        }

        Vector3 wish = _body.GlobalBasis * new Vector3(input.Move.X, 0f, input.Move.Y);
        wish.Y = 0f;
        if (wish.LengthSquared() > 1f) wish = wish.Normalized();

        bool forward = input.Move.Y < -0.3f;
        var fwdFlat = -_body.GlobalBasis.Z; fwdFlat.Y = 0f; fwdFlat = fwdFlat.Normalized();
        // v5.1 sprint modes: Toggle (default) / Hold / Release-slow (1 s at sprint speed after release, then ease down)
        bool canSprint = SprintAllowed && !IsCrouching && forward;
        SprintBlend = SprintLatch.Tick(GameSettings.SprintMode, input.Sprint, canSprint, d, Constants.SprintReleaseGrace, Constants.SprintEaseTime);
        IsSprinting = SprintBlend >= 0.999f && canSprint;
        float baseSpeed = IsProne ? LiveTuning.WalkSpeed * LiveTuning.Get("move.prone_speed_factor", Constants.ProneSpeedFactor)
            : IsCrouching ? LiveTuning.WalkSpeed * LiveTuning.CrouchSpeedFactor
            : input.Walk ? LiveTuning.WalkSpeed
            : LiveTuning.RunSpeed;
        float speed = IsSprinting ? LiveTuning.SprintSpeed
            : SprintBlend > 0f && canSprint ? Mathf.Lerp(baseSpeed, LiveTuning.SprintSpeed, SprintBlend)
            : baseSpeed;
        speed *= SpeedMultiplier;
        LastDirectionalMult = DirectionalSpeed != null && input.Move.LengthSquared() > 0.01f ? DirectionalSpeed(input.Move) : 1f;
        speed *= LastDirectionalMult;

        Vector3 horiz = new(vel.X, 0f, vel.Z);

        // v5.1 variable jump bookkeeping: the boost runs while jump is held, the body rises, and inside the hold window
        if (_holdActive)
        {
            _holdT += d;
            if (!input.JumpHeld || vel.Y <= 0f || _holdT >= LiveTuning.Get("jump.hold_max", Constants.JumpHoldMax)) _holdActive = false;
            else if (_holdT > Constants.JumpTapWindow && !_holdCounted) { _holdCounted = true; BoostedJumps++; }
        }
        float jumpGravity = _holdActive && _holdT > Constants.JumpTapWindow ? LiveTuning.HoldGravityScale : 1f;

        // v5.1 wall contact memory for wall kicks (any direction, airborne only)
        if (!onFloor && State != MoveState.WallRun && FindKickWall(out var kn)) { _wallTouchN = kn; _wallTouchT = 0f; }
        else _wallTouchT += d;

        // ---- v5.1 sprint run-up: scripted climb up a wall you sprinted into head-on, then mantle / vault onto the top
        if (IsRunningUp)
        {
            float rise = _body.GlobalPosition.Y - _runUpStartY;
            LastRunUpRise = rise;
            if (TryStartMantle()) { IsRunningUp = false; RunUpVaults++; return; }
            bool wallAhead = RunUpWall(fwdFlat, out var rn) && rn.Dot(fwdFlat) < -0.4f;
            if (!wallAhead)
            {
                // the wall top passed below the chest ray without a mantle: pop over and forward onto it
                IsRunningUp = false; RunUpVaults++;
                vel = fwdFlat * 4f; vel.Y = 4f;
                State = MoveState.Airborne;
                Apply(vel);
                return;
            }
            // v6.2.1 merge: a held jump on a head-on (<= 30 deg) sprint run-up hands off to the WallStick run-up at the old cap,
            // so a held jump always reaches ledges up to WallRunUpMaxHeight (from the takeoff ground) and mantles.
            if (rise >= Constants.RunUpMaxRise * JumpMultiplier && forward && input.JumpHeld && !ParkourLocked
                && rn.Dot(-fwdFlat) >= Mathf.Cos(Mathf.DegToRad(Constants.WallStickMaxAngle)))
            {
                var hn = rn; hn.Y = 0f; hn = hn.Normalized();
                IsRunningUp = false; RunUpHandoffs++;
                State = MoveState.WallStick;
                _stickN = hn; _stickLastN = hn; _stickT = LiveTuning.WallStickTime; _stickReleased = false;
                _stickHasTop = FindStickTop(hn, out var htop);
                LastStickTopAbove = _stickHasTop ? htop.Y - _floorY : -1f;
                _stickPhase = _stickHasTop ? 1 : 2; if (_stickHasTop) StickRunUps++; else StickSlides++;
                StickCount++;
                _body.Velocity = Vector3.Zero;
                return;
            }
            if (rise >= Constants.RunUpMaxRise * JumpMultiplier || !forward)
            {
                // too tall (or you let go): you fall back off the wall - a wall kick is still available
                IsRunningUp = false; RunUpFalls++;
                vel = rn * 2.5f; vel.Y = 0f;
                _wallTouchN = rn; _wallTouchT = 0f;
                State = MoveState.Airborne;
                Apply(vel);
                return;
            }
            Apply(-rn * 4f + Vector3.Up * Constants.RunUpSpeed);
            return;
        }

        // ---- v5 vertical wall-run (Luminous Embodied): push into a wall and run up it until the wall ends.
        if (IsClimbing)
        {
            bool wall = CastWall(fwdFlat, out var cn) && cn.Dot(fwdFlat) < -0.6f;
            if (!VerticalWallRun || !forward || !wall)
            {
                IsClimbing = false;
                State = MoveState.Airborne;
                // over the top: keep rising a moment and carry forward onto the ledge
                if (!wall && VerticalWallRun && forward) { vel = fwdFlat * Mathf.Max(speed * (NoWallSpeedLoss ? 1f : 0.5f), 3f); vel.Y = LiveTuning.WallClimbSpeed * 0.8f; }
                Apply(vel);
                return;
            }
            float y0 = _body.GlobalPosition.Y;
            vel = -cn * 0.8f + Vector3.Up * ClimbSpeed(speed);
            float cap = LiveTuning.Get("wallrun.vertical_height_cap", 0f);
            if (cap > 0.05f)
            {
                float room = _floorY + cap - y0;
                vel.Y = room <= 0f ? Mathf.Min(vel.Y, 0f) : Mathf.Min(vel.Y, room / Mathf.Max(d, 0.001f));
            }
            if (input.JumpPressed)
            {
                vel = cn * Constants.WallJumpPush + Vector3.Up * LiveTuning.JumpSpeed * Constants.WallJumpUpFactor * JumpMultiplier;
                IsClimbing = false; State = MoveState.Airborne; JumpCount++; StartHold();
            }
            Apply(vel);
            TotalClimbRise += Mathf.Max(0f, _body.GlobalPosition.Y - y0);
            return;
        }
        if (!ParkourLocked && VerticalWallRun && forward && State != MoveState.WallRun && CastWall(fwdFlat, out var cw) && cw.Dot(fwdFlat) < -0.8f)
        {
            IsClimbing = true; ClimbCount++;
            State = MoveState.WallRun;
            Apply(-cw * 0.8f + Vector3.Up * ClimbSpeed(speed));
            return;
        }

        if (State == MoveState.WallRun)
        {
            if (!UnlimitedWallRun) WallRunTimeLeft -= d;
            TotalWallRunTime += d;
            bool still = CastWall(-_wallNormal, out var n) && n.Dot(_wallNormal) > 0.8f;
            if (!still || WallRunTimeLeft <= 0f || !forward || onFloor)
            {
                EndWallRun();
            }
            else
            {
                _wallNormal = n;
                Vector3 along = _wallNormal.Cross(Vector3.Up).Normalized();
                if (along.Dot(horiz) < 0f) along = -along;
                float spd = Mathf.Max(horiz.Length(), NoWallSpeedLoss ? speed : Constants.WallRunMinSpeed);   // v5.1 light: no loss on walls
                horiz = along * spd - _wallNormal * 1.0f;
                vel.Y = UnlimitedWallRun
                    ? Mathf.Max(vel.Y - Constants.Gravity * d, 0f)   // static skin / light: no sink, you hold your height
                    : Mathf.Max(vel.Y - Constants.Gravity * GravityMultiplier * Constants.WallRunGravityScale * d, -1.5f);
                if (input.JumpPressed)
                {
                    horiz = along * spd + _wallNormal * Constants.WallJumpPush;
                    vel.Y = LiveTuning.JumpSpeed * Constants.WallJumpUpFactor * JumpMultiplier;
                    JumpCount++; StartHold();
                    EndWallRun();
                    LastKickNormal = _wallNormal; _touchedFloorSinceKick = false;
                }
                vel.X = horiz.X; vel.Z = horiz.Z;
                Apply(vel);
                return;
            }
        }

        if (onFloor && PushOffNoLanding(ref vel)) { Apply(vel); return; }

        // Ground / air locomotion
        // v5.7 feel pass: separate accel / decel / turn on the ground (was one GroundAccel for everything)
        float accel = LiveTuning.AirAccel;
        if (onFloor)
        {
            var target = wish * speed;
            bool stopping = target.LengthSquared() < 0.01f || target.LengthSquared() < horiz.LengthSquared() - 0.01f;
            bool turning = !stopping && horiz.LengthSquared() > 1f && horiz.Normalized().Dot(wish.Normalized()) < Constants.GroundTurnDot;
            accel = turning ? LiveTuning.TurnAccel
                : stopping ? LiveTuning.Get("move.ground_decel", Constants.GroundDecel)
                : LiveTuning.Get("move.ground_accel", Constants.GroundAccel);
            // v9 feel: a soft start from a standstill (full accel by MoveStartEaseSpeed), so the first step builds up
            if (SoftStart && !turning && !stopping)
                accel *= Mathf.Lerp(Constants.MoveStartEase, 1f, Mathf.Clamp(horiz.Length() / Constants.MoveStartEaseSpeed, 0f, 1f));
        }
        if (onFloor) accel *= Remiris.World.ElementWorld.GripAt(_body.GlobalPosition);   // v9 world chemistry (OPTION): ice is slick
        if ((onFloor || wish.LengthSquared() > 0.01f) && (onFloor || _controlLock <= 0f))
            horiz = horiz.MoveToward(wish * speed, accel * d);
        vel.X = horiz.X; vel.Z = horiz.Z;
        if (!onFloor) vel.Y -= FallGravity(vel.Y, jumpGravity) * d;
        if (!onFloor && vel.Y < -LiveTuning.JumpFallSpeedCap) vel.Y = -LiveTuning.JumpFallSpeedCap;
        // v9 world chemistry: hold Jump in the air over a fire and its hot air carries you up (capped)
        if (!onFloor && input.JumpHeld && Remiris.World.ElementWorld.UpdraftAt(_body.GlobalPosition) is > 0f and var lift && vel.Y < 7f)
            vel.Y = Mathf.Min(7f, vel.Y + (lift + Constants.Gravity * GravityMultiplier) * d);

        bool jumpEdge = input.JumpPressed;
        bool fromBuffer = _jumpBuffer > 0f && onFloor && !jumpEdge;
        if (jumpEdge) Dbg.Log("jump.press", $"{_body.GlobalPosition.Y:0.00}");
        if (jumpEdge || fromBuffer)
        {
            if (jumpEdge && TryStartMantle()) return;            // Jump = jump / mantle / wall exit (IMPLEMENTATION.md)
            if (jumpEdge && !ParkourLocked && !onFloor && _coyote <= 0f && forward && TryStartCatch(fwdFlat)) return;   // v5.7 vault catch
            if (jumpEdge && !ParkourLocked && TryStartRunUp(fwdFlat, onFloor)) return;
            if (_coyote > 0f)
            {
                if (IsCrouching) UpdateCrouch(false);
                vel.Y = LiveTuning.JumpSpeed * JumpMultiplier;
                Remiris.Combat.FeelTrace.Motion("jump");
                _coyote = 0f;
                _jumpBuffer = 0f;
                JumpCount++;
                StartHold();
                ArmKidCeiling();
                if (!onFloor) { CoyoteJumps++; Dbg.Log("jump.coyote", $"{_body.GlobalPosition.Y:0.00}"); }
                if (fromBuffer) { BufferedJumps++; Dbg.Log("jump.buffered", $"{_body.GlobalPosition.Y:0.00}"); }
            }
            else if (jumpEdge && !ParkourLocked && TryWallKick(ref vel)) { _jumpBuffer = 0f; Apply(vel); return; }
            else if (jumpEdge && TryDoubleJump(ref vel)) { }
            else if (jumpEdge) _jumpBuffer = LiveTuning.JumpBufferTime;
        }

        if (!onFloor)
        {
            if (forward && vel.Y < 3f && TryStartMantle()) return; // auto-clamber while pushing into a ledge
            if (!ParkourLocked && input.JumpHeld && !IsRunningUp && TryStartStick()) return;   // v6.2.1 head-on wall stick
            if (!ParkourLocked && TryStartWallRun(ref vel, horiz, forward)) { Apply(vel); return; }
        }
        ClampKidJump(ref vel, d);
        Apply(vel);
    }

    float ClimbSpeed(float speed) => NoWallSpeedLoss ? Mathf.Max(LiveTuning.WallClimbSpeed, speed) : LiveTuning.WallClimbSpeed;

    bool PushOffNoLanding(ref Vector3 vel)
    {
        for (int i = 0; i < _body.GetSlideCollisionCount(); i++)
        {
            using var col = _body.GetSlideCollision(i);
            if (col.GetNormal().Y < 0.55f) continue;
            if (col.GetCollider() is not Node node || !WallRunSurface.Has(node, WallRunSurface.NoLanding)) continue;
            var away = _body.GlobalPosition;
            if (node is Node3D body) away -= body.GlobalPosition;
            away.Y = 0f;
            if (away.LengthSquared() < 0.01f) away = Vector3.Right;
            away = away.Normalized();
            vel.X = away.X * 8f;
            vel.Z = away.Z * 8f;
            vel.Y = 3f;
            return true;
        }
        return false;
    }

    void StartHold() { _holdActive = true; _holdT = 0f; _holdCounted = false; }

    int AirJumpBudget()
    {
        if (!LiveTuning.JumpDoubleEnabled) return 0;
        if (ChildBody && !LiveTuning.JumpDoubleKidEnabled) return 0;
        return LiveTuning.JumpDoubleCount;
    }

    float FallGravity(float verticalSpeed, float jumpGravity)
    {
        float g = Constants.Gravity * GravityMultiplier * jumpGravity;
        // A normal jump lands near 10 m/s. Extra gravity starts past that, while still well above the floor,
        // so existing jumps keep their old arc. A long fall still comes down harder, then the speed cap holds it.
        if (verticalSpeed < -10f && _body.GlobalPosition.Y > _floorY + 1.5f && jumpGravity >= 0.999f)
            g *= LiveTuning.JumpFallGravityMult;
        return g;
    }

    void ArmKidCeiling()
    {
        if (!ChildBody) return;
        _kidCeilingOn = true;
        _kidCeilingY = _body.GlobalPosition.Y + LiveTuning.KidJumpHeight;
    }

    /// <summary>Playtest 12/10: fires on an air jump so the body can show the push of gravity off its feet.</summary>
    public System.Action OnAirJump;
    /// <summary>Optional gate on the air jump (a power that must be held, for one). Null = always allowed.</summary>
    public System.Func<bool> AirJumpGate;

    bool TryDoubleJump(ref Vector3 vel)
    {
        if (_airJumpsLeft <= 0 || _coyote > 0f) return false;
        if (AirJumpGate != null && !AirJumpGate()) return false;
        if (IsCrouching) UpdateCrouch(false);
        vel.Y = LiveTuning.JumpSpeed * JumpMultiplier * LiveTuning.JumpDoubleVelocityMult;
        _coyote = 0f;
        _jumpBuffer = 0f;
        _airJumpsLeft = Mathf.Max(0, _airJumpsLeft - 1);
        JumpCount++;
        DoubleJumps++;
        StartHold();
        if (ChildBody && !_kidCeilingOn) ArmKidCeiling();
        Dbg.Log("jump.double", $"{_body.GlobalPosition.Y:0.00}");
        OnAirJump?.Invoke();
        return true;
    }

    void ClampKidJump(ref Vector3 vel, float d)
    {
        if (!_kidCeilingOn || !ChildBody || vel.Y <= 0f) return;
        float y = _body.GlobalPosition.Y;
        float step = Mathf.Max(0.0001f, d);
        if (y >= _kidCeilingY) vel.Y = 0f;
        else if (y + vel.Y * step > _kidCeilingY) vel.Y = (_kidCeilingY - y) / step;
    }

    // ---------- v5.1 wall kick ----------
    /// <summary>Nearest wall within reach in any of 8 horizontal directions (chest and knee height).</summary>
    bool FindKickWall(out Vector3 normal)
    {
        normal = Vector3.Zero;
        float best = 99f;
        float reach = CapRadius + Constants.WallKickReach;
        foreach (float h in new[] { 0.5f, 1.2f })
        {
            var from = _body.GlobalPosition + Vector3.Up * h;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.Pi / 4f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var hit = Ray(from, from + dir * reach);
                if (hit.Count == 0) continue;
                var n = (Vector3)hit["normal"];
                if (Mathf.Abs(n.Y) > 0.3f) continue;
                float dist = from.DistanceTo((Vector3)hit["position"]);
                if (dist < best) { best = dist; normal = new Vector3(n.X, 0f, n.Z).Normalized(); }
            }
        }
        return best < 98f;
    }

    /// <summary>Airborne jump next to a wall: kick away and up. The same wall can't be kicked twice in a row without
    /// touching the floor (or another wall) in between, so a single wall is not a free ladder; two facing walls are.</summary>
    bool TryWallKick(ref Vector3 vel)
    {
        if (_wallTouchT > Constants.WallKickGrace) return false;
        var n = _wallTouchN;
        if (!_touchedFloorSinceKick && n.Dot(LastKickNormal) > 0.9f) return false;
        var h = new Vector3(vel.X, 0f, vel.Z);
        var tangent = h - n * h.Dot(n);
        h = tangent * 0.5f + n * Constants.WallKickPush;
        vel = new Vector3(h.X, LiveTuning.JumpSpeed * Constants.WallKickUpFactor * JumpMultiplier, h.Z);
        LastKickNormal = n; _touchedFloorSinceKick = false;
        _controlLock = Constants.WallKickControlLock;
        _wallTouchT = 99f;
        WallKickCount++; JumpCount++;
        StartHold();
        return true;
    }

    // ---------- v5.7 wall catch (true vault) ----------
    /// <summary>Airborne, pushing toward a wall ahead, jump pressed: if the wall's top is within WallCatchReach of the
    /// feet (and there is room to stand on it), the feet catch the wall. Adults only (the caller checks ParkourLocked).</summary>
    bool TryStartCatch(Vector3 fwdFlat)
    {
        var feet = _body.GlobalPosition;
        Godot.Collections.Dictionary wall = null;
        foreach (float h in new[] { 1.0f, 0.5f, 1.5f })
        {
            var from = feet + Vector3.Up * h;
            var hit = Ray(from, from + fwdFlat * (CapRadius + Constants.WallCatchReachAhead));
            if (hit.Count > 0 && Mathf.Abs(((Vector3)hit["normal"]).Y) < 0.3f) { wall = hit; break; }
        }
        if (wall == null) return false;
        var n = (Vector3)wall["normal"]; n.Y = 0f; n = n.Normalized();
        if (n.Dot(fwdFlat) > -Constants.WallCatchFacing) return false;
        if (!_touchedFloorSinceCatch && n.Dot(_catchLastN) > 0.9f) return false;   // no re-catch of the same wall mid-air
        if (!FindCatchTop((Vector3)wall["position"], n, out var top)) return false;
        // the feet catch: snap flush to the wall (no drift while settling)
        var wp = (Vector3)wall["position"];
        float gap = (wp - feet).Dot(-n) - CapRadius - 0.03f;
        if (gap > 0f) _body.GlobalPosition = feet - n * gap;
        feet = _body.GlobalPosition;
        State = MoveState.WallCatch;
        IsRunningUp = false; IsClimbing = false; _holdActive = false;
        _catchN = n; _catchLastN = n; _touchedFloorSinceCatch = false;
        _catchT = 0f; _stepT = 0f; _catchStartY = feet.Y;
        LastCatchTopAbove = top.Y - feet.Y; LastCatchRise = 0f;
        CatchCount++;
        _body.Velocity = Vector3.Zero;
        return true;
    }

    /// <summary>The wall top above the catch point: a floor within WallCatchReach of the feet with room for the standing capsule.</summary>
    bool FindCatchTop(Vector3 wallPoint, Vector3 n, out Vector3 top)
    {
        top = Vector3.Zero;
        var feet = _body.GlobalPosition;
        var probe = wallPoint - n * 0.4f;
        probe.Y = feet.Y + Constants.WallCatchReach + 0.05f;
        var down = Ray(probe, new Vector3(probe.X, feet.Y + 0.25f, probe.Z));
        if (down.Count == 0 || ((Vector3)down["normal"]).Y < 0.7f) return false;
        top = (Vector3)down["position"];
        using var q = new PhysicsShapeQueryParameters3D
        {
            Shape = new CapsuleShape3D { Radius = CapRadius * 0.9f, Height = CapHeight * 0.95f },
            Transform = new Transform3D(Basis.Identity, top + Vector3.Up * (CapHeight * 0.5f + 0.05f)),
            Exclude = new Godot.Collections.Array<Rid> { _body.GetRid() },
        };
        return _body.GetWorld3D().DirectSpaceState.IntersectShape(q, 1).Count == 0;
    }

    /// <summary>Caught on the wall: a short settle (feet catch), then slow steps up (a pulse per step) until the ledge is
    /// in mantle reach, then the mantle grapples over. Jump = bounce away. Letting go of forward holds you in place;
    /// after WallCatchMaxTime (or if the wall goes away) you drop off.</summary>
    void UpdateCatch(float d, MoveInput input)
    {
        _catchT += d;
        _controlLock = Mathf.Max(0f, _controlLock - d);
        var fwdFlat = -_body.GlobalBasis.Z; fwdFlat.Y = 0f; fwdFlat = fwdFlat.Normalized();
        bool forward = input.Move.Y < -0.3f;
        if (input.JumpPressed)
        {
            // bounce away: a wall kick off the caught wall
            var v = _catchN * Constants.WallKickPush + Vector3.Up * LiveTuning.JumpSpeed * Constants.WallKickUpFactor * JumpMultiplier;
            State = MoveState.Airborne;
            LastKickNormal = _catchN; _touchedFloorSinceKick = false;
            _controlLock = Constants.WallKickControlLock;
            _wallTouchT = 99f;
            WallKickCount++; JumpCount++; CatchBounces++;
            StartHold();
            Apply(v);
            return;
        }
        if (_catchT > Constants.WallCatchSettle && TryStartMantle()) { CatchVaults++; LastCatchRise = _body.GlobalPosition.Y - _catchStartY; return; }
        bool wall = CastWall(-_catchN, out var cn) && cn.Dot(_catchN) > 0.8f;
        if (!wall) wall = CastWall(fwdFlat, out cn) && cn.Dot(_catchN) > 0.8f;
        if (!wall || _catchT > Constants.WallCatchMaxTime || _body.IsOnFloor() && _catchT > Constants.WallCatchSettle + 0.1f)
        {
            State = MoveState.Airborne; CatchDrops++;
            Apply(_catchN * 1.5f);
            return;
        }
        float up = 0f;
        if (_catchT > Constants.WallCatchSettle && forward)
        {
            // slow steps: each step is a smooth pulse (0 -> peak -> 0) averaging WallCatchStepSpeed
            if (_stepT == 0f || Mathf.FloorToInt(_stepT + d / Constants.WallCatchStepTime) > Mathf.FloorToInt(_stepT)) CatchSteps++;
            _stepT += d / Constants.WallCatchStepTime;
            up = Constants.WallCatchStepSpeed * (1f - Mathf.Cos(Mathf.Tau * (_stepT - Mathf.Floor(_stepT))));
        }
        Apply(-_catchN * 0.6f + Vector3.Up * up);
        LastCatchRise = _body.GlobalPosition.Y - _catchStartY;
    }
    float _stepT;

    // ---------- v6.2.1 head-on wall stick / hold-jump run-up (Oriid via Duke) ----------
    public int StickCount { get; private set; }
    public int RunUpHandoffs { get; private set; }   // v6.2.1: sprint run-up -> held-jump WallStick run-up
    public int StickKicks { get; private set; }
    public int StickRunUps { get; private set; }
    public int StickSlides { get; private set; }
    public int StickVaults { get; private set; }
    public float LastStickTopAbove { get; private set; } = -1f;   // -1 = no ledge within WallRunUpMaxHeight
    public bool IsStickRunningUp => State == MoveState.WallStick && _stickPhase == 1;
    public bool IsStickSliding => State == MoveState.WallStick && _stickPhase == 2;
    Vector3 _stickN, _stickLastN, _airHoriz; float _stickT; int _stickPhase; bool _stickReleased, _stickHasTop;

    /// <summary>Airborne with jump held, moving head-on (within WallStickMaxAngle of the normal) into a wall at
    /// WallStickMinSpeed or more: stick to it. Adults only (the caller checks ParkourLocked - the kid keeps the 1.2 m climb).</summary>
    bool TryStartStick()
    {
        if (_airHoriz.Length() < LiveTuning.WallStickMinSpeed) return false;
        var dir = _airHoriz.Normalized();
        if (!CastWall(dir, out var n)) return false;
        n.Y = 0f; n = n.Normalized();
        if (n.Dot(-dir) < Mathf.Cos(Mathf.DegToRad(Constants.WallStickMaxAngle))) return false;
        if (n.Dot(_stickLastN) > 0.9f) return false;   // one stick per wall until you touch the floor
        State = MoveState.WallStick;
        _stickN = n; _stickLastN = n; _stickT = 0f; _stickPhase = 0; _stickReleased = false;
        IsRunningUp = false; IsClimbing = false; _holdActive = false;
        _stickHasTop = FindStickTop(n, out var top);
        LastStickTopAbove = _stickHasTop ? top.Y - _floorY : -1f;
        StickCount++;
        _body.Velocity = Vector3.Zero;
        return true;
    }

    /// <summary>A standable ledge at most WallRunUpMaxHeight above the feet, just behind the wall face.</summary>
    bool FindStickTop(Vector3 n, out Vector3 top)
    {
        top = Vector3.Zero;
        var feet = _body.GlobalPosition;
        var hit = Ray(feet + Vector3.Up, feet + Vector3.Up - n * (CapRadius + 0.8f));
        if (hit.Count == 0) return false;
        var probe = (Vector3)hit["position"] - n * 0.4f;
        probe.Y = _floorY + LiveTuning.WallRunUpMaxHeight + 0.05f;   // measured from the ground you jumped from (= the wall height), not the airborne feet
        var down = Ray(probe, new Vector3(probe.X, feet.Y + 0.25f, probe.Z));
        if (down.Count == 0 || ((Vector3)down["normal"]).Y < 0.7f) return false;   // a ray starting inside a taller wall finds nothing
        top = (Vector3)down["position"];
        using var q = new PhysicsShapeQueryParameters3D
        {
            Shape = new CapsuleShape3D { Radius = CapRadius * 0.9f, Height = CapHeight * 0.95f },
            Transform = new Transform3D(Basis.Identity, top + Vector3.Up * (CapHeight * 0.5f + 0.05f)),
            Exclude = new Godot.Collections.Array<Rid> { _body.GetRid() },
        };
        return _body.GetWorld3D().DirectSpaceState.IntersectShape(q, 1).Count == 0;
    }

    /// <summary>Phase 0 stick (WallStickTime, velocity zero) -> held jump + ledge in reach: phase 1 run up and mantle;
    /// otherwise phase 2 slow slide down (Oriid canon). Release then press jump at any point = wall kick (chains).</summary>
    void UpdateStick(float d, MoveInput input)
    {
        _stickT += d;
        if (!input.JumpHeld) _stickReleased = true;
        if (_stickReleased && input.JumpPressed)
        {
            var v = _stickN * Constants.WallKickPush + Vector3.Up * LiveTuning.JumpSpeed * Constants.WallKickUpFactor * JumpMultiplier;
            State = MoveState.Airborne;
            LastKickNormal = _stickN; _touchedFloorSinceKick = false;
            _controlLock = Constants.WallKickControlLock;
            _wallTouchT = 99f;
            WallKickCount++; JumpCount++; StickKicks++;
            StartHold();
            Apply(v);
            return;
        }
        bool wall = CastWall(-_stickN, out var cn) && cn.Dot(_stickN) > 0.8f;
        if (_stickPhase == 0)
        {
            if (_stickT < LiveTuning.WallStickTime) { _body.Velocity = Vector3.Zero; return; }   // held still on the wall
            if (!_stickReleased && _stickHasTop) { _stickPhase = 1; StickRunUps++; }
            else if (_stickReleased) { State = MoveState.Airborne; Apply(_stickN * 1.0f); return; }   // let go, no kick: drop off
            else { _stickPhase = 2; StickSlides++; }
        }
        if (_stickPhase == 1)
        {
            if (TryStartMantle()) { StickVaults++; return; }
            if (_stickReleased) { _stickPhase = 2; StickSlides++; }
            else if (!wall)
            {   // top passed the chest ray: pop over onto it
                State = MoveState.Airborne; StickVaults++;
                var fwd = -_stickN; Apply(fwd * 4f + Vector3.Up * 4f); return;
            }
            else { Apply(-_stickN * 0.6f + Vector3.Up * LiveTuning.WallStickRunUpSpeed); return; }
        }
        // phase 2: slow slide (Oriid canon) - kick still available
        if (!wall || _body.IsOnFloor()) { State = MoveState.Airborne; Apply(_stickN * 0.5f); return; }
        Apply(-_stickN * 0.6f + Vector3.Down * LiveTuning.WallStickSlideSpeed);
    }

    // ---------- v5.1 sprint run-up ----------
    bool TryStartRunUp(Vector3 fwdFlat, bool onFloor)
    {
        if (!IsSprinting || VerticalWallRun || (!onFloor && _coyote <= 0f)) return false;
        var from = _body.GlobalPosition + Vector3.Up * 1.0f;
        var hit = Ray(from, from + fwdFlat * (CapRadius + 1.2f));   // generous: press jump up to ~1.2 m out
        if (hit.Count == 0) return false;
        var n = (Vector3)hit["normal"];
        if (Mathf.Abs(n.Y) > 0.3f || n.Dot(fwdFlat) > -Constants.RunUpFacing) return false;
        IsRunningUp = true; RunUpCount++;
        _runUpStartY = _body.GlobalPosition.Y;
        _coyote = 0f;
        LastRunUpRise = 0f;
        JumpCount++;
        State = MoveState.Airborne;
        Apply(-n * 4f + Vector3.Up * Constants.RunUpSpeed);
        return true;
    }

    void Apply(Vector3 vel)
    {
        _body.Velocity = vel;
        _body.MoveAndSlide();
        HorizontalSpeed = new Vector3(_body.Velocity.X, 0, _body.Velocity.Z).Length();
        if (State != MoveState.WallRun && State != MoveState.Mantle && State != MoveState.WallCatch && State != MoveState.WallStick)
            State = _body.IsOnFloor() ? MoveState.Grounded : MoveState.Airborne;
    }

    // ---------- Wall-run ----------
    bool TryStartWallRun(ref Vector3 vel, Vector3 horiz, bool forward)
    {
        if (_wallRunCooldown > 0f || !forward) return false;
        if (vel.Y > 4f) return false; // let the jump rise first, catch the wall near the top of the arc
        if (horiz.Length() < Constants.WallRunMinSpeed) return false;
        var right = _body.GlobalBasis.X; right.Y = 0; right = right.Normalized();
        Vector3 n;
        if (!CastWall(right, out n) && !CastWall(-right, out n)) return false;
        if (!_touchedFloorSinceWallRun && n.Dot(_lastWallNormal) > 0.9f) return false; // no re-grab of the same wall mid-air
        // must be running roughly along the wall, not into it
        if (!WallRunSurface.AngleOk(horiz.Normalized().Dot(n), LiveTuning.Get("move.wall_forgive", Constants.WallForgive))) return false;
        State = MoveState.WallRun;
        WallRunTimeLeft = Constants.WallRunDuration;
        WallRunCount++;
        _wallNormal = n;
        vel.Y = Mathf.Clamp(vel.Y, 0.5f, 2.5f);
        return true;
    }

    void EndWallRun()
    {
        State = MoveState.Airborne;
        _wallRunCooldown = 0.25f;
        _lastWallNormal = _wallNormal;
        _touchedFloorSinceWallRun = false;
        WallRunTimeLeft = 0f;
    }

    /// <summary>Run-up wall check: chest ray as long as the run-up start reach (you may press Space ~1 m out).</summary>
    bool RunUpWall(Vector3 dir, out Vector3 normal)
    {
        normal = Vector3.Zero;
        var from = _body.GlobalPosition + Vector3.Up * 1.0f;
        var hit = Ray(from, from + dir * (CapRadius + 1.3f));
        if (hit.Count == 0) return false;
        normal = (Vector3)hit["normal"];
        return Mathf.Abs(normal.Y) < 0.3f;
    }

    bool CastWall(Vector3 dir, out Vector3 normal)
    {
        normal = Vector3.Zero;
        var from = _body.GlobalPosition + Vector3.Up * 1.0f;
        var hit = Ray(from, from + dir * (CapRadius + 0.55f));
        if (hit.Count == 0 || !SurfaceOk(hit)) return false;
        normal = (Vector3)hit["normal"];
        return Mathf.Abs(normal.Y) < 0.3f;
    }

    static bool SurfaceOk(Godot.Collections.Dictionary hit)
    {
        var body = hit.ContainsKey("collider") ? hit["collider"].AsGodotObject() as Node : null;
        return WallRunSurface.Allows(body);
    }

    /// <summary>Adult fraction of entry speed kept through a mantle. The kid is forced to 0.</summary>
    public float CarryFraction => ChildBody ? 0f : Mathf.Clamp(LiveTuning.MomentumCarry, 0f, 1f);

    // ---------- Mantle ----------
    bool TryStartMantle()
    {
        var fwd = -_body.GlobalBasis.Z; fwd.Y = 0; fwd = fwd.Normalized();
        var feet = _body.GlobalPosition;
        Godot.Collections.Dictionary wall = null;
        var hs = ChildBody ? new[] { 0.3f, 0.6f, 0.9f } : new[] { 0.4f, 0.9f, 1.4f };
        foreach (float h in hs)
        {
            var from = feet + Vector3.Up * h;
            var hit = Ray(from, from + fwd * (CapRadius + 0.6f));
            if (hit.Count > 0 && Mathf.Abs(((Vector3)hit["normal"]).Y) < 0.3f) { wall = hit; break; }
        }
        if (wall == null) return false;
        var wallN = (Vector3)wall["normal"];
        var probe = (Vector3)wall["position"] - wallN * 0.4f;
        // v5.5 child: the ledge is measured from the ground it last stood on, so a jump can't stretch the reach
        float baseY = ChildBody ? Mathf.Min(feet.Y, _floorY) : feet.Y;
        if (ChildBody && feet.Y - _floorY > MantleReach) baseY = feet.Y - 0.01f;   // fell / stepped off something higher
        float magnet = ChildBody ? 0f : LiveTuning.Get("move.ledge_magnet", Constants.LedgeMagnet);
        probe.Y = baseY + MantleReach + magnet + 0.05f;
        if (probe.Y - feet.Y < 0.3f) return false;   // already above anything within reach of the ground
        var down = Ray(probe, probe - Vector3.Up * (probe.Y - feet.Y - 0.25f));
        if (down.Count == 0) return false;
        var top = (Vector3)down["position"];
        if (((Vector3)down["normal"]).Y < 0.7f) return false;
        float reach = MantleReach + magnet;
        float rise = top.Y - baseY;
        if (top.Y - feet.Y < 0.25f || rise > reach) return false;
        // A tap's discrete arc sits a little above v^2/2g. Without a hold boost or a climb verb, that must not
        // pull a 4 m top into the 1.63 m reach. Run-up, stick and wall-run still mantle from the body.
        bool climbing = IsRunningUp || State is MoveState.WallStick or MoveState.WallRun or MoveState.WallCatch;
        if (!climbing && !ChildBody && !_holdCounted)
        {
            float apex = LiveTuning.JumpSpeed * LiveTuning.JumpSpeed / (2f * Constants.Gravity);
            // The magnet adds a short reach. It does not turn a tap into a 4 m mantle.
            if (top.Y > _floorY + apex + MantleReach + 0.02f) return false;
        }
        // clearance for the standing capsule on the ledge
        using var q = new PhysicsShapeQueryParameters3D
        {
            Shape = new CapsuleShape3D { Radius = CapRadius * 0.9f, Height = CapHeight * 0.95f },
            Transform = new Transform3D(Basis.Identity, top + Vector3.Up * (CapHeight * 0.5f + 0.05f)),
            Exclude = new Godot.Collections.Array<Rid> { _body.GetRid() },
        };
        if (_body.GetWorld3D().DirectSpaceState.IntersectShape(q, 1).Count > 0) return false;

        _mantleFrom = feet;
        _mantleTo = top + Vector3.Up * 0.02f;
        _mantleT = 0f;
        LastMantleRise = top.Y - feet.Y;
        State = MoveState.Mantle;
        var flat = new Vector3(_body.Velocity.X, 0f, _body.Velocity.Z);
        _carry = flat * CarryFraction;
        _body.Velocity = Vector3.Zero;
        MantleCount++;
        return true;
    }

    void UpdateMantle(float d)
    {
        _mantleT += d / MantleTime;
        float t = Mathf.Clamp(_mantleT, 0f, 1f);
        Vector3 p;
        if (t < 0.6f) { float k = t / 0.6f; p = _mantleFrom; p.Y = Mathf.Lerp(_mantleFrom.Y, _mantleTo.Y + 0.05f, k); }
        else { float k = (t - 0.6f) / 0.4f; p = _mantleFrom.Lerp(_mantleTo, k); p.Y = _mantleTo.Y + 0.05f * (1f - k); }
        _body.GlobalPosition = p;
        if (t >= 1f)
        {
            var fwd = -_body.GlobalBasis.Z; fwd.Y = 0;
            _body.Velocity = _carry.LengthSquared() > 1f ? _carry : fwd.Normalized() * 2f;
            _carry = Vector3.Zero;
            State = MoveState.Grounded;
            _body.MoveAndSlide();
        }
    }

    // ---------- Crouch ----------
    void UpdateCrouch(bool want, bool prone = false)
    {
        if (want && IsCrouching && prone != IsProne)
        {   // crouch <-> prone
            float proneH = LiveTuning.Get("move.prone_height", Constants.ProneHeight);
            if (!prone && Ray(_body.GlobalPosition + Vector3.Up * (proneH - 0.1f), _body.GlobalPosition + Vector3.Up * (CrouchH + 0.05f)).Count > 0) return;
            IsProne = prone;
            float hp = prone ? Mathf.Min(proneH, CrouchH) : CrouchH;
            _capsule.Height = Mathf.Max(hp, _capsule.Radius * 2f + 0.01f);
            _shapeNode.Position = new Vector3(0, _capsule.Height * 0.5f, 0);
            if (_visual != null) _visual.Scale = new Vector3(VisualBase, VisualBase * hp / CapHeight, VisualBase);
            return;
        }
        if (want == IsCrouching) return;
        if (!want)
        {
            var from = _body.GlobalPosition + Vector3.Up * (CrouchH - 0.1f);
            if (Ray(from, _body.GlobalPosition + Vector3.Up * (CapHeight + 0.05f)).Count > 0) return; // head blocked
        }
        IsCrouching = want;
        IsProne = want && prone;
        float h = want ? (IsProne ? Mathf.Min(LiveTuning.Get("move.prone_height", Constants.ProneHeight), CrouchH) : CrouchH) : CapHeight;
        _capsule.Height = Mathf.Max(h, _capsule.Radius * 2f + 0.01f);
        _shapeNode.Position = new Vector3(0, h * 0.5f, 0);
        if (_visual != null) _visual.Scale = new Vector3(VisualBase, VisualBase * h / CapHeight, VisualBase);
    }

    Godot.Collections.Dictionary Ray(Vector3 from, Vector3 to)
    {
        using var q = PhysicsRayQueryParameters3D.Create(from, to);
        q.Exclude = new Godot.Collections.Array<Rid> { _body.GetRid() };
        q.CollideWithAreas = false;
        // world geometry only: ignore rigid props/dummies for parkour surfaces? keep them — crates are climbable.
        return _body.GetWorld3D().DirectSpaceState.IntersectRay(q);
    }
}
