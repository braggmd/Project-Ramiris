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

/// <summary>v9 audio runtime (DRAFT, 12/04): placeholder loops, sound regions, weather beds, thunder, muffling, ducking,
/// and the layered score's rules and runtime. Tag: soundrt.</summary>
public partial class CoreLoopTest
{
    async Task SoundRuntimeTests()
    {
        const string T = "soundrt";
        var keepStart = CityClock.StartOverride;
        Weather.Reset(); CityClock.Reset(); SoundManager.ResetForTests(); LoopSynth.ClearCache(); MusicRules.Load();
        SoundManager sm = null; MusicLayers ml = null; Node3D ear = null;
        var keepT = MusicLayers.Tension; var keepB = MusicLayers.Breather; var keepZ = MusicLayers.Berserk;
        try
        {
            // ---- placeholder loops: every story-thread bed id has a recipe, loops exactly and has no seam click
            var missing = LoopSynth.Regions.SelectMany(r => r is "frostshatter_peaks" or "rotting_edge" or "kings_tomb"
                    ? new[] { SoundManager.BedFor(r, false) } : new[] { SoundManager.BedFor(r, false), SoundManager.BedFor(r, true) })
                .Concat(LoopSynth.WeatherBeds).Append("amb_labyrinth").Where(id => LoopSynth.RecipeFor(id) == null).ToList();
            Check(missing.Count == 0, "Sound: every region bed (day and night), the labyrinth bed and every weather bed has a placeholder recipe",
                missing.Count == 0 ? $"{LoopSynth.Regions.Length} regions, {LoopSynth.WeatherBeds.Length} weather beds" : "missing " + string.Join(", ", missing), T);

            int bad = 0; float worstSeam = 0f; string worst = "";
            foreach (var id in new[] { "amb_city_day", "amb_ice_range_night", "amb_azure_expanse_day", "wx_storm", "wx_blizzard", "wx_war_currents" })
            {
                var w = (AudioStreamWav)LoopSynth.Bed(id);
                var data = w.Data;
                int n = data.Length / 2;
                if (w.LoopMode != AudioStreamWav.LoopModeEnum.Forward || w.LoopEnd != n || n != (int)(LoopSynth.BedSeconds * LoopSynth.Rate)) bad++;
                float S(int i) => (short)(data[i * 2] | (data[i * 2 + 1] << 8)) / 32768f;
                float seam = Mathf.Abs(S(n - 1) - S(0)), step = 0f;
                for (int i = 1; i < n; i += 7) step = Mathf.Max(step, Mathf.Abs(S(i) - S(i - 1)));
                if (seam > step + 0.02f) { bad++; }
                if (seam > worstSeam) { worstSeam = seam; worst = id; }
            }
            Check(bad == 0, "Sound: beds are 12 s forward loops and the wrap is no louder a jump than the loop's own sample steps",
                $"bad={bad} worst seam {worstSeam:0.000} ({worst})", T);

            var shower = LoopSynth.Bed("wx_rain");
            Check(shower is AudioStreamOggVorbis { Loop: true } && shower.GetLength() > 15.0, "Sound: rain is a recording that loops (rubberduck, CC0)", $"{shower.GetType().Name} {shower.GetLength():0.0} s", T);

            var a1 = ((AudioStreamWav)LoopSynth.Bed("amb_twin_mirrors_night")).Data; LoopSynth.ClearCache();
            var a2 = ((AudioStreamWav)LoopSynth.Bed("amb_twin_mirrors_night")).Data;
            var b1 = ((AudioStreamWav)LoopSynth.Bed("amb_twin_mirrors_day")).Data;
            Check(a1.SequenceEqual(a2) && !a1.SequenceEqual(b1), "Sound: a bed is the same every run (seeded by its id) and day differs from night",
                $"same={a1.SequenceEqual(a2)} dayNightDiffer={!a1.SequenceEqual(b1)}", T);

            float beat = MusicRules.BeatSeconds; int bpb = MusicRules.BeatsPerBar;
            int quiet = 0, wrongLen = 0;
            foreach (var st in LoopSynth.Stems)
            {
                var w = (AudioStreamWav)LoopSynth.Stem("region_ice_range", st, beat, bpb);
                var data = w.Data;   // the Data getter copies across the engine boundary: read it once
                if (data.Length / 2 != (int)(beat * bpb * 4f * LoopSynth.Rate)) wrongLen++;
                double e = 0; for (int i = 0; i < data.Length; i += 2) e += Math.Abs((short)(data[i] | (data[i + 1] << 8)));
                if (e / (data.Length / 2) < 30) quiet++;
            }
            Check(quiet == 0 && wrongLen == 0 && LoopSynth.Root("region_ice_range") != LoopSynth.Root("region_azure_expanse"),
                "Sound: every music stem (cue sheet v2's pressure, open, danger, heartbeat, motif, last too) sounds, is four bars long, and regions sit in their own keys",
                $"stems={LoopSynth.Stems.Length} quiet={quiet} wrongLength={wrongLen} roots ice {LoopSynth.Root("region_ice_range")} coast {LoopSynth.Root("region_azure_expanse")}", T);

            var near = LoopSynth.Thunder(true); var far = LoopSynth.Thunder(false);
            int nl = near.Data.Length, fl = far.Data.Length;
            Check(nl > 0 && fl > nl, "Sound: thunder has a near crack and a longer far roll", $"near {nl / 2 / (float)LoopSynth.Rate:0.0}s far {fl / 2 / (float)LoopSynth.Rate:0.0}s", T);

            // ---- regions on the map
            var spots = new (float x, float z, string want)[]
            {
                (0, 0, "city"), (-640, -190, "old_castle"), (1100, 100, "east_farms"), (-1650, 300, "ice_range"), (-2750, 250, "verdant_crowns"),
                (50, -1680, "twin_mirrors"), (-450, -2550, "whispering_groves"), (-1780, -2120, "kings_tomb"), (1750, -1600, "endless_reach"),
                (1800, 900, "verdant_veil"), (150, 2650, "azure_expanse"), (3600, 2500, "frostshatter_peaks"), (5000, 0, "rotting_edge"),
            };
            var wrong = spots.Where(s => SoundManager.RegionOnMap(s.x, s.z) != s.want).Select(s => $"({s.x},{s.z})={SoundManager.RegionOnMap(s.x, s.z)} want {s.want}").ToList();
            Check(wrong.Count == 0, "Sound: the region under the player picks its bed (city, old castle, the eleven wild regions, the Rotting Edge past the rim)",
                wrong.Count == 0 ? $"{spots.Length} spots" : string.Join("; ", wrong), T);
            var noTheme = LoopSynth.Regions.Where(r => r is not ("city" or "old_castle") && !MusicRules.Regions.ContainsKey(r)).ToList();
            Check(noTheme.Count == 0 && SoundManager.RegionAt(Vector3.Zero) == "city", "Sound: every wild region's id is a music.json theme, and off the map the region is the city",
                "no theme: " + string.Join(", ", noTheme), T);

            // ---- weather beds
            WeatherState W(WeatherKind k, ClimateZone z, float i = 1f, float hour = 12f) => Climate.State(k, z, i, 1, hour);
            var rain = SoundManager.WeatherBeds(W(WeatherKind.Rain, ClimateZone.Heartland, 0.5f), "east_farms");
            var storm = SoundManager.WeatherBeds(W(WeatherKind.Storm, ClimateZone.Heartland), "east_farms");
            var dry = SoundManager.WeatherBeds(W(WeatherKind.Storm, ClimateZone.Reach), "endless_reach");
            var bliz = SoundManager.WeatherBeds(W(WeatherKind.Blizzard, ClimateZone.IceRange), "ice_range");
            var coastStorm = SoundManager.WeatherBeds(W(WeatherKind.Storm, ClimateZone.AzureCoast), "azure_expanse");
            var lowTide = SoundManager.WeatherBeds(W(WeatherKind.Clear, ClimateZone.AzureCoast, 0f, 12f), "azure_expanse");
            var coastNight = SoundManager.WeatherBeds(W(WeatherKind.Clear, ClimateZone.AzureCoast, 0f, 22f), "azure_expanse");
            var edge = SoundManager.WeatherBeds(W(WeatherKind.Clear, ClimateZone.Heartland, 0f), "rotting_edge");
            var inside = SoundManager.WeatherBeds(WeatherState.Inside(DayPart.Day, 12f, 1), "city");
            bool beds = Mathf.IsEqualApprox(rain.GetValueOrDefault("wx_rain"), 0.5f) && storm.GetValueOrDefault("wx_storm") == 1f && storm.ContainsKey("wx_rain")
                && !dry.ContainsKey("wx_rain") && !dry.ContainsKey("wx_storm") && dry.GetValueOrDefault("wx_wind") == 1f
                && bliz.GetValueOrDefault("wx_blizzard") == 1f && bliz.GetValueOrDefault("wx_wind") >= 0.3f
                && coastStorm.ContainsKey("wx_war_currents") && lowTide.ContainsKey("wx_low_tide") && !coastNight.ContainsKey("wx_low_tide")
                && edge.GetValueOrDefault("wx_edge_storm") == 1f && inside.Count == 0;
            Check(beds, "Sound: weather beds follow the sky: rain by intensity, storms with rain, the Reach's dry thunder only wind, blizzard wind, the coast's war currents in storms and low tide at midday, the Edge's storm always, nothing indoors",
                $"rain {rain.GetValueOrDefault("wx_rain"):0.0} dry {string.Join(",", dry.Keys)} bliz {string.Join(",", bliz.Keys)} coast {string.Join(",", coastStorm.Keys)} tide {string.Join(",", lowTide.Keys)} inside {inside.Count}", T);

            float lpRain = SoundManager.LowpassFor(W(WeatherKind.Rain, ClimateZone.Heartland)), lpStorm = SoundManager.LowpassFor(W(WeatherKind.Storm, ClimateZone.Heartland));
            float lpBliz = SoundManager.LowpassFor(W(WeatherKind.Blizzard, ClimateZone.IceRange)), lpSnow = SoundManager.LowpassFor(W(WeatherKind.Snow, ClimateZone.IceRange));
            float lpHalf = SoundManager.LowpassFor(W(WeatherKind.Storm, ClimateZone.Heartland, 0.5f)), lpClear = SoundManager.LowpassFor(W(WeatherKind.Clear, ClimateZone.Heartland, 0f));
            Check(lpBliz < lpStorm && lpStorm < lpRain && lpSnow < 20000f && lpHalf > lpStorm && lpHalf < 20000f && lpClear >= 19999f,
                "Sound: weather muffles the ambience (blizzard most, then storm, rain; snow hushes) and eases in with intensity",
                $"clear {lpClear:0} rain {lpRain:0} storm {lpStorm:0} half storm {lpHalf:0} snow {lpSnow:0} blizzard {lpBliz:0}", T);

            var (dl, nr, db) = SoundManager.ThunderFor(686f); var (dl2, nr2, db2) = SoundManager.ThunderFor(100f);
            Check(Mathf.IsEqualApprox(dl, 2f) && !nr && nr2 && db2 > db, "Sound: thunder comes distance / 343 s after the flash; near inside 300 m and louder",
                $"686 m: {dl:0.00}s near={nr} {db:0.0} dB; 100 m: {dl2:0.00}s near={nr2} {db2:0.0} dB", T);

            // ---- mix classes
            Check(SoundManager.ClassOf("enemy_tell") == "tell" && SoundManager.ClassOf("perilous_horn") == "tell" && SoundManager.ClassOf("hit_slash") == "hits"
                && SoundManager.ClassOf("overload_warning") == "danger" && SoundManager.ClassOf("sting_chase") == "music" && SoundManager.ClassOf("ui_move") == "",
                "Sound: one-shots fall in music.json's mix classes (tells, danger, hits, music)", "", T);

            // ---- the score's rules
            bool steps = MusicLayers.StepFor(1, null, false, false) == 1 && MusicLayers.StepFor(1, 0.2f, false, false) == 3 && MusicLayers.StepFor(1, 0.5f, false, false) == 4
                && MusicLayers.StepFor(5, 0.5f, false, true) == 5 && MusicLayers.StepFor(5, 0.8f, false, true) == 6 && MusicLayers.StepFor(4, 0.5f, true, false) == 2
                && MusicLayers.StepFor(0, 0.9f, false, true) == 0 && MusicLayers.StepFor(2, 0.05f, false, false) == 2;
            Check(steps, "Music: the AI director's tension moves the step: Build lifts calm to tense, Fight is a chase or combat, Peak the big fight; a breather falls to calm; a scene still wins",
                "build 0.2 -> 3, 0.5 -> 4, fight 0.8 -> 6, breather -> 2, scene -> 0", T);
            bool hyst = MusicLayers.PressureNext(false, 0.61f) && !MusicLayers.PressureNext(false, 0.5f) && MusicLayers.PressureNext(true, 0.5f) && !MusicLayers.PressureNext(true, 0.39f);
            var cut = MusicLayers.Mix(5, true, false, true, false, 1f, false);
            var open = MusicLayers.Mix(5, false, true, false, false, 1f, false);
            var low = MusicLayers.Mix(5, false, false, false, false, 0.15f, true);
            var boss = MusicLayers.Mix(5, false, false, false, true, 1f, false);
            var calm = MusicLayers.Mix(1, true, true, false, false, 0.1f, true);
            bool mix = hyst && cut["drone"] == 1f && cut.Where(kv => kv.Key != "drone").All(kv => kv.Value == 0f) && open["open"] == 1f && open["combat_drums"] == 1f
                && low["danger"] > 0f && low["heartbeat"] == 1f && low["last"] == 1f && boss["choir"] == 1f && boss["motif"] == 1f
                && calm["pressure"] == 0f && calm["open"] == 0f && calm["danger"] == 0f && calm["bells"] == 1f;
            Check(mix, "Music: cue sheet v2 layers: pressure over 60% posture (off under 40%), a break cuts to the drone then opens, low health brings danger and heartbeat, the last foe its stem, a boss phase choir and motif; none of it outside a fight",
                $"cut {string.Join(",", cut.Where(kv => kv.Value > 0).Select(kv => kv.Key))} open {open["open"]} low {low["danger"]}/{low["heartbeat"]} calm {string.Join(",", calm.Where(kv => kv.Value > 0).Select(kv => kv.Key))}", T);

            // ---- runtime: the sound bed in a storm
            WxAt(1, 12f);
            ear = new Node3D { Name = "SoundEar" }; _main.AddChild(ear); ear.GlobalPosition = new Vector3(0f, 2f, 0f);
            sm = SoundManager.Attach(_main, ear); sm.ProcessMode = Node.ProcessModeEnum.Disabled;
            sm.Step(0.1f);
            string calmBed = sm.Bed;
            Weather.Active = true; Weather.Forced = WeatherKind.Storm; Weather.ForcedZone = ClimateZone.Heartland;
            for (int i = 0; i < 40; i++) sm.Step(0.1f);
            float wx = sm.WeatherLevel.GetValueOrDefault("wx_storm");
            int busA = AudioServer.GetBusIndex("Ambience");
            float busLp = 0f;
            for (int i = 0; busA >= 0 && i < AudioServer.GetBusEffectCount(busA); i++) if (AudioServer.GetBusEffect(busA, i) is AudioEffectLowPassFilter lp) busLp = lp.CutoffHz;
            Check(calmBed == "amb_city_day" && wx >= 0.99f && Mathf.Abs(sm.Lowpass - MusicRules.WeatherLowpass("storm")) < 1f && Mathf.Abs(busLp - sm.Lowpass) < 1f,
                "Sound: runtime: the city's day bed plays, a storm fades its bed in over 3 s and muffles the Ambience bus",
                $"bed {calmBed} storm bed {wx:0.00} lowpass {sm.Lowpass:0} bus {busLp:0}", T);

            Weather.RaiseLightning(ear.GlobalPosition + new Vector3(686f, 0f, 0f));
            int queued = sm.ThunderQueued;
            for (int i = 0; i < 19; i++) sm.Step(0.1f);
            int early = sm.ThunderHeard;
            for (int i = 0; i < 3; i++) sm.Step(0.1f);
            Check(queued == 1 && early == 0 && sm.ThunderHeard == 1 && sm.LastThunder == "thunder_far", "Sound: runtime: a strike 686 m off is heard as far thunder 2 s later, not before",
                $"queued={queued} at 1.9s heard={early} at 2.2s heard={sm.ThunderHeard} ({sm.LastThunder})", T);

            AudioHooks.Placeholder("ui_move");
            AudioHooks.Play("enemy_tell");
            sm.Step(0.05f);
            float duckM = SoundManager.DuckOn("Music"), duckA = SoundManager.DuckOn("Ambience");
            for (int i = 0; i < 15; i++) sm.Step(0.1f);
            float after = SoundManager.DuckOn("Music");
            Check(duckM <= -8f && duckA <= -8f && after > duckM, "Sound: runtime: an enemy tell ducks the music and ambience (music.json mix order) and they come back after",
                $"music {duckM:0} ambience {duckA:0} -> music {after:0} 1.5 s later", T);

            // ---- runtime: the layered score
            MusicLayers.Tension = () => 0.9f; MusicLayers.Berserk = () => true;
            ml = MusicLayers.Attach(_main, null, () => true, () => false); ml.ProcessMode = Node.ProcessModeEnum.Disabled;
            for (int i = 0; i < 10; i++) ml.Tick(0.05f);
            bool peak = ml.Step == 6 && ml.Want["choir"] == 1f && ml.Want["combat_drums"] == 1f && ml.Berserking && ml.Theme.Length > 0;
            MusicLayers.Cue("posture_break");
            ml.Tick(0.02f);
            bool cutNow = ml.Want["drone"] == 1f && ml.Want["combat_drums"] == 0f;
            for (int i = 0; i < (int)(MusicRules.BeatSeconds / 0.05f) + 2; i++) ml.Tick(0.05f);
            bool opened = ml.Want["open"] == 1f && ml.Want["combat_drums"] == 1f;
            int slams = ml.Slams;
            MusicLayers.Cue("finisher");
            for (int i = 0; i < (int)(MusicRules.BarSeconds / 0.05f) + 2; i++) ml.Tick(0.05f);
            Check(peak && cutNow && opened && ml.Slams == slams + 1 && ml.Events.Contains("posture_break") && ml.Events.Contains("finisher"),
                "Music: runtime: Peak tension in a fight plays the big-fight layers (berserk doubles the drums); a posture break cuts to the drone for a beat then opens; a finisher slams on the next downbeat",
                $"step {ml.Step} theme {ml.Theme} berserk={ml.Berserking} cut={cutNow} open={opened} slams {slams}->{ml.Slams} events {string.Join(",", ml.Events)}", T);

            MusicLayers.Tension = () => 0.05f; MusicLayers.Berserk = () => false; MusicLayers.Breather = () => true;
            ml.Fighting = () => false;
            for (int i = 0; i < 1200 && ml.Step > 2; i++) ml.Tick(0.05f);
            Check(ml.Step <= 2 && ml.Events.Contains("fight_end") && !ml.Berserking, "Music: runtime: a breather after the fight lets the score fall back to calm, one step at a time, and marks the fight's end",
                $"step {ml.Step} events {string.Join(",", ml.Events.TakeLast(4))}", T);
        }
        finally
        {
            MusicLayers.Tension = keepT; MusicLayers.Breather = keepB; MusicLayers.Berserk = keepZ;
            if (ml != null && GodotObject.IsInstanceValid(ml)) ml.QueueFree();
            if (sm != null && GodotObject.IsInstanceValid(sm)) sm.QueueFree();
            if (ear != null && GodotObject.IsInstanceValid(ear)) ear.QueueFree();
            Weather.Reset(); CityClock.Reset(); CityClock.StartOverride = keepStart; SoundManager.ResetForTests();
        }
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
}
