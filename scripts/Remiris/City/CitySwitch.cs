using System.Linq;
using Godot;

namespace Remiris.City;

/// <summary>Plan phase 2, job 12 (12/10): the city switched on. The living city is the default now: crowds and street
/// life in the district the player stands in (CityLife), the street moments of the pacing director (StreetDirector),
/// shop doors that open the merchant and the Smith, and the Warrenrow rooftop run in the open world. `--no-city` turns
/// it all off (the build as it was). The test harness keeps it quiet (Quiet) so older checks keep their scenes; the
/// city's own checks switch it on.</summary>
public static class CitySwitch
{
    /// <summary>Tests: the old quiet city unless a check turns it on.</summary>
    public static bool Quiet;
    public static bool On => !Quiet && !OS.GetCmdlineUserArgs().Contains("--no-city");
}
