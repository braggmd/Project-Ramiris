using System.Collections.Generic;
using Godot;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.World;

/// <summary>
/// 12/13 power flair, round 5: the weather seen up close, after Oriid's 12/04 element rules (rain, lightning with thunder,
/// wind that carries fire, mist apart from fog, the snow variants). A child of <see cref="SkyDriver"/>; it follows the lead
/// player and adds what the sky's falling streaks did not show:
///   Splash   rain and sleet hitting the ground round the player (little upward sprays)
///   Bolt     every lightning strike draws a forked bolt from the cloud to where it lands, a ground flash and a scorch
///            (<see cref="LightningBolt"/>); in a storm, the far sheet-lightning flashes now and then show a distant fork
///   Drift    wind made visible: grit and leaves (a gale adds long streaks) blown downwind round the player
///   Mist     low ground mist (Mist; Fog thinner; a blizzard whips it white and fast)
///   Snow     the variants read apart: a flurry is few big lazy flakes, heavy snow and blizzard dense, sleet small, fast
///            and grey (SkyDriver's own emitter, tuned here)
/// Budget (12/10): at most 3 extra draws round the player (splash, drift, mist), counts through <see cref="PowerFlair.N"/>,
/// no lights except a bolt's 0.2 s ground flash (none on Deck). Sizes PROTOTYPE [GUESS], by eye.
/// </summary>
public partial class WeatherFlair : Node3D
{
    public static WeatherFlair Instance { get; private set; }
    public Node3D Follow;
    public SkyDriver Sky;
    GpuParticles3D _splash, _drift, _streaks, _mist;
    float _farT = 4f, _lastFlash, _leanT;
    readonly RandomNumberGenerator _rng = new();
    public bool Splashing => _splash != null && _splash.Emitting;
    public bool Drifting => _drift != null && _drift.Emitting;
    public bool Misting => _mist != null && _mist.Emitting;
    public bool Streaking => _streaks != null && _streaks.Emitting;
    public int FarBolts { get; private set; }
    /// <summary>The snow look in use (for tests): "flurry", "snow", "heavy", "blizzard", "sleet" or "".</summary>
    public string SnowLook { get; private set; } = "";

    public override void _EnterTree() { Instance = this; Weather.Lightning += OnStrike; }
    public override void _ExitTree() { if (Instance == this) Instance = null; Weather.Lightning -= OnStrike; }

