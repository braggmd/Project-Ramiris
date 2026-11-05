using System;
using Godot;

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
    public const float SensMin = 0.25f, SensMax = 3f;
    public static float MouseSens = 1f, StickSens = 1f;     // separate (mouse / controller)
    public static bool InvertYMouse, InvertYPad;
    // ---- Audio (0..1 linear)
    public static float VolMaster = 0.8f, VolMusic = 0.7f, VolEffects = 0.8f, VolAmbience = 0.75f;
    public static readonly string[] Buses = { "Music", "Effects", "Ambience" };
    // ---- Display
    public static readonly string[] WindowModes = { "Windowed", "Borderless", "Fullscreen" };
    public static int WindowMode = 1;   // v6.2.4 Oriid: default borderless fullscreen
    public static readonly Vector2I[] Resolutions = { new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440) };
    public static int Resolution = 1;                          // 1600 x 900 (the build's window size)
    public static bool ResolutionShown => WindowMode == 0;     // only offered when windowed
    public static bool VSync = true;
    public static float Brightness = 0.5f;                     // 0..1, 0.5 = neutral (environment brightness 0.6 .. 1.4)
    public static float BrightnessFactor => Mathf.Lerp(0.6f, 1.4f, Brightness);
    // ---- Saves
    public static bool AutoSave = true;

    public static event Action Changed;

    public static void ResetDefaults()
    {
        Fov = FovDefault; MouseSens = StickSens = 1f; InvertYMouse = InvertYPad = false;
        VolMaster = 0.8f; VolMusic = 0.7f; VolEffects = 0.8f; VolAmbience = 0.75f;
        WindowMode = 1; Resolution = 1; VSync = true; Brightness = 0.5f; AutoSave = true;   // v6.2.4 default borderless
    }

    public static void Write(ConfigFile cfg)
    {
        cfg.SetValue("options", "fov", Fov); cfg.SetValue("options", "mouse_sens", MouseSens); cfg.SetValue("options", "stick_sens", StickSens);
        cfg.SetValue("options", "invert_y_mouse", InvertYMouse); cfg.SetValue("options", "invert_y_pad", InvertYPad);
        cfg.SetValue("options", "vol_master", VolMaster); cfg.SetValue("options", "vol_music", VolMusic);
        cfg.SetValue("options", "vol_effects", VolEffects); cfg.SetValue("options", "vol_ambience", VolAmbience);
        cfg.SetValue("options", "window_mode", WindowMode); cfg.SetValue("options", "resolution", Resolution);
        cfg.SetValue("options", "vsync", VSync); cfg.SetValue("options", "brightness", Brightness); cfg.SetValue("options", "autosave", AutoSave);
    }

    public static void Read(ConfigFile cfg)
    {
        float F(string k, float def, float lo, float hi) => cfg.HasSectionKey("options", k) ? Mathf.Clamp((float)cfg.GetValue("options", k).AsDouble(), lo, hi) : def;
        bool B(string k, bool def) => cfg.HasSectionKey("options", k) ? cfg.GetValue("options", k).AsBool() : def;
        int I(string k, int def, int max) => cfg.HasSectionKey("options", k) ? Mathf.Clamp(cfg.GetValue("options", k).AsInt32(), 0, max) : def;
        Fov = F("fov", FovDefault, FovMin, FovMax); MouseSens = F("mouse_sens", 1f, SensMin, SensMax); StickSens = F("stick_sens", 1f, SensMin, SensMax);
        InvertYMouse = B("invert_y_mouse", false); InvertYPad = B("invert_y_pad", false);
        VolMaster = F("vol_master", 0.8f, 0, 1); VolMusic = F("vol_music", 0.7f, 0, 1); VolEffects = F("vol_effects", 0.8f, 0, 1); VolAmbience = F("vol_ambience", 0.75f, 0, 1);
        WindowMode = I("window_mode", 1, WindowModes.Length - 1);   // default Borderless when no saved cfg Resolution = I("resolution", 1, Resolutions.Length - 1);
        VSync = B("vsync", true); Brightness = F("brightness", 0.5f, 0, 1); AutoSave = B("autosave", true);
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

    static float Db(float lin) => lin <= 0.001f ? -80f : Mathf.LinearToDb(lin);
    public static float BusDb(string bus) { int i = AudioServer.GetBusIndex(bus); return i < 0 ? 0f : AudioServer.GetBusVolumeDb(i); }

    /// <summary>Push everything into the engine (audio buses, window, V-Sync, brightness; FOV / sensitivity are read live).</summary>
    public static void Apply(SceneTree tree = null)
    {
        EnsureBuses();
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Master"), Db(VolMaster));
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Music"), Db(VolMusic));
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Effects"), Db(VolEffects));
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex("Ambience"), Db(VolAmbience));
        if (DisplayServer.GetName() != "headless")
        {
            var mode = WindowMode switch { 1 => DisplayServer.WindowMode.Fullscreen, 2 => DisplayServer.WindowMode.ExclusiveFullscreen, _ => DisplayServer.WindowMode.Windowed };
            if (DisplayServer.WindowGetMode() != mode) DisplayServer.WindowSetMode(mode);
            DisplayServer.WindowSetFlag(DisplayServer.WindowFlags.Borderless, WindowMode == 1);
            if (WindowMode == 0) { var r = Resolutions[Resolution]; if (DisplayServer.WindowGetSize() != r) DisplayServer.WindowSetSize(r); }
            DisplayServer.WindowSetVsyncMode(VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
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
