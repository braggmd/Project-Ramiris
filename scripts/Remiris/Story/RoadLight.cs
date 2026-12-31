using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Remiris.Story;

/// <summary>12/30 [DRAFT - Claude]: the light over a road before a labyrinth (Story/ArenasRoad.cs) while its fight is on. The
/// player gets there at dusk whatever the city's clock says. A copy of the live environment with this road's sky, haze and
/// sun; the scene's own sun is dimmed and everything is put back when the node leaves the tree.</summary>
public partial class RoadLight : Node3D
{
    public sealed record Look(string Top, string Horizon, string Ambient, float AmbientE, string Fog, float FogD, string Sun, float SunE, float Pitch, float Yaw, float Disc = 10f);
    public static readonly Dictionary<string, Look> Looks = new()
    {
        // the sun stands low behind the player's left shoulder or beyond the door: long shadows, warm edges
        ["berry_slope"] = new("#4A5C8E", "#E8A070", "#9A8E9C", 0.75f, "#D09878", 0.006f, "#FFB478", 1.25f, -20f, -50f),
        ["frozen_tarn"] = new("#46548C", "#DDA0A0", "#8E9CC0", 0.8f, "#B8A6BE", 0.009f, "#FFB49A", 0.95f, -16f, -62f),
        ["tide_flats"] = new("#3E5480", "#E8AA78", "#8C96A4", 0.75f, "#C8A890", 0.008f, "#FFB070", 1.15f, -15f, 68f),
        ["warren_mouth"] = new("#37426E", "#A894B8", "#8494B8", 0.7f, "#8E90AE", 0.012f, "#D8B0C0", 0.8f, -24f, -40f),
        ["tomb_stair"] = new("#3C4878", "#E4A880", "#98909A", 0.7f, "#C8A08C", 0.007f, "#FFBC88", 1.2f, -22f, -38f),
        ["deep_warren"] = new("#0A0705", "#0A0705", "#A0948E", 0.5f, "#120D0A", 0.012f, "#000000", 0f, -60f, 0f),   // no sky: a little warm light in the earth itself (Levels/DrawKitPlace sets it room by room)
        ["azure_shallows"] = new("#33585E", "#D9AE7C", "#8FA0A0", 0.72f, "#B9A68C", 0.0045f, "#FFB678", 1.2f, -17f, 128f),   // 12/31: green sky, the sun low over the reefs
        ["ironroot"] = new("#1E2A22", "#58614A", "#98A494", 0.8f, "#59664E", 0.0075f, "#FFD09A", 0.95f, -46f, 36f),   // under the wood: light comes down in shafts
        ["porter_lane"] = new("#2A3260", "#B07A78", "#8088AC", 0.72f, "#6E6680", 0.006f, "#E0A890", 0.5f, -28f, -34f),   // 12/31: back lanes after the shops have shut
        ["fifth_street"] = new("#2C3768", "#C48A70", "#8C90AC", 0.75f, "#8A7684", 0.005f, "#F0B088", 0.6f, -24f, -28f),   // the Lumen Ring at the end of the light
        ["moon_prison"] = new("#030308", "#0A0A12", "#7E8AA8", 0.55f, "#0C0E16", 0.0022f, "#DCE6FF", 1.05f, -34f, 14f),   // 12/31: no air, no dusk: a black sky and one hard cold light in through the open roof
        ["ring_island"] = new("#141C3A", "#5A4E6E", "#6C7AA4", 0.62f, "#2C3352", 0.0032f, "#F0DDAE", 0.8f, -24f, 38f, 0.1f),   // 12/31: deep dusk over the sea, and the second moon doing the sun's work
        ["ring_high"] = new("#020206", "#07070E", "#6E7896", 0.5f, "#020206", 0.011f, "#F4E3B4", 0.72f, -8f, 38f),   // above the walls: no sky, no sea, one lamp
        ["stopped_sky"] = new("#6E7C98", "#A3AEC2", "#9CA8BE", 0.85f, "#98A3B8", 0.004f, "#E8EAF2", 0.7f, -48f, 30f),   // 12/31: outside time: grey-blue, no hour of the day
        ["archive"] = new("#1A1620", "#2A2224", "#A8927C", 0.62f, "#4A3C34", 0.004f, "#FFD0A0", 0.55f, -52f, -28f),   // indoors: the high windows and the lamps
    };

