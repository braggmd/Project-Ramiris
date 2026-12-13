using Godot;
using Remiris.Shared;

namespace Remiris.Characters;

/// <summary>Clip set 2 for the rigged player body (12/13, Claude DRAFT; clips from the vault's
/// Claude/art/tools/anim/clip_set_1213b.py). Every clip lays over the procedural pose it replaces, so with
/// <see cref="UseClips"/> off (or a clip missing) the old code poses still play:
/// - landing impact after a long fall (HR_loco_land_hard), the dodge by direction (HR_mv_dodge_F/B/L/R);
/// - hit reacts from the side the blow came from (HR_hit_F/B/L/R, at a fading weight) and the stagger rock (HR_hit_stagger);
/// - crouch, sneak and crawl (HR_loco_crouch, HR_loco_crouch_walk, HR_loco_crawl);
/// - wall climb and mantle (HR_tr_climb, HR_tr_mantle); ledge hang, shimmy and climb-up through <see cref="PoseClip"/>;
/// - the stone (HR_ST_petrify): the flash pose, then the rig stops and leaves its rotation to the stone's topple.</summary>
public partial class HumanRig
{
    public const float HardLandSpeed = Constants.SkinHardLandSpeed, HardLandLen = Constants.SkinHardLandLen, HitClipLen = Constants.SkinHitClipLen;
    float _landLen = LandClipLen;
    string _landClip = "HR_loco_land";
    /// <summary>For tests: the landing clip under way ("" when none).</summary>
    public string LandClip => _landT >= 0f ? _landClip : "";

    float _fallV;
    /// <summary>Pick the landing by how fast the body came down (m/s): a plain jump lands at its own take-off speed.</summary>
    void StartLanding(float fallSpeed)
    {
        bool hard = fallSpeed >= HardLandSpeed && HasClip("HR_loco_land_hard");
        _landClip = hard ? "HR_loco_land_hard" : "HR_loco_land";
        _landLen = hard ? HardLandLen : LandClipLen;
        _landT = 0f;
    }

    // ---- dodge ----
    /// <summary>The dodge clip by travel against the facing: F, B, L or R.</summary>
    public static string DodgeClipFor(float fwd, float side)
        => Mathf.Abs(side) > Mathf.Abs(fwd) * 1.1f ? (side > 0f ? "HR_mv_dodge_R" : "HR_mv_dodge_L") : fwd < -0.1f ? "HR_mv_dodge_B" : "HR_mv_dodge_F";

    bool DodgeClip(float fwd, float side)
    {
        if (!UseClips) return false;
        if (_dodgeT <= _dt + 1e-4f) _dodgeClip = DodgeClipFor(fwd, side);   // the direction is read once, at the start
        if (!Clips.TryGetValue(_dodgeClip, out var c)) return false;
        Blend(c.Name, _dodgeT);
        if (c.RootY != null) _rootPosT += new Vector3(0f, RootYAt(c, _dodgeT), 0f);
        if (c.RootRot != null) _rootRotT += RootRotAt(c, _dodgeT);
        return true;
    }
    string _dodgeClip = "HR_mv_dodge_F";

    // ---- hit reacts ----
    float _hitT = -1f; string _hitClip = "";
    /// <summary>For tests: the hit react under way ("" when none).</summary>
    public string HitClip => _hitT >= 0f ? _hitClip : "";

    /// <summary>The player took damage: flinch away from where it came from (no source: from the front).</summary>
    void OnHurt(float amount, Node source)
    {
        if (amount <= 0f || _p == null || !IsInstanceValid(_p) || !UseClips) return;
        string side = "F";
        if (source is Node3D s && IsInstanceValid(s) && _visual != null)
        {
            var to = _visual.GlobalBasis.Orthonormalized().Inverse() * (s.GlobalPosition - _visual.GlobalPosition);
            to.Y = 0f;
            if (to.LengthSquared() > 1e-4f)
            {
                float f = -to.Z, x = to.X;
                side = Mathf.Abs(x) > Mathf.Abs(f) ? (x > 0f ? "R" : "L") : f >= 0f ? "F" : "B";
            }
        }
        _hitClip = "HR_hit_" + side;
        if (HasClip(_hitClip)) _hitT = 0f;
    }

