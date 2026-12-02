using System;
using System.Linq;
using Godot;
using Remiris.AI;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.World;

public enum DayPart { Night, Dawn, Day, Dusk }
public enum WeatherKind { Clear, Rain, Fog, Storm }

/// <summary>v9 (audit Phase D): the city's clock. Minutes since the campaign's first midnight, kept in the world state
/// so it rides in saves. It only moves when something ticks it (the campaign does, while the player roams).
/// All numbers PROTOTYPE [GUESS].</summary>
public static class CityClock
{
    const string Key = "clock.minutes";
    public static event Action<DayPart> PartChanged;
    /// <summary>--clock=HOUR: where a fresh clock starts (staging and screenshots).</summary>
    public static int? StartOverride;
    public static int Minutes => WorldState.GetInt(Key, StartOverride ?? Constants.ClockStartMinute);
    public static int Day => Minutes / 1440 + 1;
    public static float Hour => Minutes % 1440 / 60f;
    public static DayPart Part => PartAt(Hour);
    public static DayPart PartAt(float hour) => hour < 5f || hour >= 21f ? DayPart.Night : hour < 8f ? DayPart.Dawn : hour < 18f ? DayPart.Day : DayPart.Dusk;
    public static string Label => $"Day {Day}, {(int)Hour:00}:{Minutes % 60:00}";

    static float _carry;
    /// <summary>Advance by real seconds. Returns true when the whole minute changed.</summary>
    public static bool Tick(float seconds)
    {
        _carry += seconds * Constants.ClockMinutesPerSecond;
        int whole = (int)_carry;
        if (whole <= 0) return false;
        _carry -= whole;
        Advance(whole);
        return true;
    }

    public static void Advance(int minutes)
    {
        if (minutes <= 0) return;
        var before = Part;
        WorldState.Set(Key, Minutes + minutes);
        if (Part != before) PartChanged?.Invoke(Part);
        Remiris.Systems.WorldTime.Advanced(minutes);
    }

    /// <summary>Jump forward to the next time the clock reads this hour (rest, wait, tests).</summary>
    public static void SkipTo(float hour)
    {
        int target = (int)(hour * 60f), now = Minutes % 1440;
        Advance(target > now ? target - now : 1440 - now + target);
    }

    public static void Reset() { _carry = 0f; Remiris.Core.StoryFlags.ClearPrefix(WorldState.ValuePrefix + Key + "="); }
}

/// <summary>Weather comes in blocks of a few hours and is the same for a given day and block every time, so a save
/// reloads into the weather it left. Rain soaks everyone out in it (which sets up Volt and Hoarfrost and puts out
/// fire), a storm also lets Volt call the sky strike, fog shortens how far foes see.</summary>
public static class Weather
{
    public static WeatherKind? Forced;
    public static WeatherKind Now => Forced ?? At(CityClock.Day, CityClock.Hour);
    public static int Soaks { get; private set; }

    public static WeatherKind At(int day, float hour)
    {
        int block = (int)(hour / Constants.WeatherBlockHours);
        uint h = (uint)(day * 7919 + block * 104729 + 12345);
        h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        uint roll = h % 100;
        return roll < 55 ? WeatherKind.Clear : roll < 78 ? WeatherKind.Rain : roll < 91 ? WeatherKind.Fog : WeatherKind.Storm;
    }

    public static string Label => Now switch { WeatherKind.Rain => "rain", WeatherKind.Fog => "fog", WeatherKind.Storm => "storm", _ => "clear" };
    /// <summary>How far foes see in this weather (1 = normal).</summary>
    public static float SightMult => Active && Now == WeatherKind.Fog ? Constants.WeatherFogSight : 1f;
    /// <summary>Off outside the campaign's open play, so older scenes and tests keep clear skies.</summary>
    public static bool Active;

    static float _wetT;
    /// <summary>Apply this weather to the world. Call every frame while it is active.</summary>
    public static void Tick(float dt)
    {
        var now = Active ? Now : WeatherKind.Clear;
        Remiris.Field.WeatherHooks.Raining = now is WeatherKind.Rain or WeatherKind.Storm;
        Remiris.Field.WeatherHooks.Thunderstorm = now == WeatherKind.Storm;
        if (!Remiris.Field.WeatherHooks.Raining) { _wetT = 0f; return; }
        _wetT += dt;
        if (_wetT < Constants.WeatherSoakEvery) return;
        _wetT = 0f;
        foreach (var h in StatusHost.All.ToList())
            if (GodotObject.IsInstanceValid(h) && h.IsInsideTree() && h.Living) { h.Apply(StatusIds.Wet); Soaks++; }
    }

    public static void Reset() { Forced = null; Active = false; _wetT = 0f; Soaks = 0; Remiris.Field.WeatherHooks.Raining = false; Remiris.Field.WeatherHooks.Thunderstorm = false; }
}

/// <summary>Paints the sky, sun and fog for the hour and the weather, and drops rain around the player. One per scene;
/// it works on a private copy of the environment and puts the original back when it leaves.</summary>
public partial class SkyDriver : Node3D
{
    public static SkyDriver Instance { get; private set; }
    DirectionalLight3D _sun;
    WorldEnvironment _we;
    Godot.Environment _env, _envWas;
    ProceduralSkyMaterial _sky;
    CpuParticles3D _rain;
    Node3D _follow;
    float _sunWas; Color _sunColWas;
    public bool RainFalling => _rain != null && _rain.Emitting;
    public float SunEnergy => _sun?.LightEnergy ?? 0f;

