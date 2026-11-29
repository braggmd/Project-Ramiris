#nullable enable
namespace VoxelMining;

public sealed class ToolStats
{
    public float MineRate { get; set; } = Tuning.MineRate;
    public float Range { get; set; } = Tuning.MineRange;
    public int HardnessTier { get; set; } = Tuning.StartHardness;
    public int SpeedLevel { get; set; }
    public int RangeLevel { get; set; }
    public int CapacityLevel { get; set; }

    public static ToolStats Starter() => new();

    public ToolStats Clone() => new()
    {
        MineRate = MineRate,
        Range = Range,
        HardnessTier = HardnessTier,
        SpeedLevel = SpeedLevel,
        RangeLevel = RangeLevel,
        CapacityLevel = CapacityLevel,
    };
}
