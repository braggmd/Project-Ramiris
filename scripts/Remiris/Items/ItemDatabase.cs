using Godot;
using System.Collections.Generic;
using Remiris.Shared;

namespace Remiris.Items;

/// <summary>
/// Starter catalog: exactly the 9 defs named in BUILD_CONTEXT §7 ("Starter catalog in ItemDatabase (9 defs)").
/// Doc: ids, display class (Pierce/Jab/Slash/Blunt), faction + polarity tags, "street cleaver = player default".
/// PROTOTYPE: every number. Names are the ids made readable.
/// </summary>
public static class ItemDatabase
{
    static readonly Dictionary<string, ItemDefinition> _defs = new();
    public static IReadOnlyDictionary<string, ItemDefinition> All { get { Initialize(); return _defs; } }

    public const string StreetCleaver = "weapon_street_cleaver";
    public const string GuardFlechette = "weapon_guard_flechette";
    public const string ShadowNeedle = "weapon_shadow_needle";
    public const string IronMaul = "weapon_iron_maul";
    public const string CrystalKinetic = "crystal_kinetic_basic";
    public const string RamirisMax = "crystal_ramiris_max";
    public const string RamirisChild = "crystal_ramiris_child";
    public const string CrystalThermal = "crystal_thermal_basic";
    public const string CrystalResonant = "crystal_resonant_refined";
    public const string EchoVial = "consumable_echo_vial_harmony";
    public const string FestivalSkewers = "consumable_festival_skewers";
    public const string FieldBandage = "consumable_field_bandage";
    // v5.7 (Oriid demo notes): the Remiris Focus item is gone - powers are always equipped, not inventory items.
    public const string GuardBlade = "weapon_kingsguard_shortblade";   // v5.5: taken from the fallen King's Guard before CP1
    public const string DebrisRock = "debris_rock";   // v5.5: loose festival debris the child picks up and throws (carry 3)
    public const string PlateVest = "plate_vest";

    public static ItemDefinition Get(string id) { Initialize(); return _defs[id]; }
    public static ItemInstance Create(string id, int count = 1) => new(Get(id), count);

    public static void Initialize()
    {
        if (_defs.Count > 0) return;
        // --- weapons (doc: class, faction, polarity tag). Street Cleaver keeps the existing 20 dmg so stance numbers don't move.
        Add(new()
        {
            Id = StreetCleaver,
            Name = "Street Cleaver",
            Short = "Cleaver",
            Category = ItemCategory.Weapon,
            Class = WeaponClass.Slash,
            PolarityTag = Polarity.Kinetic,
            Size = new(1, 3),
            Weight = 3.0f,
            Damage = Constants.BaseWeaponDamage,
            SwingTimeMult = 1.0f,
            ReachMult = 1.0f,
            Magnetic = true
        });
        Add(new()
        {
            Id = GuardFlechette,
            Name = "Guard Flechette",
            Short = "Flechette",
            Category = ItemCategory.Weapon,
            Class = WeaponClass.Pierce,
            Faction = "Veiled Flame",
            PolarityTag = Polarity.Luminous,
            Size = new(1, 4),
            Weight = 2.2f,
            Damage = 17f,
            SwingTimeMult = 0.9f,
            ReachMult = 1.25f,
            Magnetic = true
        });
        Add(new()
        {
            Id = ShadowNeedle,
            Name = "Dusk Needle",
            Short = "Needle",
            Category = ItemCategory.Weapon,
            Class = WeaponClass.Jab,
            Faction = "Syndicates",
            PolarityTag = Polarity.Electrostatic,
            Size = new(1, 2),
            Weight = 0.8f,
            Damage = 12f,
            SwingTimeMult = 0.7f,
            ReachMult = 0.85f,
            Magnetic = true
        });
        Add(new()
        {
            Id = IronMaul,
            Name = "Iron Maul",
            Short = "Maul",
            Category = ItemCategory.Weapon,
            Class = WeaponClass.Blunt,
            PolarityTag = Polarity.Gravitational,
            Size = new(2, 3),
            Weight = 6.5f,
            Damage = 32f,
            SwingTimeMult = 1.25f,   // feel pass 12/04: was 1.4 (a 3.5 s string)
            ReachMult = 1.05f,
            TwoHanded = true,
            Magnetic = true
        });
        Add(new() { Id = PlateVest, Name = "Plate vest", Short = "Plate", Category = ItemCategory.Apparel, Weight = 4f, Magnetic = true });
        // --- v5 focus: held in a hand, lets that hand cast (PROTOTYPE size / weight)
        // --- magazines (the three named crystals; no crystal item exists for Electrostatic / Gravitational / Luminous)
        Add(new() { Id = CrystalKinetic, Name = "Kinetic Crystal (basic)", Short = "Kin.", Category = ItemCategory.Magazine, MagazinePolarity = Polarity.Kinetic, Weight = 0.5f });
        Add(new() { Id = CrystalThermal, Name = "Thermal Crystal (basic)", Short = "Therm.", Category = ItemCategory.Magazine, MagazinePolarity = Polarity.Thermal, Weight = 0.5f });
        Add(new()
        {
            Id = CrystalResonant,
            Name = "Resonant Crystal (refined)",
            Short = "Reson.",
            Category = ItemCategory.Magazine,
            MagazinePolarity = Polarity.Resonant,
            Weight = 0.6f,
            MagazineCapacity = Constants.MagazineCapacity * 1.5f
        });
        Add(new()
        {
            Id = RamirisMax,
            Name = "Max Ramiri Crystal",
            Short = "Ramiri+",
            Category = ItemCategory.Magazine,
            Weight = 0.5f,
            KeepsPolarity = true,
            Ramiris = true,
            MagazineCapacity = Constants.RamirisMaxCapacity
        });
        Add(new()
        {
            Id = RamirisChild,
            Name = "Child Ramiri Crystal",
            Short = "Ramiri-",
            Category = ItemCategory.Magazine,
            Weight = 0.4f,
            KeepsPolarity = true,
            Ramiris = true,
            MagazineCapacity = Constants.RamirisChildCapacity
        });
        // --- consumables (W2D1-05: "count drops, effect or log"; effects are PROTOTYPE)
        Add(new()
        {
            Id = EchoVial,
            Name = "Echo Vial (Harmony)",
            Short = "Echo",
            Category = ItemCategory.Consumable,
            Weight = 0.3f,
            MaxStack = 5,
            Effect = ConsumableEffect.RestoreEnergy,
            EffectAmount = 35f
        });
        Add(new()
        {
            Id = FestivalSkewers,
            Name = "Festival Skewers",
            Short = "Skewers",
            Category = ItemCategory.Consumable,
            Weight = 0.4f,
            MaxStack = 5,
            Effect = ConsumableEffect.HealAndStamina,
            EffectAmount = 25f,
            EffectAmount2 = 40f
        });
        Add(new()
        {
            Id = FieldBandage,
            Name = "Field bandage",
            Short = "Bandage",
            Category = ItemCategory.Consumable,
            Weight = 0.2f,
            MaxStack = 5,
            Effect = ConsumableEffect.DelayedHeal,
            EffectAmount = Constants.HealCommitAmount
        });
        AddV55();
        AddLootWeapons();
        foreach (var t in Remiris.Combat.TechWeapons.Defs()) Add(t);   // 12/11 Ramiris tech weapons (Oriid card)
    }

