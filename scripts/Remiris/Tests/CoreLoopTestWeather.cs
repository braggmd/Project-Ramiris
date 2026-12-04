using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.World;

namespace Remiris.Tests;

/// <summary>v9 weather and day-night (DRAFT, 12/04): climate zones, the regional tables, intensity, what the sky does to
/// sight, sound, bodies, foes and the ground, the events the AI director listens to, and the sky itself. Tag: weather.</summary>
public partial class CoreLoopTest
{
    static void WxAt(int day, float hour) { CityClock.Reset(); CityClock.StartOverride = (day - 1) * 1440 + (int)(hour * 60f); }

    async Task WeatherTests()
    {
        const string T = "weather";
        bool keepAuto = ElementWorld.AutoStep; ElementWorld.AutoStep = false;
        var keepStart = CityClock.StartOverride;
        Weather.Reset(); CityClock.Reset();
        try
        {
            // ---- zones on the map (labyrinth sites from map v3)
            bool zones = Climate.ZoneOnMap(0f, 0f) == ClimateZone.Heartland
                && Climate.ZoneOnMap(-1930f, 1110f) == ClimateZone.IceRange       // Hoarfrost, west face of the range
                && Climate.ZoneOnMap(-2620f, -300f) == ClimateZone.Crowns         // Pyre, past the range
                && Climate.ZoneOnMap(50f, -1680f) == ClimateZone.NorthLakes       // the Twin Mirrors
                && Climate.ZoneOnMap(2170f, -2520f) == ClimateZone.Reach          // Stormheart under Thunder's Crown
                && Climate.ZoneOnMap(2570f, 590f) == ClimateZone.Canopy           // Ironroot
                && Climate.ZoneOnMap(450f, 2370f) == ClimateZone.AzureCoast       // the Shallows
                && Climate.ZoneOnMap(3660f, 2370f) == ClimateZone.Frostshatter;   // the Deep Warren
            Check(zones, "Weather: every labyrinth site sits in the climate zone of its region", "west ice, Crowns, north lakes, Reach, canopy, coast, Frostshatter", T);

            // ---- the city keeps the v9 table exactly (quests and saves depend on it)
            bool same = true;
            Climate.SpellsOn = false;   // the plain v9 table (wet and dry spells lean it; checked below)
            for (int d = 1; d <= 30 && same; d++)
                for (int b = 0; b < 6; b++)
                {
                    uint h = (uint)(d * 7919 + b * 104729 + 12345); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; uint r = h % 100;
                    var old = r < 55 ? WeatherKind.Clear : r < 78 ? WeatherKind.Rain : r < 91 ? WeatherKind.Fog : WeatherKind.Storm;
                    if (Weather.At(d, b * 4f + 1f) != old) { same = false; break; }
                }
            Climate.SpellsOn = true;
            Check(same, "Weather: Lucendra's weather is the same table as before (30 days, spells off)", "", T);
            // ---- wet and dry spells: runs of days lean the tables; the opening days are plain
            var spells = Enumerable.Range(1, 400).Select(Climate.SpellAt).ToList();
            int WetBlocks(Spell sp) => Enumerable.Range(1, 400).Where(d => Climate.SpellAt(d) == sp).SelectMany(d => Enumerable.Range(0, 6).Select(b => Climate.At(ClimateZone.Heartland, d, b * 4f + 1f))).Count(k => k != WeatherKind.Clear);
            int Days(Spell sp) => spells.Count(x => x == sp);
            float wetShare = WetBlocks(Spell.Wet) / (6f * Days(Spell.Wet)), dryShare = WetBlocks(Spell.Dry) / (6f * Days(Spell.Dry));
            bool spellOk = Days(Spell.Wet) > 40 && Days(Spell.Dry) > 40 && Enumerable.Range(1, Constants.SpellDays).All(d => Climate.SpellAt(d) == Spell.Normal)
                && wetShare > dryShare + 0.3f && Climate.SpellAt(57) == Climate.SpellAt(57);
            Check(spellOk, "Weather: wet and dry spells run a few days each and lean the weather (the opening days are plain)", $"wet {Days(Spell.Wet)} days, {wetShare:P0} cloudy; dry {Days(Spell.Dry)} days, {dryShare:P0}", T);

            // ---- regional mixes over 60 days
            System.Collections.Generic.List<(WeatherKind k, float hour)> Mix(ClimateZone z) =>
                Enumerable.Range(1, 60).SelectMany(d => Enumerable.Range(0, 24).Select(h => (Climate.At(z, d, h + 0.5f), h + 0.5f))).ToList();
            var ice = Mix(ClimateZone.IceRange); var reach = Mix(ClimateZone.Reach); var coast = Mix(ClimateZone.AzureCoast); var lakes = Mix(ClimateZone.NorthLakes);
            var all = System.Enum.GetValues<ClimateZone>().Where(z => z != ClimateZone.Indoors).SelectMany(Mix).ToList();
            bool iceOk = ice.Any(x => x.k == WeatherKind.Snow) && ice.Any(x => x.k == WeatherKind.Blizzard) && !ice.Any(x => x.k is WeatherKind.Rain or WeatherKind.Heat or WeatherKind.Storm);
            bool heatOk = reach.Any(x => x.k == WeatherKind.Heat) && all.Where(x => x.k == WeatherKind.Heat).All(x => x.hour >= 10f && x.hour < 17f)
                && !Mix(ClimateZone.Heartland).Any(x => x.k == WeatherKind.Heat) && !lakes.Any(x => x.k is WeatherKind.Snow or WeatherKind.Blizzard or WeatherKind.Heat);
            bool stormy = reach.Count(x => x.k == WeatherKind.Storm) > Mix(ClimateZone.Heartland).Count(x => x.k == WeatherKind.Storm)
                && lakes.Count(x => x.k == WeatherKind.Fog) > Mix(ClimateZone.Heartland).Count(x => x.k == WeatherKind.Fog);
            Check(iceOk && heatOk && stormy && coast.Any(x => x.k == WeatherKind.Storm),
                "Weather: each region has its own weather (ice snows, the Reach storms and bakes at midday, the lakes fog)",
                $"ice snow {ice.Count(x => x.k == WeatherKind.Snow)} blizzard {ice.Count(x => x.k == WeatherKind.Blizzard)}; reach storm {reach.Count(x => x.k == WeatherKind.Storm)} heat {reach.Count(x => x.k == WeatherKind.Heat)}", T);

            // ---- fronts come from the west: the ice range's wet weather is Lucendra's two hours later
            int matches = 0, wet = 0;
            for (int d = 1; d <= 30; d++)
                for (int h = 0; h < 24; h += 4)
                {
                    var west = Climate.At(ClimateZone.IceRange, d, h + 1f);
                    if (!Climate.IsSnow(west)) continue;
                    wet++;
                    var city = Climate.Forecast(ClimateZone.Heartland, d, h + 1f, 2f);
                    if (city != WeatherKind.Clear) matches++;
                }
            Check(wet > 5 && matches == wet, "Weather: a front that snows on the ice range reaches Lucendra two hours later", $"{matches}/{wet}", T);

            // ---- intensity eases in at the start of a block
            float lowIn = -1f, fullIn = -1f;
            for (int d = 1; d <= 30 && lowIn < 0f; d++)
                for (int b = 0; b < 6; b++)
                {
                    float h0 = b * 4f;
                    if (Climate.At(ClimateZone.Heartland, d, h0 + 0.01f) != WeatherKind.Rain) continue;
                    if (b > 0 ? Climate.At(ClimateZone.Heartland, d, h0 - 0.1f) == WeatherKind.Rain : true) continue;
                    lowIn = Climate.IntensityAt(ClimateZone.Heartland, d, h0 + 0.05f);
                    fullIn = Climate.IntensityAt(ClimateZone.Heartland, d, h0 + 2f);
                    break;
                }
            Check(lowIn >= 0f && lowIn < 0.3f && Mathf.IsEqualApprox(fullIn, 1f), "Weather: rain eases in over half an hour", $"{lowIn:0.00} -> {fullIn:0.00}", T);

            // ---- the state: sight, sound, shelter, night
            var fog = Climate.State(WeatherKind.Fog, ClimateZone.Heartland, 1f, 1, 12f);
            var bliz = Climate.State(WeatherKind.Blizzard, ClimateZone.IceRange, 1f, 1, 12f);
            var storm = Climate.State(WeatherKind.Storm, ClimateZone.Reach, 1f, 1, 12f);
            var rain = Climate.State(WeatherKind.Rain, ClimateZone.Heartland, 1f, 1, 12f);
            var clear = Climate.State(WeatherKind.Clear, ClimateZone.Heartland, 0f, 1, 12f);
            int fullDay = Enumerable.Range(1, 30).First(d => SkyPath.Fullness(d, 0f) > 0.9f), newDay = Enumerable.Range(1, 30).First(d => SkyPath.Fullness(d, 0f) < 0.1f);
            var fullNight = Climate.State(WeatherKind.Clear, ClimateZone.Heartland, 0f, fullDay, 0f);
            var newNight = Climate.State(WeatherKind.Clear, ClimateZone.Heartland, 0f, newDay, 0f);
            bool sight = bliz.SightMult < fog.SightMult && fog.SightMult < rain.SightMult && rain.SightMult < 1f && clear.SightMult == 1f
                && newNight.SightMult < fullNight.SightMult && fullNight.SightMult < 1f;
            bool sound = storm.NoiseMask > rain.NoiseMask && rain.NoiseMask > 0f && clear.NoiseMask == 0f;
            bool shelter = storm.Shelter && bliz.Shelter && !rain.Shelter && !clear.Shelter && storm.Lightning && rain.Wet && bliz.Cold && !clear.Cold;
            Check(sight && sound && shelter, "Weather: foes see less in fog, blizzards and dark nights; rain hides steps; storms send folk to shelter",
                $"sight bliz {bliz.SightMult:0.00} fog {fog.SightMult:0.00} rain {rain.SightMult:0.00} new-moon night {newNight.SightMult:0.00} full {fullNight.SightMult:0.00}; mask storm {storm.NoiseMask:0.00}", T);

            // ---- foes: Binders hate rain and cold; Wardens ignore the sky
            bool foes = Climate.FoeSpeed("binder", rain) < 1f && Climate.FoeSpeed("binder", bliz) < 1f && Mathf.IsEqualApprox(Climate.FoeSpeed("binder", clear), 1f)
                && Mathf.IsEqualApprox(Climate.FoeSpeed("thrall_warden", bliz), 1f) && Climate.FoeSpeed("thrall", bliz) < 1f && Mathf.IsEqualApprox(Climate.FoeSpeed("thrall", rain), 1f);
            Check(foes, "Weather: a Binder flies slow in rain and cold; a Warden ignores the sky", $"binder rain {Climate.FoeSpeed("binder", rain):0.00}", T);

            // ---- events: Changed on a kind or zone change, Lightning on every strike
            WxAt(2, 12f);
            Weather.Active = true; Weather.Lead = P; Weather.ForcedZone = ClimateZone.Heartland; Weather.Forced = WeatherKind.Clear;
            int changes = 0; WeatherState last = default;
            System.Action<WeatherState, WeatherState> onCh = (a, b) => { changes++; last = b; };
            Weather.Changed += onCh;
            Weather.Tick(0.01f);
            Weather.ForcedZone = ClimateZone.IceRange; Weather.Forced = WeatherKind.Snow; Weather.Tick(0.01f);
            Weather.Tick(0.01f);
            Weather.Changed -= onCh;
            int strikesBefore = Weather.Strikes; Vector3 struck = Vector3.Zero;
            System.Action<Vector3> onL = at => struck = at;
            Weather.Lightning += onL;
            Remiris.Field.WeatherHooks.RequestSkyStrike(new Vector3(5f, 0f, 5f), 1f);
            Weather.Lightning -= onL;
            Check(changes == 1 && last.Zone == ClimateZone.IceRange && last.Kind == WeatherKind.Snow && Weather.Strikes == strikesBefore + 1 && struck == new Vector3(5f, 0f, 5f),
                "Weather: the AI director hears weather changes (once) and every lightning strike", $"changes {changes}", T);

            // ---- bodies: rain soaks, a blizzard chills, the open air cools the player
            await Place(new Vector3(-40f, 0.05f, 60f), 0f, 4);
            var foe = EnemyAI.Spawn(_main, "cultist", P.GlobalPosition + new Vector3(0f, 0.02f, 6f), 0f);
            await Frames(3);
            foe.Freeze_(true);
            Weather.Forced = WeatherKind.Blizzard; Weather.Tick(Constants.WeatherSoakEvery + 0.1f);
            bool chilled = foe.Host.Has(StatusIds.Chilled);
            float t0 = P.Temperature.Value;
            await Frames(90);
            float t1 = P.Temperature.Value;
            Weather.Forced = WeatherKind.Rain; Weather.ForcedZone = ClimateZone.Heartland; Weather.Tick(Constants.WeatherSoakEvery + 0.1f);
            bool soaked = foe.Host.Has(StatusIds.Wet) && Remiris.Field.WeatherHooks.Raining;
            float hearRain = Weather.HearMultAt(P.GlobalPosition), seeRain = Weather.SightMultAt(P.GlobalPosition);
            foe.QueueFree();
            P.Temperature.Set(Constants.BodyTempNeutral);
            Check(chilled && soaked && t1 < t0 - 0.05f && P.Temperature != null, "Weather: a blizzard chills foes and cools the player; rain soaks them",
                $"temp {t0:0.00} -> {t1:0.00}", T);
            Check(hearRain < 1f && seeRain < 1f, "Weather: rain cuts how far foes hear and see the player", $"hear x{hearRain:0.00} see x{seeRain:0.00}", T);

            // ---- the ground: snow is cold country and keeps ice, heat kindles, a blizzard ices open water
            ElementWorld.Reset();
            var g = ElementWorld.Grid;
            Weather.Forced = WeatherKind.Snow; ElementWorld.Step(0.1f);
            bool snowGround = g.ColdEverywhere && g.IceScale > 1.1f && g.CatchScale < 1f;
            Weather.Forced = WeatherKind.Heat; ElementWorld.Step(0.1f);
            bool heatGround = !g.ColdEverywhere && g.CatchScale > 1.3f && g.DryScale > 2f;
            Weather.Forced = WeatherKind.Blizzard; ElementWorld.Step(0.1f);
            bool windy = g.Wind.Length() > 0.9f;
            var pool = P.GlobalPosition + new Vector3(6f, 0f, 0f);
            ElementWorld.Paint(pool, new Vector2(4f, 4f), Surface.Water, outdoors: true);
            WxAt(2, 13f); Weather.Forced = WeatherKind.Blizzard; Weather.ForcedZone = ClimateZone.IceRange;
            int freezes = Weather.Freezes;
            Weather.Tick(Constants.WeatherFreezeEvery + 0.1f);
            var cell = g.At(pool);
            Check(snowGround && heatGround && windy && Weather.Freezes == freezes + 1 && cell is { Now: Surface.Ice },
                "Weather: snow keeps ice and damps fire, heat kindles, a blizzard blows hard and ices open water near the player",
                $"snow ice x{ElementWorld.ClimateFor(DayPart.Day, WeatherKind.Snow).ice:0.00}, heat catch x{ElementWorld.ClimateFor(DayPart.Day, WeatherKind.Heat).catchScale:0.00}, pool {cell?.Now}", T);
            ElementWorld.Reset();

            // ---- the sky: the sun crosses, the dusk light is the scene's own, the moons at night
            Weather.Forced = WeatherKind.Clear; Weather.ForcedZone = ClimateZone.Heartland;
            var sky = SkyDriver.Attach(_main, P);
            await Frames(2);
            WxAt(fullDay, 12f); sky.Apply(1f);
            var noonFrom = sky.SunFrom; float noonE = sky.SunEnergy;
            WxAt(fullDay, 8f); sky.Apply(1f);
            var morningFrom = sky.SunFrom;
            WxAt(fullDay, 19f); sky.Apply(1f);
            var dusk = sky.LookAt(19f);
            WxAt(fullDay, 0.5f); sky.Apply(1f);
            bool moons = sky.MoonShown && sky.FalseMoonShown && sky.SunEnergy < noonE * 0.3f && sky.SunFrom.Y > 0f
                && (sky.FalseMoonAt - GetViewport().GetCamera3D().GlobalPosition).Normalized().Z > 0.3f;   // the false moon hangs in the south
            bool sun = noonFrom.Y > 0.6f && morningFrom.X > 0.3f && morningFrom.Y > 0.1f && noonE > 1f;
            Weather.Forced = WeatherKind.Snow; sky.Apply(1f);
            bool snowing = sky.SnowFalling && !sky.RainFalling;
            Weather.Forced = WeatherKind.Storm; sky.Apply(1f);
            bool raining = sky.RainFalling && !sky.SnowFalling;
            Remiris.Field.WeatherHooks.RequestSkyStrike(P.GlobalPosition + new Vector3(30f, 0f, 0f), 1f);
            bool flash = sky.Flash > 0.9f;
            string moonInfo = $"true {sky.MoonShown} false {sky.FalseMoonShown}, light from {sky.SunFrom}";
            sky.QueueFree();
            await Frames(2);
            Check(sun, "Sky: the sun rises in the east and stands high at noon", $"8:00 from {morningFrom}, noon from {noonFrom}", T);
            Check(dusk.energy > 0.25f && dusk.sun.R > dusk.sun.B, "Sky: at 19:00 the light is the warm dusk signature", $"{dusk.sun} x{dusk.energy:0.00}", T);
            Check(moons, "Sky: at night both moons show and the light comes from above (the false moon in the south)", moonInfo, T);
            Check(snowing && raining && flash, "Sky: snow falls in snow, rain in a storm, and lightning flashes the sky", "", T);
            await WeatherEventChecks(T);
        }
        finally
        {
            Climate.SpellsOn = true;
            Weather.Reset(); CityClock.Reset(); CityClock.StartOverride = keepStart;
            ElementWorld.AutoStep = keepAuto; ElementWorld.Reset();
            P.Temperature?.Set(Constants.BodyTempNeutral);
        }
    }

