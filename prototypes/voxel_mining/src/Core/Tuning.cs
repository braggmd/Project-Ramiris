#nullable enable
namespace VoxelMining;

/// <summary>Prototype tuning. Every number is a guess for the greybox, not a locked feel value.</summary>
public static class Tuning
{
    public const int ChunkSize = 16; // PROTOTYPE
    public const int WorldSize = 32; // PROTOTYPE
    public const float VoxelSize = 0.5f; // PROTOTYPE
    public const float AsteroidRadius = 13.0f; // PROTOTYPE
    public const int CoreRadius = 3; // PROTOTYPE
    public const int GenSeed = 7502; // PROTOTYPE

    public const float PlayerGravity = 7.5f; // PROTOTYPE
    public const float WalkSpeed = 4.2f; // PROTOTYPE
    public const float JumpSpeed = 3.4f; // PROTOTYPE
    public const float JetAccel = 12f; // PROTOTYPE
    public const float JetFuelMax = 2.4f; // PROTOTYPE
    public const float MouseSensitivity = 0.0022f; // PROTOTYPE

    public const int InventoryCapacity = 36; // PROTOTYPE
    public const float MineRate = 2.4f; // PROTOTYPE
    public const float MineRange = 4.5f; // PROTOTYPE
    public const int StartHardness = 2; // PROTOTYPE

    public const int MaxDebris = 24; // PROTOTYPE
    public const int GravelBelow = 3; // PROTOTYPE
    public const float DebrisImpulse = 5.5f; // PROTOTYPE
    public const float DetachHang = 0.34f; // PROTOTYPE
    public const float SalvageSeconds = 45f; // PROTOTYPE
    public const float WorldGravity = 2.2f; // PROTOTYPE
}
