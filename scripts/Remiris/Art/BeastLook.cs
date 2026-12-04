using System.Collections.Generic;
using Godot;

namespace Remiris.Art;

/// <summary>[DRAFT - art thread 12/04] The Beast tribes' weak points on their v2 bodies (anim/beast_&lt;tribe&gt;_anims.glb), for the
/// combat thread's BeastTribes kit and the AI thread. The models carry:
///   weak_* empty nodes (weak_horns, weak_knee_l/r, weak_back, weak_hide) for hit sparks, lock-on and VFX;
///   frost_* nodes on the Rimeback (frost_front, frost_head, frost_larm, frost_rarm), hidden by Melt when Pyre melts the frost;
///   dry_crust_1..3 and dry_crust_head on the Brinejaw, shown in turn by SetDry as it dries (hidden while wet);
///   extra clips EN_&lt;family&gt;_&lt;move&gt; beyond the six CombatAnim states: hollowhorn stuck and trip, stiltwing kick and buckle,
///   rimeback rattle and turn, brinejaw tail_lash and dry; walk and run on all four.
/// Combat calls these from its tribe state (Stuck, Buckles, Rattles, Melts, Dryness); nothing here changes the fight.</summary>
public static class BeastLook
{
    public static readonly Dictionary<string, string[]> Extras = new()
    {
        ["beast_hollowhorn"] = new[] { "walk", "run", "stuck", "trip" },
        ["beast_stiltwing"] = new[] { "walk", "run", "kick", "buckle" },
        ["beast_rimeback"] = new[] { "walk", "run", "rattle", "turn" },
        ["beast_brinejaw"] = new[] { "walk", "run", "tail_lash", "dry" },
    };

    /// <summary>The weak point node(s) of a beast model: weak_horns, weak_knee_l, weak_knee_r, weak_back, weak_hide.</summary>
    public static List<Node3D> WeakPoints(Node model)
    {
        var o = new List<Node3D>();
        if (model != null) foreach (var n in model.FindChildren("weak_*", "", true, false)) if (n is Node3D d) o.Add(d);
        return o;
    }

    /// <summary>Call once when the body spawns: a wet Brinejaw shows no crust, a Rimeback keeps its frost.</summary>
    public static void Init(Node model) { SetDry(model, 0f); Melt(model, false); }

    /// <summary>Brinejaw: 0 wet to 1 bone dry. The three crust stages show at a third, two thirds and fully dry; the head at two thirds.
    /// Returns how many stages show.</summary>
    public static int SetDry(Node model, float dryness)
    {
        if (model == null) return 0;
        int shown = 0;
        for (int k = 1; k <= 3; k++)
            if (model.FindChild($"dry_crust_{k}", true, false) is Node3D c) { c.Visible = dryness >= k / 3f - 0.02f; if (c.Visible) shown++; }
        if (model.FindChild("dry_crust_head", true, false) is Node3D h) h.Visible = dryness >= 0.64f;
        return shown;
    }

    /// <summary>Rimeback: Pyre melts the frost off its front (true) or the cold brings it back (false). Returns the frost nodes touched.</summary>
    public static int Melt(Node model, bool melted)
    {
        if (model == null) return 0;
        int n = 0;
        foreach (var f in model.FindChildren("frost_*", "", true, false)) if (f is Node3D d) { d.Visible = !melted; n++; }
        return n;
    }

    /// <summary>Plays one of the extra clips (stuck, trip, kick, buckle, rattle, turn, tail_lash, dry, walk, run) on a beast model.
    /// False when the model has no such clip.</summary>
    public static bool Play(Node model, string family, string move, float speed = 1f)
    {
        var ap = Remiris.Combat.CombatAnim.FindPlayer(model); var clip = $"EN_{family}_{move}";
        if (ap == null || !ap.HasAnimation(clip)) return false;
        ap.Play(clip, 0.08, speed);
        return true;
    }
}
