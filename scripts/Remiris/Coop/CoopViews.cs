using System.Collections.Generic;
using Godot;

namespace Remiris.Coop;

/// <summary>
/// v9 co-op split-screen polish (OPTION, [DRAFT - Claude]): which camera shows what. Anything drawn in screen space over
/// the 3D world (hand dials, the lock-on reticle, floating talk, the "is it seen" checks) must project through the view
/// that shows that thing. Shared: the one view (camera A). Split: player 2's own things go through camera B; a world
/// point goes through the view of the nearer player. Solo (no rig) every call returns null and callers keep their own camera.
/// </summary>
public static class CoopViews
{
    public static DynamicSplitCamera Rig { get; set; }
    static bool On => Rig != null && GodotObject.IsInstanceValid(Rig) && Rig.CamA != null && Rig.A != null && Rig.B != null
                      && GodotObject.IsInstanceValid(Rig.A) && GodotObject.IsInstanceValid(Rig.B);
    public static bool Split => On && Rig.State.Split;

    /// <summary>The camera that shows this player (or a node they own). Null solo.</summary>
    public static Camera3D CamFor(Node3D who)
    {
        if (!On) return null;
        if (!Rig.State.Split) return Rig.CamA;
        for (var n = (Node)who; n != null; n = n.GetParent())
        {
            if (n == Rig.B) return Rig.CamB;
            if (n == Rig.A) return Rig.CamA;
        }
        return who != null ? CamForPoint(who.GlobalPosition) : Rig.CamA;
    }

    /// <summary>The camera of the view a world point belongs to: the nearer player's while split. Null solo.</summary>
    public static Camera3D CamForPoint(Vector3 p)
    {
        if (!On) return null;
        if (!Rig.State.Split) return Rig.CamA;
        return Rig.A.GlobalPosition.DistanceSquaredTo(p) <= Rig.B.GlobalPosition.DistanceSquaredTo(p) ? Rig.CamA : Rig.CamB;
    }

    /// <summary>Every camera drawing the world now (one solo or shared, two split). Empty solo.</summary>
    public static IReadOnlyList<Camera3D> Cameras()
    {
        if (!On) return System.Array.Empty<Camera3D>();
        return Rig.State.Split ? new[] { Rig.CamA, Rig.CamB } : new[] { Rig.CamA };
    }

    /// <summary>True when the point is on screen in its own half (split) or anywhere (shared).</summary>
    public static bool InOwnHalf(Camera3D cam, Vector3 p, Vector2 size)
    {
        if (cam == null || cam.IsPositionBehind(p)) return false;
        var s = cam.UnprojectPosition(p);
        if (s.X < 0 || s.Y < 0 || s.X > size.X || s.Y > size.Y) return false;
        if (!Split) return true;
        var dir = SplitCamState.ScreenDir(Rig.A.GlobalPosition, Rig.B.GlobalPosition, Rig.YawA);
        float side = (s - size * 0.5f).Dot(dir);
        return cam == Rig.CamA ? side <= 0f : side >= 0f;
    }

    /// <summary>Seen by any view (a statue that moves only unseen must stay still for either player).</summary>
    public static bool SeenByAny(Vector3 p, Vector2 size)
    {
        foreach (var c in Cameras()) if (InOwnHalf(c, p, size)) return true;
        return false;
    }

    /// <summary>Slides a screen box off the divider into the half that camera draws (split only), so floating talk and
    /// prompts never straddle the line. Shared or solo: unchanged.</summary>
    public static Vector2 KeepInHalf(Vector2 pos, Vector2 box, Vector2 screen, Camera3D cam, float pad = 12f)
    {
        if (!Split || cam == null) return pos;
        var dir = SplitCamState.ScreenDir(Rig.A.GlobalPosition, Rig.B.GlobalPosition, Rig.YawA);
        float side = cam == Rig.CamB ? 1f : -1f;
        var c = screen * 0.5f;
        float worst = float.MinValue;   // how far the box reaches over the line toward the other half
        foreach (var k in new[] { Vector2.Zero, new Vector2(box.X, 0f), new Vector2(0f, box.Y), box })
            worst = Mathf.Max(worst, -side * (pos + k - c).Dot(dir) + pad);
        return worst > 0f ? pos + dir * side * worst : pos;
    }
}
