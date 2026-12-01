#nullable enable
using Godot;

namespace VoxelMining;

public partial class MiningTool : Node3D
{
    PlayerController _player = null!;
    readonly System.Collections.Generic.List<AsteroidField> _fields = new();
    Inventory _inventory = null!;
    ToolStats _tool = null!;
    Hud _hud = null!;
    readonly MineSession _session = new();
    MeshInstance3D _highlight = null!;
    StandardMaterial3D _highlightMat = null!;
    GpuParticles3D _chips = null!;
    AudioStreamPlayer _audio = null!;
    float _tickWait;

    public override void _Ready()
    {
        var box = new BoxMesh { Size = Vector3.One * (Tuning.VoxelSize * 1.05f) };
        _highlightMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(1f, 0.86f, 0.35f, 0.45f),
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        _highlight = new MeshInstance3D
        {
            Name = "Highlight",
            Mesh = box,
            MaterialOverride = _highlightMat,
            Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_highlight);

        var process = new ParticleProcessMaterial
        {
            Direction = new Vector3(0f, 1f, 0f),
            Spread = 55f,
            InitialVelocityMin = 0.8f,
            InitialVelocityMax = 2.4f,
            Gravity = new Vector3(0f, -2f, 0f),
            ScaleMin = 0.04f,
            ScaleMax = 0.1f,
        };
        _chips = new GpuParticles3D
        {
            Name = "Chips",
            Amount = 18,
            Lifetime = 0.4f,
            OneShot = true,
            Explosiveness = 0.92f,
            Emitting = false,
            VisibilityAabb = new Aabb(new Vector3(-2, -2, -2), new Vector3(4, 4, 4)),
            ProcessMaterial = process,
            DrawPass1 = new QuadMesh { Size = new Vector2(0.07f, 0.07f) },
        };
        AddChild(_chips);
        _audio = new AudioStreamPlayer { Stream = Click(), VolumeDb = -8f };
        AddChild(_audio);
    }

    public void Configure(PlayerController player, System.Collections.Generic.IReadOnlyList<AsteroidField> fields, Inventory inventory, ToolStats tool, Hud hud)
    {
        _player = player;
        _fields.Clear();
        for (int i = 0; i < fields.Count; i++)
            _fields.Add(fields[i]);
        _inventory = inventory;
        _tool = tool;
        _hud = hud;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_player == null)
            return;
        Camera3D cam = _player.Camera;
        Vector3 from = cam.GlobalPosition;
        Vector3 dir = -cam.GlobalBasis.Z;
        var space = cam.GetWorld3D().DirectSpaceState;
        var query = PhysicsRayQueryParameters3D.Create(from, from + dir * _tool.Range);
        query.CollisionMask = 1;
        query.CollideWithAreas = false;
        var hit = space.IntersectRay(query);

        Int3? aim = null;
        AsteroidField? aimedField = _fields.Count > 0 ? _fields[0] : null;
        VoxelGrid grid = aimedField != null ? aimedField.Grid : new VoxelGrid(1, 1, 1);
        DebrisBody? debris = null;
        if (hit.Count > 0)
        {
            Vector3 point = (Vector3)hit["position"] - (Vector3)hit["normal"] * 0.04f;
            var collider = hit["collider"].As<CollisionObject3D>();
            if (collider is DebrisBody hitDebris && hitDebris.WorldToCell(point, out Int3 local))
            {
                debris = hitDebris;
                grid = hitDebris.Grid;
                aim = local;
            }
            else
            {
                AsteroidField? host = FieldOf(collider);
                if (host != null && host.WorldToCell(point, out Int3 cell))
                {
                    aimedField = host;
                    grid = host.Grid;
                    aim = cell;
                }
            }
        }

        bool holding = !_player.MenuOpen && !_player.Automation
            && Input.MouseMode == Input.MouseModeEnum.Captured
            && (Input.IsMouseButtonPressed(MouseButton.Left) || Input.IsActionPressed("mine"));

        MineTick tick = holding
            ? _session.Tick(grid, aim, _tool, _inventory, (float)delta)
            : ClearSession();
        if (tick.Broke)
        {
            if (debris != null)
                debris.AfterRemoved(tick.Cell);
            else
                aimedField?.AfterRemoved(tick.Cell);
            Burst(aimCenter(debris, aimedField, tick.Cell));
            Play();
        }
        else if (holding && tick.Progress > 0f)
        {
            _tickWait -= (float)delta;
            if (_tickWait <= 0f)
            {
                _tickWait = 0.18f;
                Play();
            }
        }

        if (aim is Int3 aimed)
        {
            VoxelId id = grid.Get(aimed);
            bool tooHard = Materials.Hardness(id) > _tool.HardnessTier;
            float progress = _session.HasCell && _session.Cell == aimed ? _session.Progress : 0f;
            if (tick.Broke)
                progress = 0f;
            _hud.SetMine(Materials.Name(id), progress, tooHard, tick.InventoryFull);
            _highlight.Visible = true;
            _highlight.GlobalPosition = aimCenter(debris, aimedField, aimed);
            _highlight.GlobalBasis = Basis.Identity;
            _highlightMat.AlbedoColor = tooHard
                ? new Color(0.9f, 0.25f, 0.2f, 0.45f)
                : new Color(1f, 0.86f, 0.35f, 0.4f);
        }
        else
        {
            _hud.SetMine("", 0f, false, false);
            _highlight.Visible = false;
        }

        _hud.SetCounts(_inventory);
        _hud.SetFuel(_player.Fuel01);
    }

    MineTick ClearSession()
    {
        _session.Reset();
        return MineTick.Idle;
    }

    static AsteroidField? FieldOf(Node node)
    {
        Node? cursor = node;
        while (cursor != null)
        {
            if (cursor is AsteroidField field)
                return field;
            cursor = cursor.GetParent();
        }
        return null;
    }

    static Vector3 aimCenter(DebrisBody? debris, AsteroidField? field, Int3 cell)
    {
        if (debris != null)
            return debris.CellCenterWorld(cell);
        return field != null ? field.CellCenterWorld(cell) : Vector3.Zero;
    }

    void Burst(Vector3 world)
    {
        _chips.GlobalPosition = world;
        _chips.Restart();
        _chips.Emitting = true;
    }

    void Play()
    {
        if (_audio.Playing)
            _audio.Stop();
        _audio.Play();
    }

    static AudioStreamWav Click()
    {
        const int rate = 22050;
        int samples = rate / 16;
        var data = new byte[samples * 2];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float env = 1f - (i / (float)samples);
            short sample = (short)(System.MathF.Sin(t * 640f * System.MathF.Tau) * env * 7000f);
            data[i * 2] = (byte)(sample & 0xff);
            data[i * 2 + 1] = (byte)((sample >> 8) & 0xff);
        }
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = rate,
            Stereo = false,
            Data = data,
        };
    }
}
