using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.World;

namespace Remiris.Story;

/// <summary>v9: quest files (data/quests/*.json, schema by the story thread: vault Claude/scripts/QUESTS.md) and the
/// log that walks them. A quest is heard, then active, then its steps are met in order, then it ends done (or failed).
/// State lives in world value quest.&lt;id&gt; so saves carry it. All quest text is [DRAFT - Claude].</summary>
public sealed class QuestData
{
    public const string Folder = "res://data/quests/";
    public const string RouteFolder = "res://data/tests/routes/";
    public static readonly string[] Kinds = { "main", "labyrinth", "priest_hunt", "faction", "companion", "district", "skill", "street_event", "work_order" };
    public static readonly string[] ActNames = { "prologue", "1", "2", "3", "4", "5", "epilogue" };
    public sealed record Step(string Id, string Goal, string[] Done, string Hint)
    {
        /// <summary>12/04: where this step happens (a map place, district, waystone or region), for the pin. Optional.</summary>
        public string Where { get; init; } = "";
    }

    public string Id = "", Kind = "", Title = "", Where = "", Giver = "";
    public string[] Acts = Array.Empty<string>(), Heard = Array.Empty<string>(), Start = Array.Empty<string>(), Talk = Array.Empty<string>(),
        Fail = Array.Empty<string>(), DoneSets = Array.Empty<string>();
    public readonly List<Step> Steps = new();
    public readonly Dictionary<string, string> Bot = new();
    public int MajorChoice;
    /// <summary>What the quest pays when it ends done (Systems/QuestRewards).</summary>
    public Remiris.Systems.QuestRewards.Reward Reward = new();

    static readonly JsonDocumentOptions Opts = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static IEnumerable<string> Ids(string folder = Folder)
    {
        using var d = DirAccess.Open(folder);
        if (d == null) yield break;
        foreach (var f in d.GetFiles().OrderBy(x => x)) if (f.EndsWith(".json")) yield return f[..^5];
    }

