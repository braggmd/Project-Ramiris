using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>12/31: --story-set=flag,flag gives a run that starts late (--chapter=quest:ID, the Windows build's Chapter 5 shortcuts) what a whole
/// game would have earned by then. Short words: powers (all seven), grammar=70 (percent), priests (the five hunts are over),
/// cruel (one of the story's great choices taken the evil way, which is what the evil endings ask).</summary>
public static class LateStart
{
    static bool _done;
    /// <summary>What was set, for the bots' notes.</summary>
    public static string Given { get; private set; } = "";
    public static string Apply()
    {
        if (_done) return Given;
        _done = true;
        var set = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--story-set="))?["--story-set=".Length..].Split(',', System.StringSplitOptions.RemoveEmptyEntries) ?? System.Array.Empty<string>();
        foreach (var s in set)
            if (s.StartsWith("grammar=") && int.TryParse(s["grammar=".Length..], out int pct)) { for (int i = 0; i < Campaign.GrammarFragments && Campaign.GrammarPct() < pct; i++) StoryFlags.Set(Campaign.FlagGrammar + i); }
            else if (s == "powers") foreach (var l in Labyrinths.All) StoryFlags.Set("power." + l.Id);
            else if (s == "priests") foreach (var p in StoryDraft.Priests.Where(p => p.Id != "cassius")) StoryFlags.Set(Campaign.FlagPriestDead + p.Id);
            else if (s == "cruel") { Remiris.Systems.HeartBands.Hook(); if (Remiris.Systems.HeartBands.Choices.FirstOrDefault(c => c.Main && c.Options.ContainsKey("evil")) is { } worst) Remiris.Systems.HeartBands.Pick(worst.Id, "evil"); }
            else StoryFlags.Set(s);
        return Given = string.Join(", ", set);
    }
}