    public static SkyDriver Attach(Node scene, Node3D follow)
    {
        if (Instance != null && IsInstanceValid(Instance)) return Instance;
        var d = new SkyDriver { Name = "SkyDriver", _follow = follow };
        scene.AddChild(d);
        return d;
    }

    public override void _EnterTree() => Instance = this;

    public override void _Ready()
    {
        var scene = GetParent();
        _sun = scene?.GetNodeOrNull<DirectionalLight3D>("DuskSun") ?? scene?.FindChildren("*", "DirectionalLight3D", true, false).OfType<DirectionalLight3D>().FirstOrDefault();
        if (_sun != null) { _sunWas = _sun.LightEnergy; _sunColWas = _sun.LightColor; }
        var live = GetViewport().FindWorld3D()?.Environment;
        _we = GetTree().Root.FindChildren("*", "WorldEnvironment", true, false).OfType<WorldEnvironment>().FirstOrDefault(w => w.Environment == live)
              ?? scene?.GetNodeOrNull<WorldEnvironment>("WorldEnvironment");
        if (_we?.Environment != null)
        {
            _envWas = _we.Environment;
            _env = (Godot.Environment)_envWas.Duplicate(true);
            if (_env.Sky?.SkyMaterial is not ProceduralSkyMaterial)
            {
                _env.BackgroundMode = Godot.Environment.BGMode.Sky;
                _env.Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial() };
            }
            _we.Environment = _env;
            _sky = _env.Sky?.SkyMaterial as ProceduralSkyMaterial;
        }
        _rain = new CpuParticles3D
        {
            Name = "Rain",
            Emitting = false,
            Amount = 500,
            Lifetime = 0.9f,
            TopLevel = true,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(14f, 0.2f, 14f),
            Direction = Vector3.Down,
            Spread = 4f,
            Gravity = new Vector3(0f, -30f, 0f),
            InitialVelocityMin = 14f,
            InitialVelocityMax = 18f,
            Mesh = new BoxMesh { Size = new Vector3(0.015f, 0.5f, 0.015f) },
            MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.75f, 0.82f, 0.95f, 0.45f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
        };
        AddChild(_rain);
        Apply(1f);
    }

    public override void _ExitTree()
    {
        if (Instance == this) Instance = null;
        if (_we != null && IsInstanceValid(_we) && _we.Environment == _env && _envWas != null) _we.Environment = _envWas;
        if (_sun != null && IsInstanceValid(_sun)) { _sun.LightEnergy = _sunWas; _sun.LightColor = _sunColWas; }
    }

    public override void _Process(double delta) => Apply(Mathf.Clamp((float)delta * 0.8f, 0f, 1f));

    static (float sun, Color sunCol, Color top, Color hor, float amb) Look(DayPart p) => p switch
    {
        DayPart.Dawn => (0.7f, new Color("#FFD9B0"), new Color(0.30f, 0.40f, 0.62f), new Color(0.90f, 0.66f, 0.52f), 0.6f),
        DayPart.Day => (1.2f, new Color("#FFF6E8"), new Color(0.30f, 0.52f, 0.90f), new Color(0.78f, 0.84f, 0.92f), 1.0f),
        DayPart.Dusk => (0.55f, new Color("#F0A070"), new Color(0.24f, 0.27f, 0.48f), new Color(0.84f, 0.58f, 0.44f), 0.5f),
        _ => (0.18f, new Color(0.61f, 0.70f, 0.82f), new Color(0.04f, 0.07f, 0.16f), new Color(0.10f, 0.14f, 0.26f), 0.36f),
    };

    /// <summary>Move the sky a step (k = 1 jumps) toward what the hour and the weather call for.</summary>
    public void Apply(float k)
    {
        var (sun, sunCol, top, hor, amb) = Look(CityClock.Part);
        var w = Weather.Active ? Weather.Now : WeatherKind.Clear;
        if (w != WeatherKind.Clear)
        {   // cloud cover: flatter, greyer, dimmer
            var grey = new Color(0.42f, 0.45f, 0.50f) * (CityClock.Part == DayPart.Night ? 0.25f : 1f);
            float cover = w == WeatherKind.Storm ? 0.8f : 0.55f;
            top = top.Lerp(grey, cover); hor = hor.Lerp(grey, cover); sun *= 1f - cover * 0.6f; amb *= 1f - cover * 0.25f;
        }
        if (_sun != null) { _sun.LightEnergy = Mathf.Lerp(_sun.LightEnergy, sun, k); _sun.LightColor = _sun.LightColor.Lerp(sunCol, k); }
        if (_sky != null)
        {
            _sky.SkyTopColor = _sky.SkyTopColor.Lerp(top, k);
            _sky.SkyHorizonColor = _sky.SkyHorizonColor.Lerp(hor, k);
            _sky.GroundHorizonColor = _sky.GroundHorizonColor.Lerp(hor, k);
        }
        if (_env != null)
        {
            _env.AmbientLightEnergy = Mathf.Lerp(_env.AmbientLightEnergy, amb, k);
            _env.FogLightColor = _env.FogLightColor.Lerp(hor.Lerp(top, 0.45f), k);
            if (_envWas != null) _env.FogDensity = Mathf.Lerp(_env.FogDensity, _envWas.FogDensity * (w == WeatherKind.Fog ? Constants.WeatherFogDensity : 1f) + (w == WeatherKind.Fog ? 0.02f : 0f), k);
        }
        if (_rain != null)
        {
            _rain.Emitting = w is WeatherKind.Rain or WeatherKind.Storm;
            if (_follow != null && IsInstanceValid(_follow)) _rain.GlobalPosition = _follow.GlobalPosition + Vector3.Up * 9f;
        }
    }
}
