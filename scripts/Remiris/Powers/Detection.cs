using System;
using System.Linq;
using Godot;
using Remiris.Shared;
using Remiris.Tuning;

namespace Remiris.Field;

/// <summary>
/// v5.1 sight rules for stealth (the Thermal mist combo). There is no enemy AI yet; this is the one place future
/// enemies (and the player's own lock-on) ask "can I see that?". Inside a mist cloud visibility drops to
/// LiveTuning.MistVisibility, and anything in mist (or seen from inside it) is hidden beyond MistSeeThrough metres.
/// </summary>
public static class Detection
{
    public static bool InMist(Vector3 p) => FieldZone.Active.Any(z => z.Kind == FieldZoneKind.Mist && GodotObject.IsInstanceValid(z) && z.IsInsideTree() && z.Contains(p));
    public static float Visibility(Node3D target) => target != null && InMist(target.GlobalPosition + Vector3.Up) ? LiveTuning.MistVisibility : 1f;

    /// <summary>v5.2: does mist stand between eye and point? (either end inside a cloud, or the line passes through
    /// one). Within MistSeeThrough metres you still see.</summary>
    public static bool MistBlocks(Vector3 eye, Vector3 at)
    {
        if (eye.DistanceTo(at) <= LiveTuning.MistSeeThrough) return false;
        foreach (var z in FieldZone.Active)
        {
            if (z.Kind != FieldZoneKind.Mist || !GodotObject.IsInstanceValid(z) || !z.IsInsideTree()) continue;
            var c = z.GlobalPosition; var ab = at - eye;
            float t = Mathf.Clamp((c - eye).Dot(ab) / Mathf.Max(ab.LengthSquared(), 1e-4f), 0f, 1f);
            if ((eye + ab * t).DistanceTo(c) <= z.Radius) return true;
        }
        return false;
    }

    public static bool CanSee(Vector3 eye, Node3D target)
    {
        if (target == null || !target.IsInsideTree()) return false;
        var at = target.GlobalPosition + Vector3.Up;
        if (eye.DistanceTo(at) <= LiveTuning.MistSeeThrough) return true;
        return !InMist(at) && !InMist(eye);
    }
}

/// <summary>v5.1 weather stub (Oriid: "in a thunderstorm the Volt-first combo calls a large lightning strike from the
/// sky"). Set Thunderstorm from the future weather system and subscribe SkyStrike to spawn the strike.</summary>
public static class WeatherHooks
{
    public static bool Thunderstorm;
    /// <summary>v6 (Oriid A-4): mud doesn't dry while it rains. Stub until weather exists.</summary>
    public static bool Raining;
    public static event Action<Vector3, float> SkyStrike;
    public static int SkyStrikeRequests { get; private set; }
    public static void RequestSkyStrike(Vector3 at, float charge)
    {
        SkyStrikeRequests++;
        Remiris.World.Weather.RaiseLightning(at);   // v9 weather: the AI director and the sky hear every strike
        if (SkyStrike != null) SkyStrike(at, charge);
        else GD.Print($"[WeatherHooks] sky strike requested at {at} (charge {charge:0.00}) - no weather system yet");
    }
    public static void Reset() { Thunderstorm = false; Raining = false; SkyStrike = null; }
}
