using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Systems;
using Inv = Remiris.Systems.Items;

namespace Remiris.UI;

/// <summary>[DRAFT - Claude] quests thread 12/04: the district merchant's counter. What is for sale today (with its
/// price after the district's lean, supply and standing), then what you carry that this merchant will buy. Same ledger
/// look as the work board, trader and smith pages. Opened from Pause > TRADE inside a district.</summary>
public partial class MerchantPage : CanvasLayer
{
    Button _leave;
    public bool IsOpen => _root != null && _root.Visible;
    public readonly List<(string Kind, string Id)> Rows = new();
    public string District { get; private set; } = "";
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
        _leave = MenuNav.PaperLeave(Close); col.AddChild(_leave);   // menus pass 2 (12/11): an empty page still has a highlight
        var hint = Ink(13, "#6A5236"); Keys.Bind(hint, () => $"{Keys.Nav}  choose    {Keys.Take}  buy or sell    {Keys.Back}  leave"); col.AddChild(hint);   // UI rework 12/10: the device in use only
    }

    static Label Ink(int size, string hex)
    {
        var l = new Label();
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", new Color(hex));
        return l;
    }

    public void Open(Remiris.Player.PlayerController p, string district = null)
    {
        _p = p;
        District = district ?? Merchants.Here?.Invoke() ?? "";
        LastSay = Merchants.Shut(District);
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
        var m = Merchants.Of(District);
        _head.Text = m == null ? "No one trades here" : m.Name;
        _purse.Text = $"Purse: {Purse.Marks:N0} marks";
        if (Wealth.VergeNote() is { Length: > 0 } vn) _purse.Text += "\n" + vn;   // 12/04 Verge: devalued marks shown at the counter
        if (m != null && Deeds.PriceNote(District) is { Length: > 0 } pn) _purse.Text += "\n" + pn;   // 12/30: what the street thinks of you moves its prices
        if (m != null && DistrictPosts.PriceNote(District) is { Length: > 0 } on) _purse.Text += "\n" + on;   // 12/30: supply rounds
        if (m != null && Remiris.Levels.SideStreets.StreetPriceNote(District) is { Length: > 0 } sn) _purse.Text += "\n" + sn;   // 12/31: how full the district is
        foreach (var c in _list.GetChildren()) { _list.RemoveChild(c); c.QueueFree(); }
        Rows.Clear();
        if (m != null && Merchants.Shut(District) == "")
        {
            var h = Ink(15, "#6A5236"); h.Text = "For sale"; _list.AddChild(h);
            foreach (var id in Merchants.StockNow(District, Bounties.Act))
            {
                var d = Inv.Get(id);
                string does = d.Does.Length > 0 ? "\n    " + d.Does : d.Guard > 0f ? $"\n    Takes {d.Guard:P0} off every blow" : "";
                Row($"{d.Name}  ·  {Merchants.PriceOf(District, id):N0} marks{(Inv.Count(id) > 0 ? $"  ·  you have {Inv.Count(id)}" : "")}{does}", "buy", id);
            }
            // 12/10 glint sinks: a Lead to a relic, for glints (glints are never money: only Leads)
            var leads = GlintSinks.LeadsForSale().ToList();
            if (leads.Count > 0)
            {
                var hl = Ink(15, "#6A5236"); hl.Text = $"Leads, for glints (you have {Collectibles.Glints})"; _list.AddChild(hl);
                foreach (var r in leads) Row($"Where {CollectorPage.KindName(r.Kind)} lies, in {(Collectibles.Regions.FirstOrDefault(g => g.Id == r.Region)?.Name ?? r.Region)}  ·  {GlintSinks.LeadPrice} glints", "lead", r.Id);
            }
            var mine = Inv.All().Where(x => Merchants.OfferFor(District, x.Id) > 0).ToList();
            if (mine.Count > 0)
            {
                var h2 = Ink(15, "#6A5236"); h2.Text = "They'll buy"; _list.AddChild(h2);
                foreach (var (id, n) in mine) Row($"{Inv.Get(id).Name} ×{n}  ·  {Merchants.OfferFor(District, id):N0} marks each", "sell", id);
            }
        }
        Callable.From(() => { if (FirstButton(_list) is { } b0) b0.GrabFocus(); else if (IsInstanceValid(_leave)) _leave.GrabFocus(); }).CallDeferred();
        _say.Text = LastSay;
    }

    void Row(string text, string kind, string id)
    {
        var b = new Button { Text = text, Alignment = HorizontalAlignment.Left, Flat = true, FocusMode = Control.FocusModeEnum.All, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        b.AddThemeFontSizeOverride("font_size", 16);
        b.AddThemeColorOverride("font_color", new Color("#3A2A1A"));
        b.AddThemeColorOverride("font_focus_color", new Color("#8A4A12"));
        b.AddThemeStyleboxOverride("focus", MenuNav.PaperFocus());   // menus pass 2: a highlight you can see
        b.AddThemeColorOverride("font_hover_color", new Color("#8A4A12"));
        b.Pressed += () => Act(kind, id);
        _list.AddChild(WithIcon(b, id, 40));
        Rows.Add((kind, id));
    }

    /// <summary>12/04 loot art: the item's icon (with its grade rim) left of the row, when the art is bound (<see cref="ItemArt"/>).</summary>
    public static Control WithIcon(Button b, string id, float size)
    {
        if (ItemArt.Make(id, size) is not { } icon) return b;
        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 10);
        icon.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(icon); row.AddChild(b);
        return row;
    }

    public static Button FirstButton(Node n)
    {
        foreach (var c in n.GetChildren())
        {
            if (c is Button b && IsInstanceValid(b)) return b;
            if (c is HBoxContainer && FirstButton(c) is { } inner) return inner;
        }
        return null;
    }

    /// <summary>Buy or sell one. Tests call it.</summary>
    public bool Act(string kind, string id)
    {
        bool ok;
        if (kind == "buy")
        {
            int price = Merchants.PriceOf(District, id);
            var why = Merchants.Buy(District, id, Bounties.Act); ok = why == "";
            LastSay = ok ? $"Bought: {Inv.Get(id)?.Name} for {price:N0} marks." : why;
        }
        else if (kind == "sell")
        {
            int got = Merchants.Sell(District, id); ok = got > 0;
            LastSay = ok ? $"Sold for {got:N0} marks." : "They won't take that.";
        }
        else if (kind == "lead")
        {
            var why = GlintSinks.BuyLead(id); ok = why == "";
            LastSay = ok ? $"\"{Collectibles.GetRelic(id)?.Where}\" It's in your book now." : why;
        }
        else return false;
        Remiris.Audio.SoundFeel.Shop(kind, ok);   // sound feel 12/16: coins for a buy, a softer drop for a sell, the refusal tone
        Fill();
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
