using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>v9 M2 (Oriid card 12/02/2026: "replace the upgrade pick with element affinity"; vault C17: "element affinity
/// grows with use"). Each power has its own affinity. Casting it and landing its sync strike feed it; a King's Trial
/// crown feeds the power the player leans on most. Each rank makes that power's sync strike hit harder, reach further
/// and hand back more energy. Stored as world-state values ("ws.aff.pyre=37"), so it rides in saves.
/// All numbers are PROTOTYPE [GUESS].</summary>
public static class Affinity
{
    public const int MaxRank = 3;
    static readonly int[] Steps = { Constants.AffinityRank1, Constants.AffinityRank2, Constants.AffinityRank3 };
    static readonly string[] Roman = { "", "I", "II", "III" };

    public static string Name(Polarity p) => p switch
    {
        Polarity.Thermal => "Pyre",
        Polarity.Kinetic => "Hoarfrost",
        Polarity.Electrostatic => "Volt",
        Polarity.Luminous => "Dawnlight",
        Polarity.Gravitational => "Draw",
        Polarity.Resonant => "Thrum",
        _ => "Aqua",
    };
    static string Key(Polarity p) => "aff." + Name(p).ToLowerInvariant();

    public static int Points(Polarity p) => WorldState.GetInt(Key(p));
    public static int RankFor(int points) => Steps.Count(s => points >= s);
    public static int Rank(Polarity p) => RankFor(Points(p));
    public static int RanksGained { get; private set; }
    public static string LastRankUp { get; private set; } = "";

    /// <summary>Feed a power. Returns true when it reached a new rank.</summary>
    public static bool Add(Polarity p, int points, PlayerController who = null)
    {
        if (points <= 0) return false;
        int before = Points(p), was = RankFor(before);
        if (was >= MaxRank && before >= Steps[^1]) return false;   // nothing left to earn
        WorldState.Set(Key(p), before + points);
        int now = RankFor(before + points);
        if (now <= was) return false;
        RanksGained++; LastRankUp = $"{Name(p)} affinity {Roman[now]}";
        who?.Post(LastRankUp + ": its sync strike grows.");
        Remiris.Audio.AudioHooks.Play("upgrade");
        return true;
    }

    public static void NoteCast(Polarity p, PlayerController who) => Add(p, Constants.AffinityPerCast, who);
    public static void NoteSync(Polarity p, PlayerController who) => Add(p, Constants.AffinityPerSync, who);

    /// <summary>The power with the most affinity that can still grow (ties go to wheel order). Null when all are full.</summary>
    public static Polarity? Leaning()
    {
        var open = Elements.WheelOrder.Where(p => Rank(p) < MaxRank).ToList();
        if (open.Count == 0) return null;
        return open.OrderByDescending(Points).First();
    }

    /// <summary>A crown or a run of Field Grammar pages feeds the power the player leans on. Returns its name ("" when
    /// every power is full) and the new rank line when that gift reached one.</summary>
    public static (string Power, string RankUp) Crown(PlayerController who)
    {
        if (Leaning() is not { } p) return ("", "");
        bool up = Add(p, Constants.AffinityPerCrown, who);
        return (Name(p), up ? LastRankUp : "");
    }

    /// <summary>Tests: forget all affinity.</summary>
    public static void Reset() { StoryFlags.ClearPrefix(WorldState.ValuePrefix + "aff."); RanksGained = 0; LastRankUp = ""; }

    public static float SyncBonusMult(Polarity p) => 1f + Constants.AffinitySyncBonusPerRank * Rank(p);
    public static float SyncRefundAdd(Polarity p) => Constants.AffinityRefundPerRank * Rank(p);
    public static float SyncRadiusAdd(Polarity p) => Constants.AffinityRadiusPerRank * Rank(p);

    public static IEnumerable<string> Lines()
    {
        foreach (var p in Elements.WheelOrder)
        {
            int pts = Points(p), r = RankFor(pts);
            if (pts <= 0) continue;
            yield return $"{Name(p)} {Roman[r]}".TrimEnd() + (r >= MaxRank ? "  (full)" : $"  {pts}/{Steps[r]}");
        }
    }
}
