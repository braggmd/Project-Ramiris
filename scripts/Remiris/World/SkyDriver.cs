using System.Linq;
using Godot;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>Paints the sky, sun, moons and fog for the hour and the weather, and drops rain or snow around the player.
/// One per scene; it works on a private copy of the environment and puts the original back when it leaves.
///
/// v9 day-night (12/04): the sun crosses the sky (up about 05:30, down about 19:30, path leaning south), its
/// colour runs through a keyed day with a long golden hour, and at 19:00 the light is the scene's own authored dusk sun,
/// the game's signature light. At night the light comes from the true moon (warm cream, larger, with phases) or, when
/// that is down, faintly from the false moon (smaller, slightly yellow-gold, fixed high in the south: Oriid 12/03).
/// Weather greys the sky by its intensity; storms flash. With <see cref="Drive"/> on it also runs the clock and the
/// weather itself (the open world; the campaign ticks its own).</summary>
public partial class SkyDriver : Node3D
{
    public static SkyDriver Instance { get; private set; }
    /// <summary>Tick the city clock and the weather from here (scenes that don't run the campaign loop).</summary>
    public bool Drive;
    /// <summary>Turn the sun light with the hour (off keeps the scene's authored sun angle).</summary>
    public bool TurnSun = true;
    /// <summary>This driver switched the weather on (the open world): it switches it off again when it leaves.</summary>
    public bool OwnsWeather;
    DirectionalLight3D _sun;
    WorldEnvironment _we;
    Godot.Environment _env, _envWas;
    ProceduralSkyMaterial _sky;
    CpuParticles3D _rain, _snow;
    MeshInstance3D _moon, _falseMoon;
    ShaderMaterial _moonMat, _falseMat;
    Node3D _follow;
    float _sunWas; Color _sunColWas; Basis _sunBasisWas; DirectionalLight3D.SkyModeEnum _sunSkyModeWas;
    float _flash, _flashT = 6f;
    readonly System.Random _rng = new(1717);
    public bool RainFalling => _rain != null && _rain.Emitting;
    public bool SnowFalling => _snow != null && _snow.Emitting;
    /// <summary>12/13 flair round 5: WeatherFlair tunes the snow variants on this emitter.</summary>
    public CpuParticles3D SnowEmitter => _snow;
    public WeatherFlair Flair { get; private set; }
    public float SunEnergy => _sun?.LightEnergy ?? 0f;
    public Color SunColor => _sun?.LightColor ?? Colors.White;
    public Vector3 SunFrom => _sun != null ? _sun.GlobalBasis.Z : Vector3.Up;
    /// <summary>12/31: the player is inside the false moon: the city's sky has no moons to show (the window has its own).</summary>
    public static bool OffWorld;
    public bool MoonShown => _moon != null && _moon.Visible;
    public bool FalseMoonShown => _falseMoon != null && _falseMoon.Visible;
    public Vector3 MoonAt => _moon?.GlobalPosition ?? Vector3.Zero;
    public Vector3 FalseMoonAt => _falseMoon?.GlobalPosition ?? Vector3.Zero;
    public float Flash => _flash;

    public const float MoonDistance = 1500f, MoonRadius = 80f, FalseMoonRadius = 50f;   // PROTOTYPE: stylised large, the true moon about 6 degrees across

    public static SkyDriver Attach(Node scene, Node3D follow, bool drive = false)
    {
        if (Instance != null && IsInstanceValid(Instance)) { if (drive) Instance.Drive = true; return Instance; }
        var d = new SkyDriver { Name = "SkyDriver", _follow = follow, Drive = drive };
        Weather.Lead ??= follow;
        scene.AddChild(d);
        return d;
    }

    public override void _EnterTree()
    {
        Instance = this;
        Weather.Lightning += OnStrike;
    }

