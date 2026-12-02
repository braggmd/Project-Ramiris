using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// The Lockdown shelter, the home base (OPTION, systems thread; data/home/shelter.json, home base doc v1;
/// shape decided by Oriid: both, shelter first [15:45 12/02/2026]).
/// All state is flags and world values, so it saves with the game and needs no save change:
///   ws.home.stage=&lt;stage id&gt; (the last stage built), home.&lt;room&gt; (built rooms), home.resident.&lt;id&gt; (who lives there),
///   ws.home.residents=&lt;n&gt;, ws.home.job.&lt;room&gt;=&lt;day&gt; (the power job done that day), home.raid.done / home.raid.lost.
/// Free stages build themselves the moment they open (it listens to WorldState.Changed). Stages and rooms that cost
/// money are built by <see cref="BuildStage"/> and <see cref="BuildRoom"/>. Money and materials go through the two
/// hooks <see cref="TrySpend"/> and <see cref="TryTake"/>, so the game wires its own purse and inventory.
/// </summary>
public static class Shelter
{
    public const string DataPath = "res://data/home/shelter.json";
    public const string StageKey = "home.stage", ResidentsKey = "home.residents", JobKey = "home.job.";
    public const string RoomPrefix = "home.", ResidentPrefix = "home.resident.", RaidDone = "home.raid.done", RaidLost = "home.raid.lost";

    public sealed class Stage { public string Id; public int Act; public string Flag, At; public string[] Rooms; public bool PerResident; public int Cost; public (string Item, int N)[] Needs = Array.Empty<(string, int)>(); }
    public sealed class Room { public string Id, Power, PowerJob, Resident; public int Cost; public string[] Does = Array.Empty<string>(); public Dictionary<string, double> WithPower = new(), WithoutPower = new(), Effect = new(); }
    public sealed class Resident { public string Id, Needs, Brings, From; public int Count = 1; }

    public static List<Stage> Stages { get; private set; } = new();
    public static List<Room> Rooms { get; private set; } = new();
    public static List<Resident> Residents { get; private set; } = new();
    public static int Cap { get; private set; } = 12;
    public static int SanctuaryBelowWarrant { get; private set; } = 4;
    public static (string Kind, int N)[] RaidFoes { get; private set; } = Array.Empty<(string, int)>();

    /// <summary>Spend marks. Default: the world value "money". Return false if the player cannot pay.</summary>
    public static Func<int, bool> TrySpend = cost =>
    {
        if (cost <= 0) return true;
        int have = WorldState.GetInt("money");
        if (have < cost) return false;
        WorldState.Set("money", have - cost);
        return true;
    };
    /// <summary>Take materials. Default: always true until the inventory is wired (one line for the game thread).</summary>
    public static Func<string, int, bool> TryTake = (item, n) => true;
    /// <summary>The current act. Default: the highest campaign.chapter.&lt;act&gt;.* flag, or ws.act if set.</summary>
    public static Func<int> Act = () =>
    {
        int ws = WorldState.GetInt("act");
        if (ws > 0) return ws;
        int best = 0;
        foreach (var f in StoryFlags.All)
            if (f.StartsWith("campaign.chapter."))
            {
                var tail = f["campaign.chapter.".Length..];
                int dot = tail.IndexOf('.');
                if (int.TryParse(dot > 0 ? tail[..dot] : tail, out int a)) best = Math.Max(best, a);
            }
        return best;
    };
    /// <summary>The in-game day number, for once-a-day power jobs. Default: world value "days".</summary>
    public static Func<int> Day = () => WorldState.GetInt("days");

    static bool _loaded, _hooked;

