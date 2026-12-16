using System.Linq;
using System.Threading.Tasks;
using Godot;
using Remiris.Inventory;
using Remiris.Shared;
using Remiris.Story;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    /// <summary>12/16 audit B4, play-checked: a New Game player never gets a Ramiri crystal, so every power still spent from
    /// its old 30-point element magazine with four shared spares and nothing in the story to refill them. The story now seats
    /// the crystal once the Awakening is behind.</summary>
    async Task RamiriCrystalTests()
    {
        const string tag = "ramiricrystal";
        var inv = P.Inventory; var en = P.Energy;
        bool unl0 = DebugSettings.UnlimitedPowers, god0 = DebugSettings.GodmodePreset;
        DebugSettings.UnlimitedPowers = false; DebugSettings.GodmodePreset = false;
        var mag0 = inv.EquippedMagazine;
        inv.ForceEquip(null, EquipSlot.Magazine);
        en.DebugRefill();
        const float cost = 10f;
        var el = en.MagazinePolarity;

        // ---- the old path: casts stop for good once the magazine and the spares are spent
        int casts = 0;
        for (int i = 0; i < 400; i++)
        {
            en.Restore(1000f);   // the pool itself is never the limit here
            if (en.TrySpend(el, cost)) { casts++; continue; }
            if (!en.InstallMagazine()) break;
        }
        en.Restore(1000f);
        bool capped = !en.CanSpend(el, cost) && en.LastFail.Contains("magazine") && casts < 400;

        // ---- the story's guarantee: a Ramiri crystal in the slot, the same share of the deeper pool, no magazine limit
        int given0 = Campaign.RamiriCrystalsGiven;
        float part0 = en.Energy / en.MaxEnergy;
        bool gave = Campaign.EnsureRamiriCrystal(P);
        await Frames(1);
        bool seated = inv.EquippedMagazine?.Def != null && inv.EquippedMagazine.Def.Ramiris && Campaign.RamiriCrystalsGiven == given0 + 1;
        bool share = Mathf.Abs(en.Energy / en.MaxEnergy - part0) < 0.02f;
        int free = 0;
        for (int i = 0; i < 400; i++) { en.Restore(en.MaxEnergy); if (en.TrySpend(el, cost)) free++; }
        bool again = !Campaign.EnsureRamiriCrystal(P) && Campaign.RamiriCrystalsGiven == given0 + 1
            && inv.Items.Count(x => x.Item?.Def != null && x.Item.Def.Ramiris) == 0;   // not handed out twice
        Check(capped && gave && seated && share && free == 400 && again,
            "Ramiri crystal: without one the old element magazines stop every cast once they and the spares run dry; past the Awakening the story seats a Ramiri crystal (once), keeping the same share of the pool, and casts are limited by the pool alone",
            $"capped={capped} after {casts} casts ('{en.LastFail}') gave={gave} seated={seated} share={share} free={free}/400 again={again}", tag);

        inv.ForceEquip(mag0, EquipSlot.Magazine);
        en.DebugRefill();
        DebugSettings.UnlimitedPowers = unl0; DebugSettings.GodmodePreset = god0;
        await Frames(1);
    }
}
