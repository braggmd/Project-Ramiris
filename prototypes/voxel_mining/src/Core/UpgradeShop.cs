#nullable enable
using System.Collections.Generic;

namespace VoxelMining;

public enum UpgradeId
{
    Speed,
    Range,
    Hardness,
    Capacity,
}

public static class UpgradeShop
{
    public static int Level(UpgradeId id, ToolStats tool) => id switch
    {
        UpgradeId.Speed => tool.SpeedLevel,
        UpgradeId.Range => tool.RangeLevel,
        UpgradeId.Hardness => tool.HardnessTier - Tuning.StartHardness,
        UpgradeId.Capacity => tool.CapacityLevel,
        _ => 0,
    };

    public static int MaxLevel(UpgradeId id) => id switch
    {
        UpgradeId.Speed => 5,
        UpgradeId.Range => 4,
        UpgradeId.Hardness => 3,
        UpgradeId.Capacity => 4,
        _ => 0,
    };

    public static string Name(UpgradeId id) => id switch
    {
        UpgradeId.Speed => "Mining speed",
        UpgradeId.Range => "Range",
        UpgradeId.Hardness => "Hardness tier",
        UpgradeId.Capacity => "Pack size",
        _ => id.ToString(),
    };

    public static IReadOnlyList<(VoxelId id, int n)> Cost(UpgradeId id, int nextLevel) => id switch
    {
        UpgradeId.Speed => new[] { (VoxelId.Rock, 4 + nextLevel * 2) },
        UpgradeId.Range => new[] { (VoxelId.Copper, 2 + nextLevel) },
        UpgradeId.Hardness => nextLevel switch
        {
            1 => new[] { (VoxelId.Copper, 6) },
            2 => new[] { (VoxelId.Iron, 6) },
            _ => new[] { (VoxelId.Gold, 4), (VoxelId.Iron, 4) },
        },
        UpgradeId.Capacity => new[] { (VoxelId.Rock, 6 + nextLevel * 2) },
        _ => System.Array.Empty<(VoxelId, int)>(),
    };

    public static int MaxToolTier => Tuning.StartHardness + MaxLevel(UpgradeId.Hardness);

    public static int CreditCost(UpgradeId id, int nextLevel) => id switch
    {
        UpgradeId.Speed => 6 + nextLevel * 4,
        UpgradeId.Range => 8 + nextLevel * 4,
        UpgradeId.Hardness => 12 + nextLevel * 10,
        UpgradeId.Capacity => 8 + nextLevel * 4,
        _ => 0,
    };

    public static string HardnessSummary(ToolStats tool) =>
        "upgrades " + Level(UpgradeId.Hardness, tool) + "/" + MaxLevel(UpgradeId.Hardness) +
        "  tool tier " + tool.HardnessTier + "/" + MaxToolTier;

    public static bool TrySpendCredits(UpgradeId id, int credits, out int remaining, ToolStats tool, Inventory inventory)
    {
        remaining = credits;
        int level = Level(id, tool);
        if (level >= MaxLevel(id))
            return false;
        int cost = CreditCost(id, level + 1);
        if (credits < cost)
            return false;
        remaining = credits - cost;
        Apply(id, tool, inventory);
        return true;
    }

    public static string CostLabel(UpgradeId id, ToolStats tool)
    {
        int level = Level(id, tool);
        if (level >= MaxLevel(id))
            return "max";
        var cost = Cost(id, level + 1);
        string text = "";
        for (int i = 0; i < cost.Count; i++)
        {
            if (i > 0)
                text += ", ";
            text += cost[i].n + " " + Materials.Name(cost[i].id);
        }
        return text;
    }

    public static bool TryBuy(UpgradeId id, Inventory inventory, ToolStats tool)
    {
        int level = Level(id, tool);
        if (level >= MaxLevel(id))
            return false;
        IReadOnlyList<(VoxelId id, int n)> cost = Cost(id, level + 1);
        if (!inventory.CanAfford(cost))
            return false;
        for (int i = 0; i < cost.Count; i++)
        {
            if (!inventory.TryConsume(cost[i].id, cost[i].n))
                return false;
        }
        Apply(id, tool, inventory);
        return true;
    }

    static void Apply(UpgradeId id, ToolStats tool, Inventory inventory)
    {
        switch (id)
        {
            case UpgradeId.Speed:
                tool.SpeedLevel++;
                tool.MineRate += 0.75f;
                break;
            case UpgradeId.Range:
                tool.RangeLevel++;
                tool.Range += 1.5f;
                break;
            case UpgradeId.Hardness:
                tool.HardnessTier++;
                break;
            case UpgradeId.Capacity:
                tool.CapacityLevel++;
                inventory.Capacity += 12;
                break;
        }
    }
}
