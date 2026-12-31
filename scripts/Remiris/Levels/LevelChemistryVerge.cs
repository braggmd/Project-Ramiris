using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.World;

namespace Remiris.Levels;

/// <summary>v9 world chemistry in the Verge (12/04): the raid cycle's fires, the weather's road hazards and the
/// Rabbit Folk valley's dry stores, on top of LevelChemistryWorld.
/// - A raided settlement (the raid night) has every third house burning when the region opens: Aqua and rain put them
///   out, and a settlement whose fires all go out before they burn down is written down (ws.settle.&lt;id&gt;.doused = the
///   day; the raid cycle can read it). Thralls and raiders don't fight fires.
/// - A burned settlement smoulders: the black frames stand on ash, and three ember beds sit among them. In a wind with no
///   rain an ember bed throws a spark downwind now and then, so the dry grass round a burned settlement can catch days
///   after the raid. Wet ground (rain or an Aqua cast) puts a bed out for good.
/// - Road hazards: every HazardGap seconds on the Verge's roads (never in the city), the weather can put one in the road
///   ahead: a storm's struck tree burning by the road; in a dry spell with wind, a grass fire running toward the road;
///   rain's flooded ford across it (Volt in a storm makes it live); snow's iced stretch (Pyre thaws it); a gale's fallen
///   bough across it (Pyre burns it, Thrum breaks it). <see cref="BurnRisk"/> answers how ready the land is to burn.
/// - The Rabbit Folk valley: the Listener posts are thatched with straw, the outer runs carry dry winter grass, and the
///   Warren's winter hay is stacked by the burrow mouth. Fire within a post's hearing gives a sneak away, gusts carry
///   embers along the runs, and burnt hay is written down (ws.rf.hay.burned = stacks lost; the story thread decides what
///   the Warren does about it). All numbers PROTOTYPE.</summary>
public partial class LevelChemistry
{
    public static float HazardGap = 150f, HazardAhead = 40f, SmoulderRate = 0.05f;   // PROTOTYPE
    public sealed class Smoulder { public string Settle = ""; public Vector3 At; public bool Out; }
    public readonly List<Smoulder> Smoulders = new();
    public readonly Dictionary<string, List<Breakable>> RaidFires = new();
    /// <summary>The raid fire's glow (RegionKit's Fire_&lt;id&gt;_&lt;i&gt; stealth light) for each burning house: it goes out with the fire.</summary>
    public readonly Dictionary<Breakable, OmniLight3D> RaidLights = new();
    public readonly List<Breakable> Hay = new(), Thatch = new();
    public int SmoulderSparks { get; private set; }
    public int HazardsRun { get; private set; }
    public string LastHazard { get; private set; } = "";
    public Vector3 LastHazardAt { get; private set; }
    /// <summary>Tests: force the next road hazard's weather word, or null to read the weather.</summary>
    public static string HazardWeatherOverride;
    float _vergeT, _hazardT = 60f;
    readonly Random _vergeRng = new(5150);

    void Verge(RegionKit k)
    {
        foreach (var st in k.Settlements)
        {
            if (st.State == "raided")
            {
                var fires = new List<Breakable>();
                for (int i = 0; i < st.Houses.Count; i += 3)
                    if (ElementWorld.FindBreakable(st.Houses[i]) is { Broken: false } b)
                    {
                        b.Ignite(Level); fires.Add(b);
                        if (k.GetNodeOrNull<OmniLight3D>($"Fire_{st.Id}_{i}") is { } glow) RaidLights[b] = glow;
                    }
                RaidFires[st.Id] = fires;
            }
            else if (st.State == "burned")
            {
                for (int i = 0; i < st.Houses.Count; i++)
                {
                    var h = st.Houses[i];
                    var foot = h.GlobalPosition with { Y = h.GlobalPosition.Y - h.Size.Y * 0.5f + 0.02f };
                    ElementWorld.Paint(foot, new Vector2(h.Size.X + 2f, h.Size.Z + 2f), Surface.Ash, true);
                    if (i < 3) Smoulders.Add(new Smoulder { Settle = st.Id, At = foot });
                }
            }
        }
        if (k is WarrenKit w) Warren(w);
    }

