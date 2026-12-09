using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] v10 inbox ruling (12/09, RAM-41): the reader for data/text/coaching.json, the story thread's
/// tutorial coaching lines ("coach without babying: the world teaches", Oriid 12/02). Each line shows once per save as a
/// subtitle from its speaker, or as a passing thought (no name). A second nudge, where the data has one, shows once
/// after the verb fails three times (Failed); never on Harsh. Settings: Coaching lines on / off (GameOptions.Coaching,
/// default on). Lines already spoken inside a talk (the Prologue's lamp-tender, bell game, cascade, hooded child, lamp
/// row) count as taught when that talk ends, so the Help screen's recall list (help.json "recall") shows them too.
/// Flags: coach.&lt;id&gt; shown, coach.nudge.&lt;id&gt; nudged; world value coach.fail.&lt;id&gt; counts failures.</summary>
public static class Coaching
{
    public const string DataPath = "res://data/text/coaching.json", HelpPath = "res://data/text/help.json";
    public const string ShownPrefix = "coach.", NudgePrefix = "coach.nudge.", FailPrefix = "coach.fail.";
    public static int NudgeAfter = 3;
    public sealed record Line(string Id, string Verb, string Speaker, string Text, string Nudge, string Where);
    public sealed record Recall(string Id, string Verb, string Speaker, string Text);
    static readonly Dictionary<string, Line> _lines = new();
    static readonly List<Recall> _recall = new();
    static bool _loaded, _hooked;
    /// <summary>Where a line goes (tests swap it). Default: the subtitle bar.</summary>
    public static Action<string> Out = CombatBarks.SubtitleLine;
    public static string LastShown { get; private set; } = "";
    public static int ShownCount { get; private set; }

    static readonly JsonDocumentOptions Opts = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; _lines.Clear(); _recall.Clear();
        try
        {
            using (var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DataPath), Opts))
                foreach (var kv in doc.RootElement.GetProperty("lines").EnumerateObject())
                {
                    var v = kv.Value;
                    string S(string k) => v.TryGetProperty(k, out var x) && x.ValueKind == JsonValueKind.String ? x.GetString() ?? "" : "";
                    _lines[kv.Name] = new Line(kv.Name, S("verb"), S("speaker"), S("line"), S("nudge"), S("where"));
                }
            using (var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(HelpPath), Opts))
                if (doc.RootElement.TryGetProperty("recall", out var rec))
                    foreach (var r in rec.EnumerateArray())
                        _recall.Add(new Recall(r.GetProperty("id").GetString() ?? "", r.GetProperty("verb").GetString() ?? "", r.GetProperty("speaker").GetString() ?? "", r.GetProperty("line").GetString() ?? ""));
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException) { errs.Add("coaching: " + ex.Message); }
        return errs;
    }
    static void Ensure()
    {
        if (!_loaded) foreach (var e in Load()) GD.PushWarning("[coaching] " + e);
        if (!_hooked) { _hooked = true; Dialogue.Ended += OnTalkEnded; }
    }

    /// <summary>Loads the lines and listens for talks ending. Safe to call again.</summary>
    public static void Install() => Ensure();

    public static IReadOnlyDictionary<string, Line> Lines { get { Ensure(); return _lines; } }
    public static bool Taught(string id) => StoryFlags.Has(ShownPrefix + id);

    /// <summary>"thought: The light's where they look." is a thought; anything else is the line's speaker.</summary>
    static string Format(string speaker, string text)
    {
        if (text.StartsWith("thought:", StringComparison.OrdinalIgnoreCase)) return text["thought:".Length..].Trim();
        return speaker.Length == 0 || speaker.Equals("thought", StringComparison.OrdinalIgnoreCase) ? text : $"{speaker}: \"{text}\"";
    }

    /// <summary>The world teaches a verb: its line shows once per save (if coaching is on). False when it was shown already,
    /// the id is unknown or coaching is off (an off line is not marked, so turning coaching on later still shows it).</summary>
    public static bool Say(string id)
    {
        Ensure();
        if (!_lines.TryGetValue(id ?? "", out var l) || Taught(id) || !Remiris.Core.GameOptions.Coaching) return false;
        StoryFlags.Set(ShownPrefix + id);
        Show(Format(l.Speaker, l.Text));
        Remiris.Playtest.PlaytestLog.Ev("coach.say", ("id", id));
        return true;
    }

    /// <summary>A card or talk taught the verb in its own words: it counts as taught (the recall list) without a line.</summary>
    public static void Mark(string id) { Ensure(); if (_lines.ContainsKey(id ?? "")) StoryFlags.Set(ShownPrefix + id); }

    /// <summary>The verb failed once here. After NudgeAfter failures the second nudge shows, once, never on Harsh.
    /// Returns true when the nudge showed.</summary>
    public static bool Failed(string id)
    {
        Ensure();
        if (!_lines.TryGetValue(id ?? "", out var l)) return false;
        int n = WorldState.GetInt(FailPrefix + id) + 1;
        WorldState.Set(FailPrefix + id, n);
        if (n < NudgeAfter || l.Nudge.Length == 0 || StoryFlags.Has(NudgePrefix + id) || !Remiris.Core.GameOptions.Coaching) return false;
        if (Remiris.AI.StealthTuning.Mode == Remiris.AI.Difficulty.Harsh) return false;
        StoryFlags.Set(NudgePrefix + id);
        Show(Format(l.Speaker, l.Nudge));
        return true;
    }

    static void Show(string line) { LastShown = line; ShownCount++; Out?.Invoke(line); }

    /// <summary>A talk that already speaks a coaching line (the Prologue's) teaches it: mark it for the recall list.</summary>
    static void OnTalkEnded(string talkId)
    {
        var errs = new List<string>();
        var s = Dialogue.Load(talkId, errs);
        if (s == null) return;
        foreach (var l in _lines.Values)
            if (!Taught(l.Id) && l.Text.Length > 0 && s.Nodes.Values.Any(n => n.Line.Contains(l.Text, StringComparison.Ordinal))) StoryFlags.Set(ShownPrefix + l.Id);
    }

    /// <summary>The Help screen's recall list: what the world has taught so far, in the data's order.</summary>
    public static List<Recall> Recalled() { Ensure(); return _recall.Where(r => Taught(r.Id)).ToList(); }
    public static string RecallText(Recall r) => $"{r.Verb}: {Format(r.Speaker, r.Text)}";

    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        if (_lines.Count == 0) errs.Add("coaching: no lines");
        foreach (var r in _recall) if (!_lines.ContainsKey(r.Id)) errs.Add($"coaching: help recall {r.Id} has no coaching line");
        foreach (var l in _lines.Values) if (l.Text.Length == 0) errs.Add($"coaching: {l.Id} has no line");
        return errs;
    }
}
