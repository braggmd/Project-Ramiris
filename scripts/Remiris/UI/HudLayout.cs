using System.Collections.Generic;
using Godot;
using Remiris.Core;

namespace Remiris.UI;

/// <summary>Menus pass 2 (12/11): a full-screen frame around one movable HUD piece. The piece keeps its own anchors and
/// layout code untouched; the frame only shifts by the player's offset (AccessOptions.HudOffset, a fraction of the screen).</summary>
public partial class HudHolder : Control
{
    public string Id = "";
    public static readonly List<HudHolder> All = new();
    public Control Piece => GetChildCount() > 0 ? GetChild(0) as Control : null;

    public override void _EnterTree() { if (!All.Contains(this)) All.Add(this); }
    public override void _ExitTree() => All.Remove(this);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ProcessMode = ProcessModeEnum.Always;   // the layout editor moves pieces while the game is paused
        Place();
    }

    public override void _Process(double delta) => Place();

    public void Place()
    {
        var want = (AccessOptions.HudOffset(Id) * GetViewportRect().Size).Round();
        if (Position != want) Position = want;
    }

    /// <summary>Puts a frame between the piece and its parent, at the piece's place among its siblings.</summary>
    public static HudHolder Wrap(Control piece, string id)
    {
        if (piece == null || piece.GetParent() is not Node parent) return null;
        if (parent is HudHolder already) return already;
        int at = piece.GetIndex();
        var h = new HudHolder { Id = id, Name = "Hud_" + id };
        h.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        parent.RemoveChild(piece);
        parent.AddChild(h);
        parent.MoveChild(h, at);
        h.AddChild(piece);
        return h;
    }

    public static HudHolder Find(string id)
    {
        foreach (var h in All) if (h.Id == id && IsInstanceValid(h) && h.IsInsideTree()) return h;
        return null;
    }
}

/// <summary>Menus pass 2 (12/11), Oriid: "personalize their HUD". Settings > INTERFACE > MOVE HUD PIECES.
/// The settings and pause pages step aside and the HUD shows every piece with a frame and its name.
/// Pad: L1 / R1 pick a piece, D-pad or left stick moves it (hold to go faster), Square puts it back, Triangle puts all back,
/// Cross or Circle is done. Keyboard: Tab / Q / E pick, arrows move, R puts back, Backspace all, Enter or Esc done.
/// Mouse: drag a frame. Saved with the other settings on close.</summary>
public partial class HudLayoutEditor : CanvasLayer
{
    public static HudLayoutEditor Current { get; private set; }
    public static bool Active => Current != null && IsInstanceValid(Current);
    public int Selected { get; private set; }
    public string SelectedId => AccessOptions.HudPieces[Selected];
    public System.Action Closed;

    readonly List<CanvasLayer> _hidden = new();
    readonly List<(CanvasItem item, Color mod, bool vis)> _forced = new();
    readonly List<(Label l, string text)> _placeholders = new();
    Control _draw;
    Label _help, _title;
    float _held;
    bool _drag;
    Vector2 _dragFrom, _dragStart;

    /// <summary>Opens the editor over whatever is on screen. Call from a menu; the menu is hidden until Done.</summary>
    public static HudLayoutEditor Open(Node from, System.Action closed = null)
    {
        if (Active) return Current;
        var ed = new HudLayoutEditor { Closed = closed };
        from.GetTree().Root.AddChild(ed);   // last child of the root: its _Input runs before every page's
        return ed;
    }

