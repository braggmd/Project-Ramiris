using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>[DRAFT - Claude] progression and loot thread 12/04: the trade-run page (Oriid 12/03: rich 20,000, the king
/// 100,000; the city's gold is worth less in the Verge). In the city it is a merchant's yard: buy cargo and the next cart.
/// In the Verge it is a trader: sell your cargo at Verge prices. Same ledger look as the smith's page. <see cref="SupplyOf"/>
/// gives the good's supply word where you stand (glut ... cut_off); short goods sell high in the Verge.</summary>
public partial class TraderPage : CanvasLayer
{
    public bool IsOpen => _root != null && _root.Visible;
    public readonly List<(string Kind, string Id)> Rows = new();
    public string LastSay { get; private set; } = "";
    public Func<string, string> SupplyOf = _ => "normal";
    Control _root;
    VBoxContainer _list;
    Label _head, _purse, _say;
    Remiris.Player.PlayerController _p;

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
        page.OffsetLeft = -460; page.OffsetRight = 460; page.OffsetTop = -290; page.OffsetBottom = 290;
        _root.AddChild(page);
        var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 10); page.AddChild(col);
        _head = Ink(26, "#3A2A1A"); col.AddChild(_head);
        _purse = Ink(16, "#6A5236"); col.AddChild(_purse);
        col.AddChild(new HSeparator());
        _list = new VBoxContainer(); _list.AddThemeConstantOverride("separation", 4); col.AddChild(_list);
        _say = Ink(16, "#7A3A1A"); _say.AutowrapMode = TextServer.AutowrapMode.WordSmart; col.AddChild(_say);
        var hint = Ink(13, "#6A5236"); Keys.Bind(hint, () => $"{Keys.Nav}  choose    {Keys.Take}  take    {Keys.Back}  leave"); col.AddChild(hint);   // UI rework 12/10: the device in use only
    }

    static Label Ink(int size, string hex)
    {
        var l = new Label();
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", new Color(hex));
        return l;
    }

    public bool Verge => Wealth.InVerge?.Invoke() == true;

    public void Open(Remiris.Player.PlayerController p, Func<string, string> supplyOf = null)
    {
        _p = p; if (supplyOf != null) SupplyOf = supplyOf;
        LastSay = "\"" + Greet() + "\"";
        Fill(); _say.Text = LastSay;
        _root.Visible = true;
        if (p != null) p.CutsceneLock = true;
    }

    public void Close()
    {
        _root.Visible = false;
        if (_p != null && IsInstanceValid(_p)) _p.CutsceneLock = false;
    }

    void Fill()
    {
        var cart = Wealth.CartNow;
        _head.Text = Verge ? "A Verge trader" : "A merchant's yard";
        _purse.Text = $"Purse: {Purse.Marks} marks   ·   {Cap(cart?.Id ?? "pack")}: {Wealth.LoadValue} of {cart?.Carries ?? 0} carried";
        foreach (var c in _list.GetChildren()) { _list.RemoveChild(c); c.QueueFree(); }
        Rows.Clear();
        if (Verge)
        {
            foreach (var c in Wealth.Cargo.Where(c => Wealth.Held(c.Id) > 0))
                Row($"Sell {Wealth.Held(c.Id)} {c.Name}  ·  {Wealth.VergePrice(c.Id, SupplyOf(c.Good))} each{Word(SupplyOf(c.Good))}", "sell", c.Id);
            if (Rows.Count == 0) { var none = Ink(17, "#3A2A1A"); none.Text = TradeLines.Why("nothing_wanted"); _list.AddChild(none); }
        }
        else
        {
            foreach (var c in Wealth.Cargo)
                Row($"Buy {c.Name}  ·  {Wealth.CityPrice(c.Id, SupplyOf(c.Good))} marks{(Wealth.Held(c.Id) > 0 ? $"  (carrying {Wealth.Held(c.Id)})" : "")}", "buy", c.Id);
            if (Wealth.NextCart is { } n) Row($"Trade up to a {n.Id}: carries {n.Carries}  ·  {n.Price} marks", "cart", n.Id);
        }
        Callable.From(() => { if (_list.GetChildCount() > 0 && _list.GetChild(0) is Button b0 && IsInstanceValid(b0)) b0.GrabFocus(); }).CallDeferred();
    }

    /// <summary>The story thread's greeting: a purse tier line once that flag is set, a "we're short" line in a short Verge
    /// settlement, else a random plain one.</summary>
    string Greet()
    {
        string side = Verge ? "verge" : "city";
        foreach (var tier in new[] { "kingly", "rich", "wealthy" })
            if (Remiris.Core.StoryFlags.Has("purse." + tier) && TradeLines.Has($"greet.{side}.purse.{tier}")) return TradeLines.Get($"greet.{side}.purse.{tier}");
        if (Verge && Wealth.Cargo.Any(c => SupplyOf(c.Good) is "short" or "scarce") && TradeLines.Has("greet.verge.short")) return TradeLines.Get("greet.verge.short");
        return TradeLines.Get("greet." + side, Verge ? "Let's see what you hauled out here." : "Loads for the Verge.");
    }

    static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
    static string Word(string supply) => supply is "normal" or "" or null ? "" : $"  ({TradeLines.Get("supply." + supply, supply)})";

    void Row(string text, string kind, string id)
    {
        var b = new Button { Text = text, Alignment = HorizontalAlignment.Left, Flat = true, FocusMode = Control.FocusModeEnum.All };
        b.AddThemeFontSizeOverride("font_size", 17);
        b.AddThemeColorOverride("font_color", new Color("#3A2A1A"));
        b.AddThemeColorOverride("font_focus_color", new Color("#8A4A12"));
        b.AddThemeStyleboxOverride("focus", MenuNav.PaperFocus());   // menus pass 2: a highlight you can see
        b.AddThemeColorOverride("font_hover_color", new Color("#8A4A12"));
        b.Pressed += () => Take(kind, id);
        _list.AddChild(b);
        Rows.Add((kind, id));
    }

    /// <summary>Do a row: buy one load, sell every load of a kind, or trade up the cart. Tests call it.</summary>
    public bool Take(string kind, string id)
    {
        var c = Wealth.CargoOf(id);
        bool ok; string why;
        switch (kind)
        {
            case "buy": ok = Wealth.BuyCargo(id, 1, SupplyOf(c?.Good ?? ""), out why); LastSay = ok ? "\"" + TradeLines.Get("buy." + id, $"One load of {c.Name.ToLowerInvariant()}, on your cart.") + "\"" : why; break;
            case "sell": int got = Wealth.SellCargo(id, Wealth.Held(id), SupplyOf(c?.Good ?? ""), out why); ok = got > 0; LastSay = ok ? "\"" + TradeLines.Get("sell." + id, "Done. {marks} marks.", got) + "\"" : why; break;
            case "cart": ok = Wealth.BuyCart(out why); LastSay = ok ? "\"" + TradeLines.Get("cart." + Wealth.CartNow.Id, $"Your {Wealth.CartNow.Id} is at the yard gate.") + "\"" : why; break;
            default: return false;
        }
        Fill(); _say.Text = LastSay;
        return ok;
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        bool back = e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }
                    || e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.B };
        if (back) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
