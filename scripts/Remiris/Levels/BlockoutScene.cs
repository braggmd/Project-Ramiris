using System.Linq;
using Godot;
using Remiris.Player;

namespace Remiris.Levels;

/// <summary>v9.0 M5 (OPTION): a bare scene for walking a block-out. `-- --level=hoarfrost` (SceneSwitcher loads this
/// scene), or run res://scenes/blockout.tscn directly. Sky, a low dusk sun, the player at the first room's entry.
/// `--level-labels` names every object; `--level-nofoes` leaves the foes out.</summary>
public partial class BlockoutScene : Node3D
{
    public const string ScenePath = "res://scenes/blockout.tscn";
    public static string Requested =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--level="))?.Substring("--level=".Length) ?? "hoarfrost";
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
        Level = Blockout.Build(this, Requested, Vector3.Up * 80f, Player,   // high: the player resets below y -30, and Hoarfrost goes 42 m down
            !OS.GetCmdlineUserArgs().Contains("--level-nofoes"));
        var first = Level.Data.Rooms.FirstOrDefault();
        if (first != null) Player.TeleportTo(Level.Entry(first.Id), Mathf.Pi);
        foreach (var e in Level.Data.Errors) GD.PushWarning("[blockout] " + e);
    }
}
