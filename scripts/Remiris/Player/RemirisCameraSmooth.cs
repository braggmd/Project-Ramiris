using Godot;
using Remiris.Shared;

namespace Remiris.Player;

/// <summary>
/// v10 camera feel (Oriid 12/11 playtest: "this camera system ... is just really choppy and jittery and just low quality").
/// The body moves 60 times a second (physics) but the screen draws at whatever the display runs at, and when a frame runs
/// long two physics steps land in one frame. A camera nailed to the body therefore shows uneven steps (judder). Now:
///   - Each drawn frame the rig and the player's model sit where the body WAS between its last two physics steps
///     (position, physics-driven turns such as the look stick and the lock-on, and the model's facing), so motion is even
///     at any frame rate. Physics code still sees the true, un-offset positions: the offsets are cleared at the start of
///     every physics step and put back when the frame is drawn.
///   - The boom pulls in at once when a wall comes between (never clips) but eases back out (no pumping on a wall edge).
///   - Steps, stairs and small drops are followed with a short vertical lag (at most CameraStepLagMax).
/// A teleport (respawn, door, Dawnlight step) snaps; nothing is smoothed across it. [DRAFT - Claude, PROTOTYPE numbers]
/// </summary>
public partial class RemirisCamera
{
    /// <summary>Tests and the debug panel: draw-frame smoothing on or off.</summary>
    public static bool Interpolate = true;

    Node3D _visual;
    Vector3 _tickStartPos, _tickEndPos;
    float _tickStartYaw, _tickEndYaw, _tickStartFacing, _tickEndFacing;
    bool _tickSeen;
    Vector3 _renderLocal;
    float _smoothY, _smoothLen = -1f;
    bool _smoothYInit;

    /// <summary>World offset the drawn frame adds to the body's true position (interpolation plus the step lag).</summary>
    public Vector3 RenderOffset { get; private set; }
    /// <summary>Radians the drawn frame turns back from the body's true heading (the part of the last physics turn not yet shown).</summary>
    public float RenderYawOffset { get; private set; }
    /// <summary>Boom length actually shown (eases out after a wall, pulls in at once).</summary>
    public float ShownBoom => _smoothLen;
    /// <summary>Frames drawn with an interpolated offset (tests).</summary>
    public int SmoothFrames { get; private set; }
    /// <summary>Physics steps that moved further than CameraSnapDistance (shown as a snap).</summary>
    public int Snaps { get; private set; }

    /// <summary>Start of a physics step: put everything back where physics expects it.</summary>
    internal void BeginTick()
    {
        if (_owner == null || !IsInstanceValid(_owner)) return;
        ClearRenderOffsets();
        _tickStartPos = _owner.GlobalPosition;
        _tickStartYaw = _owner.Rotation.Y;
        _tickStartFacing = _owner is PlayerController pc ? pc.FacingYaw : _tickStartYaw;
    }

    /// <summary>End of a physics step (the rig's physics runs last): record where the step put the body.</summary>
    void EndTick()
    {
        _tickEndPos = _owner.GlobalPosition;
        _tickEndYaw = _owner.Rotation.Y;
        _tickEndFacing = _owner is PlayerController pc ? pc.FacingYaw : _tickEndYaw;
        if (!_tickSeen) { _tickStartPos = _tickEndPos; _tickStartYaw = _tickEndYaw; _tickStartFacing = _tickEndFacing; }
        _tickSeen = true;
    }

    void ClearRenderOffsets()
    {
        _renderLocal = Vector3.Zero; RenderOffset = Vector3.Zero; RenderYawOffset = 0f;
        Position = new Vector3(0f, _baseH + _bob, 0f);
        Rotation = new Vector3(Pitch, 0f, 0f);
        if (_visual != null && IsInstanceValid(_visual))
        {
            _visual.Position = Vector3.Zero;
            if (_owner is PlayerController pc)
            {
                var r = _visual.Rotation;
                _visual.Rotation = new Vector3(r.X, Mathf.Wrap(pc.FacingYaw - _owner.Rotation.Y, -Mathf.Pi, Mathf.Pi), r.Z);
            }
        }
    }

