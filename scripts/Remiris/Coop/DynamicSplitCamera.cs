using Godot;
using Remiris.Core;
using Remiris.Shared;

namespace Remiris.Coop;

/// <summary>
/// v9 co-op prototype: one shared overhead view while the players are close, two views when they part.
/// Cost control is built in from the start:
/// - The main viewport is P1's view. Only one extra SubViewport exists (P2), and it shares the main World3D, so nothing
///   in the scene is duplicated. It does not render at all while the view is shared (UpdateMode Disabled).
/// - While split, both views drop their 3D render scale to CoopSplitRenderScale, so two views cost about one view's pixels.
///   CPU work (culling, draw calls, shadows) still doubles; the plan's budget section covers that.
/// Inputs (turning) come from the two stand-ins; a real P1 PlayerController hookup is the WS1 work in the plan.
/// </summary>
public partial class DynamicSplitCamera : Node
{
    /// <summary>
    /// Partner cue while split (Oriid 12/02, second pass): a small see-through arrow is always there and shows direction only.
    /// Holding the HUD button shows the rest for that player: the arrow at full strength, the range and above / below words,
    /// and the ground ring. Each player holds their own button; their half and their ring answer.
    /// </summary>
    public System.Func<bool> HudHeldA = () => false, HudHeldB = () => false;
    public bool HudA { get; private set; }
    public bool HudB { get; private set; }
    public Node2D PointerA { get; private set; }
    public Node2D PointerB { get; private set; }
    public Label PointerTextA { get; private set; }
    public Label PointerTextB { get; private set; }
    public Node3D RingA { get; private set; }
    public Node3D RingB { get; private set; }
    public static readonly Color ColA = new("#E8C27A"), ColB = new("#8FC3E0");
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
        CoopSeatMark.Put(a, ColA); CoopSeatMark.Put(b, ColB);   // playtest R4: seat colour at the feet and on the body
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
        _mat = new ShaderMaterial { Shader = EngineCalls.Load<Shader>("res://shaders/coop_split.gdshader") };
        Overlay = new TextureRect { Name = "CoopSplitOverlay", Texture = ViewB.GetTexture(), Material = _mat, Visible = false,
            StretchMode = TextureRect.StretchModeEnum.Scale, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = Control.MouseFilterEnum.Ignore };
        Overlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(Overlay);
        TagA = MakeTag(layer, "P1", ColA);
        TagB = MakeTag(layer, "P2", ColB);
        // P1's half shows an arrow toward P2 in P2's colour, and the other way round.
        (PointerA, PointerTextA) = MakePointer(layer, "PointerToP2", ColB);
        (PointerB, PointerTextB) = MakePointer(layer, "PointerToP1", ColA);
        RingA = MakeRing(A, ColB); RingB = MakeRing(B, ColA);
        // Playtest R4: the status lines wrap inside the screen (they ran off the right edge at 1280 px).
        Status = new Label { Name = "CoopStatus", AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Ignore };
        Status.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        Status.OffsetLeft = 16; Status.OffsetRight = -16; Status.OffsetTop = 96;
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

    static (Node2D, Label) MakePointer(CanvasLayer layer, string name, Color c)
    {
        var root = new Node2D { Name = name, Visible = false, Scale = Vector2.One * Constants.CoopPointerScale, Modulate = new Color(1f, 1f, 1f, Constants.CoopPointerAlpha) };
        var pts = new[] { new Vector2(22, 0), new Vector2(-12, -15), new Vector2(-5, 0), new Vector2(-12, 15) };   // chevron pointing +x
        root.AddChild(new Polygon2D { Polygon = pts, Color = c });
        root.AddChild(new Line2D { Points = new[] { pts[0], pts[1], pts[2], pts[3], pts[0] }, Width = 2.5f, DefaultColor = new Color(0.05f, 0.05f, 0.06f, 0.9f) });
        layer.AddChild(root);
        var l = new Label { Name = name + "Text", Visible = false, Size = new Vector2(140, 26), HorizontalAlignment = HorizontalAlignment.Center };
        l.AddThemeFontSizeOverride("font_size", 15);
        l.AddThemeColorOverride("font_color", c);
        l.AddThemeColorOverride("font_outline_color", Colors.Black);
        l.AddThemeConstantOverride("outline_size", 5);
        layer.AddChild(l);
        return (root, l);
    }

