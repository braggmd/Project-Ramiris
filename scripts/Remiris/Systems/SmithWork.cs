using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] quests thread 12/04: the smith's work with foe parts (data/economy/smith_work.json, built by
/// tools/gen_smith_work.py). Oriid's card 12/03: no crafting, so foe parts are not made into things: the smith works one
/// part into one weapon or body armour (Hulk shell plates riveted on, a Warden's honour cord knotted at the grip). One
/// work an item; a new work replaces the old and the old part is lost. "damage" and "guard" apply through Growth; every
/// other effect is a named number combat reads with <see cref="Value"/> (the weapon in hand) or <see cref="WornValue"/>
/// (a seat's body armour). Kept in the world state (smith.work.&lt;item&gt;), so it rides in saves and NG+ carries it.</summary>
public static class SmithWork
{
    public const string DataPath = "res://data/economy/smith_work.json";
    public const string Key = "smith.work.";
    public sealed record Work(string Id, string Line, string Name, IReadOnlyDictionary<string, int> Parts, int Marks, int FromAct,
        IReadOnlyDictionary<string, float> Effects, string Text);
    public static readonly Dictionary<string, Work> All = new();
    public static readonly Dictionary<string, string> EffectWords = new();
    public static event Action<string, string> Worked;   // (item, work)
    static bool _loaded;

    internal static void Ensure() { if (!_loaded) Load(); }

    public static List<string> Load(string path = DataPath)
    {
        var errs = new List<string>();
        _loaded = true; All.Clear(); EffectWords.Clear();
        if (!Godot.FileAccess.FileExists(path)) { errs.Add("smith work: " + path + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
            var r = doc.RootElement;
            foreach (var e in r.GetProperty("effects").EnumerateObject()) EffectWords[e.Name] = e.Value.GetString() ?? "";
            foreach (var w in r.GetProperty("works").EnumerateArray())
            {
                var x = new Work(w.GetProperty("id").GetString() ?? "", w.GetProperty("line").GetString() ?? "", w.GetProperty("name").GetString() ?? "",
                    w.GetProperty("parts").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32()), w.GetProperty("marks").GetInt32(),
                    w.GetProperty("fromAct").GetInt32(), w.GetProperty("effects").EnumerateObject().ToDictionary(p => p.Name, p => (float)p.Value.GetDouble()),
                    w.GetProperty("text").GetString() ?? "");
                All[x.Id] = x;
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("smith work: " + ex.Message); }
        return errs;
    }

    public static Work Get(string id) { Ensure(); return All.TryGetValue(id ?? "", out var w) ? w : null; }

    /// <summary>The line an item takes work on: "weapon" (any weapon, hands' grid or pack), "armour" (body armour), "" none.</summary>
    public static string LineOf(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return "";
        if (Items.Get(itemId) is { } d) return d.Slot == "body" ? "armour" : d.Kind == "weapon" ? "weapon" : "";
        if (Remiris.Items.ItemDatabase.Has(itemId))
            return Remiris.Items.ItemDatabase.Get(itemId).Category switch
            {
                Remiris.Items.ItemCategory.Weapon => "weapon",
                Remiris.Items.ItemCategory.Apparel => "armour",
                _ => "",
            };
        return "";
    }

    public static string On(string itemId) => string.IsNullOrEmpty(itemId) ? "" : WorldState.Get(Key + itemId);
    public static Work WorkOn(string itemId) => Get(On(itemId));

    public static float Value(string itemId, string effect) => WorkOn(itemId) is { } w && w.Effects.TryGetValue(effect, out var v) ? v : 0f;
    public static float DamageMult(string itemId) => 1f + Value(itemId, "damage");
    /// <summary>An effect from the body armour a seat wears.</summary>
    public static float WornValue(string effect, int seat = 0) => Value(Growth.WornOf(seat), effect);

    /// <summary>The works this item can take now (its line, open by this act).</summary>
    public static List<Work> For(string itemId, int act)
    {
        Ensure();
        string line = LineOf(itemId);
        return line.Length == 0 ? new() : All.Values.Where(w => w.Line == line && w.FromAct <= act).ToList();
    }

    /// <summary>What is missing for this work, in words ("" = the player can pay).</summary>
    public static string Missing(string itemId, string workId, int act)
    {
        var w = Get(workId);
        if (w == null) return "Garrow doesn't know that work.";
        if (w.Line != LineOf(itemId)) return w.Line == "weapon" ? "That work goes on a weapon." : "That work goes on body armour.";
        if (act < w.FromAct) return "Garrow can't do that work yet.";
        if (On(itemId) == workId) return "It's already worked that way.";
        var need = new List<string>();
        int marks = Price(w);
        if (!Purse.CanPay(marks)) need.Add($"{marks - Purse.Marks} more marks");
        foreach (var (id, n) in w.Parts) if (Items.Count(id) < n) need.Add($"{n - Items.Count(id)} {Items.Get(id)?.Name ?? id}");
        return need.Count == 0 ? "" : "Needs " + string.Join(", ", need) + ".";
    }

    public static int Price(Work w) => w == null ? 0 : (int)Math.Round(w.Marks * (Smith.PriceMult?.Invoke() ?? 1f));

    /// <summary>Pay the parts and marks and work it in. Changes nothing and returns false if anything is short.</summary>
    public static bool TryWork(string itemId, string workId, int act, out string why)
    {
        why = Missing(itemId, workId, act);
        if (why.Length > 0) return false;
        var w = Get(workId);
        if (!Purse.Pay(Price(w), "smith.work." + itemId)) { why = "Not enough marks."; return false; }
        foreach (var (id, n) in w.Parts) Items.Take(id, n);
        WorldState.Set(Key + itemId, workId);
        Remiris.Playtest.PlaytestLog.Ev("smith.work", ("item", itemId), ("work", workId));
        Worked?.Invoke(itemId, workId);
        return true;
    }

    public static List<string> Validate()
    {
        var errs = Load();
        foreach (var w in All.Values)
        {
            if (w.Line is not ("weapon" or "armour")) errs.Add($"smith work: {w.Id} line {w.Line} is neither weapon nor armour");
            foreach (var p in w.Parts.Keys) if (!Items.Known(p)) errs.Add($"smith work: {w.Id} asks for unknown part {p}");
            foreach (var e in w.Effects.Keys) if (!EffectWords.ContainsKey(e)) errs.Add($"smith work: {w.Id} has unknown effect {e}");
            if (w.Marks <= 0 || w.FromAct is < 1 or > 5) errs.Add($"smith work: {w.Id} needs marks and an act 1-5");
            if (w.Effects.TryGetValue("guard", out var g) && w.Line != "armour") errs.Add($"smith work: {w.Id} gives guard to a weapon");
        }
        // every foe part a foe drops feeds the smith somewhere (a work, a grade step, a reforge), unless it's only for sale
        Loot.Ensure();
        var used = All.Values.SelectMany(w => w.Parts.Keys).ToHashSet();
        var parts = Loot.Foes.Values.SelectMany(t => t.Rows).Select(r => r.Item).Where(i => Items.Get(i) is { Kind: "material", FromLoot: true }).Distinct();
        foreach (var p in parts) if (!used.Contains(p) && p != "cult_sigil_ring") errs.Add($"smith work: the foe part {p} feeds no work");
        return errs;
    }
}
