using System.Collections.Generic;
using Godot;
using Remiris.Core;
using Remiris.Movement;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;
using Remiris.World;

namespace Remiris.Debugging;

/// <summary>Feel Yard behind the Day 1 door. Distances are [GUESS] and live on F3. No tutorial copy.</summary>
public partial class FeelYard : Node3D
{
    public static FeelYard Live { get; private set; }
    public static readonly Vector3 Origin = new(100f, 3f, -120f);
    public int Beat { get; private set; }
    public int Respawns { get; private set; }
    public int Popups { get; private set; }
    public TrainingDummy Dummy { get; private set; }
    public MeshInstance3D Mannequin { get; private set; }
    public Vector3[] Starts { get; private set; } = System.Array.Empty<Vector3>();
    PlayerController _player;

    public static float Gap => LiveTuning.Get("feel.gap", Constants.FeelGap);
    public static float Rail => LiveTuning.Get("feel.rail", Constants.FeelRail);
    public static float Ledge => LiveTuning.Get("feel.ledge", Constants.FeelLedge);
    public static float Beam => LiveTuning.Get("feel.beam", Constants.FeelBeam);
    public static float WallLedge => LiveTuning.Get("feel.wall_ledge", Constants.FeelWallLedge);
    public static float Drop => LiveTuning.Get("feel.drop", Constants.FeelDrop);
    public static float SprintJumpReach => Constants.SprintSpeed * (2f * Constants.JumpSpeed / Constants.Gravity);

    public static FeelYard Build(Node parent)
    {
        parent.GetNodeOrNull("FeelYard")?.QueueFree();
        var yard = new FeelYard { Name = "FeelYard" };
        parent.AddChild(yard);
        yard.GlobalPosition = Origin;
        yard.Lay();
        return yard;
    }

    public override void _EnterTree() => Live = this;
    public override void _ExitTree() { if (Live == this) Live = null; }

    public override void _PhysicsProcess(double delta) => Watch();

    public void Watch()
    {
        if (_player == null || !GodotObject.IsInstanceValid(_player) || Starts.Length == 0) return;
        var at = _player.GlobalPosition;
        for (int i = Starts.Length - 1; i >= 0; i--)
            if (at.Z >= Starts[i].Z - 0.4f) { Beat = i; break; }
        if (at.Y < Starts[Beat].Y - 2f) Respawn();
    }

    public void Enter(PlayerController player)
    {
        _player = player;
        Beat = 0;
        player.Movement.Teleport(Starts[0], Mathf.Pi);
        Popups = 0;
    }

    public void Respawn()
    {
        if (_player == null || Starts.Length == 0) return;
        Respawns++;
        _player.Movement.Teleport(Starts[Beat], Mathf.Pi);
    }

    void Lay()
    {
        float z = 0f;
        var starts = new List<Vector3>();
        Vector3 At(float ahead, float up) => GlobalPosition + new Vector3(0f, up, ahead);

        starts.Add(At(z, 0.05f));
        Box("Walk1", new Vector3(4f, 0.5f, 2f), At(z + 1f, -0.25f), Greybox.Walk);

        z = 2f;
        float gap = Snap(Gap);
        Box("Pit1", new Vector3(4f, 1.2f, gap), At(z + gap * 0.5f, -0.68f), Greybox.Hazard());
        z += gap;
        starts.Add(At(z + 0.5f, 0.05f));
        Box("Walk2", new Vector3(4f, 0.5f, 3f), At(z + 1.5f, -0.25f), Greybox.Walk);

        z += 4f;
        float rail = Snap(Rail);
        starts.Add(At(z - 1f, 0.05f));
        Box("Rail", new Vector3(3f, rail, 0.2f), At(z, rail * 0.5f), Greybox.Vault());
        Box("Walk3", new Vector3(4f, 0.5f, 3f), At(z + 2f, -0.25f), Greybox.Walk);

        z += 4f;
        float ledge = Snap(Ledge);
        starts.Add(At(z - 1.5f, 0.05f));
        Box("Ledge", new Vector3(3f, ledge, 2f), At(z + 1f, ledge * 0.5f), Greybox.Climb());
        Box("LedgeLip", new Vector3(3f, 0.1f, 0.1f), At(z, ledge + 0.05f), Greybox.Edge);
        Box("Walk4", new Vector3(4f, 0.5f, 2f), At(z + 3f, -0.25f), Greybox.Walk);

        z += 5f;
        float beam = Snap(Beam);
        starts.Add(At(z - 0.5f, 0.05f));
        Box("Walk5", new Vector3(4f, 0.5f, 5f), At(z + 2f, -0.25f), Greybox.Walk);
        Box("Beam", new Vector3(3f, 0.4f, 4f), At(z + 2f, beam + 0.2f), Greybox.Vault());

        z += 6f;
        float shelf = Snap(WallLedge);
        starts.Add(At(z - 0.5f, 0.05f));
        Box("Walk6", new Vector3(3f, 0.5f, 4f), At(z + 1.5f, -0.25f), Greybox.Walk);
        var wall = Box("RunWall", new Vector3(0.5f, 3f, 6f), At(z + 3f, 1.5f) + Vector3.Right * 1.2f, Greybox.Climb());
        wall.AddToGroup(WallRunSurface.Mark);
        wall.AddToGroup(WallRunSurface.City);
        wall.AddToGroup(WallRunSurface.SetPiece);
        Box("WallLip", new Vector3(0.5f, 0.1f, 6f), At(z + 3f, 3.05f) + Vector3.Right * 1.2f, Greybox.Edge);
        Box("Shelf", new Vector3(1.2f, 0.2f, 1.5f), At(z + 5.5f, shelf) + Vector3.Right * 0.4f, Greybox.Climb());
        Box("ShelfLip", new Vector3(1.2f, 0.1f, 0.1f), At(z + 4.75f, shelf + 0.15f) + Vector3.Right * 0.4f, Greybox.Edge);
        Box("MissPit", new Vector3(3f, 3f, 2f), At(z + 5.5f, -1.6f), Greybox.Hazard());

        z += 8f;
        float drop = Snap(Drop);
        starts.Add(At(z, 0.05f - drop));
        Box("PitFloor", new Vector3(6f, 0.5f, 6f), At(z + 2f, -drop - 0.25f), Greybox.Walk);
        Dummy = GD.Load<PackedScene>("res://scenes/dummy.tscn").Instantiate<TrainingDummy>();
        Dummy.Name = "FeelDummy";
        Dummy.Freeze = true;
        AddChild(Dummy);
        Dummy.GlobalPosition = At(z + 3f, -drop);

        starts.Add(Dummy.GlobalPosition);
        Starts = starts.ToArray();
        Dressing();
    }

