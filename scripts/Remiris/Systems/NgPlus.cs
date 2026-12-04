using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>v9 New Game+ (OPTION, endings and NG+ thread 12/04). Three jobs the rebirth (Levels/Rebirth) left open:
/// <list type="bullet">
/// <item><b>Rules.</b> ngplus.json's per-run foe rules as switches (Rule(id)) that boss and AI code read: the Regressor
/// wards, Stands with an extra pattern, Keepers with an extra phase, and so on. Health and damage scaling stay in
/// DifficultyRows.</item>
/// <item><b>Remix.</b> Encounters.Plan stages a remixed fight on a NG+ run (data/encounters/_ngplus.json): wards on the
/// tiers the rules name, the Hulks' left hands rotate, a herald may lead, and each run's fresh foe joins some fights. It is
/// deterministic per run and encounter, so a reload stages the same fight and the next life a different one. Story beats
/// (spars, protect and reach fights, Moments, the priests' Stands) are never remixed.</item>
/// <item><b>Carry.</b> What the soul file keeps beyond the soul: the smith's grades and weapon qualities, the worn
/// armour, and the map's remembered outlines (regions seen or charted come back as rumours). Hooked into
/// Rebirth.GearCarry / GearRestore.</item>
/// </list></summary>
public static class NgPlus
{
    public const string Path = "res://data/encounters/_ngplus.json";
    public sealed record RuleDef(string Id, int From, int CarriedAtLeast, int Ward, int[] Tiers, bool CultOnly, string Note);
    public sealed record Join(int Run, string Kind, int Count, int FromAct, float Share, string[] With);

    public static readonly Dictionary<string, int> Tiers = new();
    public static readonly HashSet<string> Cult = new();
    public static readonly List<RuleDef> Rules = new();
    public static readonly HashSet<string> SkipWin = new();
    public static bool SkipMoment = true, SkipStands = true;
    public static int HulkFrom = 2, HeraldFrom = 2;
    public static float HulkShare = 0.5f, HeraldShare = 0.5f;
    public static string[] HulkKinds = Array.Empty<string>();
    public static readonly List<Join> Joins = new();
    static bool _loaded;

    /// <summary>The run number (0 = first life). Tests can override it.</summary>
    public static Func<int> RunNow = () => DifficultyRows.Run;
    public static int CarriedPowers => StoryFlags.All.Count(f => f.StartsWith("carried."));

