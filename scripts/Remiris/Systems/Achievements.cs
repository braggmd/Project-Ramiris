using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;

namespace Remiris.Systems;

/// <summary>
/// Achievement event hooks (systems thread 12/02; story thread's Achievements v1, vault Claude/release/
/// Achievements_v1_OPTION.md). Most achievements unlock on story flags already. This bus turns the events that are not
/// flags yet into flags, so the store layer (Steam, later) only ever watches flags:
///   region discovery        region.&lt;id&gt;.discovered, and achievement.regions.all once every region is found
///   edge band left alive    edge.storm.survived
///   ward break (answered)   achievement.ward_answered (first time a ward breaks to the power that answers it)
///   finisher                achievement.finisher
///   tavern game won         achievement.tavern_win (tables shelved; no achievement reads it since 12/16)
///   rooftop run under par   achievement.rooftop_par (ci_cards, 12/16)
///   co-op partner revive    achievement.coop_revive
///   second seat joins       achievement.coop_join
///   labyrinth/Keeper, two seats   achievement.coop_labyrinth / achievement.coop_keeper
///   tether pull             achievement.coop_tether
/// Game files call one line each (EnemyWard.Break, the co-op revive end, region entry). Nothing here talks to a store.
/// </summary>
public static class Achievements
{
    public const string Prefix = "achievement.";
    /// <summary>The marked map's regions (ecology.json / Regions v1), all needed for "Every Road Walked".</summary>
    public static readonly string[] Regions = { "east_farms", "verdant_crowns", "ice_range", "whispering_groves", "twin_mirrors", "endless_reach", "verdant_veil", "azure_expanse", "frostshatter_peaks", "rotting_edge", "kings_tomb" };

    /// <summary>(event, detail) for every note, first time or not. The HUD toast and the store layer listen here.</summary>
    public static event Action<string, string> Noted;
    public static readonly List<string> Log = new();
    static bool _inEdge;

    static bool First(string flag) { if (StoryFlags.Has(flag)) return false; StoryFlags.Set(flag); return true; }

    /// <summary>Generic note: sets achievement.&lt;evt&gt; the first time and raises <see cref="Noted"/>.</summary>
    public static bool Note(string evt, string detail = "")
    {
        Log.Add(evt + (detail.Length > 0 ? ":" + detail : ""));
        if (Log.Count > 200) Log.RemoveAt(0);
        bool first = First(Prefix + evt);
        Noted?.Invoke(evt, detail);
        return first;
    }

    /// <summary>The player entered a region (world code, one line where the region changes).</summary>
    public static void RegionEntered(string region)
    {
        if (string.IsNullOrEmpty(region)) return;
        if (First("region." + region + ".discovered")) Note("region_found", region);
        if (Regions.All(r => StoryFlags.Has("region." + r + ".discovered"))) Note("regions.all");
    }

    /// <summary>The edge storm band: entered, then left. Left alive counts once.</summary>
    public static void EdgeBand(bool inside, bool alive = true)
    {
        if (inside) { _inEdge = true; return; }
        if (_inEdge && alive) { if (First("edge.storm.survived")) Note("edge_survived"); }
        _inEdge = false;
    }

    /// <summary>A ward broke (EnemyWard.Break). Counts when the breaking power answers the ward, or a clean parry.</summary>
    public static void WardBroken(string by, bool answered) { if (answered) Note("ward_answered", by ?? ""); else Note("ward_broken", by ?? ""); }

    public static void Finisher(string kind = "") => Note("finisher", kind);
    public static void TavernWin(string game) => Note("tavern_win", game);
    public static void RooftopPar(string run) => Note("rooftop_par", run);
    public static void CoopRevive() => Note("coop_revive");
    public static void CoopJoin() => Note("coop_join");
    public static void CoopTether() => Note("coop_tether");
    /// <summary>A labyrinth cleared or a Keeper beaten: counts for co-op when two seats were active.</summary>
    public static void Cleared(string kind, string id, int seats) { if (seats >= 2) Note(kind == "keeper" ? "coop_keeper" : "coop_labyrinth", id); }

    public static List<string> Validate()
    {
        var errs = new List<string>();
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.ClearPrefix(Prefix); StoryFlags.ClearPrefix("region."); StoryFlags.Clear("edge.storm.survived");
            int fired = 0; void On(string e, string d) => fired++;
            Noted += On;
            WardBroken("Volt", false);
            if (StoryFlags.Has(Prefix + "ward_answered")) errs.Add("achievements self-test: an unanswered break counted");
            WardBroken("Volt", true);
            if (!StoryFlags.Has(Prefix + "ward_answered")) errs.Add("achievements self-test: an answered ward break did not count");
            foreach (var r in Regions.Take(Regions.Length - 1)) RegionEntered(r);
            if (StoryFlags.Has(Prefix + "regions.all")) errs.Add("achievements self-test: all regions counted early");
            RegionEntered(Regions[^1]); RegionEntered(Regions[0]);
            if (!StoryFlags.Has(Prefix + "regions.all") || !StoryFlags.Has("region.kings_tomb.discovered")) errs.Add("achievements self-test: visiting every region did not count");
            EdgeBand(true); EdgeBand(false, alive: false);
            if (StoryFlags.Has("edge.storm.survived")) errs.Add("achievements self-test: dying in the storm counted as surviving it");
            EdgeBand(true); EdgeBand(false);
            if (!StoryFlags.Has("edge.storm.survived")) errs.Add("achievements self-test: leaving the storm alive did not count");
            CoopRevive(); Cleared("keeper", "keeper_linesman", 1);
            if (!StoryFlags.Has(Prefix + "coop_revive") || StoryFlags.Has(Prefix + "coop_keeper")) errs.Add("achievements self-test: co-op events wrong");
            Cleared("keeper", "keeper_linesman", 2);
            if (!StoryFlags.Has(Prefix + "coop_keeper")) errs.Add("achievements self-test: a two-seat Keeper did not count");
            Noted -= On;
            if (fired < 8) errs.Add($"achievements self-test: only {fired} notes raised");
        }
        finally { StoryFlags.Load(saved); _inEdge = false; Log.Clear(); }
        return errs;
    }
}
