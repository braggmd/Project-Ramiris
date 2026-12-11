using Godot;
using Remiris.Shared;

namespace Remiris.Items;

// BUILD_CONTEXT §7: categories exist as enums for the full design set. Only the three with starter rows are used here;
// the rest are listed so the enum matches the doc, with no rows behind them (no fake master list).
// v5.7 (Oriid demo notes): no Focus category - powers are not items (the inventory holds weapons + items only).
public enum ItemCategory { Weapon, Magazine, Consumable, Apparel, Accessory, Ammunition, ScholarlyArtifact, ExoticTradeGood, FactionToken, TechWeapon }   // 12/11 TechWeapon: Ramiris crystal-tech ranged weapons (Combat/TechWeapons.cs)

// BUILD_CONTEXT §7 starter weapons: Pierce, Jab, Slash, Blunt.
public enum WeaponClass { None, Slash, Pierce, Jab, Blunt }

public enum ConsumableEffect { None, RestoreEnergy, HealAndStamina, DelayedHeal }

/// <summary>
/// Static item data (old Items/ItemDefinition). Ids, names, category, weapon class, faction and polarity tag come from
/// BUILD_CONTEXT §7. Every number here (size, weight, damage, swing, reach, stack, effect amounts) is PROTOTYPE:
/// the docs do not give item stats.
/// </summary>
public sealed class ItemDefinition
{
    public string Id = "";
    public string Name = "";
    public string Short = "";            // label on the grid tile
    public ItemCategory Category;
    public Vector2I Size = Vector2I.One; // grid cells (w, h) — PROTOTYPE
    public float Weight;                 // kg per unit — PROTOTYPE
    public int MaxStack = 1;             // PROTOTYPE
    // weapons
    public WeaponClass Class;
    public string Faction = "";          // doc tag (e.g. "Veiled Flame")
    public Polarity? PolarityTag;        // doc tag on weapons; meaning not specified (display only)
    public float Damage;                 // base damage before stance multiplier — PROTOTYPE
    public float SwingTimeMult = 1f;     // × stance swing duration — PROTOTYPE
    public float ReachMult = 1f;         // × stance reach — PROTOTYPE
    public bool TwoHanded;               // v5.7: a HEAVY weapon (Iron Maul) - can be held Loose (poorly) or Tight; no longer fills both hands on its own
    /// <summary>Metal. Volt can pull it, and a weapon or suit of armor can be stripped.</summary>
    public bool Magnetic;
    /// <summary>v5.7: a usable item that goes in a hand slot (rocks: hold the trigger to aim, release to throw).</summary>
    public bool Usable;
    public bool Holdable => Category is ItemCategory.Weapon or ItemCategory.TechWeapon || Usable;
    // magazines
    public Polarity MagazinePolarity;
    public float MagazineCapacity = Constants.MagazineCapacity;
    /// <summary>Equipping this crystal does not change the hand's power.</summary>
    public bool KeepsPolarity;
    /// <summary>This crystal sets Remiris energy capacity instead of a polarity magazine.</summary>
    public bool Ramiris;
    // consumables
    public ConsumableEffect Effect;
    public float EffectAmount;
    public float EffectAmount2;

    /// <summary>v9 co-op Trade: this item can't be handed to the other player (keepsakes, bound gear).</summary>
    public bool NoTrade;

    public bool Stackable => MaxStack > 1;
}

/// <summary>A carried stack / item (old Items/ItemInstance). RefCounted so it can travel as Godot drag data.</summary>
public partial class ItemInstance : RefCounted
{
    public ItemDefinition Def { get; private set; }
    public int Count { get; set; } = 1;
    public float Charge { get; set; }   // magazines only
    /// <summary>Grid footprint swapped. Square items ignore this.</summary>
    public bool Rotated { get; set; }
    public Vector2I Footprint => Rotated && Def.Size.X != Def.Size.Y ? new Vector2I(Def.Size.Y, Def.Size.X) : Def.Size;

    public ItemInstance() { }
    public ItemInstance(ItemDefinition def, int count = 1)
    {
        Def = def; Count = count;
        if (def.Category is ItemCategory.Magazine or ItemCategory.TechWeapon) Charge = def.MagazineCapacity;   // a tech weapon's crystal cell starts full
    }
    public float Weight => Def.Weight * Count;
    public override string ToString() => Count > 1 ? $"{Def.Name} x{Count}" : Def.Name;
}
