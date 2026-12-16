using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] progression and loot thread 12/04. Oriid's money scale ([Oriid Direct - 20:44 - 12/03/2026]):
/// 20,000 is rich, the king is about 100,000, and 100,000 is what a money-minded player aspires to. The city's mark is
/// the one coin everywhere, worth less in the Verge (outside the city). Reads data/economy/prices.json "wealth" and "verge".
/// <list type="bullet">
/// <item><see cref="NetWorth"/>: marks + owned property at sell value - debts. <see cref="Tier"/> names the band; crossing
/// a tier sets its purse.* flag once (for people's reactions and the story).</item>
/// <item>In the Verge, prices in marks are price / markWorth (<see cref="Purse.PlaceMult"/>), both ways.</item>
/// <item>Trade runs: buy cargo in the city, carry it on a cart (<see cref="CartNow"/> caps its value), sell it to a Verge trader (<see cref="SellCargo"/>).</item>
/// </list></summary>
public static class Wealth
{
    /// <summary>12/16 design audit: cargo runs printed money (cloth bought at 102 sold for 184 in the Verge, no cap, 28
    /// trips to 100,000), the same kind of trade sim as the shelved property market. Shelved: no yard keeper or Verge
    /// trader stands in the world while this is off. Tests of the trade code switch it on for themselves.</summary>
    public static bool CargoTrade = false;
    public const string Path = "res://data/economy/prices.json";
    public record Tier_(string Id, int From, string Flag);
    public record Cart(string Id, int Price, int Carries);
    public record CargoDef(string Id, string Name, string Good, int Price);
    public static readonly List<CargoDef> Cargo = new();
    public const string CartKey = "trade.cart", CargoPrefix = "trade.cargo.";
    public static readonly List<Tier_> Tiers = new();
    public static readonly List<Cart> Carts = new();
    public static float MarkWorth = 0.75f, TraderBuyRate = 0.85f;
        static readonly HashSet<string> CityRegions = new() { "lucendra", "old_castle" };
    /// <summary>True when the player stands in the Verge. Default: outside the city regions on the world map.</summary>
    public static Func<bool> InVerge = DefaultInVerge;
    /// <summary>12/04 Verge (quests thread): what a city mark is worth by region (prices.json verge.regionWorth): the farther
    /// from the wall, the less it buys. Regions not listed use <see cref="MarkWorth"/>.</summary>
    public static readonly Dictionary<string, float> RegionWorth = new();
    /// <summary>The map region the player stands in ("" = unknown). Tests set it.</summary>
    public static Func<string> RegionNow = DefaultRegion;
    public static float WorthIn(string region) { Ensure(); return RegionWorth.TryGetValue(region ?? "", out var w) ? w : MarkWorth; }
    static bool _loaded, _installed;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; Tiers.Clear(); Carts.Clear(); Cargo.Clear();
        if (!Godot.FileAccess.FileExists(Path)) { errs.Add("wealth: prices.json is missing"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Path));
            var r = doc.RootElement;
            var w = r.GetProperty("wealth");
            foreach (var t in w.GetProperty("tiers").EnumerateArray()) Tiers.Add(new(t.GetProperty("id").GetString(), t.GetProperty("from").GetInt32(), t.TryGetProperty("flag", out var fl) ? fl.GetString() : ""));
            var v = r.GetProperty("verge");
            MarkWorth = v.GetProperty("markWorth").GetSingle(); TraderBuyRate = v.GetProperty("traderBuyRate").GetSingle();
            RegionWorth.Clear();
            if (v.TryGetProperty("regionWorth", out var rw))
                foreach (var kv in rw.EnumerateObject()) if (kv.Value.ValueKind == JsonValueKind.Number) RegionWorth[kv.Name] = kv.Value.GetSingle();
            foreach (var c in v.GetProperty("cargo").EnumerateArray()) Cargo.Add(new(c.GetProperty("id").GetString(), c.GetProperty("name").GetString(), c.GetProperty("good").GetString(), c.GetProperty("price").GetInt32()));
            foreach (var c in v.GetProperty("carts").EnumerateArray()) Carts.Add(new(c.GetProperty("id").GetString(), c.GetProperty("price").GetInt32(), c.GetProperty("carries").GetInt32()));
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException or FormatException) { errs.Add("wealth: " + ex.Message); }
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) Godot.GD.PushWarning("[wealth] " + e); }

    /// <summary>Hooks the Verge price factor into the purse and watches for the rich and king thresholds.</summary>
    public static void Install()
    {
        Ensure();
        Purse.PlaceMult = PlaceMult;
        if (_installed) return;
        _installed = true;
        Purse.Changed += _ => Note();
    }

    static bool DefaultInVerge()
    {
        if (WorldMap.PlayerAt?.Invoke() is not { } p) return false;
        var reg = WorldMap.RegionAt(p.x, p.z);
        return reg != null && !CityRegions.Contains(reg.Id);
    }

    public static float PlaceMult() { Ensure(); if (InVerge?.Invoke() != true) return 1f; float w = WorthIn(RegionNow?.Invoke() ?? ""); return w > 0 ? 1f / w : 1f; }

    /// <summary>The line a Verge counter shows ("" in the city): how far a city mark goes here.</summary>
    public static string VergeNote()
    {
        float m = PlaceMult();
        if (m <= 1.001f) return "";
        return $"Out here, 100 city marks buy what {MathF.Round(100f / m):0} would at home. They pay out the same way.";
    }

    static string DefaultRegion() => WorldMap.PlayerAt?.Invoke() is { } p ? WorldMap.RegionAt(p.x, p.z)?.Id ?? "" : "";

    public static int NetWorth()
    {
        int worth = Purse.Marks;
        foreach (var (id, place) in Property.Owned())
        {
            var d = Property.Get(id);
            if (d == null || d.Gift || d.RentWeek > 0) continue;
            worth += (int)(d.Price * 0.6f) - Property.Debt(id, place);
        }
        if (CityWorks.GivenCountsAsWorth) worth += CityWorks.Given;   // 12/04: what you gave the city's works is standing
        return worth;
    }

    public static string Tier(int? worth = null)
    {
        Ensure();
        int w = worth ?? NetWorth();
        string t = Tiers.Count > 0 ? Tiers[0].Id : "poor";
        foreach (var x in Tiers.OrderBy(x => x.From)) if (w >= x.From) t = x.Id;
        return t;
    }

    public static int From(string tier) { Ensure(); return Tiers.FirstOrDefault(x => x.Id == tier)?.From ?? int.MaxValue; }

    /// <summary>Sets each tier's flag (purse.comfortable, purse.wealthy, purse.rich, purse.kingly) the first time net worth
    /// crosses it. They stay set.</summary>
    public static void Note()
    {
        Ensure();
        int w = NetWorth();
        foreach (var t in Tiers) if (t.Flag.Length > 0 && w >= t.From && !StoryFlags.Has(t.Flag)) StoryFlags.Set(t.Flag);
    }

    static string FlagOf(string tier) => Tiers.FirstOrDefault(x => x.Id == tier)?.Flag ?? "";

    // ---------------------------------------------------------------- trade runs: cargo on a cart
    public static CargoDef CargoOf(string id) { Ensure(); return Cargo.FirstOrDefault(c => c.Id == id); }
    public static int Held(string id) => WorldState.GetInt(CargoPrefix + id);
    public static int LoadValue => Cargo.Sum(c => Held(c.Id) * c.Price);
    public static Cart CartNow { get { Ensure(); var id = WorldState.Get(CartKey); return Carts.FirstOrDefault(c => c.Id == id) ?? Carts.FirstOrDefault(); } }
    public static int Room => Math.Max(0, (CartNow?.Carries ?? 0) - LoadValue);
    public static Cart NextCart { get { var now = CartNow; int i = Carts.IndexOf(now); return i >= 0 && i + 1 < Carts.Count ? Carts[i + 1] : null; } }

    /// <summary>A city merchant's yard: buy the next cart up. City only.</summary>
    public static bool BuyCart(out string why)
    {
        var next = NextCart;
        why = next == null ? TradeLines.Why("have_caravan") : InVerge?.Invoke() == true ? TradeLines.Why("carts_city") : !Purse.CanPay(next.Price) ? TradeLines.Why("too_poor", next.Price) : "";
        if (why.Length > 0) return false;
        Purse.Pay(next.Price, "cart " + next.Id);
        WorldState.Set(CartKey, next.Id);
        return true;
    }

    /// <summary>What the city asks for one load of cargo (base x the district's supply). Presence's discount applies.</summary>
    public static int CityPrice(string id, string supply = "normal")
    {
        var c = CargoOf(id); if (c == null) return 0;
        float su = Purse.SupplyMult.TryGetValue(supply ?? "normal", out var x) ? x : 1f;
        return Math.Max(1, (int)MathF.Round(c.Price * su * (1f - Growth.PresenceDiscount)));
    }

    /// <summary>What a Verge trader pays for one load: trader rate x price / markWorth x their supply (short pays more).</summary>
    public static int VergePrice(string id, string supply = "normal")
    {
        var c = CargoOf(id); if (c == null) return 0;
        float su = Purse.SupplyMult.TryGetValue(supply ?? "normal", out var x) ? x : 1f;
        return (int)MathF.Round(c.Price * TraderBuyRate / MarkWorth * su);
    }

    public static bool BuyCargo(string id, int n, string supply, out string why)
    {
        var c = CargoOf(id); int cost = CityPrice(id, supply) * n;
        why = c == null ? TradeLines.Why("no_cargo") : InVerge?.Invoke() == true ? TradeLines.Why("verge_buy") : c.Price * n > Room ? TradeLines.Why("cart_full") : !Purse.CanPay(cost) ? TradeLines.Why("too_poor", cost) : "";
        if (why.Length > 0) return false;
        Purse.Pay(cost, "cargo " + id);
        WorldState.Add(CargoPrefix + id, n);
        return true;
    }

    public static int SellCargo(string id, int n, string supply, out string why)
    {
        n = Math.Min(n, Held(id));
        why = InVerge?.Invoke() != true ? TradeLines.Why("city_sell") : n <= 0 ? TradeLines.Why("none_held") : "";
        if (why.Length > 0) return 0;
        int pay = VergePrice(id, supply) * n;
        WorldState.Add(CargoPrefix + id, -n);
        Purse.Earn(pay, "cargo sold " + id);
        return pay;
    }

    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        if (Tiers.Count == 0 || From("rich") != 20000 || From("kingly") != 100000) errs.Add("wealth: rich should be 20,000 and the king's purse 100,000 (Oriid 12/03)");
        if (MarkWorth <= 0 || MarkWorth > 1) errs.Add("wealth: the Verge's markWorth should be in (0, 1]");
        foreach (var (reg, w) in RegionWorth)
        {
            if (w <= 0 || w > 1) errs.Add($"wealth: regionWorth {reg} should be in (0, 1]");
            if (WorldMap.RegionById(reg) == null || CityRegions.Contains(reg)) errs.Add($"wealth: regionWorth {reg} is not a Verge region on the map");
        }
        var saved = StoryFlags.All.ToList(); var verge = InVerge; var pm = Purse.PlaceMult; var regionNow = RegionNow;
        try
        {
            Install();
            StoryFlags.ClearPrefix("home."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "debt."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + Purse.MoneyKey + "=");
            StoryFlags.ClearPrefix("purse.");
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + Meters.CityKey); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "standing.");   // 12/16: a neutral City standing (it leans prices)
            StoryFlags.ClearPrefix("record."); StoryFlags.ClearPrefix("promise."); StoryFlags.ClearPrefix(FestivalMercy.FlagPublic);
            RegionNow = () => "";
            InVerge = () => false;
            int city = Purse.BuyPrice(100) ?? 0;
            InVerge = () => true;
            int verge2 = Purse.BuyPrice(100) ?? 0;
            if (city != 100 || verge2 != (int)MathF.Round(100 / MarkWorth)) errs.Add($"wealth: a 100-mark price should be 100 in the city and {100 / MarkWorth:0} in the Verge (got {city} / {verge2})");
            if (RegionWorth.Count > 0)
            {
                var far = RegionWorth.OrderBy(x => x.Value).First().Key; var near = RegionWorth.OrderBy(x => x.Value).Last().Key;
                RegionNow = () => far; int pFar = Purse.BuyPrice(100) ?? 0;
                RegionNow = () => near; int pNear = Purse.BuyPrice(100) ?? 0;
                if (pFar <= pNear) errs.Add($"wealth: a mark should buy less in {far} than in {near} ({pFar} vs {pNear})");
                RegionNow = () => "";
            }
            InVerge = () => false;
            Purse.Earn(19000, "test");
            if (StoryFlags.Has(FlagOf("rich")) || Tier() != "wealthy" || !StoryFlags.Has(FlagOf("comfortable"))) errs.Add("wealth: 19,000 marks should be wealthy, not rich");
            WorldState.Set("act", 2);
            Property.Grant("tavern", "dustveil");
            if (NetWorth() != 19000 + (int)(Property.Get("tavern").Price * 0.6f) || !StoryFlags.Has(FlagOf("rich"))) { Note(); if (!StoryFlags.Has(FlagOf("rich"))) errs.Add("wealth: owning a tavern on 19,000 should make you rich"); }
            Purse.Earn(100000, "test");
            if (!StoryFlags.Has(FlagOf("kingly")) || Tier() != "kingly") errs.Add("wealth: 100,000 should be kingly");
            // a trade run: a mule's worth of cloth bought in the city, sold short in the Verge
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + "trade.");
            InVerge = () => false;
            if (!BuyCart(out var w1) || CartNow.Id != Carts[1].Id) errs.Add("wealth: buying the first cart failed: " + w1);
            int m0 = Purse.Marks;
            if (!BuyCargo("cloth_bolts", 10, "normal", out var w2) || Held("cloth_bolts") != 10) errs.Add("wealth: buying cloth failed: " + w2);
            if (BuyCargo("cloth_bolts", 10, "normal", out _)) errs.Add("wealth: the mule took more than it carries");
            int spent = m0 - Purse.Marks;
            InVerge = () => true;
            int got = SellCargo("cloth_bolts", 10, "short", out var w3);
            if (got <= spent || Held("cloth_bolts") != 0) errs.Add($"wealth: a trade run should pay (spent {spent}, got {got}) {w3}");
            if (BuyCargo("cloth_bolts", 1, "normal", out _)) errs.Add("wealth: cargo was sold to you in the Verge");
            InVerge = () => false;
            if (Property.Get("estate")?.Price != From("rich")) errs.Add("wealth: an estate should cost what rich means (20,000)");
        }
        catch (Exception ex) { errs.Add("wealth: " + ex.Message); }
        finally { StoryFlags.Load(saved); InVerge = verge; Purse.PlaceMult = pm; RegionNow = regionNow; }
        return errs;
    }
}