    static string[] Strings(JsonElement r, string key) =>
        r.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Array
            ? v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()).ToArray() : Array.Empty<string>();
    static string Str(JsonElement r, string key) => r.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";

    public static QuestData Load(string id, List<string> errors, HashSet<string> dialogueIds = null)
    {
        string path = Folder + id + ".json";
        if (!FileAccess.FileExists(path)) { errors.Add($"quest {id}: file not found"); return null; }
        var q = new QuestData();
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path), Opts);
            var r = doc.RootElement;
            q.Id = Str(r, "id"); q.Kind = Str(r, "kind"); q.Title = Str(r, "title"); q.Where = Str(r, "where"); q.Giver = Str(r, "giver");
            q.Acts = Strings(r, "acts"); q.Heard = Strings(r, "heard"); q.Start = Strings(r, "start"); q.Talk = Strings(r, "talk");
            q.Fail = Strings(r, "fail"); q.DoneSets = Strings(r, "done_sets");
            if (r.TryGetProperty("reward", out var rw)) q.Reward = Remiris.Systems.QuestRewards.Parse(rw, $"quest {id}", errors);
            if (r.TryGetProperty("major_choice", out var mc) && mc.ValueKind == JsonValueKind.Number) q.MajorChoice = mc.GetInt32();
            if (r.TryGetProperty("bot", out var bot) && bot.ValueKind == JsonValueKind.Object)
                foreach (var kv in bot.EnumerateObject()) if (kv.Value.ValueKind == JsonValueKind.String) q.Bot[kv.Name] = kv.Value.GetString();
            if (r.TryGetProperty("steps", out var steps) && steps.ValueKind == JsonValueKind.Array)
                foreach (var s in steps.EnumerateArray()) q.Steps.Add(new Step(Str(s, "id"), Str(s, "goal"), Strings(s, "done"), Str(s, "hint")) { Where = Str(s, "where") });

            if (q.Id != id) errors.Add($"quest {id}: \"id\" says \"{q.Id}\" but the file is named {id}.json");
            if (!id.StartsWith("q_")) errors.Add($"quest {id}: the id must start with q_");
            if (!Kinds.Contains(q.Kind)) errors.Add($"quest {id}: kind \"{q.Kind}\" is not one of the nine");
            if (q.Title.Length == 0) errors.Add($"quest {id}: needs a \"title\"");
            if (q.Acts.Length == 0 || q.Acts.Any(a => !ActNames.Contains(a))) errors.Add($"quest {id}: \"acts\" must list prologue, 1 to 5 or epilogue");
            if (q.Steps.Count == 0) errors.Add($"quest {id}: needs at least one step");
            if (q.DoneSets.Length == 0) errors.Add($"quest {id}: needs \"done_sets\"");
            var seen = new HashSet<string>();
            foreach (var s in q.Steps)
            {
                if (s.Id.Length == 0 || !seen.Add(s.Id)) errors.Add($"quest {id}: every step needs its own \"id\" (\"{s.Id}\")");
                if (s.Goal.Length == 0) errors.Add($"quest {id}: step {s.Id} needs a \"goal\"");
                if (s.Done.Length == 0) errors.Add($"quest {id}: step {s.Id} needs \"done\" checks");
                StoryLint.Line(errors, $"quest {id}: step {s.Id}", s.Goal);
            }
            foreach (var c in q.Heard.Concat(q.Start).Concat(q.Fail).Concat(q.Steps.SelectMany(s => s.Done)))
                if (QuestCheck.Problem(c) is string why) errors.Add($"quest {id}: check \"{c}\": {why}");
            if (dialogueIds != null) foreach (var t in q.Talk) if (!dialogueIds.Contains(t)) errors.Add($"quest {id}: talk \"{t}\" is not a dialogue file");
            foreach (var kv in q.Bot) if (kv.Value is not ("do" or "skip" or "fail")) errors.Add($"quest {id}: bot {kv.Key} must be do, skip or fail");
        }
        catch (JsonException ex) { errors.Add($"quest {id}: {ex.Message}"); return null; }
        return q;
    }

    /// <summary>A campaign-bot route: quests in order, the option to take in major-choice talks, what must be true at the end.</summary>
    public sealed class Route
    {
        public string Id = "", EndingPlace = "", ExpectEnding = "";
        /// <summary>OPTION. Absent means off. The slice route turns both on until Oriid's words are logged.</summary>
        public bool Gating, Wards;
        public string[] Quests = Array.Empty<string>(), ExpectFlags = Array.Empty<string>();
        public readonly Dictionary<string, Dictionary<string, string>> Choices = new();
    }

    public static Route LoadRoute(string name, List<string> errors, HashSet<string> questIds = null, HashSet<string> dialogueIds = null)
    {
        string path = RouteFolder + name + ".json";
        if (!FileAccess.FileExists(path)) { errors.Add($"route {name}: file not found"); return null; }
        var rt = new Route();
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(path), Opts);
            var r = doc.RootElement;
            rt.Id = Str(r, "id"); rt.Quests = Strings(r, "quests");
            rt.Gating = r.TryGetProperty("gating", out var gg) && gg.ValueKind == JsonValueKind.True;
            rt.Wards = r.TryGetProperty("wards", out var ww) && ww.ValueKind == JsonValueKind.True;
            if (r.TryGetProperty("ending_act", out var ea)) rt.EndingPlace = Str(ea, "place");
            if (r.TryGetProperty("expect", out var ex)) { rt.ExpectFlags = Strings(ex, "flags"); rt.ExpectEnding = Str(ex, "ending"); }
            if (r.TryGetProperty("choices", out var ch) && ch.ValueKind == JsonValueKind.Object)
                foreach (var talk in ch.EnumerateObject())
                {
                    var picks = new Dictionary<string, string>();
                    if (talk.Value.ValueKind == JsonValueKind.Object)
                        foreach (var n in talk.Value.EnumerateObject()) if (n.Value.ValueKind == JsonValueKind.String) picks[n.Name] = n.Value.GetString();
                    rt.Choices[talk.Name] = picks;
                }
            if (rt.Quests.Length == 0) errors.Add($"route {name}: needs \"quests\"");
            if (questIds != null) foreach (var q in rt.Quests) if (!questIds.Contains(q)) errors.Add($"route {name}: quest \"{q}\" has no file");
            if (dialogueIds != null) foreach (var t in rt.Choices.Keys) if (!dialogueIds.Contains(t)) errors.Add($"route {name}: choice talk \"{t}\" is not a dialogue file");
        }
        catch (JsonException ex) { errors.Add($"route {name}: {ex.Message}"); return null; }
        return rt;
    }
}

