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
/// <item><see cref="TradeSale"/>: what a Verge trader pays for city goods (trade runs).</item>
/// </list></summary>
public static class Wealth
{
    public const string Path = "res://data/economy/prices.json";
    public record Tier_(string Id, int From, string Flag);
    public record Cart(string Id, int Price, int Carries);
    public static readonly List<Tier_> Tiers = new();
    public static readonly List<Cart> Carts = new();
    public static readonly HashSet<string> TraderKinds = new();
    public static float MarkWorth = 0.75f, TraderBuyRate = 0.85f;
        static readonly HashSet<string> CityRegions = new() { "lucendra", "old_castle" };
    /// <summary>True when the player stands in the Verge. Default: outside the city regions on the world map.</summary>
    public static Func<bool> InVerge = DefaultInVerge;
    static bool _loaded, _installed;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; Tiers.Clear(); Carts.Clear(); TraderKinds.Clear();
        if (!Godot.FileAccess.FileExists(Path)) { errs.Add("wealth: prices.json is missing"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Path));
            var r = doc.RootElement;
            var w = r.GetProperty("wealth");
            foreach (var t in w.GetProperty("tiers").EnumerateArray()) Tiers.Add(new(t.GetProperty("id").GetString(), t.GetProperty("from").GetInt32(), t.TryGetProperty("flag", out var fl) ? fl.GetString() : ""));
            var v = r.GetProperty("verge");
            MarkWorth = v.GetProperty("markWorth").GetSingle(); TraderBuyRate = v.GetProperty("traderBuyRate").GetSingle();
            foreach (var k in v.GetProperty("traderKinds").EnumerateArray()) TraderKinds.Add(k.GetString());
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

    public static float PlaceMult() { Ensure(); return InVerge?.Invoke() == true && MarkWorth > 0 ? 1f / MarkWorth : 1f; }

    public static int NetWorth()
    {
        int worth = Purse.Marks;
        foreach (var (id, place) in Property.Owned())
        {
            var d = Property.Get(id);
            if (d == null || d.Gift || d.RentWeek > 0) continue;
            worth += (int)(d.Price * 0.6f) - Property.Debt(id, place);
        }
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

    /// <summary>What a Verge trader pays for n of an item: trader rate x price / markWorth x their supply factor.
    /// Zero for kinds traders don't buy, or in the city (city shops use Purse.SellPrice).</summary>
    public static int TradeSale(string itemId, int n = 1, string supply = "normal")
    {
        Ensure();
        var d = Items.Get(itemId);
        if (d == null || !TraderKinds.Contains(d.Kind) || InVerge?.Invoke() != true) return 0;
        float su = Purse.SupplyMult.TryGetValue(supply ?? "normal", out var x) ? x : 1f;
        return (int)MathF.Round(d.Price * n * TraderBuyRate / MarkWorth * su);
    }

    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        if (Tiers.Count == 0 || From("rich") != 20000 || From("kingly") != 100000) errs.Add("wealth: rich should be 20,000 and the king's purse 100,000 (Oriid 12/03)");
        if (MarkWorth <= 0 || MarkWorth > 1) errs.Add("wealth: the Verge's markWorth should be in (0, 1]");
        var saved = StoryFlags.All.ToList(); var verge = InVerge; var pm = Purse.PlaceMult;
        try
        {
            Install();
            StoryFlags.ClearPrefix("home."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "debt."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + Purse.MoneyKey + "=");
            StoryFlags.ClearPrefix("purse.");
            InVerge = () => false;
            int city = Purse.BuyPrice(100) ?? 0;
            InVerge = () => true;
            int verge2 = Purse.BuyPrice(100) ?? 0;
            if (city != 100 || verge2 != (int)MathF.Round(100 / MarkWorth)) errs.Add($"wealth: a 100-mark price should be 100 in the city and {100 / MarkWorth:0} in the Verge (got {city} / {verge2})");
            InVerge = () => false;
            Purse.Earn(19000, "test");
            if (StoryFlags.Has(FlagOf("rich")) || Tier() != "wealthy" || !StoryFlags.Has(FlagOf("comfortable"))) errs.Add("wealth: 19,000 marks should be wealthy, not rich");
            WorldState.Set("act", 2);
            Property.Grant("tavern", "dustveil");
            if (NetWorth() != 19000 + (int)(Property.Get("tavern").Price * 0.6f) || !StoryFlags.Has(FlagOf("rich"))) { Note(); if (!StoryFlags.Has(FlagOf("rich"))) errs.Add("wealth: owning a tavern on 19,000 should make you rich"); }
            Purse.Earn(100000, "test");
            if (!StoryFlags.Has(FlagOf("kingly")) || Tier() != "kingly") errs.Add("wealth: 100,000 should be kingly");
            if (Property.Get("estate")?.Price != From("rich")) errs.Add("wealth: an estate should cost what rich means (20,000)");
        }
        catch (Exception ex) { errs.Add("wealth: " + ex.Message); }
        finally { StoryFlags.Load(saved); InVerge = verge; Purse.PlaceMult = pm; }
        return errs;
    }
}
