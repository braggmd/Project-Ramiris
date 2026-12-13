using System;
using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.Field;

/// <summary>12/13 power flair pass (Oriid: the powers lost their visual flair; direction rethink report section 4).
/// Every cast now has three beats, after Riot's VFX rule: a short WIND-UP at the hand circle, a PEAK in the first quarter
/// of the release (brightest value, a light flash), then a soft FADE. Bodies of effects sit in mid values; only the flash
/// core goes near white. The look stays grounded (lit dust, real fire and ice); the circle is the one stylised signature.
///
/// Parts:
///   HandSigil        the hand circle, in the world at the casting hand, facing the aim, one motif per power; it opens,
///                    grows and brightens with the charge, and wind-up particles flow into it
///   Release          the peak: the circle blows out, a burst leaves along the aim, a short light flash
///   Trail / Leave    a particle trail on every thrown shot, left behind to fade when the shot ends
/// Particle counts go through VfxDirector.AmountRatio (Deck 0.5, split 0.6), so the 12/10 budgets hold. On a Deck the
/// trails carry no light of their own (the release flash keeps its short one). Cost while casting: a held hand adds 3
/// draws (circle, echo, wind-up; Hoarfrost 4), a release flash 4-6 for under half a second, a shot trail 1-3.
/// All sizes and counts PROTOTYPE [GUESS], tuned by eye.</summary>
public static partial class PowerFlair
{
    public static int SigilsBuilt { get; internal set; }
    public static int FlashesPlayed { get; private set; }
    public static int TrailsBuilt { get; private set; }
    public static int TrailsLeft { get; private set; }
    public static Polarity LastFlash { get; private set; }
    public static int LastFlashParts { get; private set; }

    /// <summary>The signature motif per power (the shape inside the hand circle).</summary>
    public static readonly IReadOnlyDictionary<Polarity, string> Motif = new Dictionary<Polarity, string>
    {
        { Polarity.Thermal, "six licking flame petals" }, { Polarity.Kinetic, "six-armed frost star in a hexagon" },
        { Polarity.Electrostatic, "jagged eight-point fork star" }, { Polarity.Aqua, "two rippling water rings and a drop" },
        { Polarity.Resonant, "three even hum rings" }, { Polarity.Gravitational, "four arms spiralling inward" },
        { Polarity.Luminous, "twelve long and short rays" },
    };

    /// <summary>Particle count after the platform ratio (Deck, split screen, the player's particle setting).</summary>
    public static int N(int n) => Math.Max(1, Mathf.RoundToInt(n * Remiris.Vfx.VfxDirector.AmountRatio));

    /// <summary>Mid-value circle colour per power (not pure white; the pale and deep primaries are pulled to the middle).</summary>
    public static Color Tint(Polarity p, bool dark = false)
    {
        if (dark) return new Color("#3A2E52");
        return p switch
        {
            Polarity.Thermal => new Color("#FF7A2E"),
            Polarity.Kinetic => new Color("#8FC2EC"),
            Polarity.Electrostatic => new Color("#B57CF2"),
            Polarity.Aqua => new Color("#4F86F0"),
            Polarity.Resonant => new Color("#3FD6A8"),
            Polarity.Gravitational => new Color("#8F74D6"),
            Polarity.Luminous => new Color("#F2CF78"),
            _ => PolarityVisuals.Color(p),
        };
    }

    // ---------------------------------------------------------------- the circle art (procedural, cached per power)

    static readonly Dictionary<(Polarity, bool), ImageTexture> _tex = new();
    const int Px = 192;

