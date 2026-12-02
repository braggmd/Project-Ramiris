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
                    var outer = PolarityFx.Glow(col, 1.3f, 0.85f);
                    var inner = PolarityFx.Glow(acc, 2.2f, 0.95f);
                    fx.FadeMaterials.Add(outer); fx.FadeMaterials.Add(inner);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.Tau / 6f;
                        var t = Spike(new Vector3(Mathf.Cos(a) * 0.25f, 1f, Mathf.Sin(a) * 0.25f), 0.8f * s, 0.16f * s, 8, outer);
                        t.Position = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.28f * s;
                        Add(t, new Vector3(1.2f, 0.25f, 1.2f), new Vector3(0.5f, 1.5f + 0.25f * (i % 3), 0.5f), Vector3.Up * 0.45f * s);
                    }
                    Add(Spike(Vector3.Up, 1.1f * s, 0.2f * s, 8, inner), new Vector3(1.2f, 0.3f, 1.2f), new Vector3(0.45f, 1.6f, 0.45f), Vector3.Up * 0.5f * s);
                    fx.AddChild(PolarityFx.Particles(acc, 14, 1.0f, 1.2f * s, Vector3.Up * 3f, 0.35f * s, size: 0.06f));
                    break;
                }
            case Polarity.Kinetic:
                {
                    var ice = PolarityFx.Glow(col, 0.7f, 0.9f);
                    var core = PolarityFx.Glow(acc, 1.2f, 0.95f);
                    fx.FadeMaterials.Add(ice); fx.FadeMaterials.Add(core);
                    for (int i = 0; i < Fan.Length; i++)
                    {
                        float len = (i == 0 ? 1.2f : 0.75f + 0.12f * (i % 3)) * s;
                        var sp = Spike(Fan[i], len, 0.11f * s, 4, i % 2 == 0 ? ice : core);
                        Add(sp, new Vector3(1f, 0.05f, 1f), Vector3.One, default, snap: true);
                    }
                    fx.AddChild(PolarityFx.Particles(col, 12, 0.9f, 2f * s, Vector3.Down * 7f, 0.3f * s, size: 0.05f));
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

    /// <summary>The small shape that sits at the casting hand while a power charges. Scale it with the charge.</summary>
    public static Node3D Hand(Polarity p)
    {
        var root = new Node3D { Name = "PowerHand_" + p };
        var col = PolarityVisuals.Color(p);
        var acc = PolarityVisuals.Core(p);
        switch (p)
        {
            case Polarity.Thermal:
                root.AddChild(Spike(Vector3.Up, 0.34f, 0.09f, 8, PolarityFx.Glow(col, 1.5f, 0.85f)));
                root.AddChild(Spike(Vector3.Up, 0.22f, 0.055f, 8, PolarityFx.Glow(acc, 2.4f, 0.95f)));
                break;
            case Polarity.Kinetic:
                for (int i = 0; i < 5; i++) root.AddChild(Spike(Fan[i], i == 0 ? 0.3f : 0.2f, 0.04f, 4, PolarityFx.Glow(i % 2 == 0 ? col : acc, 1.8f, 0.95f)));
                break;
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