    public override void _Ready()
    {
        var scene = GetParent();
        _sun = scene?.GetNodeOrNull<DirectionalLight3D>("DuskSun") ?? scene?.FindChildren("*", "DirectionalLight3D", true, false).OfType<DirectionalLight3D>().FirstOrDefault();
        WorldBatcher.TuneSun(_sun);   // v9 draw-call pass: two shadow cascades, every scene
        if (_sun != null) { _sunWas = _sun.LightEnergy; _sunColWas = _sun.LightColor; _sunBasisWas = _sun.GlobalBasis; _sunSkyModeWas = _sun.SkyMode; }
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
        _snow = new CpuParticles3D
        {
            Name = "Snow",
            Emitting = false,
            Amount = 700,
            Lifetime = 3.2f,
            TopLevel = true,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(16f, 0.5f, 16f),
            Direction = Vector3.Down,
            Spread = 25f,
            Gravity = new Vector3(0f, -1.2f, 0f),
            InitialVelocityMin = 1.2f,
            InitialVelocityMax = 2.4f,
            Mesh = new QuadMesh { Size = new Vector2(0.07f, 0.07f) },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.96f, 0.97f, 1f, 0.85f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            },
        };
        AddChild(_snow);
        Flair = new WeatherFlair { Name = "WeatherFlair", Follow = _follow, Sky = this };
        AddChild(Flair);
        var shader = new Shader { Code = MoonShader };
        _moonMat = new ShaderMaterial { Shader = shader };
        _moonMat.SetShaderParameter("tint", new Color("#F2E8D0"));
        _moonMat.SetShaderParameter("glow", 0.0f);   // 12/04: no halo, a crisp disc like the false moon
        _falseMat = new ShaderMaterial { Shader = shader };
        _falseMat.SetShaderParameter("tint", new Color("#E8C878"));
        _falseMat.SetShaderParameter("glow", 0.22f);
        _moon = MoonMesh("TrueMoon", MoonRadius, _moonMat);
        _falseMoon = MoonMesh("FalseMoon", FalseMoonRadius, _falseMat);
        Apply(1f);
        // --sky-look=YAW,PITCH (degrees; yaw 180 faces south): staging and screenshots of the sky
        var look = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--sky-look="));
        if (look != null && _follow is Remiris.Player.PlayerController pc)
        {
            var parts = look["--sky-look=".Length..].Split(',');
            if (parts.Length == 2 && float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var yaw)
                && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var pitch))
                CallDeferred(MethodName.Look, pc, Mathf.DegToRad(yaw), Mathf.DegToRad(pitch));
        }
    }

    void Look(Remiris.Player.PlayerController pc, float yaw, float pitch)
    {
        if (!IsInstanceValid(pc)) return;
        pc.TeleportTo(pc.GlobalPosition, yaw);
        pc.Cam?.SetPitch(pitch);
    }

    MeshInstance3D MoonMesh(string name, float r, Material m)
    {
        var mi = new MeshInstance3D
        {
            Name = name, TopLevel = true, MaterialOverride = m,
            Mesh = new SphereMesh { Radius = r, Height = r * 2f, RadialSegments = 32, Rings = 16 },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin = 4000f,
        };
        AddChild(mi);
        return mi;
    }

    public override void _ExitTree()
    {
        Weather.Lightning -= OnStrike;
        if (Instance == this) Instance = null;
        if (Weather.Lead == _follow) Weather.Lead = null;
        if (OwnsWeather) { Weather.Active = false; Weather.Tick(0f); }
        if (_we != null && IsInstanceValid(_we) && _we.Environment == _env && _envWas != null) _we.Environment = _envWas;
        if (_sun != null && IsInstanceValid(_sun)) { _sun.LightEnergy = _sunWas; _sun.LightColor = _sunColWas; _sun.SkyMode = _sunSkyModeWas; if (TurnSun) _sun.GlobalBasis = _sunBasisWas; }
    }

    void OnStrike(Vector3 at) => _flash = 1f;

    public override void _Process(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_Process(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Sky, fc); }   // v9 perf pass: per-system meter
    void Timed_Process(double delta)
    {
        float d = (float)delta;
        if (Drive)
        {
            CityClock.Tick(d);
            Weather.Tick(d);
        }
        // sheet lightning far off in a storm: a look only (the open world throws the real strikes)
        if (Weather.Active && Weather.State.Lightning && (_flashT -= d) <= 0f)
        {
            _flashT = Constants.WeatherStormFlashEvery * (0.5f + (float)_rng.NextDouble());
            _flash = Mathf.Max(_flash, 0.55f);
        }
        _flash = Mathf.Max(0f, _flash - d * 5f);
        Apply(Mathf.Clamp(d * 0.8f, 0f, 1f));
    }

    // ------------------------------------------------------------------ the keyed day
    readonly record struct Key(float H, Color Sun, float E, Color Top, Color Hor, float Amb);

    static readonly Color NightSun = new(0.61f, 0.70f, 0.82f);
    static readonly Key[] Keys =
    {
        new(0f,    NightSun, 0.28f, new Color(0.06f, 0.10f, 0.22f), new Color(0.17f, 0.22f, 0.36f), 0.5f),
        new(4.6f,  NightSun, 0.28f, new Color(0.06f, 0.10f, 0.22f), new Color(0.17f, 0.22f, 0.36f), 0.5f),
        new(5.6f,  new Color("#E89A7A"), 0.3f, new Color(0.18f, 0.22f, 0.40f), new Color(0.70f, 0.48f, 0.45f), 0.45f),
        new(7f,    new Color("#FFD9B0"), 0.75f, new Color(0.30f, 0.40f, 0.62f), new Color(0.90f, 0.66f, 0.52f), 0.6f),
        new(9f,    new Color("#FFF6E8"), 1.2f, new Color(0.30f, 0.52f, 0.90f), new Color(0.78f, 0.84f, 0.92f), 1.0f),
        new(16f,   new Color("#FFF6E8"), 1.15f, new Color(0.30f, 0.52f, 0.90f), new Color(0.78f, 0.84f, 0.92f), 1.0f),
        new(17.6f, new Color("#FFD39A"), 0.95f, new Color(0.30f, 0.42f, 0.75f), new Color(0.92f, 0.74f, 0.56f), 0.8f),
        new(19f,   new Color("#F0A070"), 0.55f, new Color(0.24f, 0.27f, 0.48f), new Color(0.84f, 0.58f, 0.44f), 0.5f),   // the signature dusk (the scene's own sun replaces sun colour and energy)
        new(20.3f, new Color("#B08AA8"), 0.25f, new Color(0.10f, 0.12f, 0.30f), new Color(0.38f, 0.30f, 0.42f), 0.4f),
        new(21.5f, NightSun, 0.28f, new Color(0.06f, 0.10f, 0.22f), new Color(0.17f, 0.22f, 0.36f), 0.5f),
        new(24f,   NightSun, 0.28f, new Color(0.06f, 0.10f, 0.22f), new Color(0.17f, 0.22f, 0.36f), 0.5f),
    };

    /// <summary>12/30: the plaza's sun has been turned to the story's night moonlight (LightSystem.Build), so it is not the
    /// scene's own dusk: the keyed dusk stands, else every campaign evening went blue.</summary>
    bool SunIsNight => Remiris.AI.LightSystem.Active && Remiris.AI.LightSystem.Root == GetParent();
    Key Authored(Key k) => _sun != null && k.H == 19f && !SunIsNight ? k with { Sun = _sunColWas, E = Mathf.Max(0.3f, _sunWas) } : k;

    /// <summary>The look for an hour (sun colour and energy, sky top and horizon, ambient), before weather.</summary>
    public (Color sun, float energy, Color top, Color hor, float amb) LookAt(float hour)
    {
        hour = Mathf.PosMod(hour, 24f);
        for (int i = 0; i < Keys.Length - 1; i++)
        {
            if (hour > Keys[i + 1].H) continue;
            var a = Authored(Keys[i]); var b = Authored(Keys[i + 1]);
            float t = Mathf.SmoothStep(0f, 1f, (hour - a.H) / Mathf.Max(0.001f, b.H - a.H));
            return (a.Sun.Lerp(b.Sun, t), Mathf.Lerp(a.E, b.E, t), a.Top.Lerp(b.Top, t), a.Hor.Lerp(b.Hor, t), Mathf.Lerp(a.Amb, b.Amb, t));
        }
        var n = Keys[^1];
        return (n.Sun, n.E, n.Top, n.Hor, n.Amb);
    }

    /// <summary>Move the sky a step (k = 1 jumps) toward what the hour and the weather call for.</summary>
    public void Apply(float k)
    {
        int day = CityClock.Day; float hour = CityClock.Hour;
        var (sunCol, sun, top, hor, amb) = LookAt(hour);
        var st = Weather.State;
        var wk = Weather.Active ? st.Kind : WeatherKind.Clear;
        // the variants draw as their family: mist a thin fog, flurry a light snow, heavy snow a calm blizzard, sleet an icy rain
        var w = Climate.Base(wk);
        float inten = Weather.Active ? st.Intensity * Climate.Weight(wk) : 0f;
        var sunDir = SkyPath.SunDir(hour); var moonDir = SkyPath.MoonDir(day, hour);
        float moonLight = SkyPath.MoonLight(day, hour);
        bool night = sunDir.Y < -0.05f;
        if (night) sun *= 0.5f + 0.5f * moonLight;   // a dark new-moon night, a bright full moon (12/04: lifted so the ground still reads)
        if (night && Weather.Zone == ClimateZone.IceRange) { amb *= 1.3f; sun *= 1.15f; }   // 12/04 art thread: snowfields throw the moonlight back, so the ice range's nights read lighter
        if (w != WeatherKind.Clear && inten > 0f)
        {   // cloud cover: flatter, greyer, dimmer (heat: paler and harsher instead)
            if (w == WeatherKind.Heat)
            {
                var haze = new Color(0.93f, 0.86f, 0.70f);
                top = top.Lerp(haze, 0.25f * inten); hor = hor.Lerp(haze, 0.45f * inten); sun *= 1f + 0.15f * inten;
            }
            else
            {
                var grey = (Climate.IsSnow(w) ? new Color(0.70f, 0.73f, 0.78f) : new Color(0.42f, 0.45f, 0.50f)) * (night ? 0.25f : 1f);
                float cover = (w switch { WeatherKind.Storm or WeatherKind.Blizzard => 0.8f, WeatherKind.Fog => 0.45f, _ => 0.55f }) * inten;
                top = top.Lerp(grey, cover); hor = hor.Lerp(grey, cover); sun *= 1f - cover * 0.6f; amb *= 1f - cover * 0.25f;
            }
        }
        if (_flash > 0f) { top = top.Lerp(new Color(0.85f, 0.88f, 1f), _flash * 0.7f); hor = hor.Lerp(new Color(0.9f, 0.92f, 1f), _flash * 0.6f); amb += _flash * 1.2f; }
        if (_sun != null)
        {
            _sun.LightEnergy = Mathf.Lerp(_sun.LightEnergy, sun + _flash * 0.6f, k);
            _sun.LightColor = _sun.LightColor.Lerp(sunCol, k);
            // 12/04 art thread: at night the light stands for the moon, which the shader draws itself, so the sky must not paint a sun disc (the glow blob)
            _sun.SkyMode = night ? DirectionalLight3D.SkyModeEnum.LightOnly : _sunSkyModeWas;
            if (TurnSun)
            {   // the light comes from the sun by day, the true moon by night when it is up, else the false moon
                var src = !night ? sunDir : moonDir.Y > 0.05f ? moonDir : SkyPath.FalseMoonDir;
                if (!night && src.Y < 0.08f) src = (src with { Y = 0.08f }).Normalized();   // keep the low sun just above the ground
                var want = new Basis(new Quaternion(Basis.LookingAt(-src, Mathf.Abs(src.Y) > 0.98f ? Vector3.Forward : Vector3.Up)));
                var q = _sun.GlobalBasis.GetRotationQuaternion().Normalized().Slerp(want.GetRotationQuaternion().Normalized(), k);
                _sun.GlobalBasis = new Basis(q);
            }
        }
        if (_sky != null)
        {
            _sky.SkyTopColor = _sky.SkyTopColor.Lerp(top, k);
            _sky.SkyHorizonColor = _sky.SkyHorizonColor.Lerp(hor, k);
            _sky.GroundHorizonColor = _sky.GroundHorizonColor.Lerp(hor, k);
            // night: the sky lights the world far less (ambient comes from the sky), and the ground below the horizon darkens
            float dayness = Mathf.Clamp(sunDir.Y * 3f + 0.4f, 0f, 1f);
            _sky.SkyEnergyMultiplier = Mathf.Lerp(_sky.SkyEnergyMultiplier, Mathf.Lerp(0.5f + 0.25f * moonLight, 1f, dayness) + _flash, k);
            _sky.GroundBottomColor = _sky.GroundBottomColor.Lerp(hor * Mathf.Lerp(0.3f, 0.5f, dayness), k);
        }
        if (_env != null)
        {
            _env.AmbientLightEnergy = Mathf.Lerp(_env.AmbientLightEnergy, amb, k);
            var fogCol = hor.Lerp(top, 0.45f);
            if (w == WeatherKind.Heat) fogCol = fogCol.Lerp(new Color(0.95f, 0.85f, 0.65f), 0.4f * inten);
            if (Climate.IsSnow(w)) fogCol = fogCol.Lerp(new Color(0.86f, 0.89f, 0.93f) * (night ? 0.3f : 1f), 0.7f * inten);
            _env.FogLightColor = _env.FogLightColor.Lerp(fogCol, k);
            if (_envWas != null)
            {
                float f = w switch
                {
                    WeatherKind.Fog => Constants.WeatherFogDensity, WeatherKind.Blizzard => 4f, WeatherKind.Snow => 1.6f,
                    WeatherKind.Storm => 1.5f, WeatherKind.Rain => 1.3f, WeatherKind.Heat => 1.3f, _ => 1f,
                };
                // scenes without fog of their own still get weather fog: an absolute floor per weather
                float floor = w switch
                {
                    WeatherKind.Fog => 0.012f, WeatherKind.Blizzard => 0.03f, WeatherKind.Snow => 0.005f,
                    WeatherKind.Storm => 0.005f, WeatherKind.Rain => 0.003f, WeatherKind.Heat => 0.0015f, _ => 0f,
                } * inten;
                float baseD = _envWas.FogEnabled ? _envWas.FogDensity : 0f;
                float add = _envWas.FogEnabled && w is WeatherKind.Fog or WeatherKind.Blizzard ? 0.02f : 0f;
                float want = Mathf.Max(baseD * Mathf.Lerp(1f, f, inten) + add * inten, floor);
                _env.FogDensity = Mathf.Lerp(_env.FogDensity, want, k);
                _env.FogEnabled = _envWas.FogEnabled || want > 0.0003f || _env.FogDensity > 0.0003f;
            }
        }
        var at = _follow != null && IsInstanceValid(_follow) ? _follow.GlobalPosition : GlobalPosition;
        var wind = ElementWorld.Grid.Wind;
        if (_rain != null)
        {
            _rain.Emitting = Climate.IsWet(w) && inten > 0.1f && !Climate.DryStorm(w, st.Zone);
            _rain.GlobalPosition = at + Vector3.Up * 9f;
            _rain.Gravity = new Vector3(wind.X * 8f, -30f, wind.Y * 8f);
        }
        if (_snow != null)
        {
            _snow.Emitting = (Climate.IsSnow(w) || wk == WeatherKind.Sleet) && inten > 0.1f;   // sleet: rain and wet snow together
            _snow.GlobalPosition = at + Vector3.Up * 7f;
            float gust = w == WeatherKind.Blizzard ? 12f : 3f;
            _snow.Gravity = new Vector3(wind.X * gust, w == WeatherKind.Blizzard ? -4f : -1.2f, wind.Y * gust);
        }
        PlaceMoons(day, hour, sunDir, night, w, inten);
    }

    void PlaceMoons(int day, float hour, Vector3 sunDir, bool night, WeatherKind w, float inten)
    {
        if (_moon == null) return;
        if (OffWorld) { _moon.Visible = _falseMoon.Visible = false; return; }
        var cam = GetViewport()?.GetCamera3D();
        var eye = cam != null && IsInstanceValid(cam) ? cam.GlobalPosition : (_follow != null && IsInstanceValid(_follow) ? _follow.GlobalPosition : GlobalPosition);
        float dist = cam != null ? Mathf.Min(MoonDistance, cam.Far * 0.9f) : MoonDistance;
        float scale = dist / MoonDistance;
        // by day the moons are pale ghosts; thick cloud hides them
        float day01 = Mathf.Clamp(sunDir.Y * 4f + 0.3f, 0f, 1f);
        float cloud = w is WeatherKind.Clear or WeatherKind.Heat ? 0f : (w is WeatherKind.Fog or WeatherKind.Rain or WeatherKind.Snow ? 0.75f : 0.95f) * inten;
        float vis = Mathf.Lerp(1f, 0.3f, day01) * (1f - cloud);
        var md = SkyPath.MoonDir(day, hour);
        _moon.Visible = md.Y > -0.03f && vis > 0.02f;
        _moon.GlobalPosition = eye + md * dist; _moon.Scale = Vector3.One * scale;
        _moonMat.SetShaderParameter("light_dir", sunDir);
        _moonMat.SetShaderParameter("vis", vis);
        _falseMoon.Visible = vis > 0.02f;
        _falseMoon.GlobalPosition = eye + SkyPath.FalseMoonDir * dist; _falseMoon.Scale = Vector3.One * scale;
        // the false moon is lit from within, a steady even gold (it does not wax or wane)
        _falseMat.SetShaderParameter("light_dir", -SkyPath.FalseMoonDir);
        _falseMat.SetShaderParameter("vis", vis * (night ? 1f : 0.8f));
    }

    const string MoonShader = @"shader_type spatial;
render_mode unshaded, fog_disabled, shadows_disabled, depth_draw_never, cull_back;
uniform vec4 tint : source_color = vec4(1.0);
uniform vec3 light_dir = vec3(0.0, 1.0, 0.0);
uniform float vis = 1.0;
uniform float glow = 0.0;
varying vec3 wn;
void vertex() { wn = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz); }
void fragment() {
    vec3 n = normalize(wn);
    float lit = smoothstep(-0.015, 0.035, dot(n, normalize(light_dir)));
    float mott = 0.86 + 0.14 * sin(n.x * 13.0 + n.y * 7.0) * sin(n.z * 11.0 - n.y * 5.0);
    ALBEDO = tint.rgb * mott * mix(0.09, 1.0, lit) + tint.rgb * glow;   // the dark side keeps a faint earthshine
    ALPHA = clamp(vis * tint.a * mix(0.85, 1.0, lit), 0.0, 1.0);       // nearly opaque: the disc edge stays sharp
}";
}
