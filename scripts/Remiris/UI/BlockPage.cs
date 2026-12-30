using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>[DRAFT - Claude] 12/29 rebuilding districts: the page at a cleared plot or a neighbour's door. The first rows give
/// the plot to someone (or swap two homes); the last one fits out the trade of whoever lives here. Under them, everyone on
/// the block with what they want and whether they have it. Same paper as the works ledger. Opened by Levels/DistrictBlock.</summary>
public partial class BlockPage : CanvasLayer
{
    public bool IsOpen => _root != null && _root.Visible;
    /// <summary>What each button does, in order: "settle:&lt;person&gt;", "fit:&lt;person&gt;", "post:&lt;person&gt;", "steward:&lt;person&gt;", "order:&lt;order&gt;" or "leave".</summary>
    public readonly List<string> Rows = new();
    public string LastSay { get; private set; } = "";
    public string Block { get; private set; } = "";
    public string Plot { get; private set; } = "";
    Control _root;
    VBoxContainer _list;
    Label _head, _sub, _say;
    Remiris.Player.PlayerController _p;

    public override void _Ready()
    {
        Layer = 42;
        _root = new Control { Visible = false };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);
        var shade = new ColorRect { Color = new Color(0.03f, 0.025f, 0.02f, 0.6f), MouseFilter = Control.MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(shade);
        var page = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = new Color("#E9DFC8"), BorderColor = new Color("#967848") };
        sb.BorderWidthTop = 6; sb.SetContentMarginAll(28); sb.SetCornerRadiusAll(2);
        page.AddThemeStyleboxOverride("panel", sb);
        page.SetAnchorsPreset(Control.LayoutPreset.Center);
        page.OffsetLeft = -480; page.OffsetRight = 480; page.OffsetTop = -330; page.OffsetBottom = 330;
        _root.AddChild(page);
        var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 10); page.AddChild(col);
        col.AddChild(_head = Ink(26, "#3A2A1A"));
        col.AddChild(_sub = Ink(16, "#6A5236"));
        col.AddChild(new HSeparator());
        var scroll = new ScrollContainer { FollowFocus = true, SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        col.AddChild(scroll);
        _list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; _list.AddThemeConstantOverride("separation", 4); scroll.AddChild(_list);
        col.AddChild(_say = Ink(16, "#7A3A1A"));
        var hint = Ink(13, "#6A5236"); Keys.Bind(hint, () => $"{Keys.Nav}  choose    {Keys.Take}  take    {Keys.Back}  leave"); col.AddChild(hint);
    }

    static Label Ink(int size, string hex)
    {
        var l = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", new Color(hex));
        return l;
    }

    public void Open(Remiris.Player.PlayerController p, string block, string plot)
    {
        if (CityWorks.BlockOf(block)?.PlotOf(plot) == null) return;
        _p = p; Block = block; Plot = plot; LastSay = "";
        Fill();
        _root.Visible = true;
        if (p != null) p.CutsceneLock = true;
    }

    public void Close()
    {
        _root.Visible = false;
        if (_p != null && IsInstanceValid(_p)) _p.CutsceneLock = false;
    }

    void Row(string key, string text, bool can = true)
    {
        var b = new Button { Text = text, Alignment = HorizontalAlignment.Left, Flat = true, FocusMode = Control.FocusModeEnum.All, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        b.AddThemeFontSizeOverride("font_size", 18);
        b.AddThemeColorOverride("font_color", new Color(can ? "#3A2A1A" : "#7A6A56"));
        b.AddThemeColorOverride("font_focus_color", new Color("#8A4A12"));
        b.AddThemeColorOverride("font_hover_color", new Color("#8A4A12"));
        b.AddThemeStyleboxOverride("focus", MenuNav.PaperFocus());
        b.Pressed += () => Take(key);
        _list.AddChild(b);
        Rows.Add(key);
    }

    void Fill()
    {
        var b = CityWorks.BlockOf(Block); var plot = b.PlotOf(Plot);
        string who = CityWorks.PlotWho(Block, Plot);
        var now = b.Person(who);
        _head.Text = $"{b.Name}, {plot.Name}";
        _sub.Text = (now == null ? CityWorks.PlotUp(Block, Plot) ? "An empty house." : "Clean ground. The Restoration only builds for somebody."
            : CityWorks.PlotUp(Block, Plot) ? $"{now.Name}, {now.Trade}, lives here." : $"{now.Name} is coming home. " + (CityWorks.Signs(Block, who) ? "The house rises at dawn." : "They won't sign for this plot as things stand."))
            + (now != null && DistrictPosts.Level(who) is > 0 and var size ? $" Runs {DistrictPosts.Of(who).Name}, {DistrictPosts.LevelText(size)}." : "")
            + $"   ·   {CityWorks.HomesFilled(Block)} of {b.Plots.Count} homes filled   ·   Purse: {Purse.Marks:N0} marks";
        if (DistrictPosts.Summary(b.District) is { Length: > 0 } work) _sub.Text += $"\nThe district at work: {work}.";
        foreach (var c in _list.GetChildren()) { _list.RemoveChild(c); c.QueueFree(); }
        Rows.Clear();
        if (now != null && CityWorks.Homed(Block, who) && DistrictPosts.Of(who) is { } post)
        {   // 12/30: their work on the street, and who runs it
            if (!DistrictPosts.Opened(who)) Row("post:" + who, $"Pay {DistrictPosts.Cost(b.District):N0} marks, once, to start {now.Name} on {post.Name}\n    {Does(post.Kind)}", DistrictPosts.WhyNotOpen(who) == "");
            else if (DistrictPosts.WhyNotSteward(who) == "") Row("steward:" + who, $"Let {now.Name} run the district's work for you");
            if (DistrictPosts.Steward(b.District) == who)
                foreach (string o in DistrictPosts.Orders) if (o != DistrictPosts.Order(b.District)) Row("order:" + o, $"{DistrictPosts.OrderText(o)}");
        }
        int due = CityWorks.PlotClear(Block, Plot) ? CityWorks.DeedDue(Block, Plot) : 0;
        if (due > 0) { _sub.Text += "\n" + b.Says["page_deed"].Replace("{cost}", due.ToString("N0")); Row("deed:" + Plot, $"Pay {due:N0} marks for the deed", Purse.CanPay(due)); }
        if (b.Rule == "petition") _sub.Text += "\n" + b.Says["page_petition"];
        if (CityWorks.Found(Block, b.People[0].Id) && b.People.Any(p => !CityWorks.Found(Block, p.Id) && !CityWorks.Here(Block, p.Id))) _sub.Text += "\n" + b.Says["page_word"];
        foreach (var p in b.People.Where(p => p.Id != who && CityWorks.WhyNotSettle(Block, Plot, p.Id) == ""))
            Row("settle:" + p.Id, now == null && CityWorks.PlotFor(Block, p.Id).Length == 0 ? $"Give this plot to {p.Name}, {p.Trade}" : now != null && CityWorks.PlotFor(Block, p.Id).Length == 0 ? $"Give this plot to {p.Name}, {p.Trade}. {now.Name} lodges with a neighbour" : now != null ? $"Swap {now.Name} and {p.Name}" : $"Move {p.Name} here");
        if (now != null && CityWorks.Homed(Block, who) && !CityWorks.Fitted(Block, who))
        {
            int days = CityWorks.FitDays(Block, who);
            Row("fit:" + who, days > 0 ? $"{now.Fit.Name[0].ToString().ToUpper()}{now.Fit.Name[1..]} for {now.Name}: {days} {(days == 1 ? "day" : "days")} to go"
                : $"Pay {now.Fit.Cost:N0} marks for {now.Fit.Name}, {now.Fit.Days} days\n    {now.Fit.Says}", CityWorks.WhyNotFit(Block, who) == "");
        }
        Row("leave", "Leave it as it is");
        _list.AddChild(new HSeparator());
        foreach (var p in b.People)
        {
            bool found = CityWorks.Found(Block, p.Id);
            var wish = CityWorks.WishOf(Block, p.Id);
            string home = CityWorks.PlotFor(Block, p.Id);
            var l = Ink(15, wish == CityWorks.Wish.Met ? "#3F5F2A" : found ? "#4A3A28" : "#7A6A56");
            l.Text = CityWorks.Here(Block, p.Id) ? $"{p.Name}, {p.Trade}. {b.Says["here"]}" : !found ? $"{p.Name}, {p.Trade}. Last seen {p.Seen}."
                : $"{p.Name}, {p.Trade}. {(home.Length == 0 ? CityWorks.Lodges(Block, p.Id) ? "Lodging with a neighbour." : b.Says["waiting"] : $"Has {b.PlotOf(home).Name}{(wish == CityWorks.Wish.Met ? ", and is glad of it" : "")}.")}\n    {p.WishSays}";
            _list.AddChild(l);
            _list.AddChild(new Control { CustomMinimumSize = new Vector2(0, 2) });
        }
        _say.Text = LastSay;
        Callable.From(() => { if (_list.GetChildCount() > 0 && _list.GetChild(0) is Button b0 && IsInstanceValid(b0) && IsOpen) b0.GrabFocus(); }).CallDeferred();
    }

    static string Does(string kind) => kind switch
    {
        "beat" => "Keeps the stalls' takings safe, and beaten packs away for longer. Grows by itself.",
        "supply" => "Every other post here grows faster and earns more, and shops ask less. Grows by itself.",
        _ => "Earns marks, which reach you by themselves. Grows by itself.",
    };

    /// <summary>Press a row by what it does. Tests call it.</summary>
    public bool Take(string key)
    {
        var x = key.Split(':');
        if (x[0] == "leave") { Close(); return true; }
        string why;
        if (x[0] == "order") { DistrictPosts.SetOrder(CityWorks.BlockOf(Block).District, x[1]); LastSay = "Done. It stays that way until you say otherwise."; Remiris.Audio.AudioHooks.Play("ui_confirm"); Fill(); return true; }
        if (x[0] is "post" or "steward")
        {
            bool did = x[0] == "post" ? DistrictPosts.OpenPost(x[1], out why) : DistrictPosts.NameSteward(x[1], out why);
            LastSay = !did ? why : x[0] == "post" ? $"{CityWorks.BlockOf(Block).Person(x[1]).Name}: {DistrictPosts.LineOf(x[1])}" : DistrictPosts.StewardLine(x[1]);
            if (did) Remiris.Audio.AudioHooks.Play("ui_confirm");
            Fill();
            return did;
        }
        if (x[0] == "deed")
        {
            bool paid = CityWorks.BuyDeed(Block, x[1], out why);
            LastSay = paid ? "Paid. The ground is the Row's again." : why;
            if (paid) Remiris.Audio.AudioHooks.Play("ui_confirm");
            Fill();
            return paid;
        }
        bool ok = x[0] == "settle" ? CityWorks.Settle(Block, Plot, x[1], out why) : CityWorks.FitOut(Block, x[1], out why);
        var p = CityWorks.BlockOf(Block).Person(x[1]);
        LastSay = !ok ? why : x[0] == "fit" ? $"Paid. The builders start at dawn."
            : CityWorks.PlotUp(Block, Plot) ? $"{p.Name} moves in." : $"The plot is {p.Name}'s. The house rises at dawn.";
        if (ok) Remiris.Audio.AudioHooks.Play("ui_confirm");
        Fill();
        return ok;
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        if (e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape } or InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.B }) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
