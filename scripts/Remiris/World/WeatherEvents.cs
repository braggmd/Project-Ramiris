using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.Shared;

namespace Remiris.World;

public enum WeatherEventKind { StormSurge, IceBridge, FogAmbush, DryLightning, Brushfire, Whiteout }

/// <summary>One weather-driven moment in the world. Id is stable for the event's whole life (kind, zone, place and
/// weather block), so the AI director can remember what it already used. At is in world space; Radius in metres;
/// Strength 0..1 follows the weather's intensity at the start. EndsAtMinute is when the weather block that caused it ends
/// (CityClock.Minutes); the next block may carry it on under a new Id.</summary>
public sealed record WeatherEvent(string Id, WeatherEventKind Kind, ClimateZone Zone, Vector3 At, float Radius, float Strength, int StartMinute, int EndsAtMinute);

/// <summary>v9 weather (DRAFT, 12/04): weather-driven world events, for the AI director and the living world.
/// This side does the world's part; who reacts and who spawns is the director's (AI thread):
///  * StormSurge: a storm on the Azure coast floods the shore band (SurgeBand inland of the coast line): bodies in it
///    are soaked and burning ones doused, foes wade it slow, fire on the ground there goes out;
///  * IceBridge: a blizzard, or snow at night, over a pond in cold country freezes it solid to cross until the thaw;
///  * FogAmbush: thick fog at night or dawn (north lakes, canopy, Heartland, Crowns, coast): a window for foes to close
///    unseen. Raised only;
///  * DryLightning: the Reach's dry thunder strikes dry brush near the players and starts grass fires;
///  * Brushfire: a heat wave in the Reach lights dry brush near a player now and then;
///  * Whiteout: a blizzard at full strength (foes' sight falls to WhiteoutSight). Raised only.
/// Everything follows the clock and the weather tables, so it is the same on a reload. All numbers PROTOTYPE [GUESS].</summary>
public static class WeatherEvents
{
    public static event Action<WeatherEvent> Started;
    public static event Action<WeatherEvent> Ended;
    public static readonly List<WeatherEvent> Active = new();
    public static int Count(WeatherEventKind k) => Active.Count(e => e.Kind == k);
    public static WeatherEvent Find(WeatherEventKind k) { foreach (var e in Active) if (e.Kind == k) return e; return null; }   // a loop: foes ask every frame
    public static int StartedTotal { get; private set; }
    public static int Bridges { get; private set; }
    public static int Fires { get; private set; }

    // ------------------------------------------------------------------ places on the map
    public readonly record struct Pond(string Id, Vector2 Map, float R);
    static List<Pond> _ponds;
    static float _coastZ = 2100f;
    public static IReadOnlyList<Pond> Ponds { get { Load(); return _ponds; } }
    public static float CoastZ { get { Load(); return _coastZ; } }

    static void Load()
    {
        if (_ponds != null) return;
        _ponds = new List<Pond>();
        try
        {
            using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://data/levels/world_blockout.json"));
            var region = doc.RootElement.GetProperty("region");
            if (region.TryGetProperty("coastZ", out var cz)) _coastZ = cz.GetSingle();
            foreach (var w in region.GetProperty("water").EnumerateArray())
                if (w.TryGetProperty("r", out var r) && w.TryGetProperty("at", out var at))
                    _ponds.Add(new Pond(w.GetProperty("id").GetString(), new Vector2(at[0].GetSingle(), at[1].GetSingle()), r.GetSingle()));
        }
        catch (Exception e) { GD.PrintErr("[weather] world_blockout water: " + e.Message); }
    }

    static Vector3 World(Vector2 map, float y = 0f) => Climate.MapNode != null && GodotObject.IsInstanceValid(Climate.MapNode) && Climate.MapNode.IsInsideTree()
        ? Climate.MapNode.ToGlobal(new Vector3(map.X, y, map.Y)) : new Vector3(map.X, y, map.Y);

    // ------------------------------------------------------------------ what the sky calls for now
    static (WeatherKind k, float i) Sky(ClimateZone z)
    {
        if (Weather.ForcedZone is ClimateZone fz && fz != z) return (WeatherKind.Clear, 0f);
        if (Weather.Forced is WeatherKind f) return (f, f == WeatherKind.Clear ? 0f : 1f);
        return (Climate.At(z, CityClock.Day, CityClock.Hour), Climate.IntensityAt(z, CityClock.Day, CityClock.Hour));
    }

    static int End(ClimateZone z) => Mathf.RoundToInt(((Block(z) + 1) * Constants.WeatherBlockHours - Climate.FrontLead(z)) * 60f);
    static int Block(ClimateZone z) => Mathf.FloorToInt(((CityClock.Day - 1) * 24f + CityClock.Hour + Climate.FrontLead(z)) / Constants.WeatherBlockHours);

