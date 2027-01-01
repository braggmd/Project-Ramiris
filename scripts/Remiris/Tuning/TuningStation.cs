using System;
using Godot;
using Remiris.Audio;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Tuning;

public enum TuningStationKind { Dial, Lever, Slider, Weight }

/// <summary>
/// v6.2.5 world tuning control — Framer hologram dress v1 plates on dark metal/gold emitter bases.
/// Forms/sizes/interaction from v6.2.4. Colours: Blue #40C8FF, Amber #FFB030, Red #FF4040, Gold #D6AA50.
/// </summary>
public partial class TuningStation : Node3D
{
    public const float ZoneDepth = 1.5f;
    public const float DimDistance = 6f;
    public const float FrameBlend = 0.25f;
    public const float HoldRampAfter = 0.4f;
    public const float HoldRate = 10f;
    public const string PlateDir = "res://textures/ui/tuning/";

    // Framer colour lock
    public static readonly Color ColBlue = new("40C8FF");
    public static readonly Color ColAmber = new("FFB030");
    public static readonly Color ColRed = new("FF4040");
    public static readonly Color ColGold = new("D6AA50");

    [Export] public string ParamKey = "";
    [Export] public string Wing = "Hub";
    [Export] public TuningStationKind Kind = TuningStationKind.Dial;
    [Export] public bool Locked;

    Area3D _zone;
    Label3D _readout, _prompt, _rangeLbl;
    MeshInstance3D _base, _prop, _plate, _readoutBoard;
    StandardMaterial3D _plateMat, _propMat;
    Texture2D _texBlue, _texAmber, _texRed;
    PlayerController _inside, _engaged;
    float _holdT, _repeatAcc, _frameT;
    bool _framing;
    float _savedYaw, _savedPitch;
    public float Pose01 { get; private set; }
    public bool Engaged => _engaged != null;
    public string PromptText => _prompt?.Text ?? "";
    public int Steps { get; private set; }
    public static TuningStation Active { get; private set; }

    public static TuningStation Make(string name, string key, string wing, TuningStationKind kind, Vector3 pos, float yawDeg = 0f)
    {
        var s = new TuningStation { Name = name, ParamKey = key, Wing = wing, Kind = kind };
        s.Position = pos;
        s.RotationDegrees = new Vector3(0, yawDeg, 0);
        return s;
    }

