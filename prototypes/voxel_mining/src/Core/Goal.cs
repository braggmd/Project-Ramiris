#nullable enable
namespace VoxelMining;

public static class Goal
{
    public const int IronTier = 3;
    public const int CrystalTier = 5;

    public static bool TierReached(ToolStats tool) => tool.HardnessTier >= IronTier;

    public static bool CrystalMined(Inventory inventory) => inventory.Count(VoxelId.Crystal) > 0;

    public static bool Complete(ToolStats tool, Inventory inventory) =>
        tool.HardnessTier >= CrystalTier && CrystalMined(inventory);

    public static string Line(ToolStats tool, Inventory inventory)
    {
        string tier = TierReached(tool) ? "[x]" : "[ ]";
        string crystal = CrystalMined(inventory) ? "[x]" : "[ ]";
        return "GOAL\n" +
            tier + " Tool tier " + tool.HardnessTier + " / " + IronTier + " (iron)\n" +
            crystal + " Crystal from a core  " + inventory.Count(VoxelId.Crystal) +
            "   (needs tier " + CrystalTier + ")";
    }
}
