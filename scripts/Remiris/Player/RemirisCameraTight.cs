using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.Player;

/// <summary>
/// Camera and HUD lane (12/16): the camera in tight places (measured by the camhud probe).
///   - Doorways: once through a door the over-the-shoulder boom ran straight into the door jamb or the lintel, so the camera
///     sat on the fighter's head until they were a boom's length away (probe: boom 3.5 -> 0.04 m in one step). Now, when
///     the shoulder line is blocked but a line lower (PathLow) or straight behind the fighter (PathRoom) is clear, the
///     boom slides there and goes back out to the shoulder once that side is open again.
///   - A wall at the back: with the boom pulled right in, the fighter's own body thins out (BodyFade) so it never covers
///     the screen; it is solid again as soon as the boom has room.
///   - A locked foe inside arm's reach: the boom moves a little wider so the fighter isn't standing on top of the target.
/// The fighter's heading, the aim and every physics position are untouched. [DRAFT - Claude, PROTOTYPE numbers]
/// </summary>
public partial class RemirisCamera
{
    /// <summary>Tests and the debug panel: off = the camera as it was before this pass (no path slide, no body fade, no lock side step).</summary>
    public static bool TightSpots = true;
    /// <summary>0..1 share of the shoulder offset the boom's path has room for (1 = the shoulder line is clear).</summary>
    public float PathRoom { get; private set; } = 1f;
    /// <summary>Times the boom slid in behind the fighter for a blocked shoulder line (tests).</summary>
    public int PathCentres { get; private set; }
    /// <summary>Metres the boom is moved wider for a locked foe at arm's length.</summary>
    public float LockSide { get; private set; }
    /// <summary>0..1: how far the boom has dropped to head height for a lintel or a low ceiling.</summary>
    public float PathLow { get; private set; }
    float _pathHold, _holdRoom = 1f, _holdLow;
    bool _pathBlocked;
    static float Ease(float now, float want, bool tighten, float d)
    {
        float v = Mathf.Lerp(now, want, 1f - Mathf.Exp(-(tighten ? Constants.CameraPathIn : Constants.CameraPathOut) * d));
        return Mathf.Abs(v - want) < 0.002f ? want : v;
    }

