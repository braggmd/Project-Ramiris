using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.Inventory;

/// <summary>v5: two hand slots (weapon or Remiris focus each; a two-handed weapon fills both) + the crystal magazine.</summary>
public enum EquipSlot { LeftHand, RightHand, Magazine }

/// <summary>
/// Grid + weight + equip weapon/magazine (BUILD_CONTEXT §7; IMPLEMENTATION "InventoryComponent.cs Grid + weight + equip").
/// The original component's source is not on disk, so this rebuilds the described model:
///   8×6 cells (ALPHA_SPRINT W2D1-01), items occupy w×h rectangles. Above 25 kg stamina regen slows. 50 kg is refused.
///   Weapon + Magazine equip slots (W2D1-02). Equipped items count toward weight. Max weight is PROTOTYPE.
/// </summary>
public partial class InventoryComponent : Node
{
    [Export] public int Cols = 8;
    [Export] public int Rows = 6;
    [Export] public float MaxWeight = Constants.InventoryMaxWeight;

    public sealed class Placed { public ItemInstance Item; public Vector2I Pos; public Rect2I Rect => new(Pos, Item.Footprint); }

    readonly List<Placed> _items = new();
    public IReadOnlyList<Placed> Items => _items;
    public ItemInstance LeftHand { get; private set; }
    public ItemInstance RightHand { get; private set; }
    public ItemInstance EquippedMagazine { get; private set; }
    /// <summary>The melee weapon in hand (left hand first). Melee follows whichever hand holds it.</summary>
    public ItemInstance EquippedWeapon => IsWeapon(LeftHand) ? LeftHand : IsWeapon(RightHand) ? RightHand : null;
    public EquipSlot? WeaponHand => IsWeapon(LeftHand) ? EquipSlot.LeftHand : IsWeapon(RightHand) ? EquipSlot.RightHand : null;
    public bool TwoHandedEquipped => LeftHand != null && LeftHand == RightHand;
    /// <summary>v5.7 (Oriid): hold B / Q + a trigger = two-hand that hand's weapon (Tight). The other hand's item is
    /// stashed on the player (not the grid) and comes back when you go Loose again.</summary>
    public ItemInstance Stashed { get; private set; }
    public EquipSlot? TwoHandFrom { get; private set; }
    public int TwoHandToggles { get; private set; }
    public bool TwoHand(EquipSlot hand)
    {
        if (hand == EquipSlot.Magazine) return false;
        var other = hand == EquipSlot.LeftHand ? EquipSlot.RightHand : EquipSlot.LeftHand;
        var w0 = EquippedWeapon;
        if (TwoHandedEquipped)
        {
            var from = TwoHandFrom ?? hand;
            // The other hand's chord switches to the stashed weapon. The same hand's chord goes Loose.
            if (hand != from && IsWeapon(Stashed))
            {
                var previous = LeftHand;
                var next = Stashed;
                Stashed = previous;
                TwoHandFrom = hand;
                LeftHand = RightHand = next;
                TwoHandToggles++;
                Bump(); FireHands(w0); return true;
            }
            var w = LeftHand;
            SetHand(from, w);
            SetHand(from == EquipSlot.LeftHand ? EquipSlot.RightHand : EquipSlot.LeftHand, Stashed);
            Stashed = null; TwoHandFrom = null; TwoHandToggles++;
            Bump(); FireHands(w0); return true;
        }
        var weapon = Equipped(hand);
        if (!IsWeapon(weapon)) return Fail("No weapon in that hand to two-hand");
        Stashed = Equipped(other);
        TwoHandFrom = hand;
        LeftHand = RightHand = weapon;
        TwoHandToggles++;
        Bump(); FireHands(w0); return true;
    }
    void DropStashFor(ItemInstance i)
    {   // the two-handed weapon left the hands: the stash goes back to its hand
        if (Stashed == null && TwoHandFrom == null) return;
        var from = TwoHandFrom ?? EquipSlot.LeftHand;
        var otherHand = from == EquipSlot.LeftHand ? EquipSlot.RightHand : EquipSlot.LeftHand;
        if (Equipped(otherHand) == null) SetHand(otherHand, Stashed);
        else if (Stashed != null) { var pos = FirstFit(Stashed); if (pos != null) _items.Add(new Placed { Item = Stashed, Pos = pos.Value }); }
        Stashed = null; TwoHandFrom = null;
    }
    static bool IsWeapon(ItemInstance i) => i?.Def.Category == ItemCategory.Weapon;
    public event Action HandsChanged;
    public string LastFail { get; private set; } = "";
    public int Version { get; private set; }

