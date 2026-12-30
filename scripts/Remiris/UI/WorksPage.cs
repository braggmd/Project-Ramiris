using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>[DRAFT - Claude] quests thread 12/04: the works ledger at the Council Hall (Civic Heart). Each of the city's
/// works with what stands, what is building and what the next stage still needs. A row gives a measure (500 marks, or
/// what is left if less); the second button gives all the stage needs. Oriid's gold sink (card 12/04). Same ledger look as
/// the work board. Opened from Pause > CITY WORKS when <see cref="CityWorks.AtHall"/>.</summary>
public partial class WorksPage : CanvasLayer
{
    public const int Measure = 500;
    public bool IsOpen => _root != null && _root.Visible;
    public readonly List<string> Rows = new();
    public string LastSay { get; private set; } = "";
    Control _root;
    VBoxContainer _list;
    Label _head, _purse, _say;
    Remiris.Player.PlayerController _p;
    public event System.Action Back;

    public override void _Ready()
    {
        Layer = 42;
        _root = new Control { Visible = false };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);
        var shade = new ColorRect { Color = new Color(0.03f, 0.025f, 0.02f, 0.72f), MouseFilter = Control.MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(shade);
        var page = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = new Color("#E9DFC8"), BorderColor = new Color("#967848") };
        sb.SetBorderWidthAll(0); sb.BorderWidthTop = 6; sb.SetContentMarginAll(28); sb.SetCornerRadiusAll(2);
        page.AddThemeStyleboxOverride("panel", sb);
        page.SetAnchorsPreset(Control.LayoutPreset.Center);
        page.OffsetLeft = -520; page.OffsetRight = 520; page.OffsetTop = -330; page.OffsetBottom = 330;
        _root.AddChild(page);
        var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 10); page.AddChild(col);
        _head = Ink(26, "#3A2A1A"); col.AddChild(_head);
        _purse = Ink(16, "#6A5236"); col.AddChild(_purse);
        col.AddChild(new HSeparator());
        var scroll = new ScrollContainer { FollowFocus = true, CustomMinimumSize = new Vector2(0, 430), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        col.AddChild(scroll);
        _list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; _list.AddThemeConstantOverride("separation", 4); scroll.AddChild(_list);
        _say = Ink(16, "#7A3A1A"); _say.AutowrapMode = TextServer.AutowrapMode.WordSmart; col.AddChild(_say);
        var hint = Ink(13, "#6A5236"); Keys.Bind(hint, () => $"{Keys.Nav}  choose    {Keys.Take}  give    {Keys.West("F")}  give all it needs    {Keys.Back}  leave"); col.AddChild(hint);   // UI rework 12/10
    }

    static Label Ink(int size, string hex)
    {
        var l = new Label();
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", new Color(hex));
        return l;
    }

    public void Open(Remiris.Player.PlayerController p)
    {
        _p = p;
        LastSay = "";
        Fill();
        _root.Visible = true;
        if (p != null) p.CutsceneLock = true;
    }

    public void Close()
    {
        _root.Visible = false;
        if (_p != null && IsInstanceValid(_p)) _p.CutsceneLock = false;
        Back?.Invoke();
    }

    void Fill()
    {
        _head.Text = "The city's works, Council Hall";
        _purse.Text = $"Purse: {Purse.Marks:N0} marks   ·   given to the works: {CityWorks.GivenToWorks:N0} of {CityWorks.Total:N0}"
            + string.Concat(CityWorks.Blocks.Where(b => CityWorks.PlotsClear(b.Id) > 0).Select(b => $"   ·   {b.Name}: {CityWorks.HomesFilled(b.Id)} of {b.Plots.Count} homes filled"))
            + string.Concat(CityWorks.Quarters.Where(q => CityWorks.DistrictStage(q.Id) == 3).Select(q => $"   ·   {q.Name} is whole"));
        foreach (var c in _list.GetChildren()) { _list.RemoveChild(c); c.QueueFree(); }
        Rows.Clear();
        foreach (var w in CityWorks.Works)
        {
            var b = new Button { Text = CityWorks.Line(w.Id), Alignment = HorizontalAlignment.Left, Flat = true, FocusMode = Control.FocusModeEnum.All, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            b.AddThemeFontSizeOverride("font_size", 16);
            b.AddThemeColorOverride("font_color", new Color(CityWorks.Why(w.Id) == "" ? "#3A2A1A" : "#7A6A56"));
            b.AddThemeColorOverride("font_focus_color", new Color("#8A4A12"));
            b.AddThemeStyleboxOverride("focus", MenuNav.PaperFocus());   // menus pass 2: a highlight you can see
            b.AddThemeColorOverride("font_hover_color", new Color("#8A4A12"));
            string id = w.Id;
            b.Pressed += () => Give(id, Measure);
            b.GuiInput += e => { if (e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.F } or InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.X }) Give(id, int.MaxValue); };
            _list.AddChild(b);
            Rows.Add(id);
        }
        Callable.From(() => { if (_list.GetChildCount() > 0 && _list.GetChild(0) is Button b0 && IsInstanceValid(b0)) b0.GrabFocus(); }).CallDeferred();
        _say.Text = LastSay;
    }

    /// <summary>Give up to <paramref name="marks"/> to a work. Tests call it.</summary>
    public int Give(string id, int marks)
    {
        int given = CityWorks.Fund(id, marks, out var why);
        var w = CityWorks.Get(id);
        LastSay = given > 0
            ? (CityWorks.Building(id) && CityWorks.BuildDays(id) == w.Stages[CityWorks.StageOf(id)].Days
                ? $"Given {given:N0} marks. The stage is paid: the builders start at dawn."
                : $"Given {given:N0} marks. The clerk writes your name in the roll.")
            : why;
        if (given > 0) Remiris.Audio.AudioHooks.Play("ui_confirm");
        Fill();
        return given;
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        bool back = e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }
                    || e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.B };
        if (back) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
