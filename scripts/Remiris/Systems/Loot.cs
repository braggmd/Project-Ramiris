using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Remiris.AI;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] quests thread 12/04: what foes drop (data/economy/drop_tables.json, built by tools/gen_loot.py).
/// A foe's drops go straight to the pack when it falls (no corpse search; a minor call, noted in the vault). Only the
/// Cult carries a purse, so only cult kinds drop marks. Keys: the foe's kind (the "kind" meta a stage sets, else its def
/// id), a Hulk by its left hand (thrall_hulk.empty / .claw / .shield from the "hulk_hand" meta), a Binder marked "boss"
/// as the nest queen. A named Warden captain ("captain" meta: ysgar, hessa, korrund) drops its mark once, when it finally
/// falls. The region adds a small extra. Shards grade up with the act.
/// Also hands out the labyrinths' rewards: the Keeper's weapon, the King's Trial armour and the Proving keepsake.</summary>
public static class Loot
{
    public const string DataPath = "res://data/economy/drop_tables.json";
    public const string GivenPrefix = "loot.given.";
    public sealed record Row(string Item, float Chance, int Lo, int Hi, int FromAct);
    public sealed record Table(int[] Marks, List<Row> Rows);
    public sealed record Drop(string Key, int Marks, List<(string Item, int Count)> Items);

    public static readonly Dictionary<string, Table> Foes = new();
    public static readonly Dictionary<string, string> Captains = new();
    public static readonly Dictionary<string, Row> RegionExtras = new();
    public static readonly Dictionary<string, string> LabyrinthRewards = new();   // flag -> item
    public static string[] ShardGradeByAct = { "chip", "chip", "cut", "cut", "flawless" };
    public static int BossRolls = 2;
    /// <summary>Off: no drops (tests that count items turn it off).</summary>
    public static bool Enabled = true;
    public static Random Rng = new();
    public static event Action<Drop> Dropped;
    public static Drop Last { get; private set; }
    static bool _loaded, _installed;

    internal static void Ensure() { if (!_loaded) Load(); }

    public static List<string> Load(string path = DataPath)
    {
        var errs = new List<string>();
        _loaded = true;
        Foes.Clear(); Captains.Clear(); RegionExtras.Clear(); LabyrinthRewards.Clear();
        if (!Godot.FileAccess.FileExists(path)) { errs.Add("loot: " + path + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
            var r = doc.RootElement;
            var ru = r.GetProperty("rules");
            BossRolls = ru.GetProperty("bossRolls").GetInt32();
            ShardGradeByAct = ru.GetProperty("shardGradeByAct").EnumerateArray().Select(x => x.GetString() ?? "chip").ToArray();
            foreach (var f in r.GetProperty("foes").EnumerateObject())
            {
                int[] marks = f.Value.GetProperty("marks").ValueKind == JsonValueKind.Array ? f.Value.GetProperty("marks").EnumerateArray().Select(x => x.GetInt32()).ToArray() : null;
                Foes[f.Name] = new Table(marks, f.Value.GetProperty("rows").EnumerateArray().Select(ReadRow).ToList());
            }
            foreach (var c in r.GetProperty("captains").EnumerateObject()) Captains[c.Name] = c.Value.GetProperty("item").GetString() ?? "";
            foreach (var x in r.GetProperty("regionExtras").EnumerateObject()) RegionExtras[x.Name] = ReadRow(x.Value);
            foreach (var l in r.GetProperty("labyrinthRewards").EnumerateObject())
                foreach (var kv in l.Value.EnumerateObject()) LabyrinthRewards[kv.Name] = kv.Value.GetString() ?? "";
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("loot: " + ex.Message); }
        return errs;
    }

    static Row ReadRow(JsonElement e)
    {
        var c = e.GetProperty("count").EnumerateArray().Select(x => x.GetInt32()).ToArray();
        return new Row(e.GetProperty("item").GetString() ?? "", (float)e.GetProperty("chance").GetDouble(), c[0], c[^1],
            e.TryGetProperty("fromAct", out var fa) ? fa.GetInt32() : 1);
    }

    // ---------------------------------------------------------------- keys and rolls
    /// <summary>The table a body rolls on.</summary>
    public static string KeyOf(string kind, string hand = "", bool boss = false)
    {
        Ensure();
        if (string.IsNullOrEmpty(kind)) return "";
        if (kind.StartsWith("thrall_hulk_")) { hand = kind["thrall_hulk_".Length..]; kind = "thrall_hulk"; }
        if (kind == "thrall_hulk") return "thrall_hulk." + (hand is "claw" or "shield" ? hand : "empty");
        if (kind == "binder" && boss) return "binder_queen";
        if (Foes.ContainsKey(kind)) return kind;
        if (kind.StartsWith("beast")) return "beast";
        if (kind.StartsWith("cult")) return "cultist";
        return kind.StartsWith("thrall") ? "thrall" : "";
    }

    /// <summary>A shard row names the chip; the act grades it up.</summary>
    public static string Graded(string item, int act)
    {
        if (!item.Contains("_shard_")) return item;
        string grade = ShardGradeByAct[Math.Clamp(act - 1, 0, ShardGradeByAct.Length - 1)];
        string id = item[..(item.LastIndexOf('_') + 1)] + grade;
        return Items.Known(id) ? id : item;
    }

    /// <summary>12/04 NG+ loot: each later life drops a little more (chance x1.1 a run, marks x1.08 a run, both to run 5) and
    /// from run 2 shards come one grade finer. The foes are tougher too (ngplus.json scaling), so it pays for itself.</summary>
    public static Func<int> RunNow = () => DifficultyRows.Run;
    public static float ChanceMult(int run) => 1f + 0.1f * Math.Clamp(run, 0, 5);
    public static float MarksMult(int run) => 1f + 0.08f * Math.Clamp(run, 0, 5);

    public static Drop Roll(string key, int act, string region = "", bool boss = false, string captain = "")
    {
        Ensure();
        int run = RunNow?.Invoke() ?? 0;
        var got = new List<(string, int)>();
        int marks = 0;
        if (Foes.TryGetValue(key, out var t))
        {
            int rolls = boss ? BossRolls : 1;
            for (int n = 0; n < rolls; n++)
            {
                if (t.Marks != null) { int top = t.Marks[Math.Clamp(act - 1, 0, t.Marks.Length - 1)]; marks += (int)MathF.Round(Rng.Next(top / 2, top + 1) * MarksMult(run)); }
                foreach (var r in t.Rows) Try(r, act, got, run);
            }
        }
        if (region.Length > 0 && RegionExtras.TryGetValue(region, out var ex)) Try(ex, act, got, run);
        if (captain.Length > 0 && Captains.TryGetValue(captain, out var cap) && !StoryFlags.Has(GivenPrefix + cap)) { StoryFlags.Set(GivenPrefix + cap); got.Add((cap, 1)); }
        return new Drop(key, marks, got.GroupBy(x => x.Item1).Select(g => (g.Key, g.Sum(x => x.Item2))).ToList());
    }

    static void Try(Row r, int act, List<(string, int)> got, int run = 0)
    {
        if (act < r.FromAct || Rng.NextDouble() >= Math.Min(1f, r.Chance * ChanceMult(run))) return;
        got.Add((Graded(r.Item, act + (run >= 2 ? 1 : 0)), Rng.Next(r.Lo, r.Hi + 1)));
    }

    /// <summary>Put a drop in the pack and the purse.</summary>
    public static void Give(Drop d)
    {
        if (d == null) return;
        if (d.Marks > 0) Purse.Earn(d.Marks, "loot " + d.Key);
        foreach (var (item, n) in d.Items) Items.Give(item, n);
        Last = d;
        if (d.Marks > 0 || d.Items.Count > 0) Dropped?.Invoke(d);
    }

    /// <summary>The line the player reads ("Taken: 2 Binder Chitin, 14 marks").</summary>
    public static string Line(Drop d)
    {
        if (d == null || d.Marks == 0 && d.Items.Count == 0) return "";
        var parts = d.Items.Select(x => (x.Count > 1 ? x.Count + " " : "") + (Items.Get(x.Item)?.Name ?? x.Item)).ToList();
        if (d.Marks > 0) parts.Add($"{d.Marks} marks");
        return "Taken: " + string.Join(", ", parts);
    }

    // ---------------------------------------------------------------- the hooks
    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Remiris.Characters.HealthComponent.AnyDeath += (h, src) => OnDeath(h?.GetParent() as EnemyAI);
        StoryFlags.FlagSet += OnFlag;
    }

