using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Systems;

/// <summary>
/// The seven hidden virtue meters and the ending gate (systems thread 12/02; spec:
/// Claude/systems/Virtue_meters_and_element_reactions_v1_OPTION.md, built on [Oriid Direct - 16:32 - 12/02/2026] and
/// [Oriid Direct - 16:35 - 12/02/2026]; ending rules from the story thread's Claude/scripts/endings/ending_cycle.json).
///
/// Two weights, kept apart:
/// - Deeds (<see cref="Deed"/>, <see cref="Act"/>): how the player fights and treats people. Light, fading, read by the
///   AI director, people, prices and companions. They never decide an ending.
/// - Stands: the major choices in data/story/heart.json, recorded by HeartBands.Pick. Each moves its pair's meter
///   (+10 virtue, -20 sin) and, if the row is main-story, the ending gate (+1, -2). Stands never fade.
///
/// Meters live in world values (ws.virtue.&lt;power&gt;.recent and .settled, in tenths), so they save with the run.
/// Stands are not stored twice: they are read back from the heart.&lt;id&gt; picks.
/// One read point for the ending places: <see cref="EndingOpen"/>.
/// </summary>
public static class Virtues
{
    public static readonly string[] Powers = { "pyre", "hoarfrost", "volt", "aqua", "thrum", "draw", "dawnlight" };
    public static readonly string[] Virtue = { "Temperance", "Chastity", "Diligence", "Kindness", "Charity", "Humility", "Patience" };
    public static readonly string[] Sin = { "Gluttony", "Lust", "Sloth", "Envy", "Greed", "Pride", "Wrath" };

    /// <summary>What happened to the person a deed touched. The value is its weight (doc table).</summary>
    public enum DeedKind
    {
        Helped = 2,              // healed, shielded, pulled out of danger, a fire put out near them
        Spared = 1,              // spared, let flee, disarmed, stunned and left alive
        Wounded = 0,             // a limb, knocked down
        QuickKill = -1,          // a clean kill
        CruelKill = -3,          // burned alive, frozen awake, drowned
        HarmedSurrendered = -4,  // harmed someone who gave up or was fleeing
        HarmedBystander = -5,    // marker; weighs -4 (see Weight)
    }

    // ---- tuning (doc) ----
    public const float StandVirtue = 10f, StandSin = -20f, MeterCap = 100f;
    public const float SelfDefence = 0.25f, RecentFadePerDay = 1f / 3f, SettleShare = 0.2f, SettleCapPerDay = 4f;
    public const float CounterShare1 = 0.35f, CounterShare2 = 0.50f, CounterShare3 = 0.70f;
    public const int CounterMinHits = 12;   // fewer hits on people than this in the window and the director reads nothing
    const string K = "virtue.";

    /// <summary>Set while a no-count space is active: sparring, the arena, festival games, trial rooms, child sections,
    /// director-started riots. Deeds are dropped.</summary>
    public static bool NoCount;

    static bool _hooked;

    public static int Index(string power) => Array.IndexOf(Powers, (power ?? "").ToLowerInvariant());

    static float GetF(string key) => WorldState.GetInt(K + key) / 10f;
    static void SetF(string key, float v) => WorldState.Set(K + key, Mathf.RoundToInt(v * 10f));

    public static float Recent(string power) => GetF(power + ".recent");
    public static float Settled(string power) => GetF(power + ".settled");

    /// <summary>Stands' share of a meter: +10 per virtuous pick on that pair, -20 per sinful one.</summary>
    public static float Stands(string power)
    {
        float s = 0;
        foreach (var c in HeartBands.Choices)
        {
            if (c.Pair != power) continue;
            var road = HeartBands.Picked(c.Id);
            if (road == "good") s += StandVirtue;
            else if (road == "evil") s += StandSin;
        }
        return s;
    }

    /// <summary>The whole meter, -100 (sin) to +100 (virtue). Nobody shows it to the player.</summary>
    public static float Meter(string power) => Mathf.Clamp(Settled(power) + Recent(power) + Stands(power), -MeterCap, MeterCap);

