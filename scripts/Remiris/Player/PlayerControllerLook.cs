using Godot;
using Remiris.Shared;

namespace Remiris.Player;

/// <summary>v10 camera feel (Oriid 12/11 playtest: the camera felt choppy and low quality on the pad). The right stick now
/// has a response curve (small tilts turn finely, a full tilt is unchanged) and its turn rate eases in over a few
/// hundredths of a second, so a flick doesn't jerk the view. Letting go stops at once. [DRAFT - Claude, PROTOTYPE numbers]</summary>
public partial class PlayerController
{
    Vector2 _lookShaped;
    /// <summary>Tests: times the lock-on left the view alone because water (a heal) was held.</summary>
    public int LockHeldStill { get; private set; }

    /// <summary>Shape a raw stick vector: curve its length, then ease toward it.</summary>
    public Vector2 ShapeLook(Vector2 raw, float d)
    {
        float m = Mathf.Min(1f, raw.Length());
        var want = m < 1e-4f ? Vector2.Zero : raw / raw.Length() * Mathf.Pow(m, Constants.LookCurve);
        _lookShaped = _lookShaped.Lerp(want, 1f - Mathf.Exp(-Constants.LookRamp * d));
        return _lookShaped;
    }

    /// <summary>Camera lane (12/16): the pitch the lock asks for, kept in a level band. A small foe at the fighter's feet
    /// no longer tips the view at the ground, and a tall one at arm's length no longer tips it at the sky.</summary>
    public static float LockPitch(float want) => Mathf.Clamp(want, -Constants.LockPitchDown, Constants.LockPitchUp);
}
