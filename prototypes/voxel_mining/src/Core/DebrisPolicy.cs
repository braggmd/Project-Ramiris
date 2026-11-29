#nullable enable
using System;
using System.Collections.Generic;

namespace VoxelMining;

public readonly record struct DebrisLive(int Id, int VoxelCount, bool Sleeping, float AgeSeconds);

/// <summary>
/// Caps live rigid debris. Tiny islands are gravel (collected, not simulated).
/// Over the cap, the oldest sleeping piece is the one to despawn.
/// </summary>
public static class DebrisPolicy
{
    public static bool IsGravel(int voxelCount) => voxelCount > 0 && voxelCount < Tuning.GravelBelow;

    public static int ChooseDespawn(IReadOnlyList<DebrisLive> live)
    {
        if (live.Count < Tuning.MaxDebris)
            return -1;
        int bestId = -1;
        float bestScore = float.NegativeInfinity;
        for (int i = 0; i < live.Count; i++)
        {
            DebrisLive d = live[i];
            float score = (d.Sleeping ? 10000f : 0f) + d.AgeSeconds * 10f + 50f / Math.Max(1, d.VoxelCount);
            if (score > bestScore)
            {
                bestScore = score;
                bestId = d.Id;
            }
        }
        return bestId;
    }
}