    /// <summary>The hand circle picture for a power: white lines on clear (tinted by the material). Built once, cached.</summary>
    public static ImageTexture SigilTexture(Polarity p, bool dark = false)
    {
        if (_tex.TryGetValue((p, dark), out var t) && GodotObject.IsInstanceValid(t)) return t;
        var a = new float[Px * Px];
        float lw = 2.2f / Px;   // a hair line in -1..1 space
        // the frame every circle shares: a strong rim, a thin inner rim, notches between them
        Ring(a, 0.93f, lw * 2.4f);
        Ring(a, 0.80f, lw * 1.1f);
        int notches = p switch { Polarity.Kinetic => 6, Polarity.Resonant => 9, Polarity.Electrostatic => 16, Polarity.Luminous => 24, _ => 12 };
        for (int i = 0; i < notches; i++)
        {
            float q = i * Mathf.Tau / notches;
            var d = new Vector2(Mathf.Cos(q), Mathf.Sin(q));
            Seg(a, d * 0.81f, d * (i % 2 == 0 ? 0.92f : 0.87f), lw * 1.3f);
        }
        var motif = dark ? Polarity.Luminous : p;
        switch (motif)
        {
            case Polarity.Thermal:   // six flame petals that lick round the same way, a small heart
                for (int i = 0; i < 6; i++)
                {
                    float b = i * Mathf.Tau / 6f;
                    Petal(a, b, 0.2f, 0.72f, 0.34f, 0.55f, lw * 1.6f);
                }
                Ring(a, 0.16f, lw * 1.6f);
                break;
            case Polarity.Kinetic:   // a hexagon and a six-armed frost star with side branches
                Poly(a, 6, 0.7f, Mathf.Pi / 6f, lw * 1.4f);
                Poly(a, 6, 0.2f, 0f, lw * 1.2f);
                for (int i = 0; i < 6; i++)
                {
                    float b = i * Mathf.Tau / 6f;
                    var d = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                    Seg(a, d * 0.2f, d * 0.74f, lw * 1.8f);
                    foreach (float at in new[] { 0.38f, 0.54f })
                        foreach (int side in new[] { -1, 1 })
                        {
                            float bb = b + side * Mathf.Pi / 3f;
                            Seg(a, d * at, d * at + new Vector2(Mathf.Cos(bb), Mathf.Sin(bb)) * (0.66f - at) * 0.55f, lw * 1.2f);
                        }
                }
                break;
            case Polarity.Electrostatic:   // a jagged eight-point fork star, kinks on every arm
                {
                    var rng = new RandomNumberGenerator { Seed = 515 };
                    Vector2 prev = Vector2.Zero, first = Vector2.Zero;
                    for (int i = 0; i <= 16; i++)
                    {
                        float q = (i % 16) * Mathf.Tau / 16f;
                        float r = i % 2 == 0 ? 0.74f : 0.3f;
                        var pt = new Vector2(Mathf.Cos(q), Mathf.Sin(q)) * r;
                        if (i == 0) { first = pt; prev = pt; continue; }
                        if (i == 16) pt = first;
                        var mid = (prev + pt) * 0.5f + new Vector2(rng.RandfRange(-1, 1), rng.RandfRange(-1, 1)) * 0.05f;
                        Seg(a, prev, mid, lw * 1.5f); Seg(a, mid, pt, lw * 1.5f);
                        prev = pt;
                    }
                    Ring(a, 0.12f, lw * 1.4f);
                    break;
                }
            case Polarity.Aqua:   // two rings that ripple against each other, a drop in the middle
                Wave(a, 0.62f, 0.045f, 8, 0f, lw * 1.5f);
                Wave(a, 0.44f, 0.035f, 8, Mathf.Pi, lw * 1.2f);
                Drop(a, 0.17f, lw * 1.5f);
                break;
            case Polarity.Resonant:   // three even rings (the hum) and short tuning bars
                Ring(a, 0.66f, lw * 1.4f); Ring(a, 0.46f, lw * 1.4f); Ring(a, 0.26f, lw * 1.4f);
                for (int i = 0; i < 3; i++)
                {
                    float q = i * Mathf.Tau / 3f + Mathf.Pi / 2f;
                    var d = new Vector2(Mathf.Cos(q), Mathf.Sin(q));
                    Seg(a, d * 0.68f, d * 0.78f, lw * 2f);
                }
                break;
            case Polarity.Gravitational:   // four arms that wind inward to a closed core
                for (int i = 0; i < 4; i++)
                {
                    float b = i * Mathf.Tau / 4f;
                    Vector2 prev = new(Mathf.Cos(b) * 0.74f, Mathf.Sin(b) * 0.74f);
                    for (int k = 1; k <= 28; k++)
                    {
                        float u = k / 28f, r = Mathf.Lerp(0.74f, 0.12f, u), q = b + u * Mathf.Pi * 1.4f;
                        var pt = new Vector2(Mathf.Cos(q), Mathf.Sin(q)) * r;
                        Seg(a, prev, pt, lw * Mathf.Lerp(1.8f, 1.0f, u));
                        prev = pt;
                    }
                }
                Ring(a, 0.12f, lw * 2f);
                break;
            default:   // Luminous (and Shadow, its dark twin): twelve long and short rays round a sun
                for (int i = 0; i < 12; i++)
                {
                    float q = i * Mathf.Tau / 12f;
                    var d = new Vector2(Mathf.Cos(q), Mathf.Sin(q));
                    Seg(a, d * 0.24f, d * (i % 2 == 0 ? 0.74f : 0.5f), lw * (i % 2 == 0 ? 1.8f : 1.2f));
                }
                Ring(a, 0.18f, lw * 1.8f);
                break;
        }
        var img = Image.CreateEmpty(Px, Px, false, Image.Format.Rgba8);
        for (int y = 0; y < Px; y++)
            for (int x = 0; x < Px; x++)
            {
                float v = Mathf.Clamp(a[y * Px + x], 0f, 1f);
                img.SetPixel(x, y, new Color(1f, 1f, 1f, v));
            }
        img.GenerateMipmaps();
        t = ImageTexture.CreateFromImage(img);
        _tex[(p, dark)] = t;
        return t;
    }

