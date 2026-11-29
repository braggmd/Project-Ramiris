#nullable enable
using Godot;

namespace VoxelMining;

public partial class MiningTool : Node3D
{
    PlayerController _player = null!;
    AsteroidField _field = null!;
    Inventory _inventory = null!;
    ToolStats _tool = null!;
    Hud _hud = null!;
    readonly MineSession _session = new();

    public void Configure(PlayerController player, AsteroidField field, Inventory inventory, ToolStats tool, Hud hud)
    {
        _player = player;
        _field = field;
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
        VoxelGrid grid = _field.Grid;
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
            else if (_field.WorldToCell(point, out Int3 cell))
            {
                aim = cell;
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
                _field.AfterRemoved(tick.Cell);
        }

        if (aim is Int3 aimed)
        {
            VoxelId id = grid.Get(aimed);
            bool tooHard = Materials.Hardness(id) > _tool.HardnessTier;
            float progress = _session.HasCell && _session.Cell == aimed ? _session.Progress : 0f;
            if (tick.Broke)
                progress = 0f;
            _hud.SetMine(Materials.Name(id), progress, tooHard, tick.InventoryFull);
        }
        else
        {
            _hud.SetMine("", 0f, false, false);
        }

        _hud.SetCounts(_inventory);
        _hud.SetFuel(_player.Fuel01);
    }

    MineTick ClearSession()
    {
        _session.Reset();
        return MineTick.Idle;
    }
}
