using System;
using Godot;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>v9 weather (12/04): the climate zones of the world map. North is -z, east is +x, metres in the open
/// world's own frame (world_blockout.json), Lucendra at the middle. Indoors = labyrinths, interiors and any scene that
/// has not said where it is on the map.</summary>
public enum ClimateZone { Heartland, IceRange, Crowns, NorthLakes, Reach, Canopy, AzureCoast, Frostshatter, Indoors }

/// <summary>v9 weather (12/04): the slow climate cycle. Runs of a few days lean wet or dry (no seasons, no snow in
/// the city): a wet spell brings more rain and fog everywhere, a dry spell clears skies and dries fuel.</summary>
public enum Spell { Normal, Wet, Dry }

/// <summary>Everything the world, the AI director and the living world read about the sky at one place and time.
/// SightMult already includes night (moonlight) outdoors; NoiseMask is the share of footstep noise that rain and wind
/// hide; Shelter says people and lesser beasts should get under cover (Wardens and Cult foes ignore it).</summary>
public readonly record struct WeatherState(
    WeatherKind Kind, ClimateZone Zone, float Intensity, DayPart Part, float Hour, int Day,
    bool Wet, bool Cold, bool Hot, bool Lightning, float SightMult, float NoiseMask, bool Shelter)
{
    public bool IsNight => Part == DayPart.Night;
    /// <summary>The slow cycle this day sits in (wet, dry or normal).</summary>
    public Spell Spell => Climate.SpellAt(Day);
    public bool Indoors => Zone == ClimateZone.Indoors;
    public static WeatherState Inside(DayPart part, float hour, int day) =>
        new(WeatherKind.Clear, ClimateZone.Indoors, 0f, part, hour, day, false, false, false, false, 1f, 0f, false);
}

/// <summary>Pure climate maths: which zone a point is in, what weather a zone has at an hour (the same every time, so
/// saves and forecasts agree), how strongly it is falling, and what that does to sight, sound and bodies. Weather moves
/// across the map as fronts from the west: the Crowns and the ice range see a front a few hours before Lucendra, the
/// Reach and the canopy after it. The Heartland keeps the v9 city table exactly. All numbers PROTOTYPE [GUESS].</summary>
public static class Climate
{
    // ------------------------------------------------------------------ zones
    /// <summary>The open world sets this to its level node so a world position can be put on the map; null = no map
    /// (the city campaign scene, tests): everywhere is the Heartland.</summary>
    public static Node3D MapNode;

    public static Vector2? ToMap(Vector3 world)
    {
        if (MapNode == null || !GodotObject.IsInstanceValid(MapNode) || !MapNode.IsInsideTree()) return null;
        var l = MapNode.ToLocal(world);
        return new Vector2(l.X, l.Z);
    }

    public static ClimateZone ZoneAt(Vector3 world) => ToMap(world) is Vector2 m ? ZoneOnMap(m.X, m.Y) : ClimateZone.Heartland;

    /// <summary>The zone at a map point (x east, z south). Borders follow the map v3 drawing: the snowy range runs north to
    /// south at x -1150..-2050, the Crowns lie past it, the north lakes and groves above z -1150, the Endless Reach east
    /// and north-east, the Veil and Elder Canopy south-east, the coast below z 1800, the Frostshatter Peaks far south-east.</summary>
    public static ClimateZone ZoneOnMap(float x, float z)
    {
        if (x > 3000f && z > 1700f) return ClimateZone.Frostshatter;
        if (x < -2050f) return ClimateZone.Crowns;
        if (x <= -1150f) return ClimateZone.IceRange;
        if (z > 1800f) return ClimateZone.AzureCoast;
        if (x >= 1300f) return z < 400f ? ClimateZone.Reach : ClimateZone.Canopy;
        if (z < -1150f) return ClimateZone.NorthLakes;
        return ClimateZone.Heartland;
    }

    public static string ZoneName(ClimateZone z) => z switch
    {
        ClimateZone.IceRange => "the ice range",
        ClimateZone.Crowns => "the Crowns",
        ClimateZone.NorthLakes => "the north lakes",
        ClimateZone.Reach => "the Reach",
        ClimateZone.Canopy => "the canopy",
        ClimateZone.AzureCoast => "the Azure coast",
        ClimateZone.Frostshatter => "the Frostshatter Peaks",
        ClimateZone.Indoors => "indoors",
        _ => "Lucendra",
    };

