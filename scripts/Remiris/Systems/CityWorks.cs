using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// [DRAFT - Claude] quests thread 12/04. The city's works, funded at the Council Hall (Civic Heart): the big gold sink
/// toward the 100,000 goal (Oriid's card, 12/04: "Fund the city's works"). Data: data/economy/city_works.json from
/// tools/gen_city_works.py. Eight works, 23 stages, 100,000 marks in all.
///
/// Money goes in any amount, toward the next stage the act allows. Once a stage is paid the builders take its days (one
/// a dawn); then it stands: flag works.&lt;id&gt;.&lt;n&gt;, the effect starts and the art swaps (<see cref="Look"/>: ruined, scaffold,
/// restored). One stage builds at a time per work. Every mark given counts toward the purse tiers (<see cref="Given"/> in
/// Wealth.NetWorth): patronage is standing. State in the world state: works.&lt;id&gt;.paid, .stage, .build (days left).
/// Effects read by other systems: <see cref="Mult"/> (buy, income, rail, night_crime, fire_douse, death_cost) and
/// <see cref="AddUp"/> (rebuild_days, siege_wall, lore).
/// </summary>
public static partial class CityWorks
{
    public const string DataPath = "res://data/economy/city_works.json";
    public sealed record Stage(int Cost, int Days, int Act, string Says, Dictionary<string, float> Effect);
    public sealed record Work(string Id, string Name, string District, string About, List<Stage> Stages)
    {
        public string Who = "", Where = ""; public float X, Z;
    }
    /// <summary>Someone who stands in the city for the works: a petitioner (work id) or the clerk ("clerk").</summary>
    public sealed record Spot(string Work, string Who, float X, float Z);