    public override void _Ready()
    {
        TopLevel = true;
        _rng.Seed = 4242;
        // splash: rain meeting the ground in a 10 m square round the player
        _splash = PowerFlair.Emitter(new Color(0.8f, 0.86f, 0.95f, 0.75f), 90, 0.22f, 0.035f, add: false, oneShot: false, local: false);
        _splash.Name = "RainSplash";
        var spm = (ParticleProcessMaterial)_splash.ProcessMaterial;
        spm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; spm.EmissionBoxExtents = new Vector3(10f, 0.02f, 10f);
        spm.Direction = Vector3.Up; spm.Spread = 35f; spm.InitialVelocityMin = 0.6f; spm.InitialVelocityMax = 1.4f; spm.Gravity = Vector3.Down * 9f;
        _splash.Emitting = false;
        _splash.VisibilityAabb = new Aabb(new Vector3(-11, -1, -11), new Vector3(22, 3, 22));
        AddChild(_splash);
        // drift: grit and leaf bits carried by the wind
        _drift = PowerFlair.Emitter(new Color(0.42f, 0.36f, 0.27f, 0.85f), 70, 2.2f, 0.045f, add: false, oneShot: false, local: false);
        _drift.Name = "WindDrift";
        var dpm = (ParticleProcessMaterial)_drift.ProcessMaterial;
        dpm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; dpm.EmissionBoxExtents = new Vector3(12f, 1.2f, 12f);
        dpm.TurbulenceEnabled = true; dpm.TurbulenceNoiseStrength = 1.5f; dpm.TurbulenceInfluenceMin = 0.1f; dpm.TurbulenceInfluenceMax = 0.3f;
        dpm.AngularVelocityMin = -200f; dpm.AngularVelocityMax = 200f;
        _drift.Emitting = false;
        _drift.VisibilityAabb = new Aabb(new Vector3(-16, -2, -16), new Vector3(32, 8, 32));
        AddChild(_drift);
        // streaks: a gale's long pale lines of moving air
        _streaks = PowerFlair.Emitter(new Color(0.9f, 0.92f, 0.95f, 0.45f), 26, 0.9f, 0.05f, add: false, oneShot: false, local: false);
        _streaks.Name = "GaleStreaks";
        if (_streaks.DrawPass1 is QuadMesh sq) { sq.Size = new Vector2(1.8f, 0.07f); if (sq.Material is StandardMaterial3D sm) sm.BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled; }   // long thin dashes across the view
        var gpm = (ParticleProcessMaterial)_streaks.ProcessMaterial;
        gpm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; gpm.EmissionBoxExtents = new Vector3(12f, 2f, 12f);
        gpm.AngleMin = 0f; gpm.AngleMax = 0f;
        _streaks.Emitting = false;
        _streaks.VisibilityAabb = new Aabb(new Vector3(-16, -2, -16), new Vector3(32, 8, 32));
        AddChild(_streaks);
        // mist: big soft puffs hugging the ground
        _mist = PowerFlair.Emitter(new Color(0.82f, 0.85f, 0.88f, 0.22f), 34, 6f, 2.4f, add: false, oneShot: false, local: false);
        _mist.Name = "GroundMist";
        var mpm = (ParticleProcessMaterial)_mist.ProcessMaterial;
        mpm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box; mpm.EmissionBoxExtents = new Vector3(14f, 0.3f, 14f);
        mpm.InitialVelocityMax = 0.1f; mpm.Gravity = Vector3.Zero;
        var grow = new Curve(); grow.AddPoint(new Vector2(0f, 0.6f)); grow.AddPoint(new Vector2(1f, 1.4f));
        mpm.ScaleCurve = new CurveTexture { Curve = grow };
        _mist.Emitting = false;
        _mist.VisibilityAabb = new Aabb(new Vector3(-18, -2, -18), new Vector3(36, 6, 36));
        AddChild(_mist);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        var at = Follow != null && IsInstanceValid(Follow) ? Follow.GlobalPosition : GlobalPosition;
        GlobalPosition = at;
        bool on = Weather.Active;
        var st = Weather.State;
        var wk = on ? st.Kind : WeatherKind.Clear;
        var w = Climate.Base(wk);
        float inten = on ? st.Intensity * Climate.Weight(wk) : 0f;
        var wind = ElementWorld.Grid.Wind;
        float windK = wind.Length();
        var wind3 = new Vector3(wind.X, 0f, wind.Y);

        // rain on the ground
        bool wet = (Climate.IsWet(wk) && !Climate.DryStorm(wk, st.Zone) || wk == WeatherKind.Sleet) && inten > 0.1f;
        Set(_splash, wet, Mathf.Clamp(inten * (wk == WeatherKind.Storm ? 1f : 0.65f), 0.1f, 1f));
        if (wet) _splash.Position = new Vector3(0f, 0.03f, 0f);

        // wind: drift in any real wind or a gale; streaks only in a gale or a blizzard
        bool gale = wk == WeatherKind.Gale || wk == WeatherKind.Blizzard;
        bool drift = on && (windK > Constants.WeatherDriftWind || gale || wk == WeatherKind.Storm);
        float push = Mathf.Max(windK, gale ? 1f : 0.5f);
        var dir = windK > 0.01f ? wind3 / windK : Vector3.Right;
        Set(_drift, drift && !Climate.IsSnow(wk), Mathf.Clamp(0.35f + 0.65f * push, 0.2f, 1f));
        if (drift)
        {
            var dpm = (ParticleProcessMaterial)_drift.ProcessMaterial;
            dpm.Gravity = dir * (2.5f + 5f * push) + Vector3.Down * 0.6f;
            dpm.Direction = dir; dpm.InitialVelocityMin = 1f + 3f * push; dpm.InitialVelocityMax = 2f + 5f * push;
            _drift.Position = new Vector3(0f, 0.9f, 0f) - dir * 6f;
        }
        Set(_streaks, gale, 1f);
        if (gale)
        {
            var gpm = (ParticleProcessMaterial)_streaks.ProcessMaterial;
            gpm.Direction = dir; gpm.Spread = 3f; gpm.InitialVelocityMin = 14f; gpm.InitialVelocityMax = 20f; gpm.Gravity = Vector3.Zero;
            _streaks.Position = new Vector3(0f, 1.6f, 0f) - dir * 8f;
        }

        // mist low on the ground: Mist full, Fog thinner, a blizzard's whiteout whipped along
        bool mist = on && inten > 0.15f && (wk == WeatherKind.Mist || w == WeatherKind.Fog || wk == WeatherKind.Blizzard);
        Set(_mist, mist, wk == WeatherKind.Mist ? 1f : wk == WeatherKind.Blizzard ? 0.9f : 0.55f);
        if (mist)
        {
            var mpm = (ParticleProcessMaterial)_mist.ProcessMaterial;
            bool bliz = wk == WeatherKind.Blizzard;
            mpm.Gravity = wind3 * (bliz ? 6f : 0.4f);
            mpm.InitialVelocityMax = bliz ? 3f : 0.1f;
            mpm.Color = bliz ? new Color(0.95f, 0.97f, 1f, 0.45f) : Colors.White;
            _mist.Position = new Vector3(0f, bliz ? 1.0f : 0.35f, 0f);
        }

        Snow(wk, on && inten > 0.1f);

        // wind carries fire: flame, smoke and embers lean downwind (checked twice a second)
        if ((_leanT -= dt) <= 0f)
        {
            _leanT = 0.5f;
            if (Remiris.Vfx.VfxDirector.Instance is { } vfx && (wind != Vector2.Zero || vfx.LeanedWind != Vector2.Zero)) vfx.Lean(wind);
        }

        // far sheet lightning: now and then a flash shows a distant fork on the horizon
        float flash = Sky?.Flash ?? 0f;
        if (on && st.Lightning && flash > 0.5f && _lastFlash <= 0.5f && (_farT -= 1f) <= 0f)
        {
            _farT = 1f + _rng.RandiRange(0, 2);
            float a = _rng.RandfRange(0f, Mathf.Tau), d = _rng.RandfRange(160f, 320f);
            LightningBolt.Strike(GetParent(), at + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d), far: true);
            FarBolts++;
        }
        _lastFlash = flash;
    }

    static void Set(GpuParticles3D e, bool on, float ratio)
    {
        if (e == null) return;
        if (e.Emitting != on) e.Emitting = on;
        if (on && Mathf.Abs(e.AmountRatio - ratio) > 0.04f) e.AmountRatio = ratio;
    }

    /// <summary>The snow variants on SkyDriver's own emitter: how many, how big, how fast.</summary>
    void Snow(WeatherKind wk, bool on)
    {
        var snow = Sky?.SnowEmitter;
        if (snow == null) return;
        string look = !on ? "" : wk switch
        {
            WeatherKind.Flurry => "flurry", WeatherKind.Snow => "snow", WeatherKind.HeavySnow => "heavy",
            WeatherKind.Blizzard => "blizzard", WeatherKind.Sleet => "sleet", _ => "",
        };
        if (look == SnowLook || look == "") { SnowLook = look; return; }
        SnowLook = look;
        var (amount, size, life, col) = look switch
        {
            "flurry" => (220, 0.1f, 4.5f, new Color(0.97f, 0.98f, 1f, 0.9f)),
            "heavy" => (1100, 0.08f, 3.0f, new Color(0.96f, 0.97f, 1f, 0.9f)),
            "blizzard" => (1100, 0.06f, 1.6f, new Color(0.96f, 0.97f, 1f, 0.8f)),
            "sleet" => (420, 0.04f, 1.1f, new Color(0.78f, 0.82f, 0.88f, 0.75f)),
            _ => (700, 0.07f, 3.2f, new Color(0.96f, 0.97f, 1f, 0.85f)),
        };
        snow.Amount = PowerFlair.N(amount);
        snow.Lifetime = life;
        if (snow.Mesh is QuadMesh q) q.Size = Vector2.One * size;
        if (snow.MaterialOverride is StandardMaterial3D m) m.AlbedoColor = col;
        snow.InitialVelocityMin = look == "sleet" ? 5f : look == "flurry" ? 0.6f : 1.2f;
        snow.InitialVelocityMax = look == "sleet" ? 7f : look == "flurry" ? 1.2f : 2.4f;
    }

    void OnStrike(Vector3 at)
    {
        if (!IsInsideTree()) return;
        LightningBolt.Strike(GetParent(), at, far: false);
    }
}

