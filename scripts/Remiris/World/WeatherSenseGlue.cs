using Godot;

namespace Remiris.World;

/// <summary>Glue (v9 weather + element sense): every weather change under the lead player becomes a director Alert.
/// Copy to scripts/Remiris/World/ only after both the weather patch (v9-weather/patches) and the magic thread's
/// ElementSense patch (v9-elements/ai-sense) are folded; it needs both.</summary>
static class WeatherSenseGlue
{
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Init() =>
        Weather.Changed += (was, now) => ElementSense.WeatherTurned(now.Kind.ToString(), now.Intensity,
            Weather.Lead != null && GodotObject.IsInstanceValid(Weather.Lead) && Weather.Lead.IsInsideTree() ? Weather.Lead.GlobalPosition : Vector3.Zero);
}
