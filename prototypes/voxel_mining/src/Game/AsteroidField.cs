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
    Inventory? _inventory;
    readonly List<DebrisBody> _live = new();
    readonly HashSet<Int3> _cleared = new();
    readonly List<(VoxelGrid grid, Vector3 world)> _pending = new();
    int _nextId = 1;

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

    public IReadOnlyCollection<Int3> Cleared => _cleared;

    public void Generate(int seed) => Generate(seed, Tuning.AsteroidRadius, 0f);

    public void Generate(int seed, float radius, float richness)
    {
        Grid = new VoxelGrid(Tuning.WorldSize, Tuning.WorldSize, Tuning.WorldSize);
        Anchors.Clear();
        _cleared.Clear();
        AsteroidGen.Fill(Grid, seed, Anchors, radius, richness);
        for (int i = 0; i < _dirty.Length; i++)
            _dirty[i] = true;
        _anyDirty = true;
        RebuildDirty();
    }

    public void Bind(Inventory inventory) => _inventory = inventory;

    public int LiveDebris => _live.Count;
    public double LastRemeshMs { get; private set; }

    public override void _Process(double delta)
    {
        if (_anyDirty)
            RebuildDirty();
        FlushDebris();
        SalvageSleeping();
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
        AfterRemoved(c);
        return true;
    }

    public Vector3 CellCenterWorld(Int3 cell)
    {
        return ToGlobal(CellCornerLocal(cell.X, cell.Y, cell.Z) + Vector3.One * (Tuning.VoxelSize * 0.5f));
    }

    public List<SavedDebris> CaptureDebris()
    {
        var list = new List<SavedDebris>();
        for (int i = 0; i < _live.Count; i++)
        {
            if (GodotObject.IsInstanceValid(_live[i]))
                list.Add(_live[i].Capture());
        }
        return list;
    }

    public void RestoreDebris(IReadOnlyList<SavedDebris> debris)
    {
        for (int i = 0; i < debris.Count; i++)
            RestoreOne(debris[i]);
    }

    void RestoreOne(SavedDebris saved)
    {
        var body = new DebrisBody { Name = "Debris" + _nextId };
        AddChild(body);
        body.GlobalPosition = new Vector3(saved.Px, saved.Py, saved.Pz);
        body.GlobalBasis = new Basis(
            new Vector3(saved.Basis[0], saved.Basis[1], saved.Basis[2]),
            new Vector3(saved.Basis[3], saved.Basis[4], saved.Basis[5]),
            new Vector3(saved.Basis[6], saved.Basis[7], saved.Basis[8]));
        body.Setup(saved.Grid, _nextId, this);
        _nextId++;
        body.ApplyMotion(saved);
        _live.Add(body);
    }

    public void Reload(IReadOnlyList<Int3> cleared) => Reload(cleared, System.Array.Empty<SavedDebris>());

    public void Reload(IReadOnlyList<Int3> cleared, IReadOnlyList<SavedDebris> debris)
    {
        DespawnAll();
        Generate(Tuning.GenSeed);
        for (int i = 0; i < cleared.Count; i++)
        {
            Int3 c = cleared[i];
            if (!Grid.InBounds(c) || Grid.Get(c) == VoxelId.Air)
                continue;
            Grid.Set(c, VoxelId.Air);
            Anchors.Remove(c);
            _cleared.Add(c);
            Mark(c);
        }
        RebuildDirty();
        RestoreDebris(debris);
    }

    public void AfterRemoved(Int3 cell)
    {
        _cleared.Add(cell);
        List<List<Int3>> islands = Connectivity.FindDetached(Grid, cell, Anchors);
        for (int i = 0; i < islands.Count; i++)
            Release(islands[i]);
        Mark(cell);
    }

    public int SplitDemo()
    {
        if (_inventory == null)
            return 0;
        int x = Grid.SizeX / 2 + 5;
        int removed = 0;
        for (int y = 0; y < Grid.SizeY; y++)
        {
            for (int z = 0; z < Grid.SizeZ; z++)
            {
                if (RemoveCell(new Int3(x, y, z), _inventory))
                    removed++;
            }
        }
        return removed;
    }

    public void EnqueueDebris(VoxelGrid grid, Vector3 worldOrigin) => _pending.Add((grid, worldOrigin));

    void Release(List<Int3> island)
    {
        if (island.Count == 0)
            return;
        if (DebrisPolicy.IsGravel(island.Count))
        {
            for (int i = 0; i < island.Count; i++)
            {
                Int3 p = island[i];
                VoxelId id = Grid.Get(p);
                if (id == VoxelId.Air)
                    continue;
                _inventory?.TryAdd(id, 1);
                Grid.Set(p, VoxelId.Air);
                Anchors.Remove(p);
                _cleared.Add(p);
                Mark(p);
            }
            return;
        }

        int minX = island[0].X, minY = island[0].Y, minZ = island[0].Z;
        int maxX = minX, maxY = minY, maxZ = minZ;
        for (int i = 1; i < island.Count; i++)
        {
            Int3 p = island[i];
            if (p.X < minX) minX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.Z < minZ) minZ = p.Z;
            if (p.X > maxX) maxX = p.X;
            if (p.Y > maxY) maxY = p.Y;
            if (p.Z > maxZ) maxZ = p.Z;
        }
        var local = new VoxelGrid(maxX - minX + 1, maxY - minY + 1, maxZ - minZ + 1);
        for (int i = 0; i < island.Count; i++)
        {
            Int3 p = island[i];
            local.Set(p.X - minX, p.Y - minY, p.Z - minZ, Grid.Get(p));
            Grid.Set(p, VoxelId.Air);
            Anchors.Remove(p);
            _cleared.Add(p);
            Mark(p);
        }
        Vector3 world = ToGlobal(CellCornerLocal(minX, minY, minZ));
        _pending.Add((local, world));
    }

    void FlushDebris()
    {
        if (_pending.Count == 0)
            return;
        var batch = new List<(VoxelGrid grid, Vector3 world)>(_pending);
        _pending.Clear();
        for (int i = 0; i < batch.Count; i++)
        {
            VoxelGrid grid = batch[i].grid;
            if (grid.SolidCount == 0)
                continue;
            if (DebrisPolicy.IsGravel(grid.SolidCount))
            {
                SalvageGrid(grid);
                continue;
            }
            while (_live.Count >= Tuning.MaxDebris)
            {
                if (!DespawnOne())
                    break;
            }
            if (_live.Count >= Tuning.MaxDebris)
            {
                SalvageGrid(grid);
                continue;
            }
            Vector3 origin = batch[i].world;
            Vector3 center = origin + new Vector3(grid.SizeX, grid.SizeY, grid.SizeZ) * (Tuning.VoxelSize * 0.5f);
            Vector3 dir = center - GlobalPosition;
            if (dir.LengthSquared() < 0.01f)
                dir = Vector3.Up;
            dir = dir.Normalized();
            var body = new DebrisBody { Name = "Debris" + _nextId };
            AddChild(body);
            // Start just clear of the parent mesh so the first contact does not fling the piece off camera.
            body.GlobalPosition = origin + dir * 2.6f;
            body.Setup(grid, _nextId, this);
            _nextId++;
            body.BeginHang(dir * body.Mass * Tuning.DebrisImpulse, new Vector3(0.9f, 1.6f, 0.45f) * body.Mass);
            body.Puff();
            _live.Add(body);
        }
    }

    void SalvageSleeping()
    {
        for (int i = _live.Count - 1; i >= 0; i--)
        {
            DebrisBody body = _live[i];
            if (!GodotObject.IsInstanceValid(body))
            {
                _live.RemoveAt(i);
                continue;
            }
            if (body.Sleeping && !body.Freeze && body.Age > 1.5f)
                body.Freeze = true;
            if ((body.Sleeping || body.Freeze) && body.Age >= Tuning.SalvageSeconds)
                Despawn(body, true);
        }
    }

    bool DespawnOne()
    {
        var snapshot = new List<DebrisLive>(_live.Count);
        for (int i = 0; i < _live.Count; i++)
        {
            DebrisBody body = _live[i];
            if (!GodotObject.IsInstanceValid(body))
                continue;
            snapshot.Add(new DebrisLive(body.Id, body.Grid.SolidCount, body.Sleeping || body.Freeze, body.Age));
        }
        int id = DebrisPolicy.ChooseDespawn(snapshot);
        if (id < 0 && snapshot.Count > 0)
            id = snapshot[0].Id;
        for (int i = 0; i < _live.Count; i++)
        {
            if (_live[i].Id == id)
            {
                Despawn(_live[i], true);
                return true;
            }
        }
        return false;
    }

    void DespawnAll()
    {
        for (int i = _live.Count - 1; i >= 0; i--)
            Despawn(_live[i], false);
        _pending.Clear();
    }

    void Despawn(DebrisBody body, bool salvage)
    {
        if (salvage && GodotObject.IsInstanceValid(body))
            SalvageGrid(body.Grid);
        _live.Remove(body);
        if (GodotObject.IsInstanceValid(body))
            body.QueueFree();
    }

    void SalvageGrid(VoxelGrid grid)
    {
        if (_inventory == null)
            return;
        for (int z = 0; z < grid.SizeZ; z++)
        {
            for (int y = 0; y < grid.SizeY; y++)
            {
                for (int x = 0; x < grid.SizeX; x++)
                {
                    VoxelId id = grid.Get(x, y, z);
                    if (id != VoxelId.Air)
                        _inventory.TryAdd(id, 1);
                }
            }
        }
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
        var clock = System.Diagnostics.Stopwatch.StartNew();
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
        clock.Stop();
        LastRemeshMs = clock.Elapsed.TotalMilliseconds;
    }

    int Index(int x, int y, int z) => (x * _cy + y) * _cz + z;
}
