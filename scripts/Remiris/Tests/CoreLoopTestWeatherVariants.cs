using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Audio;
using Remiris.Shared;
using Remiris.Systems;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>Oriid's weather list (12/04): mist apart from fog, snow variants (flurry, snow, heavy snow, sleet, blizzard),
/// gales, and lightning that starts fires even through wet wood. Tag: weather.</summary>
public partial class CoreLoopTest
{
    async Task WeatherVariantTests()
    {
        const string T = "weather";
        bool keepAuto = ElementWorld.AutoStep; ElementWorld.AutoStep = false;
        var keepStart = CityClock.StartOverride;
        Weather.Reset(); CityClock.Reset(); MusicRules.Load();
        try
        {
            var kinds = Enum.GetValues<WeatherKind>();
            var words = kinds.Select(Weather.Word).ToList();
            var noLp = words.Where(w => w != "clear" && !MusicRules.Lowpass.ContainsKey(w)).ToList();
            Check(words.Distinct().Count() == kinds.Length && noLp.Count == 0 && (int)WeatherKind.Heat == 6 && (int)WeatherKind.Mist == 7,
                "Weather variants: every kind has its own word and sound muffling, and the old kinds keep their save numbers",
                $"{string.Join(", ", words)}; missing lowpass: {string.Join(", ", noLp)}", T);

            // where the variants fall: each shows up in its country, and Lucendra keeps the v9 table
            var seen = new Dictionary<WeatherKind, HashSet<ClimateZone>>();
            bool cityNew = false;
            foreach (ClimateZone z in Enum.GetValues<ClimateZone>())
                for (int d = 1; d <= 60; d++)
                    for (float h = 0.5f; h < 24f; h += 1f)
                    {
                        var k = Climate.At(z, d, h);
                        if (!seen.TryGetValue(k, out var set)) seen[k] = set = new();
                        set.Add(z);
                        if (z == ClimateZone.Heartland && (int)k > 6) cityNew = true;
                    }
            string Where(WeatherKind k) => seen.TryGetValue(k, out var s) ? string.Join("/", s) : "nowhere";
            bool spread = seen.ContainsKey(WeatherKind.Mist) && seen.ContainsKey(WeatherKind.Flurry) && seen.ContainsKey(WeatherKind.HeavySnow)
                && seen.ContainsKey(WeatherKind.Sleet) && seen.ContainsKey(WeatherKind.Gale)
                && seen[WeatherKind.HeavySnow].All(Climate.ColdZone) && seen[WeatherKind.Sleet].All(z => z == ClimateZone.Crowns)
                && seen[WeatherKind.Mist].Contains(ClimateZone.NorthLakes) && seen[WeatherKind.Mist].Contains(ClimateZone.AzureCoast);
            Check(spread && !cityNew, "Weather variants: mist by the lakes, the canopy and the sea; flurries and heavy snow in the ice country; sleet in the Crowns; gales on the open land; the city table is unchanged",
                $"mist {Where(WeatherKind.Mist)}; flurry {Where(WeatherKind.Flurry)}; heavy {Where(WeatherKind.HeavySnow)}; sleet {Where(WeatherKind.Sleet)}; gale {Where(WeatherKind.Gale)}; city new={cityNew}", T);

            // what they do
            WeatherState S(WeatherKind k, ClimateZone z = ClimateZone.IceRange) => Climate.State(k, z, 1f, 1, 12f);
            var mist = S(WeatherKind.Mist, ClimateZone.NorthLakes); var fog = S(WeatherKind.Fog, ClimateZone.NorthLakes);
            var flurry = S(WeatherKind.Flurry); var snow = S(WeatherKind.Snow); var heavy = S(WeatherKind.HeavySnow); var bliz = S(WeatherKind.Blizzard);
            var sleet = S(WeatherKind.Sleet, ClimateZone.Crowns); var gale = S(WeatherKind.Gale, ClimateZone.Reach);
            bool does = mist.SightMult > fog.SightMult && !mist.Wet
                && flurry.SightMult > snow.SightMult && snow.SightMult > heavy.SightMult && heavy.SightMult > bliz.SightMult
                && flurry.Cold && heavy.Cold && heavy.Shelter && !snow.Shelter
                && sleet.Wet && sleet.Cold && gale.NoiseMask > 0f && !gale.Wet
                && Climate.FoeSpeed("binder", gale) < 1f && Climate.FoeSpeed("warden", gale) == 1f
                && Climate.BodyTarget(heavy) < Climate.BodyTarget(snow);
            Check(does, "Weather variants: mist dims sight far less than fog; snow thickens flurry to snow to heavy snow to blizzard; heavy snow drives people under cover; sleet soaks and chills; a gale hides footsteps and grounds Binders",
                $"sight mist {mist.SightMult:0.00} fog {fog.SightMult:0.00} | flurry {flurry.SightMult:0.00} snow {snow.SightMult:0.00} heavy {heavy.SightMult:0.00} blizzard {bliz.SightMult:0.00} | sleet wet={sleet.Wet} cold={sleet.Cold} | gale noise {gale.NoiseMask:0.00} binder x{Climate.FoeSpeed("binder", gale):0.00}", T);

            var cClear = ElementWorld.ClimateFor(DayPart.Day, WeatherKind.Clear); var cMist = ElementWorld.ClimateFor(DayPart.Day, WeatherKind.Mist); var cFog = ElementWorld.ClimateFor(DayPart.Day, WeatherKind.Fog);
            var cFlurry = ElementWorld.ClimateFor(DayPart.Day, WeatherKind.Flurry); var cSnow = ElementWorld.ClimateFor(DayPart.Day, WeatherKind.Snow); var cHeavy = ElementWorld.ClimateFor(DayPart.Day, WeatherKind.HeavySnow);
            float wGale = ElementWorld.WindAt(4, 12f, WeatherKind.Gale).Length(), wStorm = ElementWorld.WindAt(4, 12f, WeatherKind.Storm).Length(), wMist = ElementWorld.WindAt(4, 12f, WeatherKind.Mist).Length();
            bool ground = cMist.catchScale < cClear.catchScale && cMist.catchScale > cFog.catchScale
                && cFlurry.catchScale < cClear.catchScale && cFlurry.catchScale > cSnow.catchScale && cHeavy.catchScale < cSnow.catchScale && cHeavy.ice > cSnow.ice
                && wGale > wStorm && wMist < 0.1f;
            Check(ground, "Weather variants on the ground: mist damps fire a little, fog more; flurry less than snow, heavy snow more; a gale blows harder than a storm (fire runs downwind), mist is still",
                $"catch clear {cClear.catchScale:0.00} mist {cMist.catchScale:0.00} fog {cFog.catchScale:0.00} | flurry {cFlurry.catchScale:0.00} snow {cSnow.catchScale:0.00} heavy {cHeavy.catchScale:0.00} | wind gale {wGale:0.00} storm {wStorm:0.00} mist {wMist:0.00}", T);

            var bGale = SoundManager.WeatherBeds(gale, "endless_reach"); var bSleet = SoundManager.WeatherBeds(sleet, "verdant_crowns"); var bMist = SoundManager.WeatherBeds(mist, "twin_mirrors");
            Check(bGale.GetValueOrDefault("wx_wind") > 0.9f && bSleet.ContainsKey("wx_rain") && bMist.GetValueOrDefault("wx_fog") < 0.6f && bMist.GetValueOrDefault("wx_fog") > 0f,
                "Weather variants sound: a gale is all wind, sleet is rain with wind, mist a thin fog bed", $"gale {string.Join(",", bGale.Keys)} sleet {string.Join(",", bSleet.Keys)} mist fog {bMist.GetValueOrDefault("wx_fog"):0.00}", T);

            // lightning starts fires: the strike dries wet grass first, then lights it, under the open sky in the rain
            ElementWorld.Reset();
            var at = P.GlobalPosition + new Vector3(0f, 0f, 30f);
            ElementWorld.Paint(at, new Vector2(10f, 10f), Surface.Grass, outdoors: true);
            ElementWorld.ApplyStimulusAt(at, Stimulus.Wet, 1f, 4f);
            bool wetFirst = ElementWorld.Grid.At(at) is { IsWet: true };
            Weather.Active = false;
            Weather.RaiseLightning(at);
            bool offQuiet = ElementWorld.Grid.BurningCount == 0;
            Weather.Active = true; Weather.Forced = WeatherKind.Rain; WxAt(2, 13f);
            int fires = Weather.StrikeFires;
            Weather.RaiseLightning(at);
            bool lit = ElementWorld.Grid.BurningCount > 0 && Weather.StrikeFires == fires + 1;
            Check(wetFirst && offQuiet && lit, "Weather: a lightning strike dries the wet grass it hits and sets it alight, even in the rain (with the weather off it only flashes)",
                $"wet={wetFirst} weather off burning={!offQuiet} rain strike burning {ElementWorld.Grid.BurningCount} fires {fires}->{Weather.StrikeFires}", T);
        }
        finally
        {
            Weather.Reset(); CityClock.Reset(); CityClock.StartOverride = keepStart;
            ElementWorld.AutoStep = keepAuto; ElementWorld.Reset();
        }
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
}
