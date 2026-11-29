#nullable enable
namespace VoxelMining;

public readonly record struct MineTick(
    bool Broke,
    bool TooHard,
    bool InventoryFull,
    float Progress,
    VoxelId Mined,
    Int3 Cell)
{
    public static MineTick Idle => new(false, false, false, 0f, VoxelId.Air, default);
}

/// <summary>Hold-to-mine timer. The voxel stays until damage reaches its hardness and the inventory accepts it.</summary>
public sealed class MineSession
{
    public Int3 Cell { get; private set; }
    public bool HasCell { get; private set; }
    public float Damage { get; private set; }
    public float Progress { get; private set; }

    public void Reset()
    {
        HasCell = false;
        Damage = 0f;
        Progress = 0f;
    }

    public MineTick Tick(VoxelGrid grid, Int3? aim, ToolStats tool, Inventory inventory, float dt)
    {
        if (aim is null || !grid.InBounds(aim.Value) || grid.Get(aim.Value) == VoxelId.Air)
        {
            Reset();
            return MineTick.Idle;
        }

        Int3 cell = aim.Value;
        VoxelId id = grid.Get(cell);
        if (!HasCell || Cell != cell)
        {
            HasCell = true;
            Cell = cell;
            Damage = 0f;
            Progress = 0f;
        }

        int hard = Materials.Hardness(id);
        if (hard > tool.HardnessTier)
        {
            Progress = 0f;
            return new MineTick(false, true, false, 0f, VoxelId.Air, cell);
        }

        Damage += tool.MineRate * dt;
        Progress = hard <= 0 ? 1f : System.Math.Clamp(Damage / hard, 0f, 1f);
        if (Damage < hard)
            return new MineTick(false, false, false, Progress, VoxelId.Air, cell);

        if (!inventory.TryAdd(id, 1))
        {
            Progress = 1f;
            Damage = hard;
            return new MineTick(false, false, true, 1f, VoxelId.Air, cell);
        }

        grid.Set(cell, VoxelId.Air);
        Reset();
        return new MineTick(true, false, false, 1f, id, cell);
    }
}
