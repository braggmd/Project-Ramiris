using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>v9 OPTION: endings as acts at places in the moon prison (story thread, data/endings/ending_places.json,
/// recording Oriid's 12/02/2026 ruling that there is no ending menu). Progress decides which places answer; a place
/// that does not answer says so. Committing at a place sets its flags and world value "ending".
/// The older ending matrix stays as the fallback when no place was used.</summary>
public static class EndingPlaces
{
    public const string Path = "res://data/endings/ending_places.json";
    public sealed record Place(string Id, string Ending, string Where, string[] Answers, string Refusal, string[] Talk, string[] Sets, string[] Groups);
    public static readonly List<Place> All = new();
    public static bool Loaded { get; private set; }
    public static int Refusals { get; private set; }
    public static string LastRefusal { get; private set; } = "";

    public static void Load(List<string> errors)
    {
        All.Clear(); Loaded = false;
        if (!FileAccess.FileExists(Path)) { errors.Add("endings: data/endings/ending_places.json not found"); return; }
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(Path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            string[] Strs(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Array
                ? v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()).ToArray() : Array.Empty<string>();
            string Str(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
            var talks = new HashSet<string>(Dialogue.Ids());
            foreach (var p in doc.RootElement.GetProperty("places").EnumerateArray())
            {
                var groups = p.TryGetProperty("groups", out var g) && g.ValueKind == JsonValueKind.Object ? g.EnumerateObject().Select(x => x.Name).ToArray() : Array.Empty<string>();
                var place = new Place(Str(p, "id"), Str(p, "ending"), Str(p, "where"), Strs(p, "answers"), Str(p, "refusal"), Strs(p, "talk"), Strs(p, "sets"), groups);
                if (place.Id.Length == 0 || place.Ending.Length == 0) errors.Add("endings: every place needs an id and an ending");
                if (All.Any(x => x.Id == place.Id)) errors.Add($"endings: place {place.Id} is listed twice");
                if (!place.Sets.Contains("ending.chosen")) errors.Add($"endings: place {place.Id} must set ending.chosen");
                foreach (var c in place.Answers) if (QuestCheck.Problem(c) is string why) errors.Add($"endings: place {place.Id} check \"{c}\": {why}");
                foreach (var t in place.Talk) if (!talks.Contains(t)) errors.Add($"endings: place {place.Id} talk \"{t}\" is not a dialogue file");
                All.Add(place);
            }
            if (All.Count == 0) errors.Add("endings: no places");
            Loaded = errors.Count == 0;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errors.Add($"endings: {ex.Message}"); }
    }

    public static Place Of(string id) => All.FirstOrDefault(p => p.Id == id);
    /// <summary>Its own needs hold and one of its endings is open by the one ending rule (design audit 12/16, EndingRule).</summary>
    public static bool Answers(Place p) => p != null && p.Answers.All(QuestCheck.Holds) && EndingRule.PlaceOpen(p.Ending);
    public static string Chosen => WorldState.Get("ending");

    /// <summary>The refusal as one line: a dialogue id is left for the caller to play, anything else is the line itself.</summary>
    public static bool RefusalIsTalk(Place p) => p != null && p.Refusal.Length > 0 && !p.Refusal.Contains(' ');

    /// <summary>The player commits at a place. Returns the ending id, or null when the place will not answer this run.</summary>
    public static string Act(string placeId, string group = "", string vessel = "player")
    {
        var p = Of(placeId);
        if (p == null || Chosen.Length > 0) return null;
        if (!Answers(p)) { Refusals++; LastRefusal = p.Refusal; return null; }
        if (p.Groups.Length > 0 && !p.Groups.Contains(group)) { Refusals++; LastRefusal = "The ring is empty. It wants something set into it."; return null; }
        foreach (var raw in p.Sets)
        {
            string s = raw.Replace("<group>", group).Replace("<player|companion id>", vessel);
            int eq = s.IndexOf('=');
            if (s.StartsWith("ws.") && eq > 0) WorldState.Set(s[3..eq], s[(eq + 1)..]);
            else if (eq > 0) { StoryFlags.Set(s[..eq] + "." + s[(eq + 1)..]); StoryFlags.Set(s); }
            else StoryFlags.Set(s);
        }
        // canon: the seal holds badly while any priest still lives
        if (p.Ending == "good" && Campaign.PriestsDown() < Campaign.PriestCount) WorldState.Set("ending", "temp");
        return Chosen;
    }

    public static void Reset() { Refusals = 0; LastRefusal = ""; }
}