/// <summary>The check strings quests use: the dialogue need syntax plus scene:, quest:, fight:, at:, has:, time:, ws.key=value, ws.key>=n and a|b.
/// fight:enc_id holds once that encounter is won or a captain spared the player (Encounters.Over).</summary>
public static class QuestCheck
{
    public static readonly string[] DistrictStates = { "open", "tense", "locked_down", "lost" };

    public static string Problem(string check)
    {
        if (string.IsNullOrWhiteSpace(check)) return "empty";
        foreach (var raw in check.Split('|'))
        {
            string c = raw.Trim().TrimStart('!');
            if (c.Length == 0) return "an empty side of |";
            if (c.Contains(' ')) return "no spaces";
            int colon = c.IndexOf(':');
            if (colon > 0 && c[..colon] is not ("scene" or "quest" or "at" or "has" or "time" or "talked" or "fight")) return $"unknown kind \"{c[..colon]}:\"";
            if (c.StartsWith("time:") && !Enum.TryParse<DayPart>(c[5..], true, out _)) return "time: takes dawn, day, dusk or night";
            if (c.StartsWith("fight:") && !c[6..].StartsWith("enc_")) return "fight: takes an encounter id (enc_...)";
        }
        return null;
    }

    public static bool Holds(string check) => check.Split('|').Any(One);

    static bool One(string raw)
    {
        string c = raw.Trim();
        if (c.StartsWith('!')) return !One(c[1..]);
        if (c.StartsWith("scene:") || c.StartsWith("talked:")) return StoryFlags.Has("scene." + c[(c.IndexOf(':') + 1)..]);
        if (c.StartsWith("quest:")) return QuestLog.State(c[6..]) == "done";
        if (c.StartsWith("fight:")) return Encounters.Over(c[6..]);
        if (c.StartsWith("at:")) return WorldState.Get("place") == c[3..];
        if (c.StartsWith("has:")) return StoryFlags.Has("item." + c[4..]);
        if (c.StartsWith("time:")) return Enum.TryParse<DayPart>(c[5..], true, out var part) && CityClock.Part == part;
        if (c.StartsWith("ws."))
        {
            int ge = c.IndexOf(">=", StringComparison.Ordinal);
            if (ge > 0)
            {
                string have = WorldState.Get(c[3..ge]), want = c[(ge + 2)..];
                if (int.TryParse(want, out int n)) return int.TryParse(have, out int h) && h >= n;
                return Array.IndexOf(DistrictStates, have) >= Array.IndexOf(DistrictStates, want) && Array.IndexOf(DistrictStates, want) >= 0;
            }
            int eq = c.IndexOf('=');
            if (eq > 0) return WorldState.Get(c[3..eq]) == c[(eq + 1)..];
            return WorldState.Get(c[3..]).Length > 0;
        }
        return StoryFlags.Has(c);
    }

    /// <summary>Bot only: make a check true where a flag or value can do it. Returns false for checks that need play (a|b takes the first side).</summary>
    public static bool Force(string check)
    {
        string c = check.Split('|')[0].Trim();
        if (c.StartsWith('!')) { if (One(c)) return true; StoryFlags.Clear(c[1..]); return One(c); }
        if (c.StartsWith("scene:") || c.StartsWith("talked:")) { StoryFlags.Set("scene." + c[(c.IndexOf(':') + 1)..]); return true; }
        if (c.StartsWith("quest:")) return QuestLog.ForceDone(c[6..]);
        if (c.StartsWith("fight:")) { StoryFlags.Set($"encounter.{c[6..]}.won"); return true; }
        if (c.StartsWith("at:")) { WorldState.Set("place", c[3..]); return true; }
        if (c.StartsWith("has:")) { StoryFlags.Set("item." + c[4..]); return true; }
        if (c.StartsWith("time:")) return false;
        if (c.StartsWith("ws."))
        {
            int ge = c.IndexOf(">=", StringComparison.Ordinal);
            if (ge > 0) { WorldState.Set(c[3..ge], c[(ge + 2)..]); return true; }
            int eq = c.IndexOf('=');
            if (eq > 0) { WorldState.Set(c[3..eq], c[(eq + 1)..]); return true; }
            return false;
        }
        StoryFlags.Set(c);
        return true;
    }
}

public static class QuestLog
{
    public static readonly Dictionary<string, QuestData> All = new();
    public static readonly List<string> Forced = new();
    public static event Action<string, string> StateChanged;   // quest id, new state
    public static bool Loaded { get; private set; }
    /// <summary>The act the story is in: prologue, 1 to 5, epilogue. The campaign sets it at each chapter start.</summary>
    public static string Act = "";
    /// <summary>Pay a quest's reward when it ends done (Systems/QuestRewards). Off for the route bot, which forces quests.</summary>
    public static bool PayRewards = true;

