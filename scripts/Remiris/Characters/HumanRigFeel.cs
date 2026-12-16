using Godot;
using Remiris.Movement;
using Remiris.Shared;

namespace Remiris.Characters;

/// <summary>Combat feel pass 2 (Oriid 12/10: run and movement like Zenless Zone Zero; lock-on strafe) [DRAFT - Claude].
/// Additive layers over the locomotion clips, so the key-pose clips stay the base:
/// - Momentum: the body tips into a start (the whole figure, from the feet) and sits back into a hard stop; the head stays
///   level. Sharp turns bank the body into the turn, more at speed. A sprint twists shoulders against hips harder.
/// - Lock-on strafe: under lock, walking sideways or back no longer slides a forward-facing body. The legs turn to the
///   travel direction (up to ~60 degrees, or backpedal past 110) and run their normal cycle, while the spine and head
///   counter-turn so the chest and eyes stay on the target. The real run under lock (LockRunning) faces the run instead.
/// Numbers PROTOTYPE in Constants (Loco* block).</summary>
public partial class HumanRig
{
    float _hsPrev = float.NaN, _accel, _gaitSteady;
    /// <summary>The legs' turn away from the model's facing this frame (radians, + = to the left); 0 when not strafing.</summary>
    public float StrafeLegYaw { get; private set; }
    public float Bank { get; private set; }
    public float MomentumLean { get; private set; }

    /// <summary>Under lock: how far the legs turn toward the travel direction (0 = none). Called before the gait reads
    /// fwd/side so the clips play a forward cycle along the legs' own heading.</summary>
    float LockStrafeYaw(float fwd, float side, float hs, MoveState state, bool crouch)
    {
        // body feel 12/16: the same under follow look with no lock (the model faces the camera's way in a fight, so a
        // sideways or backward stick slid a forward-facing body exactly as it did under lock)
        bool held = _p?.Lock != null && (_p.Lock.Locked || _p.FollowLook);
        if (!held || _p.LockRunning || state != MoveState.Grounded || crouch || hs < Constants.LocoStrafeMinSpeed) return 0f;
        if (_p.Combat != null && _p.Combat.Phase != CombatPhase.Idle) return 0f;   // a swing owns the body
        float a = Mathf.Atan2(-side, fwd);   // + = travel to the model's left
        if (Mathf.Abs(a) > Mathf.DegToRad(110f)) a = Mathf.Wrap(a - Mathf.Pi, -Mathf.Pi, Mathf.Pi);   // backpedal: legs face back-ish, the back clip plays
        return Mathf.Clamp(a, -Constants.LocoStrafeHipYaw, Constants.LocoStrafeHipYaw);
    }

    /// <summary>Turn the whole figure by the legs' yaw and counter-turn the spine and head (after the pose and LockLook).</summary>
    void ApplyStrafeYaw(float legYaw)
    {
        StrafeLegYaw = Mathf.Lerp(StrafeLegYaw, legYaw, 1f - Mathf.Exp(-Constants.LocoStrafeBlend * _dt));
        if (Mathf.Abs(StrafeLegYaw) < 0.01f) return;
        _rootRotT.Y += StrafeLegYaw;
        // the upper body turns back: spine (with chest share), then the head finishes the turn
        Set(Joint.SpineY, _target[Joint.SpineY] - StrafeLegYaw * 0.9f);
        Set(Joint.HeadY, _target[Joint.HeadY] - StrafeLegYaw * 1.05f);
        Pose = Pose + "-strafe";
    }

    /// <summary>Momentum lean, turn bank, sprint twist and a level head on the grounded run.</summary>
    void LocoFeel(float d, float hs, float runN, float sprintN, float s)
    {
        if (d <= 0f) return;
        if (!float.IsNaN(_hsPrev)) _accel = Mathf.Lerp(_accel, (hs - _hsPrev) / d, 1f - Mathf.Exp(-Constants.LocoAccelSmooth * d));
        _hsPrev = hs;
        float accN = Mathf.Clamp(_accel / Constants.LocoAccelRef, -1f, 1f);
        MomentumLean = accN * (accN > 0f ? Constants.LocoStartLean : Constants.LocoStopLean) * Mathf.Clamp(hs / 1.5f + 0.3f, 0f, 1f);
        _rootRotT.X += -MomentumLean;                                  // tip forward into a start, sit back into a stop
        Set(Joint.HeadX, _target[Joint.HeadX] + MomentumLean * 0.7f);  // eyes stay level
        // bank into turns (the model's own yaw rate, from LocoClips), more at speed
        Bank = Mathf.Clamp(_yawRate * hs * Constants.LocoBank, -Constants.LocoBankMax, Constants.LocoBankMax);
        _rootRotT.Z += Bank;
        Set(Joint.HeadY, _target[Joint.HeadY]);
        Set(Joint.SpineZ, _target[Joint.SpineZ] - Bank * 0.4f);        // the chest rights itself a little
        // sprint: shoulders against hips, a touch of bounce
        Set(Joint.SpineY, _target[Joint.SpineY] - s * Constants.LocoSprintTwist * sprintN);
        // body feel 12/16: with the planted leg solved the hips carry the step's dip and the flight's rise themselves
        if (!StanceSolved) _rootPosT.Y += Mathf.Abs(Mathf.Cos(GaitPhase)) * Constants.LocoBounce * runN * (0.5f + 0.5f * sprintN);
        // the legs track their clip closely once the gait is steady (HumanRig.ApplyJoints)
        _gaitSteady = Mathf.MoveToward(_gaitSteady, hs > 0.6f && Mathf.Abs(_accel) < Constants.LocoAccelRef ? 1f : 0f, d / Constants.GaitSteadyTime);
    }

    /// <summary>Wall run on top of its pose: the outer foot reaches toward the wall, the stride is quicker and lighter,
    /// and the body bobs with each plant.</summary>
    void WallRunFeel(float s, float c, float sideSign)
    {
        // feet plant on the wall: thighs swing out toward it
        Set(Joint.ThLZ, _target[Joint.ThLZ] - sideSign * Constants.WallRunFootReach);
        Set(Joint.ThRZ, _target[Joint.ThRZ] - sideSign * Constants.WallRunFootReach);
        _rootPosT.Y += Mathf.Abs(c) * 0.03f;
        Set(Joint.ChestX, _target[Joint.ChestX] + Mathf.Abs(s) * 0.05f);
    }
}
