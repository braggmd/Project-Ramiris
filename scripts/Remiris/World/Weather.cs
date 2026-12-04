using System;
using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>Weather comes in blocks of a few hours and is the same for a given zone, day and block every time, so a save
/// reloads into the weather it left and a forecast is honest. v9 weather (DRAFT, 12/04): each climate zone of the map has
/// its own table (<see cref="Climate"/>), fronts cross the map from the west, and weather eases in and out
/// (<see cref="Intensity"/>).
///
/// What it does, while <see cref="Active"/> (the campaign's open play and the open world):
///  * rain and storms soak everyone out in it (sets up Volt and Hoarfrost, puts out fire); a storm lets Volt call the
///    sky strike and the open world throws lightning (LevelChemistryWorld);
///  * snow and blizzards make the ground cold (ice lasts, fuel is slow to catch); a blizzard, or a snowy night, ices
///    open water round the players; a blizzard chills bodies out in it (a fire clears it);
///  * heat dries the ground and fuel catches fast;
///  * fog, rain, snow, blizzards and night shorten how far foes see; rain, storms and blizzards hide footsteps;
///  * snow, cold country and heat pull the player's body temperature; Binders fly slow in rain and cold.
///
/// For the AI director and the living world: <see cref="State"/>, <see cref="StateAt"/>, <see cref="Forecast"/>,
/// <see cref="Changed"/> and <see cref="Lightning"/>. Wind is ElementWorld's (Grid.Wind: fire and embers run downwind).</summary>
public static class Weather
{
    public static WeatherKind? Forced;
    /// <summary>Forces a climate zone for the lead player (staging, tests, --zone=).</summary>
    public static ClimateZone? ForcedZone;
    /// <summary>Off outside the campaign's open play, so older scenes and tests keep clear skies.</summary>
    public static bool Active;
    /// <summary>The open world runs its own clock and weather (on in play; the test runners turn it off).</summary>
    public static bool WorldOn = true;
    /// <summary>The lead player (the sky follows them; co-op seats share one sky).</summary>
    public static Node3D Lead;

    /// <summary>(was, now) when the weather kind or the climate zone under the lead player changes.</summary>
    public static event Action<WeatherState, WeatherState> Changed;
    /// <summary>Every lightning strike that lands (storms, and Volt's call from the sky).</summary>
    public static event Action<Vector3> Lightning;
    public static int Strikes { get; private set; }
    public static void RaiseLightning(Vector3 at) { Strikes++; if (Active) StrikeFire(at); Lightning?.Invoke(at); }

    /// <summary>Oriid 12/04: lightning starts fires. On top of the strike's own shock and heat (ElementWorld.OnSky), a
    /// strike under the open sky flash-dries what it hits and lights it: the first pulse boils the wet off (wet things dry
    /// first), the second catches. In rain the fire is put out again soon (rain douses); dry brush and a dry spell burn
    /// on, and the wind carries it.</summary>
    public static int StrikeFires { get; private set; }
    static void StrikeFire(Vector3 at)
    {
        int burning = ElementWorld.Grid.BurningCount;
        ElementWorld.ApplyStimulusAt(at, Stimulus.Heat, Constants.StrikeIgniteHeat, 1.5f);
        ElementWorld.ApplyStimulusAt(at, Stimulus.Heat, Constants.StrikeIgniteHeat, 1.5f);
        if (ElementWorld.Grid.BurningCount > burning) StrikeFires++;
    }

    public static ClimateZone Zone => !Active ? ClimateZone.Indoors : ForcedZone ?? (Lead != null && GodotObject.IsInstanceValid(Lead) && Lead.IsInsideTree() ? Climate.ZoneAt(Lead.GlobalPosition) : ClimateZone.Heartland);
    static ClimateZone LeadZone => ForcedZone ?? (Lead != null && GodotObject.IsInstanceValid(Lead) && Lead.IsInsideTree() ? Climate.ZoneAt(Lead.GlobalPosition) : ClimateZone.Heartland);

