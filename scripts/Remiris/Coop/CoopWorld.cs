using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Player;

namespace Remiris.Coop;

/// <summary>v9 co-op (OPTION): the small lookups level and story code use so that player 2 counts too. Solo, every call
/// gives exactly what the old seat-1 code did.</summary>
public static class CoopWorld
{
    /// <summary>Every seat in the tree, seat 1 first; the fallback alone when the roster is empty (tests, old scenes).</summary>
    public static List<PlayerController> Seats(SceneTree tree, PlayerController fallback = null)
    {
        var list = PlayableRoster.Players(tree);
        if (fallback != null && GodotObject.IsInstanceValid(fallback) && !list.Contains(fallback)) list.Insert(0, fallback);
        return list;
    }

    public static bool TwoIn(SceneTree tree) => PlayableRoster.Players(tree).Count >= 2;

    /// <summary>Seat 2 (and later seats) holding Use. Seat 1's Use is read by the caller as before.</summary>
    public static bool OtherSeatUse(SceneTree tree) => PlayableRoster.Players(tree).Any(p => !p.IsSeat1 && p.CoopUseHeld);

    /// <summary>The living seat nearest a point; the fallback when there is none.</summary>
    public static PlayerController Nearest(SceneTree tree, Vector3 at, PlayerController fallback = null)
    {
        PlayerController best = null; float bd = float.MaxValue;
        foreach (var p in Seats(tree, fallback))
        {
            if (p.Health != null && p.Health.IsDead) continue;
            float d = (p.GlobalPosition - at with { Y = p.GlobalPosition.Y }).LengthSquared();
            if (d < bd) { bd = d; best = p; }
        }
        return best ?? fallback;
    }

    /// <summary>The seat holding Use nearest a point (seat 1 counts when <paramref name="seat1Use"/>), or null.</summary>
    public static PlayerController UserNear(SceneTree tree, Vector3 at, float reach, bool seat1Use, PlayerController fallback = null)
    {
        foreach (var p in Seats(tree, fallback).OrderBy(p => p.GlobalPosition.DistanceSquaredTo(at)))
        {
            bool use = p.IsSeat1 ? seat1Use || p.ScriptedUse : p.CoopUseHeld;
            var flat = p.GlobalPosition - at; flat.Y = 0f;
            if (use && flat.Length() <= reach) return p;
        }
        return null;
    }
}
