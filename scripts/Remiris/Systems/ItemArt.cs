using System;

namespace Remiris.Systems;

/// <summary>[DRAFT - Claude] quests thread 12/04: the hook the pages use to show an item's icon, so the pack, the merchant's
/// counter and the smith can show the art thread's icons (UiKit.IconRect, with the grade's rim) without this code needing
/// that patch. Empty until the art glue binds <see cref="Icon"/>; with nothing bound the pages show text only.
/// Grades: the smith's grade names in lower case (plain .. storied) for weapons and armour, "relic" for the labyrinth and
/// captain uniques, none for everything else.</summary>
public static class ItemArt
{
    /// <summary>(item id, size in px, grade or null) -> an icon control. Glue: UiKit.IconRect("item:" + id, size, grade).</summary>
    public static Func<string, float, string, Godot.Control> Icon;

    public static bool Graded(Items.Def d) => d != null && (d.Kind is "weapon" or "armour" || d.Slot == "body");

    public static string GradeOf(string id)
    {
        var d = Items.Get(id);
        if (d == null)   // a hands' grid item (weapon_street_cleaver, plate_vest): graded by the smith under its own id
            return Remiris.Items.ItemDatabase.Has(id) && Smith.Upgradable(Remiris.Items.ItemDatabase.Get(id)) ? Smith.GradeName(Smith.Grade(id)).ToLowerInvariant() : null;
        Loot.Ensure();
        if (d.Source.StartsWith("labyrinth") || Loot.Captains.ContainsValue(id)) return "relic";
        return Graded(d) ? Smith.GradeName(Smith.Grade(id)).ToLowerInvariant() : null;
    }

    /// <summary>The icon for an item, or null when no art is bound or the item is unknown.</summary>
    public static Godot.Control Make(string id, float size)
    {
        if (Icon == null || string.IsNullOrEmpty(id)) return null;
        try { return Icon(id, size, GradeOf(id)); } catch (Exception) { return null; }
    }
}
