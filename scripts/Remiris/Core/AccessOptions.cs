using System;
using Godot;

namespace Remiris.Core;

/// <summary>
/// Accessibility options (systems thread 12/02; Settings and saves audit v1, from the Difficulty and accessibility
/// doc and the Audio doc). Values only: they are read and written with the other options in user://settings.cfg, section
/// "access", so the game thread can add the menu rows and hook each one where it is used. Nothing here changes a ward
/// rule, a puzzle answer or an ending. Defaults keep today's game exactly as it plays.
/// Groups follow the doc: Seeing, Hearing, Moving and timing, Thinking and reading.
/// </summary>
public static class AccessOptions
{
    public const string Section = "access";
    public const int Version = 1;

    // ---- Seeing
    public static readonly string[] ColourModes = { "Off", "Protanopia", "Deuteranopia", "Tritanopia" };
    public static int ColourMode;                 // index into ColourModes
    public static bool HighContrastTells;          // outline attacks and wards
    public static bool ElementShapes = true;       // shapes as well as colours (Volt jagged, Draw spiral); on by default
    public static readonly string[] TextSizes = { "Normal", "Large", "Largest" };
    public static int TextSize;
    public static readonly float[] TextScale = { 1f, 1.25f, 1.5f };
    // ---- Hearing (subtitles on/off stays GameOptions.Subtitles)
    public static readonly string[] SubtitleSizes = { "Small", "Normal", "Large", "Largest" };
    public static int SubtitleSize = 1;
    public static float SubtitleBackground = 0.6f; // 0 = none, 1 = solid
    public static bool SpeakerNames = true;
    public static bool SoundCaptions;              // "[growl, left]", "[bells: warrant 2]"
    // (12/04 pruned: sound direction marks; sound captions say the side, and the COMBAT tab has off-screen tells)
    public static bool VisualBeatRing;             // the Bellwright's rhythm as a ring
    public static float VolVoice = 0.9f, VolInterface = 0.7f;
    // ---- Moving and timing
    public static bool ToggleSprint, ToggleAim, ToggleCrouch;   // block and wheels stay GameOptions.HoldBlock / HoldWheels
    public static bool SlowOnPerfectParry, AimHelp, AutoPickUp;
    public static bool PuzzleTimingAssist;         // timing rooms run slower, same answer
    // (12/04 pruned: the one-hand layout; the remap screen and hold-or-toggle cover it)
    public static bool CardDiceTimersOff, FishingHoldOnly;      // side activities
    // ---- Thinking and reading
    // (12/04 pruned: puzzle outlines; every puzzle piece already glows by its power)
    public static bool QuestPinAlways = true;
    // ---- Interface (menus overhaul 12/11, Oriid: "adjust the HUD size ... personalize their HUD, activate or deactivate
    // elements"). Settings > INTERFACE. Defaults keep today's HUD.
    public static float HudSizeMin => Remiris.Shared.Constants.HudUserSizeMin;
    public static float HudSizeMax => Remiris.Shared.Constants.HudUserSizeMax;
    public static float HudSize = 1f;              // multiplies the HUD's own window-fit scale
    public static bool HudVitals = true;           // health and Ramiri bars, top left
    public static bool HudHands = true;            // the two hand marks, bottom right
    public static bool HudPrompts = true;          // the button prompt line, low centre
    public static bool HudMessages = true;         // short notices at the top
    public static bool HudBarsStay;                // off: the bars fade when you are calm and full; on: they stay
    // HUD layout (menus pass 2, 12/11, coordinator relay of Oriid's "personalize their HUD"): each piece can be moved.
    // Offsets are fractions of the screen, so a moved piece stays put across window sizes. (0, 0) = where it was built.
    public static readonly string[] HudPieces = { "vitals", "hands", "prompts", "messages", "quest" };
    public static readonly string[] HudPieceNames = { "Health and Ramiri", "Hand marks", "Button prompts", "Notices", "Quest step" };
    static readonly System.Collections.Generic.Dictionary<string, Vector2> _hudOffset = new();
    public static Vector2 HudOffset(string id) => _hudOffset.TryGetValue(id, out var v) ? v : Vector2.Zero;
    public static void SetHudOffset(string id, Vector2 f)
    {
        f = new Vector2(Mathf.Clamp(f.X, -1f, 1f), Mathf.Clamp(f.Y, -1f, 1f));
        if (f.LengthSquared() < 1e-8f) _hudOffset.Remove(id); else _hudOffset[id] = f;
    }
    public static bool HudMoved => _hudOffset.Count > 0;

