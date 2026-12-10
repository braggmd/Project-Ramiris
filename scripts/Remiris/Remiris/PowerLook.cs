using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.Field;

/// <summary>v9 powers pass, step 2: one silhouette rule per power, so a power reads by its shape before its colour.
///   Pyre       rising flame tongues          (up, soft, licking)
///   Hoarfrost  hard crystal spikes           (out, sharp, snaps into place and stays)
///   Volt       jagged forks, white core      (out, thin, gone in a blink)
///   Dawnlight  a pillar and a halo           (vertical, clean, steady)
///   Draw       a dark core, a closing ring   (inward)
///   Thrum      nested rings                  (outward, in waves)
///   Aqua       a droplet crown and a ripple  (up then down, round)
/// The same rule is used at the hand while charging (Hand) and at the point of impact (Impact, added to every
/// PolarityFx.Burst). Colours come from PolarityVisuals. All sizes PROTOTYPE [GUESS], tuned by eye.</summary>
public static class PowerLook
{
    public static readonly IReadOnlyDictionary<Polarity, string> Rule = new Dictionary<Polarity, string>
    {
        { Polarity.Thermal, "flame tongues" }, { Polarity.Kinetic, "crystal spikes" }, { Polarity.Electrostatic, "jagged forks" },
        { Polarity.Luminous, "pillar and halo" }, { Polarity.Gravitational, "closing ring" }, { Polarity.Resonant, "nested rings" },
        { Polarity.Aqua, "droplet crown" },
    };

    public static int ImpactsBuilt { get; private set; }
    public static Polarity LastImpact { get; private set; }
    public static int LastImpactParts { get; private set; }

    static readonly Vector3[] Fan =
    {
        new(0f, 1f, 0f), new(0.8f, 0.6f, 0f), new(-0.8f, 0.6f, 0f), new(0f, 0.6f, 0.8f), new(0f, 0.6f, -0.8f),
        new(0.65f, 0.35f, 0.65f), new(-0.65f, 0.35f, 0.65f), new(0.65f, 0.35f, -0.65f), new(-0.65f, 0.35f, -0.65f),
    };

    static MeshInstance3D Part(Mesh mesh, StandardMaterial3D mat) =>
        new() { Mesh = mesh, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };

    /// <summary>A cone or spike whose base sits at the origin of the returned node and whose tip points along dir.</summary>
    static Node3D Spike(Vector3 dir, float height, float radius, int sides, StandardMaterial3D mat)
    {
        var pivot = new Node3D();
        var m = Part(new CylinderMesh { TopRadius = 0f, BottomRadius = radius, Height = height, RadialSegments = sides, Rings = 1 }, mat);
        m.Position = new Vector3(0f, height * 0.5f, 0f);
        pivot.AddChild(m);
        dir = dir.Normalized();
        var axis = Vector3.Up.Cross(dir);
        if (axis.LengthSquared() > 0.0001f) pivot.Basis = new Basis(axis.Normalized(), Vector3.Up.AngleTo(dir));
        return pivot;
    }

    static MeshInstance3D Torus(float radius, float thick, StandardMaterial3D mat) =>
        Part(new TorusMesh { InnerRadius = radius - thick, OuterRadius = radius, Rings = 32, RingSegments = 6 }, mat);