    public static void Load(List<string> errors)
    {
        All.Clear(); Loaded = false;
        var talks = new HashSet<string>(Dialogue.Ids());
        foreach (var id in QuestData.Ids()) { var q = QuestData.Load(id, errors, talks); if (q != null) All[id] = q; }
        Loaded = true;
        AfterLoad?.Invoke();
    }
    /// <summary>12/04: after the quests load (NG+ quest remixes reshape them here, Systems/QuestRemix).</summary>
    public static event Action AfterLoad;

    public static string Key(string id) => "quest." + id;
    public static string State(string id) => WorldState.Get(Key(id));
    public static IEnumerable<QuestData> In(string state) => All.Values.Where(q => State(q.Id) == state);
    static void Set(string id, string state) { if (State(id) == state) return; WorldState.Set(Key(id), state); StateChanged?.Invoke(id, state); }

    static string StepFlag(QuestData q, QuestData.Step s) => $"quest.{q.Id}.step.{s.Id}";
    public static bool StepDone(QuestData q, QuestData.Step s) => StoryFlags.Has(StepFlag(q, s));
    /// <summary>The step the journal shows for an active quest.</summary>
    public static QuestData.Step Current(string id) => All.TryGetValue(id, out var q) && State(id) == "active" ? q.Steps.FirstOrDefault(s => !StepDone(q, s)) : null;

    /// <summary>Walk every quest one notch: heard, active, steps in order, done or failed. Returns how many changed.</summary>
    public static int Refresh()
    {
        int changed = 0;
        foreach (var q in All.Values)
        {
            string st = State(q.Id);
            if (st is "done" or "failed") continue;
            if (st == "" && q.Acts.Contains(Act) && q.Heard.All(QuestCheck.Holds)) { Set(q.Id, st = "heard"); changed++; }
            if (st == "heard" && q.Start.All(QuestCheck.Holds)) { Set(q.Id, st = "active"); changed++; }
            if (st != "active") continue;
            if (q.Kind != "main" && q.Fail.Length > 0 && q.Fail.All(QuestCheck.Holds)) { Set(q.Id, "failed"); changed++; continue; }
            foreach (var s in q.Steps)
            {
                if (StepDone(q, s)) continue;
                if (!s.Done.All(QuestCheck.Holds)) break;
                StoryFlags.Set(StepFlag(q, s)); changed++;
            }
            if (q.Steps.All(s => StepDone(q, s))) Finish(q);
        }
        return changed;
    }

    static void Finish(QuestData q, bool pay = true)
    {
        foreach (var f in q.DoneSets) { if (f.StartsWith("ws.") && f.Contains('=')) WorldState.Set(f[3..f.IndexOf('=')], f[(f.IndexOf('=') + 1)..]); else StoryFlags.Set(f); }
        if (pay && PayRewards) Remiris.Systems.QuestRewards.Pay(q);
        Set(q.Id, "done");
    }

    /// <summary>End a quest as failed (story lane 12/10: a board quest the player left when the Act 3 bell rang).</summary>
    public static void Leave(string id) { if (All.ContainsKey(id) && State(id) is not ("done" or "failed")) Set(id, "failed"); }

    /// <summary>Bot only: end a quest as done by forcing each unmet check, and log what was forced.</summary>
    public static bool ForceDone(string id)
    {
        if (!All.TryGetValue(id, out var q)) return false;
        if (State(id) == "done") return true;
        foreach (var c in q.Heard.Concat(q.Start)) if (!QuestCheck.Holds(c) && QuestCheck.Force(c)) Forced.Add($"{id}: {c}");
        foreach (var s in q.Steps)
        {
            foreach (var c in s.Done) if (!QuestCheck.Holds(c) && QuestCheck.Force(c)) Forced.Add($"{id}.{s.Id}: {c}");
            StoryFlags.Set(StepFlag(q, s));
        }
        Finish(q, pay: false);   // forced, not played: no reward
        return true;
    }

