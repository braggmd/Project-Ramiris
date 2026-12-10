using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>Plan phase 2 (12/10): the foci screen. One row per focus: its name and shape, its level and uses to the next,
/// HOLD (or HELD), and for one not found yet, where it is or its price in glints (BUY). A bare-hand row puts the focus
/// away (the plain fireball). Opened from the Skills page.</summary>
public partial class FociPage : Control
{
    public event System.Action Back;
    public Label Glints, Say, Detail;
    public readonly Dictionary<string, Button> Rows = new();
    public Button BareButton;

    public static FociPage Make()
    {
        var p = new FociPage { Visible = false, MouseFilter = MouseFilterEnum.Stop, Name = "FociPage" };
        p.SetAnchorsPreset(LayoutPreset.FullRect);
        return p;
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        var shade = new ColorRect { Color = new Color(0.03f, 0.03f, 0.04f, 0.96f), MouseFilter = MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(shade);
        AddChild(UiKit.Backdrop(true));
        var panel = UiKit.Panel(new Vector2(1200, 700));
        AddChild(UiKit.Center(panel));
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 10); panel.AddChild(v);
        var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 28); v.AddChild(head);
        head.AddChild(UiKit.Text("FOCI", 40, UiKit.Gold, true));
        Glints = UiKit.Text("", 24, UiKit.Ink, true); head.AddChild(Glints);
        v.AddChild(UiKit.Text("A focus only shapes the Ramiri you hold: it bends the cast, it never makes it. It grows with use.", 17, UiKit.Muted));
        v.AddChild(new HSeparator());
        v.AddChild(UiKit.Text("PYRE", 22, UiKit.Gold, true));
        BareButton = UiKit.MenuButton("", new Vector2(1100, 46), 18); BareButton.Pressed += () => { Foci.Equip("pyre", ""); Say.Text = "Bare hand: the plain fireball."; Refresh(); };
        BareButton.FocusEntered += () => Detail.Text = "The plain Pyre fireball, no focus.";
        v.AddChild(BareButton);
        foreach (var f in Foci.All.Values.Where(x => x.Power == "pyre"))
        {
            var b = UiKit.MenuButton("", new Vector2(1100, 46), 18); b.Name = "Focus_" + f.Id; b.ClipText = true;
            var id = f.Id;
            b.Pressed += () => Pick(id);
            b.FocusEntered += () => Show(id); b.MouseEntered += () => b.GrabFocus();
            v.AddChild(b); Rows[id] = b;
        }
        v.AddChild(new HSeparator());
        Detail = UiKit.Text("", 19, UiKit.Ink); Detail.AutowrapMode = TextServer.AutowrapMode.WordSmart; Detail.CustomMinimumSize = new Vector2(1100, 70); v.AddChild(Detail);
        Say = UiKit.Text("", 17, UiKit.GoldDim); v.AddChild(Say);
        var back = UiKit.MenuButton("BACK", new Vector2(240, 56), 22); back.Pressed += Close; v.AddChild(back);
    }

    public bool IsOpen => Visible;
    public void Open() { Visible = true; Say.Text = ""; Refresh(); (Rows.Values.FirstOrDefault() ?? BareButton)?.GrabFocus(); }
    public void Close() { Visible = false; Back?.Invoke(); }

    /// <summary>Hold an owned focus, or buy one for glints. Tests call it.</summary>
    public string Pick(string id)
    {
        var f = Foci.Get(id);
        string why = "";
        if (f == null) why = "No such focus.";
        else if (Foci.Owns(id)) { Foci.Equip(f.Power, id); Say.Text = $"{f.Name} held."; }
        else
        {
            why = Foci.Buy(id);
            Say.Text = why == "" ? $"{f.Name} bought and held." : why;
            if (why == "") Foci.Equip(f.Power, id);
        }
        if (why != "") Say.Text = why;
        Refresh(); Show(id);
        return why;
    }

    void Show(string id)
    {
        var f = Foci.Get(id);
        if (f == null) return;
        string lvl = Foci.Owns(id) ? $"Level {Foci.Level(id)}/{Foci.MaxLevel}" + (Foci.ToNext(id) > 0 ? $", {Foci.ToNext(id)} more hits to the next." : ", the top.") : f.Found;
        Detail.Text = $"{f.Name} ({ShapeName(f.Shape)}). {f.Text}  {lvl}";
    }

    public static string ShapeName(string shape) => shape switch { "scatter" => "scatter", "lob" => "lob", "lance" => "lance", "mine" => "snare", _ => shape };

    public void Refresh()
    {
        Glints.Text = $"Glints {Collectibles.Glints}";
        var held = Foci.Equipped("pyre");
        BareButton.Text = (held == null ? "HELD  " : "") + "Bare hand: the plain fireball";
        foreach (var (id, b) in Rows)
        {
            var f = Foci.Get(id);
            bool own = Foci.Owns(id);
            string tail = own ? (held?.Id == id ? "HELD" : "HOLD") + $"   level {Foci.Level(id)}" : f.Price > 0 ? $"BUY  {f.Price} glints" : "not found yet";
            b.Text = $"{f.Name}  ({ShapeName(f.Shape)})   {tail}";
            b.Modulate = own || f.Price > 0 ? Colors.White : new Color(1f, 1f, 1f, 0.55f);
        }
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible) return;
        if (e.IsActionPressed(InputActions.Pause) || e is InputEventJoypadButton jb && jb.Pressed && jb.ButtonIndex == PadMap.MenuBack) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
