using Godot;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.UI;

/// <summary>v10 grounded look, UI pass (art thread 12/09; Oriid's look brief: "UI simple, diegetic where possible").
/// The play HUD steps back: health and Ramiri are two slim wordless bars (blood red, crystal pale) with no brass rim and no
/// numbers, and the vitals and the hand cards fade out when nothing is happening (full health and Ramiri, no fight, no
/// charge), Jak style. Any change brings them back at once. The debug HUD (F9) keeps the old words and numbers.
/// Only Modulate changes, never Visible, so every row check and test reads as before.</summary>
public partial class RemirisHud
{
    /// <summary>Off = the v9 Workshop bars with names and numbers.</summary>
    public static bool Grounded = true;
    public static readonly Color HealthFill = new("#A8382C"), HealthBack = new("#2A1512"), RamiriFill = new("#9CD8CF"), RamiriBack = new("#14211F"), BarEdge = new("#0C0A08");
    /// <summary>Seconds of calm (full, no fight, no charge, no change) before the vitals and cards fade.</summary>
    public const float CalmFade = 4f;
    float _calm, _lastHp = -1f, _lastRam = -1f;
    public float VitalsAlpha => _vitals?.Modulate.A ?? 1f;
    public float CardsAlpha => _polRow?.Modulate.A ?? 1f;
    bool GroundedNow => Grounded && !DebugSettings.DebugHud;

    void GroundBars()
    {
        if (!Grounded) return;
        Dress(_hp, HealthFill, HealthBack);
        Dress(_stam, new Color("#C9B98F"), new Color("#1E1A12"));
        Dress(_energy, RamiriFill, RamiriBack);
        for (int i = 0; i < _pairStyles.Length; i++)
            if (_pairPanels[i] != null) _pairPanels[i].AddThemeStyleboxOverride("panel", UiKit.Feather());
        foreach (var t in _pairTitles) if (t != null) { t.Modulate = new Color("#CDB98C"); if (UiKit.Display != null) t.AddThemeFontOverride("font", UiKit.Display); }
        foreach (var l in _pairLabels) if (l != null && UiKit.Body != null) { l.AddThemeFontOverride("font", UiKit.Body); l.AddThemeFontSizeOverride("font_size", 15); }
    }

    static void Dress(ProgressBar bar, Color fill, Color back)
    {
        if (bar == null) return;
        bar.GetNodeOrNull("WorkshopRim")?.QueueFree();
        // a little body to the fill: lighter along the top edge, darker at the foot, like lacquer or glass
        var g = new Gradient();
        g.SetColor(0, fill.Lightened(0.28f)); g.SetColor(1, fill.Darkened(0.3f));
        g.AddPoint(0.35f, fill);
        var f = new StyleBoxTexture { Texture = new GradientTexture2D { Gradient = g, Width = 4, Height = 32, FillFrom = new Vector2(0.5f, 0f), FillTo = new Vector2(0.5f, 1f) } };
        var b = new StyleBoxFlat { BgColor = new Color(back, 0.85f), BorderColor = new Color(BarEdge, 0.95f) };
        b.SetBorderWidthAll(1); b.SetCornerRadiusAll(1);
        b.ShadowColor = new Color(0, 0, 0, 0.35f); b.ShadowSize = 3;
        bar.AddThemeStyleboxOverride("fill", f);
        bar.AddThemeStyleboxOverride("background", b);
    }

    /// <summary>Per frame after the bars are filled: words off, slim bars, and the calm fade.</summary>
    void TickGrounded(float d)
    {
        if (!Grounded || _p == null) return;
        bool g = GroundedNow;
        foreach (var (bar, val) in new[] { (_hp, _hpV), (_stam, _stamV), (_energy, _energyV) })
        {
            if (bar == null) continue;
            if (bar.GetParent() is HBoxContainer row && row.GetChild(0) is Label name && name.Visible == g) name.Visible = !g;
            if (val != null && g && val.Visible) val.Visible = false;
            bool thin = bar != _hp;   // Ramiri sits under health, a hair thinner
            var want = g ? new Vector2(SplitLayout ? 120 : 240, SplitLayout ? (thin ? 4 : 5) : (thin ? 6 : 9)) : bar.CustomMinimumSize;
            if (g && bar.CustomMinimumSize != want) bar.CustomMinimumSize = want;
        }
        float hp = _p.Health.Current, ram = _p.Energy?.Energy ?? 0f;
        bool full = hp >= _p.Health.MaxHealth - 0.01f && (_p.Energy == null || ram >= _p.Energy.MaxEnergy - 0.01f);
        bool busy = _p.InCombat || (_p.Caster?.IsCharging ?? false) || (Picker?.IsOpen ?? false) || (Hotkeys?.IsOpen ?? false) || _p.InventoryOpen;
        bool changed = !Mathf.IsEqualApprox(hp, _lastHp) || Mathf.Abs(ram - _lastRam) > 0.5f;
        _lastHp = hp; _lastRam = ram;
        _calm = (!g || busy || changed || !full || AccessOptions.HudBarsStay) ? 0f : _calm + d;   // 12/11: Settings > INTERFACE > Keep bars on screen
        float target = _calm > CalmFade || Quiet ? 0f : 1f;   // UI rework 12/10: also steps back under a page or a talk
        float rate = target > 0.5f || Quiet ? 6f : 1.2f;   // back fast, away slowly (a page or talk: away fast too)
        void Fade(Control c) { if (c != null) { var m = c.Modulate; m.A = Mathf.MoveToward(m.A, target, rate * d); c.Modulate = m; } }
        void FadeTo(Control c, float to) { if (c != null) { var m = c.Modulate; m.A = Mathf.MoveToward(m.A, to, Mathf.Max(rate, 6f) * d); c.Modulate = m; } }
        // menus overhaul 12/11 (Oriid: "activate or deactivate elements"): Settings > INTERFACE hides a piece of the play HUD
        if (AccessOptions.HudVitals) Fade(_vitals); else FadeTo(_vitals, 0f);
        Fade(_polRow);
        if (AccessOptions.HudHands) Fade(_hands); else FadeTo(_hands, 0f);
    }
}
