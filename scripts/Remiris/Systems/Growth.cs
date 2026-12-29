using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Items;
using Remiris.Skills;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>v9 progression and loot (progression thread 12/04). One place that ties the rewards to power:
/// <list type="bullet">
/// <item>Soul Level from a table (data/progression/growth.json, made by tools/gen_progression.py) fitted to L10/20/32/40/45
/// at the ends of Acts 1-5. A share of skill-use XP feeds the soul so quests stay about 40% of it.</item>
/// <item>Three stats plus fruit (Design C, Oriid 12/05; folded 12/09, RAM-11): each level gives one point into Physical,
/// Magical or Intelligence and one fruit for a perk on Oriid's tree. Spent points are read back from Skills.Attrs.Base
/// (start 10), so a rebirth that carries the stats carries what was spent. Above 75 a point costs 2. A shrine respec, once
/// an act, costs marks and frees the points (not the fruit). A finished relic set pays one extra fruit.</item>
/// <item>Physical adds a little weapon damage (Oriid's card sets how much); Intelligence takes a little off the smith's
/// and the traders' prices; each skill's side speeds its use XP.</item>
/// <item>Weapon strings grow with the smith's grade (combat's Extend hook): a 4th hit before the finisher, then a finisher
/// link. Only damage and steps: posture per step, windows, tells and the weave window are combat's.</item>
/// <item>Weapon quality caps the grade; the smith reforges quality from Act 3 (fine) and Act 4 (master), the late money sink.</item>
/// <item>Body armour: base guard plus the smith's armour grade, taken off incoming damage.</item>
/// <item>Trust payoffs at 30 / 60 / 85, once each: flags the companion and combat threads read, and at 85 a keepsake and a
/// free smith grade.</item>
/// </list>
/// Numbers are GUESSES until Oriid's first playtest; edit the model in tools/gen_progression.py, not the json.</summary>
public static class Growth
{
    public const string Path = "res://data/progression/growth.json";
    public const string QualityKey = "gear.quality.", WornKey = "gear.worn.body", RespecKey = "soul.respec.act";

    public static float UseShare = 0.023f;
    public static int[] Levels = Array.Empty<int>();
    public static int PointsPerLevel = 1, FruitPerLevel = 1, AttrStart = 10, AttrSoft = 75, AttrCap = 90;
    public static int[] RespecFee = { 60, 120, 200, 300, 300 };
    public static float DamagePerPoint = 0.018f, PresencePer = 0.004f, PresenceCap = 0.15f;
    /// <summary>12/09 three stats (plan job 8, Design C "health, power pool, XP speed"): Physical adds health, Magical deepens
    /// the Ramiri pool, Intelligence speeds skill XP (beside the price discount). Per point above attrStart.
    /// [DRAFT - Claude] numbers, growth.json "attributes". Fruit perks (Systems/FruitTree) add on top.</summary>
    public static float HealthPerPoint = 2f, PoolPerPoint = 0.01f, XpPerPoint = 0.01f, XpCap = 0.5f;
    public static readonly Dictionary<WeaponClass, Attr> WeaponStat = new()
    { [WeaponClass.Slash] = Attr.Physical, [WeaponClass.Blunt] = Attr.Physical, [WeaponClass.Pierce] = Attr.Physical, [WeaponClass.Jab] = Attr.Physical, [WeaponClass.None] = Attr.Physical };
    public static int ExtraHitAt = 2, LinkAt = 4;
    public static float ExtraHitDamage = 0.9f, LinkDamage = 1.15f;
    public static string DefaultQuality = "common";
    public static readonly Dictionary<string, int> QualityCaps = new() { ["common"] = 3, ["fine"] = 4, ["master"] = 5, ["relic"] = 5 };
    public static readonly Dictionary<string, string> WeaponQuality = new();
    public sealed record Reforge(string From, string To, int Act, int Marks, IReadOnlyDictionary<string, int> Materials, IReadOnlyDictionary<string, int> Alt = null)
    {
        public IReadOnlyDictionary<string, int> Mats(bool alt) => alt && Alt != null ? Alt : Materials;
    }
    public static readonly List<Reforge> Reforges = new();
    public static readonly Dictionary<string, float> BaseGuard = new();
    public static float GuardCap = 0.5f;
    public static int[] TrustAt = { 30, 60, 85 };
    public static readonly Dictionary<string, string> TrustPerk = new();
    public static readonly Dictionary<string, string> Gifts = new();

