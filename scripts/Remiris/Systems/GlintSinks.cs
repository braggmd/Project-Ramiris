using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>Where glints go (12/10; genre doc v3, Oriid 12/06 "common plus rare finds": the common crystal pickup buys
/// upgrades, never goods; marks stay money). Data: data/economy/glint_sinks.json [DRAFT - Claude], PROTOTYPE numbers.
/// - The Smith: a grade's materials paid in glints instead (Smith.TryUpgrade glints:true); foci are sold there too.
/// - A crystal shrine (a lit waystone, Growth.AtShrine): offerings for a little more health, a deeper Ramiri pool, or a
///   held focus attuned to its next level.
/// - Any merchant: a Lead, the place a relic lies, shown in the Collector's book.
/// State is world values: ws.shrine.health, ws.shrine.pool (offerings made), ws.relic.lead.&lt;id&gt;.</summary>
public static class GlintSinks
{
    public const string DataPath = "res://data/economy/glint_sinks.json";
    static bool _loaded;
    static int[] _smithWeapon = { 6, 14, 28, 50, 85 }, _smithArmor = { 6, 14, 28, 50, 85 };
    static int[] _healthPrices = { 15, 30, 50, 80, 120 }, _poolPrices = { 15, 30, 50, 80, 120 };
    static float _healthPer = 5f, _poolPer = 0.04f;
    static int _attunePerLevel = 12, _leadPrice = 25;
    public static event System.Action Changed;

    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        if (!FileAccess.FileExists(DataPath)) return;
        using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DataPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var r = doc.RootElement;
        static int[] Ints(JsonElement e) => e.EnumerateArray().Select(x => x.GetInt32()).ToArray();
        if (r.TryGetProperty("smith", out var s))
        {
            if (s.TryGetProperty("weapon", out var w)) _smithWeapon = Ints(w);
            if (s.TryGetProperty("armor", out var a)) _smithArmor = Ints(a);
        }
        if (r.TryGetProperty("shrine", out var sh))
        {
            if (sh.TryGetProperty("health", out var h)) { _healthPer = h.GetProperty("per").GetSingle(); _healthPrices = Ints(h.GetProperty("prices")); }
            if (sh.TryGetProperty("pool", out var p)) { _poolPer = p.GetProperty("per").GetSingle(); _poolPrices = Ints(p.GetProperty("prices")); }
            if (sh.TryGetProperty("attunePerLevel", out var at)) _attunePerLevel = at.GetInt32();
        }
        if (r.TryGetProperty("merchant", out var m) && m.TryGetProperty("leadPrice", out var lp)) _leadPrice = lp.GetInt32();
    }

    // ---------------------------------------------------------------- the Smith
    /// <summary>The glints that pay a grade step's materials (step = the grade being raised from, 0-based), or 0 if none.</summary>
    public static int SmithGlints(Smith.Line line, int step)
    {
        Load();
        var t = line == Smith.Line.Armor ? _smithArmor : _smithWeapon;
        return step >= 0 && step < t.Length ? t[step] : 0;
    }

    /// <summary>Foci the Smith sells now: priced, not yet owned, for a power the player holds.</summary>
    public static IEnumerable<Foci.Def> SmithFoci() => Foci.All.Values.Where(f => f.Price > 0 && !Foci.Owns(f.Id) && Labyrinths.Holds(f.Polarity));

    // ---------------------------------------------------------------- the shrine
    public static int Offered(string kind) => WorldState.GetInt("shrine." + kind);
    public static float HealthGift { get { Load(); return _healthPer * Offered("health"); } }
    public static float PoolGift { get { Load(); return _poolPer * Offered("pool"); } }
    public static float HealthPer { get { Load(); return _healthPer; } }
    public static float PoolPer { get { Load(); return _poolPer; } }

    /// <summary>The next offering's price for "health" or "pool", or 0 when the shrine has given all it will.</summary>
    public static int OfferPrice(string kind)
    {
        Load();
        var t = kind == "pool" ? _poolPrices : _healthPrices;
        int n = Offered(kind);
        return n < t.Length ? t[n] : 0;
    }

    /// <summary>The held focus a shrine would attune next (the first held one short of the top level), or null.</summary>
    public static Foci.Def AttuneTarget() => Labyrinths.All.Select(l => Foci.Equipped(l.Id)).FirstOrDefault(f => f != null && Foci.ToNext(f.Id) > 0);
    public static int AttunePrice(Foci.Def f) { Load(); return f == null ? 0 : _attunePerLevel * Foci.Level(f.Id); }

    /// <summary>Make an offering at a shrine: "health", "pool" or "attune". Returns "" or why not.</summary>
    public static string Offer(string kind, bool atShrine)
    {
        if (!atShrine) return "Only at a lit shrine.";
        if (kind == "attune")
        {
            var f = AttuneTarget();
            if (f == null) return "No held focus has further to grow.";
            int price = AttunePrice(f);
            if (!Collectibles.SpendGlints(price)) return $"It asks {price} glints.";
            WorldState.Set("focus.xp." + f.Id, Foci.Xp(f.Id) + Foci.ToNext(f.Id));
            Changed?.Invoke();
            return "";
        }
        if (kind is not ("health" or "pool")) return "The shrine doesn't know that offering.";
        int p = OfferPrice(kind);
        if (p <= 0) return "The shrine has given all it can of that.";
        if (!Collectibles.SpendGlints(p)) return $"It asks {p} glints.";
        WorldState.Set("shrine." + kind, Offered(kind) + 1);
        Changed?.Invoke();
        return "";
    }

    // ---------------------------------------------------------------- the merchant
    public static int LeadPrice { get { Load(); return _leadPrice; } }
    public static bool HasLead(string relicId) => WorldState.GetInt("relic.lead." + relicId) > 0;
    /// <summary>Relics a merchant can point to: not found, no Lead yet.</summary>
    public static IEnumerable<Collectibles.Relic> LeadsForSale() => Collectibles.Regions.SelectMany(r => Collectibles.RelicsIn(r.Id)).Where(r => !Collectibles.HasRelic(r.Id) && !HasLead(r.Id));

    /// <summary>Buy the Lead to a relic. Returns "" or why not.</summary>
    public static string BuyLead(string relicId)
    {
        var r = Collectibles.GetRelic(relicId);
        if (r == null) return "No such find.";
        if (Collectibles.HasRelic(relicId)) return "You have it already.";
        if (HasLead(relicId)) return "You know where it lies.";
        if (!Collectibles.SpendGlints(LeadPrice)) return $"A Lead costs {LeadPrice} glints.";
        WorldState.Set("relic.lead." + relicId, 1);
        Changed?.Invoke();
        return "";
    }

    public static List<string> Validate()
    {
        var errs = new List<string>();
        Load();
        if (_smithWeapon.Length < Smith.MaxGrade(Smith.Line.Weapon)) errs.Add($"glint sinks: {_smithWeapon.Length} smith weapon prices for {Smith.MaxGrade(Smith.Line.Weapon)} grades");
        if (_smithArmor.Length < Smith.MaxGrade(Smith.Line.Armor)) errs.Add($"glint sinks: {_smithArmor.Length} smith armor prices for {Smith.MaxGrade(Smith.Line.Armor)} grades");
        if (_healthPrices.Any(p => p <= 0) || _poolPrices.Any(p => p <= 0) || _leadPrice <= 0 || _attunePerLevel <= 0) errs.Add("glint sinks: every price must be above 0");
        return errs;
    }
}
