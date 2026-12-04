using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Art;
using Remiris.UI;

namespace Remiris.Tests;

/// <summary>v9 loot art (DRAFT, art thread 12/04) for the quest thread's loot list: icons with grade and relic rims, the Keepers'
/// weapons and Ysgar's Cleaver as proxy weapons, and body armour worn on a body. Tag: lootart.</summary>
public partial class CoreLoopTest
{
    static readonly string[] LootWeapons = { "cinder_brand", "rime_needle", "linesman_hook_pike", "mercy_oar_blade", "bell_clapper", "listener_staff", "shadow_kings_blade", "ysgar_cleaver" };
    static readonly string[] LootArmour = { "padded_jack", "leather_brigandine", "guard_mail", "scale_hauberk", "chitin_lamellar", "citadel_half_plate", "terrace_gilded_plate",
        "lampwright_coat", "frostbound_mantle", "copper_laced_jack", "tidewrack_coat", "ironroot_ringmail", "warren_felt", "tombward_plate", "korrund_mantle" };
    static readonly string[] LootOther = { "thrall_sludge", "binder_chitin", "hulk_core", "warden_honour_cord", "cult_sigil_ring", "banked_ember", "tuning_fork", "dawn_glass", "hessa_cord", "crystal_chandelier", "star_chart_folio" };

    async Task LootArtTests()
    {
        const string tag = "lootart";
        ReleaseAll();
        // 1. icons for the loot list, and a rim per smith grade plus the relic rim
        var miss = LootWeapons.Concat(LootArmour).Concat(LootOther).Where(i => UiKit.Icon("item:" + i) == null).ToList();
        var rims = UiKit.Grades.Where(g => UiKit.GradeRim(g) == null).ToList();
        var r = UiKit.IconRect("item:ysgar_cleaver", 64, "relic"); bool laid = r.GetNodeOrNull<TextureRect>("GradeRim") != null && UiKit.IconRect("item:padded_jack", 64).GetNodeOrNull("GradeRim") == null;
        r.Free();
        Check(miss.Count == 0 && rims.Count == 0 && laid, "lootart the loot list's weapons, armour, foe materials, trinkets and luxuries have icons, and each smith grade and the relic uniques have their own rim",
            $"miss=[{string.Join(", ", miss.Take(5))}] rims={UiKit.Grades.Length - rims.Count}/{UiKit.Grades.Length} laid={laid}", tag);

        // 2 and 3 need the proxy set unpacked
        bool weapons = true, worn = true; string ws = "no proxy set", wn = "no proxy set";
        if (ProxyArt.On && ProxyArt.Has(ProxyArt.WeaponFile(LootWeapons[0])))
        {
            var bad = new List<string>();
            foreach (var id in LootWeapons)
            {
                var w = ProxyArt.Make(ProxyArt.WeaponFile(id));
                if (w == null || w.FindChild("tip", true, false) == null) bad.Add(id);
                w?.Free();
            }
            weapons = bad.Count == 0; ws = $"bad=[{string.Join(", ", bad)}]";
            // a body (the proxy player) wears each armour: pieces pin to Chest and Spine, a second armour replaces the first, Strip takes it off
            var body = ProxyArt.Make("cast/player.glb");
            if (body != null)
            {
                _main.AddChild(body); await Frames(1);
                var none = LootArmour.Where(a => !ArmourLook.HasModel(a)).ToList();
                int n1 = ArmourLook.Wear(body, "guard_mail"); int n2 = ArmourLook.Wear(body, "korrund_mantle");
                int pieces = CountTagged(body);
                string wornNow = ArmourLook.Worn(body);
                ArmourLook.Strip(body); await Frames(1);
                int after = CountTagged(body);
                worn = none.Count == 0 && n1 >= 3 && n2 >= 3 && pieces == n2 && wornNow == "korrund_mantle" && after == 0;
                wn = $"noModel=[{string.Join(", ", none)}] mail={n1} mantle={n2} pinned={pieces} worn={wornNow} afterStrip={after}";
                body.QueueFree(); await Frames(1);
            }
        }
        Check(weapons, "lootart the seven Keepers' weapons and Ysgar's Cleaver have proxy models with a tip (when the proxy set is unpacked)", ws, tag);
        Check(worn, "lootart every body armour has a worn model; a body wears one at a time (a new one replaces the old) and stripping takes it off (when the proxy set is unpacked)", wn, tag);
        ReleaseAll();
    }

    static int CountTagged(Node n)
    {
        int c = 0;
        foreach (var k in n.GetChildren()) c += (k.HasMeta(ArmourLook.Tag) ? 1 : 0) + CountTagged(k);
        return c;
    }
}
