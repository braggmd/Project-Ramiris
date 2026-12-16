using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>Plan job 8 (12/09): the main cast's talk wheel on screen. Six spokes around the speaker's line (right side:
/// kind up, plain middle, hard down; left side: investigate up, reason middle, more below), each a short paraphrase;
/// the focused spoke's full line shows under the wheel before it is said. Stick, arrows or mouse point; A / Enter / click
/// say it; 1-6 pick directly. While a line plays, an interrupt can show as a timed prompt instead (ShowInterrupt).</summary>
public partial class TalkWheelUi : CanvasLayer
{
    public int Choice = -1;
    public bool InterruptTaken;
    public int Focused { get; private set; } = -1;
    public bool IsOpen => _root != null && _root.Visible;
    static readonly System.Collections.Generic.List<TalkWheelUi> _live = new();
    /// <summary>UI rework 12/10: any talk wheel on screen (the play HUD steps back under it).</summary>
    public static bool AnyOpen { get { foreach (var w in _live) if (IsInstanceValid(w) && w.IsOpen) return true; return false; } }
    public override void _EnterTree() { if (!_live.Contains(this)) _live.Add(this); }
    public override void _ExitTree() => _live.Remove(this);
    public string Preview => _preview?.Text ?? "";
    public readonly Dictionary<TalkWheel.Slot, Button> Spokes = new();
    public List<TalkWheel.Spoke> Shown { get; private set; } = new();
    Control _root, _interruptBox, _centre;
    Label _who, _line, _preview, _interrupt;
    ProgressBar _interruptBar;
    float _interruptT, _interruptMax;

    static readonly Dictionary<TalkWheel.Slot, Vector2> At = new()
    {   // spoke centres, from the wheel's centre (px at 1600x900)
        [TalkWheel.Slot.RightUp] = new(250, -95), [TalkWheel.Slot.Right] = new(290, 0), [TalkWheel.Slot.RightDown] = new(250, 95),
        [TalkWheel.Slot.LeftUp] = new(-250, -95), [TalkWheel.Slot.Left] = new(-290, 0), [TalkWheel.Slot.LeftDown] = new(-250, 95),
    };

    public override void _Ready()
    {
        Layer = 42;
        ProcessMode = ProcessModeEnum.Always;
        _root = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect); AddChild(_root);
        var shade = new ColorRect { Color = new Color(0, 0, 0, 0.35f), MouseFilter = Control.MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(Control.LayoutPreset.BottomWide); shade.OffsetTop = -560f; _root.AddChild(shade);   // 12/13: covers the whole beat above the wheel
        var centre = _centre = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        centre.SetAnchorsPreset(Control.LayoutPreset.CenterBottom); centre.OffsetTop = -170f; centre.OffsetBottom = -170f; _root.AddChild(centre);
        // dialogue overhaul (12/13): the speaker's whole beat (up to three paragraphs) sits above the wheel and grows upward
        var head = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, GrowVertical = Control.GrowDirection.Begin };
        head.AddThemeConstantOverride("separation", 4);
        head.Position = new Vector2(-380, -240); head.Size = new Vector2(760, 100); centre.AddChild(head);   // bottom edge stays above the upper spokes
        _who = UiKit.Text("", 22, UiKit.Gold, true, HorizontalAlignment.Center); _who.CustomMinimumSize = new Vector2(760, 30); head.AddChild(_who);
        _line = UiKit.Text("", 20, UiKit.Ink, false, HorizontalAlignment.Center); _line.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _line.AddThemeColorOverride("font_outline_color", new Color(0.04f, 0.03f, 0.05f, 0.85f)); _line.AddThemeConstantOverride("outline_size", 4);
        _line.CustomMinimumSize = new Vector2(760, 0); head.AddChild(_line);
        var hub = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore }; Place(hub, new Vector2(-34, -34), new Vector2(68, 68));
        var hs = new StyleBoxFlat { BgColor = new Color(0.08f, 0.07f, 0.06f, 0.8f), BorderColor = UiKit.GoldDim }; hs.SetBorderWidthAll(2); hs.SetCornerRadiusAll(34);
        hub.AddThemeStyleboxOverride("panel", hs); centre.AddChild(hub);
        foreach (var (slot, at) in At)
        {
            var b = UiKit.MenuButton("", new Vector2(230, 48), 17); b.Name = "Spoke_" + slot;
            b.ClipText = true; b.FocusMode = Control.FocusModeEnum.All;
            Place(b, at - new Vector2(115, 24), new Vector2(230, 48)); centre.AddChild(b);
            var s = slot;
            b.FocusEntered += () => FocusSlot(s);
            b.MouseEntered += () => b.GrabFocus();
            b.Pressed += () => Say(s);
            Spokes[slot] = b;
        }
        _preview = UiKit.Text("", 19, UiKit.Ink, false, HorizontalAlignment.Center); _preview.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Place(_preview, new Vector2(-420, 128), new Vector2(840, 56)); centre.AddChild(_preview);
        // 12/13: the cut-in sits mid-screen above the talk card (it used to land on the card's own words), on a dark band
        var band = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var bs = new StyleBoxFlat { BgColor = new Color(0.05f, 0.03f, 0.03f, 0.72f), BorderColor = new Color("#E8705A"), BorderWidthLeft = 3 };
        bs.SetContentMarginAll(10); band.AddThemeStyleboxOverride("panel", bs);
        _interruptBox = new VBoxContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, GrowHorizontal = Control.GrowDirection.Both };
        _interruptBox.SetAnchorsPreset(Control.LayoutPreset.Center); _interruptBox.OffsetTop = -150f; _interruptBox.OffsetLeft = -260f; _interruptBox.OffsetRight = 260f;
        AddChild(_interruptBox);
        _interruptBox.AddChild(band);
        var inner = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; inner.AddThemeConstantOverride("separation", 6); band.AddChild(inner);
        _interrupt = UiKit.Text("", 26, new Color("#F08A6E"), true, HorizontalAlignment.Center);
        _interrupt.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.03f, 0.03f, 0.9f)); _interrupt.AddThemeConstantOverride("outline_size", 5);
        inner.AddChild(_interrupt);
        _interruptBar = new ProgressBar { CustomMinimumSize = new Vector2(500, 6), ShowPercentage = false, MaxValue = 1, Value = 1 }; inner.AddChild(_interruptBar);
    }

    static void Place(Control c, Vector2 pos, Vector2 size) { c.Position = pos; c.Size = size; c.CustomMinimumSize = size; }

    /// <summary>Show the wheel for the speaker's line and these spokes.</summary>
    public void Open(string who, string line, List<TalkWheel.Spoke> spokes)
    {
        Choice = -1; Shown = spokes; Focused = -1; _preview.Text = "";
        _who.Text = who; _line.Text = line;
        foreach (var (slot, b) in Spokes)
        {
            var sp = spokes.FirstOrDefault(x => x.Slot == slot);
            b.Visible = sp != null;
            if (sp == null) continue;
            int n = spokes.IndexOf(sp) + 1;
            b.Text = $"{n}  {sp.Short}";
            var c = sp.Tone switch { "kind" => new Color("#9CC8E8"), "hard" => new Color("#E8705A"), "investigate" or "reason" => UiKit.Gold, _ => UiKit.Ink };
            b.AddThemeColorOverride("font_color", c); b.AddThemeColorOverride("font_focus_color", c); b.AddThemeColorOverride("font_hover_color", c);
        }
        _root.Visible = true; _keyLatch = HeldKey() >= 0;
        var first = spokes.FirstOrDefault(s => s.Slot == TalkWheel.Slot.Right) ?? spokes.FirstOrDefault();
        if (first != null) { FocusSlot(first.Slot); Callable.From(() => { if (Spokes.TryGetValue(first.Slot, out var fb) && IsInstanceValid(fb) && fb.Visible) fb.GrabFocus(); }).CallDeferred(); }
    }
    public void Close() { if (_root != null) _root.Visible = false; }

    /// <summary>12/16 pad play-through: the south button says the highlighted spoke. Before, it relied on the spoke
    /// Button taking ui_accept through GUI focus, and a pad-only walk through the Festival left the wheel unanswered.</summary>
    public override void _Input(InputEvent e)
    {
        if (!IsOpen || Choice >= 0) return;
        if (e is InputEventJoypadButton { Pressed: true } j && j.ButtonIndex == Remiris.Core.PadMap.MenuConfirm && Focused >= 0)
        { Choice = Focused; GetViewport().SetInputAsHandled(); }
    }

    void FocusSlot(TalkWheel.Slot s)
    {
        var sp = Shown.FirstOrDefault(x => x.Slot == s);
        if (sp == null) return;
        Focused = sp.Index;
        _preview.Text = "\"" + sp.Full + "\"";   // the full line before it is said
    }
    /// <summary>Say the spoke in this slot (tests call it).</summary>
    public bool Say(TalkWheel.Slot s)
    {
        var sp = Shown.FirstOrDefault(x => x.Slot == s);
        if (sp == null || !IsOpen) return false;
        Choice = sp.Index; return true;
    }

    /// <summary>A timed interrupt while a line plays: a short prompt and a draining bar. Returns when shown.</summary>
    public void ShowInterrupt(string text, float seconds)
    {
        InterruptTaken = false; _interruptT = _interruptMax = Mathf.Max(0.1f, seconds);
        var f = Remiris.Story.CombatPrompts.FamilyNow();
        _interrupt.Text = $"[{Remiris.Story.CombatPrompts.ChipText(Remiris.Platform.InputGlyphs.For(TalkRing.TalkAction, f))}] {text}";
        _interruptBox.Visible = true;
    }
    public bool InterruptOpen => _interruptBox != null && _interruptBox.Visible;
    public void TakeInterrupt() { if (InterruptOpen) { InterruptTaken = true; _interruptBox.Visible = false; } }

    public override void _Process(double delta)
    {
        if (_centre != null && IsOpen)
        {   // UI rework 12/10: laid out at 1600x900; scale with the screen so 1280x720 does not crowd the bottom spoke into the preview
            var vp = GetViewport().GetVisibleRect().Size;
            float k = Mathf.Clamp(Mathf.Min(vp.Y / 900f, vp.X / 1600f), 0.55f, 1.4f);
            _centre.Scale = Vector2.One * k;
            _centre.OffsetTop = _centre.OffsetBottom = -190f * k;
        }
        if (InterruptOpen)
        {
            _interruptT -= (float)delta;
            _interruptBar.Value = Mathf.Clamp(_interruptT / _interruptMax, 0f, 1f);
            if (InputMap.HasAction(TalkRing.TalkAction) && Input.IsActionJustPressed(TalkRing.TalkAction)) TakeInterrupt();
            else if (_interruptT <= 0f) _interruptBox.Visible = false;
        }
        if (!IsOpen || Choice >= 0) return;
        // the stick (or arrows) points at a spoke; 1-6 say one at once
        var v = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        if (TalkWheel.SlotFor(v.X, v.Y) is { } s && Spokes.TryGetValue(s, out var b) && b.Visible && !b.HasFocus()) b.GrabFocus();
        int held = HeldKey();
        if (held < 0) _keyLatch = false;
        else if (!_keyLatch) { _keyLatch = true; if (held < Shown.Count) Choice = Shown[held].Index; }
    }
    bool _keyLatch;   // a number key held as the wheel opens (4 = Talk on the ring) waits to be let go
    static int HeldKey() { for (int i = 0; i < 6; i++) if (Input.IsPhysicalKeyPressed(Key.Key1 + i)) return i; return -1; }
}
