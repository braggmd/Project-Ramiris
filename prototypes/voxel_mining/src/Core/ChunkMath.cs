#nullable enable
namespace VoxelMining;

public static class ChunkMath
{
    public static int Index(int voxel) => voxel / Tuning.ChunkSize;

    public static int Count(int size) => (size + Tuning.ChunkSize - 1) / Tuning.ChunkSize;
}
