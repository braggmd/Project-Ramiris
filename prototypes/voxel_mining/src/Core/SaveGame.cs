#nullable enable
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VoxelMining;

public sealed class SavedDebris
{
    public float Px, Py, Pz;
    public float[] Basis { get; set; } = Identity();
    public float Lx, Ly, Lz;
    public float Ax, Ay, Az;
    public bool Sleeping;
    public bool Frozen;
    public VoxelGrid Grid { get; set; } = new(1, 1, 1);

    public static float[] Identity() => new float[] { 1f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f };
}

public static class SaveGame
{
    public static string Write(Inventory inventory, ToolStats tool, IEnumerable<Int3> cleared) =>
        Write(inventory, tool, cleared, new List<SavedDebris>());

    public static string Write(Inventory inventory, ToolStats tool, IEnumerable<Int3> cleared, IReadOnlyList<SavedDebris> debris)
    {
        var culture = CultureInfo.InvariantCulture;
        var text = new StringBuilder();
        text.Append("v2\n");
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
            text.Append("c ").Append(cell.X).Append(' ').Append(cell.Y).Append(' ').Append(cell.Z).Append('\n');
        text.Append("debris ").Append(debris.Count).Append('\n');
        for (int i = 0; i < debris.Count; i++)
            AppendDebris(text, debris[i], culture);
        return text.ToString();
    }

    public static bool TryRead(string text, out Inventory inventory, out ToolStats tool, out List<Int3> cleared) =>
        TryRead(text, out inventory, out tool, out cleared, out _);

    public static bool TryRead(string text, out Inventory inventory, out ToolStats tool, out List<Int3> cleared, out List<SavedDebris> debris)
    {
        inventory = new Inventory(Tuning.InventoryCapacity);
        tool = ToolStats.Starter();
        cleared = new List<Int3>();
        debris = new List<SavedDebris>();
        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        if (lines.Length < 3 || (lines[0] != "v1" && lines[0] != "v2"))
            return false;
        if (!ParseStats(lines[1], lines[2], out tool, out inventory))
            return false;
        int i = 3;
        if (lines[0] == "v1")
        {
            for (; i < lines.Length; i++)
            {
                if (lines[i].Length == 0)
                    continue;
                if (!ParseCell(lines[i], out Int3 cell))
                    return false;
                cleared.Add(cell);
            }
            return true;
        }
        for (; i < lines.Length; i++)
        {
            if (lines[i].Length == 0)
                continue;
            if (lines[i].StartsWith("debris ", System.StringComparison.Ordinal))
            {
                if (!int.TryParse(lines[i].Substring(7), out int count) || count < 0)
                    return false;
                i++;
                for (int n = 0; n < count; n++)
                {
                    if (i >= lines.Length || !ParseDebris(lines, ref i, out SavedDebris body))
                        return false;
                    debris.Add(body);
                }
                return true;
            }
            if (!lines[i].StartsWith("c ", System.StringComparison.Ordinal) || !ParseCell(lines[i].Substring(2), out Int3 cell))
                return false;
            cleared.Add(cell);
        }
        return true;
    }