/// <summary>A lightning bolt: a forked, camera-facing ribbon from the cloud to the ground (one mesh, one draw) that
/// flickers twice and fades in about a third of a second; a near one also flashes the ground (light, not on Deck),
/// throws sparks and leaves a scorch that fades over some seconds. Colour: the pale blue-white of sky lightning.</summary>
public partial class LightningBolt : Node3D
{
    public static int Bolts { get; private set; }
    public static LightningBolt Last { get; private set; }
    public bool Far { get; private set; }
    public int Branches { get; private set; }
    public float Height { get; private set; }
    ImmediateMesh _mesh;
    StandardMaterial3D _mat;
    OmniLight3D _light;
    MeshInstance3D _scorch;
    StandardMaterial3D _scorchMat;
    float _t;
    readonly List<Vector3[]> _forks = new();
    readonly RandomNumberGenerator _rng = new();
    /// <summary>Tests: hold every bolt at this point of its life (seconds); below 0 plays normally.</summary>
    public static float DebugHold = -1f;

    public static LightningBolt Strike(Node world, Vector3 at, bool far)
    {
        if (world == null || !GodotObject.IsInstanceValid(world)) return null;
        var b = new LightningBolt { Name = far ? "FarBolt" : "LightningBolt", Far = far };
        b._rng.Seed = (ulong)(Bolts * 7919 + 13);
        world.AddChild(b);
        b.GlobalPosition = at;
        b.Build();
        Bolts++;
        Last = b;
        return b;
    }

