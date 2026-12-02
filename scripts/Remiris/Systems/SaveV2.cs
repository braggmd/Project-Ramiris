using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Remiris.Core;

namespace Remiris.Systems;

/// <summary>
/// Save format v2 (OPTION, systems thread; spec: save and world-state flag audit v1).
/// The store does not change: a save is still <see cref="SaveData"/> with its flat flag list, and values still ride as
/// ws.&lt;key&gt;=&lt;value&gt;. v2 adds three things:
/// 1. A version flag, save.v=&lt;n&gt;, inside the flag list, so no new save field is needed (absent = 1).
/// 2. A rename map, read from data/story/flags.json, applied on load to saves older than each rename. Old saves keep working.
/// 3. The flag registry (<see cref="FlagRegistry"/>) and a data check that every flag named in data/ is registered.
/// Two calls for the game: <see cref="BeforeWrite"/> just before any save is captured, <see cref="AfterRead"/> on a
/// save just read, before its flags are loaded (Continue and Load).
/// </summary>
public static class SaveV2
{
    public const int Current = 2;
    public const string VersionFlag = "save.v";

    /// <summary>What the last <see cref="AfterRead"/> did, for the debug overlay and tests.</summary>
    public static string LastReport { get; private set; } = "";

    /// <summary>Call right before a save is captured (Campaign.Autosave, and the manual and checkpoint saves). Stamps the
    /// version flag into the live flags so every save carries it.</summary>
    public static void BeforeWrite()
    {
        string want = VersionFlag + "=" + Current;
        if (StoryFlags.Has(want)) return;
        StoryFlags.ClearPrefix(VersionFlag + "=");
        StoryFlags.Set(want);
    }

    /// <summary>Call on a save just read (Continue, Load), before StoryFlags.Load(save.Flags). Lifts it to v2 in place:
    /// applies the renames newer than its version, removes duplicates, and stamps save.v=2. Returns a short report.</summary>
    public static string AfterRead(SaveData s)
    {
        if (s == null) return LastReport = "no save";
        s.Flags = Migrate(s.Flags, out int from, out int renamed);
        int unknown = s.Flags.Count(f => !FlagRegistry.IsKnown(f));
        return LastReport = $"save v{from} -> v{Current}: {renamed} renamed, {unknown} unregistered of {s.Flags.Count}";
    }

    /// <summary>The migration itself, on a plain flag list (tests call this).</summary>
    public static List<string> Migrate(IEnumerable<string> flags, out int fromVersion, out int renamed)
    {
        var list = (flags ?? Enumerable.Empty<string>()).ToList();
        int from = VersionOf(list);
        fromVersion = from;
        renamed = 0;
        var renames = FlagRegistry.Renames;
        var outSet = new List<string>(list.Count);
        var seen = new HashSet<string>();
        foreach (var raw in list)
        {
            if (raw.StartsWith(VersionFlag + "=")) continue;
            string f = raw;
            // Renames apply to plain flags and to the key part of a ws. value; several renames can chain.
            for (int guard = 0; guard < 8; guard++)
            {
                string key = f, tail = "";
                int eq = f.IndexOf('=');
                if (eq > 0) { key = f[..eq]; tail = f[eq..]; }
                var r = renames.FirstOrDefault(x => x.From == key && x.Since > from);
                if (r.From == null) break;
                f = r.To + tail;
                renamed++;
            }
            if (seen.Add(f)) outSet.Add(f);
        }
        outSet.Add(VersionFlag + "=" + Current);
        return outSet;
    }

    public static int VersionOf(IEnumerable<string> flags)
    {
        foreach (var f in flags ?? Enumerable.Empty<string>())
            if (f.StartsWith(VersionFlag + "=") && int.TryParse(f[(VersionFlag.Length + 1)..], out int v)) return v;
        return 1;
    }

    /// <summary>Checks the migration on a made-up v1 save. Empty when all good. Part of --validate-data.</summary>
    public static List<string> SelfTest()
    {
        var errs = new List<string>();
        var r = FlagRegistry.Renames.FirstOrDefault();
        if (r.From == null) return errs;
        var v1 = new List<string> { r.From, "ws.days=3", "fest.brin", r.From };
        var v2 = Migrate(v1, out int from, out int n);
        if (from != 1) errs.Add($"save v2 self-test: a save with no {VersionFlag} should read as v1, read v{from}");
        if (!v2.Contains(r.To) || v2.Contains(r.From)) errs.Add($"save v2 self-test: rename {r.From} -> {r.To} did not apply");
        if (v2.Count(x => x == r.To) != 1) errs.Add("save v2 self-test: duplicate flags after migration");
        if (!v2.Contains("ws.days=3") || !v2.Contains("fest.brin")) errs.Add("save v2 self-test: other flags lost");
        if (VersionOf(v2) != Current) errs.Add("save v2 self-test: version flag missing after migration");
        var again = Migrate(v2, out int from2, out int n2);
        if (from2 != Current || n2 != 0 || again.Count != v2.Count) errs.Add("save v2 self-test: migrating a v2 save changed it");
        return errs;
    }
}