    /// <summary>Physics step: is the shoulder line blocked where a line lower, or straight behind the fighter, is open?</summary>
    void ProbePath(PhysicsDirectSpaceState3D space, float d)
    {
        if (!TightSpots) { PathRoom = 1f; PathLow = 0f; LockSide = 0f; _pathHold = 0f; _pathBlocked = false; return; }
        float len = Arm.SpringLength;
        var back = Arm.GlobalBasis.Z.Normalized();
        float sx = _adultArm.X * _roomRaw, sy = _adultArm.Y;   // where the shoulder offset is heading, not where its ease has got to
        float Reach(float x, float y)
        {
            var from = GlobalTransform * new Vector3(x, y, 0f);
            float r = Constants.CameraProbeRadius + 0.03f;
            float best = len;
            // the boom is a sphere: its top and its outer side must clear too (a lintel, a jamb)
            foreach (var off in new[] { Vector3.Zero, GlobalBasis.Y * r, GlobalBasis.X * (x > 0.01f ? r : 0f) })
            {
                if (off == Vector3.Zero && best < len) continue;
                var q = PhysicsRayQueryParameters3D.Create(from + off, from + off + back * len);
                q.Exclude = _excluded;
                var hit = space.IntersectRay(q);
                if (hit.Count > 0) best = Mathf.Min(best, Mathf.Max(0f, (from + off).DistanceTo((Vector3)hit["position"]) - Constants.CameraProbeRadius));
            }
            return best;
        }
        // in order of how little they change the view: as is, the shoulder line lower, straight behind, straight behind and lower
        float dOff = Reach(sx, sy);
        float wantRoom = 1f, wantLow = 0f;
        bool blocked = false;
        if (dOff < len - 0.3f)
        {
            float need = dOff + Constants.CameraPathGain;
            if (Reach(sx, 0f) > need) { wantLow = 1f; blocked = true; }
            else if (Reach(0f, sy) > need) { wantRoom = 0f; blocked = true; }
            else if (Reach(0f, 0f) > need) { wantRoom = 0f; wantLow = 1f; blocked = true; }
        }
        // a lintel or a low beam just ahead on the way: drop to head height before the boom's sphere touches it
        if (_owner is CharacterBody3D cb && (wantLow < 1f || wantRoom > 0f))
        {
            var v = cb.Velocity; v.Y = 0f;
            if (v.LengthSquared() > 0.25f)
            {
                float top = sy + Constants.CameraProbeRadius + 0.08f;
                foreach (float t in new[] { Constants.CameraLintelAhead, Constants.CameraLintelAhead * 0.5f })
                {
                    var from = GlobalPosition + v * t;
                    var q = PhysicsRayQueryParameters3D.Create(from, from + Vector3.Up * top);
                    q.Exclude = _excluded;
                    if (space.IntersectRay(q).Count > 0 && space.IntersectRay(PhysicsRayQueryParameters3D.Create(from, from + Vector3.Up * (Constants.CameraProbeRadius + 0.05f), exclude: _excluded)).Count == 0)
                    { wantLow = 1f; blocked = true; }
                    // and a jamb or a pillar the shoulder is about to run into: slide in behind the fighter first
                    if (wantRoom > 0f && sx > 0.05f)
                    {
                        var sideQ = PhysicsRayQueryParameters3D.Create(from, from + GlobalBasis.X * (sx + Constants.CameraProbeRadius + Constants.CameraShoulderMargin));
                        sideQ.Exclude = _excluded;
                        if (space.IntersectRay(sideQ).Count > 0) { wantRoom = 0f; blocked = true; }
                    }
                }
            }
        }
        if (blocked) { if (!_pathBlocked) PathCentres++; _pathHold = Constants.CameraPathHold; _holdRoom = wantRoom; _holdLow = wantLow; }
        else
        {
            _pathHold = Mathf.Max(0f, _pathHold - d);
            if (_pathHold > 0f) { wantRoom = _holdRoom; wantLow = _holdLow; }
        }
        _pathBlocked = blocked;
        PathRoom = Ease(PathRoom, wantRoom, wantRoom < PathRoom, d);
        PathLow = Ease(PathLow, wantLow, wantLow > PathLow, d);

        // a locked foe at arm's length: a little wider, so the fighter isn't drawn on top of it
        float side = 0f;
        if (_owner is PlayerController { Lock: { Locked: true } lk } && IsInstanceValid(lk.Target))
        {
            var to = lk.Target.GlobalPosition - _owner.GlobalPosition; to.Y = 0f;
            side = Constants.LockFrameShoulder * Mathf.Clamp(1f - to.Length() / Constants.LockFrameNear, 0f, 1f);
        }
        LockSide = Mathf.Lerp(LockSide, side, 1f - Mathf.Exp(-4f * d));
    }

    // ---- the fighter's own body thins out when the camera is at their back
    /// <summary>0 = solid .. CameraBodyFadeMax = as see-through as it gets.</summary>
    public float BodyFade { get; private set; }
    readonly List<GeometryInstance3D> _fadeParts = new();
    float _fadeScan;
    void TickBodyFade(float d)
    {
        if (_visual == null || !IsInstanceValid(_visual)) return;
        float boom = _smoothLen < 0f ? Constants.CameraBoomLength : _smoothLen;
        float want = !TightSpots ? 0f : Constants.CameraBodyFadeMax * Mathf.Clamp((Constants.CameraBodyFadeFar - boom) / (Constants.CameraBodyFadeFar - Constants.CameraBodyFadeNear), 0f, 1f);
        if (want <= 0f && BodyFade <= 0f) return;
        BodyFade = Mathf.Lerp(BodyFade, want, 1f - Mathf.Exp(-Constants.CameraBodyFadeRate * d));
        if (want <= 0f && BodyFade < 0.01f) BodyFade = 0f;
        if ((_fadeScan -= d) <= 0f)
        {   // the body is rebuilt now and then (suit, weapon in hand): find its drawn parts again
            _fadeScan = 0.5f; _fadeParts.Clear();
            Collect(_visual);
        }
        foreach (var g in _fadeParts) if (IsInstanceValid(g)) g.Transparency = BodyFade;
        if (BodyFade <= 0f) { _fadeParts.Clear(); _fadeScan = 0f; }
    }
    void Collect(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is GeometryInstance3D g && c is not GpuParticles3D && c is not CpuParticles3D) _fadeParts.Add(g);
            Collect(c);
        }
    }
}
