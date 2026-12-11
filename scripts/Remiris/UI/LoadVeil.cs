using Godot;

namespace Remiris.UI;

/// <summary>Festival scenes lane (12/11, Oriid's playtest): "Don't show the player the game loading." A black cover with a
/// small "Loading" line that goes up when New Game, Continue or Load leaves the title, and lifts only once the campaign has
/// built where the player starts (the Festival course) and put them there, so the plaza spawn, the jump to the house and
/// the first heavy frames are never seen. It sits on the tree root, so it survives the scene change.
///
/// <see cref="Cover"/> raises it; <see cref="LiftWhenSettled"/> lifts it after <see cref="Remiris.Shared.Constants.VeilSettleFrames"/>
/// rendered frames and <see cref="Remiris.Shared.Constants.VeilSettleSeconds"/> (whichever is later), then fades. It never stays up past
/// <see cref="Remiris.Shared.Constants.VeilMaxSeconds"/>, whatever happens.</summary>
public partial class LoadVeil : CanvasLayer
{
    public static LoadVeil Instance { get; private set; }
    /// <summary>True while the cover is up (fading out counts as down).</summary>
    public static bool Up => Instance != null && IsInstanceValid(Instance) && Instance._state != State.Off && Instance._state != State.Fading;
    public static int Covers { get; private set; }
    public static int Lifts { get; private set; }

    enum State { Off, Holding, Settling, Fading }
    State _state = State.Off;
    ColorRect _black;
    Label _line;
    float _upT, _settleT, _fadeT, _dotT;
    int _settleFrames;

    /// <summary>Raise the cover now (before a scene change). Safe to call twice.</summary>
    public static void Cover(SceneTree tree, string why = "")
    {
        if (tree?.Root == null) return;
        if (Instance == null || !IsInstanceValid(Instance))
        {
            Instance = new LoadVeil { Name = "LoadVeil", Layer = 120, ProcessMode = ProcessModeEnum.Always };
            tree.Root.CallDeferred(Node.MethodName.AddChild, Instance);
        }
        Instance.Raise();
        Covers++;
        GD.Print("[veil] " + "up " + why);
        Remiris.Diagnostics.FlightRecorder.Note("loading", "cover up " + why);
    }

    /// <summary>The world is built and the player is where they start: lift once a few frames have drawn.</summary>
    public static void LiftWhenSettled(string why = "")
    {
        if (Instance == null || !IsInstanceValid(Instance) || Instance._state != State.Holding) return;
        Instance._state = State.Settling; Instance._settleT = 0f; Instance._settleFrames = 0;
        GD.Print("[veil] " + "settle " + why);
        Remiris.Vfx.PowerWarmup.Run(Instance.GetTree());   // stability lane 12/11: first-cast shader builds happen under the cover
    }

    /// <summary>Tests: drop it at once.</summary>
    public static void DropNow() { if (Instance != null && IsInstanceValid(Instance)) Instance.Off(); }

    public override void _Ready()
    {
        _black = new ColorRect { Name = "Black", Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Stop };
        _black.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_black);
        _line = new Label { Name = "Line", Text = "Loading", HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
        _line.AddThemeFontSizeOverride("font_size", 26);
        _line.AddThemeColorOverride("font_color", new Color("#E8D9A8"));
        _line.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _line.OffsetRight = -48f; _line.OffsetBottom = -40f;
        _black.AddChild(_line);
        if (_state == State.Off) Visible = false;
    }

    void Raise()
    {
        _state = State.Holding; _upT = 0f; _fadeT = 0f; _dotT = 0f;
        Visible = true;
        if (_black != null) { _black.Modulate = Colors.White; _black.MouseFilter = Control.MouseFilterEnum.Stop; }
    }

    void Off()
    {
        _state = State.Off; Visible = false;
        if (_black != null) _black.MouseFilter = Control.MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta)
    {
        if (_state == State.Off) return;
        float d = (float)delta;
        _upT += d;
        _dotT += d;
        if (_line != null) _line.Text = "Loading" + new string('.', 1 + (int)(_dotT * 2f) % 3);
        if (_state is State.Holding or State.Settling && _upT >= Remiris.Shared.Constants.VeilMaxSeconds)
        {   // never trap the player behind it
            GD.Print("[veil] " + $"timeout after {_upT:0.0}s");
            Remiris.Diagnostics.FlightRecorder.Note("loading", $"cover TIMED OUT after {_upT:0.0} s: nothing said the start was built", flush: true);
            _state = State.Fading; _fadeT = 0f;
        }
        if (_state == State.Settling)
        {
            // a frame longer than a quarter second is still the build: it counts as no time
            if (d < 0.25f) _settleT += d;
            _settleFrames++;
            if (_settleFrames >= Remiris.Shared.Constants.VeilSettleFrames && _settleT >= Remiris.Shared.Constants.VeilSettleSeconds) { _state = State.Fading; _fadeT = 0f; }
        }
        if (_state == State.Fading)
        {
            _fadeT += d;
            if (_black != null) { _black.MouseFilter = Control.MouseFilterEnum.Ignore; _black.Modulate = new Color(1, 1, 1, Mathf.Clamp(1f - _fadeT / Remiris.Shared.Constants.VeilFadeSeconds, 0f, 1f)); }
            if (_fadeT >= Remiris.Shared.Constants.VeilFadeSeconds) { Off(); Lifts++; GD.Print("[veil] " + $"lifted after {_upT:0.0}s"); Remiris.Diagnostics.FlightRecorder.Note("loading", $"cover lifted after {_upT:0.0} s"); }
        }
    }
}