    /// <summary>Add this power's impact shape to an effect pulse. Returns how many parts were added.</summary>
    public static int Impact(FxPulse fx, Polarity p, bool negative, float scale = 1f)
    {
        if (p == Polarity.Thermal && negative) p = Polarity.Kinetic;   // the cold side of the old thermal pair looks like frost
        float s = Mathf.Clamp(scale, 0.5f, 2.5f);
        var col = PolarityVisuals.Color(p);
        var acc = PolarityVisuals.Core(p);
        int n = 0;
        void Add(Node3D node, Vector3 scaleFrom, Vector3 scaleTo, Vector3 move = default, bool snap = false)
        {
            fx.AddChild(node);
            fx.Anims.Add(new FxPulse.Anim(node, scaleFrom, scaleTo, node.Position, node.Position + move, snap));
            node.Scale = scaleFrom;
            n++;
        }
        switch (p)
        {
            case Polarity.Thermal:
                {
                    // v10 grounded look: real fire, not glowing cones. A licking column of soft additive flame (white-gold at
                    // the root, orange, then deep red), a puff of dark smoke above it, embers, and a heat bloom at the base.
                    var bloom = Bloom(new Color("#FF9A4A"), 0.32f);
                    fx.FadeMaterials.Add(bloom);
                    var glow = Part(new QuadMesh { Size = Vector2.One * 1.0f * s }, bloom);
                    glow.Position = Vector3.Up * 0.25f * s;
                    Add(glow, Vector3.One * 0.4f, Vector3.One * 1.1f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 2.4f, r = i == 0 ? 0f : 0.22f * s;
                        var tongue = Tongue(i == 0 ? new Color("#FFD9A0") : i % 2 == 0 ? new Color("#FF8A3A") : new Color("#E5532A"), (i == 0 ? 1.5f : 0.9f + 0.15f * i) * s, (i == 0 ? 0.62f : 0.45f) * s);
                        tongue.Position = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                        fx.FadeMaterials.Add((StandardMaterial3D)tongue.MaterialOverride);
                        Add(tongue, new Vector3(0.8f, 0.2f, 0.8f), new Vector3(1f, 1f + 0.12f * (i % 3), 1f), Vector3.Up * 0.1f * s);
                    }
                    Add(Fire(s, 40, 0.9f, oneShot: true), Vector3.One, Vector3.One);
                    var smoke = Smoke(s, 14, 1.6f);
                    smoke.Position = Vector3.Up * 0.9f * s;
                    Add(smoke, Vector3.One, Vector3.One);
                    Add(Embers(s, 18), Vector3.One, Vector3.One);
                    break;
                }
            case Polarity.Kinetic:
                {
                    // v10 grounded look: a cluster of real ice (six-sided crystals, lit, glassy, a cold sheen) grown from a
                    // white rime patch, not a white star. Spikes still snap into place and hold.
                    var (ice, frost) = IceMats();
                    fx.FadeMaterials.Add(ice); fx.FadeMaterials.Add(frost);
                    var rime = Part(new CylinderMesh { TopRadius = 1.15f * s, BottomRadius = 1.15f * s, Height = 0.01f, RadialSegments = 24, Rings = 1 }, Rime());
                    fx.FadeMaterials.Add((StandardMaterial3D)rime.MaterialOverride);
                    rime.Position = Vector3.Up * 0.01f;
                    Add(rime, Vector3.One * 0.3f, Vector3.One, default, snap: true);
                    var rng = new RandomNumberGenerator { Seed = 4021 };
                    for (int i = 0; i < 10; i++)
                    {
                        float yaw = i * 2.39996f + rng.RandfRange(-0.3f, 0.3f);
                        float tilt = i == 0 ? 0.08f : rng.RandfRange(0.25f, 0.95f);
                        var dir = new Vector3(Mathf.Cos(yaw) * Mathf.Sin(tilt), Mathf.Cos(tilt), Mathf.Sin(yaw) * Mathf.Sin(tilt));
                        float len = (i == 0 ? 1.35f : rng.RandfRange(0.45f, 1.05f)) * s, rad = (i == 0 ? 0.16f : rng.RandfRange(0.06f, 0.12f)) * s;
                        var c = Crystal(dir, len, rad, i % 3 == 2 ? frost : ice);
                        c.Position = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * (i == 0 ? 0f : rng.RandfRange(0.08f, 0.35f) * s);
                        Add(c, new Vector3(1f, 0.05f, 1f), Vector3.One, default, snap: true);
                    }
                    fx.AddChild(PolarityFx.Particles(new Color("#DDEBF5"), 16, 1.1f, 1.6f * s, Vector3.Down * 3f, 0.35f * s, size: 0.035f));
                    break;
                }
            case Polarity.Electrostatic:
                {
                    var bolt = PolarityFx.Glow(col, 1.8f, 0.95f);
                    var white = PolarityFx.Glow(PolarityVisuals.VoltCore, 3f, 1f);
                    fx.FadeMaterials.Add(bolt); fx.FadeMaterials.Add(white);
                    var rng = new RandomNumberGenerator { Seed = 7919 };
                    for (int i = 0; i < 6; i++)
                    {
                        var dir = Fan[(i + 1) % Fan.Length].Normalized();
                        var fork = new Node3D();
                        Vector3 prev = Vector3.Zero;
                        for (int k = 1; k <= 3; k++)
                        {
                            var next = dir * (0.38f * k * s) + new Vector3(rng.RandfRange(-1, 1), rng.RandfRange(-1, 1), rng.RandfRange(-1, 1)) * 0.14f * s;
                            var seg = next - prev;
                            var bar = Spike(seg, seg.Length(), 0.035f * s, 4, k == 1 ? white : bolt);
                            bar.Position = prev;
                            fork.AddChild(bar);
                            prev = next;
                        }
                        Add(fork, Vector3.One * 0.3f, Vector3.One * 1.15f, default, snap: true);
                    }
                    Add(Part(new SphereMesh { Radius = 0.16f * s, Height = 0.32f * s, RadialSegments = 10, Rings = 5 }, white), Vector3.One * 1.6f, Vector3.One * 0.2f);
                    break;
                }
            case Polarity.Luminous:
                {
                    var beam = PolarityFx.Glow(col, 2.2f, 0.75f);
                    var gold = PolarityFx.Glow(acc, 2.2f, 0.95f);
                    fx.FadeMaterials.Add(beam); fx.FadeMaterials.Add(gold);
                    var pillar = Part(new CylinderMesh { TopRadius = 0.07f * s, BottomRadius = 0.12f * s, Height = 3.2f * s, RadialSegments = 10, Rings = 1 }, beam);
                    pillar.Position = Vector3.Up * 1.4f * s;
                    Add(pillar, new Vector3(2.2f, 0.2f, 2.2f), new Vector3(0.5f, 1f, 0.5f), default, snap: true);
                    var halo = Torus(0.7f * s, 0.035f * s, gold);
                    halo.Position = Vector3.Up * 0.9f * s;
                    Add(halo, Vector3.One * 0.3f, Vector3.One * 1.25f);
                    var low = Torus(0.45f * s, 0.03f * s, gold);
                    low.Position = Vector3.Up * 0.1f;
                    Add(low, Vector3.One * 0.3f, Vector3.One * 1.6f);
                    break;
                }
            case Polarity.Gravitational:
                {
                    var dark = new StandardMaterial3D { AlbedoColor = PolarityVisuals.GravityCore, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
                    var rim = PolarityFx.Glow(col, 1.8f, 0.95f);
                    fx.FadeMaterials.Add(rim);
                    Add(Part(new SphereMesh { Radius = 0.3f * s, Height = 0.6f * s, RadialSegments = 16, Rings = 8 }, dark), Vector3.One * 0.4f, Vector3.One * 1.15f, default, snap: true);
                    for (int i = 0; i < 3; i++)
                    {
                        var ring = Torus(1f, 0.03f, rim);
                        ring.Rotation = new Vector3(i * 1.05f, i * 0.7f, 0f);
                        Add(ring, Vector3.One * (1.7f - 0.3f * i) * s, Vector3.One * 0.32f * s);
                    }
                    break;
                }
            case Polarity.Resonant:
                {
                    var wave = PolarityFx.Glow(col, 1.6f, 0.95f);
                    fx.FadeMaterials.Add(wave);
                    for (int i = 0; i < 4; i++)
                    {
                        var ring = Torus(1f, 0.045f - 0.006f * i, wave);
                        ring.Position = Vector3.Up * 0.05f;
                        Add(ring, Vector3.One * 0.15f, Vector3.One * (1.7f - 0.38f * i) * s);
                    }
                    var up = Torus(1f, 0.035f, wave);
                    up.Rotation = new Vector3(Mathf.Pi / 2f, 0f, 0f);
                    Add(up, Vector3.One * 0.15f, Vector3.One * 0.9f * s);
                    break;
                }
            case Polarity.Aqua:
                {
                    var water = PolarityFx.Glow(col, 1.8f, 0.75f);
                    var foam = PolarityFx.Glow(acc, 2.5f, 0.85f);
                    fx.FadeMaterials.Add(water); fx.FadeMaterials.Add(foam);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.Tau / 8f;
                        var outv = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        var drop = Part(new SphereMesh { Radius = 0.09f * s, Height = 0.24f * s, RadialSegments = 8, Rings = 4 }, i % 2 == 0 ? water : foam);
                        drop.Position = outv * 0.2f * s;
                        Add(drop, Vector3.One * 0.6f, Vector3.One * 1.1f, outv * 0.55f * s + Vector3.Up * (0.7f + 0.15f * (i % 2)) * s);
                    }
                    var column = Part(new SphereMesh { Radius = 0.16f * s, Height = 0.32f * s, RadialSegments = 10, Rings = 5 }, water);
                    Add(column, new Vector3(1.3f, 0.4f, 1.3f), new Vector3(0.6f, 3.2f, 0.6f), Vector3.Up * 0.5f * s);
                    var ripple = Torus(1f, 0.05f, foam);
                    ripple.Position = Vector3.Up * 0.04f;
                    Add(ripple, Vector3.One * 0.2f, Vector3.One * 1.3f * s);
                    fx.AddChild(PolarityFx.Particles(col, 12, 0.8f, 2.2f * s, Vector3.Down * 9f, 0.25f * s, size: 0.05f));
                    break;
                }
        }
        ImpactsBuilt++; LastImpact = p; LastImpactParts = n;
        return n;
    }

