using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// Homes and businesses at runtime (systems thread 12/02, DRAFT; Home base v1, data/home/property.json, canon's locked
/// property rules). Pure rules over world values and flags:
///  * buy city homes/businesses from Act 2 (rented room by the week), world homes behind Standing, quests and, for the
///    Rabbit Folk burrow, the Heart (<see cref="RabbitFolk"/>); a loan from a House for what the purse cannot cover;
///  * sell back at <see cref="SellShare"/> of the price, less what is still owed; gifts (the burrow) cannot be sold;
///  * every week (<see cref="Week"/>, from the WorldTime dawn): rent, upkeep, business income (range x district supply,
///    tavern cut by raids and in Act 4, workshop +25% with power jobs), loan interest and the weekly payment;
///  * three missed loan payments: the House seizes the place and offers dirty work to buy it back; seizure never touches
///    the shelter, which is never bought and never lost;
///  * stashes: the shelter's chest, linked to every owned home that "linked_stash"; other homes keep their own chest;
///  * safety: the shelter is always safe (searched once at warrant 4, bounty hunters never enter); a townhouse drops a
///    warrant of 3 or less when you rest there.
/// Keys: flag home.owned.&lt;id&gt;.&lt;place&gt;, values ws.home.&lt;id&gt;.&lt;place&gt;.owner/.paid, ws.debt.&lt;id&gt;.&lt;place&gt;(.missed/.weekly),
/// ws.stash.&lt;chest&gt;.&lt;item&gt;, ws.home.income_week, flag home.seized.&lt;id&gt;.&lt;place&gt;.
/// </summary>
public static class Property
{
    public const string DataPath = "res://data/home/property.json";
    public const float SellShare = 0.6f, LoanDownShare = 0.2f;
    public const int LoanWeeks = 10;

    public sealed record Def(string Id, string Kind, int Price, int RentWeek, int UpkeepWeek, int IncomeMin, int IncomeMax, string[] Gives,
        string[] Places, bool World, string Region, JsonElement Gate, bool Gift, Dictionary<string, JsonElement> DependsOn);

