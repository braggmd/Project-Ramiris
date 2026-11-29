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
    StandardMaterial3D? _flash;
    bool _dirty;
    bool _dead;
    float _hang;
    float _fade;
    Vector3 _impulse;
    Vector3 _torque;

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

    public void BeginHang(Vector3 impulse, Vector3 torque)
    {
        _impulse = impulse;
        _torque = torque;
        _hang = Tuning.DetachHang;
        GravityScale = 0f;
        Freeze = true;
        LinearVelocity = Vector3.Zero;
        AngularVelocity = Vector3.Zero;
        _flash = (StandardMaterial3D)VoxelLook.Shared().Duplicate();
        _flash.EmissionEnabled = true;
        _flash.Emission = new Color(1f, 0.72f, 0.22f);
        _flash.EmissionEnergyMultiplier = 3.2f;
        _mesh.MaterialOverride = _flash;
    }

    public SavedDebris Capture()
    {
        Basis basis = GlobalBasis;
        return new SavedDebris
        {
            Px = GlobalPosition.X,
            Py = GlobalPosition.Y,
            Pz = GlobalPosition.Z,
            Basis = new[]
            {
                basis.X.X, basis.X.Y, basis.X.Z,
                basis.Y.X, basis.Y.Y, basis.Y.Z,
                basis.Z.X, basis.Z.Y, basis.Z.Z,
            },
            Lx = LinearVelocity.X,
            Ly = LinearVelocity.Y,
            Lz = LinearVelocity.Z,
            Ax = AngularVelocity.X,
            Ay = AngularVelocity.Y,
            Az = AngularVelocity.Z,
            Sleeping = Sleeping,
            Frozen = Freeze && _hang <= 0f,
            Grid = Grid.Clone(),
        };
    }

    public void ApplyMotion(SavedDebris saved)
    {
        LinearVelocity = new Vector3(saved.Lx, saved.Ly, saved.Lz);
        AngularVelocity = new Vector3(saved.Ax, saved.Ay, saved.Az);
        if (saved.Frozen)
            Freeze = true;
        else if (saved.Sleeping)
            Sleeping = true;
    }

    public void Puff()
    {
        var process = new ParticleProcessMaterial
        {
            Direction = new Vector3(0f, 1f, 0f),
            Spread = 70f,
            InitialVelocityMin = 0.4f,
            InitialVelocityMax = 1.8f,
            Gravity = new Vector3(0f, -0.4f, 0f),
            ScaleMin = 0.08f,
            ScaleMax = 0.22f,
            Color = new Color(0.75f, 0.7f, 0.62f, 0.7f),
        };
        var puff = new GpuParticles3D
        {
            Amount = 28,
            Lifetime = 0.7f,
            OneShot = true,
            Explosiveness = 0.95f,
            VisibilityAabb = new Aabb(new Vector3(-3, -3, -3), new Vector3(6, 6, 6)),
            ProcessMaterial = process,
            DrawPass1 = new QuadMesh { Size = new Vector2(0.12f, 0.12f) },
        };
        AddChild(puff);
        puff.Restart();
        puff.Emitting = true;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        Age += dt;
        if (_hang > 0f)
        {
            _hang -= dt;
            if (_flash != null)
                _flash.EmissionEnergyMultiplier = 2.2f + 2.4f * Mathf.Sin(Age * 28f);
            if (_hang <= 0f)
            {
                _hang = 0f;
                _fade = 0.4f;
                Freeze = false;
                GravityScale = 1f;
                ApplyCentralImpulse(_impulse);
                ApplyTorqueImpulse(_torque);
            }
            return;
        }
        if (_fade > 0f && _flash != null)
        {
            _fade -= dt;
            _flash.EmissionEnergyMultiplier = Mathf.Max(0f, _fade / 0.4f) * 2.2f;
            if (_fade <= 0f)
                _mesh.MaterialOverride = VoxelLook.Shared();
        }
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