    public event Action Changed;
    public event Action<ItemInstance> WeaponChanged;
    public event Action<ItemInstance> MagazineChanged;
    public event Action<ItemInstance, string> ConsumableUsed;   // (item, effect text) — PlayerController applies the effect

    public float TotalWeight => _items.Sum(p => p.Item.Weight) + (LeftHand?.Weight ?? 0f) + (RightHand != LeftHand ? RightHand?.Weight ?? 0f : 0f) + (EquippedMagazine?.Weight ?? 0f) + (Stashed?.Weight ?? 0f);

    /// <summary>1 at or under 25 kg. The tunable floor at 50 kg. Linear between them.</summary>
    public static float RegenScale(float weight)
    {
        float soft = Constants.InventoryMaxWeight;
        float hard = Constants.InventoryHardWeight;
        if (weight <= soft + 0.0001f) return 1f;
        float t = Mathf.Clamp((weight - soft) / Mathf.Max(0.01f, hard - soft), 0f, 1f);
        float floor = Remiris.Tuning.LiveTuning.Get("weight.overlimit_regen_mult", Constants.WeightOverlimitRegenMult);
        return Mathf.Lerp(1f, floor, t);
    }

    public ItemInstance Equipped(EquipSlot s) => s switch { EquipSlot.LeftHand => LeftHand, EquipSlot.RightHand => RightHand, _ => EquippedMagazine };
    /// <summary>v9 front end: the hand a weapon goes to, from the New Game handedness pick (left slot when never picked).</summary>
    public static EquipSlot WeaponSlot => Remiris.Core.GameSettings.Handedness == Remiris.Field.Hand.Right ? EquipSlot.RightHand : EquipSlot.LeftHand;
    public static EquipSlot? SlotFor(ItemInstance i) => i.Def.Category switch
    {
        ItemCategory.Weapon => WeaponSlot,
        ItemCategory.Magazine => EquipSlot.Magazine,
        ItemCategory.TechWeapon => EquipSlot.LeftHand,   // 12/11 tech weapons: the off hand by default, like rocks
        _ => i.Def.Usable ? EquipSlot.LeftHand : null
    };

    public Placed At(Vector2I cell) => _items.FirstOrDefault(p => p.Rect.HasPoint(cell));
    public Placed Find(ItemInstance i) => _items.FirstOrDefault(p => p.Item == i);
    public bool Contains(ItemInstance i) => Find(i) != null || LeftHand == i || RightHand == i || EquippedMagazine == i || Stashed == i;
    /// <summary>Can this item go in this slot? Hands take weapons and foci; the magazine slot takes crystals.</summary>
    public static bool Accepts(EquipSlot slot, ItemInstance i) => slot == EquipSlot.Magazine ? i.Def.Category == ItemCategory.Magazine : i.Def.Holdable;
    /// <summary>Units carried: grid + hands + the two-hand stash (v5.7: rocks / the kid's sword can sit in a hand).</summary>
    public int CountOf(string id) => _items.Where(p => p.Item.Def.Id == id).Sum(p => p.Item.Count)
        + (LeftHand?.Def.Id == id ? LeftHand.Count : 0) + (RightHand != LeftHand && RightHand?.Def.Id == id ? RightHand.Count : 0) + (Stashed?.Def.Id == id ? Stashed.Count : 0);
    /// <summary>The hand holding an item with this id (left first), or null.</summary>
    public EquipSlot? HandWith(string id) => LeftHand?.Def.Id == id ? EquipSlot.LeftHand : RightHand?.Def.Id == id ? EquipSlot.RightHand : null;

    public bool CanPlace(ItemInstance i, Vector2I pos, ItemInstance ignore = null)
    {
        var r = new Rect2I(pos, i.Footprint);
        if (pos.X < 0 || pos.Y < 0 || r.End.X > Cols || r.End.Y > Rows) return false;
        return !_items.Any(p => p.Item != ignore && p.Item != i && p.Rect.Intersects(r));
    }

