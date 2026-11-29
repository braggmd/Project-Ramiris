#nullable enable
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VoxelMining;

public static class SaveGame
{
    public static string Write(Inventory inventory, ToolStats tool, IEnumerable<Int3> cleared)
    {
        var culture = CultureInfo.InvariantCulture;
        var text = new StringBuilder();
        text.Append("v1\n");
        text.Append(tool.MineRate.ToString(culture)).Append(' ');
        text.Append(tool.Range.ToString(culture)).Append(' ');
        text.Append(tool.HardnessTier).Append(' ');
        text.Append(tool.SpeedLevel).Append(' ');
        text.Append(tool.RangeLevel).Append(' ');
        text.Append(tool.CapacityLevel).Append(' ');
        text.Append(inventory.Capacity).Append('\n');
        for (int id = 1; id <= 5; id++)
        {
            if (id > 1)
                text.Append(' ');
            text.Append(inventory.Count((VoxelId)id));
        }
        text.Append('\n');
        foreach (Int3 cell in cleared)
            text.Append(cell.X).Append(' ').Append(cell.Y).Append(' ').Append(cell.Z).Append('\n');
        return text.ToString();
    }

    public static bool TryRead(string text, out Inventory inventory, out ToolStats tool, out List<Int3> cleared)
    {
        inventory = new Inventory(Tuning.InventoryCapacity);
        tool = ToolStats.Starter();
        cleared = new List<Int3>();
        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        if (lines.Length < 3 || lines[0] != "v1")
            return false;
        string[] stats = lines[1].Split(' ');
        string[] counts = lines[2].Split(' ');
        if (stats.Length < 7 || counts.Length < 5)
            return false;
        var culture = CultureInfo.InvariantCulture;
        if (!float.TryParse(stats[0], NumberStyles.Float, culture, out float rate))
            return false;
        if (!float.TryParse(stats[1], NumberStyles.Float, culture, out float range))
            return false;
        if (!int.TryParse(stats[2], out int tier) || !int.TryParse(stats[3], out int speed) ||
            !int.TryParse(stats[4], out int rangeLevel) || !int.TryParse(stats[5], out int capLevel) ||
            !int.TryParse(stats[6], out int capacity))
            return false;
        tool.MineRate = rate;
        tool.Range = range;
        tool.HardnessTier = tier;
        tool.SpeedLevel = speed;
        tool.RangeLevel = rangeLevel;
        tool.CapacityLevel = capLevel;
        inventory = new Inventory(capacity);
        for (int i = 0; i < 5; i++)
        {
            if (!int.TryParse(counts[i], out int n))
                return false;
            if (n > 0)
                inventory.TryAdd((VoxelId)(i + 1), n);
        }
        for (int i = 3; i < lines.Length; i++)
        {
            if (lines[i].Length == 0)
                continue;
            string[] xyz = lines[i].Split(' ');
            if (xyz.Length < 3 || !int.TryParse(xyz[0], out int x) || !int.TryParse(xyz[1], out int y) || !int.TryParse(xyz[2], out int z))
                return false;
            cleared.Add(new Int3(x, y, z));
        }
        return true;
    }
}
