using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>v9 quests (OPTION, quest structure thread 12/04): what a quest pays when it ends done, paid once.
/// A quest file's "reward" holds xp (S/M/L or a number), marks (S/M/L by act, or a number), items ({id: n} or [id]),
/// trust ({"kaelin": 5} both tracks, or {"kaelin.iron": 5}) and standing ({"guard": 1}). Defaults and sizes live in
/// data/economy/quest_rewards.json. A quest with a fight step pays a fight bonus on its marks. [DRAFT, numbers GUESS]</summary>
public static class QuestRewards
{
    public const string Path = "res://data/economy/quest_rewards.json";
    public static readonly Dictionary<string, float> XpSize = new() { ["S"] = 5, ["M"] = 12, ["L"] = 30 };
    public static readonly Dictionary<string, string> MarksByKind = new();
    public static readonly Dictionary<string, int[]> PayByAct = new() { ["S"] = new[] { 15, 25, 35, 45, 45 }, ["M"] = new[] { 40, 70, 100, 130, 130 }, ["L"] = new[] { 120, 180, 250, 300, 300 } };
    public static float FightBonus = 0.25f;
    public static int TrustLantern = 8, TrustIron = 8;
    static bool _loaded;
    /// <summary>(quest id, one line per thing paid), for the toast and the playtest log.</summary>
    public static event Action<string, List<string>> Paid;

    public sealed class Reward
    {
        public string Xp = "", Marks = "";
        public readonly Dictionary<string, int> Items = new(), Trust = new(), Standing = new();
    }

