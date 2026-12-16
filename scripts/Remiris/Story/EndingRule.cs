using Remiris.Core;
using Remiris.Systems;

namespace Remiris.Story;

/// <summary>Design audit 12/16, job 9: the ending rule, written once. Before this the rule lived in four places that
/// disagreed (Campaign.EndingFor's matrix, ending_places.json's answers, Virtues.EndingOpen, and Act 5's own "evil run"
/// count of more than half of the tagged choices). Every reader now asks here:
/// - An evil run is Oriid's gate (Virtues.Gate: main-story stands, +1 good, -2 evil [Oriid Direct - 16:35 - 12/02/2026]).
/// - Best is ready with all seven King's Trials, Field Grammar 100 and every labyrinth's own steps (Labyrinths.BestReady).
/// - Which of the nine endings are open is <see cref="Virtues.EndingOpen"/> (from the story thread's ending_cycle.json).
/// - A place answers when its own needs hold (a lamp, a sworn companion) AND one of the endings it leads to is open.
/// - With no place used (the tally card), the ending word follows the same rule.
/// What the Final King costs is card 1 of the 12/16 audit and is left as it was.</summary>
public static class EndingRule
{
    public const string FlagEvilRun = Virtues.FlagEvilRun, FlagBestReady = Virtues.FlagBestReady;

    /// <summary>The gate now, or Act 5's stamp of it (the stamp clears itself when the gate is not evil).</summary>
    public static bool EvilRun => Virtues.EvilRun || StoryFlags.Has(FlagEvilRun);

    /// <summary>Best is ready: seven trials, Field Grammar 100, and the labyrinths' own steps.</summary>
    public static bool BestReady(int trials, int grammarPct, bool labyrinthsReady) => trials >= 7 && grammarPct >= 100 && labyrinthsReady;

    /// <summary>Act 5's door: writes the two flags the last scenes and the places read (heart.evil_run, ending.best_ready).</summary>
    public static void Stamp(int trials, int grammarPct, bool labyrinthsReady)
    {
        Virtues.StampEvilRun();
        if (BestReady(trials, grammarPct, labyrinthsReady)) StoryFlags.Set(FlagBestReady);
    }

    public static bool Open(string ending) => Virtues.EndingOpen(ending);

    /// <summary>The cycle endings a place can lead to (ending_places.json places[].ending).</summary>
    public static string[] EndingsOf(string placeEnding) => placeEnding switch
    {
        "best" => new[] { "ascension", "saiyas_ascension", "the_final_king" },
        "good" or "temp" => new[] { "the_watch", "the_parting" },
        "iron_seal" => new[] { "iron_seal" },
        "damnation" => new[] { "damnation" },
        "redemption" => new[] { "redemption" },
        _ => System.Array.Empty<string>(),
    };

    /// <summary>A place answers this run: one of its endings is open. (Its own needs are checked by EndingPlaces.)</summary>
    public static bool PlaceOpen(string placeEnding)
    {
        foreach (var e in EndingsOf(placeEnding)) if (Open(e)) return true;
        return false;
    }

    /// <summary>The ending word with no place used (best, good, temp or bad), by the same rule as the places: Best when
    /// ready and not evil; the seal (good, or temp while a priest lives) when Field Grammar reaches 60 on a run that is
    /// not evil; otherwise bad (the Unmaking). Evil endings need their place, so an evil run with no place is bad.</summary>
    public static string Word(int leadersAlive, bool bestReady, int grammarPct, bool evil)
    {
        if (evil) return "bad";
        if (bestReady) return "best";
        if (grammarPct >= Remiris.Shared.Constants.EndingGrammarNeed) return leadersAlive <= 0 ? "good" : "temp";
        return "bad";
    }
}