    public Vector2I? FirstFit(ItemInstance i, ItemInstance ignore = null)
    {
        for (int y = 0; y < Rows; y++)
            for (int x = 0; x < Cols; x++)
                if (CanPlace(i, new Vector2I(x, y), ignore)) return new Vector2I(x, y);
        return null;
    }

    /// <summary>Pick up a new item. Refused past max weight or with no room. Stacks merge first.</summary>
    public bool TryAdd(ItemInstance i, Vector2I? at = null)
    {
        if (TotalWeight + i.Weight > Constants.InventoryHardWeight + 0.0001f)
        { LastFail = $"Too heavy: {TotalWeight:0.0} + {i.Weight:0.0} > {Constants.InventoryHardWeight:0.0} kg"; return false; }
        if (i.Def.Stackable && at == null)
        {
            foreach (var p in _items.Where(p => p.Item.Def == i.Def && p.Item.Count < i.Def.MaxStack))
            {
                int move = Math.Min(i.Count, i.Def.MaxStack - p.Item.Count);
                p.Item.Count += move; i.Count -= move;
                if (i.Count == 0) { Bump(); return true; }
            }
        }
        var pos = at ?? FirstFit(i);
        if (pos == null || !CanPlace(i, pos.Value)) { LastFail = $"No room for {i.Def.Name}"; return false; }
        _items.Add(new Placed { Item = i, Pos = pos.Value });
        Bump();
        return true;
    }

    /// <summary>Move a grid item, or drop an equipped item back into the grid at pos.</summary>
    public bool TryMove(ItemInstance i, Vector2I pos)
    {
        if (!CanPlace(i, pos, i)) { LastFail = "Cells occupied"; return false; }
        var p = Find(i);
        if (p != null) { p.Pos = pos; Bump(); return true; }
        if (LeftHand == i || RightHand == i)
        {
            var w0 = EquippedWeapon;
            bool two = TwoHandedEquipped;
            if (LeftHand == i) LeftHand = null;
            if (RightHand == i) RightHand = null;
            if (two) DropStashFor(i);
            _items.Add(new Placed { Item = i, Pos = pos });
            Bump(); FireHands(w0);
            return true;
        }
        if (EquippedMagazine == i) { EquippedMagazine = null; _items.Add(new Placed { Item = i, Pos = pos }); Bump(); MagazineChanged?.Invoke(null); return true; }
        return false;
    }

    /// <summary>v5.5: take one unit of a stack (rock throw). False if none carried.</summary>
    public bool TakeOne(string id)
    {
        if (HandWith(id) is EquipSlot hs)
        {   // v5.7: a stack held in a hand is used first; an empty stack leaves the hand
            var h = Equipped(hs);
            h.Count--;
            if (h.Count <= 0) { var w0 = EquippedWeapon; SetHand(hs, null); Bump(); FireHands(w0); return true; }
            Bump(); return true;
        }
        var p = _items.FirstOrDefault(x => x.Item.Def.Id == id);
        if (p == null) return false;
        p.Item.Count--;
        if (p.Item.Count <= 0) _items.Remove(p);
        Bump(); return true;
    }

    public bool Remove(ItemInstance i)
    {
        var p = Find(i);
        if (p == null) return false;
        _items.Remove(p); Bump(); return true;
    }

    /// <summary>Swap the grid footprint when the item is not square. Fails if the turned shape does not fit.</summary>
    public bool Rotate(ItemInstance i)
    {
        if (i?.Def == null) return Fail("Nothing to rotate");
        if (i.Def.Size.X == i.Def.Size.Y) return Fail("That item does not rotate");
        i.Rotated = !i.Rotated;
        var p = Find(i);
        if (p != null && !CanPlace(i, p.Pos, i)) { i.Rotated = !i.Rotated; return Fail("No room to rotate"); }
        Bump();
        return true;
    }

    /// <summary>Equip into the item's default slot (weapon -> left hand, focus -> right hand, crystal -> magazine).</summary>
    public bool Equip(ItemInstance i) => SlotFor(i) is EquipSlot s ? EquipTo(i, s) : Fail($"{i.Def.Name} can't be equipped");

