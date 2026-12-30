using Godot;

namespace Remiris.World;

/// <summary>12/30: the city's day, night and weather while the campaign is out in the open world. They used to start only
/// with Chapter 3's board, so the streets of Chapters 1 and 2 stood in the plaza's night look at a clock that never moved.
/// One owner: it puts the sky up when the player is out in the city, runs the clock and the weather, and hands the
/// scene's own look back (the Festival, the child's days, labyrinths and arenas) when they are not.
/// Story/CampaignSky.cs says when that is.</summary>
public static class CitySky
{
    static SkyDriver _sky;
    /// <summary>The sky is up and this runs the clock and the weather (the Chapter 3 board loop then leaves them alone).</summary>
    public static bool Running => _sky != null && GodotObject.IsInstanceValid(_sky) && _sky.IsInsideTree();
    /// <summary>The city minute turned over in the last step.</summary>
    public static bool MinuteTurned { get; private set; }
    public static bool ClockHeld { get; private set; }

    /// <summary>One frame. <paramref name="open"/>: out in the city; <paramref name="held"/>: the clock stands still (a talk,
    /// a fight, a scene, or an hour the story has set) while the sky and the weather go on.</summary>
    public static void Step(Node scene, Node3D follow, bool open, bool held, float dt)
    {
        MinuteTurned = false;
        if (!open) { End(); return; }
        if (!Running)
        {
            if (SkyDriver.Instance is { } other && GodotObject.IsInstanceValid(other) && other.Drive) return;   // a level that runs its own
            _sky = SkyDriver.Attach(scene, follow);
            _sky.OwnsWeather = true;
            Climate.FirstDayClear = true;
            Weather.Active = true;
            Weather.Lead = follow;
            GD.Print($"[sky] over the city, {CityClock.Label}, {Weather.Label}");
            _sky.Apply(1f);   // the first look is already the hour's: no slide from the night look
        }
        ClockHeld = held;
        if (!held) MinuteTurned = CityClock.Tick(dt);
        Weather.Tick(dt);
    }

    /// <summary>The sky comes down now (not at the end of the frame): the scene's own light and the still weather are back.</summary>
    public static void End()
    {
        if (Running) { GD.Print($"[sky] put away, {CityClock.Label}"); var s = _sky; s.GetParent().RemoveChild(s); s.QueueFree(); }
        _sky = null; ClockHeld = false; Climate.FirstDayClear = false;
    }
}
