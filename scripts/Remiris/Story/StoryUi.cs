using Godot;
using Remiris.Core;

namespace Remiris.Story;

/// <summary>The campaign's talk and story text, objective line and prompt. Lines carry the [DRAFT - Claude] tag.
///
/// Dialogue look, Oriid direct 12/02/2026 (vault design/shared/UI_dialogue_and_menu_direction_oriid_2026-12-02.md):
/// - Style C, the open-world talk: the speaker's name and line float above the speaker's head, the options sit beside the
///   player. Used whenever <see cref="Anchor"/> is a speaker in view.
/// - Style B, important scenes: lower third, no box, options in a side column on the right. Used for story cards, narration
///   and any line whose speaker is not in view.
/// No panel box in either: text with a soft outline and shadow so it reads as part of the world, not a computer window.
/// D-pad up/down (or arrows, or W/S) picks an option, A / E / Enter takes it; 1-3 still pick directly.</summary>
public partial class StoryUi : CanvasLayer
{
    public enum Look { LowerThird, Float }

    public int Choice = -1;
    public bool CardOpen => _panel.Visible || WheelUp;
    /// <summary>Plan job 8: the talk wheel stands in for the card; a Choice set while it is up picks that option (auto runs).</summary>
    public bool WheelUp;
    /// <summary>True while any talk or story card is up (the HUD hides its key help under it).</summary>
    public static bool AnyOpen => _open > 0;
    static int _open;
    TextureRect _shade;
    public string CardTitle => _title.Text;
    public string CardBody => _body.Text;
    /// <summary>Set before Open: who is speaking (style C floats the line over this node's head). Cleared on Close.</summary>
    public Node3D Anchor;
    /// <summary>Set before Open: who answers (style C puts the options beside this node). Defaults to the player.</summary>
    public Node3D Listener;
    public Look Mode { get; private set; } = Look.LowerThird;
    public int OptionCount => _buttons.GetChildCount();
    public int Focused { get; private set; }
    /// <summary>Set before Open. One path, so a later card can swap the Pyre icon by changing Campaign.PyreCardIcon.</summary>
    public string CardIconPath = "";
    public bool CardIconVisible => _cardIcon != null && _cardIcon.Visible;
    TextureRect _cardIcon;
    public string ObjectiveText { get => _objective.Text; set => _objective.Text = value; }
    public bool ObjectiveLineVisible => _objective != null && _objective.Visible;
    public bool PromptLineVisible => _prompt != null && _prompt.Visible;
    public string Prompt { get => _prompt.Text; set { _promptRaw = value ?? ""; _prompt.Text = Remiris.UI.Keys.Live(_promptRaw); Remiris.Debug.PromptTrail.Prompt(_prompt.Text); } }
    string _promptRaw = "";
    Control _panel;
    VBoxContainer _col;
    Label _title, _body, _tag, _objective, _prompt, _subtitle, _bossName, _hint;
    /// <summary>v10: the draft tag row shows (dev flag only).</summary>
    public bool TagShown => _tag?.Visible ?? false;
    ProgressBar _bossBar;
    float _subT, _fadeT;
    public string SubtitleText => _subtitle.Text;
    /// <summary>Tests: the card body and subtitle labels (their screen scale follows Settings > INTERFACE > Text size).</summary>
    public Control BodyLabel => _body;
    public Control SubtitleLabel => _subtitle;
    public bool BossShown => _bossBar.Visible;
    VBoxContainer _buttons;
    Control _opts;

    static readonly Color Name_ = new("#E8C77A"), Line_ = new(0.96f, 0.94f, 0.9f), OptIdle = new(0.86f, 0.84f, 0.8f), OptFocus = new("#FFD98A");
    const float FloatWidth = 440f, LowerWidth = 940f, OptWidth = 380f;

