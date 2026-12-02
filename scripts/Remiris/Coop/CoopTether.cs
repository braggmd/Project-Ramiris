using Godot;

namespace Remiris.Coop;

/// <summary>v9.0 co-op (OPTION): the soft tether for split screen on the open map, from the systems thread's overworld
/// budget check (data/world/ecology.json budgetCheck). Each player streams 256 m terrain chunks (3 full-detail rings,
/// 49 chunks); two players far apart double that. Past WarnAt the guest gets a nudge and "too far apart"; past PullAt
/// they are pulled to their partner. Inside MergeAt the two streaming rings overlap, so nothing doubles. The city's
/// 48 m cells are not tethered. Numbers are PROTOTYPE [GUESS].</summary>
public static class CoopTether
{
    public const float WarnAt = 400f, PullAt = 600f, MergeAt = 768f;
    public enum State { Free, Warn, Pull }

    /// <summary>What the tether does at this distance apart (flat distance; height is ignored). Off in the city.</summary>
    public static State At(Vector3 a, Vector3 b, bool inCity = false)
    {
        if (inCity) return State.Free;
        float d = (a with { Y = 0 }).DistanceTo(b with { Y = 0 });
        return d > PullAt ? State.Pull : d > WarnAt ? State.Warn : State.Free;
    }

    public const string WarnLine = "Too far apart. Head back toward your partner.";

    /// <summary>Where a pulled player lands: beside the partner, on the side they came from.</summary>
    public static Vector3 PullTo(Vector3 from, Vector3 partner)
    {
        var dir = (from - partner) with { Y = 0 };
        return partner + (dir.LengthSquared() > 0.01f ? dir.Normalized() : Vector3.Back) * 3f;
    }
}
