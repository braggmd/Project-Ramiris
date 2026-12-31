using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] quests thread 12/04: one merchant per district (data/economy/merchants.json, tools/gen_loot.py).
/// Stock by act, a district price lean (the Terraces dear, Warrenrow and the farms cheap), one rare slot that turns over
/// every few days, and a "buys" list the merchant pays more for (an apothecary wants venom sacs, the foundry Hulk plate).
/// A fence (the outskirts) buys anything sellable, cult rings included, at the fence rate. A district gone dark is shut.
/// Prices go through <see cref="Purse.BuyPrice"/> (supply and standing) on top of the lean.</summary>
public static class Merchants
{
    public const string DataPath = "res://data/economy/merchants.json";
    public sealed record Stock(string Item, int FromAct);
    public sealed class Def
    {
        public string District = "", Name = "", Kind = "", Needs = "";
        /// <summary>12/04 Verge trade posts: a counter out in a region ("district" is the post id), at a map place or waystone;
        /// shut while its settlement is raided or burned (the raid cycle).</summary>
        public bool Post;
        public string Region = "", At = "", Settlement = "";
        public float Lean = 1f;
        public bool Fence;
        public readonly List<Stock> Items = new();
        public readonly List<string> Rare = new(), Buys = new();
    }
    public static readonly Dictionary<string, Def> All = new();
    public static int RotateDays = 3;
    public static float SpecialistRate = 0.5f;
    public static float Reach = 40f;
    /// <summary>The district the player stands in ("" = none). Tests set it.</summary>
    public static Func<string> Here = DefaultHere;
    static bool _loaded;

    static void Ensure() { if (!_loaded) Load(); }