    static readonly JsonDocumentOptions Opts = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
    static int I(JsonElement e, string k, int d = 0) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : d;
    static float Fl(JsonElement e, string k, float d = 0f) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? (float)v.GetDouble() : d;
    static string[] Arr(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Select(x => x.ToString()).ToArray() : Array.Empty<string>();

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true;
        Tiers.Clear(); Cult.Clear(); Rules.Clear(); SkipWin.Clear(); Joins.Clear();
        if (!Godot.FileAccess.FileExists(Path)) { errs.Add("ng+: data/encounters/_ngplus.json is missing"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Path), Opts);
            var r = doc.RootElement;
            foreach (var kv in r.GetProperty("tiers").EnumerateObject()) Tiers[kv.Name] = kv.Value.GetInt32();
            foreach (var x in Arr(r, "cult")) Cult.Add(x);
            foreach (var x in r.GetProperty("rules").EnumerateArray())
                Rules.Add(new RuleDef(S(x, "id"), I(x, "from", 99), I(x, "carriedAtLeast", 0), I(x, "ward"), Arr(x, "tiers").Select(int.Parse).ToArray(),
                    x.TryGetProperty("cultOnly", out var co) && co.GetBoolean(), S(x, "note")));
            var m = r.GetProperty("remix");
            foreach (var x in Arr(m, "skipWin")) SkipWin.Add(x);
            SkipMoment = !m.TryGetProperty("skipIfMoment", out var sm) || sm.GetBoolean();
            SkipStands = !m.TryGetProperty("skipPriestStands", out var ss) || ss.GetBoolean();
            var h = m.GetProperty("hulkRotate"); HulkFrom = I(h, "from", 2); HulkShare = Fl(h, "share", 0.5f); HulkKinds = Arr(h, "kinds");
            var he = m.GetProperty("heraldFirst"); HeraldFrom = I(he, "from", 2); HeraldShare = Fl(he, "share", 0.5f);
            foreach (var x in m.GetProperty("freshJoins").EnumerateArray())
                Joins.Add(new Join(I(x, "run"), S(x, "kind"), I(x, "count", 1), I(x, "fromAct", 1), Fl(x, "share"), Arr(x, "joinsWith")));
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException or KeyNotFoundException) { errs.Add("ng+: " + ex.Message); }
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) Godot.GD.PushWarning("[ng+] " + e); }

    /// <summary>Hooks the remix into Encounters and the carry into Rebirth. Safe to call again.</summary>
    public static void Install()
    {
        Ensure();
        Encounters.Remix = RemixPlan;
        Remiris.Levels.Rebirth.GearCarry = GatherCarry;
        Remiris.Levels.Rebirth.GearRestore = RestoreCarry;
    }

    // ---------------------------------------------------------------- rules
    static bool Holds(RuleDef r, int run) => r.CarriedAtLeast > 0 ? CarriedPowers >= r.CarriedAtLeast : run >= r.From;
    /// <summary>Is this per-run rule in force now? (Boss and AI code ask by id: stand_extra_pattern, keeper_extra_phase...)</summary>
    public static bool Rule(string id) { Ensure(); int run = RunNow(); return Rules.Any(r => r.Id == id && Holds(r, run)); }
    public static int TierOf(string kind) { Ensure(); return Tiers.GetValueOrDefault(kind, 1); }

    /// <summary>Ward re-forms a foe of this kind starts with on this run (the highest rule that names its tier).</summary>
    public static int WardFor(string kind, bool boss, int run)
    {
        if (boss) return 0;   // bosses read reform_tier3 and keeper rules themselves
        int t = TierOf(kind), w = 0;
        foreach (var r in Rules.Where(r => r.Ward > 0 && Holds(r, run) && r.Tiers.Contains(t) && (!r.CultOnly || Cult.Contains(kind)))) w = Math.Max(w, r.Ward);
        return w;
    }

    // ---------------------------------------------------------------- remix
    static uint Hash(string s, int run, string salt)
    {
        uint h = 2166136261;
        foreach (char c in s + "|" + run + "|" + salt) { h ^= c; h *= 16777619; }
        return h;
    }
    static bool Roll(string id, int run, string salt, float share) => share > 0f && (Hash(id, run, salt) % 1000) < share * 1000f;

    public static bool Remixable(Encounters.Def d) =>
        !SkipWin.Contains(d.Win) && !(SkipMoment && d.Moment > 0) && !(SkipStands && d.Priest.Length > 0) && !d.Id.StartsWith("enc_pq_");

    /// <summary>The Encounters.Remix hook: the staged waves for this run.</summary>
    public static List<Encounters.Wave> RemixPlan(Encounters.Def d, List<Encounters.Wave> plan) => RemixFor(d, plan, RunNow());

    public static List<Encounters.Wave> RemixFor(Encounters.Def d, List<Encounters.Wave> plan, int run)
    {
        Ensure();
        if (run <= 0 && CarriedPowers < 4 || plan == null || plan.Count == 0) return plan;
        bool remix = Remixable(d);
        var waves = plan.Select(w => w with { Foes = w.Foes.Select(f => f with { Ward = WardFor(f.Kind, f.Boss, run) }).ToList() }).ToList();
        if (!remix) return waves;
        if (run >= HulkFrom && HulkKinds.Length > 1 && Roll(d.Id, run, "hulk", HulkShare))
            for (int i = 0; i < waves.Count; i++)
                waves[i] = waves[i] with { Foes = waves[i].Foes.Select(f => Array.IndexOf(HulkKinds, f.Kind) is int k && k >= 0 && !f.Boss
                    ? f with { Kind = HulkKinds[(k + 1 + (int)(Hash(d.Id, run, "hand") % (uint)(HulkKinds.Length - 1))) % HulkKinds.Length] } : f).ToList() };
        if (run >= HeraldFrom && Roll(d.Id, run, "herald", HeraldShare))
        {
            int hw = waves.FindIndex(w => w.Foes.Any(f => f.Kind == "herald"));
            if (hw > 0) { var w = waves[hw]; waves.RemoveAt(hw); waves.Insert(0, w); }
        }
        int act = int.TryParse(d.Act, out int a) ? a : 1;
        foreach (var j in Joins.Where(j => run >= j.Run && act >= j.FromAct))
            if (waves.Any(w => w.Foes.Any(f => j.With.Contains(f.Kind))) && Roll(d.Id, run, j.Kind, j.Share))
                waves.Add(new Encounters.Wave(new List<Encounters.Foe> { new(j.Kind, j.Count, false, "", "NG+ fresh foe (run " + j.Run + ")", WardFor(j.Kind, false, run)) }, "", "ng+ join"));
        return waves;
    }

    // ---------------------------------------------------------------- carry
    static readonly string[] CarryValues = { Smith.GradeKey, Growth.QualityKey, Growth.WornKey, Growth.WornKeyP2, SmithWork.Key };
    sealed class CarryData
    {
        public Dictionary<string, string> Values { get; set; } = new();
        public List<string> Remembered { get; set; } = new();
        /// <summary>12/04 loot: the weapons and armour in the pack (they keep their grades) and the one keepsake.</summary>
        public List<string> Items { get; set; } = new();
        public string Keepsake { get; set; } = "";
    }
    /// <summary>12/04: the one item the player chose to carry (ngplus.json soul.keepsake: "one item of the player's
    /// choice from last life's pack, any kind"). The rebirth screen sets it; empty = the dearest thing in the pack.</summary>
    public const string KeepsakeKey = "ngplus.keepsake_pick";
    public static string KeepsakeNow()
    {
        string pick = WorldState.Get(KeepsakeKey);
        if (pick.Length > 0 && Items.Has(pick)) return pick;
        return Items.All().Select(x => Items.Get(x.Id)).Where(d => d != null && d.Kind is not ("key" or "weapon" or "armour") && !d.QuestItem)
            .OrderByDescending(d => d.Price).ThenBy(d => d.Id).FirstOrDefault()?.Id ?? "";
    }

    /// <summary>Rebirth.GearCarry: the smith's grades, the weapon qualities, the worn armour, and the regions this life saw.</summary>
    public static string GatherCarry()
    {
        var c = new CarryData();
        string vp = WorldState.ValuePrefix;
        foreach (var f in StoryFlags.All)
        {
            if (!f.StartsWith(vp)) continue;
            int eq = f.IndexOf('=');
            if (eq < 0) continue;
            string key = f[vp.Length..eq];
            if (CarryValues.Any(p => key.StartsWith(p)) && key != Smith.FreeKey) c.Values[key] = f[(eq + 1)..];
        }
        foreach (var f in StoryFlags.All)
            foreach (var p in new[] { WorldMap.SeenPrefix, WorldMap.ChartedPrefix })
                if (f.StartsWith(p) && !c.Remembered.Contains(f[p.Length..])) c.Remembered.Add(f[p.Length..]);
        c.Remembered.Sort();
        foreach (var (id, n) in Items.All())
            if (Items.Get(id) is { Kind: "weapon" or "armour" }) c.Items.Add(id);
        c.Keepsake = KeepsakeNow();
        return JsonSerializer.Serialize(c);
    }

    /// <summary>Rebirth.GearRestore: put the carried grades back; remembered regions come back as rumours (their outlines),
    /// so the map knows the shape of the world but the fog is new.</summary>
    public static void RestoreCarry(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        CarryData c;
        try { c = JsonSerializer.Deserialize<CarryData>(json); } catch (JsonException) { return; }
        if (c == null) return;
        foreach (var (k, v) in c.Values) WorldState.Set(k, v);
        foreach (var r in c.Remembered) if (r != "lucendra") StoryFlags.Set(WorldMap.HeardPrefix + r);
        foreach (var id in c.Items ?? new()) if (Items.Known(id) && !Items.Has(id)) Items.Give(id, 1);
        if (!string.IsNullOrEmpty(c.Keepsake) && Items.Known(c.Keepsake)) Items.Give(c.Keepsake, 1);
        WorldMap.Reload();
    }

    // ---------------------------------------------------------------- validate
    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        foreach (var k in Tiers.Keys.Concat(Cult)) if (!Encounters.KnownKind(k)) errs.Add($"ng+: kind {k} is not an encounter kind");
        foreach (var k in HulkKinds) if (!Encounters.KnownKind(k)) errs.Add($"ng+: hulkRotate kind {k} is unknown");
        foreach (var j in Joins) foreach (var k in j.With) if (!Encounters.KnownKind(k)) errs.Add($"ng+: {j.Kind} joins unknown kind {k}");
        foreach (var r in Rules) if (r.Id.Length == 0 || (r.From == 99 && r.CarriedAtLeast == 0)) errs.Add($"ng+: rule {r.Id} needs \"from\" or \"carriedAtLeast\"");
        if (errs.Count > 0) return errs;

        var snap = StoryFlags.All.ToList();
        var run0 = RunNow; var remix0 = Encounters.Remix; var gc = Remiris.Levels.Rebirth.GearCarry; var gr = Remiris.Levels.Rebirth.GearRestore;
        try
        {
            Install();
            StoryFlags.ClearPrefix("carried.");
            RunNow = () => 0;
            var hulkFight = Encounters.Ids().Select(Encounters.Get).FirstOrDefault(d => d != null && Remixable(d) && Encounters.Plan(d.Id) is var pl
                && pl.Any(w => w.Foes.Any(f => HulkKinds.Contains(f.Kind) && !f.Boss)) && pl.Any(w => w.Foes.Any(f => TierOf(f.Kind) == 1 && Cult.Contains(f.Kind) && !f.Boss)));
            if (hulkFight == null) errs.Add("ng+: no remixable fight with a Hulk to test on");
            else
            {
                RunNow = () => 0;
                var first = Encounters.Plan(hulkFight.Id);
                if (first.Any(w => w.Foes.Any(f => f.Ward > 0))) errs.Add("ng+: a first life staged a warded foe");
                RunNow = () => 1;
                var one = Encounters.Plan(hulkFight.Id);
                if (!one.Any(w => w.Foes.Any(f => TierOf(f.Kind) == 2 && f.Ward == 1)) || one.Any(w => w.Foes.Any(f => TierOf(f.Kind) == 1 && f.Ward > 0)))
                    errs.Add($"ng+: run 1 should ward tier 2 foes only ({hulkFight.Id})");
                if (one.Sum(w => w.Foes.Count) != first.Sum(w => w.Foes.Count) || one.Count != first.Count) errs.Add("ng+: run 1 should not remix the waves yet");
                RunNow = () => 3;
                if (!Encounters.Plan(hulkFight.Id).Any(w => w.Foes.Any(f => TierOf(f.Kind) == 1 && Cult.Contains(f.Kind) && !f.Boss && f.Ward == 1)))
                    errs.Add($"ng+: run 3 should ward tier 1 Cult foes ({hulkFight.Id})");
                // over many fights and runs, the remix does change some fights, and the same run stages the same fight twice
                int changed = 0, same = 0, total = 0;
                foreach (var d in Encounters.Ids().Select(Encounters.Get).Where(d => d != null && Remixable(d)))
                    for (int run = 2; run <= 5; run++)
                    {
                        RunNow = () => run;
                        var a = Encounters.Plan(d.Id); var b = Encounters.Plan(d.Id);
                        total++;
                        if (Sig(a) == Sig(b)) same++;
                        RunNow = () => 0;
                        if (Sig(a) != Sig(Encounters.Plan(d.Id))) changed++;
                    }
                if (same != total) errs.Add("ng+: the remix is not the same on a reload");
                if (changed == 0) errs.Add("ng+: no fight changed on runs 2-5");
                var stand = Encounters.Ids().Select(Encounters.Get).FirstOrDefault(d => d != null && d.Priest.Length > 0);
                RunNow = () => 5;
                if (stand != null && Encounters.Plan(stand.Id).Count != Encounters.Get(stand.Id).Waves.Count(w => w.When.Length == 0 || Encounters.IsCue(w.When))) errs.Add("ng+: a priest's Stand was remixed");
                RunNow = () => 6;
                if (!Rule("cassius_all_patterns") || !Rule("stand_extra_pattern")) errs.Add("ng+: run 6 rules are not in force");
                RunNow = () => 0;
                if (Rule("ward_tier2")) errs.Add("ng+: a first life has the Regressor rule");
            }
            // carry: grades, quality, worn armour and remembered regions go round the soul file
            WorldState.Set(Smith.GradeKey + "knights_sword", 3); WorldState.Set(Growth.QualityKey + "knights_sword", "master"); Growth.Wear("plate_vest");
            WorldState.Set(Smith.FreeKey, 2);
            StoryFlags.Set(WorldMap.SeenPrefix + "endless_reach"); StoryFlags.Set(WorldMap.ChartedPrefix + "ice_range");
            Items.Give("scale_hauberk", 1); Items.Give("knights_sword", 1); Items.Give("gilt_signet", 1); Items.Give("thrall_sludge", 3);
            string carry = Remiris.Levels.Rebirth.GearCarry();
            StoryFlags.Clear();
            Remiris.Levels.Rebirth.GearRestore(carry);
            if (Items.Known("scale_hauberk") && (!Items.Has("scale_hauberk") || !Items.Has("knights_sword") || !Items.Has("gilt_signet") || Items.Has("thrall_sludge")))
                errs.Add("ng+: weapons, armour and the keepsake should carry, and nothing else");
            if (Smith.Grade("knights_sword") != 3 || Growth.Quality("knights_sword") != "master" || Growth.Worn != "plate_vest") errs.Add("ng+: the smith's grades, quality or worn armour did not carry");
            if (Smith.FreeGrades != 0) errs.Add("ng+: owed free grades carried (they belong to this life's trust)");
            if (WorldMap.StateOf("endless_reach") != WorldMap.Known.Rumoured || WorldMap.StateOf("ice_range") != WorldMap.Known.Rumoured) errs.Add("ng+: remembered regions did not come back as outlines");
        }
        finally
        {
            StoryFlags.Load(snap); WorldMap.Reload();
            RunNow = run0; Encounters.Remix = remix0; Remiris.Levels.Rebirth.GearCarry = gc; Remiris.Levels.Rebirth.GearRestore = gr;
        }
        return errs;
    }

    static string Sig(List<Encounters.Wave> ws) => string.Join(";", ws.Select((w, i) => "w" + i + ":" + string.Join(",", w.Foes.Select(f => f.Kind + "x" + f.Count))));
}
