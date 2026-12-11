using System;
using Godot;
using Remiris.Shared;

namespace Remiris.Field;

/// <summary>
/// Placeholder VFX primitives (GpuParticles3D, simple meshes, OmniLight3D). Colors always come from
/// <see cref="PolarityVisuals"/>. "Primitive primitives OK" (ALPHA_PLAN A15); if an effect ever starts acting like a
/// homing missile, cut the VFX and keep the world change (ALPHA_PLAN §7).
/// </summary>
public static class PolarityFx
{
    public static int Spawned { get; private set; }

    public static StandardMaterial3D Glow(Color c, float energy = 2f, float alpha = 1f, bool noDepth = false, bool add = false, bool cullFront = false)
    {
        var m = new StandardMaterial3D
        {
            AlbedoColor = new Color(c, alpha),
            EmissionEnabled = true,
            Emission = c,
            EmissionEnergyMultiplier = energy,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = alpha < 1f ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
            NoDepthTest = noDepth,
        };
        if (add) m.BlendMode = BaseMaterial3D.BlendModeEnum.Add;
        if (cullFront) m.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        return m;
    }

    /// <summary>Billboard particle emitter. radialAccel &lt; 0 swirls inward (wells), &gt; 0 outward.</summary>
    public static GpuParticles3D Particles(Color c, int amount, float lifetime, float speed, Vector3 gravity,
        float emitRadius = 0.2f, bool oneShot = true, float radialAccel = 0f, float size = 0.12f, float spread = 180f,
        Vector3? direction = null, float tangential = 0f)
    {
        var pm = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = emitRadius,
            Direction = direction ?? Vector3.Up,
            Spread = spread,
            InitialVelocityMin = speed * 0.5f,
            InitialVelocityMax = speed,
            Gravity = gravity,
            RadialAccelMin = radialAccel,
            RadialAccelMax = radialAccel,
            TangentialAccelMin = tangential,
            TangentialAccelMax = tangential,
            ScaleMin = 0.6f,
            ScaleMax = 1.2f,
            Color = c,
        };
        var ramp = new Gradient();
        ramp.SetColor(0, new Color(1, 1, 1, 1));
        ramp.SetColor(1, new Color(1, 1, 1, 0));
        pm.ColorRamp = new GradientTexture1D { Gradient = ramp };
        var quad = new QuadMesh { Size = new Vector2(size, size) };
        quad.Material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        };
        var p = new GpuParticles3D
        {
            Amount = Math.Max(1, amount),
            Lifetime = lifetime,
            OneShot = oneShot,
            Explosiveness = oneShot ? 0.85f : 0f,
            ProcessMaterial = pm,
            DrawPass1 = quad,
            Emitting = true,
            VisibilityAabb = new Aabb(new Vector3(-8, -8, -8), new Vector3(16, 16, 16)),
            LocalCoords = false,
        };
        return p;
    }

    public static OmniLight3D Light(Color c, float energy, float range) =>
        new() { LightColor = c, LightEnergy = energy, OmniRange = range, ShadowEnabled = false };

    /// <summary>Transient effect root at a world point; frees itself after lifetime.</summary>
    public static FxPulse Pulse(Node world, Vector3 pos, float lifetime)
    {
        var fx = new FxPulse { Lifetime = lifetime, TopLevel = true };
        world.AddChild(fx);
        fx.GlobalPosition = pos;
        Spawned++;
        return fx;
    }

    /// <summary>Generic impact burst for any polarity write.</summary>
    public static FxPulse Burst(Node world, Vector3 pos, Polarity p, bool negative, float scale = 1f)
    {
        var c = PolarityVisuals.Color(p, negative);
        var fx = Pulse(world, pos, 1.6f);
        fx.AddChild(Particles(c, (int)(40 * scale), 0.8f, 4f * scale, Vector3.Zero, 0.15f));
        var l = Light(c, 4f * scale, 5f * scale);
        fx.AddChild(l); fx.FadeLight = l;
        PowerLook.Impact(fx, p, negative, scale);   // v9: each power's own silhouette on top of the shared sparks
        return fx;
    }

    /// <summary>Expanding ring (Resonant pulses, conduit rings).</summary>
    public static FxPulse Ring(Node world, Vector3 pos, Color c, float radius, float lifetime = 0.8f)
    {
        var fx = Pulse(world, pos, lifetime);
        var mesh = new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.92f, OuterRadius = 1f, Rings = 48, RingSegments = 8 },
            MaterialOverride = Glow(c, 3f, 0.9f),
        };
        fx.AddChild(mesh);
        fx.ScaleMesh = mesh; fx.ScaleFrom = 0.2f; fx.ScaleTo = radius;
        fx.FadeMaterial = (StandardMaterial3D)mesh.MaterialOverride;
        var l = Light(c, 3f, radius + 1f);
        fx.AddChild(l); fx.FadeLight = l;
        return fx;
    }


    // ---------------- art-sheet shapes (remiris_polarity_look_sheet_v1) ----------------

    static MeshInstance3D Bar(Vector3 a, Vector3 b, float thick, StandardMaterial3D mat)
    {
        var m = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(thick, thick, 1f) }, MaterialOverride = mat, TopLevel = true };
        m.Ready += () =>
        {
            var up = Mathf.Abs((b - a).Normalized().Dot(Vector3.Up)) > 0.95f ? Vector3.Right : Vector3.Up;
            m.GlobalTransform = new Transform3D(Basis.Identity, (a + b) * 0.5f).LookingAt(b, up).ScaledLocal(new Vector3(1, 1, Mathf.Max(0.01f, a.DistanceTo(b))));
        };
        return m;
    }

    /// <summary>Kinetic: chevrons and straight speed streaks; fast linear push, snap stop.</summary>
    public static FxPulse Chevrons(Node world, Vector3 pos, Vector3 dir, Color c, int count = 3, float size = 0.35f)
    {
        var fx = Pulse(world, pos, 0.35f);
        var mat = Glow(c, 4f, 0.95f); fx.FadeMaterial = mat;
        dir = dir.Normalized();
        var side = dir.Cross(Vector3.Up).Normalized(); if (side.LengthSquared() < 0.1f) side = Vector3.Right;
        for (int i = 0; i < count; i++)
        {
            var tip = pos - dir * (i * size * 0.9f);
            fx.AddChild(Bar(tip - dir * size + side * size, tip, 0.05f, mat));
            fx.AddChild(Bar(tip - dir * size - side * size, tip, 0.05f, mat));
        }
        return fx;
    }

    /// <summary>Thermal: split disc, warm half and cold half; the active sign glows, the other half dims.</summary>
    public static FxPulse SplitDisc(Node world, Vector3 pos, Vector3 facing, bool cold, float radius = 0.45f)
    {
        var fx = Pulse(world, pos, 1.0f);
        var warm = Glow(PolarityVisuals.Color(Polarity.Thermal, false), cold ? 0.4f : 4f, cold ? 0.45f : 0.95f);
        var ice = Glow(PolarityVisuals.Color(Polarity.Thermal, true), cold ? 4f : 0.4f, cold ? 0.95f : 0.45f);
        fx.FadeMaterial = cold ? ice : warm;
        var root = new Node3D();
        fx.AddChild(root);
        foreach (var (mat, sign) in new[] { (warm, -1f), (ice, 1f) })
        {
            var half = new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = radius, Height = radius, IsHemisphere = true, RadialSegments = 24, Rings = 6 },
                MaterialOverride = mat,
                // hemisphere flat face down -> rotate so the flat face is the split line, then flatten into a disc
                Rotation = new Vector3(0, 0, sign * Mathf.Pi / 2f),
                Scale = new Vector3(1f, 1f, 0.12f),
            };
            root.AddChild(half);
        }
        root.Ready += () => { if (facing.LengthSquared() > 0.01f) root.LookAt(root.GlobalPosition + facing, Mathf.Abs(facing.Normalized().Y) > 0.95f ? Vector3.Right : Vector3.Up); };
        return fx;
    }

    /// <summary>Luminous: radiant star, long and short rays.</summary>
    public static FxPulse Star(Node world, Vector3 pos, Color c, float len = 1.6f, float lifetime = 0.7f)
    {
        var fx = Pulse(world, pos, lifetime);
        var mat = Glow(c, 6f, 0.95f); fx.FadeMaterial = mat;
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.Tau / 12f;
            float l = (i % 2 == 0) ? len : len * 0.5f;
            var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            fx.AddChild(Bar(pos + d * 0.15f, pos + d * l, 0.05f, mat));
            fx.AddChild(Bar(pos + new Vector3(d.X, 0, d.Y) * 0.15f, pos + new Vector3(d.X, 0, d.Y) * l * 0.8f, 0.04f, mat));
        }
        return fx;
    }

    /// <summary>Resonant: concentric ripples that travel outward (staggered rings).</summary>
    public static void Ripples(Node world, Vector3 pos, Color c, float radius, int count = 3, float spacing = 0.15f, Vector3? rotationDeg = null)
    {
        for (int i = 0; i < count; i++)
        {
            var r = Ring(world, pos, c, radius, 0.8f);
            r.Delay = i * spacing;
            if (rotationDeg.HasValue) r.RotationDegrees = rotationDeg.Value;
        }
    }

    /// <summary>Jagged electric arc between two points made of thin glowing boxes.</summary>
    /// <summary>v6.1: white-core segments drawn in the last Arc (tests).</summary>
    public static int LastArcCoreSegments;

    /// <summary>How many strikes the last volt arc drew (1 + restrikes).</summary>
    public static int LastArcStrikes { get; private set; }

    public static FxPulse Arc(Node world, Vector3 a, Vector3 b, Color c, float lifetime = 0.45f, int segments = 7)
    {
        var fx = Pulse(world, a, lifetime);
        var mat = Glow(c, 5f, 0.95f);
        fx.FadeMaterial = mat;
        var rng = new RandomNumberGenerator { Seed = (ulong)(a.GetHashCode() ^ b.GetHashCode()) };
        // v6.1 (Framer final): Volt bolts get a white-hot core (#F2E6FF) inside the violet
        bool volt = c.IsEqualApprox(PolarityVisuals.Color(Polarity.Electrostatic));
        var coreMat = volt ? Glow(PolarityVisuals.VoltCore, 8f, 1f) : null;
        LastArcCoreSegments = 0;
        Vector3 prev = a;
        float len = a.DistanceTo(b);
        for (int i = 1; i <= segments; i++)
        {
            float t = (float)i / segments;
            Vector3 next = a.Lerp(b, t);
            if (i < segments) next += new Vector3(rng.RandfRange(-1, 1), rng.RandfRange(-1, 1), rng.RandfRange(-1, 1)) * len * 0.06f;
            float sl = prev.DistanceTo(next);
            if (sl > 0.01f)
            {
                var seg = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(volt ? 0.07f : 0.05f, volt ? 0.07f : 0.05f, 1f) }, MaterialOverride = mat, TopLevel = true };
                fx.AddChild(seg);
                var up = Mathf.Abs((next - prev).Normalized().Dot(Vector3.Up)) > 0.95f ? Vector3.Right : Vector3.Up;
                seg.GlobalTransform = new Transform3D(Basis.Identity, (prev + next) * 0.5f).LookingAt(next, up).ScaledLocal(new Vector3(1, 1, sl));
                if (coreMat != null)
                {
                    var core = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.022f, 0.022f, 1.02f) }, MaterialOverride = coreMat, TopLevel = true, Name = "VoltCore" };
                    fx.AddChild(core); core.GlobalTransform = seg.GlobalTransform; LastArcCoreSegments++;
                }
            }
            prev = next;
        }
        // Playtest 12/10 (Oriid: "just a pink line"): a wide soft halo along the bolt and a second, finer strand
        // that wanders off the first, so the arc reads as crackling electricity and not one thin line.
        if (volt && len > 0.3f)
        {
            var halo = Glow(c, 2.2f, 0.28f, add: true);
            var fine = Glow(PolarityVisuals.VoltCore, 6f, 0.85f, add: true);
            int n2 = Mathf.Max(segments, Mathf.CeilToInt(len / 0.45f));
            Vector3 hp = a, fp = a;
            for (int i = 1; i <= n2; i++)
            {
                float t = (float)i / n2;
                var baseP = a.Lerp(b, t);
                var hn = i < n2 ? baseP + new Vector3(rng.RandfRange(-1, 1), rng.RandfRange(-1, 1), rng.RandfRange(-1, 1)) * Mathf.Min(0.35f, len * 0.05f) : b;
                var fn = i < n2 ? baseP + new Vector3(rng.RandfRange(-1, 1), rng.RandfRange(-1, 1), rng.RandfRange(-1, 1)) * Mathf.Min(0.5f, len * 0.08f) : b;
                fx.AddChild(Bar(hp, hn, 0.2f, halo));
                fx.AddChild(Bar(fp, fn, 0.018f, fine));
                hp = hn; fp = fn;
            }
        }
        // Art sheet: "jagged branching zigzags" - two short side branches off the main bolt.
        for (int bIdx = 0; bIdx < (volt ? 4 : 2) && len > 0.8f; bIdx++)
        {
            var root = a.Lerp(b, rng.RandfRange(0.3f, 0.7f));
            var off = new Vector3(rng.RandfRange(-1, 1), rng.RandfRange(-0.5f, 1), rng.RandfRange(-1, 1)).Normalized() * len * 0.18f;
            var mid = root + off * 0.5f + new Vector3(rng.RandfRange(-1, 1), 0, rng.RandfRange(-1, 1)) * len * 0.04f;
            fx.AddChild(Bar(root, mid, 0.03f, mat));
            fx.AddChild(Bar(mid, root + off, 0.03f, mat));
        }
        // Playtest 12/11 (arc lightning "more than a pink line"): two more strikes on new jagged paths flicker in turn with
        // the first, so the bolt re-strikes and crawls instead of hanging still; a spark star bursts where it lands.
        LastArcStrikes = 1;
        if (volt && len > 0.6f)
        {
            var strikes = new Node3D[2];
            for (int sIdx = 0; sIdx < 2; sIdx++)
            {
                var g = new Node3D { Name = "Restrike" + sIdx, Visible = false };
                fx.AddChild(g);
                strikes[sIdx] = g;
                Vector3 sp = a;
                int n3 = Mathf.Max(5, Mathf.CeilToInt(len / 0.6f));
                for (int i = 1; i <= n3; i++)
                {
                    var sn = i < n3 ? a.Lerp(b, (float)i / n3) + new Vector3(rng.RandfRange(-1, 1), rng.RandfRange(-1, 1), rng.RandfRange(-1, 1)) * Mathf.Min(0.45f, len * 0.07f) : b;
                    g.AddChild(Bar(sp, sn, 0.05f, mat));
                    if (coreMat != null) g.AddChild(Bar(sp, sn, 0.018f, coreMat));
                    sp = sn;
                }
                LastArcStrikes++;
            }
            var tw = fx.CreateTween().SetLoops(Mathf.Max(1, Mathf.CeilToInt(lifetime / 0.12f)));
            tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(strikes[0])) { strikes[0].Visible = true; strikes[1].Visible = false; } })).SetDelay(0.04f);
            tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(strikes[1])) { strikes[0].Visible = false; strikes[1].Visible = true; } })).SetDelay(0.04f);
            tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(strikes[1])) { strikes[0].Visible = false; strikes[1].Visible = false; } })).SetDelay(0.04f);
            for (int k = 0; k < 6; k++)
            {
                var d = new Vector3(rng.RandfRange(-1, 1), rng.RandfRange(-0.3f, 1), rng.RandfRange(-1, 1)).Normalized();
                fx.AddChild(Bar(b, b + d * rng.RandfRange(0.25f, 0.5f), 0.025f, coreMat ?? mat));
            }
        }
        fx.AddChild(Particles(c, 16, 0.4f, 3f, Vector3.Down * 6f, 0.1f));
        var l = Light(c, 3f, 4f);
        fx.AddChild(l); fx.FadeLight = l;
        return fx;
    }
}

