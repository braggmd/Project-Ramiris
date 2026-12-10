using Remiris.Core;

namespace Remiris.Coop;

/// <summary>v9 co-op (OPTION): the player-facing wording for co-op status posts, from the story thread's
/// Claude/story/Coop_text_v1_OPTION.md ([DRAFT - Claude]; Luna owns final wording). No key names: "hold Use" only, the
/// game puts the player's own glyph beside it. Names stand in for "Player 1/2" once the build knows them.</summary>
public static class CoopText
{
    /// <summary>Story flag set while a second player is in (Holm's yard picks the ob_yard2_* talk files). Never saved.</summary>
    public const string TwoFlag = "coop.two";

    public static string P1 = "Player 1";
    public static string P2 = "Player 2";

    public static string Joined => $"{P2} joined.";
    public static string Left => $"{P2} left. Everything they earned is saved.";
    public static string P2PadLeft => $"{P2}'s controller is gone. They leave at the next quiet moment.";
    public static string PartnerDown(string name) => $"{name} is down. Stay beside them and hold Use.";
    public static string PartnerUp(string name) => $"{name} is back up.";
    public static string YouRevived(string name) => $"You got {name} back up.";
    public static string RevivedYou(string name) => $"{name} got you back up.";
    public static string PulledBack(string name) => $"Pulled back to {name}.";
    public const string YouDown = "You went down. Back in a moment.";
    public static string Tandem(string name) => $"Tandem: {name}";

    /// <summary>The session's refusal codes, in words.</summary>
    public static string Waiting(string why) => $"Co-op waiting: {why switch
    {
        "in combat" => "a fight is on",
        "a scene is playing" => "a scene is playing",
        "child segment" => "the Festival is played alone; player 2 joins at Lockdown",
        "player 1 is down" => "the first player is down",
        _ => why,
    }}.";

    /// <summary>The co-op file for a talk when two are in and it exists (ob_yard_x becomes ob_yard2_x), else the solo one.</summary>
    public static string TalkFor(string id, System.Func<string, bool> have)
    {
        if (!StoryFlags.Has(TwoFlag) || !id.StartsWith("ob_yard_")) return id;
        string two = "ob_yard2_" + id.Substring("ob_yard_".Length);
        return have != null && have(two) ? two : id;
    }
}
