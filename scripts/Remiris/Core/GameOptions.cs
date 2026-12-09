using System;
using Godot;
using Remiris.Shared;

namespace Remiris.Core;

/// <summary>
/// v5.6 Settings screen values (Framer's settings UI v1: Controls / Camera / Audio / Display / Saves). Numeric and on/off
/// options live here; the option-button rows (sprint / Embodiment / hand / difficulty / noise ring) stay in GameSettings.Defs.
/// Both are written to the same user://settings.cfg (section "options"). Apply() pushes them into the engine.
/// </summary>
public static class GameOptions
{
    // ---- Camera
    public const float FovMin = 60f, FovMax = 90f, FovDefault = 72f;
    public static float Fov = FovDefault;
    /// <summary>S5. Scales camera shake. F7 still turns shake on and off. 1 is the as-built strength.</summary>
    public static float ShakeAmount = 1f;
    public static bool HeadBob;
    public static bool MotionBlur;
    public static bool ReduceFlashes;
    /// <summary>As-built combat is hold-to-block and hold-to-wheel. These stay on.</summary>
    public static bool HoldBlock = true, HoldWheels = true;
    public static bool Subtitles = true;
    /// <summary>v10 (12/09, RAM-41): coaching lines (data/text/coaching.json). On by default.</summary>
    public static bool Coaching = true;
    /// <summary>Grab-escape assist. The defaults live in Constants.GrabAssistOnHarsh and GrabAssistOnEasier.</summary>
    public static bool GrabAssist;
    /// <summary>Stuck hints (offload 8.10): Gentle is the default, so only the world tell shows. On adds the direct hint.</summary>
    public static bool DirectHints;
    public const string DifficultyLine = "Harsh is the intended experience. Easier widens the escape zone, adds a hit, shows the noise ring, and lengthens the parry window.";
    public const float SensMin = 0.25f, SensMax = 3f;
    public static float MouseSens = 1f, StickSens = 1f;     // separate (mouse / controller)
    public static bool InvertYMouse, InvertYPad;
    // ---- Audio (0..1 linear)
    public static float VolMaster = 0.8f, VolMusic = 0.7f, VolEffects = 0.8f, VolAmbience = 0.75f;
    public static readonly string[] Buses = { "Music", "Effects", "Ambience", "Voice", "Interface" };   // Voice / Interface: systems 12/02 (AccessOptions.VolVoice / VolInterface)
    // ---- Display
    public static readonly string[] WindowModes = { "Windowed", "Borderless", "Fullscreen" };
    public static int WindowMode = 1;   // v6.2.4 Oriid: default borderless fullscreen
    public static readonly Vector2I[] Resolutions = { new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440) };
    public static int Resolution = 1;                          // explicit preset (1600 x 900) used when Auto is off
    /// <summary>v6.2.10: Auto follows the monitor the window is on. Shown in every window mode.</summary>
    public static bool ResolutionAuto = true;
    public static bool ResolutionShown => true;
    public static int ResolutionChoice => ResolutionAuto ? 0 : Resolution + 1;
    public static int ResolutionChoiceCount => Resolutions.Length + 1;
    public static string ResolutionChoiceLabel(int i) => i <= 0 ? "Auto" : $"{Resolutions[i - 1].X} × {Resolutions[i - 1].Y}";
    /// <summary>Confirmed values. A preview may change the live fields without writing these until the player confirms.</summary>
    public static int CommittedWindowMode = 1, CommittedResolution = 1;
    public static bool CommittedResolutionAuto = true;
    public static int DisplayFallbacks { get; private set; }
    /// <summary>Tests inject a monitor size. Null uses the real display (or 1600×900 headless).</summary>
    public static Vector2I? MonitorOverride;
    public static bool VSync = true;
    public static float Brightness = 0.5f;                     // 0..1, 0.5 = neutral (environment brightness 0.6 .. 1.4)
    public static float BrightnessFactor => Mathf.Lerp(0.6f, 1.4f, Brightness);
    // ---- Saves
    public static bool AutoSave = true;

    public static event Action Changed;
    public static void Notify() => Changed?.Invoke();

    public static void ResetDefaults()
    {
        Fov = FovDefault; MouseSens = StickSens = 1f; InvertYMouse = InvertYPad = false;
        ShakeAmount = 1f; HeadBob = MotionBlur = ReduceFlashes = false;
        GrabAssist = Remiris.AI.StealthTuning.Mode == Remiris.AI.Difficulty.Easier ? Constants.GrabAssistOnEasier : Constants.GrabAssistOnHarsh;
        HoldBlock = HoldWheels = Subtitles = true;
        DirectHints = false;
        VolMaster = 0.8f; VolMusic = 0.7f; VolEffects = 0.8f; VolAmbience = 0.75f;
        WindowMode = 1; Resolution = 1; ResolutionAuto = true; VSync = true; Brightness = 0.5f; AutoSave = true;   // v6.2.4 default borderless; v6.2.10 Auto
        AccessOptions.ResetDefaults();
        CombatAssists.ResetDefaults();
        CommitDisplay(save: false);
        DisplayPreview.Disarm();
    }

    public static void Write(ConfigFile cfg)
    {
        cfg.SetValue("options", "fov", Fov); cfg.SetValue("options", "mouse_sens", MouseSens); cfg.SetValue("options", "stick_sens", StickSens);
        cfg.SetValue("options", "shake_amount", ShakeAmount); cfg.SetValue("options", "head_bob", HeadBob); cfg.SetValue("options", "motion_blur", MotionBlur);
        cfg.SetValue("options", "reduce_flashes", ReduceFlashes); cfg.SetValue("options", "hold_block", HoldBlock); cfg.SetValue("options", "hold_wheels", HoldWheels);
        cfg.SetValue("options", "subtitles", Subtitles); cfg.SetValue("options", "coaching", Coaching); cfg.SetValue("options", "grab_assist", GrabAssist); cfg.SetValue("options", "direct_hints", DirectHints);
        cfg.SetValue("options", "invert_y_mouse", InvertYMouse); cfg.SetValue("options", "invert_y_pad", InvertYPad);
        cfg.SetValue("options", "vol_master", VolMaster); cfg.SetValue("options", "vol_music", VolMusic);
        cfg.SetValue("options", "vol_effects", VolEffects); cfg.SetValue("options", "vol_ambience", VolAmbience);
        cfg.SetValue("options", "window_mode", CommittedWindowMode); cfg.SetValue("options", "resolution", CommittedResolution);
        cfg.SetValue("options", "resolution_auto", CommittedResolutionAuto);
        cfg.SetValue("options", "vsync", VSync); cfg.SetValue("options", "brightness", Brightness); cfg.SetValue("options", "autosave", AutoSave);
        AccessOptions.Write(cfg);   // systems 12/02: accessibility, section "access"
        CombatAssists.Write(cfg);   // v9 combat round 5: section "combat_assists"
    }

    public static void Read(ConfigFile cfg)
    {
        float F(string k, float def, float lo, float hi) => cfg.HasSectionKey("options", k) ? Mathf.Clamp((float)cfg.GetValue("options", k).AsDouble(), lo, hi) : def;
        bool B(string k, bool def) => cfg.HasSectionKey("options", k) ? cfg.GetValue("options", k).AsBool() : def;
        int I(string k, int def, int max) => cfg.HasSectionKey("options", k) ? Mathf.Clamp(cfg.GetValue("options", k).AsInt32(), 0, max) : def;
        Fov = F("fov", FovDefault, FovMin, FovMax); MouseSens = F("mouse_sens", 1f, SensMin, SensMax); StickSens = F("stick_sens", 1f, SensMin, SensMax);
        ShakeAmount = F("shake_amount", 1f, 0f, 1f); HeadBob = B("head_bob", false); MotionBlur = B("motion_blur", false);
        ReduceFlashes = B("reduce_flashes", false); HoldBlock = B("hold_block", true); HoldWheels = B("hold_wheels", true);
        Subtitles = B("subtitles", true);
        Coaching = B("coaching", true);
        GrabAssist = B("grab_assist", Remiris.AI.StealthTuning.Mode == Remiris.AI.Difficulty.Easier ? Constants.GrabAssistOnEasier : Constants.GrabAssistOnHarsh);
        DirectHints = B("direct_hints", false);
        InvertYMouse = B("invert_y_mouse", false); InvertYPad = B("invert_y_pad", false);
        VolMaster = F("vol_master", 0.8f, 0, 1); VolMusic = F("vol_music", 0.7f, 0, 1); VolEffects = F("vol_effects", 0.8f, 0, 1); VolAmbience = F("vol_ambience", 0.75f, 0, 1);
        WindowMode = I("window_mode", 1, WindowModes.Length - 1);
        Resolution = I("resolution", 1, Resolutions.Length - 1);
        // Old saves stored an explicit index and no auto flag: keep that size. A missing file stays Auto.
        ResolutionAuto = cfg.HasSectionKey("options", "resolution_auto") ? cfg.GetValue("options", "resolution_auto").AsBool()
            : !cfg.HasSectionKey("options", "resolution");
        VSync = B("vsync", true); Brightness = F("brightness", 0.5f, 0, 1); AutoSave = B("autosave", true);
        AccessOptions.Read(cfg);
        CombatAssists.Read(cfg);
        CommitDisplay(save: false);
        DisplayPreview.Disarm();
    }

    /// <summary>Change one value through the UI: apply + save.</summary>
    public static void Set(Action change, bool save = true)
    {
        change();
        Apply();
        if (save) GameSettings.Save();
        Changed?.Invoke();
    }

    public static void EnsureBuses()
    {
        foreach (var b in Buses)
            if (AudioServer.GetBusIndex(b) < 0)
            {
                AudioServer.AddBus();
                int i = AudioServer.BusCount - 1;
                AudioServer.SetBusName(i, b);
                AudioServer.SetBusSend(i, "Master");
            }
    }

    static Vector2I _appliedSize;
    public static void CommitDisplay(bool save = true)
    {
        CommittedWindowMode = WindowMode; CommittedResolution = Resolution; CommittedResolutionAuto = ResolutionAuto;
        if (save) GameSettings.Save();
    }
    public static void RestoreCommittedDisplay()
    {
        WindowMode = CommittedWindowMode; Resolution = CommittedResolution; ResolutionAuto = CommittedResolutionAuto;
    }
    public static void ApplyResolutionChoice(int choice)
    {
        if (choice <= 0) ResolutionAuto = true;
        else { ResolutionAuto = false; Resolution = Mathf.Clamp(choice - 1, 0, Resolutions.Length - 1); }
    }
    public static int CurrentScreen()
    {
        if (DisplayServer.GetName() == "headless" || MonitorOverride.HasValue) return -1;
        int n = DisplayServer.GetScreenCount();
        if (n <= 0) return -1;
        int s = DisplayServer.WindowGetCurrentScreen();
        if (s < 0 || s >= n) s = DisplayServer.GetPrimaryScreen();
        return s < 0 || s >= n ? 0 : s;
    }
    /// <summary>Monitor the game is on. A disconnected or tiny report falls back to 1280×720.</summary>
    public static Vector2I ActiveMonitor()
    {
        if (MonitorOverride is Vector2I forced) return forced.X >= 640 && forced.Y >= 480 ? forced : new Vector2I(1280, 720);
        if (DisplayServer.GetName() == "headless") return new Vector2I(1600, 900);
        int s = CurrentScreen();
        if (s < 0) return new Vector2I(1280, 720);
        var sz = DisplayServer.ScreenGetSize(s);
        return sz.X >= 640 && sz.Y >= 480 ? sz : new Vector2I(1280, 720);
    }
    static Vector2I LargestPreset(Vector2I mon)
    {
        Vector2I best = new(1280, 720);
        bool any = false;
        foreach (var r in Resolutions)
            if (r.X <= mon.X && r.Y <= mon.Y && (!any || (long)r.X * r.Y >= (long)best.X * best.Y)) { best = r; any = true; }
        return best;
    }
    /// <summary>Pixel size to request. Auto uses the current monitor (windowed Auto picks the largest preset that fits). An explicit size the monitor cannot do falls back.</summary>
    public static Vector2I TargetSize()
    {
        var mon = ActiveMonitor();
        if (ResolutionAuto) return WindowMode == 0 ? LargestPreset(mon) : mon;
        var want = Resolutions[Mathf.Clamp(Resolution, 0, Resolutions.Length - 1)];
        if (want.X <= mon.X && want.Y <= mon.Y) return want;
        return WindowMode == 0 ? LargestPreset(mon) : mon;
    }
    /// <summary>An explicit size the monitor cannot show. Counted once per Apply, not on every TargetSize read.</summary>
    static bool ExplicitSizeUnsupported()
    {
        if (ResolutionAuto) return false;
        var mon = ActiveMonitor();
        var want = Resolutions[Mathf.Clamp(Resolution, 0, Resolutions.Length - 1)];
        return want.X > mon.X || want.Y > mon.Y;
    }
    public static bool TryApply(out string error)
    {
        try
        {
            Apply();
            if (DisplayServer.GetName() != "headless")
            {
                var sz = DisplayServer.WindowGetSize();
                if (sz.X < 320 || sz.Y < 240) { error = "display rejected the window size"; RestoreCommittedDisplay(); Apply(); return false; }
            }
            error = "";
            return true;
        }
        catch (System.Exception ex)
        {
            error = ex.Message;
            try { RestoreCommittedDisplay(); Apply(); } catch { /* last-known good already failed; leave the logical values restored */ }
            return false;
        }
    }
    /// <summary>While Auto is on in borderless or fullscreen, follow the monitor the window currently sits on. Does not write the save.</summary>
    public static void FollowMonitor()
    {
        if (DisplayPreview.Active || !ResolutionAuto || WindowMode == 0 || DisplayServer.GetName() == "headless") return;
        var t = TargetSize();
        if (t == _appliedSize) return;
        TryApply(out _);
    }
    static float Db(float lin) => lin <= 0.001f ? -80f : Mathf.LinearToDb(lin);
    public static float BusDb(string bus) { int i = AudioServer.GetBusIndex(bus); return i < 0 ? 0f : AudioServer.GetBusVolumeDb(i); }

    /// <summary>Push everything into the engine (audio buses, window, V-Sync, brightness; FOV / sensitivity are read live).</summary>
    public static void Apply(SceneTree tree = null)
    {
        if (ExplicitSizeUnsupported()) DisplayFallbacks++;
        EnsureBuses();
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Master"), Db(VolMaster));
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Music"), Db(VolMusic));
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Effects"), Db(VolEffects));
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Ambience"), Db(VolAmbience));
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Voice"), Db(AccessOptions.VolVoice));
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Interface"), Db(AccessOptions.VolInterface));
        if (DisplayServer.GetName() != "headless")
        {
            var size = TargetSize();
            var mode = WindowMode switch { 1 => DisplayServer.WindowMode.Fullscreen, 2 => DisplayServer.WindowMode.ExclusiveFullscreen, _ => DisplayServer.WindowMode.Windowed };
            // Size before exclusive fullscreen so the requested mode has a real resolution to use.
            if (DisplayServer.WindowGetSize() != size) DisplayServer.WindowSetSize(size);
            if (DisplayServer.WindowGetMode() != mode) DisplayServer.WindowSetMode(mode);
            DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, WindowMode == 1);
            if (WindowMode == 0)
            {
                var mon = ActiveMonitor();
                int screen = CurrentScreen();
                if (screen >= 0)
                {
                    var origin = DisplayServer.ScreenGetPosition(screen);
                    var pos = origin + (mon - size) / 2;
                    DisplayServer.WindowSetPosition(pos);
                }
            }
            DisplayServer.WindowSetVsyncMode(VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
            _appliedSize = size;
        }
        tree ??= Engine.GetMainLoop() as SceneTree;
        if (tree?.Root != null) ApplyBrightness(tree.Root);
    }

    /// <summary>Brightness = the WorldEnvironment's adjustment brightness (applied to every WorldEnvironment in the scene).</summary>
    public static void ApplyBrightness(Node root)
    {
        foreach (var n in root.FindChildren("*", "WorldEnvironment", true, false))
            if (n is WorldEnvironment we && we.Environment != null)
            {
                we.Environment.AdjustmentEnabled = true;
                we.Environment.AdjustmentBrightness = BrightnessFactor;
            }
    }
}

