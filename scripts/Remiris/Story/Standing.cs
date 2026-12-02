using System.Collections.Generic;
using System.Linq;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>v9 (audit Phase C): how each group in the city sees the player. One whole number per group, kept as a
/// world-state value ("ws.standing.guard=2"). Group names and the words for each level are [DRAFT - Claude].
/// The Compass is read out of the Records: mercy shown and promises kept against kills and promises broken.</summary>
public static class Standing
{
    /// <summary>(id, name shown in the journal). The first five match the five Lockdown households.</summary>
    public static readonly (string Id, string Name)[] Groups =
    {
        ("guard", "The Ring Guard"), ("court", "Lady Pell's court"), ("undercroft", "Rook Vane's people"),
        ("shelter", "The shelter"), ("nomads", "Tovik's camp"),
    };

    public static bool Known(string id) => Groups.Any(g => g.Id == id);
    static string Key(string id) => "standing." + id;
    public static int Of(string id) => WorldState.GetInt(Key(id));

    public static int Add(string id, int by)
    {
        if (!Known(id) || by == 0) return Of(id);
        int v = System.Math.Clamp(Of(id) + by, -Constants.StandingCap, Constants.StandingCap);
        WorldState.Set(Key(id), v);
        return v;
    }

    public static string Word(int v) => v >= Constants.StandingTrusted ? "trusted" : v > 0 ? "liked" : v == 0 ? "unknown"
        : v > -Constants.StandingTrusted ? "doubted" : "shut out";

    /// <summary>The household the player chose in Lockdown, as a group id.</summary>
    public static string HouseholdGroup() => Campaign.Household() switch
    {
        "household.brin" => "guard",
        "household.pell" => "court",
        "household.rook" => "undercroft",
        LockdownDay1.FlagNomad => "nomads",
        _ => "shelter",
    };

    /// <summary>Above zero leans to mercy, below zero to the blade. Kept and broken promises count the same way.</summary>
    public static int Compass()
    {
        int mercy = Records.Count(Records.Kind.Spared) + Records.Count(Records.Kind.LetGo) + Records.Count(Records.Kind.Kept);
        int blade = Records.Count(Records.Kind.Killed) + Records.Count(Records.Kind.Broke);
        return mercy - blade;
    }
    public static string CompassWord() => Compass() switch { > 1 => "leans to mercy", < -1 => "leans to the blade", _ => "level" };

    public static IEnumerable<string> Lines()
        => Groups.Where(g => Of(g.Id) != 0).Select(g => $"{g.Name}: {Word(Of(g.Id))}");
}

/// <summary>v9: the private Heart (systems audit, Oriid's good and evil design). Tagged major choices move it; the
/// player sees the public Compass, never this number. The name is a draft. PROTOTYPE.</summary>
public static class Heart
{
    public const string Key = "heart", GoodKey = "heart.good", EvilKey = "heart.evil";
    public static int Value => WorldState.GetInt(Key);
    public static int Good => WorldState.GetInt(GoodKey);
    public static int Evil => WorldState.GetInt(EvilKey);
    public static int Tagged => Good + Evil;
    public static void Note(bool good)
    {
        WorldState.Add(good ? GoodKey : EvilKey, 1);
        WorldState.Add(Key, good ? 1 : -1);
    }
    /// <summary>Share of tagged choices that went one way, 0 when none were made.</summary>
    public static float Share(bool good) => Tagged == 0 ? 0f : (good ? Good : Evil) / (float)Tagged;
    /// <summary>An absolute route: enough choices made and at least this share of them one way (Oriid: about 75%).</summary>
    public static bool Absolute(bool good) => Tagged >= Constants.HeartMinChoices && Share(good) >= Constants.HeartAbsoluteShare;
}
