using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Remiris.AI;

/// <summary>PROPOSED Luna dialogue v3. Line ids are FSP_&lt;V&gt;_&lt;ROLE&gt;. Lines never write flags.</summary>
public static class PublicSpareLines
{
    public const string Path = "res://data/festival/public_spare.json";
    public const string IgnoreId = "FSP_ANY_IGNORE_MUTTER";
    /// <summary>Dev default. Oriid has not picked a variant.</summary>
    public static string Current { get; private set; } = "A";
    public static bool DevVariants = OS.IsDebugBuild();
    static readonly Dictionary<string, string> _lines = new();
    static bool _loaded;

    public static string Id(string variant, string role) => $"FSP_{variant}_{role}";
    public static string Text(string id) { Ensure(); return _lines.TryGetValue(id, out var t) ? t : ""; }

    public static bool TrySet(string id)
    {
        Ensure();
        if (string.IsNullOrWhiteSpace(id)) id = "A";
        if (id is not ("A" or "B" or "C1" or "C2" or "C3")) return false;
        if (id.StartsWith("C") && !DevVariants) return false;
        if (!_lines.ContainsKey(Id(id, "RUNNER_DOWN"))) return false;
        Current = id;
        return true;
    }

    public static void Reset()
    {
        Current = "A";
        DevVariants = OS.IsDebugBuild();
        _loaded = false;
        _lines.Clear();
    }

    public static void ReadArgs()
    {
        foreach (var a in OS.GetCmdlineUserArgs())
        {
            const string key = "--spare-variant=";
            if (!a.StartsWith(key)) continue;
            var id = a.Substring(key.Length);
            if (id.StartsWith("C")) DevVariants = true;
            TrySet(id);
        }
    }

    static void Ensure()
    {
        if (_loaded) return;
        _loaded = true;
        if (!FileAccess.FileExists(Path)) return;
        using var f = FileAccess.Open(Path, FileAccess.ModeFlags.Read);
        var text = f?.GetAsText() ?? "";
        if (text.Length == 0) return;
        using var doc = JsonDocument.Parse(text);
        if (!doc.RootElement.TryGetProperty("lines", out var lines)) return;
        foreach (var pair in lines.EnumerateObject())
            _lines[pair.Name] = pair.Value.GetString() ?? "";
    }
}
