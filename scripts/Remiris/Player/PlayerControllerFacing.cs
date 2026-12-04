using Godot;
using Remiris.Shared;

namespace Remiris.Player;

/// <summary>
/// v9 movement feel (Oriid 12/03: "the player is moving stiffly, in combat the camera should swap from free look to follow
/// look so the camera causes the player to turn in combat in a natural way") [DRAFT - Claude, PROTOTYPE numbers in Constants].
/// The body's yaw is the camera heading (the mouse and stick turn it). The character model (the Visual node) now keeps its own
/// facing:
///   Free look (out of combat): the model turns smoothly toward where it is moving and keeps its facing when standing, so the
///   camera orbits freely and walking toward the camera shows the face, not a backward walk.
///   Follow look (in combat): on the way in the camera swings in behind the model (CombatCamSwing), then the model tracks the
///   camera heading (or the lock target) at a turn rate, so turning the camera turns the fighter.
/// Swings, guards, aiming, charges and climbing snap the model to the camera heading (attacks go where the camera points).
/// </summary>
public partial class PlayerController
{
    /// <summary>The model's world yaw (radians, Godot's: 0 faces -Z).</summary>
    public float FacingYaw { get; private set; }
    /// <summary>True while the follow-look camera (combat) is on.</summary>
    public bool FollowLook { get; private set; }
    /// <summary>Tests: times the camera swung in behind the model on entering combat.</summary>
    public int CamSwings { get; private set; }
    public bool CamSwinging => _camSwingT > 0f;
    /// <summary>The model's flat forward.</summary>
    public Vector3 FacingForward => new(-Mathf.Sin(FacingYaw), 0f, -Mathf.Cos(FacingYaw));

    bool _facingInit;
    int _facingTeleports;
    float _camSwingT, _camSwingFrom, _camSwingTo;
    Node3D _facingVis;

    /// <summary>Snap the model to the camera heading (respawns, cutscenes, tests).</summary>
    public void FaceCameraNow() { FacingYaw = Rotation.Y; ApplyFacing(); }

    /// <summary>True when the model must face the camera heading right away (the move goes where the camera points).</summary>
    bool FacingLocked()
    {
        if (Combat != null && Combat.Phase != CombatPhase.Idle) return true;
        if (Aiming || IsBlocking || (Caster != null && (Caster.IsCharging || Caster.ChargeBanked))) return true;
        if (Movement == null) return false;
        if (Movement.IsClimbing || Movement.IsProne) return true;
        return Movement.State is MoveState.Mantle or MoveState.WallCatch or MoveState.WallStick;
    }

    Node3D _followFoe;
    float _followPickT;
    public int CameraFollowTurns { get; private set; }
    /// <summary>Camera follow (combat options, off by default): in a fight without lock-on, the view turns toward the nearest
    /// foe once it is out of view, gently or strongly. The look stick still adds on top.</summary>
    void CameraFollowTick(float d, bool combat)
    {
        int mode = Remiris.Core.CombatAssists.CameraFollow;
        if (mode == 0 || !combat || Lock.Locked || CoopYaw != null || _camSwingT > 0f) { _followFoe = null; return; }
        _followPickT -= d;
        if (_followPickT <= 0f || _followFoe == null || !IsInstanceValid(_followFoe))
        {
            _followPickT = 0.25f; _followFoe = null;
            float best = Constants.CameraFollowRange * Constants.CameraFollowRange;
            foreach (var n in GetTree().GetNodesInGroup("enemy"))
                if (n is Remiris.AI.EnemyAI e && IsInstanceValid(e) && !e.Health.IsDead && e.GlobalPosition.DistanceSquaredTo(GlobalPosition) is float d2 && d2 < best)
                { best = d2; _followFoe = e; }
        }
        if (_followFoe == null) return;
        var to = _followFoe.GlobalPosition - GlobalPosition; to.Y = 0f;
        if (to.LengthSquared() < 0.25f) return;
        float wantYaw = Mathf.Atan2(-to.X, -to.Z);   // the body's -Z looks along the view
        float gap = Mathf.Wrap(wantYaw - Rotation.Y, -Mathf.Pi, Mathf.Pi);
        float free = Constants.CameraFollowFreeAngle;
        if (Mathf.Abs(gap) <= free) return;
        float rate = mode == 2 ? Constants.CameraFollowStrongRate : Constants.CameraFollowGentleRate;
        float step = Mathf.Min(rate * d, Mathf.Abs(gap) - free) * Mathf.Sign(gap);
        RotateY(step);
        CameraFollowTurns++;
    }