    static string Meta(Godot.Node n, string k) => n.HasMeta(k) ? n.GetMeta(k).AsString() : "";

    static void OnDeath(EnemyAI e)
    {
        if (!Enabled || e == null || e.Def == null || e.Tag.StartsWith("test")) return;
        string kind = Meta(e, "kind"); if (kind.Length == 0) kind = e.Def.Id;
        bool boss = Meta(e, "boss") == "true";
        var d = Roll(KeyOf(kind, Meta(e, "hulk_hand"), boss), Bounties.Act, Bounties.RegionHere(), boss, Meta(e, "captain"));
        Give(d);
        string line = Line(d);
        if (line.Length > 0 && e.GetTree()?.GetFirstNodeInGroup("player") is Remiris.Player.PlayerController p) p.Post(line);
    }

    /// <summary>A labyrinth step's reward: once per item.</summary>
    static void OnFlag(string f)
    {
        if (f == null || !f.StartsWith(Labyrinths.Prefix)) return;
        Ensure();
        if (LabyrinthRewards.TryGetValue(f, out var item) && !StoryFlags.Has(GivenPrefix + item)) { StoryFlags.Set(GivenPrefix + item); Items.Give(item, 1); }
    }

    // ---------------------------------------------------------------- the checks
    public static List<string> Validate()
    {
        var errs = Load();
        foreach (var (k, t) in Foes) foreach (var r in t.Rows) if (!Items.Known(r.Item)) errs.Add($"loot: {k} drops unknown item {r.Item}");
        foreach (var (k, r) in RegionExtras) if (!Items.Known(r.Item)) errs.Add($"loot: region {k} extra {r.Item} is unknown");
        foreach (var (c, it) in Captains) if (!Items.Known(it)) errs.Add($"loot: captain {c} item {it} is unknown");
        foreach (var hand in new[] { "empty", "claw", "shield" }) if (!Foes.ContainsKey("thrall_hulk." + hand)) errs.Add($"loot: no table for the {hand} Hulk");
        foreach (var l in Labyrinths.All)
            foreach (var step in new[] { "keeper", "trial", "proving" })
            {
                string flag = Labyrinths.Prefix + l.Id + "." + step;
                if (!LabyrinthRewards.TryGetValue(flag, out var it) || !Items.Known(it)) errs.Add($"loot: {flag} gives nothing");
                else if (Items.Get(it) is { } d && !d.Unsellable) errs.Add($"loot: labyrinth reward {it} must be unsellable");
            }
        foreach (var (k, t) in Foes)
            if (t.Marks != null && !(k.StartsWith("cult") || k is "handler" or "raider")) errs.Add($"loot: {k} carries no purse, it cannot drop marks");
        return errs;
    }
}