/// <summary>Self-freeing effect node: optional scale-up mesh, fading material and light.</summary>
public partial class FxPulse : Node3D
{
    public float Lifetime = 1f;
    public float Delay;
    public MeshInstance3D ScaleMesh;
    public float ScaleFrom = 1f, ScaleTo = 1f;
    public StandardMaterial3D FadeMaterial;
    public OmniLight3D FadeLight;
    /// <summary>Dev pictures: hold every pulse at this point of its life (0..1) so a screenshot can catch it.</summary>
    public static float? DebugHoldK;
    /// <summary>v9: parts that grow, shrink or travel over the pulse's life. Snap = done in the first sixth, then held.</summary>
    public readonly record struct Anim(Node3D Node, Vector3 ScaleFrom, Vector3 ScaleTo, Vector3 PosFrom, Vector3 PosTo, bool Snap);
    public readonly System.Collections.Generic.List<Anim> Anims = new();
    /// <summary>v9: extra materials that fade out over the last half of the pulse.</summary>
    public readonly System.Collections.Generic.List<StandardMaterial3D> FadeMaterials = new();
    readonly System.Collections.Generic.List<float> _fadeAlpha = new();
    float _t, _alpha0 = -1f, _light0 = -1f;

    public override void _Process(double delta)
    {
        if (Delay > 0f) { Delay -= (float)delta; Visible = false; return; }
        Visible = true;
        _t += (float)delta;
        if (DebugHoldK is { } hold) _t = Lifetime * hold;
        float k = Mathf.Clamp(_t / Lifetime, 0f, 1f);
        if (ScaleMesh != null) ScaleMesh.Scale = Vector3.One * Mathf.Lerp(ScaleFrom, ScaleTo, k);
        if (FadeMaterial != null)
        {
            if (_alpha0 < 0f) _alpha0 = FadeMaterial.AlbedoColor.A;
            var c = FadeMaterial.AlbedoColor; c.A = _alpha0 * (1f - k);
            FadeMaterial.AlbedoColor = c;
            FadeMaterial.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        }
        foreach (var a in Anims)
        {
            if (!IsInstanceValid(a.Node)) continue;
            float e = a.Snap ? Mathf.Min(1f, k * 6f) : 1f - (1f - k) * (1f - k);
            a.Node.Scale = a.ScaleFrom.Lerp(a.ScaleTo, e);
            a.Node.Position = a.PosFrom.Lerp(a.PosTo, e);
        }
        for (int i = 0; i < FadeMaterials.Count; i++)
        {
            if (_fadeAlpha.Count <= i) _fadeAlpha.Add(FadeMaterials[i].AlbedoColor.A);
            var fc = FadeMaterials[i].AlbedoColor; fc.A = _fadeAlpha[i] * Mathf.Clamp(2f - 2f * k, 0f, 1f);
            FadeMaterials[i].AlbedoColor = fc;
            FadeMaterials[i].Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        }
        if (FadeLight != null)
        {
            if (_light0 < 0f) _light0 = FadeLight.LightEnergy;
            FadeLight.LightEnergy = _light0 * (1f - k);
        }
        if (_t >= Lifetime) QueueFree();
    }
}
