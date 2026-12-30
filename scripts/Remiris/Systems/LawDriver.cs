using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// The city's law as pure rules (systems thread 12/02; Crime and wanted numbers v1, data/law/crimes.json and
/// levels.json; Oriid 13:05 ET: GTA-like wanted levels, guards, bounty hunters, people killed in the city come back and
/// remember). Works across the whole city, not only the Ring, and keeps everything in the world state so it saves:
/// heat (law.heat), level (wanted), fines owed (law.fines_owed), hours at level 4 (law.manhunt_min), bounty (law.bounty),
/// remembered faces (law.remember.&lt;personId&gt;), hot goods days (law.hot.&lt;crime&gt;), district heat bonus.
/// The game thread's Law node (Story/Law.cs) can keep its witnesses and guards and call these for the numbers:
///   Witness(crime, district, isGuard, cover) when someone sees a crime -> seconds until reported (0 = at once)
///   Report(crime, district, cover, spread) when the report lands      -> new level
///   Unseen(dt) every frame the guards cannot see the player           -> heat drains after the level's loseSeconds
///   Caught(guard) / Bribe(rng) / PayOnTheSpot() when a guard reaches them
///   Killed(personId) / Dawn(day) for the dead remembering
/// </summary>
public static class LawDriver
{
    public sealed record Crime(string Id, int Heat, int HotDays, bool ReturnsNextDay, int DistrictBonus, int BonusDays, bool SendsHunters, int PerSpread, float GuardSeenMult, bool CrowdAtOnce);
    public sealed record Level(int N, string Name, int Heat, int Fine, float LoseSeconds, float ArriveSeconds, bool CellNight, bool MustLeaveDistrict, bool ClosesRail, int ServiceOrders);

    public static readonly Dictionary<string, Crime> Crimes = new();
    public static readonly List<Level> Levels = new();
    public static float RepeatSameDistrict = 0.25f, ReportMin = 15f, ReportMax = 30f, UnknownBelow = 0.4f, DecayPerSecond = 1f;
    public static int HushMin = 10, HushMax = 50, ClothesDays = 2;
    public static readonly Dictionary<string, float> Recog = new() { ["hood"] = 0.3f, ["mask"] = 0.5f, ["night"] = 0.2f, ["rainOrFog"] = 0.15f, ["over20m"] = 0.3f };
    public static readonly Dictionary<string, float> StandingMult = new() { ["honoured"] = 0.5f, ["trusted"] = 0.75f, ["neutral"] = 1f, ["wary"] = 1.25f, ["hostile"] = 1.5f };
    public static float BribeShare = 0.5f, BribeRefuse = 0.33f;
    public static int BountyBase = 300, BountyPerKill = 100, BountyMax = 2000, Level5AfterMinutes = 180, FastTravelBlockedFrom = 2;
    /// <summary>Design audit 12/16: the highest wanted level a report can raise (the Ring hub's mild law sets 2).</summary>
    public const int NoCap = 5;
    public static int CapLevel = NoCap;
    static bool _loaded;

    public static event Action<int, int> LevelChanged;   // (old, new)
    public static event Action<string> Notice;
    /// <summary>(role, state) a law moment someone voices: a guard catching the player, a bribe taken, a witness running
    /// (systems lane 12/10: Systems/AmbientLines plays one lb_&lt;role&gt;_&lt;state&gt;_N line). Level changes go by LevelChanged.</summary>
    public static event Action<string, string> Said;
    /// <summary>(crime, district) a report reached the guard: somebody knows it was the player (12/30, Systems/Deeds).</summary>
    public static event Action<string, string> Reported;
    public static void Say(string role, string state) => Said?.Invoke(role, state);