    void Dressing()
    {
        Mannequin = new MeshInstance3D
        {
            Name = "Mannequin",
            Mesh = new CapsuleMesh { Height = Constants.CapsuleHeight, Radius = Constants.CapsuleRadius },
            MaterialOverride = Greybox.Walk,
        };
        AddChild(Mannequin);
        Mannequin.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = Constants.CapsuleRadius * 0.92f, Height = Constants.CapsuleRadius * 1.84f },
            Position = new Vector3(0f, Constants.CapsuleHeight * 0.5f - Constants.CapsuleRadius, 0f),
            MaterialOverride = Greybox.Edge,
        });
        PlaceMannequin(GlobalPosition + new Vector3(-1.15f, 0f, 0.6f));
        float[] rulers = { 0.5f, 1f, 2f, 3f };
        for (int i = 0; i < rulers.Length; i++)
        {
            float h = rulers[i];
            var ruler = Box("Ruler" + i, new Vector3(0.4f, h, 0.4f), GlobalPosition + new Vector3(-1.55f, h * 0.5f, 0.35f + i * 0.5f), Greybox.Walk);
            ruler.AddChild(new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.42f, 0.08f, 0.42f) },
                Position = new Vector3(0f, h * 0.5f - 0.04f, 0f),
                MaterialOverride = Greybox.Edge,
            });
            ruler.AddChild(new Label3D
            {
                Text = h.ToString("0.0") + " m",
                FontSize = 48,
                OutlineSize = 8,
                Position = new Vector3(0f, h * 0.5f + 0.25f, 0f),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                Modulate = Colors.White,
            });
        }
    }

    StaticBody3D Box(string name, Vector3 size, Vector3 at, Material mat)
    {
        var body = new StaticBody3D { Name = name };
        AddChild(body);
        body.GlobalPosition = at;
        body.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = mat });
        return body;
    }

    public void PlaceMannequin(Vector3 feet)
    {
        if (Mannequin == null) return;
        Mannequin.GlobalPosition = feet + Vector3.Up * (Constants.CapsuleHeight * 0.5f);
    }

    static float Snap(float v) => Mathf.Round(v * 2f) * 0.5f;
}

/// <summary>Framer greybox. Unshaded so the hex reads on screen.
/// Walk #808080. Climb #A8896A with a 10 cm #1C1C1C edge mesh.
/// Vault/slide: generated 45° stripes, 20 cm, #7C8A2E on #808080.
/// Hazard: generated 45° hatch, 25 cm, #D0209A on #1C1C1C.
/// The interactable rim is a white mesh shell, not a 2 px screen outline.</summary>
public static class Greybox
{
    public static StandardMaterial3D Walk => Flat(new Color("808080"));
    public static StandardMaterial3D Edge => Flat(new Color("1C1C1C"));
    public static StandardMaterial3D Climb() => Flat(new Color("A8896A"));
    public static StandardMaterial3D Vault() => Hatch(new Color("7C8A2E"), new Color("808080"), 0.20f);
    public static StandardMaterial3D Hazard() => Hatch(new Color("D0209A"), new Color("1C1C1C"), 0.25f);

