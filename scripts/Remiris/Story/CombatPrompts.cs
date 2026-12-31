using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using Remiris.AI;
using Remiris.Core;
using Remiris.Player;
using Remiris.Platform;
using Remiris.Coop;
using Remiris.Field;
using Remiris.Shared;

namespace Remiris.Story;

/// <summary>
/// v9 combat onboarding [DRAFT - Claude]: the story thread's prompt cards (data/text/combat_onboarding.json, vault
/// Claude/scripts/encounters/combat_onboarding_v1.json). Each card shows once per save (flag prompt.&lt;id&gt;), never
/// blocks, and fades after 6 s (its own card at the bottom of the screen, apart from the HUD message line). The watcher fires the combat ones from what the player
/// is doing, anywhere (the yard teaches them first when the player takes Holm's lessons). World cards are shown by
/// whoever owns that moment through <see cref="Show"/>.
/// v2 (story thread 12/04, onboarding v2): each card lists InputMap actions in 'inputs'; the card draws the glyph of each
/// for the pad in the player's hands, left of the text (player text never names a key). 'hand:weapon' and 'hand:power'
/// resolve to HandLeft or HandRight by what that hand holds now; 'A+B' is hold A, then use B. The 15 new cards fire
/// from their 'hook' line, all read from counters that already exist.
/// </summary>
public static class CombatPrompts
{
    static Dictionary<string, string> _text;
    static Dictionary<string, string[]> _inputs;
    public static int Shown { get; private set; }
    public static string LastId { get; private set; } = "";
    /// <summary>Clip recorders: no tutorial cards over their own captions (the card is still marked seen).</summary>
    public static bool Muted;

    public static IReadOnlyDictionary<string, string> Text { get { Ensure(); return _text; } }

    static void Ensure()
    {
        if (_text != null) return;
        _text = new Dictionary<string, string>();
        _inputs = new Dictionary<string, string[]>();
        using var f = FileAccess.Open("res://data/text/combat_onboarding.json", FileAccess.ModeFlags.Read);
        if (f == null) return;
        try
        {
            using var doc = JsonDocument.Parse(f.GetAsText(), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            foreach (var p in doc.RootElement.GetProperty("prompts").EnumerateArray())
                if (p.TryGetProperty("id", out var id) && p.TryGetProperty("text", out var t))
                {
                    _text[id.GetString()] = t.GetString();
                    _inputs[id.GetString()] = p.TryGetProperty("inputs", out var ins) && ins.ValueKind == JsonValueKind.Array
                        ? ins.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x.Length > 0).ToArray() : System.Array.Empty<string>();
                }
        }
        catch (JsonException ex) { GD.PushWarning("[prompts] " + ex.Message); }
    }

    public static bool Seen(string id) => StoryFlags.Has("prompt." + id);
    /// <summary>Cards that teach a coaching.json verb: showing one counts the verb as taught (no second line on top).</summary>
    static readonly Dictionary<string, string> CoachingTwin = new() { ["tp_lock"] = "lock_on", ["tp_crimson"] = "dodge", ["tp_dodge"] = "dodge" };
    /// <summary>The card exists in combat_onboarding.json.</summary>
    public static bool Has(string id) { Ensure(); return _text.ContainsKey(id); }
    public static string[] InputsOf(string id) { Ensure(); return _inputs.TryGetValue(id, out var a) ? a : System.Array.Empty<string>(); }

    /// <summary>'hand:weapon' / 'hand:power' → HandLeft or HandRight by what each hand holds now. The weapon is in the
    /// hand that holds one (left first); the power casts from the other hand (the right when both are free).</summary>
    public static string Resolve(PlayerController p, string token)
    {
        bool lw = p != null && p.HandHasWeapon(Hand.Left), rw = p != null && p.HandHasWeapon(Hand.Right);
        return token switch
        {
            "hand:weapon" => rw && !lw ? InputActions.HandRight : InputActions.HandLeft,
            "hand:power" => rw && !lw ? InputActions.HandLeft : InputActions.HandRight,
            _ => token,
        };
    }

