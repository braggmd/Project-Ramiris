using Godot;
using Remiris.Core;
using Remiris.Inventory;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.UI;

/// <summary>
/// Tab inventory panel (ALPHA_SPRINT W2D1-01..05; GODOT_TRANSFER: "UI is a Control grid with Godot drag-and-drop
/// (_GetDragData / _DropData)"). 8×6 grid view over InventoryComponent, Weapon + Magazine equip slots, weight / max
/// weight label, right-click a consumable to use it (right-click a weapon/crystal to equip, an equip slot to stow).
/// Layout, colors and tile labels are PROTOTYPE (no UI art yet).
/// </summary>
public partial class InventoryPanel : Control
{
    public const int Cell = 54;
    public InventoryComponent Inv { get; private set; }
    public InventoryGridView Grid { get; private set; }
    public EquipSlotView LeftHandSlot { get; private set; }
    public EquipSlotView RightHandSlot { get; private set; }
    /// <summary>v4 name kept for callers: the weapon goes in the left hand by default.</summary>
    public EquipSlotView WeaponSlot => LeftHandSlot;
    public EquipSlotView MagazineSlot { get; private set; }
    public bool IsOpen => Visible;
    public string WeightText => _weight?.Text ?? "";
    public string InfoText => _info?.Text ?? "";
    public string LastAction { get; private set; } = "";
    /// <summary>v5.7: the item under the mouse (grid or a slot) - pressing 1-9 now sets a hotkey to it.</summary>
    public ItemInstance HoveredItem { get; set; }
    /// <summary>Cell offset between the grabbed cell and the item's top-left (set when a grid drag starts).</summary>
    internal Vector2I DragOffset;

    Label _weight, _info;
    ProgressBar _weightBar;
    PanelContainer _box;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        _box = new PanelContainer();
        var sb = new StyleBoxFlat { BgColor = new Color(PolarityVisuals.Basalt, 0.94f), BorderColor = PolarityVisuals.SealGold, ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 12, ContentMarginBottom = 12 };
        sb.SetBorderWidthAll(2); sb.SetCornerRadiusAll(6);
        _box.AddThemeStyleboxOverride("panel", sb);
        AddChild(_box);
        var h = new HBoxContainer(); h.AddThemeConstantOverride("separation", 22);
        _box.AddChild(h);
        var left = new VBoxContainer(); h.AddChild(left);
        left.AddChild(Title("INVENTORY  (Tab)"));
        Grid = new InventoryGridView { Panel = this };
        left.AddChild(Grid);
        var hint = new Label();   // UI rework 12/10: the device in use only
        Keys.Bind(hint, () => Keys.Pad
            ? $"D-pad  move    {Keys.Chip("ui_accept")}  grab    {Keys.West("")}  use    {Keys.Chip(Remiris.Core.InputActions.Stealth)}  rotate    {Keys.Back}  cancel"
            : "drag  move    right-click  use    Esc  close");
        hint.AddThemeFontSizeOverride("font_size", 12); hint.Modulate = new Color(1, 1, 1, 0.7f);
        left.AddChild(hint);

