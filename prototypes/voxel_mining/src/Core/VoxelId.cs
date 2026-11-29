#nullable enable
namespace VoxelMining;

public enum VoxelId : byte
{
    Air = 0,
    Rock = 1,
    Copper = 2,
    Iron = 3,
    Gold = 4,
    Crystal = 5,
}

public readonly record struct Rgb(float R, float G, float B);

public static class Materials
{
    public static int Hardness(VoxelId id) => id switch
    {
        VoxelId.Rock => 1,
        VoxelId.Copper => 2,
        VoxelId.Iron => 3,
        VoxelId.Gold => 4,
        VoxelId.Crystal => 5,
        _ => 0,
    };

    public static string Name(VoxelId id) => id switch
    {
        VoxelId.Rock => "Rock",
        VoxelId.Copper => "Copper",
        VoxelId.Iron => "Iron",
        VoxelId.Gold => "Gold",
        VoxelId.Crystal => "Crystal",
        _ => "Air",
    };

    public static Rgb Color(VoxelId id) => id switch
    {
        VoxelId.Rock => new Rgb(0.45f, 0.43f, 0.40f),
        VoxelId.Copper => new Rgb(0.80f, 0.46f, 0.22f),
        VoxelId.Iron => new Rgb(0.62f, 0.38f, 0.32f),
        VoxelId.Gold => new Rgb(0.93f, 0.76f, 0.28f),
        VoxelId.Crystal => new Rgb(0.38f, 0.82f, 0.90f),
        _ => new Rgb(1f, 0f, 1f),
    };

    public static bool IsOre(VoxelId id) => id != VoxelId.Air;
}
