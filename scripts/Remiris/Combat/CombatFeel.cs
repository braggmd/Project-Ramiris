using Godot;
using Remiris.Debugging;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Combat;

/// <summary>S6b local hit-stop. It does not change Engine.time_scale and it does not shake the camera.</summary>
public static class HitStop
{
    public static float Left { get; private set; }
    public static void Begin(float seconds) { Left = Mathf.Max(Left, seconds); }
    public static void BeginKind(string kind)
    {
        string key = kind switch { "heavy" => "combat.hitstop_heavy", "parry" => "combat.hitstop_parry", _ => "combat.hitstop_light" };
        float fallback = kind switch { "heavy" => Constants.HitStopHeavy, "parry" => 0.10f, _ => Constants.HitStopLight };
        Begin(LiveTuning.Get(key, fallback));
    }
    public static void Tick(float d) { if (Left > 0f) Left = Mathf.Max(0f, Left - d); }
}

/// <summary>Input time and the first motion time, written to the session log.</summary>
public static class FeelTrace
{
    static string _wait;
    public static void Input(string action)
    {
        _wait = action;
        SessionLog.Motion(action, "input");
    }
    public static void Motion(string action)
    {
        if (_wait != action) return;
        _wait = null;
        SessionLog.Motion(action, "motion");
    }
}
