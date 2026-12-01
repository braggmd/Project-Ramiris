#nullable enable
using System;
using System.Collections.Generic;

namespace VoxelMining;

public static class AsteroidGen
{
    public static void Fill(VoxelGrid grid, int seed, HashSet<Int3> anchors) =>
        Fill(grid, seed, anchors, Tuning.AsteroidRadius, 0f);

    public static void Fill(VoxelGrid grid, int seed, HashSet<Int3> anchors, float radius, float richness)
    {
        float cx = grid.SizeX * 0.5f;
        float cy = grid.SizeY * 0.5f;
        float cz = grid.SizeZ * 0.5f;
        float core = Tuning.CoreRadius;
        for (int z = 0; z < grid.SizeZ; z++)
        {
            for (int y = 0; y < grid.SizeY; y++)
            {
                for (int x = 0; x < grid.SizeX; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    float dz = z + 0.5f - cz;
                    float dist = MathF.Sqrt(dx * dx + dy * dy + dz * dz);
                    float n = Noise(x, y, z, seed);
                    float limit = radius + (n - 0.5f) * 2.6f;
                    if (dist > limit && dist > 4.2f)
                        continue;
                    if (dist > radius + 2.4f)
                        continue;

                    VoxelId id = richness >= 0.5f && dist <= core + 0.4f
                        ? VoxelId.Crystal
                        : Pick(x, y, z, seed, dist, radius, richness);
                    grid.Set(x, y, z, id);
                    if (dist <= core)
                        anchors.Add(new Int3(x, y, z));
                }
            }
        }
    }

    public static VoxelId Pick(int x, int y, int z, int seed, float dist, float radius) =>
        Pick(x, y, z, seed, dist, radius, 0f);

    public static VoxelId Pick(int x, int y, int z, int seed, float dist, float radius, float richness)
    {
        float bias = richness * 0.16f;
        float shell = dist / MathF.Max(0.001f, radius);
        float crystal = Vein(x, y, z, seed, 11);
        float gold = Vein(x, y, z, seed, 7);
        float iron = Vein(x, y, z, seed, 3);
        float copper = Vein(x, y, z, seed, 5);
        if (shell > 0.42f - bias && crystal > 0.84f - bias)
            return VoxelId.Crystal;
        if (shell > 0.28f && gold > 0.78f - bias)
            return VoxelId.Gold;
        if (iron > 0.70f - bias)
            return VoxelId.Iron;
        if (copper > 0.56f - bias)
            return VoxelId.Copper;
        return VoxelId.Rock;
    }

    public static float Noise(int x, int y, int z, int seed) =>
        Hash(x / 3, y / 3, z / 3, seed);

    public static float Vein(int x, int y, int z, int seed, int band)
    {
        float h = Hash(x / 2, y / 2, z / 2, seed + band * 9176);
        float s = MathF.Sin((x + band * 3) * 0.55f + y * 0.15f) * MathF.Sin((z - y) * 0.47f + band);
        return h * 0.62f + (s * 0.5f + 0.5f) * 0.38f;
    }

    public static float Hash(int x, int y, int z, int seed)
    {
        unchecked
        {
            uint n = (uint)(x * 374761393 + y * 668265263 + z * 1447111067 + seed * 1274126177);
            n = (n ^ (n >> 13)) * 1274126177u;
            n ^= n >> 16;
            return (n & 0xFFFF) / 65535f;
        }
    }
}