    public static readonly List<Work> Works = new();
    public static int OpensAct = 2, Total;
    public static string Hall = "civic_heart", ClerkWho = "the clerk of works";
    public static float ClerkX, ClerkZ;
    public const string LinesPath = "res://data/text/city_works_lines.json";
    /// <summary>The story thread's lines: plaques by work and stage, the plaque's foot, companions' first-sight lines.</summary>
    public static readonly Dictionary<string, string[]> Plaques = new();
    public static readonly Dictionary<string, Dictionary<string, string>> CompanionLines = new();
    public static string PlaqueFoot = "";
    /// <summary>A companion's line when a work first stands near them (who, line). The level shows it as a bark.</summary>
    public static Action<string, string> Say;
    public static string LastSaid { get; private set; } = "";
    public static float HallReach = 60f;
    public static bool GivenCountsAsWorth = true;
    /// <summary>True when the player stands at the Council Hall (Pause > CITY WORKS shows then).</summary>
    public static Func<bool> AtHall = DefaultAtHall;
    /// <summary>12/04 v10: true while a level has the clerk and petitioners standing in it (Levels/RegionKitTalkSpots);
    /// their talks then play when the player walks up to them, and <see cref="OnArrive"/> hands nothing.</summary>
    public static bool WalkUp;
    /// <summary>Art hook: (parent, work id, stage standing, word ruined / scaffold / restored). Called by <see cref="LookAll"/>
    /// and whenever a work changes. Art's ProxyProps.Work plugs in here.</summary>
    public static Action<Node, string, int, string> Look;
    public static Node LookParent;
    public static Func<int> ActNow = () => Math.Clamp(WorldState.GetInt("act", 1), 1, 5);
    public static event Action<string, int> Finished;   // (work, stage)
    static bool _loaded, _installed;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; Works.Clear(); Total = 0;
        if (!Godot.FileAccess.FileExists(DataPath)) { errs.Add("works: " + DataPath + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DataPath));
            var root = doc.RootElement;
            if (root.TryGetProperty("rules", out var r))
            {
                if (r.TryGetProperty("opensAct", out var oa)) OpensAct = oa.GetInt32();
                if (r.TryGetProperty("hall", out var h)) Hall = h.GetString();
                if (r.TryGetProperty("hallReach", out var hr)) HallReach = hr.GetSingle();
                if (r.TryGetProperty("givenCountsAsWorth", out var g)) GivenCountsAsWorth = g.GetBoolean();
            }
            foreach (var w in root.GetProperty("works").EnumerateArray())
            {
                var stages = new List<Stage>();
                foreach (var s in w.GetProperty("stages").EnumerateArray())
                {
                    var eff = new Dictionary<string, float>();
                    if (s.TryGetProperty("effect", out var e)) foreach (var p in e.EnumerateObject()) eff[p.Name] = p.Value.GetSingle();
                    stages.Add(new Stage(s.GetProperty("cost").GetInt32(), s.GetProperty("days").GetInt32(), s.GetProperty("act").GetInt32(),
                        s.GetProperty("says").GetString(), eff));
                }
                Works.Add(new Work(w.GetProperty("id").GetString(), w.GetProperty("name").GetString(), w.GetProperty("district").GetString(),
                    w.GetProperty("about").GetString(), stages));
            }
            Total = Works.Sum(w => w.Stages.Sum(s => s.Cost));
            if (root.TryGetProperty("clerk", out var ck))
            {
                ClerkWho = ck.GetProperty("who").GetString();
                var at = ck.GetProperty("at"); ClerkX = at[0].GetSingle(); ClerkZ = at[1].GetSingle();
            }
            foreach (var w in root.GetProperty("works").EnumerateArray())
                if (w.TryGetProperty("petitioner", out var pe))
                {
                    var x = Works.First(k => k.Id == w.GetProperty("id").GetString());
                    var at = pe.GetProperty("at");
                    x.Who = pe.GetProperty("who").GetString(); x.Where = pe.GetProperty("where").GetString(); x.X = at[0].GetSingle(); x.Z = at[1].GetSingle();
                }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { errs.Add("works: " + ex.Message); }
        errs.AddRange(LoadLines());
        return errs;
    }

    static List<string> LoadLines()
    {
        var errs = new List<string>();
        Plaques.Clear(); CompanionLines.Clear(); PlaqueFoot = "";
        if (!Godot.FileAccess.FileExists(LinesPath)) { errs.Add("works: " + LinesPath + " not found (story thread's lines)"); return errs; }
        try
        {
            var text = System.Text.RegularExpressions.Regex.Replace(Godot.FileAccess.GetFileAsString(LinesPath), @"^\s*//.*$", "", System.Text.RegularExpressions.RegexOptions.Multiline);
            using var doc = JsonDocument.Parse(text);
            var r = doc.RootElement;
            foreach (var p in r.GetProperty("plaque").EnumerateObject()) Plaques[p.Name] = p.Value.EnumerateArray().Select(x => x.GetString()).ToArray();
            PlaqueFoot = r.TryGetProperty("foot", out var f) ? f.GetString() : "";
            foreach (var w in r.GetProperty("comp").EnumerateObject())
                CompanionLines[w.Name] = w.Value.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString());
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("works lines: " + ex.Message); }
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[works] " + e); }

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        Ensure();
        WorldTime.DawnPassed += (_, _, _) => Dawn();
        PlaceWatch.Arrived += place => OnArrive(place);
        Finished += (id, _) => FirstSight(id);
        StoryFlags.FlagSet += f => { if (f == "works.patron") FirstSight("patron"); };
        InstallBlocks();   // 12/29 rebuilding districts (CityWorksBlocks)
    }

    // ---------------------------------------------------------------- the people (story thread's talks, 12/04)
    /// <summary>Where the clerk and the eight petitioners stand, for the city level to place a body and a talk spot.</summary>
    public static IEnumerable<Spot> Spots()
    {
        Ensure();
        yield return new Spot("clerk", ClerkWho, ClerkX, ClerkZ);
        foreach (var w in Works) if (w.Who.Length > 0) yield return new Spot(w.Id, w.Who, w.X, w.Z);
    }

    static bool Fresh(string talk) => !StoryFlags.Has("scene." + talk) && Dialogue.Playable(talk);

    /// <summary>The talk a petitioner (work id) or the clerk ("clerk") has for the player now, or "".</summary>
    public static string TalkOf(string who)
    {
        Ensure();
        if (ActNow() < OpensAct) return "";
        if (who == "clerk")
        {   // the intro is for before the first gift; once given, the clerk's thanks have already played at the hall (Fund)
            foreach (var t in new[] { "cw_clerk_patron", "cw_clerk_first_gift" }) if (Fresh(t)) return t;
            return !StoryFlags.Has("works.given") && Fresh("cw_clerk_intro") ? "cw_clerk_intro" : "";
        }
        var w = Get(who);
        if (w == null) return "";
        for (int n = StageOf(w.Id); n >= 1; n--) { var t = $"cw_done_{w.Id}_{n}"; if (Fresh(t)) return t; }
        return Paid(w.Id) == 0 && Fresh("cw_ask_" + w.Id) ? "cw_ask_" + w.Id : "";   // the ask is for a work nobody has given to yet
    }

    /// <summary>The player reaches a district: the clerk (at the hall) or a petitioner there hands over their talk, one a visit.</summary>
    public static string OnArrive(string place)
    {
        Ensure();
        if (WalkUp) return "";
        var who = new List<string>();
        if (place == Hall) who.Add("clerk");
        who.AddRange(Works.Where(w => w.District == place).Select(w => w.Id));
        foreach (var x in who) { var t = TalkOf(x); if (t.Length > 0) { CompanionTalks.Hand(t); return t; } }
        return "";
    }

    /// <summary>The first time any stage of a work stands (or the city names you patron), one companion in the party remarks on it.</summary>
    public static string FirstSight(string work)
    {
        string flag = "works." + work + ".seen";
        if (StoryFlags.Has(flag) || !CompanionLines.TryGetValue(work, out var lines)) return "";
        foreach (var c in CompanionRules.Party)
            if (lines.TryGetValue(c, out var line) && line.Length > 0)
            {
                StoryFlags.Set(flag);
                LastSaid = line;
                Say?.Invoke(c, line);
                return line;
            }
        return "";
    }

    /// <summary>The plaque art shows on a standing stage, with its foot line ("" before stage 1).</summary>
    public static string Plaque(string id)
    {
        int st = StageOf(id);
        return st > 0 && Plaques.TryGetValue(id, out var p) && p.Length >= st ? p[st - 1] + (PlaqueFoot.Length > 0 ? "\n" + PlaqueFoot : "") : "";
    }

    // ---------------------------------------------------------------- state
    public static Work Get(string id) { Ensure(); return Works.FirstOrDefault(w => w.Id == id); }
    public static int Paid(string id) => WorldState.GetInt("works." + id + ".paid");
    public static int StageOf(string id) => WorldState.GetInt("works." + id + ".stage");
    public static int BuildDays(string id) => WorldState.GetInt("works." + id + ".build");
    public static bool Building(string id) => BuildDays(id) > 0;
    public static bool Complete(string id) { var w = Get(id); return w != null && StageOf(id) >= w.Stages.Count; }
    /// <summary>Marks given to the eight works alone (the hall's ledger counts these against <see cref="Total"/>).</summary>
    public static int GivenToWorks { get { Ensure(); return Works.Sum(w => Paid(w.Id)); } }
    /// <summary>Every mark given to the city: the works, and the rebuilt blocks' trades.</summary>
    public static int Given => GivenToWorks + BlocksGiven;
    public static int CostTo(Work w, int n) => w.Stages.Take(Math.Clamp(n, 0, w.Stages.Count)).Sum(s => s.Cost);
    /// <summary>The stage the money goes toward now (1-based): the first one not fully paid. 0 when all are paid.</summary>
    public static int PayingToward(string id)
    {
        var w = Get(id); if (w == null) return 0;
        int paid = Paid(id);
        for (int n = 1; n <= w.Stages.Count; n++) if (paid < CostTo(w, n)) return n;
        return 0;
    }
    public static int Owed(string id) { var w = Get(id); int n = PayingToward(id); return w == null || n == 0 ? 0 : CostTo(w, n) - Paid(id); }
    public static string Word(string id) => Building(id) ? "scaffold" : StageOf(id) > 0 ? "restored" : "ruined";

    /// <summary>"" when money can go to the work now, or the reason in the hall clerk's words.</summary>
    public static string Why(string id)
    {
        var w = Get(id);
        if (w == null) return "The clerk has no such work on the rolls.";
        if (ActNow() < OpensAct) return "The council isn't taking money for works yet.";
        int n = PayingToward(id);
        if (n == 0) return Complete(id) ? $"{w.Name} is finished. The city thanks you." : $"{w.Name} is paid for. The builders are on it.";
        if (w.Stages[n - 1].Act > ActNow()) return "The builders can't start the next part until the city is ready for it.";
        if (Purse.Marks <= 0) return "Your purse is empty.";
        return "";
    }

    /// <summary>Give marks to a work, at most what its next stage still needs and what the purse holds. Returns what was
    /// given (0 and a reason when nothing was). A paid stage starts building at once if the work is free.</summary>
    public static int Fund(string id, int marks, out string why)
    {
        why = Why(id);
        if (why.Length > 0 || marks <= 0) { if (why.Length == 0) why = "Nothing given."; return 0; }
        int give = Math.Min(marks, Math.Min(Owed(id), Purse.Marks));
        if (give <= 0 || !Purse.Pay(give, "works." + id)) { why = "Your purse is empty."; return 0; }
        WorldState.Add("works." + id + ".paid", give);
        if (!StoryFlags.Has("works.given")) { StoryFlags.Set("works.given"); if (Fresh("cw_clerk_first_gift")) CompanionTalks.Hand("cw_clerk_first_gift"); }
        TryStart(id);
        Wealth.Note();
        Remiris.Playtest.PlaytestLog.Ev("works.fund", ("work", id), ("marks", give));
        return give;
    }

    static void TryStart(string id)
    {
        var w = Get(id); if (w == null || Building(id)) return;
        int st = StageOf(id);
        if (st >= w.Stages.Count || Paid(id) < CostTo(w, st + 1)) return;
        WorldState.Set("works." + id + ".build", Math.Max(1, w.Stages[st].Days));
        StoryFlags.Set("works." + id + ".building");
        Show(id);
    }

    /// <summary>One dawn: every work under scaffold loses a day; a stage whose days run out stands.</summary>
    public static List<string> Dawn()
    {
        Ensure();
        BlocksDawn();
        var done = new List<string>();
        foreach (var w in Works)
        {
            int d = BuildDays(w.Id);
            if (d <= 0) continue;
            WorldState.Set("works." + w.Id + ".build", d - 1);
            if (d - 1 > 0) continue;
            int st = StageOf(w.Id) + 1;
            WorldState.Set("works." + w.Id + ".stage", st);
            StoryFlags.Clear("works." + w.Id + ".building");
            StoryFlags.Set("works." + w.Id + "." + st);
            done.Add(w.Id);
            Finished?.Invoke(w.Id, st);
            Show(w.Id);
            TryStart(w.Id);
        }
        if (Works.Count > 0 && Works.All(w => Complete(w.Id))) StoryFlags.Set("works.patron");
        return done;
    }

    static void Show(string id) { if (Look != null && LookParent != null && GodotObject.IsInstanceValid(LookParent)) Look(LookParent, id, StageOf(id), Word(id)); }

    /// <summary>Set every work's look under <paramref name="parent"/> (the city level calls it on load).</summary>
    public static void LookAll(Node parent)
    {
        Ensure();
        LookParent = parent;
        foreach (var w in Works) Show(w.Id);
    }

    // ---------------------------------------------------------------- effects
    static float ValueOf(Work w, string key, float none)
    {
        int st = StageOf(w.Id);
        return st > 0 && w.Stages[Math.Min(st, w.Stages.Count) - 1].Effect.TryGetValue(key, out var v) ? v : none;
    }

    /// <summary>The product of every standing work's and fitted trade's multiplier for <paramref name="key"/> (1 when none).</summary>
    public static float Mult(string key) { Ensure(); float m = 1f; foreach (var w in Works) m *= ValueOf(w, key, 1f); foreach (var v in BlockEffects(key)) m *= v; return m; }
    /// <summary>The sum of every standing work's and fitted trade's value for <paramref name="key"/> (0 when none).</summary>
    public static int AddUp(string key) { Ensure(); float a = 0; foreach (var w in Works) a += ValueOf(w, key, 0f); foreach (var v in BlockEffects(key)) a += v; return (int)MathF.Round(a); }

    // ---------------------------------------------------------------- the ledger page's lines
    public static string Line(string id)
    {
        var w = Get(id); if (w == null) return "";
        int st = StageOf(id), n = PayingToward(id);
        string state = Building(id) ? $"building ({BuildDays(id)} days)" : Complete(id) ? "finished" : st > 0 ? $"stage {st} of {w.Stages.Count} stands" : "not started";
        string next = n > 0 ? $"  ·  next: {Owed(id):N0} of {w.Stages[n - 1].Cost:N0} marks to go" : "";
        string says = st > 0 ? w.Stages[st - 1].Says : w.About;
        return $"{w.Name}  ·  {state}{next}\n    {says}";
    }

    public static void Reset()
    {
        StoryFlags.ClearPrefix("works.");
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "works.");
    }

    static bool DefaultAtHall()
    {
        if (WorldMap.PlayerAt?.Invoke() is not { } p) return false;
        var d = WorldMap.Districts.FirstOrDefault(x => x.Id == Hall);
        return d != null && (d.X - p.x) * (d.X - p.x) + (d.Z - p.z) * (d.Z - p.z) <= HallReach * HallReach;
    }

    public static List<string> Validate()
    {
        var errs = Load();
        var keys = new HashSet<string> { "buy", "income", "rail", "night_crime", "fire_douse", "death_cost", "rebuild_days", "siege_wall", "lore" };
        if (Works.Count == 0) errs.Add("works: no works");
        if (Total != 100000) errs.Add($"works: the works should cost 100,000 in all (the king's fortune), they cost {Total:N0}");
        foreach (var w in Works)
        {
            if (!WorldMap.Districts.Any(d => d.Id == w.District)) errs.Add($"works {w.Id}: district {w.District} is not a city district");
            int lastAct = 0;
            foreach (var s in w.Stages)
            {
                if (s.Cost <= 0 || s.Days <= 0) errs.Add($"works {w.Id}: a stage needs a cost and days");
                if (s.Act < lastAct || s.Act < OpensAct || s.Act > 5) errs.Add($"works {w.Id}: stage acts must climb from {OpensAct}");
                lastAct = s.Act;
                foreach (var k in s.Effect.Keys) if (!keys.Contains(k)) errs.Add($"works {w.Id}: unknown effect {k}");
                StoryLint.Line(errs, $"works {w.Id}", s.Says);
            }
            StoryLint.Line(errs, $"works {w.Id}", w.About);
        }
        if (!WorldMap.Districts.Any(d => d.Id == Hall)) errs.Add($"works: the hall district {Hall} is not on the map");
        var talks = new HashSet<string>(Dialogue.Ids());
        foreach (var t in new[] { "cw_clerk_intro", "cw_clerk_first_gift", "cw_clerk_patron" }) if (!talks.Contains(t)) errs.Add($"works: the clerk's talk {t} is missing");
        foreach (var w in Works)
        {
            if (w.Who.Length == 0) errs.Add($"works {w.Id}: no petitioner");
            if (!talks.Contains("cw_ask_" + w.Id)) errs.Add($"works {w.Id}: no cw_ask_{w.Id}");
            for (int n = 1; n <= w.Stages.Count; n++) if (!talks.Contains($"cw_done_{w.Id}_{n}")) errs.Add($"works {w.Id}: no cw_done_{w.Id}_{n}");
            if (!Plaques.TryGetValue(w.Id, out var pl) || pl.Length != w.Stages.Count) errs.Add($"works {w.Id}: needs a plaque for each stage");
            if (!CompanionLines.ContainsKey(w.Id)) errs.Add($"works {w.Id}: no companion lines");
        }
        errs.AddRange(ValidateBlocks(keys));
        return errs;
    }
}