    WorldEnvironment _we; Environment _was, _mine;
    readonly List<(DirectionalLight3D l, float e)> _dimmed = new();

    /// <summary>Null when the place has no light of its own.</summary>
    public static RoadLight Raise(Node3D place, string kind)
    {
        if (!Looks.TryGetValue(kind, out var look)) return null;
        var r = new RoadLight { Name = "RoadLight" };
        place.AddChild(r);
        r.Set(look);
        return r;
    }

    void Set(Look k)
    {
        var live = GetViewport().FindWorld3D()?.Environment;
        _we = GetTree().Root.FindChildren("*", "WorldEnvironment", true, false).OfType<WorldEnvironment>().FirstOrDefault(w => w.Environment == live && live != null);
        if (_we == null) { _we = new WorldEnvironment { Name = "RoadEnv" }; AddChild(_we); }
        _was = _we.Environment;
        foreach (var d in GetTree().Root.FindChildren("*", "DirectionalLight3D", true, false).OfType<DirectionalLight3D>())
            if (d.Visible) { _dimmed.Add((d, d.LightEnergy)); d.LightEnergy = 0f; }
        var env = _mine = (Environment)(_was?.Duplicate(true) ?? new Environment());
        env.BackgroundMode = Environment.BGMode.Sky;
        env.Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(k.Top), SkyHorizonColor = new Color(k.Horizon), GroundBottomColor = new Color(k.Top).Darkened(0.5f), GroundHorizonColor = new Color(k.Horizon).Darkened(0.25f), SunAngleMax = k.Disc } };
        env.AmbientLightSource = Environment.AmbientSource.Color; env.AmbientLightColor = new Color(k.Ambient); env.AmbientLightEnergy = k.AmbientE;
        env.FogEnabled = true; env.FogLightColor = new Color(k.Fog); env.FogDensity = k.FogD; env.FogSkyAffect = 0.15f;
        _we.Environment = env;
        if (k.SunE > 0f) AddChild(new DirectionalLight3D { Name = "RoadSun", ShadowEnabled = true, LightColor = new Color(k.Sun), LightEnergy = k.SunE, RotationDegrees = new Vector3(k.Pitch, k.Yaw, 0f) });
    }

    float _way;
    /// <summary>12/31: part of the way from one look to another, for a climb out of one sky into the next. Cheap to call each frame.</summary>
    public void Between(string from, string to, float t)
    {
        t = Mathf.Clamp(t, 0f, 1f); if (_mine == null || Mathf.Abs(t - _way) < 0.02f && t is > 0f and < 1f || t == _way) return; _way = t;
        Look a = Looks[from], b = Looks[to]; Color C(string x, string y) => new Color(x).Lerp(new Color(y), t);
        if (_mine.Sky?.SkyMaterial is ProceduralSkyMaterial s) { s.SkyTopColor = C(a.Top, b.Top); s.SkyHorizonColor = C(a.Horizon, b.Horizon); s.GroundBottomColor = s.SkyTopColor.Darkened(0.5f); s.GroundHorizonColor = s.SkyHorizonColor.Darkened(0.25f); }
        _mine.AmbientLightColor = C(a.Ambient, b.Ambient); _mine.AmbientLightEnergy = Mathf.Lerp(a.AmbientE, b.AmbientE, t); _mine.FogLightColor = C(a.Fog, b.Fog); _mine.FogDensity = Mathf.Lerp(a.FogD, b.FogD, t);
        if (GetNodeOrNull<DirectionalLight3D>("RoadSun") is { } sun) { sun.LightColor = C(a.Sun, b.Sun); sun.LightEnergy = Mathf.Lerp(a.SunE, b.SunE, t); }
    }

    /// <summary>How much light the place itself gives (a dark room in it).</summary>
    public void Ambient(float e) { if (_mine != null) _mine.AmbientLightEnergy = e; }

    public override void _ExitTree()
    {
        if (_we != null && IsInstanceValid(_we) && _we.Environment == _mine && _was != null) _we.Environment = _was;
        foreach (var (l, e) in _dimmed) if (IsInstanceValid(l)) l.LightEnergy = e;
        _dimmed.Clear();
    }
}