    void Warren(WarrenKit w)
    {
        foreach (var post in w.FindChildren("ListenerPost_*", "", true, false).OfType<Node3D>())
        {
            var t = Add(post, StructMat.Cloth, owned: false, hp: 30f);
            t.Broke += _ => { if (IsInstanceValid(w)) w.Alarm(); };   // a post's thatch burnt or knocked down: they know
            Thatch.Add(t);
        }
        if (w.FindChild("RunsRailW", true, false) is Node3D a && w.FindChild("RunsRailE", true, false) is Node3D b)
        {
            var c = (a.GlobalPosition + b.GlobalPosition) * 0.5f;
            float width = Mathf.Max(2f, a.GlobalPosition.DistanceTo(b.GlobalPosition) - 2f);
            for (float z = -76f; z <= 76f; z += 8f)
                ElementWorld.Paint(c + Level.GlobalBasis * new Vector3(0, 0.02f - c.Y + Level.GlobalPosition.Y, z), new Vector2(width, 8f), Surface.Brush, true);
        }
        for (int i = 0; i < 4; i++)
        {
            var stack = new CsgBox3D { Name = $"WarrenHay_{i}", Size = new Vector3(2f, 1.6f, 2f), UseCollision = true };
            w.AddChild(stack);
            stack.GlobalPosition = w.BurrowAt + Level.GlobalBasis * new Vector3(-6f + i * 4f, 0.8f, 10f);
            if (WarrenKit.LookOn && Remiris.Art.ProxyArt.On)
            {   // under the box, so a stack that burns takes its look with it
                Remiris.Art.PlazaDress.Hide(stack); var m = new Remiris.Art.Mason(370 + i); Remiris.Art.WarrenLook.Hay(m); m.Build(stack, 160f).Position = Vector3.Down * 0.8f;
            }
            var hay = Add(stack, StructMat.Cloth, owned: false, hp: 30f);
            hay.Broke += _ => WorldState.Set("rf.hay.burned", Hay.Count(h => h.Broken));
            Hay.Add(hay);
        }
    }