        var right = new VBoxContainer { CustomMinimumSize = new Vector2(250, 0) }; right.AddThemeConstantOverride("separation", 6);
        h.AddChild(right);
        right.AddChild(Title("EQUIPPED"));
        var hands = new HBoxContainer(); hands.AddThemeConstantOverride("separation", 8);
        { var hl = new Label(); Keys.Bind(hl, () => $"Left hand ({Keys.Chip(Remiris.Core.InputActions.HandLeft)})      Right hand ({Keys.Chip(Remiris.Core.InputActions.HandRight)})"); right.AddChild(hl); }
        LeftHandSlot = new EquipSlotView { Panel = this, Slot = EquipSlot.LeftHand, CustomMinimumSize = new Vector2(Cell * 2.4f, Cell * 2) };
        RightHandSlot = new EquipSlotView { Panel = this, Slot = EquipSlot.RightHand, CustomMinimumSize = new Vector2(Cell * 2.4f, Cell * 2) };
        hands.AddChild(LeftHandSlot); hands.AddChild(RightHandSlot);
        right.AddChild(hands);
        right.AddChild(new Label { Text = "Magazine (crystal)" });
        MagazineSlot = new EquipSlotView { Panel = this, Slot = EquipSlot.Magazine, CustomMinimumSize = new Vector2(Cell * 4, Cell) };
        right.AddChild(MagazineSlot);
        right.AddChild(new Control { CustomMinimumSize = new Vector2(0, 8) });
        _weight = new Label(); right.AddChild(_weight);
        _weightBar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 10) };
        var fill = new StyleBoxFlat { BgColor = PolarityVisuals.SealGold }; _weightBar.AddThemeStyleboxOverride("fill", fill);
        right.AddChild(_weightBar);
        _info = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(250, 120) };
        _info.AddThemeFontSizeOverride("font_size", 13);
        right.AddChild(_info);
    }

    static Label Title(string t)
    {
        var l = new Label { Text = t };
        l.AddThemeColorOverride("font_color", PolarityVisuals.SealGold);
        l.AddThemeFontSizeOverride("font_size", 16);
        return l;
    }

    public void Setup(InventoryComponent inv)
    {
        Inv = inv;
        inv.Changed += Refresh;
        Refresh();
    }

    public bool OnEquip { get; private set; }
    public EquipSlot EquipFocus { get; private set; } = EquipSlot.LeftHand;
    public Vector2I Cursor { get; private set; }
    public ItemInstance Held { get; private set; }
    public ItemInstance FocusedItem => Inv == null ? null : OnEquip ? Inv.Equipped(EquipFocus) : Inv.At(Cursor)?.Item;

    public void FocusCell(Vector2I cell)
    {
        OnEquip = false;
        Cursor = cell;
        ShowInfo(FocusedItem);
        Refresh();
    }

    public void FocusEquip(EquipSlot slot)
    {
        OnEquip = true;
        EquipFocus = slot;
        ShowInfo(FocusedItem);
        Refresh();
    }

    System.Func<bool> _menuCheck;
    public override void _EnterTree() { _menuCheck ??= () => IsInstanceValid(this) && IsVisibleInTree(); if (!UiKit.MenuChecks.Contains(_menuCheck)) UiKit.MenuChecks.Add(_menuCheck); }
    public override void _ExitTree() => UiKit.MenuChecks.Remove(_menuCheck);

    public void Open()
    {
        Visible = true; Refresh();
        Held = null; OnEquip = false;
        Cursor = Inv != null && Inv.Items.Count > 0 ? Inv.Items[0].Pos : Vector2I.Zero;
        ShowInfo(FocusedItem);
        CallDeferred(MethodName.Center);
    }
    public void Close() { Visible = false; Grid.Hover = null; Held = null; OnEquip = false; }

    /// <summary>The panel sits under the HUD root, not directly under the player. Walk up until the player is found.
    /// A missed cast used to mark Circle / B / Esc handled and then do nothing.</summary>
    Player.PlayerController OwnerPlayer
    {
        get
        {
            for (Node n = this; n != null; n = n.GetParent())
                if (n is Player.PlayerController p) return p;
            return null;
        }
    }

    readonly MenuNav.Repeat _repeat = new();
    public override void _Process(double delta)
    {
        if (!Visible || Inv == null) { _repeat.Reset(); return; }
        // menus overhaul 12/11: D-pad and stick share one path, one step on a tap and a steady repeat on a hold (the stick used to
        // fire twice, once as ui_* and once here, and only pad 0 was read)
        var step = _repeat.Tick(MenuNav.PadDir(), (float)delta);
        if (step != Vector2I.Zero) MoveCursor(step.X, step.Y);
    }

    public override void _Input(InputEvent e)
    {
        if (!Visible || Inv == null) return;
        MenuNav.Feed(e);   // the autoload sees events last; feed the held direction here before eating the event
        bool dir = e.IsActionPressed("ui_left", true) || e.IsActionPressed("ui_right", true) || e.IsActionPressed("ui_up", true) || e.IsActionPressed("ui_down", true);
        if (dir && MenuNav.IsPadDirEvent(e)) { GetViewport().SetInputAsHandled(); return; }   // read in _Process with repeat
        if (e.IsEcho() && !dir) return;   // keyboard arrows repeat by echo
        if (PadMap.IsMenuBack(e) || e.IsActionPressed("ui_cancel"))
        {
            if (Held != null) { Held = null; LastAction = "Grab cancelled"; Refresh(); }
            else OwnerPlayer?.ToggleInventory();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e.IsActionPressed("ui_left", true)) { MoveCursor(-1, 0); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed("ui_right", true)) { MoveCursor(1, 0); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed("ui_up", true)) { MoveCursor(0, -1); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed("ui_down", true)) { MoveCursor(0, 1); GetViewport().SetInputAsHandled(); return; }
        if (e.IsActionPressed("ui_accept") || PadMap.IsMenuConfirm(e))
        {
            GrabOrPlace();
            GetViewport().SetInputAsHandled();
            return;
        }
        bool use = e.IsActionPressed(InputActions.Use) || (e is InputEventJoypadButton sq && sq.Pressed && sq.ButtonIndex == JoyButton.X);
        if (use) { UseFocused(); GetViewport().SetInputAsHandled(); return; }
        bool rotate = e.IsActionPressed(InputActions.Stealth) || (e is InputEventJoypadButton r1 && r1.Pressed && r1.ButtonIndex == JoyButton.RightShoulder)
                      || (e is InputEventKey key && key.Pressed && key.Keycode == Key.R);
        if (rotate) { RotateFocused(); GetViewport().SetInputAsHandled(); return; }
    }

    /// <summary>Menus overhaul 12/11 (Oriid: "navigation between grid, left hand, right hand, magazine must work both ways ...
    /// right from the right hand"). The pane reads as it is drawn: grid | [left hand][right hand] over [magazine].
    /// Every edge goes somewhere: right off the grid lands on the left hand (or the magazine from the lower rows), right from the
    /// left hand to the right hand, right from the right hand wraps round to the grid's first column; left mirrors it.
    /// Down from a hand reaches the magazine; up from the magazine returns to the hand you came from.</summary>
    public void MoveCursor(int dx, int dy)
    {
        if (Inv == null || (dx == 0 && dy == 0)) return;
        int lowRow = Mathf.Max(1, Inv.Rows / 2);
        if (OnEquip)
        {
            switch (EquipFocus)
            {
                case EquipSlot.LeftHand:
                    if (dx < 0) ToGrid(Inv.Cols - 1, 0);
                    else if (dx > 0) EquipFocus = EquipSlot.RightHand;
                    else if (dy > 0) { _handAbove = EquipSlot.LeftHand; EquipFocus = EquipSlot.Magazine; }
                    break;
                case EquipSlot.RightHand:
                    if (dx < 0) EquipFocus = EquipSlot.LeftHand;
                    else if (dx > 0) ToGrid(0, 0);
                    else if (dy > 0) { _handAbove = EquipSlot.RightHand; EquipFocus = EquipSlot.Magazine; }
                    break;
                default:   // magazine
                    if (dy < 0) EquipFocus = _handAbove;
                    else if (dx < 0) ToGrid(Inv.Cols - 1, lowRow);
                    else if (dx > 0) ToGrid(0, lowRow);
                    break;
            }
        }
        else
        {
            int y = Mathf.Clamp(Cursor.Y + dy, 0, Inv.Rows - 1);
            int x = Cursor.X + dx;
            bool low = Cursor.Y >= lowRow;
            if (x >= Inv.Cols) { OnEquip = true; EquipFocus = low ? EquipSlot.Magazine : EquipSlot.LeftHand; _handAbove = EquipSlot.LeftHand; }
            else if (x < 0) { OnEquip = true; EquipFocus = low ? EquipSlot.Magazine : EquipSlot.RightHand; _handAbove = EquipSlot.RightHand; }
            else Cursor = new Vector2I(x, y);
        }
        Remiris.Audio.AudioHooks.Play("ui_move");
        ShowInfo(FocusedItem);
        Refresh();
    }
    EquipSlot _handAbove = EquipSlot.LeftHand;
    void ToGrid(int x, int y) { OnEquip = false; Cursor = new Vector2I(Mathf.Clamp(x, 0, Inv.Cols - 1), Mathf.Clamp(y, 0, Inv.Rows - 1)); }

    static int IndexOf(EquipSlot s) => s == EquipSlot.RightHand ? 1 : s == EquipSlot.Magazine ? 2 : 0;
    static EquipSlot SlotAt(int i) => i == 1 ? EquipSlot.RightHand : i == 2 ? EquipSlot.Magazine : EquipSlot.LeftHand;

    public void GrabOrPlace()
    {
        if (Inv == null) return;
        if (Held == null)
        {
            var item = FocusedItem;
            if (item == null) { LastAction = "Nothing to grab"; return; }
            Held = item;
            LastAction = $"Holding {item.Def.Name}";
            Refresh();
            return;
        }
        bool ok = OnEquip ? Inv.EquipTo(Held, EquipFocus) : Inv.TryMove(Held, Cursor);
        NoteResult(ok, OnEquip ? $"Equipped {Held.Def.Name}" : $"Placed {Held.Def.Name}");
        if (ok) Held = null;
        Refresh();
    }

    public void UseFocused()
    {
        if (Inv == null || Held != null) return;
        if (OnEquip)
        {
            var i = Inv.Equipped(EquipFocus);
            NoteResult(Inv.Unequip(EquipFocus), $"Stowed {i?.Def.Name}");
        }
        else if (FocusedItem != null) Activate(FocusedItem);
        Refresh();
    }

    public void RotateFocused()
    {
        var item = Held ?? FocusedItem;
        if (item == null) return;
        NoteResult(Inv.Rotate(item), $"Rotated {item.Def.Name}");
        Refresh();
    }
    public void Toggle() { if (Visible) Close(); else Open(); }

    void Center()
    {
        var vs = GetViewportRect().Size;
        _box.ResetSize();
        _box.Position = ((vs - _box.Size) / 2f).Floor();
    }

    public void Refresh()
    {
        if (Inv == null || _weight == null) return;
        _weight.Text = $"Weight {Inv.TotalWeight:0.0} / {Inv.MaxWeight:0.0} kg";
        _weightBar.MaxValue = Inv.MaxWeight; _weightBar.Value = Inv.TotalWeight;
        if (LeftHandSlot != null) LeftHandSlot.PadFocus = OnEquip && EquipFocus == EquipSlot.LeftHand;
        if (RightHandSlot != null) RightHandSlot.PadFocus = OnEquip && EquipFocus == EquipSlot.RightHand;
        if (MagazineSlot != null) MagazineSlot.PadFocus = OnEquip && EquipFocus == EquipSlot.Magazine;
        Grid.QueueRedraw(); LeftHandSlot.QueueRedraw(); RightHandSlot.QueueRedraw(); MagazineSlot.QueueRedraw();
        if (Visible) Callable.From(Center).CallDeferred();
    }

    public void ShowInfo(ItemInstance i)
    {
        if (i == null) { _info.Text = ""; return; }
        var d = i.Def;
        string s = $"{d.Name}\n{d.Category}  {d.Size.X}x{d.Size.Y}  {d.Weight:0.0} kg" + (i.Count > 1 ? $"  x{i.Count}" : "");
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
        if (d.TwoHanded) s += "\nHeavy: poor one-handed, better dual wielded, best two-handed (hold B / Q + trigger).";
        if (d.Category == ItemCategory.Consumable) s += d.Effect == ConsumableEffect.RestoreEnergy ? $"\nUse: +{d.EffectAmount:0} energy" : $"\nUse: +{d.EffectAmount:0} HP, +{d.EffectAmount2:0} stamina";
        if (!Remiris.Core.DevFlag.On) s = s.Replace(" (PROTOTYPE)", "").Replace("PROTOTYPE stand-in. ", "").Replace("PROTOTYPE ceiling. ", "");   // v10: tuning notes are for developers
        _info.Text = s;
    }

    /// <summary>Right-click action on a grid item: use a consumable, equip a weapon / crystal.</summary>
    public bool Activate(ItemInstance i)
    {
        if (i == null) return false;
        bool ok = i.Def.Category == ItemCategory.Consumable ? Inv.Use(i) : Inv.Equip(i);
        LastAction = ok ? (i.Def.Category == ItemCategory.Consumable ? $"Used {i.Def.Name}" : $"Equipped {i.Def.Name}") : Inv.LastFail;
        return ok;
    }

    internal void NoteResult(bool ok, string what) => LastAction = ok ? what : Inv.LastFail;

    public static Color TileColor(ItemDefinition d) => d.Category switch
    {
        ItemCategory.Weapon => PolarityVisuals.Slate.Lightened(0.08f),
        ItemCategory.Magazine => PolarityVisuals.Color(d.MagazinePolarity).Darkened(0.45f),
        _ => PolarityVisuals.LampAmber.Darkened(0.55f),
    };

    internal static void DrawTile(CanvasItem ci, Rect2 r, ItemInstance i, float alpha = 1f)
    {
        var d = i.Def;
        var c = TileColor(d);
        ci.DrawRect(r.Grow(-3), new Color(c, 0.95f * alpha));
        ci.DrawRect(r.Grow(-3), new Color(d.Category == ItemCategory.Magazine ? PolarityVisuals.Color(d.MagazinePolarity) : PolarityVisuals.SealGold, 0.8f * alpha), false, 1.5f);
        var f = ThemeDB.FallbackFont;
        ci.DrawString(f, r.Position + new Vector2(7, 18), d.Short, HorizontalAlignment.Left, r.Size.X - 10, 13, new Color(1, 1, 1, alpha));
        if (i.Count > 1) ci.DrawString(f, r.End - new Vector2(26, 8), $"x{i.Count}", HorizontalAlignment.Right, 22, 13, new Color(1, 1, 1, alpha));
        if (d.Category == ItemCategory.Weapon)
            ci.DrawString(f, r.Position + new Vector2(7, 34), d.Class.ToString(), HorizontalAlignment.Left, r.Size.X - 10, 11, new Color(1, 1, 1, 0.65f * alpha));
    }

    internal Control MakePreview(ItemInstance i)
    {
        var p = new TilePreview { Item = i, Size = (Vector2)i.Footprint * Cell };
        return p;
    }
}

