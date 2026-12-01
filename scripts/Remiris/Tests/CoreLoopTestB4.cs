using System.Threading.Tasks;
using Godot;
using Remiris.Inventory;
using Remiris.Shared;

namespace Remiris.Tests;

public partial class CoreLoopTest
{
    async Task V75Weight()
    {
        DebugSettings.InfiniteStamina = false;
        P.Stamina.DebugSet(20f);
        await Frames(30);
        float light = P.Stamina.Current - 20f;
        float w0 = P.Inventory.TotalWeight;
        var pile = new Remiris.Items.ItemInstance(new Remiris.Items.ItemDefinition
        {
            Id = "b4_plates",
            Name = "Plates",
            Weight = 20f,
            Size = Vector2I.One,
        });
        bool added = P.Inventory.TryAdd(pile);
        P.Stamina.DebugSet(20f);
        await Frames(30);
        float heavy = P.Stamina.Current - 20f;
        float scale = InventoryComponent.RegenScale(P.Inventory.TotalWeight);
        bool slower = added && P.Inventory.TotalWeight > Constants.InventoryMaxWeight && heavy < light - 0.05f
                      && scale < 0.99f && scale > Constants.WeightOverlimitRegenMult - 0.01f;
        if (added) P.Inventory.Remove(pile);
        P.Stamina.Refill();
        Check(slower,
            "v7.5 B4 Carrying more than 25 kg slows stamina regen. The slowdown is the over-limit tunable",
            $"light={light:0.00} heavy={heavy:0.00} from={w0:0.0} scale={scale:0.00}", "combat");
    }
}