    /// <summary>The weather where the lead player is (whether or not weather is active; callers check Active).</summary>
    public static WeatherKind Now => Forced ?? Climate.At(LeadZone, CityClock.Day, CityClock.Hour);
    /// <summary>The v9 city table (the Heartland), kept for quests and older callers.</summary>
    public static WeatherKind At(int day, float hour) => Climate.At(ClimateZone.Heartland, day, hour);
    public static WeatherKind At(ClimateZone zone, int day, float hour) => Climate.At(zone, day, hour);
    public static WeatherKind Forecast(ClimateZone zone, float hoursAhead) => Climate.Forecast(zone, CityClock.Day, CityClock.Hour, hoursAhead);
    public static float Intensity => !Active ? 0f : Forced is WeatherKind f ? (f == WeatherKind.Clear ? 0f : 1f) : Climate.IntensityAt(LeadZone, CityClock.Day, CityClock.Hour);

    /// <summary>The sky where the lead player is.</summary>
    public static WeatherState State => Active ? Climate.State(Now, LeadZone, Intensity, CityClock.Day, CityClock.Hour) : WeatherState.Inside(CityClock.Part, CityClock.Hour, CityClock.Day);

    /// <summary>The sky at any point: its own climate zone (forced weather counts everywhere).</summary>
    public static WeatherState StateAt(Vector3 at)
    {
        if (!Active) return WeatherState.Inside(CityClock.Part, CityClock.Hour, CityClock.Day);
        var z = ForcedZone ?? Climate.ZoneAt(at);
        var k = Forced ?? Climate.At(z, CityClock.Day, CityClock.Hour);
        float i = Forced is WeatherKind f ? (f == WeatherKind.Clear ? 0f : 1f) : Climate.IntensityAt(z, CityClock.Day, CityClock.Hour);
        return Climate.State(k, z, i, CityClock.Day, CityClock.Hour);
    }

    public static string Word(WeatherKind k) => k switch
    {
        WeatherKind.Rain => "rain", WeatherKind.Fog => "fog", WeatherKind.Storm => "storm",
        WeatherKind.Snow => "snow", WeatherKind.Blizzard => "blizzard", WeatherKind.Heat => "heat",
        WeatherKind.Mist => "mist", WeatherKind.Flurry => "flurry", WeatherKind.HeavySnow => "heavy_snow", WeatherKind.Sleet => "sleet", WeatherKind.Gale => "gale",
        _ => "clear",
    };
    public static string Label => Word(Now);

    /// <summary>How far foes see in this weather (1 = normal); weather only, for the lead player.</summary>
    public static float SightMult => Active ? Mathf.Lerp(1f, Climate.WeatherSight(Now), Intensity) : 1f;
    /// <summary>Weather and night together at a point (what Perception uses).</summary>
    public static float SightMultAt(Vector3 at) => Active ? StateAt(at).SightMult : 1f;
    /// <summary>Share of a target's noise that still carries (1 = all of it).</summary>
    public static float HearMultAt(Vector3 at) => Active ? 1f - StateAt(at).NoiseMask : 1f;

    public static int Soaks { get; private set; }
    public static int Chills { get; private set; }
    public static int Freezes { get; private set; }
    static float _wetT, _freezeT;
    static WeatherKind _seenKind; static ClimateZone _seenZone = ClimateZone.Indoors; static bool _seen;

