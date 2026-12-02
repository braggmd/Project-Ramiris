using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Remiris.Story;

/// <summary>
/// Checks every player-facing story line against the house rules, so a person or an AI editing text hears about a slip
/// straight away. Rules: say "sync", never "combo" (repo AGENTS.md); Oriid's writing rule of 11/19 (no "X, not Y", no stock
/// triads). A tidy closer cannot be found by pattern, so that one stays a human read.
/// </summary>
public static class StoryLint
{
    static readonly Regex NotY = new(@",\s+not\s+\w+", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly Regex Triad = new(@"\b[\w']+,\s+[\w']+,\s+(and\s+|or\s+)?[\w']+\b", RegexOptions.Compiled);
    static readonly Regex Combo = new(@"\bcombos?\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static List<string> Check()
    {
        var errors = new List<string>();
        foreach (var k in StoryDraft.Keys) { var c = StoryDraft.Get(k); Line(errors, "card " + k, c.Title + ". " + c.Body); }
        foreach (var k in StoryDraft.Barks.Keys) { var b = StoryDraft.Bark(k); Line(errors, "bark " + k, b.Item1); Line(errors, "bark " + k, b.Item2); }
        for (int i = 0; i < StoryDraft.CultistBarks.Length; i++) Line(errors, $"cultist bark {i + 1}", StoryDraft.CultistBarks[i]);
        for (int i = 0; i < StoryDraft.HintVoices.Length; i++) Line(errors, $"hint voice {i + 1}", StoryDraft.HintVoices[i]);
        foreach (var id in Cutscene.Ids())
        {
            var data = Cutscene.Load(id, new List<string>());
            if (data == null) continue;
            for (int i = 0; i < data.Shots.Count; i++) Line(errors, $"cutscene {id} shot {i + 1}", data.Shots[i].Line);
        }
        return errors;
    }

    public static void Line(List<string> errors, string where, string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (Combo.IsMatch(text)) errors.Add($"{where}: says \"combo\"; player text says \"sync\"");
        var m = NotY.Match(text);
        if (m.Success) errors.Add($"{where}: \"X, not Y\" construction near \"{m.Value.Trim()}\"");
        m = Triad.Match(text);
        if (m.Success) errors.Add($"{where}: list of three near \"{m.Value}\"");
    }
}
