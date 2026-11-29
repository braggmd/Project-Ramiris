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
    public bool ShowTitle { get; set; } = true;
    public int Credits { get; private set; }
    public float AverageFrameMs { get; private set; }
    Vector3 _stationAt;
    readonly System.Collections.Generic.List<AsteroidField> _fields = new();
    readonly System.Collections.Generic.List<Vector3> _attractors = new();
    bool _paused;
    bool _debug;
    AsteroidField _rich = null!;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        BuildSky();
        Field = SpawnField("Asteroid", Vector3.Zero, Tuning.GenSeed, Tuning.AsteroidRadius, 0f);
        _rich = SpawnField("RichAsteroid", new Vector3(16f, 2f, -8f), 9101, 9.5f, 0.9f);
        SpawnField("FarAsteroid", new Vector3(34f, -3f, 18f), 4421, 11f, 0.65f);

        Player = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        Player.Automation = Automation;
        AddChild(Player);
        Player.SetAttractors(_attractors);
        Player.SetGravityOrigin(Field.GlobalPosition);
        Player.GlobalPosition = Field.ToGlobal(Field.SpawnFeetLocal());
        Player.SetPitch(-0.55f);
        Player.RememberHome();

        Hud = GD.Load<PackedScene>("res://scenes/hud.tscn").Instantiate<Hud>();
        Hud.ProcessMode = ProcessModeEnum.Always;
        AddChild(Hud);
        if (!ShowTitle)
            Hud.DismissTitle();
        else
            Player.MenuOpen = true;

        var mining = new MiningTool { Name = "Mining" };
        Player.Camera.AddChild(mining);
        mining.Configure(Player, _fields, Inventory, Tool, Hud);
        AddStars();
        BuildStation();
        if (!Automation && !ShowTitle)
            Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    AsteroidField SpawnField(string name, Vector3 at, int seed, float radius, float richness)
    {
        var field = new AsteroidField { Name = name, Position = at };
        AddChild(field);
        field.Generate(seed, radius, richness);
        field.Bind(Inventory);
        _fields.Add(field);
        _attractors.Add(field.GlobalPosition);
        return field;
    }

    public override void _Process(double delta)
    {
        float ms = (float)(delta * 1000.0);
        AverageFrameMs = AverageFrameMs <= 0f ? ms : AverageFrameMs * 0.9f + ms * 0.1f;
        if (Hud == null)
            return;
        Hud.SetGoal(Goal.Line(Tool, Inventory));
        if (_debug)
        {
            int debris = 0;
            double remesh = 0;
            for (int i = 0; i < _fields.Count; i++)
            {
                debris += _fields[i].LiveDebris;
                if (_fields[i].LastRemeshMs > remesh)
                    remesh = _fields[i].LastRemeshMs;
            }
            Hud.SetDebug(
                ms.ToString("0.0") + " ms   " + Engine.GetFramesPerSecond() + " fps\n" +
                "remesh " + remesh.ToString("0.00") + " ms\n" +
                "debris " + debris + " / " + Tuning.MaxDebris);
        }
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
        var cam = new Camera3D { Name = "FractureCam", Current = true, Fov = 50f };
        AddChild(cam);
        cam.GlobalPosition = new Vector3(5.5f, 3.2f, 13.5f);
        cam.LookAt(new Vector3(3.2f, 0.4f, 0.2f), Vector3.Up);
    }

    public void FrameRichAsteroid()
    {
        var cam = new Camera3D { Name = "RichCam", Current = true, Fov = 55f };
        AddChild(cam);
        cam.GlobalPosition = _rich.GlobalPosition + new Vector3(9f, 3.5f, 7f);
        cam.LookAt(_rich.GlobalPosition, Vector3.Up);
    }

    public int DepositOre()
    {
        int gained = Market.DepositAll(Inventory);
        Credits += gained;
        return gained;
    }

    public int SplitDemo() => Field.SplitDemo();

    public void ShowInventory(bool open) => SetMenus(open, false);

    public void ShowUpgrades(bool open) => SetMenus(false, open);

    void SetMenus(bool pack, bool upgrades)
    {
        Hud.SetInventoryOpen(pack, Inventory);
        Hud.SetUpgradesOpen(upgrades, Inventory, Tool, Credits);
        Player.MenuOpen = pack || upgrades || _paused || Hud.TitleOpen;
        if (!Automation)
            Input.MouseMode = Player.MenuOpen ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Automation)
            return;
        if (Hud.TitleOpen)
        {
            bool start = e.IsActionPressed("ui_accept") || (e is InputEventJoypadButton startPad && startPad.Pressed && startPad.ButtonIndex == PadMap.ButtonA);
            if (e is InputEventKey enter && enter.Pressed && !enter.Echo && (enter.PhysicalKeycode == Key.Enter || enter.PhysicalKeycode == Key.Space))
                start = true;
            if (start)
            {
                Hud.DismissTitle();
                Player.MenuOpen = false;
                Input.MouseMode = Input.MouseModeEnum.Captured;
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        if (e is InputEventJoypadButton pad && pad.Pressed)
        {
            HandlePad(PadMap.ActionForButton((int)pad.ButtonIndex));
            return;
        }
        if (e is not InputEventKey key || !key.Pressed || key.Echo)
            return;
        Key code = key.PhysicalKeycode;
        if (code == Key.P || e.IsActionPressed("pause"))
        {
            TogglePause();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_paused)
            return;
        if (code == Key.F3)
        {
            _debug = !_debug;
            Hud.SetDebugVisible(_debug);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (code == Key.Tab || e.IsActionPressed("inventory"))
        {
            ShowInventory(!Hud.InventoryOpen);
            GetViewport().SetInputAsHandled();
            return;
        }
        bool upgradeKey = code == Key.F || e.IsActionPressed("upgrade");
        bool stationKey = (code == Key.E || e.IsActionPressed("interact")) && NearStation() && !Hud.UpgradesOpen;
        if (upgradeKey || stationKey)
        {
            ShowUpgrades(!Hud.UpgradesOpen);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (Hud.UpgradesOpen && (code == Key.E || e.IsActionPressed("interact")))
        {
            DepositOre();
            Hud.RefreshUpgrades(Inventory, Tool, Credits);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (!Hud.UpgradesOpen)
            goto SaveKeys;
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
            Buy(id);
            GetViewport().SetInputAsHandled();
            return;
        }
        SaveKeys:
        if (code == Key.F5)
        {
            SaveNow();
            GetViewport().SetInputAsHandled();
        }
        else if (code == Key.F9)
        {
            LoadNow();
            GetViewport().SetInputAsHandled();
        }
    }

    void HandlePad(PadAction action)
    {
        if (action == PadAction.Pause)
        {
            TogglePause();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_paused || action == PadAction.None || action == PadAction.Jump || action == PadAction.Mine)
            return;
        if (action == PadAction.Pack)
            ShowInventory(!Hud.InventoryOpen);
        else if (action == PadAction.Upgrades)
            ShowUpgrades(!Hud.UpgradesOpen);
        else if (PadMap.Buy(action) is UpgradeId id && Hud.UpgradesOpen)
            Buy(id);
        GetViewport().SetInputAsHandled();
    }

    void Buy(UpgradeId id)
    {
        if (UpgradeShop.TrySpendCredits(id, Credits, out int left, Tool, Inventory))
            Credits = left;
        else
            UpgradeShop.TryBuy(id, Inventory, Tool);
        Hud.RefreshUpgrades(Inventory, Tool, Credits);
    }

    void TogglePause()
    {
        _paused = !_paused;
        Hud.SetPaused(_paused);
        GetTree().Paused = _paused;
        Player.MenuOpen = _paused || Hud.InventoryOpen || Hud.UpgradesOpen;
        if (!_paused && !Player.MenuOpen)
            Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    public void SaveNow() =>
        System.IO.File.WriteAllText(SavePath(), SaveGame.Write(Inventory, Tool, Field.Cleared, Field.CaptureDebris()));

    public bool LoadNow()
    {
        if (!System.IO.File.Exists(SavePath()))
            return false;
        if (!SaveGame.TryRead(System.IO.File.ReadAllText(SavePath()), out Inventory loaded, out ToolStats loadedTool, out System.Collections.Generic.List<Int3> cleared, out System.Collections.Generic.List<SavedDebris> debris))
            return false;
        Tool.MineRate = loadedTool.MineRate;
        Tool.Range = loadedTool.Range;
        Tool.HardnessTier = loadedTool.HardnessTier;
        Tool.SpeedLevel = loadedTool.SpeedLevel;
        Tool.RangeLevel = loadedTool.RangeLevel;
        Tool.CapacityLevel = loadedTool.CapacityLevel;
        Inventory.CopyFrom(loaded);
        Field.Reload(cleared, debris);
        return true;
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
        var skyMat = new ProceduralSkyMaterial
        {
            SkyTopColor = new Color(0.01f, 0.015f, 0.04f),
            SkyHorizonColor = new Color(0.08f, 0.05f, 0.07f),
            GroundBottomColor = new Color(0.005f, 0.006f, 0.01f),
            GroundHorizonColor = new Color(0.05f, 0.04f, 0.05f),
            SunAngleMax = 12f,
            EnergyMultiplier = 0.55f,
        };
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = skyMat },
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.45f, 0.5f, 0.62f),
            AmbientLightEnergy = 0.28f,
        };
        AddChild(new WorldEnvironment { Environment = env });

        var sun = new DirectionalLight3D
        {
            LightEnergy = 2.6f,
            LightColor = new Color(1f, 0.96f, 0.88f),
            ShadowEnabled = false,
            RotationDegrees = new Vector3(-48f, 36f, 0f),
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
        for (int i = 0; i < 140; i++)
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
