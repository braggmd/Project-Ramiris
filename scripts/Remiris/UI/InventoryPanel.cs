using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Core;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.UI;

/// <summary>
/// The pack screen, "belt plus list" (Oriid's card 12/11, replacing the shaped grid: "why squares").
///   LEFT   the pack: everything carried, sorted by kind (weapons, crystals, things to use, other) then name, with weight.
///   RIGHT  the belt: both hands and the crystal magazine, then 8 quick slots (the hotkeys 1-8 / the hotkey wheel).
///   FOOT   weight carried / most you can carry, and what the chosen thing is.
/// Only weight limits what you carry; the grid InventoryComponent keeps underneath is storage, never shown.
/// Controller first: D-pad or stick (tap = one step, hold = repeat) moves; the list's right edge leads to the belt and the
/// belt's edges lead back. Cross picks a thing up and puts it in a belt slot (a hand, the magazine, a quick slot); Cross
/// on the list while holding puts it back. Square uses: drink / eat, equip to its natural slot, or (on the belt) take it off.
/// Circle drops what you hold, then closes. Mouse: click = Cross, right-click = Square, hover + 1-9 sets a hotkey.
/// </summary>
public partial class InventoryPanel : Control
{
    public const int QuickSlots = 8;
    public const int RowHeight = 40;
    public InventoryComponent Inv { get; private set; }
    public bool IsOpen => Visible;
    public string WeightText => _weight?.Text ?? "";
    public string InfoText => _info?.Text ?? "";
    public string LastAction { get; private set; } = "";
    /// <summary>The thing under the mouse (list row or belt slot): 1-9 sets a hotkey to it.</summary>
    public ItemInstance HoveredItem { get; set; }

    /// <summary>The pack list in display order (kind, then name).</summary>
    public IReadOnlyList<ItemInstance> List => _list;
    readonly List<ItemInstance> _list = new();
    /// <summary>Cursor on the list (OnBelt false) or on a belt slot (OnBelt true).</summary>
    public int ListIndex { get; private set; }
    public bool OnBelt { get; private set; }
    public BeltSlot BeltFocus { get; private set; } = BeltSlot.LeftHand;
    /// <summary>v7.4 names kept for callers: "on an equip slot" is a belt hand or the magazine.</summary>
    public bool OnEquip => OnBelt && BeltFocus.Equip != null;
    public EquipSlot EquipFocus => BeltFocus.Equip ?? EquipSlot.LeftHand;
    public ItemInstance Held { get; private set; }
    public ItemInstance FocusedItem => Inv == null ? null : OnBelt ? ItemIn(BeltFocus) : (ListIndex >= 0 && ListIndex < _list.Count ? _list[ListIndex] : null);

    /// <summary>A belt slot: a hand, the magazine, or quick slot n (1-8).</summary>
    public readonly record struct BeltSlot(EquipSlot? Equip, int Quick)
    {
        public static readonly BeltSlot LeftHand = new(EquipSlot.LeftHand, 0), RightHand = new(EquipSlot.RightHand, 0), Magazine = new(EquipSlot.Magazine, 0);
        public static BeltSlot QuickSlot(int n) => new(null, n);
        public bool IsQuick => Equip == null && Quick > 0;
    }

