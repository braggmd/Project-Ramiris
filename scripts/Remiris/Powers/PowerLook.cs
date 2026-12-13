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

    // ---- v10 grounded (12/10): the place changes how a power looks (elements canon, Oriid 12/04: rain douses, wet must dry
    // first, wind carries fire, dry burns easily). Read from the element grid and the weather at the point of impact.
    /// <summary>Dev pictures and tests: force the conditions (null = read the world).</summary>
    public static bool? ForceWet, ForceDry;
    public static Vector2? ForceWind;
    public static string LastConditions { get; private set; } = "";
    public readonly record struct Place(bool Wet, bool Dry, Vector3 Wind);
    public static Place At(Vector3 p)
    {
        var cell = Remiris.World.ElementWorld.Grid.At(p);
        bool rain = Remiris.World.ElementWorld.Raining || Remiris.Field.WeatherHooks.Raining;
        bool wet = ForceWet ?? (rain || (cell?.IsWet ?? false));
        bool dry = !wet && (ForceDry ?? (Remiris.World.ElementWorld.Grid.DryScale > 1.05f || (cell != null && cell.Now is Remiris.World.Surface.Grass or Remiris.World.Surface.Brush && cell.Heat > 0.3f)));
        var w = ForceWind ?? Remiris.World.ElementWorld.Grid.Wind;
        if (cell != null && !cell.Outdoors && ForceWind == null) w = Vector2.Zero;
        return new Place(wet, dry, new Vector3(w.X, 0f, w.Y));
    }
    static void Lean(GpuParticles3D p, Vector3 wind, float k)
    {
        if (p?.ProcessMaterial is ParticleProcessMaterial pm && wind.LengthSquared() > 0.0001f) pm.Gravity += wind * k;
    }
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
    static Node3D Spike(Vector3 dir, float height, float radius, int sides, StandardMaterial3D mat, float top = 0f)
    {
        var pivot = new Node3D();
        var m = Part(new CylinderMesh { TopRadius = radius * top, BottomRadius = radius, Height = height, RadialSegments = sides, Rings = 1 }, mat);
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
                    var place = fx.IsInsideTree() ? At(fx.GlobalPosition) : new Place(false, false, Vector3.Zero);
                    LastConditions = $"{(place.Wet ? "wet" : place.Dry ? "dry" : "plain")}{(place.Wind.LengthSquared() > 0.01f ? " wind" : "")}";
                    float fs = place.Wet ? 0.55f : place.Dry ? 1.25f : 1f;   // rain or a wet floor chokes it; dry ground feeds it
                    var bloom = Bloom(new Color("#FF9A4A"), 0.32f * fs);
                    fx.FadeMaterials.Add(bloom);
                    var glow = Part(new QuadMesh { Size = Vector2.One * 1.0f * s * fs }, bloom);
                    glow.Position = Vector3.Up * 0.25f * s;
                    Add(glow, Vector3.One * 0.4f, Vector3.One * 1.1f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 2.4f, r = i == 0 ? 0f : 0.22f * s;
                        var tongue = Tongue(i == 0 ? new Color("#FFD9A0") : i % 2 == 0 ? new Color("#FF8A3A") : new Color("#E5532A"), (i == 0 ? 1.5f : 0.9f + 0.15f * i) * s * fs, (i == 0 ? 0.62f : 0.45f) * s * Mathf.Sqrt(fs));
                        tongue.Position = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r) + place.Wind * 0.12f * s;
                        fx.FadeMaterials.Add((StandardMaterial3D)tongue.MaterialOverride);
                        Add(tongue, new Vector3(0.8f, 0.2f, 0.8f), new Vector3(1f, 1f + 0.12f * (i % 3), 1f), Vector3.Up * 0.1f * s + place.Wind * 0.3f * s);
                    }
                    var fire = Fire(s * fs, (int)(40 * fs), 0.9f, oneShot: true);
                    Lean(fire, place.Wind, 4f);
                    Add(fire, Vector3.One, Vector3.One);
                    // wet: white steam boils off instead of dark smoke; otherwise smoke, carried off downwind
                    var smoke = place.Wet ? Steam(s, 22, 1.4f) : Smoke(s, 14, 1.6f);
                    smoke.Position = Vector3.Up * (place.Wet ? 0.3f : 0.9f) * s;
                    Lean(smoke, place.Wind, 2.5f);
                    Add(smoke, Vector3.One, Vector3.One);
                    var embers = Embers(s, place.Wet ? 4 : place.Dry ? 36 : 18);
                    Lean(embers, place.Wind, 3f);
                    Add(embers, Vector3.One, Vector3.One);
                    break;
                }
            case Polarity.Kinetic:
                {
                    // v10 grounded look: a cluster of real ice (six-sided crystals, lit, glassy, a cold sheen) grown from a
                    // white rime patch, not a white star. Spikes still snap into place and hold.
                    var (ice, frost) = IceMats();
                    fx.FadeMaterials.Add(ice); fx.FadeMaterials.Add(frost);
                    var kplace = fx.IsInsideTree() ? At(fx.GlobalPosition) : new Place(false, false, Vector3.Zero);
                    LastConditions = kplace.Wet ? "wet" : "plain";
                    float rimeR = kplace.Wet ? 2.0f : 1.15f;   // water on the ground freezes out much wider
                    var rime = Part(new CylinderMesh { TopRadius = rimeR * s, BottomRadius = rimeR * s, Height = 0.01f, RadialSegments = 24, Rings = 1 }, Rime());
                    fx.FadeMaterials.Add((StandardMaterial3D)rime.MaterialOverride);
                    rime.Position = Vector3.Up * 0.01f;
                    Add(rime, Vector3.One * 0.3f, Vector3.One, default, snap: true);
                    var rng = new RandomNumberGenerator { Seed = 4021 };
                    for (int i = 0; i < (kplace.Wet ? 16 : 10); i++)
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
                    // v10 grounded look: thin hot forks (white core, a tinted sheath) with side branches, a flash and sparks.
                    // Colour by level (elements canon, Oriid 12/04): the burst's scale stands for the charge.
                    var tint = Remiris.World.Stimuli.VoltTint(Mathf.Clamp(scale, 0.5f, 2.2f));
                    var sheath = PolarityFx.Glow(tint, 2.2f, 0.8f, add: true);
                    var white = PolarityFx.Glow(PolarityVisuals.VoltCore, 3f, 1f);
                    fx.FadeMaterials.Add(sheath); fx.FadeMaterials.Add(white);
                    var rng = new RandomNumberGenerator { Seed = 7919 };
                    for (int i = 0; i < 6; i++)
                    {
                        var fork = Bolt(Fan[(i + 1) % Fan.Length].Normalized(), 1.25f * s, 9, 0.007f * s, white, sheath, rng, branch: true);
                        Add(fork, Vector3.One * 0.4f, Vector3.One * 1.1f, default, snap: true);
                    }
                    var vplace = fx.IsInsideTree() ? At(fx.GlobalPosition) : new Place(false, false, Vector3.Zero);
                    if (vplace.Wet)   // wet ground carries it: arcs run out flat across the water
                    {
                        for (int i = 0; i < 7; i++)
                        {
                            float a = i * Mathf.Tau / 7f + 0.3f;
                            var fork = Bolt(new Vector3(Mathf.Cos(a), 0.06f, Mathf.Sin(a)), 2.1f * s, 10, 0.006f * s, white, sheath, rng, branch: true);
                            fork.Position = Vector3.Up * 0.04f;
                            Add(fork, Vector3.One * 0.3f, Vector3.One, default, snap: true);
                        }
                    }
                    LastConditions = vplace.Wet ? "wet" : "plain";
                    var flash = Bloom(tint, vplace.Wet ? 0.8f : 0.55f);
                    fx.FadeMaterials.Add(flash);
                    Add(Part(new QuadMesh { Size = Vector2.One * 1.1f * s }, flash), Vector3.One * 1.4f, Vector3.One * 0.3f);
                    fx.AddChild(PolarityFx.Particles(tint.Lightened(0.4f), 22, 0.35f, 5f * s, Vector3.Down * 9f, 0.1f * s, size: 0.025f));
                    break;
                }
            case Polarity.Luminous:
                {
                    // v10 grounded: a soft shaft of warm light (bright at the foot, gone by the top), a soft halo, rising motes
                    var shaft = new StandardMaterial3D
                    {
                        AlbedoColor = new Color(acc, 0.75f), AlbedoTexture = Shaft(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, TextureRepeat = false,
                        BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                    };
                    fx.FadeMaterials.Add(shaft);
                    var beam = Part(new QuadMesh { Size = new Vector2(0.7f * s, 3.6f * s), CenterOffset = new Vector3(0f, 1.8f * s, 0f) }, shaft);
                    Add(beam, new Vector3(1.8f, 0.3f, 1.8f), Vector3.One, default, snap: true);
                    var halo = GroundRing(1.6f * s, col, 0.7f, out var hm);
                    fx.FadeMaterials.Add(hm);
                    halo.Position = Vector3.Up * 0.9f * s;
                    Add(halo, Vector3.One * 0.3f, Vector3.One * 1.1f);
                    var foot = GroundRing(1.3f * s, acc, 0.6f, out var fm);
                    fx.FadeMaterials.Add(fm);
                    foot.Position = Vector3.Up * 0.03f;
                    Add(foot, Vector3.One * 0.4f, Vector3.One * 1.3f);
                    fx.AddChild(PolarityFx.Particles(acc, 20, 1.6f, 0.6f * s, Vector3.Up * 0.6f, 0.45f * s, size: 0.03f, spread: 25f));
                    break;
                }
            case Polarity.Gravitational:
                {
                    // v10 grounded: a dark lens that swallows light (soft, no hard ball), a rim of violet light closing in, and
                    // grit and dust pulled inward from the ground
                    var lens = new StandardMaterial3D
                    {
                        AlbedoColor = new Color(PolarityVisuals.GravityCore.Darkened(0.6f), 0.92f), AlbedoTexture = SoftDot(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                        BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    };
                    fx.FadeMaterials.Add(lens);
                    var core = Part(new QuadMesh { Size = Vector2.One * 1.0f * s }, lens);
                    core.Position = Vector3.Up * 0.6f * s;
                    Add(core, Vector3.One * 0.4f, Vector3.One * 1.15f, default, snap: true);
                    var rimB = Bloom(col, 0.6f);
                    fx.FadeMaterials.Add(rimB);
                    var rimQ = Part(new QuadMesh { Size = Vector2.One * 1.5f * s }, rimB);
                    rimQ.Position = core.Position;
                    Add(rimQ, Vector3.One * 1.3f, Vector3.One * 0.5f);
                    for (int i = 0; i < 2; i++)
                    {
                        var ring = GroundRing(2.2f * s, col, 0.55f - 0.2f * i, out var rm);
                        fx.FadeMaterials.Add(rm);
                        ring.Position = Vector3.Up * (0.03f + 0.4f * i * s);
                        Add(ring, Vector3.One * (1.4f - 0.3f * i), Vector3.One * 0.25f);
                    }
                    var dust = Dust(s, new Color("#6c6470"), 26, 1.0f);
                    var dpm = (ParticleProcessMaterial)dust.ProcessMaterial;
                    dpm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring; dpm.EmissionRingRadius = 1.6f * s; dpm.EmissionRingInnerRadius = 1.1f * s; dpm.EmissionRingHeight = 0.1f; dpm.EmissionRingAxis = Vector3.Up;
                    dpm.RadialAccelMin = -6f * s; dpm.RadialAccelMax = -4f * s; dpm.InitialVelocityMin = 0.2f; dpm.InitialVelocityMax = 0.6f;
                    Add(dust, Vector3.One, Vector3.One);
                    break;
                }
            case Polarity.Resonant:
                {
                    // v10 grounded: the hum shows in the world, not as neon hoops. Soft shock rings run out over the ground,
                    // one faint upright ripple, and dust and grit jump off the floor.
                    for (int i = 0; i < 3; i++)
                    {
                        var ring = GroundRing(2f, col, 0.55f - 0.12f * i, out var rm);
                        fx.FadeMaterials.Add(rm);
                        ring.Position = Vector3.Up * 0.04f;
                        Add(ring, Vector3.One * 0.15f, Vector3.One * (1.7f - 0.4f * i) * s);
                    }
                    // 12/11 (Oriid card: gravity heard as a hum): a clear shell of pushed-out space swells from the hit, bright at its
                    // rim and see-through in the middle, so the push reads as a wave of gravity rather than a hoop.
                    var shell = new StandardMaterial3D
                    {
                        AlbedoColor = new Color(acc, 0.07f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                        BlendMode = BaseMaterial3D.BlendModeEnum.Add, RimEnabled = false, CullMode = BaseMaterial3D.CullModeEnum.Back,
                        EmissionEnabled = true, Emission = col, EmissionEnergyMultiplier = 0.12f,
                    };
                    fx.FadeMaterials.Add(shell);
                    var dome = Part(new SphereMesh { Radius = 1f, Height = 1f, IsHemisphere = true, RadialSegments = 32, Rings = 10 }, shell);
                    dome.Position = Vector3.Up * 0.02f;
                    Add(dome, new Vector3(0.2f, 0.12f, 0.2f), new Vector3(1.5f, 0.9f, 1.5f) * s);
                    var edge = GroundRing(2.4f, acc, 0.5f, out var em2);
                    fx.FadeMaterials.Add(em2);
                    edge.Position = Vector3.Up * 0.05f;
                    Add(edge, Vector3.One * 0.2f, Vector3.One * 1.6f * s);
                    var dust = Dust(s, new Color("#8a8070"), 30, 0.9f);
                    var dpm = (ParticleProcessMaterial)dust.ProcessMaterial;
                    dpm.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring; dpm.EmissionRingRadius = 1.2f * s; dpm.EmissionRingInnerRadius = 0.3f; dpm.EmissionRingHeight = 0.05f; dpm.EmissionRingAxis = Vector3.Up;
                    dpm.InitialVelocityMin = 1.5f * s; dpm.InitialVelocityMax = 3f * s; dpm.Spread = 30f; dpm.Gravity = Vector3.Down * 6f;
                    Add(dust, Vector3.One, Vector3.One);
                    break;
                }
            case Polarity.Aqua:
                {
                    // v10 grounded: real water. Glossy lit drops thrown up in a crown, a lit splash column, a spreading wet ring
                    // and mist. No glow; it catches the scene's light.
                    var (water, foam) = WaterMats(col);
                    fx.FadeMaterials.Add(water); fx.FadeMaterials.Add(foam);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * Mathf.Tau / 10f;
                        var outv = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        var drop = Part(new SphereMesh { Radius = 0.05f * s, Height = 0.1f * s, RadialSegments = 10, Rings = 6 }, i % 3 == 0 ? foam : water);   // 12/11 polish: round drops, not pills
                        drop.Position = outv * 0.2f * s;
                        Add(drop, Vector3.One * 0.6f, Vector3.One * 1.0f, outv * 0.6f * s + Vector3.Up * (0.65f + 0.2f * (i % 3)) * s);
                    }
                    for (int i = 0; i < 6; i++)   // the splash: a few bigger drops thrown straight up from the middle
                    {
                        float a = i * 1.7f;
                        var up = Part(new SphereMesh { Radius = (0.04f + 0.012f * (i % 3)) * s, Height = (0.08f + 0.024f * (i % 3)) * s, RadialSegments = 10, Rings = 6 }, water);
                        Add(up, Vector3.One * 0.5f, Vector3.One, new Vector3(Mathf.Cos(a) * 0.12f, 0.9f + 0.25f * (i % 3), Mathf.Sin(a) * 0.12f) * s);
                    }
                    // 12/11 polish: a splash crown, a thin open wall of water flaring up and out from the hit
                    var crownMat = new StandardMaterial3D { AlbedoColor = new Color("#E6EEF2", 0.38f), Roughness = 0.2f, RimEnabled = true, Rim = 0.8f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
                    fx.FadeMaterials.Add(crownMat);
                    var crown = Part(new CylinderMesh { TopRadius = 0.5f * s, BottomRadius = 0.26f * s, Height = 0.45f * s, CapTop = false, CapBottom = false, RadialSegments = 24, Rings = 2 }, crownMat);
                    crown.Position = Vector3.Up * 0.19f * s;
                    Add(crown, new Vector3(0.5f, 0.2f, 0.5f), new Vector3(1.5f, 1.1f, 1.5f), Vector3.Down * 0.12f * s);
                    var wet = Part(new CylinderMesh { TopRadius = 1f, BottomRadius = 1f, Height = 0.008f, RadialSegments = 32, Rings = 1 }, WetFloor());
                    fx.FadeMaterials.Add((StandardMaterial3D)wet.MaterialOverride);
                    wet.Position = Vector3.Up * 0.01f;
                    var aplace = fx.IsInsideTree() ? At(fx.GlobalPosition) : new Place(false, false, Vector3.Zero);
                    LastConditions = aplace.Dry ? "dry" : "plain";
                    float wr = aplace.Dry ? 0.8f : 1.4f;   // dry ground drinks the splash
                    Add(wet, Vector3.One * 0.2f, new Vector3(wr * s, 1f, wr * s));
                    var ring = GroundRing(1.6f, foam.AlbedoColor, 0.5f, out var rm, add: false);
                    fx.FadeMaterials.Add(rm);
                    ring.Position = Vector3.Up * 0.03f;
                    Add(ring, Vector3.One * 0.2f, Vector3.One * 1.3f * s);
                    var mist = Dust(s, new Color("#cfdce6"), 18, 0.9f);
                    Lean(mist, aplace.Wind, 2.5f);
                    fx.AddChild(mist);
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

    internal static StandardMaterial3D Bloom(Color c, float alpha) => new()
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

    internal static GpuParticles3D Steam(float s, int amount, float life)
    {
        var ramp = new Gradient();
        ramp.SetColor(0, new Color(0.9f, 0.92f, 0.94f, 0f));
        ramp.AddPoint(0.15f, new Color(0.92f, 0.94f, 0.96f, 0.5f));
        ramp.SetColor(ramp.GetPointCount() - 1, new Color(0.95f, 0.96f, 0.97f, 0f));
        var size = new Curve(); size.AddPoint(new Vector2(0f, 0.3f)); size.AddPoint(new Vector2(1f, 1.6f));
        var p = Sprites(amount, life, true, ramp, size, 0.7f * s, add: false);
        var pm = (ParticleProcessMaterial)p.ProcessMaterial;
        pm.EmissionSphereRadius = 0.35f * s; pm.Spread = 30f; pm.InitialVelocityMin = 0.8f * s; pm.InitialVelocityMax = 1.8f * s;
        pm.Gravity = Vector3.Up * 0.8f; pm.DampingMin = 0.6f; pm.DampingMax = 1.2f;
        return p;
    }

    internal static GpuParticles3D Embers(float s, int amount)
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

    /// <summary>A forked bolt: jagged segments along dir, thin white core inside a wider tinted sheath; optional side branches.</summary>
    static Node3D Bolt(Vector3 dir, float len, int segs, float thick, StandardMaterial3D core, StandardMaterial3D sheath, RandomNumberGenerator rng, bool branch)
    {
        var root = new Node3D();
        Vector3 prev = Vector3.Zero;
        for (int k = 1; k <= segs; k++)
        {
            var next = dir * (len * k / segs) + new Vector3(rng.RandfRange(-1, 1), rng.RandfRange(-1, 1), rng.RandfRange(-1, 1)) * len * 0.09f;
            var seg = next - prev;
            var c = Spike(seg, seg.Length(), thick, 4, core, 0.85f); c.Position = prev; root.AddChild(c);
            var sh = Spike(seg, seg.Length(), thick * 2.4f, 6, sheath, 0.85f); sh.Position = prev; root.AddChild(sh);
            if (branch && k > 1 && k < segs && rng.Randf() < 0.3f)
            {
                var bdir = (seg.Normalized() + new Vector3(rng.RandfRange(-1, 1), rng.RandfRange(-0.3f, 0.6f), rng.RandfRange(-1, 1)) * 0.9f).Normalized();
                var b = Bolt(bdir, len * 0.35f, 3, thick * 0.6f, core, sheath, rng, false);
                b.Position = prev; root.AddChild(b);
            }
            prev = next;
        }
        return root;
    }

    static GradientTexture2D _ring;
    internal static GradientTexture2D RingTex()
    {
        if (_ring != null) return _ring;
        var g = new Gradient();
        g.SetColor(0, new Color(1, 1, 1, 0)); g.SetColor(1, new Color(1, 1, 1, 0));
        g.AddPoint(0.72f, new Color(1, 1, 1, 0.05f)); g.AddPoint(0.86f, new Color(1, 1, 1, 1f)); g.AddPoint(0.95f, new Color(1, 1, 1, 0.15f));
        return _ring = new GradientTexture2D { Gradient = g, Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f) };
    }
    /// <summary>A soft light shaft: bright soft middle across, bright at the foot, gone by the top.</summary>
    static Texture2D Shaft()
    {
        if (_shaftImg != null) return _shaftImg;
        var img = Image.CreateEmpty(32, 128, false, Image.Format.Rgba8);
        for (int y = 0; y < 128; y++) for (int x = 0; x < 32; x++)
        {
            float u = Mathf.Abs((x + 0.5f) / 32f - 0.5f) * 2f, v = 1f - (y + 0.5f) / 128f;
            float a = Mathf.Pow(Mathf.Clamp(1f - u, 0f, 1f), 1.6f) * Mathf.Pow(1f - v, 1.4f) * Mathf.SmoothStep(0f, 0.05f, v);
            img.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        return _shaftImg = ImageTexture.CreateFromImage(img);
    }
    static ImageTexture _shaftImg;

    /// <summary>A flat soft ring on the ground (or tilted by the caller), diameter d, additive light by default.</summary>
    internal static MeshInstance3D GroundRing(float d, Color c, float alpha, out StandardMaterial3D mat, bool add = true)
    {
        mat = new StandardMaterial3D
        {
            AlbedoColor = new Color(c, alpha), AlbedoTexture = RingTex(), ShadingMode = add ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = add ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, TextureRepeat = false,
        };
        return Part(new PlaneMesh { Size = Vector2.One * d }, mat);
    }

    /// <summary>Lit dust or mist puffs (mixed, not glowing).</summary>
    internal static GpuParticles3D Dust(float s, Color c, int amount, float life)
    {
        var ramp = new Gradient();
        ramp.SetColor(0, new Color(c, 0f)); ramp.AddPoint(0.15f, new Color(c, 0.45f)); ramp.SetColor(ramp.GetPointCount() - 1, new Color(c, 0f));
        var size = new Curve(); size.AddPoint(new Vector2(0f, 0.5f)); size.AddPoint(new Vector2(1f, 1.3f));
        var p = Sprites(amount, life, true, ramp, size, 0.3f * s, add: false);
        var pm = (ParticleProcessMaterial)p.ProcessMaterial;
        pm.EmissionSphereRadius = 0.4f * s; pm.Spread = 60f; pm.InitialVelocityMin = 0.4f * s; pm.InitialVelocityMax = 1.2f * s;
        pm.Gravity = Vector3.Down * 0.6f; pm.DampingMin = 1f; pm.DampingMax = 2f;
        return p;
    }

    /// <summary>Clear lit water and white foam: glossy, clear-coated, no glow.</summary>
    public static (StandardMaterial3D water, StandardMaterial3D foam) WaterMats(Color tint) => (
        new StandardMaterial3D
        {
            AlbedoColor = new Color(tint.Lerp(new Color("#9EC6D8"), 0.55f), 0.6f), Roughness = 0.04f, MetallicSpecular = 1f, RimEnabled = true, Rim = 0.6f, RimTint = 0.3f,
            ClearcoatEnabled = true, Clearcoat = 1f, ClearcoatRoughness = 0.02f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        },
        new StandardMaterial3D { AlbedoColor = new Color("#E6EEF2", 0.85f), Roughness = 0.35f, RimEnabled = true, Rim = 0.4f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha });

    static StandardMaterial3D WetFloor()
    {
        var g = new Gradient();
        g.SetColor(0, new Color(0.1f, 0.13f, 0.16f, 0.55f)); g.SetColor(1, new Color(0.1f, 0.13f, 0.16f, 0f));
        g.AddPoint(0.7f, new Color(0.1f, 0.13f, 0.16f, 0.4f));
        var t = new GradientTexture2D { Gradient = g, Width = 128, Height = 128, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f) };
        return new StandardMaterial3D { AlbedoColor = Colors.White, AlbedoTexture = t, Roughness = 0.05f, MetallicSpecular = 1f, Transparency = BaseMaterial3D.TransparencyEnum.Alpha };
    }

    /// <summary>A six-sided ice crystal: prism body and a short point, base at the origin, pointing along dir.</summary>
    internal static Node3D Crystal(Vector3 dir, float len, float r, StandardMaterial3D mat)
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
            case Polarity.Electrostatic:   // v10 grounded: small live crackle over the palm, white core, a flash and a light
                {
                    var tint = Remiris.World.Stimuli.VoltTint(1f);
                    var rng = new RandomNumberGenerator { Seed = 31 };
                    var w = PolarityFx.Glow(PolarityVisuals.VoltCore, 3f, 1f);
                    var sh = PolarityFx.Glow(tint, 2.2f, 0.8f, add: true);
                    for (int i = 0; i < 3; i++) root.AddChild(Bolt(Fan[i * 2], 0.3f, 4, 0.006f, w, sh, rng, branch: false));
                    root.AddChild(Part(new QuadMesh { Size = Vector2.One * 0.3f }, Bloom(tint, 0.5f)));
                    root.AddChild(new OmniLight3D { LightColor = tint, LightEnergy = 0.7f, OmniRange = 1.4f, ShadowEnabled = false });
                    break;
                }
            case Polarity.Luminous:   // v10 grounded: a soft warm light held in the hand, a faint halo
                root.AddChild(Part(new QuadMesh { Size = Vector2.One * 0.3f }, Bloom(acc, 0.8f)));
                var lh = GroundRing(0.34f, col, 0.6f, out _);
                lh.Position = Vector3.Up * 0.02f;
                root.AddChild(lh);
                root.AddChild(new OmniLight3D { LightColor = acc, LightEnergy = 0.8f, OmniRange = 1.6f, ShadowEnabled = false });
                break;
            case Polarity.Gravitational:   // v10 grounded: a dark lens with a violet rim of bent light; 12/11 polish: bigger, motes fall in
                {
                    var motes = PolarityFx.Particles(col.Lightened(0.3f), 18, 0.7f, 0f, Vector3.Zero, 0.32f, oneShot: false, radialAccel: -2.2f, size: 0.018f, tangential: 1.6f);
                    motes.LocalCoords = true;
                    root.AddChild(motes);
                }
                root.AddChild(Part(new QuadMesh { Size = Vector2.One * 0.46f }, Bloom(col, 0.5f)));
                root.AddChild(Part(new QuadMesh { Size = Vector2.One * 0.27f }, new StandardMaterial3D
                {
                    AlbedoColor = new Color(PolarityVisuals.GravityCore.Darkened(0.6f), 0.95f), AlbedoTexture = SoftDot(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                }));
                break;
            case Polarity.Resonant:   // v10 grounded: two faint shivering rings at the palm
                {
                    var r1 = GroundRing(0.32f, col, 0.6f, out _);
                    var r2 = GroundRing(0.22f, acc, 0.5f, out _);
                    r2.Rotation = new Vector3(Mathf.Pi / 2f, 0f, 0f);
                    var r3 = GroundRing(0.36f, col, 0.2f, out _);
                    r3.Rotation = new Vector3(0f, 0f, Mathf.Pi / 2f);
                    root.AddChild(r1); root.AddChild(r2); root.AddChild(r3);
                    root.AddChild(Part(new QuadMesh { Size = Vector2.One * 0.32f }, Bloom(acc, 0.35f)));   // 12/11 polish: the held push swells the air
                    break;
                }
            case Polarity.Aqua:   // v10 grounded: a held ball of real water, lit and glossy, a drop beside it
                {
                    var (water, foam) = WaterMats(col);
                    root.AddChild(Part(new SphereMesh { Radius = 0.09f, Height = 0.2f, RadialSegments = 16, Rings = 8 }, water));
                    var d = Part(new SphereMesh { Radius = 0.025f, Height = 0.07f, RadialSegments = 8, Rings = 4 }, foam);
                    d.Position = new Vector3(0.08f, 0.1f, 0f);
                    root.AddChild(d);
                    break;
                }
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
