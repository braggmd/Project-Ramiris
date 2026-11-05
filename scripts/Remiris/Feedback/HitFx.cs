using Godot;
using Remiris.Field;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Feedback;

/// <summary>
/// Hit particles per weapon class (melee) and per polarity (cast impacts). Shapes PROTOTYPE; colors from the Dark Cloud
/// palette (sintered stone, old brass, lamp amber) for steel-on-target sparks and from PolarityVisuals for polarities.
/// </summary>
public static class HitFx
{
    public static int Count { get; private set; }
    public static string LastKind { get; private set; } = "";

    public static FxPulse Melee(Node world, Vector3 pos, Vector3 dir, WeaponClass cls, bool heavy)
    {
        Count++; LastKind = cls.ToString().ToLowerInvariant();
        var fx = PolarityFx.Pulse(world, pos, 1.0f);
        var spark = PolarityVisuals.SinteredStone.Lightened(0.35f);
        var brass = PolarityVisuals.OldBrass.Lightened(0.2f);
        float s = heavy ? 1.5f : 1f;
        switch (cls)
        {
            case WeaponClass.Slash:   // fan of steel sparks across the cut
                fx.AddChild(PolarityFx.Particles(spark, (int)(26 * s), 0.35f, 6f * s, Vector3.Down * 6f, 0.05f, true, 0f, 0.07f, 35f, dir.Cross(Vector3.Up).Normalized()));
                fx.AddChild(PolarityFx.Particles(brass, (int)(10 * s), 0.45f, 3f, Vector3.Down * 5f, 0.05f, true, 0f, 0.09f, 60f, -dir));
                break;
            case WeaponClass.Pierce:  // tight cone straight through
                fx.AddChild(PolarityFx.Particles(spark, (int)(16 * s), 0.3f, 8f * s, Vector3.Down * 3f, 0.02f, true, 0f, 0.06f, 12f, dir));
                break;
            case WeaponClass.Jab:     // quick small puff
                fx.AddChild(PolarityFx.Particles(spark, (int)(8 * s), 0.2f, 2.5f, Vector3.Zero, 0.04f, true, 0f, 0.06f, 70f, -dir));
                break;
            case WeaponClass.Blunt:   // dust burst + low shock ring
                fx.AddChild(PolarityFx.Particles(PolarityVisuals.SinteredStone, (int)(40 * s), 0.7f, 3f * s, Vector3.Down * 4f, 0.2f, true, 0f, 0.22f, 80f, Vector3.Up));
                fx.AddChild(PolarityFx.Particles(brass, (int)(12 * s), 0.4f, 5f, Vector3.Down * 8f, 0.05f, true, 0f, 0.07f, 50f, -dir));
                PolarityFx.Ring(world, pos with { Y = pos.Y - 0.9f }, PolarityVisuals.SinteredStone, 1.6f * s, 0.4f).RotationDegrees = new Vector3(90, 0, 0);
                break;
            default:
                fx.AddChild(PolarityFx.Particles(spark, 6, 0.2f, 2f, Vector3.Zero, 0.05f, true, 0f, 0.06f, 90f, -dir));
                break;
        }
        if (heavy)
        {
            var l = PolarityFx.Light(PolarityVisuals.LampAmber, 2.5f, 3f); fx.AddChild(l); fx.FadeLight = l;
        }
        return fx;
    }

    public static FxPulse PolarityImpact(Node world, Vector3 pos, Vector3 normal, Polarity p, bool neg, float charge)
    {
        Count++; LastKind = "polarity:" + p;
        var c = PolarityVisuals.Color(p, neg);
        var acc = PolarityVisuals.Accent(p);
        float s = 0.6f + 0.6f * charge;
        var fx = PolarityFx.Pulse(world, pos + normal * 0.05f, 1.2f);
        switch (p)
        {
            case Polarity.Kinetic:       // v5 ice: fast frost shards off the surface, then they settle
                fx.AddChild(PolarityFx.Particles(c, (int)(20 * s), 0.5f, 6f * s, Vector3.Down * 3f, 0.05f, true, 0f, 0.06f, 40f, normal)); break;
            case Polarity.Thermal:       // v5 fire: embers rise
                fx.AddChild(PolarityFx.Particles(c, (int)(18 * s), 0.6f, 2f, Vector3.Up * 3f, 0.1f, true, 0f, 0.08f, 60f, normal)); break;
            case Polarity.Electrostatic: // short jittery sparks
                fx.AddChild(PolarityFx.Particles(c, (int)(24 * s), 0.15f, 7f, Vector3.Zero, 0.05f, true, 0f, 0.05f, 180f, normal, 20f)); break;
            case Polarity.Gravitational: // dust drawn in (well)
                fx.AddChild(PolarityFx.Particles(c, (int)(26 * s), 0.6f, 1.5f, Vector3.Zero, 0.6f, true, -6f, 0.1f, 180f)); break;
            case Polarity.Luminous:      // a few big glints
                fx.AddChild(PolarityFx.Particles(neg ? c : acc, (int)(6 * s), 0.4f, 1.2f, Vector3.Zero, 0.15f, true, 0f, 0.25f, 180f)); break;
            case Polarity.Resonant:      // v5 repel: motes thrown outward
                fx.AddChild(PolarityFx.Particles(c, (int)(16 * s), 0.8f, 1.6f, Vector3.Zero, 0.3f, true, 6f, 0.08f, 180f, normal, 4f)); break;
            case Polarity.Aqua:          // v6 water: a splash that falls back
                fx.AddChild(PolarityFx.Particles(c, (int)(28 * s), 0.7f, 4f, Vector3.Down * 6f, 0.2f, true, 0f, 0.07f, 70f, normal)); break;
        }
        return fx;
    }
}