    Label _weight, _info, _title;
    ProgressBar _weightBar;
    PanelContainer _box;
    VBoxContainer _listBox;
    ScrollContainer _scroll;
    readonly Dictionary<BeltSlot, Button> _beltButtons = new();
    readonly List<Button> _rowButtons = new();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        _box = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = new Color(PolarityVisuals.Basalt, 0.95f), BorderColor = PolarityVisuals.SealGold, ContentMarginLeft = 22, ContentMarginRight = 22, ContentMarginTop = 16, ContentMarginBottom = 16 };
        sb.SetBorderWidthAll(2); sb.SetCornerRadiusAll(8);
        _box.AddThemeStyleboxOverride("panel", sb);
        AddChild(_box);
        var outer = new VBoxContainer(); outer.AddThemeConstantOverride("separation", 10);
        _box.AddChild(outer);
        var h = new HBoxContainer(); h.AddThemeConstantOverride("separation", 28);
        outer.AddChild(h);

        var left = new VBoxContainer { CustomMinimumSize = new Vector2(470, 0) }; left.AddThemeConstantOverride("separation", 6); h.AddChild(left);
        _title = Title("PACK"); left.AddChild(_title);
        _scroll = new ScrollContainer { CustomMinimumSize = new Vector2(470, 430), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        left.AddChild(_scroll);
        _listBox = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _listBox.AddThemeConstantOverride("separation", 2);
        _scroll.AddChild(_listBox);

        var right = new VBoxContainer { CustomMinimumSize = new Vector2(420, 0) }; right.AddThemeConstantOverride("separation", 8); h.AddChild(right);
        right.AddChild(Title("BELT"));
        var hands = new HBoxContainer(); hands.AddThemeConstantOverride("separation", 10); right.AddChild(hands);
        hands.AddChild(Slot(BeltSlot.LeftHand, new Vector2(205, 86)));
        hands.AddChild(Slot(BeltSlot.RightHand, new Vector2(205, 86)));
        right.AddChild(Slot(BeltSlot.Magazine, new Vector2(420, 56)));
        right.AddChild(Small("Quick slots  (hotkeys 1-8, the hotkey wheel)"));
        for (int r = 0; r < 2; r++)
        {
            var q = new HBoxContainer(); q.AddThemeConstantOverride("separation", 8); right.AddChild(q);
            for (int c = 0; c < 4; c++) q.AddChild(Slot(BeltSlot.QuickSlot(r * 4 + c + 1), new Vector2(99, 74)));
        }
        _weight = new Label(); _weight.AddThemeFontSizeOverride("font_size", 18); right.AddChild(_weight);
        _weightBar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 10) };
        _weightBar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = PolarityVisuals.SealGold });
        right.AddChild(_weightBar);
        _info = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(420, 96) };
        _info.AddThemeFontSizeOverride("font_size", 16);
        right.AddChild(_info);

        var hint = new Label { HorizontalAlignment = HorizontalAlignment.Center };   // the device in use only (Keys)
        Keys.Bind(hint, () => Keys.Pad
            ? $"{Keys.Nav}  move    {Keys.Accept}  pick up / put    {Keys.West("")}  use / take off    {Keys.Back}  {(Held != null ? "drop back" : "close")}"
            : $"arrows  move    Enter / click  pick up / put    {Keys.Chip(InputActions.Use)} / right-click  use / take off    1-8  set a quick slot    Esc  close");
        hint.AddThemeFontSizeOverride("font_size", 16); hint.Modulate = new Color(1, 1, 1, 0.8f);
        outer.AddChild(hint);
    }

    static Label Title(string t)
    {
        var l = new Label { Text = t };
        l.AddThemeColorOverride("font_color", PolarityVisuals.SealGold);
        l.AddThemeFontSizeOverride("font_size", 20);
        return l;
    }
    static Label Small(string t) { var l = new Label { Text = t }; l.AddThemeFontSizeOverride("font_size", 14); l.Modulate = new Color(1, 1, 1, 0.65f); return l; }

    Button Slot(BeltSlot s, Vector2 size)
    {
        var b = new Button { CustomMinimumSize = size, FocusMode = FocusModeEnum.None, ClipText = true, Alignment = HorizontalAlignment.Center };
        b.AddThemeFontSizeOverride("font_size", 15);
        b.GuiInput += e => SlotMouse(s, e);
        b.MouseEntered += () => HoveredItem = ItemIn(s);
        _beltButtons[s] = b;
        return b;
    }

    void SlotMouse(BeltSlot s, InputEvent e)
    {
        if (e is not InputEventMouseButton { Pressed: true } mb) return;
        FocusBelt(s);
        if (mb.ButtonIndex == MouseButton.Left) GrabOrPlace();
        else if (mb.ButtonIndex == MouseButton.Right) UseFocused();
    }

    public void Setup(InventoryComponent inv)
    {
        Inv = inv;
        inv.Changed += Refresh;
        Refresh();
    }

    // ------------------------------------------------------------------ belt contents
    Player.PlayerController OwnerPlayer
    {
        get
        {
            for (Node n = this; n != null; n = n.GetParent())
                if (n is Player.PlayerController p) return p;
            return null;
        }
    }

    public ItemInstance ItemIn(BeltSlot s)
    {
        if (Inv == null) return null;
        if (s.Equip is EquipSlot e) return Inv.Equipped(e);
        var p = OwnerPlayer;
        if (p == null || s.Quick < 1 || s.Quick > p.Hotkeys.Length) return null;
        var hk = p.Hotkeys[s.Quick - 1];
        return hk.Kind == Player.PlayerController.HotkeyKind.Item && hk.Item != null && Inv.Contains(hk.Item) ? hk.Item : null;
    }

    string SlotText(BeltSlot s)
    {
        var p = OwnerPlayer;
        if (s.Equip is EquipSlot e)
        {
            string head = e == EquipSlot.LeftHand ? $"LEFT HAND  {Keys.Chip(InputActions.HandLeft)}" : e == EquipSlot.RightHand ? $"RIGHT HAND  {Keys.Chip(InputActions.HandRight)}" : "MAGAZINE";
            var it = Inv?.Equipped(e);
            string body = it != null ? it.Def.Name : e == EquipSlot.Magazine ? "no crystal" : "empty (powers)";
            return $"{head}\n{body}";
        }
        string label = "";
        if (p != null && s.Quick >= 1 && s.Quick <= p.Hotkeys.Length) label = p.Hotkeys[s.Quick - 1].Label;
        return $"{s.Quick}\n{(label.Length > 0 ? label : "-")}";   // a quick slot may hold a power (the hotkey wheel's default) or a thing
    }

    // ------------------------------------------------------------------ list
    static int KindOrder(ItemDefinition d) => d.Category switch { ItemCategory.Weapon => 0, ItemCategory.Magazine => 1, ItemCategory.Consumable => 2, _ => 3 };
    static string KindName(int k) => k switch { 0 => "WEAPONS", 1 => "CRYSTALS", 2 => "TO USE", _ => "OTHER" };

    int _builtVersion = -1;
    void RebuildList()
    {
        if (Inv.Version == _builtVersion && _rowButtons.Count == _list.Count) return;   // rows only change with the pack
        _builtVersion = Inv.Version;
        var keep = FocusedItem;
        _list.Clear();
        if (Inv != null) _list.AddRange(Inv.Items.Select(p => p.Item).OrderBy(i => KindOrder(i.Def)).ThenBy(i => i.Def.Name));
        foreach (var c in _listBox.GetChildren()) { _listBox.RemoveChild(c); c.QueueFree(); }
        _rowButtons.Clear();
        int lastKind = -1;
        for (int i = 0; i < _list.Count; i++)
        {
            var it = _list[i]; int k = KindOrder(it.Def);
            if (k != lastKind) { _listBox.AddChild(Small(KindName(k))); lastKind = k; }
            int idx = i;
            var b = new Button { CustomMinimumSize = new Vector2(450, RowHeight), FocusMode = FocusModeEnum.None, Alignment = HorizontalAlignment.Left, ClipText = true };
            b.Text = $"{it.Def.Name}{(it.Count > 1 ? $"  x{it.Count}" : "")}";
            b.AddThemeFontSizeOverride("font_size", 17);
            var w = new Label { Text = $"{it.Weight:0.0} kg", HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
            w.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide); w.OffsetLeft = -110; w.OffsetRight = -12; w.Modulate = new Color(1, 1, 1, 0.7f);
            b.AddChild(w);
            b.GuiInput += e =>
            {
                if (e is not InputEventMouseButton { Pressed: true } mb) return;
                FocusList(idx);
                if (mb.ButtonIndex == MouseButton.Left) GrabOrPlace(); else if (mb.ButtonIndex == MouseButton.Right) UseFocused();
            };
            b.MouseEntered += () => HoveredItem = it;
            b.MouseExited += () => { if (HoveredItem == it) HoveredItem = null; };
            _listBox.AddChild(b); _rowButtons.Add(b);
        }
        if (_list.Count == 0) _listBox.AddChild(Small("Nothing carried."));
        if (!OnBelt)
        {
            int at = keep != null ? _list.IndexOf(keep) : -1;
            ListIndex = at >= 0 ? at : Mathf.Clamp(ListIndex, 0, Mathf.Max(0, _list.Count - 1));
        }
    }

    // ------------------------------------------------------------------ open / close
    public void Open()
    {
        Visible = true; Held = null; OnBelt = false; ListIndex = 0;
        Refresh();
        if (_list.Count == 0) FocusBelt(BeltSlot.LeftHand);
        ShowInfo(FocusedItem);
        CallDeferred(MethodName.Center);
    }
    public void Close() { Visible = false; HoveredItem = null; Held = null; OnBelt = false; _repeat.Reset(); }
    public void Toggle() { if (Visible) Close(); else Open(); }

    System.Func<bool> _menuCheck;
    public override void _EnterTree() { _menuCheck ??= () => IsInstanceValid(this) && IsVisibleInTree(); if (!UiKit.MenuChecks.Contains(_menuCheck)) UiKit.MenuChecks.Add(_menuCheck); }
    public override void _ExitTree() => UiKit.MenuChecks.Remove(_menuCheck);

    void Center()
    {
        var vs = GetViewportRect().Size;
        _box.ResetSize();
        _box.Position = ((vs - _box.Size) / 2f).Floor();
    }

    // ------------------------------------------------------------------ input
    readonly MenuNav.Repeat _repeat = new();
    public override void _Process(double delta)
    {
        if (!Visible || Inv == null) { _repeat.Reset(); return; }
        var step = _repeat.Tick(MenuNav.PadDir(), (float)delta);
        if (step != Vector2I.Zero) MoveCursor(step.X, step.Y);
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible || Inv == null) return;
        if (e is InputEventMouseMotion mm) { HoveredItem = ItemAt(mm.Position); return; }   // hover + 1-9 sets a hotkey
        MenuNav.Feed(e);   // the autoload sees events last; feed the held direction here before eating the event
        bool dir = e.IsActionPressed("ui_left", true) || e.IsActionPressed("ui_right", true) || e.IsActionPressed("ui_up", true) || e.IsActionPressed("ui_down", true);
        if (dir && MenuNav.IsPadDirEvent(e)) { GetViewport().SetInputAsHandled(); return; }   // read in _Process with repeat
        if (e.IsEcho() && !dir) return;   // keyboard arrows repeat by echo
        if (PadMap.IsMenuBack(e) || e.IsActionPressed("ui_cancel"))
        {
            if (Held != null) { Held = null; LastAction = "Put back"; Refresh(); }
            else OwnerPlayer?.ToggleInventory();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e.IsActionPressed("ui_left", true)) { MoveCursor(-1, 0); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed("ui_right", true)) { MoveCursor(1, 0); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed("ui_up", true)) { MoveCursor(0, -1); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed("ui_down", true)) { MoveCursor(0, 1); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed("ui_accept") || PadMap.IsMenuConfirm(e)) { GrabOrPlace(); GetViewport().SetInputAsHandled(); return; }
        bool use = e.IsActionPressed(InputActions.Use) || (e is InputEventJoypadButton sq && sq.Pressed && sq.ButtonIndex == JoyButton.X);
        if (use) { UseFocused(); GetViewport().SetInputAsHandled(); return; }
    }

    // ------------------------------------------------------------------ cursor
    /// <summary>The belt as rows the cursor walks: [left hand, right hand] / [magazine] / [1 2 3 4] / [5 6 7 8].</summary>
    static readonly BeltSlot[][] BeltRows =
    {
        new[] { BeltSlot.LeftHand, BeltSlot.RightHand },
        new[] { BeltSlot.Magazine },
        Enumerable.Range(1, 4).Select(BeltSlot.QuickSlot).ToArray(),
        Enumerable.Range(5, 4).Select(BeltSlot.QuickSlot).ToArray(),
    };
    static (int row, int col) Where(BeltSlot s)
    {
        for (int r = 0; r < BeltRows.Length; r++) { int c = System.Array.IndexOf(BeltRows[r], s); if (c >= 0) return (r, c); }
        return (0, 0);
    }
    int _beltCol;   // remembered column so up / down through the one-wide magazine row comes back to the same side

    /// <summary>Menus overhaul 12/11: every edge goes somewhere. Right off the list lands on the belt row level with the
    /// cursor; right off a belt row's last slot wraps to the list; left off a belt row's first slot returns to the list.
    /// Up and down walk the list (wrapping) or the belt rows (wrapping).</summary>
    public void MoveCursor(int dx, int dy)
    {
        if (Inv == null || (dx == 0 && dy == 0)) return;
        if (!OnBelt)
        {
            if (dx != 0)
            {
                float frac = _list.Count <= 1 ? 0f : (float)ListIndex / (_list.Count - 1);
                int row = Mathf.Clamp(Mathf.RoundToInt(frac * (BeltRows.Length - 1)), 0, BeltRows.Length - 1);
                var r = BeltRows[row];
                FocusBelt(dx > 0 ? r[0] : r[^1]);
            }
            else if (_list.Count > 0) { ListIndex = Mathf.PosMod(ListIndex + dy, _list.Count); }
        }
        else
        {
            var (row, col) = Where(BeltFocus);
            if (dx != 0)
            {
                int c = col + dx;
                if (c < 0 || c >= BeltRows[row].Length) { OnBelt = false; ListIndex = Mathf.Clamp(Mathf.RoundToInt((float)row / (BeltRows.Length - 1) * Mathf.Max(0, _list.Count - 1)), 0, Mathf.Max(0, _list.Count - 1)); if (_list.Count == 0) OnBelt = true; }
                else { BeltFocus = BeltRows[row][c]; _beltCol = c; }
            }
            else
            {
                int r = Mathf.PosMod(row + dy, BeltRows.Length);
                int want = BeltRows[row].Length == 1 ? _beltCol : col;
                if (BeltRows[row].Length > 1) _beltCol = col;
                int c = Mathf.Clamp(BeltRows[row].Length == 1 || BeltRows[r].Length == 1 ? Mathf.Min(want, BeltRows[r].Length - 1) : want, 0, BeltRows[r].Length - 1);
                BeltFocus = BeltRows[r][c];
            }
        }
        Remiris.Audio.AudioHooks.Play("ui_move");
        ShowInfo(FocusedItem);
        Refresh();
    }

    /// <summary>Screen centre of an item's list row / of a belt slot (tests click these with the real mouse).</summary>
    public Vector2 RowCenterGlobal(ItemInstance i) { Refresh(); int at = _list.IndexOf(i); return at >= 0 && at < _rowButtons.Count ? _rowButtons[at].GetGlobalRect().GetCenter() : Vector2.Zero; }
    public Vector2 SlotCenterGlobal(BeltSlot s) => _beltButtons.TryGetValue(s, out var b) ? b.GetGlobalRect().GetCenter() : Vector2.Zero;

    /// <summary>The thing in the list row or belt slot under a screen point (mouse hover), or null.</summary>
    public ItemInstance ItemAt(Vector2 global)
    {
        for (int i = 0; i < _rowButtons.Count && i < _list.Count; i++)
            if (_rowButtons[i].IsVisibleInTree() && _rowButtons[i].GetGlobalRect().HasPoint(global) && _scroll.GetGlobalRect().HasPoint(global)) return _list[i];
        foreach (var (s, b) in _beltButtons) if (b.GetGlobalRect().HasPoint(global)) return ItemIn(s);
        return null;
    }

    public void FocusList(int i) { OnBelt = false; ListIndex = Mathf.Clamp(i, 0, Mathf.Max(0, _list.Count - 1)); ShowInfo(FocusedItem); Refresh(); }
    public void FocusItem(ItemInstance i) { Refresh(); int at = _list.IndexOf(i); if (at >= 0) FocusList(at); }
    public void FocusBelt(BeltSlot s) { OnBelt = true; BeltFocus = s; var (_, c) = Where(s); if (BeltRows[Where(s).row].Length > 1) _beltCol = c; ShowInfo(FocusedItem); Refresh(); }
    public void FocusEquip(EquipSlot slot) => FocusBelt(slot == EquipSlot.LeftHand ? BeltSlot.LeftHand : slot == EquipSlot.RightHand ? BeltSlot.RightHand : BeltSlot.Magazine);
    public void FocusQuick(int n) => FocusBelt(BeltSlot.QuickSlot(Mathf.Clamp(n, 1, QuickSlots)));

    // ------------------------------------------------------------------ actions
    /// <summary>Cross / Enter / click. Nothing held: pick up what is under the cursor. Holding: put it where the cursor is
    /// (a hand or the magazine equips it, a quick slot hotkeys it, the list puts it back).</summary>
    public void GrabOrPlace()
    {
        if (Inv == null) return;
        if (Held == null)
        {
            var item = FocusedItem;
            if (item == null) { LastAction = "Nothing to pick up"; return; }
            Held = item;
            LastAction = $"Holding {item.Def.Name}";
            Refresh();
            return;
        }
        var held = Held;
        bool ok;
        if (!OnBelt)
        {
            ok = true;
            if (Inv.Find(held) == null)
            {   // from a hand or the magazine back into the pack
                EquipSlot? from = Inv.LeftHand == held ? EquipSlot.LeftHand : Inv.RightHand == held ? EquipSlot.RightHand : Inv.EquippedMagazine == held ? EquipSlot.Magazine : null;
                ok = from != null && Inv.Unequip(from.Value);
            }
            NoteResult(ok, $"Put {held.Def.Name} in the pack");
        }
        else if (BeltFocus.Equip is EquipSlot e)
        {
            ok = Inv.EquipTo(held, e);
            NoteResult(ok, $"Equipped {held.Def.Name}");
        }
        else
        {
            var p = OwnerPlayer;
            ok = p != null;
            if (ok) p.AssignHotkey(BeltFocus.Quick, held);
            NoteResult(ok, $"Quick slot {BeltFocus.Quick} = {held.Def.Name}");
        }
        if (ok) Held = null;
        Refresh();
    }

    /// <summary>Square / E / right-click. On the list: use a consumable, or equip to its natural slot. On a hand or the
    /// magazine: take it off into the pack. On a quick slot: clear it.</summary>
    public void UseFocused()
    {
        if (Inv == null || Held != null) return;
        if (OnBelt)
        {
            if (BeltFocus.Equip is EquipSlot e)
            {
                var i = Inv.Equipped(e);
                NoteResult(Inv.Unequip(e), $"Took off {i?.Def.Name}");
            }
            else if (OwnerPlayer is { } p && BeltFocus.Quick >= 1 && BeltFocus.Quick <= p.Hotkeys.Length)
            {
                p.Hotkeys[BeltFocus.Quick - 1] = default;
                LastAction = $"Quick slot {BeltFocus.Quick} cleared";
            }
        }
        else if (FocusedItem != null) Activate(FocusedItem);
        Refresh();
    }

    /// <summary>Use a consumable, equip anything else.</summary>
    public bool Activate(ItemInstance i)
    {
        if (i == null) return false;
        bool ok = i.Def.Category == ItemCategory.Consumable ? Inv.Use(i) : Inv.Equip(i);
        LastAction = ok ? (i.Def.Category == ItemCategory.Consumable ? $"Used {i.Def.Name}" : $"Equipped {i.Def.Name}") : Inv.LastFail;
        return ok;
    }

    internal void NoteResult(bool ok, string what) => LastAction = ok ? what : Inv.LastFail;

    // ------------------------------------------------------------------ draw
    public void Refresh()
    {
        if (Inv == null || _weight == null) return;
        RebuildList();
        _weight.Text = $"Weight {Inv.TotalWeight:0.0} / {Inv.MaxWeight:0.0} kg";
        _weightBar.MaxValue = Inv.MaxWeight; _weightBar.Value = Inv.TotalWeight;
        _title.Text = Held != null ? $"PACK   holding: {Held.Def.Name}" : "PACK";
        for (int i = 0; i < _rowButtons.Count; i++) Dress(_rowButtons[i], !OnBelt && i == ListIndex, _list[i] == Held, TileColor(_list[i].Def));
        foreach (var (s, b) in _beltButtons)
        {
            b.Text = SlotText(s);
            var it = ItemIn(s);
            Dress(b, OnBelt && BeltFocus == s, it != null && it == Held, it != null ? TileColor(it.Def) : new Color(0.12f, 0.12f, 0.15f));
        }
        if (!OnBelt && ListIndex >= 0 && ListIndex < _rowButtons.Count) MenuNav.Follow(_rowButtons[ListIndex]);
        if (Visible) Callable.From(Center).CallDeferred();
    }

    static void Dress(Button b, bool focus, bool held, Color tint)
    {
        var sb = new StyleBoxFlat { BgColor = new Color(tint, held ? 0.55f : 0.32f) };
        sb.SetCornerRadiusAll(6); sb.SetContentMarginAll(8);
        if (focus) { sb.BorderColor = MenuNav.Edge; sb.SetBorderWidthAll(3); sb.ShadowColor = new Color(1f, 0.7f, 0.3f, 0.35f); sb.ShadowSize = 6; }
        else if (held) { sb.BorderColor = new Color(MenuNav.Edge, 0.6f); sb.SetBorderWidthAll(2); }
        foreach (var st in new[] { "normal", "hover", "pressed", "focus", "disabled" }) b.AddThemeStyleboxOverride(st, sb);
        b.AddThemeColorOverride("font_color", focus ? UiKit.Gold : UiKit.Ink);
        b.AddThemeColorOverride("font_hover_color", UiKit.Gold);
    }

    public void ShowInfo(ItemInstance i)
    {
        if (_info == null) return;
        if (i == null) { _info.Text = OnBelt && BeltFocus.IsQuick ? "An empty quick slot. Pick something up and put it here." : ""; return; }
        var d = i.Def;
        string s = $"{d.Name}\n{d.Category}  {d.Weight:0.0} kg" + (i.Count > 1 ? $"  x{i.Count}" : "");
        if (d.Category == ItemCategory.Weapon)
            s += $"\n{d.Class}" + (d.Faction != "" ? $" · {d.Faction}" : "") + (d.PolarityTag.HasValue ? $" · {d.PolarityTag}" : "") +
                 $"\nDamage {d.Damage:0}  swing x{d.SwingTimeMult:0.00}  reach x{d.ReachMult:0.00}";
        if (d.Category == ItemCategory.Magazine && d.Ramiris)
        {
            float cap = Remiris.Tuning.LiveTuning.Get(d.Id == ItemDatabase.RamirisChild ? "crystal.ramiris_child" : "crystal.ramiris_max", d.MagazineCapacity);
            s += d.Id == ItemDatabase.RamirisChild
                ? $"\nPROTOTYPE stand-in. Ramiri pool {cap:0}, for tuning a child's abilities later. Does not grant powers."
                : $"\nPROTOTYPE ceiling. Ramiri pool {cap:0}. Does not grant powers.";
        }
        else if (d.Category == ItemCategory.Magazine) s += $"\n{Elements.Label(d.MagazinePolarity)} crystal, {d.MagazineCapacity:0} charge";
        if (d.TwoHanded) s += "\nHeavy: poor one-handed, better dual wielded, best two-handed.";
        if (d.Category == ItemCategory.Consumable) s += d.Effect == ConsumableEffect.RestoreEnergy ? $"\nUse: +{d.EffectAmount:0} energy" : $"\nUse: +{d.EffectAmount:0} HP, +{d.EffectAmount2:0} stamina";
        if (!Remiris.Core.DevFlag.On) s = s.Replace(" (PROTOTYPE)", "").Replace("PROTOTYPE stand-in. ", "").Replace("PROTOTYPE ceiling. ", "");   // v10: tuning notes are for developers
        _info.Text = s;
    }

    public static Color TileColor(ItemDefinition d) => d.Category switch
    {
        ItemCategory.Weapon => PolarityVisuals.Slate.Lightened(0.08f),
        ItemCategory.Magazine => PolarityVisuals.Color(d.MagazinePolarity).Darkened(0.45f),
        _ => PolarityVisuals.LampAmber.Darkened(0.55f),
    };
}
