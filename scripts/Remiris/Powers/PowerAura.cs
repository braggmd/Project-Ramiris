using System;
using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.Field;

/// <summary>
/// 12/13 power flair, round 3: the body aura (Oriid's embodiment_auras_draft and embodiment_overflow_L1_L3_draft).
/// One per caster body, child of its visual (feet at the origin, facing -Z). It shows while a power is embodied, and,
/// once a power is deepened to Flood or Brim, faintly while that power is charged in a hand: a stronger caster looks
/// stronger. <see cref="Level"/> is the power's EmbodimentSurge overflow look (Spill 0.4, Run 0.6, Flood 0.8, Brim 1.0);
/// it sets how big and how many, fixed at creation. <see cref="Strength"/> (0..1) sets how much shows now.
/// Beats: a wind-up that overshoots (the peak) on open, then the held loop; <see cref="FadeOut"/> is the fade.
/// Per power, after the drafts:
///   Pyre       - embers rise off the body, flame licks round shoulders and hips (bigger and higher with depth)
///   Hoarfrost  - ice diamonds orbit at the shoulders, rime glitter falls, frost cracks the ground from Flood
///   Volt       - jagged arcs jump off the body (more and longer with depth), sparks
///   Aqua       - a column of droplets rises round the body (taller, denser), heavier drops fall off it
///   Thrum      - rings of pressure spread from the waist (more rings), a ground ring from Flood
///   Draw       - a tilted orbit ring, stones circling, grit drawn in
///   Dawnlight  - a warm bloom behind the body, sunburst rays (longer with depth), rising motes
///   Shadow     - Dawnlight's dark twin (shadow_look_sheet): a pool of dark under the feet, dark bands winding round
///                the body with a violet edge, dark smoke, the violet ring over the heart. No light, Mix blend.
/// Budget (12/10): at most 4 draws per aura (MultiMesh for diamonds, rings, stones, bands; one ImmediateMesh for every
/// arc), counts through <see cref="PowerFlair.N"/>, no shadows, no lights of its own. Sizes PROTOTYPE [GUESS], by eye.
/// </summary>
public partial class BodyAura : Node3D
{
    public static int Built { get; private set; }
    public static BodyAura Last { get; private set; }
    /// <summary>Screenshots and tests: hold every aura at this Shown (skips the wind-up).</summary>
    public static float DebugShown = -1f;

    public Polarity Power { get; private set; }
    public bool Dark { get; private set; }
    public float Level { get; private set; }
    public float Strength { get; set; } = 1f;
    public float Shown { get; private set; }
    public bool Fading { get; private set; }
    /// <summary>The highest Shown reached in the first half second (the wind-up's overshoot; tests read it).</summary>
    public float Peak { get; private set; }
    /// <summary>Draw-bearing parts (one draw each).</summary>
    public int Draws { get; private set; }
    public int Diamonds => _diamonds?.VisibleInstanceCount ?? 0;
    public int Rings => _rings?.VisibleInstanceCount ?? 0;
    public int Stones => _stones?.VisibleInstanceCount ?? 0;
    public int Arcs { get; private set; }
    public int ArcRedraws { get; private set; }

    float _t, _u, _fadeTime = 0.5f, _arcT;
    readonly List<(GpuParticles3D e, float ratio)> _emit = new();
    readonly List<(StandardMaterial3D m, float alpha)> _mats = new();
    MultiMesh _diamonds, _rings, _stones;
    ImmediateMesh _arcMesh;
    MeshInstance3D _arcNode, _bloom, _rays, _ground, _orbit;
    readonly RandomNumberGenerator _rng = new();

    /// <summary>A body aura for <paramref name="p"/> at overflow look <paramref name="level"/> (0.4 Spill .. 1.0 Brim).
    /// dark = Shadow (only for Luminous).</summary>
    public static BodyAura Create(Polarity p, float level, bool dark = false)
    {
        var a = new BodyAura { Name = "BodyAura", Power = p, Dark = dark && p == Polarity.Luminous, Level = Mathf.Clamp(level, 0.4f, 1f) };
        a._u = Mathf.InverseLerp(0.4f, 1f, a.Level);
        a._rng.Seed = (ulong)(1009 + (int)p * 97);
        a.Build();
        Built++;
        Last = a;
        return a;
    }

