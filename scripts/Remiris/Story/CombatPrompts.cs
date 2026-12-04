using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// v9 combat onboarding [DRAFT - Claude]: the story thread's prompt cards (data/text/combat_onboarding.json, vault
/// Claude/scripts/encounters/combat_onboarding_v1.json). Each card shows once per save (flag prompt.&lt;id&gt;), never
/// blocks, and fades after 6 s (its own card at the bottom of the screen, apart from the HUD message line). The watcher fires the combat ones from what the player
/// is doing, anywhere (the yard teaches them first when the player takes Holm's lessons). World cards are shown by
/// whoever owns that moment through <see cref="Show"/>.
/// </summary>
public static class CombatPrompts
{
    static Dictionary<string, string> _text;
    public static int Shown { get; private set; }
    public static string LastId { get; private set; } = "";
    /// <summary>Clip recorders: no tutorial cards over their own captions (the card is still marked seen).</summary>
    public static bool Muted;

    public static IReadOnlyDictionary<string, string> Text { get { Ensure(); return _text; } }

    static void Ensure()
    {
        if (_text != null) return;
        _text = new Dictionary<string, string>();
        using var f = FileAccess.Open("res://data/text/combat_onboarding.json", FileAccess.ModeFlags.Read);
        if (f == null) return;
        try
        {
            using var doc = JsonDocument.Parse(f.GetAsText(), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            foreach (var p in doc.RootElement.GetProperty("prompts").EnumerateArray())
                if (p.TryGetProperty("id", out var id) && p.TryGetProperty("text", out var t)) _text[id.GetString()] = t.GetString();
        }
        catch (JsonException ex) { GD.PushWarning("[prompts] " + ex.Message); }
    }

    public static bool Seen(string id) => StoryFlags.Has("prompt." + id);

    /// <summary>Shows the card once per save. False if it was seen already or does not exist.</summary>
    public static bool Show(PlayerController p, string id)
    {
        Ensure();
        if (p == null || Seen(id) || !_text.TryGetValue(id, out var line)) return false;
        StoryFlags.Set("prompt." + id);
        if (!Muted) p.GetNodeOrNull<CombatPromptWatch>("CombatPromptWatch")?.Display(line);
        Shown++; LastId = id;
        return true;
    }

    /// <summary>The weave card for each power (Pyre's is the general one, shown on the first string that could weave).</summary>
    public static string WeaveCard(Polarity p) => p switch
    {
        Polarity.Kinetic => "hp_weave", Polarity.Electrostatic => "vp_weave", Polarity.Aqua => "ap_weave",
        Polarity.Resonant => "tp_weave", Polarity.Gravitational => "dp_weave", Polarity.Luminous => "lp_weave", _ => "pp_weave",
    };
}

/// <summary>Per-player watcher for the combat prompt cards. Polls counters, so it needs no hooks in combat code.</summary>
public partial class CombatPromptWatch : Node
{
    PlayerController _p;
    int _weaves;
    Label _card;
    float _cardT;
    public string CardText => _cardT > 0f && _card != null ? _card.Text : "";

    public override void _Ready()
    {
        _p = GetParent() as PlayerController; _weaves = _p?.Weaves ?? 0;
        var layer = new CanvasLayer { Layer = 40, Name = "PromptLayer" };
        AddChild(layer);
        _card = new Label
        {
            Name = "PromptCard", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            AnchorLeft = 0.2f, AnchorRight = 0.8f, AnchorTop = 0.74f, AnchorBottom = 0.82f, Visible = false,
        };
        _card.AddThemeFontSizeOverride("font_size", 24);
        _card.AddThemeColorOverride("font_color", new Color(1f, 0.93f, 0.78f));
        _card.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.85f));
        _card.AddThemeConstantOverride("outline_size", 8);
        layer.AddChild(_card);
    }

    readonly Queue<string> _queue = new();
    /// <summary>Shows a card now, or after the one on screen has had PromptCardMinSeconds (two never fight for the line).</summary>
    public void Display(string line)
    {
        if (_card == null) return;
        if (_cardT > 0f && Constants.PromptCardSeconds - _cardT < Constants.PromptCardMinSeconds) { _queue.Enqueue(line); return; }
        _card.Text = line; _card.Visible = true; _card.Modulate = Colors.White; _cardT = Constants.PromptCardSeconds;
    }

    public override void _Process(double delta)
    {
        if (_cardT > 0f && _card != null)
        {
            _cardT -= (float)delta;
            _card.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(_cardT / 0.6f, 0f, 1f));
            if (_cardT <= 0f) _card.Visible = false;
        }
        if (_queue.Count > 0 && (_cardT <= 0f || Constants.PromptCardSeconds - _cardT >= Constants.PromptCardMinSeconds)) Display(_queue.Dequeue());
        if (_p == null || !IsInstanceValid(_p) || _p.ChildMode) return;
        var c = _p.Combat;
        if (c == null) return;
        if (c.SwingsStarted > 0) CombatPrompts.Show(_p, "tp_string");
        if (c.Grip == Grip.Tight && c.Phase != CombatPhase.Idle) CombatPrompts.Show(_p, "tp_grip");
        if (c.StringFollowUps > 0 && _p.Weaves == 0 && DebugSettings.UnlimitedPowers == false && _p.Energy != null && _p.Energy.Energy >= Constants.WeaveEnergyCost)
            CombatPrompts.Show(_p, "pp_weave");
        if (_p.Weaves > _weaves) { _weaves = _p.Weaves; if (c.CurrentWeave is Polarity w) CombatPrompts.Show(_p, CombatPrompts.WeaveCard(w)); }
        if (Engine.GetProcessFrames() % 6 != 0) return;
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
        {
            if (n is not EnemyAI e || !IsInstanceValid(e) || e.State == AiState.Dead) continue;
            float r = e.GlobalPosition.DistanceTo(_p.GlobalPosition);
            if (r > 6f) continue;
            if (e.State == AiState.Windup && e.Target == (object)_p && r < 4f) CombatPrompts.Show(_p, "tp_parry");
            if (e.PostureBarVisible) CombatPrompts.Show(_p, "tp_break");
            if (e.PostureBroken) CombatPrompts.Show(_p, "tp_finish");
        }
    }
}
