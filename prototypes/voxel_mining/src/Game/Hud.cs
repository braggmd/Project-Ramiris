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
    PanelContainer _pack = null!;
    Label _packText = null!;

    public bool InventoryOpen => _pack.Visible;

    public override void _Ready()
    {
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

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
        _hint.Text = "WASD move    Mouse look    Space jump / hold to jet\nHold LMB mine    Tab pack    Esc frees the mouse";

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

        var fuelBg = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = Control.MouseFilterEnum.Ignore };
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
        BuildPack(root);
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
