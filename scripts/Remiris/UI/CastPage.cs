using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Story;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>Build your own cast (Oriid's card 12/29): pick a power, a shape and a twist, read what the mix does, hold it.
/// Opened from the foci page. Rows of buttons, so the D-pad walks it: left / right along a row, down to HOLD.
/// The rules and the words are in Systems/Casts.cs and data/items/casts.json.</summary>
public partial class CastPage : Control
{
    public event System.Action Back;
    public readonly Dictionary<string, Button> PowerButtons = new(), ShapeButtons = new(), TwistButtons = new();
    public Button HoldButton;
    public Label NameLabel, Detail, Say;
    public string Power { get; private set; } = "pyre";
    public string Shape { get; private set; } = "";
    public string Twist { get; private set; } = "";

    public static CastPage Make()
    {
        var p = new CastPage { Visible = false, MouseFilter = MouseFilterEnum.Stop, Name = "CastPage" };
        p.SetAnchorsPreset(LayoutPreset.FullRect);
        return p;
    }

    public override void _Ready()
    {
        MenuNav.Trap(this);
        ProcessMode = ProcessModeEnum.Always;
        var shade = new ColorRect { Color = new Color(0.03f, 0.03f, 0.04f, 1f), MouseFilter = MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(shade);
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1200, 700));
        AddChild(UiKit.Center(panel));
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 14); panel.AddChild(v);
        v.AddChild(UiKit.Text("YOUR OWN CAST", 40, UiKit.Gold, true));
        v.AddChild(UiKit.Text("A power, a shape and a twist. It costs what the plain cast costs, and it grows with use.", 17, UiKit.Muted));
        v.AddChild(new HSeparator());
        Row(v, "POWER", Casts.Powers.Select(p => (p.Id, Remiris.Shared.Elements.Table[Foci.PolarityOf(p.Id)].DisplayName, p.Text)), PowerButtons, Choose);
        Row(v, "SHAPE", Casts.Shapes.Select(s => (s.Id, s.Name, s.Text)), ShapeButtons, id => { if (Casts.Knows(id)) { Shape = id; Say.Text = ""; } else Say.Text = "Not known yet. Find or buy a focus that throws this shape."; Refresh(); });
        Row(v, "TWIST", Casts.Twists.Select(t => (t.Id, t.Name, t.Text)), TwistButtons, id => { Twist = id; Say.Text = ""; Refresh(); });
        v.AddChild(new HSeparator());
        NameLabel = UiKit.Text("", 30, UiKit.Gold, true); v.AddChild(NameLabel);
        Detail = UiKit.Text("", 20, UiKit.Ink); Detail.AutowrapMode = TextServer.AutowrapMode.WordSmart; Detail.CustomMinimumSize = new Vector2(1100, 84); v.AddChild(Detail);
        Say = UiKit.Text("", 18, UiKit.GoldDim); v.AddChild(Say);
        var foot = new HBoxContainer(); foot.AddThemeConstantOverride("separation", 20); v.AddChild(foot);
        HoldButton = UiKit.MenuButton("HOLD THIS CAST", new Vector2(360, 56), 22); HoldButton.Pressed += () => Hold(); foot.AddChild(HoldButton);
        var back = UiKit.MenuButton("BACK", new Vector2(240, 56), 22); back.Pressed += Close; foot.AddChild(back);
    }

    void Row(VBoxContainer v, string head, IEnumerable<(string id, string name, string text)> parts, Dictionary<string, Button> into, System.Action<string> pick)
    {
        var h = new HBoxContainer(); h.AddThemeConstantOverride("separation", 12); v.AddChild(h);
        var l = UiKit.Text(head, 20, UiKit.Muted, true); l.CustomMinimumSize = new Vector2(130, 0); h.AddChild(l);
        var list = parts.ToList();
        bool many = list.Count > 4;   // 12/30: seven powers share the row the shapes have
        float wide = Mathf.Min(300f, (1100f - 130f - 12f * list.Count) / list.Count);
        foreach (var (id, name, text) in list)
        {
            var b = UiKit.MenuButton(name, new Vector2(wide, 56), many ? 17 : 20); b.Name = head + "_" + id; b.TooltipText = text;
            b.Pressed += () => pick(id);
            b.MouseEntered += () => b.GrabFocus();
            h.AddChild(b); into[id] = b;
        }
    }

    /// <summary>Opens on a power with the cast already built for it, or the first shape known and the first twist.</summary>
    public void Open(string power)
    {
        Visible = true;
        Choose(Casts.Buildable(power) ? power : Casts.Powers[0].Id);
        (ShapeButtons.TryGetValue(Shape, out var b) ? b : PowerButtons[Power]).GrabFocus();
    }

    void Choose(string power)
    {
        if (!Labyrinths.Holds(Foci.PolarityOf(power))) { Say.Text = $"Needs {Remiris.Shared.Elements.Label(Foci.PolarityOf(power))} first."; return; }
        Power = power;
        Say.Text = "";
        string s = Casts.ShapeOf(power), t = Casts.TwistOf(power);
        Shape = Casts.Knows(s) ? s : Casts.Knows(Shape) ? Shape : Casts.Shapes.FirstOrDefault(x => Casts.Knows(x.Id))?.Id ?? "";
        Twist = Casts.GetTwist(t) != null ? t : Casts.GetTwist(Twist) != null ? Twist : Casts.Twists[0].Id;
        Refresh();
    }

    /// <summary>Tests call these like a press.</summary>
    public void Press(Dictionary<string, Button> row, string id) => row[id].EmitSignal(BaseButton.SignalName.Pressed);

    public string Hold()
    {
        string why = Shape == "" ? "Find a focus first: it teaches you its shape." : Casts.Build(Power, Shape, Twist);
        Say.Text = why == "" ? $"{Foci.Equipped(Power)?.Name} held." : why;
        Refresh();
        return why;
    }

    public void Close() { Visible = false; Back?.Invoke(); }

    public void Refresh()
    {
        void Mark(Dictionary<string, Button> row, string on, System.Func<string, bool> open)
        {
            foreach (var (id, b) in row) b.Modulate = id == on ? UiKit.Gold : open(id) ? Colors.White : new Color(1f, 1f, 1f, 0.45f);
        }
        Mark(PowerButtons, Power, id => Labyrinths.Holds(Foci.PolarityOf(id)));
        Mark(ShapeButtons, Shape, Casts.Knows);
        Mark(TwistButtons, Twist, _ => true);
        var mix = Casts.Mix(Power, Shape, Twist);
        bool held = mix != null && Foci.Equipped(Power) == mix;
        NameLabel.Text = mix?.Name ?? "No shape known yet";
        Detail.Text = mix?.Text ?? "Every focus you find teaches you its shape. Then you can build with it.";
        HoldButton.Text = held ? "HELD" : "HOLD THIS CAST";
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible) return;
        if (e.IsActionPressed(InputActions.Pause) || e is InputEventJoypadButton jb && jb.Pressed && jb.ButtonIndex == PadMap.MenuBack) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
