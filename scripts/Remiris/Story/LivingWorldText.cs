using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Remiris.Story;

/// <summary>v9 living world: the story thread's crowd text (data/story/living_world.json, [DRAFT], generator in the
/// vault at Claude/scripts/living_world_text.py). Paths are dotted: "townsfolk.fire.flee", "guard.body",
/// "player.greet". Thralls and beasts have cue ids only, never words. Missing file or path = empty (callers fall back).</summary>
public static class LivingWorldText
{
    public const string DataPath = "res://data/story/living_world.json";
    static readonly Dictionary<string, string[]> _lines = new();
    static readonly Dictionary<string, int> _next = new();
    static bool _loaded;

    public static void Load()
    {
        _loaded = true; _lines.Clear();
        if (!FileAccess.FileExists(DataPath)) return;
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath));
            Walk(doc.RootElement, "");
        }
        catch (JsonException) { _lines.Clear(); }
    }

    static void Walk(JsonElement e, string path)
    {
        if (e.ValueKind == JsonValueKind.Object)
            foreach (var p in e.EnumerateObject()) Walk(p.Value, path.Length == 0 ? p.Name : path + "." + p.Name);
        else if (e.ValueKind == JsonValueKind.Array)
        {
            var list = new List<string>();
            foreach (var x in e.EnumerateArray()) if (x.ValueKind == JsonValueKind.String) list.Add(x.GetString());
            if (list.Count > 0) _lines[path] = list.ToArray();
        }
    }

    public static int Count(string path) { if (!_loaded) Load(); return _lines.TryGetValue(path, out var l) ? l.Length : 0; }

    /// <summary>The next line at this path, in turn (round robin), or "".</summary>
    public static string Next(string path)
    {
        if (!_loaded) Load();
        if (!_lines.TryGetValue(path, out var l) || l.Length == 0) return "";
        int i = _next.GetValueOrDefault(path);
        _next[path] = i + 1;
        return l[i % l.Length];
    }
}
