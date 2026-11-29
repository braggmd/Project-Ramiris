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
    }

    public void FrameFractureView()
    {
        var cam = new Camera3D { Name = "FractureCam", Current = true, Fov = 55f };
        AddChild(cam);
        cam.GlobalPosition = new Vector3(13.5f, 5.5f, 9.5f);
        cam.LookAt(new Vector3(2.2f, 0.6f, 0f), Vector3.Up);
    }

    public int SplitDemo() => Field.SplitDemo();

    public void ShowInventory(bool open)
    {
        Hud.SetInventoryOpen(open, Inventory);
        Player.MenuOpen = open;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        bool tab = e.IsActionPressed("inventory");
        if (!tab && e is InputEventKey key && key.Pressed && !key.Echo && key.PhysicalKeycode == Key.Tab)
            tab = true;
        if (!tab || Automation)
            return;
        ShowInventory(!Hud.InventoryOpen);
        if (!Automation)
            Input.MouseMode = Hud.InventoryOpen ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
        GetViewport().SetInputAsHandled();
    }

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