/// <summary>Drag preview: the item tile, half transparent.</summary>
public partial class TilePreview : Control
{
    public ItemInstance Item;
    public override void _Draw() { if (Item != null) InventoryPanel.DrawTile(this, new Rect2(Vector2.Zero, Size), Item, 0.75f); }
}

/// <summary>The 8×6 grid, drawn directly; Godot drag-and-drop callbacks move items between cells.</summary>
public partial class InventoryGridView : Control
{
    public InventoryPanel Panel;
    /// <summary>Drop preview: (top-left cell, size, fits).</summary>
    public (Vector2I pos, Vector2I size, bool ok)? Hover;
    InventoryComponent Inv => Panel.Inv;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(Panel.Inv?.Cols ?? 8, Panel.Inv?.Rows ?? 6) * InventoryPanel.Cell;
        MouseFilter = MouseFilterEnum.Stop;
    }

    public Vector2I CellAt(Vector2 local) => new((int)Mathf.Floor(local.X / InventoryPanel.Cell), (int)Mathf.Floor(local.Y / InventoryPanel.Cell));
    public Vector2 CellCenterGlobal(Vector2I cell) => GlobalPosition + ((Vector2)cell + new Vector2(0.5f, 0.5f)) * InventoryPanel.Cell;

    public override void _Draw()
    {
        if (Inv == null) return;
        int c = InventoryPanel.Cell;
        for (int y = 0; y < Inv.Rows; y++)
            for (int x = 0; x < Inv.Cols; x++)
            {
                var r = new Rect2(x * c, y * c, c, c);
                DrawRect(r.Grow(-1), new Color(PolarityVisuals.Slate, 0.35f));
                DrawRect(r.Grow(-1), new Color(1, 1, 1, 0.08f), false, 1f);
            }
        foreach (var p in Inv.Items)
            InventoryPanel.DrawTile(this, new Rect2((Vector2)p.Pos * c, (Vector2)p.Item.Footprint * c), p.Item);
        if (Panel != null && !Panel.OnEquip)
        {
            var cursor = new Rect2((Vector2)Panel.Cursor * c, new Vector2(c, c));
            DrawRect(cursor.Grow(-2), new Color(PolarityVisuals.SealGold, 0.95f), false, 3f);
            if (Panel.Held != null)
            {
                bool ok = Inv.CanPlace(Panel.Held, Panel.Cursor, Panel.Held);
                var ghost = new Rect2((Vector2)Panel.Cursor * c, (Vector2)Panel.Held.Footprint * c);
                DrawRect(ghost, ok ? new Color(0.4f, 0.9f, 0.5f, 0.35f) : new Color(0.92f, 0.24f, 0.2f, 0.35f));
            }
        }
        if (Hover is { } hv)
        {
            var col = hv.ok ? new Color(0.4f, 0.9f, 0.5f, 0.35f) : new Color(0.92f, 0.24f, 0.2f, 0.35f);
            DrawRect(new Rect2((Vector2)hv.pos * c, (Vector2)hv.size * c), col);
        }
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        var cell = CellAt(atPosition);
        var p = Inv?.At(cell);
        if (p == null) return default;
        Panel.DragOffset = cell - p.Pos;
        var prev = Panel.MakePreview(p.Item);
        prev.Position = -((Vector2)Panel.DragOffset + new Vector2(0.5f, 0.5f)) * InventoryPanel.Cell;
        var holder = new Control(); holder.AddChild(prev);
        SetDragPreview(holder);
        return p.Item;
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        if (data.AsGodotObject() is not ItemInstance item || Inv == null) return false;
        bool fromGrid = Inv.Find(item) != null;
        var pos = CellAt(atPosition) - (fromGrid ? Panel.DragOffset : Vector2I.Zero);
        bool ok = Inv.CanPlace(item, pos, item);
        Hover = (pos, item.Footprint, ok);
        QueueRedraw();
        return ok;
    }

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (data.AsGodotObject() is not ItemInstance item) return;
        bool fromGrid = Inv.Find(item) != null;
        var pos = CellAt(atPosition) - (fromGrid ? Panel.DragOffset : Vector2I.Zero);
        Panel.NoteResult(Inv.TryMove(item, pos), fromGrid ? $"Moved {item.Def.Name}" : $"Stowed {item.Def.Name}");
        Hover = null;
        Panel.DragOffset = Vector2I.Zero;
        QueueRedraw();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd || what == NotificationMouseExit) { Hover = null; QueueRedraw(); }
        if (what == NotificationMouseExit && Panel != null) Panel.HoveredItem = null;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (Inv == null) return;
        if (e is InputEventMouseMotion mm) { var it = Inv.At(CellAt(mm.Position))?.Item; Panel.ShowInfo(it); Panel.HoveredItem = it; }
        if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Right)
        {
            Panel.Activate(Inv.At(CellAt(mb.Position))?.Item);
            AcceptEvent();
        }
    }
}

