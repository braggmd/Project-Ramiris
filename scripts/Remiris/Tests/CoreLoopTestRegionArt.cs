using System.Linq;
using Godot;
using Remiris.Art;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 art thread [DRAFT]: climate-zone dress and the ground look of the weather (Art/ClimateDress.cs,
/// Art/WeatherLook.cs). Tag "regionart".</summary>
public partial class CoreLoopTest
{
    void RegionArtTests()
    {
        // every outdoor zone but the Canopy (kept for the Veil art) has a dress with a tree
        var zones = System.Enum.GetValues<ClimateZone>().Where(z => z is not (ClimateZone.Canopy or ClimateZone.Indoors)).Select(z => z.ToString()).ToList();
        var missing = zones.Where(z => !ClimateDress.Zones.TryGetValue(z, out var l) || !l.Items.Any(i => i.Tree)).ToList();
        Check(missing.Count == 0, "region art every outdoor zone has a dress with a tree", $"missing=[{string.Join(",", missing)}]", "regionart");
        // the dress reads the weather thread's zones
        bool same = new[] { (-1500f, 0f), (3500f, 2000f), (0f, -2000f), (0f, 2000f), (2000f, -1000f), (0f, 0f) }
            .All(p => ClimateDress.ZoneOf(p.Item1, p.Item2) == Climate.ZoneOnMap(p.Item1, p.Item2).ToString());
        Check(same, "region art the dress uses the weather thread's zone borders", $"ice={ClimateDress.ZoneOf(-1500f, 0f)} coast={ClimateDress.ZoneOf(0f, 2000f)}", "regionart");
        // ground weather: rain wets, a blizzard settles full snow and hides the view, the ice range keeps some snow when clear, heat is dry
        var rain = WeatherLook.Targets("Rain", 1f, "Heartland");
        var bliz = WeatherLook.Targets("Blizzard", 1f, "IceRange");
        var iceClear = WeatherLook.Targets("Clear", 0f, "IceRange");
        var heat = WeatherLook.Targets("Heat", 1f, "Reach");
        var fog = WeatherLook.Targets("Fog", 1f, "NorthLakes");
        Check(rain.wet > 0.5f && rain.snow == 0f && bliz.snow >= 1f && bliz.sheets > 0.5f && iceClear.snow > 0.3f && heat.wet == 0f && heat.snow == 0f && fog.banks >= 1f,
            "region art weather wets, snows and fogs the ground by kind and zone",
            $"rain wet {rain.wet:0.00} blizzard snow {bliz.snow:0.00} sheets {bliz.sheets:0.00} ice clear snow {iceClear.snow:0.00} heat {heat.wet}/{heat.snow} fog banks {fog.banks}", "regionart");
        // Frostshatter dresses its peaks: some items stand on the hill slopes
        Check(ClimateDress.Zones["Frostshatter"].Items.Count(i => i.OnHills) >= 2, "region art Frostshatter's peaks carry shard spires and slabs",
            $"on-hill items={ClimateDress.Zones["Frostshatter"].Items.Count(i => i.OnHills)}", "regionart");
        // the region pieces are in the art set when the proxy art is on
        if (ProxyArt.On)
        {
            var pieces = ClimateDress.Zones.Values.SelectMany(l => l.Items).Select(i => i.Piece).Distinct().ToList();
            var noMesh = pieces.Where(p => ClimateDress.MeshOf(p) == null).ToList();
            Check(noMesh.Count == 0, "region art every dress piece loads as one mesh", $"pieces={pieces.Count} missing=[{string.Join(",", noMesh.Take(5))}]", "regionart");
        }
    }
}