    static readonly JsonDocumentOptions Opts = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true;
        if (!Godot.FileAccess.FileExists(Path)) { errs.Add("quest rewards: data/economy/quest_rewards.json is missing"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Path), Opts);
            var r = doc.RootElement;
            if (r.TryGetProperty("xp", out var xp)) foreach (var kv in xp.EnumerateObject()) XpSize[kv.Name] = (float)kv.Value.GetDouble();
            MarksByKind.Clear();
            if (r.TryGetProperty("marksByKindDefault", out var mk)) foreach (var kv in mk.EnumerateObject()) MarksByKind[kv.Name] = kv.Value.GetString() ?? "";
            if (r.TryGetProperty("fightBonus", out var fb)) FightBonus = (float)fb.GetDouble();
            if (r.TryGetProperty("companionTrustDefault", out var ct))
            {
                if (ct.TryGetProperty("lantern", out var l)) TrustLantern = l.GetInt32();
                if (ct.TryGetProperty("iron", out var i)) TrustIron = i.GetInt32();
            }
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException) { errs.Add("quest rewards: " + ex.Message); }
        const string wo = "res://data/economy/work_orders.json";
        if (Godot.FileAccess.FileExists(wo))
            try
            {
                using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(wo), Opts);
                if (doc.RootElement.TryGetProperty("payByAct", out var p))
                    foreach (var (size, key) in new[] { ("S", "small"), ("M", "medium"), ("L", "large") })
                        if (p.TryGetProperty(key, out var a) && a.ValueKind == JsonValueKind.Array) PayByAct[size] = a.EnumerateArray().Select(x => x.GetInt32()).ToArray();
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException) { errs.Add("quest rewards: work_orders.json " + ex.Message); }
        return errs;
    }

    static void Ensure() { if (!_loaded) Load(); }

    /// <summary>Reads a quest file's "reward" object. Problems go to errors (unknown item, companion or group).</summary>
    public static Reward Parse(JsonElement r, string where, List<string> errors)
    {
        var w = new Reward();
        if (r.ValueKind != JsonValueKind.Object) return w;
        string SizeOrNumber(JsonElement v) => v.ValueKind == JsonValueKind.Number ? v.GetInt32().ToString() : v.GetString() ?? "";
        if (r.TryGetProperty("xp", out var xp)) w.Xp = SizeOrNumber(xp);
        if (r.TryGetProperty("marks", out var mk)) w.Marks = SizeOrNumber(mk);
        void Map(string key, Dictionary<string, int> into)
        {
            if (!r.TryGetProperty(key, out var v)) return;
            if (v.ValueKind == JsonValueKind.Array) { foreach (var x in v.EnumerateArray()) into[x.GetString() ?? ""] = 1; return; }
            if (v.ValueKind == JsonValueKind.Object) foreach (var kv in v.EnumerateObject()) into[kv.Name] = kv.Value.ValueKind == JsonValueKind.Number ? kv.Value.GetInt32() : 1;
        }
        Map("items", w.Items); Map("trust", w.Trust); Map("standing", w.Standing);
        foreach (var s in new[] { w.Xp, w.Marks }) if (s.Length > 0 && s is not ("S" or "M" or "L") && !int.TryParse(s, out _)) errors.Add($"{where}: reward size \"{s}\" must be S, M, L or a number");
        foreach (var c in w.Trust.Keys) if (!CompanionRules.Ids.Contains(c.Split('.')[0]) || (c.Contains('.') && c.Split('.')[1] is not ("lantern" or "iron"))) errors.Add($"{where}: reward trust \"{c}\" is not a companion (or companion.lantern / .iron)");
        foreach (var g in w.Standing.Keys) if (!Standing.Known(g)) errors.Add($"{where}: reward standing \"{g}\" is not a group");
        return w;
    }

    static int ActIndex(string act) => act switch { "1" => 0, "2" => 1, "3" => 2, "4" => 3, "5" or "epilogue" => 4, _ => 0 };

    public static int MarksFor(QuestData q, string act)
    {
        Ensure();
        string m = q.Reward.Marks.Length > 0 ? q.Reward.Marks : MarksByKind.GetValueOrDefault(q.Kind, "");
        int marks = int.TryParse(m, out int n) ? n : PayByAct.TryGetValue(m, out var row) ? row[Math.Min(ActIndex(act), row.Length - 1)] : 0;
        if (marks > 0 && HasFight(q)) marks = (int)Math.Round(marks * (1f + FightBonus));
        return marks;
    }

    public static float XpFor(QuestData q) { Ensure(); return float.TryParse(q.Reward.Xp, out float n) ? n : XpSize.GetValueOrDefault(q.Reward.Xp, 0f); }

    public static bool HasFight(QuestData q) => q.Steps.Any(s => s.Done.Any(c => c.Split('|').Any(x => x.Trim().StartsWith("fight:"))));

    /// <summary>The companion a quest belongs to: kind companion, and the id is q_comp_&lt;companion&gt;_... or the giver.</summary>
    public static string CompanionOf(QuestData q)
    {
        if (q.Kind != "companion") return "";
        return CompanionRules.Ids.FirstOrDefault(c => q.Id.Contains("_" + c + "_") || q.Id.EndsWith("_" + c) || string.Equals(q.Giver, c, StringComparison.OrdinalIgnoreCase)) ?? "";
    }

    /// <summary>Pays a finished quest once (flag quest.&lt;id&gt;.paid). Returns the lines paid.</summary>
    public static List<string> Pay(QuestData q)
    {
        var lines = new List<string>();
        if (q == null) return lines;
        string flag = "quest." + q.Id + ".paid";
        if (StoryFlags.Has(flag)) return lines;
        StoryFlags.Set(flag);
        float xp = XpFor(q);
        if (xp > 0f && Remiris.Skills.SoulProgress.GrantQuest(q.Id, xp) > 0f) lines.Add($"xp {xp}");
        int marks = MarksFor(q, QuestLog.Act);
        if (marks > 0) { Purse.Earn(marks, "quest " + q.Id); lines.Add($"marks {marks}"); }
        foreach (var (id, n) in q.Reward.Items) if (Items.Known(id)) { Items.Give(id, n); lines.Add($"item {id} x{n}"); }
        var trust = new Dictionary<string, int>(q.Reward.Trust);
        string own = CompanionOf(q);
        if (own.Length > 0 && !trust.Keys.Any(k => k.Split('.')[0] == own)) { trust[own + ".lantern"] = TrustLantern; trust[own + ".iron"] = TrustIron; }
        foreach (var (key, n) in trust)
        {
            var parts = key.Split('.');
            foreach (var track in parts.Length > 1 ? new[] { parts[1] } : new[] { "lantern", "iron" }) CompanionRules.AddTrack(parts[0], track, n);
            lines.Add($"trust {key} {n:+#;-#;0}");
        }
        foreach (var (g, n) in q.Reward.Standing) { Standing.Add(g, n); lines.Add($"standing {g} {n:+#;-#;0}"); }
        if (lines.Count > 0) Paid?.Invoke(q.Id, lines);
        return lines;
    }

    public static List<string> Validate()
    {
        var errs = Load();
        if (XpSize.GetValueOrDefault("L") < XpSize.GetValueOrDefault("M") || XpSize.GetValueOrDefault("M") < XpSize.GetValueOrDefault("S")) errs.Add("quest rewards: xp sizes must grow S < M < L");
        foreach (var k in MarksByKind.Keys) if (!QuestData.Kinds.Contains(k)) errs.Add($"quest rewards: marksByKindDefault names unknown kind {k}");
        // round trip: a companion fight quest pays marks with the fight bonus, the companion's trust, once only
        var snap = StoryFlags.All.ToList();
        string act0 = QuestLog.Act;
        try
        {
            QuestLog.Act = "2";
            var q = new QuestData { Id = "q_comp_kaelin_selftest", Kind = "companion" };
            q.Reward.Marks = "M";
            q.Steps.Add(new QuestData.Step("hunt", "test", new[] { "fight:enc_selftest" }, ""));
            int before = Purse.Marks, trust0 = CompanionRules.Track("kaelin", "lantern");
            var lines = Pay(q);
            int want = (int)Math.Round(PayByAct["M"][1] * (1f + FightBonus));
            if (Purse.Marks - before != want) errs.Add($"quest rewards: paid {Purse.Marks - before} marks, expected {want}");
            if (CompanionRules.Track("kaelin", "lantern") - trust0 != Math.Min(TrustLantern, CompanionRules.TrackCap - trust0)) errs.Add("quest rewards: the companion's own quest did not pay trust");
            if (Pay(q).Count != 0) errs.Add("quest rewards: a quest paid twice");
            if (lines.Count == 0) errs.Add("quest rewards: nothing was paid");
        }
        finally { StoryFlags.Load(snap); QuestLog.Act = act0; }
        return errs;
    }
}
