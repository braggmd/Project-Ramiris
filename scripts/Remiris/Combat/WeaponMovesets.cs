using System.Collections.Generic;
using Remiris.Items;

namespace Remiris.Combat;

/// <summary>One swing in a weapon's string. Multipliers apply on top of the weapon, grip and guard numbers.
/// ArcDeg 0 = the old forward hit sphere; above 0 = a ring of reach around you, filtered to that arc.
/// Lunge = metres the body drives forward during the strike. Posture = stagger damage dealt to a foe's posture meter.</summary>
public readonly record struct MoveStep(string Name, float DmgMult, float ArcDeg, float ReachMult, float TimeMult, float Posture, float Push, float Lunge, bool Finisher);

/// <summary>v9 combat pass [DRAFT - Claude, PROTOTYPE numbers]: each weapon class plays its own string with the Loose grip.
/// Slash sweeps wide and ends in a cleave; Pierce reaches far and ends in a driving lunge; Jab is the fastest, four quick
/// stabs and a gut stab, and doubles from behind; Blunt is slow but breaks posture fastest and ends in an overhead.
/// The first swing of every string keeps the old numbers (damage x1, time x1, forward hit sphere) so the basic swing
/// still reads the same. The Tight grip keeps Oriid's canon two-hand light / heavy (StanceCombat maul path).</summary>
public static class WeaponMovesets
{
    public static readonly Dictionary<WeaponClass, MoveStep[]> Strings = new()
    {
        [WeaponClass.Slash] = new MoveStep[]
        {
            new("Rising cut", 1.00f, 0f,   1.00f, 1.00f, 8f,  0f, 0f,   false),
            new("Return cut", 1.05f, 120f, 1.00f, 0.90f, 9f,  0f, 0.3f, false),
            new("Cleave",     1.60f, 170f, 1.10f, 1.30f, 24f, 5f, 0.5f, true),
        },
        [WeaponClass.Pierce] = new MoveStep[]
        {
            new("Thrust",       1.00f, 0f,  1.00f, 1.00f, 6f,  0f, 0f,   false),
            new("Twin thrust",  0.95f, 30f, 1.35f, 0.85f, 7f,  0f, 0.4f, false),
            new("Driving lunge",1.70f, 26f, 1.70f, 1.25f, 20f, 4f, 2.2f, true),
        },
        [WeaponClass.Jab] = new MoveStep[]
        {
            new("Jab",      1.00f, 0f,  1.00f, 1.00f, 4f,  0f, 0f,   false),
            new("Jab",      0.80f, 45f, 0.95f, 0.70f, 4f,  0f, 0.2f, false),
            new("Jab",      0.80f, 45f, 0.95f, 0.70f, 5f,  0f, 0.2f, false),
            new("Gut stab", 1.50f, 40f, 1.00f, 1.00f, 14f, 3f, 0.6f, true),
        },
        [WeaponClass.Blunt] = new MoveStep[]
        {
            new("Bash",     1.00f, 0f,  1.00f, 1.00f, 20f, 2f, 0f,   false),   // feel pass 12/04: posture 16 -> 20, so blunt breaks fastest per second
            new("Backhand", 1.10f, 90f, 1.00f, 1.00f, 22f, 2f, 0.2f, false),   // feel pass 12/04: was time x1.10
            new("Overhead", 1.90f, 50f, 1.05f, 1.30f, 40f, 7f, 0.4f, true),    // feel pass 12/04: was x1.50 (the maul string ran 3.9 s)
        },
        [WeaponClass.None] = new MoveStep[]
        {
            new("Punch", 1.00f, 0f,  1.00f, 1.00f, 5f,  0f, 0f,   false),
            new("Cross", 1.00f, 50f, 1.00f, 0.85f, 6f,  0f, 0.2f, false),
            new("Kick",  1.40f, 60f, 1.15f, 1.20f, 16f, 5f, 0.3f, true),
        },
    };

    /// <summary>v9 progression (combat thread's hook, 12/04): growth may append steps to a weapon's string (the smith's grade
    /// adds a hit before the finisher, then a finisher link). It may add damage and steps only: posture per step, timing windows,
    /// tells and the weave window stay combat's. Null = today's strings.</summary>
    public static System.Func<ItemDefinition, MoveStep[], MoveStep[]> Extend;
    static MoveStep[] Base(ItemDefinition w) => Strings.TryGetValue(w?.Class ?? WeaponClass.None, out var s) ? s : Strings[WeaponClass.Slash];
    public static MoveStep[] For(ItemDefinition w) { var s = Base(w); return Extend == null || w == null ? s : Extend(w, s) ?? s; }
    public static MoveStep Step(ItemDefinition w, int i) { var s = For(w); return s[((i % s.Length) + s.Length) % s.Length]; }

    /// <summary>Jab weapons hit a foe's back for this much more damage and posture.</summary>
    public const float BackstabMult = 2.0f;   // PROTOTYPE [GUESS]
    /// <summary>A foe counts as "from behind" when your line to it is within this cosine of its facing.</summary>
    public const float BackstabDot = 0.45f;   // PROTOTYPE [GUESS]

    /// <summary>Tight (two-hand) grip posture: light swing, and a heavy scaled by charge.</summary>
    public const float TightLightPosture = 12f;      // PROTOTYPE [GUESS]
    public const float TightHeavyPostureMin = 18f;   // PROTOTYPE [GUESS]
    public const float TightHeavyPostureMax = 45f;   // PROTOTYPE [GUESS]
}
