using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>v9 (audit Phase C): branching talk read from data/dialogue/*.json, so writers can add and change
/// conversations without touching code. A <see cref="Session"/> is the plain state machine (tests drive it directly);
/// the campaign shows each node on its story card. An option can need flags, set flags, move a group's standing,
/// make a promise, and be marked adult-only (hidden unless the adult age stage is set).</summary>
public static class Dialogue
{
    public const string Folder = "res://data/dialogue/";

    public sealed class Option
    {
        public string Text = "", Goto = "", PromiseId = "", PromiseText = "";
        public int Major;
        /// <summary>"good", "evil" or "" (neither). Feeds the private Heart; the player is never shown it on the option.</summary>
        public string Heart = "";
        public bool Adult;
        /// <summary>Plan job 8 (12/09), the main-cast wheel: "kind", "hard", "investigate", "reason" or "" (inferred:
        /// heart good = kind, evil = hard, a question = investigate). Short is the spoke's paraphrase (else the line, cut).
        /// Interrupt: offered only while the line plays, for Window seconds (default 3), never on the wheel.</summary>
        public string Tone = "", Short = "";
        public bool Interrupt;
        public float Window;
        public readonly List<string> Need = new(), Set = new();
        public readonly Dictionary<string, int> Standing = new();
    }
    public sealed class Node_
    {
        public string Id = "", Who = "", Line = "", Next = "";
        public readonly List<Option> Options = new();
        /// <summary>12/13 (tier 2 depth): other ways to say this line. The first alt whose needs all hold is said instead.
        /// A need is a QuestCheck (flag, !flag, a|b, ws.key=value) or "crowd:&lt;band&gt;" (the city crowd's mood: loved,
        /// warm, neutral, wary, hostile) or "party:&lt;companion id&gt;" (that companion is with you). Lets a shopkeeper react to how the city sees you and to what you remember.</summary>
        public readonly List<(List<string> Need, string Line)> Alts = new();
    }
    public static readonly string[] CrowdBands = { "loved", "warm", "neutral", "wary", "hostile" };
    /// <summary>Does an alt's need hold now?</summary>
    public static bool AltHolds(string need) => need.StartsWith("crowd:") ? Remiris.Systems.TalkRing.CrowdBand() == need[6..]
        : need.StartsWith("party:") ? Remiris.Systems.CompanionRules.InParty(need[6..])
        : QuestCheck.Holds(need);
    /// <summary>Companion ids an alt's "party:&lt;id&gt;" need may name (that companion walks with you now).</summary>
    public static readonly string[] PartyIds = { "saiya", "kaelin", "lirael", "rhen", "wade" };
    /// <summary>The line a node says now: its first alt whose needs hold, else its own line.</summary>
    public static string LineNow(Node_ n)
    {
        foreach (var (need, line) in n.Alts) if (need.All(AltHolds)) return line;
        return n.Line;
    }
    public sealed class Script
    {
        public string Id = "", Start = "";
        public bool Draft = true;
        public readonly Dictionary<string, Node_> Nodes = new();
        /// <summary>12/16: other ways in. The first start alt whose needs all hold is the node the talk opens on (the
        /// Festival stair opens on the win or the loss). Each need is a QuestCheck.</summary>
        public readonly List<(List<string> Need, string Start)> StartAlts = new();
        /// <summary>The node the talk opens on now.</summary>
        public string StartNow { get { foreach (var (need, st) in StartAlts) if (need.All(AltHolds)) return st; return Start; } }
        /// <summary>File-level checks (story thread, 12/03): all must hold for the talk to play. Each is a QuestCheck
        /// (flag, !flag, a|b, ws.key=value).</summary>
        public readonly List<string> Need = new();
        public bool Ready => Need.All(QuestCheck.Holds);
    }

    /// <summary>Dialogue overhaul (12/13): talks are stored as paragraphs for the card, but a subtitle or a floated line
    /// still wants bite-sized pieces. Splits a paragraph at sentence ends into pieces of at most <paramref name="max"/>
    /// characters (a single longer sentence stays whole).</summary>
    public static List<string> Sentences(string line, int max = Remiris.Shared.Constants.SubtitleMaxChars)
    {
        var parts = new List<string>();
        if (string.IsNullOrWhiteSpace(line)) return parts;
        var bits = System.Text.RegularExpressions.Regex.Split(line.Trim(), @"(?<=[.!?…][""')\]]?)\s+(?=[""'(\[]?[A-Z0-9])");
        string cur = "";
        foreach (var b in bits)
        {
            if (cur.Length == 0) cur = b;
            else if (cur.Length + 1 + b.Length <= max) cur += " " + b;
            else { parts.Add(cur); cur = b; }
        }
        if (cur.Length > 0) parts.Add(cur);
        return parts;
    }

    /// <summary>Does talk <paramref name="id"/> exist, load clean, and have its file-level need met now?</summary>
    public static bool Playable(string id)
    {
        var errs = new List<string>();
        var d = Load(id, errs);
        return d != null && errs.Count == 0 && d.Ready;
    }

    /// <summary>Things that happen when a conversation ends, by its id (v9: systems hooks such as the Overtime loss).</summary>
    public static readonly Dictionary<string, System.Action> OnEnd = new()
    {
        ["a4_overtime_lost"] = () => { WorldState.Set(Remiris.Systems.DistrictPrice.OvertimeLostKey, 1); Remiris.Systems.DistrictPrice.Begin(); },
        ["ch2_job"] = () =>
        {   // 12/13 Chapter 2: the writ stops at a House's door, and every way in costs time (Oriid 12/13: time as a game element)
            if (StoryFlags.Has("ch2.job.night")) Remiris.World.CityClock.SkipTo(22f);
            else if (StoryFlags.Has("ch2.job.seal")) Remiris.World.CityClock.SkipTo(7f);
        },
        ["qd_sq_lumen_retake_work"] = () => { if (StoryFlags.Has("sq.lumen_retake.go")) Remiris.Systems.DistrictPrice.Retake(); },   // 12/13 no-fail rule
    };
    /// <summary>Raised with the conversation id when any session reaches its end.</summary>
    public static event System.Action<string> Ended;
    internal static void RaiseEnded(string id)
    {
        Remiris.Diagnostics.FlightRecorder.Note("talk", "end " + id);
        if (OnEnd.TryGetValue(id, out var act)) act();
        BossMoves.OnTalkEnded(id);   // boss fight lines v2: the companion's reaction after a priest's caught talk
        Ended?.Invoke(id);
    }

    public static IEnumerable<string> Ids()
    {
        using var d = DirAccess.Open(Folder);
        if (d == null) yield break;
        foreach (var f in d.GetFiles().OrderBy(x => x))
        {
            var n = f.EndsWith(".remap") ? f[..^6] : f;
            if (n.EndsWith(".json")) yield return n[..^5];
        }
    }

    public static Script Load(string id, List<string> errors)
    {
        var path = Folder + id + ".json";
        if (!FileAccess.FileExists(path)) { errors.Add($"{id}: no file at {path}"); return null; }
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return Parse(id, f?.GetAsText() ?? "", errors);
    }

    static string Str(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";

    /// <summary>Read and check one conversation. Every problem goes into <paramref name="errors"/> in plain words.</summary>
    public static Script Parse(string id, string text, List<string> errors)
    {
        JsonDocument doc;
        try { doc = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }); }
        catch (JsonException e) { errors.Add($"{id}: not valid JSON ({e.Message})"); return null; }
        using (doc)
        {
            var r = doc.RootElement;
            var s = new Script { Id = Str(r, "id"), Start = Str(r, "start") };
            if (r.TryGetProperty("draft", out var dr) && dr.ValueKind == JsonValueKind.False) s.Draft = false;
            if (s.Id != id) errors.Add($"{id}: \"id\" says \"{s.Id}\" but the file is named {id}.json");
            if (r.TryGetProperty("need", out var nd) && nd.ValueKind == JsonValueKind.Array)
                foreach (var c in nd.EnumerateArray())
                    if (c.ValueKind == JsonValueKind.String)
                    {
                        string check = c.GetString();
                        if (QuestCheck.Problem(check) is string why) errors.Add($"{id}: need \"{check}\": {why}");
                        else s.Need.Add(check);
                    }
            if (r.TryGetProperty("start_alts", out var sa) && sa.ValueKind == JsonValueKind.Array)
                foreach (var a in sa.EnumerateArray())
                {
                    var need = new List<string>();
                    if (a.TryGetProperty("need", out var an) && an.ValueKind == JsonValueKind.Array)
                        foreach (var c in an.EnumerateArray()) if (c.ValueKind == JsonValueKind.String) need.Add(c.GetString());
                    s.StartAlts.Add((need, Str(a, "start")));
                }
            if (!r.TryGetProperty("nodes", out var nodes) || nodes.ValueKind != JsonValueKind.Array || nodes.GetArrayLength() == 0)
            { errors.Add($"{id}: needs a non-empty \"nodes\" list"); return s; }
            foreach (var n in nodes.EnumerateArray())
            {
                var x = new Node_ { Id = Str(n, "id"), Who = Str(n, "who"), Line = Str(n, "line"), Next = Str(n, "next") };
                if (x.Id.Length == 0) { errors.Add($"{id}: a node has no \"id\""); continue; }
                if (s.Nodes.ContainsKey(x.Id)) { errors.Add($"{id}: node id \"{x.Id}\" is used twice"); continue; }
                if (x.Line.Length == 0) errors.Add($"{id}: node \"{x.Id}\" has no \"line\"");
                StoryLint.Line(errors, $"{id}: node \"{x.Id}\"", x.Line);
                if (n.TryGetProperty("alts", out var alts) && alts.ValueKind == JsonValueKind.Array)
                    foreach (var a in alts.EnumerateArray())
                    {
                        var need = new List<string>();
                        if (a.TryGetProperty("need", out var an) && an.ValueKind == JsonValueKind.Array)
                            foreach (var c in an.EnumerateArray())
                            {
                                string check = c.GetString() ?? "";
                                if (check.StartsWith("crowd:")) { if (!CrowdBands.Contains(check[6..])) errors.Add($"{id}: node \"{x.Id}\" alt needs \"{check}\"; bands are {string.Join(", ", CrowdBands)}"); }
                                else if (check.StartsWith("party:")) { if (!PartyIds.Contains(check[6..])) errors.Add($"{id}: node \"{x.Id}\" alt needs \"{check}\"; companions are {string.Join(", ", PartyIds)}"); }
                                else if (QuestCheck.Problem(check) is string why) errors.Add($"{id}: node \"{x.Id}\" alt need \"{check}\": {why}");
                                need.Add(check);
                            }
                        string al = Str(a, "line");
                        if (need.Count == 0 || al.Length == 0) { errors.Add($"{id}: node \"{x.Id}\" has an alt without \"need\" and \"line\""); continue; }
                        StoryLint.Line(errors, $"{id}: node \"{x.Id}\" alt", al);
                        x.Alts.Add((need, al));
                    }
                if (n.TryGetProperty("options", out var opts) && opts.ValueKind == JsonValueKind.Array)
                    foreach (var o in opts.EnumerateArray())
                    {
                        var y = new Option { Text = Str(o, "text"), Goto = Str(o, "goto") };
                        if (y.Text.Length == 0) errors.Add($"{id}: node \"{x.Id}\" has an option with no \"text\"");
                        StoryLint.Line(errors, $"{id}: node \"{x.Id}\" option", y.Text);
                        y.Adult = o.TryGetProperty("adult", out var ad) && ad.ValueKind == JsonValueKind.True;
                        y.Heart = Str(o, "heart");
                        y.Tone = Str(o, "tone"); y.Short = Str(o, "short");
                        if (y.Tone is not ("" or "kind" or "hard" or "investigate" or "reason")) errors.Add($"{id}: node \"{x.Id}\" has tone \"{y.Tone}\"; use kind, hard, investigate, reason or leave it out");
                        y.Interrupt = o.TryGetProperty("interrupt", out var ir) && ir.ValueKind == JsonValueKind.True;
                        if (o.TryGetProperty("window", out var wn) && wn.ValueKind == JsonValueKind.Number) y.Window = (float)wn.GetDouble();
                        if (o.TryGetProperty("major_choice", out var mj) && mj.ValueKind == JsonValueKind.Number) y.Major = mj.GetInt32();
                        if (y.Heart is not ("" or "good" or "evil")) errors.Add($"{id}: node \"{x.Id}\" has heart \"{y.Heart}\"; use \"good\", \"evil\" or leave it out");
                        foreach (var (key, list) in new[] { ("need", y.Need), ("set", y.Set) })
                            if (o.TryGetProperty(key, out var arr) && arr.ValueKind == JsonValueKind.Array)
                                foreach (var v in arr.EnumerateArray()) if (v.ValueKind == JsonValueKind.String) list.Add(v.GetString());
                        if (o.TryGetProperty("standing", out var st) && st.ValueKind == JsonValueKind.Object)
                            foreach (var p in st.EnumerateObject())
                            {
                                if (p.Value.ValueKind != JsonValueKind.Number) { errors.Add($"{id}: node \"{x.Id}\" standing for \"{p.Name}\" is not a number"); continue; }
                                if (p.Name != "{household}" && !Standing.Known(p.Name)) errors.Add($"{id}: node \"{x.Id}\" names group \"{p.Name}\", which is not in Standing.Groups");
                                y.Standing[p.Name] = p.Value.GetInt32();
                            }
                        if (o.TryGetProperty("promise", out var pr) && pr.ValueKind == JsonValueKind.Object)
                        {
                            y.PromiseId = Str(pr, "id"); y.PromiseText = Str(pr, "text");
                            if (y.PromiseId.Length == 0 || y.PromiseText.Length == 0) errors.Add($"{id}: node \"{x.Id}\" has a promise without \"id\" and \"text\"");
                        }
                        x.Options.Add(y);
                    }
                s.Nodes[x.Id] = x;
            }
            if (!s.Nodes.ContainsKey(s.Start)) errors.Add($"{id}: \"start\" is \"{s.Start}\", which is not a node");
            foreach (var (_, st) in s.StartAlts) if (!s.Nodes.ContainsKey(st)) errors.Add($"{id}: a start alt opens on \"{st}\", which is not a node");
            foreach (var n in s.Nodes.Values)
            {
                if (n.Next.Length > 0 && !s.Nodes.ContainsKey(n.Next)) errors.Add($"{id}: node \"{n.Id}\" goes to \"{n.Next}\", which is not a node");
                foreach (var o in n.Options.Where(o => o.Goto.Length > 0 && !s.Nodes.ContainsKey(o.Goto)))
                    errors.Add($"{id}: node \"{n.Id}\" option \"{o.Text}\" goes to \"{o.Goto}\", which is not a node");
            }
            return s;
        }
    }

    /// <summary>One run through a conversation. No UI in here.</summary>
    public sealed class Session
    {
        public readonly Script Data;
        readonly Dictionary<string, string> _vars;
        public Node_ Current { get; private set; }
        public bool Done => Current == null;
        public int Steps { get; private set; }
        public readonly List<string> Path = new();

        public Session(Script data, Dictionary<string, string> vars = null)
        {
            Data = data; _vars = vars ?? new();
            Current = data != null && data.Nodes.TryGetValue(data.StartNow, out var n) ? n : null;
            if (Current != null) { Path.Add(Current.Id); Remiris.Systems.Codex.Met(Who); }
            Remiris.Diagnostics.FlightRecorder.Note("talk", "start " + (data?.Id ?? "?") + (Current != null ? " (" + Current.Who + ")" : " (no start line)"));
        }

        string Fill(string s) { foreach (var kv in _vars) s = s.Replace("{" + kv.Key + "}", kv.Value); return FillDefaults(s); }

        /// <summary>Words a caller may leave out. A talk never shows a raw {token}: a missing var falls back to these, and an
        /// unknown token is dropped with a warning. Wording is [DRAFT - Claude]; callers that know the real value pass it.</summary>
        public static readonly Dictionary<string, string> Defaults = new()
        {
            ["speaker"] = "Someone", ["household"] = "the house", ["labyrinth"] = "the labyrinth",
            ["echo"] = "You remember how this night ends.",
            ["fine"] = "Twenty marks", ["bounty"] = "A fat purse", ["debt"] = "Fifty marks",
            ["fame_match"] = "Your name and your heart tell the same story. That is rarer than you think.",
        };
        static readonly System.Text.RegularExpressions.Regex Token = new(@"\{([a-z_]+)\}");
        public static string FillDefaults(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('{') < 0) return s;
            return Token.Replace(s, m =>
            {
                if (Defaults.TryGetValue(m.Groups[1].Value, out var v)) return v;
                GD.PushWarning($"Dialogue: no value for {{{m.Groups[1].Value}}}");
                return "";
            }).Replace("  ", " ").Trim();
        }
        public string Who => Current == null ? "" : Fill(Current.Who);
        public string Line => Current == null ? "" : Fill(LineNow(Current));

        /// <summary>One paragraph of a talk card: who says it and the filled line.</summary>
        public readonly record struct Para(string Who, string Line);
        /// <summary>Paragraphs a card shows at most (Oriid 12/13: one big paragraph, two or three at most, then back to the player).</summary>
        public const int BeatMax = 3;
        /// <summary>Dialogue overhaul (Oriid 12/13): the talk's next beat, all on one card. Takes the current line and walks
        /// on through lines that offer no choice (any speaker), until a line with options, the talk's last line, or
        /// <paramref name="max"/> paragraphs. Leaves <see cref="Current"/> on the beat's last line, so its options (or
        /// "go on") are what the card offers; a same-speaker run reads as one paragraph.</summary>
        public List<Para> TakeBeat(int max = BeatMax, System.Func<string, bool> skipWho = null)
        {
            var list = new List<Para>();
            while (Current != null)
            {
                // a line by someone who is not here (a companion left behind) is passed over without a card
                if (list.Count == 0 && skipWho != null && Options.Count == 0 && skipWho(Who)) { Choose(0); continue; }
                string who = Who, line = Line;
                if (list.Count > 0 && list[^1].Who == who) list[^1] = new Para(who, list[^1].Line + " " + line);
                else if (list.Count >= max) break;
                else list.Add(new Para(who, line));
                Shown?.Invoke(Current);
                if (Options.Count > 0 || Current.Next.Length == 0 || !Data.Nodes.ContainsKey(Current.Next)) break;
                if (list.Count >= max && Data.Nodes[Current.Next].Who != Current.Who) break;
                if (BeatStops != null && BeatStops(Current)) break;
                // the next line's speaker is not here: end the card on this line (the next card passes theirs over)
                if (skipWho != null && Data.Nodes[Current.Next] is { } nx && nx.Options.Count == 0 && skipWho(Fill(nx.Who))) break;
                Choose(0);
            }
            return list;
        }
        /// <summary>A line that must end its card (a scene beat hangs on it). Null: none.</summary>
        public System.Func<Node_, bool> BeatStops;
        /// <summary>12/13: called for each line as it goes onto a card (scene cues such as a cloak thrown back). Null: none.</summary>
        public System.Action<Node_> Shown;

        /// <summary>The options the player may pick now: needs met, and adult-only ones hidden unless the adult stage is set.</summary>
        public List<Option> Options => Current == null ? new() : Current.Options
            .Where(o => o.Need.All(Met) && (!o.Adult || AgeStage.RomanceAllowed())).ToList();

        /// <summary>A need is a flag that must be set; "!flag" is one that must not be.</summary>
        public static bool Met(string need) => need.StartsWith('!') ? !StoryFlags.Has(need[1..]) : StoryFlags.Has(need);

        /// <summary>Pick option <paramref name="i"/> of <see cref="Options"/>. A node with no options moves on to "next" (or ends).</summary>
        public void Choose(int i)
        {
            if (Current == null) return;
            var opts = Options;
            string to = Current.Next;
            if (opts.Count > 0)
            {
                var o = opts[System.Math.Clamp(i, 0, opts.Count - 1)];
                foreach (var f in o.Set) StoryFlags.Set(f);
                foreach (var kv in o.Standing) Standing.Add(Fill(kv.Key), kv.Value);
                if (o.PromiseId.Length > 0) Records.Promise(o.PromiseId, o.PromiseText);
                // A major choice is recorded on the Heart table (its road feeds the virtue pair); other tagged options count once.
                string majorId = o.Major > 0 ? $"major.{o.Major:00}" : "";
                string road = o.Heart.Length > 0 ? o.Heart : "neither";
                bool tabled = majorId.Length > 0 && Remiris.Systems.HeartBands.Get(majorId)?.Options.ContainsKey(road) == true
                    && Remiris.Systems.HeartBands.Pick(majorId, road);
                if (!tabled && o.Heart.Length > 0) Story.Heart.Note(o.Heart == "good");
                to = o.Goto;
            }
            Steps++;
            Current = to.Length > 0 && Data.Nodes.TryGetValue(to, out var n) && Steps < 200 ? n : null;
            if (Current != null) { Path.Add(Current.Id); Remiris.Systems.Codex.Met(Who); }
            else RaiseEnded(Data.Id);
        }
    }
}