    /// <summary>Bot: walk a route's quests in order by force and report what the route expects that is still missing.</summary>
    public static List<string> WalkRoute(QuestData.Route route, string botKey)
    {
        var missing = new List<string>();
        foreach (var id in route.Quests)
        {
            if (!All.TryGetValue(id, out var q)) { missing.Add($"quest {id} has no file"); continue; }
            string how = q.Bot.TryGetValue(botKey, out var b) ? b : "do";
            if (how == "skip") continue;
            if (how == "fail") { Set(id, "failed"); continue; }
            ForceDone(id);
        }
        return missing;
    }

    public static void Reset() { Forced.Clear(); Act = ""; StoryFlags.ClearPrefix(WorldState.ValuePrefix + "quest."); StoryFlags.ClearPrefix("quest."); }
}

/// <summary>v9 slice: the player's own words for each quest (story thread, data/text/journal*.json): a title, a goal of
/// 120 characters or fewer, a start entry, a done entry and extra entries that appear with a flag or a world value.
/// Quest files keep their designer notes; this is what the HUD and the journal show. [DRAFT - Claude]</summary>
public static class QuestText
{
    public const string Folder = "res://data/text/";
    public sealed record Extra(string If, string Text);
    public sealed record Entry(string Title, string Goal, string Start, string Done, List<Extra> Extras);
    public static readonly Dictionary<string, Entry> All = new();
    public static bool Loaded { get; private set; }

    public static List<string> Load()
    {
        var errors = new List<string>();
        All.Clear(); Loaded = false;
        using var dir = DirAccess.Open(Folder);
        if (dir == null) { errors.Add("journal text: data/text is missing"); return errors; }
        foreach (var f in dir.GetFiles().Where(x => x.StartsWith("journal") && x.EndsWith(".json")).OrderBy(x => x))
        {
            try
            {
                using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(Folder + f), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                if (!doc.RootElement.TryGetProperty("quests", out var quests) || quests.ValueKind != JsonValueKind.Object) { errors.Add($"journal text {f}: needs a \"quests\" object"); continue; }
                foreach (var q in quests.EnumerateObject())
                {
                    string S(string k) => q.Value.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
                    var extras = new List<Extra>();
                    if (q.Value.TryGetProperty("extra", out var ex) && ex.ValueKind == JsonValueKind.Array)
                        foreach (var e in ex.EnumerateArray())
                            extras.Add(new Extra(e.TryGetProperty("if", out var c) ? c.GetString() ?? "" : "", e.TryGetProperty("text", out var t) ? t.GetString() ?? "" : ""));
                    var entry = new Entry(S("title"), S("goal"), S("start"), S("done"), extras);
                    if (entry.Goal.Length == 0) errors.Add($"journal text {f}: {q.Name} needs a goal");
                    if (entry.Goal.Length > Remiris.Shared.Constants.JournalGoalMaxChars) errors.Add($"journal text {f}: {q.Name} goal is {entry.Goal.Length} characters; the HUD line holds {Remiris.Shared.Constants.JournalGoalMaxChars}");
                    All[q.Name] = entry;
                }
            }
            catch (JsonException ex) { errors.Add($"journal text {f}: {ex.Message}"); }
        }
        Loaded = errors.Count == 0;
        return errors;
    }

    static void Ensure() { if (!Loaded && All.Count == 0) Load(); }
    public static Entry For(string quest) { Ensure(); return All.TryGetValue(quest, out var e) ? e : null; }
    /// <summary>The HUD line for a quest: its journal goal, or its title, never the quest file's designer note.</summary>
    public static string Goal(string quest)
    {
        var e = For(quest);
        if (e != null) return e.Goal;
        return QuestLog.All.TryGetValue(quest, out var q) ? q.Title : "";
    }

    /// <summary>"origin=family" reads the world value; a bare name reads the flag.</summary>
    static bool Holds(string cond)
    {
        if (cond.Length == 0) return true;
        int eq = cond.IndexOf('=');
        return eq > 0 ? WorldState.Get(cond[..eq]) == cond[(eq + 1)..] : StoryFlags.Has(cond);
    }

    /// <summary>The journal page lines for a quest as it stands: start, the extras that apply, and done once it is.</summary>
    public static List<string> Lines(string quest)
    {
        var lines = new List<string>();
        var e = For(quest);
        if (e == null) return lines;
        if (e.Start.Length > 0) lines.Add(e.Start);
        foreach (var x in e.Extras) if (x.Text.Length > 0 && Holds(x.If)) lines.Add(x.Text);
        if (e.Done.Length > 0 && QuestLog.State(quest) == "done") lines.Add(e.Done);
        return lines;
    }
}
