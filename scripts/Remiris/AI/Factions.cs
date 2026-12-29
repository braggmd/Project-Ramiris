using Godot;

namespace Remiris.AI;

/// <summary>Who is on which side of the world (v9 AI director and living world, 12/04).</summary>
public enum WorldSide { Player, Townsfolk, Cult, Corrupted, Wild, Keeper }

/// <summary>How one side treats another. Ignore = walk past, never fight beside. Fear = keep away, run if close.</summary>
public enum Regard { Ally, Ignore, Wary, Fear, Hostile }

/// <summary>The real faction table (the Gym factions in AiLayer stay test-only). Canon, Oriid 12/03-12/04:
/// - no beast works with humans: the Corrupted (thralls, hybrids, Wardens, plated beasts) never share a squad, a shout or
///   a plan with the Cult. The corruption only keeps them from attacking cultists, so Corrupted to Cult is Ignore, never Ally.
/// - thralls are mindless (Wardens keep a mind): mindless foes do not shout, read corpses or plan.
/// - wildlife fears the Corrupted and the Cult's fights; townsfolk fear every armed side but the Guard.
/// Minor calls are Claude's [DRAFT]: Corrupted ignore wildlife unless struck; the Cult ignores wildlife.</summary>
public static class Factions
{
    public static WorldSide Of(EnemyAI e)
    {
        if (e?.Def == null) return WorldSide.Corrupted;
        if ((e.Tag ?? "").Contains(Remiris.Levels.StreetDangers.GuardTag)) return WorldSide.Townsfolk;   // 12/29: the city watch wears a cultist's body plan, not its side
        if (e.IsHandler || e.Def.Id == "cultist") return WorldSide.Cult;
        return WorldSide.Corrupted;
    }

    public static Regard Toward(WorldSide me, WorldSide them)
    {
        if (me == them) return Regard.Ally;
        return (me, them) switch
        {
            (WorldSide.Corrupted, WorldSide.Cult) => Regard.Ignore,     // the corruption marks them; scorned, never helped
            (WorldSide.Cult, WorldSide.Corrupted) => Regard.Ignore,     // they walk behind the packs, they do not command them
            (WorldSide.Corrupted, WorldSide.Wild) => Regard.Ignore,
            (WorldSide.Cult, WorldSide.Wild) => Regard.Ignore,
            (WorldSide.Wild, WorldSide.Corrupted) => Regard.Fear,
            (WorldSide.Wild, WorldSide.Cult) => Regard.Wary,
            (WorldSide.Wild, WorldSide.Townsfolk) => Regard.Wary,
            (WorldSide.Wild, WorldSide.Player) => Regard.Wary,          // tempers (predator, territorial) decide past this
            (WorldSide.Townsfolk, WorldSide.Player) => Regard.Ally,
            (WorldSide.Player, WorldSide.Townsfolk) => Regard.Ally,
            (WorldSide.Townsfolk, _) => Regard.Fear,
            (WorldSide.Keeper, _) => Regard.Hostile,
            _ => Regard.Hostile,
        };
    }

    /// <summary>Do these two foes share squads, shouts and plans? Only the same side, never Cult with Corrupted.</summary>
    public static bool Cooperate(EnemyAI a, EnemyAI b) => a != null && b != null && Of(a) == Of(b);

    /// <summary>A mind of its own: cultists, handlers and Wardens. Every other thrall and hybrid is a corpse puppet.</summary>
    public static bool Minded(EnemyAI e) => e != null && (Of(e) == WorldSide.Cult || IsWarden(e));

    public static bool IsWarden(EnemyAI e) => e != null && (e.Kind == EnemyAI.ThrallKind.Warden || e.Def?.Id == "thrall_warden");

    /// <summary>Wardens never flee, turn or surrender (Oriid 11/25, 12/04). Thralls are mindless and do not flee by morale; the one exception is a
    /// leaderless Pack Hunter pack thinned to a few, which runs (Oriid 12/04, AI/Squads.cs runs that rout, not this check).</summary>
    public static bool MayFlee(EnemyAI e) => e != null && Of(e) == WorldSide.Cult;
}