    /// <summary>Hours ahead of (+) or behind (-) Lucendra that a front reaches the zone.</summary>
    public static float FrontLead(ClimateZone z) => z switch
    {
        ClimateZone.Crowns => 4f,
        ClimateZone.IceRange => 2f,
        ClimateZone.NorthLakes => 1f,
        ClimateZone.AzureCoast => -1f,
        ClimateZone.Reach => -2f,
        ClimateZone.Canopy => -2f,
        ClimateZone.Frostshatter => -4f,
        _ => 0f,
    };

    // ------------------------------------------------------------------ weather at an hour
    /// <summary>0..99, the same for a day and block every time. Block 0 of day 1 starts at midnight; hours past 24 roll
    /// over into the next day, so a front that is ahead in the west is the city's next block.</summary>
    public static uint Roll(int day, float hour)
    {
        float abs = (day - 1) * 24f + hour;
        int perDay = Mathf.Max(1, Mathf.RoundToInt(24f / Constants.WeatherBlockHours));
        int blockAbs = Mathf.FloorToInt(abs / Constants.WeatherBlockHours);
        int d = Mathf.FloorToInt((float)blockAbs / perDay) + 1, block = blockAbs - (d - 1) * perDay;
        uint h = (uint)(d * 7919 + block * 104729 + 12345);   // the v9 city hash, unchanged
        h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        return h % 100;
    }

    // ------------------------------------------------------------------ the slow cycle
    /// <summary>Wet and dry spells on (DRAFT; off = the plain v9 tables).</summary>
    public static bool SpellsOn = true;

    /// <summary>The spell a day sits in: days come in runs of <see cref="Constants.SpellDays"/>, about 3 in 10 runs wet,
    /// 1 in 4 dry, the rest normal; the same every time. Day 1's run is always normal (the story's opening days).</summary>
    public static Spell SpellAt(int day)
    {
        if (!SpellsOn) return Spell.Normal;
        int run = Mathf.Max(0, day - 1) / Mathf.Max(1, Constants.SpellDays);
        if (run == 0) return Spell.Normal;
        uint h = (uint)(run * 2654435761u + 99991u);
        h ^= h >> 15; h *= 0x2c1b3c6d; h ^= h >> 12;
        uint r = h % 100;
        return r < 30 ? Spell.Wet : r < 55 ? Spell.Dry : Spell.Normal;
    }

    /// <summary>The roll after the spell leans it: wet spells push toward the wet end of every table, dry toward clear.</summary>
    public static uint SpellRoll(uint r, int day) => SpellAt(day) switch
    {
        Spell.Wet => (uint)Mathf.Min(99, (int)r + Constants.SpellWetShift),
        Spell.Dry => (uint)Mathf.Max(0, (int)r - Constants.SpellDryShift),
        _ => r,
    };

    /// <summary>12/30: the campaign's first city day is clear over the city's own land (the table had a storm on the first
    /// morning and fog over the dusk the player walks out of Pyre into). World/CitySky.cs sets it while it runs.</summary>
    public static bool FirstDayClear;

