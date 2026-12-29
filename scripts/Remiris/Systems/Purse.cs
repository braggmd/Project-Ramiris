using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// Money (systems thread 12/02; data/economy/prices.json from the Economy and crafting numbers doc).
/// Marks live in world value ws.money. Fines owed stay where Story/Law writes them today (ws.law.fines_owed); the purse
/// pays them. Prices are base x supply x standing; a hostile seller refuses (null price).
/// </summary>
public static class Purse
{
    public const string DataPath = "res://data/economy/prices.json";
    public const string MoneyKey = "money", FinesKey = "law.fines_owed", LoanKey = "loan.owed", LoanWeekKey = "loan.week";

    public static float ShopBuyRate = 0.3f, FenceBuyRate = 0.2f, SameDayResaleDrop = 0.1f, ResaleFloor = 0.1f, LoanWeeklyInterest = 0.1f;
    public static readonly Dictionary<string, float> SupplyMult = new() { ["glut"] = 0.85f, ["normal"] = 1f, ["short"] = 1.2f, ["scarce"] = 1.5f, ["cut_off"] = 2f };
    public static readonly Dictionary<string, float?> StandingMult = new() { ["hostile"] = null, ["wary"] = 1.15f, ["neutral"] = 1f, ["trusted"] = 0.9f, ["honoured"] = 0.8f };
    public static int[] LoanCapByAct = { 500, 500, 1500, 4000 };
    public static readonly Dictionary<string, int> Services = new();
    static bool _loaded;

    public static event Action<int> Changed;
    /// <summary>Where-you-are price factor (Systems/Wealth: the Verge's devalued mark). Null or 1 in the city.</summary>
    public static Func<float> PlaceMult;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true;
        if (!FileAccess.FileExists(DataPath)) { errs.Add($"{DataPath}: missing, using built-in numbers"); return errs; }
        var v = Json.ParseString(FileAccess.GetFileAsString(DataPath));
        if (v.VariantType != Variant.Type.Dictionary) { errs.Add($"{DataPath}: not JSON"); return errs; }
        var d = v.AsGodotDictionary();
        if (d.ContainsKey("selling"))
        {
            var s = d["selling"].AsGodotDictionary();
            float F(string k, float def) => s.ContainsKey(k) ? (float)s[k].AsDouble() : def;
            ShopBuyRate = F("shopBuyRate", ShopBuyRate); FenceBuyRate = F("fenceBuyRate", FenceBuyRate);
            SameDayResaleDrop = F("sameDayResaleDrop", SameDayResaleDrop); ResaleFloor = F("resaleFloor", ResaleFloor);
        }
        if (d.ContainsKey("supply"))
        {
            var s = d["supply"].AsGodotDictionary();
            var lv = s["levels"].AsGodotArray(); var m = s["mult"].AsGodotArray();
            if (lv.Count != m.Count) errs.Add($"{DataPath}: supply levels and mult differ in length");
            for (int i = 0; i < Math.Min(lv.Count, m.Count); i++) SupplyMult[lv[i].AsString()] = (float)m[i].AsDouble();
        }
        if (d.ContainsKey("standing"))
        {
            var s = d["standing"].AsGodotDictionary();
            var lv = s["levels"].AsGodotArray(); var m = s["mult"].AsGodotArray();
            for (int i = 0; i < Math.Min(lv.Count, m.Count); i++) StandingMult[lv[i].AsString()] = m[i].VariantType == Variant.Type.Nil ? null : (float)m[i].AsDouble();
        }
        if (d.ContainsKey("loans"))
        {
            var l = d["loans"].AsGodotDictionary();
            if (l.ContainsKey("capByAct")) LoanCapByAct = l["capByAct"].AsGodotArray().Select(x => (int)x.AsDouble()).ToArray();
            if (l.ContainsKey("weeklyInterest")) LoanWeeklyInterest = (float)l["weeklyInterest"].AsDouble();
        }
        if (d.ContainsKey("services"))
            foreach (var kv in d["services"].AsGodotDictionary())
                if (kv.Value.VariantType is Variant.Type.Int or Variant.Type.Float) Services[kv.Key.AsString()] = (int)kv.Value.AsDouble();
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[purse] " + e); }