/// <summary>Weapon / Magazine equip slot. Dropping a matching item calls InventoryComponent.Equip (W2D1-02).</summary>
public partial class EquipSlotView : Control
{
    public InventoryPanel Panel;
    public EquipSlot Slot;
    public bool HoverOk { get; private set; }
    public bool PadFocus { get; set; }
    bool _hover;
    InventoryComponent Inv => Panel.Inv;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Stop;
    public Vector2 CenterGlobal => GlobalPosition + Size / 2f;

    public override void _Draw()
    {
        var r = new Rect2(Vector2.Zero, Size);
        DrawRect(r, new Color(0, 0, 0, 0.35f));
        var border = PadFocus ? new Color(1f, 0.92f, 0.45f) : new Color(PolarityVisuals.SealGold, 0.7f);
        if (_hover) border = HoverOk ? new Color(0.4f, 0.9f, 0.5f) : new Color(0.92f, 0.24f, 0.2f);
        DrawRect(r, border, false, PadFocus ? 4f : 2f);
        var i = Inv?.Equipped(Slot);
        if (i != null)
        {
            InventoryPanel.DrawTile(this, r, i);
            DrawString(ThemeDB.FallbackFont, new Vector2(8, Size.Y - 8), Inv.TwoHandedEquipped && Slot != EquipSlot.Magazine ? i.Def.Name + " (2H)" : i.Def.Name + (i.Count > 1 ? $" x{i.Count}" : ""), HorizontalAlignment.Left, Size.X - 12, 12, new Color(1, 1, 1, 0.85f));
        }
        else DrawString(ThemeDB.FallbackFont, new Vector2(8, Size.Y / 2f + 5), Slot == EquipSlot.Magazine ? "(no crystal)" : "(empty hand)", HorizontalAlignment.Left, Size.X - 12, 13, new Color(1, 1, 1, 0.5f));
    }

