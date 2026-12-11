using System.Collections.Generic;
using System.Linq;
using Remiris.Items;
using Remiris.Story;

namespace Remiris.Combat;

/// <summary>One attack with its damage type and where it aims. <see cref="Step"/> keeps the string numbers (MoveStep).</summary>
public readonly record struct StyleMove(MoveStep Step, DamageType Type, StrikeLine Line);

/// <summary>A martial style (combat overhaul, Oriid playtest 12/10: "two or three martial arts styles you can combine in a
/// Sekiro-like kit menu") [DRAFT - Claude: names, moves and every number are PROTOTYPE]. A style gives:
///   - Fists: its own bare-hand string (Strike button: Triangle / Y, X key), which also slots into a weapon string.
///   - Weapon feel: how it bends any weapon's string (speed, damage, posture, lunge).
///   - Art: a signature move (hold Strike, release). In the kit the SECOND style's art is the one on the button, so two
///     styles combine: one shapes the hands, the other gives the art.
///   - A passive.</summary>
public sealed class MartialStyle
{
    public string Id = "", Name = "", Tagline = "", Passive = "", ArtName = "", ArtText = "";
    public StyleMove[] Fists = System.Array.Empty<StyleMove>();
    public StyleMove Art;
    public float WeaponTime = 1f, WeaponDmg = 1f, WeaponPosture = 1f, WeaponLunge;
    /// <summary>Strike damage before the step multiplier (the bare-hand base).</summary>
    public float FistDamage = 10f;
    /// <summary>Unlocked from the start (true) or by a story flag.</summary>
    public string UnlockFlag = "";
}

public static class MartialStyles
{
    static StyleMove M(string name, DamageType t, StrikeLine l, float dmg, float arc, float reach, float time, float posture, float push, float lunge, bool fin = false)
        => new(new MoveStep(name, dmg, arc, reach, time, posture, push, lunge, fin), t, l);

    public static readonly MartialStyle Lantern = new()
    {
        Id = "lantern", Name = "Lantern Hand", Tagline = "Quick, close, relentless. Jabs that find the head.",
        Passive = "Jabs to the head hit a quarter harder. Strings run a touch quicker.",
        Fists = new[]
        {
            M("Snap jab", DamageType.Jab, StrikeLine.High, 0.8f, 0f, 1.0f, 0.7f, 4f, 0f, 0.2f),
            M("Cross", DamageType.Jab, StrikeLine.High, 0.9f, 0f, 1.05f, 0.75f, 5f, 0f, 0.3f),
            M("Hook", DamageType.Slash, StrikeLine.Mid, 1.1f, 70f, 1.0f, 0.85f, 7f, 1f, 0.2f),
            M("Rising knee", DamageType.Blunt, StrikeLine.Mid, 1.5f, 40f, 0.9f, 1.0f, 14f, 4f, 0.5f, true),
        },
        Art = M("Lantern flurry", DamageType.Jab, StrikeLine.High, 0.55f, 30f, 1.1f, 1.6f, 3f, 0f, 0.6f, true),
        ArtName = "Lantern flurry", ArtText = "Five jabs in a breath. Each one lands on its own.",
        WeaponTime = 0.9f, WeaponDmg = 0.95f, WeaponPosture = 0.85f, FistDamage = 10f,
    };

    public static readonly MartialStyle River = new()
    {
        Id = "river", Name = "River Step", Tagline = "Give way, then strike the opening. Reach, sweeps and counters.",
        Passive = "For a moment after a dodge or a parry, every blow hits a third harder.",
        Fists = new[]
        {
            M("Spear hand", DamageType.Pierce, StrikeLine.Mid, 0.9f, 0f, 1.25f, 0.85f, 5f, 0f, 0.4f),
            M("Low sweep", DamageType.Slash, StrikeLine.Low, 1.0f, 140f, 1.15f, 0.95f, 10f, 1f, 0.2f),
            M("Turning heel", DamageType.Slash, StrikeLine.High, 1.5f, 200f, 1.2f, 1.15f, 14f, 3f, 0.3f, true),
        },
        Art = M("Wrist breaker", DamageType.Pierce, StrikeLine.Hand, 1.2f, 25f, 1.3f, 0.8f, 12f, 0f, 0.9f, true),
        ArtName = "Wrist breaker", ArtText = "A fast strike at the weapon hand: it stops a swing and weakens the foe's blows for a while.",
        WeaponTime = 1f, WeaponDmg = 1f, WeaponPosture = 1f, WeaponLunge = 0f, FistDamage = 10f,   // the neutral style: weapons keep their own numbers
    };

    public static readonly MartialStyle Stone = new()
    {
        Id = "stone", Name = "Stone Root", Tagline = "Planted feet, heavy hands. Breaks guards and bodies.",
        Passive = "Every blow shakes a guard a third more.",
        Fists = new[]
        {
            M("Palm strike", DamageType.Blunt, StrikeLine.Mid, 1.0f, 0f, 0.95f, 1.0f, 12f, 2f, 0.2f),
            M("Shoulder check", DamageType.Blunt, StrikeLine.Mid, 1.1f, 60f, 0.9f, 1.0f, 16f, 5f, 0.6f),
            M("Hammer fist", DamageType.Blunt, StrikeLine.High, 1.7f, 40f, 1.0f, 1.25f, 26f, 3f, 0.3f, true),
        },
        Art = M("Root throw", DamageType.Blunt, StrikeLine.Mid, 1.4f, 50f, 0.9f, 1.3f, 45f, 9f, 0.4f, true),
        ArtName = "Root throw", ArtText = "Seize and throw: fodder hits the ground, a duelling foe's guard takes a heavy blow.",
        WeaponTime = 1.12f, WeaponDmg = 1.1f, WeaponPosture = 1.3f, FistDamage = 12f,
    };