    async Task WeatherEventChecks(string T)
    {
        // the Reach's dry thunder and the whiteout
        var dry = Climate.State(WeatherKind.Storm, ClimateZone.Reach, 1f, 1, 14f);
        var white = Climate.State(WeatherKind.Blizzard, ClimateZone.IceRange, 1f, 1, 14f);
        Check(!dry.Wet && dry.Lightning && Climate.State(WeatherKind.Storm, ClimateZone.Heartland, 1f, 1, 14f).Wet && white.SightMult <= Constants.WhiteoutSight + 0.001f,
            "Weather: the Reach's storms are dry thunder; a full blizzard is a whiteout", $"whiteout sight {white.SightMult:0.00}", T);

        Weather.Reset(); ElementWorld.Reset(); Climate.MapNode = null;
        WxAt(3, 23f);
        Weather.Active = true; Weather.Lead = P;
        var started = new System.Collections.Generic.List<WeatherEvent>(); var ended = new System.Collections.Generic.List<WeatherEvent>();
        System.Action<WeatherEvent> onS = started.Add, onE = ended.Add;
        WeatherEvents.Started += onS; WeatherEvents.Ended += onE;
        var root = new Node3D { Name = "WeatherEventsTest" };
        AddChild(root);
        try
        {
            await Place(new Vector3(-40f, 0.05f, 60f), 0f, 4);
            var p = P.GlobalPosition;
            // fog ambush at night in the north lakes, then a whiteout in the ice range (the ambush ends)
            Weather.ForcedZone = ClimateZone.NorthLakes; Weather.Forced = WeatherKind.Fog; Weather.Tick(0.6f);
            bool fog = WeatherEvents.Find(WeatherEventKind.FogAmbush) is { } fe && fe.Zone == ClimateZone.NorthLakes && started.Count == 1;
            Weather.ForcedZone = ClimateZone.IceRange; Weather.Forced = WeatherKind.Blizzard; Weather.Tick(0.6f);
            bool whiteout = WeatherEvents.Find(WeatherEventKind.Whiteout) != null && WeatherEvents.Find(WeatherEventKind.FogAmbush) == null && ended.Any(e => e.Kind == WeatherEventKind.FogAmbush);
            Check(fog && whiteout, "Weather events: a night fog ambush starts and ends; a whiteout follows in the ice range", string.Join(", ", started.Select(e => e.Id)), T);

            // storm surge on the coast: soaks, douses and slows foes in the shore band
            var foe = EnemyAI.Spawn(_main, "cultist", p + new Vector3(0f, 0.02f, 6f), 0f);
            await Frames(3);
            foe.Freeze_(true);
            Weather.ForcedZone = ClimateZone.AzureCoast; Weather.Forced = WeatherKind.Storm; Weather.Tick(0.6f); Weather.Tick(1.1f);
            bool surge = WeatherEvents.Find(WeatherEventKind.StormSurge) != null && WeatherEvents.InSurge(foe.GlobalPosition) && foe.Host.Has(StatusIds.Wet)
                && Weather.FoeSpeed("cultist", foe.GlobalPosition) < 1f;
            foe.QueueFree();
            Check(surge, "Weather events: a coast storm surge soaks and slows foes on the shore", $"foe speed x{Weather.FoeSpeed("cultist", p):0.00}", T);

            // the Reach: dry lightning and a heat-wave brushfire light the grass round the player
            ElementWorld.Paint(p + new Vector3(0f, 0f, 25f), new Vector2(30f, 12f), Surface.Grass, outdoors: true);
            Weather.ForcedZone = ClimateZone.Reach; Weather.Forced = WeatherKind.Storm; Weather.Tick(0.6f);
            int strikes = Weather.Strikes;
            Weather.Tick(30f);
            for (int i = 0; i < 10; i++) ElementWorld.Step(0.1f);
            bool dryFire = WeatherEvents.Find(WeatherEventKind.DryLightning) != null && Weather.Strikes > strikes && !Remiris.Field.WeatherHooks.Raining && ElementWorld.Grid.BurningCount > 0;
            ElementWorld.Reset();
            ElementWorld.Paint(p + new Vector3(0f, 0f, 25f), new Vector2(30f, 12f), Surface.Grass, outdoors: true);
            WxAt(3, 13f);
            Weather.Forced = WeatherKind.Heat; Weather.Tick(0.6f); Weather.Tick(80f);
            for (int i = 0; i < 10; i++) ElementWorld.Step(0.1f);
            bool heatFire = WeatherEvents.Find(WeatherEventKind.Brushfire) != null && ElementWorld.Grid.BurningCount > 0;
            Check(dryFire && heatFire, "Weather events: the Reach's dry lightning and heat waves start grass fires near the player", $"fires {WeatherEvents.Fires}", T);

            // an ice bridge: a blizzard freezes the Crowns pond (map placed at the world origin here)
            ElementWorld.Reset();
            Climate.MapNode = root;
            var pond = WeatherEvents.Ponds.First(q => q.Id == "crowns_pond");
            var pondAt = new Vector3(pond.Map.X, p.Y, pond.Map.Y);
            ElementWorld.Paint(pondAt, new Vector2(20f, 20f), Surface.Water, outdoors: true);
            Weather.ForcedZone = null; Weather.Forced = WeatherKind.Blizzard; int bridges = WeatherEvents.Bridges;
            Weather.Tick(0.6f);
            bool bridge = WeatherEvents.Active.Any(e => e.Kind == WeatherEventKind.IceBridge && e.Id.StartsWith("ice_crowns_pond")) && WeatherEvents.Bridges > bridges
                && ElementWorld.Grid.At(pondAt) is { Now: Surface.Ice };
            Weather.Active = false; Weather.Tick(0.1f);
            bool allEnded = WeatherEvents.Active.Count == 0 && ended.Count >= started.Count;
            Check(bridge && allEnded, "Weather events: a blizzard freezes a cold pond into an ice bridge; every event ends when weather stops", $"started {started.Count} ended {ended.Count}", T);
        }
        finally
        {
            WeatherEvents.Started -= onS; WeatherEvents.Ended -= onE;
            Climate.MapNode = null; root.QueueFree();
            Weather.Reset(); ElementWorld.Reset();
        }
    }
}
