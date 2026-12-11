using Godot;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.UI;

/// <summary>
/// v5 radial element wheel: 3 pairs x 2 sides (Elements.WheelOrder, clockwise from the top). Each pair is a 120-degree
/// arc with its family name on the rim; the two sides of the pair sit next to each other. Hold R (LB, v6) to open;
/// mouse or right stick points at a wedge; release picks it for the hand that opened the wheel (right by default,
/// Alt / held LMB = left). Locked pairs draw grey. Names and colors come from Elements / PolarityVisuals.
/// v5.7 (Oriid demo notes): while open, hover a power and right-click (RT) to put it in the RIGHT hand, left-click (LT)
/// for the LEFT hand - any power in either hand (free mixing). Releasing R after a click just closes the wheel.
/// </summary>
public partial class PolarityPicker : Control
{
    /// <summary>v6.1: Framer's 600 px wheel drawn at 420 px (scale 0.7).</summary>
    public const float OuterRadius = 210f, InnerRadius = 92f, DeadZone = 24f;
    public const int N = 7;
    public const string Dir = "res://textures/v61/wheel/";
    public const string BaseTex = Dir + "hud_wheel7p2_layer_base_600.png", RimTex = Dir + "hud_wheel7p2_layer_rim_tint_per_power_600.png",
        WedgeTex = Dir + "hud_wheel7p2_layer_select_wedge_aqua_bottom_600.png";

    /// <summary>v6.1: slot centre angle, clockwise from the top (radians). Aqua (slot 6) sits at the bottom (180 deg);
    /// slot 0 (Hoarfrost) is the next one clockwise (lower-left), and so on round to Draw (lower-right).</summary>
    public static float SlotAngle(int slot) => Mathf.PosMod(Mathf.Pi + (slot + 1) * Mathf.Tau / N, Mathf.Tau);

    public bool IsOpen { get; private set; }
    public Vector2 Pointer { get; private set; }
    public int Hovered => IndexFromVector(Pointer);
    public Hand TargetHand { get; private set; } = Hand.Right;

    PolarityCaster _caster;
    readonly Label[] _labels = new Label[N];
    readonly Label[] _family = new Label[3];

    public void Setup(PolarityCaster caster) => _caster = caster;

    /// <summary>Slot index in Elements.WheelOrder (see SlotAngle). -1 inside the dead zone.</summary>
    public static int IndexFromVector(Vector2 v)
    {
        if (v.Length() < DeadZone) return -1;
        float ang = Mathf.Atan2(v.X, -v.Y);            // 0 at top, +clockwise (screen y grows downward)
        float step = Mathf.Tau / N;
        int k = Mathf.RoundToInt(Mathf.PosMod(ang - Mathf.Pi, Mathf.Tau) / step);   // 0 = Aqua (bottom)
        return Mathf.PosMod(k - 1, N);
    }

    /// <summary>Screen direction to the middle of a slot (used by tests and by the screenshot director).</summary>
    public static Vector2 DirectionOf(int wedge)
    {
        float a = SlotAngle(wedge);
        return new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
    }

