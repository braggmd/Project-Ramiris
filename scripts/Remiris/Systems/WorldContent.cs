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

/// <summary>
/// Repeatable world content (systems 12/03, DRAFT): work boards, road encounters, tavern rumours and the Collector's book
/// Leads, from data/world/world_content.json (story words, made by tools/world_content_sync.py). Pure rules, no nodes; all
/// state is world values, so it saves with everything else:
///   ws.board.&lt;region&gt; = open notice ids (comma list); ws.work.cd.&lt;template&gt;.&lt;region&gt; = last day offered;
///   ws.work.&lt;template&gt;.&lt;region&gt; = done count; ws.work.paid.&lt;day&gt; = jobs paid today (shared with work orders);
///   ws.work.&lt;template&gt;.sold = day a "sell" resolution was taken (rumours read recent:work.&lt;template&gt;.sold);
///   ws.road.&lt;id&gt; = last day met; ws.rumour.&lt;id&gt;.&lt;bind&gt; = first day heard; ws.lead.&lt;id&gt;.tier = 0-3.
/// Owed by the game thread (one line each): <see cref="Dawn"/> from WorldTime's dawn, <see cref="Board"/> + <see cref="Resolve"/>
/// from the board UI, <see cref="RoadPick"/> from the ride tick, <see cref="Tavern"/> from the tavern keeper, and the Leads
/// tab reading <see cref="LeadText"/>.
/// </summary>
public static class WorldContent
{
    public const string DataPath = "res://data/world/world_content.json";

    public sealed record Deed(string Pair, int Sign, string Size);
    public sealed record Resolution(string Id, string Label, string Result, Deed Deed, float PayMult, Dictionary<string, int> Standing);
    public sealed record Template(string Id, string Kind, string Title, string Text, string[] Slots, string[] Regions, string Size, int CooldownDays, List<Resolution> Resolutions);
    public sealed record Notice(string Id, string Template, string Region, int[] Acts, string Giver, string Title, string Text, Dictionary<string, string> Fill);
    public sealed record Choice(string Label, string Result, Deed Deed, string Give);
    public sealed record Road(string Id, string Region, string[] Parts, string[] Weather, int[] Acts, string Need, string Who, string[] Lines, int CooldownDays, List<Choice> Choices);
    public sealed record Rumour(string Id, string Kind, int Priority, string[] Taverns, string Need, string[] Lines, string PointsKind, string PointsId, int ExpiresDays);
    public sealed record LeadTier(int Tier, string Source, string Text, bool MarksMap);
    public sealed record Lead(string Id, string Find, string Kind, List<LeadTier> Tiers);
    public sealed record Region(string Id, string Name, string[] Givers, string[] Sites, string[] Weather, int[] Acts);

    public static readonly Dictionary<string, Region> Regions = new();
    public static readonly Dictionary<string, Template> Templates = new();
    public static readonly List<Notice> Notices = new();
    public static readonly List<Road> RoadEncounters = new();
    public static readonly List<Rumour> Rumours = new();
    public static readonly Dictionary<string, Lead> Leads = new();
    public static readonly Dictionary<string, string> GiverFaction = new();
    public static int BoardSize = 3, FullPayJobsPerDay = 4, RoadGapSeconds = 180, RoadSiteSeconds = 60, RumoursPerTavern = 3, RumourEventDays = 2;
    public static float PastCapPay = 0.5f;
    public static readonly Dictionary<string, float> DeedWeight = new() { ["S"] = 1, ["M"] = 2, ["L"] = 3 };
    static readonly Dictionary<string, int[]> PayByAct = new();
    static bool _loaded;

