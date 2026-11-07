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
        var hint = new Label { Text = "Drag to move / equip.  Right-click: use consumable, equip weapon or crystal.  Tab closes." };
        hint.AddThemeFontSizeOverride("font_size", 12); hint.Modulate = new Color(1, 1, 1, 0.7f);
        left.AddChild(hint);

        var right = new VBoxContainer { CustomMinimumSize = new Vector2(250, 0) }; right.AddThemeConstantOverride("separation", 6);
        h.AddChild(right);
        right.AddChild(Title("EQUIPPED"));
        var hands = new HBoxContainer(); hands.AddThemeConstantOverride("separation", 8);
        right.AddChild(new Label { Text = "Left hand (LMB / LT)      Right hand (RMB / RT)" });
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

    public int NavIndex { get; private set; } = -1;
    public ItemInstance NavItem => Inv != null && NavIndex >= 0 && NavIndex < Inv.Items.Count ? Inv.Items[NavIndex].Item : null;

    public void Open()
    {
        Visible = true; Refresh();
        NavIndex = Inv != null && Inv.Items.Count > 0 ? 0 : -1;
        CallDeferred(MethodName.Center);
    }
    public void Close() { Visible = false; Grid.Hover = null; NavIndex = -1; }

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

    public override void _Input(InputEvent e)
    {
        if (!Visible || Inv == null) return;
        if (PadMap.IsMenuBack(e) || e.IsActionPressed("ui_cancel"))
        {
            OwnerPlayer?.ToggleInventory();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (Inv.Items.Count == 0) return;
        int i = NavIndex < 0 ? 0 : NavIndex;
        bool moved = false;
        if (e.IsActionPressed("ui_left", true) || e.IsActionPressed("ui_up", true)) { i--; moved = true; }
        else if (e.IsActionPressed("ui_right", true) || e.IsActionPressed("ui_down", true)) { i++; moved = true; }
        else if (e.IsActionPressed("ui_accept") || PadMap.IsMenuConfirm(e))
        {
            if (NavItem != null) Activate(NavItem);
            Refresh();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (!moved) return;
        NavIndex = (i % Inv.Items.Count + Inv.Items.Count) % Inv.Items.Count;
        Grid?.QueueRedraw();
        GetViewport().SetInputAsHandled();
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
                 $"\ndmg {d.Damage:0}  swing x{d.SwingTimeMult:0.00}  reach x{d.ReachMult:0.00} (PROTOTYPE)";
        if (d.Category == ItemCategory.Magazine) s += $"\n{Elements.Label(d.MagazinePolarity)} crystal, {d.MagazineCapacity:0} charge";
        if (d.TwoHanded) s += "\nHeavy: poor one-handed, better dual wielded, best two-handed (hold B / Q + trigger).";
        if (d.Category == ItemCategory.Consumable) s += d.Effect == ConsumableEffect.RestoreEnergy ? $"\nUse: +{d.EffectAmount:0} energy (PROTOTYPE)" : $"\nUse: +{d.EffectAmount:0} HP, +{d.EffectAmount2:0} stamina (PROTOTYPE)";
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
        var p = new TilePreview { Item = i, Size = (Vector2)i.Def.Size * Cell };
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
            InventoryPanel.DrawTile(this, new Rect2((Vector2)p.Pos * c, (Vector2)p.Item.Def.Size * c), p.Item);
        if (Panel?.NavItem != null)
        {
            var n = Inv.Find(Panel.NavItem);
            if (n != null)
            {
                var r = new Rect2((Vector2)n.Pos * c, (Vector2)n.Item.Def.Size * c);
                DrawRect(r.Grow(-2), new Color(PolarityVisuals.SealGold, 0.95f), false, 3f);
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
        Hover = (pos, item.Def.Size, ok);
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
    bool _hover;
    InventoryComponent Inv => Panel.Inv;

    public override void _Ready() => MouseFilter = MouseFilterEnum.Stop;
    public Vector2 CenterGlobal => GlobalPosition + Size / 2f;

    public override void _Draw()
    {
        var r = new Rect2(Vector2.Zero, Size);
        DrawRect(r, new Color(0, 0, 0, 0.35f));
        DrawRect(r, _hover ? (HoverOk ? new Color(0.4f, 0.9f, 0.5f) : new Color(0.92f, 0.24f, 0.2f)) : new Color(PolarityVisuals.SealGold, 0.7f), false, 2f);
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
