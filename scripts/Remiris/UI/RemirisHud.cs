using System;
using Godot;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.UI;

/// <summary>Control HUD on a CanvasLayer, child of the player scene (GODOT_TRANSFER.md: UI/HudBootstrap → CanvasLayer child of player).</summary>
public partial class RemirisHud : CanvasLayer
{
    PlayerController _p;
    /// <summary>The quest campaign hides the stamina row (coordinator, 12/02/2026). Sprint and dodge still use stamina underneath.</summary>
    public static bool HideStamina;
    /// <summary>Slice: hide the floating vitals (Health, Ramiris, Magazine, Overload, Embodied, Body temp) and the boss bar.
    /// The numbers stay on the player. Set this false to show the stack again. Prompt and the objective line stay up.</summary>
    public static bool HideVitals;
    ProgressBar _hp, _stam, _energy, _mag, _over, _chargeL, _chargeR, _chargeBoth, _emb, _temp;
    Label _hpV, _stamV, _energyV, _magV, _overV, _chargeLV, _chargeRV, _chargeBothV, _embV, _tempV, _motion;
    Label _prologue;
    public string PrologueText => _prologue?.Text ?? "";
    Label _stance, _state, _msg, _help, _crosshair, _fps, _embName, _metal;
    readonly PanelContainer[] _pairPanels = new PanelContainer[3];
    readonly StyleBoxFlat[] _pairStyles = new StyleBoxFlat[3];
    readonly Label[] _pairLabels = new Label[3];
    readonly Label[] _pairTitles = new Label[3];
    readonly HBoxContainer[] _pairStrips = new HBoxContainer[3];
    readonly HandSealIcon[] _handSeals = new HandSealIcon[2];
    readonly Label[] _handLabels = new Label[2];
    ColorRect _sightDim, _whiteFlash, _frostFog;
    OverloadSeal _seal;
    Label _sealLabel;
    public PolarityPicker Picker { get; private set; }
    public HotkeyRadial Hotkeys { get; private set; }
    public InventoryPanel Inventory { get; private set; }
    public OverloadVignette Vignette { get; private set; }
    public HudArcs Arcs { get; private set; }
    float _crossA = 1f;
    /// <summary>How solid the aim mark in the middle of the view is (1 = full; faint in calm).</summary>
    public float ReticleAlpha => _crosshair?.Modulate.A ?? 1f;
    public string PolarityLine => _stance?.Text ?? "";
    public string StanceLine => _stance?.Text ?? "";
    public string HandsLine => $"{_handLabels[0]?.Text}\n{_handLabels[1]?.Text}";
    public string PairLine(int i) => _pairLabels[i]?.Text ?? "";
    public string EmbodiedLine => _embName?.Text ?? "";
    public string TemperatureLine => _tempV?.Text ?? "";
    public string StateLine => _state?.Text ?? "";
    public static string VersionTitle => Remiris.Core.GameTitle.Hud;   // player-facing working title (Core/GameTitle.cs)
    Label _titleLabel;
    public string TitleText => _titleLabel?.Text ?? "";
    public string MotionText => _motion?.Text ?? "";
    public bool FpsVisible => _fps != null && _fps.Visible;
    public HandSealIcon SealFor(Hand h) => _handSeals[(int)h];

    /// <summary>v6.2.10: keyboard, Xbox and PlayStation hints. InputDevice debounces stick/mouse noise so this does not flicker.</summary>
    public static string Help => HelpFor(Remiris.Core.InputDevice.Presented);
    public static string HelpFor(Remiris.Core.InputDevice.Kind k) => k switch
    {
        Remiris.Core.InputDevice.Kind.PlayStation => HelpPlayStation,
        Remiris.Core.InputDevice.Kind.Xbox => HelpPad,
        Remiris.Core.InputDevice.Kind.Generic => HelpGeneric,
        _ => HelpKeyboard,
    };
    public const string HelpGeneric =
        "Brand not detected (XInput can hide a PlayStation pad). South button jump. East button dodge. West button use. Shoulders match the Xbox positions until a glyph override is chosen.\n" +
        "D-pad left cycles the left hand. D-pad right cycles the right hand. Hold D-pad down, then L1 or R1, to two-hand that weapon. D-pad down alone does nothing. D-pad up uses a bandage. Menus: south confirms, east backs out.";
    public const string HelpKeyboard =
        "WASD move   Mouse look   Space jump / mantle / wall kick (jump twice at a wall = catch)   Shift sprint   C tap crouch, hold prone   T lock-on (hard mouse flick = switch)   R power wheel\n" +
        "LMB left hand   RMB right hand  (weapon: tap light, hold charged light; two-handed: LMB light string, RMB hold heavy; power: hold, release; rock: hold aim, release throw)\n" +
        "C tap crouch (the quiet move), hold prone. Left Ctrl, in combat: tap = parry, hold = block; double tap = crouch; tap while charging = cancel. Field sync stays while both hands are held, release ends it; a one-shot sync fires on release\n" +
        "Q tap + direction = dodge   Hold Q with LMB or RMB to two-hand that weapon (again = back)   Hold LMB or RMB, then E, to put that hand's power in both (again = back). While a mouse button is held, E does not reload or pick up   T lock-on   E use / pick up   D-pad Down + Square installs a magazine   F Embodied\n" +
        "R hold: power wheel (LMB = left hand, RMB = right hand, 1-9 = hotkey)   Z hold: hotkey wheel   1-9 hotkeys (hover in inventory / wheel + number to set)   MMB or G polarity swap   Wheel: next power (Alt: left)\n" +
        "Tab inventory   F4 settings (Debug tab)   F2 debug menu (refill)   F3 tuning   F9 debug HUD   F10 test room manager   H hide help   Esc closes F2, F3, or the manager, otherwise pause   a click outside those panels closes them   F6 test room   F7 shake   F8 Festival run (kid: same controls, no powers)";
    public const string HelpPad =
        "L stick move   R stick look   A jump / mantle / wall kick   L3 sprint   RB double tap crouch (prone: hold the second tap)\n" +
        "LT left hand   RT right hand  (weapon: tap light, hold charged; two-handed: LT light string, RT hold heavy; power: hold, release; rock: hold aim, release throw)\n" +
        "RB, in combat: hold = block, tap = parry. Double tap RB = crouch (the quiet move); hold the second tap = prone. Tap while charging = cancel. RB + Y = embodiment toggle\n" +
        "B tap + direction = dodge   hold B + LT / RT = two-hand that weapon (again = back)   Hold LT or RT, then X, to put that hand's power in both (again = back). While LT or RT is held, X does not reload or pick up   R3 lock-on (flick R stick = switch)   X use / pick up   D-pad Down + X installs a magazine\n" +
        "LB hold: power wheel (LT = left hand, RT = right hand). D-pad left cycles the left hand and D-pad right the right hand, including while that wheel is open. While embodied, D-pad left and right cycle that power only. Hold D-pad down, then LB or RB, to two-hand. D-pad up uses a bandage. Select opens the test room manager. Circle or B closes F2, F3, and that manager. LB + Y inventory, only while the wheel is open. LB + RB + L3 opens the debug menu (F2). LB + RB + R3 opens tuning (F3). Start pause";
    public const string HelpPlayStation =
        "L stick move   R stick look   Cross jump / mantle / wall kick   L3 sprint   R1 double tap crouch (prone: hold the second tap)\n" +
        "L2 left hand   R2 right hand  (weapon: tap light, hold charged; two-handed: L2 light string, R2 hold heavy; power: hold, release; rock: hold aim, release throw)\n" +
        "R1, in combat: hold = block, tap = parry. Double tap R1 = crouch (the quiet move); hold the second tap = prone. Tap while charging = cancel. R1 + Triangle = embodiment toggle\n" +
        "Circle tap + direction = dodge   hold Circle + L2 / R2 = two-hand that weapon (again = back)   Hold L2 or R2, then Square, to put that hand's power in both (again = back). While L2 or R2 is held, Square does not reload or pick up   R3 lock-on (flick R stick = switch)   Square use / pick up   D-pad Down + Square installs a magazine\n" +
        "L1 hold: power wheel (L2 = left hand, R2 = right hand). D-pad left cycles the left hand and D-pad right the right hand, including while that wheel is open. While embodied, D-pad left and right cycle that power only. Hold D-pad down, then L1 or R1, to two-hand. D-pad up uses a bandage. Select opens the test room manager. Circle closes F2, F3, and that manager. L1 + Triangle inventory, only while the wheel is open. L1 + R1 + L3 opens the debug menu (F2). L1 + R1 + R3 opens tuning (F3). Start pause";
    const string HelpText = HelpKeyboard;

