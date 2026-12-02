using Godot;
using Remiris.Shared;

namespace Remiris.Coop;

/// <summary>How the co-op camera may behave. Dynamic is the default (Oriid 12/02). AlwaysSplit is the Settings option
/// and the "forced apart" case. The contract's SplitPolicy = forced maps here.</summary>
public enum SplitPolicy { Dynamic, AlwaysSplit }

/// <summary>One frame of the co-op camera, for both views.</summary>
public readonly record struct SplitFrame(
    bool Split,
    string Reason,
    Vector3 TargetA,
    Vector3 TargetB,
    float Boom,
    float LineWidth,
    float FlatDistance,
    float HeightGap);

/// <summary>
/// Pure math for the shared-then-split co-op camera (v9 co-op prototype, OPTION). No nodes, so tests can drive it.
/// Close together: one wider overhead view framing both players, centred on the midpoint, widening as they part.
/// Far apart, on different floors, or forced: two views. Each view looks at its own player pushed half the split distance
/// toward the partner, so at the moment of the split both views are the same picture and the cut is invisible
/// (Eiserloh GDC 2016; the LEGO games). A gap between SplitDistance and MergeDistance, plus a short dwell, stops flicker.
/// </summary>
public sealed class SplitCamState
{
    public SplitPolicy Policy = SplitPolicy.Dynamic;
    public bool Split { get; private set; }
    public string Reason { get; private set; } = "together";
    /// <summary>Times the state flipped. Tests use it to prove there is no flicker.</summary>
    public int Flips { get; private set; }
    /// <summary>Close enough to join. The rig eases the two headings together while this is true.</summary>
    public bool InMergeBand { get; private set; }
    float _mergeDwell;
    float _heightBlend;

    public float SplitDistance = Constants.CoopSplitDistance;
    public float MergeDistance = Constants.CoopMergeDistance;
    public float SplitHeight = Constants.CoopSplitHeight;
    public float MergeHeight = Constants.CoopMergeHeight;

    public void Reset() { Split = false; Reason = "together"; Flips = 0; _mergeDwell = 0f; _heightBlend = 0f; }

    /// <param name="forcedReason">Non-null forces two views (a door that leads somewhere else, a cutscene for one player, a labyrinth).</param>
    public SplitFrame Step(Vector3 a, Vector3 b, float dt, string forcedReason = null, float yawGap = 0f, float yaw = 0f)
    {
        var flat = new Vector3(b.X - a.X, 0f, b.Z - a.Z);
        float df = flat.Length();
        float dh = Mathf.Abs(b.Y - a.Y);

        string want = forcedReason != null ? "forced: " + forcedReason
            : Policy == SplitPolicy.AlwaysSplit ? "always split (setting)"
            : df > SplitDistance ? "far apart"
            : dh > SplitHeight ? "different floors"
            : null;
        InMergeBand = want == null && df < MergeDistance && dh < MergeHeight;
        bool canMerge = InMergeBand && Mathf.Abs(yawGap) < Constants.CoopYawJoinGap;   // split views turn to one heading first

        if (!Split && want != null) { Split = true; Flips++; _mergeDwell = 0f; }
        else if (Split && canMerge)
        {
            _mergeDwell += dt;
            if (_mergeDwell >= Constants.CoopMergeDwell) { Split = false; Flips++; _mergeDwell = 0f; }
        }
        else _mergeDwell = 0f;
        if (Split && want != null) Reason = want;
        else if (!Split) Reason = "together";

        // A floor or forced split pushes each view the full half-split toward the partner's side, so each player stands in
        // the middle of their own half even when the two are close on the ground (BG3's floor rule, without the cut landing on them).
        bool ownSide = Split && (Reason.StartsWith("forced") || Reason.StartsWith("always") || Reason == "different floors" || dh > MergeHeight);
        float k = 1f - Mathf.Exp(-Constants.CoopHeightBlendRate * dt);
        _heightBlend = Mathf.Lerp(_heightBlend, ownSide ? 1f : 0f, dt <= 0f ? 1f : k);

        // Each view looks from its player toward the partner by 'reach' metres on the ground. While both fit one view
        // that is half the gap (the midpoint), so the two views are the same picture and the cut cannot be seen.
        var dir = df > 0.05f ? flat / df : new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));   // stacked: P2 goes to screen right
        float reach = Mathf.Lerp(Mathf.Min(df * 0.5f, SplitDistance * 0.5f), SplitDistance * 0.5f, _heightBlend);
        var mid = (a + b) * 0.5f;
        var ta = a + dir * reach; var tb = b - dir * reach;
        if (_heightBlend < 0.001f && df <= SplitDistance) { ta = mid; tb = mid; }   // exact: one shared picture
        else { ta.Y = Mathf.Lerp(mid.Y, a.Y, _heightBlend); tb.Y = Mathf.Lerp(mid.Y, b.Y, _heightBlend); }

        float boom = Mathf.Lerp(Constants.CoopBoomNear, Constants.CoopBoomFar, Mathf.Max(_heightBlend, Mathf.Clamp(df / SplitDistance, 0f, 1f)));
        float line = !Split ? 0f
            : Mathf.Max(_heightBlend, Mathf.Clamp((df - MergeDistance) / Mathf.Max(0.01f, SplitDistance - MergeDistance), 0f, 1f)) * Constants.CoopDividerPx;
        return new SplitFrame(Split, Reason, ta, tb, boom, line, df, dh);
    }

    /// <summary>Camera transform for a view: pitched down at CoopPitch, turned by yaw, pulled back by boom from the target.</summary>
    public static Transform3D Pose(Vector3 target, float yaw, float boom)
    {
        var basis = Basis.FromEuler(new Vector3(Constants.CoopPitch, yaw, 0f));
        var look = target + Vector3.Up * Constants.CoopLookHeight;
        return new Transform3D(basis, look + basis * new Vector3(0f, 0f, boom));
    }

    /// <summary>Direction from P1 to P2 on screen (x right, y down), for the split line. The line is perpendicular to it.</summary>
    public static Vector2 ScreenDir(Vector3 a, Vector3 b, float yaw)
    {
        var flat = new Vector3(b.X - a.X, 0f, b.Z - a.Z);
        if (flat.LengthSquared() < 1e-6f) return Vector2.Right;
        var right = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
        var fwd = new Vector3(-Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
        var s = new Vector2(flat.Dot(right), -flat.Dot(fwd));
        return s.LengthSquared() < 1e-6f ? Vector2.Right : s.Normalized();
    }

    /// <summary>Shortest signed turn from one yaw to another.</summary>
    public static float YawGap(float from, float to) => Mathf.Wrap(to - from + Mathf.Pi, 0f, Mathf.Tau) - Mathf.Pi;
}