    /// <summary>Ground ring around a player with a pip on the side the partner is on. The pip sits farther out the farther the partner is.</summary>
    static Node3D MakeRing(Node3D body, Color partner)
    {
        var ring = new Node3D { Name = "PartnerRing", Visible = false, TopLevel = true };
        var mat = new StandardMaterial3D { AlbedoColor = partner with { A = 0.8f }, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = true };
        ring.AddChild(new MeshInstance3D { Name = "Band", Mesh = new TorusMesh { InnerRadius = 0.95f, OuterRadius = 1.05f, Rings = 32, RingSegments = 6 }, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var pip = new MeshInstance3D { Name = "Pip", Mesh = new PrismMesh { Size = new Vector3(0.45f, 0.6f, 0.06f) }, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        pip.RotationDegrees = new Vector3(-90f, 0f, 0f);   // lies flat, tip toward -Z (forward)
        var arm = new Node3D { Name = "Arm" };
        arm.AddChild(pip);
        ring.AddChild(arm);
        body.AddChild(ring);
        return ring;
    }

    void TickRing(Node3D ring, Vector3 self, Vector3 partner, bool on)
    {
        ring.Visible = on;   // only while that player holds the HUD button
        if (!on) return;
        ring.GlobalPosition = self + Vector3.Up * 0.06f;
        var flat = new Vector3(partner.X - self.X, 0f, partner.Z - self.Z);
        var arm = ring.GetNode<Node3D>("Arm");
        if (flat.LengthSquared() > 1e-4f) arm.Rotation = new Vector3(0f, Mathf.Atan2(-flat.X, -flat.Z), 0f);
        // range: the pip moves from the band (at the split distance) out to 2 m from it (at 3x the split distance)
        float k = Mathf.Clamp((flat.Length() - Constants.CoopSplitDistance) / (2f * Constants.CoopSplitDistance), 0f, 1f);
        arm.GetNode<Node3D>("Pip").Position = new Vector3(0f, 0f, -(1.35f + 2f * k));
    }

    void TickPointer(Node2D arrow, Label text, Camera3D cam, Vector3 self, Vector3 partner, float yaw, Vector2 size, Vector2 dir, float side, string who, bool on, bool hud)
    {
        arrow.Visible = on; text.Visible = on && hud;
        if (!on) return;
        // Faint and small by default so it never blocks the view; full strength while the HUD button is held.
        float wantA = hud ? Constants.CoopPointerAlphaHud : Constants.CoopPointerAlpha;
        arrow.Modulate = arrow.Modulate with { A = Mathf.MoveToward(arrow.Modulate.A, wantA, 6f * (float)GetProcessDeltaTime()) };
        if (arrow.Modulate.A <= 0f) arrow.Modulate = arrow.Modulate with { A = wantA };
        var from = cam.UnprojectPosition(self + Vector3.Up * 1f);
        var v = SplitCamState.ScreenDir(self, partner, yaw);
        arrow.Position = SplitCamState.PointerPos(from, v, size, dir, side, Constants.CoopPointerInset);
        arrow.Rotation = v.Angle();
        if (text.Visible)
        {
            text.Text = SplitCamState.PointerText(who, self, partner);
            text.Position = (arrow.Position - v * 46f - text.Size * 0.5f).Clamp(Vector2.Zero, (size - text.Size).Max(Vector2.Zero));
        }
    }

    /// <summary>Turn input for each player (radians this frame). While shared, either player turns the one view.</summary>
    public void Turn(float da, float db)
    {
        if (!State.Split) { YawA += da + db; YawB = YawA; }
        else { YawA += da; YawB += db; }
    }

    public override void _Process(double delta) { long fc = Remiris.Playtest.FrameCost.Begin(); Timed_Process(delta); Remiris.Playtest.FrameCost.End(Remiris.Playtest.FrameCost.Split, fc); }   // v9 perf pass: per-system meter
    void Timed_Process(double delta) => Tick((float)delta);

    public void Tick(float dt)
    {
        if (A == null || B == null || !IsInstanceValid(A) || !IsInstanceValid(B)) return;
        var a = A.GlobalPosition; var b = B.GlobalPosition;
        ArenaTick(a, b);
        var f = State.Step(a, b, dt, ForcedReason, SplitCamState.YawGap(YawA, YawB), YawA);
        Last = f;
        if (State.InMergeBand && f.Split)   // ease P2's heading onto P1's so the views can join without a jump
            YawB += SplitCamState.YawGap(YawB, YawA) * (1f - Mathf.Exp(-Constants.CoopYawAlignRate * dt));
        if (!f.Split) YawB = YawA;

        var size = GetViewport().GetVisibleRect().Size;
        CamA.GlobalTransform = Walled(f.Split || State.Focus != null ? f.TargetA : (a + b) * 0.5f, YawA, f.Boom, out _boomA);
        WallPullA = f.Boom - _boomA;
        if (f.Split)
        {
            CamB.GlobalTransform = Walled(f.TargetB, YawB, f.Boom, out _boomB);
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
        // Oriid 12/02 14:33 ET: hidden unless the HUD button is held. Split: your own tag in your half. Shared: either
        // player holding shows both, since both bodies are on the one screen.
        HudA = HudHeldA(); HudB = HudHeldB();
        TagA.Visible = f.Split ? HudA : HudA || HudB;
        TagB.Visible = f.Split ? HudB : HudA || HudB;
        TagA.Position = (CamA.UnprojectPosition(a + Vector3.Up * 2.3f) - TagA.Size * 0.5f).Clamp(Vector2.Zero, size - TagA.Size);
        var camForB = f.Split ? CamB : CamA;
        TagB.Position = (camForB.UnprojectPosition(b + Vector3.Up * 2.3f) - TagB.Size * 0.5f).Clamp(Vector2.Zero, size - TagB.Size);
        // Partner cue: only while split; while shared both players are already on the one screen.
        TickPointer(PointerA, PointerTextA, CamA, a, b, YawA, size, dir, -1f, "P2", f.Split, HudA);
        TickPointer(PointerB, PointerTextB, CamB, b, a, YawB, size, dir, +1f, "P1", f.Split, HudB);
        TickRing(RingA, a, b, f.Split && HudA);
        TickRing(RingB, b, a, f.Split && HudB);
        Status.Visible = ShowStatus;
        if (ShowStatus)
            Status.Text = $"CO-OP PROTOTYPE   {(f.Split ? "SPLIT (" + f.Reason + ")" : "SHARED")}   apart {f.FlatDistance:0.0} m   height gap {f.HeightGap:0.0} m   render scale {scale:0.00}\n"
                        + "P1: WASD move, Space jump, mouse or right stick turn, pad 1     P2: IJKL move, Enter jump, U/O turn, pad 2\n"
                        + "Hold V (P1) / N (P2) / touchpad or Xbox Share: HUD     F7 force split     pad 2 Start: join, hold to leave (F11)";
    }

    // ---- v9 co-op polish: Keeper arenas and walls
    /// <summary>The Keeper fight the view frames, or null. Set by the session (tests may set it).</summary>
    public System.Func<(Vector3 at, float radius)?> Arena;
    public bool InArena => State.Focus != null;
    float _boomA, _boomB;
    public float BoomA => _boomA;
    /// <summary>Metres the walls took off the camera boom last frame (0 when nothing was in the way).</summary>
    public float WallPullA { get; private set; }

    void ArenaTick(Vector3 a, Vector3 b)
    {
        var ar = Arena?.Invoke();
        var mid = (a + b) * 0.5f;
        if (ar is { } x && new Vector2(x.at.X - mid.X, x.at.Z - mid.Z).Length() <= x.radius + Constants.CoopSplitDistance)
        { State.Focus = x.at; State.ArenaRadius = x.radius; }
        else { State.Focus = null; State.ArenaRadius = 0f; }
    }

    Transform3D Walled(Vector3 target, float yaw, float boom, out float used)
    {
        var pose = SplitCamState.Pose(target, yaw, boom);
        var look = target + Vector3.Up * Constants.CoopLookHeight;
        float? hit = null;
        var space = GetViewport()?.World3D?.DirectSpaceState;
        if (space != null)
        {
            using var q = PhysicsRayQueryParameters3D.Create(look, pose.Origin, 1u);
            var ex = new Godot.Collections.Array<Rid>();
            if (A is CollisionObject3D ca) ex.Add(ca.GetRid());
            if (B is CollisionObject3D cb) ex.Add(cb.GetRid());
            q.Exclude = ex;
            for (int tries = 0; tries < 4; tries++)   // walls only: bodies, foes and props in the way do not pull the camera in
            {
                var r = space.IntersectRay(q);
                if (r.Count == 0) break;
                var col = r["collider"].AsGodotObject();
                if (col is StaticBody3D || col is CsgShape3D) { hit = look.DistanceTo((Vector3)r["position"]); break; }
                ex.Add((Rid)r["rid"]); q.Exclude = ex;
            }
        }
        used = SplitCamState.WallBoom(boom, hit);
        return used < boom ? SplitCamState.Pose(target, yaw, used) : pose;
    }

    public override void _ExitTree()
    {
        CoopSeatMark.Take(A, false); CoopSeatMark.Take(B, false);   // solo again: no seat colour
        var vp = GetViewport();
        if (vp != null) vp.Scaling3DScale = _baseScale;
    }
}
