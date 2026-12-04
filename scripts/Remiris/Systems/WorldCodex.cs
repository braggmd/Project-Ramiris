using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] world map thread 12/04: the map's words, from the story thread's data/text/world_codex.json
/// (vault Claude/scripts/text/world_codex.json, made by world_codex.py from map.json). What shows follows what you know
/// of a region (<see cref="WorldMap.StateOf"/>): a rumour line while Rumoured, the one-line tip once Seen, and the land,
/// people and danger page once Charted. Places and waystones give their codex line once known.</summary>
public static class WorldCodex
{
    public const string Path = "res://data/text/world_codex.json";
    public record RegionText(string Id, string Tip, string Land, string People, string Danger, string[] Rumours);
    static readonly Dictionary<string, RegionText> _regions = new();
    static readonly Dictionary<string, string> _codex = new(), _lit = new();
    static bool _loaded;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; _regions.Clear(); _codex.Clear(); _lit.Clear();
        if (!Godot.FileAccess.FileExists(Path)) { errs.Add("world codex: data/text/world_codex.json is missing"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Path));
            var r = doc.RootElement;
            static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
            foreach (var g in r.GetProperty("regions").EnumerateArray())
            {
                var rum = g.TryGetProperty("rumours", out var rr) && rr.ValueKind == JsonValueKind.Array
                    ? rr.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Object ? $"{S(x, "who")}: \"{S(x, "line")}\"" : x.GetString()).ToArray() : Array.Empty<string>();
                _regions[S(g, "id")] = new(S(g, "id"), S(g, "tip"), S(g, "land"), S(g, "people"), S(g, "danger"), rum);
            }
            foreach (var p in r.GetProperty("places").EnumerateArray()) _codex[S(p, "id")] = S(p, "codex");
            foreach (var w in r.GetProperty("waystones").EnumerateArray()) { _codex[S(w, "id")] = S(w, "codex"); _lit[S(w, "id")] = S(w, "lit"); }
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException) { errs.Add("world codex: " + ex.Message); }
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) Godot.GD.PushWarning("[world codex] " + e); }

    public static RegionText Region(string id) { Ensure(); return _regions.GetValueOrDefault(id ?? ""); }

    /// <summary>The words for a region at what you know of it. Empty while Unknown.</summary>
    public static string About(string region)
    {
        var t = Region(region);
        if (t == null) return "";
        return WorldMap.StateOf(region) switch
        {
            WorldMap.Known.Rumoured => t.Rumours.Length > 0 ? t.Rumours[Math.Abs(region.GetHashCode()) % t.Rumours.Length] : "",
            WorldMap.Known.Seen => t.Tip,
            WorldMap.Known.Charted => string.Join(" ", new[] { t.Land, t.People, t.Danger }.Where(s => s.Length > 0)),
            _ => "",
        };
    }

    public static string Codex(string id) { Ensure(); return _codex.GetValueOrDefault(id ?? "", ""); }
    public static string LitToast(string waystoneId) { Ensure(); return _lit.GetValueOrDefault(waystoneId ?? "", ""); }

    /// <summary>Every region (but the city), place and waystone on the map has words.</summary>
    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        foreach (var r in WorldMap.Regions.Where(r => r.Id != "lucendra")) if (Region(r.Id) == null) errs.Add($"world codex: no text for region {r.Id}");
        foreach (var p in WorldMap.Places) if (Codex(p.Id).Length == 0) errs.Add($"world codex: no text for place {p.Id}");
        foreach (var w in WorldMap.Waystones) if (Codex(w.Id).Length == 0) errs.Add($"world codex: no text for waystone {w.Id}");
        return errs;
    }
}
