using Godot;
using Remiris.Combat;
using Remiris.Shared;

namespace Remiris.AI;

/// <summary>Combat feel pass 2 (coordinator 12/11: "enemies that use the damage types and styles") [DRAFT - Claude].
/// Every foe blow has a damage type, read from its move, and the player's guard answers to it:
///   Pierce  - a point finds the gaps: more of it gets through a raised guard.
///   Slash   - an edge glances off a guard: less gets through.
///   Blunt   - weight batters the guard: each blocked blunt blow adds guard pressure; enough of them open the guard
///             (the same guard break a Hulk's crush causes). Pressure drains while no blunt blow lands.
/// Human fighters (the cultist body: Cult adepts, raiders, the Guard) also fight in one of the player's three styles:
///   Lantern Hand - strings: chained moves x2.5, perilous gambles x0.5.
///   River Step   - punisher: while the player recovers from a swing, its fastest move x3.
///   Stone Root   - batterer: blunt moves x2.5 and x1.5 guard pressure.
/// Beasts and thralls keep their own kits; a Hulk's glove is spiked blunt.</summary>
public partial class EnemyAI
{
    string _styleId;
    /// <summary>The foe's martial style id ("" = none). Human fighters get one at random the first time they pick a move.</summary>
    public string StyleId
    {
        get => _styleId ??= FoeStyles.DefaultFor(this);
        set => _styleId = value ?? "";
    }

    /// <summary>The damage type of the blow under way (or the foe's plain strike).</summary>
    public DamageType StrikeType => FoeStyles.TypeOf(this, CurMove);

    /// <summary>How much guard pressure this foe's blocked blunt blow adds.</summary>
    public float GuardPressureAdd => StyleId == MartialStyles.Stone.Id ? Constants.FoeStoneGuardPressure : 1f;

    public float StyleWeight(FoeMove m)
    {
        string s = StyleId;
        if (s == "" || m == null) return 1f;
        if (s == MartialStyles.Lantern.Id) return (m.Chain > 0 ? Constants.FoeLanternChainWeight : 1f) * (m.Peril != Peril.None ? Constants.FoeLanternPerilWeight : 1f);
        if (s == MartialStyles.Stone.Id) return FoeStyles.TypeOf(this, m) == DamageType.Blunt ? Constants.FoeStoneBluntWeight : 1f;
        if (s == MartialStyles.River.Id)
        {   // the player is recovering from a swing: punish with the quickest move in the kit
            bool open = Target?.Body is Remiris.Player.PlayerController pc && pc.Combat?.Phase == CombatPhase.Recover;
            if (!open) return 1f;
            float fastest = float.MaxValue;
            foreach (var k in KitNow ?? System.Array.Empty<FoeMove>()) fastest = Mathf.Min(fastest, k.Windup <= 0f ? Def.WindupTime : k.Windup);
            float mine = m.Windup <= 0f ? Def.WindupTime : m.Windup;
            if (mine <= fastest + 0.01f) { RiverPunishPicks++; return Constants.FoeRiverPunishWeight; }
        }
        return 1f;
    }

    public int RiverPunishPicks { get; private set; }
}

public static class FoeStyles
{
    static readonly string[] Order = { "lantern", "river", "stone" };

    /// <summary>Human fighters (the cultist kit) fight in a style; everything else has none.</summary>
    public static string DefaultFor(EnemyAI e)
    {
        if (e?.Def == null || e.Def.Id != "cultist") return "";
        int i = (int)(e.GetInstanceId() % 3UL);
        return Order[i] switch { "lantern" => MartialStyles.Lantern.Id, "river" => MartialStyles.River.Id, _ => MartialStyles.Stone.Id };
    }

    /// <summary>A move's damage type, from what the move is (a cut, a point, a blow, a bite).</summary>
    public static DamageType TypeOf(EnemyAI e, FoeMove m)
    {
        string id = m?.Id ?? "";
        if (id == "") return e?.Kind == EnemyAI.ThrallKind.Hulk ? DamageType.Blunt : DamageType.Slash;
        if (id.Contains("thrust") || id.Contains("gore") || id.Contains("sting") || id.Contains("dive") || id.Contains("horn")) return DamageType.Pierce;
        if (id.Contains("bite") || id == "nip" || id == "snap") return DamageType.Jab;
        if (id.Contains("sweep") || id.Contains("charge") || id.Contains("slam") || id.Contains("stomp") || id.Contains("trample") || id.Contains("kick")
            || id.Contains("buffet") || id.Contains("toss") || id.Contains("maul") || id.Contains("strike") || id == "bluff" || id == "leap") return DamageType.Blunt;
        return DamageType.Slash;   // slash, two_cut, rake, swipe, rip
    }

    /// <summary>The share of a blocked blow that still gets through, by type (on top of the guard's own share).</summary>
    public static float BlockThrough(DamageType t) => t switch
    {
        DamageType.Pierce => Constants.FoePierceBlockMult,
        DamageType.Slash => Constants.FoeSlashBlockMult,
        _ => 1f,
    };
}
