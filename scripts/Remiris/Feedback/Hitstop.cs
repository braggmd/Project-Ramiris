using Godot;

namespace Remiris.Feedback;

/// <summary>Brief time-freeze on heavy hits: Engine.TimeScale drops for a few real-time milliseconds (timer ignores time scale).</summary>
public static class Hitstop
{
    public static int Count { get; private set; }
    public static bool Active { get; private set; }
    public static float LastDuration { get; private set; }
    static ulong _token;

    public static void Trigger(SceneTree tree, float seconds, float scale = FeedbackCatalog.HitstopTimeScale)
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
