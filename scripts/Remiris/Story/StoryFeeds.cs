using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>What story moments hand the player: items, marks and virtue weight, each paid once when its flag is first set.
/// Rows live in data/story/feeds.json ([DRAFT - Claude]); nothing here is canon and every number is a prototype guess.</summary>
public static class StoryFeeds
{
    public const string DataPath = "res://data/story/feeds.json";
    public const string PaidPrefix = "feed.";

    public sealed class Feed
    {
        public string Id = "", When = "";
        public int Marks;
        public Dictionary<string, int> Items = new();
        /// <summary>Item grants kept in the file and not paid. Parked, not deleted.</summary>
        public Dictionary<string, int> ParkedItems = new();
        public Dictionary<string, float> Virtue = new();
    }

    public static readonly List<Feed> Rows = new();
    /// <summary>Ids paid since the last Load or Reset, in order (for the journal and the tests).</summary>
    public static readonly List<string> Paid = new();
    static bool _loaded, _hooked;

    public static List<string> Load()
    {
        var errs = new List<string>();
        Rows.Clear();
        _loaded = true;
        if (!FileAccess.FileExists(DataPath)) { errs.Add($"{DataPath}: missing"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            foreach (var r in doc.RootElement.GetProperty("feeds").EnumerateArray())
            {
                var f = new Feed
                {
                    Id = r.TryGetProperty("id", out var id) ? id.GetString() ?? "" : "",
                    When = r.TryGetProperty("when", out var w) ? w.GetString() ?? "" : "",
                    Marks = r.TryGetProperty("marks", out var m) && m.ValueKind == JsonValueKind.Number ? m.GetInt32() : 0,
                };
                if (r.TryGetProperty("items", out var it) && it.ValueKind == JsonValueKind.Object)
                    foreach (var p in it.EnumerateObject()) f.Items[p.Name] = p.Value.GetInt32();
                if (r.TryGetProperty("parkedItems", out var pit) && pit.ValueKind == JsonValueKind.Object)
                    foreach (var p in pit.EnumerateObject()) f.ParkedItems[p.Name] = p.Value.GetInt32();
                if (r.TryGetProperty("virtue", out var v) && v.ValueKind == JsonValueKind.Object)
                    foreach (var p in v.EnumerateObject()) f.Virtue[p.Name] = (float)p.Value.GetDouble();
                if (f.Id.Length == 0 || f.When.Length == 0) errs.Add($"{DataPath}: a feed needs \"id\" and \"when\"");
                if (Rows.Any(x => x.Id == f.Id)) errs.Add($"{DataPath}: feed id {f.Id} is used twice");
                if (f.Marks < 0) errs.Add($"{DataPath}: {f.Id} has negative marks");
                if (f.Marks == 0 && f.Items.Count == 0 && f.Virtue.Count == 0 && f.ParkedItems.Count == 0) errs.Add($"{DataPath}: {f.Id} gives nothing");
                foreach (var item in f.Items.Concat(f.ParkedItems)) if (!Remiris.Systems.Items.Known(item.Key) || item.Value <= 0) errs.Add($"{DataPath}: {f.Id} gives unknown item or bad count: {item.Key} x{item.Value}");
                foreach (var vt in f.Virtue.Keys) if (Remiris.Systems.Virtues.Index(vt) < 0) errs.Add($"{DataPath}: {f.Id} names unknown power {vt}");
                Rows.Add(f);
            }
        }
        catch (System.Exception e) { errs.Add($"{DataPath}: {e.Message}"); }
        return errs;
    }

    /// <summary>Safe to call many times. Starts listening for flags; rows whose flag is already set are not paid late.</summary>
    public static void Hook()
    {
        if (!_loaded) foreach (var e in Load()) GD.PushWarning("[feeds] " + e);
        if (_hooked) return;
        _hooked = true;
        StoryFlags.FlagSet += OnFlag;
    }

    public static void Reset() => Paid.Clear();

    static void OnFlag(string flag)
    {
        if (flag.StartsWith(PaidPrefix)) return;
        foreach (var f in Rows.Where(r => r.When == flag).ToList())
        {
            if (StoryFlags.Has(PaidPrefix + f.Id)) continue;
            StoryFlags.Set(PaidPrefix + f.Id);
            if (f.Marks > 0) Remiris.Systems.Purse.Earn(f.Marks, "feed " + f.Id);
            foreach (var item in f.Items) Remiris.Systems.Items.Give(item.Key, item.Value);
            foreach (var v in f.Virtue) Remiris.Systems.Virtues.Act(v.Key, v.Value, "feed " + f.Id);
            Paid.Add(f.Id);
        }
    }
}