    public override void _Ready()
    {
        if (!LiveTuning.StationsVisibleInTestGrounds) { Visible = false; SetProcess(false); return; }
        LoadPlateTextures();
        BuildMeshes();
        _zone = new Area3D { Monitoring = true, Monitorable = false };
        _zone.CollisionLayer = 0; _zone.CollisionMask = 1;
        var shape = new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(2.2f, 2.4f, ZoneDepth) },
            Position = new Vector3(0f, 1.0f, ZoneDepth * 0.55f)
        };
        _zone.AddChild(shape);
        AddChild(_zone);
        _zone.BodyEntered += b => { if (AsPlayer(b) is { } p) { _inside = p; _prompt.Visible = true; LiveTuning.VisitWing(Wing); } };
        _zone.BodyExited += b => { if (AsPlayer(b) == _inside) { if (_engaged == _inside) Exit(); _inside = null; _prompt.Visible = false; } };

        LiveTuning.Changed += OnChanged;
        RefreshReadout();
        ApplyPose(LiveTuning.Get(ParamKey));
    }

    public override void _ExitTree()
    {
        LiveTuning.Changed -= OnChanged;
        if (Active == this) Active = null;
    }

    static PlayerController AsPlayer(Node3D b) => b as PlayerController ?? b.GetParent() as PlayerController;

    void OnChanged(string key, float oldV, float newV, string source)
    {
        if (key != ParamKey) return;
        ApplyPose(newV);
        RefreshReadout();
    }

    void LoadPlateTextures()
    {
        string stem = Kind switch
        {
            TuningStationKind.Dial => "dial_plate",
            TuningStationKind.Lever => "lever_arc_plate",
            TuningStationKind.Slider => "vslider_plate",
            TuningStationKind.Weight => "rail_plate",
            _ => "dial_plate"
        };
        _texBlue = EngineCalls.Load<Texture2D>($"{PlateDir}{stem}_blue.png");
        _texAmber = EngineCalls.Load<Texture2D>($"{PlateDir}{stem}_amber.png");
        _texRed = EngineCalls.Load<Texture2D>($"{PlateDir}{stem}_red.png");
    }

    static StandardMaterial3D MetalMat(bool goldTrim = false) => new()
    {
        AlbedoColor = goldTrim ? ColGold : new Color(0.12f, 0.12f, 0.14f),
        Metallic = goldTrim ? 0.85f : 0.7f,
        Roughness = goldTrim ? 0.35f : 0.55f,
    };

    static StandardMaterial3D PlateMat(Texture2D tex) => new()
    {
        AlbedoTexture = tex,
        AlbedoColor = Colors.White,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        EmissionEnabled = true,
        Emission = ColBlue,
        EmissionEnergyMultiplier = 1.75f,
        EmissionTexture = tex,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Disabled,
    };

    MeshInstance3D Quad(Vector2 size, Vector3 pos, StandardMaterial3D mat, string name = "Plate")
    {
        var mi = new MeshInstance3D
        {
            Name = name,
            Mesh = new QuadMesh { Size = size },
            Position = pos,
            MaterialOverride = mat
        };
        AddChild(mi);
        return mi;
    }

    void BuildMeshes()
    {
        // Dark metal emitter base + thin gold trim (Framer)
        _base = new MeshInstance3D { Name = "EmitterBase" };
        _base.MaterialOverride = MetalMat();
        AddChild(_base);
        var trim = new MeshInstance3D { Name = "GoldTrim", MaterialOverride = MetalMat(goldTrim: true) };
        AddChild(trim);

        _plateMat = PlateMat(_texBlue);
        _propMat = new StandardMaterial3D
        {
            AlbedoColor = ColBlue,
            EmissionEnabled = true,
            Emission = ColBlue,
            EmissionEnergyMultiplier = 2.0f,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        };
        _prop = new MeshInstance3D { Name = "Indicator", MaterialOverride = _propMat };
        AddChild(_prop);

        switch (Kind)
        {
            case TuningStationKind.Dial:
                // square pedestal ~0.7 m, dial plate ~0.9 m floating
                _base.Mesh = new BoxMesh { Size = new Vector3(0.7f, 0.55f, 0.7f) };
                _base.Position = new Vector3(0f, 0.275f, 0f);
                trim.Mesh = new BoxMesh { Size = new Vector3(0.74f, 0.04f, 0.74f) };
                trim.Position = new Vector3(0f, 0.56f, 0f);
                _plate = Quad(new Vector2(0.95f, 0.95f), new Vector3(0f, 1.35f, 0.05f), _plateMat, "DialPlate");
                _prop.Mesh = new BoxMesh { Size = new Vector3(0.03f, 0.03f, 0.38f) }; // needle
                _prop.Position = new Vector3(0f, 1.35f, 0.08f);
                break;
            case TuningStationKind.Lever:
                _base.Mesh = new BoxMesh { Size = new Vector3(0.7f, 0.25f, 0.7f) };
                _base.Position = new Vector3(0f, 0.125f, 0f);
                trim.Mesh = new BoxMesh { Size = new Vector3(0.74f, 0.03f, 0.74f) };
                trim.Position = new Vector3(0f, 0.26f, 0f);
                _plate = Quad(new Vector2(1.0f, 0.75f), new Vector3(0f, 0.95f, -0.05f), _plateMat, "LeverArc");
                // physical lever
                _prop.Mesh = new BoxMesh { Size = new Vector3(0.07f, 0.95f, 0.07f) };
                _prop.Position = new Vector3(0f, 0.55f, 0.15f);
                _propMat.AlbedoColor = new Color(0.35f, 0.35f, 0.38f);
                _propMat.EmissionEnergyMultiplier = 0.2f;
                _propMat.Transparency = BaseMaterial3D.TransparencyEnum.Disabled;
                _propMat.ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel;
                _propMat.Metallic = 0.8f;
                break;
            case TuningStationKind.Slider:
                _base.Mesh = new BoxMesh { Size = new Vector3(0.55f, 0.35f, 0.55f) };
                _base.Position = new Vector3(0f, 0.175f, 0f);
                trim.Mesh = new BoxMesh { Size = new Vector3(0.58f, 0.03f, 0.58f) };
                trim.Position = new Vector3(0f, 0.36f, 0f);
                _plate = Quad(new Vector2(0.45f, 1.35f), new Vector3(0f, 1.15f, 0.05f), _plateMat, "VSlider");
                _prop.Mesh = new BoxMesh { Size = new Vector3(0.32f, 0.06f, 0.08f) };
                _prop.Position = new Vector3(0f, 1.15f, 0.1f);
                break;
            case TuningStationKind.Weight:
                _base.Mesh = new BoxMesh { Size = new Vector3(1.6f, 0.22f, 0.55f) };
                _base.Position = new Vector3(0f, 0.11f, 0f);
                trim.Mesh = new BoxMesh { Size = new Vector3(1.64f, 0.03f, 0.58f) };
                trim.Position = new Vector3(0f, 0.23f, 0f);
                _plate = Quad(new Vector2(1.7f, 0.42f), new Vector3(0f, 0.72f, 0.05f), _plateMat, "Rail");
                _prop.Mesh = new TorusMesh { InnerRadius = 0.02f, OuterRadius = 0.12f };
                _prop.Position = new Vector3(0f, 0.72f, 0.1f);
                _prop.RotationDegrees = new Vector3(90f, 0f, 0f);
                break;
        }

        // readout backing plate (Framer)
        var backTex = EngineCalls.Load<Texture2D>($"{PlateDir}readout_backing.png");
        var backMat = PlateMat(backTex);
        backMat.Emission = ColBlue;
        backMat.EmissionEnergyMultiplier = 1.4f;
        float ry = Kind == TuningStationKind.Weight ? 1.15f : Kind == TuningStationKind.Lever ? 1.55f : 1.95f;
        _readoutBoard = Quad(new Vector2(0.85f, 0.28f), new Vector3(0f, ry, 0.12f), backMat, "ReadoutBacking");

        _readout = new Label3D
        {
            Name = "Readout",
            Position = new Vector3(0f, ry, 0.14f),
            FontSize = 48,
            PixelSize = 0.01f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            OutlineSize = 6,
            OutlineModulate = new Color(0, 0, 0, 0.7f),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        AddChild(_readout);
        _rangeLbl = new Label3D
        {
            Position = new Vector3(0f, ry - 0.18f, 0.14f),
            FontSize = 22,
            PixelSize = 0.01f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Modulate = ColBlue,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        AddChild(_rangeLbl);
        _prompt = new Label3D
        {
            Text = "Interact: Tune",
            Position = new Vector3(0f, 0.15f, 0.9f),
            FontSize = 26,
            PixelSize = 0.01f,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Visible = false,
            Modulate = ColBlue
        };
        AddChild(_prompt);
        AddChild(new Marker3D { Name = "FrameCam", Position = new Vector3(0f, 1.3f, 2.2f) });
    }

    void RefreshReadout()
    {
        if (_readout == null || string.IsNullOrEmpty(ParamKey) || !LiveTuning.Has(ParamKey)) return;
        var e = LiveTuning.Meta(ParamKey);
        float v = LiveTuning.Get(ParamKey);
        bool ch = LiveTuning.IsChanged(ParamKey);
        string unit = string.IsNullOrEmpty(e.Unit) ? "" : " " + e.Unit;
        // live values on the readout (Framer numbers on boards are examples only)
        _readout.Text = $"{v:0.##}{unit}";
        _rangeLbl.Text = $"{e.Label}\nRANGE {e.Min:0.##}–{e.Max:0.##}{unit}  (def {e.Default:0.##})";
        var col = Locked ? ColRed : ch ? ColAmber : ColBlue;
        _readout.Modulate = col;
        _rangeLbl.Modulate = col;
        ApplyPlateState(Locked ? _texRed : ch ? _texAmber : _texBlue, col);
        if (_propMat != null && Kind != TuningStationKind.Lever)
        {
            _propMat.AlbedoColor = new Color(col.R, col.G, col.B, 0.9f);
            _propMat.Emission = col;
        }
    }

    void ApplyPlateState(Texture2D tex, Color emit)
    {
        if (_plateMat == null) return;
        _plateMat.AlbedoTexture = tex;
        _plateMat.EmissionTexture = tex;
        _plateMat.Emission = emit;
        _plateMat.EmissionEnergyMultiplier = 1.75f;
        if (_plate != null) _plate.MaterialOverride = _plateMat;
    }

    void ApplyPose(float value)
    {
        if (!LiveTuning.Has(ParamKey) || _prop == null) return;
        var e = LiveTuning.Meta(ParamKey);
        Pose01 = Mathf.InverseLerp(e.Min, e.Max, value);
        switch (Kind)
        {
            case TuningStationKind.Dial:
                _prop.RotationDegrees = new Vector3(0f, 0f, Mathf.Lerp(-135f, 135f, Pose01));
                break;
            case TuningStationKind.Lever:
                _prop.RotationDegrees = new Vector3(Mathf.Lerp(-40f, 40f, Pose01), 0f, 0f);
                break;
            case TuningStationKind.Slider:
                _prop.Position = new Vector3(0f, Mathf.Lerp(0.55f, 1.75f, Pose01), 0.1f);
                break;
            case TuningStationKind.Weight:
                _prop.Position = new Vector3(Mathf.Lerp(-0.72f, 0.72f, Pose01), 0.72f, 0.1f);
                break;
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_engaged != null)
        {
            if (e.IsActionPressed(InputActions.Use) || e.IsActionPressed("ui_cancel") || e.IsActionPressed(InputActions.ReleaseMouse))
            { Exit(); GetViewport().SetInputAsHandled(); return; }
            if (e.IsActionPressed("ui_text_backspace") || (e is InputEventKey kk && kk.Pressed && !kk.Echo && kk.Keycode == Godot.Key.Backspace))
            { LiveTuning.Reset(ParamKey, $"world:{Wing.ToLowerInvariant()}"); AudioHooks.Play("ui_back"); GetViewport().SetInputAsHandled(); return; }
            return;
        }
        if (_inside == null || Locked) return;
        if (e.IsActionPressed(InputActions.Use))
        {
            Enter(_inside);
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        float d = (float)delta;
        if (_readout != null && _inside == null)
        {
            var players = GetTree().GetNodesInGroup("player");
            float nearest = 99f;
            foreach (var n in players) if (n is Node3D p) nearest = Mathf.Min(nearest, p.GlobalPosition.DistanceTo(GlobalPosition));
            float a = nearest > DimDistance ? Mathf.Clamp(1.3f - (nearest - DimDistance) * 0.15f, 0.25f, 1f) : 1f;
            var c = _readout.Modulate; c.A = a; _readout.Modulate = c;
            if (_rangeLbl != null) { var r = _rangeLbl.Modulate; r.A = a; _rangeLbl.Modulate = r; }
        }

        if (_framing && _engaged != null)
        {
            _frameT += d;
            float k = Mathf.Clamp(_frameT / FrameBlend, 0f, 1f);
            var to = GlobalPosition - _engaged.GlobalPosition; to.Y = 0f;
            if (to.LengthSquared() > 0.01f)
            {
                float wantYaw = Mathf.Atan2(-to.X, -to.Z);
                _engaged.Rotation = new Vector3(0f, Mathf.LerpAngle(_engaged.Rotation.Y, wantYaw, k), 0f);
            }
            _engaged.Cam?.SetPitch(Mathf.Lerp(_savedPitch, -0.15f, k));
            if (k >= 1f) _framing = false;
        }

        if (_engaged == null) return;
        int dir = 0;
        if (Input.IsActionPressed(InputActions.MoveLeft) || Input.IsActionPressed("ui_left")) dir -= 1;
        if (Input.IsActionPressed(InputActions.MoveRight) || Input.IsActionPressed("ui_right")) dir += 1;
        if (dir == 0)
        {
            if (Input.IsPhysicalKeyPressed(Godot.Key.A) || Input.IsPhysicalKeyPressed(Godot.Key.Left)) dir -= 1;
            if (Input.IsPhysicalKeyPressed(Godot.Key.D) || Input.IsPhysicalKeyPressed(Godot.Key.Right)) dir += 1;
        }
        if (dir == 0) { _holdT = 0f; _repeatAcc = 0f; return; }
        int mult = Input.IsActionPressed(InputActions.Sprint) ? 5 : 1;
        if (_holdT <= 0f) { Step(dir * mult); _holdT = 0.0001f; _repeatAcc = 0f; }
        else
        {
            _holdT += d;
            if (_holdT >= HoldRampAfter)
            {
                _repeatAcc += d * HoldRate;
                while (_repeatAcc >= 1f) { Step(dir * mult); _repeatAcc -= 1f; }
            }
        }
    }

    void Step(int steps)
    {
        if (!LiveTuning.Has(ParamKey) || steps == 0) return;
        var e = LiveTuning.Meta(ParamKey);
        LiveTuning.Set(ParamKey, LiveTuning.Get(ParamKey) + steps * e.Step, $"world:{Wing.ToLowerInvariant()}");
        Steps += Mathf.Abs(steps);
        AudioHooks.Play("ui_move");
    }

    public void Enter(PlayerController p)
    {
        if (p == null || Locked) return;
        if (Active != null && Active != this) Active.Exit();
        _engaged = p; Active = this;
        LiveTuning.VisitWing(Wing);
        _prompt.Text = "A/D or D-pad step · hold ramp · Shift x5 · Backspace reset · Circle / B / E / Esc back";
        _prompt.Visible = true;
        _savedYaw = p.Rotation.Y;
        _savedPitch = p.Cam?.Pitch ?? 0f;
        _frameT = 0f; _framing = true; _holdT = 0f;
        AudioHooks.Play("ui_open");
        p.Post($"Tuning: {LiveTuning.Meta(ParamKey).Label}");
    }

    public void Exit()
    {
        if (_engaged == null) return;
        _framing = false;
        if (_engaged.Cam != null) _engaged.Cam.SetPitch(_savedPitch);
        _prompt.Text = "Interact: Tune";
        if (_inside == null) _prompt.Visible = false;
        AudioHooks.Play("ui_close");
        _engaged = null;
        if (Active == this) Active = null;
    }

    public void DebugStep(int steps) => Step(steps);
}
