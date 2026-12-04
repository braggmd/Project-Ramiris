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
        // every outdoor zone has a dress with a tree (v2: the Canopy wears the Veil), and the two region looks do too
        var zones = System.Enum.GetValues<ClimateZone>().Where(z => z is not ClimateZone.Indoors).Select(z => z.ToString()).Concat(new[] { "Groves", "Farms", "Tomb" }).ToList();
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
        {   // weather 0003 variants each get their own look, every kind in the enum is covered
            var mist = WeatherLook.Targets("Mist", 1f, "NorthLakes");
            var fl = WeatherLook.Targets("Flurry", 1f, "Heartland"); var sn = WeatherLook.Targets("Snow", 1f, "Heartland");
            var hv = WeatherLook.Targets("HeavySnow", 1f, "Heartland"); var bz = WeatherLook.Targets("Blizzard", 1f, "Heartland");
            var sl = WeatherLook.Targets("Sleet", 1f, "Reach"); var gIce = WeatherLook.Targets("Gale", 1f, "IceRange"); var gReach = WeatherLook.Targets("Gale", 1f, "Reach");
            var unknown = System.Enum.GetNames<Remiris.World.WeatherKind>().Where(k => k != "Clear" && WeatherLook.Targets(k, 1f, "Heartland") == WeatherLook.Targets("Clear", 1f, "Heartland") && k is not ("Gale" or "Heat")).ToList();   // a gale and heat are clear-sky looks in the Heartland
            Check(mist.banks > 0f && mist.banks < fog.banks && fl.snow < sn.snow && hv.snow > sn.snow && hv.sheets < bz.sheets && sl.wet > 0.5f && sl.snow > 0f
                  && gIce.sheets > 0f && gReach.sheets == 0f && unknown.Count == 0,
                "region art the weather variants look their own way: mist thinner than fog, a flurry lighter than snow, heavy snow deep but still, sleet wet with slush, a gale lifting spindrift in the snow lands",
                $"mist={mist.banks:0.00}/{fog.banks:0.00} flurry={fl.snow:0.00} heavy={hv.snow:0.00}/{hv.sheets:0.00} sleet={sl.wet:0.00}/{sl.snow:0.00} gale={gIce.sheets:0.00}/{gReach.sheets:0.00} unknown=[{string.Join(",", unknown)}]", "regionart");
        }
        // v2 region looks: the Whispering Groves and the farms take their own dress; the Twin Mirrors keep the lake dress
        bool looks = ClimateDress.LookOf(-300f, -2600f) == "Groves" && ClimateDress.LookOf(1300f, 200f) == "Farms" && ClimateDress.LookOf(50f, -1500f) == "NorthLakes"
                     && ClimateDress.LookOf(2400f, 800f) == "Canopy" && ClimateDress.LookOf(-2550f, 0f) == "Crowns" && ClimateDress.LookOf(-1700f, -2100f) == "Tomb" && ClimateDress.Zones["Crowns"].Items.Any(i => i.Piece == "RG_crowns_wrong_lamp");
        Check(looks, "region art v2: the Groves, the farms, the Veil and the Crowns wear their own dress; the Twin Mirrors keep the lakes'",
            $"groves={ClimateDress.LookOf(-300f, -2600f)} farms={ClimateDress.LookOf(1300f, 200f)} mirrors={ClimateDress.LookOf(50f, -1500f)} veil={ClimateDress.LookOf(2400f, 800f)} crowns={ClimateDress.LookOf(-2550f, 0f)}", "regionart");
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
