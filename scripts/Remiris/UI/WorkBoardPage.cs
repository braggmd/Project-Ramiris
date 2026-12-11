using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Systems;

namespace Remiris.UI;

/// <summary>[DRAFT - Claude] quests thread 12/04: the work board. Bounties first (finished ones to collect, then the ones
/// you carry, then the posted ones to take), then the board's other notices as plain paper (their givers hand them out).
/// The Guard post by the Ring lists every region's bounties; a waystone's board lists its own region's. Same ledger look
/// as the trader's and smith's pages. Opened from Pause > WORK BOARD when <see cref="Bounties.AtBoard"/>.</summary>
public partial class WorkBoardPage : CanvasLayer
{
    Button _leave;
    public bool IsOpen => _root != null && _root.Visible;
    public readonly List<(string Kind, string Id)> Rows = new();
    public string Region { get; private set; } = "city";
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
        var hint = Ink(13, "#6A5236"); Keys.Bind(hint, () => $"{Keys.Nav}  choose    {Keys.Take}  take or collect    {Keys.Back}  leave"); col.AddChild(hint);   // UI rework 12/10: the device in use only
    }

    static Label Ink(int size, string hex)
    {
        var l = new Label();
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", new Color(hex));
        return l;
    }

    public void Open(Remiris.Player.PlayerController p, string region = null)
    {
        _p = p;
        Region = region ?? Bounties.RegionHere();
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
        _head.Text = Region == "city" ? "The work board, Guard post by the Ring" : $"The work board, {WorldMap.RegionById(Region)?.Name ?? Region}";
        _purse.Text = $"Purse: {Purse.Marks:N0} marks   ·   carrying {Bounties.TakenCount} of {Bounties.MaxTaken} contracts";
        foreach (var c in _list.GetChildren()) { _list.RemoveChild(c); c.QueueFree(); }
        Rows.Clear();
        var posts = Bounties.BoardFor(Region);
        foreach (var b in posts)
        {
            string where = Region == "city" && b.Region != "city" ? $"  [{WorldMap.RegionById(b.Region)?.Name ?? b.Region}]" : "";
            string tag = b.State switch { "done" => "DONE, collect", "taken" => "taken", _ => b.Seeded ? "urgent" : "" };
            Row($"{b.Title}{where}  ·  {b.Pay:N0} marks{(tag.Length > 0 ? "  ·  " + tag : "")}\n    {b.Text}", b.State == "done" ? "collect" : b.State == "taken" ? "info" : "take", b.Id);
        }
        if (posts.Count == 0) { var none = Ink(17, "#3A2A1A"); none.Text = "No bounties pinned here today. New ones go up at dawn."; _list.AddChild(none); }
        // the board's other notices (story words; their givers hand them out)
        var notes = WorldContent.Board(Region).Select(WorldContent.Show).Where(n => n != null).ToList();
        if (notes.Count > 0)
        {
            var h = Ink(15, "#6A5236"); h.Text = "Other notices"; _list.AddChild(h);
            foreach (var n in notes) { var l = Ink(15, "#3A2A1A"); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.Text = $"{n.Title}: {n.Text}"; _list.AddChild(l); }
        }
        Callable.From(() => { if (MerchantPage.FirstButton(_list) is { } b0) b0.GrabFocus(); else if (IsInstanceValid(_leave)) _leave.GrabFocus(); }).CallDeferred();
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
        _list.AddChild(b);
        Rows.Add((kind, id));
    }

    /// <summary>Do a row: take a posted bounty or collect a finished one. Tests call it.</summary>
    public bool Act(string kind, string id)
    {
        bool ok;
        switch (kind)
        {
            case "take":
                var why = Bounties.Take(id); ok = why == "";
                LastSay = ok ? $"Taken. The fight is at {Bounties.SiteOf(id).name}." : why;
                break;
            case "collect":
                int got = Bounties.Collect(id); ok = got > 0;
                LastSay = ok ? $"Paid: {got:N0} marks." : "Nothing to collect.";
                if (ok) Remiris.Audio.AudioHooks.Play("ui_confirm");
                break;
            case "info":
                ok = false; LastSay = $"Still to do: go to {Bounties.SiteOf(id).name}."; break;
            default: return false;
        }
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
