using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// Inventory (OPTION, systems thread 12/02; data/items/items.json from the Items, companions, travel and saves doc).
/// Counts live in world values ws.inv.&lt;id&gt;=n, so they save and load with the run and need no new save field. While
/// the count is above zero the plain flag item.&lt;id&gt; is also set, so QuestCheck's existing item.&lt;id&gt; read keeps
/// working; <see cref="Check"/> answers "has:&lt;id&gt;" and "has:&lt;id&gt;:&lt;n&gt;" for quest and dialogue conditions.
/// Stacks follow items.json "stack" (1 = unique). Key and quest items can never be sold or dropped.
/// </summary>
public static class Items
{
    public const string DataPath = "res://data/items/items.json";
    public const string CountPrefix = "inv.", FlagPrefix = "item.";

    public sealed class Def
    {
        public string Id, Name, Kind, Group = "";
        public int Price, Stack = 1;
        public float Weight;
        public bool QuestItem, NoSale;
        public int NgPlusRun;
        /// <summary>12/04 loot (data/items/loot_items.json): worn slot ("body", "trinket"), body armour's guard, the act it
        /// is meant for, what it does, where it comes from, and whether only a fence will buy it.</summary>
        public string Slot = "", Does = "", Source = "";
        /// <summary>A weapon's family (slash, pierce, jab, blunt); FromLoot = read from loot_items.json (its weapons get a grid twin, see ItemDatabase).</summary>
        public string Family = "";
        public bool FromLoot;
        public float Guard;
        public int Act;
        public bool FenceOnly;
        public bool Unsellable => QuestItem || NoSale || Kind == "key";
    }

    static Dictionary<string, Def> _defs;
    public static event Action<string, int> Changed;   // (id, new count)

    public static IReadOnlyDictionary<string, Def> Defs { get { Ensure(); return _defs; } }

    static void Ensure() { if (_defs == null) foreach (var e in Load()) GD.PushWarning("[items] " + e); }

    /// <summary>12/04: more item files read after items.json (the loot thread's foe materials, armour, labyrinth rewards).</summary>
    public static readonly string[] ExtraPaths = { "res://data/items/loot_items.json" };

    public static List<string> Load()
    {
        var errs = new List<string>();
        _defs = new();
        if (!FileAccess.FileExists(DataPath)) { errs.Add($"{DataPath}: missing (items work, but every id is unknown)"); return errs; }
        ReadFile(DataPath, errs);
        foreach (var x in ExtraPaths) if (FileAccess.FileExists(x)) ReadFile(x, errs, loot: true);
        return errs;
    }

    static void ReadFile(string DataPath, List<string> errs, bool loot = false)
    {
        var v = Json.ParseString(string.Join("\n", FileAccess.GetFileAsString(DataPath).Split('\n').Where(l => !l.TrimStart().StartsWith("//"))));
        if (v.VariantType != Variant.Type.Dictionary || !v.AsGodotDictionary().ContainsKey("items")) { errs.Add($"{DataPath}: no items list"); return; }
        foreach (var row in v.AsGodotDictionary()["items"].AsGodotArray())
        {
            var o = row.AsGodotDictionary();
            string S(string k) => o.ContainsKey(k) && o[k].VariantType != Variant.Type.Nil ? o[k].AsString() : "";
            var d = new Def
            {
                Id = S("id"),
                Name = ItemText.Name(S("id"), S("name")),
                Kind = S("kind"),
                Group = S("group"),
                Price = o.ContainsKey("price") && o["price"].VariantType is Variant.Type.Int or Variant.Type.Float ? (int)o["price"].AsDouble() : 0,
                Stack = o.ContainsKey("stack") && o["stack"].VariantType is Variant.Type.Int or Variant.Type.Float ? Math.Max(1, (int)o["stack"].AsDouble()) : 1,
                Weight = o.ContainsKey("weight") && o["weight"].VariantType is Variant.Type.Int or Variant.Type.Float ? (float)o["weight"].AsDouble() : 0f,
                QuestItem = o.ContainsKey("questItem") && o["questItem"].AsBool(),
                NoSale = o.ContainsKey("unsellable") && o["unsellable"].AsBool(),
                NgPlusRun = o.ContainsKey("ngplusRun") && o["ngplusRun"].VariantType is Variant.Type.Int or Variant.Type.Float ? (int)o["ngplusRun"].AsDouble() : 0,
                Slot = S("slot"), Does = S("does"), Source = S("source"), Family = S("family"), FromLoot = loot,
                Guard = o.ContainsKey("guard") && o["guard"].VariantType is Variant.Type.Int or Variant.Type.Float ? (float)o["guard"].AsDouble() : 0f,
                Act = o.ContainsKey("act") && o["act"].VariantType is Variant.Type.Int or Variant.Type.Float ? (int)o["act"].AsDouble() : 0,
                FenceOnly = o.ContainsKey("fenceOnly") && o["fenceOnly"].AsBool(),
            };
            if (d.Id == "") { errs.Add($"{DataPath}: an item has no id"); continue; }
            if (!_defs.TryAdd(d.Id, d)) errs.Add($"{DataPath}: item {d.Id} is listed twice");
            if (d.Price < 0) errs.Add($"{DataPath}: {d.Id} has a negative price");
        }
    }

    public static Def Get(string id) { Ensure(); return _defs.TryGetValue(id ?? "", out var d) ? d : null; }
    public static bool Known(string id) => Get(id) != null;

