using Godot;
using Remiris.Core;
using Remiris.Player;

namespace Remiris.Tuning;

/// <summary>
/// v6.2.5 Hub tuning pillar: stamina.regen dial (Framer dress) + "F2 PANEL" hologram board filtered to LastWing.
/// </summary>
public partial class TuningPillar : Node3D
{
    TuningStation _dial;
    Area3D _panelZone;
    Label3D _panelPrompt, _panelLabel;
    PlayerController _nearPanel;
    public int PanelOpens { get; private set; }
    public TuningStation Dial => _dial;

    public override void _Ready()
    {
        if (!LiveTuning.StationsVisibleInTestGrounds) { Visible = false; return; }

        _dial = TuningStation.Make("StaminaDial", "stamina.regen", "Hub", TuningStationKind.Dial, Vector3.Zero, 0f);
        AddChild(_dial);

        // Framer: small hologram board under dial labeled F2 PANEL (gold accent sparingly)
        var boardMat = new StandardMaterial3D
        {
            AlbedoTexture = EngineCalls.Load<Texture2D>("res://textures/ui/tuning/readout_backing.png"),
            AlbedoColor = Colors.White,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            EmissionEnabled = true,
            Emission = TuningStation.ColGold,
            EmissionEnergyMultiplier = 1.4f,
            EmissionTexture = EngineCalls.Load<Texture2D>("res://textures/ui/tuning/readout_backing.png"),
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        var board = new MeshInstance3D
        {
            Name = "F2PanelBoard",
            Mesh = new QuadMesh { Size = new Vector2(0.55f, 0.22f) },
            Position = new Vector3(0.0f, 0.85f, 0.55f),
            MaterialOverride = boardMat
        };
        AddChild(board);
        _panelLabel = new Label3D
        {
            Text = "F2 PANEL",
            Position = new Vector3(0f, 0.85f, 0.57f),
            FontSize = 32,
            PixelSize = 0.01f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Modulate = TuningStation.ColGold,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        AddChild(_panelLabel);

        _panelZone = new Area3D { Monitoring = true, Monitorable = false, Position = new Vector3(0f, 0f, 1.0f) };
        _panelZone.CollisionLayer = 0; _panelZone.CollisionMask = 1;
        _panelZone.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1.6f, 2.2f, 1.4f) } });
        AddChild(_panelZone);
        _panelPrompt = new Label3D
        {
            Text = "Interact: Full Tuning panel",
            Position = new Vector3(0f, 0.55f, 1.1f),
            FontSize = 24,
            PixelSize = 0.01f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Visible = false,
            Modulate = TuningStation.ColBlue
        };
        AddChild(_panelPrompt);
        _panelZone.BodyEntered += b =>
        {
            var p = b as PlayerController ?? b.GetParent() as PlayerController;
            if (p != null) { _nearPanel = p; _panelPrompt.Visible = true; }
        };
        _panelZone.BodyExited += b =>
        {
            var p = b as PlayerController ?? b.GetParent() as PlayerController;
            if (p == _nearPanel) { _nearPanel = null; _panelPrompt.Visible = false; }
        };
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_nearPanel == null) return;
        if (TuningStation.Active != null) return;
        if (e.IsActionPressed(InputActions.Use))
        {
            PanelOpens++;
            string wing = LiveTuning.LastWing;
            _nearPanel.TuningUi?.OpenFiltered(wing);
            Input.MouseMode = Input.MouseModeEnum.Visible;
            _nearPanel.Post($"Tuning panel · filter: {wing}");
            GetViewport().SetInputAsHandled();
        }
    }
}
