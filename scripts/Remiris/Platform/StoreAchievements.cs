using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Remiris.Core;

namespace Remiris.Platform;

/// <summary>
/// The achievements (98 from the story list plus the 12/04 run-record, Proving and NG+ feats; data/platform/achievements.json, built by tools/gen_achievements.py from the story thread's list) and their
/// rules. A rule is {"any": [...]} or {"all": [...]} of terms, or {"achievements": [...]} (other unlocks; the store keeps
/// those across New Game+). A term is a flag, a flag with one "*" standing for one id part ("labyrinth.*.trial"),
/// "talk:&lt;id&gt;" (a talk that ended), or a nested rule. Value flags match as "key=value". No rule names a virtue or the
/// Heart (the story's "no meter leaks" rule).
/// </summary>
public static class StoreAchievements
{
    public const string FilePath = "res://data/platform/achievements.json";

    public sealed class Rule
    {
        public string Kind = "any";              // any | all | achievements
        public readonly List<string> Terms = new();
        public readonly List<Rule> Nested = new();
        public IEnumerable<string> AllTerms => Terms.Concat(Nested.SelectMany(n => n.AllTerms));
    }

    public sealed class Def
    {
        public string Id, Api, Group, Name, Desc, When;
        public bool Hidden, BothSeats;
        public Rule Rule;
        public string[] Progress = Array.Empty<string>();
    }

    static List<Def> _defs;
    public static IReadOnlyList<Def> All { get { Ensure(); return _defs; } }
    public static Def Get(string id) => All.FirstOrDefault(d => d.Id == id);
    public static void Reload() { _defs = null; Ensure(); }