    public override Variant _GetDragData(Vector2 atPosition)
    {
        var i = Inv?.Equipped(Slot);
        if (i == null) return default;
        Panel.DragOffset = Vector2I.Zero;
        var prev = Panel.MakePreview(i);
        prev.Position = -new Vector2(0.5f, 0.5f) * InventoryPanel.Cell;
        var holder = new Control(); holder.AddChild(prev);
        SetDragPreview(holder);
        return i;
    }

    public override bool _CanDropData(Vector2 atPosition, Variant data)
    {
        _hover = true;
        HoverOk = data.AsGodotObject() is ItemInstance item && InventoryComponent.Accepts(Slot, item) && Inv.Contains(item) && Inv.Equipped(Slot) != item;
        QueueRedraw();
        return HoverOk;
    }

    public override void _DropData(Vector2 atPosition, Variant data)
    {
        if (data.AsGodotObject() is not ItemInstance item) return;
        Panel.NoteResult(Inv.EquipTo(item, Slot), $"Equipped {item.Def.Name} ({Slot})");
        _hover = false; QueueRedraw();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd || what == NotificationMouseExit) { _hover = false; QueueRedraw(); }
        if (what == NotificationMouseEnter && Panel != null) Panel.HoveredItem = Inv?.Equipped(Slot);
        if (what == NotificationMouseExit && Panel != null && Panel.HoveredItem == Inv?.Equipped(Slot)) Panel.HoveredItem = null;
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion) Panel.ShowInfo(Inv?.Equipped(Slot));
        if (e is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Right && Inv != null)
        {
            var i = Inv.Equipped(Slot);
            Panel.NoteResult(Inv.Unequip(Slot), $"Stowed {i?.Def.Name}");
            AcceptEvent();
        }
    }
}
