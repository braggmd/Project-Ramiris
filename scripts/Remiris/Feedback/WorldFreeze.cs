using Godot;

namespace Remiris.Feedback;

/// <summary>World freeze: Engine.TimeScale drops for a few real-time milliseconds (the timer ignores time scale). Only for big shared
/// moments: a co-op sync landing, a story beat, the assist slow on a perilous blow. Melee hits never use it; their one hit-stop is
/// the local contact stop (<see cref="Remiris.Combat.HitStop"/>, set by <see cref="CombatJuice.Contact"/>). v10 clean-up.</summary>
public static class WorldFreeze
{
    public static int Count { get; private set; }
    public static bool Active { get; private set; }
    public static float LastDuration { get; private set; }
    static ulong _token;

    public static void Trigger(SceneTree tree, float seconds, float scale = FeedbackCatalog.WorldFreezeTimeScale)
    {
        if (seconds <= 0f || !FeedbackSettings.HitstopEnabled) return;
        Count++; Active = true; LastDuration = seconds;
        Engine.TimeScale = scale * Remiris.Shared.DebugSettings.TimeScale;
        ulong my = ++_token;
        tree.CreateTimer(seconds, true, false, true).Timeout += () =>
        {
            if (my != _token) return;   // a newer hitstop extended it
            Engine.TimeScale = Remiris.Shared.DebugSettings.TimeScale; Active = false;
        };
    }

    public static void Reset() { _token++; Engine.TimeScale = Remiris.Shared.DebugSettings.TimeScale; Active = false; }
}
