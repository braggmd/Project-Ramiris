#nullable enable
using System.Collections.Generic;
using Godot;

namespace VoxelMining;

public partial class AsteroidField : Node3D
{
    public VoxelGrid Grid { get; private set; } = new(Tuning.WorldSize, Tuning.WorldSize, Tuning.WorldSize);
    public HashSet<Int3> Anchors { get; } = new();

    StaticBody3D[] _chunks = System.Array.Empty<StaticBody3D>();
    bool[] _dirty = System.Array.Empty<bool>();
    int _cx;
    int _cy;
    int _cz;
    bool _anyDirty;
    StandardMaterial3D _material = null!;

    public override void _Ready()
    {
        _material = VoxelLook.Shared();
        _cx = ChunkMath.Count(Grid.SizeX);
        _cy = ChunkMath.Count(Grid.SizeY);
        _cz = ChunkMath.Count(Grid.SizeZ);
        int n = _cx * _cy * _cz;
        _chunks = new StaticBody3D[n];
        _dirty = new bool[n];
        for (int i = 0; i < n; i++)
        {
            var body = new StaticBody3D { Name = "Chunk" + i, CollisionLayer = 1, CollisionMask = 1 };
            body.AddToGroup("asteroid_chunk");
            var mesh = new MeshInstance3D { Name = "Mesh", MaterialOverride = _material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            var col = new CollisionShape3D { Name = "Collision" };
            body.AddChild(mesh);
            body.AddChild(col);
            AddChild(body);
            _chunks[i] = body;
        }
    }

    public void Generate(int seed)
    {
        Grid = new VoxelGrid(Tuning.WorldSize, Tuning.WorldSize, Tuning.WorldSize);
        Anchors.Clear();
        AsteroidGen.Fill(Grid, seed, Anchors);
        for (int i = 0; i < _dirty.Length; i++)
            _dirty[i] = true;
        _anyDirty = true;
        RebuildDirty();
    }

    public override void _Process(double delta)
    {
        if (_anyDirty)
            RebuildDirty();
    }

    public void Mark(Int3 cell)
    {
        int cx = ChunkMath.Index(cell.X);
        int cy = ChunkMath.Index(cell.Y);
        int cz = ChunkMath.Index(cell.Z);
        Touch(cx, cy, cz);
        if (cell.X % Tuning.ChunkSize == 0)
            Touch(cx - 1, cy, cz);
        if (cell.X % Tuning.ChunkSize == Tuning.ChunkSize - 1)
            Touch(cx + 1, cy, cz);
        if (cell.Y % Tuning.ChunkSize == 0)
            Touch(cx, cy - 1, cz);
        if (cell.Y % Tuning.ChunkSize == Tuning.ChunkSize - 1)
            Touch(cx, cy + 1, cz);
        if (cell.Z % Tuning.ChunkSize == 0)
            Touch(cx, cy, cz - 1);
        if (cell.Z % Tuning.ChunkSize == Tuning.ChunkSize - 1)
            Touch(cx, cy, cz + 1);
    }

    public bool WorldToCell(Vector3 world, out Int3 cell)
    {
        Vector3 local = ToLocal(world);
        float s = Tuning.VoxelSize;
        int x = Mathf.FloorToInt(local.X / s + Grid.SizeX * 0.5f);
        int y = Mathf.FloorToInt(local.Y / s + Grid.SizeY * 0.5f);
        int z = Mathf.FloorToInt(local.Z / s + Grid.SizeZ * 0.5f);
        cell = new Int3(x, y, z);
        if (Grid.InBounds(cell) && Grid.Get(cell) != VoxelId.Air)
            return true;
        Int3 best = cell;
        bool found = false;
        float bestD = 99f;
        for (int dz = -1; dz <= 1; dz++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    var c = new Int3(x + dx, y + dy, z + dz);
                    if (!Grid.InBounds(c) || Grid.Get(c) == VoxelId.Air)
                        continue;
                    float d = dx * dx + dy * dy + dz * dz;
                    if (d < bestD)
                    {
                        bestD = d;
                        best = c;
                        found = true;
                    }
                }
            }
        }
        cell = best;
        return found;
    }

    public Vector3 SpawnFeetLocal()
    {
        int x = Grid.SizeX / 2;
        int z = Grid.SizeZ / 2;
        int y = TopSolid(x, z);
        Vector3 top = CellCornerLocal(x, y + 1, z);
        top.X += Tuning.VoxelSize * 0.5f;
        top.Z += Tuning.VoxelSize * 0.15f;
        top.Y += 0.06f;
        return top;
    }

    public int CarveBox(Int3 center, int rx, int ry, int rz, Inventory inventory)
    {
        int removed = 0;
        for (int z = -rz; z <= rz; z++)
        {
            for (int y = -ry; y <= ry; y++)
            {
                for (int x = -rx; x <= rx; x++)
                {
                    var c = new Int3(center.X + x, center.Y + y, center.Z + z);
                    if (!RemoveCell(c, inventory))
                        continue;
                    removed++;
                }
            }
        }
        return removed;
    }

    public int DigAround(Int3 center, int radius, Inventory inventory)
    {
        int removed = 0;
        for (int z = -radius; z <= radius; z++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    var c = new Int3(center.X + x, center.Y + y, center.Z + z);
                    if (RemoveCell(c, inventory))
                        removed++;
                }
            }
        }
        return removed;
    }

    public int DigSurfacePatch(int radius, Inventory inventory)
    {
        int x = Grid.SizeX / 2;
        int z = Grid.SizeZ / 2 - 2;
        int y = TopSolid(x, z);
        return DigAround(new Int3(x, y, z), radius, inventory);
    }

    public Vector3 CellCornerLocal(int x, int y, int z)
    {
        float s = Tuning.VoxelSize;
        return new Vector3(
            (x - Grid.SizeX * 0.5f) * s,
            (y - Grid.SizeY * 0.5f) * s,
            (z - Grid.SizeZ * 0.5f) * s);
    }

    bool RemoveCell(Int3 c, Inventory inventory)
    {
        if (!Grid.InBounds(c))
            return false;
        VoxelId id = Grid.Get(c);
        if (id == VoxelId.Air)
            return false;
        inventory.TryAdd(id, 1);
        Grid.Set(c, VoxelId.Air);
        Anchors.Remove(c);
        Mark(c);
        return true;
    }

    int TopSolid(int x, int z)
    {
        for (int y = Grid.SizeY - 1; y >= 0; y--)
        {
            if (Grid.Get(x, y, z) != VoxelId.Air)
                return y;
        }
        return Grid.SizeY / 2;
    }

    void Touch(int x, int y, int z)
    {
        if ((uint)x >= (uint)_cx || (uint)y >= (uint)_cy || (uint)z >= (uint)_cz)
            return;
        _dirty[Index(x, y, z)] = true;
        _anyDirty = true;
    }

    void RebuildDirty()
    {
        _anyDirty = false;
        Vector3 bias = new Vector3(-Grid.SizeX, -Grid.SizeY, -Grid.SizeZ) * (0.5f * Tuning.VoxelSize);
        for (int cz = 0; cz < _cz; cz++)
        {
            for (int cy = 0; cy < _cy; cy++)
            {
                for (int cx = 0; cx < _cx; cx++)
                {
                    int id = Index(cx, cy, cz);
                    if (!_dirty[id])
                        continue;
                    _dirty[id] = false;
                    int x0 = cx * Tuning.ChunkSize;
                    int y0 = cy * Tuning.ChunkSize;
                    int z0 = cz * Tuning.ChunkSize;
                    int sx = System.Math.Min(Tuning.ChunkSize, Grid.SizeX - x0);
                    int sy = System.Math.Min(Tuning.ChunkSize, Grid.SizeY - y0);
                    int sz = System.Math.Min(Tuning.ChunkSize, Grid.SizeZ - z0);
                    MeshData data = GreedyMesher.Build(Grid, x0, y0, z0, sx, sy, sz);
                    var body = _chunks[id];
                    var mesh = body.GetNode<MeshInstance3D>("Mesh");
                    var col = body.GetNode<CollisionShape3D>("Collision");
                    VoxelPresenter.ApplyChunk(mesh, col, data, Tuning.VoxelSize, bias);
                }
            }
        }
    }

    int Index(int x, int y, int z) => (x * _cy + y) * _cz + z;
}