/// <summary>The story thread's trade page lines (data/text/trade_lines.json, vault Claude/scripts/text/trade_lines.json).
/// Keys: greet.city|verge (+ .purse.tier, verge.short), buy.cargo, sell.cargo {marks}, cart.id, why.code {marks}, supply.word.</summary>
public static class TradeLines
{
    public const string Path = "res://data/text/trade_lines.json";
    static readonly Dictionary<string, string[]> _lines = new();
    static bool _loaded;
    static readonly Random _rng = new();

    static void Ensure()
    {
        if (_loaded) return;
        _loaded = true;
        if (!Godot.FileAccess.FileExists(Path)) return;
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Path));
            void Walk(JsonElement e, string key)
            {
                switch (e.ValueKind)
                {
                    case JsonValueKind.Object: foreach (var p in e.EnumerateObject()) Walk(p.Value, key.Length == 0 ? p.Name : key + "." + p.Name); break;
                    case JsonValueKind.Array: _lines[key] = e.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()).ToArray(); break;
                    case JsonValueKind.String: _lines[key] = new[] { e.GetString() }; break;
                }
            }
            Walk(doc.RootElement.GetProperty("lines"), "");
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { Godot.GD.PushWarning("[trade lines] " + ex.Message); }
    }

    public static bool Has(string key) { Ensure(); return _lines.TryGetValue(key, out var v) && v.Length > 0; }

    /// <summary>A line for the key ({marks} filled), one at random when there are several; the fallback when missing.</summary>
    public static string Get(string key, string fallback = "", int marks = 0)
    {
        Ensure();
        string s = _lines.TryGetValue(key, out var v) && v.Length > 0 ? v[_rng.Next(v.Length)] : fallback;
        return s.Replace("{marks}", marks.ToString());
    }

    public static string Why(string code, int marks = 0) => Get("why." + code, code.Replace('_', ' '), marks);
}