    /// <summary>The fade beat: everything thins out over <paramref name="seconds"/>, then the node frees itself.</summary>
    public void FadeOut(float seconds = 0.5f)
    {
        if (Fading) return;
        Fading = true;
        _fadeTime = Mathf.Max(0.05f, seconds);
        foreach (var (e, _) in _emit) if (IsInstanceValid(e)) e.Emitting = false;
    }

    // ---------------------------------------------------------------- build

    float M => 0.75f + 0.6f * _u;          // size by depth
    float Count(float a, float b) => a + (b - a) * _u;

    GpuParticles3D Emit(GpuParticles3D e, string name, float ratio)
    {
        e.Name = name;
        e.VisibilityAabb = new Aabb(new Vector3(-2.5f, -0.5f, -2.5f), new Vector3(5f, 4.5f, 5f));
        e.AmountRatio = ratio;
        AddChild(e);
        _emit.Add((e, ratio));
        Draws++;
        return e;
    }

    static ParticleProcessMaterial Pm(GpuParticles3D e) => (ParticleProcessMaterial)e.ProcessMaterial;

    static void Box(ParticleProcessMaterial pm, Vector3 extents)
    {
        pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box;
        pm.EmissionBoxExtents = extents;
    }

    static void Ring(ParticleProcessMaterial pm, float r, float inner, float height)
    {
        pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring;
        pm.EmissionRingAxis = Vector3.Up; pm.EmissionRingRadius = r; pm.EmissionRingInnerRadius = inner; pm.EmissionRingHeight = height;
    }

    StandardMaterial3D Mat(Color c, float alpha, Texture2D tex, bool add, BaseMaterial3D.BillboardModeEnum bill = BaseMaterial3D.BillboardModeEnum.Disabled, bool vertexColor = false)
    {
        var m = new StandardMaterial3D
        {
            AlbedoColor = new Color(c, alpha), AlbedoTexture = tex, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = add ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, BillboardMode = bill, TextureRepeat = false, VertexColorUseAsAlbedo = vertexColor,
            NoDepthTest = false,
        };
        _mats.Add((m, alpha));
        return m;
    }

