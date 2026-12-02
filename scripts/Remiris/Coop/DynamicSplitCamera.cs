using Godot;
using Remiris.Shared;

namespace Remiris.Coop;

/// <summary>
/// v9 co-op prototype (OPTION): one shared overhead view while the players are close, two views when they part.
/// Cost control is built in from the start:
/// - The main viewport is P1's view. Only one extra SubViewport exists (P2), and it shares the main World3D, so nothing
///   in the scene is duplicated. It does not render at all while the view is shared (UpdateMode Disabled).
/// - While split, both views drop their 3D render scale to CoopSplitRenderScale, so two views cost about one view's pixels.
///   CPU work (culling, draw calls, shadows) still doubles; the plan's budget section covers that.
/// Inputs (turning) come from the two stand-ins; a real P1 PlayerController hookup is the WS1 work in the plan.
/// </summary>
public partial class DynamicSplitCamera : Node
{
    public Node3D A { get; private set; }
    public Node3D B { get; private set; }
    public readonly SplitCamState State = new();
    public SplitFrame Last { get; private set; }
    public Camera3D CamA { get; private set; }
    public Camera3D CamB { get; private set; }
    public SubViewport ViewB { get; private set; }
    public TextureRect Overlay { get; private set; }
    public Label TagA { get; private set; }
    public Label TagB { get; private set; }
    public Label Status { get; private set; }
    /// <summary>Heading of each view. One value while shared.</summary>
    public float YawA, YawB;
    /// <summary>Set to a reason to force two views (labyrinth door, a one-player scene). Null for the normal rule.</summary>
    public string ForcedReason;
    /// <summary>Frames in which P2's viewport actually rendered. Tests read it to prove the shared view costs one render.</summary>
    public int ViewBRenders { get; private set; }
    public bool ShowStatus = true;
    ShaderMaterial _mat;
    float _baseScale = 1f;

    public void Bind(Node3D a, Node3D b, float yaw)
    {
        A = a; B = b; YawA = YawB = yaw;
        var root = GetViewport();
        _baseScale = root.Scaling3DScale;

        CamA = new Camera3D { Name = "CoopCamA", Fov = 60f, Current = true };
        AddChild(CamA);

        ViewB = new SubViewport { Name = "CoopViewB", World3D = root.World3D, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, HandleInputLocally = false };
        AddChild(ViewB);
        CamB = new Camera3D { Name = "CoopCamB", Fov = 60f, Current = true };
        ViewB.AddChild(CamB);

        var layer = new CanvasLayer { Name = "CoopSplitLayer", Layer = 5 };
        AddChild(layer);
        _mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/coop_split.gdshader") };
        Overlay = new TextureRect { Name = "CoopSplitOverlay", Texture = ViewB.GetTexture(), Material = _mat, Visible = false,
            StretchMode = TextureRect.StretchModeEnum.Scale, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = Control.MouseFilterEnum.Ignore };
        Overlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(Overlay);
        TagA = MakeTag(layer, "P1", new Color("#E8C27A"));
        TagB = MakeTag(layer, "P2", new Color("#8FC3E0"));
        Status = new Label { Name = "CoopStatus", Position = new Vector2(16, 12) };
        Status.AddThemeFontSizeOverride("font_size", 16);
        Status.AddThemeColorOverride("font_outline_color", Colors.Black);
        Status.AddThemeConstantOverride("outline_size", 5);
        layer.AddChild(Status);
        Tick(0f);
    }

    static Label MakeTag(CanvasLayer layer, string text, Color c)
    {
        var l = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center, Size = new Vector2(60, 30) };
        l.AddThemeFontSizeOverride("font_size", 22);
        l.AddThemeColorOverride("font_color", c);
        l.AddThemeColorOverride("font_outline_color", Colors.Black);
        l.AddThemeConstantOverride("outline_size", 6);
        layer.AddChild(l);
        return l;
    }

    /// <summary>Turn input for each player (radians this frame). While shared, either player turns the one view.</summary>
    public void Turn(float da, float db)
    {
        if (!State.Split) { YawA += da + db; YawB = YawA; }
        else { YawA += da; YawB += db; }
    }

    public override void _Process(double delta) => Tick((float)delta);

    public void Tick(float dt)
    {
        if (A == null || B == null || !IsInstanceValid(A) || !IsInstanceValid(B)) return;
        var a = A.GlobalPosition; var b = B.GlobalPosition;
        var f = State.Step(a, b, dt, ForcedReason, SplitCamState.YawGap(YawA, YawB), YawA);
        Last = f;
        if (State.InMergeBand && f.Split)   // ease P2's heading onto P1's so the views can join without a jump
            YawB += SplitCamState.YawGap(YawB, YawA) * (1f - Mathf.Exp(-Constants.CoopYawAlignRate * dt));
        if (!f.Split) YawB = YawA;

        var size = GetViewport().GetVisibleRect().Size;
        CamA.GlobalTransform = SplitCamState.Pose(f.Split ? f.TargetA : (a + b) * 0.5f, YawA, f.Boom);
        if (f.Split)
        {
            CamB.GlobalTransform = SplitCamState.Pose(f.TargetB, YawB, f.Boom);
            if (ViewB.Size != (Vector2I)size) ViewB.Size = (Vector2I)size;
        }
        // Cost: P2's view renders only while split, and both views shrink their 3D resolution then.
        ViewB.RenderTargetUpdateMode = f.Split ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        float scale = f.Split ? Constants.CoopSplitRenderScale * _baseScale : _baseScale;
        GetViewport().Scaling3DScale = scale;
        ViewB.Scaling3DScale = scale;
        if (f.Split) ViewBRenders++;

        var dir = SplitCamState.ScreenDir(a, b, YawA);
        Overlay.Visible = f.Split;
        _mat.SetShaderParameter("dir", dir);
        _mat.SetShaderParameter("size", size);
        _mat.SetShaderParameter("line_px", f.LineWidth);

        // P1 / P2 tags over each body, projected through the view that shows that body (Framer's tag rule).
        TagA.Position = (CamA.UnprojectPosition(a + Vector3.Up * 2.3f) - TagA.Size * 0.5f).Clamp(Vector2.Zero, size - TagA.Size);
        var camForB = f.Split ? CamB : CamA;
        TagB.Position = (camForB.UnprojectPosition(b + Vector3.Up * 2.3f) - TagB.Size * 0.5f).Clamp(Vector2.Zero, size - TagB.Size);
        Status.Visible = ShowStatus;
        if (ShowStatus)
            Status.Text = $"CO-OP PROTOTYPE   {(f.Split ? "SPLIT (" + f.Reason + ")" : "SHARED")}   apart {f.FlatDistance:0.0} m   height gap {f.HeightGap:0.0} m   render scale {scale:0.00}\n"
                        + "P1: WASD move, Space jump, Q/E turn, pad 1     P2: IJKL move, Enter jump, U/O turn, pad 2     F7 force split";
    }

    public override void _ExitTree()
    {
        var vp = GetViewport();
        if (vp != null) vp.Scaling3DScale = _baseScale;
    }
}
