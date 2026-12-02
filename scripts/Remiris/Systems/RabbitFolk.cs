using System;
using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// The Rabbit Folk's Heart-reading gate and home offers (systems thread 12/02, DRAFT; [Oriid Direct - 15:50 - 12/02/2026] via
/// the coordinator; property.json rabbitFolk; story Claude/story/Rabbit_Folk_access_v1_OPTION.md). The Rabbit Folk read the
/// private Heart (ws.heart.band) live on every visit; fame does not change it, though from Act 3 they hear it too (rf_fame).
///  * absolute_good / good: welcome; a burrow offered outright after rq_rf_8 (rf_home_good);
///  * neutral: allowed; a burrow earned after rq_rf_8 and one rf_earn task (rf_home_earned);
///  * evil: allowed through, watched; no home; an owned burrow locks (rf_home_lapsed) until the band climbs back;
///  * absolute_evil: refused (rf_read_absolute_evil): sneak, pay Nim the smuggler (300, 200 with haggle) or force the way.
/// Back ways bring a reckoning on the way out of the Draw labyrinth: a heard sneak turns the Warren hostile at the gate,
/// the smuggler's way ends in a fight or a hearing, forcing it keeps the Warren hostile for good (rf.blood).
/// Any way in reveals the hidden labyrinth (labyrinth.rabbit_way).
/// </summary>
public static class RabbitFolk
{
    public const string Burrow = "rabbit_folk_burrow", BurrowPlace = "deep_warren_village";
    public static int SmugglerPrice = 300, SmugglerHaggled = 200, HearsFameFromAct = 3;
    public enum Pass { Welcome, Allowed, Watched, Refused, Hostile }

    public static string Band => HeartBands.Band;

    /// <summary>The gate's read right now.</summary>
    public static Pass Read()
    {
        if (WorldState.Get("rf.warren") == "hostile" || StoryFlags.Has("rf.blood")) return Pass.Hostile;
        return Band switch { "absolute_good" or "good" => Pass.Welcome, "neutral" => Pass.Allowed, "evil" => Pass.Watched, _ => Pass.Refused };
    }

    /// <summary>The talks to play at the Warrenkin gate on this visit, in order (entry and fame once each).</summary>
    public static List<string> GateTalks(int act)
    {
        var talks = new List<string>();
        if (!StoryFlags.Has("scene.rf_read_entry")) talks.Add("rf_read_entry");
        if (act >= HearsFameFromAct && !StoryFlags.Has("scene.rf_fame")) talks.Add("rf_fame");
        if (Read() == Pass.Hostile) { talks.Add("rf_reckoning"); return talks; }
        talks.Add("rf_read_" + Band);
        if (Read() != Pass.Refused) talks.Add("a3_warrenkin");
        return talks;
    }

    /// <summary>Walk in by the front: true unless refused or hostile. Reveals the hidden labyrinth.</summary>
    public static bool Enter()
    {
        var p = Read();
        if (p is Pass.Refused or Pass.Hostile) return false;
        StoryFlags.Set(Labyrinths.Prefix + "rabbit_way");
        return true;
    }

    // ------------------------------------------------------------------ back ways (absolute evil, or anyone who prefers them)

    public static int SmugglerCost => StoryFlags.Has("skill.haggle") ? SmugglerHaggled : SmugglerPrice;

    public static bool PaySmuggler()
    {
        if (Read() == Pass.Hostile || !Purse.Pay(SmugglerCost, "Nim the smuggler")) return false;
        WorldState.Set("rf.route", "smuggler");
        StoryFlags.Set(Labyrinths.Prefix + "rabbit_way");
        return true;
    }

    /// <summary>Sneak in. <paramref name="heard"/>: someone in the Warren noticed (rf_sneak_heard).</summary>
    public static void Sneak(bool heard)
    {
        WorldState.Set("rf.route", "sneak");
        if (heard) StoryFlags.Set("rf.sneak.seen");
        StoryFlags.Set(Labyrinths.Prefix + "rabbit_way");
    }

    public static void Force()
    {
        WorldState.Set("rf.route", "force");
        StoryFlags.Set("rf.blood");
        WorldState.Set("rf.warren", "hostile");
        StoryFlags.Set(Labyrinths.Prefix + "rabbit_way");
    }

    /// <summary>Leaving the Draw labyrinth: what waits at the gate. "" = nothing (front door, or a sneak never heard).</summary>
    public static string Reckoning()
    {
        string route = WorldState.Get("rf.route");
        if (route == "force") return "fight: the Warren stays hostile";
        if (route == "smuggler") return "rf_reckoning: a fight or a hearing";
        if (route == "sneak" && StoryFlags.Has("rf.sneak.seen")) { WorldState.Set("rf.warren", "hostile"); return "fight: the Warren turns hostile at the gate"; }
        return "";
    }

    /// <summary>The hearing went well (rf_reckoning answered and the price paid): the Warren lets it go.</summary>
    public static void Settled() { WorldState.Set("rf.route", ""); if (!StoryFlags.Has("rf.blood")) WorldState.Set("rf.warren", ""); }

    // ------------------------------------------------------------------ the burrow

    /// <summary>Why no burrow is offered now, or "".</summary>
    public static string HomeBlock()
    {
        if (Property.Owns(Burrow, BurrowPlace)) return "already yours";
        if (Read() is Pass.Hostile) return "the Warren is hostile";
        if (!StoryFlags.Has("quest.rq_rf_8.done")) return "the Warren's road is not walked (rq_rf_8)";
        return Band switch
        {
            "absolute_good" or "good" => "",
            "neutral" => StoryFlags.Has("quest.rf_earn.done") ? "" : "earn a door first (q_rf_earn)",
            _ => "the Warren will not give a door to this heart",
        };
    }