    static void AddV55()
    {   // v5.5 Prologue distraction: existing rubble from the plaza, never created by a power
        Add(new()
        {
            Id = DebrisRock,
            Name = "Loose Rock (debris)",
            Short = "Rock",
            Category = ItemCategory.Ammunition,
            Weight = 0.3f,
            MaxStack = Constants.RockStackMax,
            Usable = true
        });   // v5.7 (Oriid): stack of 10, held in a hand slot (kid and adults)
        // the kid's only weapon in the Festival run (Dark Cloud 2-style: taken, then a short combat + block tutorial)
        Add(new()
        {
            Id = GuardBlade,
            Name = "Knight's Sword",
            Short = "Sword",
            Category = ItemCategory.Weapon,
            Class = WeaponClass.Slash,
            Size = new(1, 2),
            Weight = 0.9f,
            Damage = Remiris.AI.StealthTuning.BladeDamage,
            Magnetic = true
        });
    }

    static void Add(ItemDefinition d) { d.Name = Remiris.Systems.ItemText.Name(d.Id, d.Name); _defs[d.Id] = d; }
    public static bool Has(string id) { Initialize(); return id != null && _defs.ContainsKey(id); }

    /// <summary>[DRAFT - Claude] quests thread 12/04: the loot weapons (labyrinth Keepers' weapons, Ysgar's cleaver) get a twin
    /// here with the same id, so the pack can put one in hand and the smith grades it under that id. A Keeper's weapon hits a
    /// quarter harder than the shop weapon of its family (one-handed, even the blunt ones); a heavy one swings slower.</summary>
    static void AddLootWeapons()
    {
        foreach (var d in Remiris.Systems.Items.Defs.Values)
        {
            if (!d.FromLoot || d.Kind != "weapon" || _defs.ContainsKey(d.Id)) continue;
            var (cls, dmg, size) = d.Family switch
            {
                "pierce" => (WeaponClass.Pierce, 21f, new Vector2I(1, 4)),
                "jab" => (WeaponClass.Jab, 15f, new Vector2I(1, 2)),
                "blunt" => (WeaponClass.Blunt, 30f, new Vector2I(1, 3)),
                _ => (WeaponClass.Slash, 25f, new Vector2I(1, 3)),
            };
            bool heavy = d.Weight >= 4f;
            Add(new()
            {
                Id = d.Id, Name = d.Name, Short = d.Name.Split(' ')[^1], Category = ItemCategory.Weapon, Class = cls, Size = size,
                Weight = d.Weight, Damage = heavy ? dmg * 1.2f : dmg, SwingTimeMult = heavy ? 1.2f : 1f, ReachMult = d.Family == "pierce" ? 1.2f : 1f,
                Magnetic = d.Family != "blunt",
            });
        }
    }
}
