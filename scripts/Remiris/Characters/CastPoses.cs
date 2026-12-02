using System.Collections.Generic;
using Godot;
using Remiris.Shared;

namespace Remiris.Characters;

/// <summary>v9 powers pass: every power has its own body language. One table drives the player rig's charge pose
/// (start -> full charge) and its release beat, per arm, so a two-hand cast shows both powers at once.
/// Angles are rig joint radians: ShX 0 = arm down, 1.45 = straight ahead, 2.6 = overhead. "In" swings the arm across
/// the chest. Twist turns the torso away from the casting arm (wind up) or with it (follow through).
/// All numbers PROTOTYPE [GUESS]: tuned by eye from screenshots, nobody has signed them off.</summary>
public static class CastPoses
{
    /// <summary>One arm plus what the torso does with it.</summary>
    public readonly record struct Arm(float ShX, float In, float Elbow, float Lean = 0f, float Twist = 0f, float Drop = 0f);

    /// <summary>A power's whole cast: the pose at no charge, at full charge, at release, the spare arm while one hand
    /// casts, and how the charge trembles (Hz, radians).</summary>
    public sealed record Style(string Id, string Verb, Arm Start, Arm Full, Arm Release, Arm Spare, float ShakeHz, float Shake, float ReleaseTime);

    public static readonly IReadOnlyDictionary<Polarity, Style> Table = new Dictionary<Polarity, Style>
    {
        // Pyre: a throw. The arm cocks back over the shoulder and the torso winds up, then whips forward.
        { Polarity.Thermal, new("pyre", "throw",
            new Arm(1.7f, -0.10f, 0.9f, 0f, 0.15f), new Arm(2.45f, -0.25f, 1.25f, 0.08f, 0.50f),
            new Arm(1.15f, 0.20f, 0.05f, -0.28f, -0.55f), new Arm(1.0f, 0.30f, 0.9f), 9f, 0.05f, 0.34f) },   // PROTOTYPE [GUESS]
        // Hoarfrost: a low braced thrust. Knees drop, the palm pushes out flat, the spare hand braces the wrist.
        { Polarity.Kinetic, new("hoarfrost", "thrust",
            new Arm(1.05f, 0.15f, 0.55f, -0.05f, 0f, 0.04f), new Arm(1.15f, 0.22f, 0.20f, -0.14f, 0.10f, 0.10f),
            new Arm(1.70f, 0.05f, 0.0f, -0.26f, -0.35f, 0.05f), new Arm(1.05f, 0.55f, 1.0f), 3f, 0.015f, 0.28f) },   // PROTOTYPE [GUESS]
        // Volt: call it down. The arm points at the sky and shakes hard, then chops down at the target.
        { Polarity.Electrostatic, new("volt", "strike",
            new Arm(2.2f, -0.05f, 0.5f), new Arm(2.95f, -0.10f, 0.08f, 0.10f),
            new Arm(0.95f, 0.15f, 0.05f, -0.30f, -0.25f, 0.04f), new Arm(0.25f, -0.35f, 0.35f), 22f, 0.07f, 0.26f) },   // PROTOTYPE [GUESS]
        // Dawnlight: a steady open hand held high in front, the spare hand shading the eyes. Calm; the beam kicks back.
        { Polarity.Luminous, new("dawnlight", "beam",
            new Arm(1.55f, 0.10f, 0.75f), new Arm(1.95f, 0.12f, 0.60f, 0.04f),
            new Arm(1.45f, 0.0f, 0.0f, 0.12f, 0f), new Arm(1.35f, 0.50f, 1.45f), 1.6f, 0.02f, 0.40f) },   // PROTOTYPE [GUESS]
        // Draw: reach out and take hold, leaning back against the weight, then yank the elbow home.
        { Polarity.Gravitational, new("draw", "pull",
            new Arm(1.40f, 0.0f, 0.25f), new Arm(1.55f, -0.05f, 0.05f, 0.16f, -0.20f, 0.04f),
            new Arm(0.75f, -0.20f, 1.70f, 0.20f, 0.55f), new Arm(0.55f, -0.25f, 0.6f), 5f, 0.03f, 0.36f) },   // PROTOTYPE [GUESS]
        // Thrum: gather at the chest, fist tight, then shove the palm out.
        { Polarity.Resonant, new("thrum", "shove",
            new Arm(0.95f, 0.30f, 1.35f), new Arm(0.90f, 0.42f, 1.80f, -0.06f, 0.25f, 0.08f),
            new Arm(1.50f, 0.0f, 0.0f, -0.26f, -0.35f, 0.02f), new Arm(0.90f, 0.40f, 1.70f), 13f, 0.035f, 0.30f) },   // PROTOTYPE [GUESS]
        // Aqua: a slow low sweep, hand cupped, then a scoop upward.
        { Polarity.Aqua, new("aqua", "pour",
            new Arm(0.85f, -0.30f, 0.50f), new Arm(1.10f, -0.45f, 0.45f, -0.06f, 0.18f, 0.05f),
            new Arm(1.95f, 0.05f, 0.25f, 0.06f, -0.20f), new Arm(0.80f, -0.30f, 0.55f), 1.1f, 0.10f, 0.42f) },   // PROTOTYPE [GUESS]
    };

    public static Style For(Polarity p) => Table.TryGetValue(p, out var s) ? s : Table[Polarity.Luminous];

    /// <summary>Charge pose for one arm at a 0..1 charge. Eased so the pose arrives before the charge is full.</summary>
    public static Arm Charge(Polarity p, float charge)
    {
        var s = For(p);
        float k = Mathf.Clamp(charge, 0f, 1f);
        k = 1f - (1f - k) * (1f - k);
        return Lerp(s.Start, s.Full, k);
    }

    /// <summary>Release beat, 0..1 through it: snap to the release pose in the first third, hold, then ease out.</summary>
    public static Arm Release(Polarity p, float t)
    {
        var s = For(p);
        float k = t < 0.3f ? t / 0.3f : 1f;
        return Lerp(s.Full, s.Release, k * k * (3f - 2f * k));
    }

    public static Arm Lerp(Arm a, Arm b, float k) => new(
        Mathf.Lerp(a.ShX, b.ShX, k), Mathf.Lerp(a.In, b.In, k), Mathf.Lerp(a.Elbow, b.Elbow, k),
        Mathf.Lerp(a.Lean, b.Lean, k), Mathf.Lerp(a.Twist, b.Twist, k), Mathf.Lerp(a.Drop, b.Drop, k));

    /// <summary>How far apart two arm poses are (largest joint difference). Used to prove the powers read differently.</summary>
    public static float Distance(Arm a, Arm b) =>
        Mathf.Max(Mathf.Abs(a.ShX - b.ShX), Mathf.Max(Mathf.Abs(a.In - b.In), Mathf.Max(Mathf.Abs(a.Elbow - b.Elbow), Mathf.Abs(a.Twist - b.Twist))));
}
