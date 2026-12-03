using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// The full Awakening gate (systems thread 12/03, DRAFT; KI-27). data/story/ascension.json names the flag
/// (campaign.awakening.full), who it is for (campaign.awakening.by) and its seeds: every King's Trial, every own step and
/// Field Grammar at 100. Nothing set the flag before, so the full Awakening and the Final King road could not open.
/// The stair of seven's top step calls <see cref="TryFull"/> (one line, owed by the game thread); the route bot calls it
/// at the end of a stair route.
/// </summary>
public static class Ascension
{
    public const string DataPath = "res://data/story/ascension.json";
    public static string Flag = "campaign.awakening.full", ByFlag = "campaign.awakening.by";
    static List<string> _seeds;
    static int _grammar = 100;

    static void Ensure()
    {
        if (_seeds != null) return;
        _seeds = new();
        if (!Godot.FileAccess.FileExists(DataPath)) return;
        var root = Godot.Json.ParseString(Godot.FileAccess.GetFileAsString(DataPath)).AsGodotDictionary();
        var full = root["awakening"].AsGodotDictionary()["full"].AsGodotDictionary();
        if (full.TryGetValue("flag", out var f)) Flag = f.AsString();
        if (full.TryGetValue("byFlag", out var b)) ByFlag = b.AsString();
        var seeds = full["seeds"].AsGodotDictionary();
        foreach (var list in new[] { "kingsTrials", "ownSteps" })
            if (seeds.TryGetValue(list, out var l)) foreach (var x in l.AsGodotArray()) _seeds.Add(x.AsString());
        if (seeds.TryGetValue("fieldGrammarPct", out var g)) _grammar = (int)g.AsDouble();
    }

    public static IReadOnlyList<string> Seeds { get { Ensure(); return _seeds; } }

    /// <summary>The seeds still missing now (flags, then "field grammar N%").</summary>
    public static List<string> Missing(int grammarPct)
    {
        Ensure();
        var miss = _seeds.Where(s => !StoryFlags.Has(s)).ToList();
        if (grammarPct < _grammar) miss.Add($"field grammar {grammarPct}% of {_grammar}%");
        return miss;
    }

    /// <summary>At the top step: sets the full Awakening for <paramref name="by"/> (player or a companion id) when every
    /// seed holds. Returns true when it is (or already was) set.</summary>
    public static bool TryFull(int grammarPct, string by = "player")
    {
        if (StoryFlags.Has(Flag)) return true;
        if (Missing(grammarPct).Count > 0) return false;
        StoryFlags.Set(Flag);
        WorldState.Set(ByFlag.StartsWith("campaign.") ? ByFlag["campaign.".Length..] : ByFlag, by);
        return true;
    }

    public static List<string> Validate()
    {
        var errs = new List<string>();
        _seeds = null; Ensure();
        if (_seeds.Count != 14) errs.Add($"ascension: {_seeds.Count} seeds in {DataPath}, wanted 7 King's Trials + 7 own steps");
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.ClearPrefix("labyrinth."); StoryFlags.ClearPrefix(Flag);
            if (TryFull(100)) errs.Add("ascension self-test: woke with no seeds");
            foreach (var s in _seeds.Skip(1)) StoryFlags.Set(s);
            if (TryFull(100) || Missing(100).Count != 1) errs.Add("ascension self-test: one missing seed did not hold it shut");
            StoryFlags.Set(_seeds[0]);
            if (TryFull(99)) errs.Add("ascension self-test: woke below full Field Grammar");
            if (!TryFull(100, "saiya") || !StoryFlags.Has(Flag)) errs.Add("ascension self-test: every seed did not wake it");
        }
        finally { StoryFlags.Load(saved); }
        return errs;
    }
}