    public static List<string> Load()
    {
        var errs = new List<string>();
        Stages = new(); Rooms = new(); Residents = new();
        var text = FileAccess.FileExists(DataPath) ? FileAccess.GetFileAsString(DataPath) : "";
        var v = string.IsNullOrEmpty(text) ? default : Json.ParseString(text);
        if (v.VariantType != Variant.Type.Dictionary) { errs.Add($"{DataPath}: missing or not JSON"); _loaded = true; return errs; }
        var d = v.AsGodotDictionary();
        if (d.ContainsKey("residentCap")) Cap = d["residentCap"].AsInt32();
        if (d.ContainsKey("sanctuary") && d["sanctuary"].AsGodotDictionary().ContainsKey("belowWarrant")) SanctuaryBelowWarrant = d["sanctuary"].AsGodotDictionary()["belowWarrant"].AsInt32();
        foreach (var row in Arr(d, "stages"))
        {
            var o = row.AsGodotDictionary();
            var op = o.ContainsKey("opens") ? o["opens"].AsGodotDictionary() : new Godot.Collections.Dictionary();
            var s = new Stage
            {
                Id = S(o, "id"),
                Act = op.ContainsKey("act") ? op["act"].AsInt32() : 0,
                Flag = S(op, "flag", null),
                At = S(op, "at", null),
                Cost = o.ContainsKey("cost") && o["cost"].VariantType != Variant.Type.String ? o["cost"].AsInt32() : 0,
            };
            if (o.ContainsKey("rooms") && o["rooms"].VariantType == Variant.Type.String) s.PerResident = true;
            s.Rooms = o.ContainsKey("rooms") && o["rooms"].VariantType == Variant.Type.Array ? o["rooms"].AsGodotArray().Select(x => x.AsString()).ToArray() : Array.Empty<string>();
            if (o.ContainsKey("needs")) s.Needs = o["needs"].AsGodotArray().Select(x => { var a = x.AsGodotArray(); return (a[0].AsString(), a[1].AsInt32()); }).ToArray();
            Stages.Add(s);
        }
        foreach (var row in Arr(d, "rooms"))
        {
            var o = row.AsGodotDictionary();
            var r = new Room { Id = S(o, "id"), Power = S(o, "power", null), PowerJob = S(o, "powerJob", null), Resident = S(o, "resident", null), Cost = o.ContainsKey("cost") ? o["cost"].AsInt32() : 0 };
            if (o.ContainsKey("does")) r.Does = o["does"].AsGodotArray().Select(x => x.AsString()).ToArray();
            Nums(o, "withPower", r.WithPower); Nums(o, "withoutPower", r.WithoutPower); Nums(o, "effect", r.Effect);
            Rooms.Add(r);
        }
        foreach (var row in Arr(d, "residents"))
        {
            var o = row.AsGodotDictionary();
            Residents.Add(new Resident { Id = S(o, "id"), Needs = S(o, "needs", null), Brings = S(o, "brings", null), From = S(o, "from", null), Count = o.ContainsKey("count") ? o["count"].AsInt32() : 1 });
        }
        if (d.ContainsKey("act4Raid") && d["act4Raid"].AsGodotDictionary().ContainsKey("foes"))
            RaidFoes = d["act4Raid"].AsGodotDictionary()["foes"].AsGodotArray().Select(x => { var a = x.AsGodotArray(); return (a[0].AsString(), a[1].AsInt32()); }).ToArray();
        // Cross-checks.
        var roomIds = Rooms.Select(r => r.Id).ToHashSet();
        var resIds = Residents.Select(r => r.Id).ToHashSet();
        foreach (var s in Stages) foreach (var r in s.Rooms) if (!roomIds.Contains(r)) errs.Add($"{DataPath}: stage {s.Id} names room {r}, which is not in rooms");
        foreach (var r in Rooms) if (r.Resident != null && !resIds.Contains(r.Resident)) errs.Add($"{DataPath}: room {r.Id} needs resident {r.Resident}, who is not in residents");
        foreach (var r in Residents) if (r.Brings != null && !roomIds.Contains(r.Brings)) errs.Add($"{DataPath}: resident {r.Id} brings room {r.Brings}, which is not in rooms");
        _loaded = true;
        return errs;
    }

    static IEnumerable<Variant> Arr(Godot.Collections.Dictionary d, string k) => d.ContainsKey(k) ? d[k].AsGodotArray() : new Godot.Collections.Array();
    static string S(Godot.Collections.Dictionary o, string k, string def = "") => o.ContainsKey(k) && o[k].VariantType != Variant.Type.Nil ? o[k].AsString() : def;
    static void Nums(Godot.Collections.Dictionary o, string k, Dictionary<string, double> into)
    {
        if (!o.ContainsKey(k)) return;
        foreach (var kv in o[k].AsGodotDictionary()) if (kv.Value.VariantType is Variant.Type.Int or Variant.Type.Float) into[kv.Key.AsString()] = kv.Value.AsDouble();
    }

    static void Ensure()
    {
        if (!_loaded) foreach (var e in Load()) GD.PushWarning("[shelter] " + e);
        if (_hooked) return;
        _hooked = true;
        WorldState.Hook();
        WorldState.Changed += (_, _) => AutoBuild();
    }

