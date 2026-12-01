#nullable enable
using System.Collections.Generic;

namespace VoxelMining;

public readonly record struct VoxelBox(int X, int Y, int Z, int SizeX, int SizeY, int SizeZ);

/// <summary>Greedy solid boxes for convex collision on a rigid debris piece.</summary>
public static class BoxBuilder
{
    public static List<VoxelBox> Build(VoxelGrid grid)
    {
        var used = new bool[grid.SizeX, grid.SizeY, grid.SizeZ];
        var boxes = new List<VoxelBox>();
        for (int z = 0; z < grid.SizeZ; z++)
        {
            for (int y = 0; y < grid.SizeY; y++)
            {
                for (int x = 0; x < grid.SizeX; x++)
                {
                    if (used[x, y, z] || grid.Get(x, y, z) == VoxelId.Air)
                        continue;
                    int w = 1;
                    while (x + w < grid.SizeX && !used[x + w, y, z] && grid.Get(x + w, y, z) != VoxelId.Air)
                        w++;
                    int h = 1;
                    while (y + h < grid.SizeY && RowFree(grid, used, x, y + h, z, w))
                        h++;
                    int d = 1;
                    while (z + d < grid.SizeZ && SliceFree(grid, used, x, y, z + d, w, h))
                        d++;
                    for (int dz = 0; dz < d; dz++)
                    {
                        for (int dy = 0; dy < h; dy++)
                        {
                            for (int dx = 0; dx < w; dx++)
                                used[x + dx, y + dy, z + dz] = true;
                        }
                    }
                    boxes.Add(new VoxelBox(x, y, z, w, h, d));
                }
            }
        }
        return boxes;
    }

    static bool RowFree(VoxelGrid grid, bool[,,] used, int x, int y, int z, int w)
    {
        for (int dx = 0; dx < w; dx++)
        {
            if (used[x + dx, y, z] || grid.Get(x + dx, y, z) == VoxelId.Air)
                return false;
        }
        return true;
    }

    static bool SliceFree(VoxelGrid grid, bool[,,] used, int x, int y, int z, int w, int h)
    {
        for (int dy = 0; dy < h; dy++)
        {
            if (!RowFree(grid, used, x, y + dy, z, w))
                return false;
        }
        return true;
    }
}
