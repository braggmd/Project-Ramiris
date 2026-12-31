using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>v9 quests (quest structure thread 12/04): the fights quests lead into. One file per encounter in
/// data/encounters/enc_*.json, built from the story thread's fight passes (vault Claude/story/*fight_pass*; generator
/// gen_encounters.py in vault Claude/code/quests). A quest step waits on <c>fight:enc_2_10</c>, which holds once the
/// encounter has ended in a win, or once a Warden captain spared the player (a spare ends the fight, it is not a loss).
/// The stage code (combat thread) reads <see cref="Plan"/> to spawn the waves and calls <see cref="Report"/> at the end.
/// State is plain flags: encounter.&lt;id&gt;.won / .lost / .spared, plus ws.encounter.&lt;id&gt;.tries.</summary>
public static class Encounters
{
    public const string Folder = "res://data/encounters/";
    public static readonly string[] WinRules = { "all_down", "boss_down", "survive", "protect", "spar", "reach" };
    public static readonly string[] Outcomes = { "won", "lost", "spared" };
    /// <summary>Foe kinds the fight passes use that are not in EnemyDefs yet (the combat thread builds them). A kind in
    /// neither list is an error. beast_* and wl_* name the animal rigs in art/models/anim.</summary>
    public static readonly string[] PlannedKinds = { "herald", "paviser", "thrall_hulk_claw", "thrall_hulk_shield", "cult_adept", "raider", "sparring_partner", "retainer" };

    /// <summary>Ward: re-forms of an adapting ward NG+ puts on this foe (0 = none; Systems/NgPlus).</summary>
    public sealed record Foe(string Kind, int Count, bool Boss, string ChainedTo, string Note, int Ward = 0)
    {
        /// <summary>12/04: the fixed ward this foe wears ("ward": a power, internal or shown name; "" = none). The stage
        /// attaches it (<see cref="Remiris.Systems.BountyStage"/>; labyrinth Provings use it to teach a power in a fight).</summary>
        public string WardPower { get; init; } = "";
        /// <summary>12/30: the power this foe casts at the player ("casts": a power; "" = none; AI/EnemyCaster).</summary>
        public string CastPower { get; init; } = "";
        /// <summary>12/30: an animal with business of its own ("own": true). It keeps its temper, is not told where the player is,
        /// and the fight can be won with it still standing. <see cref="At"/> = where it is, metres [x, z] from the fight's middle.</summary>
        public bool Own { get; init; }
        public Godot.Vector2? At { get; init; }
    }
    public sealed record Wave(List<Foe> Foes, string When, string Note);
    public sealed record Variant(string If, List<Wave> Waves, string Protect, bool? Crowd, string Note);
    public sealed class Def
    {
        public string Id = "", Title = "", Act = "", Scene = "", Quest = "", Win = "", Teaches = "", EndsOn = "", Protect = "", Companion = "", Priest = "";
        /// <summary>The journal line for the fight step, and where it sits in its quest ("before" the last talk, or "after" it).</summary>
        public string Goal = "", Order = "before";
        /// <summary>Flags the fight sets when it ends won or spared (12/04: the vaults set vault.&lt;id&gt;.cleared).</summary>
        public string[] Sets = System.Array.Empty<string>();
        public string CaptainWarden = "", CaptainRole = "", CaptainIf = "";
        /// <summary>12/16 (audit job 17): a duel captain beaten here is bested, not killed, and walks off (captain "bested": true).</summary>
        public bool CaptainBested;
        public bool Crowd, Counter, Repeat, Powers = true;
        public int Moment;
        public readonly List<Wave> Waves = new();
        public readonly List<Variant> Variants = new();
        public int FoeCount(IEnumerable<Wave> waves) => waves.Sum(w => w.Foes.Sum(f => f.Count));
    }

    public static readonly Dictionary<string, Def> All = new();
    public static bool Loaded { get; private set; }
    /// <summary>(encounter id, outcome) whenever <see cref="Report"/> records an end.</summary>
    public static event Action<string, string> Ended;

