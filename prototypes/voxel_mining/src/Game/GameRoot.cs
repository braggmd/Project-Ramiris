#nullable enable
using Godot;

namespace VoxelMining;

public partial class GameRoot : Node3D
{
    public Inventory Inventory { get; private set; } = new(Tuning.InventoryCapacity);
    public ToolStats Tool { get; private set; } = ToolStats.Starter();
    public AsteroidField Field { get; private set; } = null!;
    public PlayerController Player { get; private set; } = null!;
    public Hud Hud { get; private set; } = null!;
    public bool Automation { get; set; }
    Vector3 _stationAt;

    public override void _Ready()
    {
        BuildSky();
        Field = new AsteroidField { Name = "Asteroid" };
        AddChild(Field);
        Field.Generate(Tuning.GenSeed);
        Field.Bind(Inventory);

        Player = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        Player.Automation = Automation;
        AddChild(Player);
        Player.SetGravityOrigin(Field.GlobalPosition);
        Player.GlobalPosition = Field.ToGlobal(Field.SpawnFeetLocal());
        Player.SetPitch(-0.72f);
        Player.RememberHome();
        if (!Automation)
            Input.MouseMode = Input.MouseModeEnum.Captured;

        Hud = GD.Load<PackedScene>("res://scenes/hud.tscn").Instantiate<Hud>();
        AddChild(Hud);

        var mining = new MiningTool { Name = "Mining" };
        Player.Camera.AddChild(mining);
        mining.Configure(Player, Field, Inventory, Tool, Hud);
        AddStars();
        BuildStation();
    }