    public static readonly Dictionary<string, Def> Defs = new();
    public static int OpensAct = 2, MissedToSeize = 3;
    public static float WeeklyInterest = 0.1f;
    public static readonly Dictionary<string, float> SupplyIncome = new();
    static bool _loaded;
    static JsonDocument _doc;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; Defs.Clear(); SupplyIncome.Clear();
        if (!Godot.FileAccess.FileExists(DataPath)) { errs.Add("property: " + DataPath + " not found"); return errs; }
        try
        {
            _doc?.Dispose();
            _doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(DataPath));
            var r = _doc.RootElement;
            if (r.TryGetProperty("opensFrom", out var of) && of.TryGetProperty("act", out var oa)) OpensAct = oa.GetInt32();
            var loans = r.GetProperty("loans");
            WeeklyInterest = loans.GetProperty("weeklyInterest").GetSingle(); MissedToSeize = loans.GetProperty("missedPaymentsToSeize").GetInt32();
            foreach (var kv in r.GetProperty("incomeScale").GetProperty("supplyMult").EnumerateObject()) SupplyIncome[kv.Name] = kv.Value.GetSingle();
            string[] Arr(JsonElement e, string k) => e.TryGetProperty(k, out var a) ? a.EnumerateArray().Select(x => x.GetString()).ToArray() : Array.Empty<string>();
            foreach (var group in new[] { "homes", "businesses" })
                foreach (var h in r.GetProperty(group).EnumerateArray())
                {
                    var p = h.GetProperty("price");
                    int price = p.ValueKind == JsonValueKind.Number ? p.GetInt32() : 0, rent = p.ValueKind == JsonValueKind.Object && p.TryGetProperty("rentWeek", out var rw) ? rw.GetInt32() : 0;
                    var inc = h.TryGetProperty("incomeWeek", out var iw) ? (iw[0].GetInt32(), iw[1].GetInt32()) : (0, 0);
                    var dep = h.TryGetProperty("dependsOn", out var dd) ? dd.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.Clone()) : new();
                    Defs[h.GetProperty("id").GetString()] = new Def(h.GetProperty("id").GetString(), h.GetProperty("kind").GetString(), price, rent,
                        h.TryGetProperty("upkeepWeek", out var u) ? u.GetInt32() : 0, inc.Item1, inc.Item2, Arr(h, "gives"), Arr(h, "districts"), false, "", default, false, dep);
                }
            foreach (var h in r.GetProperty("worldHomes").EnumerateArray())
            {
                var p = h.GetProperty("price");
                string id = h.GetProperty("id").GetString();
                Defs[id] = new Def(id, "home", p.ValueKind == JsonValueKind.Number ? p.GetInt32() : 0, 0, 0, 0, 0, new[] { "save", "rest", "own_stash" },
                    new[] { h.GetProperty("settlement").GetString() }, true, h.GetProperty("region").GetString(), h.GetProperty("gate").Clone(),
                    p.ValueKind == JsonValueKind.Object && p.TryGetProperty("gift", out _), new());
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException) { errs.Add("property: " + ex.Message); }
        foreach (var d in Defs.Values)
        {
            if (d.Places.Length == 0) errs.Add($"property: {d.Id} has no place");
            if (!d.Gift && d.Price <= 0 && d.RentWeek <= 0 && d.Id != "reach_clan_tent") errs.Add($"property: {d.Id} has no price");
            if (d.Kind == "business" && d.IncomeMax < d.IncomeMin) errs.Add($"property: {d.Id} has a bad income range");
        }
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[property] " + e); }
    public static Def Get(string id) { Ensure(); return Defs.GetValueOrDefault(id ?? ""); }

    static string Key(string id, string place) => id + "." + place;
    public static bool Owns(string id, string place) => StoryFlags.Has("home.owned." + Key(id, place));
    public static bool Seized(string id, string place) => StoryFlags.Has("home.seized." + Key(id, place));
    public static int Debt(string id, string place) => WorldState.GetInt("debt." + Key(id, place));
    public static IEnumerable<(string Id, string Place)> Owned() => StoryFlags.All.Where(f => f.StartsWith("home.owned.")).Select(f =>
    {
        string rest = f["home.owned.".Length..]; int dot = rest.IndexOf('.');
        return dot < 0 ? (rest, "") : (rest[..dot], rest[(dot + 1)..]);
    });
    static int Act() => Math.Clamp(WorldState.GetInt("act", 1), 1, 5);

    // ------------------------------------------------------------------ buying

    /// <summary>Why this place cannot be bought here now, or "".</summary>
    public static string Block(string id, string place)
    {
        var d = Get(id);
        if (d == null) return "no such property";
        if (!d.Places.Contains(place)) return "not sold here";
        if (Owns(id, place)) return "already yours";
        if (!d.World && Act() < OpensAct) return "property opens in Act " + OpensAct;
        if (d.World && d.Gate.ValueKind == JsonValueKind.Object)
        {
            if (d.Gate.TryGetProperty("rabbitFolk", out _)) return RabbitFolk.HomeBlock();
            if (d.Gate.TryGetProperty("standing", out var st))
                foreach (var kv in st.EnumerateObject())
                {
                    string w = Standing.Word(Standing.Of(kv.Name)), need = kv.Value.GetString();
                    bool ok = need == "trusted" ? w == "trusted" : need == "wary_or_better" ? w != "shut out" : w is "trusted" or "liked";
                    if (!ok) return $"the {kv.Name} do not trust you enough";
                }
            if (d.Gate.TryGetProperty("quests", out var q) && !StoryFlags.Has("quest." + q.GetString()) && !StoryFlags.Has(q.GetString())) return "their quest is not done";
            // the Reach's raid-cycle villages (overworld.json raiders): nothing is sold while the village is raided or burned
            if (d.Gate.TryGetProperty("settlementUp", out var su))
            {
                string state = WorldState.Get("settle." + su.GetString() + ".state");
                if (state is "raided" or "burned") return "the village is " + state + "; come back when it is rebuilt";
            }
        }
        if (Seized(id, place)) return "seized: the House wants its dirty work done first";
        return "";
    }

    /// <summary>Buy outright, or with <paramref name="loan"/> pay a fifth down and owe the rest to a House at 10% a week.
    /// <paramref name="owner"/> is the paying player (co-op: whoever paid owns it).</summary>
    public static bool Buy(string id, string place, bool loan = false, int owner = 1)
    {
        var d = Get(id);
        if (Block(id, place).Length > 0 || d.Gift) return false;
        if (d.RentWeek > 0)
        {
            if (!Purse.Pay(d.RentWeek, "rent " + id)) return false;
            Own(id, place, owner); WorldState.Set("home." + Key(id, place) + ".paid", WorldState.GetInt("clock.minutes") / 1440 + 1);
            return true;
        }
        int down = loan ? (int)MathF.Ceiling(d.Price * LoanDownShare) : d.Price;
        if (!Purse.Pay(down, "buy " + id)) return false;
        if (loan)
        {
            int owed = d.Price - down;
            WorldState.Set("debt." + Key(id, place), owed);
            WorldState.Set("debt." + Key(id, place) + ".weekly", (int)MathF.Ceiling(owed / (float)LoanWeeks));
            WorldState.Set("debt." + Key(id, place) + ".missed", 0);
        }
        Own(id, place, owner);
        StoryFlags.ClearPrefix("home.seized." + Key(id, place));
        return true;
    }

    /// <summary>The Rabbit Folk's burrow (a gift, no price) or a reward.</summary>
    public static void Grant(string id, string place, int owner = 1) => Own(id, place, owner);

    static void Own(string id, string place, int owner)
    {
        StoryFlags.Set("home.owned." + Key(id, place));
        WorldState.Set("home." + Key(id, place) + ".owner", owner);
    }

    /// <summary>Sell back: 60% of the price, less what is still owed. Gifts and rooms cannot be sold. Returns the marks paid.</summary>
    public static int Sell(string id, string place)
    {
        var d = Get(id);
        if (d == null || !Owns(id, place) || d.Gift || d.RentWeek > 0) return -1;
        int back = Math.Max(0, (int)(d.Price * SellShare) - Debt(id, place));
        Drop(id, place);
        if (back > 0) Purse.Earn(back, "sold " + id);
        return back;
    }

    static void Drop(string id, string place)
    {
        StoryFlags.ClearPrefix("home.owned." + Key(id, place));
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "debt." + Key(id, place));
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "home." + Key(id, place) + ".");
    }

    public static int Repay(string id, string place, int marks)
    {
        int pay = Math.Min(Math.Min(marks, Debt(id, place)), Purse.Marks);
        if (pay <= 0 || !Purse.Pay(pay, "house loan")) return 0;
        WorldState.Set("debt." + Key(id, place), Debt(id, place) - pay);
        WorldState.Set("debt." + Key(id, place) + ".missed", 0);
        return pay;
    }

    // ------------------------------------------------------------------ the week

    /// <summary>What a week did, for the ledger toast.</summary>
    public sealed record Ledger(int Income, int Upkeep, int Rent, int LoanPaid, List<string> Lapsed, List<string> SeizedNow);

    /// <summary>Weekly settlement. Call when the WorldTime dawn's day is a seventh day (day % 7 == 1). <paramref name="supplyOf"/>
    /// gives a district's supply word (glut/normal/short/scarce/cut_off); <paramref name="raidsThisWeek"/> cuts the tavern.</summary>
    public static Ledger Week(int day, Func<string, string> supplyOf, int raidsThisWeek = 0, bool powerJobs = false, Random rng = null)
    {
        rng ??= new Random(day);
        int income = 0, upkeep = 0, rent = 0, loanPaid = 0;
        var lapsed = new List<string>(); var seized = new List<string>();
        foreach (var (id, place) in Owned().ToList())
        {
            var d = Get(id); if (d == null) continue;
            string k = Key(id, place);
            if (d.RentWeek > 0)
            {
                if (Purse.Pay(d.RentWeek, "rent " + id)) rent += d.RentWeek; else { Drop(id, place); lapsed.Add(k); }
                continue;
            }
            if (d.Kind == "business")
            {
                float m = SupplyIncome.GetValueOrDefault(supplyOf?.Invoke(place) ?? "normal", 1f);
                if (d.DependsOn.ContainsKey("raidsCut") && raidsThisWeek > 0) m *= 1f - d.DependsOn["raidsCut"].GetSingle();
                if (d.DependsOn.ContainsKey("act4Cut") && Act() == 4) m *= 1f - d.DependsOn["act4Cut"].GetSingle();
                if (d.DependsOn.ContainsKey("powerJobsBonus") && powerJobs) m *= 1f + d.DependsOn["powerJobsBonus"].GetSingle();
                m *= CityWorks.Mult("income");   // 12/04: the Harbour Works
                income += (int)MathF.Round(rng.Next(d.IncomeMin, d.IncomeMax + 1) * m);
            }
            upkeep += d.UpkeepWeek;
            int owed = Debt(id, place);
            if (owed > 0)
            {
                owed = (int)MathF.Ceiling(owed * (1f + WeeklyInterest));
                WorldState.Set("debt." + k, owed);
                int due = Math.Min(owed, WorldState.GetInt("debt." + k + ".weekly"));
                if (Purse.Pay(due, "house loan")) { WorldState.Set("debt." + k, owed - due); WorldState.Set("debt." + k + ".missed", 0); loanPaid += due; }
                else if (WorldState.Add("debt." + k + ".missed") >= MissedToSeize)
                {
                    StoryFlags.ClearPrefix("home.owned." + k);
                    StoryFlags.Set("home.seized." + k);
                    seized.Add(k);
                }
            }
        }
        if (income > 0) Purse.Earn(income, "property income");
        if (upkeep > 0 && !Purse.Pay(upkeep, "upkeep")) { int left = upkeep - Purse.Marks; Purse.Pay(Purse.Marks, "upkeep"); WorldState.Add("home.upkeep_owed", left); }
        WorldState.Set("home.income_week", income);
        return new Ledger(income, upkeep, rent, loanPaid, lapsed, seized);
    }

    /// <summary>The House's dirty work done: the seized place comes back, debt cleared.</summary>
    public static void BuyBack(string id, string place, int owner = 1)
    {
        if (!Seized(id, place)) return;
        StoryFlags.ClearPrefix("home.seized." + Key(id, place));
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + "debt." + Key(id, place));
        Own(id, place, owner);
    }

    // ------------------------------------------------------------------ stash and safety

    /// <summary>The chest a place opens: "shelter" for the shelter and every owned home that links to it, the home's own otherwise, "" for none.</summary>
    public static string ChestAt(string id, string place)
    {
        if (id == "shelter") return "shelter";
        var d = Get(id);
        if (d == null || !Owns(id, place)) return "";
        return d.Gives.Contains("linked_stash") ? "shelter" : d.Gives.Contains("own_stash") || d.Kind == "home" && d.RentWeek == 0 ? Key(id, place) : "";
    }
    public static int InChest(string chest, string item) => WorldState.GetInt("stash." + chest + "." + item);
    public static void Put(string chest, string item, int n = 1) { if (chest.Length > 0 && n > 0) WorldState.Add("stash." + chest + "." + item, n); }
    public static bool Take(string chest, string item, int n = 1)
    {
        int have = InChest(chest, item);
        if (chest.Length == 0 || n <= 0 || have < n) return false;
        WorldState.Set("stash." + chest + "." + item, have - n);
        return true;
    }

    /// <summary>Is it safe to rest here at this warrant? The shelter always is (searched once at 4; hunters never come in).</summary>
    public static (bool Safe, string Note) SafeAt(string id, string place, int wanted)
    {
        if (id == "shelter") return (true, wanted >= Shelter.SanctuaryBelowWarrant ? "the Guard searches the shelter once, and finds nothing" : "");
        var d = Get(id);
        if (d == null || !Owns(id, place)) return (false, "not yours");
        if (wanted >= 4) return (false, "hunters watch your doors");
        return (true, d.Gives.Contains("safehouse_lose_level3") && wanted > 0 ? "lie low here: the warrant drops" : "");
    }

    /// <summary>Resting in a safehouse: a warrant of 3 or less is dropped. Returns true when it did.</summary>
    public static bool LieLow(string id, string place)
    {
        var d = Get(id);
        if (d == null || !Owns(id, place) || !d.Gives.Contains("safehouse_lose_level3") || LawDriver.Wanted is < 1 or > 3) return false;
        LawDriver.Clean();
        return true;
    }

    // ------------------------------------------------------------------ self-test

    public static List<string> Validate()
    {
        var errs = Load();
        if (Defs.Count == 0) return errs;
        var saved = StoryFlags.All.ToList();
        var ignore = Purse.Load();
        try
        {
            StoryFlags.ClearPrefix("home."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "home."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "debt.");
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + "stash."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "act=");
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + Purse.MoneyKey + "=");
            WorldState.Set("act", 1); Purse.Earn(20000, "test");
            if (Block("flat", "parkside").Length == 0) errs.Add("property self-test: a flat sold in Act 1");
            WorldState.Set("act", 2);
            if (!Buy("flat", "parkside") || !Owns("flat", "parkside") || Purse.Marks != 19200) errs.Add("property self-test: buying a flat outright failed");
            if (Buy("flat", "dustveil")) errs.Add("property self-test: a flat sold where flats are not sold");
            int est = Get("estate").Price, down = est / 5, loanWk = (int)MathF.Ceiling((est - down) / (float)LoanWeeks);
            if (!Buy("estate", "crown_terraces", loan: true) || Debt("estate", "crown_terraces") != est - down || Purse.Marks != 19200 - down) errs.Add("property self-test: an estate on a loan did not take a fifth down");
            if (!Buy("tavern", "dustveil") || !Buy("rented_room", "lumen_ring")) errs.Add("property self-test: tavern or room purchase failed");
            // a week with money
            var l = Week(8, _ => "normal", raidsThisWeek: 1, rng: new Random(2));
            var tav = Get("tavern");
            if (l.Income < tav.IncomeMin / 2 || l.Income > tav.IncomeMax / 2 + 1) errs.Add($"property self-test: a raided tavern earned {l.Income}, wanted half of {tav.IncomeMin}-{tav.IncomeMax}");
            if (l.Upkeep != Get("flat").UpkeepWeek + Get("estate").UpkeepWeek + tav.UpkeepWeek || l.Rent != 50) errs.Add("property self-test: upkeep or rent is off");
            if (l.LoanPaid != loanWk || Debt("estate", "crown_terraces") != (int)MathF.Ceiling((est - down) * (1f + WeeklyInterest)) - loanWk) errs.Add($"property self-test: a loan week paid {l.LoanPaid}, owed {Debt("estate", "crown_terraces")} (wanted {loanWk})");
            // broke: rent lapses, three missed payments seize the estate, never the shelter
            Purse.Pay(Purse.Marks, "test");
            for (int w = 0; w < 3; w++) l = Week(15 + 7 * w, _ => "cut_off");
            if (Owns("rented_room", "lumen_ring")) errs.Add("property self-test: an unpaid room was kept");
            if (Owns("estate", "crown_terraces") || !Seized("estate", "crown_terraces") || !l.SeizedNow.Contains("estate.crown_terraces")) errs.Add("property self-test: three missed payments did not seize");
            if (ChestAt("shelter", "") != "shelter" || !SafeAt("shelter", "", 5).Safe) errs.Add("property self-test: the shelter is not always safe");
            if (WorldState.GetInt("home.upkeep_owed") <= 0) errs.Add("property self-test: unpaid upkeep was not carried");
            BuyBack("estate", "crown_terraces");
            if (!Owns("estate", "crown_terraces") || Debt("estate", "crown_terraces") != 0) errs.Add("property self-test: the dirty-work buy-back failed");
            // stash: a flat shares the shelter's chest
            Put("shelter", "herbal_salve", 2);
            if (ChestAt("flat", "parkside") != "shelter" || !Take(ChestAt("flat", "parkside"), "herbal_salve") || InChest("shelter", "herbal_salve") != 1) errs.Add("property self-test: the flat's chest is not the shelter's");
            if (Take("shelter", "herbal_salve", 5)) errs.Add("property self-test: took more than the chest held");
            // selling
            Purse.Earn(100, "test");
            int m0 = Purse.Marks;
            if (Sell("flat", "parkside") != 480 || Purse.Marks != m0 + 480 || Owns("flat", "parkside")) errs.Add("property self-test: selling a flat did not pay 60%");
            // world homes: Standing gates
            if (Block("groves_warden_lodge", "warden_village").Length == 0) errs.Add("property self-test: the warden lodge sold without the Grove's trust");
            if (Block("crowns_quarry_cottage", "quarry_village").Length > 0) errs.Add("property self-test: an ungated world home was blocked: " + Block("crowns_quarry_cottage", "quarry_village"));
            if (Buy("rabbit_folk_burrow", "deep_warren_village")) errs.Add("property self-test: the Rabbit Folk burrow was bought with marks");
            // the Reach's raid-cycle villages
            WorldState.Set("settle.millbrook.state", "burned");
            if (Block("reach_millbrook_house", "millbrook").Length == 0) errs.Add("property self-test: a home was sold in a burned village");
            WorldState.Set("settle.millbrook.state", "thriving");
            if (Block("reach_millbrook_house", "millbrook").Length > 0) errs.Add("property self-test: a thriving Reach village would not sell its home");
        }
        finally { StoryFlags.Load(saved); }
        return errs;
    }
}
