using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Systems;
using Inv = Remiris.Systems.Items;

namespace Remiris.UI;

/// <summary>[DRAFT - Claude] quests thread 12/04: the pack. Everything carried that isn't in the hands' grid (foe parts,
/// armour, trinkets, keepsakes, trade goods), each with its icon and grade rim once the art is bound (<see cref="ItemArt"/>).
/// Body armour is worn from here (press again to take it off) and shows on the body; a Keeper's weapon is taken into the
/// hands' kit. Same ledger look as the merchant page. Opened from Pause > PACK.</summary>
public partial class PackPage : CanvasLayer
{
    public bool IsOpen => _root != null && _root.Visible;
    public readonly List<(string Kind, string Id)> Rows = new();
    public string LastSay { get; private set; } = "";
    public int Seat => _p != null && IsInstanceValid(_p) ? _p.Seat : 0;
    Control _root;
    VBoxContainer _list;
    Label _head, _worn, _say;
    Remiris.Player.PlayerController _p;
    public event System.Action Back;

    static readonly (string Head, System.Func<Inv.Def, bool> Is)[] Groups =
    {
        ("Armour", d => d.Slot == "body"),
        ("Weapons", d => d.Kind == "weapon"),
        ("Trinkets and keepsakes", d => d.Slot == "trinket" || d.Kind == "vanity"),
        ("Foe parts and materials", d => d.Kind == "material"),
        ("Everything else", d => true),
    };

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
        _head = Ink(26, "#3A2A1A"); _head.Text = "Pack"; col.AddChild(_head);
        _worn = Ink(16, "#6A5236"); col.AddChild(_worn);
        col.AddChild(new HSeparator());
        var scroll = new ScrollContainer { FollowFocus = true, CustomMinimumSize = new Vector2(0, 430), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        col.AddChild(scroll);
        _list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; _list.AddThemeConstantOverride("separation", 4); scroll.AddChild(_list);
        _say = Ink(16, "#7A3A1A"); _say.AutowrapMode = TextServer.AutowrapMode.WordSmart; col.AddChild(_say);
        var hint = Ink(13, "#6A5236"); Keys.Bind(hint, () => $"{Keys.Nav}  choose    {Keys.Take}  wear or take in hand    {Keys.Back}  close"); col.AddChild(hint);   // UI rework 12/10: the device in use only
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
        string worn = Growth.WornOf(Seat);
        float kitKg = _p != null && IsInstanceValid(_p) && _p.Inventory != null ? _p.Inventory.TotalWeight : 0f;
        string kg = kitKg > 0.05f ? $"{Inv.CarriedWeight():0.#} kg in the pack, {kitKg:0.#} kg in hand and belt" : $"{Inv.CarriedWeight():0.#} kg carried";   // UI rework 12/10: both loads, as the Tab grid counts its own
        _worn.Text = worn.Length == 0 ? $"No armour on.  ·  {kg}"
            : $"Wearing {Inv.Get(worn)?.Name ?? worn}  ·  guard {Mathf.RoundToInt(Growth.GuardOf(Seat) * 100)}%  ·  {kg}";
        foreach (var c in _list.GetChildren()) { _list.RemoveChild(c); c.QueueFree(); }
        Rows.Clear();
        var all = Inv.All().Select(x => (x.Id, x.Count, Def: Inv.Get(x.Id))).Where(x => x.Def != null).ToList();
        var done = new HashSet<string>();
        foreach (var (head, isIt) in Groups)
        {
            var mine = all.Where(x => !done.Contains(x.Id) && isIt(x.Def)).OrderBy(x => x.Def.Name).ToList();
            if (mine.Count == 0) continue;
            var h = Ink(15, "#6A5236"); h.Text = head; _list.AddChild(h);
            foreach (var (id, n, d) in mine)
            {
                done.Add(id);
                string grade = ItemArt.GradeOf(id) is { } g && g != "plain" ? $"  ·  {char.ToUpper(g[0])}{g[1..]}" : "";
                string count = n > 1 ? $" ×{n}" : "";
                string does = d.Does.Length > 0 ? "\n    " + d.Does : d.Guard > 0f ? $"\n    Takes {d.Guard:P0} off every blow" : "";
                string kind = PackGear.IsBody(id) ? "wear" : PackGear.IsLootWeapon(id) ? "hand" : "look";
                string verb = kind == "wear" ? (worn == id ? "  ·  worn (press to take off)" : "  ·  wear") : kind == "hand" ? "  ·  take in hand" : "";
                Row($"{d.Name}{count}{grade}{verb}{does}", kind, id);
            }
        }
        // UI rework 12/10: the hands' kit (the Tab grid) shows here too, read only, so the pack never says it is empty while
        // the player carries a blade and three vials. Tab still arranges the kit; this page is the one list of everything.
        KitLines = KitList();
        if (KitLines.Count > 0)
        {
            var kh = Ink(15, "#6A5236"); kh.Text = "In your hands and belt  ·  " + Keys.Either("Tab", "the wheel") + " to arrange"; _list.AddChild(kh);
            foreach (var line in KitLines) { var l = Ink(16, "#3A2A1A"); l.Text = "    " + line; _list.AddChild(l); }
        }
        if (Rows.Count == 0 && KitLines.Count == 0) { var none = Ink(17, "#3A2A1A"); none.Text = "Nothing carried."; _list.AddChild(none); }
        Callable.From(() => { if (MerchantPage.FirstButton(_list) is { } b0) b0.GrabFocus(); }).CallDeferred();
        _say.Text = LastSay;
    }

