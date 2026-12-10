using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>v9 M1 (audit Phase A): one place to ask "what is true in the world". Story flags stay the saved store, so
/// old saves keep working and nothing new enters the save format. This adds three things on top of them:
/// named values ("ws.days=3"), a single Changed event every system can listen to, and Records (below).</summary>
public static class WorldState
{
    public const string ValuePrefix = "ws.";
    /// <summary>Fires for every new flag and every value change: (key, value). A plain flag reports value "1".</summary>
    public static event Action<string, string> Changed;
    public static int Events { get; private set; }
    static bool _hooked;

    /// <summary>Safe to call any number of times. Called by the campaign and the journal before first use.</summary>
    public static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        StoryFlags.FlagSet += f =>
        {
            if (f.StartsWith(ValuePrefix)) return;   // values raise their own event in Set
            Events++; Changed?.Invoke(f, "1");
        };
    }

    public static bool Has(string flag) => StoryFlags.Has(flag);

    // v9 perf pass (12/04): the clock and weather read world-state values many times a frame per foe, and each read sorted
    // every story flag into a new list. Found values are cached per key until the flag set changes (StoryFlags.Version).
    static readonly Dictionary<string, string> _cache = new();
    static int _cacheVersion = -1;

    // v10 soak (12/04): a cache miss used to sort every flag (StoryFlags.All) and the cache emptied on every flag change, so
    // QuestLog.Refresh (a State() per quest after each change) went quadratic late in the game: the campaign bot froze for
    // 3-14 s at Cassius, the Dawnlight own-step and the regions. Now one unsorted pass per flag change indexes every value.
    static readonly Dictionary<string, string> _index = new();

    public static string Get(string key, string fallback = "")
    {
        if (_cacheVersion != StoryFlags.Version) { _cache.Clear(); _index.Clear(); _cacheVersion = StoryFlags.Version; Index(); }
        if (key == null) return fallback;
        if (_cache.TryGetValue(key, out var hit)) return hit ?? fallback;
        string v = key.Contains('=') ? Scan(key) : _index.TryGetValue(key, out var found) ? found : null;
        _cache[key] = v;
        return v ?? fallback;
    }

    /// <summary>Every "ws.key=value" flag by key. Two flags for one key (Set clears the old one, so only hand-made saves) keep
    /// the value that sorts first, as the old sorted scan did.</summary>
    static void Index()
    {
        foreach (var f in StoryFlags.Unsorted)
        {
            if (!f.StartsWith(ValuePrefix, StringComparison.Ordinal)) continue;
            int eq = f.IndexOf('=', ValuePrefix.Length);
            if (eq < 0) continue;
            string k = f[ValuePrefix.Length..eq], v = f[(eq + 1)..];
            if (!_index.TryGetValue(k, out var had) || string.CompareOrdinal(v, had) < 0) _index[k] = v;
        }
    }

    static string Scan(string key)
    {
        string head = ValuePrefix + key + "=";
        foreach (var f in StoryFlags.All) if (f.StartsWith(head)) return f[head.Length..];
        return null;
    }

    public static int GetInt(string key, int fallback = 0)
        => int.TryParse(Get(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : fallback;

    public static void Set(string key, string value)
    {
        Hook();
        if (Get(key, null) == value) return;
        StoryFlags.ClearPrefix(ValuePrefix + key + "=");
        StoryFlags.Set(ValuePrefix + key + "=" + value);
        Events++; Changed?.Invoke(key, value);
    }

    public static void Set(string key, int value) => Set(key, value.ToString(CultureInfo.InvariantCulture));
    public static int Add(string key, int by = 1) { int v = GetInt(key) + by; Set(key, v); return v; }
}

/// <summary>What the player did to people, read back out of the world state. Each line of <see cref="Rules"/> turns a
/// flag the game already sets into one record, so every spare and kill is covered without touching the code that
/// sets it. Promises are new: Promise / Keep / Break.</summary>
public static class Records
{
    public enum Kind { Spared, Killed, LetGo, Promised, Kept, Broke, Lost, Returned }
    public readonly record struct Entry(Kind Kind, string Who, string Where, string Flag);

    public const string PromisePrefix = "promise.";

    static string PriestName(string id) => StoryDraft.Priests.FirstOrDefault(p => p.Id == id).Name ?? id;

    /// <summary>(flag prefix, kind, who, where). An empty "who" means the rest of the flag is a priest id.</summary>
    public static readonly (string Prefix, Kind Kind, string Who, string Where)[] Rules =
    {
        (FestivalMercy.Ledger, Kind.Spared, "the Cult runner", "the Festival"),
        (FestivalMercy.FlagDenied, Kind.Killed, "the Cult runner", "the Festival"),
        (Campaign.FlagPriestSpared, Kind.LetGo, "", "the hunts"),
        (Campaign.FlagPriestDead, Kind.Killed, "", "the hunts"),
        ("campaign.merrick.down", Kind.Killed, "Wade Merrick", "the citadel gate"),
        (Companion.FlagDead, Kind.Lost, Companion.DisplayName, ""),
        ("companion." + Companion.Id + ".returned", Kind.Returned, Companion.DisplayName, ""),
    };

    public static IEnumerable<Entry> All
    {
        get
        {
            var flags = StoryFlags.All;
            foreach (var r in Rules)
                foreach (var f in flags.Where(f => f.StartsWith(r.Prefix)))
                {
                    string who = r.Who.Length > 0 ? r.Who : PriestName(f[r.Prefix.Length..]);
                    // a priest who got away and was later brought down reads as killed only
                    if (r.Kind == Kind.LetGo && StoryFlags.Has(Campaign.FlagPriestDead + f[r.Prefix.Length..])) continue;
                    yield return new Entry(r.Kind, who, r.Where, f);
                }
            foreach (var f in flags.Where(f => f.StartsWith(PromisePrefix) && f.EndsWith(".made")))
            {
                string id = f[PromisePrefix.Length..^".made".Length];
                var k = StoryFlags.Has(PromisePrefix + id + ".kept") ? Kind.Kept : StoryFlags.Has(PromisePrefix + id + ".broken") ? Kind.Broke : Kind.Promised;
                yield return new Entry(k, WorldState.Get("promise." + id, id), "", f);
            }
        }
    }

    public static int Count(Kind k) => All.Count(e => e.Kind == k);

    /// <summary>A promise the player made. <paramref name="text"/> is what the journal shows ("walk Pell home").</summary>
    public static void Promise(string id, string text)
    {
        WorldState.Set("promise." + id, text);
        StoryFlags.Set(PromisePrefix + id + ".made");
    }
    public static void Keep(string id) { if (StoryFlags.Has(PromisePrefix + id + ".made") && !StoryFlags.Has(PromisePrefix + id + ".broken")) StoryFlags.Set(PromisePrefix + id + ".kept"); }
    public static void Break(string id) { if (StoryFlags.Has(PromisePrefix + id + ".made") && !StoryFlags.Has(PromisePrefix + id + ".kept")) StoryFlags.Set(PromisePrefix + id + ".broken"); }

    public static string Line(Entry e) => e.Kind switch
    {
        Kind.Spared => $"Spared {e.Who} at {e.Where}",
        Kind.Killed => $"Killed {e.Who} at {e.Where}",
        Kind.LetGo => $"Let {e.Who} go",
        Kind.Lost => $"Lost {e.Who}, with no oath to hold her",
        Kind.Returned => $"Brought {e.Who} back",
        Kind.Promised => $"Promised: {e.Who}",
        Kind.Kept => $"Kept a promise: {e.Who}",
        _ => $"Broke a promise: {e.Who}",
    };
}

/// <summary>Flags left by the old plaza Festival run's public spare of the cult runner (cut in the v10 recenter; the
/// Festival course has its own spare, fest.spare.&lt;choice&gt;). Older saves can still carry them, so Lockdown Day 1's
/// door talk and the records keep reading them.</summary>
public static class FestivalMercy
{
    public const string FlagPublic = "fest.mercy.public";
    public const string FlagDenied = "fest.mercy.denied";
    public const string Ledger = "record.spared.cult_runner";
}