    public static int Marks => WorldState.GetInt(MoneyKey);
    public static bool CanPay(int marks) => marks <= 0 || Marks >= marks;

    public static void Earn(int marks, string why = "")
    {
        if (marks <= 0) return;
        WorldState.Set(MoneyKey, Marks + marks);
        Remiris.Playtest.PlaytestLog.Ev("money.earn", ("marks", marks), ("why", why));
        Changed?.Invoke(Marks);
    }

    /// <summary>Takes the marks if the player has them all. Returns false and changes nothing otherwise.</summary>
    public static bool Pay(int marks, string why = "")
    {
        if (marks <= 0) return true;
        if (!CanPay(marks)) return false;
        WorldState.Set(MoneyKey, Marks - marks);
        Remiris.Playtest.PlaytestLog.Ev("money.pay", ("marks", marks), ("why", why));
        Changed?.Invoke(Marks);
        return true;
    }

    /// <summary>A service price from prices.json services (meal, lodging, railFare ...), or the fallback.</summary>
    public static int Service(string id, int fallback = 0) { Ensure(); return Services.TryGetValue(id, out var p) ? p : fallback; }

    /// <summary>What a seller asks: base x supply x standing, rounded, at least 1. Null when the seller is hostile.</summary>
    public static int? BuyPrice(int basePrice, string supply = "normal", string standing = "neutral")
    {
        Ensure();
        if (basePrice <= 0) return 0;
        if (!StandingMult.TryGetValue(standing ?? "neutral", out var sm)) sm = 1f;
        if (sm == null) return null;
        float su = SupplyMult.TryGetValue(supply ?? "normal", out var x) ? x : 1f;
        float works = Wealth.InVerge?.Invoke() == true ? 1f : CityWorks.Mult("buy");   // 12/04: the Market Hall eases city prices
        float crowd = Wealth.InVerge?.Invoke() == true ? 1f : TalkRing.CrowdPriceMult();   // 12/13: the city's crowd standing (Oriid: tier 1 hive per city)
        return Math.Max(1, Mathf.RoundToInt(basePrice * su * sm.Value * works * crowd * (PlaceMult?.Invoke() ?? 1f)));
    }

    /// <summary>12/29: what the player's perks do to every sale (Growth binds it; 1 when unbound).</summary>
    public static Func<float> SellMult;

    /// <summary>What a shop (or a fence) pays. Bought back the same day loses a further 10%. Never below the floor.</summary>
    public static int SellPrice(int basePrice, bool fence = false, bool sameDay = false)
    {
        Ensure();
        if (basePrice <= 0) return 0;
        float r = fence ? FenceBuyRate : ShopBuyRate;
        if (sameDay) r -= SameDayResaleDrop;
        r = Math.Max(r, ResaleFloor);
        return Math.Max(1, Mathf.RoundToInt(basePrice * r * (PlaceMult?.Invoke() ?? 1f) * (SellMult?.Invoke() ?? 1f)));
    }

    /// <summary>Buys an item: pays and gives it. False (nothing changes) if the price can't be paid or the stack is full.</summary>
    public static bool Buy(string itemId, string supply = "normal", string standing = "neutral", int n = 1)
    {
        var d = Items.Get(itemId);
        if (d == null) return false;
        var price = BuyPrice(d.Price, supply, standing);
        if (price == null || !CanPay(price.Value * n)) return false;
        if (Items.Count(itemId) + n > d.Stack) return false;
        Pay(price.Value * n, "buy " + itemId);
        Items.Give(itemId, n);
        return true;
    }

