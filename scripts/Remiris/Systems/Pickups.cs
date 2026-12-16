using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.Systems;

/// <summary>Every pickup is useful (Oriid direct 12/02; card 12/03). Turns the raw names gathering nodes and hunts give
/// (ecology.json) into real items: hides into the smith's hide tiers, coin drops into marks, the rest into items.json rows
/// (forage heals, sell goods, vanity trophies). Forage heals are eaten from the pack (D-pad up with no bandage).
/// Data: data/economy/pickups.json [DRAFT - Claude].</summary>
public static class Pickups
{
    public const string DataPath = "res://data/economy/pickups.json";
    public sealed record Heal(float Hp, float Stamina, float Energy);
    static readonly Dictionary<string, string> _alias = new();
    static readonly Dictionary<string, int> _marks = new();
    static readonly Dictionary<string, Heal> _heal = new();
    static bool _loaded;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true;
        _alias.Clear(); _marks.Clear(); _heal.Clear();
        if (!FileAccess.FileExists(DataPath)) { errs.Add($"{DataPath}: missing"); return errs; }
        string text = string.Join("\n", FileAccess.GetFileAsString(DataPath).Split('\n').Where(l => !l.TrimStart().StartsWith("//")));
        var v = Json.ParseString(text);
        if (v.VariantType != Variant.Type.Dictionary) { errs.Add($"{DataPath}: unreadable"); return errs; }
        var d = v.AsGodotDictionary();
        if (d.ContainsKey("alias")) foreach (var kv in d["alias"].AsGodotDictionary()) _alias[kv.Key.AsString()] = kv.Value.AsString();
        if (d.ContainsKey("marks")) foreach (var kv in d["marks"].AsGodotDictionary()) _marks[kv.Key.AsString()] = (int)kv.Value.AsDouble();
        if (d.ContainsKey("heal"))
            foreach (var kv in d["heal"].AsGodotDictionary())
            {
                var h = kv.Value.AsGodotDictionary();
                float F(string k) => h.ContainsKey(k) ? (float)h[k].AsDouble() : 0f;
                _heal[kv.Key.AsString()] = new Heal(F("hp"), F("stamina"), F("energy"));
            }
        foreach (var (raw, id) in _alias) if (!Items.Known(id)) errs.Add($"{DataPath}: alias {raw} -> unknown item {id}");
        foreach (var id in _heal.Keys) if (!Items.Known(id)) errs.Add($"{DataPath}: heal {id} has no items.json row");
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[pickups] " + e); }

    /// <summary>The item a raw name becomes ("" when it pays marks instead).</summary>
    public static string Resolve(string raw) { Ensure(); return _marks.ContainsKey(raw) ? "" : _alias.TryGetValue(raw, out var id) ? id : raw; }

    /// <summary>Give one raw pickup. Returns what the player got, in words.</summary>
    public static string Give(string raw, int n = 1)
    {
        Ensure();
        if (_marks.TryGetValue(raw, out var m)) { Purse.Earn(m * n, "pickup." + raw); return $"{m * n} marks"; }
        string id = Resolve(raw);
        Items.Give(id, n);
        if (id.StartsWith("trophy_")) StoryFlags.Set("found." + id);
        return Items.Get(id)?.Name ?? id.Replace('_', ' ');
    }

    public static Heal HealOf(string id) { Ensure(); return _heal.TryGetValue(id ?? "", out var h) ? h : null; }

    /// <summary>The forage heal in the pack that heals most, or "".</summary>
    public static string BestHeal()
    {
        Ensure();
        return _heal.Where(kv => kv.Value.Hp > 0f && Items.Count(kv.Key) > 0).OrderByDescending(kv => kv.Value.Hp).Select(kv => kv.Key).FirstOrDefault() ?? "";
    }

    /// <summary>Tests: empty the pack of forage heals.</summary>
    public static void ClearHeals() { Ensure(); foreach (var id in _heal.Keys) while (Items.Count(id) > 0) Items.Take(id); }

    /// <summary>Eat one forage heal from the pack. Null when there is none.</summary>
    public static Heal Eat(string id)
    {
        var h = HealOf(id);
        if (h == null || !Items.Take(id)) return null;
        Remiris.Playtest.PlaytestLog.Ev("pickup.eat", ("item", id));
        StoryFlags.Set("achievement.forage");
        Remiris.Audio.SoundFeel.Shop("eat", true);   // sound feel 12/16: the bite
        return h;
    }
}
