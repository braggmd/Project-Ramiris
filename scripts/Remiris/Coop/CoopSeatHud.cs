using Godot;
using Remiris.Player;
using Remiris.UI;

namespace Remiris.Coop;

/// <summary>
/// C1 (v9 co-op): seat 2's HUD. Seat 1 keeps the full solo HUD. Seat 2 gets a compact vitals card (health,
/// stamina, Ramiris, what each hand holds) in a screen corner on its own half, and its power wheel, hotkey wheel and
/// inventory move out of its hidden full HUD into this layer. While split, both players' wheels open in the middle of
/// their own half instead of the middle of the screen, so a wheel never sits on the divider.
/// [GUESS] corner rule: the corner furthest toward seat 2's side, never top-left (seat 1's vitals live there).
/// </summary>
public partial class CoopSeatHud : CanvasLayer
{
    public PlayerController Seat1, Seat2;
    public DynamicSplitCamera Rig;
    public PanelContainer Card { get; private set; }
    public Control Wheels2 { get; private set; }
    /// <summary>Which corner the card sits in: "TR", "BR" or "BL".</summary>
    public string Corner { get; private set; } = "TR";
    ProgressBar _hp, _st, _en;
    readonly System.Collections.Generic.List<(Control c, Node home)> _moved = new();
    Label _hands;

    public static CoopSeatHud Attach(Node parent, PlayerController seat1, PlayerController seat2, DynamicSplitCamera rig)
    {
        var h = new CoopSeatHud { Name = "CoopSeatHud", Layer = 6, Seat1 = seat1, Seat2 = seat2, Rig = rig };
        parent.AddChild(h);
        return h;
    }

    public override void _Ready()
    {
        var hud2 = Seat2.Hud;
        if (hud2 != null) hud2.Visible = false;
        Wheels2 = new Control { Name = "Seat2Wheels", MouseFilter = Control.MouseFilterEnum.Ignore };
        Wheels2.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(Wheels2);
        if (hud2 != null)
            foreach (Control c in new Control[] { hud2.Picker, hud2.Hotkeys, hud2.Inventory })
                if (c != null) { _moved.Add((c, c.GetParent())); c.Reparent(Wheels2, false); }

        Card = new PanelContainer { Name = "Seat2Card", MouseFilter = Control.MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(230, 0) };
        Card.AddThemeStyleboxOverride("panel", UiKit.Feather());   // UI rework 12/10: the same soft feather and slim bars as seat 1's HUD
        var vb = new VBoxContainer();
        vb.AddThemeConstantOverride("separation", 3);
        Card.AddChild(vb);
        var title = new Label { Text = "P2" };
        title.AddThemeColorOverride("font_color", DynamicSplitCamera.ColB);
        title.AddThemeFontSizeOverride("font_size", 15);
        vb.AddChild(title);
        _hp = Bar(vb, RemirisHud.HealthFill, 7);
        _st = Bar(vb, new Color("#C9B98F"), 4);
        _st.Visible = false;   // seat 1 hides stamina too (Oriid 11/30: sprint, dodge and swings spend none)
        _en = Bar(vb, RemirisHud.RamiriFill, 5);
        _hands = new Label();
        _hands.AddThemeFontSizeOverride("font_size", 12);
        vb.AddChild(_hands);
        AddChild(Card);
    }

    static ProgressBar Bar(Control parent, Color c, int h = 10)
    {
        var b = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(180, h) };
        b.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = c });
        var back = new StyleBoxFlat { BgColor = new Color(0.05f, 0.04f, 0.03f, 0.8f), BorderColor = new Color(RemirisHud.BarEdge, 0.95f) }; back.SetBorderWidthAll(1);
        b.AddThemeStyleboxOverride("background", back);
        parent.AddChild(b);
        return b;
    }

    public override void _Process(double delta)
    {
        if (Seat2 == null || !IsInstanceValid(Seat2) || Rig == null) return;
        var size = GetViewport().GetVisibleRect().Size;
        _hp.MaxValue = Seat2.Health.MaxHealth; _hp.Value = Seat2.Health.Current;
        _st.MaxValue = Seat2.Stamina.Max; _st.Value = Seat2.Stamina.Current;
        _en.MaxValue = Seat2.Energy.MaxEnergy; _en.Value = Seat2.Energy.Energy;
        _hands.Text = $"L {Seat2.HeldIn(Remiris.Field.Hand.Left)?.Def.Name ?? "power"}   R {Seat2.HeldIn(Remiris.Field.Hand.Right)?.Def.Name ?? "power"}";
        // UI rework 12/10: in step with seat 1's HUD - hand names only on the debug HUD (F9), Ramiri only once a power is held
        bool dbg = Remiris.Shared.DebugSettings.DebugHud;
        if (_hands.Visible != dbg) _hands.Visible = dbg;
        bool noPower = Remiris.Story.Labyrinths.Gating && Remiris.Story.Labyrinths.ClearedCount == 0;
        if (_en.Visible == noPower) _en.Visible = !noPower;

        bool split = Rig.Last.Split;
        var dir = split ? SplitCamState.ScreenDir(Rig.A.GlobalPosition, Rig.B.GlobalPosition, Rig.YawA) : Vector2.Right;
        // the corner furthest toward seat 2's side, top-left excluded
        var corners = new (string id, Vector2 p)[] { ("TR", new Vector2(size.X, 0)), ("BR", size), ("BL", new Vector2(0, size.Y)) };
        float best = float.MinValue;
        foreach (var (id, p) in corners)
        {
            float s = (p - size * 0.5f).Dot(dir);
            if (s > best + 1f) { best = s; Corner = id; }
        }
        var cs = Card.Size; const float m = 16f;
        Card.Position = Corner switch
        {
            "TR" => new Vector2(size.X - cs.X - m, m),
            "BR" => new Vector2(size.X - cs.X - m, size.Y - cs.Y - 120f),
            _ => new Vector2(m, size.Y - cs.Y - 120f),
        };
        // wheels open in the middle of their own half while split
        var shift = split ? dir * Mathf.Min(size.X, size.Y) * 0.25f : Vector2.Zero;
        SetShift(Wheels2, shift);
        if (Seat1?.Hud != null) { SetShift(Seat1.Hud.Picker, -shift); SetShift(Seat1.Hud.Hotkeys, -shift); }
    }

    static void SetShift(Control c, Vector2 shift)
    {
        if (c == null) return;
        c.OffsetLeft = shift.X; c.OffsetRight = shift.X; c.OffsetTop = shift.Y; c.OffsetBottom = shift.Y;
    }

    public override void _ExitTree()
    {
        // hand seat 2's wheels back to its own HUD, so they live and die with seat 2
        foreach (var (c, home) in _moved)
            if (IsInstanceValid(c) && IsInstanceValid(home) && c.GetParent() != home) c.Reparent(home, false);
        _moved.Clear();
        if (Seat2 != null && IsInstanceValid(Seat2) && Seat2.Hud != null) Seat2.Hud.Visible = true;
        if (Seat1?.Hud != null && IsInstanceValid(Seat1.Hud)) { SetShift(Seat1.Hud.Picker, Vector2.Zero); SetShift(Seat1.Hud.Hotkeys, Vector2.Zero); }
    }
}
