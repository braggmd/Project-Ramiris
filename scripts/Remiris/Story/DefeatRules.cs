using Godot;
using Remiris.Characters;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>v10 job 5 (12/10, Claude DRAFT; Oriid's defeat canon 12/06, card "instant nearby restart"):
///   - downed: a hit that would kill the player is caught once per fight when the companion stands close: the player
///     drops to the ground at 1 health, the companion runs over and pulls them up (CompanionPullUpShare of health). Downed
///     and dead read as two states.
///   - defeat: otherwise the body turns to stone (Petrify) and the player wakes at a nearby point in about
///     DefeatRestartSeconds, the fight reset and nothing lost (PlayerController's own timer, or the campaign's retry).
///   - a neck blow (a grab or a bite) stones the body at once, with no jerk.
/// No story words here: the companion's line is a callout from data/text/companion_combat.json ("pull_up").</summary>
public static class DefeatRules
{
    static bool _used;
    static bool _was;
    public static int PullUps { get; private set; }
    /// <summary>Tests: allow a pull-up with no fight going (a fight is the player's InCombat or a campaign fight).</summary>
    public static bool ForceInFight;

    static bool InFight(PlayerController p) => ForceInFight || p.InCombat || (Campaign.Instance is { } c && GodotObject.IsInstanceValid(c) && c.Fighting);

    /// <summary>Once a frame from the player: a fight that ends gives the pull-up back for the next one.</summary>
    public static void Tick(PlayerController p)
    {
        bool f = InFight(p);
        if (!f && _was) _used = false;
        _was = f;
    }

    /// <summary>A fresh attempt at the same fight (after a defeat's restart) is a new fight.</summary>
    public static void NewFight() => _used = false;

    public static bool PullUpReady(PlayerController p, out Companion who)
    {
        who = Companion.Instance;
        return !_used && p != null && !p.ChildMode && InFight(p)
            && who != null && GodotObject.IsInstanceValid(who) && who.IsInsideTree() && who.Alive && !who.Down && !who.Held
            && who.GlobalPosition.DistanceTo(p.GlobalPosition) <= Constants.CompanionPullUpReach;
    }

    /// <summary>HealthComponent.LethalGuard for the player: true when the companion catches this one.</summary>
    /// <summary>The companion who caught a killing blow (systems lane 12/10: Wade's gesture, the ambient lines).</summary>
    public static event System.Action<Companion> PulledUp;

    public static bool CatchLethal(PlayerController p)
    {
        if (!PullUpReady(p, out var who)) return false;
        _used = true; PullUps++;
        p.BeginDowned(who);
        PulledUp?.Invoke(who);
        return true;
    }

    /// <summary>A killing blow to the neck: a grab or a bite (the player held, or the blow a grab).</summary>
    public static bool NeckBlow(PlayerController p, Node source)
        => p.Grabbed || source is Remiris.AI.EnemyAI e && GodotObject.IsInstanceValid(e) && e.CurrentPeril == Remiris.AI.Peril.Grab;
}