    public static StandardMaterial3D Flat(Color color) => new()
    {
        AlbedoColor = color,
        Roughness = 1f,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
    };

    /// <summary>One texture repeat is 1 m. Diagonal bands are <paramref name="metres"/> wide. Triplanar, so every face keeps that pitch.</summary>
    public static StandardMaterial3D Hatch(Color a, Color b, float metres)
    {
        const int n = 64;
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgb8);
        float stripePx = Mathf.Max(1f, metres * n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float diag = (x + y) * 0.70710678f;
                bool on = ((int)(diag / stripePx)) % 2 == 0;
                img.SetPixel(x, y, on ? a : b);
            }
        var tex = ImageTexture.CreateFromImage(img);
        return new StandardMaterial3D
        {
            AlbedoTexture = tex,
            AlbedoColor = Colors.White,
            Roughness = 1f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.Nearest,
            Uv1Triplanar = true,
            Uv1WorldTriplanar = true,
            Uv1Scale = Vector3.One,
        };
    }
}

/// <summary>Day 1 door. Use opens the placeholder card. Enter on the card is the only way in.</summary>
public partial class DayOneDoor : StaticBody3D
{
    public const string Title = "Lockdown, Day 1";
    public const string Subline = "Player 2 can join here.";
    public const string Tag = "[PLACEHOLDER — Luna]";
    public DayOneCard Card { get; private set; }
    PlayerController _player;

    public static DayOneDoor Spawn(Node parent, Vector3 at)
    {
        var door = new DayOneDoor { Name = "DayOneDoor" };
        parent.AddChild(door);
        door.GlobalPosition = at;
        var size = new Vector3(1.5f, 2.5f, 0.2f);
        door.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } });
        // White shell. About 2 cm per side: a mesh stand-in for the 2 px outline.
        door.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size + new Vector3(0.04f, 0.04f, 0.02f) },
            MaterialOverride = Greybox.Flat(Colors.White),
            Position = new Vector3(0f, 0f, -0.012f),
        });
        door.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = size },
            MaterialOverride = Greybox.Flat(new Color("808080")),
            Position = new Vector3(0f, 0f, 0.01f),
        });
        door.Card = new DayOneCard { Name = "DayOneCard" };
        door.AddChild(door.Card);
        door.Card.Entered += door.Pass;
        return door;
    }

    public override void _PhysicsProcess(double _)
    {
        _player ??= GetTree()?.GetFirstNodeInGroup("player") as PlayerController;
        if (_player == null || Card.IsOpen) return;
        if (_player.GlobalPosition.DistanceTo(GlobalPosition) > 2.2f) return;
        if (Input.IsActionJustPressed(InputActions.Use)) Card.Open();
    }

    void Pass()
    {
        Card.Close();
        var yard = GetParent()?.GetNodeOrNull<FeelYard>("FeelYard") ?? FeelYard.Build(GetParent());
        yard.Enter(_player);
    }
}

public partial class DayOneCard : CanvasLayer
{
    public bool IsOpen { get; private set; }
    public Label TitleLabel { get; private set; }
    public Label SubLabel { get; private set; }
    public Label TagLabel { get; private set; }
    public event System.Action Entered;

    public override void _Ready()
    {
        Layer = 40;
        Visible = false;
        var panel = new PanelContainer();
        var box = new StyleBoxFlat { BgColor = new Color(0.08f, 0.08f, 0.1f, 0.94f) };
        box.SetContentMarginAll(18);
        panel.AddThemeStyleboxOverride("panel", box);
        panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        panel.OffsetLeft = -220; panel.OffsetRight = 220; panel.OffsetTop = -90; panel.OffsetBottom = 90;
        AddChild(panel);
        var col = new VBoxContainer();
        panel.AddChild(col);
        TitleLabel = Line(DayOneDoor.Title, 28, Colors.White);
        SubLabel = Line(DayOneDoor.Subline, 18, new Color(0.8f, 0.8f, 0.8f));
        TagLabel = Line(DayOneDoor.Tag, 14, new Color(0.7f, 0.55f, 0.3f));
        col.AddChild(TitleLabel);
        col.AddChild(SubLabel);
        col.AddChild(TagLabel);
        var enter = new Button { Text = "Enter" };
        enter.Pressed += () => Entered?.Invoke();
        col.AddChild(enter);
    }

    public void Open() { Visible = true; IsOpen = true; }
    public void Close() { Visible = false; IsOpen = false; }
    public void Confirm() => Entered?.Invoke();

    static Label Line(string text, int size, Color color)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        label.Modulate = color;
        return label;
    }
}
