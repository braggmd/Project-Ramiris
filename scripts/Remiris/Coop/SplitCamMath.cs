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

    /// <summary>v9 co-op polish: a Keeper fight in progress (its body, and the arena's reach). Null outside one.</summary>
    public Vector3? Focus;
    public float ArenaRadius;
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
        // In a Keeper arena one picture is better than two halves: stay shared across the whole arena (up to ArenaSplitMax)
        float splitAt = SplitDistance, mergeAt = MergeDistance;
        if (Focus != null && ArenaRadius > 0f)
        {
            splitAt = Mathf.Max(SplitDistance, Mathf.Min(ArenaRadius * 2f, Remiris.Coop.CoopTuning.ArenaSplitMax));
            mergeAt = splitAt * (MergeDistance / SplitDistance);
        }

        string want = forcedReason != null ? "forced: " + forcedReason
            : Policy == SplitPolicy.AlwaysSplit ? "always split (setting)"
            : df > splitAt ? "far apart"
            : dh > SplitHeight ? "different floors"
            : null;
        InMergeBand = want == null && df < mergeAt && dh < MergeHeight;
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
        float reach = Mathf.Lerp(Mathf.Min(df * 0.5f, splitAt * 0.5f), splitAt * 0.5f, _heightBlend);
        var mid = (a + b) * 0.5f;
        var ta = a + dir * reach; var tb = b - dir * reach;
        if (_heightBlend < 0.001f && df <= splitAt) { ta = mid; tb = mid; }   // exact: one shared picture
        else { ta.Y = Mathf.Lerp(mid.Y, a.Y, _heightBlend); tb.Y = Mathf.Lerp(mid.Y, b.Y, _heightBlend); }

        float boom = Mathf.Lerp(Constants.CoopBoomNear, Constants.CoopBoomFar, Mathf.Max(_heightBlend, Mathf.Clamp(df / splitAt, 0f, 1f)));
        if (!Split && Focus is Vector3 fo && ArenaRadius > 0f)
        {
            // lean toward the Keeper and pull back until both players and the Keeper fit
            var lean = mid + (new Vector3(fo.X, mid.Y, fo.Z) - mid) * Remiris.Coop.CoopTuning.ArenaFocusWeight;
            ta = tb = lean;
            float spread = 0f;
            foreach (var q in new[] { a, b, fo }) spread = Mathf.Max(spread, new Vector2(q.X - lean.X, q.Z - lean.Z).Length());
            boom = Mathf.Clamp(Mathf.Max(boom, Constants.CoopBoomNear + spread * Remiris.Coop.CoopTuning.ArenaFitPerMetre), Constants.CoopBoomNear, Remiris.Coop.CoopTuning.ArenaBoomMax);
        }
        float line = !Split ? 0f
            : Mathf.Max(_heightBlend, Mathf.Clamp((df - mergeAt) / Mathf.Max(0.01f, splitAt - mergeAt), 0f, 1f)) * Constants.CoopDividerPx;
        return new SplitFrame(Split, Reason, ta, tb, boom, line, df, dh);
    }

    /// <summary>The boom shortened so the camera stays in front of a wall between it and its target (hit = metres along the
    /// boom to the first wall, or null). Never closer than 3 m.</summary>
    public static float WallBoom(float boom, float? hit) => hit is float h && h < boom ? Mathf.Max(3f, h - Remiris.Coop.CoopTuning.CamWallPad) : boom;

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

    /// <summary>
    /// Where the partner arrow sits in one half while split (Oriid 12/02: each player needs to see where the other is).
    /// From the player's spot on screen, walk toward the partner and stop at the edge of this half: the screen border
    /// (inset) or the split line, whichever comes first. side is -1 for P1's half, +1 for P2's.
    /// </summary>
    public static Vector2 PointerPos(Vector2 from, Vector2 v, Vector2 size, Vector2 dir, float side, float inset)
    {
        var c = size * 0.5f;
        inset = Mathf.Min(inset, Mathf.Min(size.X, size.Y) * 0.25f);   // tiny windows (headless runs) still get a legal box
        from = from.Clamp(new Vector2(inset, inset), size - new Vector2(inset, inset));
        float h0 = side * (from - c).Dot(dir);
        if (h0 < inset) from += dir * side * (inset - h0);   // pull the start back inside this half
        float t = 1e6f;
        if (v.X > 1e-4f) t = Mathf.Min(t, (size.X - inset - from.X) / v.X);
        if (v.X < -1e-4f) t = Mathf.Min(t, (inset - from.X) / v.X);
        if (v.Y > 1e-4f) t = Mathf.Min(t, (size.Y - inset - from.Y) / v.Y);
        if (v.Y < -1e-4f) t = Mathf.Min(t, (inset - from.Y) / v.Y);
        float toward = side * v.Dot(dir);
        if (toward < -1e-4f) t = Mathf.Min(t, (side * (from - c).Dot(dir) - inset) / -toward);
        return from + v * Mathf.Max(0f, t);
    }

    /// <summary>The words beside the arrow: who, how far on the ground, and above or below when it matters.</summary>
    public static string PointerText(string who, Vector3 self, Vector3 partner)
    {
        float m = new Vector2(partner.X - self.X, partner.Z - self.Z).Length();
        float dy = partner.Y - self.Y;
        string h = dy > Constants.CoopMergeHeight ? ", above" : dy < -Constants.CoopMergeHeight ? ", below" : "";
        return $"{who} {Mathf.RoundToInt(m)} m{h}";
    }
}