    public static int Count(string id) => WorldState.GetInt(CountPrefix + id);
    public static bool Has(string id, int n = 1) => Count(id) >= n;

    /// <summary>Adds up to n (a stack caps it). Returns how many were actually added. Unknown ids are added with a
    /// warning, so story items not yet in items.json still work.</summary>
    public static int Give(string id, int n = 1)
    {
        if (string.IsNullOrEmpty(id) || n <= 0) return 0;
        var d = Get(id);
        if (d == null) GD.PushWarning($"[items] {id} is not in items.json");
        int cap = d?.Stack ?? 99, have = Count(id);
        int add = Math.Min(n, Math.Max(0, cap - have));
        if (add > 0) Set(id, have + add);
        return add;
    }

    /// <summary>Removes n if the player has them all; otherwise changes nothing and returns false.</summary>
    public static bool Take(string id, int n = 1)
    {
        if (n <= 0) return true;
        int have = Count(id);
        if (have < n) return false;
        Set(id, have - n);
        return true;
    }

    static void Set(string id, int n)
    {
        if (n > 0) { WorldState.Set(CountPrefix + id, n); StoryFlags.Set(FlagPrefix + id); }
        else { StoryFlags.ClearPrefix(WorldState.ValuePrefix + CountPrefix + id + "="); StoryFlags.Clear(FlagPrefix + id); }
        Changed?.Invoke(id, n);
    }

    /// <summary>Everything carried: (id, count).</summary>
    public static IEnumerable<(string Id, int Count)> All()
    {
        string head = WorldState.ValuePrefix + CountPrefix;
        foreach (var f in StoryFlags.All.ToList())
        {
            if (!f.StartsWith(head)) continue;
            int eq = f.IndexOf('=');
            if (eq < 0 || !int.TryParse(f[(eq + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) || n <= 0) continue;
            yield return (f[head.Length..eq], n);
        }
    }

    public static float CarriedWeight() => All().Sum(x => (Get(x.Id)?.Weight ?? 0f) * x.Count);

    /// <summary>Clears the pack (a New Game+ rebirth, or a test). Key items go too: the world resets.</summary>
    public static void Clear()
    {
        foreach (var (id, _) in All().ToList()) Set(id, 0);
    }

    /// <summary>A quest or dialogue condition: "has:&lt;id&gt;" or "has:&lt;id&gt;:&lt;n&gt;" (and "!has:..."). Anything else
    /// returns null, so the caller can fall through to its own checks.</summary>
    public static bool? Check(string cond)
    {
        if (string.IsNullOrEmpty(cond)) return null;
        bool not = cond.StartsWith("!");
        var c = not ? cond[1..] : cond;
        if (!c.StartsWith("has:")) return null;
        var parts = c[4..].Split(':');
        int n = parts.Length > 1 && int.TryParse(parts[1], out var x) ? x : 1;
        bool r = Has(parts[0], n);
        return not ? !r : r;
    }

    public static List<string> Validate()
    {
        var errs = Load();
        // KI-11: every New Game+ fresh item has a row here (gen/gen_ngplus_items.py)
        const string NgPath = "res://data/progression/ngplus.json";
        if (FileAccess.FileExists(NgPath))
        {
            var ng = Json.ParseString(FileAccess.GetFileAsString(NgPath));
            if (ng.VariantType == Variant.Type.Dictionary && ng.AsGodotDictionary().TryGetValue("freshPerRun", out var fr))
                foreach (var run in fr.AsGodotDictionary()["runs"].AsGodotArray())
                    foreach (var x in run.AsGodotDictionary()["items"].AsGodotArray())
                    {
                        string id = x.AsGodotDictionary()["id"].AsString();
                        var d = _defs.GetValueOrDefault(id);
                        if (d == null) errs.Add($"items: New Game+ item {id} has no row in items.json");
                        else if (d.NgPlusRun != (int)run.AsGodotDictionary()["run"].AsDouble()) errs.Add($"items: {id} arrives in the wrong New Game+ run");
                    }
        }
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.Clear();
            var stack = _defs.Values.FirstOrDefault(d => d.Stack > 1);
            var unique = _defs.Values.FirstOrDefault(d => d.Stack == 1);
            if (stack != null)
            {
                int got = Give(stack.Id, stack.Stack + 5);
                if (got != stack.Stack) errs.Add($"items self-test: {stack.Id} should cap at {stack.Stack}, gave {got}");
                if (Check($"has:{stack.Id}:{stack.Stack}") != true || !StoryFlags.Has(FlagPrefix + stack.Id)) errs.Add("items self-test: has: or the item. flag did not follow a give");
                if (Take(stack.Id, stack.Stack + 1)) errs.Add("items self-test: took more than the player had");
                Take(stack.Id, stack.Stack);
                if (StoryFlags.Has(FlagPrefix + stack.Id) || Check("!has:" + stack.Id) != true) errs.Add("items self-test: the item. flag stayed after the last one was taken");
            }
            if (unique != null && (Give(unique.Id) != 1 || Give(unique.Id) != 0)) errs.Add($"items self-test: unique {unique.Id} stacked");
            Clear();
            if (All().Any()) errs.Add("items self-test: Clear left items behind");
        }
        finally { StoryFlags.Load(saved); }
        return errs;
    }
}
