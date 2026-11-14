using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Godot;

namespace Remiris.Core;

/// <summary>
/// One 64-bit playthrough seed and one authored variant id per slot. Each slot has its own sub-stream,
/// so adding a slot does not reshuffle the others. Picks are exposed and saved. They do not run gameplay.
/// </summary>
public static class PlaythroughSeed
{
    public const int SchemaVersion = 1;
    public const string DataPath = "res://data/SeededConditions.json";

    public readonly record struct Slot(string Id, string[] Variants);

    public static string Hex { get; private set; } = "";
    public static ulong Master { get; private set; }
    public static string Source { get; private set; } = "";
    public static int Schema => SchemaVersion;
    public static IReadOnlyDictionary<string, string> Resolved => _resolved;
    public static IReadOnlyList<string> Overrides => _overrides;

    static readonly Dictionary<string, string> _resolved = new();
    static readonly List<string> _overrides = new();
    static List<Slot> _slots = new();
    static bool _booted;

    public static string Pick(string slot) => _resolved.TryGetValue(slot, out var id) ? id : "";

    public static void Boot()
    {
        if (_booted) return;
        _booted = true;
        Remiris.Debugging.SessionLog.Opened += NoteLog;
        _slots = LoadFile();
        ApplyLaunch(OS.GetCmdlineUserArgs().Concat(OS.GetCmdlineArgs()));
        if (Hex.Length == 0) Apply(DrawEntropy(), "generated", null);
    }

    /// <summary>Command-line form: --playthrough-seed=hex and --seed-override=slot:variant.</summary>
    public static void ApplyLaunch(IEnumerable<string> args)
    {
        if (_slots.Count == 0) _slots = LoadFile();
        string hex = "";
        foreach (var a in args)
            if (a.StartsWith("--playthrough-seed=")) hex = a["--playthrough-seed=".Length..];
        var forced = ReadOverrides(args);
        if (!string.IsNullOrEmpty(hex) && TryParse(hex, out var master))
            Apply(master, "cli", forced);
        else if (forced.Count > 0)
            Apply(Master == 0 ? DrawEntropy() : Master, "cli", forced);
    }

    /// <summary>Replace the master seed and re-pick every slot that is not forced.</summary>
    public static bool TrySetMaster(string hex, string source)
    {
        if (!TryParse(hex, out var master)) return false;
        if (_slots.Count == 0) _slots = LoadFile();
        var keep = new Dictionary<string, string>();
        foreach (var id in _overrides)
            if (_resolved.TryGetValue(id, out var v)) keep[id] = v;
        Apply(master, source, keep);
        NoteLog();
        return true;
    }

    /// <summary>Force one slot. The other picks stay. Unknown ids are refused.</summary>
    public static bool TryOverride(string slot, string variant)
    {
        if (_slots.Count == 0) _slots = LoadFile();
        var found = _slots.FirstOrDefault(s => s.Id == slot);
        if (found.Variants == null || !found.Variants.Contains(variant)) return false;
        _resolved[slot] = variant;
        if (!_overrides.Contains(slot)) _overrides.Add(slot);
        NoteLog();
        return true;
    }

    /// <summary>A save with a seed restores that table. A save with no seed does not invent one.</summary>
    public static void Restore(string hex, IReadOnlyDictionary<string, string> resolved, IReadOnlyList<string> overrides, string source)
    {
        if (_slots.Count == 0) _slots = LoadFile();
        _resolved.Clear();
        _overrides.Clear();
        if (string.IsNullOrEmpty(hex) || !TryParse(hex, out var master))
        {
            Hex = "";
            Master = 0;
            Source = "default";
            foreach (var s in _slots)
                if (s.Variants.Length > 0) _resolved[s.Id] = s.Variants[0];
            return;
        }
        Master = master;
        Hex = ToHex(master);
        Source = string.IsNullOrEmpty(source) ? "loaded" : source;
        var missing = new List<Slot>();
        foreach (var s in _slots)
        {
            if (resolved != null && resolved.TryGetValue(s.Id, out var id) && s.Variants.Contains(id))
                _resolved[s.Id] = id;
            else
                missing.Add(s);
        }
        if (missing.Count > 0)
        {
            var filled = Resolve(master, missing);
            foreach (var kv in filled) _resolved[kv.Key] = kv.Value;
        }
        if (overrides != null)
            foreach (var id in overrides)
                if (_resolved.ContainsKey(id) && !_overrides.Contains(id)) _overrides.Add(id);
    }

    public static List<Slot> LoadFile()
    {
        var list = new List<Slot>();
        if (!FileAccess.FileExists(DataPath)) return Builtin();
        using var f = FileAccess.Open(DataPath, FileAccess.ModeFlags.Read);
        var parsed = Json.ParseString(f?.GetAsText() ?? "");
        if (parsed.VariantType != Variant.Type.Dictionary) return Builtin();
        var root = parsed.AsGodotDictionary();
        if (!root.ContainsKey("slots")) return Builtin();
        foreach (var item in root["slots"].AsGodotArray())
        {
            if (item.VariantType != Variant.Type.Dictionary) continue;
            var d = item.AsGodotDictionary();
            string id = d.ContainsKey("id") ? d["id"].AsString() : "";
            if (id.Length == 0 || !d.ContainsKey("variants")) continue;
            var vars = new List<string>();
            foreach (var v in d["variants"].AsGodotArray()) vars.Add(v.AsString());
            if (vars.Count > 0) list.Add(new Slot(id, vars.ToArray()));
        }
        return list.Count > 0 ? list : Builtin();
    }