    /// <summary>Drawn frame: place the rig and the model between the last two physics steps, lag steps, ease the boom.</summary>
    void RenderSmooth(float d)
    {
        if (_owner == null || !IsInstanceValid(_owner) || Arm == null) return;
        if (!Interpolate || !_tickSeen) { ClearRenderOffsets(); EaseBoom(d, snap: true); return; }
        float f = Mathf.Clamp((float)Engine.GetPhysicsInterpolationFraction(), 0f, 1f);
        var move = _tickEndPos - _tickStartPos;
        bool snap = move.Length() > Constants.CameraSnapDistance;
        if (snap) { move = Vector3.Zero; Snaps++; }
        float yawStep = Mathf.Wrap(_tickEndYaw - _tickStartYaw, -Mathf.Pi, Mathf.Pi);
        if (Mathf.Abs(yawStep) > Constants.CameraSnapYaw) yawStep = 0f;
        var interp = -(1f - f) * move;

        // short vertical lag over steps and stairs (never more than CameraStepLagMax)
        float trueY = _tickEndPos.Y + interp.Y;
        if (!_smoothYInit || snap || Mathf.Abs(_smoothY - trueY) > 1f) { _smoothY = trueY; _smoothYInit = true; }
        bool floor = _owner is CharacterBody3D cb && cb.IsOnFloor();
        float rate = floor ? Constants.CameraStepFollow : Constants.CameraAirFollow;
        _smoothY = Mathf.Lerp(_smoothY, trueY, 1f - Mathf.Exp(-rate * d));
        _smoothY = Mathf.Clamp(_smoothY, trueY - Constants.CameraStepLagMax, trueY + Constants.CameraStepLagMax);
        var rigWorld = interp + new Vector3(0f, _smoothY - trueY, 0f);

        var inv = _owner.GlobalBasis.Orthonormalized().Inverse();
        RenderOffset = rigWorld;
        RenderYawOffset = -(1f - f) * yawStep;
        _renderLocal = inv * rigWorld;
        Position = new Vector3(0f, _baseH + _bob, 0f) + _renderLocal;
        Rotation = new Vector3(Pitch, RenderYawOffset, 0f);
        if (_visual != null && IsInstanceValid(_visual))
        {
            _visual.Position = inv * interp;
            float facing = _owner is PlayerController
                ? _tickStartFacing + Mathf.Wrap(_tickEndFacing - _tickStartFacing, -Mathf.Pi, Mathf.Pi) * f
                : _owner.Rotation.Y;
            if (_owner is PlayerController pc && Mathf.Abs(Mathf.Wrap(pc.FacingYaw - _tickEndFacing, -Mathf.Pi, Mathf.Pi)) > 0.001f) facing = pc.FacingYaw;   // set outside a step: show it as is
            var r = _visual.Rotation;
            _visual.Rotation = new Vector3(r.X, Mathf.Wrap(facing - _owner.Rotation.Y, -Mathf.Pi, Mathf.Pi), r.Z);
        }
        if (interp.LengthSquared() > 1e-8f || Mathf.Abs(RenderYawOffset) > 1e-5f) SmoothFrames++;
        EaseBoom(d, snap);
    }

    /// <summary>The boom: in at once when something comes between (no clipping), back out softly.</summary>
    void EaseBoom(float d, bool snap)
    {
        if (Camera == null || !IsInstanceValid(Camera)) return;
        float hit = Arm.GetHitLength();
        if (_smoothLen < 0f || snap || hit <= _smoothLen) _smoothLen = hit;
        else _smoothLen = Mathf.Lerp(_smoothLen, hit, 1f - Mathf.Exp(-Constants.CameraBoomEaseOut * d));
        Camera.Position = new Vector3(0f, 0f, _smoothLen);
    }

    float _speedFov;
    /// <summary>Degrees the view widens at speed (sprint reads fast; 12/11 "a little sluggish"). Off with reduced motion.</summary>
    public float SpeedFovNow => _speedFov;
    float SpeedFov(float d)
    {
        float want = 0f;
        if (_owner is CharacterBody3D b && Remiris.Feedback.FeedbackSettings.ShakeEnabled)
        {
            float v = new Vector2(b.Velocity.X, b.Velocity.Z).Length();
            want = Constants.CameraSpeedFov * Mathf.Clamp((v - Constants.WalkSpeed) / Mathf.Max(0.1f, Constants.SprintSpeed - Constants.WalkSpeed), 0f, 1f);
        }
        _speedFov = Mathf.Lerp(_speedFov, want, 1f - Mathf.Exp(-Constants.CameraSpeedFovRate * d));
        return _speedFov;
    }

    /// <summary>A teleport by code: show the new place at once (no smoothing across it).</summary>
    public void SnapView()
    {
        if (_owner == null) return;
        _tickStartPos = _tickEndPos = _owner.GlobalPosition;
        _tickStartYaw = _tickEndYaw = _owner.Rotation.Y;
        _smoothYInit = false; _smoothLen = -1f;
    }
}

/// <summary>Runs first in every physics step and clears the rig's draw-frame offsets (RemirisCameraSmooth).</summary>
public partial class CameraTickStart : Node
{
    public RemirisCamera Rig;
    public override void _Ready() => ProcessPhysicsPriority = -1000;
    public override void _PhysicsProcess(double delta) { if (Rig != null && IsInstanceValid(Rig)) Rig.BeginTick(); }
}
