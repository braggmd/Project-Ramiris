using System.Collections.Generic;
using Godot;

namespace Remiris.Systems;

/// <summary>v9: item display names and descriptions from the story thread's text (data/text/items.json, text_v9). The
/// spoiler audit (12/03) renamed two (Relief Poultice, Dusk Needle); the item tables keep their old "name" field as a
/// fallback only.</summary>
public static class ItemText
{
    public const string Path = "res://data/text/items.json";
    static Dictionary<string, (string name, string desc)> _text;

    static void Ensure()
    {
        if (_text != null) return;
        _text = new();
        if (!FileAccess.FileExists(Path)) return;
        var v = Json.ParseString(FileAccess.GetFileAsString(Path));
        if (v.VariantType != Variant.Type.Dictionary || !v.AsGodotDictionary().ContainsKey("items")) return;
        foreach (var kv in v.AsGodotDictionary()["items"].AsGodotDictionary())
        {
            var d = kv.Value.AsGodotDictionary();
            _text[kv.Key.AsString()] = (d.ContainsKey("name") ? d["name"].AsString() : "", d.ContainsKey("desc") ? d["desc"].AsString() : "");
        }
    }

    public static string Name(string id, string fallback = "") { Ensure(); return _text.TryGetValue(id ?? "", out var t) && t.name.Length > 0 ? t.name : fallback; }
    public static string Desc(string id, string fallback = "") { Ensure(); return _text.TryGetValue(id ?? "", out var t) && t.desc.Length > 0 ? t.desc : fallback; }
    public static void Reload() => _text = null;
}