    public override void _Ready()
    {
        Layer = 41;
        // style B's only backing: a soft dark fade up from the bottom edge, no box and no border (readability, Oriid 12/02)
        var grad = new Gradient(); grad.SetColor(0, new Color(0, 0, 0, 0)); grad.SetColor(1, new Color(0.02f, 0.02f, 0.04f, 0.55f));
        _shade = new TextureRect { Texture = new GradientTexture2D { Gradient = grad, FillFrom = new Vector2(0, 0), FillTo = new Vector2(0, 1), Width = 4, Height = 64 },
            StretchMode = TextureRect.StretchModeEnum.Scale, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _shade.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        _shade.OffsetTop = -300; _shade.OffsetBottom = 0;
        AddChild(_shade);
        _panel = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_panel);
        _col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _col.AddThemeConstantOverride("separation", 6);
        _panel.AddChild(_col);
        _cardIcon = new TextureRect
        {
            CustomMinimumSize = new Vector2(96, 96),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Visible = false,
        };
        _title = L(20, Name_, 5);
        _body = L(22, Line_, 6);
        _body.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _tag = L(12, new Color(0.75f, 0.58f, 0.3f, 0.8f), 3);
        _tag.Text = StoryDraft.Tag;
        _tag.Visible = Remiris.Core.DevFlag.On;   // v10 clean-up: draft and placeholder tags are for the writers, not the player
        _col.AddChild(_cardIcon); _col.AddChild(_title); _col.AddChild(_body); _col.AddChild(_tag);

        _opts = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_opts);
        var ocol = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        ocol.AddThemeConstantOverride("separation", 2);
        _opts.AddChild(ocol);
        _buttons = new VBoxContainer();
        _buttons.AddThemeConstantOverride("separation", 10);   // 12/13: paragraph replies need air between them
        ocol.AddChild(_buttons);
        _hint = L(12, new Color(0.85f, 0.82f, 0.75f, 0.7f), 3);
        Remiris.UI.Keys.Bind(_hint, () => $"{Remiris.UI.Keys.Nav}  choose    {Remiris.UI.Keys.Take}  answer");   // UI rework 12/10
        ocol.AddChild(_hint);