    // ---- v10 grounded look helpers (art thread 12/09): soft particles, lit ice
    static GradientTexture2D _dot;
    /// <summary>A soft round dot (white middle, clear edge) for flame, smoke and bloom sprites.</summary>
    public static GradientTexture2D SoftDot()
    {
        if (_dot != null) return _dot;
        var g = new Gradient();
        g.SetColor(0, new Color(1, 1, 1, 1)); g.SetColor(1, new Color(1, 1, 1, 0));
        g.AddPoint(0.35f, new Color(1, 1, 1, 0.55f));
        _dot = new GradientTexture2D { Gradient = g, Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f) };
        return _dot;
    }

    static ImageTexture _tear;
    /// <summary>A soft flame tongue: wide bright root, tapering to a point, soft edges (white; tinted by the material).</summary>
    static ImageTexture Teardrop()
    {
        if (_tear != null) return _tear;
        const int W = 64, H = 128;
        var img = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        for (int y = 0; y < H; y++)
        {
            float v = 1f - (y + 0.5f) / H;   // 0 bottom, 1 top
            float half = 0.46f * Mathf.Pow(Mathf.Sin(Mathf.Pi * Mathf.Clamp(v * 0.9f + 0.1f, 0f, 1f)), 0.7f) * Mathf.Pow(1f - v, 0.35f);
            for (int x = 0; x < W; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / W - 0.5f);
                float edge = half <= 0.001f ? 0f : Mathf.Clamp(1f - u / half, 0f, 1f);
                float a = Mathf.SmoothStep(0f, 0.7f, edge) * Mathf.Clamp(1.15f - v, 0f, 1f) * Mathf.SmoothStep(0f, 0.1f, v) * (v > 0.97f ? 0f : 1f);
                float core = Mathf.Clamp(edge * 1.4f - v * 0.6f, 0f, 1f);
                img.SetPixel(x, y, new Color(1f, 0.85f + 0.15f * core, 0.7f + 0.3f * core, a));
            }
        }
        return _tear = ImageTexture.CreateFromImage(img);
    }

    /// <summary>One flame tongue: a Y-billboard quad with the teardrop, base at the origin.</summary>
    static MeshInstance3D Tongue(Color c, float h, float w)
    {
        var m = new StandardMaterial3D
        {
            AlbedoColor = new Color(c, 0.85f), AlbedoTexture = Teardrop(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY, TextureRepeat = false, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        };
        return Part(new QuadMesh { Size = new Vector2(w, h), CenterOffset = new Vector3(0f, h * 0.5f, 0f) }, m);
    }

    static StandardMaterial3D Bloom(Color c, float alpha) => new()
    {
        AlbedoColor = new Color(c, alpha), AlbedoTexture = SoftDot(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
    };

    static GpuParticles3D Sprites(int amount, float life, bool oneShot, Gradient ramp, Curve size, float quad, bool add)
    {
        var mat = new StandardMaterial3D
        {
            ShadingMode = add ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, VertexColorUseAsAlbedo = true, AlbedoTexture = SoftDot(),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = add ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix,
        };
        var pm = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, Direction = Vector3.Up,
            ColorRamp = new GradientTexture1D { Gradient = ramp }, ScaleCurve = new CurveTexture { Curve = size }, ScaleMin = 0.7f, ScaleMax = 1.3f,
            AngleMin = 0f, AngleMax = 360f,
        };
        return new GpuParticles3D
        {
            Amount = amount, Lifetime = life, OneShot = oneShot, Explosiveness = oneShot ? 0.3f : 0f, Randomness = 0.4f, ProcessMaterial = pm,
            DrawPass1 = new QuadMesh { Size = Vector2.One * quad, Material = mat }, Emitting = true, LocalCoords = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-4, -1, -4), new Vector3(8, 8, 8)),
        };
    }

    /// <summary>Licking flame: white-gold root, orange body, deep red tips, gone by the top. s = size in metres-ish.</summary>
    public static GpuParticles3D Fire(float s, int amount, float life, bool oneShot)
    {
        var ramp = new Gradient();
        ramp.SetColor(0, new Color(1f, 0.88f, 0.6f, 0.55f));
        ramp.AddPoint(0.2f, new Color(1f, 0.55f, 0.16f, 0.5f));
        ramp.AddPoint(0.55f, new Color(0.75f, 0.2f, 0.05f, 0.28f));
        ramp.SetColor(ramp.GetPointCount() - 1, new Color(0.3f, 0.08f, 0.03f, 0f));
        var size = new Curve(); size.AddPoint(new Vector2(0f, 0.55f)); size.AddPoint(new Vector2(0.3f, 1f)); size.AddPoint(new Vector2(1f, 0.15f));
        var p = Sprites(amount, life, oneShot, ramp, size, 0.3f * s, add: true);
        var pm = (ParticleProcessMaterial)p.ProcessMaterial;
        pm.EmissionSphereRadius = 0.2f * s; pm.Spread = 10f;
        pm.InitialVelocityMin = 1.2f * s; pm.InitialVelocityMax = 2.6f * s;
        pm.Gravity = Vector3.Up * 1.6f * s; pm.DampingMin = 0.6f; pm.DampingMax = 1.2f;
        pm.TurbulenceEnabled = true; pm.TurbulenceNoiseStrength = 0.6f; pm.TurbulenceNoiseScale = 2.5f; pm.TurbulenceInfluenceMin = 0.05f; pm.TurbulenceInfluenceMax = 0.15f;
        return p;
    }

    static GpuParticles3D Smoke(float s, int amount, float life)
    {
        var ramp = new Gradient();
        ramp.SetColor(0, new Color(0.18f, 0.15f, 0.13f, 0f));
        ramp.AddPoint(0.2f, new Color(0.2f, 0.17f, 0.15f, 0.42f));
        ramp.SetColor(ramp.GetPointCount() - 1, new Color(0.32f, 0.3f, 0.29f, 0f));
        var size = new Curve(); size.AddPoint(new Vector2(0f, 0.4f)); size.AddPoint(new Vector2(1f, 1.4f));
        var p = Sprites(amount, life, true, ramp, size, 0.9f * s, add: false);
        var pm = (ParticleProcessMaterial)p.ProcessMaterial;
        pm.EmissionSphereRadius = 0.3f * s; pm.Spread = 25f;
        pm.InitialVelocityMin = 0.5f * s; pm.InitialVelocityMax = 1.1f * s; pm.Gravity = Vector3.Up * 0.4f;
        pm.DampingMin = 0.4f; pm.DampingMax = 0.8f;
        return p;
    }

    static GpuParticles3D Embers(float s, int amount)
    {
        var p = PolarityFx.Particles(new Color("#FFB060"), amount, 1.3f, 2.6f * s, new Vector3(0f, 0.8f, 0f), 0.3f * s, size: 0.035f, spread: 35f);
        var pm = (ParticleProcessMaterial)p.ProcessMaterial;
        pm.TurbulenceEnabled = true; pm.TurbulenceNoiseStrength = 1.2f; pm.TurbulenceInfluenceMin = 0.1f; pm.TurbulenceInfluenceMax = 0.3f;
        return p;
    }

    /// <summary>Glassy clear ice and a whiter frosted ice. Lit (they catch the scene's light), a faint cold sheen, rim.</summary>
    public static (StandardMaterial3D ice, StandardMaterial3D frost) IceMats() => (
        new StandardMaterial3D
        {
            AlbedoColor = new Color("#BFDCEB", 0.7f), Roughness = 0.08f, Metallic = 0f, MetallicSpecular = 0.9f,
            RimEnabled = true, Rim = 0.7f, RimTint = 0.2f, ClearcoatEnabled = true, Clearcoat = 0.8f, ClearcoatRoughness = 0.05f,
            EmissionEnabled = true, Emission = new Color("#7FB3D6"), EmissionEnergyMultiplier = 0.35f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        },
        new StandardMaterial3D
        {
            AlbedoColor = new Color("#E8F1F6", 0.92f), Roughness = 0.45f, RimEnabled = true, Rim = 0.5f, RimTint = 0.3f,
            EmissionEnabled = true, Emission = new Color("#A9CBE3"), EmissionEnergyMultiplier = 0.2f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        });

    static StandardMaterial3D Rime()
    {
        var g = new Gradient();
        g.SetColor(0, new Color(0.93f, 0.97f, 1f, 0.75f)); g.SetColor(1, new Color(0.93f, 0.97f, 1f, 0f));
        g.AddPoint(0.6f, new Color(0.9f, 0.95f, 1f, 0.45f));
        var t = new GradientTexture2D { Gradient = g, Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f) };
        return new StandardMaterial3D { AlbedoColor = new Color(1, 1, 1, 0.9f), AlbedoTexture = t, Roughness = 0.6f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
    }

    /// <summary>A six-sided ice crystal: prism body and a short point, base at the origin, pointing along dir.</summary>
    static Node3D Crystal(Vector3 dir, float len, float r, StandardMaterial3D mat)
    {
        var pivot = new Node3D();
        float body = len * 0.72f, tip = len - body;
        var b = Part(new CylinderMesh { TopRadius = r, BottomRadius = r * 0.8f, Height = body, RadialSegments = 6, Rings = 1 }, mat);
        b.Position = Vector3.Up * body * 0.5f;
        var t = Part(new CylinderMesh { TopRadius = 0f, BottomRadius = r, Height = tip, RadialSegments = 6, Rings = 1 }, mat);
        t.Position = Vector3.Up * (body + tip * 0.5f);
        pivot.AddChild(b); pivot.AddChild(t);
        dir = dir.Normalized();
        var axis = Vector3.Up.Cross(dir);
        if (axis.LengthSquared() > 0.0001f) pivot.Basis = new Basis(axis.Normalized(), Vector3.Up.AngleTo(dir));
        return pivot;
    }

    /// <summary>The small shape that sits at the casting hand while a power charges. Scale it with the charge.</summary>
    public static Node3D Hand(Polarity p)
    {
        var root = new Node3D { Name = "PowerHand_" + p };
        var col = PolarityVisuals.Color(p);
        var acc = PolarityVisuals.Core(p);
        switch (p)
        {
            case Polarity.Thermal:   // v10 grounded: a small live flame over the palm that lights the hand
                {
                    root.AddChild(Tongue(new Color("#FFB060"), 0.3f, 0.15f));
                    var f = Fire(0.32f, 22, 0.45f, oneShot: false);
                    f.LocalCoords = true;
                    root.AddChild(f);
                    var g = Part(new QuadMesh { Size = Vector2.One * 0.42f }, Bloom(acc, 0.55f));
                    g.Position = Vector3.Up * 0.06f;
                    root.AddChild(g);
                    root.AddChild(new OmniLight3D { LightColor = new Color("#FF9A4A"), LightEnergy = 0.9f, OmniRange = 1.6f, ShadowEnabled = false, Position = Vector3.Up * 0.1f });
                    break;
                }
            case Polarity.Kinetic:   // v10 grounded: a few lit ice crystals growing off the palm, a faint cold light
                {
                    var (ice, frost) = IceMats();
                    for (int i = 0; i < 5; i++) root.AddChild(Crystal(Fan[i], i == 0 ? 0.26f : 0.17f, i == 0 ? 0.045f : 0.032f, i % 2 == 0 ? ice : frost));
                    root.AddChild(new OmniLight3D { LightColor = new Color("#BFDDF2"), LightEnergy = 0.5f, OmniRange = 1.2f, ShadowEnabled = false });
                    break;
                }
            case Polarity.Electrostatic:
                for (int i = 0; i < 3; i++)
                {
                    var bar = Part(new BoxMesh { Size = new Vector3(0.02f, 0.02f, 0.36f) }, PolarityFx.Glow(i == 0 ? PolarityVisuals.VoltCore : col, 2.5f, 1f));
                    bar.Rotation = new Vector3(i * 1.1f, i * 2.1f, i * 0.6f);
                    root.AddChild(bar);
                }
                break;
            case Polarity.Luminous:
                root.AddChild(Part(new SphereMesh { Radius = 0.06f, Height = 0.12f, RadialSegments = 10, Rings = 5 }, PolarityFx.Glow(acc, 2.5f, 1f)));
                root.AddChild(Torus(0.17f, 0.012f, PolarityFx.Glow(col, 2f, 0.95f)));
                break;
            case Polarity.Gravitational:
                root.AddChild(Part(new SphereMesh { Radius = 0.09f, Height = 0.18f, RadialSegments = 12, Rings = 6 },
                    new StandardMaterial3D { AlbedoColor = PolarityVisuals.GravityCore, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded }));
                var tilt = Torus(0.16f, 0.012f, PolarityFx.Glow(col, 1.8f, 0.95f));
                tilt.Rotation = new Vector3(0.5f, 0f, 0.3f);
                root.AddChild(tilt);
                break;
            case Polarity.Resonant:
                root.AddChild(Torus(0.16f, 0.014f, PolarityFx.Glow(col, 1.8f, 0.95f)));
                root.AddChild(Torus(0.10f, 0.012f, PolarityFx.Glow(col, 1.8f, 0.95f)));
                var cross = Torus(0.13f, 0.012f, PolarityFx.Glow(acc, 1.8f, 0.95f));
                cross.Rotation = new Vector3(Mathf.Pi / 2f, 0f, 0f);
                root.AddChild(cross);
                break;
            case Polarity.Aqua:
                root.AddChild(Part(new SphereMesh { Radius = 0.09f, Height = 0.24f, RadialSegments = 10, Rings = 5 }, PolarityFx.Glow(col, 1.8f, 0.7f)));
                root.AddChild(Part(new SphereMesh { Radius = 0.035f, Height = 0.07f, RadialSegments = 8, Rings = 4 }, PolarityFx.Glow(acc, 3f, 0.9f)));
                break;
        }
        return root;
    }

    /// <summary>How the hand shape moves while it charges: spin speed (rad/s) and wobble (0..1).</summary>
    public static (float Spin, float Wobble) HandMotion(Polarity p) => p switch
    {
        Polarity.Thermal => (0f, 0.25f),
        Polarity.Kinetic => (0.6f, 0f),
        Polarity.Electrostatic => (26f, 0.35f),
        Polarity.Luminous => (1.2f, 0.05f),
        Polarity.Gravitational => (-5f, 0f),
        Polarity.Resonant => (7f, 0.15f),
        Polarity.Aqua => (0f, 0.3f),
        _ => (0f, 0f),
    };
}