    void BuildStation()
    {
        var mesh = new CylinderMesh { TopRadius = 0.22f, BottomRadius = 0.34f, Height = 1.15f, RadialSegments = 8 };
        var mat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.95f, 0.78f, 0.32f),
            EmissionEnabled = true,
            Emission = new Color(0.95f, 0.62f, 0.18f),
            EmissionEnergyMultiplier = 0.9f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        var station = new MeshInstance3D { Name = "UpgradeStation", Mesh = mesh, MaterialOverride = mat };
        AddChild(station);
        Vector3 feet = Field.ToGlobal(Field.SpawnFeetLocal());
        _stationAt = feet + new Vector3(2.3f, 0.9f, 0.6f);
        station.GlobalPosition = _stationAt;
    }

    public bool NearStation() => Player.GlobalPosition.DistanceTo(_stationAt) < 3.6f;

    public void FrameFractureView()
    {
        var cam = new Camera3D { Name = "FractureCam", Current = true, Fov = 55f };
        AddChild(cam);
        cam.GlobalPosition = new Vector3(13.5f, 5.5f, 9.5f);
        cam.LookAt(new Vector3(2.2f, 0.6f, 0f), Vector3.Up);
    }

    public int SplitDemo() => Field.SplitDemo();

    public void ShowInventory(bool open) => SetMenus(open, false);

    public void ShowUpgrades(bool open) => SetMenus(false, open);

    void SetMenus(bool pack, bool upgrades)
    {
        Hud.SetInventoryOpen(pack, Inventory);
        Hud.SetUpgradesOpen(upgrades, Inventory, Tool);
        Player.MenuOpen = pack || upgrades;
        if (!Automation)
            Input.MouseMode = Player.MenuOpen ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Automation || e is not InputEventKey key || !key.Pressed || key.Echo)
            return;
        Key code = key.PhysicalKeycode;
        if (code == Key.Tab || e.IsActionPressed("inventory"))
        {
            ShowInventory(!Hud.InventoryOpen);
            GetViewport().SetInputAsHandled();
            return;
        }
        bool upgradeKey = code == Key.F || e.IsActionPressed("upgrade");
        bool stationKey = (code == Key.E || e.IsActionPressed("interact")) && NearStation();
        if (upgradeKey || stationKey)
        {
            ShowUpgrades(!Hud.UpgradesOpen);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (!Hud.UpgradesOpen)
            return;
        UpgradeId? buy = code switch
        {
            Key.Key1 => UpgradeId.Speed,
            Key.Key2 => UpgradeId.Range,
            Key.Key3 => UpgradeId.Hardness,
            Key.Key4 => UpgradeId.Capacity,
            _ => null,
        };
        if (buy is UpgradeId id)
        {
            UpgradeShop.TryBuy(id, Inventory, Tool);
            Hud.RefreshUpgrades(Inventory, Tool);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (code == Key.F5)
        {
            System.IO.File.WriteAllText(SavePath(), SaveGame.Write(Inventory, Tool, Field.Cleared));
            GetViewport().SetInputAsHandled();
        }
        else if (code == Key.F9 && System.IO.File.Exists(SavePath()) &&
                 SaveGame.TryRead(System.IO.File.ReadAllText(SavePath()), out Inventory loaded, out ToolStats loadedTool, out System.Collections.Generic.List<Int3> cleared))
        {
            Tool.MineRate = loadedTool.MineRate;
            Tool.Range = loadedTool.Range;
            Tool.HardnessTier = loadedTool.HardnessTier;
            Tool.SpeedLevel = loadedTool.SpeedLevel;
            Tool.RangeLevel = loadedTool.RangeLevel;
            Tool.CapacityLevel = loadedTool.CapacityLevel;
            Inventory.CopyFrom(loaded);
            Field.Reload(cleared);
            GetViewport().SetInputAsHandled();
        }
    }

    static string SavePath() => ProjectSettings.GlobalizePath("user://voxel_save.txt");

    public int DigInView(int radius)
    {
        Camera3D cam = Player.Camera;
        Vector3 from = cam.GlobalPosition;
        Vector3 to = from + -cam.GlobalBasis.Z * Tool.Range;
        var space = GetWorld3D().DirectSpaceState;
        var query = PhysicsRayQueryParameters3D.Create(from, to);
        query.CollisionMask = 1;
        var hit = space.IntersectRay(query);
        if (hit.Count > 0)
        {
            Vector3 point = (Vector3)hit["position"] - (Vector3)hit["normal"] * 0.05f;
            if (Field.WorldToCell(point, out Int3 cell))
                return Field.CarveBox(cell, radius, radius, radius, Inventory);
        }
        return Field.DigSurfacePatch(radius, Inventory);
    }

    void BuildSky()
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.015f, 0.02f, 0.035f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.55f, 0.58f, 0.66f),
            AmbientLightEnergy = 0.7f,
        };
        AddChild(new WorldEnvironment { Environment = env });

        var sun = new DirectionalLight3D
        {
            LightEnergy = 1.5f,
            ShadowEnabled = false,
            RotationDegrees = new Vector3(-42f, 48f, 0f),
        };
        AddChild(sun);
        var fill = new DirectionalLight3D
        {
            LightEnergy = 0.45f,
            LightColor = new Color(0.65f, 0.72f, 1f),
            ShadowEnabled = false,
            RotationDegrees = new Vector3(-18f, -130f, 0f),
        };
        AddChild(fill);
    }

    void AddStars()
    {
        var mesh = new SphereMesh { Radius = 0.07f, Height = 0.14f, RadialSegments = 4, Rings = 2 };
        var mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color(0.9f, 0.93f, 1f),
        };
        var rng = new System.Random(11);
        for (int i = 0; i < 48; i++)
        {
            float theta = (float)(rng.NextDouble() * System.Math.PI * 2.0);
            float phi = (float)(rng.NextDouble() * System.Math.PI - System.Math.PI * 0.5);
            float dist = 70f + (float)rng.NextDouble() * 30f;
            var star = new MeshInstance3D { Mesh = mesh, MaterialOverride = mat };
            star.Position = new Vector3(
                Mathf.Cos(phi) * Mathf.Cos(theta),
                Mathf.Sin(phi),
                Mathf.Cos(phi) * Mathf.Sin(theta)) * dist;
            AddChild(star);
        }
    }
}
