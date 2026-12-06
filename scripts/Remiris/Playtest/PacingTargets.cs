using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Story;

namespace Remiris.Playtest;

/// <summary>Dev pacing check for data/playtest/pacing_targets.json. Minutes are from the moment this hooks.
/// A beat is inside its window when the minute falls between start and end. Writes only while <see cref="PlaytestLog.On"/>
/// (--playtest). No player text and no new flags.</summary>
public static class PacingTargets
{
    public const string Path = "res://data/playtest/pacing_targets.json";

    public sealed class Beat
    {
        public string Id = "";
        public float Start, End;
    }

    public readonly record struct Row(string Id, float Minutes, float Start, float End, bool Known, bool Pass);

    public static readonly List<Beat> Beats = new();
    static bool _hooked;
    static ulong _t0;

    public static List<string> Load(string path = Path)
    {
        var errs = new List<string>();
        Beats.Clear();
        if (!FileAccess.FileExists(path)) { errs.Add(path + ": missing"); return errs; }
        try
        {
            string text = string.Join("\n", FileAccess.GetFileAsString(path).Split('\n').Where(l => !l.TrimStart().StartsWith("//")));
            using var doc = JsonDocument.Parse(text);
            if (!doc.RootElement.TryGetProperty("beats", out var beats) || beats.ValueKind != JsonValueKind.Array)
            { errs.Add(path + ": no beats"); return errs; }
            foreach (var b in beats.EnumerateArray())
            {
                var row = new Beat
                {
                    Id = b.TryGetProperty("id", out var id) ? id.GetString() ?? "" : "",
                    Start = b.TryGetProperty("start", out var s) && s.TryGetSingle(out var sf) ? sf : 0f,
                    End = b.TryGetProperty("end", out var e) && e.TryGetSingle(out var ef) ? ef : 0f,
                };
                if (row.Id.Length == 0) errs.Add(path + ": a beat has no id");
                else if (Beats.Any(x => x.Id == row.Id)) errs.Add(path + ": " + row.Id + " is listed twice");
                else Beats.Add(row);
            }
        }
        catch (System.Exception ex) when (ex is JsonException or System.InvalidOperationException) { errs.Add(path + ": " + ex.Message); }
        return errs;
    }

    /// <summary>Score a made-up run: (beat id, minutes from the start). Unknown ids are Known=false and do not pass.</summary>
    public static List<Row> Mark(IEnumerable<(string Id, float Minutes)> taken)
    {
        if (Beats.Count == 0) Load();
        var rows = new List<Row>();
        foreach (var (id, minutes) in taken)
        {
            var b = Beats.FirstOrDefault(x => x.Id == id);
            bool known = b != null;
            bool pass = known && minutes >= b.Start && minutes <= b.End;
            rows.Add(new Row(id, minutes, known ? b.Start : 0f, known ? b.End : 0f, known, pass));
        }
        return rows;
    }

    /// <summary>Listen for quests finishing. Safe to call more than once. Does nothing visible until the playtest log is on.</summary>
    public static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        _t0 = Time.GetTicksMsec();
        if (Beats.Count == 0) Load();
        QuestLog.StateChanged += OnQuest;
    }

    static void OnQuest(string id, string state)
    {
        if (!PlaytestLog.On || state != "done" || string.IsNullOrEmpty(id)) return;
        string beat = id.StartsWith("q_main_") ? id["q_main_".Length..] : id;
        var b = Beats.FirstOrDefault(x => x.Id == beat);
        if (b == null) return;
        float minutes = (Time.GetTicksMsec() - _t0) / 60000f;
        bool pass = minutes >= b.Start && minutes <= b.End;
        PlaytestLog.BeatEnd(beat);
        PlaytestLog.Ev("pacing", ("id", beat), ("minutes", minutes), ("start", b.Start), ("end", b.End), ("pass", pass));
    }
}
