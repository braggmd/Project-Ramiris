using System.Collections.Generic;
using System.Linq;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] quests thread 12/04: what the pack page does with gear. Body armour from the pack is worn
/// (one body slot a seat; it stays in the pack, it can't be sold while worn); a loot weapon goes from the pack into the
/// hands' grid (its twin in ItemDatabase, same id) so it can be wielded and taken to the smith.</summary>
public static class PackGear
{
    public static bool IsBody(string id) => Items.Get(id) is { Slot: "body" };
    public static bool IsLootWeapon(string id) => Items.Get(id) is { Kind: "weapon", FromLoot: true } && Remiris.Items.ItemDatabase.Has(id);

    /// <summary>"" on success, else why not.</summary>
    public static string Wear(string id, int seat = 0)
    {
        if (!IsBody(id)) return "That isn't worn on the body.";
        if (!Items.Has(id)) return "You don't carry it.";
        if (Growth.WornOf(seat) == id) { Growth.Wear("", seat); return ""; }   // wearing it already: take it off
        Growth.Wear(id, seat);
        return "";
    }

    /// <summary>Seats wearing this armour now.</summary>
    public static IEnumerable<int> WornBy(string id) => new[] { 0, 1 }.Where(s => !string.IsNullOrEmpty(id) && Growth.WornOf(s) == id);

    /// <summary>True when selling one would leave a worn armour with no body under it.</summary>
    public static bool HeldByWear(string id) { int worn = WornBy(id).Count(); return worn > 0 && worn >= Items.Count(id); }

    /// <summary>Move a loot weapon from the pack to the hands' grid. "" on success, else why not.</summary>
    public static string TakeInHand(Remiris.Inventory.InventoryComponent inv, string id)
    {
        if (inv == null) return "No hands to hold it.";
        if (!IsLootWeapon(id)) return "That isn't held.";
        if (!Items.Take(id, 1)) return "You don't carry it.";
        if (inv.TryAdd(Remiris.Items.ItemDatabase.Create(id))) return "";
        Items.Give(id, 1);
        return "No room in your hands' kit.";
    }
}