    void VergeTick(RegionKit k, float d)
    {
        if ((_vergeT += d) >= 1f)
        {
            float step = _vergeT; _vergeT = 0f;
            long t0 = Remiris.Playtest.FrameCost.Begin();
            SmoulderStep(step);
            foreach (var (b, glow) in RaidLights)   // a doused or burned-out house stops lighting the yard (stealth reads it)
                if (IsInstanceValid(glow) && glow.Visible != (IsInstanceValid(b) && b.Burning && !b.Broken)) glow.Visible = !glow.Visible;
            foreach (var (id, fires) in RaidFires)
                if (fires.Count > 0 && fires.All(f => !f.Burning) && fires.Any(f => !f.Broken) && WorldState.Get($"settle.{id}.doused").Length == 0)
                    WorldState.Set($"settle.{id}.doused", CityClock.Day);
            if (k is WarrenKit w) WarrenFire(w);
            RoadEventWorld();
            Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Elements, t0);
        }
        if (!Weather.Active || HazardGap <= 0f || Remiris.Systems.RoadEvents.Live.Length > 0 || (_hazardT -= d) > 0f) return;
        _hazardT = HazardGap * (0.7f + 0.6f * (float)_vergeRng.NextDouble());
        var p = Level.Player;
        if (p == null || !IsInstanceValid(p)) return;
        var local = Level.ToLocal(p.GlobalPosition);
        if (Mathf.Max(Mathf.Abs(local.X), Mathf.Abs(local.Z)) < 600f) return;   // never in the city
        if (RoadAhead(k, p.GlobalPosition + -p.GlobalBasis.Z * HazardAhead, 60f) is { } at) RoadHazard(HazardFor(), at);
    }

    /// <summary>Ember beds: wet ground puts one out for good; in a wind with no rain it throws a spark downwind.</summary>
    public void SmoulderStep(float seconds)
    {
        var wind = ElementWorld.Grid.Wind;
        foreach (var s in Smoulders.Where(s => !s.Out))
        {
            if (ElementWorld.Raining || ElementWorld.Grid.In(s.At, 1.5f).Any(c => c.Wet > 0f || c.Now == Surface.Water)) { s.Out = true; continue; }
            if (wind.Length() < ElementTuning.EmberWind) continue;
            float chance = SmoulderRate * seconds * (wind.Length() / ElementTuning.EmberWind) * ElementWorld.Grid.CatchScale;
            if (_vergeRng.NextDouble() >= chance) continue;
            var dir = wind.Normalized();
            float reach = 5f + 6f * (float)_vergeRng.NextDouble();
            ElementWorld.ApplyStimulusAt(s.At + new Vector3(dir.X, 0f, dir.Y) * reach, Stimulus.Heat, 1f, 1f, Level);
            SmoulderSparks++;
        }
    }

    /// <summary>How ready the land is to burn here (0 = it won't, 1 = tinder): fuel underfoot, the drought, the wind, no
    /// rain, no dew. For the HUD, rumours and AI.</summary>
    public static float BurnRisk(Vector3 at)
    {
        var c = ElementWorld.CellAt(at) ?? ElementWorld.CellAt(at + Vector3.Down * 0.3f);
        if (c == null || c.Now is not (Surface.Grass or Surface.Brush or Surface.Planks or Surface.Cloth) || ElementWorld.Raining || c.Wet > 0f) return 0f;
        float fuel = c.Now == Surface.Brush ? 0.6f : 0.45f;
        float wind = Mathf.Clamp(ElementWorld.Grid.Wind.Length() / (ElementTuning.EmberWind * 2f), 0f, 1f);
        return Mathf.Clamp(fuel * ElementWorld.Grid.CatchScale * (1f - ElementWorld.Grid.Dew * 0.5f) + wind * 0.3f, 0f, 1f);
    }

    /// <summary>The weather word for the next road hazard ("" = none fits).</summary>
    public string HazardFor()
    {
        if (HazardWeatherOverride != null) return HazardWeatherOverride;
        return Weather.Now switch
        {
            WeatherKind.Storm => "storm",
            WeatherKind.Rain => "rain",
            WeatherKind.Snow or WeatherKind.HeavySnow or WeatherKind.Blizzard or WeatherKind.Flurry or WeatherKind.Sleet => "snow",
            WeatherKind.Gale => ElementWorld.Grid.CatchScale >= 1.2f ? "dry_wind" : "gale",
            WeatherKind.Clear or WeatherKind.Heat when ElementWorld.Grid.CatchScale >= 1.2f && ElementWorld.Grid.Wind.Length() >= ElementTuning.EmberWind => "dry_wind",
            _ => "",
        };
    }

    /// <summary>The nearest point on a road within reach of a point, or null.</summary>
    public static Vector3? RoadAhead(RegionKit k, Vector3 near, float reach)
    {
        Vector3? best = null; float bd = reach;
        foreach (var road in k.Roads)
            for (int i = 0; i + 1 < road.Count; i++)
            {
                var a = road[i]; var b = road[i + 1]; var ab = b - a;
                float t = Mathf.Clamp((near - a).Dot(ab) / Mathf.Max(0.001f, ab.LengthSquared()), 0f, 1f);
                var q = a + ab * t; float dd = (q with { Y = near.Y }).DistanceTo(near);
                if (dd < bd) { bd = dd; best = q; }
            }
        return best;
    }

    /// <summary>Put the weather's hazard in the road at a point. Returns the hazard's name ("" for none).</summary>
    public string RoadHazard(string weather, Vector3 at)
    {
        string kind = weather switch { "storm" => "struck_tree", "dry_wind" => "grass_fire", "rain" => "flooded_ford", "snow" => "iced_road", "gale" => "fallen_bough", _ => "" };
        if (kind.Length == 0) return "";
        at.Y += 0.02f;
        var side = Level.GlobalBasis.X;
        switch (kind)
        {
            case "struck_tree":
            {
                var tree = HazardBox("StruckTree", at + side * 5f + Vector3.Up * 4f, new Vector3(1f, 8f, 1f));
                ElementWorld.Paint(at + side * 5f, new Vector2(8f, 8f), Surface.Brush, true);
                Add(tree, StructMat.Timber, owned: false, hp: 80f).Ignite(Level);
                break;
            }
            case "grass_fire":
            {
                var wind = ElementWorld.Grid.Wind; var down = wind.LengthSquared() > 0.01f ? new Vector3(wind.X, 0, wind.Y).Normalized() : side;
                var start = at - down * 14f;
                ElementWorld.Paint(at - down * 7f, new Vector2(16f, 16f), Surface.Grass, true);
                for (int i = -2; i <= 2; i++) ElementWorld.ApplyStimulusAt(start + down.Cross(Vector3.Up) * (i * 2.5f) + down * 1f, Stimulus.Heat, 1.2f, 1f, Level);
                break;
            }
            case "flooded_ford": ElementWorld.Paint(at, new Vector2(8f, 8f), Surface.Water, true); break;
            case "iced_road": ElementWorld.Paint(at, new Vector2(6f, 10f), Surface.Ice, true); break;
            case "fallen_bough":
                Add(HazardBox("FallenBough", at + Vector3.Up * 0.5f, new Vector3(7f, 1f, 1f)), StructMat.Timber, owned: false, hp: 40f);
                break;
        }
        HazardsRun++; LastHazard = kind; LastHazardAt = at;
        return kind;
    }

    /// <summary>The road events' weather events (Systems/RoadEvents, quests thread) get their world: Lightning in the hay
    /// and the grassfire really burn, the flooded ford is water, the snowbound sledge sits on ice. A fire event whose fire
    /// is all out (Aqua, Hoarfrost, rain, a firebreak) is doused through <see cref="Remiris.Systems.RoadEvents.Douse"/>.</summary>
    public static readonly Dictionary<string, string> RoadEventHazard = new()
    {
        ["storm_fire"] = "storm", ["dry_grassfire"] = "dry_wind", ["flooded_ford"] = "rain", ["snow_stranded"] = "snow",
    };
    string _roadLive = "";
    bool _roadLit;
    public string RoadEventStaged { get; private set; } = "";

    public void RoadEventWorld()
    {
        string live = Remiris.Systems.RoadEvents.Live;
        if (live != _roadLive)
        {
            _roadLive = live; _roadLit = false; RoadEventStaged = "";
            if (live.Length > 0 && RoadEventHazard.TryGetValue(live, out var weather)) RoadEventStaged = RoadHazard(weather, Remiris.Systems.RoadEvents.LiveAt);
            return;
        }
        if (live.Length == 0 || RoadEventStaged is not ("struck_tree" or "grass_fire")) return;
        var at = Remiris.Systems.RoadEvents.LiveAt;
        bool burning = ElementWorld.Grid.In(at, 18f).Any(c => c.Burning) || Breakable.All.Any(b => b.Burning && b.DistanceTo(at) <= 18f);
        if (burning) _roadLit = true;
        else if (_roadLit && Remiris.Systems.RoadEvents.Douse(at)) RoadEventStaged = "";
    }

    CsgBox3D HazardBox(string name, Vector3 at, Vector3 size)
    {
        var box = new CsgBox3D { Name = name, Size = size, UseCollision = true };
        Level.AddChild(box);
        box.GlobalPosition = at;
        return box;
    }

    /// <summary>Fire within a Listener post's hearing gives a sneak away.</summary>
    void WarrenFire(WarrenKit w)
    {
        if (w.Heard) return;
        foreach (var post in w.Posts)
            if (ElementWorld.Grid.In(post, w.Hear * 0.5f).Any(c => c.Burning) || Thatch.Concat(Hay).Any(b => b.Burning && b.DistanceTo(post) <= w.Hear))
            { w.Alarm(); return; }
    }
}
