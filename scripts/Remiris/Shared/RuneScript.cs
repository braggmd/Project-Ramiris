using System.Collections.Generic;
using Godot;

namespace Remiris.Shared;

/// <summary>
/// Latin → Elder Futhark cell indices using the art lead's atlas map (textures/runes/remiris_futhark_glyph_atlas.json:
/// 6x4 cells of 128 px; "C and Q map to K, V to W, X to K+S"; digraphs TH and NG are single runes).
/// </summary>
public static class RuneScript
{
    public const string AtlasPath = "res://textures/runes/remiris_futhark_glyph_atlas_6x4_128px.png";
    public const string JsonPath = "res://textures/runes/remiris_futhark_glyph_atlas.json";
    public static int Cols { get; private set; } = 6;
    public static int Rows { get; private set; } = 4;

    static Dictionary<string, int> _map;

    public static Dictionary<string, int> Map
    {
        get
        {
            if (_map != null) return _map;
            _map = new Dictionary<string, int>();
            using var f = FileAccess.Open(JsonPath, FileAccess.ModeFlags.Read);
            if (f == null) { GD.PushError($"RuneScript: cannot open {JsonPath}"); return _map; }
            var root = Json.ParseString(f.GetAsText()).AsGodotDictionary();
            Cols = root["cols"].AsInt32(); Rows = root["rows"].AsInt32();
            foreach (var (k, v) in root["glyphs"].AsGodotDictionary())
                _map[k.AsString()] = v.AsGodotDictionary()["index"].AsInt32();
            return _map;
        }
    }

    /// <summary>Encode text into atlas cell indices (unknown letters skipped).</summary>
    public static List<int> Encode(string text)
    {
        var m = Map;
        var outp = new List<int>();
        string t = text.ToUpperInvariant();
        for (int i = 0; i < t.Length; i++)
        {
            if (i + 1 < t.Length && (t.Substring(i, 2) == "TH" || t.Substring(i, 2) == "NG") && m.ContainsKey(t.Substring(i, 2)))
            { outp.Add(m[t.Substring(i, 2)]); i++; continue; }
            char c = t[i];
            string key = c switch { 'C' => "K", 'Q' => "K", 'V' => "W", _ => c.ToString() };
            if (c == 'X') { if (m.ContainsKey("K")) outp.Add(m["K"]); if (m.ContainsKey("S")) outp.Add(m["S"]); continue; }
            if (m.TryGetValue(key, out var idx)) outp.Add(idx);
        }
        return outp;
    }

    /// <summary>The seal text for a polarity: its name, repeated to fill the ring (≥ 16 glyphs, ≤ 32).</summary>
    public static int[] SealGlyphs(Polarity p)
    {
        var name = Encode(p.ToString());
        var ring = new List<int>();
        while (ring.Count < 16 && name.Count > 0) ring.AddRange(name);
        if (ring.Count > 32) ring.RemoveRange(32, ring.Count - 32);
        return ring.ToArray();
    }
}