    public static event Action Changed;

    // ---- 12/04 read points (Systems wiring: UI/AccessOverlay, RegionKit, OpenKits, PlayerController)
    /// <summary>Puzzle time runs at this rate with the timing assist on: the same answer, more time to give it.</summary>
    public static float PuzzleTimeScale => PuzzleTimingAssist ? 0.67f : 1f;
    /// <summary>Mouse yaw damping toward a locked foe (built 0.2); aim help raises it.</summary>
    public static float LockAimDamping(float built) => AimHelp ? Math.Max(built, 0.5f) : built;
    public const float AutoPickUpReach = 2.5f;
    /// <summary>Tell listeners an option changed (the menu calls it after a row writes).</summary>
    public static void NotifyChanged() => Changed?.Invoke();

    public static void ResetDefaults()
    {
        ColourMode = 0; HighContrastTells = false; ElementShapes = true; TextSize = 0;
        SubtitleSize = 1; SubtitleBackground = 0.6f; SpeakerNames = true; SoundCaptions = VisualBeatRing = false;
        VolVoice = 0.9f; VolInterface = 0.7f;
        ToggleSprint = ToggleAim = ToggleCrouch = false; SlowOnPerfectParry = AimHelp = AutoPickUp = false;
        PuzzleTimingAssist = CardDiceTimersOff = FishingHoldOnly = false;
        QuestPinAlways = true;
        ResetHud(false);
        Changed?.Invoke();
    }

    /// <summary>The INTERFACE tab's "Reset HUD": size 100 and every element back on.</summary>
    public static void ResetHud(bool notify = true)
    {
        HudSize = 1f; HudVitals = HudHands = HudPrompts = HudMessages = true; HudBarsStay = false;
        _hudOffset.Clear();
        if (notify) Changed?.Invoke();
    }

    public static void Write(ConfigFile cfg)
    {
        void S(string k, Variant v) => cfg.SetValue(Section, k, v);
        S("version", Version);
        S("colour_mode", ColourMode); S("high_contrast_tells", HighContrastTells); S("element_shapes", ElementShapes); S("text_size", TextSize);
        S("subtitle_size", SubtitleSize); S("subtitle_background", SubtitleBackground); S("speaker_names", SpeakerNames);
        S("sound_captions", SoundCaptions); S("visual_beat_ring", VisualBeatRing);
        S("vol_voice", VolVoice); S("vol_interface", VolInterface);
        S("toggle_sprint", ToggleSprint); S("toggle_aim", ToggleAim); S("toggle_crouch", ToggleCrouch);
        S("slow_on_perfect_parry", SlowOnPerfectParry); S("aim_help", AimHelp); S("auto_pick_up", AutoPickUp);
        S("puzzle_timing_assist", PuzzleTimingAssist);
        S("card_dice_timers_off", CardDiceTimersOff); S("fishing_hold_only", FishingHoldOnly);
        S("quest_pin_always", QuestPinAlways);
        S("hud_size", HudSize); S("hud_vitals", HudVitals); S("hud_hands", HudHands); S("hud_prompts", HudPrompts);
        S("hud_messages", HudMessages); S("hud_bars_stay", HudBarsStay);
        foreach (var id in HudPieces) S($"hud_off_{id}", HudOffset(id));
    }