    /// <summary>The habit layer only (settled + stands): what companions and the Celestial's tier-1 games read.</summary>
    public static float Habit(string power) => Mathf.Clamp(Settled(power) + Stands(power), -MeterCap, MeterCap);

    /// <summary>The pair with the lowest habit, for the Celestial's tier-1 game weighting. Null when none is negative.</summary>
    public static string WorstSin()
    {
        string worst = null; float lo = 0;
        foreach (var p in Powers) { float h = Habit(p); if (h < lo) { lo = h; worst = p; } }
        return worst;
    }

    public static float Weight(DeedKind k) => k == DeedKind.HarmedBystander ? -4f : (float)(int)k;

    /// <summary>A power touched a person. selfDefence: they attacked first, are Cult, a hunter, or a guard chasing a
    /// wanted player (negative weights x0.25). Thralls, hybrids and beasts are not people: don't call this for them.</summary>
    public static void Deed(string power, DeedKind kind, bool selfDefence = false)
    {
        int i = Index(power);
        if (i < 0) { GD.PushWarning($"[virtue] unknown power {power}"); return; }
        CountHit(power);
        float w = Weight(kind);
        if (w < 0 && selfDefence) w *= SelfDefence;
        Act(power, w, kind.ToString());
    }

    /// <summary>An act that belongs to a pair with no power used (giving, theft, a promise kept, a boast), or a deed
    /// already weighed. Lands in the recent layer.</summary>
    /// <summary>(power, weight, why) after a deed or act counted (systems lane 12/10: the companions' good and evil barks).</summary>
    public static event Action<string, float, string> Acted;

    public static void Act(string power, float weight, string why = "")
    {
        Hook();
        if (weight != 0f) Coaching.Say("virtue_first");   // 12/09 coaching reader: the first time a virtue meter moves
        if (NoCount || weight == 0 || Index(power) < 0) return;
        SetF(power + ".recent", Mathf.Clamp(Recent(power) + weight, -MeterCap, MeterCap));
        Remiris.Playtest.PlaytestLog.Ev("virtue.deed", ("power", power), ("w", weight), ("why", why));
        Acted?.Invoke(power, weight, why);
    }

    /// <summary>Making amends cancels a deed's recent weight in full (pay for a home, heal someone you hurt, return goods).</summary>
    public static void Amend(string power, float weightToCancel)
    {
        if (Index(power) < 0 || weightToCancel >= 0) return;
        float r = Recent(power);
        if (r < 0) SetF(power + ".recent", Mathf.Min(0, r - weightToCancel));
    }

    /// <summary>Rest at a lamp shrine: halves the negative part of every recent layer. Once a day.</summary>
    public static bool Shrine()
    {
        int day = CityClock.Day;
        if (WorldState.GetInt(K + "shrine.day") == day) return false;
        WorldState.Set(K + "shrine.day", day);
        foreach (var p in Powers) { float r = Recent(p); if (r < 0) SetF(p + ".recent", r * 0.5f); }
        return true;
    }

    /// <summary>A new act clears the recent layers. Only what settled stays.</summary>
    public static void NewAct() { foreach (var p in Powers) SetF(p + ".recent", 0); }

    /// <summary>Each dawn: 20% of recent settles (at most 4 points per meter), then recent fades by a third, and the
    /// usage window moves one day. Runs once per in-game day; safe to call more often.</summary>
    public static void Dawn()
    {
        int day = CityClock.Day;
        if (WorldState.GetInt(K + "dawn.day") >= day) return;
        WorldState.Set(K + "dawn.day", day);
        foreach (var p in Powers)
        {
            float r = Recent(p);
            float settle = Mathf.Clamp(r * SettleShare, -SettleCapPerDay, SettleCapPerDay);
            SetF(p + ".settled", Mathf.Clamp(Settled(p) + settle, -MeterCap, MeterCap));
            SetF(p + ".recent", r * (1f - RecentFadePerDay));
            var h = Hits(p);
            WorldState.Set(K + p + ".hits", $"0,{h[0]},{h[1]}");
        }
    }

