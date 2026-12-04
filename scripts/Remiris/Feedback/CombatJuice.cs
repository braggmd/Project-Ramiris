using System;
using Godot;
using Remiris.Coop;
using Remiris.Field;
using Remiris.Items;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Feedback;

/// <summary>
/// Combat feel polish (coordinator 12/04, Oriid: "refinement is still needed") [DRAFT - Claude, PROTOTYPE numbers].
///   Contact stop  frames of local hit-stop per weapon class (jab 1, pierce and slash 2, blunt 3), +1 on a heavy blow,
///                 5 on a finisher; a weave adds its element's weight (Volt a second short stutter, Hoarfrost a held
///                 freeze, Thrum and Draw a heavier stop).
///   Weave look    the weave's impact takes a colour from how far into the string it lands: fire runs from red-orange
///                 on the first swing to white-hot on the finisher; Volt arcs from pale blue to violet-white. Colours
///                 go through <see cref="Tint"/> so the elements thread's Stimuli.FireTint / VoltTint drop in.
///   Rumble        a pulse per event on the player's own pad (seat pad in co-op), off with Controls > Controller rumble.
/// </summary>
public static class CombatJuice
{
    // ------------------------------------------------------------------ contact stop
    public static int ContactFrames(WeaponClass cls, bool heavy, bool finisher, Polarity? weave)
    {
        int f = cls switch { WeaponClass.Jab => 1, WeaponClass.Pierce => 2, WeaponClass.Slash => 2, WeaponClass.Blunt => 3, _ => 1 };
        if (heavy) f++;
        if (finisher) f = Math.Max(f, Constants.JuiceFinisherFrames);
        if (weave is Polarity w) f += w switch { Polarity.Kinetic => 2, Polarity.Resonant => 1, Polarity.Gravitational => 1, Polarity.Electrostatic => 1, _ => 0 };
        return f;
    }

    public static float LastStop { get; private set; }
    public static int Stutters { get; private set; }

    /// <summary>Holds the swing for the contact; a Volt weave stutters (a second short stop just after).</summary>
    public static void Contact(SceneTree tree, WeaponClass cls, bool heavy, bool finisher, Polarity? weave)
    {
        if (!FeedbackSettings.HitstopEnabled) { LastStop = 0f; return; }
        LastStop = ContactFrames(cls, heavy, finisher, weave) / 60f;
        Remiris.Combat.HitStop.Begin(LastStop);
        if (weave == Polarity.Electrostatic && tree != null)
        {
            Stutters++;
            tree.CreateTimer(LastStop + 3f / 60f, true, false, true).Timeout += () => Remiris.Combat.HitStop.Begin(2f / 60f);
        }
    }

    // ------------------------------------------------------------------ weave look (heat / level colours)
    /// <summary>The elements thread's tints, when their patch is in: (power, temperature or shock level) → colour.</summary>
    public static Func<Polarity, float, Color?> Tint;
    /// <summary>Temperature on the elements thread's scale (0.35 red .. 0.75 orange .. 1.05 yellow .. 1.35 white) for a
    /// swing <paramref name="t"/> of the way into the string (finisher = 1).</summary>
    public static float WeaveTemp(float t) => 0.68f + 0.7f * Mathf.Clamp(t, 0f, 1f);
    /// <summary>Shock level on their scale (0.6 pale blue .. 1.2 cyan-white .. 1.6 violet .. 2.2 white-pink).</summary>
    public static float WeaveLevel(float t) => 0.6f + 1.1f * Mathf.Clamp(t, 0f, 1f);

    public static Color FireTint(float temp)
    {
        if (Tint?.Invoke(Polarity.Thermal, temp) is Color c) return c;
        Color[] stops = { new(0.55f, 0.08f, 0.04f), new(1f, 0.42f, 0.08f), new(1f, 0.82f, 0.25f), new(1f, 0.97f, 0.88f), new(0.75f, 0.85f, 1f) };
        float[] at = { 0.35f, 0.75f, 1.05f, 1.35f, 1.7f };
        return Ramp(stops, at, temp);
    }

    public static Color VoltTint(float level)
    {
        if (Tint?.Invoke(Polarity.Electrostatic, level) is Color c) return c;
        Color[] stops = { new(0.6f, 0.78f, 1f), new(0.75f, 1f, 1f), new(0.72f, 0.5f, 1f), new(1f, 0.85f, 0.95f) };
        float[] at = { 0.6f, 1.2f, 1.6f, 2.2f };
        return Ramp(stops, at, level);
    }

    static Color Ramp(Color[] stops, float[] at, float v)
    {
        if (v <= at[0]) return stops[0];
        for (int i = 1; i < at.Length; i++)
            if (v <= at[i]) return stops[i - 1].Lerp(stops[i], (v - at[i - 1]) / (at[i] - at[i - 1]));
        return stops[^1];
    }

    public static int WeaveLooks { get; private set; }
    public static Color LastWeaveColour { get; private set; }

