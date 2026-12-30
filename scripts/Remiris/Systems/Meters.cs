using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// 12/13 saves lane (Oriid's card 12/13: fold the six hidden meters into three the player can feel; all endings stay as
/// they are). DRAFT - Claude.
/// The six were: the Heart (HeartBands and Heart), the seven virtue meters, the mercy/blade Compass, per-group Standing,
/// companion trust, and the new City standing. They fold into three:
/// <list type="number">
/// <item><b>City standing</b> (tier 1, one per city): how the city's people see you. Folds per-group Standing, the
/// Compass of public deeds, the Festival's public mercy and the Guard's wanted level into one number on top of its own
/// base (moved by public acts, drifting back toward Neutral each dawn). Shifts prices and is the number crowds read.</item>
/// <item><b>Bonds</b> (tier 3): each companion's trust word (CompanionRules).</item>
/// <item><b>Heart</b>: the road the major choices took (HeartBands), coloured by the virtue habits when the road is still
/// open.</item>
/// </list>
/// The old values stay where they are as inputs, so every ending, gate and talk that reads them reads the same thing.
/// The journal shows only these three.
/// 12/16 (design audit job 13): the talk ring's crowd standing (talk.crowd.&lt;city&gt;, made the same day) was a second
/// city number that also moved prices. It is gone: greeting or insulting a crowd person moves this base, the crowd's band
/// (talk_ring.json crowd.bands) is read from CityStanding, and prices lean once, in Purse.BuyPrice. Old saves fold their
/// crowd value into the base the first time the city is read.
/// </summary>
public static class Meters
{
    public const string CityKey = "city.standing.";
    /// <summary>The city the five households, the Records and the Guard belong to.</summary>
    public const string Home = "lucendra";
    public const int Cap = 100;
    /// <summary>The city the player is in (Lucendra until the other cities exist).</summary>
    public static Func<string> CityNow = () => TalkRing.City;
    /// <summary>The word for each crowd band (the bands' numbers live in talk_ring.json crowd.bands).</summary>
    public static readonly Dictionary<string, string> BandWords = new()
    {
        ["loved"] = "Beloved", ["warm"] = "Warm", ["neutral"] = "Neutral", ["wary"] = "Wary", ["hostile"] = "Hostile",
    };
    /// <summary>Before 12/16 the crowd kept its own number under this key; old saves fold it into the base.</summary>
    public const string OldCrowdKey = "talk.crowd.";

    // ------------------------------------------------------------------ City standing
    public static int CityBase(string city = null)
    {
        city ??= CityNow();
        FoldOldCrowd(city);
        return WorldState.GetInt(CityKey + city);
    }

    static void FoldOldCrowd(string city)
    {
        if (WorldState.Get(OldCrowdKey + city, null) == null) return;
        int old = WorldState.GetInt(OldCrowdKey + city);
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + OldCrowdKey + city + "=");
        if (old != 0) WorldState.Set(CityKey + city, Math.Clamp(WorldState.GetInt(CityKey + city) + old, -Cap, Cap));
    }

    /// <summary>The whole number, -100 to +100: the city's own base plus what the old meters say.</summary>
    public static int CityStanding(string city = null)
    {
        city ??= CityNow();
        if (city != Home) return CityBase(city);   // 12/16: the groups, deeds and Guard below are all Lucendra's
        int groups = Standing.Groups.Sum(g => Standing.Of(g.Id)) * 6;     // each group's step is worth 6
        int compass = Math.Clamp(Standing.Compass(), -8, 8) * 4;          // public mercy against the blade
        int mercy = StoryFlags.Has(FestivalMercy.FlagPublic) ? 10 : 0;    // the Festival's spared man, seen by the crowd
        int wanted = LawDriver.Wanted * 8;                                  // the Guard after you colours how people look
        return Math.Clamp(CityBase(city) + groups + compass + mercy - wanted + Deeds.CityLean(), -Cap, Cap);   // 12/30: and what its districts remember
    }
    public static string CityWord(int v) => BandWords.TryGetValue(TalkRing.BandAt(v), out var w) ? w : "Neutral";
    public static string CityWord() => CityWord(CityStanding());

    /// <summary>A public act moved the city (a crime seen, a deed done in the open, the writ used to bully someone).</summary>
    public static int MoveCity(int by, string city = null)
    {
        city ??= CityNow();
        int was = CityBase(city);
        if (by == 0) return was;
        int v = Math.Clamp(was + by, -Cap, Cap);
        WorldState.Set(CityKey + city, v);
        return v;
    }

    /// <summary>Each dawn the base drifts back toward Neutral, so one bad night is not for ever.</summary>
    public static void Drift()
    {
        foreach (var f in StoryFlags.All.Where(x => x.StartsWith(WorldState.ValuePrefix + CityKey)).ToList())
        {
            string city = f[(WorldState.ValuePrefix + CityKey).Length..].Split('=')[0];
            int v = CityBase(city), step = (int)Constants.CityStandingDrift;
            if (v != 0) WorldState.Set(CityKey + city, v > 0 ? Math.Max(0, v - step) : Math.Min(0, v + step));
        }
    }

    /// <summary>Prices lean with the city: a little cheaper for the Beloved, dearer for the Hostile. Purse.BuyPrice applies
    /// it (once); this is the same number for screens and tests.</summary>
    public static float PriceLean() => TalkRing.CrowdPriceMult();

    static bool _hooked;
    public static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        LawDriver.LevelChanged += (was, now) => { if (now > was) MoveCity(-5 * (now - was)); };   // the Guard came for you in the street
        WorldTime.DawnPassed += (_, _, _) => Drift();
    }

    // ------------------------------------------------------------------ Bonds
    /// <summary>(companion, trust word) for each companion who has joined.</summary>
    public static IEnumerable<(string Id, string Word)> Bonds()
        => CompanionRules.Ids.Where(CompanionRules.Recruited).Select(id => (id, CompanionRules.Word(id)));

    // ------------------------------------------------------------------ Heart
    /// <summary>The road so far, in words a player can sense. The virtue habits colour it while the road is open.</summary>
    public static string HeartWord()
    {
        string band = HeartBands.Band;
        if (band != "neutral") return band switch { "absolute_good" => "Bright", "good" => "Kind", "evil" => "Hard", _ => "Hollow" };
        float habit = Virtues.Powers.Average(Virtues.Habit);
        return habit > 15f ? "Open, leaning kind" : habit < -15f ? "Open, leaning hard" : "Open";
    }

    /// <summary>The three lines the journal shows.</summary>
    public static IEnumerable<string> Lines()
    {
        yield return $"City standing ({Pretty(CityNow())}): {CityWord()}";
        var b = Bonds().ToList();
        yield return b.Count == 0 ? "Bonds: no one walks with you yet" : "Bonds: " + string.Join(", ", b.Select(x => $"{Pretty(x.Id)} {x.Word.ToLowerInvariant()}"));
        yield return $"Heart: {HeartWord()}";
    }
    static string Pretty(string id) => string.IsNullOrEmpty(id) ? "" : char.ToUpperInvariant(id[0]) + id[1..];
}