        _objective = L(18, new Color(1f, 0.9f, 0.65f), 4);
        _objective.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _objective.OffsetLeft = -420; _objective.OffsetRight = 420; _objective.OffsetTop = 52; _objective.OffsetBottom = 82;
        _objective.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_objective);
        Remiris.UI.HudHolder.Wrap(_objective, "quest");   // menus pass 2 (12/11): the player can move the quest step
        _prompt = L(20, new Color(1f, 0.95f, 0.85f), 4);
        _prompt.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _prompt.OffsetTop = -170; _prompt.OffsetBottom = -140; _prompt.OffsetLeft = -400; _prompt.OffsetRight = 400;
        _prompt.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_prompt);
        _subtitle = L(22, new Color(1f, 1f, 0.95f), 5);
        _subtitle.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _subtitle.OffsetTop = -230; _subtitle.OffsetBottom = -196; _subtitle.OffsetLeft = -520; _subtitle.OffsetRight = 520;
        _subtitle.HorizontalAlignment = HorizontalAlignment.Center;
        _subtitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        AddChild(_subtitle);
        _bossName = L(18, new Color(1f, 0.8f, 0.65f), 4);
        _bossName.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _bossName.OffsetLeft = -300; _bossName.OffsetRight = 300; _bossName.OffsetTop = 86; _bossName.OffsetBottom = 110;
        _bossName.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_bossName);
        _bossBar = new ProgressBar { MinValue = 0, MaxValue = 1, Step = 0.001, ShowPercentage = false, Visible = false };
        var fill = new StyleBoxFlat { BgColor = new Color("#C0392B") };
        var bg = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.6f), BorderColor = new Color("#C9A44A") };
        bg.SetBorderWidthAll(1);
        _bossBar.AddThemeStyleboxOverride("fill", fill);
        _bossBar.AddThemeStyleboxOverride("background", bg);
        _bossBar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _bossBar.OffsetLeft = -300; _bossBar.OffsetRight = 300; _bossBar.OffsetTop = 112; _bossBar.OffsetBottom = 126;
        AddChild(_bossBar);
    }

    public void Boss(string name, float frac, int phase)
    {
        bool on = name != "";
        _bossBar.Visible = on; _bossName.Visible = on;
        if (!on) return;
        _bossName.Text = phase == 0 ? name : $"{name}  ·  phase {phase + 1}";
        _bossBar.Value = frac;
    }

    /// <summary>A spoken line at the bottom of the screen. 12/04 accessibility: the Subtitles option hides it, and the
    /// ACCESS tab sets its size, its backing and whether the speaker's name shows ("Name: line").</summary>
    public void Subtitle(string line)
    {
        if (!Remiris.Core.GameOptions.Subtitles) { ShowSubtitle(""); return; }
        StyleSubtitle();
        ShowSubtitle(Remiris.Core.AccessOptions.SpeakerNames ? line : StripSpeaker(line));
        _subT = Remiris.Shared.Constants.SubtitleSeconds;
    }

    /// <summary>12/29: the line and its backing go together; an empty line used to leave a dark bar across the screen.</summary>
    void ShowSubtitle(string text) { _subtitle.Text = text; _subtitle.Visible = !string.IsNullOrEmpty(text); }

    /// <summary>"Holm: \"Up.\"" becomes "\"Up.\"" when speaker names are off.</summary>
    public static string StripSpeaker(string line)
    {
        if (string.IsNullOrEmpty(line)) return line ?? "";
        int i = line.IndexOf(": ", System.StringComparison.Ordinal);
        return i > 0 && i < 40 && !line[..i].Contains('"') ? line[(i + 2)..] : line;
    }

    public float SubtitleFontSize { get; private set; } = 22;
    void StyleSubtitle()
    {
        SubtitleFontSize = Mathf.Round(22 * Remiris.Core.AccessOptions.SubtitleScale);
        _subtitle.AddThemeFontSizeOverride("font_size", (int)SubtitleFontSize);
        float a = Mathf.Clamp(Remiris.Core.AccessOptions.SubtitleBackground, 0f, 1f);
        var sb = new StyleBoxFlat { BgColor = new Color(0.02f, 0.02f, 0.03f, a * 0.85f) };
        sb.SetContentMarginAll(6); sb.SetCornerRadiusAll(4);
        _subtitle.AddThemeStyleboxOverride("normal", sb);
    }

    static Label L(int size, Color c, int outline)
    {
        var l = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", c);
        l.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.04f, 0.06f, 0.85f));
        l.AddThemeConstantOverride("outline_size", outline);
        l.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.55f));
        l.AddThemeConstantOverride("shadow_offset_x", 1);
        l.AddThemeConstantOverride("shadow_offset_y", 2);
        return l;
    }

    static Button OptionButton(string text)
    {
        var b = new Button { Text = text, Alignment = HorizontalAlignment.Left, Flat = true, FocusMode = Control.FocusModeEnum.All };
        // dialogue overhaul (12/13): a reply can be a whole paragraph of the player's own words, so it wraps
        b.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        b.CustomMinimumSize = new Vector2(OptWidth, 0);
        b.AddThemeFontSizeOverride("font_size", 19);
        foreach (var st in new[] { "normal", "hover", "pressed", "focus", "disabled", "hover_pressed" }) b.AddThemeStyleboxOverride(st, new StyleBoxEmpty());
        b.AddThemeColorOverride("font_color", OptIdle);
        b.AddThemeColorOverride("font_hover_color", OptFocus);
        b.AddThemeColorOverride("font_focus_color", OptFocus);
        b.AddThemeColorOverride("font_pressed_color", OptFocus);
        b.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.04f, 0.06f, 0.85f));
        b.AddThemeConstantOverride("outline_size", 5);
        return b;
    }

    /// <summary>Dialogue overhaul (Oriid 12/13): a beat's paragraphs as one card body. The title speaker's lines are in
    /// quotes, narration is plain, and anyone else who speaks inside the beat is named in front of their paragraph.</summary>
    public static string BeatText(System.Collections.Generic.IReadOnlyList<Dialogue.Session.Para> beat, string title)
    {
        var parts = new System.Collections.Generic.List<string>();
        foreach (var p in beat)
        {
            bool told = p.Who.Length == 0 || p.Who == "Narration";
            parts.Add(told ? p.Line : p.Who == title ? "\"" + p.Line + "\"" : $"{p.Who}: \"{p.Line}\"");
        }
        return string.Join("\n\n", parts);
    }

    /// <summary>A reply as the player reads it: their own words in full, with the tone the writer tagged in front
    /// ("KIND · ..."). Untagged replies show no tag (the private Heart is never shown).</summary>
    public static string ReplyText(Dialogue.Option o)
    {
        string word = o.Tone switch { "kind" => "KIND", "hard" => "HARD", "investigate" => "ASK", "reason" => "REASON", _ => "" };
        string text = Dialogue.Session.FillDefaults(o.Text);
        return word.Length > 0 ? $"{word} · {text}" : text;
    }

    /// <summary>A body longer than this never floats over a head: it reads in the lower third.</summary>
    public const int FloatMaxChars = 240;

    public void Open(string title, string body, string[] options)
    {
        Choice = -1;
        // the line shows the draft tag on its own row, and the body is plain text: drop a tag passed in with colour codes
        body = body.Replace("[color=#b08a3a]" + StoryDraft.Tag + "[/color]", "").TrimEnd();
        _title.Text = title; _body.Text = body;
        _title.Visible = title.Length > 0;
        _cardIcon.Visible = false; _cardIcon.Texture = null;
        if (CardIconPath.Length > 0 && ResourceLoader.Exists(CardIconPath))
        {
            _cardIcon.Texture = Remiris.UI.UiKit.Tex(CardIconPath);
            _cardIcon.Visible = _cardIcon.Texture != null;
        }
        foreach (var c in _buttons.GetChildren()) { _buttons.RemoveChild(c); c.QueueFree(); }
        // a lone "go on" is not a choice: it shows as a small cue under the line, not as an option list
        bool choice = options.Length > 1;
        for (int i = 0; i < options.Length; i++)
        {
            int idx = i;
            var b = OptionButton(choice ? options[i] : "▸ " + options[i]);
            b.Pressed += () => Choice = idx;
            b.FocusEntered += () => { Focused = idx; Mark(); };
            _buttons.AddChild(b);
        }
        Focused = 0; Mark();
        if (_buttons.GetChildCount() > 0) Callable.From(() => { if (_buttons.GetChildCount() > 0 && _buttons.GetChild(0) is Button b0 && IsInstanceValid(b0)) b0.GrabFocus(); }).CallDeferred();
        _hint.Visible = choice;
        Mode = AnchorInView(out _) && body.Length <= FloatMaxChars ? Look.Float : Look.LowerThird;
        Layout();
        _fadeT = 0f;
        _panel.Modulate = new Color(1, 1, 1, 0); _opts.Modulate = new Color(1, 1, 1, 0);
        if (!_panel.Visible) _open++;
        _panel.Visible = true; _opts.Visible = true;
    }

    public void Close() { if (_panel.Visible) _open = System.Math.Max(0, _open - 1); _panel.Visible = false; _opts.Visible = false; _shade.Visible = false; Anchor = null; }
    public override void _ExitTree()
    {
        if (_panel != null && _panel.Visible) _open = System.Math.Max(0, _open - 1);
        if (_stepHooked && GetTree() is { } t) { t.ProcessFrame -= StepBack; _stepHooked = false; }
    }

    // v10 polish: the card steps back while a menu (pause, its pages, the inventory) is open, so its words never print
    // over the menu. SceneTree.ProcessFrame fires while the game is paused too.
    bool _stepHooked, _menuHid;
    public override void _EnterTree() { if (!_stepHooked) { GetTree().ProcessFrame += StepBack; _stepHooked = true; } }
    void StepBack()
    {
        if (!IsInstanceValid(this)) return;
        bool menu = Remiris.UI.UiKit.AnyMenuOpen;
        if (menu && Visible) { Visible = false; _menuHid = true; }
        else if (!menu && _menuHid) { Visible = true; _menuHid = false; }
    }

    void Mark()
    {
        for (int i = 0; i < _buttons.GetChildCount(); i++)
            if (_buttons.GetChild(i) is Button b)
            {
                string t = b.Text.TrimStart('›', ' ');
                b.Text = _buttons.GetChildCount() > 1 ? (i == Focused ? "› " : "  ") + t : t;
            }
    }

    Camera3D Cam => GetViewport()?.GetCamera3D();
    /// <summary>The camera the floating line was placed through last (tests read it).</summary>
    public Camera3D FloatCam { get; private set; }
    public Vector2 PanelAt => _panel.Position;
    public Vector2 PanelSize => _col.GetCombinedMinimumSize();
    Vector2 Screen => GetViewport()?.GetVisibleRect().Size ?? new Vector2(1280, 720);

    bool AnchorInView(out Vector2 at)
    {
        at = Vector2.Zero;
        var cam = Cam;
        if (Anchor == null || !IsInstanceValid(Anchor) || !Anchor.IsInsideTree() || cam == null) return false;
        var head = Anchor.GlobalPosition + Vector3.Up * Remiris.Shared.Constants.TalkFloatHeight;
        cam = Remiris.Coop.CoopViews.CamForPoint(head) ?? cam;   // v9 co-op: float over the speaker in the view that shows them
        FloatCam = cam;
        if (cam.IsPositionBehind(head) || head.DistanceTo(cam.GlobalPosition) > Remiris.Shared.Constants.TalkFloatRange) return false;
        at = cam.UnprojectPosition(head);
        var sz = Screen;
        return at.X > -40 && at.X < sz.X + 40 && at.Y > -40 && at.Y < sz.Y + 40;
    }

    Vector2 ListenerAt()
    {
        var cam = Cam;
        var who = Listener != null && IsInstanceValid(Listener) && Listener.IsInsideTree() ? Listener : GetTree()?.GetFirstNodeInGroup("player") as Node3D;
        var sz = Screen;
        if (who != null) cam = Remiris.Coop.CoopViews.CamFor(who) ?? cam;
        if (cam == null || who == null || cam.IsPositionBehind(who.GlobalPosition)) return new Vector2(sz.X * 0.62f, sz.Y * 0.62f);
        return cam.UnprojectPosition(who.GlobalPosition + Vector3.Up * 1.1f);
    }

    void Layout()
    {
        var sz = Screen;
        if (Mode == Look.Float && AnchorInView(out var head))
        {
            _shade.Visible = false;
            _body.CustomMinimumSize = new Vector2(FloatWidth, 0);
            _body.AddThemeFontSizeOverride("font_size", 19); _title.AddThemeFontSizeOverride("font_size", 17);
            _body.HorizontalAlignment = HorizontalAlignment.Center; _title.HorizontalAlignment = HorizontalAlignment.Center; _tag.HorizontalAlignment = HorizontalAlignment.Center;
            var size = _col.GetCombinedMinimumSize();
            var pos = head - new Vector2(size.X / 2f, size.Y + 10f);
            _panel.Position = Clamp(Remiris.Coop.CoopViews.KeepInHalf(pos, size, sz, FloatCam), size, sz);   // v9 co-op: inside the speaker's half
            var o = ListenerAt() + new Vector2(70f, -20f);
            var osz = _buttons.GetParent<Control>().GetCombinedMinimumSize();
            if (o.X + osz.X > sz.X - 24f) o.X = ListenerAt().X - 70f - osz.X;   // no room on the right: the other side
            var lc = Listener != null && IsInstanceValid(Listener) ? Remiris.Coop.CoopViews.CamFor(Listener) : null;
            _opts.Position = Clamp(Remiris.Coop.CoopViews.KeepInHalf(o, osz, sz, lc), osz, sz);
        }
        else
        {
            Mode = Look.LowerThird;
            _shade.Visible = _panel.Visible;
            // 12/13: the body never runs under the reply column (at 1280 wide 940 px did)
            float room = sz.X - Mathf.Max(32f, sz.X * 0.08f) - OptWidth - sz.X * 0.05f - 32f;
            _body.CustomMinimumSize = new Vector2(Mathf.Clamp(room, 420f, LowerWidth), 0);
            _body.AddThemeFontSizeOverride("font_size", 22); _title.AddThemeFontSizeOverride("font_size", 20);
            _body.HorizontalAlignment = HorizontalAlignment.Left; _title.HorizontalAlignment = HorizontalAlignment.Left; _tag.HorizontalAlignment = HorizontalAlignment.Left;
            var size = _col.GetCombinedMinimumSize();
            _panel.Size = size;
            _panel.Position = new Vector2(Mathf.Max(32f, sz.X * 0.08f), Mathf.Max(16f, sz.Y - size.Y - sz.Y * 0.17f));   // above the hand cards
            var osz = _buttons.GetParent<Control>().GetCombinedMinimumSize();
            _opts.Position = new Vector2(sz.X - Mathf.Max(OptWidth, osz.X) - sz.X * 0.05f, Mathf.Max(16f, sz.Y - osz.Y - sz.Y * 0.17f));
        }
    }

    static Vector2 Clamp(Vector2 p, Vector2 size, Vector2 sz) =>
        new(Mathf.Clamp(p.X, 16f, Mathf.Max(16f, sz.X - size.X - 16f)), Mathf.Clamp(p.Y, 16f, Mathf.Max(16f, sz.Y - size.Y - 16f)));

    public override void _Process(double delta)
    {
        if (_subT > 0f) { _subT -= (float)delta; if (_subT <= 0f) ShowSubtitle(""); }
        if (_promptRaw.Length > 0 && _prompt.Visible) { var live = Remiris.UI.Keys.Live(_promptRaw); if (_prompt.Text != live) _prompt.Text = live; }   // UI rework 12/10: follows a device swap
        if (!_panel.Visible) return;
        if (_fadeT < 1f)
        {
            _fadeT = Mathf.Min(1f, _fadeT + (float)delta / Remiris.Shared.Constants.TalkFadeSeconds);
            var a = new Color(1, 1, 1, _fadeT);
            _panel.Modulate = a; _opts.Modulate = a;
        }
        Layout();   // the line follows the speaker while the camera moves; sizes settle a frame after Open
    }

    public override void _Input(InputEvent e)
    {
        if (!_panel.Visible) return;
        int n = _buttons.GetChildCount();
        if (n == 0) return;
        if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            int idx = k.PhysicalKeycode switch { Key.Key1 => 0, Key.Key2 => 1, Key.Key3 => 2, Key.Key4 => 3, Key.E or Key.Enter or Key.KpEnter or Key.Space => -2, Key.W or Key.Up => -3, Key.S or Key.Down => -4, _ => -1 };
            if (idx == -2) idx = Focused;
            if (idx == -3 || idx == -4) { Move(idx == -3 ? -1 : 1); GetViewport().SetInputAsHandled(); return; }
            if (idx >= 0 && idx < n) { Choice = idx; GetViewport().SetInputAsHandled(); }
            return;
        }
        if (e is InputEventJoypadButton { Pressed: true } j)
        {
            if (j.ButtonIndex == JoyButton.DpadUp) { Move(-1); GetViewport().SetInputAsHandled(); }
            else if (j.ButtonIndex == JoyButton.DpadDown) { Move(1); GetViewport().SetInputAsHandled(); }
            else if (j.ButtonIndex == JoyButton.A) { Choice = Focused; GetViewport().SetInputAsHandled(); }
        }
    }

    /// <summary>Move the highlighted option up (-1) or down (+1). Tests call it.</summary>
    public void Move(int step)
    {
        int n = _buttons.GetChildCount();
        if (n == 0) return;
        Focused = ((Focused + step) % n + n) % n;
        if (_buttons.GetChild(Focused) is Button b) b.GrabFocus();
        Mark();
    }
}