    public static WeatherKind At(ClimateZone zone, int day, float hour)
    {
        if (zone == ClimateZone.Indoors) return WeatherKind.Clear;
        if (FirstDayClear && day <= 1 && zone == ClimateZone.Heartland) return WeatherKind.Clear;
        float h = hour + FrontLead(zone);
        uint r = SpellRoll(Roll(day, h), day);
        bool midday = hour >= 10f && hour < 17f, night = hour < 5f || hour >= 21f, dawn = hour >= 5f && hour < 8f, dusk = hour >= 18f && hour < 21f;
        // each table runs dry to wet, so one front is wet everywhere it passes
        var k = zone switch
        {
            // Oriid 12/04: snow comes in variants (flurry, snow, heavy snow, blizzard; sleet where rain meets the cold), mist
            // is a thin low haze apart from fog (dawn and dusk by water and under trees, sea mist), and wind blows as gales
            ClimateZone.IceRange => r < 34 ? WeatherKind.Clear : r < 40 ? WeatherKind.Gale : r < 55 ? WeatherKind.Fog : r < 62 ? WeatherKind.Flurry : r < 76 ? WeatherKind.Snow : r < 88 ? WeatherKind.HeavySnow : WeatherKind.Blizzard,
            ClimateZone.Frostshatter => r < 25 ? WeatherKind.Clear : r < 30 ? WeatherKind.Gale : r < 35 ? WeatherKind.Fog : r < 45 ? WeatherKind.Flurry : r < 65 ? WeatherKind.Snow : r < 80 ? WeatherKind.HeavySnow : WeatherKind.Blizzard,
            ClimateZone.Crowns => r < 50 ? (r >= 42 ? (dawn || dusk ? WeatherKind.Mist : WeatherKind.Gale) : WeatherKind.Clear) : r < 70 ? WeatherKind.Fog : r < 84 ? WeatherKind.Rain : r < 92 ? WeatherKind.Sleet : WeatherKind.Flurry,
            ClimateZone.NorthLakes => r < 45 ? (dawn && r >= 30 ? WeatherKind.Fog : (dawn || dusk) && r >= 18 ? WeatherKind.Mist : WeatherKind.Clear) : r < 67 ? WeatherKind.Fog : r < 92 ? WeatherKind.Rain : WeatherKind.Storm,
            ClimateZone.Reach => r < 15 ? (midday ? WeatherKind.Heat : WeatherKind.Clear) : r < 50 ? WeatherKind.Clear : r < 60 ? WeatherKind.Gale : r < 75 ? WeatherKind.Rain : WeatherKind.Storm,
            ClimateZone.Canopy => r < 40 ? (dawn && r >= 25 ? WeatherKind.Mist : WeatherKind.Clear) : r < 55 ? WeatherKind.Fog : r < 90 ? WeatherKind.Rain : WeatherKind.Storm,
            ClimateZone.AzureCoast => r < 5 ? (midday ? WeatherKind.Heat : WeatherKind.Clear) : r < 45 ? WeatherKind.Clear : r < 55 ? (midday ? WeatherKind.Gale : WeatherKind.Mist) : r < 67 ? WeatherKind.Fog : r < 87 ? WeatherKind.Rain : WeatherKind.Storm,
            _ => r < 55 ? WeatherKind.Clear : r < 78 ? WeatherKind.Rain : r < 91 ? WeatherKind.Fog : WeatherKind.Storm,
        };
        // high cold country: what falls at night is snow
        if (night && zone == ClimateZone.Crowns && k is WeatherKind.Rain or WeatherKind.Sleet) k = WeatherKind.Snow;
        return k;
    }

    /// <summary>0..1 how hard it is falling: weather eases in over the first half hour of its block and out over the last
    /// half hour when the next block changes it.</summary>
    public static float IntensityAt(ClimateZone zone, int day, float hour)
    {
        var now = At(zone, day, hour);
        if (now == WeatherKind.Clear) return 0f;
        float lead = FrontLead(zone), b = Constants.WeatherBlockHours;
        float into = Mathf.PosMod(hour + lead, b), left = b - into;
        float ease = Constants.WeatherEaseHours;
        float k = Mathf.Clamp(into / ease, 0f, 1f);
        // what comes after this block
        var next = At(zone, day + (hour + left >= 24f ? 1 : 0), Mathf.PosMod(hour + left + 0.01f, 24f));
        if (next != now) k = Mathf.Min(k, Mathf.Clamp(left / ease, 0f, 1f));
        // fog and heat build slowly, so they never start at nothing
        return now is WeatherKind.Fog or WeatherKind.Mist or WeatherKind.Heat or WeatherKind.Gale ? Mathf.Max(k, 0.35f) : Mathf.Max(k, 0.15f);
    }

    /// <summary>The weather a zone will have this many hours from the given time.</summary>
    public static WeatherKind Forecast(ClimateZone zone, int day, float hour, float hoursAhead)
    {
        float t = hour + hoursAhead;
        int dd = Mathf.FloorToInt(t / 24f);
        return At(zone, day + dd, Mathf.PosMod(t, 24f));
    }

