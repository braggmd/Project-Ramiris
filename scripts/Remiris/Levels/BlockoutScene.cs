using System.Linq;
using Godot;
using Remiris.Player;

namespace Remiris.Levels;

/// <summary>v9.0 M5 (OPTION): a bare scene for walking a block-out. `-- --level=hoarfrost` (SceneSwitcher loads this
/// scene), or run res://scenes/blockout.tscn directly. Sky, a low dusk sun, the player at the first room's entry.
/// `--level-labels` names every object; `--level-nofoes` leaves the foes out; `--rebirth` starts a New Game+ with the
/// rebirth screen and the soul file (Rebirth).</summary>
public partial class BlockoutScene : Node3D
{
    public const string ScenePath = "res://scenes/blockout.tscn";
    public static string Requested =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--level="))?.Substring("--level=".Length) ?? (OS.GetCmdlineUserArgs().Contains("--rebirth") ? "festival" : "hoarfrost");
    public Blockout Level { get; private set; }
    public PlayerController Player { get; private set; }

    public override void _Ready()
    {
        var sky = new ProceduralSkyMaterial { SkyTopColor = new Color(0.22f, 0.26f, 0.44f), SkyHorizonColor = new Color(0.84f, 0.6f, 0.46f), GroundHorizonColor = new Color(0.4f, 0.34f, 0.3f) };
        AddChild(new WorldEnvironment
        {
            Name = "WorldEnvironment",
            Environment = new Environment { BackgroundMode = Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky }, AmbientLightSource = Environment.AmbientSource.Sky, AmbientLightEnergy = 0.6f, TonemapMode = Environment.ToneMapper.Filmic },
        });
        AddChild(new DirectionalLight3D { Name = "DuskSun", LightEnergy = 0.7f, LightColor = new Color("#F0A070"), ShadowEnabled = true, RotationDegrees = new Vector3(-35f, 150f, 0f) });
        Player = GD.Load<PackedScene>("res://scenes/player.tscn").Instantiate<PlayerController>();
        Player.Name = "Player";
        AddChild(Player);
        // --rebirth: a New Game+ start. The rebirth screen first (keep the body or change it), the soul applied, then the level
        if (OS.GetCmdlineUserArgs().Contains("--rebirth"))
        {
            var screen = new RebirthScreen { Name = "Rebirth", Carry = Rebirth.Read() ?? Rebirth.Gather("") };
            screen.Chosen += _ => CallDeferred(MethodName.BuildLevel);
            AddChild(screen);
            Player.CutsceneLock = true;
            Input.MouseMode = Input.MouseModeEnum.Visible;
            return;
        }
        BuildLevel();
    }

    string _next = "";

    /// <summary>Act 5: stepping through the ring tower's gate builds the moon prison in its place.</summary>
    void ToMoon()
    {
        Level?.QueueFree();
        _next = "moon_prison";
        BuildLevel();
    }

    void BuildLevel()
    {
        Player.CutsceneLock = false;
        if (DisplayServer.GetName() != "headless") Input.MouseMode = Input.MouseModeEnum.Captured;
        Level = Blockout.Build(this, _next != "" ? _next : Requested, Vector3.Up * 80f, Player,   // high: the player resets below y -30, and Hoarfrost goes 42 m down
            !OS.GetCmdlineUserArgs().Contains("--level-nofoes"));
        Player.TeleportTo(Level.Start, Level.Course != null ? Level.Course.StartYaw : Mathf.Pi);
        foreach (var e in Level.Data.Errors) GD.PushWarning("[blockout] " + e);
        if (Level.Kit is RingTowerKit tower) tower.ToMoon += () => CallDeferred(MethodName.ToMoon);
    }
}
