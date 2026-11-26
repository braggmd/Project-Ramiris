using Godot;
using Remiris.AI;

namespace Remiris.UI;

/// <summary>v5.5 Festival-run HUD: red screen edges at low hits, the stealth-hold tag (v5.5.1; replaces the breath meter), the rock pickup
/// prompt + carried rocks, the "a Thrall is checking your spot" warning and the difficulty tag.</summary>
public partial class RemirisHud
{
    RedEdgeOverlay _edges;
    Label _stealth;
    Label _prompt, _rocks, _inspectWarn, _diffTag, _tutorial;
    public string TutorialText => _tutorial != null && _tutorial.Visible ? _tutorial.Text : "";
    public bool RedEdgesVisible => _edges != null && _edges.Visible;
    public string StealthText => _stealth != null && _stealth.Visible ? _stealth.Text : "";
    public string PromptText => _prompt != null && _prompt.Visible ? _prompt.Text : "";
    public string RockText => _rocks != null && _rocks.Visible ? _rocks.Text : "";
    public bool InspectWarningVisible => _inspectWarn != null && _inspectWarn.Visible;
    public string DifficultyText => _diffTag != null && _diffTag.Visible ? _diffTag.Text : "";

    void BuildV55Ui(Control root)
    {
        _edges = new RedEdgeOverlay { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _edges.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(_edges);
        _stealth = MakeLabel(root, 18, new Color(0.6f, 0.85f, 1f));   // placeholder for Framer's stealth indicator (v5.6 art)
        _stealth.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _stealth.OffsetLeft = -200; _stealth.OffsetRight = 200; _stealth.OffsetTop = -180; _stealth.OffsetBottom = -154;
        _prompt = MakeLabel(root, 20, new Color(1f, 0.95f, 0.75f));
        _prompt.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _prompt.OffsetLeft = -260; _prompt.OffsetRight = 260; _prompt.OffsetTop = -236; _prompt.OffsetBottom = -204;
        _inspectWarn = MakeLabel(root, 22, new Color(1f, 0.45f, 0.3f));
        _inspectWarn.Text = "A Thrall is checking your hiding spot - stay hidden, it didn't see you go in";
        _inspectWarn.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _inspectWarn.OffsetLeft = -360; _inspectWarn.OffsetRight = 360; _inspectWarn.OffsetTop = -150; _inspectWarn.OffsetBottom = -116;
        _rocks = MakeLabel(root, 15, new Color(0.9f, 0.88f, 0.82f));
        _rocks.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _rocks.OffsetLeft = -200; _rocks.OffsetRight = 200; _rocks.OffsetTop = 122; _rocks.OffsetBottom = 144;
        _diffTag = MakeLabel(root, 12, new Color(1f, 1f, 1f, 0.7f));
        _diffTag.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _diffTag.OffsetLeft = 80; _diffTag.OffsetRight = 200; _diffTag.OffsetTop = 92; _diffTag.OffsetBottom = 110;
        _diffTag.HorizontalAlignment = HorizontalAlignment.Left;
        _tutorial = MakeLabel(root, 19, new Color(0.75f, 0.92f, 1f));
        _tutorial.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _tutorial.OffsetLeft = -480; _tutorial.OffsetRight = 480; _tutorial.OffsetTop = 150; _tutorial.OffsetBottom = 178;
    }

    static Label MakeLabel(Control root, int size, Color c)
    {
        var l = new Label { Visible = false, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_outline_color", Colors.Black); l.AddThemeConstantOverride("outline_size", 5);
        l.Modulate = c;
        root.AddChild(l);
        return l;
    }

    void UpdateV55Ui(PrologueDirector pd, float d)
    {
        if (_edges == null) return;
        bool on = pd != null && GodotObject.IsInstanceValid(pd) && pd.Active && pd.Phase != RunPhase.Cutscene;
        bool child = _p != null && _p.ChildMode;
        _edges.Visible = on && pd.RedEdges;
        if (_edges.Visible) _edges.Tick(d, pd.HeartbeatIntensity);
        bool hidden = child && _p.Hidden;
        _stealth.Visible = _p != null && _p.Movement.IsCrouching;
        if (_stealth.Visible) _stealth.Text = _p.Movement.IsProne ? $"PRONE  (noise {_p.NoiseRadius:0} m)" : $"CROUCH  (noise {_p.NoiseRadius:0} m)";
        _prompt.Visible = child && !string.IsNullOrEmpty(_p.PickupPrompt) && !(pd?.Grabbed ?? false);
        if (_prompt.Visible) _prompt.Text = _p.PickupPrompt;
        _rocks.Visible = on && child && _p.Rocks > 0;
        if (_rocks.Visible) _rocks.Text = $"ROCKS {_p.Rocks}/{StealthTuning.RockCarryMax}   hold the rock hand's trigger (LMB / LT) to aim, release to throw, Ctrl / RB cancels" + (_p.Aiming ? "   (aiming)" : "");
        _inspectWarn.Visible = on && child && pd.InspectingMe != null;
        _tutorial.Visible = on && !string.IsNullOrEmpty(pd.TutorialPrompt);
        if (_tutorial.Visible) _tutorial.Text = pd.TutorialPrompt;
        _diffTag.Visible = on;
        if (on) _diffTag.Text = StealthTuning.Diff.HudTag;
    }
}

/// <summary>v5.5: pulsing red screen edges (low hits).</summary>
public partial class RedEdgeOverlay : Control
{
    float _t, _k;
    public float Pulse { get; private set; }
    public void Tick(float d, float intensity) { _t += d * (2.5f + intensity * 4f); _k = intensity; Pulse = 0.5f + 0.5f * Mathf.Sin(_t); QueueRedraw(); }
    public override void _Draw()
    {
        var s = Size; float w = Mathf.Min(s.X, s.Y) * 0.16f;
        var c0 = new Color(0.75f, 0.02f, 0.02f, 0.45f + 0.25f * Pulse); var c1 = new Color(0.75f, 0.02f, 0.02f, 0f);
        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 dd, Color ca, Color cb)
            => DrawPolygon(new[] { a, b, c, dd }, new[] { ca, ca, cb, cb });
        Quad(new(0, 0), new(s.X, 0), new(s.X - w, w), new(w, w), c0, c1);                 // top
        Quad(new(s.X, s.Y), new(0, s.Y), new(w, s.Y - w), new(s.X - w, s.Y - w), c0, c1); // bottom
        Quad(new(0, s.Y), new(0, 0), new(w, w), new(w, s.Y - w), c0, c1);                 // left
        Quad(new(s.X, 0), new(s.X, s.Y), new(s.X - w, s.Y - w), new(s.X - w, w), c0, c1); // right
    }
}

