using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// [DRAFT - Claude] quests thread 12/04: New Game+ quest remixes (data/progression/quest_remix.json, tools/gen_quest_remix.py).
/// On run 2 and on, about half the side quests take one remix, picked from the run number and the quest id: a different
/// set each life, the same set on a reload. ambush: a fight (enc_ngp_&lt;quest&gt;) before the hand-in; early: the quest opens
/// an act sooner; richer: the pay steps up a size. Applied to the loaded quests (QuestLog.AfterLoad) and again after a
/// rebirth. World value remix.&lt;quest&gt; names the remix for the journal and the story's lines.
/// </summary>
public static class QuestRemix
{
    public const string DataPath = "res://data/progression/quest_remix.json", AmbushStep = "ngp_ambush";
    public sealed record Entry(string Quest, string Ambush, string AmbushGoal, string Early, string Richer);
    public static readonly List<Entry> Entries = new();
    public static int FromRun = 2;
    public static float Share = 0.5f;
    public static string[] Kinds = { "ambush", "early", "richer" };
    public static Func<int> RunNow = () => Math.Max(1, WorldState.GetInt("ngplus.run", 1));
    // ---- the story thread's lines (data/text/quest_remix_lines.json, 12/04): only the player remembers a past life
    public const string LinesPath = "res://data/text/quest_remix_lines.json", ToldPrefix = "remix.told.";
    public static readonly Dictionary<string, string[]> Offer = new();
    public static string WarnOne = "", WarnMany = "";
    /// <summary>Shows a remix's offer line (glue: the HUD's post line). Null: the line is only kept in <see cref="LastOffer"/>.</summary>
    public static Action<string> Tell;
    public static string LastOffer { get; private set; } = "";
    static bool _loaded, _installed, _busy;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; Entries.Clear();
        if (!Godot.FileAccess.FileExists(DataPath)) { errs.Add("quest remix: " + DataPath + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DataPath));
            var r = doc.RootElement;
            FromRun = r.GetProperty("fromRun").GetInt32();
            Share = r.GetProperty("share").GetSingle();
            Kinds = r.GetProperty("kinds").EnumerateArray().Select(x => x.GetString()).ToArray();
            foreach (var e in r.GetProperty("quests").EnumerateArray())
                Entries.Add(new Entry(e.GetProperty("quest").GetString(), e.GetProperty("ambush").GetString(), e.GetProperty("ambushGoal").GetString(),
                    e.GetProperty("early").GetString(), e.GetProperty("richer").GetString()));
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("quest remix: " + ex.Message); }
        return errs;
    }

    static void Ensure() { if (!_loaded) { foreach (var e in Load()) GD.PushWarning("[quest remix] " + e); foreach (var e in LoadLines()) GD.PushWarning("[quest remix] " + e); } }

    static bool _linesLoaded;
    public static void LoadLinesOnce() { if (_linesLoaded) return; _linesLoaded = true; foreach (var e in LoadLines()) GD.PushWarning("[quest remix] " + e); }

    public static List<string> LoadLines(string path = LinesPath)
    {
        var errs = new List<string>();
        _linesLoaded = true; Offer.Clear(); WarnOne = WarnMany = "";
        if (!Godot.FileAccess.FileExists(path)) { errs.Add("quest remix lines: " + path + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var r = doc.RootElement;
            foreach (var k in r.GetProperty("offer").EnumerateObject()) Offer[k.Name] = k.Value.EnumerateArray().Select(x => x.GetString()).ToArray();
            if (r.TryGetProperty("lastWarning", out var w)) { WarnOne = w.GetProperty("one").GetString(); WarnMany = w.GetProperty("many").GetString(); }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("quest remix lines: " + ex.Message); }
        return errs;
    }

    /// <summary>The offer line for a remixed quest (fixed per quest and run), or "".</summary>
    public static string OfferLine(string quest)
    {
        Ensure();
        string k = WorldState.Get("remix." + quest);
        if (k.Length == 0 || !Offer.TryGetValue(k, out var l) || l.Length == 0) return "";
        return l[Hash(quest + "@" + RunNow()) % (uint)l.Length];
    }

    /// <summary>A remixed quest is first heard or taken: its offer line, once a life. Returns the line or "".</summary>
    public static string OnState(string quest, string state)
    {
        if (state is not ("heard" or "active") || StoryFlags.Has(ToldPrefix + quest)) return "";
        string line = OfferLine(quest);
        if (line.Length == 0) return "";
        StoryFlags.Set(ToldPrefix + quest);
        LastOffer = line;
        Tell?.Invoke(line);
        return line;
    }

    static uint Hash(string s) { uint h = 2166136261; foreach (char c in s) { h ^= c; h *= 16777619; } return h; }

    /// <summary>The remix a quest takes on a run ("" = none).</summary>
    public static string Pick(Entry e, int run)
    {
        if (run < FromRun || Kinds.Length == 0) return "";
        uint h = Hash(e.Quest + "#" + run);
        if (h % 1000 >= (uint)(Share * 1000)) return "";
        string k = Kinds[(int)(h / 1000 % (uint)Kinds.Length)];
        if (k == "early" && e.Early.Length == 0) k = "ambush";
        if (k == "richer" && e.Richer.Length == 0) k = "ambush";
        return k;
    }

    /// <summary>Reshape the loaded quests for this run. Idempotent on freshly loaded quests; returns quest -> remix.</summary>
    public static Dictionary<string, string> Apply()
    {
        Ensure();
        var done = new Dictionary<string, string>();
        int run = RunNow();
        foreach (var f in StoryFlags.All.Where(f => f.StartsWith(WorldState.ValuePrefix + "remix.")).ToList()) StoryFlags.Clear(f);
        foreach (var e in Entries)
        {
            if (!QuestLog.All.TryGetValue(e.Quest, out var q)) continue;
            string k = Pick(e, run);
            if (k.Length == 0) continue;
            switch (k)
            {
                case "ambush":
                    if (q.Steps.Any(s => s.Id == AmbushStep) || q.Steps.Count == 0) break;
                    // a quest already at (or past) its hand-in keeps it as it was: a mid-quest save never gains a step behind it
                    if (QuestLog.State(q.Id) == "done" || QuestLog.StepDone(q, q.Steps[^1]) || (q.Steps.Count > 1 && QuestLog.StepDone(q, q.Steps[^2]) && QuestLog.State(q.Id) == "active" && QuestLog.Current(q.Id) == q.Steps[^1])) { k = ""; break; }
                    q.Steps.Insert(q.Steps.Count - 1, new QuestData.Step(AmbushStep, e.AmbushGoal, new[] { "fight:" + e.Ambush }, ""));
                    break;
                case "early":
                    if (!q.Acts.Contains(e.Early)) q.Acts = new[] { e.Early }.Concat(q.Acts).ToArray();
                    break;
                case "richer":
                    q.Reward.Xp = e.Richer;
                    if (q.Reward.Marks is "S" or "M") q.Reward.Marks = q.Reward.Marks == "S" ? "M" : "L";
                    break;
            }
            if (k.Length == 0) continue;
            WorldState.Set("remix." + e.Quest, k);
            done[e.Quest] = k;
        }
        return done;
    }

    /// <summary>Reload the quests and remix them (after a rebirth changes the run).</summary>
    public static void Reapply()
    {
        if (_busy) return;
        _busy = true;
        try { QuestLog.Load(new List<string>()); } finally { _busy = false; }
    }

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        QuestLog.AfterLoad += () => Apply();
        QuestLog.StateChanged += (q, st) => OnState(q, st);
        Remiris.Levels.Rebirth.Applied += _ => Reapply();
        SaveV2.FlagsLoaded += Reapply;   // the run and the quests' states come with the save
        if (QuestLog.Loaded && RunNow() >= FromRun) Reapply();
    }

    public static List<string> Validate()
    {
        var errs = Load();
        errs.AddRange(LoadLines());
        foreach (var k in Kinds) if (!Offer.TryGetValue(k, out var l) || l.Length == 0) errs.Add($"quest remix lines: no offer line for {k}");
        foreach (var l in Offer.Values.SelectMany(x => x)) StoryLint.Line(errs, "quest remix offer", l);
        if (!WarnOne.Contains("{title}") || !WarnMany.Contains("{count}") || !WarnMany.Contains("{titles}")) errs.Add("quest remix lines: lastWarning needs {title}, {count} and {titles}");
        var encs = new HashSet<string>(Encounters.Ids());
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        foreach (var e in Entries)
        {
            if (!QuestLog.All.TryGetValue(e.Quest, out var q)) { errs.Add($"quest remix: {e.Quest} is not a quest"); continue; }
            if (q.Kind is "main" or "companion" or "labyrinth" or "faction") errs.Add($"quest remix: {e.Quest} is a story quest ({q.Kind}); it must not remix");
            if (!encs.Contains(e.Ambush)) errs.Add($"quest remix: {e.Quest} ambush {e.Ambush} has no encounter file");
            if (e.AmbushGoal.Length > Remiris.Shared.Constants.JournalGoalMaxChars) errs.Add($"quest remix: {e.Quest} ambush goal is too long");
            StoryLint.Line(errs, "quest remix " + e.Quest, e.AmbushGoal);
        }
        // every run past the first remixes some quests, and two runs never remix the same set
        var r2 = Entries.Where(e => Pick(e, 2).Length > 0).Select(e => e.Quest).ToHashSet();
        var r3 = Entries.Where(e => Pick(e, 3).Length > 0).Select(e => e.Quest).ToHashSet();
        if (Entries.Count > 0 && (r2.Count == 0 || r2.SetEquals(r3))) errs.Add("quest remix: runs 2 and 3 should each remix a different set");
        if (Entries.Any(e => Pick(e, 1).Length > 0)) errs.Add("quest remix: the first life must not remix");
        return errs;
    }
}