    bool Fail(string why) { LastFail = why; return false; }

    /// <summary>Equip from the grid into a specific slot. Whatever it displaces is stowed in the freed cells (or the first
    /// fit). A two-handed weapon fills both hands; putting a one-handed item over a two-handed one frees both.</summary>
    public bool EquipTo(ItemInstance i, EquipSlot slot)
    {
        if (!Accepts(slot, i)) return Fail(slot == EquipSlot.Magazine ? $"{i.Def.Name} is not a crystal" : $"{i.Def.Name} can't be held");
        var placed = Find(i);
        if (placed == null && !Contains(i)) return Fail("Not carried");
        if (slot == EquipSlot.Magazine)
        {
            var cur = EquippedMagazine;
            if (cur == i) return true;
            if (!Stow(new[] { cur }, placed, i)) return false;
            EquippedMagazine = i; Bump(); MagazineChanged?.Invoke(i);
            return true;
        }
        var w0 = EquippedWeapon;
        var other = slot == EquipSlot.LeftHand ? EquipSlot.RightHand : EquipSlot.LeftHand;
        // moving an item that is already in the other hand: just swap hands
        // v5.7 (Oriid): equipping always puts the item in ONE hand (Loose). Equipping over a two-handed (Tight) weapon
        // ends the two-hand first (stash back), then replaces.
        if (TwoHandedEquipped && LeftHand != i)
        {
            var tw = LeftHand;
            SetHand(TwoHandFrom == EquipSlot.RightHand ? EquipSlot.LeftHand : EquipSlot.RightHand, null);
            DropStashFor(tw);
        }
        else if (TwoHandedEquipped && LeftHand == i) { TwoHand(TwoHandFrom ?? slot); }
        if (placed == null && Equipped(other) == i)
        {
            var mine = Equipped(slot);
            SetHand(other, mine); SetHand(slot, i);
            Bump(); FireHands(w0); return true;
        }
        var displaced = new List<ItemInstance> { Equipped(slot) };
        displaced = displaced.Where(d => d != null && d != i).Distinct().ToList();
        if (!Stow(displaced.ToArray(), placed, i)) return false;
        foreach (var d in displaced) { if (LeftHand == d) LeftHand = null; if (RightHand == d) RightHand = null; }
        SetHand(slot, i);
        Bump(); FireHands(w0);
        return true;
    }

    void SetHand(EquipSlot hand, ItemInstance i) { if (hand == EquipSlot.LeftHand) LeftHand = i; else RightHand = i; }

    /// <summary>Put displaced items back into the grid: first into the cells the incoming item frees, then anywhere.</summary>
    bool Stow(ItemInstance[] items, Placed freed, ItemInstance incoming)
    {
        var plan = new List<Placed>();
        foreach (var cur in items)
        {
            if (cur == null) continue;
            Vector2I? back = null;
            bool Free(Vector2I pos) => CanPlace(cur, pos, incoming) && plan.All(q => !q.Rect.Intersects(new Rect2I(pos, cur.Footprint)));
            if (freed != null && Free(freed.Pos)) back = freed.Pos;
            for (int y = 0; y < Rows && back == null; y++)
                for (int x = 0; x < Cols && back == null; x++)
                    if (Free(new Vector2I(x, y))) back = new Vector2I(x, y);
            if (back == null) return Fail($"No room to stow {cur.Def.Name}");
            plan.Add(new Placed { Item = cur, Pos = back.Value });
        }
        if (freed != null) _items.Remove(freed);
        _items.AddRange(plan);
        return true;
    }

    void FireHands(ItemInstance weaponBefore)
    {
        HandsChanged?.Invoke();
        if (EquippedWeapon != weaponBefore || true) WeaponChanged?.Invoke(EquippedWeapon);
    }

    /// <summary>Set the starting equipment directly (loadout), without needing it in the grid first.</summary>
    public void ForceEquip(ItemInstance i, EquipSlot? slot = null)
    {
        var s = slot ?? SlotFor(i);
        if (s == EquipSlot.Magazine) { EquippedMagazine = i; MagazineChanged?.Invoke(i); }
        else if (s != null)
        {
            SetHand(s.Value, i);
            HandsChanged?.Invoke(); WeaponChanged?.Invoke(EquippedWeapon);
        }
        Bump();
    }