    public static List<string> Load(string path = DataPath)
    {
        var errs = new List<string>();
        _loaded = true; All.Clear();
        if (!Godot.FileAccess.FileExists(path)) { errs.Add("merchants: " + path + " not found"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
            var r = doc.RootElement;
            var ru = r.GetProperty("rules");
            RotateDays = ru.GetProperty("rotateDays").GetInt32();
            SpecialistRate = (float)ru.GetProperty("specialistRate").GetDouble();
            foreach (var m in r.GetProperty("merchants").EnumerateArray())
            {
                var d = new Def
                {
                    District = m.GetProperty("district").GetString() ?? "", Name = m.GetProperty("name").GetString() ?? "",
                    Kind = m.GetProperty("kind").GetString() ?? "", Lean = (float)m.GetProperty("lean").GetDouble(),
                    Fence = m.TryGetProperty("fence", out var fe) && fe.ValueKind == JsonValueKind.True,
                    Needs = m.TryGetProperty("needs", out var nd) ? nd.GetString() ?? "" : "",
                    Post = m.TryGetProperty("post", out var po) && po.ValueKind == JsonValueKind.True,
                    Region = m.TryGetProperty("region", out var rg) ? rg.GetString() ?? "" : "",
                    At = m.TryGetProperty("at", out var at) ? at.GetString() ?? "" : "",
                    Settlement = m.TryGetProperty("settlement", out var st) ? st.GetString() ?? "" : "",
                };
                foreach (var s in m.GetProperty("stock").EnumerateArray())
                    d.Items.Add(new Stock(s.GetProperty("item").GetString() ?? "", s.TryGetProperty("fromAct", out var fa) ? fa.GetInt32() : 1));
                if (m.TryGetProperty("rare", out var ra)) d.Rare.AddRange(ra.EnumerateArray().Select(x => x.GetString() ?? ""));
                if (m.TryGetProperty("buys", out var bu)) d.Buys.AddRange(bu.EnumerateArray().Select(x => x.GetString() ?? ""));
                All[d.District] = d;
            }
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("merchants: " + ex.Message); }
        return errs;
    }

    public static Def Of(string district) { Ensure(); return All.TryGetValue(district ?? "", out var d) ? d : null; }

    static string DefaultHere()
    {
        if (WorldMap.PlayerAt?.Invoke() is not { } p) return "";
        var near = WorldMap.Districts.Select(d => (d, dist: (d.X - p.x) * (d.X - p.x) + (d.Z - p.z) * (d.Z - p.z)))
            .Where(x => x.dist <= Reach * Reach).OrderBy(x => x.dist).FirstOrDefault();
        if (near.d != null) return near.d.Id;
        Ensure();
        foreach (var m in All.Values.Where(m => m.Post))
            if (SpotOf(m) is { } s && (s.x - p.x) * (s.x - p.x) + (s.z - p.z) * (s.z - p.z) <= Reach * Reach) return m.District;
        return "";
    }

    /// <summary>Where a trade post stands on the map (its place or waystone), null if unknown.</summary>
    public static (float x, float z)? SpotOf(Def m)
    {
        if (m == null || m.At.Length == 0) return null;
        var pl = WorldMap.Places.FirstOrDefault(x => x.Id == m.At);
        if (pl != null) return (pl.X, pl.Z);
        var ws = WorldMap.Waystones.FirstOrDefault(x => x.Id == m.At);
        return ws != null ? (ws.X, ws.Z) : null;
    }

    public static IEnumerable<Def> Posts() { Ensure(); return All.Values.Where(m => m.Post); }

    /// <summary>"" when the merchant trades now, else why not.</summary>
    public static string Shut(string district)
    {
        var d = Of(district);
        if (d == null) return "No one trades here.";
        if (WorldState.Get(DistrictPrice.StateKey(district)) == "lost") return "The shutters are nailed. The district has gone dark.";
        if (d.Needs.Length > 0 && !StoryFlags.Has(d.Needs)) return d.Post ? "The hatch stays shut. Nobody here knows you." : "The doorman looks at your boots and says they're closed to you.";
        if (d.Settlement.Length > 0 && RaidCycle.StateOf(d.Settlement) is "raided" or "burned") return "The yard is empty. Everyone who could leave has left.";
        if (PassTime.ShopShut(d.Fence)) return "Shut for the night. The counter opens at dawn.";   // 12/13: shops keep hours
        return "";
    }

    public static int Day => Remiris.World.CityClock.Day;

    /// <summary>What is on the counter now: the act's stock, then this rotation's rare.</summary>
    public static List<string> StockNow(string district, int act, int day = -1)
    {
        var d = Of(district);
        if (d == null) return new();
        var list = d.Items.Where(s => s.FromAct <= act).Select(s => s.Item).ToList();
        if (d.Rare.Count > 0)
        {
            if (day < 0) day = Day;
            int turn = Math.Max(0, day) / Math.Max(1, RotateDays);
            int slots = DifficultyRows.Run >= 1 ? 2 : 1;   // 12/04 NG+ loot: a later life finds two rare things on the counter
            for (int k = 0; k < slots; k++)
            {
                string rare = d.Rare[(int)((uint)(turn * 7919 + district.Length * 31 + k) % (uint)d.Rare.Count)];
                if (!list.Contains(rare)) list.Add(rare);
            }
        }
        // the fresh items of a later life (items.json ngplusRun) that are sold, here at the lamp-and-curio counters
        if (d.Kind is "curio" or "general" or "relics")
            foreach (var it in Items.Defs.Values.Where(x => x.NgPlusRun > 0 && x.NgPlusRun <= DifficultyRows.Run && x.Price > 0 && !x.Unsellable))
                if (!list.Contains(it.Id)) list.Add(it.Id);
        return list.Where(Items.Known).ToList();
    }

    public static int PriceOf(string district, string item)
    {
        var d = Of(district); var it = Items.Get(item);
        if (d == null || it == null) return 0;
        return Purse.BuyPrice(Math.Max(1, (int)MathF.Round(it.Price * d.Lean * Deeds.PriceMult(district) * DistrictPosts.PriceMult(district) * Remiris.Levels.SideStreets.StreetPrice(district)))) ?? 0;   // City standing leans prices inside BuyPrice (12/16: it leaned twice)
    }

    /// <summary>Buy one. "" on success, else why not.</summary>
    public static string Buy(string district, string item, int act)
    {
        string shut = Shut(district);
        if (shut.Length > 0) return shut;
        if (!StockNow(district, act).Contains(item)) return "Not on the counter today.";
        var it = Items.Get(item);
        int price = PriceOf(district, item);
        if (!Purse.CanPay(price)) return $"That's {price:N0} marks. You have {Purse.Marks:N0}.";
        if (Items.Count(item) + 1 > it.Stack) return "You can't carry another.";
        Purse.Pay(price, "buy " + item);
        Items.Give(item, 1);
        return "";
    }

    /// <summary>What this merchant pays for one ("0" = won't buy it).</summary>
    public static int OfferFor(string district, string item)
    {
        var d = Of(district); var it = Items.Get(item);
        if (d == null || it == null || it.Unsellable || it.Price <= 0) return 0;
        if (it.FenceOnly && !d.Fence) return 0;
        if (PackGear.HeldByWear(item)) return 0;   // the armour on your back is not for sale
        if (d.Buys.Contains(item)) return Math.Max(1, (int)MathF.Round(it.Price * SpecialistRate * (Purse.PlaceMult?.Invoke() ?? 1f) * (Purse.SellMult?.Invoke() ?? 1f)));
        return Purse.SellPrice(it.Price, fence: d.Fence);
    }

    public static int Sell(string district, string item)
    {
        if (Shut(district).Length > 0) return 0;
        int pay = OfferFor(district, item);
        if (pay <= 0 || !Items.Take(item, 1)) return 0;
        Purse.Earn(pay, "sell " + item);
        return pay;
    }

    public static List<string> Validate()
    {
        var errs = Load();
        foreach (var d in All.Values)
        {
            foreach (var s in d.Items) if (!Items.Known(s.Item)) errs.Add($"merchants: {d.District} sells unknown {s.Item}");
            foreach (var s in d.Rare.Concat(d.Buys)) if (!Items.Known(s)) errs.Add($"merchants: {d.District} lists unknown {s}");
            foreach (var s in d.Items) if (Items.Get(s.Item) is { Unsellable: true }) errs.Add($"merchants: {d.District} sells {s.Item}, which is a unique");
        }
        foreach (var dist in WorldMap.Districts) if (!All.ContainsKey(dist.Id)) errs.Add($"merchants: district {dist.Id} has no merchant");
        _ = RaidCycle.Burned().Count();   // loads the settlements
        foreach (var m in All.Values.Where(m => m.Post))
        {
            if (SpotOf(m) == null) errs.Add($"merchants: trade post {m.District} stands at unknown {m.At}");
            if (WorldMap.RegionById(m.Region) == null || m.Region is "lucendra" or "old_castle") errs.Add($"merchants: trade post {m.District} is not in a Verge region ({m.Region})");
            if (m.Settlement.Length > 0 && !RaidCycle.Settlements.Any(x => x.Id == m.Settlement)) errs.Add($"merchants: trade post {m.District} names unknown settlement {m.Settlement}");
        }
        if (!All.Values.Any(d => d.Fence)) errs.Add("merchants: no fence anywhere");
        int top = All.Values.SelectMany(d => d.Items).Select(s => Items.Get(s.Item)?.Price ?? 0).DefaultIfEmpty(0).Max();
        if (top < 10000) errs.Add($"merchants: the dearest thing for sale is {top}; the money scale wants sinks toward 100,000");
        return errs;
    }
}