    // tiny anti-aliased line rasteriser in -1..1 space (y down is fine; the circles are symmetric enough)
    static float Feather => 1.6f / Px;
    static void Plot(float[] a, int x, int y, float v)
    {
        if (x < 0 || y < 0 || x >= Px || y >= Px) return;
        int i = y * Px + x;
        if (v > a[i]) a[i] = v;
    }
    static Vector2 ToPx(Vector2 p) => new((p.X * 0.5f + 0.5f) * Px, (p.Y * 0.5f + 0.5f) * Px);
    static void Seg(float[] a, Vector2 p0, Vector2 p1, float w)
    {
        var a0 = ToPx(p0); var a1 = ToPx(p1);
        float pad = (w + Feather) * Px * 0.5f + 1f;
        int x0 = (int)Mathf.Floor(Mathf.Min(a0.X, a1.X) - pad), x1 = (int)Mathf.Ceil(Mathf.Max(a0.X, a1.X) + pad);
        int y0 = (int)Mathf.Floor(Mathf.Min(a0.Y, a1.Y) - pad), y1 = (int)Mathf.Ceil(Mathf.Max(a0.Y, a1.Y) + pad);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var q = new Vector2((x + 0.5f) / Px * 2f - 1f, (y + 0.5f) / Px * 2f - 1f);
                var ab = p1 - p0;
                float h = ab.LengthSquared() < 1e-8f ? 0f : Mathf.Clamp((q - p0).Dot(ab) / ab.LengthSquared(), 0f, 1f);
                float d = (q - (p0 + ab * h)).Length();
                Plot(a, x, y, 1f - Mathf.SmoothStep(w * 0.5f, w * 0.5f + Feather, d));
            }
    }
    static void Ring(float[] a, float r, float w)
    {
        for (int y = 0; y < Px; y++)
            for (int x = 0; x < Px; x++)
            {
                var q = new Vector2((x + 0.5f) / Px * 2f - 1f, (y + 0.5f) / Px * 2f - 1f);
                float d = Mathf.Abs(q.Length() - r);
                if (d < w + Feather * 2f) Plot(a, x, y, 1f - Mathf.SmoothStep(w * 0.5f, w * 0.5f + Feather, d));
            }
    }
    static void Poly(float[] a, int n, float r, float rot, float w)
    {
        for (int i = 0; i < n; i++)
        {
            float q0 = rot + i * Mathf.Tau / n, q1 = rot + (i + 1) * Mathf.Tau / n;
            Seg(a, new Vector2(Mathf.Cos(q0), Mathf.Sin(q0)) * r, new Vector2(Mathf.Cos(q1), Mathf.Sin(q1)) * r, w);
        }
    }
    static void Wave(float[] a, float r, float amp, int lobes, float phase, float w)
    {
        const int K = 96;
        Vector2 prev = default;
        for (int k = 0; k <= K; k++)
        {
            float q = k * Mathf.Tau / K, rr = r + amp * Mathf.Sin(q * lobes + phase);
            var pt = new Vector2(Mathf.Cos(q), Mathf.Sin(q)) * rr;
            if (k > 0) Seg(a, prev, pt, w);
            prev = pt;
        }
    }
    /// <summary>A flame petal: two curved sides from the root to a tip that leans round (curl), at angle b.</summary>
    static void Petal(float[] a, float b, float r0, float r1, float width, float curl, float w)
    {
        foreach (int side in new[] { -1, 1 })
        {
            Vector2 prev = default;
            for (int k = 0; k <= 14; k++)
            {
                float u = k / 14f;
                float q = b + curl * u * u + side * width * Mathf.Sin(Mathf.Pi * Mathf.Pow(u, 0.8f)) * (1f - u * 0.4f) * 0.5f;
                var pt = new Vector2(Mathf.Cos(q), Mathf.Sin(q)) * Mathf.Lerp(r0, r1, u);
                if (k > 0) Seg(a, prev, pt, w);
                prev = pt;
            }
        }
    }
    static void Drop(float[] a, float r, float w)
    {
        Vector2 prev = default;
        for (int k = 0; k <= 40; k++)
        {
            float q = k * Mathf.Tau / 40f;
            float rr = r * (0.75f + 0.25f * Mathf.Sin(q));   // pointed upward in the picture
            var pt = new Vector2(Mathf.Cos(q) * rr * (1f - 0.35f * Mathf.Max(0f, -Mathf.Sin(q))), -Mathf.Sin(q) * r * 0.9f + r * 0.15f);
            if (k > 0) Seg(a, prev, pt, w);
            prev = pt;
        }
    }

    // ---------------------------------------------------------------- particles

    static StandardMaterial3D Sprite(bool add) => new()
    {
        ShadingMode = add ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, VertexColorUseAsAlbedo = true, AlbedoTexture = PowerLook.SoftDot(),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = add ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix,
    };

    internal static GpuParticles3D Emitter(Color c, int amount, float life, float size, bool add, bool oneShot, bool local)
    {
        var ramp = new Gradient();
        ramp.SetColor(0, new Color(c, 0f));
        ramp.AddPoint(0.15f, c);
        ramp.SetColor(ramp.GetPointCount() - 1, new Color(c, 0f));
        var pm = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.05f,
            ColorRamp = new GradientTexture1D { Gradient = ramp }, ScaleMin = 0.6f, ScaleMax = 1.3f, AngleMin = 0f, AngleMax = 360f,
            Spread = 180f,
        };
        return new GpuParticles3D
        {
            Amount = N(amount), Lifetime = life, OneShot = oneShot, Explosiveness = oneShot ? 0.8f : 0f, Randomness = 0.3f,
            ProcessMaterial = pm, DrawPass1 = new QuadMesh { Size = Vector2.One * size, Material = Sprite(add) }, Emitting = true,
            LocalCoords = local, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityAabb = new Aabb(new Vector3(-3, -3, -3), new Vector3(6, 6, 6)),
        };
    }

    /// <summary>Wind-up particles that flow into a hand circle (local space of the circle: the circle lies in XY, faces +Z).</summary>
    public static GpuParticles3D WindUp(Polarity p, bool dark = false)
    {
        GpuParticles3D e;
        ParticleProcessMaterial pm;
        void Ring(float r, float radial, float tangential, float speed)
        {
            pm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring;
            pm.EmissionRingAxis = Vector3.Back; pm.EmissionRingRadius = r; pm.EmissionRingInnerRadius = r * 0.7f; pm.EmissionRingHeight = 0.04f;
            pm.RadialAccelMin = radial; pm.RadialAccelMax = radial * 1.3f;
            pm.TangentialAccelMin = tangential; pm.TangentialAccelMax = tangential * 1.3f;
            pm.InitialVelocityMin = 0f; pm.InitialVelocityMax = speed;
        }
        if (dark)
        {
            e = Emitter(new Color(0.12f, 0.08f, 0.18f, 0.7f), 16, 0.55f, 0.05f, add: false, oneShot: false, local: true);
            pm = (ParticleProcessMaterial)e.ProcessMaterial; Ring(0.5f, -2.4f, 0.6f, 0.1f);
        }
        else switch (p)
        {
            case Polarity.Thermal:   // embers spiral into the circle and rise
                e = Emitter(new Color(1f, 0.62f, 0.25f, 0.9f), 18, 0.5f, 0.035f, add: true, oneShot: false, local: true);
                pm = (ParticleProcessMaterial)e.ProcessMaterial; Ring(0.5f, -3f, 2.6f, 0.15f); pm.Gravity = Vector3.Up * 0.7f;
                break;
            case Polarity.Kinetic:   // rime glitter drawn into the circle
                e = Emitter(new Color(0.86f, 0.93f, 0.98f, 0.9f), 16, 0.6f, 0.025f, add: true, oneShot: false, local: true);
                pm = (ParticleProcessMaterial)e.ProcessMaterial; Ring(0.45f, -2.2f, 0f, 0.05f); pm.Gravity = Vector3.Zero;
                break;
            case Polarity.Electrostatic:   // tiny fast sparks jumping inward
                e = Emitter(new Color(0.9f, 0.8f, 1f, 1f), 14, 0.2f, 0.022f, add: true, oneShot: false, local: true);
                pm = (ParticleProcessMaterial)e.ProcessMaterial; Ring(0.4f, -9f, 0f, 1.2f); pm.Gravity = Vector3.Zero;
                break;
            case Polarity.Aqua:   // droplets spiral in to the held water
                e = Emitter(new Color(0.62f, 0.74f, 0.95f, 0.85f), 14, 0.55f, 0.03f, add: false, oneShot: false, local: true);
                pm = (ParticleProcessMaterial)e.ProcessMaterial; Ring(0.45f, -2.4f, 3f, 0.1f); pm.Gravity = Vector3.Zero;
                break;
            case Polarity.Resonant:   // motes pushed outward in time with the hum
                e = Emitter(new Color(0.67f, 1f, 0.88f, 0.7f), 14, 0.5f, 0.03f, add: true, oneShot: false, local: true);
                pm = (ParticleProcessMaterial)e.ProcessMaterial; Ring(0.12f, 2.2f, 0f, 0.4f); pm.Gravity = Vector3.Zero;
                break;
            case Polarity.Gravitational:   // grit drawn from far off, winding in
                e = Emitter(new Color(0.45f, 0.41f, 0.46f, 0.9f), 18, 0.7f, 0.03f, add: false, oneShot: false, local: true);
                pm = (ParticleProcessMaterial)e.ProcessMaterial; Ring(0.65f, -2.8f, -1.6f, 0.05f); pm.Gravity = Vector3.Zero;
                break;
            default:   // Luminous: warm motes gather to the sun
                e = Emitter(new Color(1f, 0.93f, 0.72f, 0.85f), 14, 0.6f, 0.03f, add: true, oneShot: false, local: true);
                pm = (ParticleProcessMaterial)e.ProcessMaterial; Ring(0.5f, -1.6f, 0.4f, 0.05f); pm.Gravity = Vector3.Zero;
                break;
        }
        e.Name = "WindUp";
        return e;
    }

    /// <summary>Hoarfrost only: cold mist that falls off the hand while it charges (world space, lit, not glowing).</summary>
    public static GpuParticles3D FallingMist()
    {
        var e = Emitter(new Color(0.9f, 0.95f, 1f, 0.22f), 10, 0.9f, 0.16f, add: false, oneShot: false, local: false);
        var pm = (ParticleProcessMaterial)e.ProcessMaterial;
        pm.EmissionSphereRadius = 0.08f; pm.Gravity = Vector3.Down * 0.9f; pm.InitialVelocityMin = 0f; pm.InitialVelocityMax = 0.15f;
        pm.ScaleCurve = new CurveTexture { Curve = Grow() };
        e.Name = "FallingMist";
        return e;
    }

    static Curve Grow() { var c = new Curve(); c.AddPoint(new Vector2(0f, 0.4f)); c.AddPoint(new Vector2(1f, 1.4f)); return c; }

    // ---------------------------------------------------------------- the peak: the release flash

    /// <summary>The peak beat at a hand when a power fires: the circle blows out and fades, a burst leaves along the aim,
    /// a short light flash. charge 0..1 sets how big. Returns the pulse (it frees itself).</summary>
    public static FxPulse Release(Node world, Vector3 at, Vector3 facing, Polarity p, float charge, bool dark = false)
    {
        if (world == null) return null;
        if (facing.LengthSquared() < 0.0001f) facing = Vector3.Forward;
        facing = facing.Normalized();
        float k = Mathf.Clamp(charge, 0f, 1f);
        var fx = PolarityFx.Pulse(world, at, Constants.FlairFlashLife);
        fx.Name = "FlairRelease_" + p;
        int parts = 0;
        // the circle itself, blown out from its charged size
        float r = Mathf.Lerp(Constants.FlairSigilRadius, Constants.FlairSigilFullRadius, k);
        var mat = SigilMaterial(p, dark, 0.75f);
        var disc = new MeshInstance3D { Name = "Blowout", Mesh = new QuadMesh { Size = Vector2.One * r * 2f }, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        fx.AddChild(disc);
        disc.Basis = Basis.LookingAt(facing, Mathf.Abs(facing.Y) > 0.95f ? Vector3.Right : Vector3.Up);
        fx.FadeMaterial = mat;   // linear fade from the first frame: the peak is at the start
        fx.Anims.Add(new FxPulse.Anim(disc, Vector3.One, Vector3.One * (2.1f + 0.6f * k), Vector3.Zero, facing * 0.25f, false));
        parts++;
        // the core flash: the only near-white value, brief
        if (!dark)
        {
            var bloom = PowerLook.Bloom(Tint(p).Lerp(Colors.White, 0.45f), 0.42f);
            var b = new MeshInstance3D { Name = "Core", Mesh = new QuadMesh { Size = Vector2.One * r * 1.6f }, MaterialOverride = bloom, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            fx.AddChild(b);
            fx.FadeMaterials.Add(bloom);
            fx.Anims.Add(new FxPulse.Anim(b, Vector3.One * 1.3f, Vector3.One * 0.2f, Vector3.Zero, Vector3.Zero, false));
            parts++;
        }
        // the burst leaving along the aim
        var burst = Burst(p, dark, k);
        var bpm = (ParticleProcessMaterial)burst.ProcessMaterial;
        bpm.Direction = facing;
        fx.AddChild(burst);
        parts++;
        if (p == Polarity.Kinetic && !dark)
        {
            var puff = PowerLook.Steam(0.45f, N(8), 0.7f);   // a cold breath off the circle
            fx.AddChild(puff);
            parts++;
        }
        if (p == Polarity.Thermal && !dark)
        {
            var lick = PowerLook.Fire(0.35f + 0.25f * k, N(14), 0.35f, oneShot: true);
            ((ParticleProcessMaterial)lick.ProcessMaterial).Direction = facing;
            fx.AddChild(lick);
            parts++;
        }
        // the light: no shadow, short, the brightest moment of the cast
        if (!dark)
        {
            var l = PolarityFx.Light(p == Polarity.Electrostatic ? new Color("#D9B8FF") : Tint(p).Lightened(0.2f), Constants.FlairFlashLight * (0.45f + 0.55f * k), 2.6f + 1.4f * k);
            fx.AddChild(l);
            fx.FadeLight = l;
            parts++;
        }
        FlashesPlayed++; LastFlash = p; LastFlashParts = parts;
        return fx;
    }

    static GpuParticles3D Burst(Polarity p, bool dark, float k)
    {
        Color c; int n; float speed, size, life, spread; bool add = true; Vector3 g = Vector3.Zero;
        if (dark) { c = new Color(0.1f, 0.07f, 0.14f, 0.75f); n = 14; speed = 2.5f; size = 0.07f; life = 0.45f; spread = 40f; add = false; }
        else switch (p)
        {
            case Polarity.Thermal: c = new Color(1f, 0.6f, 0.22f, 1f); n = 18; speed = 4.5f; size = 0.04f; life = 0.45f; spread = 30f; g = Vector3.Down * 2f; break;
            case Polarity.Kinetic: c = new Color(0.86f, 0.94f, 1f, 1f); n = 16; speed = 5f; size = 0.03f; life = 0.4f; spread = 25f; g = Vector3.Down * 4f; break;
            case Polarity.Electrostatic: c = new Color(0.9f, 0.78f, 1f, 1f); n = 18; speed = 7f; size = 0.025f; life = 0.22f; spread = 50f; break;
            case Polarity.Aqua: c = new Color(0.62f, 0.75f, 0.95f, 0.85f); n = 14; speed = 3.5f; size = 0.035f; life = 0.5f; spread = 30f; add = false; g = Vector3.Down * 7f; break;
            case Polarity.Resonant: c = new Color(0.6f, 0.95f, 0.82f, 0.8f); n = 16; speed = 4f; size = 0.035f; life = 0.35f; spread = 70f; break;
            case Polarity.Gravitational: c = new Color(0.62f, 0.52f, 0.86f, 0.9f); n = 14; speed = 2.5f; size = 0.035f; life = 0.45f; spread = 45f; break;
            default: c = new Color(1f, 0.92f, 0.7f, 1f); n = 16; speed = 6f; size = 0.03f; life = 0.3f; spread = 20f; break;
        }
        var e = Emitter(c, Mathf.RoundToInt(n * (0.6f + 0.6f * k)), life, size, add, oneShot: true, local: false);
        var pm = (ParticleProcessMaterial)e.ProcessMaterial;
        pm.Spread = spread; pm.InitialVelocityMin = speed * 0.5f; pm.InitialVelocityMax = speed; pm.Gravity = g;
        pm.DampingMin = 2f; pm.DampingMax = 4f;
        e.Explosiveness = 0.95f;
        e.Name = "Burst";
        return e;
    }

    internal static StandardMaterial3D SigilMaterial(Polarity p, bool dark, float alpha) => new()
    {
        AlbedoColor = new Color(Tint(p, dark), alpha), AlbedoTexture = SigilTexture(p, dark), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = dark ? BaseMaterial3D.BlendModeEnum.Mix : BaseMaterial3D.BlendModeEnum.Add,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic, TextureRepeat = false,
    };

    // ---------------------------------------------------------------- in flight: trails

    /// <summary>The trail a thrown shot leaves (world-space particles, child of the shot). size = the shot's radius.</summary>
    public static Node3D Trail(Polarity p, float size)
    {
        var root = new Node3D { Name = "FlairTrail_" + p };
        float s = Mathf.Clamp(size / 0.4f, 0.4f, 1.8f);
        switch (p)
        {
            case Polarity.Thermal:   // licking flame streaming behind, embers dropping off, heat light
                {
                    var fire = PowerLook.Fire(0.85f * s, N(32), 0.4f, oneShot: false);
                    fire.LocalCoords = false;
                    var fpm = (ParticleProcessMaterial)fire.ProcessMaterial;
                    fpm.InitialVelocityMin = 0.1f; fpm.InitialVelocityMax = 0.5f * s; fpm.Gravity = Vector3.Up * 1.2f;
                    root.AddChild(fire);
                    var embers = Emitter(new Color(1f, 0.66f, 0.3f, 1f), 12, 0.7f, 0.03f, add: true, oneShot: false, local: false);
                    var epm = (ParticleProcessMaterial)embers.ProcessMaterial;
                    epm.EmissionSphereRadius = 0.12f * s; epm.Gravity = Vector3.Down * 1.5f; epm.InitialVelocityMax = 0.6f;
                    epm.TurbulenceEnabled = true; epm.TurbulenceNoiseStrength = 1f; epm.TurbulenceInfluenceMin = 0.05f; epm.TurbulenceInfluenceMax = 0.2f;
                    root.AddChild(embers);
                    var smoke = Emitter(new Color(0.2f, 0.17f, 0.15f, 0.3f), 8, 0.8f, 0.22f * s, add: false, oneShot: false, local: false);
                    var spm = (ParticleProcessMaterial)smoke.ProcessMaterial;
                    spm.Gravity = Vector3.Up * 0.4f; spm.InitialVelocityMax = 0.2f; spm.ScaleCurve = new CurveTexture { Curve = Grow() };
                    root.AddChild(smoke);
                    if (!Remiris.Vfx.VfxDirector.Deck) root.AddChild(new OmniLight3D { Name = "Heat", LightColor = new Color("#FF9A4A"), LightEnergy = 1.1f, OmniRange = 2.6f * s, ShadowEnabled = false });
                    break;
                }
            case Polarity.Kinetic:   // a glitter trail of rime and a thin cold mist
                {
                    var glit = Emitter(new Color(0.88f, 0.95f, 1f, 1f), 32, 0.5f, 0.04f, add: true, oneShot: false, local: false);
                    var gpm = (ParticleProcessMaterial)glit.ProcessMaterial;
                    gpm.EmissionSphereRadius = 0.1f * s; gpm.InitialVelocityMax = 0.3f; gpm.Gravity = Vector3.Down * 1.2f;
                    root.AddChild(glit);
                    var mist = Emitter(new Color(0.9f, 0.95f, 1f, 0.32f), 14, 0.7f, 0.3f * s, add: false, oneShot: false, local: false);
                    var mpm = (ParticleProcessMaterial)mist.ProcessMaterial;
                    mpm.Gravity = Vector3.Down * 0.4f; mpm.InitialVelocityMax = 0.1f; mpm.ScaleCurve = new CurveTexture { Curve = Grow() };
                    root.AddChild(mist);
                    if (!Remiris.Vfx.VfxDirector.Deck) root.AddChild(new OmniLight3D { Name = "Cold", LightColor = new Color("#BFDDF2"), LightEnergy = 0.5f, OmniRange = 1.8f * s, ShadowEnabled = false });
                    break;
                }
            case Polarity.Electrostatic:
                {
                    var sparks = Emitter(new Color(0.9f, 0.8f, 1f, 1f), 18, 0.16f, 0.022f, add: true, oneShot: false, local: false);
                    var pm = (ParticleProcessMaterial)sparks.ProcessMaterial;
                    pm.InitialVelocityMin = 1.5f; pm.InitialVelocityMax = 3f; pm.EmissionSphereRadius = 0.1f * s;
                    root.AddChild(sparks);
                    break;
                }
            case Polarity.Aqua:
                {
                    var spray = Emitter(new Color(0.75f, 0.84f, 0.95f, 0.85f), 26, 0.5f, 0.05f, add: false, oneShot: false, local: false);
                    var pm = (ParticleProcessMaterial)spray.ProcessMaterial;
                    pm.InitialVelocityMax = 0.8f; pm.Gravity = Vector3.Down * 3.5f; pm.EmissionSphereRadius = 0.12f;
                    root.AddChild(spray);
                    var mist = Emitter(new Color(0.85f, 0.9f, 0.96f, 0.25f), 10, 0.6f, 0.22f, add: false, oneShot: false, local: false);
                    ((ParticleProcessMaterial)mist.ProcessMaterial).ScaleCurve = new CurveTexture { Curve = Grow() };
                    root.AddChild(mist);
                    break;
                }
            default:
                {
                    var motes = Emitter(Tint(p).Lightened(0.3f), 14, 0.4f, 0.03f, add: true, oneShot: false, local: false);
                    ((ParticleProcessMaterial)motes.ProcessMaterial).InitialVelocityMax = 0.4f;
                    root.AddChild(motes);
                    break;
                }
        }
        TrailsBuilt++;
        return root;
    }

    /// <summary>The shot is ending: leave its trail behind in the world, stop emitting, fade the light, and free it once
    /// the last particle has died. The FADE beat for anything thrown.</summary>
    public static void Leave(Node3D trail)
    {
        if (trail == null || !GodotObject.IsInstanceValid(trail) || !trail.IsInsideTree()) return;
        var shot = trail.GetParent();
        var world = shot?.GetParent();
        if (world == null || !GodotObject.IsInstanceValid(world)) return;
        var xf = trail.GlobalTransform;
        shot.RemoveChild(trail);
        world.AddChild(trail);
        trail.GlobalTransform = xf;
        float longest = 0.2f;
        foreach (var c in trail.GetChildren())
        {
            if (c is GpuParticles3D g) { g.Emitting = false; longest = Mathf.Max(longest, (float)g.Lifetime); }
        }
        var fade = new TrailFade { Life = longest + 0.1f };
        trail.AddChild(fade);
        TrailsLeft++;
    }

    /// <summary>Frees a left-behind trail after its particles die and fades its light meanwhile.</summary>
    public partial class TrailFade : Node
    {
        public float Life = 0.5f;
        float _t;
        readonly List<(OmniLight3D L, float E)> _lights = new();
        public override void _Ready()
        {
            foreach (var c in GetParent().GetChildren()) if (c is OmniLight3D l) _lights.Add((l, l.LightEnergy));
        }
        public override void _Process(double delta)
        {
            _t += (float)delta;
            float k = Mathf.Clamp(1f - _t / 0.18f, 0f, 1f);
            foreach (var (l, e) in _lights) if (GodotObject.IsInstanceValid(l)) l.LightEnergy = e * k;
            if (_t >= Life) GetParent().QueueFree();
        }
    }
}

/// <summary>The hand circle: lives in the world at the casting hand while a power is held (TopLevel; the rig drives its place
/// each frame). Wind-up: opens fast with a small overshoot and wind-up particles flow in; it grows, brightens and spins with
/// the charge. Release: hands its state to PowerFlair.Release (the peak) and goes. Let go without a cast: fades, never pops.</summary>
public partial class HandSigil : Node3D
{
    public Polarity Power { get; private set; }
    public bool Dark { get; private set; }
    public float Charge { get; private set; }
    public bool Fading => _fade >= 0f;
    /// <summary>0..1, how far open (the wind-up), times the fade.</summary>
    public float Shown { get; private set; }
    public Vector3 Facing { get; private set; } = Vector3.Forward;

    MeshInstance3D _disc, _inner;
    StandardMaterial3D _mat, _innerMat;
    GpuParticles3D _wind, _mist;
    float _open, _fade = -1f, _spin, _t;

    public static HandSigil Create(Polarity p, bool dark = false)
    {
        var s = new HandSigil { Name = "HandSigil_" + p, Power = p, Dark = dark, TopLevel = true };
        s._mat = PowerFlair.SigilMaterial(p, dark, 0.8f);
        s._disc = new MeshInstance3D { Name = "Circle", Mesh = new QuadMesh { Size = Vector2.One * 2f }, MaterialOverride = s._mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        s.AddChild(s._disc);
        // a faint second copy, smaller, turning the other way: the circle reads as layered, not a sticker
        s._innerMat = PowerFlair.SigilMaterial(p, dark, 0.3f);
        s._inner = new MeshInstance3D { Name = "Echo", Mesh = new QuadMesh { Size = Vector2.One * 1.3f }, MaterialOverride = s._innerMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(0f, 0f, 0.01f) };
        s.AddChild(s._inner);
        s._wind = PowerFlair.WindUp(p, dark);
        s.AddChild(s._wind);
        if (p == Polarity.Kinetic && !dark) { s._mist = PowerFlair.FallingMist(); s.AddChild(s._mist); }
        s.Scale = Vector3.One * 0.001f;
        PowerFlair.SigilsBuilt++;
        return s;
    }

    /// <summary>Place it at the palm, facing the aim, at this charge (0..1). Call every frame while the power is held.</summary>
    public void Drive(Vector3 palm, Vector3 facing, float charge)
    {
        if (_fade >= 0f) return;
        Charge = Mathf.Clamp(charge, 0f, 1f);
        if (facing.LengthSquared() > 0.0001f) Facing = facing.Normalized();
        Place(palm);
    }

    void Place(Vector3 palm)
    {
        var up = Mathf.Abs(Facing.Y) > 0.95f ? Vector3.Right : Vector3.Up;
        var b = Basis.LookingAt(Facing, up).Rotated(Facing, _spin);
        float r = Mathf.Lerp(Constants.FlairSigilRadius, Constants.FlairSigilFullRadius, Charge);
        // the wind-up: open with a small overshoot (easeOutBack)
        float o = _open, c1 = 1.7f, c3 = c1 + 1f;
        float back = 1f + c3 * Mathf.Pow(o - 1f, 3f) + c1 * Mathf.Pow(o - 1f, 2f);
        float size = Mathf.Max(0.001f, r * back * (_fade >= 0f ? 1f + 0.15f * (_fade / Constants.FlairSigilFade) : 1f));
        GlobalTransform = new Transform3D(b.Scaled(Vector3.One * size), palm + Facing * 0.1f);
    }

    public void FadeOut()
    {
        if (_fade >= 0f) return;
        _fade = 0f;
        if (_wind != null) _wind.Emitting = false;
        if (_mist != null) _mist.Emitting = false;
    }

    /// <summary>The cast fired from this hand: play the peak where the circle is and free it.</summary>
    public FxPulse Release(Node world)
    {
        var fx = PowerFlair.Release(world, GlobalPosition, Facing, Power, Charge, Dark);
        QueueFree();
        return fx;
    }

    public override void _Process(double delta)
    {
        float d = (float)delta;
        _t += d;
        _open = Mathf.Min(1f, _open + d / Constants.FlairSigilAppear);
        var (spin, _) = PowerLook.HandMotion(Power);
        // spin follows the power's own pace but slower on the circle (a turning glyph, not a fan); charge speeds it
        _spin += Mathf.Clamp(spin, -6f, 6f) * 0.12f * (0.5f + Charge) * d + 0.4f * d;
        float flicker = Power == Polarity.Electrostatic ? 0.75f + 0.25f * Mathf.Abs(Mathf.Sin(_t * 37f)) : Power == Polarity.Resonant ? 0.85f + 0.15f * Mathf.Sin(_t * 9f) : 1f;
        float fadeK = 1f;
        if (_fade >= 0f)
        {
            _fade += d;
            fadeK = Mathf.Clamp(1f - _fade / Constants.FlairSigilFade, 0f, 1f);
            Place(GlobalPosition - Facing * 0.1f);
            if (_fade >= Constants.FlairSigilFade + 0.6f) { QueueFree(); return; }   // wait for the falling mist to settle
        }
        Shown = Mathf.Min(_open, 1f) * fadeK;
        float bright = (0.45f + 0.55f * Charge) * flicker * Shown;
        _mat.AlbedoColor = new Color(_mat.AlbedoColor, 0.85f * bright);
        _innerMat.AlbedoColor = new Color(_innerMat.AlbedoColor, 0.32f * bright);
        _disc.Visible = _inner.Visible = Shown > 0.01f;
        _inner.Rotation = new Vector3(0f, 0f, -_spin * 2.2f);
        if (_wind != null && _fade < 0f) _wind.AmountRatio = Mathf.Lerp(0.3f, 1f, Charge);
    }
}