    // ---- reading the state ----

    public static bool Has(string flag) => StoryFlags.Has(flag);
    public static bool Built(string roomId) { Ensure(); return Has(RoomPrefix + roomId); }
    public static bool Lives(string residentId) { Ensure(); return Has(ResidentPrefix + residentId) || Has(ResidentPrefix + residentId + ".1"); }
    public static int ResidentCount => WorldState.GetInt(ResidentsKey);
    public static string StageNow => WorldState.Get(StageKey);
    public static bool StageBuilt(string stageId)
    {
        Ensure();
        int at = Stages.FindIndex(s => s.Id == StageNow), want = Stages.FindIndex(s => s.Id == stageId);
        return want >= 0 && at >= want;
    }

    /// <summary>Is this condition true now? "a|b" (any), "k=v" (a ws. value, with or without the ws.), a flag, or a
    /// family with &lt;id&gt; (any id).</summary>
    public static bool Check(string cond)
    {
        if (string.IsNullOrEmpty(cond)) return true;
        foreach (var alt in cond.Split('|'))
        {
            string c = alt.Trim();
            int eq = c.IndexOf('=');
            if (eq > 0)
            {
                string key = c[..eq], val = c[(eq + 1)..];
                if (key.StartsWith(WorldState.ValuePrefix)) key = key[WorldState.ValuePrefix.Length..];
                if (WorldState.Get(key) == val || StoryFlags.Has(c)) return true;
                continue;
            }
            int lt = c.IndexOf("<id>", StringComparison.Ordinal);
            if (lt >= 0)
            {
                string head = c[..lt], tail = c[(lt + 4)..];
                if (StoryFlags.All.Any(f => f.StartsWith(head) && f.EndsWith(tail) && f.Length > head.Length + tail.Length)) return true;
                continue;
            }
            if (StoryFlags.Has(c)) return true;
        }
        return false;
    }

    public static bool StageOpen(Stage s)
    {
        if (s.Act > 0 && Act() < s.Act) return false;
        if (s.At == "lockdown_day1" && !StoryFlags.Has("lockdown.day1.started") && Act() < 1) return false;
        return s.Flag == null || Check(s.Flag);
    }

    /// <summary>The next stage in order, or null when all are built.</summary>
    public static Stage NextStage()
    {
        Ensure();
        int at = Stages.FindIndex(s => s.Id == StageNow);
        return at + 1 < Stages.Count ? Stages[at + 1] : null;
    }

    // ---- building ----

    /// <summary>Builds the next stage if it is open and paid for. Returns "" or the reason it cannot.</summary>
    public static string BuildStage(string stageId)
    {
        Ensure();
        var s = NextStage();
        if (s == null || s.Id != stageId) return StageBuilt(stageId) ? "already built" : "an earlier stage comes first";
        if (!StageOpen(s)) return "not open yet";
        foreach (var (item, n) in s.Needs) if (!TryTake(item, n)) return $"needs {n} {item}";
        if (!TrySpend(s.Cost)) return $"needs {s.Cost} marks";
        WorldState.Set(StageKey, s.Id);
        foreach (var r in s.Rooms) if (RoomResidentOk(r)) StoryFlags.Set(RoomPrefix + r);
        Remiris.Playtest.PlaytestLog.Ev("home.stage", ("id", s.Id));
        return "";
    }

    static bool RoomResidentOk(string roomId)
    {
        var r = Rooms.FirstOrDefault(x => x.Id == roomId);
        return r == null || r.Resident == null || Lives(r.Resident);
    }

    /// <summary>Rooms the player can build now: rooms of built stages waiting on a resident who has arrived, rooms a
    /// resident brings, and the extra rooms (in no stage, no resident) once the per-resident stage is built.</summary>
    public static IEnumerable<Room> Buildable()
    {
        Ensure();
        var inStage = Stages.SelectMany(s => s.Rooms).ToHashSet();
        bool extrasOpen = Stages.Where(s => s.PerResident).Any(s => StageBuilt(s.Id));
        foreach (var r in Rooms)
        {
            if (Built(r.Id)) continue;
            if (r.Resident != null && !Lives(r.Resident)) continue;
            if (inStage.Contains(r.Id)) { if (Stages.Any(s => s.Rooms.Contains(r.Id) && StageBuilt(s.Id))) yield return r; continue; }
            if (r.Resident != null || extrasOpen) yield return r;
        }
    }