    public override void _Ready()
    {
        Current = this;
        Layer = 120;
        ProcessMode = ProcessModeEnum.Always;
        StepAside(GetTree().Root);
        ForceShown();
        var veil = new ColorRect { Color = new Color(0.03f, 0.03f, 0.05f, HudHolder.All.Count > 0 ? 0.22f : 0.7f), MouseFilter = Control.MouseFilterEnum.Ignore };
        veil.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(veil);
        _draw = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _draw.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _draw.Draw += DrawFrames;
        AddChild(_draw);
        var plate = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };   // a dark plate so the help reads over any scene
        var ps = new StyleBoxFlat { BgColor = new Color(0.04f, 0.04f, 0.06f, 0.86f), BorderColor = new Color(MenuNav.Edge, 0.6f) };
        ps.SetBorderWidthAll(1); ps.SetCornerRadiusAll(8); ps.SetContentMarginAll(14); ps.ContentMarginLeft = ps.ContentMarginRight = 24;
        plate.AddThemeStyleboxOverride("panel", ps);
        plate.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        plate.GrowHorizontal = Control.GrowDirection.Both; plate.GrowVertical = Control.GrowDirection.Both;
        AddChild(plate);
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.Alignment = BoxContainer.AlignmentMode.Center;
        plate.AddChild(box);
        _title = UiKit.Text("", 26, UiKit.Gold);
        if (UiKit.Body != null) _title.AddThemeFontOverride("font", UiKit.Body);
        _title.HorizontalAlignment = HorizontalAlignment.Center;
        box.AddChild(_title);
        _help = UiKit.Text("", 17, UiKit.Ink);
        if (UiKit.Body != null) _help.AddThemeFontOverride("font", UiKit.Body);
        _help.HorizontalAlignment = HorizontalAlignment.Center;
        _help.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
        _help.AddThemeConstantOverride("outline_size", 5);
        Keys.Bind(_help, () => Keys.Pad
            ? $"{Keys.Chip(InputActions.PolarityRadial)} / {Keys.Chip(InputActions.Stealth)}  pick a piece    D-pad / stick  move    {Keys.West("")}  put back    {Keys.North("")}  all back    {Keys.Accept} / {Keys.Back}  done"
            : "Tab / Q / E  pick a piece    arrows  move    mouse  drag    R  put back    Backspace  all back    Enter / Esc  done");
        box.AddChild(_help);
        Remiris.Audio.AudioHooks.Play("ui_confirm");
        UpdateTitle();
    }

    void UpdateTitle() => _title.Text = $"MOVE HUD:  {AccessOptions.HudPieceNames[Selected]}" + (Shown(SelectedId) ? "" : "  (turned off)");

    static bool Shown(string id) => id switch
    {
        "vitals" => AccessOptions.HudVitals, "hands" => AccessOptions.HudHands, "prompts" => AccessOptions.HudPrompts,
        "messages" => AccessOptions.HudMessages, _ => true,
    };

    void StepAside(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is CanvasLayer cl && (c is SettingsMenu || c is PauseMenu || c is TitleScreen) && cl.Visible) { cl.Visible = false; _hidden.Add(cl); continue; }
            if (c is not HudLayoutEditor) StepAside(c);
        }
    }

    void ForceShown()
    {
        foreach (var h in HudHolder.All)
        {
            if (!IsInstanceValid(h) || !h.IsInsideTree() || h.Piece == null) continue;
            for (Node n = h.Piece; n != null && n is not CanvasLayer; n = n.GetParent())
                if (n is CanvasItem ci) { _forced.Add((ci, ci.Modulate, ci.Visible)); ci.Visible = true; var m = ci.Modulate; m.A = 1f; ci.Modulate = m; }
            if (h.Piece is Label l && string.IsNullOrWhiteSpace(l.Text)) { _placeholders.Add((l, l.Text)); l.Text = AccessOptions.HudPieceNames[System.Array.IndexOf(AccessOptions.HudPieces, h.Id)]; }
        }
    }

    public void Done()
    {
        if (!Active) return;
        for (int i = _forced.Count - 1; i >= 0; i--) { var (ci, mod, vis) = _forced[i]; if (IsInstanceValid(ci)) { ci.Modulate = mod; ci.Visible = vis; } }
        foreach (var (l, t) in _placeholders) if (IsInstanceValid(l)) l.Text = t;
        foreach (var cl in _hidden) if (IsInstanceValid(cl)) cl.Visible = true;
        GameOptions.Set(() => { });   // save the layout with the other settings
        Current = null;
        Remiris.Audio.AudioHooks.Play("ui_back");
        QueueFree();
        Closed?.Invoke();
    }

    public void Pick(int dir)
    {
        Selected = Mathf.PosMod(Selected + dir, AccessOptions.HudPieces.Length);
        Remiris.Audio.AudioHooks.Play("ui_move");
        UpdateTitle();
        _draw.QueueRedraw();
    }

    public void ResetSelected() { AccessOptions.SetHudOffset(SelectedId, Vector2.Zero); Place(); }
    public void ResetAll() { foreach (var id in AccessOptions.HudPieces) AccessOptions.SetHudOffset(id, Vector2.Zero); Place(); }

    /// <summary>Moves the selected piece by a number of screen pixels, kept on screen.</summary>
    public void Nudge(Vector2 px)
    {
        var vp = _draw.GetViewportRect().Size;
        if (vp.X <= 0 || vp.Y <= 0) return;
        var id = SelectedId;
        var off = AccessOptions.HudOffset(id) * vp + px;
        var r = PieceRect(id, Vector2.Zero);   // where the piece is built
        off.X = Mathf.Clamp(off.X, -r.Position.X, vp.X - r.End.X);
        off.Y = Mathf.Clamp(off.Y, -r.Position.Y, vp.Y - r.End.Y);
        AccessOptions.SetHudOffset(id, off / vp);
        Place();
    }

    void Place()
    {
        foreach (var h in HudHolder.All) if (IsInstanceValid(h) && h.IsInsideTree()) h.Place();
        _draw.QueueRedraw();
    }

    /// <summary>The piece's screen rect at a given offset (built place when zero). Empty pieces get a readable box.</summary>
    public Rect2 PieceRect(string id, Vector2? atOffset = null)
    {
        var h = HudHolder.Find(id);
        var vp = _draw?.GetViewportRect().Size ?? new Vector2(1600, 900);
        Rect2 r;
        if (h?.Piece != null)
        {
            r = h.Piece.GetGlobalRect();
            if (h.Piece.Scale != Vector2.One) r = new Rect2(h.Piece.GlobalPosition, h.Piece.Size * h.Piece.Scale);
            r.Position -= h.Position;   // back to the built place
        }
        else r = id switch
        {
            "vitals" => new Rect2(16, 16, 260, 40), "hands" => new Rect2(vp.X - 240, vp.Y - 130, 224, 114),
            "prompts" => new Rect2(vp.X / 2 - 260, vp.Y - 132, 520, 40), "messages" => new Rect2(vp.X / 2 - 300, 24, 600, 30),
            _ => new Rect2(vp.X / 2 - 420, 52, 840, 30),
        };
        if (r.Size.X < 160f || r.Size.Y < 28f) r = new Rect2(r.GetCenter() - new Vector2(Mathf.Max(r.Size.X, 160f), Mathf.Max(r.Size.Y, 28f)) / 2f, new Vector2(Mathf.Max(r.Size.X, 160f), Mathf.Max(r.Size.Y, 28f)));
        r.Position += (atOffset ?? AccessOptions.HudOffset(id) * vp);
        return r;
    }

    void DrawFrames()
    {
        var font = ThemeDB.FallbackFont;
        for (int i = 0; i < AccessOptions.HudPieces.Length; i++)
        {
            var id = AccessOptions.HudPieces[i];
            var r = PieceRect(id).Grow(6f);
            bool sel = i == Selected;
            _draw.DrawRect(r, sel ? new Color(1f, 0.74f, 0.36f, 0.16f) : new Color(1f, 1f, 1f, 0.05f));
            _draw.DrawRect(r, sel ? MenuNav.Edge : new Color(1f, 1f, 1f, 0.45f), false, sel ? 3f : 1.5f);
            string name = AccessOptions.HudPieceNames[i] + (Shown(id) ? "" : " (off)");
            var at = new Vector2(r.Position.X, r.Position.Y > 30f ? r.Position.Y - 8f : r.End.Y + 20f);
            _draw.DrawString(font, at, name, HorizontalAlignment.Left, -1, sel ? 18 : 14, sel ? UiKit.Gold : new Color(1, 1, 1, 0.75f));
        }
    }

    public override void _Process(double delta)
    {
        float d = (float)delta;
        var dir = MenuNav.PadDir();
        Vector2 v = new(dir.X, dir.Y);
        if (Input.IsKeyPressed(Key.Left)) v.X -= 1; if (Input.IsKeyPressed(Key.Right)) v.X += 1;
        if (Input.IsKeyPressed(Key.Up)) v.Y -= 1; if (Input.IsKeyPressed(Key.Down)) v.Y += 1;
        if (v == Vector2.Zero) { _held = 0f; return; }
        _held += d;
        float speed = _held < Shared.Constants.StickRepeatDelay ? Shared.Constants.HudMoveSlow : _held < Shared.Constants.HudMoveFastAfter ? Shared.Constants.HudMoveMid : Shared.Constants.HudMoveFast;   // tap = a nudge, hold = faster
        Nudge(v.Normalized() * speed * d);
    }

    public override void _Input(InputEvent e)
    {
        MenuNav.Feed(e);
        var vp = GetViewport();
        if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left)
        {
            if (mb.Pressed)
                for (int i = 0; i < AccessOptions.HudPieces.Length; i++)
                    if (PieceRect(AccessOptions.HudPieces[i]).Grow(6f).HasPoint(mb.Position))
                    { if (i != Selected) { Selected = i; UpdateTitle(); } _drag = true; _dragFrom = mb.Position; _dragStart = AccessOptions.HudOffset(SelectedId) * _draw.GetViewportRect().Size; break; }
            if (!mb.Pressed) _drag = false;
            vp.SetInputAsHandled(); return;
        }
        if (e is InputEventMouseMotion mm)
        {
            if (_drag) { var cur = AccessOptions.HudOffset(SelectedId) * _draw.GetViewportRect().Size; Nudge(_dragStart + (mm.Position - _dragFrom) - cur); }
            vp.SetInputAsHandled(); return;
        }
        bool pressed = e.IsPressed() && !e.IsEcho();
        if (pressed)
        {
            if (e is InputEventJoypadButton jb)
            {
                switch (jb.ButtonIndex)
                {
                    case JoyButton.LeftShoulder: Pick(-1); break;
                    case JoyButton.RightShoulder: Pick(1); break;
                    case JoyButton.X: ResetSelected(); break;
                    case JoyButton.Y: ResetAll(); break;
                    case JoyButton.A: case JoyButton.B: case JoyButton.Start: Done(); break;
                }
            }
            else if (e is InputEventKey k)
            {
                switch (k.PhysicalKeycode)
                {
                    case Key.Tab: Pick(k.ShiftPressed ? -1 : 1); break;
                    case Key.Q: Pick(-1); break;
                    case Key.E: Pick(1); break;
                    case Key.R: ResetSelected(); break;
                    case Key.Backspace: ResetAll(); break;
                    case Key.Enter: case Key.KpEnter: case Key.Escape: Done(); break;
                }
            }
        }
        vp.SetInputAsHandled();   // nothing reaches the pages or the game while editing
    }

    public override void _ExitTree() { if (Current == this) Current = null; }
}