    public bool Unequip(EquipSlot s)
    {
        var cur = Equipped(s);
        if (cur == null) return false;
        var pos = FirstFit(cur);
        if (pos == null) { LastFail = $"No room to stow {cur.Def.Name}"; return false; }
        return TryMove(cur, pos.Value);
    }

    /// <summary>W2D1-05: use a consumable from the panel. Count drops; the stack vanishes at zero.</summary>
    /// <summary>Non-null reason = item use blocked (Luminous Embodied: you are light, you can't hold anything).</summary>
    public Func<string> UseBlocked;

    public bool Use(ItemInstance i)
    {
        var why = UseBlocked?.Invoke();
        if (!string.IsNullOrEmpty(why)) { LastFail = why; return false; }
        var p = Find(i);
        if (p == null || i.Def.Category != ItemCategory.Consumable) { LastFail = "Not a carried consumable"; return false; }
        if (i.Def.Effect == ConsumableEffect.DelayedHeal) { LastFail = "That heal is a committed use"; return false; }
        i.Count--;
        if (i.Count <= 0) _items.Remove(p);
        Bump();
        ConsumableUsed?.Invoke(i, i.Def.Effect.ToString());
        return true;
    }

    /// <summary>Drop one from a stack at the end of a committed heal. Does not fire the instant-use path.</summary>
    public bool SpendOne(ItemInstance i)
    {
        var p = Find(i);
        if (p == null || i.Count <= 0) return false;
        i.Count--;
        if (i.Count <= 0) _items.Remove(p);
        Bump();
        return true;
    }

    public void Clear() { _items.Clear(); LeftHand = RightHand = null; EquippedMagazine = null; Stashed = null; TwoHandFrom = null; Bump(); }

    void Bump() { Version++; Changed?.Invoke(); }
    /// <summary>v5.7: a held stack changed size in place (rock pickup into the hand).</summary>
    public void Touch() => Bump();

    /// <summary>
    /// Default layout. Doc loadout (BUILD_CONTEXT §7): street cleaver + kinetic magazine + echo vials + festival skewers.
    /// PROTOTYPE: stack sizes (3 vials, 2 skewers), cell positions, and the "test kit" — the other starter weapons and
    /// crystals carried too so the panel has something to swap in this test build.
    /// </summary>
    public void LoadDefault(bool testKit = true)
    {
        Clear();
        // v5.7 (Oriid demo notes): weapon in the LEFT hand (LMB attacks); no focus - powers are always equipped (RMB casts).
        ForceEquip(ItemDatabase.Create(ItemDatabase.StreetCleaver), EquipSlot.LeftHand);
        ForceEquip(ItemDatabase.Create(ItemDatabase.CrystalKinetic));
        TryAdd(ItemDatabase.Create(ItemDatabase.EchoVial, 3), new Vector2I(0, 0));
        TryAdd(ItemDatabase.Create(ItemDatabase.FestivalSkewers, 2), new Vector2I(1, 0));
        if (!testKit) return;
        TryAdd(ItemDatabase.Create(ItemDatabase.CrystalThermal), new Vector2I(2, 0));
        TryAdd(ItemDatabase.Create(ItemDatabase.CrystalResonant), new Vector2I(3, 0));
        TryAdd(ItemDatabase.Create(ItemDatabase.IronMaul), new Vector2I(0, 2));
        TryAdd(ItemDatabase.Create(ItemDatabase.GuardFlechette), new Vector2I(2, 2));
        // Dev sandbox test kit only - NOT a story seed. Oriid K: Sera gets the Shadow Needle at the start of HER Act I,
        // not in the Prologue; the Festival run strips it from the kid (PrologueDirector.StashActIItems). Act I seeds it.
        TryAdd(ItemDatabase.Create(ItemDatabase.ShadowNeedle), new Vector2I(3, 2));
    }

    /// <summary>The same pack as <see cref="LoadDefault()"/>. Kept so older test calls still compile.</summary>
    public void LoadDebugKit() => LoadDefault();
}
