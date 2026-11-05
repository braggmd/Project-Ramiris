using System.Collections.Generic;
using Godot;

namespace Remiris.UI;

/// <summary>v5.6 toasts (Framer art, top-right, 2.5 s): "Saving..." (spinner) and "Checkpoint reached". Lives on the root
/// (ProcessMode Always) so it shows over the pause menu and survives scene loads.</summary>
public partial class Toasts : CanvasLayer
{
    public enum Kind { Saving, Checkpoint }
    public const float Duration = 2.5f, SavingDuration = 1.2f;
    static Toasts _inst;
    public static readonly Dictionary<Kind, int> Shown = new() { [Kind.Saving] = 0, [Kind.Checkpoint] = 0 };
    public static Kind? Current => _inst != null && IsInstanceValid(_inst) && _inst._t > 0f ? _inst._kind : null;
    public static float Remaining => _inst != null && IsInstanceValid(_inst) ? _inst._t : 0f;
    TextureRect _art, _spin;
    float _t, _len;
    Kind _kind;
    readonly Queue<Kind> _queue = new();

    public static void Show(Kind k)
    {
        Shown[k]++;
        if (_inst == null || !IsInstanceValid(_inst))
        {
            if (Engine.GetMainLoop() is not SceneTree tree) return;
            _inst = new Toasts { Name = "Toasts", Layer = 60, ProcessMode = ProcessModeEnum.Always };
            tree.Root.AddChild(_inst);
        }
        if (_inst._t > 0f && _inst._kind != k) _inst._queue.Enqueue(k);
        else _inst.Begin(k);
    }

    public override void _Ready()
    {
        _art = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspect, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _art.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _art.OffsetLeft = -460; _art.OffsetRight = -24; _art.OffsetTop = 24; _art.OffsetBottom = 99;
        AddChild(_art);
        _spin = new TextureRect { Texture = UiKit.Tex("res://textures/ui/ui_toast_saving_layer_spinner_72.png"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, Size = new Vector2(56, 56), Position = new Vector2(10, 9.5f), PivotOffset = new Vector2(28, 28), MouseFilter = Control.MouseFilterEnum.Ignore };
        _art.AddChild(_spin);
    }

    void Begin(Kind k)
    {
        if (_art == null) { CallDeferred(MethodName.BeginDeferred, (int)k); _kind = k; _t = k == Kind.Saving ? SavingDuration : Duration; return; }
        _kind = k; _t = _len = k == Kind.Saving ? SavingDuration : Duration;
        _art.Texture = UiKit.Tex(k == Kind.Saving ? "res://textures/ui/ui_toast_saving_560x96.png" : "res://textures/ui/ui_toast_checkpoint_reached_560x96.png");
        _art.Visible = true; _spin.Visible = k == Kind.Saving;
    }
    void BeginDeferred(int k) => Begin((Kind)k);

    public override void _Process(double delta)
    {
        if (_t <= 0f) return;
        float d = (float)delta;
        _t -= d;
        if (_spin.Visible) _spin.Rotation += d * 6f;
        float a = Mathf.Clamp(Mathf.Min(_t, _len - _t) / 0.25f, 0f, 1f);
        _art.Modulate = new Color(1, 1, 1, a);
        if (_t <= 0f) { _art.Visible = false; if (_queue.Count > 0) Begin(_queue.Dequeue()); }
    }
}
