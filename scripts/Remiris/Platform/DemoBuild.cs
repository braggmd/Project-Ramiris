using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Remiris.Core;

namespace Remiris.Platform;

/// <summary>
/// The demo build (steam.json demo): the vertical slice, the Festival to the Pyre labyrinth (route slice_v1). On when the
/// export has the "demo" feature tag (owed: a "Windows Demo" / "Linux Demo" export preset with custom_features="demo") or
/// the game runs with --demo. Quests outside the slice do not start; when the last slice quest is done the end card shows
/// with a wishlist button; saves carry the save.demo flag and load in the full game as they are.
/// </summary>
public static class DemoBuild
{
    static bool? _forced;
    public static bool IsDemo => _forced ?? (Godot.OS.HasFeature(PlatformHub.Cfg.DemoFeature) || Godot.OS.GetCmdlineUserArgs().Contains(PlatformHub.Cfg.DemoArg));
    /// <summary>Tests only.</summary>
    public static void Force(bool? on) { _forced = on; _quests = null; }

    static HashSet<string> _quests;
    /// <summary>The slice's quests, read from the route file so the demo always matches the slice the QA matrix plays.</summary>
    public static IReadOnlyCollection<string> Quests
    {
        get
        {
            if (_quests != null) return _quests;
            _quests = new();
            string path = "res://data/tests/routes/" + PlatformHub.Cfg.DemoRoute + ".json";
            if (!Godot.FileAccess.FileExists(path)) return _quests;
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (doc.RootElement.TryGetProperty("quests", out var q)) foreach (var e in q.EnumerateArray()) _quests.Add(e.GetString() ?? "");
            return _quests;
        }
    }

    /// <summary>May this quest start? Always yes in the full game. (Owed: one call where QuestLog starts a quest.)</summary>
    public static bool QuestAllowed(string questId) => !IsDemo || Quests.Contains(questId);

    /// <summary>The demo is over: show the end card (owed: the game's card, with <see cref="PlatformHub.OpenFullGamePage"/>).</summary>
    public static bool Finished => IsDemo && Remiris.Story.QuestLog.State(PlatformHub.Cfg.DemoLastQuest) == "done";

    /// <summary>Stamp a save written by the demo (owed: one line in SaveSystem before write). The full game reads it as is.</summary>
    public static void StampSave() { if (IsDemo) StoryFlags.Set(PlatformHub.Cfg.DemoSaveFlag); }

    /// <summary>Only achievements the slice can reach unlock in the demo (Steam keeps demo and full apps apart anyway).</summary>
    public static bool AchievementAllowed(StoreAchievements.Def d) => !d.Hidden && (d.Group == "Story" || d.Group == "Labyrinths" || d.Group == "Powers" || d.Group == "Co-op");

    /// <summary>Dev-only input actions are off in the demo and in release builds.</summary>
    public static bool ActionAllowed(string action) => !(IsDemo || !Godot.OS.IsDebugBuild()) || !PlatformHub.Cfg.DevOnly.Contains(action);

    public static List<string> Validate(PlatformHub.Config c)
    {
        var errs = new List<string>();
        var saved = StoryFlags.All.ToList();
        try
        {
            Force(true);
            if (Quests.Count == 0) { errs.Add($"demo: route {c.DemoRoute} has no quests"); return errs; }
            if (!Quests.Contains(c.DemoLastQuest)) errs.Add($"demo: last quest {c.DemoLastQuest} is not in route {c.DemoRoute}");
            if (!QuestAllowed("q_main_sc_p_01") || !QuestAllowed(c.DemoLastQuest)) errs.Add("demo: slice quests should start");
            if (QuestAllowed("q_main_sc_2_01") || QuestAllowed("q_lab_hoarfrost")) errs.Add("demo: quests past the slice should not start");
            StoryFlags.Clear();
            if (Finished) errs.Add("demo: finished before the last quest");
            Remiris.Story.WorldState.Set(Remiris.Story.QuestLog.Key(c.DemoLastQuest), "done");
            if (!Finished) errs.Add("demo: the end card should show after " + c.DemoLastQuest);
            StampSave();
            if (!StoryFlags.Has(c.DemoSaveFlag)) errs.Add("demo: saves should carry " + c.DemoSaveFlag);
            if (!Remiris.Systems.FlagRegistry.IsKnown(c.DemoSaveFlag)) errs.Add("demo: register " + c.DemoSaveFlag + " in flags.json");
            if (ActionAllowed("DebugGodmode")) errs.Add("demo: dev actions should be off");
            var ending = StoreAchievements.All.FirstOrDefault(d => d.Id == "en_ascension");
            if (ending != null && AchievementAllowed(ending)) errs.Add("demo: hidden achievements should not unlock in the demo");
            Force(false);
            if (!QuestAllowed("q_main_sc_2_01")) errs.Add("demo: the full game blocked a quest");
            if (Finished) errs.Add("demo: the full game shows the demo end card");
        }
        finally { Force(null); StoryFlags.Load(saved); }
        return errs;
    }
}
