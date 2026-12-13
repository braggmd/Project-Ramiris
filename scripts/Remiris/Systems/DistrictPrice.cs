using System.Collections.Generic;
using System.Linq;
using Remiris.Core;
using Remiris.Story;

namespace Remiris.Systems;

/// <summary>
/// Act 4 Overtime loss (systems thread 12/02). Oriid's ruling [Oriid via card - 17:20 - 12/02/2026]: losing the
/// Overtime race means a district pays. The Cult cargo gets through and the district at the end of the race route goes
/// dark. Overtime comes after the District Price (story thread), so the district goes dark for the Seal Break and the
/// Epilogue and counts as lost in the District Price tally. The talk a4_overtime_lost sets ws.overtime_lost; call
/// <see cref="Begin"/> when that talk ends (safe to call again). District states follow QuestCheck: open, tense, locked_down, lost.
/// A dark district can be won back (<see cref="Retake"/>, 12/13 no-fail rule).
/// Which district ends the route is [DRAFT - systems]: the race leaves by the main gate, so the gate's district.
/// </summary>
public static class DistrictPrice
{
    public const string OvertimeLostKey = "overtime_lost", AppliedKey = "district_price.overtime_applied";
    /// <summary>[DRAFT] The district at the end of the Overtime route. Data can change it before Begin runs.</summary>
    public static string OvertimeEndDistrict = "outskirts";

    public static string StateKey(string district) => $"district.{district}.state";

    /// <summary>Applies the Overtime loss once: the route-end district is lost. Returns it, or null.</summary>
    public static string Begin()
    {
        if (WorldState.GetInt(AppliedKey) > 0) return null;
        var v = WorldState.Get(OvertimeLostKey);
        bool lost = v != "" && v != "0" && v != "false";
        if (!lost) return null;
        WorldState.Set(StateKey(OvertimeEndDistrict), "lost");
        WorldState.Set(AppliedKey, 1);
        return OvertimeEndDistrict;
    }

    /// <summary>12/13 no-fail rule (Oriid card 12/13): a district that went dark can be won back. Set by the retake talk
    /// (qd_sq_lumen_retake_work, Chapter 5) or by finishing a stage of a city work in that district. Returns the district
    /// won back, or null when none was dark.</summary>
    public const string RetakenFlag = "district.retaken";
    public static string Retake(string district = null)
    {
        district ??= WorldState.Get("overtime_district") is { Length: > 0 } d ? d : OvertimeEndDistrict;
        if (WorldState.Get(StateKey(district)) != "lost") return null;
        WorldState.Set(StateKey(district), "tense");   // back, but shaken: lamps relit, shutters still half down
        StoryFlags.Set(RetakenFlag);
        return district;
    }

    /// <summary>Hooks the works: a finished stage of a work in a dark district wins it back.</summary>
    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        CityWorks.Finished += (work, _) =>
        {
            var w = CityWorks.Works.FirstOrDefault(x => x.Id == work);
            if (w != null) Retake(w.District);
        };
    }
    static bool _installed;

    public static List<string> Validate()
    {
        var errs = new List<string>();
        var saved = StoryFlags.All.ToList();
        try
        {
            StoryFlags.Clear();
            if (Begin() != null) errs.Add("district price self-test: a district went dark without the Overtime loss");
            WorldState.Set(OvertimeLostKey, 1);
            if (Begin() != OvertimeEndDistrict || WorldState.Get(StateKey(OvertimeEndDistrict)) != "lost") errs.Add("district price self-test: the Overtime loss did not darken the route-end district");
            WorldState.Set(StateKey(OvertimeEndDistrict), "tense");
            if (Begin() != null) errs.Add("district price self-test: the Overtime loss applied twice");
            WorldState.Set(StateKey(OvertimeEndDistrict), "lost"); WorldState.Set("overtime_district", "");
            if (Retake() != OvertimeEndDistrict || WorldState.Get(StateKey(OvertimeEndDistrict)) != "tense" || !StoryFlags.Has(RetakenFlag) || Retake() != null)
                errs.Add("district price self-test: a dark district could not be won back once (12/13 no-fail rule)");
            WorldState.Set(StateKey(OvertimeEndDistrict), ""); WorldState.Set(OvertimeLostKey, 0); WorldState.Set(AppliedKey, 0);
        }
        finally { StoryFlags.Load(saved); }
        return errs;
    }
}