    public static string BuildRoom(string roomId)
    {
        Ensure();
        var r = Buildable().FirstOrDefault(x => x.Id == roomId);
        if (r == null) return Built(roomId) ? "already built" : "not available yet";
        if (!TrySpend(r.Cost)) return $"needs {r.Cost} marks";
        StoryFlags.Set(RoomPrefix + r.Id);
        Remiris.Playtest.PlaytestLog.Ev("home.room", ("id", r.Id));
        return "";
    }

    /// <summary>Free stages build themselves when they open; free resident rooms appear when the resident arrives.</summary>
    static bool _auto;
    public static void AutoBuild()
    {
        Ensure();
        if (_auto) return;
        _auto = true;
        try
        {
            for (var s = NextStage(); s != null && s.Cost == 0 && s.Needs.Length == 0 && !s.PerResident && StageOpen(s); s = NextStage())
                BuildStage(s.Id);
            foreach (var r in Buildable().Where(x => x.Cost == 0 && x.Resident != null).ToList()) BuildRoom(r.Id);
        }
        finally { _auto = false; }
    }

    // ---- residents ----

    public static string CanJoin(string residentId)
    {
        Ensure();
        var r = Residents.FirstOrDefault(x => x.Id == residentId);
        if (r == null) return "unknown resident";
        if (!StageBuilt(Stages.FirstOrDefault()?.Id ?? "")) return "the shelter is not open yet";
        if (ResidentCount >= Cap) return "the shelter is full";
        int here = Enumerable.Range(1, r.Count).Count(i => Has(ResidentPrefix + r.Id + (r.Count > 1 ? "." + i : "")));
        if (here >= r.Count) return "already here";
        if (r.Id == "lockdown_household") return Check("household.<id>") && !Has("household.none") ? "" : "no household";
        return Check(r.Needs) ? "" : "not yet";
    }

    /// <summary>A resident moves in. Companions pass their id as the tag (home.resident.companion.&lt;id&gt;).</summary>
    public static string Join(string residentId, string tag = null)
    {
        string why = CanJoin(residentId);
        if (why != "") return why;
        var r = Residents.First(x => x.Id == residentId);
        string flag = ResidentPrefix + r.Id + (r.Count > 1 ? "." + (tag ?? (Enumerable.Range(1, r.Count).First(i => !Has(ResidentPrefix + r.Id + "." + i))).ToString(CultureInfo.InvariantCulture)) : "");
        if (Has(flag)) return "already here";
        StoryFlags.Set(flag);
        if (r.Count > 1) StoryFlags.Set(ResidentPrefix + r.Id);   // "some companion lives here" for room checks
        WorldState.Add(ResidentsKey);
        AutoBuild();
        Remiris.Playtest.PlaytestLog.Ev("home.resident", ("id", r.Id));
        return "";
    }

    // ---- power jobs and bonuses ----

    /// <summary>The player did a room's power job today (lit the stove, filled the cistern...). Returns false if the room
    /// has no job, is not built, or the job was already done today.</summary>
    public static bool DoPowerJob(string roomId)
    {
        Ensure();
        var r = Rooms.FirstOrDefault(x => x.Id == roomId);
        if (r?.PowerJob == null || !Built(roomId)) return false;
        string key = JobKey + roomId;
        int today = Day();
        if (WorldState.Get(key) == today.ToString(CultureInfo.InvariantCulture)) return false;
        WorldState.Set(key, today);
        return true;
    }

    public static bool JobDoneToday(string roomId) => WorldState.Get(JobKey + roomId) == Day().ToString(CultureInfo.InvariantCulture);

    /// <summary>One bonus value across all built rooms: multipliers multiply ("...Mult"), other numbers add. A room's
    /// withPower counts only on days its power job was done; withoutPower counts on the other days.</summary>
    public static double Bonus(string key, double start = double.NaN)
    {
        Ensure();
        bool mult = key.EndsWith("Mult", StringComparison.Ordinal);
        double v = double.IsNaN(start) ? (mult ? 1.0 : 0.0) : start;
        foreach (var r in Rooms.Where(x => Built(x.Id)))
        {
            var src = new List<Dictionary<string, double>> { r.Effect, JobDoneToday(r.Id) ? r.WithPower : r.WithoutPower };
            foreach (var d in src) if (d.TryGetValue(key, out double x)) v = mult ? v * x : v + x;
        }
        return v;
    }