    // ------------------------------------------------------------------ what it does
    public static bool IsWet(WeatherKind k) => k is WeatherKind.Rain or WeatherKind.Storm or WeatherKind.Sleet;
    /// <summary>The variants' family, for the systems that only know the v9 kinds (the sky, the ground, the sound): mist is
    /// a light fog, flurry a light snow, heavy snow a calm blizzard, sleet an icy rain, a gale a clear windy sky.</summary>
    public static WeatherKind Base(WeatherKind k) => k switch
    {
        WeatherKind.Mist => WeatherKind.Fog, WeatherKind.Flurry => WeatherKind.Snow, WeatherKind.HeavySnow => WeatherKind.Blizzard,
        WeatherKind.Sleet => WeatherKind.Rain, WeatherKind.Gale => WeatherKind.Clear, _ => k,
    };
    /// <summary>How strongly a variant acts as its family (times the intensity).</summary>
    public static float Weight(WeatherKind k) => k switch
    {
        WeatherKind.Mist => 0.45f, WeatherKind.Flurry => 0.45f, WeatherKind.HeavySnow => 0.85f, WeatherKind.Sleet => 0.8f, _ => 1f,
    };
    /// <summary>Snow or sleet: the cold that falls.</summary>
    public static bool IsIcy(WeatherKind k) => IsSnow(k) || k == WeatherKind.Sleet;
    /// <summary>Heavy enough to ice open water and chill bodies at any hour.</summary>
    public static bool IsDeepSnow(WeatherKind k) => k is WeatherKind.Blizzard or WeatherKind.HeavySnow;
    /// <summary>A storm with no rain: the Reach's dry thunder.</summary>
    public static bool DryStorm(WeatherKind k, ClimateZone z) => k == WeatherKind.Storm && z == ClimateZone.Reach;
    public static bool IsSnow(WeatherKind k) => k is WeatherKind.Snow or WeatherKind.Blizzard or WeatherKind.Flurry or WeatherKind.HeavySnow;
    public static bool ColdZone(ClimateZone z) => z is ClimateZone.IceRange or ClimateZone.Frostshatter;

    /// <summary>How far foes see in this weather at full intensity (1 = normal).</summary>
    public static float WeatherSight(WeatherKind k) => k switch
    {
        WeatherKind.Fog => Constants.WeatherFogSight,
        WeatherKind.Blizzard => Constants.WeatherBlizzardSight,
        WeatherKind.Storm => Constants.WeatherStormSight,
        WeatherKind.Rain => Constants.WeatherRainSight,
        WeatherKind.Snow => Constants.WeatherSnowSight,
        WeatherKind.Heat => Constants.WeatherHeatSight,
        WeatherKind.Mist => Constants.WeatherMistSight,
        WeatherKind.Flurry => Constants.WeatherFlurrySight,
        WeatherKind.HeavySnow => Constants.WeatherHeavySnowSight,
        WeatherKind.Sleet => Constants.WeatherSleetSight,
        WeatherKind.Gale => Constants.WeatherGaleSight,
        _ => 1f,
    };

    /// <summary>Share of footstep noise hidden at full intensity.</summary>
    public static float NoiseMaskOf(WeatherKind k) => k switch
    {
        WeatherKind.Storm => Constants.WeatherStormNoiseMask,
        WeatherKind.Blizzard => Constants.WeatherBlizzardNoiseMask,
        WeatherKind.Rain => Constants.WeatherRainNoiseMask,
        WeatherKind.Sleet => Constants.WeatherRainNoiseMask,
        WeatherKind.HeavySnow => Constants.WeatherHeavySnowNoiseMask,
        WeatherKind.Gale => Constants.WeatherGaleNoiseMask,
        _ => 0f,
    };

    /// <summary>Night outdoors: foes see this share of their range (darkest at a new moon, best at full moon; the false
    /// moon always gives a little gold light). Dawn and dusk sit halfway.</summary>
    public static float NightSight(DayPart part, float moonLight) => part switch
    {
        DayPart.Night => Mathf.Lerp(Constants.NightSightNewMoon, Constants.NightSightFullMoon, moonLight),
        DayPart.Dawn or DayPart.Dusk => Mathf.Lerp(1f, Mathf.Lerp(Constants.NightSightNewMoon, Constants.NightSightFullMoon, moonLight), 0.35f),
        _ => 1f,
    };

    public static WeatherState State(WeatherKind k, ClimateZone z, float intensity, int day, float hour)
    {
        var part = CityClock.PartAt(hour);
        if (z == ClimateZone.Indoors) return WeatherState.Inside(part, hour, day);
        float sight = Mathf.Lerp(1f, WeatherSight(k), intensity) * NightSight(part, SkyPath.MoonLight(day, hour));
        if (k == WeatherKind.Blizzard && intensity >= Constants.WhiteoutIntensity) sight = Mathf.Min(sight, Constants.WhiteoutSight);   // a whiteout
        bool cold = IsIcy(k) || ColdZone(z) && part is DayPart.Night or DayPart.Dawn;
        bool shelter = k is WeatherKind.Storm or WeatherKind.Blizzard && intensity > 0.3f || k is WeatherKind.Heat or WeatherKind.HeavySnow && intensity > 0.6f;
        // the Reach's storms are dry thunder over the plains (Thunder's Crown): lightning, wind, no rain
        bool wet = IsWet(k) && intensity > 0.2f && !DryStorm(k, z);
        return new WeatherState(k, z, intensity, part, hour, day, wet, cold, k == WeatherKind.Heat,
            k == WeatherKind.Storm && intensity > 0.3f, sight, NoiseMaskOf(k) * intensity, shelter);
    }

