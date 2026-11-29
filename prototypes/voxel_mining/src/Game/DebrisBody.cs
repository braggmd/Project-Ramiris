#nullable enable
using System.Collections.Generic;
using Godot;

namespace VoxelMining;

public partial class DebrisBody : RigidBody3D
{
    public VoxelGrid Grid { get; private set; } = new(1, 1, 1);
    public int Id { get; private set; }
    public float Age { get; private set; }

    MeshInstance3D _mesh = null!;
    AsteroidField _field = null!;
    bool _dirty;
    bool _dead;

    public void Setup(VoxelGrid grid, int id, AsteroidField field)
    {
        Grid = grid;
        Id = id;
        _field = field;
        CollisionLayer = 1;
        CollisionMask = 1;
        Mass = Mathf.Max(0.5f, grid.SolidCount * 0.06f);
        GravityScale = 1f;
        LinearDamp = 0.25f;
        AngularDamp = 0.45f;
        CanSleep = true;
        ContinuousCd = false;
        AddToGroup("debris");
        _mesh = new MeshInstance3D
        {
            Name = "Mesh",
            MaterialOverride = VoxelLook.Shared(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_mesh);
        Rebuild();
    }

    public override void _PhysicsProcess(double delta)
    {
        Age += (float)delta;
    }

    public override void _Process(double delta)
    {
        if (!_dirty)
            return;
        _dirty = false;
        if (_dead || Grid.SolidCount == 0)
        {
            QueueFree();
            return;
        }
        Rebuild();
    }

    public Vector3 CellCenterWorld(Int3 cell)
    {
        return ToGlobal((new Vector3(cell.X, cell.Y, cell.Z) + Vector3.One * 0.5f) * Tuning.VoxelSize);
    }

    public bool WorldToCell(Vector3 world, out Int3 cell)
    {
        Vector3 local = ToLocal(world);
        float s = Tuning.VoxelSize;
        cell = new Int3(
            Mathf.FloorToInt(local.X / s),
            Mathf.FloorToInt(local.Y / s),
            Mathf.FloorToInt(local.Z / s));
        if (Grid.InBounds(cell) && Grid.Get(cell) != VoxelId.Air)
            return true;
        return false;
    }

    public void AfterRemoved(Int3 cell)
    {
        List<List<Int3>> parts = Connectivity.AllComponents(Grid);
        if (parts.Count == 0)
        {
            _dead = true;
            _dirty = true;
            return;
        }
        if (parts.Count > 1)
        {
            parts.Sort((a, b) => b.Count.CompareTo(a.Count));
            for (int i = 1; i < parts.Count; i++)
                Peel(parts[i]);
        }
        _dirty = true;
    }

    void Peel(List<Int3> cells)
    {
        int minX = cells[0].X, minY = cells[0].Y, minZ = cells[0].Z;
        int maxX = minX, maxY = minY, maxZ = minZ;
        for (int i = 1; i < cells.Count; i++)
        {
            Int3 p = cells[i];
            if (p.X < minX) minX = p.X;
            if (p.Y < minY) minY = p.Y;
            if (p.Z < minZ) minZ = p.Z;
            if (p.X > maxX) maxX = p.X;
            if (p.Y > maxY) maxY = p.Y;
            if (p.Z > maxZ) maxZ = p.Z;
        }
        var child = new VoxelGrid(maxX - minX + 1, maxY - minY + 1, maxZ - minZ + 1);
        for (int i = 0; i < cells.Count; i++)
        {
            Int3 p = cells[i];
            child.Set(p.X - minX, p.Y - minY, p.Z - minZ, Grid.Get(p));
            Grid.Set(p, VoxelId.Air);
        }
        Vector3 world = ToGlobal(new Vector3(minX, minY, minZ) * Tuning.VoxelSize);
        _field.EnqueueDebris(child, world);
    }

    void Rebuild()
    {
        for (int i = GetChildCount() - 1; i >= 0; i--)
        {
            if (GetChild(i) is CollisionShape3D shape)
            {
                RemoveChild(shape);
                shape.Free();
            }
        }
        MeshData data = GreedyMesher.Build(Grid);
        _mesh.Mesh = VoxelPresenter.ToArrayMesh(data, Tuning.VoxelSize, Vector3.Zero);
        List<VoxelBox> boxes = BoxBuilder.Build(Grid);
        if (boxes.Count > 40)
            boxes = new List<VoxelBox> { new(0, 0, 0, Grid.SizeX, Grid.SizeY, Grid.SizeZ) };
        for (int i = 0; i < boxes.Count; i++)
        {
            VoxelBox b = boxes[i];
            var shape = new BoxShape3D
            {
                Size = new Vector3(b.SizeX, b.SizeY, b.SizeZ) * Tuning.VoxelSize,
            };
            var col = new CollisionShape3D
            {
                Shape = shape,
                Position = new Vector3(
                    b.X + b.SizeX * 0.5f,
                    b.Y + b.SizeY * 0.5f,
                    b.Z + b.SizeZ * 0.5f) * Tuning.VoxelSize,
            };
            AddChild(col);
        }
    }
}