/// <summary>
/// The one flag registry: data/story/flags.json (built by the systems thread's gen_flags.py from the quest files, the
/// game code and the systems data). A flag is known if it is listed, or if it starts with a listed prefix.
/// </summary>
public static class FlagRegistry
{
    public const string Path = "res://data/story/flags.json";
    public readonly record struct Rename(string From, string To, int Since);
    public sealed class Entry { public string Name, Type = "flag"; public string[] Values; public string Default; }

    static Dictionary<string, Entry> _flags;
    static List<(string Prefix, string Type, string[] Values)> _prefixes;
    static List<Rename> _renames;
    static readonly List<string> _loadErrors = new();

    public static IReadOnlyList<Rename> Renames { get { Ensure(); return _renames; } }
    public static int Count { get { Ensure(); return _flags.Count; } }
    public static int PrefixCount { get { Ensure(); return _prefixes.Count; } }

    public static void Reload() { _flags = null; Ensure(); }

    static void Ensure()
    {
        if (_flags != null) return;
        _flags = new(); _prefixes = new(); _renames = new(); _loadErrors.Clear();
        var text = FileAccess.FileExists(Path) ? FileAccess.GetFileAsString(Path) : "";
        var v = string.IsNullOrEmpty(text) ? default : Json.ParseString(text);
        if (v.VariantType != Variant.Type.Dictionary) { _loadErrors.Add($"{Path}: missing or not JSON"); return; }
        var d = v.AsGodotDictionary();
        if (d.ContainsKey("flags"))
            foreach (var row in d["flags"].AsGodotArray())
            {
                var o = row.AsGodotDictionary();
                var e = new Entry { Name = Str(o, "name"), Type = Str(o, "type", "flag") };
                if (o.ContainsKey("values")) e.Values = o["values"].AsGodotArray().Select(x => x.AsString()).ToArray();
                if (o.ContainsKey("default") && o["default"].VariantType != Variant.Type.Nil) e.Default = o["default"].AsString();
                if (string.IsNullOrEmpty(e.Name)) { _loadErrors.Add($"{Path}: a flag row has no name"); continue; }
                if (!_flags.TryAdd(e.Name, e)) _loadErrors.Add($"{Path}: {e.Name} is listed twice");
            }
        if (d.ContainsKey("prefixes"))
            foreach (var row in d["prefixes"].AsGodotArray())
            {
                var o = row.AsGodotDictionary();
                string[] vals = o.ContainsKey("values") ? o["values"].AsGodotArray().Select(x => x.AsString()).ToArray() : null;
                _prefixes.Add((Str(o, "prefix"), Str(o, "type", "flag"), vals));
            }
        if (d.ContainsKey("renames"))
            foreach (var row in d["renames"].AsGodotArray())
            {
                var o = row.AsGodotDictionary();
                _renames.Add(new Rename(Str(o, "from"), Str(o, "to"), o.ContainsKey("since") ? o["since"].AsInt32() : SaveV2.Current));
            }
    }

    static string Str(Godot.Collections.Dictionary o, string k, string def = "") => o.ContainsKey(k) ? o[k].AsString() : def;

    /// <summary>The key a flag is registered under: the part before '=' for a ws. value, else the flag itself.</summary>
    public static string KeyOf(string flag) { int eq = flag.IndexOf('='); return eq > 0 ? flag[..eq] : flag; }

    public static bool IsKnown(string flag)
    {
        Ensure();
        if (string.IsNullOrEmpty(flag)) return false;
        string key = KeyOf(flag);
        if (_flags.ContainsKey(key)) return true;
        foreach (var p in _prefixes) if (key.StartsWith(p.Prefix)) return true;
        return false;
    }

    public static Entry Get(string key) { Ensure(); return _flags.TryGetValue(key, out var e) ? e : null; }