    // ---- sanctuary and the Act 4 raid ----

    /// <summary>Guards do not come in below this warrant. At the level itself the shelter is searched once.</summary>
    public static bool Sanctuary => WorldState.GetInt("wanted") < SanctuaryBelowWarrant;
    public static bool SearchedAtWarrant => WorldState.GetInt("wanted") == SanctuaryBelowWarrant;

    /// <summary>The one Act 4 raid is due: act 4 or later, not run yet, the shelter is open.</summary>
    public static bool RaidDue => Act() >= 4 && !Has(RaidDone) && StageBuilt(Stages.FirstOrDefault()?.Id ?? "");

    /// <summary>Call when the raid fight ends. A lost raid sends residents away until Act 5; the shelter is never destroyed.</summary>
    public static void RaidEnded(bool won)
    {
        StoryFlags.Set(RaidDone);
        if (!won) StoryFlags.Set(RaidLost);
        Remiris.Playtest.PlaytestLog.Ev("home.raid", ("won", won));
    }

    /// <summary>Residents are away after a lost raid until Act 5.</summary>
    public static bool ResidentsAway => Has(RaidLost) && Act() < 5;

    // ---- checks for --validate-data ----

    /// <summary>Data cross-checks plus a run through the rules on a scratch flag set (the live flags are put back).</summary>
    public static List<string> Validate()
    {
        var errs = Load();
        var saved = StoryFlags.All.ToList();
        var spend = TrySpend; var act = Act; var day = Day;
        try
        {
            StoryFlags.Clear();
            int money = 5000, actNow = 1, dayNow = 1;
            TrySpend = c => { if (c > money) return false; money -= c; return true; };
            Act = () => actNow; Day = () => dayNow;
            AutoBuild();
            if (StageNow != Stages.FirstOrDefault()?.Id) errs.Add("shelter self-test: the first stage did not build itself in Act 1");
            if (!Built("bunk")) errs.Add("shelter self-test: the bunk is missing after the first stage");
            if (BuildStage("kitchen_bench") == "") errs.Add("shelter self-test: the kitchen stage built before its flag");
            StoryFlags.Set("labyrinth.pyre.keeper");
            if (BuildStage("kitchen_bench") != "") errs.Add("shelter self-test: the kitchen stage did not build after the Pyre Keeper");
            if (Built("kitchen")) errs.Add("shelter self-test: the kitchen was built with no household resident");
            StoryFlags.Set("household.rook");
            if (Join("lockdown_household") != "") errs.Add("shelter self-test: the household could not move in");
            if (BuildRoom("kitchen") != "" && !Built("kitchen")) errs.Add("shelter self-test: the kitchen did not open with the household");
            if (!DoPowerJob("kitchen") || DoPowerJob("kitchen")) errs.Add("shelter self-test: the power job should work once a day");
            if (Math.Abs(Bonus("mealBuffMult") - 1.25) > 1e-6) errs.Add($"shelter self-test: mealBuffMult with the stove lit should be 1.25, got {Bonus("mealBuffMult")}");
            dayNow = 2;
            if (Math.Abs(Bonus("mealBuffMult") - 1.0) > 1e-6) errs.Add("shelter self-test: yesterday's power job still counted");
            if (Join("smith_apprentice") == "") errs.Add("shelter self-test: the apprentice joined without their quest");
            StoryFlags.Set("quest.sq_vein_shift.done");
            actNow = 2;
            if (Join("smith_apprentice") != "") errs.Add("shelter self-test: the apprentice could not join after their quest");
            for (int i = 0; i < 3; i++) BuildStage(NextStage()?.Id ?? "");
            if (!Buildable().Any(r => r.Id == "smithy_corner")) errs.Add("shelter self-test: the smithy corner is not buildable with the apprentice in");
            WorldState.Set("wanted", 4);
            if (Sanctuary || !SearchedAtWarrant) errs.Add("shelter self-test: warrant 4 should end the sanctuary");
            actNow = 4;
            if (!RaidDue) errs.Add("shelter self-test: the Act 4 raid is not due");
            RaidEnded(false);
            if (RaidDue || !ResidentsAway) errs.Add("shelter self-test: a lost raid should send residents away and not repeat");
        }
        finally
        {
            TrySpend = spend; Act = act; Day = day;
            StoryFlags.Load(saved);
        }
        return errs;
    }
}
