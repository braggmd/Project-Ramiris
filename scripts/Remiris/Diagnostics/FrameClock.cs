using System.Globalization;
using Godot;

namespace Remiris.Diagnostics;

/// <summary>
/// Optional debug frame clock at the bottom of the screen (stability lane, 12/11, Oriid's ask): the run clock and frame
/// number every run-log line carries, plus fps and frame time, so a time read off the screen ("about 12:30 the kid ran
/// off") finds its lines in logs/run_*.log. Settings > Debug > Frame clock, or the Home key. The choice is kept in
/// user://recorder.cfg. A MARK (Insert, or L3 + R3) flashes here with its number.
/// </summary>
public partial class FrameClock : CanvasLayer
{
    const string Cfg = "user://recorder.cfg";
    static FrameClock _i;
    static bool _on;
    Label _label;
    double _flashUntil;
    int _flashN;
    double _accMs; int _accN; string _rate = "";

    public static bool Shown => _on;
    public const Key ToggleKey = Key.Home;

    /// <summary>Called once at boot (SceneSwitcher). Adds the layer to the root; it draws nothing while off.</summary>
    public static void Boot(SceneTree tree)
    {
        if (_i != null) return;
        var c = new ConfigFile();
        _on = c.Load(Cfg) == Error.Ok && c.GetValue("clock", "on", false).AsBool();
        foreach (var a in OS.GetCmdlineUserArgs()) if (a == "--frame-clock") _on = true;
        _i = new FrameClock { Name = "FrameClock", Layer = 126, ProcessMode = ProcessModeEnum.Always };
        var root = tree.Root;
        Callable.From(() => { if (GodotObject.IsInstanceValid(_i) && _i.GetParent() == null) root.AddChild(_i); }).CallDeferred();
    }

    public static void Set(bool on)
    {
        _on = on;
        var c = new ConfigFile();
        c.Load(Cfg);
        c.SetValue("clock", "on", on);
        c.Save(Cfg);
        if (_i != null && GodotObject.IsInstanceValid(_i) && _i._label != null) _i._label.Visible = on;
        FlightRecorder.Note("clock", on ? "frame clock shown" : "frame clock hidden");
    }

    public static void Toggle() => Set(!_on);

    public static void Flash(int n)
    {
        if (_i == null || !GodotObject.IsInstanceValid(_i)) return;
        _i._flashN = n;
        _i._flashUntil = FlightRecorder.Clock + 2.5;
    }

    public override void _Ready()
    {
        _label = new Label
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Visible = _on,
        };
        _label.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        _label.OffsetLeft = -320; _label.OffsetRight = 320; _label.OffsetTop = -34; _label.OffsetBottom = -6;
        _label.AddThemeFontSizeOverride("font_size", 18);
        _label.AddThemeColorOverride("font_color", new Color(1f, 1f, 1f, 0.9f));
        _label.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.9f));
        _label.AddThemeConstantOverride("outline_size", 5);
        AddChild(_label);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey k && k.Pressed && !k.Echo && k.PhysicalKeycode == ToggleKey) { Toggle(); GetViewport().SetInputAsHandled(); }
    }

    public override void _Process(double delta)
    {
        bool flash = FlightRecorder.Clock < _flashUntil;
        _label.Visible = _on || flash;
        if (!_label.Visible) return;
        _accMs += delta * 1000.0; _accN++;
        if (_accMs >= 500 || _rate.Length == 0)
        {
            double avg = _accMs / System.Math.Max(1, _accN);
            _rate = (1000.0 / System.Math.Max(0.01, avg)).ToString("0", CultureInfo.InvariantCulture) + " fps  " + avg.ToString("0.0", CultureInfo.InvariantCulture) + " ms";
            _accMs = 0; _accN = 0;
        }
        string t = FlightRecorder.Fmt(FlightRecorder.Clock) + "   f" + FlightRecorder.Frame + "   " + _rate;
        if (flash) t = "MARK " + _flashN + " saved   " + t;
        _label.Text = t;
    }
}