    static string S(JsonElement e, string k, string f = "") => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : f;
    static int I(JsonElement e, string k, int f = 0) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : f;
    static string[] SA(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Select(x => x.ToString()).ToArray() : Array.Empty<string>();
    static int[] IA(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Select(x => x.GetInt32()).ToArray() : Array.Empty<int>();
    static Deed D(JsonElement e) => e.TryGetProperty("deed", out var d) && d.ValueKind == JsonValueKind.Object ? new Deed(S(d, "pair"), I(d, "sign", 1), S(d, "size", "S")) : null;

    public static List<string> Load(string path = DataPath)
    {
        var errs = new List<string>();
        _loaded = true;
        Regions.Clear(); Templates.Clear(); Notices.Clear(); RoadEncounters.Clear(); Rumours.Clear(); Leads.Clear(); GiverFaction.Clear(); PayByAct.Clear();
        if (!Godot.FileAccess.FileExists(path)) { errs.Add("world content: " + path + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
            var r = doc.RootElement;
            var rules = r.GetProperty("rules");
            BoardSize = I(rules, "boardSize", 3); FullPayJobsPerDay = I(rules, "fullPayJobsPerDay", 4);
            RoadGapSeconds = I(rules, "roadGapSeconds", 180); RoadSiteSeconds = I(rules, "roadSiteSeconds", 60);
            RumoursPerTavern = I(rules, "rumoursPerTavern", 3); RumourEventDays = I(rules, "rumourEventDays", 2);
            if (rules.TryGetProperty("pastCapPay", out var pc)) PastCapPay = pc.GetSingle();
            if (rules.TryGetProperty("deedWeight", out var dw)) foreach (var p in dw.EnumerateObject()) DeedWeight[p.Name] = p.Value.GetSingle();
            if (rules.TryGetProperty("giverFaction", out var gf)) foreach (var p in gf.EnumerateObject()) GiverFaction[p.Name] = p.Value.GetString();
            foreach (var p in r.GetProperty("regions").EnumerateObject())
                Regions[p.Name] = new Region(p.Name, S(p.Value, "name"), SA(p.Value, "givers"), SA(p.Value, "sites"), SA(p.Value, "weather"), IA(p.Value, "acts"));
            foreach (var t in r.GetProperty("templates").EnumerateArray())
            {
                var res = t.GetProperty("resolutions").EnumerateArray().Select(x => new Resolution(S(x, "id"), S(x, "label"), S(x, "result"), D(x),
                    x.TryGetProperty("payMult", out var pm) ? pm.GetSingle() : 1f,
                    x.TryGetProperty("standing", out var st) && st.ValueKind == JsonValueKind.Object ? st.EnumerateObject().ToDictionary(o => o.Name, o => o.Value.GetInt32()) : new())).ToList();
                var tp = new Template(S(t, "id"), S(t, "kind"), S(t, "title"), S(t, "text"), t.GetProperty("slots").EnumerateObject().Select(o => o.Name).ToArray(),
                    SA(t, "regions"), S(t, "size"), I(t, "cooldownDays", 3), res);
                Templates[tp.Id] = tp;
            }
            foreach (var n in r.GetProperty("notices").EnumerateArray())
                Notices.Add(new Notice(S(n, "id"), S(n, "template"), S(n, "region"), IA(n, "acts"), S(n, "giver"), S(n, "title"), S(n, "text"),
                    n.GetProperty("fill").EnumerateObject().ToDictionary(o => o.Name, o => o.Value.ToString())));
            foreach (var e in r.GetProperty("road").EnumerateArray())
                RoadEncounters.Add(new Road(S(e, "id"), S(e, "region"), SA(e, "parts"), SA(e, "weather"), IA(e, "acts"), S(e, "need"), S(e, "who"), SA(e, "lines"), I(e, "cooldownDays", 7),
                    e.GetProperty("choices").EnumerateArray().Select(c => new Choice(S(c, "label"), S(c, "result"), D(c), S(c, "give"))).ToList()));
            foreach (var m in r.GetProperty("rumours").EnumerateArray())
            {
                var pt = m.TryGetProperty("pointsTo", out var p2) && p2.ValueKind == JsonValueKind.Object ? p2 : default;
                Rumours.Add(new Rumour(S(m, "id"), S(m, "kind"), I(m, "priority"), SA(m, "taverns"), S(m, "need"), SA(m, "lines"),
                    pt.ValueKind == JsonValueKind.Object ? S(pt, "kind") : "", pt.ValueKind == JsonValueKind.Object ? S(pt, "id") : "", I(m, "expiresDays")));
            }
            foreach (var l in r.GetProperty("leads").EnumerateArray())
                Leads[S(l, "id")] = new Lead(S(l, "id"), S(l, "find"), S(l, "kind"),
                    l.GetProperty("tiers").EnumerateArray().Select(t => new LeadTier(I(t, "tier"), S(t, "source"), S(t, "text"), t.GetProperty("marksMap").GetBoolean())).ToList());
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { errs.Add("world content: " + ex.Message); }
        // pay comes from the work orders table (one economy line for all paid work)
        try
        {
            using var w = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://data/economy/work_orders.json"));
            foreach (var p in w.RootElement.GetProperty("payByAct").EnumerateObject()) PayByAct[p.Name] = p.Value.EnumerateArray().Select(x => x.GetInt32()).ToArray();
        }
        catch (Exception ex) { errs.Add("world content: work_orders.json payByAct: " + ex.Message); }
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[world content] " + e); }
    static int Act => Math.Max(1, WorldState.GetInt("act", 1));
    static int Today => CityClock.Day;

    // ---- conditions -------------------------------------------------------------------------

    static readonly Regex Slot = new(@"\{(\w+)\}|\*");

    /// <summary>Every way a need holds: a list of bindings ({id} = two_wells ...). Empty need = one empty binding.
    /// Placeholders ({id}, {site}, '*') are bound by scanning the world values; specials: weather.next=x (tomorrow's
    /// city weather), recent:work.&lt;t&gt;.sold (within the event window).</summary>
    public static List<Dictionary<string, string>> Bindings(string need, int? day = null)
    {
        var res = new List<Dictionary<string, string>>();
        if (string.IsNullOrWhiteSpace(need)) { res.Add(new()); return res; }
        foreach (var side in need.Split('|'))
        {
            string c = side.Trim();
            if (!Slot.IsMatch(c)) { if (One(c, day)) res.Add(new()); continue; }
            // ws.settle.{id}.state=burned -> scan ws.settle.<x>.state=<v>
            string key = c[3..];
            int op = key.IndexOf(">=", StringComparison.Ordinal); if (op < 0) op = key.IndexOf('=');
            string keyPart = op < 0 ? key : key[..op];
            var names = new List<string>();
            string rx = "^" + WorldState.ValuePrefix.Replace(".", "\\.") + Slot.Replace(Regex.Escape(keyPart).Replace("\\{", "{").Replace("\\}", "}").Replace("\\*", "*"),
                m => { names.Add(m.Value == "*" ? "_" + names.Count : m.Groups[1].Value); return "([a-z0-9_]+)"; }) + "=";
            var re = new Regex(rx);
            foreach (var f in StoryFlags.All)
            {
                var m = re.Match(f);
                if (!m.Success) continue;
                var b = new Dictionary<string, string>();
                for (int i = 0; i < names.Count; i++) b[names[i]] = m.Groups[i + 1].Value;
                int k = 0;
                string concrete = Slot.Replace(c, mm => b[names[k++]]);
                if (One(concrete, day) && !res.Any(x => x.Count == b.Count && !x.Except(b).Any())) res.Add(b);
            }
        }
        return res;
    }

    public static bool Holds(string need, int? day = null) => Bindings(need, day).Count > 0;

    static bool One(string c, int? day)
    {
        if (c.StartsWith("weather.next="))
            return Weather.At((day ?? Today) + 1, 8f).ToString().Equals(c[13..].Replace("_", ""), StringComparison.OrdinalIgnoreCase);
        if (c.StartsWith("recent:"))
        {
            int d = WorldState.GetInt(c[7..], -999);
            return (day ?? Today) - d <= RumourEventDays && d > -999;
        }
        return QuestCheck.Holds(c);
    }

    /// <summary>The checks a need is made of, as QuestLog sees them (placeholders turned into a sample id), for the validator.</summary>
    public static string ProblemOf(string need)
    {
        if (string.IsNullOrWhiteSpace(need)) return null;
        foreach (var side in need.Split('|'))
        {
            string c = Slot.Replace(side.Trim(), "x");
            if (c.StartsWith("weather.next=")) { if (!Enum.TryParse<WeatherKind>(c[13..].Replace("_", ""), true, out _)) return "weather.next takes clear, rain, fog or storm"; continue; }
            if (c.StartsWith("recent:")) continue;
            var p = QuestCheck.Problem(c);
            if (p != null) return p;
        }
        return null;
    }

    static readonly Regex Brace = new(@"\{(\w+)\}");

    /// <summary>{slot} from the map; {Slot} capitalises the fill. Unknown slots stay as they are (the validator finds them).</summary>
    public static string Fill(string s, IReadOnlyDictionary<string, string> map) => Brace.Replace(s ?? "", m =>
    {
        string k = m.Groups[1].Value;
        if (!map.TryGetValue(k, out var v) && !map.TryGetValue(k.ToLowerInvariant(), out v)) return m.Value;
        return char.IsUpper(k[0]) && v.Length > 0 ? char.ToUpperInvariant(v[0]) + v[1..] : v;
    });

    static int Hash(params object[] parts)
    {
        unchecked { int h = 17; foreach (var p in parts) foreach (char ch in p?.ToString() ?? "") h = h * 31 + ch; return h & 0x7fffffff; }
    }

    // ---- work boards ------------------------------------------------------------------------

    public static List<string> Board(string region) { var v = WorldState.Get("board." + region); return v.Length == 0 ? new() : v.Split(',').ToList(); }

    /// <summary>Notices this region can offer now: right act, not on the board, template not inside its cooldown here.</summary>
    public static IEnumerable<Notice> Offerable(string region, int act, int day)
    {
        Ensure();
        var open = Board(region);
        return Notices.Where(n => n.Region == region && n.Acts.Contains(act) && !open.Contains(n.Id) && WorldState.GetInt($"work.{n.Id}.done") == 0
            && day - WorldState.GetInt($"work.cd.{n.Template}.{region}", -9999) >= Templates[n.Template].CooldownDays);
    }

    /// <summary>At dawn each board adds one notice, up to <see cref="BoardSize"/>. Deterministic per day and region.</summary>
    public static void Dawn(int? day = null)
    {
        Ensure();
        int d = day ?? Today;
        foreach (var region in Regions.Keys)
        {
            var open = Board(region);
            if (open.Count >= BoardSize || !Regions[region].Acts.Contains(Act)) continue;
            var pool = Offerable(region, Act, d).Where(n => !open.Any(o => Notices.First(x => x.Id == o).Template == n.Template)).OrderBy(n => Hash(d, region, n.Id)).ToList();
            if (pool.Count == 0) continue;
            var pick = pool[0];
            open.Add(pick.Id);
            WorldState.Set("board." + region, string.Join(",", open));
            WorldState.Set($"work.cd.{pick.Template}.{region}", d);
        }
    }

    public sealed record Shown(Notice Notice, string Title, string Text, List<Resolution> Resolutions);

    public static Shown Show(string noticeId)
    {
        Ensure();
        var n = Notices.FirstOrDefault(x => x.Id == noticeId);
        if (n == null) return null;
        var fill = new Dictionary<string, string>(n.Fill) { ["giver"] = n.Giver.Split(',')[0].Trim() };
        return new Shown(n, Fill(n.Title, fill), Fill(n.Text, fill), Templates[n.Template].Resolutions);
    }

    public static int PayFor(Notice n, Resolution r, int act, int paidToday)
    {
        var t = Templates[n.Template];
        if (!PayByAct.TryGetValue(t.Size, out var row) || row.Length == 0) return 0;
        float pay = row[Math.Clamp(act - 1, 0, row.Length - 1)] * r.PayMult;
        if (pay > 0 && paidToday >= FullPayJobsPerDay) pay *= PastCapPay;
        return Mathf.RoundToInt(pay);
    }

    /// <summary>The player finished a notice one way. Pays (work orders' table, halved past the day's job cap), applies the
    /// deed to the virtue meters (only there: side content never moves the ending gate), standing, and the done count.</summary>
    public static int Resolve(string noticeId, string resolutionId, int? day = null)
    {
        Ensure();
        var n = Notices.FirstOrDefault(x => x.Id == noticeId);
        var r = n == null ? null : Templates[n.Template].Resolutions.FirstOrDefault(x => x.Id == resolutionId);
        if (r == null) return -1;
        int d = day ?? Today;
        int paid = WorldState.GetInt("work.paid." + d);
        int pay = PayFor(n, r, Act, paid);
        if (pay < 0 && !Purse.Pay(-pay, "work." + n.Template)) return -1;   // "cover the debt": the player pays, or cannot pick it
        if (pay > 0) { Purse.Earn(pay, "work." + n.Template); WorldState.Set("work.paid." + d, paid + 1); StoryFlags.Set(Bounties.FirstPaidFlag); }   // 12/04: any paid notice ends the board quest
        ApplyDeed(r.Deed, "work." + n.Id);
        foreach (var (who, by) in r.Standing)
        {
            string fac = who == "giver" ? GiverFaction.GetValueOrDefault(n.Region, "") : who;
            if (fac.Length > 0) WorldState.Add("standing." + fac, by);
        }
        if (r.Id is "sell" or "sold") WorldState.Set($"work.{ShortId(n.Template)}.sold", d);
        WorldState.Add($"work.{n.Template}.{n.Region}");
        WorldState.Set($"work.{n.Id}.done", 1);
        var open = Board(n.Region); open.Remove(n.Id);
        WorldState.Set("board." + n.Region, string.Join(",", open));
        return pay;
    }

    public static string ShortId(string template) => template.StartsWith("nt_") ? template[3..] : template;

    static void ApplyDeed(Deed d, string why)
    {
        if (d == null) return;
        int i = Array.FindIndex(Virtues.Virtue, v => v.Equals(d.Pair, StringComparison.OrdinalIgnoreCase));
        if (i < 0) return;
        Virtues.Act(Virtues.Powers[i], Math.Sign(d.Sign) * DeedWeight.GetValueOrDefault(d.Size, 1f), why);
    }

    // ---- road encounters --------------------------------------------------------------------

    public sealed record RoadContext(string Region, string Part, string Weather, int Act, int Day, float SecondsSinceLast, float SecondsFromSite, int Seed = 0);

    /// <summary>One encounter for this ride tick, or null: at most one per <see cref="RoadGapSeconds"/> of riding, never near a
    /// placed site, right region / part of day / weather / act / need, outside its cooldown.</summary>
    public static Road RoadPick(RoadContext c)
    {
        Ensure();
        if (c.SecondsSinceLast < RoadGapSeconds || c.SecondsFromSite < RoadSiteSeconds) return null;
        var pool = RoadEncounters.Where(e => e.Region == c.Region && e.Parts.Contains(c.Part) && (e.Weather.Contains("any") || e.Weather.Contains(c.Weather))
            && e.Acts.Contains(c.Act) && c.Day - WorldState.GetInt("road." + e.Id, -9999) >= e.CooldownDays && Holds(e.Need, c.Day)).ToList();
        if (pool.Count == 0) return null;
        var pick = pool.OrderBy(e => Hash(c.Day, c.Seed, e.Id)).First();
        WorldState.Set("road." + pick.Id, c.Day);
        return pick;
    }

    public static void Choose(string roadId, int choice)
    {
        Ensure();
        var e = RoadEncounters.FirstOrDefault(x => x.Id == roadId);
        if (e == null || choice < 0 || choice >= e.Choices.Count) return;
        var ch = e.Choices[choice];
        ApplyDeed(ch.Deed, "road." + e.Id);
        if (ch.Give.StartsWith("lead.")) AdvanceLead(ch.Give, 1);
        else if (ch.Give.Length > 0) StoryFlags.Set("item." + ch.Give);   // owed: the real inventory grant
    }

    // ---- rumours ----------------------------------------------------------------------------

    public sealed record Heard(Rumour Rumour, string Line, string PointsKind, string PointsId);

    /// <summary>Today's rumours in a tavern of this region: highest priority first, then a fixed shuffle per day.</summary>
    public static List<Heard> Tavern(string region, int? day = null)
    {
        Ensure();
        int d = day ?? Today;
        var all = new List<(Heard h, int pri, int order)>();
        foreach (var r in Rumours.Where(r => r.Taverns.Contains("any") || r.Taverns.Contains(region)))
            foreach (var b in Bindings(r.Need, d))
            {
                string bind = string.Join(".", b.Values);
                string seenKey = $"rumour.{r.Id}{(bind.Length > 0 ? "." + bind : "")}";
                int first = WorldState.GetInt(seenKey, -1);
                if (first < 0) { WorldState.Set(seenKey, d); first = d; }
                int age = d - first;
                if (r.ExpiresDays > 0 && age >= r.ExpiresDays + (r.Priority == 3 ? RumourEventDays - 1 : 0)) continue;
                var fill = FillFor(b);
                string line = Fill(r.Lines[Hash(d, r.Id, bind) % r.Lines.Length], fill);
                if (Brace.IsMatch(line)) continue;   // a slot nobody can fill: never show braces to the player
                all.Add((new Heard(r, line, r.PointsKind, Fill(r.PointsId, fill)), r.Priority, Hash(d, region, r.Id, bind)));
            }
        return all.OrderByDescending(x => x.pri).ThenBy(x => x.order).Take(RumoursPerTavern).Select(x => x.h).ToList();
    }

    static Dictionary<string, string> FillFor(Dictionary<string, string> b)
    {
        var f = new Dictionary<string, string>(b);
        if (b.TryGetValue("id", out var id))
        {
            var s = RaidCycle.Settlements.FirstOrDefault(x => x.Id == id);
            f["settlement"] = s?.Name ?? Pretty(id);
            f["district"] = Pretty(id);
            var party = RaidCycle.Parties.FirstOrDefault(p => p.Targets.Contains(id));
            if (party != null) { f["party"] = Pretty(party.Id); f["party_camp"] = party.Id + ".camp"; }
        }
        if (b.TryGetValue("site", out var site)) f["site"] = Pretty(site);
        return f;
    }

    public static string Pretty(string id) => string.Join(" ", (id ?? "").Split('_').Select(w => w.Length == 0 ? w : char.ToUpperInvariant(w[0]) + w[1..]));

    // ---- leads ------------------------------------------------------------------------------

    public static int LeadTierOf(string id) => WorldState.GetInt("lead." + Bare(id) + ".tier");
    static string Bare(string id) => id.StartsWith("lead.") ? id[5..] : id;

    /// <summary>A Lead only moves up. Finding the place itself is tier 3 (anti-filler rule 1: the map is marked only once told).</summary>
    public static void AdvanceLead(string id, int tier)
    {
        Ensure();
        if (!Leads.ContainsKey("lead." + Bare(id))) { GD.PushWarning("[world content] unknown lead " + id); return; }
        if (tier > LeadTierOf(id)) { WorldState.Set("lead." + Bare(id) + ".tier", Math.Min(tier, 3)); Coaching.Say("journal"); }   // 12/09 coaching reader: the first lead
    }

    public static string LeadText(string id) { Ensure(); int t = LeadTierOf(id); return t == 0 ? "" : Leads["lead." + Bare(id)].Tiers.FirstOrDefault(x => x.Tier == t)?.Text ?? ""; }
    public static bool LeadMarksMap(string id) { Ensure(); int t = LeadTierOf(id); return t > 0 && Leads["lead." + Bare(id)].Tiers.Any(x => x.Tier <= t && x.MarksMap); }
}
