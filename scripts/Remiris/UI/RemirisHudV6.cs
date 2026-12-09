using System.Collections.Generic;
using System.Linq;
using Godot;
using Remiris.Combat;
using Remiris.Core;
using Remiris.Field;
using Remiris.Items;
using Remiris.Shared;

namespace Remiris.UI;

/// <summary>
/// v6 HUD v3.3.1 integration (minus in-world health): contextual prompts only when relevant (Framer's v3.3 prompt
/// plates + glyphs; the light-plate D-pad icons), weapon efficiency pips while a wheel or the inventory is open,
/// the dodge cooldown as an engine radial mask (TextureProgressBar, clockwise), and live stack counts as text.
/// </summary>
public partial class RemirisHud
{
    Control _v6;
    HBoxContainer _promptRow;
    public readonly List<string> ActivePrompts = new();
    public TextureRect EffPipsL { get; private set; }
    public TextureRect EffPipsR { get; private set; }
    public TextureProgressBar DodgeRadial { get; private set; }
    public Label StackText { get; private set; }
    public int PipsLeft { get; private set; } = -1;
    public int PipsRight { get; private set; } = -1;

    /// <summary>HUD v3.3.1 rule: under 0.70 = 0 pips, 0.70-0.89 = 1, 0.90-1.04 = 2, 1.05+ = 3.</summary>
    public static int EffPips(float eff) => eff >= Constants.PipThree ? 3 : eff >= Constants.PipTwo ? 2 : eff >= Constants.PipOne ? 1 : 0;