    /// <summary>Reads the "access" section. A missing key keeps its default; out-of-range values are clamped, so an old
    /// or hand-edited settings file never breaks the menu.</summary>
    public static void Read(ConfigFile cfg)
    {
        bool B(string k, bool def) => cfg.HasSectionKey(Section, k) ? cfg.GetValue(Section, k).AsBool() : def;
        int I(string k, int def, int max) => cfg.HasSectionKey(Section, k) ? Mathf.Clamp(cfg.GetValue(Section, k).AsInt32(), 0, max) : def;
        float F(string k, float def) => cfg.HasSectionKey(Section, k) ? Mathf.Clamp((float)cfg.GetValue(Section, k).AsDouble(), 0f, 1f) : def;
        ColourMode = I("colour_mode", 0, ColourModes.Length - 1); HighContrastTells = B("high_contrast_tells", false);
        ElementShapes = B("element_shapes", true); TextSize = I("text_size", 0, TextSizes.Length - 1);
        SubtitleSize = I("subtitle_size", 1, SubtitleSizes.Length - 1); SubtitleBackground = F("subtitle_background", 0.6f);
        SpeakerNames = B("speaker_names", true); SoundCaptions = B("sound_captions", false);
        VisualBeatRing = B("visual_beat_ring", false);
        VolVoice = F("vol_voice", 0.9f); VolInterface = F("vol_interface", 0.7f);
        ToggleSprint = B("toggle_sprint", false); ToggleAim = B("toggle_aim", false); ToggleCrouch = B("toggle_crouch", false);
        SlowOnPerfectParry = B("slow_on_perfect_parry", false); AimHelp = B("aim_help", false); AutoPickUp = B("auto_pick_up", false);
        PuzzleTimingAssist = B("puzzle_timing_assist", false);
        CardDiceTimersOff = B("card_dice_timers_off", false); FishingHoldOnly = B("fishing_hold_only", false);
        QuestPinAlways = B("quest_pin_always", true);
        HudSize = cfg.HasSectionKey(Section, "hud_size") ? Mathf.Clamp((float)cfg.GetValue(Section, "hud_size").AsDouble(), HudSizeMin, HudSizeMax) : 1f;
        HudVitals = B("hud_vitals", true); HudHands = B("hud_hands", true); HudPrompts = B("hud_prompts", true);
        HudMessages = B("hud_messages", true); HudBarsStay = B("hud_bars_stay", false);
        _hudOffset.Clear();
        foreach (var id in HudPieces)
            if (cfg.HasSectionKey(Section, $"hud_off_{id}") && cfg.GetValue(Section, $"hud_off_{id}").VariantType == Variant.Type.Vector2)
                SetHudOffset(id, cfg.GetValue(Section, $"hud_off_{id}").AsVector2());
        Changed?.Invoke();
    }

    public static float SubtitleScale => new[] { 0.85f, 1f, 1.25f, 1.5f }[Math.Clamp(SubtitleSize, 0, 3)];

    /// <summary>Round trip through an in-memory ConfigFile, clamping, and defaults. Restores the live values.</summary>
    public static System.Collections.Generic.List<string> Validate()
    {
        var errs = new System.Collections.Generic.List<string>();
        var live = new ConfigFile(); Write(live);
        try
        {
            ResetDefaults();
            ColourMode = 2; SubtitleSize = 3; SubtitleBackground = 0.25f; SoundCaptions = true; ToggleSprint = true; VolVoice = 0.4f;
            SetHudOffset("vitals", new Vector2(0.1f, -0.05f));
            var c = new ConfigFile(); Write(c);
            ResetDefaults(); Read(c);
            if (ColourMode != 2 || SubtitleSize != 3 || Math.Abs(SubtitleBackground - 0.25f) > 0.001f || !SoundCaptions || !ToggleSprint || Math.Abs(VolVoice - 0.4f) > 0.001f)
                errs.Add("access self-test: a value did not survive write and read");
            if (HudOffset("vitals").DistanceTo(new Vector2(0.1f, -0.05f)) > 0.0001f || HudOffset("hands") != Vector2.Zero) errs.Add("access self-test: a moved HUD piece did not survive write and read");
            var bad = new ConfigFile();
            bad.SetValue(Section, "colour_mode", 99); bad.SetValue(Section, "subtitle_background", 5.0);
            Read(bad);
            if (ColourMode != ColourModes.Length - 1 || SubtitleBackground > 1f) errs.Add("access self-test: out-of-range values were not clamped");
            Read(new ConfigFile());
            if (ColourMode != 0 || !SpeakerNames || !ElementShapes || !QuestPinAlways || SubtitleSize != 1 || HudMoved) errs.Add("access self-test: an empty file did not give the defaults");
        }
        finally { Read(live); }
        return errs;
    }
}
