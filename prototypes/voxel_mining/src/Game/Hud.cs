#nullable enable
using Godot;

namespace VoxelMining;

public partial class Hud : CanvasLayer
{
    Label _counts = null!;
    Label _target = null!;
    Label _hint = null!;
    ColorRect _barBg = null!;
    ColorRect _bar = null!;
    ColorRect _fuel = null!;
    ColorRect _fuelBg = null!;
    PanelContainer _pack = null!;
    Label _packText = null!;
    PanelContainer _upgrades = null!;
    Label _upgradeText = null!;
    Label _goal = null!;
    Label _debug = null!;
    Control _root = null!;
    PanelContainer _title = null!;
    PanelContainer _pause = null!;
    int _scaleW = -1;
    int _scaleH = -1;

    public bool InventoryOpen => _pack.Visible;
    public bool UpgradesOpen => _upgrades.Visible;
    public bool TitleOpen => _title.Visible;

    public override void _Ready()
    {
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        _root = root;

        var h = Bar(root, new Color(1, 1, 1, 0.9f));
        h.OffsetLeft = -8;
        h.OffsetRight = 8;
        h.OffsetTop = -1;
        h.OffsetBottom = 1;
        var v = Bar(root, new Color(1, 1, 1, 0.9f));
        v.OffsetLeft = -1;
        v.OffsetRight = 1;
        v.OffsetTop = -8;
        v.OffsetBottom = 8;

        _counts = LabelAt(root, 16, -150, 18);
        _counts.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        _counts.OffsetLeft = 16;
        _counts.OffsetTop = -132;
        _counts.OffsetRight = 360;
        _counts.OffsetBottom = -16;

        _hint = LabelAt(root, 16, 12, 14);
        _hint.Modulate = new Color(1, 1, 1, 0.78f);
        _hint.Text = "WASD    Mouse    Space jet    LMB / RT mine\nTab / Y pack    F / X upgrades    E deposit    P / Start pause";

        _target = LabelAt(root, 0, 0, 18);
        _target.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _target.OffsetLeft = -220;
        _target.OffsetRight = 220;
        _target.OffsetTop = -78;
        _target.OffsetBottom = -48;
        _target.HorizontalAlignment = HorizontalAlignment.Center;

        _barBg = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _barBg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _barBg.OffsetLeft = -120;
        _barBg.OffsetRight = 120;
        _barBg.OffsetTop = -44;
        _barBg.OffsetBottom = -30;
        root.AddChild(_barBg);

        _bar = new ColorRect { Color = new Color(0.95f, 0.78f, 0.35f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _bar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _bar.AnchorRight = 0f;
        _barBg.AddChild(_bar);

        _fuelBg = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = Control.MouseFilterEnum.Ignore };
        ColorRect fuelBg = _fuelBg;
        fuelBg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        fuelBg.OffsetLeft = -28;
        fuelBg.OffsetRight = -16;
        fuelBg.OffsetTop = -140;
        fuelBg.OffsetBottom = -16;
        root.AddChild(fuelBg);
        _fuel = new ColorRect { Color = new Color(0.45f, 0.8f, 1f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _fuel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _fuel.AnchorTop = 0f;
        fuelBg.AddChild(_fuel);
        _goal = LabelAt(root, 16, 58, 16);
        _goal.Modulate = new Color(0.95f, 0.9f, 0.7f);
        _debug = LabelAt(root, 0, 0, 16);
        _debug.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _debug.OffsetLeft = -360;
        _debug.OffsetTop = 12;
        _debug.OffsetRight = -16;
        _debug.OffsetBottom = 120;
        _debug.HorizontalAlignment = HorizontalAlignment.Right;
        _debug.Visible = false;
        BuildPack(root);
        BuildTitle(root);
        BuildPause(root);
        root.MoveChild(_title, root.GetChildCount() - 1);
    }

    public override void _Process(double delta)
    {
        Vector2 size = GetViewport().GetVisibleRect().Size;
        int w = Mathf.Max(1, (int)size.X);
        int h = Mathf.Max(1, (int)size.Y);
        if (w == _scaleW && h == _scaleH)
            return;
        _scaleW = w;
        _scaleH = h;
        ApplyScale(HudLayout.ScaleFor(w, h));
    }

    void ApplyScale(float scale)
    {
        int body = Mathf.Max(14, (int)Mathf.Round(18f * scale));
        int small = Mathf.Max(12, (int)Mathf.Round(14f * scale));
        _counts.AddThemeFontSizeOverride("font_size", body);
        _hint.AddThemeFontSizeOverride("font_size", small);
        _goal.AddThemeFontSizeOverride("font_size", small);
        _target.AddThemeFontSizeOverride("font_size", body);
        _debug.AddThemeFontSizeOverride("font_size", small);
        foreach (ScreenRect rect in HudLayout.Labels(_scaleW, _scaleH))
        {
            Label? label = rect.Name switch
            {
                "hint" => _hint,
                "goal" => _goal,
                "counts" => _counts,
                "target" => _target,
                "debug" => _debug,
                _ => null,
            };
            if (label != null)
                Place(label, rect);
        }
        float margin = HudLayout.SafeMargin(_scaleH);
        _fuelBg.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        _fuelBg.OffsetLeft = _scaleW - margin - 18f * scale;
        _fuelBg.OffsetRight = _scaleW - margin;
        _fuelBg.OffsetBottom = _scaleH - margin;
        _fuelBg.OffsetTop = _scaleH - margin - 120f * scale;
    }

    static void Place(Label label, ScreenRect rect)
    {
        label.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        label.OffsetLeft = rect.X;
        label.OffsetTop = rect.Y;
        label.OffsetRight = rect.Right;
        label.OffsetBottom = rect.Bottom;
        label.ClipText = true;
        label.VerticalAlignment = VerticalAlignment.Top;
    }

    void BuildPack(Control root)
    {
        _pack = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        _pack.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _pack.OffsetLeft = -230;
        _pack.OffsetRight = 230;
        _pack.OffsetTop = -200;
        _pack.OffsetBottom = 200;
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.07f, 0.08f, 0.11f, 0.94f),
            BorderColor = new Color(0.86f, 0.72f, 0.38f),
        };
        style.SetBorderWidthAll(2);
        style.SetContentMarginAll(20);
        _pack.AddThemeStyleboxOverride("panel", style);
        _packText = new Label();
        _packText.AddThemeFontSizeOverride("font_size", 22);
        _pack.AddChild(_packText);
        root.AddChild(_pack);
        BuildUpgrades(root);
    }

    void BuildUpgrades(Control root)
    {
        _upgrades = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Stop };
        _upgrades.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _upgrades.OffsetLeft = -280;
        _upgrades.OffsetRight = 280;
        _upgrades.OffsetTop = -210;
        _upgrades.OffsetBottom = 220;
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.07f, 0.09f, 0.08f, 0.94f),
            BorderColor = new Color(0.45f, 0.82f, 0.72f),
        };
        style.SetBorderWidthAll(2);
        style.SetContentMarginAll(20);
        _upgrades.AddThemeStyleboxOverride("panel", style);
        _upgradeText = new Label();
        _upgradeText.AddThemeFontSizeOverride("font_size", 20);
        _upgrades.AddChild(_upgradeText);
        root.AddChild(_upgrades);
    }

    public void SetUpgradesOpen(bool open, Inventory inventory, ToolStats tool, int credits)
    {
        _upgrades.Visible = open;
        if (open)
            _upgradeText.Text = UpgradeText(inventory, tool, credits);
    }

    public void RefreshUpgrades(Inventory inventory, ToolStats tool, int credits)
    {
        if (_upgrades.Visible)
            _upgradeText.Text = UpgradeText(inventory, tool, credits);
    }

    public void SetGoal(string text) => _goal.Text = text;

    public void SetDebug(string text)
    {
        _debug.Visible = true;
        _debug.Text = text;
    }

    public void SetDebugVisible(bool visible) => _debug.Visible = visible;

    public void DismissTitle() => _title.Visible = false;

    public void SetPaused(bool paused) => _pause.Visible = paused;

    static string UpgradeText(Inventory inventory, ToolStats tool, int credits)
    {
        string body = "STATION    credits " + credits + "\n";
        body += "Deposit ore: " + Market.Quote(inventory) + " cr    (E)\n\n";
        body += Line(UpgradeId.Speed, "1", tool);
        body += Line(UpgradeId.Range, "2", tool);
        body += Line(UpgradeId.Hardness, "3", tool);
        body += Line(UpgradeId.Capacity, "4", tool);
        body += "\nRate " + tool.MineRate.ToString("0.0") + "    range " + tool.Range.ToString("0.0") + "m";
        body += "\nPack " + inventory.Total + " / " + inventory.Capacity;
        body += "\n\n1-4 or d-pad buys with credits, else with ore";
        body += "\nF closes";
        return body;
    }

    static string Line(UpgradeId id, string key, ToolStats tool)
    {
        int level = UpgradeShop.Level(id, tool);
        int max = UpgradeShop.MaxLevel(id);
        string rank = "upgrades " + level + "/" + max;
        if (id == UpgradeId.Hardness)
            rank = UpgradeShop.HardnessSummary(tool);
        int next = level + 1;
        string price = level >= max
            ? "max"
            : UpgradeShop.CostLabel(id, tool) + "   or  " + UpgradeShop.CreditCost(id, next) + " cr";
        return key + "  " + UpgradeShop.Name(id) + "   " + rank + "\n    " + price + "\n";
    }

    void BuildTitle(Control root)
    {
        _title = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
        _title.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _title.OffsetLeft = 0;
        _title.OffsetTop = 0;
        _title.OffsetRight = 0;
        _title.OffsetBottom = 0;
        var backdrop = new ColorRect
        {
            Color = new Color(0.03f, 0.035f, 0.06f, 1f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _title.AddChild(backdrop);
        var style = new StyleBoxEmpty();
        _title.AddThemeStyleboxOverride("panel", style);
        root.AddChild(_title);
        var label = new Label
        {
            Text = "VOXEL MINING\n\n" +
                "Dig the asteroid. Jet to the next one. Deposit ore at the gold buoy.\n" +
                "Buy a harder tool, then mine a crystal from a deep core.\n\n" +
                "WASD move     Mouse look     Space jump / hold to jet\n" +
                "Hold LMB or RT to mine\n" +
                "Tab or Y  pack          F or X  upgrades\n" +
                "E at the buoy deposits ore for credits\n" +
                "1-4 or d-pad buy        P or Start pause\n" +
                "F5 save    F9 load\n\n" +
                "Pad: left stick move, right stick look, A jet\n\n" +
                "Enter or A to start",
        };
        label.AddThemeFontSizeOverride("font_size", 22);
        label.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        label.OffsetLeft = 72;
        label.OffsetTop = 64;
        label.OffsetRight = -72;
        label.OffsetBottom = -48;
        _title.AddChild(label);
    }

    void BuildPause(Control root)
    {
        _pause = Panel(root, new Color(0.03f, 0.04f, 0.06f, 0.82f), new Color(0.7f, 0.75f, 0.8f));
        _pause.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _pause.OffsetLeft = -220;
        _pause.OffsetRight = 220;
        _pause.OffsetTop = -80;
        _pause.OffsetBottom = 80;
        _pause.Visible = false;
        var label = new Label { Text = "PAUSED\n\nP or Start resumes" };
        label.AddThemeFontSizeOverride("font_size", 28);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        _pause.AddChild(label);
    }

    static PanelContainer Panel(Control root, Color bg, Color border)
    {
        var panel = new PanelContainer();
        var style = new StyleBoxFlat { BgColor = bg, BorderColor = border };
        style.SetBorderWidthAll(2);
        style.SetContentMarginAll(22);
        panel.AddThemeStyleboxOverride("panel", style);
        root.AddChild(panel);
        return panel;
    }

    public void SetInventoryOpen(bool open, Inventory inventory)
    {
        _pack.Visible = open;
        if (open)
            _packText.Text = PackText(inventory);
    }

    public void SetCounts(Inventory inventory)
    {
        _counts.Text =
            "Rock  " + inventory.Count(VoxelId.Rock) + "\n" +
            "Copper  " + inventory.Count(VoxelId.Copper) + "\n" +
            "Iron  " + inventory.Count(VoxelId.Iron) + "\n" +
            "Gold  " + inventory.Count(VoxelId.Gold) + "\n" +
            "Crystal  " + inventory.Count(VoxelId.Crystal) + "\n" +
            inventory.Total + " / " + inventory.Capacity;
        if (_pack.Visible)
            _packText.Text = PackText(inventory);
    }

    static string PackText(Inventory inventory)
    {
        return "PACK\n\n" +
            "Rock      " + inventory.Count(VoxelId.Rock) + "\n" +
            "Copper    " + inventory.Count(VoxelId.Copper) + "\n" +
            "Iron      " + inventory.Count(VoxelId.Iron) + "\n" +
            "Gold      " + inventory.Count(VoxelId.Gold) + "\n" +
            "Crystal   " + inventory.Count(VoxelId.Crystal) + "\n\n" +
            inventory.Total + " / " + inventory.Capacity + "  carried\n\n" +
            "Tab closes the pack";
    }

    public void SetMine(string name, float progress, bool tooHard, bool inventoryFull)
    {
        if (name.Length == 0)
        {
            _target.Text = "";
            _barBg.Visible = false;
            return;
        }

        _barBg.Visible = true;
        if (inventoryFull)
            _target.Text = name + "  —  pack full";
        else if (tooHard)
            _target.Text = name + "  —  too hard";
        else
            _target.Text = name;
        _bar.AnchorRight = Mathf.Clamp(progress, 0f, 1f);
        _bar.Color = tooHard ? new Color(0.85f, 0.25f, 0.22f) : new Color(0.95f, 0.78f, 0.35f);
    }

    public void SetFuel(float fuel01)
    {
        _fuel.AnchorTop = 1f - Mathf.Clamp(fuel01, 0f, 1f);
    }

    static Label LabelAt(Control parent, float x, float y, int size)
    {
        var label = new Label
        {
            Position = new Vector2(x, y),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(0.93f, 0.94f, 0.92f));
        parent.AddChild(label);
        return label;
    }

    static ColorRect Bar(Control parent, Color color)
    {
        var rect = new ColorRect
        {
            Color = color,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        parent.AddChild(rect);
        return rect;
    }
}
