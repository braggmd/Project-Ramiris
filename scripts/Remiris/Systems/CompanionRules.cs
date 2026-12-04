using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// Companion rules (systems thread 12/02, DRAFT; Companion systems v1, vault Claude/systems/Companion_systems_v1_OPTION.md).
/// Pure rules over data/companions/&lt;id&gt;.json and world values, so the stand-in Story/Companion.cs body (and later the
/// real five) only asks and acts:
///  * party: one companion at a time (ws.party.slot1); a second slot from Act 4 (GUESS);
///  * trust: two tracks, Lantern and Iron, 0-100 (ws.companion.&lt;id&gt;.lantern/.iron), journal words Wary/Steady/Close/Sworn;
///    choices they saw, crimes they saw (-3, at most -9 an act), a killing in the city (-10), the Test (+15);
///  * gifts: liked +4, loved +6 once, neutral +2, disliked -2; one a day counts; gifts add at most 30 in all;
///  * the oath: the Test passed and a track at 60+; Saiya refuses on a Hollow run (heart band absolute_evil, GUESS);
///  * leaving: Lirael walks out below Lantern 15;
///  * combat assist: one decision per think - revive, heal, set off a reaction with the power the player just cast
///    (<see cref="PolarityCaster.ReactionFor"/>), power at the target, strike, follow or hold, under the four orders;
///  * death: in the city they wake at home; outside unsworn is final; outside sworn the soul goes to its rest; a Cult kill
///    takes the soul (3 days to win it back);
///  * barks: 90 s apart, arc &gt; danger &gt; choice &gt; place, Wade never speaks;
///  * romance reactions: watches heart.band and queues rx_&lt;id&gt;_band_up/down for the next rest, rm_&lt;id&gt;_strain the first
///    time a romanced companion sees it fall to evil, and rx_&lt;id&gt;_virtue/sin after a major choice of their own pair.
/// </summary>
public static class CompanionRules
{
    public const string Dir = "res://data/companions/";
    public static readonly string[] Ids = { "saiya", "rhen", "kaelin", "lirael", "wade" };
    public const int TrackCap = 100, GiftCap = 30, OathAt = 60, CrimeSeen = -3, CrimeCapPerAct = -9, KillInCity = -10, TestPassed = 15,
        ChoiceSeen = 5, BigChoiceSeen = 10, AgainstValues = -5, Liked = 4, Loved = 6, Neutral = 2, Disliked = -2, RomanceUp = 3, RomanceDown = -5,
        SecondSlotAct = 4, RescueDays = 3;
    public const float BarkGap = 90f;
    public static readonly string[] Words = { "Wary", "Steady", "Close", "Sworn" };
    static readonly int[] WordAt = { 0, 30, 60, 85 };

    public sealed record Def(string Id, string Name, string Power, int PowerTier, float Health, float Damage, float Speed, bool Healer,
        string VirtuePower, float WLantern, float WIron, int StartLantern, int StartIron, string[] Likes, string Loved, string[] Dislikes,
        string SoulRest, bool Silent, int LeavesBelow, string RefusesOathOn, string OnlyIf, Dictionary<string, string> Talks)
    {
        /// <summary>The track this companion cares about most (Saiya, even: Lantern).</summary>
        public string Care => WIron > WLantern ? "iron" : "lantern";
    }

    public static readonly Dictionary<string, Def> Defs = new();
    static bool _loaded, _hooked;