    /// <summary>The registered default for a ws. value (key with or without the ws. prefix), or the fallback.</summary>
    public static string Default(string key, string fallback = "")
    {
        var e = Get(key.StartsWith("ws.") ? key : "ws." + key);
        return e?.Default ?? fallback;
    }

    /// <summary>Is this a legal value for a registered enum? Unregistered or free values are always legal.</summary>
    public static bool ValueAllowed(string key, string value)
    {
        Ensure();
        string k = key.StartsWith("ws.") ? key : "ws." + key;
        var e = Get(k);
        if (e?.Values != null) return e.Values.Contains(value);
        foreach (var p in _prefixes)
            if (p.Type == "value" && p.Values != null && k.StartsWith(p.Prefix) && LooksEnumKey(k, p.Prefix)) return p.Values.Contains(value);
        return true;
    }

    // ws.district.<id>.state has an enum; ws.district.<id>.something_else may not. Only the documented leaf is checked.
    static bool LooksEnumKey(string key, string prefix) => prefix switch
    {
        "ws.district." => key.EndsWith(".state"),
        _ => true,
    };

    static readonly Regex FlagLike = new(@"^(quest|home|labyrinth|companion|campaign|ws|rf|gate|skill|record|promise|household|fest|keeper)\.[a-z0-9_.=]+$", RegexOptions.Compiled);

    /// <summary>For DevTools.ValidateData (one line there): the registry is well formed, renames point at registered
    /// flags, enum defaults are legal, the save migration passes its self-test, and every flag named in a data/ JSON file
    /// is registered.</summary>
    public static List<string> ValidateData()
    {
        Reload();
        var errs = new List<string>(_loadErrors);
        if (_flags.Count == 0) { errs.Add($"{Path}: no flags"); return errs; }
        foreach (var r in _renames)
        {
            if (string.IsNullOrEmpty(r.From) || string.IsNullOrEmpty(r.To)) errs.Add($"{Path}: a rename row is missing from or to");
            else if (!IsKnown(r.To)) errs.Add($"{Path}: rename {r.From} -> {r.To}, but {r.To} is not registered");
            if (_flags.ContainsKey(r.From)) errs.Add($"{Path}: {r.From} is renamed away but still listed");
        }
        foreach (var e in _flags.Values)
            if (e.Values != null && e.Default != null && !e.Values.Contains(e.Default)) errs.Add($"{Path}: {e.Name} default '{e.Default}' is not one of its values");
        errs.AddRange(SaveV2.SelfTest());
        var unknown = new SortedSet<string>();
        foreach (var file in DataFiles("res://data"))
        {
            if (file.EndsWith("/story/flags.json")) continue;
            var v = ParseLenient(FileAccess.GetFileAsString(file));
            if (v.VariantType == Variant.Type.Nil) { errs.Add($"{file}: not JSON"); continue; }
            Walk(v, s => { if (FlagLike.IsMatch(s) && !IsKnown(s)) unknown.Add($"{file}: {s}"); });
        }
        foreach (var u in unknown.Take(40)) errs.Add("unregistered flag " + u);
        if (unknown.Count > 40) errs.Add($"... and {unknown.Count - 40} more unregistered flags");
        return errs;
    }

    /// <summary>JSON that may carry whole-line // comments, as the dialogue files do. Never prints engine errors.</summary>
    public static Variant ParseLenient(string text)
    {
        if (string.IsNullOrEmpty(text)) return default;
        var lines = text.Split('\n').Where(l => !l.TrimStart().StartsWith("//"));
        var j = new Json();
        return j.Parse(string.Join("\n", lines)) == Error.Ok ? j.Data : default;
    }

    static IEnumerable<string> DataFiles(string dir)
    {
        using var d = DirAccess.Open(dir);
        if (d == null) yield break;
        foreach (var f in d.GetFiles()) if (f.EndsWith(".json")) yield return dir + "/" + f;
        foreach (var sub in d.GetDirectories()) foreach (var f in DataFiles(dir + "/" + sub)) yield return f;
    }

    static void Walk(Variant v, Action<string> onString)
    {
        switch (v.VariantType)
        {
            case Variant.Type.String: onString(v.AsString()); break;
            case Variant.Type.Array: foreach (var x in v.AsGodotArray()) Walk(x, onString); break;
            case Variant.Type.Dictionary:
                foreach (var kv in v.AsGodotDictionary()) { if (kv.Key.VariantType == Variant.Type.String) onString(kv.Key.AsString()); Walk(kv.Value, onString); }
                break;
        }
    }
}
