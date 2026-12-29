using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>Plan phase 2 (12/10): the foci screen. One row per focus: its name and shape, its level and uses to the next,
/// HOLD (or HELD), and for one not found yet, where it is or its price in glints (BUY). A bare-hand row puts the focus
/// away (the plain cast). One tab per power the player holds (12/10: every power has foci). Opened from the Skills page.</summary>
public partial class FociPage : Control
{
    public event System.Action Back;
    public Label Glints, Say, Detail;
    public readonly Dictionary<string, Button> Rows = new();
    public Button BareButton, OwnButton;   // OwnButton 12/29: build your own cast (CastPage)
    public CastPage CastUi { get; private set; }
    public readonly Dictionary<string, Button> Tabs = new();
    public string Power { get; private set; } = "pyre";
    Label _powerHead;

    public static FociPage Make()
    {
        var p = new FociPage { Visible = false, MouseFilter = MouseFilterEnum.Stop, Name = "FociPage" };
        p.SetAnchorsPreset(LayoutPreset.FullRect);
        return p;
    }

    public override void _Ready()
    {
        MenuNav.Trap(this);   // menus pass 2 (12/11): the D-pad cannot walk off onto the SKILLS page underneath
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
        var tabs = new HBoxContainer(); tabs.AddThemeConstantOverride("separation", 8); v.AddChild(tabs);
        foreach (var lab in Remiris.Story.Labyrinths.All)
        {
            var t = UiKit.MenuButton(Remiris.Shared.Elements.Table[lab.Power].DisplayName.ToUpperInvariant(), new Vector2(150, 40), 16); t.Name = "Tab_" + lab.Id;
            var pw = lab.Id;
            t.Pressed += () => ShowPower(pw);
            tabs.AddChild(t); Tabs[pw] = t;
        }
        _powerHead = UiKit.Text("PYRE", 22, UiKit.Gold, true); v.AddChild(_powerHead);
        BareButton = UiKit.MenuButton("", new Vector2(1100, 46), 18); BareButton.Pressed += () => { Foci.Equip(Power, ""); Say.Text = "Bare hand: the plain cast."; Refresh(); };
        BareButton.FocusEntered += () => Detail.Text = "The plain cast, no focus.";
        v.AddChild(BareButton);
        OwnButton = UiKit.MenuButton("", new Vector2(1100, 46), 18); OwnButton.Name = "OwnCast"; OwnButton.Pressed += OpenCast;
        OwnButton.FocusEntered += () => Detail.Text = Foci.Get(Casts.IdOf(Power)) is { } own ? $"{own.Name}. {own.Text}  {LevelLine(own.Id)}" : "Your own mix: a power, a shape and a twist.";
        v.AddChild(OwnButton);
        foreach (var f in Foci.All.Values)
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

    /// <summary>12/29: the build-your-own page for the power shown.</summary>
    public void OpenCast()
    {
        if (CastUi == null) { CastUi = CastPage.Make(); CastUi.Back += () => { Refresh(); OwnButton.GrabFocus(); }; AddChild(CastUi); }
        CastUi.Open(Power);
    }

    static string LevelLine(string id) => $"Level {Foci.Level(id)}/{Foci.MaxLevel}" + (Foci.ToNext(id) > 0 ? $", {Foci.ToNext(id)} more hits to the next." : ", the top.");

    public bool IsOpen => Visible;
    public void Open() { Visible = true; Say.Text = ""; ShowPower(Shown(Power) ? Power : "pyre"); }

    /// <summary>A power's tab shows once the player holds the power or owns one of its foci.</summary>
    public static bool Shown(string power) => Remiris.Story.Labyrinths.Holds(Foci.PolarityOf(power)) || Foci.For(power).Any(f => Foci.Owns(f.Id));

    /// <summary>Lists one power's foci. Tests call it.</summary>
    public void ShowPower(string power)
    {
        Power = power;
        Refresh();
        Rows.Values.FirstOrDefault(b => b.Visible)?.GrabFocus();
        if (Rows.Values.All(b => !b.Visible)) BareButton.GrabFocus();
    }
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
        string lvl = Foci.Owns(id) ? LevelLine(id) : f.Found;
        Detail.Text = $"{f.Name} ({ShapeName(f.Shape)}). {f.Text}  {lvl}";
    }

    public static string ShapeName(string shape) => shape switch { "scatter" => "scatter", "lob" => "lob", "lance" => "lance", "mine" => "snare", _ => shape };

    public void Refresh()
    {
        Glints.Text = $"Glints {Collectibles.Glints}";
        var held = Foci.Equipped(Power);
        var pol = Foci.PolarityOf(Power);
        if (_powerHead != null) _powerHead.Text = Remiris.Shared.Elements.Table[pol].DisplayName.ToUpperInvariant();
        foreach (var (pw, t) in Tabs) { t.Visible = Shown(pw); t.Modulate = pw == Power ? UiKit.Gold : Colors.White; }
        BareButton.Text = (held == null ? "HELD  " : "") + "Bare hand: the plain cast";
        OwnButton.Visible = Casts.Buildable(Power);
        var mine = Foci.Get(Casts.IdOf(Power));
        OwnButton.Text = mine == null ? "Build your own cast" : $"Your own: {mine.Name}   {(held?.Id == mine.Id ? "HELD" : "CHANGE OR HOLD")}   level {Foci.Level(mine.Id)}";
        foreach (var (id, b) in Rows)
        {
            var f = Foci.Get(id);
            b.Visible = f.Power == Power;
            bool own = Foci.Owns(id);
            string tail = own ? (held?.Id == id ? "HELD" : "HOLD") + $"   level {Foci.Level(id)}" : f.Price > 0 ? $"BUY  {f.Price} glints" : "not found yet";
            b.Text = $"{f.Name}  ({ShapeName(f.Shape)})   {tail}";
            b.Modulate = own || f.Price > 0 ? Colors.White : new Color(1f, 1f, 1f, 0.55f);
        }
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible || CastUi is { Visible: true }) return;
        if (e.IsActionPressed(InputActions.Pause) || e is InputEventJoypadButton jb && jb.Pressed && jb.ButtonIndex == PadMap.MenuBack) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
