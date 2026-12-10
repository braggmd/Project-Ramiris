using Godot;

namespace Remiris.UI;

/// <summary>Plan job 8 (12/09): the talk ring's line for this seat's screen, outside the campaign's story UI (open-world
/// crowds, co-op seat 2). Whoever drives the ring sets it every frame; a frame without it clears it.</summary>
public partial class RemirisHud
{
    Label _ringLabel;
    ulong _ringFrame = ulong.MaxValue;
    public string RingPrompt { get; private set; } = "";

    public void SetRingPrompt(string text)
    {
        RingPrompt = text ?? "";
        _ringFrame = Engine.GetProcessFrames();
    }

    void RingPromptTick()
    {
        if (_root == null) return;
        if (_ringLabel == null)
        {
            _ringLabel = UiKit.Text("", 22, UiKit.Ink, false, HorizontalAlignment.Center);
            _ringLabel.MouseFilter = Control.MouseFilterEnum.Ignore;
            _ringLabel.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
            _ringLabel.GrowHorizontal = Control.GrowDirection.Both; _ringLabel.GrowVertical = Control.GrowDirection.Begin;
            _ringLabel.OffsetBottom = -150f;
            _ringLabel.AddThemeConstantOverride("outline_size", 6); _ringLabel.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.8f));
            _root.AddChild(_ringLabel);
        }
        bool live = _ringFrame != ulong.MaxValue && Engine.GetProcessFrames() - _ringFrame <= 1;
        if (!live) RingPrompt = "";
        var shown = Keys.Live(RingPrompt);   // UI rework 12/10: the Use key of the device in use
        if (_ringLabel.Text != shown) _ringLabel.Text = shown;
        _ringLabel.Visible = RingPrompt.Length > 0;
    }
}