    void Build()
    {
        Height = Far ? _rng.RandfRange(110f, 160f) : 70f;
        var top = new Vector3(_rng.RandfRange(-8f, 8f), Height, _rng.RandfRange(-8f, 8f));
        var main = Path(top, Vector3.Zero, Far ? 14 : 22, Far ? 9f : 4.5f);
        _forks.Add(main);
        int forks = Far ? 2 : 4;
        for (int i = 0; i < forks; i++)
        {
            int from = _rng.RandiRange(2, main.Length / 2);
            var start = main[from];
            var end = start + new Vector3(_rng.RandfRange(-1f, 1f), -_rng.RandfRange(0.3f, 0.7f), _rng.RandfRange(-1f, 1f)).Normalized() * start.Y * _rng.RandfRange(0.25f, 0.5f);
            _forks.Add(Path(start, end, 8, Far ? 5f : 2.5f));
        }
        Branches = _forks.Count - 1;
        _mesh = new ImmediateMesh();
        _mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            VertexColorUseAsAlbedo = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableFog = Far,
        };
        AddChild(new MeshInstance3D { Name = "Bolt", Mesh = _mesh, MaterialOverride = _mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        if (!Far)
        {
            if (!Remiris.Vfx.VfxDirector.Deck)
            {
                _light = new OmniLight3D { Name = "GroundFlash", LightColor = new Color("#CFDcFF"), LightEnergy = 6f, OmniRange = 14f, ShadowEnabled = false, Position = Vector3.Up * 2f };
                AddChild(_light);
            }
            var sparks = PowerFlair.Emitter(new Color(0.85f, 0.9f, 1f, 1f), 40, 0.45f, 0.03f, add: true, oneShot: true, local: false);
            sparks.Name = "Sparks";
            var pm = (ParticleProcessMaterial)sparks.ProcessMaterial;
            pm.EmissionSphereRadius = 0.3f; pm.Direction = Vector3.Up; pm.Spread = 70f; pm.InitialVelocityMin = 3f; pm.InitialVelocityMax = 7f; pm.Gravity = Vector3.Down * 9f;
            sparks.Position = Vector3.Up * 0.1f;
            AddChild(sparks);
            _scorchMat = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.05f, 0.04f, 0.04f, 0.75f), AlbedoTexture = PowerFlair.CrackTexture(), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                Roughness = 1f, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            };
            _scorch = new MeshInstance3D { Name = "Scorch", Mesh = new PlaneMesh { Size = Vector2.One * 3.2f }, MaterialOverride = _scorchMat, Position = Vector3.Up * 0.03f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(_scorch);
        }
        Draw(1f);
    }