    public static Dictionary<string, string> Resolve(ulong master, IReadOnlyList<Slot> slots)
    {
        var map = new Dictionary<string, string>();
        foreach (var slot in slots)
        {
            if (slot.Variants == null || slot.Variants.Length == 0) continue;
            ulong state = Mix64(master, Hash64(slot.Id));
            if (state == 0) state = 1;
            int index = PickIndex(ref state, slot.Variants.Length);
            map[slot.Id] = slot.Variants[index];
        }
        return map;
    }

    public static ulong Hash64(string text)
    {
        ulong h = 14695981039346656037UL;
        foreach (byte b in Encoding.UTF8.GetBytes(text ?? ""))
        {
            h ^= b;
            h *= 1099511628211UL;
        }
        return h;
    }

    public static ulong Mix64(ulong seed, ulong salt)
    {
        ulong z = seed + salt + 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    public static ulong Step(ulong x)
    {
        x ^= x >> 12;
        x ^= x << 25;
        x ^= x >> 27;
        return x * 0x2545F4914F6CDD1DUL;
    }

    public static int PickIndex(ref ulong state, int count)
    {
        if (count <= 1) return 0;
        uint reject = (uint)((1UL << 32) % (ulong)count);
        while (true)
        {
            state = Step(state);
            uint n = (uint)(state >> 32);
            if ((count & (count - 1)) == 0) return (int)(n & (uint)(count - 1));
            if (n >= reject) return (int)(n % (uint)count);
        }
    }

    public static Dictionary<string, string> ParseMap(string json)
    {
        var map = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(json)) return map;
        var parsed = Json.ParseString(json);
        if (parsed.VariantType != Variant.Type.Dictionary) return map;
        foreach (var key in parsed.AsGodotDictionary().Keys)
            map[key.AsString()] = parsed.AsGodotDictionary()[key].AsString();
        return map;
    }

    public static string ResolvedJson()
    {
        var parts = _resolved.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => $"\"{Esc(kv.Key)}\":\"{Esc(kv.Value)}\"");
        return "{" + string.Join(",", parts) + "}";
    }

    static void Apply(ulong master, string source, IReadOnlyDictionary<string, string> forced)
    {
        Master = master;
        Hex = ToHex(master);
        Source = source;
        _resolved.Clear();
        _overrides.Clear();
        foreach (var kv in Resolve(master, _slots)) _resolved[kv.Key] = kv.Value;
        if (forced == null) return;
        foreach (var kv in forced)
        {
            var slot = _slots.FirstOrDefault(s => s.Id == kv.Key);
            if (slot.Variants == null || !slot.Variants.Contains(kv.Value)) continue;
            _resolved[kv.Key] = kv.Value;
            _overrides.Add(kv.Key);
        }
    }

    static void NoteLog()
    {
        var overs = _overrides.Count == 0 ? "[]" : "[" + string.Join(",", _overrides.Select(s => "\"" + Esc(s) + "\"")) + "]";
        Remiris.Debugging.SessionLog.Seed(Hex, SchemaVersion, ResolvedJson(), overs, Source);
    }

    static ulong DrawEntropy()
    {
        var bytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(8);
        ulong n = 0;
        for (int i = 0; i < 8; i++) n = (n << 8) | bytes[i];
        return n == 0 ? 1 : n;
    }

    public static bool TryParse(string hex, out ulong value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(hex)) return false;
        hex = hex.Trim().ToLowerInvariant();
        if (hex.StartsWith("0x")) hex = hex[2..];
        if (hex.Length == 0 || hex.Length > 16) return false;
        foreach (char c in hex)
            if (c is < '0' or > '9' && c is < 'a' or > 'f') return false;
        return ulong.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value);
    }

    public static string ToHex(ulong value) => value.ToString("x16");

    static Dictionary<string, string> ReadOverrides(IEnumerable<string> args)
    {
        var map = new Dictionary<string, string>();
        foreach (var a in args)
        {
            const string p = "--seed-override=";
            if (!a.StartsWith(p)) continue;
            var body = a[p.Length..];
            int colon = body.IndexOf(':');
            if (colon <= 0 || colon >= body.Length - 1) continue;
            map[body[..colon]] = body[(colon + 1)..];
        }
        return map;
    }

    static string Esc(string s) => (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");

    static List<Slot> Builtin() => new()
    {
        new("saiya_schedule", new[] { "plan_road_glade_spring", "plan_monastery_waystation_glade", "plan_rumour_road_desert" }),
        new("festival_weather", new[] { "clear", "rain", "fog" }),
        new("beastmaster_camp_site", new[] { "site_a", "site_b" }),
        new("news_carrier", new[] { "carrier_x", "carrier_y" }),
    };
}