    // ---- usage share and director counters ----

    /// <summary>Hits on people in the last three in-game days: [today, yesterday, the day before].</summary>
    public static int[] Hits(string power)
    {
        var parts = WorldState.Get(K + power + ".hits", "0,0,0").Split(',');
        var h = new int[3];
        for (int i = 0; i < 3 && i < parts.Length; i++) int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out h[i]);
        return h;
    }

    static void CountHit(string power)
    {
        if (NoCount) return;
        var h = Hits(power);
        WorldState.Set(K + power + ".hits", $"{h[0] + 1},{h[1]},{h[2]}");
    }

    public static float Share(string power)
    {
        int total = Powers.Sum(p => Hits(p).Sum());
        return total < CounterMinHits ? 0f : Hits(power).Sum() / (float)total;
    }

    /// <summary>0 nothing, 1 one foe in four carries the counter, 2 half (shops stock it), 3 squads plan around it
    /// (tier-2 wards pick it, hunters bring a specialist). With a virtuous recent meter the city brings counters to help,
    /// not against the player: read <see cref="CountersHostile"/>.</summary>
    public static int CounterLevel(string power)
    {
        float s = Share(power);
        return s > CounterShare3 ? 3 : s > CounterShare2 ? 2 : s >= CounterShare1 ? 1 : 0;
    }

    public static bool CountersHostile(string power) => Recent(power) + Settled(power) < 0;

    /// <summary>The power the director should counter most, or null.</summary>
    public static string MostCountered()
    {
        string best = null; int lv = 0;
        foreach (var p in Powers) { int l = CounterLevel(p); if (l > lv) { lv = l; best = p; } }
        return best;
    }

    // ---- the ending gate ----

    /// <summary>The ending gate: main-story stands only, +1 good, -2 evil ([Oriid Direct - 16:35 - 12/02/2026]).
    /// A turned stand (an evil pick on a choice whose turnedFrom was picked good) is -2 like any evil pick, so the pair
    /// nets -1, Oriid's example. Side-quest majors never count.</summary>
    public static (int Score, int Good, int Evil, int Turned) Gate()
    {
        Hook();
        int score = 0, g = 0, e = 0, t = 0;
        foreach (var c in HeartBands.Choices)
        {
            if (!c.Main) continue;
            var road = HeartBands.Picked(c.Id);
            if (road == "good") { score += HeartBands.GateGood; g++; }
            else if (road == "evil")
            {
                score += HeartBands.GateEvil; e++;
                if (c.TurnedFrom != "" && HeartBands.Picked(c.TurnedFrom) == "good") t++;
            }
        }
        return (score, g, e, t);
    }

    /// <summary>An evil run: the gate is below zero (DRAFT threshold: one evil stand outweighs two good ones).</summary>
    public static bool EvilRun => Gate().Score < 0;

    public const string FlagEvilRun = "heart.evil_run", FlagBestReady = "ending.best_ready";
    public const string FlagShadow = "power.shadow", FlagDawnSacrificed = "dawn.sacrificed";

    /// <summary>The Open Hand's Shadow option (the room was the Seventh Lamp) shows only on the dark path ([Oriid Direct - 16:45 - 12/02/2026]).</summary>
    public static bool ShadowOffered => EvilRun && !StoryFlags.Has(FlagDawnSacrificed);

    /// <summary>Writes heart.evil_run from the gate (call where Campaign sets it today, before the moon). Returns it.</summary>
    public static bool StampEvilRun()
    {
        bool evil = EvilRun;
        if (evil) StoryFlags.Set(FlagEvilRun);
        else StoryFlags.Clear(FlagEvilRun);
        return evil;
    }

    public static readonly string[] Endings =
        { "ascension", "saiyas_ascension", "the_watch", "the_parting", "redemption", "iron_seal", "damnation", "the_final_king", "the_unmaking" };

    /// <summary>Optional override for tests and the ending places; defaults to Campaign.GrammarPct.</summary>
    public static Func<int> GrammarPct = () => Campaign.GrammarPct();

    /// <summary>Does this ending's place answer in this run? One read point for Story/EndingPlaces. Follows
    /// ending_cycle.json: good endings need a run that is not evil, evil endings need an evil run, Best needs
    /// ending.best_ready, the Watch and the Parting need Field Grammar 60 without Best, the Final King needs all seven
    /// real endings seen on the profile, and the Unmaking answers when nothing else does. The place's own act
    /// requirements (a sworn companion, a lamp, a group of strong-willed people) stay with the place.</summary>
    public static bool EndingOpen(string endingId)
    {
        bool evil = EvilRun || StoryFlags.Has(FlagEvilRun);   // design audit 12/16: the gate, or Act 5's stamp of it (EndingRule)
        bool best = StoryFlags.Has(FlagBestReady);
        // A Shadow wielder (Dawnlight sacrificed at the Open Hand, once the Seventh Lamp) gets the evil places only
        // [Oriid via card - 16:51 - 12/02/2026]. The sacrifice needs an evil run, so this mostly guards a run that later swung back.
        if (StoryFlags.Has(FlagShadow) || StoryFlags.Has(FlagDawnSacrificed)) return endingId is "redemption" or "iron_seal" or "damnation";
        int fg = GrammarPct();
        switch (endingId)
        {
            case "ascension": return best && !evil;
            case "saiyas_ascension": return best && !evil && StoryFlags.Has("companion.saiya.oath") && StoryFlags.Has("saiya.mastered");
            case "the_watch": return !best && !evil && fg >= Remiris.Shared.Constants.EndingGrammarNeed;
            case "the_parting": return !best && !evil && fg >= Remiris.Shared.Constants.EndingGrammarNeed && StoryFlags.All.Any(f => f.StartsWith("companion.") && f.EndsWith(".oath"));
            case "redemption":
            case "iron_seal":
            case "damnation": return evil;
            case "the_final_king": return best && !evil && SevenSeen();
            case "the_unmaking": return !best && !evil && fg < Remiris.Shared.Constants.EndingGrammarNeed;
            default: GD.PushWarning($"[virtue] unknown ending {endingId}"); return false;
        }
    }

    static readonly string[] Real = { "ascension", "saiyas_ascension", "the_watch", "the_parting", "redemption", "iron_seal", "damnation" };
    public static bool SevenSeen() => Real.All(id => StoryFlags.Has("ngplus.seen." + id));

    // ---- wiring ----

    /// <summary>Safe to call many times. Loads the Heart table and settles the meters at each dawn.</summary>
    public static void Hook()
    {
        HeartBands.Hook();
        if (_hooked) return;
        _hooked = true;
        CityClock.PartChanged += part => { if (part == DayPart.Dawn) Dawn(); };
    }

    /// <summary>For --validate-data: every choice has a pair, and a scratch run moves meters and the gate as the doc says.</summary>
    public static List<string> Validate()
    {
        var errs = new List<string>();
        Hook();
        int noPair = HeartBands.Choices.Count(c => c.Pair == "");
        if (noPair > 0) errs.Add($"virtue: {noPair} major choices in heart.json have no pair");
        if (!HeartBands.Choices.Any(c => c.Main)) errs.Add("virtue: no major choice is main-story, so the ending gate can never move");
        var saved = StoryFlags.All.ToList();
        bool nc = NoCount;
        try
        {
            StoryFlags.Clear(); NoCount = false;
            if (Gate().Score != 0 || EvilRun) errs.Add("virtue self-test: a new game should have gate 0 and no evil run");
            Deed("pyre", DeedKind.CruelKill);
            Deed("pyre", DeedKind.CruelKill, selfDefence: true);
            if (Mathf.Abs(Recent("pyre") - (-3.8f)) > 0.11f) errs.Add($"virtue self-test: two cruel Pyre kills (one in self-defence) should be -3.75, is {Recent("pyre")}");
            Deed("aqua", DeedKind.Wounded);
            if (Recent("aqua") != 0) errs.Add("virtue self-test: a wounded limb should weigh nothing");
            WorldState.Set("clock.minutes", 1440 * 2 + 6 * 60);   // day 3, dawn
            Dawn();
            if (Settled("pyre") >= 0 || Settled("pyre") < -SettleCapPerDay) errs.Add($"virtue self-test: dawn should settle part of the recent layer, settled is {Settled("pyre")}");
            if (Recent("pyre") <= -3.8f) errs.Add("virtue self-test: the recent layer did not fade at dawn");
            if (Shrine() == false || Shrine()) errs.Add("virtue self-test: the shrine should work once a day");
            NewAct();
            if (Recent("pyre") != 0) errs.Add("virtue self-test: a new act should clear the recent layer");

            // Gate: a turned stand nets -1 with its earlier good one (Oriid's example).
            var turned = HeartBands.Choices.FirstOrDefault(c => c.Main && c.TurnedFrom != "" && c.Options.ContainsKey("evil"));
            var earlier = turned == null ? null : HeartBands.Get(turned.TurnedFrom);
            if (turned != null && earlier != null && earlier.Options.ContainsKey("good"))
            {
                HeartBands.Pick(earlier.Id, "good");
                HeartBands.Pick(turned.Id, "evil");
                var g = Gate();
                int expect = (earlier.Main ? HeartBands.GateGood : 0) + HeartBands.GateEvil;
                if (g.Score != expect || g.Turned != 1) errs.Add($"virtue self-test: save then betray should net {expect} with one turned stand, got {g.Score} ({g.Turned} turned)");
                if (!EvilRun || !EndingOpen("damnation") || EndingOpen("ascension")) errs.Add("virtue self-test: a net negative gate should open the evil endings only");
                if (turned.Pair != "" && Stands(turned.Pair) >= 0 && turned.Pair == earlier.Pair) errs.Add("virtue self-test: the turned stand did not cost its pair's meter");
            }
            var side = HeartBands.Choices.FirstOrDefault(c => !c.Main && c.Options.ContainsKey("evil") && HeartBands.Picked(c.Id) == null);
            if (side != null)
            {
                int before = Gate().Score;
                HeartBands.Pick(side.Id, "evil");
                if (Gate().Score != before) errs.Add($"virtue self-test: side-quest choice {side.Id} moved the ending gate");
            }
            StoryFlags.Clear();
            GrammarPct = () => 70;
            if (!EndingOpen("the_watch") || EndingOpen("the_unmaking") || EndingOpen("redemption")) errs.Add("virtue self-test: a clean run at Field Grammar 70 should open the Watch only");
            GrammarPct = () => 30;
            if (!EndingOpen("the_unmaking")) errs.Add("virtue self-test: a clean run under Field Grammar 60 without Best should leave only the Unmaking");
            StoryFlags.Set(FlagBestReady);
            if (!EndingOpen("ascension") || EndingOpen("the_final_king")) errs.Add("virtue self-test: Best ready should open Ascension, not the Final King");
            foreach (var id in Real) StoryFlags.Set("ngplus.seen." + id);
            if (!EndingOpen("the_final_king")) errs.Add("virtue self-test: all seven seen plus Best should open the Final King");
            StoryFlags.Set(FlagDawnSacrificed);
            if (EndingOpen("ascension") || EndingOpen("the_final_king") || !EndingOpen("redemption")) errs.Add("virtue self-test: a Shadow wielder should get the evil places only");
        }
        finally
        {
            GrammarPct = () => Campaign.GrammarPct();
            NoCount = nc;
            StoryFlags.Load(saved);
            HeartBands.Refresh();
        }
        return errs;
    }
}
