using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Shared;
using Remiris.Skills;

namespace Remiris.Systems;

/// <summary>Oriid's skill tree as fruit perks (Design C, plan job 8, 12/09): soul at the core, branches Physical, Magical,
/// Intelligence. Each line opens perks as it grows (a skill's level, a power's best skill level, or the Intelligence stat);
/// a fruit (Growth: one a Soul Level, one a relic set) takes one. Data: data/progression/fruit_tree.json
/// (tools/gen_fruit_tree.py, [DRAFT - Claude]). Effects are summed by kind and read in one place each (Growth binds them).</summary>
public static class FruitTree
{
    public const string DataPath = "res://data/progression/fruit_tree.json";
    public sealed record Perk(string Id, string Name, string Effect, float Value, string Text, int At, Line Line);
    public sealed class Line
    {
        public string Id = "", Name = "", Kind = "", Source = "", Branch = "";
        public readonly List<Perk> Perks = new();
        /// <summary>How far the line has grown: the skill's level, the power's best skill level, or the stat's value.</summary>
        public int Grown()
        {
            switch (Kind)
            {
                case "skill": return Remiris.Skills.Skills.Of(Source).Learned ? Remiris.Skills.Skills.Level(Source) : 0;
                case "power":
                    if (!Enum.TryParse<Polarity>(Source, out var pol)) return 0;
                    return Remiris.Skills.Skills.Defs.Where(d => d.Power == pol && Remiris.Skills.Skills.Of(d.Id).Learned)
                        .Select(d => Remiris.Skills.Skills.Level(d.Id)).DefaultIfEmpty(0).Max();
                default: return AttrFold.TryParse(Source, out var a, out _) ? Remiris.Skills.Skills.Attrs.Combined(a) : 0;
            }
        }
    }
    public static readonly List<(string Id, List<Line> Lines)> Branches = new();
    public static readonly Dictionary<string, Perk> Perks = new();
    public static readonly Dictionary<string, float> Caps = new();
    static bool _loaded;

    public static List<string> Load()
    {
        var errs = new List<string>();
        Branches.Clear(); Perks.Clear(); Caps.Clear(); _loaded = true;
        using var f = FileAccess.Open(DataPath, FileAccess.ModeFlags.Read);
        if (f == null) { errs.Add("fruit_tree: " + DataPath + " missing"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(f.GetAsText());
            if (doc.RootElement.TryGetProperty("caps", out var caps))
                foreach (var c in caps.EnumerateObject()) Caps[c.Name] = (float)c.Value.GetDouble();
            foreach (var b in doc.RootElement.GetProperty("branches").EnumerateArray())
            {
                var lines = new List<Line>();
                string bid = b.GetProperty("id").GetString() ?? "";
                foreach (var l in b.GetProperty("lines").EnumerateArray())
                {
                    var line = new Line
                    {
                        Id = l.GetProperty("id").GetString() ?? "", Name = l.GetProperty("name").GetString() ?? "",
                        Kind = l.GetProperty("kind").GetString() ?? "", Source = l.GetProperty("source").GetString() ?? "", Branch = bid,
                    };
                    foreach (var p in l.GetProperty("perks").EnumerateArray())
                    {
                        var perk = new Perk(p.GetProperty("id").GetString() ?? "", p.GetProperty("name").GetString() ?? "",
                            p.GetProperty("effect").GetString() ?? "", (float)p.GetProperty("value").GetDouble(),
                            p.GetProperty("text").GetString() ?? "", p.GetProperty("at").GetInt32(), line);
                        line.Perks.Add(perk);
                        if (!Perks.TryAdd(perk.Id, perk)) errs.Add($"fruit_tree: perk {perk.Id} twice");
                    }
                    lines.Add(line);
                }
                Branches.Add((bid, lines));
            }
        }
        catch (Exception e) { errs.Add("fruit_tree: " + e.Message); }
        return errs;
    }
    static void Ensure() { if (!_loaded) Load(); }
    public static void EnsureLoaded() => Ensure();

    public static readonly string[] Kinds = { "weapon_damage", "guard", "max_health", "power_damage", "power_cost", "pool", "refill", "stealth", "price", "skill_xp" };

    public static bool Taken(string perk) => Growth.HasPerk(perk);
    /// <summary>The line has grown far enough for this perk.</summary>
    public static bool Open(Perk p) => p != null && p.Line.Grown() >= p.At;
    /// <summary>Why a perk can't be taken now ("" when it can).</summary>
    public static string WhyNot(string id)
    {
        Ensure();
        if (!Perks.TryGetValue(id, out var p)) return "No such fruit.";
        if (Taken(id)) return "Already taken.";
        if (!Open(p)) return p.Line.Kind == "stat" ? $"Needs {p.Line.Source} {p.At}." : $"Needs {p.Line.Name} at level {p.At}.";
        if (Growth.FruitFree <= 0) return "No fruit to spend. Each Soul Level brings one.";
        return "";
    }
    public static bool Take(string id) { Ensure(); return WhyNot(id) == "" && Growth.TakeFruit(id); }

    /// <summary>The summed effect of every taken perk of this kind, capped where the data caps it.</summary>
    public static float Bonus(string kind)
    {
        Ensure();
        float v = 0f;
        foreach (var id in Growth.FruitTaken) if (Perks.TryGetValue(id, out var p) && p.Effect == kind) v += p.Value;
        return Caps.TryGetValue(kind, out var cap) ? Math.Min(cap, v) : v;
    }

    public static List<string> Validate()
    {
        var errs = Load();
        if (Branches.Count != 3 || Branches.Select(b => b.Id).Except(new[] { "Physical", "Magical", "Intelligence" }).Any()) errs.Add("fruit_tree: the branches must be Physical, Magical, Intelligence");
        foreach (var (_, lines) in Branches)
            foreach (var l in lines)
            {
                if (l.Kind == "skill" && Remiris.Skills.Skills.Def(l.Source) == null) errs.Add($"fruit_tree: line {l.Id} names unknown skill {l.Source}");
                if (l.Kind == "power" && !Enum.TryParse<Polarity>(l.Source, out _)) errs.Add($"fruit_tree: line {l.Id} names unknown power {l.Source}");
                if (l.Kind == "stat" && !AttrFold.TryParse(l.Source, out _, out _)) errs.Add($"fruit_tree: line {l.Id} names unknown stat {l.Source}");
                if (l.Kind is not ("skill" or "power" or "stat")) errs.Add($"fruit_tree: line {l.Id} has unknown kind {l.Kind}");
                for (int i = 1; i < l.Perks.Count; i++) if (l.Perks[i].At < l.Perks[i - 1].At) errs.Add($"fruit_tree: line {l.Id} opens out of order");
                foreach (var p in l.Perks)
                {
                    if (!Kinds.Contains(p.Effect)) errs.Add($"fruit_tree: perk {p.Id} has unknown effect {p.Effect}");
                    if (p.Value <= 0f) errs.Add($"fruit_tree: perk {p.Id} gives nothing");
                    if (p.Id.Contains(',')) errs.Add($"fruit_tree: perk id {p.Id} has a comma");
                }
            }
        return errs;
    }
}