    public static Polarity ElementAt(int wedge) => Elements.WheelOrder[wedge];

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Visible = false;
        for (int i = 0; i < N; i++)
        {
            var p = ElementAt(i);
            var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, CustomMinimumSize = new Vector2(130, 46) };
            l.AddThemeFontSizeOverride("font_size", 14);
            l.AddThemeColorOverride("font_outline_color", Colors.Black);
            l.AddThemeConstantOverride("outline_size", 5);
            l.Text = $"{Elements.Name(p)}\n{Elements.Role(p)}";
            l.Visible = false;   // v6.1: the mock has no slot text (name shows in the centre)
            AddChild(l);
            _labels[i] = l;
        }
        for (int k = 0; k < 3; k++)
        {
            var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(160, 24) };
            l.AddThemeFontSizeOverride("font_size", 16);
            l.AddThemeColorOverride("font_outline_color", Colors.Black);
            l.AddThemeConstantOverride("outline_size", 6);
            l.Text = Elements.Family((ElementPair)k).ToUpperInvariant();
            l.Visible = false;   // v6.1: no family labels on the option-A wheel
            AddChild(l);
            _family[k] = l;
        }
    }

    /// <summary>Menus overhaul 12/11 (Oriid: "where's my L1 ring menu at? ... I want that back in"): the wheel opens as a child
    /// too. Every power draws locked, nothing is picked on release, and the ring says how to reach the pack.</summary>
    public bool PowersLocked { get; set; }
    public void Open(Hand hand = Hand.Right) { TargetHand = hand; IsOpen = true; Pointer = Vector2.Zero; Visible = true; ClickAssigns = 0; QueueRedraw(); }

    /// <summary>Steps the hover wedge. The D-pad does not call this. It changes the hand powers instead.</summary>
    public void Step(int dir)
    {
        if (!IsOpen || dir == 0) return;
        int cur = Hovered < 0 ? 0 : Hovered;
        int next = ((cur + dir) % N + N) % N;
        Pointer = DirectionOf(next) * (OuterRadius * 0.72f);
        QueueRedraw();
    }

    /// <summary>v5.7: clicks that assigned a power while this wheel was open (hover + RMB = right, LMB = left).</summary>
    public int ClickAssigns { get; private set; }
    public int TotalClickAssigns { get; private set; }
    public string LastAssign { get; private set; } = "";
    public void NoteAssigned(Hand h, Polarity p) { ClickAssigns++; TotalClickAssigns++; LastAssign = $"{Elements.Name(p)} -> {(h == Hand.Left ? "LEFT" : "RIGHT")}"; QueueRedraw(); }

    public void Feed(Vector2 relative)
    {
        if (!IsOpen) return;
        Pointer += relative;
        if (Pointer.Length() > OuterRadius) Pointer = Pointer.Normalized() * OuterRadius;
        QueueRedraw();
    }

    /// <summary>Right stick: the stick direction points straight at a wedge (no accumulation).</summary>
    public void Point(Vector2 stick)
    {
        if (!IsOpen) return;
        Pointer = stick.LimitLength(1f) * OuterRadius;
        QueueRedraw();
    }

    /// <summary>Close and return the picked element (or null if the pointer stayed in the dead zone).</summary>
    public Polarity? Close()
    {
        if (!IsOpen) return null;
        IsOpen = false; Visible = false;
        int i = Hovered;
        return i < 0 ? null : ElementAt(i);
    }

    public int MarkedLeftSlot { get; private set; } = -1;
    public int MarkedRightSlot { get; private set; } = -1;
    public Vector2 MarkedLeftAt { get; private set; }
    public Vector2 MarkedRightAt { get; private set; }
    public int MarkedHover { get; private set; } = -1;
    public bool MarksShowBothWords { get; private set; }
    public const string LeftWord = "LEFT";
    public const string RightWord = "RIGHT";

    public override void _Process(double delta)
    {
        if (!IsOpen) return;
        RefreshMarks();
        QueueRedraw();
    }

    /// <summary>Where the LEFT and RIGHT badges sit. Each one sits outside its power, away from the wheel centre.
    /// The power icons themselves are not rotated. Hover is separate. Same power keeps both words apart.</summary>
    public void RefreshMarks()
    {
        MarkedHover = Hovered;
        MarkedLeftSlot = SlotOf(Hand.Left);
        MarkedRightSlot = SlotOf(Hand.Right);
        bool both = MarkedLeftSlot >= 0 && MarkedLeftSlot == MarkedRightSlot;
        MarkedLeftAt = BadgeAt(MarkedLeftSlot, true, both);
        MarkedRightAt = BadgeAt(MarkedRightSlot, false, both);
        MarksShowBothWords = MarkedLeftSlot >= 0 && MarkedRightSlot >= 0;
    }

    public Vector2 WheelCenter => Size.X > 1f ? Size / 2f : new Vector2(640f, 360f);

    public Vector2 MedallionOf(int slot)
    {
        float a = SlotAngle(slot);
        var dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
        return WheelCenter + dir * OuterRadius * 0.745f;
    }

    int SlotOf(Hand h) => _caster == null ? -1 : System.Array.IndexOf(Elements.WheelOrder, _caster.SelectedFor(h));

    Vector2 BadgeAt(int slot, bool left, bool both)
    {
        if (slot < 0) return default;
        float a = SlotAngle(slot);
        var outward = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
        var tangent = new Vector2(-outward.Y, outward.X);
        var mc = MedallionOf(slot);
        // Past the icon, toward the outside of the wheel. Text stays upright.
        if (!both) return mc + outward * 62f;
        float side = left ? -1f : 1f;
        return mc + outward * 56f + tangent * side * 48f;
    }

    void DrawHandBadge(Vector2 at, string word, Color fill)
    {
        var font = (Font)UiKit.Display ?? ThemeDB.FallbackFont;
        float w = font.GetStringSize(word, HorizontalAlignment.Left, -1, 16).X + 20f;
        var size = new Vector2(w, 28f);
        var rect = new Rect2(at - size / 2f, size);
        DrawRect(rect, new Color(0.05f, 0.04f, 0.07f, 0.94f));
        DrawRect(rect, fill, false, 3f);
        DrawString(font, rect.Position + new Vector2(0f, 20f), word, HorizontalAlignment.Center, size.X, 16, fill);
    }

    /// <summary>v6.1 (tests): slot drawn highlighted last frame, and per-slot rim tint colours.</summary>
    public int DrawnSelected { get; private set; } = -1;
    public static Color RimTint(int slot) => new(PolarityVisuals.Color(ElementAt(slot)), 0.35f);

    public override void _Draw()
    {
        if (!IsOpen) return;
        var c = Size / 2f;
        float R = OuterRadius;
        var font = (Font)UiKit.Display ?? ThemeDB.FallbackFont;
        var gold = PolarityVisuals.SealGold;
        int hov = Hovered;
        DrawCircle(c, R + 18f, new Color(0, 0, 0, 0.35f));
        var rect = new Rect2(c - new Vector2(R, R), new Vector2(2 * R, 2 * R));
        if (ResourceLoader.Exists(BaseTex)) DrawTextureRect(UiKit.Tex(BaseTex), rect, false);
        // faint per-power rim tint (Framer's layer; its segments already sit in the option-A slot order)
        if (ResourceLoader.Exists(RimTex)) DrawTextureRect(UiKit.Tex(RimTex), rect, false, new Color(1, 1, 1, 0.85f));
        // selection wedge: Framer's bottom wedge rotated to the hovered slot
        int sel = hov >= 0 ? hov : (_caster != null ? System.Array.IndexOf(Elements.WheelOrder, _caster.SelectedFor(TargetHand)) : -1);
        DrawnSelected = sel;
        if (sel >= 0 && ResourceLoader.Exists(WedgeTex))
        {
            float rot = SlotAngle(sel) - Mathf.Pi;
            DrawSetTransform(c, rot, Vector2.One);
            DrawTextureRect(UiKit.Tex(WedgeTex), new Rect2(-new Vector2(R, R), new Vector2(2 * R, 2 * R)), false, new Color(1, 1, 1, hov >= 0 ? 0.55f : 0.3f));
            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        }
        float medR = 0.096f * 2 * R;   // ~40 px medallions
        for (int i = 0; i < N; i++)
        {
            var p = ElementAt(i);
            bool unlocked = !PowersLocked && (_caster == null || _caster.Unlocked.Contains(p));
            bool selR = _caster != null && _caster.SelectedFor(Hand.Right) == p;
            bool selL = _caster != null && _caster.SelectedFor(Hand.Left) == p;
            float a = SlotAngle(i);
            var dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
            var mc = c + dir * R * 0.745f;
            bool big = i == sel;
            float mr = big ? medR * 1.18f : medR;
            if (big) DrawCircle(mc, mr + 10f, new Color(gold, 0.18f));
            DrawCircle(mc, mr + 4f, new Color(0.06f, 0.05f, 0.04f, 0.9f));
            DrawCircle(mc, mr, gold.Darkened(0.35f));
            DrawCircle(mc, mr - 5f, new Color("#1F1E28"));
            DrawArc(mc, mr - 2.5f, 0, Mathf.Tau, 48, gold, big ? 4f : 3f, true);
            var icon = IconFor(p);
            if (icon != null)
            {
                float s2 = mr * 1.35f;
                DrawTextureRect(icon, new Rect2(mc - new Vector2(s2, s2) / 2f, new Vector2(s2, s2)), false, unlocked ? Colors.White : new Color(0.4f, 0.4f, 0.4f, 0.7f));
            }
            // number badge (hotkey) on the inner side of the medallion
            var perp = new Vector2(-dir.Y, dir.X);
            var bc = c + dir * R * 0.555f + perp * (i == N - 1 ? 0f : -R * 0.1f);
            if (i == N - 1) bc = c + dir * R * 0.555f;
            DrawCircle(bc, 12f, new Color(0.08f, 0.07f, 0.06f));
            DrawArc(bc, 12f, 0, Mathf.Tau, 32, gold, 1.5f, true);
            DrawString(font, bc + new Vector2(-12, 5), (i + 1).ToString(), HorizontalAlignment.Center, 24, 14, gold);
            var leftCol = new Color(0.62f, 0.45f, 0.98f);
            var rightCol = new Color(0.98f, 0.62f, 0.22f);
            if (selL) DrawArc(mc, mr + 8f, Mathf.Pi * 0.55f, Mathf.Pi * 1.45f, 20, leftCol, 5f, true);
            if (selR) DrawArc(mc, mr + 8f, -Mathf.Pi * 0.45f, Mathf.Pi * 0.45f, 20, rightCol, 5f, true);
        }
        RefreshMarks();
        if (MarkedLeftSlot >= 0) DrawHandBadge(MarkedLeftAt, LeftWord, new Color(0.62f, 0.45f, 0.98f));
        if (MarkedRightSlot >= 0) DrawHandBadge(MarkedRightAt, RightWord, new Color(0.98f, 0.62f, 0.22f));
        // centre: gold-ringed disc with the hovered (or selected) power's name
        DrawCircle(c, InnerRadius * 0.82f, new Color("#262634"));
        DrawArc(c, InnerRadius * 0.82f, 0, Mathf.Tau, 64, gold, 5f, true);
        DrawArc(c, InnerRadius * 0.82f - 6f, 0, Mathf.Tau, 64, new Color(gold, 0.6f), 1.5f, true);
        var shown = sel >= 0 ? ElementAt(sel) : (Polarity?)null;
        string name = PowersLocked ? "NO POWERS" : shown.HasValue ? Elements.Name(shown.Value).ToUpperInvariant() : "RELEASE";
        DrawString(font, c + new Vector2(-70, -6), name, HorizontalAlignment.Center, 140, 20, gold);
        DrawLine(c + new Vector2(-30, 2), c + new Vector2(30, 2), new Color(gold, 0.7f), 1f);
        string sub = PowersLocked ? "not yet" : shown.HasValue ? $"{Elements.Role(shown.Value)} · {(TargetHand == Hand.Left ? "LEFT" : "RIGHT")} hand" : (TargetHand == Hand.Left ? "LEFT hand" : "RIGHT hand");
        DrawString(font, c + new Vector2(-70, 20), sub, HorizontalAlignment.Center, 140, 12, Colors.White);
        if (Pointer.Length() >= DeadZone) DrawCircle(c + Pointer.LimitLength(R * 0.5f), 4f, new Color(1, 1, 1, 0.8f));
        if (PowersLocked) { DrawString(ThemeDB.FallbackFont, c + new Vector2(-330, R + 34), Keys.Pad ? $"{Keys.Chip(Remiris.Core.InputActions.PolarityRadial)} + {Keys.North("")}  pack" : $"{Keys.Chip(Remiris.Core.InputActions.Inventory)}  pack", HorizontalAlignment.Center, 660, 16, gold); return; }
        DrawString(ThemeDB.FallbackFont, c + new Vector2(-330, R + 34), $"hover a power:  {Keys.Chip(Remiris.Core.InputActions.HandLeft)} = LEFT hand   ·   {Keys.Chip(Remiris.Core.InputActions.HandRight)} = RIGHT hand{(Keys.Pad ? "" : "   ·   1-9 = set hotkey")}", HorizontalAlignment.Center, 660, 14, Colors.White);
        if (ClickAssigns > 0) DrawString(ThemeDB.FallbackFont, c + new Vector2(-150, R + 54), LastAssign, HorizontalAlignment.Center, 300, 14, gold);
    }

    /// <summary>v6.1: Framer's Elder Futhark option-A icons (Hoarfrost / Aqua / Volt / Draw recoloured, Pyre / Dawnlight / Thrum pass 2).</summary>
    public static string IconPath(Polarity p) => Dir + "hud_item_icon_" + p switch
    {
        Polarity.Kinetic => "hoarfrost",
        Polarity.Thermal => "pyre",
        Polarity.Electrostatic => "volt",
        Polarity.Luminous => "dawnlight",
        Polarity.Gravitational => "draw",
        Polarity.Resonant => "thrum",
        _ => "aqua",
    } + "_futhark_128.png";
    static Texture2D IconFor(Polarity p) => ResourceLoader.Exists(IconPath(p)) ? UiKit.Tex(IconPath(p)) : null;

    static Vector2[] AppendFirst(Vector2[] p) { var r = new Vector2[p.Length + 1]; p.CopyTo(r, 0); r[^1] = p[0]; return r; }
}