    /// <summary>The offer talk when a burrow can be offered now (rf_home_good or rf_home_earned), else "". Marks it offered.</summary>
    public static string Offer()
    {
        if (HomeBlock().Length > 0) return "";
        StoryFlags.Set("home." + Burrow + ".offered");
        return Band == "neutral" ? "rf_home_earned" : "rf_home_good";
    }

    public static bool TakeBurrow()
    {
        if (!StoryFlags.Has("home." + Burrow + ".offered") || HomeBlock().Length > 0) return false;
        Property.Grant(Burrow, BurrowPlace);
        StoryFlags.Set("home." + Burrow + ".owned");
        return true;
    }

    /// <summary>An owned burrow is shut while the Heart reads evil; it opens again when the band climbs back (read live).</summary>
    public static bool BurrowLocked => Property.Owns(Burrow, BurrowPlace) && Band is "evil" or "absolute_evil";
    public static string ArriveAtBurrow() => BurrowLocked ? "rf_home_lapsed" : "";

    // ------------------------------------------------------------------ self-test

    public static List<string> Validate()
    {
        var errs = new List<string>();
        foreach (var b in HeartBands.Bands)
            if (!Godot.FileAccess.FileExists("res://data/dialogue/rf_read_" + b + ".json")) errs.Add("rabbit folk: no read talk for " + b);
        foreach (var t in new[] { "rf_read_entry", "rf_fame", "rf_home_good", "rf_home_earned", "rf_home_lapsed", "rf_reckoning", "a3_warrenkin" })
            if (!Godot.FileAccess.FileExists("res://data/dialogue/" + t + ".json")) errs.Add("rabbit folk: talk " + t + " is missing");
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.ClearPrefix("rf."); StoryFlags.ClearPrefix(WorldState.ValuePrefix + "rf."); StoryFlags.ClearPrefix("home.");
            StoryFlags.ClearPrefix(Labyrinths.Prefix + "rabbit_way"); StoryFlags.ClearPrefix("quest.rq_rf_8"); StoryFlags.ClearPrefix("quest.rf_earn");
            StoryFlags.ClearPrefix("scene.rf_"); StoryFlags.ClearPrefix("skill.haggle"); StoryFlags.ClearPrefix(WorldState.ValuePrefix + Purse.MoneyKey + "=");
            HeartBands.Hook();
            void SetBand(string b) => WorldState.Set(HeartBands.BandKey, b);
            SetBand("good");
            var t = GateTalks(3);
            if (t.Count != 4 || t[0] != "rf_read_entry" || t[1] != "rf_fame" || t[2] != "rf_read_good" || t[3] != "a3_warrenkin") errs.Add("rabbit folk self-test: gate talks for a good heart: " + string.Join(",", t));
            if (GateTalks(2).Contains("rf_fame")) errs.Add("rabbit folk self-test: fame heard before Act 3");
            if (!Enter() || !StoryFlags.Has(Labyrinths.Prefix + "rabbit_way")) errs.Add("rabbit folk self-test: a good heart could not walk in");
            if (Offer() != "") errs.Add("rabbit folk self-test: a burrow offered before rq_rf_8");
            StoryFlags.Set("quest.rq_rf_8.done");
            if (Offer() != "rf_home_good") errs.Add("rabbit folk self-test: a good heart was not offered the burrow");
            SetBand("neutral");
            if (Offer() != "" || HomeBlock() != "earn a door first (q_rf_earn)") errs.Add("rabbit folk self-test: neutral got a burrow without earning it");
            StoryFlags.Set("quest.rf_earn.done");
            if (Offer() != "rf_home_earned" || !TakeBurrow() || !Property.Owns(Burrow, BurrowPlace)) errs.Add("rabbit folk self-test: an earned burrow could not be taken");
            SetBand("evil");
            if (Read() != Pass.Watched || ArriveAtBurrow() != "rf_home_lapsed") errs.Add("rabbit folk self-test: an evil heart did not lock the burrow");
            SetBand("good");
            if (BurrowLocked) errs.Add("rabbit folk self-test: the burrow did not reopen when the heart climbed back");
            SetBand("absolute_evil");
            if (Read() != Pass.Refused || Enter() || GateTalks(3).Contains("a3_warrenkin")) errs.Add("rabbit folk self-test: an absolute evil heart was let in");
            Purse.Earn(250, "test");
            if (PaySmuggler()) errs.Add("rabbit folk self-test: the smuggler took 250 without haggling");
            StoryFlags.Set("skill.haggle");
            if (!PaySmuggler() || Purse.Marks != 50 || !Reckoning().StartsWith("rf_reckoning")) errs.Add("rabbit folk self-test: the haggled smuggler's way and its reckoning failed");
            Settled();
            Sneak(false);
            if (Reckoning() != "") errs.Add("rabbit folk self-test: a clean sneak cost something");
            Sneak(true);
            if (!Reckoning().Contains("hostile") || Read() != Pass.Hostile) errs.Add("rabbit folk self-test: a heard sneak did not turn the Warren");
            Settled();
            if (Read() == Pass.Hostile) errs.Add("rabbit folk self-test: a settled hearing left the Warren hostile");
            Force();
            Settled();
            if (Read() != Pass.Hostile || !GateTalks(3).Contains("rf_reckoning")) errs.Add("rabbit folk self-test: forcing the way did not keep the Warren hostile");
        }
        finally { StoryFlags.Load(saved); }
        return errs;
    }
}
