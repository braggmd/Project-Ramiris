using System.Collections.Generic;
using Godot;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Feedback;

/// <summary>
/// Central feel table for combat feedback. Every number here is PROTOTYPE (the docs give no feel targets).
/// Colors come from PolarityVisuals (the art sheet) and the muted Dark Cloud palette.
/// </summary>
public static class FeedbackCatalog
{
    /// <summary>Camera trauma per weapon class at 20 damage; scales linearly with damage (hit weight), capped at 1.</summary>
    public static readonly Dictionary<WeaponClass, float> MeleeTrauma = new()
    {
        [WeaponClass.None] = 0.08f,
        [WeaponClass.Jab] = 0.10f,
        [WeaponClass.Pierce] = 0.16f,
        [WeaponClass.Slash] = 0.22f,
        [WeaponClass.Blunt] = 0.38f,
    };
    public const float ReferenceDamage = 20f;

    /// <summary>Heavy hit = damage at or above this; heavy hits get hitstop + a low layered thump.</summary>
    public const float HeavyHitDamage = 28f;
    // v9 feel pass (art thread's Player Moves Kit: 2 to 3 frames of hit-stop per contact): heavy hits stop 3 frames,
    // a big blunt blow up to 4; light contacts get the local 2-frame stop (Combat/CombatFeel.cs HitStop) and no time-scale stop.
    public const float HitstopBase = 3f / 60f;     // s of near-freeze at the threshold (v5.7: 0.06)
    public const float HitstopPerDamage = 0.0005f; // extra s per point above the threshold (v5.7: 0.0015)
    public const float HitstopMax = 4f / 60f;      // (v5.7: 0.10)
    public const float HitstopBluntBonus = 1f / 60f;
    public const float HitstopTimeScale = 0.05f;

    /// <summary>Cast trauma: base + charge term, per polarity weight.</summary>
    public const float CastTraumaBase = 0.05f, CastTraumaCharge = 0.15f;
    public static readonly Dictionary<Polarity, float> CastWeight = new()
    {
        [Polarity.Kinetic] = 1.2f,
        [Polarity.Thermal] = 0.8f,
        [Polarity.Electrostatic] = 1.0f,
        [Polarity.Gravitational] = 1.4f,
        [Polarity.Luminous] = 0.5f,
        [Polarity.Resonant] = 0.9f,
        [Polarity.Aqua] = 0.7f,
    };
    public const float OverloadDumpTrauma = 0.85f;
    public const float PlayerHurtTrauma = 0.3f;

    // camera shake shape
    public const float TraumaDecay = 1.6f;          // per second
    public const float ShakeMaxOffset = 0.18f;      // m (Camera3D h/v offset)
    public const float ShakeMaxRoll = 0.035f;       // rad
    public const float ShakeFrequency = 28f;

    // damage numbers
    public const float DamageNumberRise = 1.1f, DamageNumberLife = 0.85f;
    public static Color DamageNormal => PolarityVisuals.SinteredStone.Lightened(0.25f);
    public static Color DamageHeavy => PolarityVisuals.LampAmber;
    public static Color HitFlash => PolarityVisuals.OverloadExploding;   // sheet white #FFFAF0
    public const float HitFlashTime = 0.09f;

    /// <summary>Overload telegraph: screen-edge vignette per stage (color from the sheet's overload row).</summary>
    public readonly record struct Vignette(float Intensity, float Inner, float PulseHz);
    public static Vignette VignetteFor(OverloadState s) => s switch
    {
        OverloadState.Warning => new(0.35f, 0.62f, 1.5f),
        OverloadState.Critical => new(0.62f, 0.45f, 4f),
        OverloadState.Exploding => new(0.9f, 0.2f, 0f),
        _ => new(0f, 0.7f, 0f),
    };

    public static string OverloadAudio(OverloadState s) => s switch
    {
        OverloadState.Warning => "overload_warning",
        OverloadState.Critical => "overload_critical",
        OverloadState.Exploding => "overload_exploding",
        _ => null,
    };

    public static float MeleeTraumaFor(WeaponClass c, float damage) =>
        Mathf.Min(1f, MeleeTrauma[c] * damage / ReferenceDamage);

    public static float HitstopFor(WeaponClass c, float damage)
    {
        if (damage < HeavyHitDamage) return 0f;
        float t = HitstopBase + HitstopPerDamage * (damage - HeavyHitDamage) + (c == WeaponClass.Blunt ? HitstopBluntBonus : 0f);
        return Mathf.Min(HitstopMax, t);
    }
}