    /// <summary>The weave's element at the blade, coloured by how far into the string it lands.</summary>
    public static void WeaveImpact(Node world, Vector3 at, Vector3 dir, Polarity p, float t)
    {
        WeaveLooks++;
        switch (p)
        {
            case Polarity.Thermal:
            {
                var c = LastWeaveColour = FireTint(WeaveTemp(t));
                var fx = PolarityFx.Pulse(world, at, 1.0f);
                fx.AddChild(PolarityFx.Particles(c, (int)(16 + 18 * t), 0.5f, 2.5f + 2f * t, Vector3.Up * 3f, 0.12f, true, 0f, 0.09f + 0.05f * t, 70f, -dir));
                var l = PolarityFx.Light(c, 1.6f + 2f * t, 3.5f); fx.AddChild(l); fx.FadeLight = l;
                break;
            }
            case Polarity.Electrostatic:
            {
                var c = LastWeaveColour = VoltTint(WeaveLevel(t));
                Arc(world, at, dir, c, 1.2f + 1.2f * t, 2 + (int)(2 * t));
                var fx = PolarityFx.Pulse(world, at, 0.5f);
                fx.AddChild(PolarityFx.Particles(c, (int)(18 + 14 * t), 0.15f, 7f, Vector3.Zero, 0.05f, true, 0f, 0.05f, 180f, -dir, 20f));
                var l = PolarityFx.Light(c, 2f + 2f * t, 3f); fx.AddChild(l); fx.FadeLight = l;
                break;
            }
            default:
                LastWeaveColour = PolarityVisuals.Color(p);
                HitFx.PolarityImpact(world, at, -dir, p, false, 0.6f + 0.4f * t);
                break;
        }
    }

    public static int Arcs { get; private set; }
    static readonly RandomNumberGenerator _rng = new();

    /// <summary>A jagged arc that flickers off the blade (a few forks), gone in a blink.</summary>
    public static void Arc(Node world, Vector3 at, Vector3 dir, Color c, float length, int forks)
    {
        if (world == null || !GodotObject.IsInstanceValid(world)) return;
        Arcs++;
        var mesh = new ImmediateMesh();
        var mat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = c, EmissionEnabled = true, Emission = c, EmissionEnergyMultiplier = 2.5f, NoDepthTest = false };
        mesh.SurfaceBegin(Mesh.PrimitiveType.Lines, mat);
        var fwd = dir.LengthSquared() > 0.01f ? dir.Normalized() : Vector3.Forward;
        for (int k = 0; k < forks; k++)
        {
            var aim = (fwd + new Vector3(_rng.RandfRange(-0.8f, 0.8f), _rng.RandfRange(-0.5f, 0.6f), _rng.RandfRange(-0.8f, 0.8f))).Normalized();
            var p = Vector3.Zero;
            int segs = 5;
            for (int s = 0; s < segs; s++)
            {
                var next = p + aim * (length / segs) + new Vector3(_rng.RandfRange(-0.12f, 0.12f), _rng.RandfRange(-0.12f, 0.12f), _rng.RandfRange(-0.12f, 0.12f));
                mesh.SurfaceAddVertex(p); mesh.SurfaceAddVertex(next);
                p = next;
            }
        }
        mesh.SurfaceEnd();
        var mi = new MeshInstance3D { Mesh = mesh, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Name = "WeaveArc" };
        world.AddChild(mi);
        mi.GlobalPosition = at;
        mi.GetTree()?.CreateTimer(Constants.JuiceArcSeconds, true, false, true).Connect("timeout", Callable.From(() => { if (GodotObject.IsInstanceValid(mi)) mi.QueueFree(); }));
    }

    // ------------------------------------------------------------------ rumble
    public static int Rumbles { get; private set; }
    public static string LastRumble { get; private set; } = "";
    /// <summary>(weak motor, strong motor, seconds) per event. PROTOTYPE.</summary>
    public static (float weak, float strong, float secs) RumbleFor(string ev) => ev switch
    {
        "hit_jab" => (0.15f, 0.0f, 0.05f),
        "hit_pierce" => (0.25f, 0.05f, 0.06f),
        "hit_slash" => (0.3f, 0.1f, 0.07f),
        "hit_blunt" => (0.2f, 0.45f, 0.1f),
        "hit_none" => (0.15f, 0.05f, 0.05f),
        "heavy" => (0.35f, 0.6f, 0.14f),
        "finisher" => (0.5f, 0.9f, 0.22f),
        "parry" => (0.6f, 0.2f, 0.08f),
        "block" => (0.2f, 0.3f, 0.08f),
        "hurt" => (0.4f, 0.55f, 0.16f),
        "break" => (0.45f, 0.75f, 0.18f),
        "weave" => (0.35f, 0.25f, 0.1f),
        _ => (0f, 0f, 0f),
    };

    public static void Rumble(PlayerController p, string ev)
    {
        if (!FeedbackSettings.RumbleEnabled) return;
        var (w, s, t) = RumbleFor(ev);
        if (t <= 0f) return;
        Rumbles++; LastRumble = ev;
        int pad = CoopInput.Active && p != null ? CoopInput.PadOf[Mathf.Clamp(p.Seat, 0, 1)] : 0;
        if (Input.GetConnectedJoypads().Contains(pad)) Input.StartJoyVibration(pad, w, s, t);
    }
}