    public static InputGlyphs.Family FamilyNow() => InputDevice.Presented switch
    {
        InputDevice.Kind.Xbox => InputGlyphs.Family.Xbox, InputDevice.Kind.PlayStation => InputGlyphs.Family.PlayStation,
        InputDevice.Kind.Generic => InputGlyphs.Family.Generic, _ => InputGlyphs.Family.Keyboard,
    };

    /// <summary>The glyph ids for a card or move row, in order: each input resolved and looked up for the device in
    /// use; "+" between the parts of a hold-then-use chord. An unbound action gives "".</summary>
    public static List<string> Glyphs(PlayerController p, IEnumerable<string> inputs)
    {
        var f = FamilyNow();
        var list = new List<string>();
        foreach (var raw in inputs)
        {
            var parts = raw.Split('+');
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0) list.Add("+");
                list.Add(InputGlyphs.For(Resolve(p, parts[i].Trim()), f));
            }
        }
        return list;
    }

    /// <summary>A glyph id as a short chip label until the glyph art lands (key_q → Q, mouse_left → LMB, xbox_rb → RB).</summary>
    public static string ChipText(string glyph)
    {
        if (glyph == "+") return "+";
        if (string.IsNullOrEmpty(glyph)) return "?";
        if (glyph.StartsWith("mouse_")) return glyph[6..] switch { "left" => "LMB", "right" => "RMB", "middle" => "MMB", "wheel_up" or "wheel_down" => "WHEEL", var m => m.ToUpperInvariant() };
        int us = glyph.IndexOf('_');
        var rest = us < 0 ? glyph : glyph[(us + 1)..];
        return rest.Replace('_', ' ').ToUpperInvariant();
    }

    /// <summary>Shows the card once per save. False if it was seen already or does not exist.</summary>
    public static bool Show(PlayerController p, string id)
    {
        Ensure();
        if (p == null || Seen(id) || !_text.TryGetValue(id, out var line)) return false;
        if (!KitTeaching.Allow(id)) return false;   // 12/16: staged teaching (stage ahead of the story, or a card just showed)
        StoryFlags.Set("prompt." + id); KitTeaching.Shown(id);
        if (CoachingTwin.TryGetValue(id, out var coach)) Remiris.Systems.Coaching.Mark(coach);   // 12/09: the card taught the coaching verb too
        if (!Muted) p.GetNodeOrNull<CombatPromptWatch>("CombatPromptWatch")?.Display(line, Glyphs(p, InputsOf(id)));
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

/// <summary>Per-player watcher for the combat prompt cards. Polls counters, so it needs no hooks in combat code.
/// It also notes what the Moves page gates on: weapon families held (moves.held.&lt;class&gt;), co-op played (moves.coop)
/// and each Tandem art seen (tandem.seen.&lt;name&gt;).</summary>
public partial class CombatPromptWatch : Node
{
    PlayerController _p;
    int _weaves;
    Label _card;
    HBoxContainer _row, _chips;
    float _cardT;
    bool _hurt;
    public string CardText => _cardT > 0f && _card != null ? _card.Text : "";
    /// <summary>The chip labels on the card now (tests and shots).</summary>
    public string ChipLine => _cardT > 0f && _chips != null ? string.Join(" ", _chips.GetChildren().OfType<Label>().Select(l => l.Text)) : "";
    readonly Dictionary<ulong, float> _posture = new();

    public override void _Ready()
    {
        _p = GetParent() as PlayerController; _weaves = _p?.Weaves ?? 0;
        var layer = new CanvasLayer { Layer = 34, Name = "PromptLayer" };   // under the pause menu and its pages (35): a card stood over the map
        AddChild(layer);
        _row = new HBoxContainer { Name = "PromptRow", Alignment = BoxContainer.AlignmentMode.Center, AnchorLeft = 0.15f, AnchorRight = 0.85f, AnchorTop = 0.74f, AnchorBottom = 0.82f, Visible = false };
        _row.AddThemeConstantOverride("separation", 14);
        layer.AddChild(_row);
        _chips = new HBoxContainer { Name = "PromptGlyphs" };
        _chips.AddThemeConstantOverride("separation", 4);
        _row.AddChild(_chips);
        _card = new Label
        {
            Name = "PromptCard", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(420, 0),
        };
        _card.AddThemeFontSizeOverride("font_size", 24);
        _card.AddThemeColorOverride("font_color", new Color(1f, 0.93f, 0.78f));
        _card.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.85f));
        _card.AddThemeConstantOverride("outline_size", 8);
        _row.AddChild(_card);
        if (_p?.Health != null) _p.Health.OnDamaged += OnHurt;
        TandemArts.Went += OnTandem;
    }

    public override void _ExitTree()
    {
        TandemArts.Went -= OnTandem;
        if (_p != null && IsInstanceValid(_p) && _p.Health != null) _p.Health.OnDamaged -= OnHurt;
    }

    void OnHurt(float amount, Node src) { if (src is EnemyAI) _hurt = true; }

    public static string Slug(string name) => (name ?? "").Trim().ToLowerInvariant().Replace(' ', '_');
    void OnTandem(string name, Node foe, Node3D a, Node3D b)
    {
        if (a != _p && b != _p) return;
        StoryFlags.Set("tandem.seen." + Slug(name));
        CombatPrompts.Show(_p, "cp_tandem_went");
    }

    static Label Chip(string text) => Remiris.UI.UiKit.KeyChip(text, 22);   // UI rework 12/10: one chip for every prompt

    readonly Queue<(string line, List<string> glyphs)> _queue = new();
    /// <summary>Shows a card now, or after the one on screen has had PromptCardMinSeconds (two never fight for the line).
    /// The glyphs go left of the text, in order.</summary>
    public void Display(string line, List<string> glyphs = null)
    {
        if (_card == null) return;
        if (_cardT > 0f && Constants.PromptCardSeconds - _cardT < Constants.PromptCardMinSeconds) { _queue.Enqueue((line, glyphs)); return; }
        foreach (var c in _chips.GetChildren()) { _chips.RemoveChild(c); c.QueueFree(); }
        foreach (var g in glyphs ?? new List<string>()) _chips.AddChild(Chip(CombatPrompts.ChipText(g)));
        _chips.Visible = _chips.GetChildCount() > 0;
        _card.Text = line; _row.Visible = true; _row.Modulate = Colors.White; _cardT = Constants.PromptCardSeconds;
    }

    /// <summary>Drops the card on screen and any queued (tests, scene cuts).</summary>
    public void ClearCards() { _queue.Clear(); _cardT = 0f; if (_row != null) _row.Visible = false; }

    public override void _Process(double delta)
    {
        if (_cardT > 0f && _card != null)
        {
            _cardT -= (float)delta;
            _row.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(_cardT / 0.6f, 0f, 1f));
            if (_cardT <= 0f) _row.Visible = false;
        }
        if (_queue.Count > 0 && (_cardT <= 0f || Constants.PromptCardSeconds - _cardT >= Constants.PromptCardMinSeconds)) { var (l, g) = _queue.Dequeue(); Display(l, g); }
        if (_p == null || !IsInstanceValid(_p) || _p.ChildMode) return;
        if (_p.Seat == 0)
        {
            KitTeaching.Clock += delta;
            if (_cardT <= 0f && _queue.Count == 0 && Engine.GetProcessFrames() % 30 == 0) { var note = KitTeaching.StageNotice(); if (note.Length > 0 && !CombatPrompts.Muted) Display(note); }
        }
        var c = _p.Combat;
        if (c == null) return;
        if (c.SwingsStarted > 0) CombatPrompts.Show(_p, "tp_string");
        if (c.Grip == Grip.Tight && c.Phase != CombatPhase.Idle) CombatPrompts.Show(_p, "tp_grip");
        if (c.StringFollowUps > 0 && _p.Weaves == 0 && DebugSettings.UnlimitedPowers == false && _p.Energy != null && _p.Energy.Energy >= Constants.WeaveEnergyCost)
            CombatPrompts.Show(_p, "pp_weave");
        if (_p.Weaves > _weaves) { _weaves = _p.Weaves; if (c.CurrentWeave is Polarity w) CombatPrompts.Show(_p, CombatPrompts.WeaveCard(w)); }
        // onboarding v2 hooks
        if (_hurt) { _hurt = false; CombatPrompts.Show(_p, "tp_dodge"); }
        if (_p.GuardBlocks > 0) CombatPrompts.Show(_p, "tp_block");
        if (c.ChargedLights > 0 || c.MaulCharge > 0f) CombatPrompts.Show(_p, "tp_charge");
        if (EnemyWard.FreeCastReady) CombatPrompts.Show(_p, "tp_parry_cast");
        if (Engine.GetProcessFrames() % 6 != 0) return;
        if (OwnedPowers() >= 2) CombatPrompts.Show(_p, "tp_switch");
        NoteGates();
        if (!CombatPrompts.Seen("cast_build") && Remiris.Systems.Casts.Untried) CombatPrompts.Show(_p, "cast_build");   // 12/30: the build-your-own page, once there is something to build
        if (CombatPrompts.Seen("cp_tandem_went")) CombatPrompts.Show(_p, "cp_tandem_call");
        foreach (var n in GetTree().GetNodesInGroup("enemy"))
        {
            if (n is not EnemyAI e || !IsInstanceValid(e) || e.State == AiState.Dead) continue;
            float r = e.GlobalPosition.DistanceTo(_p.GlobalPosition);
            bool onMe = e.Target == (object)_p;
            // tp_reel: the foe's guard is mending (break bar falling) after the player wore it
            ulong id = e.GetInstanceId();
            if (_posture.TryGetValue(id, out var was) && e.PostureBarVisible && e.Posture < was - 0.01f && !e.PostureBroken) CombatPrompts.Show(_p, "tp_reel");
            _posture[id] = e.Posture;
            if (r > 6f) continue;
            if (onMe) CombatPrompts.Show(_p, "tp_lock");
            if (e.State == AiState.Windup && onMe && r < 4f)
            {
                CombatPrompts.Show(_p, "tp_parry");
                var peril = e.CurrentPeril;
                if (peril == Peril.None && e.TellsShown > 0) CombatPrompts.Show(_p, "tp_amber");
                if (peril != Peril.None && e.PerilTellShown) CombatPrompts.Show(_p, "tp_crimson");
                if (peril == Peril.Thrust) CombatPrompts.Show(_p, "tp_peril_thrust");
                else if (peril == Peril.Sweep) CombatPrompts.Show(_p, "tp_peril_sweep");
                else if (peril == Peril.Grab) CombatPrompts.Show(_p, "tp_peril_grab");
            }
            if (e.PostureBarVisible) CombatPrompts.Show(_p, "tp_break");
            if (e.PostureBroken) CombatPrompts.Show(_p, "tp_finish");
        }
        if (_posture.Count > 128) _posture.Clear();
    }

    /// <summary>Powers the player owns: with labyrinth gating on, the ones they can cast; off (the prototype default,
    /// every power open), the labyrinths cleared.</summary>
    static int OwnedPowers() => Labyrinths.Gating ? EnemyWard.Answers.Keys.Count(Labyrinths.Holds) : Labyrinths.ClearedCount;

    void NoteGates()
    {
        var wpn = _p.Inventory?.EquippedWeapon;
        if (wpn != null && wpn.Def.Class != Remiris.Items.WeaponClass.None) StoryFlags.Set("moves.held." + wpn.Def.Class.ToString().ToLowerInvariant());
        var players = GetTree().GetNodesInGroup("player").OfType<PlayerController>().Where(IsInstanceValid).ToList();
        if (players.Count >= 2)
        {
            StoryFlags.Set("moves.coop");
            if (players.All(x => x.Weaves > 0)) CombatPrompts.Show(_p, "cp_tandem");
        }
    }
}
