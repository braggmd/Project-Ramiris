#nullable enable
namespace VoxelMining;

public static class Market
{
    public static int Value(VoxelId id) => id switch
    {
        VoxelId.Rock => 1,
        VoxelId.Copper => 3,
        VoxelId.Iron => 8,
        VoxelId.Gold => 20,
        VoxelId.Crystal => 50,
        _ => 0,
    };

    public static int Quote(Inventory inventory)
    {
        int credits = 0;
        for (int id = 1; id <= 5; id++)
            credits += inventory.Count((VoxelId)id) * Value((VoxelId)id);
        return credits;
    }

    public static int DepositAll(Inventory inventory)
    {
        int credits = 0;
        for (int id = 1; id <= 5; id++)
        {
            var ore = (VoxelId)id;
            int n = inventory.Count(ore);
            if (n <= 0)
                continue;
            if (inventory.TryConsume(ore, n))
                credits += n * Value(ore);
        }
        return credits;
    }
}
