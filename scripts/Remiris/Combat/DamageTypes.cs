using Godot;
using Remiris.Shared;

namespace Remiris.Combat;

/// <summary>Combat overhaul (Oriid playtest 12/10) [DRAFT - Claude, PROTOTYPE numbers]: the old weapon classes become damage
/// types that live on each ATTACK, not on the weapon, so a fist, a knife and a sword can all cut, stab, jab or bash.
///   Slash  = broad: wide arcs, best on soft bodies, poor on stone and plate.
///   Pierce = driving point: long reach, goes through armour, best on the torso.
///   Jab    = focused: the fastest strikes, small posture, rewards the head and the back.
///   Blunt  = impact: breaks posture, staggers, best on armour and stone. A spiked blunt (mace, studded wraps) also bites.</summary>
public enum DamageType { Slash, Pierce, Jab, Blunt }

/// <summary>Where an attack is aimed on the body. Hand = a strike at the weapon hand or wrist.</summary>
public enum StrikeLine { Mid, High, Low, Hand }

/// <summary>Body parts a hit can land on (combat overhaul, Oriid 12/10: "torso, legs, hands, so effects land per part").</summary>
public enum BodyPart { Torso, Head, ArmL, ArmR, Legs }

public static class DamageTypes
{
    public static string Name(DamageType t) => t switch { DamageType.Slash => "Slash", DamageType.Pierce => "Pierce", DamageType.Jab => "Jab", _ => "Blunt" };
    public static string Name(BodyPart p) => p switch { BodyPart.Head => "Head", BodyPart.ArmL => "Left arm", BodyPart.ArmR => "Right arm", BodyPart.Legs => "Legs", _ => "Torso" };
    public static bool IsArm(BodyPart p) => p is BodyPart.ArmL or BodyPart.ArmR;

    /// <summary>The old weapon class as the weapon's home damage type (its light string's main type).</summary>
    public static DamageType Home(Remiris.Items.WeaponClass c) => c switch
    {
        Remiris.Items.WeaponClass.Pierce => DamageType.Pierce,
        Remiris.Items.WeaponClass.Jab => DamageType.Jab,
        Remiris.Items.WeaponClass.Blunt => DamageType.Blunt,
        Remiris.Items.WeaponClass.Slash => DamageType.Slash,
        _ => DamageType.Blunt,   // a bare fist is impact
    };

    /// <summary>A spiked weapon: its blunt blows bite (mace, morning star, studded wraps). Read from the item id or name.</summary>
    public static bool Spiked(Remiris.Items.ItemDefinition w)
    {
        if (w == null) return false;
        string s = (w.Id + " " + w.Name).ToLowerInvariant();
        return s.Contains("spiked") || s.Contains("mace") || s.Contains("morning") || s.Contains("studded") || s.Contains("flanged");
    }

    /// <summary>Damage multiplier of a type on a body's material (StatusHost.Material).</summary>
    public static float VsMaterial(DamageType t, MaterialKind m, bool spiked)
    {
        float v = (t, m) switch
        {
            (DamageType.Slash, MaterialKind.Stone or MaterialKind.Metal or MaterialKind.Crystal) => 0.7f,
            (DamageType.Slash, MaterialKind.Sludge or MaterialKind.Debris) => 1.15f,
            (DamageType.Pierce, MaterialKind.Metal) => 1.1f,
            (DamageType.Pierce, MaterialKind.Stone or MaterialKind.Crystal) => 0.8f,
            (DamageType.Jab, MaterialKind.Stone or MaterialKind.Metal or MaterialKind.Crystal) => 0.75f,
            (DamageType.Blunt, MaterialKind.Stone or MaterialKind.Metal or MaterialKind.Crystal) => 1.3f,
            (DamageType.Blunt, MaterialKind.Timber) => 1.1f,
            _ => 1f,
        };
        if (spiked && t == DamageType.Blunt && m is MaterialKind.Sludge or MaterialKind.Debris or MaterialKind.Timber) v *= 1.15f;
        return v;
    }

    /// <summary>Damage multiplier for where it landed.</summary>
    public static float PartDamage(BodyPart p, DamageType t) => p switch
    {
        BodyPart.Head => t == DamageType.Jab ? 1.6f : t == DamageType.Pierce ? 1.5f : 1.4f,
        BodyPart.Torso => t == DamageType.Pierce ? 1.15f : 1f,
        BodyPart.Legs => t == DamageType.Slash ? 0.95f : 0.85f,
        _ => 0.8f,   // arms and hands
    };

    /// <summary>Posture multiplier per type (Blunt breaks guards; Jab barely moves them).</summary>
    public static float TypePosture(DamageType t, bool spiked) => t switch
    {
        DamageType.Blunt => spiked ? 1.35f : 1.5f,
        DamageType.Jab => 0.6f,
        DamageType.Pierce => 0.9f,
        _ => 1f,
    };

    /// <summary>Posture multiplier for where it landed (a blow to the head or the legs shakes the stance more).</summary>
    public static float PartPosture(BodyPart p) => p switch { BodyPart.Head => 1.5f, BodyPart.Legs => 1.25f, BodyPart.Torso => 1f, _ => 0.7f };

    /// <summary>A short label for feedback ("HEAD", "LEGS"), empty for a plain torso hit.</summary>
    public static string Callout(BodyPart p) => p switch { BodyPart.Head => "HEAD", BodyPart.Legs => "LEGS", BodyPart.ArmL or BodyPart.ArmR => "ARM", _ => "" };

    /// <summary>The weapon class whose impact feel (spark, sound, contact stop, rumble) a damage type borrows.</summary>
    public static Remiris.Items.WeaponClass FeelClass(DamageType t) => t switch
    {
        DamageType.Slash => Remiris.Items.WeaponClass.Slash,
        DamageType.Pierce => Remiris.Items.WeaponClass.Pierce,
        DamageType.Jab => Remiris.Items.WeaponClass.Jab,
        _ => Remiris.Items.WeaponClass.Blunt,
    };
}
