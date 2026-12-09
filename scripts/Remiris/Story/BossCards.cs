using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace Remiris.Story;

/// <summary>Intro card and defeat line from data/text/bosses.json. The file is not edited here.
/// Nothing shows these yet: the Cinder Warden's fight start and defeat talks are awaited in Campaign.KeeperFight.</summary>
public static class BossCards
{
    public const string Path = "res://data/text/bosses.json";

    public sealed class Card
    {
        public string Id = "", Name = "", Title = "", Subtitle = "", Line = "", Defeat = "";
    }

    public static readonly Dictionary<string, Card> All = new();

    public static List<string> Load(string path = Path)
    {
        var errs = new List<string>();
        All.Clear();
        if (!FileAccess.FileExists(path)) { errs.Add(path + ": missing"); return errs; }
        try
        {
            string text = string.Join("\n", FileAccess.GetFileAsString(path).Split('\n').Where(l => !l.TrimStart().StartsWith("//")));
            using var doc = JsonDocument.Parse(text);
            if (!doc.RootElement.TryGetProperty("bosses", out var bosses) || bosses.ValueKind != JsonValueKind.Object)
            { errs.Add(path + ": no bosses object"); return errs; }
            foreach (var b in bosses.EnumerateObject())
            {
                var c = new Card { Id = b.Name };
                if (b.Value.TryGetProperty("name", out var n)) c.Name = n.GetString() ?? "";
                if (b.Value.TryGetProperty("defeat", out var d)) c.Defeat = d.GetString() ?? "";
                if (b.Value.TryGetProperty("card", out var card) && card.ValueKind == JsonValueKind.Object)
                {
                    if (card.TryGetProperty("title", out var t)) c.Title = t.GetString() ?? "";
                    if (card.TryGetProperty("subtitle", out var s)) c.Subtitle = s.GetString() ?? "";
                    if (card.TryGetProperty("line", out var l)) c.Line = l.GetString() ?? "";
                }
                if (c.Title.Length == 0 && c.Defeat.Length == 0) errs.Add(path + ": " + b.Name + " has no card or defeat");
                All[b.Name] = c;
            }
        }
        catch (System.Exception ex) when (ex is JsonException or System.InvalidOperationException) { errs.Add(path + ": " + ex.Message); }
        return errs;
    }

    public static Card Get(string id)
    {
        if (All.Count == 0) Load();
        return All.GetValueOrDefault(id ?? "");
    }
}