    static IEnumerable<Node3D> Players()
    {
        var lead = Weather.Lead;
        if (lead == null || !GodotObject.IsInstanceValid(lead) || !lead.IsInsideTree()) yield break;
        yield return lead;
        foreach (var n in lead.GetTree().GetNodesInGroup("player"))
            if (n is Node3D p && p != lead && p.IsInsideTree()) yield return p;
    }

    static List<WeatherEvent> Wanted(in WeatherState s)
    {
        var want = new List<WeatherEvent>();
        var lead = Weather.Lead;
        if (lead == null || !GodotObject.IsInstanceValid(lead) || !lead.IsInsideTree()) return want;
        var lp = lead.GlobalPosition;
        int minute = CityClock.Minutes;
        // the coast: a storm surge along the whole shore (placed off the lead player's stretch of it)
        var (coastK, coastI) = Sky(ClimateZone.AzureCoast);
        if (coastK == WeatherKind.Storm && coastI > 0.4f && (s.Zone == ClimateZone.AzureCoast || Climate.MapNode != null))
        {
            var m = Climate.ToMap(lp);
            var at = m is Vector2 mm ? World(new Vector2(Mathf.Clamp(mm.X, -1500f, 1700f), CoastZ - Constants.SurgeBand * 0.5f), lp.Y) : lp;
            want.Add(new WeatherEvent($"surge_{Block(ClimateZone.AzureCoast)}", WeatherEventKind.StormSurge, ClimateZone.AzureCoast, at, Constants.SurgeBand, coastI, minute, End(ClimateZone.AzureCoast)));
        }
        // ice bridges: ponds in cold country under a blizzard, or snow at night
        if (Climate.MapNode != null) foreach (var p in Ponds)   // ponds only exist on the open world's map
        {
            var z = Climate.ZoneOnMap(p.Map.X, p.Map.Y);
            if (!(Climate.ColdZone(z) || z == ClimateZone.Crowns)) continue;
            var (k, i) = Sky(z);
            bool night = CityClock.Part is DayPart.Night or DayPart.Dawn;
            if (Climate.IsDeepSnow(k) && i > 0.3f || Climate.IsSnow(k) && night && i > 0.3f)
                want.Add(new WeatherEvent($"ice_{p.Id}_{Block(z)}", WeatherEventKind.IceBridge, z, World(p.Map, lp.Y), p.R, i, minute, End(z)));
        }
        // the lead player's own sky
        if (s.Kind == WeatherKind.Fog && s.Intensity >= 0.6f && s.Part is DayPart.Night or DayPart.Dawn
            && s.Zone is ClimateZone.NorthLakes or ClimateZone.Canopy or ClimateZone.Heartland or ClimateZone.Crowns or ClimateZone.AzureCoast)
            want.Add(new WeatherEvent($"fog_{s.Zone}_{Block(s.Zone)}", WeatherEventKind.FogAmbush, s.Zone, lp, 60f, s.Intensity, minute, End(s.Zone)));
        if (Climate.DryStorm(s.Kind, s.Zone) && s.Intensity > 0.3f)
            want.Add(new WeatherEvent($"dry_{s.Zone}_{Block(s.Zone)}", WeatherEventKind.DryLightning, s.Zone, lp, 45f, s.Intensity, minute, End(s.Zone)));
        if (s.Kind == WeatherKind.Heat && s.Intensity > 0.6f && s.Zone == ClimateZone.Reach)
            want.Add(new WeatherEvent($"heat_{s.Zone}_{Block(s.Zone)}", WeatherEventKind.Brushfire, s.Zone, lp, 40f, s.Intensity, minute, End(s.Zone)));
        if (s.Kind == WeatherKind.Blizzard && s.Intensity >= Constants.WhiteoutIntensity)
            want.Add(new WeatherEvent($"white_{s.Zone}_{Block(s.Zone)}", WeatherEventKind.Whiteout, s.Zone, lp, 0f, s.Intensity, minute, End(s.Zone)));
        return want;
    }

    // ------------------------------------------------------------------ running them
    static float _scanT, _strikeT, _fireT, _surgeT, _iceT;
    static readonly Random _rng = new(5150);