    static readonly JsonDocumentOptions Opts = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    static string Str(JsonElement r, string k) => r.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
    static bool Bool(JsonElement r, string k, bool fallback = false) => r.TryGetProperty(k, out var v) ? v.ValueKind == JsonValueKind.True || (v.ValueKind != JsonValueKind.False && fallback) : fallback;

    public static IEnumerable<string> Ids()
    {
        using var d = DirAccess.Open(Folder);
        if (d == null) yield break;
        foreach (var f in d.GetFiles().OrderBy(x => x)) if (f.StartsWith("enc_") && f.EndsWith(".json")) yield return f[..^5];
    }

    public static bool KnownKind(string kind) =>
        Remiris.AI.EnemyDefs.Table.ContainsKey(kind) || PlannedKinds.Contains(kind) || kind.StartsWith("beast_") || kind.StartsWith("wl_");

    static Godot.Vector2? Spot(JsonElement f)
        => f.TryGetProperty("at", out var a) && a.ValueKind == JsonValueKind.Array && a.GetArrayLength() == 2 ? new Godot.Vector2(a[0].GetSingle(), a[1].GetSingle()) : null;

    static List<Wave> ReadWaves(JsonElement r, string where, List<string> errors)
    {
        var list = new List<Wave>();
        if (!r.TryGetProperty("waves", out var ws) || ws.ValueKind != JsonValueKind.Array) return list;
        int i = 0;
        foreach (var w in ws.EnumerateArray())
        {
            i++;
            var foes = new List<Foe>();
            if (w.TryGetProperty("foes", out var fs) && fs.ValueKind == JsonValueKind.Array)
                foreach (var f in fs.EnumerateArray())
                {
                    int n = f.TryGetProperty("count", out var c) && c.ValueKind == JsonValueKind.Number ? c.GetInt32() : 1;
                    var foe = new Foe(Str(f, "kind"), n, Bool(f, "boss"), Str(f, "chained_to"), Str(f, "note")) { WardPower = Str(f, "ward"), CastPower = Str(f, "casts"), Own = Bool(f, "own"), At = Spot(f) };
                    if (foe.CastPower.Length > 0 && !Remiris.Shared.Elements.TryParse(foe.CastPower, out _)) errors.Add($"{where} wave {i}: casts \"{foe.CastPower}\" is not a power");
                    if (foe.WardPower.Length > 0 && !Remiris.Shared.Elements.TryParse(foe.WardPower, out _)) errors.Add($"{where} wave {i}: ward \"{foe.WardPower}\" is not a power");
                    if (!KnownKind(foe.Kind)) errors.Add($"{where} wave {i}: foe kind \"{foe.Kind}\" is not in EnemyDefs or the planned list");
                    if (n < 1 || n > 40) errors.Add($"{where} wave {i}: count {n} is out of 1 to 40");
                    foes.Add(foe);
                }
            if (foes.Count == 0) errors.Add($"{where} wave {i}: needs \"foes\"");
            string when = Str(w, "when");
            if (when.Length > 0 && (when.Contains(':') || when.StartsWith("ws.") || when.StartsWith("!")) && QuestCheck.Problem(when) is string why)
                errors.Add($"{where} wave {i}: when \"{when}\": {why}");
            list.Add(new Wave(foes, when, Str(w, "note")));
        }
        return list;
    }