/// <summary>v6.2.10: display mode / resolution changes preview for <see cref="Constants.DisplayConfirmSeconds"/> then revert unless confirmed.
/// Only a confirm writes user://settings.cfg. A failed apply restores the committed settings.</summary>
public static class DisplayPreview
{
    public static bool Active { get; private set; }
    public static float Remaining { get; set; }
    public static int Confirms { get; private set; }
    public static int Reverts { get; private set; }
    public static int Failures { get; private set; }
    public static string LastError { get; private set; } = "";

    public static void Begin(int mode, bool auto, int resolutionIndex)
    {
        GameOptions.WindowMode = Mathf.Clamp(mode, 0, GameOptions.WindowModes.Length - 1);
        GameOptions.ResolutionAuto = auto;
        if (!auto) GameOptions.Resolution = Mathf.Clamp(resolutionIndex, 0, GameOptions.Resolutions.Length - 1);
        if (!GameOptions.TryApply(out var err))
        {
            Failures++; LastError = err; Active = false;
            Reverts++;
            GameOptions.Notify();
            return;
        }
        Active = true; Remaining = Constants.DisplayConfirmSeconds; LastError = "";
        GameOptions.Notify();
    }

    public static void Tick(float d)
    {
        if (!Active) return;
        Remaining -= d;
        if (Remaining <= 0f) Revert();
    }

    public static void Confirm()
    {
        if (!Active) return;
        GameOptions.CommitDisplay();
        Active = false;
        Confirms++;
        GameOptions.Notify();
    }

    public static void Revert()
    {
        GameOptions.RestoreCommittedDisplay();
        GameOptions.TryApply(out _);
        Active = false;
        Reverts++;
        GameOptions.Notify();
    }

    public static void Disarm() { Active = false; }
    public static void ResetCounts() { Confirms = Reverts = Failures = 0; LastError = ""; }
}