    Vector3[] Path(Vector3 a, Vector3 b, int segs, float jitter)
    {
        var pts = new Vector3[segs + 1];
        for (int i = 0; i <= segs; i++)
        {
            float t = (float)i / segs;
            var p = a.Lerp(b, t);
            if (i > 0 && i < segs) p += new Vector3(_rng.RandfRange(-1f, 1f), _rng.RandfRange(-0.3f, 0.3f), _rng.RandfRange(-1f, 1f)) * jitter * (1f - Mathf.Abs(t - 0.5f));
            pts[i] = p;
        }
        return pts;
    }

    void Draw(float k)
    {
        _mesh.ClearSurfaces();
        if (k <= 0.01f) return;
        var cam = GetViewport()?.GetCamera3D();
        var camLocal = cam != null ? GlobalTransform.AffineInverse() * cam.GlobalPosition : new Vector3(0f, 2f, 30f);
        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        for (int f = 0; f < _forks.Count; f++)
        {
            var pts = _forks[f];
            float w = (f == 0 ? (Far ? 1.4f : 0.22f) : (Far ? 0.7f : 0.1f));
            // a soft wide glow ribbon and a thin bright core
            Ribbon(pts, camLocal, w * 4f, new Color(0.55f, 0.65f, 1f, 0.25f * k));
            Ribbon(pts, camLocal, w, new Color(0.92f, 0.95f, 1f, k));
        }
        _mesh.SurfaceEnd();
    }

    void Ribbon(Vector3[] pts, Vector3 cam, float w, Color c)
    {
        for (int i = 0; i < pts.Length - 1; i++)
        {
            var a = pts[i]; var b = pts[i + 1];
            var side = (b - a).Cross(cam - a).Normalized() * w;
            _mesh.SurfaceSetColor(c);
            _mesh.SurfaceAddVertex(a - side); _mesh.SurfaceAddVertex(a + side); _mesh.SurfaceAddVertex(b + side);
            _mesh.SurfaceAddVertex(a - side); _mesh.SurfaceAddVertex(b + side); _mesh.SurfaceAddVertex(b - side);
        }
    }

    public override void _Process(double delta)
    {
        _t = DebugHold >= 0f ? DebugHold : _t + (float)delta;
        // two flickers, then gone: 0-0.06 full, 0.06-0.1 dim, 0.1-0.16 full again, fade to 0.35
        float k = _t < 0.06f ? 1f : _t < 0.1f ? 0.25f : _t < 0.16f ? 0.9f : Mathf.Max(0f, 1f - (_t - 0.16f) / 0.19f);
        float soft = Remiris.Core.GameOptions.ReduceFlashes ? Constants.ReduceFlashesScale : 1f;
        Draw(k * soft);
        if (_light != null) _light.LightEnergy = 6f * k * soft;
        if (_scorchMat != null) _scorchMat.AlbedoColor = new Color(_scorchMat.AlbedoColor, 0.75f * Mathf.Clamp(1f - (_t - 2f) / 6f, 0f, 1f));
        if (DebugHold < 0f && _t > (Far ? 0.4f : 8f)) QueueFree();
    }
}