    public static Def Parse(string id, string json, List<string> errors)
    {
        var d = new Def();
        try
        {
            using var doc = JsonDocument.Parse(json, Opts);
            var r = doc.RootElement;
            d.Id = Str(r, "id"); d.Title = Str(r, "title"); d.Act = Str(r, "act"); d.Scene = Str(r, "scene"); d.Quest = Str(r, "quest");
            d.Win = Str(r, "win"); d.Teaches = Str(r, "teaches"); d.EndsOn = Str(r, "ends_on"); d.Protect = Str(r, "protect");
            d.Companion = Str(r, "companion"); d.Priest = Str(r, "priest"); d.Goal = Str(r, "goal");
            if (Str(r, "order") is { Length: > 0 } ord) d.Order = ord;
            if (r.TryGetProperty("sets", out var st) && st.ValueKind == JsonValueKind.Array) d.Sets = st.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x.Length > 0).ToArray();
            d.Crowd = Bool(r, "crowd"); d.Counter = Bool(r, "counter"); d.Repeat = Bool(r, "repeat"); d.Powers = Bool(r, "powers", true);
            if (r.TryGetProperty("moment", out var m) && m.ValueKind == JsonValueKind.Number) d.Moment = m.GetInt32();
            if (r.TryGetProperty("captain", out var cap) && cap.ValueKind == JsonValueKind.Object)
            { d.CaptainWarden = Str(cap, "warden_id"); d.CaptainRole = Str(cap, "role"); d.CaptainIf = Str(cap, "if"); d.CaptainBested = Bool(cap, "bested"); }
            d.Waves.AddRange(ReadWaves(r, $"encounter {id}", errors));
            if (r.TryGetProperty("variants", out var vs) && vs.ValueKind == JsonValueKind.Array)
                foreach (var v in vs.EnumerateArray())
                {
                    string cond = Str(v, "if");
                    if (QuestCheck.Problem(cond) is string why) errors.Add($"encounter {id}: variant if \"{cond}\": {why}");
                    bool? crowd = v.TryGetProperty("crowd", out var cr) ? cr.ValueKind == JsonValueKind.True : null;
                    d.Variants.Add(new Variant(cond, ReadWaves(v, $"encounter {id} variant {cond}", errors), Str(v, "protect"), crowd, Str(v, "note")));
                }

            if (d.Id != id) errors.Add($"encounter {id}: \"id\" says \"{d.Id}\" but the file is named {id}.json");
            if (!id.StartsWith("enc_")) errors.Add($"encounter {id}: the id must start with enc_");
            if (d.Title.Length == 0) errors.Add($"encounter {id}: needs a \"title\"");
            if (!QuestData.ActNames.Contains(d.Act)) errors.Add($"encounter {id}: \"act\" must be prologue, 1 to 5 or epilogue");
            if (!WinRules.Contains(d.Win)) errors.Add($"encounter {id}: win \"{d.Win}\" is not one of {string.Join(", ", WinRules)}");
            if (d.Waves.Count == 0) errors.Add($"encounter {id}: needs at least one wave");
            if (d.Act is "prologue" or "1" && d.Waves.Concat(d.Variants.SelectMany(v => v.Waves)).SelectMany(w => w.Foes).Any(f => f.Kind.StartsWith("beast_") || f.Kind == "binder"))
                errors.Add($"encounter {id}: Act 1 has no Beast tribe and no Binder (fight passes: both first appear in Act 2)");
            if (d.Order is not ("before" or "after")) errors.Add($"encounter {id}: order must be before or after");
            if (d.Goal.Length > Remiris.Shared.Constants.JournalGoalMaxChars) errors.Add($"encounter {id}: goal is longer than the HUD line");
            if (d.Win == "boss_down" && !d.Waves.Concat(d.Variants.SelectMany(v => v.Waves)).Any(w => w.Foes.Any(f => f.Boss)) && d.Priest.Length == 0 && d.CaptainRole != "duel")
                errors.Add($"encounter {id}: win boss_down needs a foe marked \"boss\"");
            if (d.Win == "protect" && d.Protect.Length == 0) errors.Add($"encounter {id}: win protect needs \"protect\"");
            if (d.CaptainRole.Length > 0 && d.CaptainRole is not ("watch" or "duel")) errors.Add($"encounter {id}: captain role must be watch or duel");
            if (d.CaptainIf.Length > 0 && QuestCheck.Problem(d.CaptainIf) is string cwhy) errors.Add($"encounter {id}: captain if: {cwhy}");
        }
        catch (JsonException ex) { errors.Add($"encounter {id}: {ex.Message}"); return null; }
        return d;
    }

    public static void Load(List<string> errors)
    {
        All.Clear(); Loaded = false;
        foreach (var id in Ids())
        {
            var d = Parse(id, FileAccess.GetFileAsString(Folder + id + ".json"), errors);
            if (d != null) All[id] = d;
        }
        if (Extra != null) foreach (var d in Extra() ?? Enumerable.Empty<Def>()) if (d != null && !All.ContainsKey(d.Id)) All[d.Id] = d;
        Loaded = true;
    }

    static void Ensure() { if (!Loaded) Load(new List<string>()); }
    /// <summary>12/04: fights that are not files (the work board's bounties, Systems/Bounties). Added on every load.</summary>
    public static Func<IEnumerable<Def>> Extra;
    /// <summary>Put (or replace) one fight that is not a file.</summary>
    public static void Put(Def d) { Ensure(); if (d != null) All[d.Id] = d; }
    public static bool Exists(string id) { Ensure(); return All.ContainsKey(id); }
    public static Def Get(string id) { Ensure(); return All.TryGetValue(id, out var d) ? d : null; }

    static string Flag(string id, string outcome) => $"encounter.{id}.{outcome}";
    public static bool Won(string id) => StoryFlags.Has(Flag(id, "won"));
    public static bool Spared(string id) => StoryFlags.Has(Flag(id, "spared"));
    /// <summary>What <c>fight:</c> checks read: the encounter is behind the player (won, or a captain spared them).</summary>
    public static bool Over(string id) => Won(id) || Spared(id);
    public static int Tries(string id) => WorldState.GetInt("encounter." + id + ".tries");

    /// <summary>The variant whose "if" holds now, or null (the base waves apply).</summary>
    public static Variant VariantNow(Def d) => d.Variants.FirstOrDefault(v => QuestCheck.Holds(v.If));

    /// <summary>The waves to stage now: the live variant's waves (or the base ones), minus waves whose "when" is a
    /// check that does not hold. A plain-word "when" (hive_struck, herald_alive, mains_out) is a stage cue the combat
    /// code owns, so the wave stays in the list.</summary>
    public static List<Wave> Plan(string id)
    {
        var d = Get(id);
        if (d == null) return new();
        var v = VariantNow(d);
        var waves = v != null && v.Waves.Count > 0 ? v.Waves : d.Waves;
        var plan = waves.Where(w => w.When.Length == 0 || IsCue(w.When) || QuestCheck.Holds(w.When)).ToList();
        return Remix != null ? Remix(d, plan) ?? plan : plan;
    }

    /// <summary>v9 NG+ (Systems/NgPlus): remixes the staged waves on a New Game+ run (wards, rotated Hulks, fresh foes).
    /// Null = waves as written.</summary>
    public static Func<Def, List<Wave>, List<Wave>> Remix;

    public static bool IsCue(string when) => !(when.Contains(':') || when.Contains('.') || when.Contains('=') || when.StartsWith('!'));

    /// <summary>Whether the captain is on the field for this run (a captain with "if" sits out when it fails, e.g. Korrund dead).</summary>
    /// <summary>A captain who died (warden.&lt;id&gt;.dead) is not at any later fight (12/16).</summary>
    public static bool CaptainPresent(Def d) => d.CaptainWarden.Length > 0 && !StoryFlags.Has($"warden.{d.CaptainWarden}.dead")
                                                && (d.CaptainIf.Length == 0 || QuestCheck.Holds(d.CaptainIf));

    /// <summary>The stage code calls this once a fight ends. "won", "lost" or "spared" (a Warden captain beat the player
    /// and let them live: the fight is behind them, as the rivals doc says). A loss keeps the encounter open for a retry;
    /// a repeat encounter clears its flags on each new win so raider cycles can come back.</summary>
    public static void Report(string id, string outcome)
    {
        if (!Outcomes.Contains(outcome)) { GD.PushWarning($"[encounters] {id}: unknown outcome {outcome}"); return; }
        WorldState.Add("encounter." + id + ".tries");
        if (outcome == "lost") { StoryFlags.Set(Flag(id, "lost")); Ended?.Invoke(id, outcome); return; }
        StoryFlags.Clear(Flag(id, "lost"));
        StoryFlags.Set(Flag(id, outcome));
        if (outcome == "won") WorldState.Add("encounter.wins");
        if (Get(id) is { Sets.Length: > 0 } sd) foreach (var f in sd.Sets) StoryFlags.Set(f);
        Ended?.Invoke(id, outcome);
        Remiris.Systems.QuestCampaign.Poke();
    }

    /// <summary>A Warden's own spare flag (combat thread: warden.&lt;id&gt;.spared_player) ends that captain's open encounter.</summary>
    public static void HookWardens()
    {
        if (_hooked) return;
        _hooked = true;
        StoryFlags.FlagSet += f =>
        {
            if (!f.StartsWith("warden.") || !f.EndsWith(".spared_player")) return;
            string w = f["warden.".Length..^".spared_player".Length];
            foreach (var d in All.Values)
                if (d.CaptainWarden == w && d.CaptainRole == "duel" && !Over(d.Id) && IsOpen(d.Id)) Report(d.Id, "spared");
        };
    }
    static bool _hooked;

    /// <summary>An encounter is open when its quest step is the one the player is on (or it has no quest and was tried).</summary>
    public static bool IsOpen(string id)
    {
        var d = Get(id);
        if (d == null || Over(id)) return false;
        if (d.Quest.Length == 0 || !QuestLog.All.ContainsKey(d.Quest)) return Tries(id) > 0;
        var s = QuestLog.Current(d.Quest);
        return s != null && s.Done.Any(c => c.Contains("fight:" + id));
    }

    public static void Reset() { StoryFlags.ClearPrefix("encounter."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "encounter."); }

    /// <summary>Self-test for --validate-data: every file parses, quest links point at real quest files, and each
    /// fight: check in a quest names an encounter that exists.</summary>
    public static List<string> Validate()
    {
        var errs = new List<string>();
        Load(errs);
        if (All.Count == 0) { errs.Add("encounters: no files in data/encounters"); return errs; }
        if (!QuestLog.Loaded) QuestLog.Load(new List<string>());
        Charges.Load(errs);   // 12/30: a "protect" word nothing is written for would be a fight round an empty spot again
        foreach (var d in All.Values)
            foreach (var word in d.Variants.Select(v => v.Protect).Append(d.Protect))
                if (word.Length > 0 && word != ShelfWatch.Protects && !Charges.Rows.ContainsKey(word)) errs.Add($"encounter {d.Id}: protect \"{word}\" has no row in _charges.json");
        foreach (var d in All.Values)
            if (d.Quest.Length > 0 && !QuestLog.All.ContainsKey(d.Quest)) Godot.GD.PushWarning($"[encounters] {d.Id}: quest {d.Quest} has no file yet (story thread quests.py)");
        foreach (var q in QuestLog.All.Values)
            foreach (var s in q.Steps)
                foreach (var c in s.Done)
                    foreach (var side in c.Split('|'))
                    {
                        string t = side.Trim().TrimStart('!');
                        if (t.StartsWith("fight:") && !All.ContainsKey(t[6..])) errs.Add($"quest {q.Id}: step {s.Id}: fight \"{t[6..]}\" has no encounter file");
                    }
        // round trip: a won encounter satisfies its check, a loss does not, a spare does
        var snap = StoryFlags.All.ToList();
        try
        {
            string id = All.Keys.First();
            Reset();
            Report(id, "lost");
            if (QuestCheck.Holds("fight:" + id)) errs.Add("encounters: a lost fight counted as over");
            Report(id, "spared");
            if (!QuestCheck.Holds("fight:" + id)) errs.Add("encounters: a spared fight did not count as over");
            if (StoryFlags.Has($"encounter.{id}.lost")) errs.Add("encounters: the lost flag stayed after the fight ended");
        }
        finally { StoryFlags.Load(snap); }
        return errs;
    }
}
