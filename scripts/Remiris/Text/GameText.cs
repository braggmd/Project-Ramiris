using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Godot;

namespace Remiris.Text;

/// <summary>
/// The one text loader (systems 12/03, DRAFT, localization-ready pass). Every data/text/*.json file is flattened to dotted
/// keys: <c>&lt;file&gt;.&lt;path&gt;</c>, e.g. <c>ui.pause.tabs.journal</c>, <c>items.field_bandage.name</c>, array items
/// by index (<c>barks.guard.0</c>). The meta keys (schemaVersion, status, draft, about, source, rule) are skipped and ui.json's
/// "strings" wrapper is dropped. Lines are registered as a Godot Translation for "en", so <c>Tr(key)</c> works in scenes too.
/// <see cref="T"/> fills {braces}. A translation for another locale is data/text/&lt;locale&gt;/*.json with the same shape;
/// missing keys fall back to English. <c>--pseudo</c> swaps in the pseudo-locale (accents, ~40% longer, [brackets]) to find
/// hard-coded text and overflow.
/// </summary>
public static class GameText
{
    public const string Folder = "res://data/text/";
    static readonly HashSet<string> Meta = new() { "schemaVersion", "status", "draft", "about", "source", "rule", "notes", "note" };
    static Dictionary<string, string> _en, _cur;
    public static string Locale { get; private set; } = "en";
    public static bool Pseudo { get; private set; }
    public static int Count => Lines.Count;
    public static IReadOnlyDictionary<string, string> Lines { get { Ensure(); return _cur; } }
    public static IReadOnlyDictionary<string, string> English { get { Ensure(); return _en; } }
    /// <summary>Keys asked for that do not exist (logged once each; the self-test and the audit read it).</summary>
    public static readonly HashSet<string> Missing = new();

    static void Ensure() { if (_en == null) Load("en", Godot.OS.GetCmdlineUserArgs().Contains("--pseudo")); }

    public static void Load(string locale = "en", bool pseudo = false)
    {
        _en = LoadFolder(Folder);
        var cur = new Dictionary<string, string>(_en);
        if (locale != "en")
            foreach (var (k, v) in LoadFolder(Folder + locale + "/")) cur[k] = v;
        if (pseudo) cur = cur.ToDictionary(p => p.Key, p => PseudoOf(p.Value));
        _cur = cur;
        Locale = locale;
        Pseudo = pseudo;
        Register(pseudo ? "en_XA" : locale, cur);
        if (pseudo) TranslationServer.SetLocale("en_XA");
    }

    static void Register(string locale, Dictionary<string, string> lines)
    {
        var t = new Translation { Locale = locale };
        foreach (var (k, v) in lines) t.AddMessage(k, v);
        TranslationServer.AddTranslation(t);
    }

    public static Dictionary<string, string> LoadFolder(string folder)
    {
        var res = new Dictionary<string, string>();
        using var d = DirAccess.Open(folder);
        if (d == null) return res;
        foreach (var f in d.GetFiles().Where(f => f.EndsWith(".json")).OrderBy(f => f))
        {
            // drafted files open with "// [DRAFT - Claude]" lines, which JSON can't read: drop whole-line comments first (as Pickups.Load does)
            string text = string.Join("\n", Godot.FileAccess.GetFileAsString(folder + f).Split('\n').Where(l => !l.TrimStart().StartsWith("//")));
            var root = Json.ParseString(text);
            if (root.VariantType != Variant.Type.Dictionary) continue;
            string stem = f[..^5];
            foreach (var (k, v) in root.AsGodotDictionary())
            {
                string key = k.AsString();
                if (Meta.Contains(key)) continue;
                // ui.json wraps everything in "strings"; the others name their root after the file (items.items...) — both collapse
                string prefix = key == "strings" || key == stem ? stem : stem + "." + key;
                Flatten(prefix, v, res);
            }
        }
        return res;
    }

    static void Flatten(string prefix, Variant v, Dictionary<string, string> into)
    {
        switch (v.VariantType)
        {
            case Variant.Type.String: into[prefix] = v.AsString(); break;
            case Variant.Type.Dictionary:
                foreach (var (k, c) in v.AsGodotDictionary())
                {
                    string key = k.AsString();
                    if (Meta.Contains(key)) continue;
                    Flatten(prefix + "." + key, c, into);
                }
                break;
            case Variant.Type.Array:
                var a = v.AsGodotArray();
                for (int i = 0; i < a.Count; i++) Flatten(prefix + "." + i, a[i], into);
                break;
        }
    }

    public static bool Has(string key) => Lines.ContainsKey(key);

    /// <summary>The line for <paramref name="key"/> with {name} filled from <paramref name="args"/> (pairs: "name", value, ...).
    /// A missing key returns <paramref name="fallback"/> (or the key itself) and is logged once.</summary>
    public static string T(string key, string fallback = null, params object[] args)
    {
        if (!Lines.TryGetValue(key, out var s))
        {
            if (Missing.Add(key)) GD.PushWarning($"[text] missing key {key}");
            s = fallback ?? key;
            if (Pseudo && fallback != null) s = PseudoOf(s);
        }
        return args.Length == 0 ? s : Fill(s, args);
    }

    static readonly Regex Brace = new(@"\{([A-Za-z_][A-Za-z0-9_]*)\}");

    public static string Fill(string s, params object[] args)
    {
        var map = new Dictionary<string, string>();
        for (int i = 0; i + 1 < args.Length; i += 2) map[args[i]?.ToString() ?? ""] = args[i + 1]?.ToString() ?? "";
        return Brace.Replace(s, m => map.TryGetValue(m.Groups[1].Value, out var r) ? r : m.Value);
    }

    public static IEnumerable<string> BracesIn(string s) => Brace.Matches(s).Select(m => m.Groups[1].Value);

    const string From = "AaBCcDEeGHIiKLNnOoRSsTUuWYyZz";
    const string To = "ÅåßÇçÐÉéĜĤÎîĶĻÑñÖöŘŠšŢÛûŴÝýŽž";

    /// <summary>Deterministic pseudo-locale: accents on letters, {braces} and [bbcode] kept, padded by ~40% with '~', in [brackets]
    /// so a clipped line shows its missing end.</summary>
    public static string PseudoOf(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        var sb = new StringBuilder("[");
        int depth = 0; char close = ' ';
        foreach (char ch in s)
        {
            if (depth == 0 && (ch == '{' || ch == '[')) { depth = 1; close = ch == '{' ? '}' : ']'; sb.Append(ch); continue; }
            if (depth == 1) { sb.Append(ch); if (ch == close) depth = 0; continue; }
            int i = From.IndexOf(ch);
            sb.Append(i >= 0 ? To[i] : ch);
        }
        int pad = (int)Math.Ceiling(s.Length * 0.4);
        sb.Append(' ').Append('~', Math.Max(1, pad - 1)).Append(']');
        return sb.ToString();
    }
}
