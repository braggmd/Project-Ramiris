using Godot;
using Remiris.Debugging;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Combat;

/// <summary>The one combat hit-stop (v10 clean-up): local, it holds the player's blade, step and camera and leaves the world running.
/// Melee contact frames come from <see cref="Remiris.Feedback.CombatJuice.ContactFrames"/>; block and parry use BeginKind.
/// Engine.time_scale is only touched by <see cref="Remiris.Feedback.WorldFreeze"/> for big shared moments.</summary>
public static class HitStop
{
    public static float Left { get; private set; }
    public static void Begin(float seconds) { Left = Mathf.Max(Left, seconds); }
    public static void BeginKind(string kind)
    {
        bool parry = kind == "parry";   // the two kinds: "block" and "parry" (melee contact uses CombatJuice's frames)
        Begin(LiveTuning.Get(parry ? "combat.hitstop_parry" : "combat.hitstop_block", parry ? Constants.HitStopParry : Constants.HitStopBlock));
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
