using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>
/// [DRAFT - Claude] 12/13 lane C. The knowledge ledger: what the Remember reload carries back (Oriid's reload card 12/13).
/// Only facts return, never outcomes. Each entry in data/story/knowledge.json names the flags that mean the player learned
/// it ("from", any one) and is remembered as the flag "knows.&lt;id&gt;". Lane B's Remember load calls
/// <see cref="Snapshot"/> before it loads the older save and <see cref="CarryBack"/> after, and applies its own power cap.
/// Talks can offer what the player knows with a need of "knows.&lt;id&gt;"; the journal can list <see cref="Remembered"/>.
/// </summary>
public static class KnowledgeLedger
{
    public const string Path = "res://data/story/knowledge.json", Prefix = "knows.";
    public sealed record Entry(string Id, string Kind, string Says, List<string> From)
    {
        public string Flag => Prefix + Id;
    }

    static List<Entry> _entries;
    public static IReadOnlyList<Entry> Entries => _entries ??= Load(new List<string>());

    public static List<Entry> Load(List<string> errs)
    {
        var list = new List<Entry>();
        if (!FileAccess.FileExists(Path)) { errs.Add("knowledge ledger: no file at " + Path); return list; }
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(Path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            foreach (var e in doc.RootElement.GetProperty("entries").EnumerateArray())
            {
                string S(string k) => e.TryGetProperty(k, out var v) ? v.GetString() ?? "" : "";
                var from = e.TryGetProperty("from", out var f) ? f.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x.Length > 0).ToList() : new List<string>();
                list.Add(new Entry(S("id"), S("kind"), S("says"), from));
            }
        }
        catch (System.Exception ex) { errs.Add("knowledge ledger: " + ex.Message); }
        return list;
    }

    static bool Holds(string check) => check.StartsWith("ws.")
        ? WorldState.Get(check[3..]) is { Length: > 0 } v && v != "0" && v != "false"
        : StoryFlags.Has(check);

    /// <summary>The ids the player knows in this life: learned now, or already carried back from an earlier one.</summary>
    public static List<string> Snapshot()
        => Entries.Where(e => StoryFlags.Has(e.Flag) || e.From.Any(Holds)).Select(e => e.Id).ToList();

    /// <summary>After the older save is loaded: set "knows.&lt;id&gt;" for each id carried back. Returns how many were new.</summary>
    public static int CarryBack(IEnumerable<string> ids)
    {
        int n = 0;
        foreach (var id in ids)
        {
            var e = Entries.FirstOrDefault(x => x.Id == id);
            if (e == null || StoryFlags.Has(e.Flag)) continue;
            StoryFlags.Set(e.Flag); n++;
        }
        return n;
    }

    /// <summary>What the player remembers from a life they went back from (the journal's list).</summary>
    public static IEnumerable<Entry> Remembered => Entries.Where(e => StoryFlags.Has(e.Flag));

    public static List<string> Validate()
    {
        var errs = new List<string>();
        var list = Load(errs);
        if (list.Count == 0) errs.Add("knowledge ledger: no entries");
        foreach (var e in list)
        {
            if (e.Id.Length == 0 || e.From.Count == 0 || e.Says.Length == 0) errs.Add($"knowledge ledger: entry '{e.Id}' needs id, from and says");
            if (list.Count(x => x.Id == e.Id) > 1) errs.Add($"knowledge ledger: '{e.Id}' is listed twice");
            if (e.Kind is not ("place" or "person" or "secret" or "warning")) errs.Add($"knowledge ledger: '{e.Id}' kind '{e.Kind}'; use place, person, secret or warning");
            var lint = new List<string>(); StoryLint.Line(lint, "knowledge " + e.Id, e.Says); errs.AddRange(lint);
        }
        // a round trip: learn in one life, go back, and only the knowing comes with you
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.Clear();
            StoryFlags.Set("cult.chandler_seen"); StoryFlags.Set("ch1.trial.pressed");
            var known = Snapshot();
            StoryFlags.Clear();   // the older save: none of it happened yet
            int n = CarryBack(known);
            bool ok = n == 2 && StoryFlags.Has(Prefix + "wrong_lamps") && StoryFlags.Has(Prefix + "closed_eye")
                && !StoryFlags.Has("cult.chandler_seen") && !StoryFlags.Has("ch1.trial.pressed") && CarryBack(known) == 0
                && Snapshot().Count == 2;
            if (!ok) errs.Add($"knowledge ledger self-test: carry-back wrong (known={string.Join(",", known)} new={n})");
        }
        finally { StoryFlags.Load(saved); }
        return errs;
    }
}