    void FacingTick(float d)
    {
        _facingVis ??= GetNodeOrNull<Node3D>("Visual");
        if (_facingVis == null) return;
        // a teleport (respawn, door, test placement) faces the model the way it put the body
        int tp = Movement?.TeleportCount ?? 0;
        if (!_facingInit || tp != _facingTeleports) { _facingInit = true; _facingTeleports = tp; FacingYaw = Rotation.Y; _camSwingT = 0f; }
        bool combat = InCombat;
        // ---- entering combat: the camera swings in behind the model (lock-on and the co-op view own the heading themselves)
        if (combat && !FollowLook)
        {
            float gap = Mathf.Wrap(FacingYaw - Rotation.Y, -Mathf.Pi, Mathf.Pi);
            if (!Lock.Locked && CoopYaw == null && Mathf.Abs(gap) > Constants.CombatCamSwingMinGap)
            { _camSwingT = Constants.CombatCamSwing; _camSwingFrom = Rotation.Y; _camSwingTo = Rotation.Y + gap; CamSwings++; }
        }
        if (!combat) _camSwingT = 0f;
        FollowLook = combat;
        if (_camSwingT > 0f)
        {   // eased (smoothstep); the look stick still adds on top, since it turned Rotation this frame
            float prev = Ease(1f - _camSwingT / Constants.CombatCamSwing);
            _camSwingT = Mathf.Max(0f, _camSwingT - d);
            float now = Ease(1f - _camSwingT / Constants.CombatCamSwing);
            RotateY((_camSwingTo - _camSwingFrom) * (now - prev));
        }

        CameraFollowTick(d, combat);

        float want = FacingYaw, rate;
        var flat = new Vector2(Velocity.X, Velocity.Z);
        if (FacingLocked()) { want = Rotation.Y; rate = Constants.FacingSnapRate; }
        else if (combat)
        {
            want = Rotation.Y;
            if (Lock.Locked && Lock.Target != null && IsInstanceValid(Lock.Target))
            {
                var to = Lock.Target.GlobalPosition - GlobalPosition;
                if (to.X * to.X + to.Z * to.Z > 0.04f) want = Mathf.Atan2(-to.X, -to.Z);
            }
            rate = Constants.FacingCombatRate;
        }
        else if (flat.Length() > Constants.FacingMoveMin)
        {   // free look: face the way the body is going
            want = Mathf.Atan2(-flat.X, -flat.Y);
            rate = Constants.FacingFreeRate * (Movement?.IsSprinting == true ? Constants.FacingSprintMult : 1f);
        }
        else rate = 0f;   // standing: keep the world facing while the camera orbits
        if (rate > 0f)
        {   // turn rate with a soft finish: exponential toward the goal, capped at the rate
            float dy = Mathf.Wrap(want - FacingYaw, -Mathf.Pi, Mathf.Pi);
            float step = dy * (1f - Mathf.Exp(-Constants.FacingSmooth * d));
            float cap = rate * d;
            FacingYaw = Mathf.Wrap(FacingYaw + Mathf.Clamp(step, -cap, cap), -Mathf.Pi, Mathf.Pi);
            if (Mathf.Abs(dy) < 0.002f) FacingYaw = want;
        }
        ApplyFacing();
    }

    static float Ease(float t) { t = Mathf.Clamp(t, 0f, 1f); return t * t * (3f - 2f * t); }

    void ApplyFacing()
    {
        _facingVis ??= GetNodeOrNull<Node3D>("Visual");
        if (_facingVis == null) return;
        var r = _facingVis.Rotation;
        _facingVis.Rotation = new Vector3(r.X, Mathf.Wrap(FacingYaw - Rotation.Y, -Mathf.Pi, Mathf.Pi), r.Z);
    }
}