    public static readonly MartialStyle[] All = { Lantern, River, Stone };
    public static MartialStyle Get(string id) => All.FirstOrDefault(s => s.Id == id) ?? Lantern;

    // ---------------------------------------------------------------- weapon attack types
    /// <summary>The damage type and aim of a weapon's string step (the home type of its family, varied per step).</summary>
    public static (DamageType type, StrikeLine line) WeaponStep(WeaponClass c, int step, bool finisher) => c switch
    {
        WeaponClass.Slash => (DamageType.Slash, finisher ? StrikeLine.High : StrikeLine.Mid),
        WeaponClass.Pierce => (DamageType.Pierce, step == 1 ? StrikeLine.High : StrikeLine.Mid),
        WeaponClass.Jab => finisher ? (DamageType.Pierce, StrikeLine.Mid) : (DamageType.Jab, step == 1 ? StrikeLine.High : StrikeLine.Mid),
        WeaponClass.Blunt => (DamageType.Blunt, step == 0 ? StrikeLine.Mid : StrikeLine.High),
        _ => (DamageType.Blunt, StrikeLine.Mid),
    };

    /// <summary>A charged (held) light or a two-hand heavy: the weapon's second damage type (Dark Souls light / heavy).
    /// Sword: a driving thrust. Spear: a low shaft sweep at the legs. Knife: a wrist cut. Hammer: a crushing overhead to the chest.</summary>
    public static (DamageType type, StrikeLine line) WeaponHeavy(WeaponClass c) => c switch
    {
        WeaponClass.Slash => (DamageType.Pierce, StrikeLine.Mid),
        WeaponClass.Pierce => (DamageType.Blunt, StrikeLine.Low),
        WeaponClass.Jab => (DamageType.Slash, StrikeLine.Hand),
        WeaponClass.Blunt => (DamageType.Blunt, StrikeLine.Mid),
        _ => (DamageType.Blunt, StrikeLine.Mid),
    };

    /// <summary>The weapon families the overhaul plans for (design note; the item list grows from these).</summary>
    public static readonly (string family, WeaponClass cls, string examples)[] Families =
    {
        ("Swords", WeaponClass.Slash, "cleaver, knight's sword, sabre: slash string, thrust heavy"),
        ("Spears", WeaponClass.Pierce, "flechette, boar spear, glaive: pierce string with reach, low sweep heavy"),
        ("Knives", WeaponClass.Jab, "needle, dirk, twin knives: jab string, backstabs, wrist-cut heavy"),
        ("Hammers and clubs", WeaponClass.Blunt, "maul, club, mace (spiked): blunt string, knee-breaker heavy"),
        ("Staff", WeaponClass.Blunt, "quarterstaff: blunt with reach, pairs with River Step"),
        ("Hand wraps", WeaponClass.None, "wraps, studded wraps (spiked): the style's own fists, harder"),
    };
}

/// <summary>The player's kit: the two styles they carry (Sekiro-like loadout, saved in the world state). Primary shapes the
/// hands and every weapon string; secondary gives its art. Down + Strike (D-pad down + Triangle / Y; keyboard B) swaps them.</summary>
public static class Kit
{
    public static event System.Action Changed;
    public static string PrimaryId => WorldState.Get("kit.style.primary", MartialStyles.River.Id);
    public static string SecondaryId => WorldState.Get("kit.style.secondary", MartialStyles.Stone.Id);
    public static MartialStyle Primary => MartialStyles.Get(PrimaryId);
    public static MartialStyle Secondary => MartialStyles.Get(SecondaryId);
    public static int Swaps { get; private set; }

    public static bool Unlocked(MartialStyle s) => string.IsNullOrEmpty(s.UnlockFlag) || WorldState.Has(s.UnlockFlag);
    public static IEnumerable<MartialStyle> Available => MartialStyles.All.Where(Unlocked);

    /// <summary>Put a style in a slot. Putting the other slot's style in swaps the two.</summary>
    public static bool Set(bool primary, string id)
    {
        var s = MartialStyles.All.FirstOrDefault(x => x.Id == id);
        if (s == null || !Unlocked(s)) return false;
        string other = primary ? SecondaryId : PrimaryId;
        string mine = primary ? PrimaryId : SecondaryId;
        if (id == mine) return true;
        if (id == other) { Swap(); return true; }
        WorldState.Set(primary ? "kit.style.primary" : "kit.style.secondary", id);
        Changed?.Invoke();
        return true;
    }

    public static void Swap()
    {
        string a = PrimaryId, b = SecondaryId;
        WorldState.Set("kit.style.primary", b);
        WorldState.Set("kit.style.secondary", a);
        Swaps++;
        Changed?.Invoke();
    }

    /// <summary>Tests and a new game: back to River Step (hands) + Stone Root (art).</summary>
    public static void Reset()
    {
        WorldState.Set("kit.style.primary", MartialStyles.River.Id);
        WorldState.Set("kit.style.secondary", MartialStyles.Stone.Id);
        Changed?.Invoke();
    }
}
