using Remiris.Systems;

namespace Remiris.World;

/// <summary>[DRAFT - Claude] world map thread 12/04. Glue for after BOTH the map patch (v9-quests 0006) and the weather patch
/// (v9-weather 0001) are folded: copy this file to scripts/Remiris/World/. It lets the map read the weather thread's climate:
/// the destination's weather when you arrive (blizzard refuses travel, storm and snow add an hour, data/world/map.json).</summary>
public static class MapWeatherGlue
{
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Init()
    {
        WorldMap.WeatherAt = (x, z, hoursAhead) =>
        {
            if (!Weather.Active) return "";
            float h = CityClock.Hour + hoursAhead;
            int day = CityClock.Day + (int)System.MathF.Floor(h / 24f);
            return Climate.At(Climate.ZoneOnMap(x, z), day, ((h % 24f) + 24f) % 24f).ToString();
        };
    }
}
