#nullable enable
namespace VoxelMining;

/// <summary>Dense voxel volume. This array is the truth for a body (the asteroid or one debris island).</summary>
public sealed class VoxelGrid
{
    readonly byte[] _cells;

    public VoxelGrid(int sizeX, int sizeY, int sizeZ)
    {
        if (sizeX <= 0 || sizeY <= 0 || sizeZ <= 0)
            throw new System.ArgumentOutOfRangeException(nameof(sizeX));
        SizeX = sizeX;
        SizeY = sizeY;
        SizeZ = sizeZ;
        _cells = new byte[sizeX * sizeY * sizeZ];
    }

    public int SizeX { get; }
    public int SizeY { get; }
    public int SizeZ { get; }
    public int SolidCount { get; private set; }

    public bool InBounds(int x, int y, int z) =>
        (uint)x < (uint)SizeX && (uint)y < (uint)SizeY && (uint)z < (uint)SizeZ;

    public bool InBounds(Int3 c) => InBounds(c.X, c.Y, c.Z);

    public VoxelId Get(int x, int y, int z)
    {
        if (!InBounds(x, y, z))
            return VoxelId.Air;
        return (VoxelId)_cells[Index(x, y, z)];
    }

    public VoxelId Get(Int3 c) => Get(c.X, c.Y, c.Z);

    public bool Set(int x, int y, int z, VoxelId id)
    {
        if (!InBounds(x, y, z))
            return false;
        int i = Index(x, y, z);
        byte prev = _cells[i];
        byte next = (byte)id;
        if (prev == next)
            return true;
        if (prev == 0)
            SolidCount++;
        else if (next == 0)
            SolidCount--;
        _cells[i] = next;
        return true;
    }

    public bool Set(Int3 c, VoxelId id) => Set(c.X, c.Y, c.Z, id);

    public VoxelGrid Clone()
    {
        var copy = new VoxelGrid(SizeX, SizeY, SizeZ);
        for (int z = 0; z < SizeZ; z++)
        {
            for (int y = 0; y < SizeY; y++)
            {
                for (int x = 0; x < SizeX; x++)
                {
                    VoxelId id = Get(x, y, z);
                    if (id != VoxelId.Air)
                        copy.Set(x, y, z, id);
                }
            }
        }
        return copy;
    }

    public int Checksum()
    {
        int h = 17;
        for (int i = 0; i < _cells.Length; i++)
            h = unchecked(h * 31 + _cells[i]);
        return h;
    }

    int Index(int x, int y, int z) => (z * SizeY + y) * SizeX + x;
}