    /// <summary>Sells an item. Key and quest items can't be sold.</summary>
    public static bool Sell(string itemId, bool fence = false, int n = 1)
    {
        var d = Items.Get(itemId);
        if (d == null || d.Unsellable || !Items.Take(itemId, n)) return false;
        Earn(SellPrice(d.Price, fence) * n, "sell " + itemId);
        return true;
    }

    // ---- fines and loans ----
    public static int FinesOwed => WorldState.GetInt(FinesKey);

    /// <summary>Pays as much of the fines as the purse covers (all if possible). Returns what was paid.</summary>
    public static int PayFines(bool all = true)
    {
        int owed = FinesOwed;
        int pay = all ? (Marks >= owed ? owed : 0) : Math.Min(owed, Marks);
        if (pay <= 0) return 0;
        Pay(pay, "fines");
        WorldState.Set(FinesKey, owed - pay);
        return pay;
    }

    public static int LoanOwed => WorldState.GetInt(LoanKey);
    public static int LoanCap(int act) => LoanCapByAct[Math.Clamp(act - 1, 0, LoanCapByAct.Length - 1)];

    public static bool TakeLoan(int marks, int act)
    {
        if (marks <= 0 || LoanOwed + marks > LoanCap(act)) return false;
        WorldState.Set(LoanKey, LoanOwed + marks);
        Earn(marks, "loan");
        return true;
    }

    /// <summary>Weekly interest; call once per in-game day (it charges on every 7th day since the loan started).</summary>
    public static void LoanDay(int day)
    {
        if (LoanOwed <= 0) return;
        int start = WorldState.GetInt(LoanWeekKey, day);
        if (start == day) WorldState.Set(LoanWeekKey, day);
        else if ((day - start) % 7 == 0) WorldState.Set(LoanKey, Mathf.CeilToInt(LoanOwed * (1f + LoanWeeklyInterest)));
    }

    public static int RepayLoan(int marks)
    {
        int pay = Math.Min(Math.Min(marks, LoanOwed), Marks);
        if (pay <= 0) return 0;
        Pay(pay, "loan");
        WorldState.Set(LoanKey, LoanOwed - pay);
        if (LoanOwed == 0) StoryFlags.ClearPrefix(WorldState.ValuePrefix + LoanWeekKey + "=");
        return pay;
    }

    public static List<string> Validate()
    {
        var errs = Load();
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.Clear();
            Earn(100);
            if (Pay(150) || Marks != 100) errs.Add("purse self-test: paid more than the purse held");
            if (BuyPrice(100, "scarce", "trusted") != Mathf.RoundToInt(100 * SupplyMult["scarce"] * StandingMult["trusted"].Value)) errs.Add("purse self-test: buy price is not base x supply x standing");
            if (BuyPrice(100, "normal", "hostile") != null) errs.Add("purse self-test: a hostile seller sold");
            if (SellPrice(100) != Mathf.RoundToInt(100 * ShopBuyRate)) errs.Add("purse self-test: shop sell rate");
            WorldState.Set(FinesKey, 60);
            if (PayFines() != 60 || FinesOwed != 0 || Marks != 40) errs.Add("purse self-test: fines were not paid from the purse");
            var item = Items.Defs.Values.FirstOrDefault(d => d.Price > 0 && d.Price <= 40 && !d.Unsellable);
            if (item != null)
            {
                if (!Buy(item.Id) || !Items.Has(item.Id)) errs.Add($"purse self-test: could not buy {item.Id}");
                if (!Sell(item.Id) || Items.Has(item.Id)) errs.Add($"purse self-test: could not sell {item.Id}");
            }
            var key = Items.Defs.Values.FirstOrDefault(d => d.Unsellable);
            if (key != null) { Items.Give(key.Id); if (Sell(key.Id)) errs.Add($"purse self-test: sold key item {key.Id}"); }
        }
        finally { StoryFlags.Load(saved); }
        return errs;
    }
}