    public override void _EnterTree()
    {   // hit reacts: the player's own health (Attach sets _p before the rig enters the tree)
        if (_p == null || !IsInstanceValid(_p) || _p.Health == null) return;
        _p.Health.OnDamaged -= OnHurt;
        _p.Health.OnDamaged += OnHurt;
    }

    public override void _ExitTree()
    {
        if (_p != null && IsInstanceValid(_p) && _p.Health != null) _p.Health.OnDamaged -= OnHurt;
    }

    /// <summary>The flinch, strong at the blow and gone by the clip's end.</summary>
    void HitReact(float d)
    {
        if (_hitT < 0f) return;
        if (!UseClips || _hitT >= HitClipLen) { _hitT = -1f; return; }
        float k = _hitT / HitClipLen, w = Constants.SkinHitWeight * (1f - k * k);
        string keep = Clip;
        Blend(_hitClip, _hitT, w, w * 0.5f);
        if (keep.Length > 0) Clip = keep;   // the clip that leads this frame stays the one tests and sheets read
        _hitT += d;
    }

    // ---- crouch, sneak, crawl ----
    bool CrouchClips(float hs)
    {
        if (!UseClips) return false;
        if (hs < 0.15f) return Blend("HR_loco_crouch", _t);
        float toWalk = Mathf.Clamp((hs - 0.15f) / 0.4f, 0f, 1f);
        Blend("HR_loco_crouch", _t);
        return Blend("HR_loco_crouch_walk", GaitPhase / Mathf.Tau, toWalk, toWalk);
    }

    bool CrawlClip(float hs)
    {
        if (!UseClips) return false;
        float w = Mathf.Clamp(hs / 0.5f, 0f, 1f);
        return w > 0f && Blend("HR_loco_crawl", GaitPhase / Mathf.Tau, w, w);
    }

    // ---- walls ----
    float _mantleU;
    bool ClimbClips(float d, MoveState state)
    {
        if (!UseClips) return false;
        if (state == MoveState.Mantle)
        {
            float len = Mathf.Max(0.05f, _p.Movement?.MantleTime ?? Constants.MantleDuration);
            _mantleU = Mathf.Min(1f, _mantleU + d / len);
            return Blend("HR_tr_mantle", _mantleU);
        }
        _mantleU = 0f;
        return Blend("HR_tr_climb", _t);
    }

    /// <summary>Outside pose layers (ledge hang, shimmy, climb-up): pose from a clip at <paramref name="u"/>. False when
    /// clips are off or there is no such clip, so the caller's code pose plays.</summary>
    public bool PoseClip(string name, float u, float upper = 1f, float legs = 1f)
        => UseClips && Blend(name, u, upper, legs);

    // ---- the stone ----
    float _stoneT = -1f;
    /// <summary>True once the body is stone and its pose has set: the rig no longer moves (the stone tips it as a whole).</summary>
    public bool Frozen { get; private set; }

    /// <summary>Runs in place of the usual pose while the player is stone. True while it owns the frame.</summary>
    bool StoneFrame(float d)
    {
        bool stone = Petrify.IsStone(_p);
        if (!stone) { if (_stoneT >= 0f) { _stoneT = -1f; Frozen = false; } return false; }
        if (_stoneT < 0f) _stoneT = 0f;
        _stoneT += d;
        if (Frozen) return true;
        bool instant = _p.LastStoneInstant;
        if (instant || !UseClips || !HasClip("HR_ST_petrify") || _stoneT >= Constants.StoneJerkSeconds + 0.1f)
        {
            if (!instant && _stoneT < Constants.StoneJerkSeconds + 0.1f) return true;
            Frozen = true;
            return true;
        }
        System.Array.Copy(_a, _target, Joint.Count);
        Blend("HR_ST_petrify", _stoneT);
        Pose = "stone";
        ApplyJoints(1f - Mathf.Exp(-Constants.HumanPoseBlend * 2.5f * d));   // fast: the flash is a jolt
        return true;
    }
}