    static void AppendDebris(StringBuilder text, SavedDebris body, CultureInfo culture)
    {
        text.Append(F(body.Px, culture)).Append(' ').Append(F(body.Py, culture)).Append(' ').Append(F(body.Pz, culture));
        for (int i = 0; i < 9; i++)
            text.Append(' ').Append(F(body.Basis[i], culture));
        text.Append(' ').Append(F(body.Lx, culture)).Append(' ').Append(F(body.Ly, culture)).Append(' ').Append(F(body.Lz, culture));
        text.Append(' ').Append(F(body.Ax, culture)).Append(' ').Append(F(body.Ay, culture)).Append(' ').Append(F(body.Az, culture));
        text.Append(' ').Append(body.Sleeping ? 1 : 0).Append(' ').Append(body.Frozen ? 1 : 0).Append('\n');
        var solids = new List<Int3>();
        var ids = new List<byte>();
        for (int z = 0; z < body.Grid.SizeZ; z++)
        {
            for (int y = 0; y < body.Grid.SizeY; y++)
            {
                for (int x = 0; x < body.Grid.SizeX; x++)
                {
                    VoxelId id = body.Grid.Get(x, y, z);
                    if (id == VoxelId.Air)
                        continue;
                    solids.Add(new Int3(x, y, z));
                    ids.Add((byte)id);
                }
            }
        }
        text.Append(body.Grid.SizeX).Append(' ').Append(body.Grid.SizeY).Append(' ').Append(body.Grid.SizeZ).Append(' ').Append(solids.Count).Append('\n');
        for (int i = 0; i < solids.Count; i++)
            text.Append(solids[i].X).Append(' ').Append(solids[i].Y).Append(' ').Append(solids[i].Z).Append(' ').Append(ids[i]).Append('\n');
    }

    static bool ParseDebris(string[] lines, ref int i, out SavedDebris body)
    {
        body = new SavedDebris();
        if (i >= lines.Length)
            return false;
        string[] head = lines[i].Split(' ');
        i++;
        if (head.Length < 20)
            return false;
        var culture = CultureInfo.InvariantCulture;
        if (!F(head[0], culture, out body.Px) || !F(head[1], culture, out body.Py) || !F(head[2], culture, out body.Pz))
            return false;
        body.Basis = new float[9];
        for (int b = 0; b < 9; b++)
        {
            if (!F(head[3 + b], culture, out body.Basis[b]))
                return false;
        }
        if (!F(head[12], culture, out body.Lx) || !F(head[13], culture, out body.Ly) || !F(head[14], culture, out body.Lz))
            return false;
        if (!F(head[15], culture, out body.Ax) || !F(head[16], culture, out body.Ay) || !F(head[17], culture, out body.Az))
            return false;
        body.Sleeping = head[18] == "1";
        body.Frozen = head[19] == "1";
        if (i >= lines.Length)
            return false;
        string[] size = lines[i].Split(' ');
        i++;
        if (size.Length < 4 || !int.TryParse(size[0], out int sx) || !int.TryParse(size[1], out int sy) ||
            !int.TryParse(size[2], out int sz) || !int.TryParse(size[3], out int count))
            return false;
        if (sx < 1 || sy < 1 || sz < 1 || count < 0)
            return false;
        body.Grid = new VoxelGrid(sx, sy, sz);
        for (int n = 0; n < count; n++)
        {
            if (i >= lines.Length)
                return false;
            string[] cell = lines[i].Split(' ');
            i++;
            if (cell.Length < 4 || !int.TryParse(cell[0], out int x) || !int.TryParse(cell[1], out int y) ||
                !int.TryParse(cell[2], out int z) || !byte.TryParse(cell[3], out byte id))
                return false;
            body.Grid.Set(x, y, z, (VoxelId)id);
        }
        return true;
    }

    static bool ParseStats(string statsLine, string countsLine, out ToolStats tool, out Inventory inventory)
    {
        tool = ToolStats.Starter();
        inventory = new Inventory(Tuning.InventoryCapacity);
        string[] stats = statsLine.Split(' ');
        string[] counts = countsLine.Split(' ');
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
        return true;
    }

    static bool ParseCell(string line, out Int3 cell)
    {
        cell = default;
        string[] xyz = line.Split(' ');
        if (xyz.Length < 3 || !int.TryParse(xyz[0], out int x) || !int.TryParse(xyz[1], out int y) || !int.TryParse(xyz[2], out int z))
            return false;
        cell = new Int3(x, y, z);
        return true;
    }

    static string F(float value, CultureInfo culture) => value.ToString("R", culture);

    static bool F(string text, CultureInfo culture, out float value) =>
        float.TryParse(text, NumberStyles.Float, culture, out value);
}
