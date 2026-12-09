using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.AI;

/// <summary>v9 living world (OPTION, 12/04): the Cult's own life in the wild regions, answering what the player does.
///
/// Two numbers per region, in the save: the Cult's <b>strength</b> there (0-10: how many it can field; it recruits) and its
/// <b>heat</b> (0-10: how hard it is looking for the player; it cools by HeatCool a day).
///
/// What the player does:
/// - burning or washing out Thrall sludge (their corruption's pools; SludgePerBlow cells a blow): strength -1, heat +1;
/// - killing cultists: heat +KillHeat each;
/// - beating a Cult patrol on the road: strength -1, heat +1; freeing the prisoners from one (cult_prisoners): strength -2,
///   heat +1, and no recruiting in that region for FreedPauseDays (the people stop believing the Cult is safe);
/// - clearing a Cult site: strength -2 in its region;
/// - killing a priest: the Cult's wrath, every region's heat +3 and WrathDays of doubled patrols;
/// - defending a settlement from a raid: heat +1 there.
///
/// What the Cult does (at dawn, after the raid cycle):
/// - recruits: +1 strength where a settlement burned (the desperate join), else every RecruitEvery days; never past the
///   act's cap (4 + act);
/// - patrols: the ecology's Cult rows are weighted by strength, heat and wrath (<see cref="Weight"/>); with heat at
///   HuntHeat a new Cult patrol comes looking for the player (it hears where they are as it spawns), and the board posts
///   a cult watch ("the Cult is hunting you");
/// - raids: a Cult raider party (RaidCycle) whose region runs hot comes a day sooner; one too weak (strength at
///   WeakStrength or less) waits a day more.
/// Deeds also become townsfolk news. All numbers PROTOTYPE.</summary>
public static class CultLife
{
    public const string Prefix = "cult.life.";
    public static int StartStrength = 4, HuntHeat = 8, RaidHeat = 6, WeakStrength = 2, RecruitEvery = 2, FreedPauseDays = 3, WrathDays = 2, SludgePerBlow = 12;
    public static float KillHeat = 0.25f, HeatCool = 1f;
    /// <summary>The region the players are in (tests set it).</summary>
    public static Func<string> RegionHere = () => PacingDirector.Road.RegionHere?.Invoke() ?? "";
    /// <summary>Cult site id → region (RegionKit fills it as it builds the sites).</summary>
    public static readonly Dictionary<string, string> SiteRegion = new();
    public static int Hunts { get; private set; }
    public static string LastWhy { get; private set; } = "";