    /// <summary>Apply this weather to the world. Call every frame while it is active.</summary>
    public static void Tick(float dt)
    {
        var s = State;
        if (!_seen || s.Kind != _seenKind || s.Zone != _seenZone)
        {
            var was = _seen ? Climate.State(_seenKind, _seenZone, 1f, CityClock.Day, CityClock.Hour) : WeatherState.Inside(CityClock.Part, CityClock.Hour, CityClock.Day);
            bool first = !_seen;
            _seen = true; _seenKind = s.Kind; _seenZone = s.Zone;
            if (!first) Changed?.Invoke(was, s);
        }
        var now = Active ? s.Kind : WeatherKind.Clear;
        Remiris.Field.WeatherHooks.Raining = Active && s.Wet;
        Remiris.Field.WeatherHooks.Thunderstorm = Active && s.Lightning;
        if (!Active) { _wetT = 0f; _freezeT = 0f; WeatherEvents.Tick(dt, s); return; }
        WeatherEvents.Tick(dt, s);
        // ice on open water: a blizzard, or a snowy night in cold country
        if (Climate.IsDeepSnow(now) || Climate.IsSnow(now) && s.IsNight)
        {
            if ((_freezeT += dt) >= Constants.WeatherFreezeEvery) { _freezeT = 0f; FreezeNearPlayers(); }
        }
        else _freezeT = 0f;
        _wetT += dt;
        if (_wetT < Constants.WeatherSoakEvery) return;
        _wetT = 0f;
        foreach (var h in StatusHost.All.ToList())
        {
            if (!GodotObject.IsInstanceValid(h) || !h.IsInsideTree() || !h.Living) continue;
            var here = h.Body != null && h.Body.IsInsideTree() ? StateAt(h.Body.GlobalPosition) : s;
            if (here.Wet) { h.Apply(StatusIds.Wet); Soaks++; }
            else if (Climate.IsDeepSnow(here.Kind) && here.Intensity > 0.3f && !h.Has(StatusIds.Chilled) && !h.Has(StatusIds.Frozen))
            { h.SetTimed(StatusIds.Chilled, 1, Constants.ChilledDuration); Chills++; }
        }
    }

    static void FreezeNearPlayers()
    {
        var tree = Lead != null && GodotObject.IsInstanceValid(Lead) && Lead.IsInsideTree() ? Lead.GetTree() : null;
        if (tree == null) return;
        foreach (var n in tree.GetNodesInGroup("player"))
        {
            if (n is not Node3D p || !p.IsInsideTree()) continue;
            var here = StateAt(p.GlobalPosition);
            if (!(Climate.IsDeepSnow(here.Kind) || Climate.IsSnow(here.Kind) && here.IsNight)) continue;
            float r = Constants.WeatherFreezeReach;
            // open water round the player ices over (FreezeRect locks nobody in; heat still thaws it)
            if (ElementWorld.Grid.FreezeRect(p.GlobalPosition, new Vector2(r * 2f, r * 2f), Constants.WeatherFreezeSeconds) > 0) Freezes++;
        }
    }

    /// <summary>The body temperature the open air pulls the player toward and how fast, or null indoors and in mild weather.</summary>
    public static (float target, float rate)? BodyPull(Vector3 at)
    {
        if (!Active) return null;
        var s = StateAt(at);
        if (Climate.BodyTarget(s) is not float t) return null;
        return (t, Climate.IsDeepSnow(s.Kind) ? Constants.WeatherBlizzardBodyRate * Mathf.Max(0.3f, s.Intensity) * (s.Kind == WeatherKind.HeavySnow ? 0.5f : 1f) : Constants.WeatherBodyRate);
    }

    /// <summary>Foe speed in the weather where it stands.</summary>
    public static float FoeSpeed(string defId, Vector3 at) => Active ? Climate.FoeSpeed(defId, StateAt(at)) * (WeatherEvents.InSurge(at) ? Constants.SurgeSlow : 1f) : 1f;

    public static void Reset()
    {
        Forced = null; ForcedZone = null; Active = false; Lead = null; _wetT = 0f; _freezeT = 0f; Soaks = 0; Chills = 0; Freezes = 0; Strikes = 0; StrikeFires = 0;
        _seen = false; _seenZone = ClimateZone.Indoors; WeatherEvents.Reset();
        Remiris.Field.WeatherHooks.Raining = false; Remiris.Field.WeatherHooks.Thunderstorm = false;
    }
}
