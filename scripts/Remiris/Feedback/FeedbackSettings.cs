using Godot;

namespace Remiris.Feedback;

/// <summary>
/// Player-facing feedback options (accessibility). Camera shake can be turned off (F7, saved to
/// user://remiris_settings.cfg). Hitstop and damage numbers have switches here too but no key yet. PROTOTYPE defaults.
/// </summary>
public static class FeedbackSettings
{
    const string Path = "user://remiris_settings.cfg";
    static bool _loaded;
    static bool _shake = true;

    public static bool ShakeEnabled { get { Load(); return _shake; } set { Load(); _shake = value; Save(); } }
    public static float ShakeIntensity = 1f;     // 0..1 scale, PROTOTYPE
    public static bool HitstopEnabled = true;
    static bool _rumble = true;
    /// <summary>Controller rumble on hits, parries, breaks and finishers (Controls tab). Saved.</summary>
    public static bool RumbleEnabled { get { Load(); return _rumble; } set { Load(); _rumble = value; Save(); } }
    public static bool DamageNumbers = true;

    static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        var cf = new ConfigFile();
        if (cf.Load(Path) == Error.Ok) { _shake = (bool)cf.GetValue("accessibility", "camera_shake", true); _rumble = (bool)cf.GetValue("accessibility", "rumble", true); }
    }

    static void Save()
    {
        var cf = new ConfigFile();
        cf.Load(Path);
        cf.SetValue("accessibility", "camera_shake", _shake);
        cf.SetValue("accessibility", "rumble", _rumble);
        cf.Save(Path);
    }

    public static bool SavedShakeValue()
    {
        var cf = new ConfigFile();
        return cf.Load(Path) != Error.Ok || (bool)cf.GetValue("accessibility", "camera_shake", true);
    }
}