    static bool _installed;
    static int _sludge;
    static readonly Dictionary<string, string> _settleWas = new();

    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        ElementWorld.Reacted += OnElement;
        Remiris.Characters.HealthComponent.AnyDeath += (h, src) =>
        {
            if (h?.GetParent() is EnemyAI e && e.Def?.Id == "cultist" && PropertyLaw.ByPlayer(src)) AddHeat(RegionHere(), KillHeat, "cultist killed");
        };
        RoadEvents.Ended += OnRoad;
        StoryFlags.FlagSet += OnFlag;
        WorldState.Changed += (k, v) => { if (k.StartsWith("cult.site.") && v == "cleared" && SiteRegion.TryGetValue(k["cult.site.".Length..], out var r)) Hurt(r, 2, 0, "site cleared"); };
        RaidCycle.StateChanged += (s, st) =>
        {   // raided -> thriving is a raid driven off (RaidCycle.RaidNight defended)
            string was = _settleWas.GetValueOrDefault(s, "");
            _settleWas[s] = st;
            var set = RaidCycle.Settlements.FirstOrDefault(x => x.Id == s);
            if (st == "thriving" && was == "raided" && set != null) AddHeat(set.Region, 1f, "raid defended");
        };
        WorldTime.DawnPassed += (day, _, _) => Dawn(day);
    }

    // ------------------------------------------------------------------ the numbers
    public static int Strength(string region) => string.IsNullOrEmpty(region) ? 0 : WorldState.GetInt(Prefix + "str." + region, StartStrength);
    public static float Heat(string region) => string.IsNullOrEmpty(region) ? 0f : WorldState.GetInt(Prefix + "heat." + region) / 4f;
    public static bool Wrath(int? day = null) => (day ?? CityClock.Day) < WorldState.GetInt(Prefix + "wrath", -999);
    static int Cap => 4 + Math.Clamp(int.TryParse(QuestLog.Act, out int a) ? a : 1, 1, 5);

    static void SetStrength(string region, int v) => WorldState.Set(Prefix + "str." + region, Math.Clamp(v, 0, Cap));
    static void SetHeat(string region, float v) => WorldState.Set(Prefix + "heat." + region, Mathf.RoundToInt(Mathf.Clamp(v, 0f, 10f) * 4f));

    public static void AddHeat(string region, float by, string why)
    {
        if (string.IsNullOrEmpty(region)) return;
        SetHeat(region, Heat(region) + by);
        LastWhy = why;
    }

    /// <summary>The player hurt the Cult in a region: strength down, heat up.</summary>
    public static void Hurt(string region, int strength, float heat, string why)
    {
        if (string.IsNullOrEmpty(region)) return;
        SetStrength(region, Strength(region) - strength);
        if (heat > 0f) SetHeat(region, Heat(region) + heat);
        LastWhy = why;
        AiDecisionLog.Note("cult", $"{region}: {why} (strength {Strength(region)}, heat {Heat(region):0.#})");
    }

    /// <summary>The ecology's weight on a Cult row in this region (EcologySpawner.CultWeight).</summary>
    public static float Weight(string region)
    {
        if (string.IsNullOrEmpty(region)) return 1f;
        float w = 0.4f + Strength(region) / 6f + Heat(region) * 0.05f;
        if (Wrath()) w *= 2f;
        return Mathf.Clamp(w, 0.2f, 3f);
    }

    public static bool Hunting(string region) => Heat(region) >= HuntHeat / Mathf.Max(0.5f, PacingDirector.Fight.Pressure) || Wrath();

    // ------------------------------------------------------------------ deeds
    public static void OnElement(ElementEvent e)
    {
        if (e.Kind is not (ElementEventKind.Ignite or ElementEventKind.Cleanse) || !PropertyLaw.ByPlayer(e.Source)) return;
        var c = ElementWorld.Grid.At(e.At);
        if (c == null || c.Base != Surface.Sludge) return;
        _sludge += Math.Max(1, e.Cells);
        if (_sludge < SludgePerBlow) return;
        _sludge = 0;
        string region = RegionHere();
        Hurt(region, 1, 1f, e.Kind == ElementEventKind.Cleanse ? "sludge washed out" : "sludge burned");
        Remiris.Levels.RegionKit.Tell("sludge", "", fame: 1);
    }

    static void OnRoad(string id, string outcome)
    {
        var ev = RoadEvents.Get(id);
        if (ev == null || ev.Kind != "cult_patrol" || outcome is not ("won" or "helped")) return;
        string region = RegionHere();
        if (region.Length == 0 && ev.Regions.Length > 0) region = ev.Regions[0];
        if (id == "cult_prisoners")
        {
            Hurt(region, 2, 1f, "prisoners freed");
            WorldState.Set(Prefix + "pause." + region, CityClock.Day + FreedPauseDays);
            Remiris.Levels.RegionKit.Tell("hostages_freed", ev.Title, fame: 2, district: "");
        }
        else Hurt(region, 1, 1f, "patrol beaten");
    }

    static void OnFlag(string flag)
    {
        if (!flag.StartsWith("campaign.priest.dead.")) return;
        WorldState.Set(Prefix + "wrath", CityClock.Day + WrathDays + 1);
        foreach (var r in Regions()) SetHeat(r, Heat(r) + 3f);
        LastWhy = "priest slain";
        Remiris.Levels.RegionKit.Tell("priest_slain", "", fame: 2, district: "");
    }

    public static IEnumerable<string> Regions()
    {
        if (EcologySpawner.Regions.Count == 0) EcologySpawner.Load();
        return EcologySpawner.Regions.Keys.Where(r => r is not ("city" or "lucendra" or "old_castle"));
    }

    // ------------------------------------------------------------------ dawn
    public static void Dawn(int day)
    {
        var burnedIn = RaidCycle.Burned().Select(s => RaidCycle.Settlements.FirstOrDefault(x => x.Id == s)?.Region).Where(r => r != null).ToHashSet();
        foreach (var r in Regions())
        {
            SetHeat(r, Heat(r) - HeatCool);
            bool paused = day < WorldState.GetInt(Prefix + "pause." + r, -999);
            if (!paused && (burnedIn.Contains(r) || day % RecruitEvery == 0)) SetStrength(r, Strength(r) + 1);
            if (Hunting(r) && Bounties.Seed(r, "cult_watch", "the Cult is hunting you", day)) Hunts++;
        }
        // the raider parties answer the heat (or wait when too weak)
        foreach (var p in RaidCycle.Parties.Where(p => p.Kind == "cult" && !RaidCycle.Wiped(p.Id)))
        {
            string t = RaidCycle.TargetOf(p.Id);
            var s = RaidCycle.Settlements.FirstOrDefault(x => x.Id == t);
            if (s == null || RaidCycle.StateOf(t) != "thriving") continue;
            string key = "settle." + t + ".days";
            int left = WorldState.GetInt(key, 0);
            if (Heat(s.Region) >= RaidHeat && left > 1) WorldState.Set(key, left - 1);
            else if (Strength(s.Region) <= WeakStrength) WorldState.Set(key, left + 1);
        }
    }

    /// <summary>A Cult body the ecology just spawned: while the Cult hunts the player here, it comes looking.</summary>
    public static bool OnSpawn(EnemyAI e, string region, Vector3 playerAt)
    {
        if (e == null || e.Def?.Id != "cultist" || !Hunting(region) || playerAt.X > 9e5f) return false;
        e.HearCallout(playerAt);
        Hunts++;
        return true;
    }

    public static void Reset()
    {
        foreach (var r in Regions()) { StoryFlags.ClearPrefix(WorldState.ValuePrefix + Prefix + "str." + r + "="); StoryFlags.ClearPrefix(WorldState.ValuePrefix + Prefix + "heat." + r + "="); StoryFlags.ClearPrefix(WorldState.ValuePrefix + Prefix + "pause." + r + "="); }
        StoryFlags.ClearPrefix(WorldState.ValuePrefix + Prefix + "wrath=");
        _sludge = 0; Hunts = 0; LastWhy = "";
    }

    public static string Readout(string region) => $"cult {region}: strength {Strength(region)} heat {Heat(region):0.#}{(Wrath() ? " WRATH" : "")}{(Hunting(region) ? " hunting" : "")}";
}