    void BuildV6Ui()
    {
        _v6 = new Control { Name = "HudV6", MouseFilter = Control.MouseFilterEnum.Ignore };
        _v6.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_v6);
        _promptRow = new HBoxContainer { Name = "Prompts", Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        _promptRow.AddThemeConstantOverride("separation", 14);
        _promptRow.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        _promptRow.Position = new Vector2(-500, -190); _promptRow.Size = new Vector2(1000, 60);
        _v6.AddChild(_promptRow);
        EffPipsL = new TextureRect { Name = "EffL", Visible = false, Size = new Vector2(132, 40), MouseFilter = Control.MouseFilterEnum.Ignore };
        EffPipsR = new TextureRect { Name = "EffR", Visible = false, Size = new Vector2(132, 40), MouseFilter = Control.MouseFilterEnum.Ignore };
        EffPipsL.SetAnchorsPreset(Control.LayoutPreset.CenterBottom); EffPipsL.Position = new Vector2(-330, -150);
        EffPipsR.SetAnchorsPreset(Control.LayoutPreset.CenterBottom); EffPipsR.Position = new Vector2(198, -150);
        _v6.AddChild(EffPipsL); _v6.AddChild(EffPipsR);
        DodgeRadial = new TextureProgressBar
        {
            Name = "DodgeCooldown",
            FillMode = (int)TextureProgressBar.FillModeEnum.Clockwise,
            MinValue = 0,
            MaxValue = 1,
            Step = 0.001,
            TextureUnder = UiKit.Tex("res://textures/v6/grip/hud_wheel_slot_empty_128.png"),
            TextureProgress = UiKit.Tex("res://textures/v6/grip/hud_wheel_slot_cooldown_128.png"),
            NinePatchStretch = false,
            Visible = false,
            Size = new Vector2(64, 64),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Scale = new Vector2(0.5f, 0.5f),
        };
        DodgeRadial.SetAnchorsPreset(Control.LayoutPreset.CenterBottom); DodgeRadial.Position = new Vector2(-32, -260);
        _v6.AddChild(DodgeRadial);
        StackText = new Label { Name = "Stack", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        StackText.AddThemeFontSizeOverride("font_size", 26); StackText.AddThemeColorOverride("font_outline_color", Colors.Black); StackText.AddThemeConstantOverride("outline_size", 6);
        StackText.SetAnchorsPreset(Control.LayoutPreset.CenterBottom); StackText.Position = new Vector2(-260, -110);
        _v6.AddChild(StackText);
        // v6.1: reaction popup with the combo glyph (placeholder art)
        ReactionPopup = new VBoxContainer { Name = "ReactionPopup", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        ReactionPopup.SetAnchorsPreset(Control.LayoutPreset.CenterTop); ReactionPopup.Position = new Vector2(-110, 110); ReactionPopup.Size = new Vector2(220, 190);
        ReactionGlyph = new TextureRect { CustomMinimumSize = new Vector2(140, 140), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore };
        ReactionName = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        ReactionName.AddThemeFontSizeOverride("font_size", 22); ReactionName.AddThemeColorOverride("font_outline_color", Colors.Black); ReactionName.AddThemeConstantOverride("outline_size", 6);
        ReactionPopup.AddChild(ReactionGlyph); ReactionPopup.AddChild(ReactionName);
        _v6.AddChild(ReactionPopup);
        Remiris.Skills.ComboGlyphs.SyncFired += ShowReaction;
        TreeExiting += () => Remiris.Skills.ComboGlyphs.SyncFired -= ShowReaction;
    }

    public VBoxContainer ReactionPopup { get; private set; }
    public TextureRect ReactionGlyph { get; private set; }
    public Label ReactionName { get; private set; }
    float _reactionT;
    void ShowReaction(string name, bool heavy, Remiris.Skills.ComboDef d)
    {
        if (!IsInstanceValid(this) || ReactionPopup == null) return;
        ReactionGlyph.Texture = d != null ? UiKit.Tex(d.GlyphPath) : null;
        ReactionGlyph.Visible = d != null;
        ReactionName.Text = "SYNC: " + name + (heavy ? "  [HEAVY]" : "");   // v6.2.1: light / heavy name + a small Heavy tag
        ReactionName.AddThemeColorOverride("font_color", heavy ? PolarityVisuals.SealGold : Colors.White);
        ReactionPopup.Visible = true; ReactionPopup.Modulate = Colors.White; _reactionT = 2.2f;
    }
    void ReactionPopupTick(float d)
    {
        if (_reactionT <= 0f) return;
        _reactionT -= d;
        ReactionPopup.Modulate = new Color(1, 1, 1, Mathf.Clamp(_reactionT / 0.5f, 0f, 1f));
        if (_reactionT <= 0f) ReactionPopup.Visible = false;
    }

    /// <summary>The prompts wanted right now (action key, label). Minimal by default: nothing when nothing applies.</summary>
    public List<(string action, string label)> WantedPrompts()
    {
        var w = new List<(string, string)>();
        if (_p.ChargeHeld) w.Add(("cancel", "Cancel charge"));
        if (_p.Lock.Locked) w.Add(("switch", "Switch target"));
        if (_p.InCombat && !_p.ChargeHeld && !_p.Hidden) w.Add(("block", "Parry (tap) / Block (hold)"));
        if (_p.Hud?.Hotkeys != null && _p.Hud.Hotkeys.IsOpen && _p.HotkeyToggleOpen) w.Add(("pick", "Pick"));
        return w;
    }

    static string PromptButton(string action, InputDevice.Kind k) => (action, k) switch
    {
        ("cancel" or "block", InputDevice.Kind.Keyboard) => "Ctrl",
        ("cancel" or "block", InputDevice.Kind.PlayStation) => "R1",
        ("cancel" or "block", _) => "RB",
        ("switch", InputDevice.Kind.Keyboard) => "T",
        ("switch", _) => "R3",
        ("pick", InputDevice.Kind.Keyboard) => "LMB",
        ("pick", InputDevice.Kind.PlayStation) => "Cross",
        ("pick", _) => "A",
        _ => "",
    };

    void UpdateV6Ui(float d)
    {
        ReactionPopupTick(d);
        RingPromptTick();   // plan job 8: the talk ring's line outside the campaign
        if (_v6 == null) BuildV6Ui();
        // prompts: rebuild only when the set changes
        var want = WantedPrompts();
        var keys = want.Select(x => $"{x.action}:{InputDevice.Current}").ToList();
        if (!keys.SequenceEqual(ActivePrompts))
        {
            ActivePrompts.Clear(); ActivePrompts.AddRange(keys);
            foreach (var c in _promptRow.GetChildren()) c.QueueFree();
            foreach (var (a, label) in want)
            {
                var plate = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
                var sb = new StyleBoxFlat { BgColor = new Color(0.1f, 0.1f, 0.13f, 0.85f), BorderColor = new Color(0.72f, 0.6f, 0.38f) };
                sb.SetBorderWidthAll(2); sb.SetCornerRadiusAll(14); sb.SetContentMarginAll(6);
                plate.AddThemeStyleboxOverride("panel", sb);
                var hb = new HBoxContainer(); hb.AddThemeConstantOverride("separation", 8); plate.AddChild(hb);
                var gp = InputDevice.GlyphPath(PromptButton(a, InputDevice.Current));
                if (ResourceLoader.Exists(gp)) hb.AddChild(new TextureRect { Texture = UiKit.Tex(gp), CustomMinimumSize = new Vector2(64, 45), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered });
                else hb.AddChild(UiKit.Text($"[{PromptButton(a, InputDevice.Current)}]", 22, UiKit.Gold));
                hb.AddChild(UiKit.Text(label, 24, UiKit.Ink));
                _promptRow.AddChild(plate);
            }
        }
        // efficiency pips: only while a wheel or the inventory is open (GW's HUD rule)
        bool show = (_p.Hud?.Picker?.IsOpen ?? false) || (_p.Hud?.Hotkeys?.IsOpen ?? false) || _p.InventoryOpen;
        PipsLeft = Pip(EffPipsL, Hand.Left, show); PipsRight = Pip(EffPipsR, Hand.Right, show);
        // dodge cooldown radial mask
        float cd = _p.DodgeCooldownLeft;
        DodgeRadial.Visible = cd > 0f;
        if (cd > 0f) DodgeRadial.Value = Mathf.Clamp(cd / Constants.DodgeCooldown, 0f, 1f);
        // live stack count (rocks / any stack in a hand)
        var stack = new[] { Hand.Left, Hand.Right }.Select(h => _p.HeldIn(h)).FirstOrDefault(i => i != null && i.Def.MaxStack > 1);
        StackText.Visible = stack != null;
        if (stack != null) StackText.Text = $"{stack.Def.Name} x{stack.Count}";
    }

    int Pip(TextureRect r, Hand h, bool show)
    {
        var w = _p.HeldIn(h);
        if (w == null || w.Def.MaxStack > 1) { r.Visible = false; return -1; }
        int n = EffPips(WeaponEfficiency.For(w.Def, _p.CurrentGrip, _p.DualWielding));
        r.Texture = UiKit.Tex($"res://textures/v6/grip/hud_weapon_eff_{n}of3_132x40.png");
        r.Visible = show;
        return n;
    }
}