    static bool _loaded, _installed;
    static readonly Dictionary<(WeaponClass, int), MoveStep[]> _strings = new();
    static readonly HashSet<ulong> _applied = new();
    /// <summary>(companion, threshold, perk) when a trust payoff lands, for the toast and the playtest log.</summary>
    public static event Action<string, int, string> TrustPaid;

    static readonly JsonDocumentOptions Opts = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; _strings.Clear();
        if (!Godot.FileAccess.FileExists(Path)) { errs.Add("growth: data/progression/growth.json is missing"); return errs; }
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(Path), Opts);
            var r = doc.RootElement;
            var soul = r.GetProperty("soul");
            UseShare = (float)soul.GetProperty("useShare").GetDouble();
            Levels = soul.GetProperty("levels").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            PointsPerLevel = soul.GetProperty("pointsPerLevel").GetInt32();
            FruitPerLevel = soul.TryGetProperty("fruitPerLevel", out var fp) ? fp.GetInt32() : 1;
            AttrStart = soul.GetProperty("attrStart").GetInt32(); AttrSoft = soul.GetProperty("attrSoftCap").GetInt32(); AttrCap = soul.GetProperty("attrCap").GetInt32();
            RespecFee = soul.GetProperty("respecFeeByAct").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            var at = r.GetProperty("attributes");
            DamagePerPoint = (float)at.GetProperty("damagePerPoint").GetDouble();
            foreach (var kv in at.GetProperty("weaponStat").EnumerateObject())
                if (Enum.TryParse<WeaponClass>(kv.Name, out var wc) && AttrFold.TryParse(kv.Value.GetString(), out var a, out bool old) && !old) WeaponStat[wc] = a;
                else errs.Add($"growth: weaponStat {kv.Name} = {kv.Value} is not a weapon class and one of Physical, Magical, Intelligence");
            if (at.TryGetProperty("healthPerPhysical", out var hpp)) HealthPerPoint = (float)hpp.GetDouble();
            if (at.TryGetProperty("poolPerMagical", out var ppm)) PoolPerPoint = (float)ppm.GetDouble();
            if (at.TryGetProperty("xpPerIntelligence", out var xpi)) XpPerPoint = (float)xpi.GetDouble();
            if (at.TryGetProperty("xpCap", out var xc)) XpCap = (float)xc.GetDouble();
            PresencePer = (float)at.GetProperty("intelligenceDiscountPerPoint").GetDouble(); PresenceCap = (float)at.GetProperty("intelligenceDiscountCap").GetDouble();
            var st = r.GetProperty("strings");
            ExtraHitAt = st.GetProperty("extraHitAtGrade").GetInt32(); LinkAt = st.GetProperty("finisherLinkAtGrade").GetInt32();
            ExtraHitDamage = (float)st.GetProperty("extraHitDamage").GetDouble(); LinkDamage = (float)st.GetProperty("linkDamage").GetDouble();
            var q = r.GetProperty("quality");
            QualityCaps.Clear(); foreach (var kv in q.GetProperty("caps").EnumerateObject()) QualityCaps[kv.Name] = kv.Value.GetInt32();
            DefaultQuality = q.GetProperty("default").GetString() ?? "common";
            WeaponQuality.Clear(); foreach (var kv in q.GetProperty("weapons").EnumerateObject()) WeaponQuality[kv.Name] = kv.Value.GetString() ?? "";
            Reforges.Clear();
            foreach (var x in q.GetProperty("reforge").EnumerateArray())
                Reforges.Add(new Reforge(x.GetProperty("from").GetString(), x.GetProperty("to").GetString(), x.GetProperty("act").GetInt32(), x.GetProperty("marks").GetInt32(),
                    x.GetProperty("materials").EnumerateObject().ToDictionary(m => m.Name, m => m.Value.GetInt32()),
                    x.TryGetProperty("alt", out var al) ? al.EnumerateObject().ToDictionary(m => m.Name, m => m.Value.GetInt32()) : null));
            var ar = r.GetProperty("armor");
            BaseGuard.Clear(); foreach (var kv in ar.GetProperty("baseGuard").EnumerateObject()) BaseGuard[kv.Name] = (float)kv.Value.GetDouble();
            GuardCap = (float)ar.GetProperty("guardCap").GetDouble();
            var tr = r.GetProperty("trust");
            TrustAt = tr.GetProperty("thresholds").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            TrustPerk.Clear(); foreach (var kv in tr.GetProperty("payoffs").EnumerateObject()) TrustPerk[kv.Name] = kv.Value.GetProperty("perk").GetString() ?? "";
            Gifts.Clear(); foreach (var kv in tr.GetProperty("gifts").EnumerateObject()) Gifts[kv.Name] = kv.Value.GetString() ?? "";
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException or KeyNotFoundException) { errs.Add("growth: " + ex.Message); }
        return errs;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) Godot.GD.PushWarning("[growth] " + e); }

    /// <summary>Sets the hooks (soul level table, use share, weapon strings, smith cap and prices, trust payoffs). Safe to call again.</summary>
    public static void Install()
    {
        Ensure();
        SoulProgress.LevelFor = LevelFor;
        SoulProgress.UseShare = UseShare;
        WeaponMovesets.Extend = ExtendString;
        Smith.GradeCap = (id, line) => line == Smith.Line.Weapon ? QualityCaps.GetValueOrDefault(Quality(id), Smith.MaxGrade(line)) : Smith.MaxGrade(line);
        Smith.PriceMult = () => 1f - PresenceDiscount;
        Remiris.Field.RemirisEnergy.PoolMult = e => SeatOf(e) == 0 ? PoolMult : 1f;
        Remiris.Field.RemirisEnergy.RegenMult = e => SeatOf(e) == 0 ? RegenMult : 1f;
        Remiris.Field.RemirisEnergy.CostMult = e => SeatOf(e) == 0 ? (1f - FruitTree.Bonus("power_cost")) * Builds.CostMult(e) : 1f;
        Remiris.Field.PolarityCaster.PowerMult = c => SeatOf(c) == 0 ? Math.Max(0.1f, 1f + FruitTree.Bonus("power_damage")) * Builds.PowerMult(c) : 1f;
        Remiris.Skills.Skills.XpMult = () => XpMult;
        Remiris.AI.Perception.HiddenMult = () => (1f - FruitTree.Bonus("stealth")) * Builds.NoticeMult();
        Purse.SellMult = () => 1f + FruitTree.Bonus("sell");
        Builds.Install();   // 12/29: the perks that are rules
        if (!_installed) { CompanionRules.TrackChanged += OnTrack; WorldState.Changed += OnWorldChanged; _installed = true; }
    }

    static int SeatOf(Godot.Node n) => n?.GetParent() is Remiris.Player.PlayerController p ? p.Seat : 0;

    // ---------------------------------------------------------------- soul level and attribute points
    public static int LevelFor(float xp)
    {
        Ensure();
        if (Levels.Length == 0) return 1;
        int l = 1;
        for (int i = 1; i < Levels.Length; i++) if (xp >= Levels[i]) l = i + 1; else break;
        return l;
    }
    /// <summary>Soul XP still needed for the next level (0 at the top of the table).</summary>
    public static float ToNext(float xp) { Ensure(); int l = LevelFor(xp); return l >= Levels.Length ? 0f : Levels[l] - xp; }

    /// <summary>Points one attribute step from value v to v+1 costs.</summary>
    public static int CostAt(int v) => v >= AttrSoft ? 2 : 1;
    static int CostTo(int to) { int c = 0; for (int v = AttrStart; v < to; v++) c += CostAt(v); return c; }
    public static int PointsEarned => (SoulProgress.Level - 1) * PointsPerLevel;
    /// <summary>Spent points, read back from the attributes' base layer (so a rebirth carrying them stays honest).</summary>
    public static int PointsSpent => Enum.GetValues<Attr>().Sum(a => CostTo(Math.Max(AttrStart, Remiris.Skills.Skills.Attrs.Base[a])));
    public static int Unspent => Math.Max(0, PointsEarned - PointsSpent);
    public static bool CanRaise(Attr a) { int v = Remiris.Skills.Skills.Attrs.Base[a]; return v < AttrCap && Unspent >= CostAt(v); }
    public static bool Raise(Attr a)
    {
        Ensure();
        if (!CanRaise(a)) return false;
        Remiris.Skills.Skills.Attrs.Base[a]++;
        Remiris.Playtest.PlaytestLog.Ev("soul.raise", ("attr", a.ToString()), ("to", Remiris.Skills.Skills.Attrs.Base[a]));
        return true;
    }

    // ---------------------------------------------------------------- fruit (Design C: one a level, plus relic sets)
    public const string FruitTakenKey = "soul.fruit.taken", FruitBonusKey = "soul.fruit.bonus", RelicSetKey = "relic.set.";
    /// <summary>Fruit earned: one a Soul Level past the first, plus one for each finished relic set.</summary>
    public static int FruitEarned => Math.Max(0, SoulProgress.Level - 1) * FruitPerLevel + WorldState.GetInt(FruitBonusKey);
    /// <summary>The perks taken with fruit, in order (ids on Oriid's tree).
    /// Ids no longer on the tree (a save from before the 12/29 rebuild) are dropped, which gives their fruit back.</summary>
    public static string[] FruitTaken
    {
        get
        {
            var raw = WorldState.Get(FruitTakenKey) ?? "";
            if (_takenRaw == raw) return _taken;   // asked on every hit: split once per change
            FruitTree.EnsureLoaded();
            _taken = raw.Split(',', StringSplitOptions.RemoveEmptyEntries).Where(FruitTree.Perks.ContainsKey).ToArray();
            _takenRaw = raw;
            return _taken;
        }
    }
    static string _takenRaw; static string[] _taken = Array.Empty<string>();
    public static int FruitFree => Math.Max(0, FruitEarned - FruitTaken.Length);
    /// <summary>Spends one fruit on a perk. False with no fruit free, or the perk already taken.</summary>
    public static bool TakeFruit(string perk)
    {
        if (string.IsNullOrWhiteSpace(perk) || !FruitTree.Perks.ContainsKey(perk) || FruitFree <= 0 || FruitTaken.Contains(perk)) return false;
        WorldState.Set(FruitTakenKey, string.Join(",", FruitTaken.Append(perk)));
        Remiris.Playtest.PlaytestLog.Ev("soul.fruit", ("perk", perk));
        return true;
    }
    public static bool HasPerk(string perk) => FruitTaken.Contains(perk);
    /// <summary>A region's relic set is complete (the Collector's book calls this): one extra fruit, once per region.</summary>
    public static bool RelicSetDone(string region)
    {
        if (string.IsNullOrEmpty(region) || WorldState.GetInt(RelicSetKey + region) > 0) return false;
        WorldState.Set(RelicSetKey + region, 1);
        WorldState.Set(FruitBonusKey, WorldState.GetInt(FruitBonusKey) + 1);
        return true;
    }

    public static int ActNum => int.TryParse(QuestLog.Act, out int n) ? Math.Clamp(n, 1, 5) : QuestLog.Act == "epilogue" ? 5 : 1;
    /// <summary>True when the player stands at a shrine, where the skills page offers the respec. Default: within
    /// ShrineReach metres of a lit waystone (the waystones are the road shrines; a guess until the world names shrines).</summary>
    public static Func<bool> AtShrine = () => WorldMap.PlayerAt?.Invoke() is { } p
        && WorldMap.Waystones.Any(w => WorldMap.Lit(w) && (w.X - p.x) * (w.X - p.x) + (w.Z - p.z) * (w.Z - p.z) <= ShrineReach * ShrineReach);
    public static float ShrineReach = 12f;
    public static int RespecPrice => RespecFee.Length == 0 ? 0 : RespecFee[Math.Min(ActNum, RespecFee.Length) - 1];
    public static bool RespecUsed => WorldState.GetInt(RespecKey + ActNum) > 0;
    /// <summary>At a shrine: every attribute back to the start, all points free again. Once an act, for a fee in marks.</summary>
    public static bool Respec(out string why)
    {
        Ensure();
        why = RespecUsed ? "The shrine has already heard you this act." : !Purse.CanPay(RespecPrice) ? $"It asks {RespecPrice} marks." : "";
        if (why.Length > 0) return false;
        Purse.Pay(RespecPrice, "respec");
        foreach (var a in Enum.GetValues<Attr>()) Remiris.Skills.Skills.Attrs.Base[a] = Math.Min(Remiris.Skills.Skills.Attrs.Base[a], AttrStart);
        WorldState.Set(FruitTakenKey, "");   // 12/09 plan job 8: the shrine gives the fruit back too
        WorldState.Set(RespecKey + ActNum, 1);
        Remiris.Playtest.PlaytestLog.Ev("soul.respec", ("act", ActNum));
        return true;
    }

    static int Above(Attr a) => Math.Max(0, Remiris.Skills.Skills.Attrs.Combined(a) - AttrStart);
    /// <summary>Damage from the current weapon's stat (Oriid's card sets the rate).</summary>
    public static float StatDamageMult(ItemDefinition w) { Ensure(); return (1f + DamagePerPoint * Above(WeaponStat.GetValueOrDefault(w?.Class ?? WeaponClass.None, Attr.Physical))) * Math.Max(0.1f, 1f + FruitTree.Bonus("weapon_damage")) * SmithWork.DamageMult(w?.Id); }
    /// <summary>Intelligence's price cut at the smith and the traders (was Presence before the 12/09 fold).</summary>
    public static float HealthBonus { get { Ensure(); return HealthPerPoint * Above(Attr.Physical) + FruitTree.Bonus("max_health") + GlintSinks.HealthGift; } }   // 12/10: + shrine offerings
    public static float PoolMult { get { Ensure(); return (1f + PoolPerPoint * Above(Attr.Magical)) * Math.Max(0.25f, 1f + FruitTree.Bonus("pool")) * (1f + GlintSinks.PoolGift); } }
    public static float RegenMult => Math.Max(0.25f, 1f + FruitTree.Bonus("refill"));
    public static float XpMult { get { Ensure(); return (1f + Math.Min(XpCap, XpPerPoint * Above(Attr.Intelligence))) * (1f + FruitTree.Bonus("skill_xp")); } }
    const string BaseHpMeta = "growth_base_hp";
    /// <summary>Seat 1's health max follows Physical (the stats are seat 1's; a partner keeps its own). Keeps the fraction left,
    /// so a point spent mid-fight raises the bar without a free heal. Called by SystemsBoot a few times a second.</summary>
    public static void SyncVitals(Remiris.Player.PlayerController p)
    {
        if (p?.Health == null || !Godot.GodotObject.IsInstanceValid(p) || p.Seat != 0) return;
        if (!p.HasMeta(BaseHpMeta)) p.SetMeta(BaseHpMeta, p.Health.MaxHealth);
        float want = ((float)p.GetMeta(BaseHpMeta) + HealthBonus) * Math.Max(0.25f, 1f + FruitTree.Bonus("health_mult"));   // 12/29: perks can cost health
        if (!Godot.Mathf.IsEqualApprox(p.Health.MaxHealth, want)) p.Health.Rescale(want);
    }
    public static float PresenceDiscount { get { Ensure(); return Math.Min(PresenceCap, PresencePer * Above(Attr.Intelligence)) + FruitTree.Bonus("price"); } }

    // ---------------------------------------------------------------- weapons: quality, reforge, strings
    public static string Quality(string itemId)
    {
        Ensure();
        var set = WorldState.Get(QualityKey + itemId);
        return set.Length > 0 ? set : WeaponQuality.GetValueOrDefault(itemId ?? "", DefaultQuality);
    }
    public static Reforge NextReforge(string itemId) { string q = Quality(itemId); return Reforges.FirstOrDefault(r => r.From == q); }
    /// <summary>The smith raises a weapon's quality (its grade ceiling). Opens by act; marks plus materials.</summary>
    public static bool TryReforge(string itemId, out string why, bool alt = false)
    {
        var r = NextReforge(itemId);
        why = r == null ? "It's as fine as it can be made." : ActNum < r.Act ? "Garrow can't do that work yet." : alt && r.Alt == null ? "There's no other way to pay for that work." : "";
        if (why.Length > 0) return false;
        var need = new List<string>();
        if (!Purse.CanPay(r.Marks)) need.Add($"{r.Marks - Purse.Marks} more marks");
        foreach (var (id, n) in r.Mats(alt)) if (Items.Count(id) < n) need.Add($"{n - Items.Count(id)} {Items.Get(id)?.Name ?? id}");
        if (need.Count > 0) { why = "Needs " + string.Join(", ", need) + "."; return false; }
        Purse.Pay(r.Marks, "reforge." + itemId);
        foreach (var (id, n) in r.Mats(alt)) Items.Take(id, n);
        WorldState.Set(QualityKey + itemId, r.To);
        Remiris.Playtest.PlaytestLog.Ev("smith.reforge", ("item", itemId), ("quality", r.To));
        return true;
    }

    /// <summary>The Extend hook: the smith's grade lengthens the string. Grade ExtraHitAt: one more hit before the finisher
    /// (a copy of the hit before it at ExtraHitDamage). Grade LinkAt: the finisher no longer ends the string; a link finisher
    /// follows at LinkDamage of it. Posture, arc, reach and timing are copied unchanged.</summary>
    public static MoveStep[] ExtendString(ItemDefinition w, MoveStep[] steps)
    {
        if (w == null || steps == null || steps.Length < 2) return steps;
        int g = Smith.Grade(w.Id);
        if (g < ExtraHitAt) return steps;
        var key = (w.Class, g >= LinkAt ? 2 : 1);
        if (_strings.TryGetValue(key, out var done)) return done;
        var list = steps.ToList();
        int fin = list.FindLastIndex(s => s.Finisher);
        if (fin < 1) return steps;
        var before = list[fin - 1];
        list.Insert(fin, before with { Name = before.Name + ", again", DmgMult = before.DmgMult * ExtraHitDamage });
        if (g >= LinkAt)
        {
            var f = list[fin + 1];
            list[fin + 1] = f with { Finisher = false };
            list.Add(f with { Name = f.Name + " link", DmgMult = f.DmgMult * LinkDamage, Finisher = true });
        }
        return _strings[key] = list.ToArray();
    }

    // ---------------------------------------------------------------- armour
    /// <summary>12/04 loot art: seat 2 (the co-op partner) wears its own body armour, kept in the host's world like the seat 2 purse.</summary>
    public const string WornKeyP2 = "gear.worn.body.p2";
    public static string WornKeyOf(int seat) => seat == 1 ? WornKeyP2 : WornKey;
    public static string Worn => WornOf(0);
    public static string WornOf(int seat) => WorldState.Get(WornKeyOf(seat));
    public static void Wear(string itemId, int seat = 0) => WorldState.Set(WornKeyOf(seat), itemId ?? "");
    /// <summary>Raised when a seat's body armour changes (a wear, a strip, a load): (seat, item id or "").</summary>
    public static event Action<int, string> WornChanged;
    /// <summary>Puts the worn armour's look on a body ("" = strip it). Empty here; the art glue binds it to ArmourLook.Wear/Strip.</summary>
    public static Action<Godot.Node3D, string> Dress;
    /// <summary>Share of incoming damage the worn body armour takes off: its base guard plus the smith's armour grade.</summary>
    public static float Guard => GuardOf(0);
    public static float GuardOf(int seat)
    {
        Ensure(); var w = WornOf(seat);
        float fruit = seat == 0 ? FruitTree.Bonus("guard") : 0f;   // 12/09: fruit guard is seat 1's (the stats are seat 1's)
        return Math.Min(GuardCap, fruit + (w.Length == 0 ? 0f : BaseGuard.GetValueOrDefault(w, Items.Get(w)?.Guard ?? 0f) + Smith.GuardFor(w) + SmithWork.Value(w, "guard")));
    }

    static void OnWorldChanged(string key, string value)
    {
        int seat = key == WornKey ? 0 : key == WornKeyP2 ? 1 : -1;
        if (seat < 0) return;
        WornChanged?.Invoke(seat, value ?? "");
        if (Dress == null || Godot.Engine.GetMainLoop() is not Godot.SceneTree tree) return;
        foreach (var n in tree.GetNodesInGroup("player"))
            if (n is Remiris.Player.PlayerController p && p.Seat == seat && Godot.GodotObject.IsInstanceValid(p)) Dress(p, value ?? "");
    }

    /// <summary>Wraps the player's damage and incoming multipliers once (like Story/Upgrades). Safe to call again.</summary>
    public static void Apply(Remiris.Player.PlayerController p)
    {
        Install();
        if (p == null || !Godot.GodotObject.IsInstanceValid(p)) return;
        Dress?.Invoke(p, WornOf(p.Seat));   // the armour's look, every time (a wear, a load, a seat joining)
        if (p.Health == null || p.Combat == null || !_applied.Add(p.GetInstanceId())) return;
        var dmg = p.Combat.ExtraDamageMult;
        p.Combat.ExtraDamageMult = () => (dmg?.Invoke() ?? 1f) * StatDamageMult(p.Combat.Weapon) * Remiris.Characters.PlayerBuild.MeleeOf(p);
        var inc = p.Health.IncomingMultiplier;
        p.Health.IncomingMultiplier = () => (inc?.Invoke() ?? 1f) * (1f - GuardOf(p.Seat)) * Remiris.Characters.PlayerBuild.IncomingOf(p);
    }

    // ---------------------------------------------------------------- trust payoffs
    public static string PayoffFlag(string id, int at) => $"companion.{id}.payoff{at}";
    static void OnTrack(string id, string track, int before, int after)
    {
        if (after <= before) return;
        float t = CompanionRules.Trust(id);
        foreach (int at in TrustAt)
        {
            if (t < at || StoryFlags.Has(PayoffFlag(id, at))) continue;
            StoryFlags.Set(PayoffFlag(id, at));
            string perk = TrustPerk.GetValueOrDefault(at.ToString(), "");
            if (perk == "keepsake")
            {
                StoryFlags.Set($"companion.{id}.keepsake");
                WorldState.Add(Smith.FreeKey, 1);
                if (Gifts.TryGetValue(id, out var gift) && Items.Known(gift)) Items.Give(gift, 1);
            }
            Remiris.Playtest.PlaytestLog.Ev("trust.payoff", ("companion", id), ("at", at), ("perk", perk));
            TrustPaid?.Invoke(id, at, perk);
        }
    }

    // ---------------------------------------------------------------- validate (data plus a round trip)
    public static List<string> Validate()
    {
        var errs = Load();
        if (errs.Count > 0) return errs;
        for (int i = 1; i < Levels.Length; i++) if (Levels[i] <= Levels[i - 1]) { errs.Add($"growth: level {i + 1} needs no more xp than level {i}"); break; }
        if (Levels.Length < 45 || Levels[0] != 0) errs.Add("growth: the level table must start at 0 and reach at least level 45");
        if (UseShare is <= 0f or > 1f) errs.Add("growth: useShare must be above 0 and at most 1");
        foreach (var (q, cap) in QualityCaps) if (cap < 0 || cap > Smith.MaxGrade(Smith.Line.Weapon)) errs.Add($"growth: quality {q} caps at {cap}, past the smith's grades");
        foreach (var (w, q) in WeaponQuality) if (!QualityCaps.ContainsKey(q)) errs.Add($"growth: weapon {w} has unknown quality {q}");
        foreach (var r in Reforges)
        {
            if (!QualityCaps.ContainsKey(r.From) || !QualityCaps.ContainsKey(r.To)) errs.Add($"growth: reforge {r.From}->{r.To} names an unknown quality");
            foreach (var m in r.Materials.Keys.Concat(r.Alt?.Keys ?? Enumerable.Empty<string>())) if (!Items.Known(m)) errs.Add($"growth: reforge material {m} is not an item");
        }
        if (ExtraHitAt < 1 || LinkAt <= ExtraHitAt) errs.Add("growth: the extra hit must come at a grade before the finisher link");
        foreach (var t in TrustAt) if (!TrustPerk.ContainsKey(t.ToString())) errs.Add($"growth: trust {t} has no payoff");
        foreach (var (c, g) in Gifts) if (!CompanionRules.Ids.Contains(c) || !Items.Known(g)) errs.Add($"growth: gift {c} -> {g} is not a companion and an item");
        if (errs.Count > 0) return errs;

        // round trip on a scratch state
        var flags = StoryFlags.All.ToList();
        var attrs = Enum.GetValues<Attr>().ToDictionary(a => a, a => Remiris.Skills.Skills.Attrs.Base[a]);
        float xp0 = SoulProgress.Xp; string act0 = QuestLog.Act;
        var ext0 = WeaponMovesets.Extend; var cap0 = Smith.GradeCap; var price0 = Smith.PriceMult; var lvl0 = SoulProgress.LevelFor; float share0 = SoulProgress.UseShare;
        try
        {
            Install();
            QuestLog.Act = "2";
            foreach (var a in Enum.GetValues<Attr>()) Remiris.Skills.Skills.Attrs.Base[a] = AttrStart;
            SoulProgress.Restore(Levels[9]);
            if (SoulProgress.Level != 10) errs.Add($"growth: {Levels[9]} soul xp reads as level {SoulProgress.Level}, not 10");
            if (Unspent != 9 * PointsPerLevel) errs.Add($"growth: level 10 has {Unspent} points, expected {9 * PointsPerLevel}");
            for (int i = 0; i < 5; i++) Raise(Attr.Physical);
            if (Remiris.Skills.Skills.Attrs.Base[Attr.Physical] != AttrStart + 5 || PointsSpent != 5) errs.Add("growth: raising Physical five times did not spend five points");
            var blade = new ItemDefinition { Id = "growth_selftest_blade", Class = WeaponClass.Slash };
            if (!(StatDamageMult(blade) > 1f)) errs.Add("growth: Physical did not add slash damage");
            string taken0 = WorldState.Get(FruitTakenKey); int bonus0 = WorldState.GetInt(FruitBonusKey);
            WorldState.Set(FruitTakenKey, ""); WorldState.Set(FruitBonusKey, 0);
            if (FruitFree != 9 * FruitPerLevel) errs.Add($"growth: level 10 has {FruitFree} fruit, expected {9 * FruitPerLevel}");
            if (!TakeFruit("draw.gather_in") || TakeFruit("draw.gather_in") || FruitFree != 9 * FruitPerLevel - 1) errs.Add("growth: a fruit did not buy a perk once");
            int rs0 = WorldState.GetInt(RelicSetKey + "selftest");
            if (!RelicSetDone("selftest") || RelicSetDone("selftest") || FruitFree != 9 * FruitPerLevel) errs.Add("growth: a relic set did not pay one extra fruit, once");
            WorldState.Set(FruitTakenKey, taken0); WorldState.Set(FruitBonusKey, bonus0); WorldState.Set(RelicSetKey + "selftest", rs0);
            Purse.Earn(RespecPrice, "growth selftest");
            if (!Respec(out var why) || PointsSpent != 0 || Respec(out _)) errs.Add("growth: the respec failed, or worked twice in one act " + why);

            var plain = WeaponMovesets.For(blade);
            WorldState.Set(Smith.GradeKey + blade.Id, ExtraHitAt);
            var four = WeaponMovesets.For(blade);
            WorldState.Set(Smith.GradeKey + blade.Id, LinkAt);
            var five = WeaponMovesets.For(blade);
            if (four.Length != plain.Length + 1 || !four[^1].Finisher || four.Count(s => s.Finisher) != 1) errs.Add("growth: the grade's extra hit did not land before the finisher");
            if (five.Length != plain.Length + 2 || !five[^1].Finisher || five.Count(s => s.Finisher) != 1) errs.Add("growth: the finisher link did not follow the finisher");
            if (five.Select(s => s.Posture).Except(plain.Select(s => s.Posture)).Any()) errs.Add("growth: string growth changed a step's posture");
            WorldState.Set(Smith.GradeKey + blade.Id, QualityCaps[DefaultQuality]);
            if (Smith.Next(blade.Id, Smith.Line.Weapon) != null) errs.Add("growth: a common weapon went past its quality cap");
            WorldState.Set(QualityKey + blade.Id, "master");
            if (QualityCaps["master"] > QualityCaps[DefaultQuality] && Smith.Next(blade.Id, Smith.Line.Weapon) == null) errs.Add("growth: a master weapon stopped at the common cap");
            WorldState.Set(Smith.GradeKey + blade.Id, 0); WorldState.Set(QualityKey + blade.Id, "");
            _strings.Clear();

            string c = CompanionRules.Ids[0];
            int t0 = CompanionRules.Track(c, "lantern"), free0 = Smith.FreeGrades;
            CompanionRules.AddTrack(c, "lantern", CompanionRules.TrackCap); CompanionRules.AddTrack(c, "iron", CompanionRules.TrackCap);
            if (!TrustAt.All(a => StoryFlags.Has(PayoffFlag(c, a))) || Smith.FreeGrades != free0 + 1) errs.Add("growth: full trust did not pay every payoff once");
            CompanionRules.AddTrack(c, "lantern", 1);
            if (Smith.FreeGrades != free0 + 1) errs.Add("growth: a trust payoff paid twice");
            WorldState.Set(Smith.FreeKey, free0); WorldState.Set("companion." + c + ".lantern", t0);
        }
        finally
        {
            StoryFlags.Load(flags); QuestLog.Act = act0; SoulProgress.Restore(xp0);
            foreach (var (a, v) in attrs) Remiris.Skills.Skills.Attrs.Base[a] = v;
            WeaponMovesets.Extend = ext0; Smith.GradeCap = cap0; Smith.PriceMult = price0; SoulProgress.LevelFor = lvl0; SoulProgress.UseShare = share0;
        }
        return errs;
    }
}
