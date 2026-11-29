#nullable enable
using System.Collections.Generic;

namespace VoxelMining;

/// <summary>
/// 6-connected flood fill. Voxel data stays the truth. An island with no anchor is detached
/// and can become its own rigid piece.
/// </summary>
public static class Connectivity
{
    static readonly Int3[] Neighbors =
    {
        new(1, 0, 0), new(-1, 0, 0),
        new(0, 1, 0), new(0, -1, 0),
        new(0, 0, 1), new(0, 0, -1),
    };

    public static List<List<Int3>> FindDetached(VoxelGrid grid, Int3 removed, HashSet<Int3> anchors)
    {
        var visited = new bool[grid.SizeX, grid.SizeY, grid.SizeZ];
        var detached = new List<List<Int3>>();
        for (int i = 0; i < Neighbors.Length; i++)
        {
            Int3 seed = removed + Neighbors[i];
            if (!grid.InBounds(seed) || grid.Get(seed) == VoxelId.Air)
                continue;
            if (visited[seed.X, seed.Y, seed.Z])
                continue;
            List<Int3> component = Flood(grid, seed, visited);
            bool anchored = false;
            for (int c = 0; c < component.Count; c++)
            {
                if (anchors.Contains(component[c]))
                {
                    anchored = true;
                    break;
                }
            }
            if (!anchored)
                detached.Add(component);
        }
        return detached;
    }

    public static List<List<Int3>> AllComponents(VoxelGrid grid)
    {
        var visited = new bool[grid.SizeX, grid.SizeY, grid.SizeZ];
        var components = new List<List<Int3>>();
        for (int z = 0; z < grid.SizeZ; z++)
        {
            for (int y = 0; y < grid.SizeY; y++)
            {
                for (int x = 0; x < grid.SizeX; x++)
                {
                    if (visited[x, y, z] || grid.Get(x, y, z) == VoxelId.Air)
                        continue;
                    components.Add(Flood(grid, new Int3(x, y, z), visited));
                }
            }
        }
        return components;
    }

    static List<Int3> Flood(VoxelGrid grid, Int3 start, bool[,,] visited)
    {
        var list = new List<Int3>();
        var stack = new Stack<Int3>();
        stack.Push(start);
        visited[start.X, start.Y, start.Z] = true;
        while (stack.Count > 0)
        {
            Int3 p = stack.Pop();
            list.Add(p);
            for (int i = 0; i < Neighbors.Length; i++)
            {
                Int3 q = p + Neighbors[i];
                if (!grid.InBounds(q) || visited[q.X, q.Y, q.Z] || grid.Get(q) == VoxelId.Air)
                    continue;
                visited[q.X, q.Y, q.Z] = true;
                stack.Push(q);
            }
        }
        return list;
    }
}
