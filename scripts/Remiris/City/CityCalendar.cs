using System.Linq;
using Remiris.Story;
using Remiris.World;

namespace Remiris.City;

/// <summary>v9.0 M4 city life (OPTION): the week and the festivals, read off the game thread's CityClock.
/// Day 1 is the first weekday in calendar.json (pyreday). Story festivals (the Lamp Festival, the Ledger Fair,
/// Founding Night...) start when the story calls Start(id) in an act the festival allows; they run for their "days"
/// and then end on their own. Calendar festivals with "every" (the outskirts market on every 7th tideday) and the
/// Long Vigil (Act 4, while any district is dark) come on by themselves.</summary>
public static class CityCalendar
{
    const string FestKey = "city.festival", UntilKey = "city.festival.until";

    public static CityData.Weekday Today
    {
        get { CityData.Ensure(); var w = CityData.Cal.Week; return w.Count == 0 ? new CityData.Weekday() : w[(CityClock.Day - 1) % w.Count]; }
    }
    public static int Week => (CityClock.Day - 1) / 7 + 1;

    /// <summary>Starts a story festival today. False when the id is unknown or the act is wrong.</summary>
    public static bool Start(string id, int act)
    {
        CityData.Ensure();
        var f = CityData.Cal.Festivals.FirstOrDefault(x => x.Id == id);
        if (f == null || (f.Acts.Count > 0 && !f.Acts.Contains(act))) return false;
        WorldState.Set(FestKey, id);
        WorldState.Set(UntilKey, CityClock.Day + System.Math.Max(1, f.Days) - 1);
        return true;
    }

    public static void Stop() => WorldState.Set(FestKey, "");

    /// <summary>The festival on in this district today, or null.</summary>
    public static CityData.Festival Festival(string district, int act)
    {
        CityData.Ensure();
        string id = WorldState.Get(FestKey);
        if (id != "" && CityClock.Day > WorldState.GetInt(UntilKey)) { Stop(); id = ""; }
        foreach (var f in CityData.Cal.Festivals)
        {
            bool on = f.Id == id
                || (f.Every != "" && EveryHits(f.Every) && (f.Acts.Count == 0 || f.Acts.Contains(act)))
                || (f.WhileDarkDistricts && act == 4 && AnyDark());
            if (!on) continue;
            if (f.In(district) || (f.Where.Contains("shelters") && district == "shelter")) return f;
        }
        return null;
    }

    /// <summary>"7th_tideday": every seventh tideday (once in seven weeks).</summary>
    public static bool EveryHits(string every)
    {
        var bits = every.Split('_', 2);
        if (bits.Length != 2 || Today.Id != bits[1]) return false;
        string n = new(bits[0].TakeWhile(char.IsDigit).ToArray());
        return int.TryParse(n, out int k) && k > 0 && Week % k == 0;
    }

    /// <summary>Act 4: a district is dark when its state is locked_down or lost (world value "district.&lt;id&gt;.state").</summary>
    public static bool AnyDark() => CityData.Districts.Keys.Any(d => DistrictState(d) >= 2);

    /// <summary>0 normal, 1 tense, 2 locked_down, 3 lost (the Act 4 district states).</summary>
    public static int DistrictState(string district) => WorldState.Get("district." + district + ".state") switch
    {
        "tense" => 1,
        "locked_down" => 2,
        "lost" => 3,
        _ => 0,
    };

    public static float CrowdMult(string district, int act) => Festival(district, act) != null ? CityData.Cal.FestivalCrowdMult : 1f;
    public static float GuardsMult => Today.GuardsMult;
    /// <summary>For the law thread's heat: bell day drills make the Guard quicker to notice.</summary>
    public static float HeatMult => Today.HeatMult;
    public static string Label(string district, int act)
    {
        var f = Festival(district, act);
        return $"{Today.Id} (week {Week}){(f != null ? ", " + f.Id.Replace('_', ' ') : "")}";
    }
}