    /// <summary>The hands' kit as text lines ("Street Cleaver  ·  left hand", "Echo Vial ×3"): hands first, then the grid.</summary>
    public List<string> KitLines { get; private set; } = new();
    List<string> KitList()
    {
        var lines = new List<string>();
        var inv = _p != null && IsInstanceValid(_p) ? _p.Inventory : null;
        if (inv == null) return lines;
        var seen = new HashSet<Remiris.Items.ItemInstance>();
        void Add(Remiris.Items.ItemInstance it, string where)
        {
            if (it == null || !seen.Add(it)) return;
            lines.Add($"{it.Def.Name}{(it.Count > 1 ? $" ×{it.Count}" : "")}{(where.Length > 0 ? "  ·  " + where : "")}");
        }
        Add(inv.LeftHand, inv.TwoHandedEquipped ? "both hands" : "left hand");
        Add(inv.RightHand, "right hand");
        Add(inv.EquippedMagazine, "magazine");
        foreach (var pl in inv.Items) Add(pl.Item, "");
        return lines;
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
        _list.AddChild(MerchantPage.WithIcon(b, id, 40));
        Rows.Add((kind, id));
    }

    /// <summary>Wear (or take off) an armour, or take a weapon in hand. Tests call it.</summary>
    public bool Act(string kind, string id)
    {
        string why;
        if (kind == "wear")
        {
            bool off = Growth.WornOf(Seat) == id;
            why = PackGear.Wear(id, Seat);
            if (why == "" && _p != null && IsInstanceValid(_p)) Growth.Apply(_p);
            LastSay = why != "" ? why : off ? $"Took off the {Inv.Get(id)?.Name}." : $"Wearing the {Inv.Get(id)?.Name}.";
        }
        else if (kind == "hand")
        {
            why = PackGear.TakeInHand(_p?.Inventory, id);
            LastSay = why != "" ? why : $"{Inv.Get(id)?.Name}: in your hands' kit (Tab).";
        }
        else return false;
        if (why == "") Remiris.Audio.AudioHooks.Play("ui_confirm");
        Fill();
        return why == "";
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        bool back = e is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape }
                    || e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.B };
        if (back) { Close(); GetViewport().SetInputAsHandled(); }
    }
}
