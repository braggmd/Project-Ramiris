#nullable enable
using System;
using System.Collections.Generic;

namespace VoxelMining;

public sealed class Inventory
{
    readonly int[] _counts = new int[8];

    public Inventory(int capacity)
    {
        if (capacity < 0)
            throw new ArgumentOutOfRangeException(nameof(capacity));
        Capacity = capacity;
    }

    public int Capacity { get; set; }
    public int Total { get; private set; }

    public int Count(VoxelId id) => _counts[(int)id];

    public bool TryAdd(VoxelId id, int n)
    {
        if (n <= 0 || id == VoxelId.Air)
            return false;
        if (Total + n > Capacity)
            return false;
        _counts[(int)id] += n;
        Total += n;
        return true;
    }

    public bool TryConsume(VoxelId id, int n)
    {
        if (n <= 0 || Count(id) < n)
            return false;
        _counts[(int)id] -= n;
        Total -= n;
        return true;
    }

    public void CopyFrom(Inventory other)
    {
        Capacity = other.Capacity;
        System.Array.Clear(_counts);
        Total = 0;
        for (int id = 1; id <= 5; id++)
        {
            int n = other.Count((VoxelId)id);
            if (n > 0)
                TryAdd((VoxelId)id, n);
        }
    }

    public bool CanAfford(IReadOnlyList<(VoxelId id, int n)> cost)
    {
        for (int i = 0; i < cost.Count; i++)
        {
            if (Count(cost[i].id) < cost[i].n)
                return false;
        }
        return true;
    }
}