    public static List<string> Load()
    {
        var errs = new List<string>(); _loaded = true; Crimes.Clear(); Levels.Clear();
        try
        {
            using (var c = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://data/law/crimes.json")))
            {
                var r = c.RootElement;
                foreach (var x in r.GetProperty("crimes").EnumerateArray())
                {
                    int I(string k) => x.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;
                    bool B(string k) => x.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
                    float gm = x.TryGetProperty("guardSeenMult", out var g) ? g.GetSingle() : 1f;
                    Crimes[x.GetProperty("id").GetString()] = new Crime(x.GetProperty("id").GetString(), I("heat"), I("hotDays"), B("returnsNextDay"), I("districtHeatBonus"), I("bonusDays"), B("sendsHunters"), I("perSpread"), gm, B("crowdNoticesAtOnce"));
                }
                RepeatSameDistrict = r.GetProperty("repeatSameDistrictDay").GetSingle();
                foreach (var kv in r.GetProperty("guardStandingMult").EnumerateObject()) StandingMult[kv.Name] = kv.Value.GetSingle();
                var w = r.GetProperty("witness");
                ReportMin = w.GetProperty("reportSeconds")[0].GetSingle(); ReportMax = w.GetProperty("reportSeconds")[1].GetSingle();
                HushMin = w.GetProperty("hushCost")[0].GetInt32(); HushMax = w.GetProperty("hushCost")[1].GetInt32();
                var rc = r.GetProperty("recognition");
                foreach (var kv in rc.GetProperty("minus").EnumerateObject()) Recog[kv.Name] = kv.Value.GetSingle();
                UnknownBelow = rc.GetProperty("unknownBelow").GetSingle(); ClothesDays = rc.GetProperty("clothesRememberedDays").GetInt32();
            }
            using (var l = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://data/law/levels.json")))
            {
                var r = l.RootElement;
                foreach (var x in r.GetProperty("levels").EnumerateArray())
                {
                    int n = x.GetProperty("level").GetInt32();
                    float F(string k) => x.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : 0f;
                    bool B(string k) => x.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.True;
                    if (n == 5)
                    {
                        Level5AfterMinutes = (int)(F("fromLevel4Hours") * 60f); BountyBase = (int)F("bountyBase"); BountyPerKill = (int)F("bountyPerKill"); BountyMax = (int)F("bountyMax");
                        Levels.Add(new Level(5, x.GetProperty("name").GetString(), int.MaxValue, BountyBase, float.MaxValue, 0f, true, true, true, 0));
                        continue;
                    }
                    Levels.Add(new Level(n, x.GetProperty("name").GetString(), (int)F("heat"), (int)F("fine"), F("loseSeconds"), F("arriveSeconds"), B("cellNight"), B("mustLeaveDistrict"), B("closesRail"), (int)F("serviceOrders")));
                }
                DecayPerSecond = r.GetProperty("heatDecayPerSecondUnseen").GetSingle();
                var br = r.GetProperty("bribe"); BribeShare = br.GetProperty("shareOfFine").GetSingle(); BribeRefuse = br.GetProperty("refuseChance").GetSingle();
                FastTravelBlockedFrom = r.GetProperty("fastTravelBlockedFrom").GetInt32();
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException) { errs.Add("law: " + ex.Message); }
        for (int i = 1; i < Levels.Count; i++) if (Levels[i].N != Levels[i - 1].N + 1) errs.Add("law: levels out of order");
        return errs;
    }
    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[law] " + e); }

    // ---- state
    public static float Heat => WorldState.GetInt("law.heat") / 10f;
    static void SetHeat(float h) => WorldState.Set("law.heat", (int)MathF.Round(Mathf.Max(0f, h) * 10f));
    public static int Wanted => WorldState.GetInt("wanted");
    public static int FinesOwed => WorldState.GetInt(Purse.FinesKey);
    public static int Bounty => WorldState.GetInt("law.bounty");
    public static bool FastTravelBlocked => Wanted >= FastTravelBlockedFrom;
    static float _unseen;

    public static Level LevelFor(float heat) { Ensure(); return Levels.LastOrDefault(l => l.N < 5 && heat >= l.Heat); }

    static void SetLevel(int n)
    {
        int old = Wanted;
        if (old == n) return;
        WorldState.Set("wanted", n);
        LevelChanged?.Invoke(old, n);
    }

    /// <summary>Guard standing word from the Ring Guard's standing.</summary>
    public static string GuardStanding() => Standing.Word(Standing.Of("guard")) switch
    {
        "trusted" => "trusted",
        "liked" => "neutral",
        "unknown" => "neutral",
        "doubted" => "wary",
        _ => "hostile",
    };

    /// <summary>How sure a witness is it was the player: 1 minus hood, mask, night, rain or fog, distance. Below 0.4 it was
    /// "an unknown person" and no warrant follows. Someone who died by the player's hand and came back always knows them.</summary>
    public static float Recognition(IEnumerable<string> cover, string witnessId = "")
    {
        Ensure();
        if (witnessId.Length > 0 && StoryFlags.Has("law.remember." + witnessId)) return 1f;
        float r = 1f;
        foreach (var c in cover ?? Array.Empty<string>()) if (Recog.TryGetValue(c, out var m)) r -= m;
        return Mathf.Clamp(r, 0f, 1f);
    }

    /// <summary>Someone saw a crime. Seconds until it reaches a guard: 0 if a guard saw it or the crime is loud
    /// (power on people), else 15-30 s (the player can hush them for 10-50 marks in that time, see <see cref="Hush"/>).
    /// -1 means nothing follows (unknown person).</summary>
    public static float Witness(string crime, bool isGuard, IEnumerable<string> cover, Random rng, string witnessId = "")
    {
        Ensure();
        if (!Crimes.TryGetValue(crime, out var c)) return -1f;
        if (Recognition(cover, witnessId) < UnknownBelow) { Notice?.Invoke("Someone saw it, but not who."); return -1f; }
        if (isGuard || c.CrowdAtOnce) return 0f;
        return ReportMin + (float)rng.NextDouble() * (ReportMax - ReportMin);
    }

    /// <summary>The hush price for a witness who has not reached a guard yet (more for worse crimes). The dead who
    /// remember cannot be hushed: returns -1.</summary>
    public static int Hush(string crime, string witnessId = "")
    {
        Ensure();
        if (witnessId.Length > 0 && StoryFlags.Has("law.remember." + witnessId)) return -1;
        int h = Crimes.TryGetValue(crime, out var c) ? c.Heat : 10;
        return Math.Clamp(HushMin + (h - 5) * (HushMax - HushMin) / 65, HushMin, HushMax);
    }

    /// <summary>A report reaches the guard: heat goes up by the crime, x0.25 for a repeat in the same district the same
    /// day, x the guards' standing, x2 for arson a guard saw, +5 per building a fire spread to. Returns the new level.</summary>
    public static int Report(string crime, string district, int day, bool guardSaw = false, int spread = 0)
    {
        Ensure();
        if (!Crimes.TryGetValue(crime, out var c)) return Wanted;
        string rep = $"law.rep.{district}.{crime}";
        bool repeat = WorldState.Get(rep) == day.ToString();
        WorldState.Set(rep, day.ToString());
        float h = c.Heat + c.PerSpread * spread;
        if (guardSaw) h *= c.GuardSeenMult;
        if (repeat) h *= RepeatSameDistrict;
        h *= StandingMult.TryGetValue(GuardStanding(), out var m) ? m : 1f;
        if (c.HotDays > 0) WorldState.Set("law.hot." + crime, day + c.HotDays);
        if (c.DistrictBonus > 0) WorldState.Set($"law.district.{district}", day + c.BonusDays);
        SetHeat(Heat + h);
        _unseen = 0f;
        if (Wanted < 5) SetLevel(Math.Min(CapLevel, LevelFor(Heat)?.N ?? 0));
        if (c.SendsHunters && Wanted >= 4) AddBounty(BountyPerKill);
        Reported?.Invoke(crime, district);
        return Wanted;
    }

    /// <summary>A district marked by a recent killing: the watch is jumpier there (+10 heat on any report) for 3 days.</summary>
    public static bool DistrictTense(string district, int day) => WorldState.GetInt($"law.district.{district}") >= day;
    public static bool CarryingHotGoods(string crime, int day) => WorldState.GetInt("law.hot." + crime) >= day;

    /// <summary>Every frame no guard sees the player. After the level's loseSeconds, heat drains 1 a second. Level 5 never
    /// drains (a bounty is paid, not outrun). <paramref name="gameMinutes"/> is the in-game minutes this frame (for level 5).</summary>
    public static void Unseen(float dt) { Ensure(); _unseen += dt; Drain(dt); }
    public static void Seen() => _unseen = 0f;

    static void Drain(float dt)
    {
        if (Wanted >= 5 || Heat <= 0f) return;
        var row = LevelFor(Heat);
        if (row != null && _unseen < row.LoseSeconds) return;
        SetHeat(Heat - DecayPerSecond * dt);
        SetLevel(Math.Min(CapLevel, LevelFor(Heat)?.N ?? 0));
    }

    /// <summary>In-game time passing at level 4: three hours of Manhunt turn into a Bounty (level 5).</summary>
    public static void Minutes(int gameMinutes)
    {
        Ensure();
        if (Wanted != 4) { WorldState.Set("law.manhunt_min", 0); return; }
        int m = WorldState.GetInt("law.manhunt_min") + gameMinutes;
        WorldState.Set("law.manhunt_min", m);
        if (m >= Level5AfterMinutes) { SetLevel(5); AddBounty(BountyBase); Notice?.Invoke("A price is on your head. Hunters will come."); }
    }

    static void AddBounty(int marks) => WorldState.Set("law.bounty", Math.Min(BountyMax, Bounty + marks));

    /// <summary>Hunters sent per day by the bounty bands (data: one a day, more at higher bounties).</summary>
    public static int HuntersToday() => Wanted < 5 ? 0 : Bounty >= 1200 ? 3 : Bounty >= 600 ? 2 : 1;

    /// <summary>A guard reached the player and they gave up: fine added (fines owed), a night in the cells from level 3,
    /// service orders at level 4. Returns what happened. Level 5 cannot be settled by a guard: pay the bounty.</summary>
    public static string Caught(string guard = "a guard")
    {
        Ensure();
        int lv = Wanted;
        if (lv <= 0) return "";
        if (lv >= 5) return "bounty: pay it at the Gate Ward office";
        var row = Levels.First(l => l.N == lv);
        if (row.Fine <= 0 && !row.CellNight && row.ServiceOrders <= 0) { Clear(); return $"{guard} warns you off"; }   // level 1 warns only (RAM-44, 12/09)
        WorldState.Set(Purse.FinesKey, FinesOwed + row.Fine);
        Clear();
        if (row.ServiceOrders > 0) { WorldState.Add("law.service_orders", row.ServiceOrders); return $"hearing at the Council Hall: fine {row.Fine} or {row.ServiceOrders} service orders"; }
        return row.CellNight ? $"{guard} takes you in: fine {row.Fine} and a night in the cells" : $"{guard} writes you up: fine {row.Fine}";
    }

    /// <summary>Offer a bribe: half the fine, only if the guards think no worse than wary of the player; a third refuse
    /// (and the offer adds a theft-sized report). True when it clears the level.</summary>
    public static bool Bribe(Random rng, string district = "", int day = 0)
    {
        Ensure();
        int lv = Wanted;
        if (lv <= 0 || lv >= 4) return false;
        if (GuardStanding() == "hostile") return false;
        int price = (int)MathF.Ceiling(Levels.First(l => l.N == lv).Fine * BribeShare);
        if (!Purse.CanPay(price)) return false;
        if (rng.NextDouble() < BribeRefuse) { Say("guard", "bribe_no"); Report("theft", district, day); Notice?.Invoke("The guard looks at the coins, then at you."); return false; }
        Purse.Pay(price, "bribe");
        Say("guard", "bribe_yes");
        Clear();
        return true;
    }

    /// <summary>Pay the bounty at the Gate Ward office: clears level 5.</summary>
    public static bool PayBounty()
    {
        if (Wanted < 5 || !Purse.Pay(Bounty, "bounty")) return false;
        WorldState.Set("law.bounty", 0); Clear(); return true;
    }

    /// <summary>Lying low in a safehouse (Property.LieLow): the warrant is dropped.</summary>
    public static void Clean() => Clear();
    static void Clear() { SetHeat(0f); _unseen = 0f; WorldState.Set("law.manhunt_min", 0); SetLevel(0); }

    /// <summary>The player killed someone inside the walls. The King's Restoration brings them back at the next dawn
    /// (Oriid: they come back later and remember). Cult kills are final: pass <paramref name="cult"/>.</summary>
    public static void Killed(string personId, int day, bool cult = false)
    {
        if (cult || string.IsNullOrEmpty(personId)) return;
        WorldState.Set("law.dead." + personId, day);
        Say("townsfolk", personId.GetHashCode() % 3 == 0 ? "dead_family" : "dead");
    }
    public static bool IsDead(string personId, int day) => WorldState.Get("law.dead." + personId).Length > 0 && WorldState.GetInt("law.dead." + personId) >= day;

    /// <summary>Once a day at dawn: the city's dead from before today walk again, and remember the player.</summary>
    public static List<string> Dawn(int day)
    {
        var back = new List<string>();
        foreach (var f in StoryFlags.All.Where(f => f.StartsWith(WorldState.ValuePrefix + "law.dead.")).ToList())
        {
            string rest = f[(WorldState.ValuePrefix + "law.dead.").Length..];
            int eq = rest.IndexOf('=');
            if (eq < 0) continue;
            string id = rest[..eq];
            if (!int.TryParse(rest[(eq + 1)..], out var died) || died >= day) continue;
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + "law.dead." + id + "=");
            StoryFlags.Set("law.remember." + id);
            back.Add(id);
        }
        return back;
    }

    // ------------------------------------------------------------------ self-test

    public static List<string> Validate()
    {
        var errs = Load();
        var saved = StoryFlags.All.ToList();
        float savedUnseen = _unseen;
        try
        {
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + "law."); StoryFlags.ClearPrefix("law."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "wanted=");
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + "standing.guard="); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "money=");
            var rng = new Random(5);
            if (Witness("theft", false, new[] { "hood", "mask", "night" }, rng) != -1f) errs.Add("law self-test: a hooded, masked thief at night was recognised");
            float t = Witness("theft", false, null, rng);
            if (t < ReportMin || t > ReportMax) errs.Add($"law self-test: a citizen reported in {t:0.0}s, outside 15-30");
            if (Witness("power_on_people", false, null, rng) != 0f || Witness("theft", true, null, rng) != 0f) errs.Add("law self-test: a guard or a crowd did not report at once");
            Report("theft", "lumen_ring", 1);
            if (Wanted != 1) errs.Add($"law self-test: theft gave level {Wanted}, expected Noticed (1)");
            Report("theft", "lumen_ring", 1);
            if (Mathf.Abs(Heat - 12.5f) > 0.05f) errs.Add($"law self-test: a same-day repeat in the district did not count a quarter ({Heat})");
            Report("kill_citizen", "lumen_ring", 1);
            if (Wanted != 2 || !DistrictTense("lumen_ring", 3) || DistrictTense("lumen_ring", 5)) errs.Add($"law self-test: a killing on top of two thefts gave level {Wanted} (expected Wanted), or the district did not stay tense 3 days");
            Report("assault", "lumen_ring", 1);
            if (Wanted != 3) errs.Add($"law self-test: an assault on top made level {Wanted}, expected Hunted");
            // heat holds while hidden for the level's lose time, then drains
            float h0 = Heat; for (int i = 0; i < 80; i++) Unseen(1f);
            if (Heat != h0) errs.Add("law self-test: heat drained before Hunted's 90 s");
            for (int i = 0; i < 40; i++) Unseen(1f);
            if (Heat >= h0) errs.Add("law self-test: heat did not drain once out of sight long enough");
            Seen();
            // caught at level 3: fine and a cell night
            Report("assault", "veinworks", 1);   // back up to Hunted
            string r = Caught();
            if (FinesOwed != 300 || Wanted != 0 || !r.Contains("night")) errs.Add($"law self-test: caught at Hunted gave '{r}', owed {FinesOwed}");
            // bribe at level 2
            Report("assault", "dustveil", 2); Report("theft", "dustveil", 2);
            WorldState.Set(Purse.MoneyKey, 500);
            bool paid = false; for (int i = 0; i < 6 && !paid && Wanted == 2; i++) paid = Bribe(new Random(i));
            if (!paid && Wanted == 2) errs.Add("law self-test: no bribe went through in six tries");
            if (paid && Purse.Marks != 450) errs.Add($"law self-test: the bribe cost {500 - Purse.Marks}, expected half the 100 fine");
            // manhunt -> bounty after 3 hours
            WorldState.Set("wanted", 0); SetHeat(0f);
            Report("kill_guard", "civic_heart", 4); Report("kill_guard", "veinworks", 4);
            if (Wanted != 4) errs.Add($"law self-test: two guards killed gave level {Wanted}, expected Manhunt");
            Minutes(170); if (Wanted != 4) errs.Add("law self-test: Bounty came early");
            Minutes(20);
            if (Wanted != 5 || Bounty < BountyBase || HuntersToday() < 1) errs.Add("law self-test: three hours of Manhunt did not become a Bounty with hunters");
            for (int i = 0; i < 400; i++) Unseen(1f);
            if (Wanted != 5) errs.Add("law self-test: a Bounty drained away");
            if (Caught().Contains("fine")) errs.Add("law self-test: a guard settled a Bounty");
            WorldState.Set(Purse.MoneyKey, 5000);
            if (!PayBounty() || Wanted != 0) errs.Add("law self-test: paying the bounty did not clear it");
            // the dead remember
            Killed("baker_ilse", 7); Killed("cult_adept_3", 7, cult: true);
            if (Dawn(7).Count != 0) errs.Add("law self-test: the dead came back the same day");
            var back = Dawn(8);
            if (!back.Contains("baker_ilse") || back.Contains("cult_adept_3")) errs.Add("law self-test: the Restoration did not bring back exactly the city's dead");
            if (Recognition(new[] { "hood", "mask", "night" }, "baker_ilse") != 1f || Hush("theft", "baker_ilse") != -1) errs.Add("law self-test: the returned dead do not remember the player");
        }
        finally { StoryFlags.Load(saved); _unseen = savedUnseen; }
        return errs;
    }
}
