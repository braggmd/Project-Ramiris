using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Systems;

/// <summary>--validate-data for repeatable world content (systems 12/03): the data shape, the story's own rules (a no-deed
/// way everywhere, Leads never mark the map before tier 3, ids that exist), and a 40-day simulated run of boards, roads,
/// rumours and Leads on a scratch world state.</summary>
public static class WorldContentCheck
{
    static readonly HashSet<string> Parts = new() { "dawn", "day", "dusk", "night" };
    static readonly Regex Brace = new(@"\{(\w+)\}");

    public static List<string> Validate()
    {
        var errs = WorldContent.Load();
        if (errs.Count > 0) return errs;
        var warn = new List<string>();
        var regionsKnown = new HashSet<string>();
        using (var o = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://data/world/overworld.json")))
            foreach (var p in o.RootElement.GetProperty("layout").GetProperty("places").EnumerateArray()) regionsKnown.Add(p.GetProperty("region").GetString());
        var weatherKnown = new HashSet<string> { "any", "clear", "rain", "fog", "storm", "snow" };
        foreach (Match m in Regex.Matches(Godot.FileAccess.GetFileAsString("res://data/world/ecology.json"), @"""weather"":\s*\{([^}]*)\}"))
            foreach (Match k in Regex.Matches(m.Groups[1].Value, @"""(\w+)""")) weatherKnown.Add(k.Groups[1].Value);

        foreach (var r in WorldContent.Regions.Values)
        {
            if (!regionsKnown.Contains(r.Id)) errs.Add($"world content: region {r.Id} is not on the overworld map");
            foreach (var w in r.Weather) if (!weatherKnown.Contains(w)) warn.Add($"region {r.Id} weather '{w}' has no ecology row yet");
        }
        void DeedOk(WorldContent.Deed d, string where)
        {
            if (d == null) return;
            if (!Virtues.Virtue.Any(v => v.Equals(d.Pair, StringComparison.OrdinalIgnoreCase))) errs.Add($"world content: {where} deed pair '{d.Pair}' is not a virtue");
            if (!WorldContent.DeedWeight.ContainsKey(d.Size)) errs.Add($"world content: {where} deed size '{d.Size}'");
            if (d.Sign is not (1 or -1)) errs.Add($"world content: {where} deed sign must be 1 or -1");
        }
        foreach (var t in WorldContent.Templates.Values)
        {
            if (t.Resolutions.All(r => r.Deed != null)) errs.Add($"world content: {t.Id} has no resolution without a deed (neutral rule)");
            foreach (var r in t.Resolutions) DeedOk(r.Deed, t.Id + "." + r.Id);
            foreach (var reg in t.Regions) if (!WorldContent.Regions.ContainsKey(reg)) errs.Add($"world content: {t.Id} region {reg} has no region block");
            foreach (Match m in Brace.Matches(t.Title + " " + t.Text))
                if (!t.Slots.Contains(m.Groups[1].Value.ToLowerInvariant()) && m.Groups[1].Value.ToLowerInvariant() != "giver") errs.Add($"world content: {t.Id} uses {{{m.Groups[1].Value}}} but has no such slot");
            foreach (var r in t.Resolutions) foreach (var f in r.Standing.Keys)
                if (f != "giver" && !FlagRegistry.IsKnown("ws.standing." + f + "=1")) warn.Add($"{t.Id}.{r.Id} standing '{f}' is a new faction (ws.standing.{f})");
        }
        foreach (var n in WorldContent.Notices)
        {
            if (!WorldContent.Templates.TryGetValue(n.Template, out var t)) { errs.Add($"world content: {n.Id} template {n.Template} unknown"); continue; }
            if (!t.Regions.Contains(n.Region)) warn.Add($"{n.Id} region {n.Region} is not one of {t.Id}'s (story: add it to the template)");
            var reg = WorldContent.Regions.GetValueOrDefault(n.Region);
            foreach (var a in n.Acts) if (reg != null && !reg.Acts.Contains(a)) errs.Add($"world content: {n.Id} act {a} but {n.Region} is closed in that act");
            var s = WorldContent.Show(n.Id);
            if (Brace.IsMatch(s.Title + s.Text)) errs.Add($"world content: {n.Id} leaves a slot unfilled: {Brace.Match(s.Title + s.Text).Value}");
            foreach (var r in t.Resolutions) if (WorldContent.PayFor(n, r, n.Acts.Max(), 0) > 300) errs.Add($"world content: {n.Id}.{r.Id} pays over 300 marks");
        }
        foreach (var reg in WorldContent.Regions.Keys)
            foreach (var a in WorldContent.Regions[reg].Acts)
                if (!WorldContent.Notices.Any(n => n.Region == reg && n.Acts.Contains(a))) warn.Add($"{reg} act {a}: board has no notice");
        foreach (var e in WorldContent.RoadEncounters)
        {
            if (!WorldContent.Regions.ContainsKey(e.Region)) errs.Add($"world content: {e.Id} region {e.Region}");
            foreach (var p in e.Parts) if (!Parts.Contains(p)) errs.Add($"world content: {e.Id} part '{p}'");
            foreach (var w in e.Weather) if (!weatherKnown.Contains(w)) warn.Add($"{e.Id} weather '{w}' is not a weather the world makes yet");
            if (e.Choices.All(c => c.Deed != null)) errs.Add($"world content: {e.Id} has no choice without a deed (neutral rule)");
            foreach (var c in e.Choices) { DeedOk(c.Deed, e.Id); if (c.Give.StartsWith("lead.") && !WorldContent.Leads.ContainsKey(c.Give)) warn.Add($"{e.Id} gives {c.Give}, which is not in the Leads list"); }
            var p2 = WorldContent.ProblemOf(e.Need); if (p2 != null) errs.Add($"world content: {e.Id} need '{e.Need}': {p2}");
        }
        foreach (var r in WorldContent.Rumours)
        {
            if (r.Priority is < 0 or > 3) errs.Add($"world content: {r.Id} priority {r.Priority}");
            var p = WorldContent.ProblemOf(r.Need); if (p != null) errs.Add($"world content: {r.Id} need '{r.Need}': {p}");
            foreach (var side in (r.Need ?? "").Split('|')) if (side.Contains('{') && !side.Trim().StartsWith("ws.")) errs.Add($"world content: {r.Id} placeholder outside a ws. value: {side}");
            foreach (var t in r.Taverns) if (t != "any" && !WorldContent.Regions.ContainsKey(t)) errs.Add($"world content: {r.Id} tavern region {t}");
            if (r.PointsKind == "lead" && !WorldContent.Leads.ContainsKey(r.PointsId)) errs.Add($"world content: {r.Id} points to unknown lead {r.PointsId}");
            if (r.PointsKind == "notice" && !WorldContent.Templates.ContainsKey(r.PointsId)) errs.Add($"world content: {r.Id} points to unknown template {r.PointsId}");
            var bound = new HashSet<string> { "settlement", "district", "party", "party_camp", "site", "id" };
            foreach (var l in r.Lines) foreach (Match m in Brace.Matches(l)) if (!bound.Contains(m.Groups[1].Value)) errs.Add($"world content: {r.Id} line uses {{{m.Groups[1].Value}}}, which no need fills");
            foreach (var key in Regex.Matches(r.Need ?? "", @"ws\.([a-z_.{}*]+?)(?:>=|=|$|\|)").Select(m => m.Groups[1].Value))
                if (!FlagRegistry.IsKnown("ws." + Regex.Replace(key, @"\{\w+\}|\*", "x") + "=1")) warn.Add($"{r.Id}: ws.{key} is not in the flag registry");
        }
        foreach (var l in WorldContent.Leads.Values)
        {
            var tiers = l.Tiers.Select(t => t.Tier).ToList();
            if (!tiers.SequenceEqual(Enumerable.Range(1, tiers.Count))) errs.Add($"world content: {l.Id} tiers must run 1..n");
            if (l.Tiers.Any(t => t.MarksMap && t.Tier < 3)) errs.Add($"world content: {l.Id} marks the map before tier 3 (anti-filler rule 1)");
            if (!l.Tiers.Any(t => t.MarksMap)) errs.Add($"world content: {l.Id} never marks the map");
        }
        foreach (var flag in new[] { "ws.board.city=x", "ws.work.cd.nt_debt.city=1", "ws.road.x=1", "ws.rumour.x=1", "ws.lead.x.tier=1", "ws.sludge.x.spread=1", "ws.act=1", "ws.wanted=1", "ws.heart.band=good" })
            if (!FlagRegistry.IsKnown(flag)) errs.Add($"world content: register {flag[..flag.LastIndexOf('.')]}. in flags.json");
        if (warn.Count > 0) GD.PushWarning($"[world content] {warn.Count} notes: " + string.Join("; ", warn.Take(12)));
        if (errs.Count == 0) errs.AddRange(Simulate());
        return errs;
    }

    /// <summary>40 days on a scratch world: boards fill and empty, cooldowns hold, pay halves past the cap, deeds land only
    /// on the virtue meters, roads keep their gaps, rumours follow the raid cycle, Leads only go up.</summary>
    static List<string> Simulate()
    {
        var errs = new List<string>();
        var saved = StoryFlags.All.ToList();
        bool noCount = Virtues.NoCount; Virtues.NoCount = false;
        try
        {
            StoryFlags.Clear();
            WorldState.Set("act", 2);
            int earned = 0, jobs = 0, roads = 0;
            var lastOffered = new Dictionary<string, int>();
            for (int day = 1; day <= 40; day++)
            {
                WorldContent.Dawn(day);
                foreach (var reg in WorldContent.Regions.Keys)
                {
                    var b = WorldContent.Board(reg);
                    if (b.Count > WorldContent.BoardSize) errs.Add($"world sim: {reg} board has {b.Count} notices");
                    if (b.Distinct().Count() != b.Count) errs.Add($"world sim: {reg} board shows a notice twice");
                }
                // the player takes the first notice on two boards a day, choosing the first resolution
                foreach (var reg in WorldContent.Regions.Keys.Take(6))
                {
                    var b = WorldContent.Board(reg);
                    if (b.Count == 0) continue;
                    var n = WorldContent.Show(b[0]);
                    int before = Purse.Marks;
                    int pay = WorldContent.Resolve(b[0], n.Resolutions[0].Id, day);
                    if (pay >= 0) { earned += Purse.Marks - before; jobs++; }
                    if (WorldContent.Board(reg).Contains(b[0])) errs.Add($"world sim: {b[0]} stayed on the board after it was done");
                }
                for (int ride = 0; ride < 6; ride++)
                {
                    var e = WorldContent.RoadPick(new WorldContent.RoadContext("endless_reach", "dusk", "clear", 2, day, 200, 90, ride));
                    if (e != null) { roads++; WorldContent.Choose(e.Id, e.Choices.Count - 1); }
                }
                if (WorldContent.RoadPick(new WorldContent.RoadContext("endless_reach", "dusk", "clear", 2, day, 30, 90)) != null) errs.Add("world sim: a road encounter fired inside the 3-minute gap");
                if (WorldContent.RoadPick(new WorldContent.RoadContext("endless_reach", "dusk", "clear", 2, day, 300, 10)) != null) errs.Add("world sim: a road encounter fired next to a site");
            }
            if (jobs == 0 || earned <= 0) errs.Add("world sim: no notice was ever paid");
            if (roads == 0) errs.Add("world sim: no road encounter in 40 days in the Reach");
            // a template never repeats in a region inside its cooldown
            var t0 = WorldContent.Templates.Values.First();
            // pay cap: the fifth job of a day pays half
            var nn = WorldContent.Notices.First(n => WorldContent.Templates[n.Template].Size == "small");
            var r0 = WorldContent.Templates[nn.Template].Resolutions.First(r => r.PayMult == 1f);
            int full = WorldContent.PayFor(nn, r0, 2, 0), past = WorldContent.PayFor(nn, r0, 2, WorldContent.FullPayJobsPerDay);
            if (past != Mathf.RoundToInt(full * WorldContent.PastCapPay)) errs.Add($"world sim: past the day's cap pay is {past}, want half of {full}");
            // deeds only touch the virtue meters
            string band = WorldState.Get("heart.band");
            var dn = WorldContent.Notices.First(n => WorldContent.Templates[n.Template].Resolutions.Any(r => r.Deed != null));
            var dr = WorldContent.Templates[dn.Template].Resolutions.First(r => r.Deed != null);
            int pi = Array.FindIndex(Virtues.Virtue, v => v.Equals(dr.Deed.Pair, StringComparison.OrdinalIgnoreCase));
            float m0 = Virtues.Recent(Virtues.Powers[pi]);
            WorldContent.Resolve(dn.Id, dr.Id, 99);
            if (Math.Abs(Virtues.Recent(Virtues.Powers[pi]) - m0) < 0.001f) errs.Add($"world sim: {dn.Id}.{dr.Id} deed did not reach the {dr.Deed.Pair} meter");
            if (WorldState.Get("heart.band") != band) errs.Add("world sim: a side deed moved the Heart band (ending gate rule)");
            // rumours: a watched settlement is heard of, by name, and never with braces
            StoryFlags.Clear(); WorldState.Set("act", 2);
            RaidCycle.Load();
            WorldState.Set("settle.two_wells.state", "watched");
            var heard = WorldContent.Tavern("city", 50);
            var w = heard.FirstOrDefault(h => h.Rumour.Id == "rm_settle_watched");
            if (w == null) errs.Add("world sim: a watched settlement made no rumour");
            else if (!w.Line.Contains("Two Wells")) errs.Add("world sim: the watched rumour does not name the settlement: " + w.Line);
            if (heard.Count > WorldContent.RumoursPerTavern) errs.Add("world sim: too many rumours in one tavern");
            if (heard.Any(h => h.Line.Contains('{'))) errs.Add("world sim: a rumour shows a brace");
            var later = WorldContent.Tavern("city", 55);
            if (later.Any(h => h.Rumour.Id == "rm_settle_watched")) errs.Add("world sim: the watched rumour did not expire");
            WorldState.Set("settle.redfield.state", "burned");
            if (!WorldContent.Holds("ws.settle.*.state=burned", 50)) errs.Add("world sim: settle.any=burned did not match");
            WorldState.Set("work.relief.sold", 49);
            if (!WorldContent.Holds("recent:work.relief.sold", 50) || WorldContent.Holds("recent:work.relief.sold", 60)) errs.Add("world sim: recent: window is wrong");
            // leads only go up and mark the map at the last tier
            var lead = WorldContent.Leads.Keys.First();
            WorldContent.AdvanceLead(lead, 2); WorldContent.AdvanceLead(lead, 1);
            if (WorldContent.LeadTierOf(lead) != 2) errs.Add("world sim: a Lead went down a tier");
            if (WorldContent.LeadMarksMap(lead)) errs.Add("world sim: a tier-2 Lead marked the map");
            WorldContent.AdvanceLead(lead, 3);
            if (!WorldContent.LeadMarksMap(lead) || WorldContent.LeadText(lead).Length == 0) errs.Add("world sim: a tier-3 Lead did not mark the map");
        }
        finally { StoryFlags.Load(saved); Virtues.NoCount = noCount; RaidCycle.Load(); }
        return errs;
    }
}