    public override void _Ready()
    {
        _p = GetParent<PlayerController>();
        Remiris.Core.GameTitle.Refresh();
        if (GetWindow() is Window w) w.Title = Remiris.Core.GameTitle.Window;   // window title = the working title
        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        _root = root;

        // ---- top-left vitals ----
        var vitals = Panel(new Vector2(16, 16));
        root.AddChild(vitals);
        _vitals = vitals;
        var vb = new VBoxContainer();
        vb.AddThemeConstantOverride("separation", 4);
        vitals.AddChild(vb);
        _vitalsBox = vb;
        _titleLabel = Title(VersionTitle); vb.AddChild(_titleLabel);
        (_hp, _hpV) = Bar(vb, "Health", new Color(0.85f, 0.2f, 0.2f));
        (_stam, _stamV) = Bar(vb, "Stamina", new Color(0.3f, 0.8f, 0.3f));
        (_energy, _energyV) = Bar(vb, "Ramiri", new Color(0.3f, 0.6f, 1f));
        (_mag, _magV) = Bar(vb, "Magazine", new Color(0.55f, 0.9f, 1f));
        (_over, _overV) = Bar(vb, "Overload", PolarityVisuals.OverloadSafe);
        (_chargeL, _chargeLV) = Bar(vb, "Left", new Color(0.9f, 0.9f, 0.4f));
        (_chargeR, _chargeRV) = Bar(vb, "Right", new Color(0.9f, 0.9f, 0.4f));
        (_chargeBoth, _chargeBothV) = Bar(vb, "Both", new Color(0.75f, 0.75f, 0.8f));
        (_emb, _embV) = Bar(vb, "Embodied", PolarityVisuals.SealGold);
        _embName = new Label(); _embName.AddThemeFontSizeOverride("font_size", 13); vb.AddChild(_embName);
        (_temp, _tempV) = Bar(vb, "Body temp", new Color(0.9f, 0.6f, 0.3f));
        _motion = new Label { AutowrapMode = TextServer.AutowrapMode.Off };
        _motion.AddThemeFontSizeOverride("font_size", 13);
        vb.AddChild(_motion);
        var sealRow = new HBoxContainer();
        sealRow.AddThemeConstantOverride("separation", 8);
        _seal = new OverloadSeal();
        sealRow.AddChild(_seal);
        _sealLabel = new Label { VerticalAlignment = VerticalAlignment.Center };
        _sealLabel.AddThemeFontSizeOverride("font_size", 13);
        sealRow.AddChild(_sealLabel);
        vb.AddChild(sealRow);
        _stance = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart }; vb.AddChild(_stance);
        // v5.5: the adult test gear readouts are hidden on the kid (Festival run / child mode)
        foreach (var b in new Control[] { _hp, _energy, _mag, _over, _chargeL, _chargeR, _chargeBoth, _emb, _temp }) _adultOnly.Add((Control)b.GetParent());
        _adultOnly.Add(_embName); _adultOnly.Add(sealRow); _adultOnly.Add(_stance);
        _state = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart }; _state.AddThemeFontSizeOverride("font_size", 13); vb.AddChild(_state);

        // ---- v5 element pairs bottom-center: 3 panels (family + both sides) ----
        _polRow = new HBoxContainer();
        var polRow = _polRow;
        polRow.AddThemeConstantOverride("separation", 8);
        polRow.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        polRow.GrowHorizontal = Control.GrowDirection.Both;
        polRow.GrowVertical = Control.GrowDirection.Begin;
        polRow.OffsetBottom = -16;
        root.AddChild(polRow);
        _adultOnly.Add(polRow);
        for (int i = 0; i < 3; i++)
        {
            var pair = (ElementPair)i;
            var sb = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.55f), CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4 };
            sb.SetContentMarginAll(6);
            sb.SetBorderWidthAll(2);
            var pc = new PanelContainer { CustomMinimumSize = new Vector2(250, 0) };
            pc.AddThemeStyleboxOverride("panel", sb);
            var col = new VBoxContainer();
            col.AddThemeConstantOverride("separation", 3);
            var strip = new HBoxContainer(); strip.AddThemeConstantOverride("separation", 2);
            foreach (var p in new[] { Elements.At(pair, 0), Elements.At(pair, 1) })
                strip.AddChild(new ColorRect { Color = PolarityVisuals.Hud(p), CustomMinimumSize = new Vector2(0, 6), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            col.AddChild(strip);
            var t = new Label { HorizontalAlignment = HorizontalAlignment.Center, Text = Elements.Family(pair).ToUpperInvariant() };
            t.AddThemeFontSizeOverride("font_size", 13);
            t.Modulate = PolarityVisuals.SealGold;
            col.AddChild(t);
            var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            l.AddThemeFontSizeOverride("font_size", 12);
            col.AddChild(l);
            pc.AddChild(col);
            polRow.AddChild(pc);
            _pairPanels[i] = pc; _pairStyles[i] = sb; _pairLabels[i] = l; _pairTitles[i] = t; _pairStrips[i] = strip;
        }

        // ---- v5 hands bottom-right: each hand's item, element and rune seal ----
        _hands = Panel(Vector2.Zero);
        _hands.AddThemeStyleboxOverride("panel", new StyleBoxEmpty());
        var hands = _hands;
        hands.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        hands.GrowHorizontal = Control.GrowDirection.Begin; hands.GrowVertical = Control.GrowDirection.Begin;
        hands.OffsetRight = -16; hands.OffsetBottom = -16;
        root.AddChild(hands);
        _adultOnly.Add(hands);
        var hb = new HBoxContainer(); hb.AddThemeConstantOverride("separation", 14);
        hands.AddChild(hb);
        for (int i = 0; i < 2; i++)
        {
            var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 2);
            var seal = new HandSealIcon { CustomMinimumSize = new Vector2(64, 64), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
            var l = new Label { HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(150, 0), AutowrapMode = TextServer.AutowrapMode.WordSmart };
            l.AddThemeFontSizeOverride("font_size", 12);
            v.AddChild(seal); v.AddChild(l);
            hb.AddChild(v);
            _handSeals[i] = seal; _handLabels[i] = l;
        }

        _fps = new Label { Visible = false };
        _fps.AddThemeFontSizeOverride("font_size", 16);
        _fps.AddThemeColorOverride("font_outline_color", Colors.Black);
        _fps.AddThemeConstantOverride("outline_size", 5);
        _fps.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        _fps.GrowHorizontal = Control.GrowDirection.Begin;
        _fps.OffsetRight = -16; _fps.OffsetTop = 12;
        root.AddChild(_fps);

        // ---- crosshair ----
        _crosshair = new Label { Text = "+", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        _crosshair.AddThemeFontSizeOverride("font_size", 28);
        _crosshair.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _crosshair.GrowHorizontal = Control.GrowDirection.Both; _crosshair.GrowVertical = Control.GrowDirection.Both;
        root.AddChild(_crosshair);

        // ---- message top-center ----
        _msg = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _msg.AddThemeFontSizeOverride("font_size", 18);
        _msg.AddThemeColorOverride("font_outline_color", Colors.Black);
        _msg.AddThemeConstantOverride("outline_size", 6);
        _msg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _msg.GrowHorizontal = Control.GrowDirection.Both;
        _msg.OffsetTop = 24;
        root.AddChild(_msg);
        _metal = new Label { Name = "MetalReadout", HorizontalAlignment = HorizontalAlignment.Center };
        _metal.AddThemeFontSizeOverride("font_size", 20);
        _metal.AddThemeColorOverride("font_color", new Color(0.75f, 0.88f, 1f));
        _metal.AddThemeColorOverride("font_outline_color", Colors.Black);
        _metal.AddThemeConstantOverride("outline_size", 6);
        _metal.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterBottom);
        _metal.GrowHorizontal = Control.GrowDirection.Both;
        _metal.OffsetTop = -64;
        _metal.OffsetBottom = -28;
        root.AddChild(_metal);
        // ---- v5.2 Prologue status under the message ----
        _prologue = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _prologue.AddThemeFontSizeOverride("font_size", 15);
        _prologue.AddThemeColorOverride("font_outline_color", Colors.Black);
        _prologue.AddThemeConstantOverride("outline_size", 5);
        _prologue.Modulate = new Color(0.55f, 0.95f, 0.7f);
        _prologue.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        _prologue.GrowHorizontal = Control.GrowDirection.Both;
        _prologue.OffsetTop = 52;
        root.AddChild(_prologue);
        BuildFestivalUi(root);

        // ---- controls hint bottom-left (above selector) ----
        _help = new Label { Text = Help, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _help.AddThemeFontSizeOverride("font_size", 13);
        _help.AddThemeColorOverride("font_outline_color", Colors.Black);
        _help.AddThemeConstantOverride("outline_size", 4);
        _help.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomLeft);
        _help.GrowVertical = Control.GrowDirection.Begin;
        _help.OffsetLeft = 16; _help.OffsetBottom = -150;
        // a dim backing panel so the cheat-sheet reads as a panel at the side, not text across the play view
        _help.AddThemeStyleboxOverride("normal", new StyleBoxFlat
        {
            BgColor = new Color(0.04f, 0.05f, 0.08f, 0.62f),
            CornerRadiusTopLeft = 6,
            CornerRadiusTopRight = 6,
            CornerRadiusBottomLeft = 6,
            CornerRadiusBottomRight = 6,
            ContentMarginLeft = 10,
            ContentMarginRight = 10,
            ContentMarginTop = 6,
            ContentMarginBottom = 6,
        });
        _help.AddThemeColorOverride("font_color", new Color(0.92f, 0.92f, 0.88f));
        root.AddChild(_help);
        GetViewport().SizeChanged += ApplyHudScale;
        AccessOptions.Changed += ApplyHudScale;   // menus overhaul 12/11: Settings > INTERFACE > HUD size
        GameOptions.Changed += ApplyHudScale;
        TreeExiting += () => { AccessOptions.Changed -= ApplyHudScale; GameOptions.Changed -= ApplyHudScale; };
        Callable.From(ApplyHudScale).CallDeferred();

        // ---- overload telegraph: screen-edge vignette ----
        Vignette = new OverloadVignette();
        root.AddChild(Vignette);
        Arcs = new HudArcs();   // camera and HUD lane 12/16: wordless hurt-direction and off-screen threat arcs
        root.AddChild(Arcs);
        Arcs.Bind(_p);

        // ---- Luminous careless-flare price: the caster's own sight dims ----
        _frostFog = new ColorRect { Color = new Color(0.82f, 0.92f, 1f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _frostFog.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(_frostFog);
        _sightDim = new ColorRect { Color = new Color(0, 0, 0, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        _sightDim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(_sightDim);
        _whiteFlash = new ColorRect { Color = new Color(1, 1, 1, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        _whiteFlash.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(_whiteFlash);

        // ---- radial polarity wheel (hold R) ----
        Picker = new PolarityPicker();
        root.AddChild(Picker);
        Hotkeys = new HotkeyRadial { Name = "HotkeyRadial" };
        root.AddChild(Hotkeys);
        Inventory = new InventoryPanel();
        root.AddChild(Inventory);
        GroundBars();   // v10 grounded look: slim wordless bars, feathered hand cards
        // menus pass 2 (12/11): the player can move these (Settings > INTERFACE > MOVE HUD PIECES)
        HudHolder.Wrap(_vitals, "vitals"); HudHolder.Wrap(_hands, "hands"); HudHolder.Wrap(_msg, "messages");
    }

    static PanelContainer Panel(Vector2 pos)
    {
        var pc = new PanelContainer { Position = pos };
        if (UiKit.Floating) { pc.AddThemeStyleboxOverride("panel", UiKit.Feather()); return pc; }   // v10 polish: a feather, not a box
        var sb = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.5f) };
        sb.SetContentMarginAll(10);
        pc.AddThemeStyleboxOverride("panel", sb);
        return pc;
    }

    static Label Title(string t)
    {
        var l = new Label { Text = t };
        l.AddThemeFontSizeOverride("font_size", 14);
        l.Modulate = new Color(0.7f, 0.9f, 1f);
        return l;
    }

    static void PaintCharge(ProgressBar bar, Label value, float fraction, string caption, Color fill)
    {
        SetBar(bar, value, fraction * 100f, 100f, caption);
        ((StyleBoxFlat)bar.GetThemeStylebox("fill")).BgColor = fill;
    }

    static (ProgressBar, Label) Bar(Container parent, string name, Color c)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        var l = new Label { Text = name, CustomMinimumSize = new Vector2(76, 0) };
        var bar = new ProgressBar { CustomMinimumSize = new Vector2(200, 16), ShowPercentage = false, MinValue = 0, MaxValue = 100 };
        bar.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = c });
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(0.15f, 0.15f, 0.15f, 0.8f) });
        UiKit.DressBar(bar);   // v9 UI art pass: Workshop brass rim and light bands over the bar
        var v = new Label { CustomMinimumSize = new Vector2(120, 0) };
        v.AddThemeFontSizeOverride("font_size", 13);
        row.AddChild(l); row.AddChild(bar); row.AddChild(v);
        parent.AddChild(row);
        return (bar, v);
    }

    readonly System.Collections.Generic.List<Control> _adultOnly = new();
    /// <summary>v5.5: false while the kid plays (adult vitals, pairs, hands, stance hidden).</summary>
    public bool AdultGearVisible => _adultOnly.Count > 0 && _adultOnly[0].Visible;
    public float ChargeLeftShown => (float)_chargeL.Value;
    public float ChargeRightShown => (float)_chargeR.Value;
    public float ChargeBothShown => (float)_chargeBoth.Value;
    public float FrostFogAlpha { get; private set; }
    public Color ChargeLeftFill => ((StyleBoxFlat)_chargeL.GetThemeStylebox("fill")).BgColor;
    public Color ChargeRightFill => ((StyleBoxFlat)_chargeR.GetThemeStylebox("fill")).BgColor;
    public Color ChargeBothFill => ((StyleBoxFlat)_chargeBoth.GetThemeStylebox("fill")).BgColor;
    public string ChargeRowNames => $"{RowName(_chargeL)}/{RowName(_chargeR)}/{RowName(_chargeBoth)}";
    static string RowName(ProgressBar bar) => bar?.GetParent()?.GetChild(0) is Label l ? l.Text : "";
    /// <summary>v6: the seal / overload rows are shown (only with FeatureFlags.OverloadSeal).</summary>
    public bool OverloadRowsVisible => (_seal?.GetParent() as Control)?.Visible == true || (_over?.GetParent() as Control)?.Visible == true;
    /// <summary>Whether that vital's row is on screen. Names match the labels: Health, Ramiris, Magazine, Overload, Embodied, Body temp.</summary>
    public bool VitalRowVisible(string name)
    {
        Control Row(ProgressBar bar) => bar?.GetParent() as Control;
        return name switch
        {
            "Health" => Row(_hp)?.Visible == true,
            "Ramiri" or "Ramiris" => Row(_energy)?.Visible == true,
            "Magazine" => Row(_mag)?.Visible == true,
            "Overload" => Row(_over)?.Visible == true,
            "Embodied" => Row(_emb)?.Visible == true,
            "Body temp" => Row(_temp)?.Visible == true,
            _ => false,
        };
    }
    public bool EmbodiedNameVisible => _embName?.Visible == true;
    public bool ChargeRowVisible => _chargeL?.GetParent() is Control row && row.Visible;

    public override void _Process(double delta)
    {
        if (_p == null) return;
        var title = Remiris.Core.GameTitle.Hud;
        if (_titleLabel != null && _titleLabel.Text != title) _titleLabel.Text = title;
        if (GetWindow() is Window win && win.Title != Remiris.Core.GameTitle.Window) win.Title = Remiris.Core.GameTitle.Window;
        ApplyHudScale();
        UpdateV6Ui((float)delta);   // v6 HUD v3.3.1 layer
        foreach (var ao in _adultOnly)
        {
            bool want = !_p.ChildMode && (FeatureFlags.OverloadSeal || (ao != _seal.GetParent() && ao != _over.GetParent()));   // v6: overload seal OFF (WB-G4b)
            if (ao == _polRow) want &= CardsShown;   // UI rework 12/10 (Oriid): the LEFT / GRIP / RIGHT cards are debug HUD only
            if (ao.Visible != want) ao.Visible = want;
        }
        ApplySplitRows();
        var e = _p.Energy;
        SetBar(_hp, _hpV, _p.Health.Current, _p.Health.MaxHealth, $"{_p.Health.Current:0}/{_p.Health.MaxHealth:0}");
        SetBar(_stam, _stamV, _p.Stamina.Current, _p.Stamina.Max, $"{_p.Stamina.Current:0}/{_p.Stamina.Max:0}");
        // Sprint, dodge and swings no longer spend stamina (Oriid 11/30). The bar stays hidden (Duke, 12/02).
        // Heat, sludge, carry weight and Long Breath still use the pool.
        if (_stam.GetParent() is Control stamRow) stamRow.Visible = false;
        bool noPower = Remiris.Story.Labyrinths.Gating && Remiris.Story.Labyrinths.ClearedCount == 0;
        if (_energy.GetParent() is Control energyRow && energyRow.Visible == noPower) energyRow.Visible = !noPower;
        // Slice lock H: no floating bars. The rows stay in the tree so the switch can show them again.
        if (HideVitals)
        {
            void HideRow(ProgressBar bar) { if (bar?.GetParent() is Control row) row.Visible = false; }
            HideRow(_hp); HideRow(_energy); HideRow(_mag); HideRow(_over); HideRow(_emb); HideRow(_temp);
            if (_embName != null) _embName.Visible = false;
            if (_seal?.GetParent() is Control sealRow) sealRow.Visible = false;
        }
        float regenPct = Remiris.Tuning.LiveTuning.Get("ramiris.regen_percent", Constants.RamirisRegenPercent);
        SetBar(_energy, _energyV, e.Energy, e.MaxEnergy, $"{e.Energy:0}/{e.MaxEnergy:0}  +{regenPct:0}%/s");
        TickGrounded((float)GetProcessDeltaTime());
        TickMarks((float)GetProcessDeltaTime());   // UI rework 12/10: hand marks, prompt line, quiet under cards and pages
        SetBar(_mag, _magV, e.MagazineInstalled ? e.MagazineCharge : 0, e.MagazineCapacity,
            e.MagazineInstalled ? $"{e.MagazinePolarity} {e.MagazineCharge:0}/{e.MagazineCapacity:0}  x{e.SpareMagazines} spare" : "none installed");
        SetBar(_over, _overV, e.Overload, Constants.OverloadExploding, $"{e.Overload:0}  {e.State}");
        var overFill = (StyleBoxFlat)_over.GetThemeStylebox("fill");
        overFill.BgColor = PolarityVisuals.Overload(e.State);
        Vignette.Drive(e.State, (float)delta);
        if (_seal.Energy == null) { _seal.Energy = e; _seal.ScreenFlash = _whiteFlash; }
        _sealLabel.Text = e.State switch
        {
            OverloadState.Safe => "Seal steady",
            OverloadState.Warning => "WARNING - seal rim flickers, hairline crack",
            OverloadState.Critical => "CRITICAL - seal spins, cracks spread",
            _ => "EXPLODING - seal shatters, field dumps into the area",
        };
        _sealLabel.Modulate = PolarityVisuals.Overload(e.State);
        var c = _p.Caster;
        float left = c.ChargeFor(Hand.Left);
        float right = c.ChargeFor(Hand.Right);
        float both = (left + right) * 0.5f;
        var leftCol = PolarityVisuals.Hud(c.CastPower(Hand.Left));
        var rightCol = PolarityVisuals.Hud(c.CastPower(Hand.Right));
        PaintCharge(_chargeL, _chargeLV, left, c.IsChargingHand(Hand.Left) ? $"L {Elements.Verb(c.CastPower(Hand.Left)).ToUpperInvariant()} {left * 100f:0}%" : "-", leftCol);
        PaintCharge(_chargeR, _chargeRV, right, c.IsChargingHand(Hand.Right) ? $"R {Elements.Verb(c.CastPower(Hand.Right)).ToUpperInvariant()} {right * 100f:0}%" : "-", rightCol);
        PaintCharge(_chargeBoth, _chargeBothV, both, c.IsCharging ? $"BOTH {both * 100f:0}%" : "-", leftCol.Lerp(rightCol, 0.5f));
        ((StyleBoxFlat)_mag.GetThemeStylebox("fill")).BgColor = PolarityVisuals.Color(e.MagazinePolarity);
        if (e.MagazineInstalled) _magV.Text = $"{Elements.Name(e.MagazinePolarity)} {e.MagazineCharge:0}/{e.MagazineCapacity:0}  x{e.SpareMagazines} spare";

        var em = _p.Embodied;
        SetBar(_emb, _embV, em.Active ? em.Remaining : 0f, Mathf.Max(0.01f, em.Duration),
            em.Active ? (DebugSettings.InfiniteEmbodied ? "infinite" : $"{em.Remaining:0.0}s / {em.Duration:0}s") : $"F: {LiveTuning.EmbodiedEnergyCost:0} energy");
        ((StyleBoxFlat)_emb.GetThemeStylebox("fill")).BgColor = em.Active ? em.AuraColor : PolarityVisuals.SealGold;
        _embName.Text = em.Active ? $"EMBODIED {em.BuffName}{(em.Overlapping ? $"  + {Elements.Name(em.Previous)} fading {em.OverlapRemaining:0.0}s" : "")}{(em.Lingering ? "  (fading)" : "")}: {em.BuffSummary}" : $"Embodied ready: {Elements.Name(c.Selected)} - {ElementAbilities.EmbodiedOf(c.Selected)?.Name}";
        _embName.Modulate = em.Active ? em.AuraColor.Lightened(0.3f) : new Color(0.75f, 0.75f, 0.75f);

        var bt = _p.Temperature;
        if (bt != null)
        {
            _temp.MinValue = Constants.BodyTempMin;
            SetBar(_temp, _tempV, bt.Value, Constants.BodyTempMax, $"{bt.Value:0.0} C {bt.Status}{(bt.Zone != null ? (bt.Zone.Hot ? "  [HOT zone]" : "  [COLD zone]") : "")}{(bt.Warming ? "  aura warms" : "")}  PROTOTYPE");
            ((StyleBoxFlat)_temp.GetThemeStylebox("fill")).BgColor = bt.Cold ? PolarityVisuals.Color(Polarity.Kinetic) : bt.Hot ? PolarityVisuals.Color(Polarity.Thermal) : new Color(0.6f, 0.75f, 0.6f);
        }
        if (_motion != null)
        {
            var pos = _p.MotionPosition;
            var vel = _p.MotionVelocity;
            var acc = _p.MotionAcceleration;
            _motion.Text = $"Pos {pos.X,7:0.00} {pos.Y,7:0.00} {pos.Z,7:0.00} m\nVel {vel.X,7:0.00} {vel.Y,7:0.00} {vel.Z,7:0.00} m/s\nAcc {acc.X,7:0.00} {acc.Y,7:0.00} {acc.Z,7:0.00} m/s²";
        }

        var cb = _p.Combat;
        var prof = cb.Profile;
        _stance.Text = $"Grip: {cb.GripLabel}{(_p.IsBlocking ? "  BLOCK" : "")}  [{cb.Phase}]  dmg {cb.BaseDamage * prof.DamageMult * cb.Efficiency * (cb.ExtraDamageMult?.Invoke() ?? 1f):0} (eff x{cb.Efficiency:0.00})  swing {prof.SwingDuration * cb.SwingTimeMult * WeaponEfficiency.TimeMult(cb.Efficiency):0.00}s  stam {prof.StaminaCost:0}" +
                       (cb.LightCharging ? $"  LIGHT CHARGE {cb.LightCharge:P0} (x{StanceCombat.LightMultFor(cb.LightCharge):0.00})" : "") +
                       (cb.MaulCharging ? $"  HEAVY CHARGE {cb.MaulCharge:P0} (x{StanceCombat.HeavyMultFor(cb.MaulCharge):0.00})" : cb.CurrentMaulSwing != StanceCombat.MaulSwing.None ? $"  {cb.CurrentMaulSwing} {cb.LastMaulDirection}" : "") +
                       $"\nR: {Elements.Label(c.SelectedFor(Hand.Right))}   L: {Elements.Label(c.SelectedFor(Hand.Left))}   primary {(c.PrimaryHand == Hand.Left ? "L" : "R")}   Weapon: {cb.WeaponName}";
        var m = _p.Movement;
        _state.Text = $"Move: {m.State}{(m.IsClimbing ? " climb" : "")}{(m.IsRunningUp ? " RUN-UP" : "")}{(m.IsProne ? " PRONE" : m.IsCrouching ? " crouch" : "")}{(m.IsDodging ? " DODGE" : "")}{(m.IsSprinting ? " sprint" : m.SprintBlend > 0f ? " sprint (easing)" : m.SprintLatch.Latched ? " sprint armed" : "")}{(m.JumpBoosting ? " high-jump" : "")}  {m.HorizontalSpeed:0.0} m/s" +
                      (_p.Lock != null && _p.Lock.Locked && GodotObject.IsInstanceValid(_p.Lock.Target) ? $"  LOCK {_p.Lock.Target.Name} {_p.Lock.Target.GlobalPosition.DistanceTo(_p.GlobalPosition):0} m" : "") +
                      (_p.Concealed ? "  IN MIST (hidden)" : "") +
                      (_p.ChildMode ? $"  CHILD{(_p.Hidden ? " HIDDEN" : "")} noise {_p.NoiseRadius:0}m" : "") +
                      (m.State == MoveState.WallRun && !m.UnlimitedWallRun ? $"  wall-run {m.WallRunTimeLeft:0.0}s" : m.State == MoveState.WallRun ? "  wall-run (unlimited)" : "") +
                      (c.OperatorGravityMult > 1.001f ? $"  HEAVY x{c.OperatorGravityMult:0.00} (hill)" : "") +
                      (DebugSettings.GodmodePreset ? "  DEBUG GODMODE" : "") + (DebugSettings.GodMode ? "  GOD" : "") + (DebugSettings.Noclip ? "  NOCLIP" : "") + (DebugSettings.UnlimitedPowers ? "  UNLIMITED" : "") +
                      (!Mathf.IsEqualApprox(DebugSettings.TimeScale, 1f) ? $"  time x{DebugSettings.TimeScale:0.##}" : "");

        // v5.7 (Oriid final): no power sets. Panels = LEFT hand slot | grip + guard (Offense / Defense) | RIGHT hand slot
        for (int i = 0; i < 3; i++)
        {
            if (i == 1)
            {
                bool def = _p.IsBlocking;   // v6 (Oriid t75u): no Offense / Defense stance - holding RB / Ctrl to block IS the defense
                var gc = def ? new Color(0.35f, 0.65f, 1f) : new Color(1f, 0.55f, 0.25f);
                _pairStyles[i].BorderColor = gc;
                _pairStyles[i].BgColor = new Color(gc * 0.35f, 0.75f);
                _pairTitles[i].Text = $"{(def ? "BLOCK" : "GRIP")}{(_p.InCombat ? "  ·  IN COMBAT" : "")}";
                if (_pairStrips[i] != null && _pairStrips[i].GetChildCount() == 2) { ((ColorRect)_pairStrips[i].GetChild(0)).Color = gc; ((ColorRect)_pairStrips[i].GetChild(1)).Color = gc; }
                _pairLabels[i].Text = $"{cb.GripLabel}{(def ? "  ·  GUARD UP" : "")}\n{(def ? (DebugSettings.DebugHud ? "dmg taken x" + Constants.DefenseBlockMult.ToString("0.00") + "  ·  " : "") : "hold " + Remiris.Story.CombatPrompts.ChipText(Remiris.Platform.InputGlyphs.For(Remiris.Core.InputActions.Stealth, Remiris.Story.CombatPrompts.FamilyNow())) + " = block  ·  ")}{CastMap.Summary(c.SelectedFor(Hand.Left), c.SelectedFor(Hand.Right))}";
                _pairLabels[i].Modulate = Colors.White;
                continue;
            }
            var h = i == 0 ? Hand.Left : Hand.Right;
            var col = _p.HandSlotColor(h);
            _pairStyles[i].BorderColor = col;
            _pairStyles[i].BgColor = new Color(col * 0.3f, 0.7f);
            _pairTitles[i].Text = h == Hand.Left ? $"LEFT  ·  {_p.Prompt(InputActions.HandLeft)}" : $"RIGHT  ·  {_p.Prompt(InputActions.HandRight)}";
            if (_pairStrips[i] != null && _pairStrips[i].GetChildCount() == 2) { ((ColorRect)_pairStrips[i].GetChild(0)).Color = col; ((ColorRect)_pairStrips[i].GetChild(1)).Color = col; }
            _pairLabels[i].Text = _p.HandSlotText(h);
            _pairLabels[i].Modulate = Colors.White;
        }

        for (int i = 0; i < 2; i++)
        {
            var h = (Hand)i;
            var item = _p.HeldIn(h);
            bool focus = _p.HandCanCast(h);   // v5.7: powers always equipped; the left power is live while no weapon is drawn
            var el = c.SelectedFor(h);
            _handSeals[i].Set(focus ? PolarityVisuals.Hud(el) : new Color(0.45f, 0.45f, 0.45f), focus, c.IsChargingHand(h) ? c.ChargeFor(h) : 0f,
                focus ? Elements.Name(el).Substring(0, 1) : item != null ? "W" : "-");
            bool two = _p.Inventory?.TwoHandedEquipped == true;
            string what = item == null ? (focus ? "power" : "(empty)") : item.Def.Name + (two && item.Def.Category == Remiris.Items.ItemCategory.Weapon ? " (2H)" : "") + (item.Count > 1 ? $" x{item.Count}" : "");
            string tc = _p.Caster != null && _p.Caster.TwinCastActive ? "  TC" : _p.Inventory.TwoHandedEquipped ? "  2H" : "";
            _handLabels[i].Text = $"{(h == Hand.Left ? "LEFT  " : "RIGHT  ")}{_p.Prompt(PlayerController.ActionOf(h))}{tc}\n{what}\n{_p.HandActionText(h)}";
            _handLabels[i].Modulate = focus ? PolarityVisuals.Hud(el).Lightened(0.35f) : Colors.White;
        }
        if (c.LastDual.Length > 0 && _p.LastMessageAge < 0.05f) { }

        _fps.Visible = DebugSettings.ShowFps;
        if (_fps.Visible) _fps.Text = $"{Engine.GetFramesPerSecond():0} FPS";
        _sightDim.Color = new Color(0, 0, 0, Mathf.Clamp(c.SightPenalty / LiveTuning.CarelessSightPenalty, 0f, 1f) * 0.75f);
        float fog = Remiris.Field.FrostMist.FogAlpha(_p.GlobalPosition + Vector3.Up * 1.4f);
        FrostFogAlpha = fog;
        if (_frostFog != null) _frostFog.Color = new Color(0.82f, 0.92f, 1f, fog);
        _msg.Text = _p.LastMessageAge < 3f ? _p.LastMessage : "";
        if (_metal != null) _metal.Text = _p.Caster?.DetectorText ?? "";
        _prologue.Text = "";
        UpdateFestivalUi((float)GetProcessDeltaTime());
        _help.Visible = _p.HelpVisible && !(_p.TuningOpen || _p.DebugMenuOpen || _p.InventoryOpen || _p.SettingsOpen) && !Remiris.Story.StoryUi.AnyOpen; if (_help.Visible) _help.Text = Help;   // v5.7: per device. Hidden under the F2 / F3 / F4 / inventory panels.
        var aimHand = c.IsChargingHand(Hand.Right) ? Hand.Right : Hand.Left;
        var cross = c.IsCharging ? PolarityVisuals.Color(c.CastPower(aimHand)) : Colors.White;
        // camera and HUD lane 12/16 (quiet rule): in calm the aim mark steps back to a faint dot of itself; a fight, a charge
        // or either hand held brings it straight back
        bool aimBusy = !GroundedNow || _calm <= CalmFade || Input.IsActionPressed(InputActions.HandLeft) || Input.IsActionPressed(InputActions.HandRight);
        _crossA = Mathf.MoveToward(_crossA, aimBusy ? 1f : Constants.HudReticleCalmAlpha, (aimBusy ? 8f : 1.2f) * (float)delta);
        cross.A = _crossA;
        _crosshair.Modulate = cross;
    }

    // ---------------------------------------------------------------- v5.3 Festival run: hit pips, text cards, hit flash
    public HitPips Pips { get; private set; }
    Label _pipLabel, _cardTitle, _cardBody;
    PanelContainer _card;
    ColorRect _hitFlash;
    int _lastHits = -1;
    public string CardText => _card != null && _card.Visible ? _cardTitle.Text + "\n" + _cardBody.Text : "";
    public string PipText => Pips != null && Pips.Visible ? $"{Pips.Left}/{Pips.Max}" : "";
    public float HitFlash => _hitFlash?.Color.A ?? 0f;

    // ---- v5.4: skill check ring + cutscene letterbox / captions
    Control _root, _cine, _vitals;
    VBoxContainer _vitalsBox;
    HBoxContainer _polRow;
    PanelContainer _hands;
    public float HudScale { get; private set; } = 1f;
    public bool SplitLayout { get; private set; }
    public bool DebugLinesVisible { get; private set; } = true;

    /// <summary>A short or narrow viewport. 1280×720 stays full.</summary>
    public static bool IsSplitLayout(Vector2 viewport)
    {
        if (viewport.X < 2f || viewport.Y < 2f) return false;
        return viewport.Y < Constants.HudSplitHeight || viewport.X < Constants.HudSplitWidth;
    }

    /// <summary>Debug lines (build, motion, grip, embodied, temperature) follow F9 in every layout.</summary>
    public static bool DebugLinesShown(Vector2 viewport, bool debugHud) => debugHud;

    /// <summary>On-screen height of the three thin bars, as a fraction of the viewport.</summary>
    public static float SplitVitalsFraction(Vector2 viewport)
    {
        float s = ScaleFor(viewport);
        float px = Constants.HudSplitMarginPx + 3f * Constants.HudSplitRowPx + 2f * Constants.HudSplitSepPx;
        return px * s / Mathf.Max(1f, viewport.Y);
    }

    /// <summary>Scale for the bottom cards. Split viewports stay under <see cref="Constants.HudSplitCardFraction"/>.</summary>
    public static float CardsScale(Vector2 viewport, float unscaledHeight)
    {
        float s = ScaleFor(viewport);
        if (!IsSplitLayout(viewport) || unscaledHeight < 1f) return s;
        float cap = viewport.Y * (Constants.HudSplitCardFraction - 0.01f) / unscaledHeight;
        return Mathf.Min(s, cap);
    }

    public float VitalsOnScreenFraction
    {
        get
        {
            var vp = GetViewport()?.GetVisibleRect().Size ?? Vector2.Zero;
            if (_vitals == null || vp.Y < 2f) return 0f;
            return _vitals.GetGlobalRect().Size.Y / vp.Y;
        }
    }

    public float CardsOnScreenFraction
    {
        get
        {
            var vp = GetViewport()?.GetVisibleRect().Size ?? Vector2.Zero;
            if (_polRow == null || vp.Y < 2f) return 0f;
            return _polRow.GetGlobalRect().Size.Y / vp.Y;
        }
    }

    /// <summary>The top-left vitals panel (position readout and bars). Screenshot passes hide this panel only.</summary>
    bool _leftPanelHold;
    public bool LeftPanelVisible
    {
        get => _vitals == null || _vitals.Visible;
        set
        {
            _leftPanelHold = !value;
            if (_vitals != null) _vitals.Visible = value;
        }
    }

    /// <summary>Scale from the short side. Full-screen sizes keep the 0.62 floor and the card-width clamp. A split viewport uses a 0.5 floor.</summary>
    public static float ScaleFor(Vector2 viewport)
    {
        float h = viewport.Y < 2f ? Constants.HudRefHeight : viewport.Y;
        float w = viewport.X < 2f ? 1600f : viewport.X;
        float s = Mathf.Min(w, h) / Constants.HudRefHeight;
        if (!IsSplitLayout(viewport))
        {
            float cards = 780f * s;
            if (viewport.X > 2f && cards > viewport.X * 0.92f) s *= viewport.X * 0.92f / cards;
            return Mathf.Clamp(s, Constants.HudScaleMin, Constants.HudScaleMax);
        }
        return Mathf.Clamp(s, Constants.HudSplitScaleFloor, Constants.HudScaleMax);
    }

    void ApplyHudScale()
    {
        if (_root == null || _vitals == null) return;
        var vp = GetViewport().GetVisibleRect().Size;
        bool split = IsSplitLayout(vp);
        float s = ScaleFor(vp) * Mathf.Clamp(AccessOptions.HudSize, AccessOptions.HudSizeMin, AccessOptions.HudSizeMax);   // menus overhaul 12/11: the player's HUD size
        HudScale = s;
        SplitLayout = split;
        _vitals.PivotOffset = Vector2.Zero;
        _vitals.Scale = Vector2.One * s;
        _vitals.Position = new Vector2(16, 16) * s;
        if (_vitalsBox != null) _vitalsBox.AddThemeConstantOverride("separation", split ? (int)Constants.HudSplitSepPx : 4);
        if (_vitals.GetThemeStylebox("panel") is StyleBoxFlat panel)
            panel.SetContentMarginAll(split ? 4 : 10);
        SetRowThin(_hp, _hpV, split);
        SetRowThin(_stam, _stamV, split);
        SetRowThin(_energy, _energyV, split);
        if (_help != null)
        {
            _help.CustomMinimumSize = new Vector2(Mathf.Max(200f, vp.X * Constants.HelpPanelWidthFrac / s), 0);
            _help.PivotOffset = new Vector2(0, _help.Size.Y);
            _help.Scale = Vector2.One * s;
            _help.OffsetLeft = 16f * s;
            _help.OffsetBottom = -150f * s;
        }
        if (!split)
        {
            if (_polRow != null)
            {
                _polRow.PivotOffset = new Vector2(_polRow.Size.X * 0.5f, _polRow.Size.Y);
                _polRow.Scale = Vector2.One * s;
                _polRow.OffsetBottom = -12f * s;
            }
            if (_hands != null)
            {
                _hands.PivotOffset = _hands.Size;
                _hands.Scale = Vector2.One * s;
                _hands.OffsetRight = -(vp.X < 1100f ? 36f : 12f) * s;
                float lift = vp.Y <= 760f ? 120f : 20f;
                _hands.OffsetBottom = -(16f * s + lift);
            }
            float card = vp.X < 1100f ? Mathf.Clamp((vp.X / Mathf.Max(0.01f, s) - 40f) / 3f, 120f, 250f) : 250f;
            foreach (var pc in _pairPanels) if (pc != null) pc.CustomMinimumSize = new Vector2(card, 0);
            if (_msg != null)
            {
                _msg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
                _msg.GrowHorizontal = Control.GrowDirection.Both;
                _msg.OffsetLeft = 0f;
                _msg.OffsetRight = 0f;
                _msg.OffsetTop = 24f;
            }
        }
        else
        {
            float raw = Mathf.Max(48f, _polRow?.Size.Y ?? 70f);
            float cs = CardsScale(vp, raw);
            if (_polRow != null)
            {
                _polRow.PivotOffset = new Vector2(_polRow.Size.X * 0.5f, _polRow.Size.Y);
                _polRow.Scale = Vector2.One * cs;
                _polRow.OffsetBottom = -8f;
            }
            if (_hands != null)
            {
                _hands.PivotOffset = _hands.Size;
                _hands.Scale = Vector2.One * s;
                _hands.OffsetRight = -12f * s;
                _hands.OffsetBottom = -(8f * s + vp.Y * Constants.HudSplitCardFraction);
            }
            if (_msg != null)
            {
                _msg.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
                _msg.GrowHorizontal = Control.GrowDirection.Begin;
                _msg.OffsetLeft = -420f;
                _msg.OffsetRight = -12f;
                _msg.OffsetTop = 6f;
            }
            float card = Mathf.Clamp((vp.X / Mathf.Max(0.01f, cs) - 24f) / 3f, 90f, 220f);
            foreach (var pc in _pairPanels) if (pc != null) pc.CustomMinimumSize = new Vector2(card, 0);
        }
        if (_stance != null) _stance.CustomMinimumSize = new Vector2(Mathf.Clamp(vp.X / s - 48f, 220f, 640f), 0);
        if (_state != null) _state.CustomMinimumSize = new Vector2(Mathf.Clamp(vp.X / s - 48f, 220f, 640f), 0);
    }

    static void SetRowThin(ProgressBar bar, Label value, bool thin)
    {
        if (bar == null) return;
        bar.CustomMinimumSize = thin ? new Vector2(110, 6) : new Vector2(200, 16);
        if (bar.GetParent() is HBoxContainer row && row.GetChild(0) is Label name)
        {
            if (thin) name.AddThemeFontSizeOverride("font_size", 11);
            else name.RemoveThemeFontSizeOverride("font_size");
        }
        if (value != null) value.Visible = !thin;
    }

    void ApplySplitRows()
    {
        var vp = GetViewport().GetVisibleRect().Size;
        bool show = DebugLinesShown(vp, DebugSettings.DebugHud);
        DebugLinesVisible = show;
        void Row(Control c, bool on)
        {
            if (c != null && c.Visible != on) c.Visible = on;
        }
        Row(_titleLabel, show);
        Row(_motion, show);
        Row(_state, show);
        bool adult = _p != null && !_p.ChildMode;
        Row(_stance, show && adult);
        Row(_embName, show && adult);
        Row(_mag?.GetParent() as Control, show && adult);
        Row(_over?.GetParent() as Control, show && adult && FeatureFlags.OverloadSeal);
        Row(_chargeL?.GetParent() as Control, show && adult);
        Row(_chargeR?.GetParent() as Control, show && adult);
        Row(_chargeBoth?.GetParent() as Control, show && adult);
        Row(_emb?.GetParent() as Control, show && adult);
        Row(_temp?.GetParent() as Control, show && adult);
        Row(_seal?.GetParent() as Control, show && adult && FeatureFlags.OverloadSeal);
        _vitals.ResetSize();
    }
    ColorRect _barTop, _barBottom;
    Label _caption, _skipHint;
    public SkillCheckRing Skill { get; private set; }
    public bool LetterboxVisible => _cine != null && _cine.Visible;
    public string CaptionText => LetterboxVisible ? _caption.Text : "";
    public bool MainHudVisible => _root?.Visible ?? false;

    void BuildCinematicUi()
    {
        _cine = new Control { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _cine.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_cine);
        _barTop = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
        _barTop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide); _barTop.OffsetBottom = 90;
        _cine.AddChild(_barTop);
        _barBottom = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
        _barBottom.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide); _barBottom.OffsetTop = -110;
        _cine.AddChild(_barBottom);
        _caption = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        _caption.AddThemeFontSizeOverride("font_size", 26);
        _caption.Modulate = new Color(1f, 0.92f, 0.75f);
        _caption.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide); _caption.OffsetTop = -100; _caption.OffsetBottom = -30;
        _cine.AddChild(_caption);
        _skipHint = new Label { Text = "E  skip", HorizontalAlignment = HorizontalAlignment.Right };
        _skipHint.AddThemeFontSizeOverride("font_size", 14);
        _skipHint.Modulate = new Color(1, 1, 1, 0.6f);
        _skipHint.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight); _skipHint.OffsetLeft = -140; _skipHint.OffsetRight = -24; _skipHint.OffsetTop = -34; _skipHint.OffsetBottom = -12;
        _cine.AddChild(_skipHint);
        Keys.Bind(_skipHint, () => $"{Keys.Chip(Remiris.Core.InputActions.Use)}  skip");   // UI rework 12/10
    }

    void BuildFestivalUi(Control root)
    {
        Skill = new SkillCheckRing { Visible = false, CustomMinimumSize = new Vector2(240, 270), MouseFilter = Control.MouseFilterEnum.Ignore };
        Skill.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        Skill.OffsetLeft = -120; Skill.OffsetRight = 120; Skill.OffsetTop = -40; Skill.OffsetBottom = 230;
        root.AddChild(Skill);
        CallDeferred(MethodName.BuildCinematicUi);
        BuildV55Ui(root);
        _hitFlash = new ColorRect { Color = new Color(0.8f, 0.05f, 0.05f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        _hitFlash.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(_hitFlash);
        Pips = new HitPips { Visible = false, CustomMinimumSize = new Vector2(150, 44) };
        Pips.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
        Pips.OffsetTop = 80; Pips.OffsetLeft = -75; Pips.OffsetRight = 75; Pips.OffsetBottom = 120;
        root.AddChild(Pips);
        _card = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        var sb = new StyleBoxFlat { BgColor = new Color(0.04f, 0.03f, 0.05f, 0.82f), BorderColor = new Color(0.86f, 0.72f, 0.47f), ContentMarginLeft = 28, ContentMarginRight = 28, ContentMarginTop = 16, ContentMarginBottom = 18 };
        sb.SetBorderWidthAll(2); sb.SetCornerRadiusAll(6);
        _card.AddThemeStyleboxOverride("panel", sb);
        _card.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _card.GrowHorizontal = Control.GrowDirection.Both; _card.GrowVertical = Control.GrowDirection.Both;
        _card.OffsetTop = -190; _card.OffsetBottom = -60;
        var vb = new VBoxContainer();
        _cardTitle = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _cardTitle.AddThemeFontSizeOverride("font_size", 34);
        _cardTitle.Modulate = new Color(1f, 0.88f, 0.6f);
        _cardBody = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _cardBody.AddThemeFontSizeOverride("font_size", 17);
        vb.AddChild(_cardTitle); vb.AddChild(_cardBody);
        _card.AddChild(vb);
        root.AddChild(_card);
    }

    /// <summary>v10 recenter: the old plaza Festival run's hits pips, grab skill check, cutscene bars and cards went with
    /// that run (PrologueDirector). The Festival course and the campaign use the main HUD.</summary>
    void UpdateFestivalUi(float d)
    {
        Pips.Visible = false;
        if (_cine != null) _cine.Visible = false;
        if (_root != null) _root.Visible = true;
        Skill.Visible = false;
        _card.Visible = false; _lastHits = -1;
        _hitFlash.Color = _hitFlash.Color with { A = Mathf.Max(0f, _hitFlash.Color.A - d * 1.2f) };
        UpdateV55Ui(d);
        UpdateV56Ui(d);
    }

    static void SetBar(ProgressBar b, Label v, float val, float max, string text)
    {
        b.MaxValue = max; b.Value = val; v.Text = text;
    }
}

/// <summary>v5: a small hand icon. Charge progress lives on the world magic circle (RuneSeal), not here.</summary>
public partial class HandSealIcon : Control
{
    public Color Color { get; private set; } = Colors.Gray;
    public bool Live { get; private set; }
    public float Charge { get; private set; }
    public string Glyph { get; private set; } = "";
    public void Set(Color c, bool live, float charge, string glyph)
    {
        if (c == Color && live == Live && Mathf.IsEqualApprox(charge, Charge) && glyph == Glyph) return;
        Color = c; Live = live; Charge = charge; Glyph = glyph; QueueRedraw();
    }
    public override void _Draw()
    {
        var c = Size / 2f; float r = Mathf.Min(Size.X, Size.Y) / 2f - 4f;
        DrawCircle(c, r, new Color(0, 0, 0, 0.55f));
        DrawArc(c, r, 0, Mathf.Tau, 48, Live ? Color : new Color(Color, 0.5f), 3f);
        DrawArc(c, r * 0.72f, 0, Mathf.Tau, 6, new Color(PolarityVisuals.SealGold, Live ? 0.8f : 0.3f), 1.5f);
        DrawString(ThemeDB.FallbackFont, c + new Vector2(-20, 7), Glyph, HorizontalAlignment.Center, 40, 20, Live ? Color.Lightened(0.3f) : Colors.Gray);
    }
}

/// <summary>v5.3: the child's hits as pips (filled = left, hollow = lost). Blinks while invulnerable, orange while grabbed.</summary>
public partial class HitPips : Control
{
    public int Left { get; private set; } = 3;
    public int Max { get; private set; } = 3;
    bool _inv, _grab; float _t;
    public bool Corrupted;
    public void Set(int left, int max, bool invulnerable, bool grabbed)
    {
        _t += (float)GetProcessDeltaTime();
        Left = left; Max = max; _inv = invulnerable; _grab = grabbed; QueueRedraw();
    }
    static Texture2D _full, _empty;
    public override void _Draw()
    {
        // v5.6: Framer's HUD v3.1 hit pips (full / empty); grabbed = orange tint, invulnerable = blink
        _full ??= UiKit.Tex("res://textures/hud/hud_hitpip_full.png"); _empty ??= UiKit.Tex("res://textures/hud/hud_hitpip_empty.png");
        float sz = 40f, gap = 44f;
        float x0 = Size.X / 2f - gap * (Max - 1) / 2f;
        for (int i = 0; i < Max; i++)
        {
            var c = new Vector2(x0 + i * gap, Size.Y / 2f + 2f);
            bool full = i < Left;
            var tint = _grab ? new Color(1f, 0.7f, 0.35f) : Colors.White;
            if (_inv && full && Mathf.PosMod(_t, 0.2f) < 0.1f) tint = new Color(1.6f, 1.6f, 1.6f);
            var tex = full ? _full : _empty;
            if (tex != null) DrawTextureRect(tex, new Rect2(c - Vector2.One * sz / 2f, Vector2.One * sz), false, tint);
            else { if (full) DrawCircle(c, 13f, new Color(0.92f, 0.2f, 0.22f)); DrawArc(c, 13f, 0, Mathf.Tau, 32, Colors.Gray, 2.5f); }
        }
    }
}

/// <summary>v5.4 Dead-by-Daylight style skill check: a needle sweeps once round a ring; press F (Embodiment) in the white zone.</summary>
public partial class SkillCheckRing : Control
{
    public float Needle { get; private set; }
    public float ZoneStart { get; private set; }
    public float ZoneSize { get; private set; }
    bool _ready;
    public void Set(float needle, float zoneStart, float zoneSize, bool readying)
    {
        Needle = needle; ZoneStart = zoneStart; ZoneSize = zoneSize; _ready = readying; QueueRedraw();
    }
    static float Ang(float deg) => Mathf.DegToRad(deg - 90f);   // 0 deg = 12 o'clock, clockwise
    /// <summary>v5.6: which grab skill check this is ("STRIKE 1" first, "STRIKE 2" = the second chance after a miss).</summary>
    public int Attempt { get; set; } = 1;
    public string StrikeText => Attempt >= 2 ? "STRIKE 2  -  last chance" : "STRIKE 1";
    /// <summary>v5.6: false while LB / F is still held from before the check opened (edge-triggered - release, then press).</summary>
    public bool Armed { get; set; } = true;
    /// <summary>v5.6 HUD kit v3.2: the swappable key layer for the last-used device (F / LB / L1).</summary>
    public string KeyLayer => Remiris.Core.InputDevice.SkillKeyPath();
    public string KeyName => Remiris.Core.InputDevice.ButtonFor("escape", Remiris.Core.InputDevice.Current);
    public string HintText => _ready ? "GRABBED!  get ready..." : !Armed ? $"GRABBED!  release {KeyName}, then press it in the zone" : $"GRABBED!  press {KeyName} in the zone";
    static Texture2D _ring, _zone50, _zone80, _needle;
    public override void _Draw()
    {
        // v5.6: Framer's HUD v3.2 skill check layers (ring, zone from 12 o'clock rotated to the zone start, needle on its pivot,
        // then the key layer for the last-used device)
        _ring ??= UiKit.Tex("res://textures/hud/hud_skillcheck_layer_ring.png");
        _zone50 ??= UiKit.Tex("res://textures/hud/hud_skillcheck_layer_zone_harsh_50deg_from12oclock.png");
        _zone80 ??= UiKit.Tex("res://textures/hud/hud_skillcheck_layer_zone_easier_80deg_from12oclock.png");
        _needle ??= UiKit.Tex("res://textures/hud/hud_skillcheck_layer_needle_pivot_center.png");
        var key = UiKit.Tex(KeyLayer);
        var c = new Vector2(Size.X / 2f, 110f); float side = 200f;
        var tint = Attempt >= 2 ? new Color(1f, 0.75f, 0.7f) : Colors.White;
        if (_ring != null)
        {
            DrawTextureRect(_ring, new Rect2(c - Vector2.One * side / 2f, Vector2.One * side), false, tint);
            var zone = ZoneSize >= 65f ? _zone80 : _zone50;
            float zoneScale = ZoneSize / (ZoneSize >= 65f ? 80f : 50f);
            DrawSetTransform(c, Mathf.DegToRad(ZoneStart), Vector2.One);
            if (zone != null && Mathf.IsEqualApprox(zoneScale, 1f, 0.05f)) DrawTextureRect(zone, new Rect2(-Vector2.One * side / 2f, Vector2.One * side), false);
            else DrawArc(Vector2.Zero, side * 0.36f, Ang(0), Ang(ZoneSize), 24, Colors.White, 12f);
            DrawSetTransform(c, Mathf.DegToRad(Needle), Vector2.One);
            if (_needle != null) DrawTextureRect(_needle, new Rect2(-Vector2.One * side / 2f, Vector2.One * side), false);
            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
            if (key != null) DrawTextureRect(key, new Rect2(c - Vector2.One * side / 2f, Vector2.One * side), false, Armed ? Colors.White : new Color(1, 1, 1, 0.45f));
        }
        else
        {
            float r = 72f;
            DrawArc(c, r, 0, Mathf.Tau, 64, new Color(0.85f, 0.85f, 0.85f, 0.55f), 5f);
            DrawArc(c, r, Ang(ZoneStart), Ang(ZoneStart + ZoneSize), 24, Colors.White, 12f);
            DrawLine(c, c + new Vector2(Mathf.Cos(Ang(Needle)), Mathf.Sin(Ang(Needle))) * (r + 10f), new Color(1f, 0.2f, 0.15f), 4f);
        }
        DrawString(ThemeDB.FallbackFont, new Vector2(0, c.Y - side / 2f - 8f), StrikeText, HorizontalAlignment.Center, Size.X, 18, Attempt >= 2 ? new Color(1f, 0.4f, 0.3f) : new Color(1f, 0.85f, 0.55f));
        DrawString(ThemeDB.FallbackFont, new Vector2(0, c.Y + side / 2f + 26f), HintText,
            HorizontalAlignment.Center, Size.X, 18, new Color(1f, 0.6f, 0.25f));
    }
}
