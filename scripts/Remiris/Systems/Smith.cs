using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>Smith upgrades (Oriid's card, 12/03/2026): there is no crafting. Gathered ore, timber and hides, with marks,
/// pay a smith to raise one weapon or armor piece a grade. No recipes: each grade has one price (data/economy/smith.json,
/// [DRAFT - Claude], PROTOTYPE numbers). The grade belongs to the item kind the player carries (smith.grade.&lt;id&gt; in
/// WorldState), so it survives saves and moving the item between hands.</summary>
public static class Smith
{
    public const string DataPath = "res://data/economy/smith.json";
    public const string GradeKey = "smith.grade.";
    public sealed record Step(int Marks, IReadOnlyDictionary<string, int> Materials, IReadOnlyDictionary<string, int> Alt = null)
    {
        /// <summary>12/04 smith work: the materials for this way of paying (alt = the foe-part price, when the step has one).</summary>
        public IReadOnlyDictionary<string, int> Mats(bool alt) => alt && Alt != null ? Alt : Materials;
    }
    public enum Line { Weapon, Armor }

    public static string Name = "Garrow", Role = "Ring smith";
    public static string[] GradeNames = { "Plain", "Honed", "Tempered", "Balanced", "Masterwork", "Storied" };
    public static float DamagePerGrade = 0.12f, GuardPerGrade = 0.08f;
    static readonly Dictionary<Line, List<Step>> _steps = new() { [Line.Weapon] = new(), [Line.Armor] = new() };
    static bool _loaded;

    public static event Action<string, int> Upgraded;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true;
        _steps[Line.Weapon].Clear(); _steps[Line.Armor].Clear();
        if (!FileAccess.FileExists(DataPath)) { errs.Add($"{DataPath}: missing"); return errs; }
        string text = string.Join("\n", FileAccess.GetFileAsString(DataPath).Split('\n').Where(l => !l.TrimStart().StartsWith("//")));
        var v = Json.ParseString(text);
        if (v.VariantType != Variant.Type.Dictionary) { errs.Add($"{DataPath}: unreadable"); return errs; }
        var d = v.AsGodotDictionary();
        if (d.ContainsKey("smith")) { var s = d["smith"].AsGodotDictionary(); if (s.ContainsKey("name")) Name = s["name"].AsString(); if (s.ContainsKey("role")) Role = s["role"].AsString(); }
        if (d.ContainsKey("gradeNames")) GradeNames = d["gradeNames"].AsGodotArray().Select(x => x.AsString()).ToArray();
        foreach (var (key, line) in new[] { ("weapon", Line.Weapon), ("armor", Line.Armor) })
        {
            if (!d.ContainsKey(key)) { errs.Add($"{DataPath}: no {key} steps"); continue; }
            var sec = d[key].AsGodotDictionary();
            if (line == Line.Weapon && sec.ContainsKey("damagePerGrade")) DamagePerGrade = (float)sec["damagePerGrade"].AsDouble();
            if (line == Line.Armor && sec.ContainsKey("guardPerGrade")) GuardPerGrade = (float)sec["guardPerGrade"].AsDouble();
            foreach (var st in sec["steps"].AsGodotArray())
            {
                var sd = st.AsGodotDictionary();
                var mats = new Dictionary<string, int>();
                foreach (var kv in sd["materials"].AsGodotDictionary())
                {
                    string id = kv.Key.AsString();
                    if (Items.Get(id) == null) errs.Add($"{DataPath}: {key} step asks for unknown item {id}");
                    mats[id] = (int)kv.Value.AsDouble();
                }
                Dictionary<string, int> alt = null;
                if (sd.ContainsKey("alt"))
                {
                    alt = new();
                    foreach (var kv in sd["alt"].AsGodotDictionary())
                    {
                        string id = kv.Key.AsString();
                        if (Items.Get(id) == null) errs.Add($"{DataPath}: {key} step alt asks for unknown item {id}");
                        alt[id] = (int)kv.Value.AsDouble();
                    }
                }
                _steps[line].Add(new Step((int)sd["marks"].AsDouble(), mats, alt));
            }
        }
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[smith] " + e); }

    public static int MaxGrade(Line line) { Ensure(); return _steps[line].Count; }
    public static int Grade(string itemId) => string.IsNullOrEmpty(itemId) ? 0 : WorldState.GetInt(GradeKey + itemId);
    public static string GradeName(int g) => GradeNames.Length == 0 ? $"+{g}" : GradeNames[Math.Clamp(g, 0, GradeNames.Length - 1)];
    /// <summary>Weapon damage multiplier for the grade the smith has raised this weapon kind to.</summary>
    public static float DamageMult(string itemId) => 1f + Grade(itemId) * DamagePerGrade;
    /// <summary>Armor: share of incoming damage taken away for this armor kind's grade (0 at Plain).</summary>
    public static float GuardFor(string itemId) => Grade(itemId) * GuardPerGrade;

    public static Line LineOf(Remiris.Items.ItemDefinition d) => d.Category == Remiris.Items.ItemCategory.Apparel ? Line.Armor : Line.Weapon;
    public static bool Upgradable(Remiris.Items.ItemDefinition d) => d != null && (d.Category == Remiris.Items.ItemCategory.Weapon || d.Category == Remiris.Items.ItemCategory.Apparel);

    /// <summary>v9 progression (Systems/Growth): the highest grade this item's quality allows; null = every grade.</summary>
    public static Func<string, Line, int> GradeCap;
    /// <summary>v9 progression: price multiplier on marks (Presence discount); null = 1.</summary>
    public static Func<float> PriceMult;
    public const string FreeKey = "smith.free_grades";
    /// <summary>Grades the smith owes for free (a companion's keepsake at trust 85): the next grade costs no marks.</summary>
    public static int FreeGrades => WorldState.GetInt(FreeKey);
    public static int Cap(string itemId, Line line) { Ensure(); return Math.Min(_steps[line].Count, GradeCap?.Invoke(itemId, line) ?? int.MaxValue); }

    /// <summary>The price of the next grade, or null when the item is at the top grade (or the top its quality allows).</summary>
    public static Step Next(string itemId, Line line)
    {
        Ensure();
        int g = Grade(itemId);
        if (g >= Cap(itemId, line)) return null;
        var st = _steps[line][g];
        int marks = FreeGrades > 0 ? 0 : (int)Math.Round(st.Marks * (PriceMult?.Invoke() ?? 1f));
        return marks == st.Marks ? st : new Step(marks, st.Materials, st.Alt);
    }

    /// <summary>What is missing for the next grade, in words ("" = nothing; the player can pay).</summary>
    public static string Missing(string itemId, Line line, bool alt = false, bool glints = false)
    {
        var st = Next(itemId, line);
        if (st == null) return Grade(itemId) < MaxGrade(line) ? "Its make holds it here. A reforge would let it go higher." : "It can't go any higher.";
        var need = new List<string>();
        if (!Purse.CanPay(st.Marks)) need.Add($"{st.Marks - Purse.Marks} more marks");
        if (glints)
        {   // 12/10 glint sinks: crystal in place of the ore, timber and hide (the marks are still paid)
            int gp = GlintSinks.SmithGlints(line, Grade(itemId));
            if (gp <= 0) return "The smith won't take crystal for this grade.";
            if (Collectibles.Glints < gp) need.Add($"{gp - Collectibles.Glints} more glints");
            return need.Count == 0 ? "" : "Needs " + string.Join(", ", need) + ".";
        }
        if (alt && st.Alt == null) return "There's no other way to pay for this grade.";
        foreach (var (id, n) in st.Mats(alt))
        {
            int have = Items.Count(id);
            if (have < n) need.Add($"{n - have} {Items.Get(id)?.Name ?? id}");
        }
        return need.Count == 0 ? "" : "Needs " + string.Join(", ", need) + ".";
    }

    /// <summary>Materials live in the pack store (Items, gathered and hunted ids). Pay the marks and the materials and raise the grade. Changes nothing and returns false if anything is short.</summary>
    public static bool TryUpgrade(string itemId, Line line, out string why, bool alt = false, bool glints = false)
    {
        why = Missing(itemId, line, alt, glints);
        if (why.Length > 0) return false;
        var st = Next(itemId, line);
        int gp = glints ? GlintSinks.SmithGlints(line, Grade(itemId)) : 0;
        if (!Purse.Pay(st.Marks, "smith." + itemId)) { why = "Not enough marks."; return false; }
        if (glints) Collectibles.SpendGlints(gp);
        else foreach (var (id, n) in st.Mats(alt)) Items.Take(id, n);
        if (st.Marks == 0 && FreeGrades > 0) WorldState.Add(FreeKey, -1);
        int g = Grade(itemId) + 1;
        WorldState.Set(GradeKey + itemId, g);
        Remiris.Playtest.PlaytestLog.Ev("smith.upgrade", ("item", itemId), ("grade", g));
        StoryFlags.Set("achievement.smith");
        if (g >= 5) StoryFlags.Set("achievement.storied");
        Upgraded?.Invoke(itemId, g);
        return true;
    }

    /// <summary>Tests: forget loaded numbers.</summary>
    public static void Reload() { _loaded = false; Ensure(); }
}