    static void Ensure()
    {
        if (_defs != null) return;
        _defs = new();
        if (!Godot.FileAccess.FileExists(FilePath)) return;
        using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(FilePath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        foreach (var a in doc.RootElement.GetProperty("achievements").EnumerateArray())
        {
            var d = new Def
            {
                Id = Str(a, "id"), Api = Str(a, "api"), Group = Str(a, "group"), Name = Str(a, "name"), Desc = Str(a, "desc"), When = Str(a, "when"),
                Hidden = a.TryGetProperty("hidden", out var h) && h.ValueKind == JsonValueKind.True,
                BothSeats = a.TryGetProperty("bothSeats", out var b) && b.ValueKind == JsonValueKind.True,
                Rule = a.TryGetProperty("rule", out var r) ? ParseRule(r) : new Rule(),
            };
            if (a.TryGetProperty("progress", out var p) && p.ValueKind == JsonValueKind.Array) d.Progress = p.EnumerateArray().Select(x => x.GetString() ?? "").ToArray();
            _defs.Add(d);
        }
    }

    static string Str(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    public static Rule ParseRule(JsonElement e)
    {
        var r = new Rule();
        foreach (var kind in new[] { "any", "all", "achievements" })
        {
            if (!e.TryGetProperty(kind, out var list) || list.ValueKind != JsonValueKind.Array) continue;
            r.Kind = kind;
            foreach (var t in list.EnumerateArray())
                if (t.ValueKind == JsonValueKind.String) r.Terms.Add(t.GetString() ?? "");
                else if (t.ValueKind == JsonValueKind.Object) r.Nested.Add(ParseRule(t));
            break;
        }
        return r;
    }

    /// <summary>What a rule can see: flags, talks that ended, and other unlocks.</summary>
    public sealed class Facts
    {
        public Func<string, bool> Has = StoryFlags.Has;
        public Func<IEnumerable<string>> Flags = () => StoryFlags.All;
        public Func<string, bool> TalkEnded = _ => false;
        public Func<string, bool> Unlocked = _ => false;
    }

    /// <summary>"labyrinth.*.trial" matches "labyrinth.volt.trial" (one id part, no dots). "emb.*.depth=brim" matches the value too.</summary>
    public static bool Matches(string pattern, string flag)
    {
        int star = pattern.IndexOf('*');
        if (star < 0) return pattern == flag;
        string pre = pattern[..star], post = pattern[(star + 1)..];
        if (flag.Length < pre.Length + post.Length + 1 || !flag.StartsWith(pre, StringComparison.Ordinal) || !flag.EndsWith(post, StringComparison.Ordinal)) return false;
        string mid = flag.Substring(pre.Length, flag.Length - pre.Length - post.Length);
        return mid.Length > 0 && mid.IndexOf('.') < 0 && mid.IndexOf('=') < 0;
    }

    public static bool TermHolds(string term, Facts f)
    {
        if (term.StartsWith("talk:", StringComparison.Ordinal)) return f.TalkEnded(term[5..]);
        if (term.IndexOf('*') < 0) return f.Has(term);
        foreach (var flag in f.Flags()) if (Matches(term, flag)) return true;
        return false;
    }

    public static bool Holds(Rule r, Facts f)
    {
        if (r == null) return false;
        switch (r.Kind)
        {
            case "achievements":
                return r.Terms.Count > 0 && r.Terms.All(id => { var d = Get(id); return d != null && f.Unlocked(d.Api); });
            case "all":
                return (r.Terms.Count + r.Nested.Count) > 0 && r.Terms.All(t => TermHolds(t, f)) && r.Nested.All(n => Holds(n, f));
            default:
                return r.Terms.Any(t => TermHolds(t, f)) || r.Nested.Any(n => Holds(n, f));
        }
    }

    /// <summary>How many of the progress list hold (flags or, for en_all, unlocks).</summary>
    public static int ProgressOf(Def d, Facts f) => d.Rule.Kind == "achievements"
        ? d.Progress.Count(id => { var x = Get(id); return x != null && f.Unlocked(x.Api); })
        : d.Progress.Count(t => TermHolds(t, f));

    /// <summary>Could setting this flag change the rule? (cheap filter before <see cref="Holds"/>).</summary>
    public static bool Touches(Def d, string flag) => d.Rule.AllTerms.Any(t => !t.StartsWith("talk:") && Matches(t, flag)) || d.Rule.Kind == "achievements";

    /// <summary>What an in-game list shows for a row: a hidden one reads "Hidden" until it is earned, as on Steam
    /// (spoiler audit 12/03).</summary>
    public static (string name, string desc) Shown(Def d, bool unlocked)
        => d.Hidden && !unlocked ? ("Hidden", "Keep playing to find this one.") : (d.Name, d.Desc);

    public static List<string> Validate()
    {
        var errs = new List<string>();
        Reload();
        if (!Godot.FileAccess.FileExists(FilePath)) return errs;
        if (All.Count < 98) errs.Add($"store achievements: {All.Count} rows, the story's list alone has 98");   // 12/04: + the run-record, Proving and NG+ feats
        foreach (var g in All.GroupBy(d => d.Id).Where(g => g.Count() > 1)) errs.Add("store achievements: id twice: " + g.Key);
        foreach (var g in All.GroupBy(d => d.Api).Where(g => g.Count() > 1)) errs.Add("store achievements: Steam API name twice: " + g.Key);
        foreach (var d in All)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(d.Api, "^ACH_[A-Z0-9_]{1,120}$")) errs.Add($"store achievements: {d.Id}: bad Steam API name '{d.Api}'");
            if (d.Name.Length == 0 || d.Desc.Length == 0) errs.Add($"store achievements: {d.Id}: needs a name and a description");
            if (d.Name.Length > 128 || d.Desc.Length > 255) errs.Add($"store achievements: {d.Id}: name or description too long for Steam");
            var terms = d.Rule.AllTerms.ToList();
            if (terms.Count == 0) errs.Add($"store achievements: {d.Id}: no rule");
            foreach (var t in terms)
            {
                string low = t.ToLowerInvariant();
                if (low.Contains("virtue") || low.Contains("heart.")) errs.Add($"store achievements: {d.Id}: rule reads a meter ({t}); achievements reward deeds only");
                if (d.Rule.Kind == "achievements") { if (Get(t) == null) errs.Add($"store achievements: {d.Id}: names unknown achievement {t}"); continue; }
                if (t.StartsWith("talk:") || t.IndexOf('*') >= 0) continue;
                if (!Remiris.Systems.FlagRegistry.IsKnown(t)) Godot.GD.PushWarning($"[store achievements] {d.Id}: flag not in the registry yet: {t}");
            }
        }
        // rule checks on a throwaway fact set
        var flags = new HashSet<string> { "labyrinth.volt.trial", "emb.pyre.depth=brim", "campaign.priest.spared.reader" };
        var unlocked = new HashSet<string>();
        var f = new Facts { Has = flags.Contains, Flags = () => flags, Unlocked = unlocked.Contains, TalkEnded = t => t == "ng_wake" };
        bool Ok(string id) { var d = Get(id); return d != null && Holds(d.Rule, f); }
        if (!Matches("labyrinth.*.trial", "labyrinth.volt.trial") || Matches("labyrinth.*.trial", "labyrinth.volt.x.trial") || Matches("labyrinth.*.trial", "labyrinth..trial"))
            errs.Add("store achievements: wildcard match is wrong");
        if (Get("lb_trial_first") != null && !Ok("lb_trial_first")) errs.Add("store achievements: lb_trial_first should hold after one Trial");
        if (Get("lb_trial_all") != null && Ok("lb_trial_all")) errs.Add("store achievements: lb_trial_all should not hold after one Trial");
        if (Get("pw_brim") != null && !Ok("pw_brim")) errs.Add("store achievements: pw_brim should hold on emb.pyre.depth=brim");
        if (Get("cu_spared") != null && !Ok("cu_spared")) errs.Add("store achievements: cu_spared should hold after a spare");
        if (Get("cu_reader") != null && !Ok("cu_reader")) errs.Add("store achievements: cu_reader holds on a kill or a spare");
        if (Get("en_reborn") != null && !Ok("en_reborn")) errs.Add("store achievements: en_reborn should hold when ng_wake ends");
        var all = Get("en_all");
        if (all != null)
        {
            if (Ok("en_all")) errs.Add("store achievements: en_all holds with no endings");
            foreach (var id in all.Rule.Terms) { var x = Get(id); if (x != null) unlocked.Add(x.Api); }
            if (!Ok("en_all")) errs.Add("store achievements: en_all should hold once every ending is unlocked");
            if (ProgressOf(all, f) != all.Progress.Length) errs.Add("store achievements: en_all progress count is wrong");
        }
        return errs;
    }
}