    /// <summary>The body temperature the open air pulls toward, or null for neutral (deg C).</summary>
    public static float? BodyTarget(in WeatherState s)
    {
        if (s.Indoors) return null;
        return s.Kind switch
        {
            WeatherKind.Blizzard => Constants.BodyTempMin,
            WeatherKind.Snow or WeatherKind.Flurry or WeatherKind.Sleet => Constants.WeatherSnowBodyTemp,
            WeatherKind.HeavySnow => Constants.WeatherHeavySnowBodyTemp,
            WeatherKind.Heat => Constants.BodyTempMax,
            _ => s.Cold ? Constants.WeatherSnowBodyTemp : null,
        };
    }

    /// <summary>Foe speed in this weather: a Binder's wings are heavy in rain and stiff in the cold (it is mostly wasp);
    /// a mindless Thrall stiffens in a blizzard. Wardens, Hulks and the rest ignore the sky.</summary>
    public static float FoeSpeed(string defId, in WeatherState s)
    {
        if (s.Indoors) return 1f;
        if (defId == "binder" && s.Kind == WeatherKind.Gale) return Mathf.Lerp(1f, Constants.WeatherBinderGaleSlow, s.Intensity);   // a wasp in a gale
        if (defId == "binder")
            return s.Wet || IsSnow(s.Kind) || s.Cold ? Mathf.Lerp(1f, Constants.WeatherBinderSlow, Mathf.Max(s.Intensity, s.Cold ? 1f : 0f)) : 1f;
        if (defId == "thrall" && s.Kind == WeatherKind.Blizzard) return Mathf.Lerp(1f, Constants.WeatherThrallBlizzardSlow, s.Intensity);
        return 1f;
    }
}

/// <summary>Where the sun and the two moons are. The true moon rises in the east and sets in the west, larger and warm
/// cream, and runs through its phases over <see cref="Constants.MoonMonthDays"/> days. The false moon (the Celestial's
/// prison) is placed, not orbiting: fixed high in the southern sky over the green land, smaller and slightly
/// yellow-gold (Oriid 12/03). Sun up about 05:30, down about 19:30, so the dusk light lingers. Directions point from
/// the ground toward the body: +x east, -z north, +y up.</summary>
public static class SkyPath
{
    const float Tilt = 0.6f;   // the sun's path leans south (radians from overhead)

    public static Vector3 SunDir(float hour)
    {
        // day arc 05:30..19:30, night arc 19:30..05:30 under the ground
        float a = hour >= 5.5f && hour < 19.5f ? Mathf.Pi * (hour - 5.5f) / 14f : Mathf.Pi + Mathf.Pi * Mathf.PosMod(hour - 19.5f, 24f) / 10f;
        return Arc(a);
    }

    /// <summary>0 at a new moon, 1 at full.</summary>
    /// <summary>Day 1 opens on a waxing moon (0.35), so the first nights are moonlit.</summary>
    public static float Phase(int day, float hour) => Mathf.PosMod(((day - 1) + hour / 24f) / Constants.MoonMonthDays + 0.35f, 1f);
    public static float Fullness(int day, float hour) => (1f - Mathf.Cos(Mathf.Tau * Phase(day, hour))) * 0.5f;

    public static Vector3 MoonDir(int day, float hour)
    {
        // the moon runs about phase x 24 hours behind the sun: full moon rises at dusk
        float h = Mathf.PosMod(hour - Phase(day, hour) * 24f, 24f);
        return Arc(Mathf.Tau * (h - 6f) / 24f);
    }

    public static readonly Vector3 FalseMoonDir = new Vector3(0.18f, 0.82f, 0.55f).Normalized();

    /// <summary>0..1 night light from the moons: the true moon when it is up times its fullness, plus a little gold from
    /// the false moon.</summary>
    public static float MoonLight(int day, float hour)
    {
        float up = Mathf.Clamp(MoonDir(day, hour).Y * 3f, 0f, 1f);
        return Mathf.Clamp(up * Fullness(day, hour) * 0.85f + 0.15f, 0f, 1f);
    }

    static Vector3 Arc(float a) => new Vector3(Mathf.Cos(a), Mathf.Sin(a) * Mathf.Cos(Tilt), Mathf.Sin(a) * Mathf.Sin(Tilt)).Normalized();
}
