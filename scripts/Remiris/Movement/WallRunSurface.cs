using Godot;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Movement;

/// <summary>
/// Rule C is the default: a city wall or a set piece only counts when it carries the wall-run mark.
/// 0 is any wall. 2 is the mark alone.
/// </summary>
public static class WallRunSurface
{
    public const string Mark = "wallrun_ok";
    public const string City = "city";
    public const string SetPiece = "set_piece";
    public const string NoLanding = "no_landing";

    public static bool Allows(Node body)
    {
        int rule = Mathf.RoundToInt(LiveTuning.Get("wallrun.surface_rule", Constants.WallRunSurfaceRule));
        return Allows(body, rule);
    }

    public static bool Allows(Node body, int rule)
    {
        if (rule <= 0) return true;
        if (body == null) return false;
        bool marked = Has(body, Mark);
        if (rule >= 2) return marked;
        return (Has(body, City) || Has(body, SetPiece)) && marked;
    }

    public static bool Has(Node body, string group)
    {
        for (Node n = body; n != null; n = n.GetParent())
            if (n.IsInGroup(group)) return true;
        return false;
    }

    /// <summary>Side-on wall-run. The base limit is 0.6. Forgive is added on top.</summary>
    public static bool AngleOk(float normalDot, float forgive) => Mathf.Abs(normalDot) <= 0.6f + forgive;
}