    MeshInstance3D Part(string name, Mesh mesh, Material m, Vector3 at)
    {
        var mi = new MeshInstance3D { Name = name, Mesh = mesh, MaterialOverride = m, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(mi);
        Draws++;
        return mi;
    }

    MultiMesh Multi(string name, Mesh mesh, Material m, int count, bool colors)
    {
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = colors, Mesh = mesh, InstanceCount = count };
        mm.VisibleInstanceCount = count;
        var mi = new MultiMeshInstance3D { Name = name, Multimesh = mm, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(mi);
        Draws++;
        return mm;
    }

    void Build()
    {
        var tint = PowerFlair.Tint(Power, Dark);
        if (Dark) { BuildShadow(); return; }
        switch (Power)
        {
            case Polarity.Thermal:
                {
                    var embers = Emit(PowerFlair.Emitter(new Color(1f, 0.66f, 0.3f, 1f), 70, 1.3f, 0.035f, add: true, oneShot: false, local: false), "Embers", Count(0.35f, 1f));
                    var pm = Pm(embers); Box(pm, new Vector3(0.3f, 0.7f, 0.18f) * M); pm.Gravity = Vector3.Up * 1.6f;
                    pm.Direction = Vector3.Up; pm.Spread = 30f; pm.InitialVelocityMin = 0.2f; pm.InitialVelocityMax = 0.7f;
                    pm.TurbulenceEnabled = true; pm.TurbulenceNoiseStrength = 1.2f; pm.TurbulenceInfluenceMin = 0.08f; pm.TurbulenceInfluenceMax = 0.25f;
                    embers.Position = new Vector3(0f, 1.0f, 0f);
                    // flame licks round the shoulders and hips: a ring of fire that grows with depth
                    var fire = Emit(PowerLook.Fire(0.95f * M, PowerFlair.N(64), 0.55f + 0.3f * _u, oneShot: false), "Flames", Count(0.5f, 1f));
                    fire.LocalCoords = false;
                    var fpm = Pm(fire); Ring(fpm, 0.32f, 0.2f, 0.9f + 0.3f * _u);
                    fpm.InitialVelocityMin = 0.3f; fpm.InitialVelocityMax = 1.1f * M; fpm.Gravity = Vector3.Up * (1.6f + 1.6f * _u);
                    fire.Position = new Vector3(0f, 0.95f, 0f);
                    break;
                }
            case Polarity.Kinetic:
                {
                    var (ice, _) = PowerLook.IceMats();
                    ice.EmissionEnergyMultiplier = 0.9f;
                    ice.AlbedoColor = new Color("#D8ECF7", 0.9f);
                    _diamonds = Multi("Diamonds", new SphereMesh { RadialSegments = 4, Rings = 1, Radius = 0.05f * M, Height = 0.21f * M }, ice, 3 + Mathf.RoundToInt(4f * _u), false);
                    var glit = Emit(PowerFlair.Emitter(new Color(0.88f, 0.95f, 1f, 1f), 60, 1.5f, 0.03f, add: true, oneShot: false, local: false), "Rime", Count(0.4f, 1f));
                    var pm = Pm(glit); Box(pm, new Vector3(0.32f, 0.75f, 0.22f) * M); pm.Gravity = Vector3.Down * 0.5f; pm.InitialVelocityMax = 0.1f;
                    glit.Position = new Vector3(0f, 1.0f, 0f);
                    if (_u >= 0.5f)   // Flood and Brim: the ground frosts round the feet
                    {
                        _ground = Part("Frost", new PlaneMesh { Size = Vector2.One * (1.2f + 1.2f * _u) }, Mat(new Color("#E4F1FA"), 0.55f, PowerFlair.CrackTexture(), add: false), new Vector3(0f, 0.025f, 0f));
                    }
                    break;
                }
            case Polarity.Electrostatic:
                {
                    _arcMesh = new ImmediateMesh();
                    _arcNode = Part("Arcs", _arcMesh, Mat(new Color("#E2CCFF"), 0.95f, null, add: true, vertexColor: true), Vector3.Zero);
                    Arcs = 2 + Mathf.RoundToInt(3f * _u);
                    var sparks = Emit(PowerFlair.Emitter(new Color(0.9f, 0.8f, 1f, 1f), 28, 0.18f, 0.022f, add: true, oneShot: false, local: false), "Sparks", Count(0.4f, 1f));
                    var pm = Pm(sparks); pm.EmissionSphereRadius = 0.45f * M; pm.InitialVelocityMin = 1.2f; pm.InitialVelocityMax = 2.8f;
                    sparks.Position = new Vector3(0f, 1.0f, 0f);
                    break;
                }
            case Polarity.Aqua:
                {
                    var col = Emit(PowerFlair.Emitter(new Color(0.42f, 0.62f, 0.98f, 0.95f), 140, 1.5f + 0.7f * _u, 0.035f, add: true, oneShot: false, local: false), "Column", Count(0.4f, 1f));
                    var pm = Pm(col); Ring(pm, 0.42f * M, 0.12f, 0.1f);
                    pm.Direction = Vector3.Up; pm.Spread = 8f; pm.InitialVelocityMin = 0.25f; pm.InitialVelocityMax = 0.55f; pm.Gravity = Vector3.Up * (0.75f + 0.35f * _u);
                    pm.TangentialAccelMin = 0.4f; pm.TangentialAccelMax = 0.9f;
                    col.Position = new Vector3(0f, 0.05f, 0f);
                    var drops = Emit(PowerFlair.Emitter(new Color(0.78f, 0.86f, 0.97f, 0.85f), 22, 0.7f, 0.05f, add: false, oneShot: false, local: false), "Drops", Count(0.4f, 1f));
                    var dpm = Pm(drops); Box(dpm, new Vector3(0.35f, 0.2f, 0.2f) * M); dpm.Gravity = Vector3.Down * 4f; dpm.InitialVelocityMax = 0.3f;
                    drops.Position = new Vector3(0f, 1.25f, 0f);
                    break;
                }
            case Polarity.Resonant:
                {
                    var m = Mat(Colors.White, 1f, PowerLook.RingTex(), add: true, vertexColor: true);
                    _rings = Multi("Rings", new PlaneMesh { Size = Vector2.One * 2f }, m, 2 + Mathf.RoundToInt(2f * _u), true);
                    if (_u >= 0.5f) _ground = Part("Ground", new PlaneMesh { Size = Vector2.One * (1.8f + 1.4f * _u) }, Mat(tint, 0.4f, PowerLook.RingTex(), add: true), new Vector3(0f, 0.03f, 0f));
                    var motes = Emit(PowerFlair.Emitter(new Color(0.67f, 1f, 0.88f, 0.7f), 24, 1f, 0.03f, add: true, oneShot: false, local: true), "Motes", Count(0.4f, 1f));
                    var pm = Pm(motes); Ring(pm, 0.3f, 0.2f, 0.6f); pm.RadialAccelMin = 0.8f; pm.RadialAccelMax = 1.4f; pm.Gravity = Vector3.Zero;
                    motes.Position = new Vector3(0f, 1.0f, 0f);
                    break;
                }
            case Polarity.Gravitational:
                {
                    _orbit = Part("Orbit", new PlaneMesh { Size = Vector2.One * (1.5f + 0.7f * _u) }, Mat(tint, 0.6f, PowerLook.RingTex(), add: true), new Vector3(0f, 1.1f, 0f));
                    var rock = new StandardMaterial3D { AlbedoColor = new Color("#4E4656"), Roughness = 0.9f, EmissionEnabled = true, Emission = tint, EmissionEnergyMultiplier = 0.15f, RimEnabled = true, Rim = 0.5f };
                    _stones = Multi("Stones", new SphereMesh { RadialSegments = 5, Rings = 3, Radius = 0.05f, Height = 0.09f }, rock, 5 + Mathf.RoundToInt(7f * _u), false);
                    var grit = Emit(PowerFlair.Emitter(new Color(0.42f, 0.38f, 0.46f, 0.9f), 40, 0.9f, 0.03f, add: false, oneShot: false, local: true), "Grit", Count(0.4f, 1f));
                    var pm = Pm(grit); pm.EmissionSphereRadius = 1.2f * M; pm.RadialAccelMin = -3.2f; pm.RadialAccelMax = -2.4f; pm.Gravity = Vector3.Zero;
                    grit.Position = new Vector3(0f, 1.0f, 0f);
                    break;
                }
            default:   // Luminous: Dawnlight
                {
                    _bloom = Part("Bloom", new QuadMesh { Size = Vector2.One * (1.5f + 1.1f * _u) }, Mat(new Color("#F2CF78"), 0.3f, PowerLook.SoftDot(), add: true, bill: BaseMaterial3D.BillboardModeEnum.Enabled), new Vector3(0f, 1.05f, 0f));
                    _rays = Part("Rays", new QuadMesh { Size = Vector2.One * (2.0f + 2.8f * _u) }, Mat(new Color("#F5DFA0"), 0.42f, RaysTexture(), add: true, bill: BaseMaterial3D.BillboardModeEnum.Enabled), new Vector3(0f, 1.05f, 0f));
                    var motes = Emit(PowerFlair.Emitter(new Color(1f, 0.93f, 0.72f, 0.9f), 34, 1.4f, 0.03f, add: true, oneShot: false, local: false), "Motes", Count(0.4f, 1f));
                    var pm = Pm(motes); Box(pm, new Vector3(0.35f, 0.75f, 0.25f) * M); pm.Gravity = Vector3.Up * 0.6f; pm.InitialVelocityMax = 0.15f;
                    motes.Position = new Vector3(0f, 1.0f, 0f);
                    break;
                }
        }
    }

    /// <summary>Shadow, after shadow_look_sheet: the pool, the winding bands, dark smoke, the violet ring at the heart.</summary>
    void BuildShadow()
    {
        _ground = Part("Pool", new PlaneMesh { Size = Vector2.One * (1.3f + 1.1f * _u) }, Mat(Colors.White, 0.9f, PoolTexture(), add: false), new Vector3(0f, 0.02f, 0f));
        _rings = Multi("Bands", new PlaneMesh { Size = Vector2.One * 2f }, Mat(Colors.White, 1f, BandTexture(), add: false, vertexColor: true), 2 + Mathf.RoundToInt(2f * _u), true);
        var smoke = Emit(PowerFlair.Emitter(new Color(0.09f, 0.06f, 0.13f, 0.6f), 40, 1.3f, 0.16f, add: false, oneShot: false, local: false), "Smoke", Count(0.4f, 1f));
        var pm = Pm(smoke); Box(pm, new Vector3(0.3f, 0.7f, 0.2f) * M); pm.Gravity = Vector3.Up * 0.5f; pm.InitialVelocityMax = 0.1f;
        smoke.Position = new Vector3(0f, 1.0f, 0f);
        _bloom = Part("Heart", new QuadMesh { Size = Vector2.One * 0.12f }, Mat(new Color("#9B6BE8"), 0.95f, PowerLook.RingTex(), add: true, bill: BaseMaterial3D.BillboardModeEnum.Enabled), new Vector3(0f, 1.32f, -0.2f));
    }

    // ---------------------------------------------------------------- loop

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _t += dt;
        if (Fading)
        {
            Shown = Mathf.Max(0f, Shown - dt / _fadeTime);
            if (Shown <= 0f) { QueueFree(); return; }
        }
        else if (DebugShown >= 0f) Shown = DebugShown;
        else if (_t < 0.3f)
        {
            // wind-up: open with an overshoot (the peak in the first quarter), then settle to the held strength
            float x = _t / 0.3f, c1 = 1.9f, c3 = c1 + 1f;
            Shown = Strength * (1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f));
        }
        else Shown = Mathf.MoveToward(Shown, Strength, dt * 3f);
        if (_t < 0.5f) Peak = Mathf.Max(Peak, Shown);
        float k = Mathf.Clamp(Shown, 0f, 1.3f);
        foreach (var (e, ratio) in _emit)
        {
            if (!IsInstanceValid(e)) continue;
            float want = Mathf.Clamp(ratio * Mathf.Min(k, 1f), 0.02f, 1f);
            if (Mathf.Abs(e.AmountRatio - want) > 0.03f) e.AmountRatio = want;
        }
        foreach (var (m, a) in _mats) m.AlbedoColor = new Color(m.AlbedoColor, Mathf.Clamp(a * k, 0f, 1f));
        Animate(dt, k);
    }

    void Animate(float dt, float k)
    {
        if (_diamonds != null)
        {
            int n = _diamonds.VisibleInstanceCount;
            float r = 0.5f + 0.15f * _u;
            for (int i = 0; i < n; i++)
            {
                float a = _t * 0.9f + i * Mathf.Tau / n;
                var pos = new Vector3(Mathf.Cos(a) * r, 1.35f + 0.12f * Mathf.Sin(_t * 1.7f + i * 2.1f), Mathf.Sin(a) * r);
                _diamonds.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, _t * 2.2f + i), pos).ScaledLocal(Vector3.One * Mathf.Max(0.01f, Mathf.Min(k, 1f))));
            }
        }
        if (_rings != null)
        {
            int n = _rings.VisibleInstanceCount;
            for (int i = 0; i < n; i++)
            {
                if (Dark)
                {
                    // dark bands wind round the body at three heights, each turning its own way
                    float h = 0.65f + 0.8f * (n == 1 ? 0.5f : (float)i / (n - 1));
                    float r = 0.42f + 0.12f * _u + 0.04f * Mathf.Sin(_t * 1.3f + i);
                    var b = new Basis(Vector3.Up, _t * (i % 2 == 0 ? 0.9f : -0.7f)) * new Basis(Vector3.Right, 0.18f * Mathf.Sin(_t * 0.8f + i * 1.9f));
                    _rings.SetInstanceTransform(i, new Transform3D(b.Scaled(new Vector3(r, 1f, r)), new Vector3(0f, h + 0.05f * Mathf.Sin(_t * 1.1f + i), 0f)));
                    _rings.SetInstanceColor(i, new Color(1f, 1f, 1f, 0.92f * Mathf.Min(k, 1f)));
                }
                else
                {
                    // Thrum: rings of pressure leave the waist and spread, fading as they go
                    float f = Mathf.PosMod(_t * 0.6f + (float)i / n, 1f);
                    float r = 0.35f + (0.55f + 0.9f * _u) * f;
                    var b = new Basis(Vector3.Forward, 0.12f * Mathf.Sin(i * 2.3f)) * new Basis(Vector3.Right, 0.1f * Mathf.Cos(i * 1.7f));
                    _rings.SetInstanceTransform(i, new Transform3D(b.Scaled(new Vector3(r, 1f, r)), new Vector3(0f, 1.0f + 0.05f * i, 0f)));
                    var c = PowerFlair.Tint(Polarity.Resonant).Lightened(0.25f);
                    _rings.SetInstanceColor(i, new Color(c, 1f * Mathf.Pow(1f - f, 1.2f) * Mathf.SmoothStep(0f, 0.12f, f) * Mathf.Min(k, 1f)));
                }
            }
        }
        if (_stones != null)
        {
            int n = _stones.VisibleInstanceCount;
            for (int i = 0; i < n; i++)
            {
                float seed = i * 1.618f;
                float r = 0.5f + 0.35f * Mathf.PosMod(seed, 1f) + 0.2f * _u;
                float a = _t * (0.8f + 0.5f * Mathf.PosMod(seed * 3f, 1f)) + seed * 2.4f;
                float y = 0.55f + 1.15f * Mathf.PosMod(seed * 7f, 1f) + 0.08f * Mathf.Sin(_t * 2f + seed);
                float s = (0.6f + 0.9f * Mathf.PosMod(seed * 5f, 1f)) * (0.8f + 0.5f * _u) * Mathf.Min(k, 1f);
                var bas = new Basis(new Vector3(0.3f, 1f, 0.2f).Normalized(), _t * 1.5f + seed).Scaled(Vector3.One * Mathf.Max(0.01f, s));
                _stones.SetInstanceTransform(i, new Transform3D(bas, new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)));
            }
        }
        if (_orbit != null) _orbit.Basis = new Basis(Vector3.Up, _t * 0.5f) * new Basis(Vector3.Right, 0.35f);
        if (_ground != null && !Dark && Power == Polarity.Resonant) _ground.Scale = Vector3.One * (0.85f + 0.15f * Mathf.Sin(_t * 4f));
        if (_rays != null) _rays.Scale = Vector3.One * (0.95f + 0.05f * Mathf.Sin(_t * 2.3f));
        if (_bloom != null && !Dark) _bloom.Scale = Vector3.One * (0.92f + 0.08f * Mathf.Sin(_t * 1.7f));
        if (_arcMesh != null)
        {
            _arcT -= dt;
            if (_arcT <= 0f) { _arcT = 0.065f; DrawArcs(k); }
        }
    }

    /// <summary>Volt: every arc is a camera-facing ribbon (one ImmediateMesh, one draw), redrawn ~15 times a second.</summary>
    void DrawArcs(float k)
    {
        _arcMesh.ClearSurfaces();
        if (k <= 0.02f || !IsInsideTree()) return;
        ArcRedraws++;
        var cam = GetViewport()?.GetCamera3D();
        var camLocal = cam != null ? GlobalTransform.AffineInverse() * cam.GlobalPosition : new Vector3(0f, 1.5f, 4f);
        _arcMesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        for (int a = 0; a < Arcs; a++)
        {
            float ang = _rng.RandfRange(0f, Mathf.Tau);
            var start = new Vector3(Mathf.Cos(ang) * 0.22f, _rng.RandfRange(0.45f, 1.6f), Mathf.Sin(ang) * 0.16f);
            var dir = new Vector3(Mathf.Cos(ang), _rng.RandfRange(-0.6f, 0.9f), Mathf.Sin(ang)).Normalized();
            float len = (0.35f + 0.65f * _u) * _rng.RandfRange(0.7f, 1.25f) * Mathf.Min(k, 1f);
            var pts = new List<Vector3> { start };
            int segs = 6;
            for (int s = 1; s <= segs; s++)
            {
                var p = start + dir * (len * s / segs) + new Vector3(_rng.RandfRange(-1f, 1f), _rng.RandfRange(-1f, 1f), _rng.RandfRange(-1f, 1f)) * 0.07f * M;
                pts.Add(p);
                if (s == 3 && _rng.Randf() < 0.5f)   // a short branch
                {
                    var bdir = (dir + new Vector3(_rng.RandfRange(-1f, 1f), _rng.RandfRange(-0.5f, 1f), _rng.RandfRange(-1f, 1f))).Normalized();
                    Ribbon(new[] { p, p + bdir * len * 0.25f, p + bdir * len * 0.45f }, camLocal, 0.009f, k);
                }
            }
            Ribbon(pts.ToArray(), camLocal, 0.014f, k);
        }
        _arcMesh.SurfaceEnd();
    }

    void Ribbon(Vector3[] pts, Vector3 cam, float w, float k)
    {
        var core = new Color(0.95f, 0.9f, 1f, Mathf.Min(k, 1f));
        for (int i = 0; i < pts.Length - 1; i++)
        {
            var a = pts[i]; var b = pts[i + 1];
            var side = (b - a).Cross(cam - a).Normalized() * w * (1f - 0.5f * i / pts.Length);
            _arcMesh.SurfaceSetColor(core);
            _arcMesh.SurfaceAddVertex(a - side); _arcMesh.SurfaceAddVertex(a + side); _arcMesh.SurfaceAddVertex(b + side);
            _arcMesh.SurfaceAddVertex(a - side); _arcMesh.SurfaceAddVertex(b + side); _arcMesh.SurfaceAddVertex(b - side);
        }
    }

    // ---------------------------------------------------------------- textures (procedural, cached)

    static ImageTexture _raysTex, _pool, _band;

    /// <summary>Dawnlight's sunburst: long and short soft rays round a clear middle (white; tinted by the material).</summary>
    internal static ImageTexture RaysTexture()
    {
        if (_raysTex != null) return _raysTex;
        const int S = 256;
        var img = Image.CreateEmpty(S, S, false, Image.Format.Rgba8);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
            float r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
            float ray = 0f;
            for (int i = 0; i < 14; i++)
            {
                float ra = i * Mathf.Tau / 14f + (i % 2) * 0.11f;
                float reach = i % 2 == 0 ? 0.98f : 0.66f;
                float d = Mathf.Abs(Mathf.Wrap(a - ra, -Mathf.Pi, Mathf.Pi));
                float width = 0.035f * (1f - r / reach) + 0.004f;
                if (r < reach) ray = Mathf.Max(ray, Mathf.Clamp(1f - d / width, 0f, 1f) * Mathf.SmoothStep(0.12f, 0.3f, r) * (1f - r / reach));
            }
            img.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp(ray, 0f, 1f)));
        }
        return _raysTex = ImageTexture.CreateFromImage(img);
    }

    /// <summary>Shadow's pool: a soft-edged violet-black disc with a thin violet rim.</summary>
    internal static ImageTexture PoolTexture()
    {
        if (_pool != null) return _pool;
        const int S = 128;
        var img = Image.CreateEmpty(S, S, false, Image.Format.Rgba8);
        var dark = new Color(0.05f, 0.03f, 0.08f); var rim = new Color("#7E52C9");
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float body = 1f - Mathf.SmoothStep(0.78f, 0.95f, r);
            float edge = Mathf.Clamp(1f - Mathf.Abs(r - 0.86f) / 0.05f, 0f, 1f);
            var c = dark.Lerp(rim, edge * 0.85f);
            img.SetPixel(x, y, new Color(c, Mathf.Max(body * 0.85f, edge * 0.9f)));
        }
        return _pool = ImageTexture.CreateFromImage(img);
    }

    /// <summary>Shadow's band: a flat ring of dark with violet edges (seen from the side it reads as a dark ribbon).</summary>
    internal static ImageTexture BandTexture()
    {
        if (_band != null) return _band;
        const int S = 128;
        var img = Image.CreateEmpty(S, S, false, Image.Format.Rgba8);
        var dark = new Color(0.07f, 0.05f, 0.11f); var rim = new Color("#8E5FE0");
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float band = Mathf.Clamp(1f - Mathf.Abs(r - 0.85f) / 0.1f, 0f, 1f);
            float edge = Mathf.Clamp(1f - Mathf.Abs(Mathf.Abs(r - 0.85f) - 0.085f) / 0.022f, 0f, 1f);
            var c = dark.Lerp(rim, edge);
            img.SetPixel(x, y, new Color(c, Mathf.Clamp(Mathf.SmoothStep(0f, 0.4f, band) * 0.95f + edge * 0.6f, 0f, 1f)));
        }
        return _band = ImageTexture.CreateFromImage(img);
    }
}