    public static void Tick(float dt, in WeatherState s)
    {
        if (!Weather.Active) { EndAll(); return; }
        if ((_scanT -= dt) <= 0f)
        {
            _scanT = 0.5f;
            var want = Wanted(s);
            foreach (var e in Active.Where(a => want.All(w => w.Id != a.Id)).ToList()) { Active.Remove(e); Ended?.Invoke(e); }
            foreach (var w in want.Where(w => Active.All(a => a.Id != w.Id)))
            {
                Active.Add(w); StartedTotal++;
                if (w.Kind == WeatherEventKind.IceBridge) Freeze(w);
                Started?.Invoke(w);
            }
        }
        if (Active.Count == 0) return;
        if (Find(WeatherEventKind.StormSurge) != null && (_surgeT -= dt) <= 0f) { _surgeT = 1f; Surge(); }
        if (Count(WeatherEventKind.IceBridge) > 0 && (_iceT -= dt) <= 0f) { _iceT = 30f; foreach (var e in Active.Where(a => a.Kind == WeatherEventKind.IceBridge).ToList()) Freeze(e); }
        if (Find(WeatherEventKind.DryLightning) != null && (_strikeT -= dt) <= 0f) { _strikeT = Constants.DryLightningEvery * (0.6f + 0.8f * (float)_rng.NextDouble()); DryStrike(); }
        if (Find(WeatherEventKind.Brushfire) != null && (_fireT -= dt) <= 0f) { _fireT = Constants.BrushfireEvery * (0.6f + 0.8f * (float)_rng.NextDouble()); Brushfire(); }
    }

    static void EndAll()
    {
        if (Active.Count == 0) return;
        foreach (var e in Active.ToList()) { Active.Remove(e); Ended?.Invoke(e); }
    }

    /// <summary>Is this point in the storm surge's flood band right now?</summary>
    public static bool InSurge(Vector3 at)
    {
        if (Find(WeatherEventKind.StormSurge) == null) return false;
        if (Climate.ToMap(at) is Vector2 m) return Climate.ZoneOnMap(m.X, m.Y) == ClimateZone.AzureCoast && m.Y >= CoastZ - Constants.SurgeBand;
        return Weather.ForcedZone == ClimateZone.AzureCoast;   // no map (staging, tests): the whole forced coast is the shore
    }

    static void Surge()
    {
        foreach (var h in StatusHost.All.ToList())
        {
            if (!GodotObject.IsInstanceValid(h) || h.Body == null || !h.Body.IsInsideTree() || !InSurge(h.Body.GlobalPosition)) continue;
            if (h.Has(StatusIds.Burn)) FieldChemistry.Douse(h);
            else if (h.Living && !h.Has(StatusIds.Wet)) h.SetTimed(StatusIds.Wet, 1, ElementTuning.WetSeconds);
        }
        foreach (var p in Players())
            if (InSurge(p.GlobalPosition)) ElementWorld.ApplyStimulusAt(p.GlobalPosition, Stimulus.Wet, 1.2f, 18f);
    }

    static void Freeze(WeatherEvent e)
    {
        float side = e.Radius * 1.42f;   // the square round the pond
        if (ElementWorld.Grid.FreezeRect(e.At, new Vector2(side, side), Constants.IceBridgeSeconds) > 0) Bridges++;
    }

    /// <summary>A dry fuel cell 12-45 m from a player that is not burning yet, or null.</summary>
    static ElementCell Fuel(Vector3 near, float min, float max)
    {
        var cells = ElementWorld.Grid.In(near, max).Where(c => c.Outdoors && Stimuli.Flammable(c.Now) && !c.Burning && !c.IsWet
            && (c.Center with { Y = 0 }).DistanceTo(near with { Y = 0 }) >= min).ToList();
        return cells.Count == 0 ? null : cells[_rng.Next(cells.Count)];
    }

    static void DryStrike()
    {
        var ps = Players().ToList();
        if (ps.Count == 0) return;
        var p = ps[_rng.Next(ps.Count)].GlobalPosition;
        var c = Fuel(p, 12f, 45f);
        Vector3 at;
        if (c != null) at = c.Center;
        else { float a = (float)_rng.NextDouble() * Mathf.Tau, r = 20f + 20f * (float)_rng.NextDouble(); at = p + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); }
        Remiris.Field.WeatherHooks.RequestSkyStrike(at, 1f);   // ElementWorld.OnSky lights the brush; everyone hears the strike
        if (c != null) Fires++;
    }

    static void Brushfire()
    {
        var ps = Players().ToList();
        if (ps.Count == 0) return;
        var c = Fuel(ps[_rng.Next(ps.Count)].GlobalPosition, 15f, 40f);
        if (c == null) return;
        ElementWorld.ApplyStimulusAt(c.Center, Stimulus.Heat, 1.6f, 1f);
        Fires++;
    }

    public static void Reset()
    {
        Active.Clear(); StartedTotal = 0; Bridges = 0; Fires = 0;
        _scanT = 0f; _strikeT = 4f; _fireT = 8f; _surgeT = 0f; _iceT = 30f;
    }
}
