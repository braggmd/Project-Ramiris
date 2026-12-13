using Godot;
using Remiris.Core;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>12/13 (Oriid's 12/13 notes: pass time, only forward): Pause > WAIT. Wait an hour or three, until dawn, midday,
/// dusk or night, or sleep until morning. Shows the clock now and why waiting is refused when it is.</summary>
public partial class WaitPage : Control
{
    Label _clock, _status;
    public readonly System.Collections.Generic.List<Button> Rows = new();
    public string Status => _status?.Text ?? "";
    public event System.Action Back, Waited;

    public static WaitPage Make()
    {
        var w = new WaitPage { Visible = false, MouseFilter = MouseFilterEnum.Stop, ProcessMode = ProcessModeEnum.Always };
        w.SetAnchorsPreset(LayoutPreset.FullRect);
        w.Build();
        return w;
    }

    void Build()
    {
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(760, 760));
        AddChild(UiKit.Center(panel));
        var vb = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center }; vb.AddThemeConstantOverride("separation", 10);
        panel.AddChild(vb);
        vb.AddChild(UiKit.Text("WAIT", 40, UiKit.Gold, true, HorizontalAlignment.Center));
        _clock = UiKit.Text("", 22, UiKit.Ink, false, HorizontalAlignment.Center);
        vb.AddChild(_clock);
        Row(vb, "ONE HOUR", () => PassTime.Hours(1));
        Row(vb, "THREE HOURS", () => PassTime.Hours(3));
        foreach (var (label, hour) in PassTime.Until) Row(vb, "UNTIL " + label.ToUpperInvariant(), () => PassTime.UntilHour(hour));
        Row(vb, "SLEEP UNTIL MORNING", PassTime.Sleep);
        _status = UiKit.Text("", 20, new Color(1f, 0.7f, 0.5f), false, HorizontalAlignment.Center);
        vb.AddChild(_status);
        vb.AddChild(UiKit.Text("Time only moves forward. Nothing in the story is lost by waiting.", 17, UiKit.Muted, false, HorizontalAlignment.Center));
    }

    void Row(VBoxContainer vb, string text, System.Func<string> act)
    {
        var b = UiKit.MenuButton(text, new Vector2(520, 58), 22);
        b.Pressed += () => Do(act);
        vb.AddChild(b);
        Rows.Add(b);
    }

    void Do(System.Func<string> act)
    {
        var why = act();
        if (why != "") { _status.Text = why; return; }
        Remiris.Audio.AudioHooks.Play("ui_confirm");
        _status.Text = PassTime.LastLine;
        Refresh();
        Waited?.Invoke();
    }

    void Refresh() => _clock.Text = $"{Remiris.World.CityClock.Label}  ·  {Remiris.Systems.WorldTime.PartWord(Remiris.World.CityClock.Part)}";

    public void Open(Remiris.Player.PlayerController who)
    {
        PassTime.Who = who;
        var why = PassTime.Why();
        _status.Text = why;
        foreach (var b in Rows) b.Disabled = why != "";
        Refresh();
        Visible = true;
        Rows[0].GrabFocus();
    }
    public void Close() { Visible = false; Back?.Invoke(); }

    public override void _Input(InputEvent e)
    {
        if (!Visible) return;
        bool back = e.IsActionPressed(InputActions.Pause) || e is InputEventJoypadButton jb && jb.Pressed && jb.ButtonIndex == PadMap.MenuBack;
        if (back) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
