using Godot;
using Remiris.Core;
using Remiris.Field;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.UI;

/// <summary>UI rework (Oriid 12/10: "work out that old UI element at the bottom of the screen with the three blocks, the
/// left, the right RB and the grip ... rework the whole UI system and make sure everything works and syncs up").
/// The play HUD is now three things only, each fed from live state:
///  1. vitals: two slim wordless bars, top left (grounded pass 0014), fading when calm;
///  2. hand marks: two round seals, bottom right, one per hand, in the power's colour with the charge ring; the trigger's
///     button sits under each mark only while it matters (a fight, a charge, the power wheel);
///  3. one prompt line, low centre, boxless: key chip + verb, from <see cref="Keys"/> (device in use, live bindings).
/// The old LEFT / GRIP / RIGHT cards and the hand text are the debug HUD now (F9), where their numbers still help.
/// The whole play HUD steps back (fades out) under a pause page, a story or talk card, or the talk wheel, so two layers
/// never print over each other.</summary>
public partial class RemirisHud
{
    /// <summary>The v5.7 three cards and the hands' text lines show only on the debug HUD (F9) or with the grounded look off.</summary>
    public bool CardsShown => DebugSettings.DebugHud || !Grounded;
    /// <summary>A page, story card or talk wheel is up: the play HUD fades out under it.</summary>
    public bool Quiet { get; private set; }
    public float PromptsAlpha => _v6?.Modulate.A ?? 1f;
    readonly Label[] _handChips = new Label[2];
    /// <summary>The button under hand mark i (0 left, 1 right); "" while hidden.</summary>
    public string HandChip(int i) => _handChips[i] != null && _handChips[i].Visible ? _handChips[i].Text : "";
    public bool CardsVisible => _polRow != null && _polRow.Visible;

    void BuildMarks()
    {
        for (int i = 0; i < 2; i++)
        {
            if (_handSeals[i]?.GetParent() is not VBoxContainer v) continue;
            var chip = UiKit.KeyChip("", 15);
            chip.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            chip.Visible = false;
            v.AddChild(chip);
            v.MoveChild(chip, 1);
            _handChips[i] = chip;
        }
    }

    static bool TalkUp() => TalkWheelUi.AnyOpen || Remiris.Story.StoryUi.AnyOpen;

    void TickMarks(float d)
    {
        if (_p == null) return;
        if (_handChips[0] == null) BuildMarks();
        bool cards = CardsShown;
        Quiet = (UiKit.AnyMenuOpen && !_p.InventoryOpen) || TalkUp();
        var c = _p.Caster;
        bool wheel = (Picker?.IsOpen ?? false) || (Hotkeys?.IsOpen ?? false);
        for (int i = 0; i < 2; i++)
        {
            var h = (Hand)i;
            if (_handLabels[i] != null && _handLabels[i].Visible != cards) _handLabels[i].Visible = cards;
            if (_handSeals[i] != null)
            {
                var want = cards ? new Vector2(64, 64) : new Vector2(46, 46);
                if (_handSeals[i].CustomMinimumSize != want) _handSeals[i].CustomMinimumSize = want;
            }
            var chip = _handChips[i];
            if (chip == null) continue;
            bool show = !cards && (_p.InCombat || (c?.IsChargingHand(h) ?? false) || wheel);
            if (show)
            {
                var t = Keys.Chip(PlayerController.ActionOf(h));
                if (chip.Text != t) chip.Text = t;
            }
            if (chip.Visible != show) chip.Visible = show;
        }
        if (_promptRow != null && _promptRow.GetParent() is not HudHolder) HudHolder.Wrap(_promptRow, "prompts");   // 12/11 movable
        if (_promptRow != null)
        {
            // the prompt line sits where the cards were, scaled with the HUD
            _promptRow.PivotOffset = new Vector2(_promptRow.Size.X * 0.5f, _promptRow.Size.Y);
            _promptRow.Scale = Vector2.One * HudScale;
            float lift = cards ? 190f : (SplitLayout ? 40f : 92f);
            _promptRow.GrowHorizontal = Control.GrowDirection.Both; _promptRow.GrowVertical = Control.GrowDirection.Begin;
            _promptRow.OffsetLeft = 0f; _promptRow.OffsetRight = 0f;
            _promptRow.OffsetTop = -lift * HudScale; _promptRow.OffsetBottom = -lift * HudScale;
        }
        if (_promptRow != null && _promptRow.Visible != AccessOptions.HudPrompts) _promptRow.Visible = AccessOptions.HudPrompts;   // 12/11 Settings > INTERFACE
        if (_msg != null && _msg.Visible != AccessOptions.HudMessages) _msg.Visible = AccessOptions.HudMessages;
        if (_v6 != null)
        {
            var m = _v6.Modulate;
            m.A = Mathf.MoveToward(m.A, Quiet ? 0f : 1f, 8f * d);
            _v6.Modulate = m;
        }
    }

    /// <summary>One prompt on the line: key chip + verb, no plate (boxless lower third).</summary>
    static Control PromptItem(string key, string verb)
    {
        var hb = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        hb.AddThemeConstantOverride("separation", 8);
        if (key.Length > 0) hb.AddChild(UiKit.KeyChip(key, 20));
        var l = UiKit.Text(verb, 22, UiKit.Ink);
        l.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
        l.AddThemeConstantOverride("outline_size", 5);
        hb.AddChild(l);
        return hb;
    }
}