    public static List<string> Load()
    {
        var errs = new List<string>();
        _loaded = true; Defs.Clear();
        foreach (var id in Ids)
        {
            string path = Dir + id + ".json";
            if (!Godot.FileAccess.FileExists(path)) { errs.Add("companions: " + path + " not found"); continue; }
            try
            {
                using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
                var r = doc.RootElement;
                var c = r.GetProperty("combat"); var t = r.GetProperty("trust"); var g = r.GetProperty("gifts");
                string[] Arr(JsonElement e) => e.ValueKind == JsonValueKind.Array ? e.EnumerateArray().Select(x => x.GetString()).ToArray() : new[] { e.GetString() };
                Defs[id] = new Def(id, r.GetProperty("name").GetString(), c.GetProperty("power").GetString(), c.GetProperty("powerTier").GetInt32(),
                    c.GetProperty("health").GetSingle(), c.GetProperty("damage").GetSingle(), c.GetProperty("speed").GetSingle(), c.GetProperty("healer").GetBoolean(),
                    r.GetProperty("virtuePower").GetString(), t.GetProperty("weights").GetProperty("lantern").GetSingle(), t.GetProperty("weights").GetProperty("iron").GetSingle(),
                    t.GetProperty("start").GetProperty("lantern").GetInt32(), t.GetProperty("start").GetProperty("iron").GetInt32(),
                    Arr(g.GetProperty("likes")), g.GetProperty("loved").GetString(), Arr(g.GetProperty("dislikes")),
                    r.GetProperty("soulRest").GetString(), r.GetProperty("silent").GetBoolean(),
                    r.TryGetProperty("leavesBelow", out var lb) ? lb.GetInt32() : -1, r.TryGetProperty("refusesOathOn", out var ro) ? ro.GetString() : "",
                    r.TryGetProperty("onlyIf", out var oi) ? oi.GetString() : "",
                    r.GetProperty("talks").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()));
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException) { errs.Add("companions: " + id + ": " + ex.Message); }
        }
        foreach (var d in Defs.Values)
        {
            if (d.Power.Length > 0 && PolarityOf(d.Power) == null) errs.Add($"companions: {d.Id} has unknown power {d.Power}");
            if (Virtues.Index(d.VirtuePower) < 0) errs.Add($"companions: {d.Id} has unknown virtue power {d.VirtuePower}");
            if (!d.Silent)
                foreach (var talk in d.Talks.Values)
                    if (!Godot.FileAccess.FileExists("res://data/dialogue/" + talk + ".json")) errs.Add($"companions: {d.Id} talk {talk} has no dialogue file");
        }
        var items = ItemIds();
        if (items.Count > 0)
            foreach (var d in Defs.Values)
                foreach (var it in d.Likes.Concat(d.Dislikes).Append(d.Loved))
                    if (!items.Contains(it)) errs.Add($"companions: {d.Id} gift {it} is not an item");
        return errs;
    }

    static HashSet<string> ItemIds()
    {
        var set = new HashSet<string>();
        const string p = "res://data/items/items.json";
        if (!Godot.FileAccess.FileExists(p)) return set;
        var ids = ReadItemIds(Godot.FileAccess.GetFileAsString(p), out string warning, set);
        if (warning.Length > 0) GD.PushWarning("[companions] " + warning);
        return ids;
    }

    /// <summary>Item ids from items.json text. A parse or shape failure keeps whatever was read before it failed
    /// and explains why in <paramref name="warning"/> (empty when the read was fine).</summary>
    public static HashSet<string> ReadItemIds(string json, out string warning, HashSet<string> into = null)
    {
        warning = "";
        var set = into ?? new HashSet<string>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            var list = r.ValueKind == JsonValueKind.Object && r.TryGetProperty("items", out var it) ? it : r;
            if (list.ValueKind == JsonValueKind.Array) foreach (var x in list.EnumerateArray()) set.Add(x.GetProperty("id").GetString());
            else if (list.ValueKind == JsonValueKind.Object) foreach (var x in list.EnumerateObject()) set.Add(x.Name);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            warning = "items.json unreadable (" + ex.Message + ")";
        }
        return set;
    }

    static void Ensure() { if (!_loaded) foreach (var e in Load()) GD.PushWarning("[companions] " + e); }
    public static Def Get(string id) { Ensure(); return Defs.GetValueOrDefault(id ?? ""); }

    /// <summary>Power word (aqua, volt...) to the internal element.</summary>
    public static Polarity? PolarityOf(string power) => (power ?? "").ToLowerInvariant() switch
    {
        "pyre" => Polarity.Thermal,
        "hoarfrost" => Polarity.Kinetic,
        "volt" => Polarity.Electrostatic,
        "dawnlight" => Polarity.Luminous,
        "draw" => Polarity.Gravitational,
        "thrum" => Polarity.Resonant,
        "aqua" => Polarity.Aqua,
        _ => null,
    };

    static string K(string id, string what) => "companion." + id + "." + what;

    // ------------------------------------------------------------------ status

    public static bool Recruited(string id) => StoryFlags.Has(K(id, "recruited"));
    public static bool Sworn(string id) => StoryFlags.Has(K(id, "oath"));
    public static bool Gone(string id) => StoryFlags.Has(K(id, "dead")) || StoryFlags.Has(K(id, "left"));
    public static bool SoulAway(string id) => StoryFlags.Has(K(id, "soul")) || StoryFlags.Has(K(id, "soul_taken"));
    public static bool CanJoin(string id) => Get(id) != null && Recruited(id) && !Gone(id) && !SoulAway(id)
        && (Get(id).OnlyIf.Length == 0 || OnlyIfHolds(Get(id).OnlyIf));
    static bool OnlyIfHolds(string cond)
    {
        int eq = cond.IndexOf('=');
        return eq < 0 ? StoryFlags.Has(cond) : WorldState.Get(cond[..eq]) == cond[(eq + 1)..] || StoryFlags.Has(cond);
    }

    // ------------------------------------------------------------------ party

    public static int SlotsFor(int act) => act >= SecondSlotAct ? 2 : 1;
    public static string[] Party => new[] { WorldState.Get("party.slot1"), WorldState.Get("party.slot2") }.Where(s => s.Length > 0).ToArray();
    public static bool InParty(string id) => Party.Contains(id);

    /// <summary>Bring a companion along. With every slot full the newest takes slot 1 and the old one goes home.
    /// Returns who went home ("" for nobody), or null when they cannot come.</summary>
    public static string Join(string id, int act)
    {
        if (!CanJoin(id)) return null;
        if (InParty(id)) return "";
        string s1 = WorldState.Get("party.slot1"), s2 = WorldState.Get("party.slot2");
        if (s1.Length == 0) { WorldState.Set("party.slot1", id); return ""; }
        if (SlotsFor(act) >= 2 && s2.Length == 0) { WorldState.Set("party.slot2", id); return ""; }
        WorldState.Set("party.slot1", id);
        return s1;
    }

    public static void Leave(string id)
    {
        if (WorldState.Get("party.slot1") == id) { WorldState.Set("party.slot1", WorldState.Get("party.slot2")); WorldState.Set("party.slot2", ""); }
        else if (WorldState.Get("party.slot2") == id) WorldState.Set("party.slot2", "");
    }

    // ------------------------------------------------------------------ trust

    public static int Track(string id, string track)
    {
        var d = Get(id);
        int start = d == null ? 20 : track == "iron" ? d.StartIron : d.StartLantern;
        return WorldState.GetInt("companion." + id + "." + track, start);
    }
    /// <summary>v9 progression: (companion, track, before, after) after a track moved; Systems/Growth pays trust payoffs.</summary>
    public static event Action<string, string, int, int> TrackChanged;
    public static int AddTrack(string id, string track, int by)
    {
        int before = Track(id, track);
        int v = Math.Clamp(before + by, 0, TrackCap);
        WorldState.Set("companion." + id + "." + track, v);
        if (v != before) TrackChanged?.Invoke(id, track, before, v);
        if (track == "lantern") CheckLeave(id);
        return v;
    }
    /// <summary>The weighted trust the journal word reads from.</summary>
    public static float Trust(string id) { var d = Get(id); return d == null ? 0f : (Track(id, "lantern") * d.WLantern + Track(id, "iron") * d.WIron) / Math.Max(0.01f, d.WLantern + d.WIron); }
    public static string Word(string id) { float t = Trust(id); int i = WordAt.Length - 1; while (i > 0 && t < WordAt[i]) i--; return Words[i]; }

    /// <summary>The player made a choice the party saw. <paramref name="track"/>: which way it leans (lantern: mercy, honesty;
    /// iron: duty, resolve). Each one present gains on that track; one who cares mostly for the other track loses on it.</summary>
    public static void ChoiceWitnessed(string track, bool big)
    {
        foreach (var id in Party)
        {
            var d = Get(id); if (d == null) continue;
            AddTrack(id, track, big ? BigChoiceSeen : ChoiceSeen);
            float w = track == "iron" ? d.WIron : d.WLantern;
            if (w < 0.5f) AddTrack(id, d.Care, AgainstValues);
        }
    }

    /// <summary>A crime the party saw: -3 Lantern each, at most -9 an act; a killing in the city -10 more.</summary>
    public static void CrimeWitnessed(int act, bool killing)
    {
        foreach (var id in Party)
        {
            string key = "companion." + id + ".crime_act" + act;
            int so = WorldState.GetInt(key);
            int take = Math.Max(CrimeSeen, CrimeCapPerAct - so);
            if (take < 0) { AddTrack(id, "lantern", take); WorldState.Set(key, so + take); }
            if (killing) AddTrack(id, "lantern", KillInCity);
        }
    }

    public static void PassTest(string id)
    {
        if (StoryFlags.Has(K(id, "test"))) return;
        StoryFlags.Set(K(id, "test"));
        var d = Get(id); if (d == null) return;
        AddTrack(id, d.Care, TestPassed);
    }

    /// <summary>Give an item. Returns the trust it moved (0 once today's gift is spent or gifts have given 30).</summary>
    public static int Gift(string id, string item, int day)
    {
        var d = Get(id); if (d == null) return 0;
        if (WorldState.GetInt("companion." + id + ".gift_day") == day) return 0;
        int so = WorldState.GetInt("companion." + id + ".gifts");
        int by = item == d.Loved ? (StoryFlags.Has(K(id, "loved_given")) ? Liked : Loved)
            : d.Likes.Contains(item) ? Liked : d.Dislikes.Contains(item) ? Disliked : Neutral;
        if (by > 0) by = Math.Min(by, GiftCap - so);
        WorldState.Set("companion." + id + ".gift_day", day);
        if (item == d.Loved) StoryFlags.Set(K(id, "loved_given"));
        if (by == 0) return 0;
        if (by > 0) WorldState.Set("companion." + id + ".gifts", so + by);
        AddTrack(id, d.Care, by);
        return by;
    }

    /// <summary>Below their line, those who leave do: the farewell talk is queued and they go for good.</summary>
    static void CheckLeave(string id)
    {
        var d = Get(id);
        if (d == null || d.LeavesBelow < 0 || Gone(id) || Sworn(id)) return;
        if (Track(id, "lantern") >= d.LeavesBelow) return;
        StoryFlags.Set(K(id, "left"));
        Leave(id);
        Queue(id, d.Talks.GetValueOrDefault("leave", ""));
    }

    // ------------------------------------------------------------------ oath

    public static string OathBlock(string id)
    {
        var d = Get(id);
        if (d == null) return "no such companion";
        if (Sworn(id)) return "already sworn";
        if (Gone(id) || SoulAway(id)) return "not here";
        if (!StoryFlags.Has(K(id, "test"))) return "their Test is not passed";
        if (Track(id, "lantern") < OathAt && Track(id, "iron") < OathAt) return "trust is not deep enough";
        if (d.RefusesOathOn == "hollow" && HeartBands.Band == "absolute_evil") return "refuses: a hollow road";
        return "";
    }

    public static bool Swear(string id)
    {
        if (OathBlock(id).Length > 0) return false;
        StoryFlags.Set(K(id, "oath"));
        WorldState.Set("companion." + id + ".oath_track", Track(id, "iron") > Track(id, "lantern") ? "iron" : "lantern");
        return true;
    }

    // ------------------------------------------------------------------ death

    public enum Fate { WakesHome, Gone, SoulAtRest, SoulTaken }

    /// <summary>A companion falls. Sets the flags and returns what it means.</summary>
    public static Fate Died(string id, bool insideCity, bool byCult, int day)
    {
        var d = Get(id);
        Leave(id);
        if (insideCity && !byCult) { WorldState.Set("companion." + id + ".home_until", day + 1); return Fate.WakesHome; }
        if (!Sworn(id)) { StoryFlags.Set(K(id, "dead")); Queue(id, d?.Talks.GetValueOrDefault("dying", "") ?? ""); return Fate.Gone; }
        if (byCult) { StoryFlags.Set(K(id, "soul_taken")); WorldState.Set("companion." + id + ".taken_day", day); return Fate.SoulTaken; }
        StoryFlags.Set(K(id, "soul")); StoryFlags.Set(K(id, "soul_rest"));
        return Fate.SoulAtRest;
    }

    /// <summary>The soul can still be won back at its rest (a taken soul has three days; later is the late prison rescue).</summary>
    public static bool RescueOpen(string id, int day) => StoryFlags.Has(K(id, "soul")) || StoryFlags.Has(K(id, "soul_taken")) && day - WorldState.GetInt("companion." + id + ".taken_day") <= RescueDays;
    public static string RestOf(string id) => Get(id)?.SoulRest ?? "";

    /// <summary>The claim trial won: the soul comes home and walks again.</summary>
    public static void Claimed(string id)
    {
        StoryFlags.ClearPrefix(K(id, "soul_taken")); StoryFlags.ClearPrefix(K(id, "soul_rest")); StoryFlags.ClearPrefix(K(id, "soul"));
        Queue(id, Get(id)?.Talks.GetValueOrDefault("claimed", "") ?? "");
    }

    // ------------------------------------------------------------------ combat assist

    public enum Order { Follow, Hold, Target, PowerHere }
    public enum Move { Follow, Hold, Strike, Power, Combo, Heal, Revive }

    /// <summary>What a companion knows at one think (about four a second).</summary>
    public struct Sense
    {
        public Order Order;
        public float ToPlayer, ToTarget, PlayerHp, PartnerHp;  // hp as a share of max; ToTarget < 0: no foe
        public bool PlayerDown, PartnerDown;                    // PartnerDown: the co-op partner
        public float ToDowned;                                  // distance to whoever is down
        public Polarity? PlayerCast; public float SinceCast;   // the power the player last released and how long ago
        public float PowerReadyIn, HealReadyIn, SwingReadyIn;
        public int RevivesUsed;
    }

    /// <summary>One decision: revive beats everything, a heal beats a combo, a combo beats a plain power use, then a
    /// strike, then keep close. Hold stays put but still revives and heals; PowerHere spends the power at once.</summary>
    public static (Move Move, Polarity? With, string Why) Decide(string id, in Sense s)
    {
        var d = Get(id);
        if (d == null) return (Move.Follow, null, "unknown companion");
        var pol = PolarityOf(d.Power);
        if ((s.PlayerDown || s.PartnerDown) && s.RevivesUsed < 1 && s.ToDowned <= 25f) return (Move.Revive, null, s.PlayerDown ? "the player is down" : "the partner is down");
        if (d.Healer && pol != null && s.HealReadyIn <= 0f && Math.Min(s.PlayerHp, s.PartnerHp <= 0f ? 1f : s.PartnerHp) < 0.35f) return (Move.Heal, pol, "someone is low");
        if (s.Order == Order.PowerHere && pol != null && s.PowerReadyIn <= 0f) return (Move.Power, pol, "ordered");
        bool foe = s.ToTarget >= 0f;
        if (foe && pol != null && s.PowerReadyIn <= 0f && s.ToTarget <= 12f)
        {
            if (s.PlayerCast is { } pc && s.SinceCast <= 2.5f && pc != pol.Value && !string.IsNullOrEmpty(PolarityCaster.ReactionFor(pc, pol.Value).Name))
                return (Move.Combo, pol, "sets off " + PolarityCaster.ReactionFor(pc, pol.Value).Name);
            if (s.Order != Order.Hold) return (Move.Power, pol, "power ready");
        }
        if (s.Order == Order.Hold) return (Move.Hold, null, "holding");
        if (s.ToPlayer > 18f) return (Move.Follow, null, "too far from the player");
        if (foe && s.SwingReadyIn <= 0f && (s.Order == Order.Target || s.ToTarget <= 2.5f)) return (Move.Strike, null, "in reach");
        return (Move.Follow, null, foe ? "closing" : "nothing to fight");
    }

    // ------------------------------------------------------------------ barks

    static readonly string[] BarkOrder = { "arc", "danger", "choice", "place" };

    /// <summary>Of the barks that want to play now, the one that may: none within 90 s of the last, the highest kind first.</summary>
    public static string Bark(string id, float now, float lastAt, IEnumerable<string> wanting)
    {
        var d = Get(id);
        if (d == null || d.Silent || now - lastAt < BarkGap) return null;
        return wanting?.Where(w => Array.IndexOf(BarkOrder, w) >= 0).OrderBy(w => Array.IndexOf(BarkOrder, w)).FirstOrDefault();
    }

    // ------------------------------------------------------------------ talks queued for the next rest

    const string DuePrefix = "companion.due.";
    static void Queue(string id, string talk) { if (!string.IsNullOrEmpty(talk) && !(Get(id)?.Silent ?? true)) StoryFlags.Set(DuePrefix + talk); }
    public static List<string> Due() => StoryFlags.All.Where(f => f.StartsWith(DuePrefix)).Select(f => f[DuePrefix.Length..]).OrderBy(f => f).ToList();

    /// <summary>At a rest: the talks waiting, strain and romance first, cleared once handed over.</summary>
    public static List<string> AtRest()
    {
        var due = Due().OrderBy(t => t.StartsWith("rm_") ? 0 : t.StartsWith("fw_") ? 1 : 2).ToList();
        StoryFlags.ClearPrefix(DuePrefix);
        return due;
    }

    static bool Romanced(string id) => StoryFlags.Has("romance." + id);
    static int BandIndex(string b) => Array.IndexOf(HeartBands.Bands, b);

    /// <summary>Hooks the Heart band. Safe to call any number of times.</summary>
    public static void Hook()
    {
        if (_hooked) return;
        _hooked = true;
        WorldState.Hook();
        WorldState.Changed += (key, value) => { if (key == HeartBands.BandKey) BandMoved(value); };
    }

    /// <summary>heart.band moved (the hook calls this; tests may call it directly).</summary>
    public static void BandMoved(string band)
    {
        string was = WorldState.Get("companion.band_seen", "neutral");
        if (was == band) return;
        WorldState.Set("companion.band_seen", band);
        bool up = BandIndex(band) < BandIndex(was);   // the bands run good to evil
        foreach (var id in Party)
        {
            var d = Get(id); if (d == null) continue;
            Queue(id, d.Talks.GetValueOrDefault(up ? "bandUp" : "bandDown", ""));
            if (!Romanced(id)) continue;
            AddTrack(id, d.Care, up ? RomanceUp : RomanceDown);
            if (!up && BandIndex(band) >= BandIndex("evil") && BandIndex(was) < BandIndex("evil") && !StoryFlags.Has(K(id, "strained")))
            {
                StoryFlags.Set(K(id, "strained"));
                Queue(id, d.Talks.GetValueOrDefault("strain", ""));
            }
        }
    }

    /// <summary>A major choice was picked: a present companion whose own power the choice tests says something at rest.</summary>
    public static void ChoiceMade(string choiceId, string road)
    {
        var c = HeartBands.Get(choiceId);
        if (c == null || road is not ("good" or "evil")) return;
        foreach (var id in Party)
        {
            var d = Get(id);
            if (d != null && d.VirtuePower == c.Pair) Queue(id, d.Talks.GetValueOrDefault(road == "good" ? "virtue" : "sin", ""));
        }
    }

    // ------------------------------------------------------------------ self-test

    public static List<string> Validate()
    {
        var errs = Load();
        if (Defs.Count < Ids.Length) return errs;
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.ClearPrefix("companion."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "companion."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "party.");
            StoryFlags.ClearPrefix("romance.");
            foreach (var id in Ids) StoryFlags.Set(K(id, "recruited"));
            // party of one, a second slot from Act 4
            if (Join("kaelin", 1) != "" || Join("rhen", 1) != "kaelin" || Party.Length != 1 || Party[0] != "rhen") errs.Add("companions self-test: one at a time before Act 4 did not hold");
            if (Join("kaelin", 4) != "" || Party.Length != 2) errs.Add("companions self-test: Act 4 did not open a second slot");
            if (CanJoin("wade") || Join("wade", 4) != null) errs.Add("companions self-test: Wade joined off the good branch");
            Leave("rhen"); Leave("kaelin");
            // trust, words, gifts
            if (Track("wade", "iron") != 40 || Track("rhen", "lantern") != 20 || Word("kaelin") != "Wary") errs.Add("companions self-test: trust did not start at 20 (Wade's Iron 40) / Wary");
            Join("rhen", 1);
            ChoiceWitnessed("lantern", false);
            if (Track("rhen", "lantern") != 25 || Track("rhen", "iron") != 15) errs.Add($"companions self-test: a mercy Rhen saw gave L{Track("rhen", "lantern")} I{Track("rhen", "iron")}, wanted 25/15");
            for (int i = 0; i < 5; i++) CrimeWitnessed(2, false);
            if (Track("rhen", "lantern") != 16) errs.Add($"companions self-test: crimes seen in one act took {25 - Track("rhen", "lantern")}, wanted the -9 cap");
            CrimeWitnessed(2, true);
            if (Track("rhen", "lantern") != 6) errs.Add("companions self-test: a killing in the city did not cost 10");
            if (Gift("kaelin", "focus_incense", 3) != Liked || Gift("kaelin", "focus_incense", 3) != 0) errs.Add("companions self-test: more than one gift counted in a day");
            if (Gift("kaelin", "oath_token_kaelin", 4) != Loved || Gift("kaelin", "oath_token_kaelin", 5) != Liked) errs.Add("companions self-test: the loved gift did not give 6 once then 4");
            if (Gift("kaelin", "iron_maul", 6) != Disliked) errs.Add("companions self-test: a disliked gift did not cost 2");
            for (int day = 7; day < 20; day++) Gift("kaelin", "grove_berries", day);
            if (WorldState.GetInt("companion.kaelin.gifts") != GiftCap) errs.Add($"companions self-test: gifts gave {WorldState.GetInt("companion.kaelin.gifts")}, cap is 30");
            // oath
            if (Swear("kaelin")) errs.Add("companions self-test: an oath without the Test");
            PassTest("kaelin");
            if (OathBlock("kaelin") != "") errs.Add("companions self-test: Kaelin at Lantern " + Track("kaelin", "lantern") + " with the Test could not swear: " + OathBlock("kaelin"));
            if (!Swear("kaelin") || WorldState.Get("companion.kaelin.oath_track") != "lantern" || Word("kaelin") != "Steady") errs.Add("companions self-test: the oath did not record its track / word Steady (" + Word("kaelin") + ")");
            // Lirael leaves below Lantern 15
            AddTrack("lirael", "lantern", -10);
            if (!Gone("lirael") || !Due().Contains("fw_lirael_leave")) errs.Add("companions self-test: Lirael did not leave below Lantern 15");
            if (Gone("saiya")) errs.Add("companions self-test: someone without a leaving line left");
            // death
            Leave("rhen");
            if (Died("rhen", true, false, 5) != Fate.WakesHome || Gone("rhen")) errs.Add("companions self-test: a death in the city was not a wake at home");
            if (Died("rhen", false, false, 5) != Fate.Gone || !Gone("rhen")) errs.Add("companions self-test: an unsworn death outside was not final");
            if (Died("kaelin", false, false, 5) != Fate.SoulAtRest || !RescueOpen("kaelin", 40) || RestOf("kaelin") != "whispering_shrine") errs.Add("companions self-test: a sworn death did not send the soul to its rest");
            Claimed("kaelin");
            if (!CanJoin("kaelin")) errs.Add("companions self-test: a claimed soul could not walk again");
            if (Died("kaelin", true, true, 5) != Fate.SoulTaken || !RescueOpen("kaelin", 8) || RescueOpen("kaelin", 9)) errs.Add("companions self-test: a Cult kill did not take the soul with a 3-day rescue");
            Claimed("kaelin");
            // assist
            var s = new Sense { Order = Order.Follow, ToPlayer = 4, ToTarget = 6, PlayerHp = 0.9f, PartnerHp = 0f, SwingReadyIn = 0 };
            s.PlayerDown = true; s.ToDowned = 10;
            if (Decide("rhen", s).Move != Move.Revive) errs.Add("companions self-test: did not revive a downed player");
            s.PlayerDown = false; s.PlayerHp = 0.2f;
            if (Decide("saiya", s).Move != Move.Heal || Decide("rhen", s).Move == Move.Heal) errs.Add("companions self-test: heal went to the wrong companion");
            s.PlayerHp = 0.9f; s.PlayerCast = Polarity.Thermal; s.SinceCast = 1f;
            var rx = PolarityCaster.ReactionFor(Polarity.Thermal, Polarity.Electrostatic).Name;
            var dc = Decide("rhen", s);
            if (!string.IsNullOrEmpty(rx) && (dc.Move != Move.Combo || dc.With != Polarity.Electrostatic)) errs.Add($"companions self-test: Volt did not answer Pyre with {rx} ({dc.Move})");
            s.SinceCast = 5f;
            if (Decide("rhen", s).Move != Move.Power) errs.Add("companions self-test: a ready power was not used on a near foe");
            s.PowerReadyIn = 4f; s.ToTarget = 2f;
            if (Decide("wade", s).Move != Move.Strike) errs.Add("companions self-test: Wade (no power) did not strike in reach");
            s.Order = Order.Hold; s.ToTarget = 6f;
            if (Decide("rhen", s).Move != Move.Hold) errs.Add("companions self-test: a held companion moved");
            s.Order = Order.Follow; s.ToPlayer = 30f;
            if (Decide("rhen", s).Move != Move.Follow) errs.Add("companions self-test: a companion far from the player did not come back");
            // barks
            if (Bark("saiya", 100, 50, new[] { "place" }) != null || Bark("saiya", 200, 50, new[] { "place", "danger", "choice" }) != "danger" || Bark("wade", 500, 0, new[] { "arc" }) != null)
                errs.Add("companions self-test: bark gap, priority or Wade's silence failed");
            // romance reactions
            AtRest();
            StoryFlags.ClearPrefix(WorldState.ValuePrefix + "party.");
            Join("saiya", 1); StoryFlags.Set("romance.saiya");
            WorldState.Set("companion.band_seen", "good");
            int before = Track("saiya", "lantern");
            BandMoved("neutral");
            BandMoved("evil");
            var due = AtRest();
            if (!due.Contains("rx_saiya_band_down") || !due.Contains("rm_saiya_strain") || due[0] != "rm_saiya_strain") errs.Add("companions self-test: a fall to evil did not queue the strain talk first: " + string.Join(",", due));
            if (Track("saiya", "lantern") != before - 10) errs.Add("companions self-test: a romanced companion's trust did not drop 5 per fall");
            BandMoved("good"); BandMoved("evil");
            due = AtRest();
            if (due.Contains("rm_saiya_strain") || !due.Contains("rx_saiya_band_down")) errs.Add("companions self-test: the strain talk played twice");
            BandMoved("good");
            if (!AtRest().Contains("rx_saiya_band_up")) errs.Add("companions self-test: a rise did not queue the band-up talk");
            var aquaChoice = HeartBands.Choices.FirstOrDefault(c => c.Pair == "aqua");
            if (aquaChoice != null)
            {
                ChoiceMade(aquaChoice.Id, "evil");
                if (!AtRest().Contains("rx_saiya_sin")) errs.Add("companions self-test: an Aqua choice gone bad did not queue Saiya's sin talk");
            }
        }
        finally { StoryFlags.Load(saved); }
        return errs;
    }
}
